using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UI;
using Unity.Collections;
using Unity.Netcode;
using U = ZimboAutoTestUtil;

/// <summary>
/// Kiểm thử các yêu cầu GDD hiện hành về Loot: Server lưu World Item,
/// item đặt sẵn không hồi sinh sau khi bị dọn, Loot giữ giới hạn Stack,
/// và sự kiện tiếp tế không tạo quá nhiều object rơi.
/// </summary>
public sealed class ZimboCore05GddTests : ZimboPlayModeTestBase
{
    [Test]
    public void CORE05_Inventory_ValidatesSavedSlotBeforeCreatingStack()
    {
        Type inventoryType = U.GameType("ZimboOnlineInventory");
        Type savedSlotType = U.GameType("ZimboSavedInventorySlot");
        Type stackType = U.GameType("ZimboItemStack");
        ScriptableObject database = U.LoadItemDatabase();
        GameObject root = new GameObject("Inventory saved slot validation");
        root.SetActive(false);
        Component inventory = root.AddComponent(inventoryType);
        MethodInfo convert = U.FindMethod(inventoryType, "TryConvertSavedSlot", 4);
        U.Set(inventory, "database", database);

        object MakeSlot(string itemId, int amount)
        {
            object slot = Activator.CreateInstance(savedSlotType);
            U.Set(slot, "itemId", itemId);
            U.Set(slot, "amount", amount);
            return slot;
        }

        bool TryConvert(object slot, bool hotbar, int index, out object stack)
        {
            object[] args = { slot, hotbar, index, Activator.CreateInstance(stackType) };
            bool result = (bool)convert.Invoke(inventory, args);
            stack = args[3];
            return result;
        }

        try
        {
            Assert.IsFalse(TryConvert(null, false, 0, out _));
            Assert.IsFalse(TryConvert(MakeSlot("material.wood", -1), false, 0, out _));
            Assert.IsTrue(TryConvert(MakeSlot("", 0), false, 0, out object empty));
            Assert.IsTrue((bool)U.Get(empty, "IsEmpty"));
            Assert.IsFalse(TryConvert(MakeSlot("material.wood", 0), false, 0, out _));
            Assert.IsFalse(TryConvert(MakeSlot(" ", 1), false, 0, out _));
            Assert.IsFalse(TryConvert(MakeSlot(new string('x', 61), 1), false, 0, out _));
            Assert.IsFalse(TryConvert(MakeSlot("coverage.missing", 1), false, 0, out _));

            object wood = ((IEnumerable)U.Get(database, "Items"))
                .Cast<object>()
                .First(item => (string)U.Get(item, "ItemId") == "material.wood");
            int maxStack = (int)U.Get(wood, "MaxStack");
            Assert.IsFalse(TryConvert(MakeSlot("material.wood", maxStack + 1), false, 0, out _));
            Assert.IsTrue(TryConvert(MakeSlot("material.wood", 1), false, 0, out object valid));
            Assert.AreEqual("material.wood", U.Get(valid, "ItemId"));
            Assert.AreEqual(1, U.Get(valid, "Amount"));

            object nonHotbarItem = ((IEnumerable)U.Get(database, "Items"))
                .Cast<object>()
                .FirstOrDefault(item => !(bool)U.Call(item, "CanPlaceInHotbarSlot", 1));
            if (nonHotbarItem != null)
            {
                string id = (string)U.Get(nonHotbarItem, "ItemId");
                Assert.IsFalse(TryConvert(MakeSlot(id, 1), true, 0, out _),
                    "Items that cannot be assigned to the first hotbar position must be rejected.");
            }
        }
        finally
        {
            UnityEngine.Object.DestroyImmediate(root);
        }
    }

    [UnityTest]
    public System.Collections.IEnumerator CORE05_Inventory_RestoresSavedSnapshotAtomically()
    {
        yield return U.LoadWorldTime();
        Component inventory = U.LocalPlayerGameObject().GetComponent(
            U.GameType("ZimboOnlineInventory"));
        Type savedType = U.GameType("ZimboSavedInventory");
        bool wasReady = (bool)U.Get(inventory, "persistenceReady");
        if (!wasReady)
            U.Call(inventory, "MarkPersistenceReadyServer");
        object original = U.Call(inventory, "CaptureSavedInventoryServer");
        if (original == null && !wasReady)
            U.Call(inventory, "ClearPersistenceReadyServer");
        Assert.IsNotNull(original);
        string originalJson = JsonUtility.ToJson(original);

        object CloneSaved() => JsonUtility.FromJson(originalJson, savedType);

        try
        {
            U.Call(inventory, "ClearPersistenceReadyServer");

            object invalid = CloneSaved();
            U.Set(invalid, "bagCapacity", 0);
            Assert.IsFalse((bool)U.Call(inventory, "TryRestoreSavedInventoryServer", invalid));

            invalid = CloneSaved();
            U.Set(invalid, "selectedHotbar", 100);
            Assert.IsFalse((bool)U.Call(inventory, "TryRestoreSavedInventoryServer", invalid));

            invalid = CloneSaved();
            U.Set(invalid, "hotbar", null);
            Assert.IsFalse((bool)U.Call(inventory, "TryRestoreSavedInventoryServer", invalid));

            invalid = CloneSaved();
            IList bag = U.Get(invalid, "bag") as IList;
            if (bag.Count > 0)
            {
                U.Set(bag[0], "itemId", "material.wood");
                U.Set(bag[0], "amount", -1);
                Assert.IsFalse((bool)U.Call(inventory, "TryRestoreSavedInventoryServer", invalid));
            }

            Assert.IsTrue((bool)U.Call(inventory, "TryRestoreSavedInventoryServer", CloneSaved()),
                "A valid saved snapshot should restore after all invalid snapshots were rejected.");
        }
        finally
        {
            if (original != null && !(bool)U.Get(inventory, "persistenceReady"))
                U.Call(inventory, "TryRestoreSavedInventoryServer", original);

            if (wasReady)
                U.Call(inventory, "MarkPersistenceReadyServer");
            else
                U.Call(inventory, "ClearPersistenceReadyServer");
        }
    }

    [UnityTest]
    public System.Collections.IEnumerator CORE05_Inventory_RejectsInvalidAddAndRemoveRequests()
    {
        yield return U.LoadWorldTime();
        Component inventory = U.LocalPlayerGameObject().GetComponent(
            U.GameType("ZimboOnlineInventory"));
        object originalDatabase = U.Get(inventory, "database");
        bool wasReady = (bool)U.Get(inventory, "persistenceReady");
        if (!wasReady)
            U.Call(inventory, "MarkPersistenceReadyServer");

        try
        {
            Assert.AreEqual(0, U.Call(inventory, "TryAddItemServer", null, 1));
            Assert.AreEqual(0, U.Call(inventory, "TryAddItemServer", "material.wood", 0));
            Assert.AreEqual(0, U.Call(inventory, "TryAddItemServer", "material.wood", -2));
            Assert.AreEqual(0, U.Call(inventory, "TryAddItemServer", "coverage.missing", 1));

            U.Set(inventory, "database", null);
            Assert.AreEqual(0, U.Call(inventory, "TryAddItemServer", "material.wood", 1),
                "Inventory mutations require a valid item database.");
            U.Set(inventory, "database", originalDatabase);

            Assert.IsFalse((bool)U.Call(inventory, "TryRemoveItemServer", null, 1));
            Assert.IsFalse((bool)U.Call(inventory, "TryRemoveItemServer", "material.wood", 0));
            Assert.IsFalse((bool)U.Call(inventory, "TryRemoveItemServer", "material.wood", int.MaxValue),
                "Removing more than the available stack count must leave inventory unchanged.");
        }
        finally
        {
            U.Set(inventory, "database", originalDatabase);
            if (wasReady)
                U.Call(inventory, "MarkPersistenceReadyServer");
            else
                U.Call(inventory, "ClearPersistenceReadyServer");
        }
    }

    [UnityTest]
    public System.Collections.IEnumerator CORE05_WorldSaveParticipantRegisterAndUnregister()
    {
        yield return U.LoadWorldTime();
        Type saveType = U.GameType("ZimboWorldSaveSystem");
        Component save = U.Get(saveType, "Instance") as Component;
        Assert.IsNotNull(save);
        IDictionary participants = U.Get(save, "participants") as IDictionary;
        IDictionary storedStates = U.Get(save, "storedStates") as IDictionary;
        object participant = participants.Values.Cast<object>().FirstOrDefault();
        Assert.IsNotNull(participant, "The loaded host scene should register save participants.");
        string key = (string)U.Get(participant, "SaveKey");

        try
        {
            Assert.IsFalse((bool)U.Call(save, "Register", (object)null));
            Assert.IsTrue((bool)U.Call(save, "Register", participant));
            Assert.AreSame(participant, participants[key]);
            Assert.IsTrue((bool)U.Call(save, "Register", participant),
                "Registering the same participant twice should be idempotent.");

            U.Call(save, "Unregister", (object)null);
            U.Call(save, "Unregister", participant);
            Assert.IsFalse(participants.Contains(key));
            Assert.IsTrue(storedStates.Contains(key),
                "Unregister should retain the participant's final snapshot in the active world.");

            Assert.IsTrue((bool)U.Call(save, "Register", participant),
                "A valid participant should be able to register again after leaving.");
            Assert.AreSame(participant, participants[key]);
        }
        finally
        {
            if (!participants.Contains(key))
                U.Call(save, "Register", participant);
        }
    }

    [Test]
    public void CORE05_RelayService_RejectsShortCodesAndDescribesUnexpectedErrors()
    {
        Type relayType = U.GameType("ZimboRelayService");
        object shortCodeTask = U.Call(relayType, "JoinAsync", null, "  abc  ");
        Assert.IsTrue((bool)U.Get(shortCodeTask, "IsCompleted"));
        object shortCodeResult = U.Get(shortCodeTask, "Result");
        Assert.IsFalse((bool)U.Get(shortCodeResult, "success"));
        Assert.AreEqual("Please enter a valid join code.", U.Get(shortCodeResult, "error"));

        MethodInfo describe = relayType.GetMethod("Describe", BindingFlags.Static | BindingFlags.NonPublic);
        Assert.AreEqual("Online play is not set up for this project yet.",
            describe.Invoke(null, new object[] { new System.Exception("unexpected") }));

        Type requestFailedType = U.GameType("Unity.Services.Core.RequestFailedException");
        Type authenticationType = U.GameType("Unity.Services.Authentication.AuthenticationException");
        Type relayExceptionType = U.GameType("Unity.Services.Relay.RelayServiceException");
        Type relayReasonType = U.GameType("Unity.Services.Relay.RelayExceptionReason");
        object requestFailed = Activator.CreateInstance(requestFailedType,
            1, "service unavailable");
        object authentication = authenticationType.GetMethod("Create", BindingFlags.Public | BindingFlags.Static).Invoke(null, new object[] { 10000, "authentication failed", null });
        object relayException = Activator.CreateInstance(relayExceptionType,
            Enum.GetValues(relayReasonType).GetValue(0), "relay failed");
        const string offline = "Could not reach Unity online services. Check your internet connection.";
        Assert.AreEqual(offline, describe.Invoke(null, new[] { authentication }));
        Assert.AreEqual(offline, describe.Invoke(null, new[] { requestFailed }));
        Assert.AreEqual("Online service error. Please try again later.",
            describe.Invoke(null, new[] { relayException }));
    }

    [Test]
    public void CORE05_OnlinePlayerBuilder_GuardsUnownedRequestsAndInvalidCrafts()
    {
        Type builderType = U.GameType("ZimboOnlinePlayerBuilder");
        Type storeType = U.GameType("ZimboOnlineStructureStore");
        Type catalogType = U.GameType("ZimboBuildCatalog");
        object previousLocal = U.Get(builderType, "Local");
        object previousBuildMode = U.Get(builderType, "LocalBuildModeActive");
        object previousStore = U.Get(storeType, "Instance");
        object previousQuitting = U.Get(storeType, "applicationQuitting");
        GameObject root = new GameObject("Unowned online builder coverage");
        root.SetActive(false);
        root.AddComponent<NetworkObject>();
        Component builder = root.AddComponent(builderType);
        GameObject storeRoot = new GameObject("Empty structure store coverage");
        storeRoot.SetActive(false);
        Component store = storeRoot.AddComponent(storeType);
        ScriptableObject catalog = ScriptableObject.CreateInstance(catalogType);
        try
        {
            root.SetActive(true);
            object[] reasonArgs = { null, null };
            MethodInfo canCraft = U.FindMethod(builderType, "CanCraft", 2);
            Assert.IsFalse((bool)canCraft.Invoke(builder, reasonArgs));
            Assert.AreEqual("Unknown recipe", reasonArgs[1]);
            Assert.AreEqual(0, U.Call(builder, "MaxCraftable", (object)null));
            Assert.IsTrue((bool)U.Call(builder, "IsUnlocked", (object)null));

            U.Call(builder, "RequestCraft", 0);
            U.Call(builder, "RequestCraft", 0, 99);
            U.Call(builder, "RequestLoadTurret", 1);
            U.Call(builder, "RequestLoadTurret", -1);
            U.Call(builder, "RequestToggleGate", 1);
            U.Call(builder, "RequestToggleGate", -1);
            U.Call(builder, "RequestSleep", 1);
            U.Call(builder, "RequestSleep", -1);
            object structure = Activator.CreateInstance(U.GameType("ZimboStructureNet"));
            U.Call(builder, "BroadcastStructure", structure, false);
            U.Call(builder, "BroadcastTurretShot", Vector3.zero, Vector3.forward);
            U.Call(builder, "Update");

            U.Call(builder, "SetBuildMode", true);
            Assert.IsTrue((bool)U.Get(builder, "BuildMode"));
            Assert.IsFalse((bool)U.Get(builderType, "LocalBuildModeActive"),
                "A non-owner cannot publish the local build-mode input lock.");
            U.Call(builder, "SetBuildMode", false);
            Assert.IsFalse((bool)U.Get(builder, "BuildMode"));

            U.Set(storeType, "<Instance>k__BackingField", null);
            U.Set(storeType, "applicationQuitting", true);
            U.Call(builder, "UpdateBuildMode");

            U.Set(store, "catalog", catalog);
            U.Set(builder, "selectedPiece", -1);
            U.Call(builder, "UpdateGhost", store, Vector3.zero);
            Assert.IsFalse((bool)U.Get(builder, "GhostValid"),
                "A missing build-catalog piece cannot produce a valid ghost.");

            object[] pointArgs = { Vector3.one };
            Assert.IsFalse((bool)U.FindMethod(builderType, "TryGetMouseGround", 1)
                .Invoke(builder, pointArgs));
            Assert.AreEqual(Vector3.zero, pointArgs[0]);

            U.Set(builderType, "<Local>k__BackingField", builder);
            U.Set(builderType, "<LocalBuildModeActive>k__BackingField", true);
            U.Set(builder, "buildMode", true);
            U.Call(builder, "OnNetworkDespawn");
            Assert.IsNull(U.Get(builderType, "Local"));
            Assert.IsFalse((bool)U.Get(builderType, "LocalBuildModeActive"));
            Assert.IsFalse((bool)U.Get(builder, "BuildMode"));
        }
        finally
        {
            UnityEngine.Object.DestroyImmediate(root);
            UnityEngine.Object.DestroyImmediate(storeRoot);
            UnityEngine.Object.DestroyImmediate(catalog);
            U.Set(builderType, "<Local>k__BackingField", previousLocal);
            U.Set(builderType, "<LocalBuildModeActive>k__BackingField", previousBuildMode);
            U.Set(storeType, "<Instance>k__BackingField", previousStore);
            U.Set(storeType, "applicationQuitting", previousQuitting);
        }
    }

    [Test]
    public void CORE05_OnlinePlayerMotor_GuardsUnspawnedMovementAndRestoresController()
    {
        Type motorType = U.GameType("ZimboOnlinePlayerMotor");
        GameObject root = new GameObject("Unspawned online player motor coverage");
        root.SetActive(false);
        root.AddComponent<NetworkObject>();
        CharacterController controller = root.AddComponent<CharacterController>();
        Component motor = root.AddComponent(motorType);
        try
        {
            root.transform.position = new Vector3(10f, 0f, 0f);
            root.SetActive(true);

            U.Call(motor, "OnNetworkSpawn");
            Assert.AreEqual(Vector3.zero, root.transform.position,
                "A client initializes from the authoritative replicated position.");
            Assert.IsFalse(controller.enabled,
                "An unspawned client cannot locally drive collision movement.");

            U.Set(motor, "currentServerInput", Vector2.right);
            Vector3 beforeFixedStep = root.transform.position;
            U.Call(motor, "FixedUpdate");
            Assert.AreEqual(beforeFixedStep, root.transform.position,
                "An unspawned client does not run the server movement step.");

            root.transform.position = new Vector3(10f, 0f, 0f);
            U.Call(motor, "ApplyServerPosition");
            Assert.Less(root.transform.position.x, 10f,
                "Client interpolation moves toward the replicated server position.");
            Assert.Greater(root.transform.position.x, 0f,
                "Interpolation approaches the target smoothly instead of snapping.");

            U.Set(motor, "nextClientSendAt", Time.time + 10f);
            U.Call(motor, "SendLocalInput");
            Assert.Greater((float)U.Get(motor, "nextClientSendAt"), Time.time,
                "Client input sending respects its rate limit.");

            U.Call(motor, "OnNetworkDespawn");
            Assert.IsTrue(controller.enabled,
                "Despawn restores the controller for subsequent offline use.");
            Assert.AreEqual(Vector2.zero, U.Get(motor, "currentServerInput"));
        }
        finally
        {
            UnityEngine.Object.DestroyImmediate(root);
        }
    }

    [Test]
    public void CORE05_OnlineWeaponCombat_CoversAimFacingSpreadAndReloadHelpers()
    {
        Type type = U.GameType("ZimboOnlineWeaponCombat");
        object Static(string method, params object[] args) =>
            type.GetMethod(method, BindingFlags.Static | BindingFlags.NonPublic).Invoke(null, args);

        var root = new GameObject("Unequipped server combat guard");
        root.SetActive(false);
        try
        {
            Component combat = root.AddComponent(type);
            Assert.IsNull(U.Call(combat, "GetServerEquippedWeapon"),
                "Combat without a network equipment bridge cannot resolve a server weapon.");
            Component bridge = root.AddComponent(U.GameType("ZimboOnlineEquipmentBridge"));
            U.Set(combat, "equipmentBridge", bridge);
            Assert.IsNull(U.Call(combat, "GetServerEquippedWeapon"),
                "An unequipped network state must not select an authoritative weapon.");
        }
        finally
        {
            UnityEngine.Object.DestroyImmediate(root);
        }

        Assert.AreEqual(Vector3.right, Static("GetSpreadDirection", Vector3.right, 0f, new System.Random(3)));
        Vector3 spread = (Vector3)Static("GetSpreadDirection", Vector3.forward, 8f, new System.Random(17));
        Assert.AreEqual(1f, spread.magnitude, 0.001f);
        Assert.AreEqual(0f, spread.y);
        Assert.AreEqual("Right", Static("GetFacingText", Static("GetFacingCode", "Right")));
        Assert.AreEqual("Up", Static("GetFacingText", Static("GetFacingCode", "Up")));
        Assert.AreEqual("Left", Static("GetFacingText", Static("GetFacingCode", "Left")));
        Assert.AreEqual("Down", Static("GetFacingText", Static("GetFacingCode", "diagonal")));
        Assert.AreEqual("Down", Static("GetFacingText", 99));
        Assert.IsTrue((bool)Static("IsFinite", new Vector3(1f, -2f, 0f)));
        Assert.IsFalse((bool)Static("IsFinite", new Vector3(float.NaN, 0f, 0f)));
        Assert.IsFalse((bool)Static("IsFinite", new Vector3(0f, float.PositiveInfinity, 0f)));
        Assert.IsFalse((bool)Static("IsFinite", new Vector3(0f, 0f, float.NegativeInfinity)));

        Type stageType = type.GetNestedType("ReloadStage", BindingFlags.NonPublic);
        foreach (string stage in new[] { "ShotgunInsert", "RackAfterReload", "RackAfterShot" })
            Assert.IsTrue((bool)Static("IsShotgunSoundStage", Enum.Parse(stageType, stage)), stage);
        foreach (string stage in Enum.GetNames(stageType).Where(name =>
                     name != "ShotgunInsert" && name != "RackAfterReload" && name != "RackAfterShot"))
            Assert.IsFalse((bool)Static("IsShotgunSoundStage", Enum.Parse(stageType, stage)), stage);
    }

    [UnityTest]
    public System.Collections.IEnumerator CORE05_OnlineWeaponCombat_SpawnsRealServerProjectilesAndHonorsToggle()
    {
        yield return U.LoadWorldTime();
        GameObject player = U.LocalPlayerGameObject();
        Component combat = player.GetComponent(U.GameType("ZimboOnlineWeaponCombat"));
        Type projectileType = U.GameType("ZimboProjectile");
        Assert.IsNotNull(combat);
        Assert.IsNotNull(U.Get(combat, "akProjectilePrefab"),
            "The Host player prefab must reference its real AK projectile.");

        MethodInfo findProjectiles = typeof(UnityEngine.Object).GetMethods(BindingFlags.Public | BindingFlags.Static)
            .First(method => method.Name == "FindObjectsByType" && method.IsGenericMethodDefinition &&
                             method.GetParameters().Length == 2)
            .MakeGenericMethod(projectileType);
        object[] findArgs =
        {
            Enum.Parse(U.GameType("UnityEngine.FindObjectsInactive"), "Include"),
            Enum.Parse(U.GameType("UnityEngine.FindObjectsSortMode"), "None")
        };

        HashSet<int> before = new HashSet<int>();
        foreach (Component projectile in (Array)findProjectiles.Invoke(null, findArgs))
            if (projectile) before.Add(projectile.GetInstanceID());

        ScriptableObject weapon = ScriptableObject.CreateInstance(U.GameType("WeaponData"));
        U.Set(weapon, "weaponName", "Coverage Rifle");
        U.Set(weapon, "weaponType", "Rifle");
        U.Set(weapon, "projectilesPerShot", 3);
        U.Set(weapon, "projectileDamage", 8f);
        U.Set(weapon, "projectileRange", 20f);
        U.Set(weapon, "spreadAngle", 4f);
        U.Set(weapon, "knockbackForce", 2f);

        try
        {
            U.Set(combat, "enableAKProjectiles", false);
            U.Call(combat, "SpawnServerProjectiles", weapon, player.transform.position, Vector3.right, 17);
            Assert.AreEqual(before.Count, ((Array)findProjectiles.Invoke(null, findArgs)).Length,
                "A disabled projectile type should spawn no server bullets.");

            U.Set(combat, "enableAKProjectiles", true);
            U.Call(combat, "SpawnServerProjectiles", weapon, player.transform.position, Vector3.right, 17);
            List<Component> spawned = new List<Component>();
            foreach (Component projectile in (Array)findProjectiles.Invoke(null, findArgs))
                if (projectile && !before.Contains(projectile.GetInstanceID()) &&
                    projectile.gameObject.name.EndsWith("(Clone)"))
                    spawned.Add(projectile);
            Assert.AreEqual(3, spawned.Count, "Server Fire must create the weapon's configured projectile count.");
        }
        finally
        {
            foreach (Component projectile in (Array)findProjectiles.Invoke(null, findArgs))
                if (projectile && !before.Contains(projectile.GetInstanceID()))
                    UnityEngine.Object.DestroyImmediate(projectile.gameObject);
            UnityEngine.Object.DestroyImmediate(weapon);
        }
    }

    [Test]
    public void CORE05_OnlineWeaponCombat_RoundTripsAndClampsSavedMagazines()
    {
        Type type = U.GameType("ZimboOnlineWeaponCombat");
        Type savedType = U.GameType("ZimboSavedMagazine");
        GameObject root = new GameObject("Saved magazine coverage");
        ScriptableObject weapon = ScriptableObject.CreateInstance(U.GameType("WeaponData"));
        try
        {
            weapon.name = "Coverage rifle";
            U.Set(weapon, "magazineSize", 10);
            Component combat = root.AddComponent(type);

            U.Call(combat, "SetAmmo", weapon, 7);
            IList output = (IList)Activator.CreateInstance(typeof(List<>).MakeGenericType(savedType));
            U.Call(combat, "ExportAmmoServer", output);
            Assert.AreEqual(1, output.Count);
            Assert.AreEqual("Coverage rifle", U.Get(output[0], "weapon"));
            Assert.AreEqual(7, U.Get(output[0], "ammo"));
            U.FindMethod(type, "ExportAmmoServer", 1).Invoke(combat, new object[] { null });

            IList saved = U.CreateList(savedType);
            object negative = Activator.CreateInstance(savedType);
            U.Set(negative, "weapon", "Coverage rifle");
            U.Set(negative, "ammo", -4);
            saved.Add(negative);
            saved.Add(null);
            object empty = Activator.CreateInstance(savedType);
            U.Set(empty, "weapon", "");
            saved.Add(empty);
            U.Call(combat, "ImportAmmoServer", saved);
            Assert.AreEqual(0, U.Call(combat, "GetAmmo", weapon));

            U.FindMethod(type, "ImportAmmoServer", 1).Invoke(combat, new object[] { null });
            Assert.AreEqual(10, U.Call(combat, "InitialAmmo", weapon));
            U.Call(combat, "SetAmmo", weapon, 99);
            Assert.AreEqual(10, U.Call(combat, "GetAmmo", weapon));

            IList reload = U.CreateList(savedType);
            object full = Activator.CreateInstance(savedType);
            U.Set(full, "weapon", "Coverage rifle");
            U.Set(full, "ammo", 44);
            reload.Add(full);
            U.Call(combat, "ImportAmmoServer", reload);
            Assert.AreEqual(10, U.Call(combat, "GetAmmo", weapon));
        }
        finally
        {
            UnityEngine.Object.DestroyImmediate(weapon);
            UnityEngine.Object.DestroyImmediate(root);
        }
    }

    [Test]
    public void CORE05_NetcodeBootstrap_ReportsMissingManagerAndTransport()
    {
        Type bootstrapType = U.GameType("ZimboNetcodeBootstrap");
        Type managerType = U.GameType("Unity.Netcode.NetworkManager");
        GameObject missingManagerRoot = new GameObject("Bootstrap missing manager");
        missingManagerRoot.SetActive(false);
        GameObject missingTransportRoot = new GameObject("Bootstrap missing transport");
        missingTransportRoot.SetActive(false);
        try
        {
            Component missingManager = missingManagerRoot.AddComponent(bootstrapType);
            LogAssert.Expect(LogType.Error, "[Zimbo Netcode] Thiếu NetworkManager.");
            Assert.IsFalse((bool)U.Call(missingManager, "ValidateComponents"));
            Assert.AreEqual("Thiếu NetworkManager.", U.Get(missingManager, "status"));

            Component manager = missingTransportRoot.AddComponent(managerType);
            Component missingTransport = missingTransportRoot.AddComponent(bootstrapType);
            U.Set(missingTransport, "networkManager", manager);
            LogAssert.Expect(LogType.Error, "[Zimbo Netcode] Thiếu Unity Transport.");
            Assert.IsFalse((bool)U.Call(missingTransport, "ValidateComponents"));
            Assert.AreEqual("Thiếu Unity Transport.", U.Get(missingTransport, "status"));
        }
        finally
        {
            UnityEngine.Object.DestroyImmediate(missingManagerRoot);
            UnityEngine.Object.DestroyImmediate(missingTransportRoot);
        }
    }

    [Test]
    public void CORE05_NetcodeBootstrap_ValidatesPortAndNormalizesInspectorValues()
    {
        Type bootstrapType = U.GameType("ZimboNetcodeBootstrap");
        GameObject root = new GameObject("Bootstrap value validation");
        root.SetActive(false);
        try
        {
            Component bootstrap = root.AddComponent(bootstrapType);
            U.Set(bootstrap, "portInput", "0");
            object[] args = { null };
            Assert.IsFalse((bool)U.FindMethod(bootstrapType, "TryGetPort", 1).Invoke(bootstrap, args));
            Assert.AreEqual((ushort)0, args[0]);
            Assert.AreEqual("Port không hợp lệ.", U.Get(bootstrap, "status"));

            U.Set(bootstrap, "portInput", "65535");
            args[0] = null;
            Assert.IsTrue((bool)U.FindMethod(bootstrapType, "TryGetPort", 1).Invoke(bootstrap, args));
            Assert.AreEqual((ushort)65535, args[0]);

            U.Set(bootstrap, "port", (ushort)0);
            U.Set(bootstrap, "serverAddress", " ");
            U.Set(bootstrap, "serverListenAddress", null);
            U.Set(bootstrap, "clientTestProfile", "");
            U.Set(bootstrap, "reconnectDelaySeconds", -1f);
            U.Set(bootstrap, "maxReconnectAttempts", 0);
            U.Set(bootstrap, "serverWorldId", null);
            U.Call(bootstrap, "OnValidate");
            Assert.AreEqual((ushort)7777, U.Get(bootstrap, "port"));
            Assert.AreEqual("127.0.0.1", U.Get(bootstrap, "serverAddress"));
            Assert.AreEqual("0.0.0.0", U.Get(bootstrap, "serverListenAddress"));
            Assert.AreEqual("client-1", U.Get(bootstrap, "clientTestProfile"));
            Assert.AreEqual(0.1f, U.Get(bootstrap, "reconnectDelaySeconds"));
            Assert.AreEqual(1, U.Get(bootstrap, "maxReconnectAttempts"));
            Assert.AreEqual(string.Empty, U.Get(bootstrap, "serverWorldId"));
        }
        finally
        {
            UnityEngine.Object.DestroyImmediate(root);
        }
    }

    [Test]
    public void CORE05_NetcodeBootstrap_MenuApisRejectInvalidConnectionInput()
    {
        Type bootstrapType = U.GameType("ZimboNetcodeBootstrap");
        Type managerType = U.GameType("Unity.Netcode.NetworkManager");
        Type transportType = U.GameType("Unity.Netcode.Transports.UTP.UnityTransport");
        Type configType = U.GameType("Unity.Netcode.NetworkConfig");
        Type saveType = U.GameType("ZimboWorldSaveSystem");
        GameObject root = new GameObject("Bootstrap invalid menu input coverage");
        root.SetActive(false);
        PropertyInfo activeProfile = bootstrapType.GetProperty("ActiveClientProfile");
        MethodInfo setProfile = activeProfile.GetSetMethod(true);
        string originalProfile = (string)activeProfile.GetValue(null);
        PropertyInfo saveInstance = saveType.GetProperty("Instance");
        MethodInfo setSaveInstance = saveInstance.GetSetMethod(true);
        object originalSave = saveInstance.GetValue(null);

        try
        {
            setSaveInstance.Invoke(null, new object[] { null });
            Component manager = root.AddComponent(managerType);
            Component transport = root.AddComponent(transportType);
            object config = Activator.CreateInstance(configType);
            U.Set(manager, "NetworkConfig", config);
            U.Set(config, "NetworkTransport", transport);

            Component bootstrap = root.AddComponent(bootstrapType);
            U.Set(bootstrap, "networkManager", manager);
            U.Set(bootstrap, "transport", transport);

            Assert.IsFalse((bool)U.Call(bootstrap, "StartClientFromMenu",
                "127.0.0.1", "0", "valid-profile"));
            Assert.AreEqual("Port không hợp lệ.", U.Get(bootstrap, "status"));

            Assert.IsFalse((bool)U.Call(bootstrap, "StartClientFromMenu",
                "  ", "7777", "valid-profile"));
            Assert.AreEqual("Chưa nhập IP Server.", U.Get(bootstrap, "status"));

            Assert.IsFalse((bool)U.Call(bootstrap, "StartClientFromMenu",
                "127.0.0.1", "7777", "invalid profile"));
            StringAssert.Contains("Hồ sơ chỉ dùng chữ", (string)U.Get(bootstrap, "status"));

            var hostTask = U.Call(bootstrap, "StartHostFromMenuAsync",
                "", null, "invalid profile", false, 2, (ushort)7777)
                as System.Threading.Tasks.Task;
            Assert.IsNotNull(hostTask);
            Assert.IsTrue(hostTask.IsCompleted,
                "Invalid profile should be rejected before any network await.");
            object hostResult = hostTask.GetType().GetProperty("Result").GetValue(hostTask);
            Assert.IsFalse((bool)U.Get(hostResult, "success"));
            Assert.AreEqual("Invalid player name.", U.Get(bootstrap, "LastMenuError"));

            var joinTask = U.Call(bootstrap, "JoinWithCodeFromMenuAsync",
                "unused", "invalid profile") as System.Threading.Tasks.Task<bool>;
            Assert.IsNotNull(joinTask);
            Assert.IsTrue(joinTask.IsCompleted,
                "Invalid profile should be rejected before contacting Relay.");
            Assert.IsFalse(joinTask.Result);
            Assert.AreEqual("Invalid player name.", U.Get(bootstrap, "LastMenuError"));

            joinTask = U.Call(bootstrap, "JoinWithCodeFromMenuAsync",
                "short", "valid-profile") as System.Threading.Tasks.Task<bool>;
            Assert.IsTrue(joinTask.IsCompleted);
            Assert.IsFalse(joinTask.Result);
            Assert.AreEqual("Please enter a valid join code.", U.Get(bootstrap, "LastMenuError"));

            var createWorldTask = U.Call(bootstrap, "StartHostFromMenuAsync",
                "", "Coverage World", "coverage-host", false, 1, (ushort)7777)
                as System.Threading.Tasks.Task;
            Assert.IsTrue(createWorldTask.IsCompleted);
            object createWorldResult = createWorldTask.GetType().GetProperty("Result").GetValue(createWorldTask);
            Assert.IsFalse((bool)U.Get(createWorldResult, "success"));
            Assert.AreEqual("Could not create the new world.", U.Get(createWorldResult, "error"));

            LogAssert.Expect(LogType.Error,
                "[Zimbo Netcode] Không thể chạy Server: World Save System không hoạt động.");
            var missingSaveTask = U.Call(bootstrap, "StartHostFromMenuAsync",
                "missing-world", null, "coverage-host", false, 1, (ushort)7777)
                as System.Threading.Tasks.Task;
            Assert.IsTrue(missingSaveTask.IsCompleted);
            object missingSaveResult = missingSaveTask.GetType().GetProperty("Result")
                .GetValue(missingSaveTask);
            Assert.IsFalse((bool)U.Get(missingSaveResult, "success"));
            Assert.AreEqual("Could not load the world save.",
                U.Get(missingSaveResult, "error"));

            U.Set(bootstrap, "portInput", "7777");
            LogAssert.Expect(LogType.Error,
                "[Zimbo Netcode] Không thể chạy Server: World Save System không hoạt động.");
            Assert.IsFalse((bool)U.Call(bootstrap, "StartDedicatedServer"));

            U.Set(config, "NetworkTransport", null);
            LogAssert.Expect(LogType.Error,
                "[Zimbo Netcode] Chưa gán Unity Transport vào NetworkManager.");
            Assert.IsFalse((bool)U.Call(bootstrap, "ValidateComponents"));
        }
        finally
        {
            setProfile.Invoke(null, new object[] { originalProfile });
            setSaveInstance.Invoke(null, new[] { originalSave });
            UnityEngine.Object.DestroyImmediate(root);
        }
    }

    [Test]
    public void CORE05_NetcodeBootstrap_ReconnectCallbacksAndRetryLimit()
    {
        Type bootstrapType = U.GameType("ZimboNetcodeBootstrap");
        Type managerType = U.GameType("Unity.Netcode.NetworkManager");
        Type transportType = U.GameType("Unity.Netcode.Transports.UTP.UnityTransport");
        Type configType = U.GameType("Unity.Netcode.NetworkConfig");
        GameObject root = new GameObject("Bootstrap reconnect coverage");
        root.SetActive(false);

        try
        {
            Component manager = root.AddComponent(managerType);
            Component transport = root.AddComponent(transportType);
            object config = Activator.CreateInstance(configType);
            U.Set(manager, "NetworkConfig", config);
            U.Set(config, "NetworkTransport", transport);

            Component bootstrap = root.AddComponent(bootstrapType);
            U.Set(bootstrap, "networkManager", manager);
            U.Set(bootstrap, "transport", transport);

            U.Set(bootstrap, "wantsClientConnection", true);
            U.Call(bootstrap, "OnClientConnected", (ulong)1);
            U.Call(bootstrap, "OnClientConnected", (ulong)0);
            Assert.IsTrue((bool)U.Get(bootstrap, "wantsClientConnection"));
            Assert.IsFalse((bool)U.Get(bootstrap, "reconnectPending"));
            StringAssert.Contains("Đã kết nối Server", (string)U.Get(bootstrap, "status"));

            U.Set(bootstrap, "wantsClientConnection", false);
            U.Call(bootstrap, "OnClientDisconnected", (ulong)0);
            Assert.AreEqual("Đã ngắt kết nối.", U.Get(bootstrap, "status"));

            U.Set(bootstrap, "wantsClientConnection", true);
            U.Set(bootstrap, "autoReconnect", false);
            LogAssert.Expect(LogType.Warning, "[Zimbo Netcode] Mất kết nối tới Server.");
            U.Call(bootstrap, "OnClientDisconnected", (ulong)0);
            Assert.IsFalse((bool)U.Get(bootstrap, "wantsClientConnection"));
            Assert.IsFalse((bool)U.Get(bootstrap, "reconnectPending"));

            U.Set(bootstrap, "wantsClientConnection", true);
            U.Set(bootstrap, "autoReconnect", true);
            U.Set(bootstrap, "reconnectDelaySeconds", 0.1f);
            LogAssert.Expect(LogType.Warning, "[Zimbo Netcode] Mất kết nối tới Server.");
            U.Call(bootstrap, "OnClientDisconnected", (ulong)0);
            Assert.IsTrue((bool)U.Get(bootstrap, "reconnectPending"));
            Assert.IsTrue((bool)U.Get(bootstrap, "IsReconnectPending"));

            // A scheduled reconnect must wait for its unscaled-time deadline.
            U.Set(bootstrap, "reconnectAttempts", 0);
            U.Set(bootstrap, "nextReconnectTime", Time.unscaledTime + 60f);
            U.Call(bootstrap, "Update");
            Assert.IsTrue((bool)U.Get(bootstrap, "reconnectPending"));
            Assert.AreEqual(0, U.Get(bootstrap, "reconnectAttempts"));

            U.Set(bootstrap, "reconnectAttempts", U.Get(bootstrap, "maxReconnectAttempts"));
            U.Set(bootstrap, "nextReconnectTime", Time.unscaledTime - 1f);
            LogAssert.Expect(LogType.Warning,
                "[Zimbo Netcode] Kết nối lại thất bại. Có thể kết nối thủ công.");
            U.Call(bootstrap, "Update");
            Assert.IsFalse((bool)U.Get(bootstrap, "reconnectPending"));
            Assert.IsFalse((bool)U.Get(bootstrap, "wantsClientConnection"));
        }
        finally
        {
            UnityEngine.Object.DestroyImmediate(root);
        }
    }

    [Test]
    public void CORE05_PauseMenu_ReportsOfflineWithoutBootstrap()
    {
        Type pauseType = U.GameType("ZimboPauseMenu");
        GameObject root = new GameObject("Pause menu offline coverage");
        root.SetActive(false);
        try
        {
            Component pause = root.AddComponent(pauseType);
            object state = U.Call(pause, "GetNetState");
            Assert.AreEqual("Offline", state.ToString());
        }
        finally
        {
            UnityEngine.Object.DestroyImmediate(root);
        }
    }

    [UnityTest]
    public System.Collections.IEnumerator CORE05_PauseMenu_ExecuteLaunchShowsMissingBootstrapNotice()
    {
        yield return U.LoadWorldTime();
        Type menuType = U.GameType("ZimboPauseMenu");
        Component menu = UnityEngine.Object.FindFirstObjectByType(menuType) as Component;
        Assert.IsNotNull(menu);
        object originalBootstrap = U.Get(menu, "bootstrap");
        Type requestType = U.GameType("ZimboMenuLaunchRequest");
        Type modeType = U.GameType("ZimboMenuLaunchMode");
        object request = Activator.CreateInstance(requestType);
        U.Set(request, "mode", Enum.Parse(modeType, "HostWorld"));

        try
        {
            U.Set(menu, "bootstrap", null);
            U.Set(menu, "launchStarted", false);
            U.Call(menu, "ExecuteLaunch", request);

            Assert.IsTrue((bool)U.Get(menu, "launchStarted"));
            Assert.IsTrue((bool)U.Get(menu, "noticeOpen"));
            Component dialog = U.Get(menu, "dialog") as Component;
            Assert.IsTrue((bool)U.Get(dialog, "IsOpen"));
            Assert.AreEqual("Error", U.Get(U.Get(dialog, "titleText"), "text"));
            StringAssert.Contains("ZimboNetcodeBootstrap is missing",
                (string)U.Get(U.Get(dialog, "messageText"), "text"));
        }
        finally
        {
            U.Set(menu, "bootstrap", originalBootstrap);
            U.Call(menu, "HideAll");
        }
    }

    [Test]
    public void CORE05_CraftingHUD_BuildsCraftRowsAndWorldBar()
    {
        Type builderType = U.GameType("ZimboMenuUIBuilder");
        Type hudType = U.GameType("ZimboCraftingHUD");
        GameObject canvasObject = new GameObject("Crafting HUD coverage canvas", typeof(RectTransform));
        object builder = Activator.CreateInstance(builderType, new object[] { null });
        ScriptableObject style = U.Get(builder, "Style") as ScriptableObject;
        try
        {
            Component hud = U.Call(hudType, "Build", builder,
                canvasObject.transform as RectTransform) as Component;
            Assert.IsNotNull(hud);
            Assert.AreEqual("CraftingHUD", hud.gameObject.name);
            Assert.AreEqual(12, ((Array)U.Get(hud, "rows")).Length);
            Assert.AreEqual(12, ((Array)U.Get(hud, "craftButtons")).Length);
            Assert.AreEqual(0f, U.Get(U.Get(hud, "panel"), "alpha"));
            Assert.AreEqual(0f, U.Get(U.Get(hud, "buildBar"), "alpha"));
            Assert.AreEqual(0f, U.Get(U.Get(hud, "toastText"), "alpha"));

            U.Call(hud, "OnFeedback", true, "Crafted item.");
            Assert.AreEqual("Crafted item.", U.Get(U.Get(hud, "toastText"), "text"));
            Assert.AreEqual(1.6f, U.Get(hud, "toastTimer"));
            U.Call(hud, "OnFeedback", false, "Missing materials.");
            Assert.AreEqual("Missing materials.", U.Get(U.Get(hud, "toastText"), "text"));

            U.Call(hud, "SetOpen", true);
            Assert.IsTrue((bool)U.Get(U.GameType("ZimboInputBindings"), "GameplayInputBlocked"));
            U.Call(hud, "SetOpen", false);
            Assert.IsFalse((bool)U.Get(U.GameType("ZimboInputBindings"), "GameplayInputBlocked"));

            U.Call(hud, "Update");
            Assert.IsFalse((bool)U.Get(hud, "open"),
                "The HUD must remain closed when no local builder is bound.");
        }
        finally
        {
            UnityEngine.Object.DestroyImmediate(canvasObject);
            if (style)
                UnityEngine.Object.DestroyImmediate(style);
        }
    }

    [Test]
    public void CORE05_ChatUI_BuildsTypingStateAndMessageStyles()
    {
        Type builderType = U.GameType("ZimboMenuUIBuilder");
        Type chatType = U.GameType("ZimboChatUI");
        Type kindType = U.GameType("ZimboChatKind");
        GameObject canvasObject = new GameObject("Chat UI coverage canvas", typeof(RectTransform));
        object builder = Activator.CreateInstance(builderType, new object[] { null });
        ScriptableObject style = U.Get(builder, "Style") as ScriptableObject;
        try
        {
            Component chat = U.Call(chatType, "Build", builder,
                canvasObject.transform as RectTransform) as Component;
            Assert.IsNotNull(chat);
            Assert.AreEqual("ChatUI", chat.gameObject.name);

            U.Call(chat, "SetTyping", true);
            Assert.IsTrue((bool)U.Get(chat, "IsTyping"));
            Assert.IsTrue((bool)U.Get(U.Get(chat, "inputGroup"), "interactable"));
            Assert.IsTrue((bool)U.Get(U.Get(chat, "inputGroup"), "blocksRaycasts"));
            Assert.IsTrue((bool)U.Get(chatType, "BlocksPause"));

            U.Call(chat, "SetTyping", false);
            Assert.IsFalse((bool)U.Get(chat, "IsTyping"));
            Assert.IsFalse((bool)U.Get(U.Get(chat, "inputGroup"), "interactable"));
            Assert.IsTrue((bool)U.Get(chatType, "BlocksPause"),
                "Closing chat blocks Pause for the current frame.");

            foreach (string kind in Enum.GetNames(kindType))
            {
                Assert.IsInstanceOf<Color>(U.Call(chat, "KindColor", Enum.Parse(kindType, kind)));
                Assert.IsInstanceOf<string>(U.Call(chatType, "KindIcon", Enum.Parse(kindType, kind)));
            }
            Assert.AreEqual(U.Get(chat, "joinColor"), U.Call(chat, "KindColor", Enum.Parse(kindType, "Join")));
            Assert.AreEqual(U.Call(chatType, "NameColor", ulong.MaxValue),
                U.Call(chatType, "NameColor", ulong.MaxValue - 8));

            U.Call(chat, "Redraw");
            U.Call(chat, "Update");
            Assert.IsFalse((bool)U.Get(U.Get(chat, "logText"), "enabled"),
                "The chat log stays hidden outside a world session.");
        }
        finally
        {
            UnityEngine.Object.DestroyImmediate(canvasObject);
            if (style)
                UnityEngine.Object.DestroyImmediate(style);
        }
    }

    [Test]
    public void CORE05_CraftingStationUI_BuildsRecipeGridAndOpenCloseState()
    {
        Type builderType = U.GameType("ZimboMenuUIBuilder");
        Type stationType = U.GameType("ZimboCraftingStationUI");
        GameObject canvasObject = new GameObject("Crafting station UI coverage canvas", typeof(RectTransform));
        object builder = Activator.CreateInstance(builderType, new object[] { null });
        ScriptableObject style = U.Get(builder, "Style") as ScriptableObject;
        try
        {
            Component ui = U.Call(stationType, "Build", builder,
                canvasObject.transform as RectTransform) as Component;
            Assert.IsNotNull(ui);
            Assert.AreEqual("CraftingStationUI", ui.gameObject.name);
            Assert.AreEqual(24, ((Array)U.Get(ui, "recipeButtons")).Length);
            Assert.AreEqual(9, ((Array)U.Get(ui, "gridIcons")).Length);
            Assert.AreEqual(0f, U.Get(U.Get(ui, "panel"), "alpha"));

            RectTransform panel = ((Component)U.Get(ui, "panel")).transform as RectTransform;
            panel.sizeDelta = new Vector2(panel.sizeDelta.x, 600f);
            RectTransform title = U.Get(U.Get(ui, "titleText"), "rectTransform") as RectTransform;
            title.anchoredPosition = new Vector2(title.anchoredPosition.x, -10f);
            RectTransform hint = U.Get(U.Get(ui, "hintText"), "rectTransform") as RectTransform;
            hint.sizeDelta = new Vector2(hint.sizeDelta.x, 10f);
            hint.anchoredPosition = new Vector2(hint.anchoredPosition.x, 0f);
            object resultName = U.Get(ui, "resultName");
            resultName.GetType().GetProperty("fontSize").SetValue(resultName, 10f);
            U.Call(ui, "ApplyReadableLayout");
            Assert.AreEqual(840f, panel.sizeDelta.y);
            Assert.AreEqual(-82f, title.anchoredPosition.y);
            Assert.AreEqual(46f, hint.anchoredPosition.y);
            Assert.AreEqual(28f, U.Get(resultName, "fontSize"));

            U.Call(ui, "OpenHand");
            Assert.IsTrue((bool)U.Get(ui, "IsOpen"));
            Assert.IsTrue((bool)U.Get(U.GameType("ZimboInputBindings"), "GameplayInputBlocked"));
            Assert.IsFalse((bool)U.Call(stationType, "ShiftHeld"));
            U.Call(ui, "Close");
            Assert.IsTrue((bool)U.Get(ui, "ClosedThisFrame"));
            Assert.IsFalse((bool)U.Get(U.GameType("ZimboInputBindings"), "GameplayInputBlocked"));
            U.Call(ui, "Update");
            U.Call(ui, "LateUpdate");
        }
        finally
        {
            UnityEngine.Object.DestroyImmediate(canvasObject);
            if (style)
                UnityEngine.Object.DestroyImmediate(style);
        }
    }

    [UnityTest]
    public System.Collections.IEnumerator CORE05_PauseMenu_HostPauseSaveInviteAndPendingNotice()
    {
        yield return U.LoadWorldTime();

        Type menuType = U.GameType("ZimboPauseMenu");
        Component menu = UnityEngine.Object.FindFirstObjectByType(menuType) as Component;
        Assert.IsNotNull(menu, "The gameplay scene should have its pause menu prefab.");

        U.Call(menu, "ShowPause", true);
        GameObject pauseScreen = U.Get(menu, "pauseScreen") as GameObject;
        GameObject inviteButton = U.Get(menu, "inviteButton") is Button invite
            ? invite.gameObject
            : null;
        GameObject saveButton = U.Get(menu, "saveButton") is Button save
            ? save.gameObject
            : null;
        Assert.IsTrue(pauseScreen && pauseScreen.activeSelf);
        Assert.IsTrue(inviteButton && inviteButton.activeSelf,
            "The Host can invite friends to a LAN world by direct address.");
        Assert.IsTrue(saveButton && saveButton.activeSelf,
            "The Host can save the world from the pause menu.");

        U.Call(menu, "OnSaveClicked");
        StringAssert.Contains("World saved at", (string)U.Get(U.Get(menu, "pauseStatusText"), "text"));

        U.Call(menu, "OnInviteClicked");
        Component dialog = U.Get(menu, "dialog") as Component;
        Assert.IsTrue((bool)U.Get(dialog, "IsOpen"), "LAN invite should display a direct-connect address.");

        U.Call(menu, "HideAll");
        U.Set(menu, "pendingInfoTitle", "Coverage notice");
        U.Set(menu, "pendingInfoMessage", "Relay fell back to LAN.");
        U.Call(menu, "ShowPendingInfo");
        Assert.IsTrue((bool)U.Get(dialog, "IsOpen"));
        Assert.IsNull(U.Get(menu, "pendingInfoMessage"), "A notice should only be consumed once.");
        U.Call(menu, "HideAll");

        Type netStateType = menuType.GetNestedType("NetState", BindingFlags.NonPublic);
        Type launchModeType = U.GameType("ZimboMenuLaunchMode");
        U.Set(menu, "launchedFromMenu", true);
        U.Set(menu, "launchStarted", true);
        U.Set(menu, "sawInGame", true);
        U.Call(menu, "FollowNetwork", Enum.Parse(netStateType, "Connecting"));
        Assert.IsTrue((U.Get(menu, "connectingScreen") as GameObject).activeSelf,
            "An established session should show its reconnect screen while connecting.");

        U.Call(menu, "HideAll");
        U.Set(menu, "offlineTime", 1f);
        U.Set(menu, "disconnectNoticeDelay", 0.1f);
        U.Set(menu, "launchMode", Enum.Parse(launchModeType, "HostWorld"));
        U.Call(menu, "FollowNetwork", Enum.Parse(netStateType, "Offline"));
        Assert.IsTrue((bool)U.Get(dialog, "IsOpen"), "An unexpectedly closed Host world should report its saved state.");

        U.Call(menu, "HideAll");
        U.Set(menu, "sawInGame", false);
        U.Set(menu, "offlineTime", 1f);
        U.Set(menu, "launchMode", Enum.Parse(launchModeType, "JoinCode"));
        U.Call(menu, "FollowNetwork", Enum.Parse(netStateType, "Offline"));
        Assert.IsTrue((bool)U.Get(dialog, "IsOpen"), "A failed join should offer a return to the title screen.");
        U.Call(menu, "HideAll");
    }

    [Test]
    public void CORE05_EnemyMovement_ValidatesTargetSightAndMissingNavMesh()
    {
        Type movementType = U.GameType("ZimboEnemyMovement");
        GameObject enemyRoot = new GameObject("Enemy target and nav coverage");
        enemyRoot.transform.position = new Vector3(40000f, 5f, 40000f);
        enemyRoot.SetActive(false);
        enemyRoot.AddComponent<CharacterController>();
        UnityEngine.AI.NavMeshAgent agent = enemyRoot.AddComponent<UnityEngine.AI.NavMeshAgent>();
        Component movement = enemyRoot.AddComponent(movementType);
        U.Set(movement, "agent", agent);
        GameObject target = new GameObject("Sight target");
        try
        {
            Assert.IsFalse((bool)U.Call(movement, "HasValidTarget"));
            Assert.IsFalse((bool)U.Call(movement, "CheckPlayerVisible", new object[] { null }));
            target.transform.position = enemyRoot.transform.position + Vector3.back * 2f;
            U.Set(movement, "target", target.transform);
            Assert.IsTrue((bool)U.Call(movement, "HasValidTarget"));
            Assert.IsTrue((bool)U.Call(movement, "CheckPlayerVisible", target.transform));

            U.Set(movement, "<LookDirection>k__BackingField", Vector3.zero);
            Assert.IsTrue((bool)U.Call(movement, "CheckPlayerVisible", target.transform),
                "A zero facing vector uses the safe backward fallback.");
            U.Set(movement, "near360DetectionRadius", 0f);
            U.Set(movement, "<LookDirection>k__BackingField", Vector3.right);
            Assert.IsFalse((bool)U.Call(movement, "CheckPlayerVisible", target.transform),
                "A target outside the vision cone must not be visible.");
            U.Set(movement, "<LookDirection>k__BackingField", Vector3.back);

            GameObject blocker = GameObject.CreatePrimitive(PrimitiveType.Cube);
            blocker.transform.position = enemyRoot.transform.position + Vector3.up * 0.8f + Vector3.back;
            Physics.SyncTransforms();
            Assert.IsFalse((bool)U.Call(movement, "CheckPlayerVisible", target.transform),
                "World geometry between Zimbo and target must block sight.");
            UnityEngine.Object.DestroyImmediate(blocker);

            target.transform.position = enemyRoot.transform.position;
            Assert.IsFalse((bool)U.Call(movement, "CheckPlayerVisible", target.transform),
                "A coincident target has no usable line-of-sight direction.");
            target.transform.position = enemyRoot.transform.position + Vector3.back * 10000f;
            Assert.IsFalse((bool)U.Call(movement, "CheckPlayerVisible", target.transform),
                "Targets beyond the configured detection range must not be visible.");

            U.Set(movement, "destinationAttempts", 2);
            object[] args = { enemyRoot.transform.position, 3f, Vector3.zero };
            Assert.IsFalse((bool)U.FindMethod(movementType, "TryFindReachablePoint", 3)
                .Invoke(movement, args), "No NavMesh surface is available at this isolated test coordinate.");
            Assert.AreEqual(enemyRoot.transform.position, args[2]);
        }
        finally
        {
            UnityEngine.Object.DestroyImmediate(target);
            UnityEngine.Object.DestroyImmediate(enemyRoot);
        }
    }

    [Test]
    public void CORE05_InteractionPrompt_BuildsHiddenCanvasAndProjectsSafely()
    {
        Type builderType = U.GameType("ZimboMenuUIBuilder");
        Type promptType = U.GameType("ZimboInteractionPrompt");
        GameObject canvasObject = new GameObject("Interaction prompt coverage canvas", typeof(RectTransform));
        object builder = Activator.CreateInstance(builderType, new object[] { null });
        ScriptableObject style = U.Get(builder, "Style") as ScriptableObject;
        GameObject cameraObject = new GameObject("Interaction prompt camera");
        try
        {
            Component prompt = U.Call(promptType, "Build", builder,
                canvasObject.transform as RectTransform) as Component;
            Assert.IsNotNull(prompt);
            Assert.AreEqual("InteractionPrompt", prompt.gameObject.name);
            GameObject root = ((Component)U.Get(prompt, "root")).gameObject;
            Assert.IsFalse(root.activeSelf);
            Assert.AreEqual(0f, U.Get(U.Get(prompt, "group"), "alpha"));

            Assert.AreEqual("<color=#" + ColorUtility.ToHtmlStringRGB((Color)U.Get(prompt, "highlightColor")) + ">Bat</color>",
                U.Call(prompt, "Highlight", "Bat"));
            U.Call(prompt, "LateUpdate");
            Assert.IsFalse(root.activeSelf, "No local target keeps the prompt hidden.");

            Camera camera = cameraObject.AddComponent<Camera>();
            U.Set(prompt, "cachedCamera", camera);
            object[] args = { Vector3.back, Vector2.one };
            Assert.IsFalse((bool)U.FindMethod(promptType, "TryProject", 2).Invoke(prompt, args),
                "World targets behind the camera must not show an interaction prompt.");

            args = new object[] { Vector3.forward * 10f, Vector2.zero };
            Assert.IsTrue((bool)U.FindMethod(promptType, "TryProject", 2).Invoke(prompt, args));
        }
        finally
        {
            UnityEngine.Object.DestroyImmediate(canvasObject);
            UnityEngine.Object.DestroyImmediate(cameraObject);
            if (style)
                UnityEngine.Object.DestroyImmediate(style);
        }
    }

    [UnityTest]
    public System.Collections.IEnumerator CORE05_VendingUI_BuildsRowsRefreshesStockAndReportsResults()
    {
        yield return U.LoadWorldTime();
        Type builderType = U.GameType("ZimboMenuUIBuilder");
        Type uiType = U.GameType("ZimboVendingMachineUI");
        Type machineType = U.GameType("ZimboVendingMachine");
        GameObject canvasObject = new GameObject("Vending UI coverage canvas", typeof(RectTransform));
        GameObject machineObject = new GameObject("Vending UI empty machine");
        object builder = Activator.CreateInstance(builderType, new object[] { null });
        ScriptableObject style = U.Get(builder, "Style") as ScriptableObject;
        GameObject player = U.LocalPlayerGameObject();
        Component progression = player.GetComponent(U.GameType("ZimboOnlinePlayerProgression"));
        Component inventory = player.GetComponent(U.GameType("ZimboOnlineInventory"));
        Component survival = player.GetComponent(U.GameType("ZimboOnlinePlayerSurvival"));
        Assert.IsNotNull(progression);
        Assert.IsNotNull(inventory);
        Array originalSlots = null;
        try
        {
            Component ui = U.Call(uiType, "Build", builder,
                canvasObject.transform as RectTransform) as Component;
            Component machine = machineObject.AddComponent(machineType);
            Assert.IsNotNull(ui);
            Assert.AreEqual("VendingMachineUI", ui.gameObject.name);
            Assert.AreEqual(7, ((Array)U.Get(ui, "rows")).Length);
            Assert.AreEqual(0f, U.Get(U.Get(ui, "panel"), "alpha"));
            Assert.AreEqual(2, U.Get(ui, "layoutVersion"));

            U.Set(ui, "layoutVersion", 1);
            Assert.IsTrue((bool)U.Call(ui, "UpgradeLayout"));
            Assert.IsFalse((bool)U.Call(ui, "UpgradeLayout"));

            machine.transform.position = player.transform.position;
            U.Call(ui, "Open", machine);
            originalSlots = U.Get(machine, "Slots") as Array;
            Assert.IsTrue((bool)U.Get(ui, "IsOpen"));
            Assert.IsTrue((bool)U.Get(uiType, "BlocksPause"));
            U.Call(ui, "Refresh", new object[] { null });
            StringAssert.Contains("(empty)", (string)U.Get(U.Get(ui, "titleText"), "text"));
            Assert.IsTrue(((Button)U.Get(ui, "dismantleButton")).gameObject.activeSelf);
            for (int i = 0; i < 7; i++)
                Assert.IsFalse(((GameObject)((Array)U.Get(ui, "rows" )).GetValue(i)).activeSelf);

            object definition = ((System.Collections.IEnumerable)U.Get(U.Get(inventory, "Database"), "Items"))
                .Cast<object>()
                .First(item => !(bool)U.Get(item, "IsUpgradeCard") && (Sprite)U.Get(item, "Icon") != null);
            string itemId = (string)U.Get(definition, "ItemId");
            int money = (int)U.Get(survival, "Money");
            Type slotType = U.GameType("ZimboVendingSlot");
            Array stock = Array.CreateInstance(slotType, 3);
            object affordable = Activator.CreateInstance(slotType);
            U.Set(affordable, "itemId", itemId);
            U.Set(affordable, "amount", 2);
            U.Set(affordable, "price", 0);
            U.Set(affordable, "stock", 3);
            stock.SetValue(affordable, 0);
            object soldOut = Activator.CreateInstance(slotType);
            U.Set(soldOut, "itemId", itemId);
            U.Set(soldOut, "amount", 1);
            U.Set(soldOut, "price", 0);
            U.Set(soldOut, "stock", 0);
            stock.SetValue(soldOut, 1);
            object card = Activator.CreateInstance(slotType);
            U.Set(card, "itemId", "card:missing-card");
            U.Set(card, "amount", 1);
            U.Set(card, "price", money + 1);
            U.Set(card, "stock", 1);
            stock.SetValue(card, 2);
            U.Call(machine, "SetSlots", stock);
            U.Call(ui, "Refresh", progression);

            GameObject[] rows = U.Get(ui, "rows") as GameObject[];
            Array names = U.Get(ui, "rowNames") as Array;
            Array stocks = U.Get(ui, "rowStocks") as Array;
            Array prices = U.Get(ui, "rowPrices") as Array;
            Button[] buttons = U.Get(ui, "rowButtons") as Button[];
            Assert.IsTrue(rows[0].activeSelf && buttons[0].interactable);
            Assert.AreEqual(U.Get(definition, "DisplayName") + " x2", U.Get(names.GetValue(0), "text"));
            Assert.AreEqual("x3 left", U.Get(stocks.GetValue(0), "text"));
            Assert.IsTrue(rows[1].activeSelf && !buttons[1].interactable);
            StringAssert.Contains("SOLD OUT", (string)U.Get(stocks.GetValue(1), "text"));
            Assert.IsTrue(rows[2].activeSelf && !buttons[2].interactable);
            Assert.AreEqual("Upgrade", U.Get(names.GetValue(2), "text"),
                "An unavailable upgrade-card definition should use the generic card label.");
            Assert.AreEqual((money + 1).ToString("N0"), U.Get(prices.GetValue(2), "text"));
            Assert.IsFalse(((Button)U.Get(ui, "dismantleButton")).gameObject.activeSelf,
                "A stocked vending machine must not offer dismantling.");
            Assert.AreEqual("VENDING MACHINE", U.Get(U.Get(ui, "titleText"), "text"));

            U.Call(ui, "OnResult", true, "Purchase complete.");
            Assert.AreEqual("Purchase complete.", U.Get(U.Get(ui, "statusText"), "text"));
            Assert.AreEqual(2.5f, U.Get(ui, "statusTimer"));
            U.Call(ui, "OnResult", false, "Not enough coins.");
            Assert.AreEqual("Not enough coins.", U.Get(U.Get(ui, "statusText"), "text"));

            U.Set(ui, "statusTimer", 0.001f);
            yield return new WaitForSecondsRealtime(0.03f);
            U.Call(ui, "Update");
            Assert.AreEqual(string.Empty, U.Get(U.Get(ui, "statusText"), "text"),
                "The status banner should clear after its real-time display interval.");
            Assert.Greater((float)U.Get(ui, "alpha"), 0f,
                "An open vending panel should animate toward its visible state.");
            Assert.Greater((float)U.Get(ui, "refreshTimer"), 0f,
                "An open panel refreshes its stock on a throttled interval.");

            machine.transform.position = player.transform.position + Vector3.right * 20f;
            U.Call(ui, "Update");
            Assert.IsFalse((bool)U.Get(ui, "IsOpen"),
                "Moving outside the vending use radius closes the panel.");

            U.Call(ui, "Close");
            Assert.IsFalse((bool)U.Get(ui, "IsOpen"));
            Assert.IsTrue((bool)U.Get(uiType, "BlocksPause"),
                "Closing the vending UI blocks Pause for the current frame.");
            Assert.IsFalse((bool)U.Get(U.GameType("ZimboInputBindings"), "GameplayInputBlocked"));
        }
        finally
        {
            if (originalSlots != null && machineObject)
                U.Call(machineObject.GetComponent(machineType), "SetSlots", originalSlots);
            UnityEngine.Object.DestroyImmediate(canvasObject);
            UnityEngine.Object.DestroyImmediate(machineObject);
            if (style)
                UnityEngine.Object.DestroyImmediate(style);
        }
    }

    [Test]
    public void CORE05_BatWaveAttack_ResolvesSafeGeometryAndOriginModes()
    {
        Type waveType = U.GameType("ZimboBatWaveAttack");
        GameObject root = new GameObject("Bat wave attack geometry coverage");
        root.SetActive(false);
        Component wave = root.AddComponent(waveType);
        GameObject custom = new GameObject("Bat wave custom origin");
        custom.transform.position = new Vector3(5f, 6f, 7f);
        try
        {
            U.Set(wave, "maxTargetsToProcess", 0);
            U.Set(wave, "enableLivePreview", false);
            U.Call(wave, "Awake");
            Collider[] buffer = U.Get(wave, "nearbyColliders") as Collider[];
            Assert.AreEqual(1, buffer.Length);
            U.Call(wave, "EnsureColliderBuffer");
            Assert.AreSame(buffer, U.Get(wave, "nearbyColliders"),
                "The non-alloc query buffer is reused when capacity is unchanged.");
            U.Set(wave, "maxTargetsToProcess", 4);
            U.Call(wave, "EnsureColliderBuffer");
            Assert.AreEqual(4, ((Collider[])U.Get(wave, "nearbyColliders")).Length);

            U.Set(wave, "minRange", 4f);
            U.Set(wave, "maxRange", -2f);
            U.Set(wave, "waveWidth", -1f);
            U.Set(wave, "arcAngle", 500f);
            U.Set(wave, "travelTime", 0f);
            Assert.AreEqual(0f, U.Get(wave, "NearRange"));
            Assert.AreEqual(4f, U.Get(wave, "FarRange"));
            Assert.AreEqual(0.0001f, U.Get(wave, "EffectiveWidth"));
            Assert.AreEqual(360f, U.Get(wave, "EffectiveAngle"));
            Assert.AreEqual(0.0001f, U.Get(wave, "EffectiveDuration"));
            Assert.AreEqual(4.00005f, (float)U.Get(wave, "WaveReach"), 0.0001f);
            Assert.AreEqual(360f, U.Get(wave, "WaveArc"));
            Assert.AreEqual(217, U.Call(wave, "CalculateAutomaticStripSegments"));
            U.Set(wave, "arcAngle", -5f);
            Assert.AreEqual(3, U.Call(wave, "CalculateAutomaticStripSegments"));

            Assert.AreEqual(Vector3.forward, U.Call(wave, "ResolveAimDirection"));
            U.Set(wave, "customOrigin", custom.transform);
            U.Set(wave, "wavePositionOffset", new Vector3(2f, 3f, 4f));
            Type originMode = waveType.GetNestedType("WaveOriginMode");
            U.Set(wave, "originMode", Enum.Parse(originMode, "CustomTransform"));
            Assert.AreEqual(new Vector3(9f, 9f, 5f),
                U.Call(wave, "ResolveAttackOrigin", Vector3.right));
            U.Set(wave, "originMode", Enum.Parse(originMode, "Weapon"));
            Assert.AreEqual(root.transform.position + new Vector3(4f, 3f, -2f),
                U.Call(wave, "ResolveAttackOrigin", Vector3.right));

            U.Set(wave, "fallbackPixelsPerUnit", 0f);
            U.Set(wave, "spritePixelsPerStep", 2);
            Assert.AreEqual(16f, U.Call(wave, "ResolvePixelsPerUnit"));
            Assert.AreEqual(0.125f, U.Call(wave, "ResolveWorldPixelStep", 16f));
            U.Set(wave, "screenPixelsPerStep", 0);
            Assert.AreEqual(1, U.Call(wave, "ResolveScreenPixelStep", Vector3.zero, 16f));
            U.Call(wave, "DetectAcceptedAttack");
            U.Call(wave, "LateUpdate");
            U.Call(wave, "OnDisable");
            Assert.AreEqual(0, ((IList)U.Get(wave, "waves")).Count);
        }
        finally
        {
            UnityEngine.Object.DestroyImmediate(root);
            UnityEngine.Object.DestroyImmediate(custom);
        }
    }

    [Test]
    public void CORE05_BatWave_DamageSweepHonorsArcRangeAndHitDeduplication()
    {
        Type waveType = U.GameType("ZimboBatWaveAttack");
        Type waveStateType = waveType.GetNestedType("WaveState", BindingFlags.NonPublic);
        Type weaponType = U.GameType("WeaponData");
        Type enemyHealthType = U.GameType("ZimboEnemyHealth");
        GameObject waveRoot = new GameObject("Bat wave damage sweep");
        waveRoot.SetActive(false);
        Component wave = waveRoot.AddComponent(waveType);
        ScriptableObject weapon = ScriptableObject.CreateInstance(weaponType);
        GameObject forward = new GameObject("Bat wave forward target");
        GameObject side = new GameObject("Bat wave side target");
        GameObject rear = new GameObject("Bat wave rear target");
        GameObject beyond = new GameObject("Bat wave out of range target");
        GameObject[] targets = { forward, side, rear, beyond };
        try
        {
            U.Set(weapon, "meleeDamage", 17f);
            Component[] health = new Component[targets.Length];
            for (int i = 0; i < targets.Length; i++)
            {
                targets[i].AddComponent<BoxCollider>();
                health[i] = targets[i].AddComponent(enemyHealthType);
            }
            forward.transform.position = Vector3.forward * 2f;
            side.transform.position = Vector3.right * 2f;
            rear.transform.position = Vector3.back * 2f;
            beyond.transform.position = Vector3.forward * 7f;
            Physics.SyncTransforms();

            U.Set(wave, "playerRoot", null);
            U.Set(wave, "maxTargetsToProcess", 32);
            U.Set(wave, "hitLayers", (LayerMask)(-1));
            U.Set(wave, "minRange", 0f);
            U.Set(wave, "maxRange", 5f);
            U.Set(wave, "waveWidth", 0.2f);
            U.Set(wave, "arcAngle", 60f);
            U.Set(wave, "enableWaveDamage", true);
            U.Set(wave, "impactOnMarkedSurfaces", false);
            U.Call(wave, "EnsureColliderBuffer");

            object firstWave = Activator.CreateInstance(waveStateType, true);
            U.Set(firstWave, "weapon", weapon);
            U.Set(firstWave, "origin", Vector3.zero);
            U.Set(firstWave, "direction", Vector3.forward);
            U.Call(wave, "ScanWaveHits", firstWave, 0f, 5f);
            Assert.AreEqual(83f, U.Get(health[0], "CurrentHealth"));
            Assert.AreEqual(100f, U.Get(health[1], "CurrentHealth"), "The side target is outside the 60 degree arc.");
            Assert.AreEqual(100f, U.Get(health[2], "CurrentHealth"), "The rear target is outside the 60 degree arc.");
            Assert.AreEqual(100f, U.Get(health[3], "CurrentHealth"), "The distant target is outside max range.");

            U.Set(wave, "arcAngle", 360f);
            U.Call(wave, "ScanWaveHits", firstWave, 0f, 5f);
            Assert.AreEqual(83f, U.Get(health[0], "CurrentHealth"),
                "The same target is damaged at most once per wave.");
            Assert.AreEqual(83f, U.Get(health[1], "CurrentHealth"));
            Assert.AreEqual(83f, U.Get(health[2], "CurrentHealth"));
            Assert.AreEqual(100f, U.Get(health[3], "CurrentHealth"));

            object nextWave = Activator.CreateInstance(waveStateType, true);
            U.Set(nextWave, "weapon", weapon);
            U.Set(nextWave, "origin", Vector3.zero);
            U.Set(nextWave, "direction", Vector3.forward);
            U.Call(wave, "ScanWaveHits", nextWave, 0f, 5f);
            Assert.AreEqual(66f, U.Get(health[0], "CurrentHealth"),
                "A new accepted wave receives an independent hit set.");
        }
        finally
        {
            UnityEngine.Object.DestroyImmediate(waveRoot);
            UnityEngine.Object.DestroyImmediate(weapon);
            foreach (GameObject target in targets)
                UnityEngine.Object.DestroyImmediate(target);
        }
    }

    [Test]
    public void CORE05_AxeCombat_ReleasesThrownAndClientVisualProjectilesAtTheAttackFrame()
    {
        Type axeType = U.GameType("ZimboAxeCombat");
        Type actionType = axeType.GetNestedType("AxeAction", BindingFlags.NonPublic);
        GameObject root = new GameObject("Axe projectile release coverage");
        root.SetActive(false);
        Component axe = root.AddComponent(axeType);
        ScriptableObject visualData = ScriptableObject.CreateInstance(U.GameType("ZimboEnemyVisualData"));
        GameObject thrownObject = null;
        GameObject clientObject = null;
        Texture2D texture = new Texture2D(2, 2);
        Sprite sprite = Sprite.Create(texture, new Rect(0, 0, 2, 2), Vector2.one * 0.5f);
        try
        {
            object axeSprites = U.Get(visualData, "axeDown");
            U.Set(axeSprites, "thrown", new[] { sprite });
            U.Set(axeSprites, "landing", new[] { sprite });
            U.Set(axeSprites, "landed", new[] { sprite });
            U.Set(axe, "visualData", visualData);
            U.Set(axe, "lockedDirection", Vector3.forward);
            U.Set(axe, "lockedDirectionName", "Down");
            U.Set(axe, "lockedAimPoint", Vector3.forward * 6f);
            U.Set(axe, "currentHitKey", "axe-release-frame-test");
            U.Set(axe, "hasAxe", false);
            U.Call(axe, "ReleaseThrownAxe");
            Assert.IsNull(U.Get(axe, "projectile"),
                "A Zimbo without an axe cannot spawn another thrown projectile.");

            U.Set(axe, "hasAxe", true);
            U.Set(axe, "state", Enum.Parse(actionType, "Throwing"));
            U.Set(axe, "activeFrames", new[] { sprite, sprite, sprite });
            U.Set(axe, "actionStartedAt", Time.time - 1f);
            U.Set(axe, "throwAnimationFPS", 10f);
            U.Set(axe, "throwReleaseFrame", 1);
            U.Set(axe, "actionApplied", false);
            U.Call(axe, "UpdateAttackAnimation");
            Component projectile = U.Get(axe, "projectile") as Component;
            Assert.IsNotNull(projectile);
            Assert.IsTrue((bool)U.Get(projectile, "IsFlying"));
            Assert.IsFalse((bool)U.Get(axe, "HasAxe"));
            Assert.AreEqual("Free", U.Get(axe, "state").ToString(),
                "The completed throw animation returns to the free action state.");
            thrownObject = projectile.gameObject;

            U.Call(axe, "ClientSpawnVisualAxe", Vector3.one, Vector3.right, "Right");
            Component clientAxe = U.Get(axe, "clientVisualAxe") as Component;
            Assert.IsNotNull(clientAxe);
            Assert.IsTrue((bool)U.Get(clientAxe, "visualOnly"),
                "A client visual projectile must be marked non-gameplay.");
            clientObject = clientAxe.gameObject;
            U.Call(axe, "ClientRemoveVisualAxe");
            Assert.IsNull(U.Get(axe, "clientVisualAxe"));
        }
        finally
        {
            if (thrownObject) UnityEngine.Object.DestroyImmediate(thrownObject);
            if (clientObject) UnityEngine.Object.DestroyImmediate(clientObject);
            UnityEngine.Object.DestroyImmediate(root);
            UnityEngine.Object.DestroyImmediate(visualData);
            UnityEngine.Object.DestroyImmediate(sprite);
            UnityEngine.Object.DestroyImmediate(texture);
        }
    }

    [Test]
    public void CORE05_AxeCombat_MeleeDamageHonorsHealthRangeAngleAndHitKey()
    {
        GameObject axeRoot = new GameObject("Axe melee damage coverage");
        GameObject playerRoot = new GameObject("Axe target health coverage");
        axeRoot.SetActive(false);
        playerRoot.SetActive(false);
        Component axe = axeRoot.AddComponent(U.GameType("ZimboAxeCombat"));
        Component health = playerRoot.AddComponent(U.GameType("ZimboPlayerHealth"));
        try
        {
            U.Set(axe, "meleeRange", 2f);
            U.Set(axe, "meleeAngle", 90f);
            U.Set(axe, "meleeDamage", 10f);
            U.Set(axe, "lockedDirection", Vector3.forward);
            U.Set(axe, "currentHitKey", "axe-melee-test-hit");
            U.Set(axe, "attackTarget", playerRoot.transform);
            U.Set(axe, "attackTargetHealth", health);
            U.Call(axe, "ApplyMeleeDamage");
            Assert.AreEqual(0f, U.Get(health, "CurrentHealth"),
                "An uninitialized target cannot receive Axe damage.");

            U.Call(health, "InitializeForNewWorld");
            playerRoot.transform.position = Vector3.forward * 3f;
            U.Call(axe, "ApplyMeleeDamage");
            Assert.AreEqual(100f, U.Get(health, "CurrentHealth"),
                "A target outside melee reach must not be hit.");

            playerRoot.transform.position = Vector3.right;
            U.Call(axe, "ApplyMeleeDamage");
            Assert.AreEqual(100f, U.Get(health, "CurrentHealth"),
                "A target outside the locked attack arc must not be hit.");

            playerRoot.transform.position = Vector3.forward;
            U.Call(axe, "ApplyMeleeDamage");
            Assert.AreEqual(90f, U.Get(health, "CurrentHealth"));
            U.Call(axe, "ApplyMeleeDamage");
            Assert.AreEqual(90f, U.Get(health, "CurrentHealth"),
                "The same melee hit key must never damage twice.");

            U.Set(axe, "attackTargetHealth", null);
            U.Call(axe, "ApplyMeleeDamage");
            U.Set(axe, "attackTarget", null);
            U.Set(axe, "attackTargetHealth", health);
            U.Call(axe, "ApplyMeleeDamage");
            Assert.AreEqual(90f, U.Get(health, "CurrentHealth"));
        }
        finally
        {
            UnityEngine.Object.DestroyImmediate(axeRoot);
            UnityEngine.Object.DestroyImmediate(playerRoot);
        }
    }

    [Test]
    public void CORE05_AxeCombat_ValidatesTuningAndNormalizesDamageAndDirection()
    {
        Type axeType = U.GameType("ZimboAxeCombat");
        GameObject root = new GameObject("Axe combat tuning coverage");
        root.SetActive(false);
        Component axe = root.AddComponent(axeType);
        try
        {
            string[] nonNegative = { "throwRange", "minimumThrowDistance", "throwCooldown",
                "throwDamage", "throwSpawnHeight", "throwSpawnForward", "throwTargetHeight",
                "meleeRange", "meleeDamage", "meleeCooldown", "pickupHeightTolerance",
                "retreatDistance", "waitAfterPickup" };
            string[] positive = { "throwAnimationFPS", "projectileSpeed", "projectileMaxDistance",
                "projectileGravity", "axeLandedLifetime", "projectileFlyingFPS",
                "projectileLandingFPS", "meleeAnimationFPS", "pickupDistance",
                "retrieveMoveSpeed", "retrieveTimeout", "takingAxeFPS", "retreatMoveSpeed",
                "retreatTimeout", "noAxeMovementFPS", "noAxeDeathFPS" };
            foreach (string field in nonNegative) U.Set(axe, field, -1f);
            foreach (string field in positive) U.Set(axe, field, 0f);
            U.Set(axe, "projectileRadius", 0f);
            U.Set(axe, "retrieveRepathInterval", 0f);
            U.Set(axe, "meleeAngle", 500f);
            U.Set(axe, "throwReleaseFrame", 0);
            U.Set(axe, "meleeDamageFrame", 0);
            U.Call(axe, "OnValidate");
            foreach (string field in nonNegative) Assert.AreEqual(0f, U.Get(axe, field), field);
            foreach (string field in positive) Assert.Greater((float)U.Get(axe, field), 0f, field);
            Assert.AreEqual(0.01f, U.Get(axe, "projectileRadius"));
            Assert.AreEqual(0.05f, U.Get(axe, "retrieveRepathInterval"));
            Assert.AreEqual(360f, U.Get(axe, "meleeAngle"));
            Assert.AreEqual(1, U.Get(axe, "throwReleaseFrame"));
            Assert.AreEqual(1, U.Get(axe, "meleeDamageFrame"));

            U.Set(axe, "meleeDamage", 8f);
            U.Set(axe, "throwDamage", 12f);
            U.Call(axe, "ApplyDamageMultiplier", -2f);
            Assert.AreEqual(0f, U.Get(axe, "meleeDamage"));
            Assert.AreEqual(0f, U.Get(axe, "ThrowDamage"));
            U.Set(axe, "meleeDamage", 8f);
            U.Set(axe, "throwDamage", 12f);
            U.Call(axe, "ApplyDamageMultiplier", 1.5f);
            Assert.AreEqual(12f, U.Get(axe, "meleeDamage"));
            Assert.AreEqual(18f, U.Get(axe, "ThrowDamage"));

            Assert.AreEqual("Right", U.Call(axeType, "DirectionFromVector", new Vector3(3f, 8f, 2f)));
            Assert.AreEqual("Left", U.Call(axeType, "DirectionFromVector", new Vector3(-3f, 0f, 2f)));
            Assert.AreEqual("Up", U.Call(axeType, "DirectionFromVector", new Vector3(1f, 0f, 2f)));
            Assert.AreEqual("Down", U.Call(axeType, "DirectionFromVector", new Vector3(1f, 0f, -2f)));
            Assert.AreEqual(new Vector3(2f, 0f, 3f), U.Call(axeType, "Flat", new Vector3(2f, 9f, 3f)));
        }
        finally
        {
            UnityEngine.Object.DestroyImmediate(root);
        }
    }

    [UnityTest]
    public IEnumerator CORE05_AxeCombat_SuspendsAndResumesRetrievalTimersAndProjectile()
    {
        GameObject owner = new GameObject("Axe dormancy owner");
        owner.SetActive(false);
        Type axeType = U.GameType("ZimboAxeCombat");
        Component axe = owner.AddComponent(axeType);
        Behaviour movement = owner.GetComponent(U.GameType("ZimboEnemyMovement")) as Behaviour;
        GameObject projectileObject = new GameObject("Independent thrown axe");
        Component projectile = projectileObject.AddComponent(U.GameType("ZimboAxeProjectile"));
        try
        {
            U.Set(axe, "initialized", true);
            U.Set(axe, "movement", movement);
            U.Set(axe, "projectile", projectile);
            U.Set(axe, "movementLocked", true);
            U.Set(axe, "state", "Retrieving");
            U.Set(axe, "actionStartedAt", Time.time - 4f);
            U.Set(axe, "actionDeadline", Time.time + 5f);
            U.Set(axe, "nextAttackAt", Time.time + 7f);
            U.Set(axe, "deathStartedAt", Mathf.Max(0.1f, Time.time - 2f));

            U.Call(axe, "SuspendForChunkDormancy");
            Assert.IsTrue((bool)U.Get(axe, "IsSuspendedForChunkDormancy"));
            Assert.IsFalse(projectileObject.activeSelf,
                "Axe projectile is outside the enemy hierarchy and must be paused explicitly.");

            yield return new WaitForSeconds(0.05f);
            float pausedDuration = Time.time - (float)U.Get(axe, "chunkDormancyStartedAt");
            float pausedActionStart = (float)U.Get(axe, "actionStartedAt");
            float pausedActionDeadline = (float)U.Get(axe, "actionDeadline");
            float pausedAttackAt = (float)U.Get(axe, "nextAttackAt");
            float pausedDeathStart = (float)U.Get(axe, "deathStartedAt");

            U.Call(axe, "ResumeFromChunkDormancy");
            Assert.IsFalse((bool)U.Get(axe, "IsSuspendedForChunkDormancy"));
            Assert.IsTrue(projectileObject.activeSelf,
                "Only projectiles active before suspension should be restored.");
            Assert.That((float)U.Get(axe, "actionStartedAt"),
                Is.EqualTo(pausedActionStart + pausedDuration).Within(0.001f));
            Assert.That((float)U.Get(axe, "actionDeadline"),
                Is.EqualTo(pausedActionDeadline + pausedDuration).Within(0.001f));
            Assert.That((float)U.Get(axe, "nextAttackAt"),
                Is.EqualTo(pausedAttackAt + pausedDuration).Within(0.001f));
            Assert.That((float)U.Get(axe, "deathStartedAt"),
                Is.EqualTo(pausedDeathStart + pausedDuration).Within(0.001f));
            Assert.IsFalse((bool)movement.enabled,
                "A suspended retrieval action keeps ordinary enemy movement locked.");

            U.Call(axe, "DisposeChunkDormancy");
            Assert.IsNull(U.Get(axe, "projectile"),
                "Destroying a dormant owner must release its separately spawned projectile.");
        }
        finally
        {
            UnityEngine.Object.DestroyImmediate(owner);
            UnityEngine.Object.DestroyImmediate(projectileObject);
        }
    }

    [Test]
    public void CORE05_AxeCombat_StopsRetrievalWhenNavMeshOrLandedAxeIsUnavailable()
    {
        GameObject owner = new GameObject("Axe retrieval guard owner");
        owner.SetActive(false);
        Type axeType = U.GameType("ZimboAxeCombat");
        Component axe = owner.AddComponent(axeType);
        Component agent = owner.GetComponent(U.GameType("UnityEngine.AI.NavMeshAgent"));
        Component movement = owner.GetComponent(U.GameType("ZimboEnemyMovement"));
        GameObject projectileObject = new GameObject("Landed axe retrieval guard");
        projectileObject.SetActive(false);
        Component projectile = projectileObject.AddComponent(U.GameType("ZimboAxeProjectile"));
        try
        {
            U.Set(axe, "agent", agent);
            U.Set(axe, "movement", movement);
            U.Set(projectile, "initialized", true);
            U.Set(projectile, "state", "Landed");
            U.Set(axe, "projectile", projectile);

            U.Call(axe, "BeginRetrieval");
            Assert.IsTrue((bool)U.Get(axe, "retrievalAbandoned"),
                "The Zimbo must abandon automatic retrieval when its agent is not on a NavMesh.");
            Assert.AreEqual("Free", U.Get(axe, "state").ToString());

            U.Set(axe, "retrievalAbandoned", false);
            U.Set(axe, "state", "Retrieving");
            U.Set(axe, "projectile", null);
            U.Call(axe, "UpdateRetrieval");
            Assert.AreEqual("Free", U.Get(axe, "state").ToString(),
                "If the landed axe disappears, retrieval should end without marking failure.");
            Assert.IsFalse((bool)U.Get(axe, "retrievalAbandoned"));

            U.Set(axe, "projectile", projectile);
            U.Set(axe, "state", "Retrieving");
            U.Set(axe, "actionDeadline", Time.time - 1f);
            U.Call(axe, "UpdateRetrieval");
            Assert.AreEqual("Free", U.Get(axe, "state").ToString());
            Assert.IsTrue((bool)U.Get(axe, "retrievalAbandoned"),
                "An expired retrieval deadline should prevent repeated attempts for the same axe.");
        }
        finally
        {
            UnityEngine.Object.DestroyImmediate(owner);
            UnityEngine.Object.DestroyImmediate(projectileObject);
        }
    }

    [Test]
    public void CORE05_NearbySlotView_RefreshesAndRejectsInvalidPointerActions()
    {
        GameObject slotRoot = new GameObject("Nearby slot view coverage");
        GameObject iconRoot = new GameObject("Nearby item icon");
        GameObject nameRoot = new GameObject("Nearby item name", typeof(RectTransform));
        GameObject quantityRoot = new GameObject("Nearby item quantity", typeof(RectTransform));
        GameObject itemRoot = new GameObject("Unavailable nearby item");
        Component view = slotRoot.AddComponent(U.GameType("ZimboNearbySlotView"));
        Component worldItem = itemRoot.AddComponent(U.GameType("ZimboWorldItem"));
        Image icon = iconRoot.AddComponent<Image>();
        Component nameText = nameRoot.AddComponent(U.GameType("TMPro.TextMeshPro"));
        Component quantityText = quantityRoot.AddComponent(U.GameType("TMPro.TextMeshPro"));
        Type pointerType = U.GameType("UnityEngine.EventSystems.PointerEventData");
        Type buttonType = pointerType.GetNestedType("InputButton");
        object left = Activator.CreateInstance(pointerType, new object[] { null });
        object right = Activator.CreateInstance(pointerType, new object[] { null });
        pointerType.GetProperty("button").SetValue(left, Enum.Parse(buttonType, "Left"));
        pointerType.GetProperty("button").SetValue(right, Enum.Parse(buttonType, "Right"));
        try
        {
            U.Set(view, "itemIcon", icon);
            U.Set(view, "itemNameText", nameText);
            U.Set(view, "quantityText", quantityText);
            U.Call(view, "Initialize", (object)null, worldItem);
            Assert.AreSame(worldItem, U.Get(view, "WorldItem"));
            Assert.IsNull(icon.sprite);
            Assert.IsFalse(icon.enabled);
            Assert.AreEqual(string.Empty, U.Get(nameText, "text"));
            Assert.AreEqual(string.Empty, U.Get(quantityText, "text"));

            U.Call(view, "OnPointerDown", right);
            U.Call(view, "OnPointerClick", right);
            U.Call(view, "OnPointerDown", left);
            U.Call(view, "OnPointerClick", left);
            U.Call(view, "OnBeginDrag", right);
            Assert.IsFalse((bool)U.Get(view, "dragStarted"),
                "Non-left input must not start a drag.");
            U.Call(view, "OnBeginDrag", left);
            Assert.IsTrue((bool)U.Get(view, "dragStarted"),
                "Crossing the drag threshold suppresses the corresponding click.");
            U.Call(view, "OnDrag", left);
            U.Call(view, "OnPointerClick", left);
            U.Call(view, "OnEndDrag", left);
            Assert.IsNull(U.Get(view, "pressedItem"));
            Assert.IsTrue((bool)U.Get(view, "dragStarted"),
                "Ending a drag keeps its click suppression until the next pointer-down event.");

            U.Call(view, "Clear");
            Assert.IsNull(U.Get(view, "WorldItem"));
            Assert.IsFalse((bool)U.Get(view, "dragStarted"));
            Assert.IsFalse(icon.enabled);
        }
        finally
        {
            UnityEngine.Object.DestroyImmediate(slotRoot);
            UnityEngine.Object.DestroyImmediate(iconRoot);
            UnityEngine.Object.DestroyImmediate(nameRoot);
            UnityEngine.Object.DestroyImmediate(quantityRoot);
            UnityEngine.Object.DestroyImmediate(itemRoot);
        }
    }

    [Test]
    public void CORE05_KeyBindingPanel_HandlesListeningClearEscapeAndReset()
    {
        Type panelType = U.GameType("ZimboKeyBindingPanel");
        Type rowType = panelType.GetNestedType("BindingRow", BindingFlags.NonPublic);
        Type actionType = U.GameType("ZimboInputAction");
        Type bindingsType = U.GameType("ZimboInputBindings");
        GameObject root = new GameObject("Key binding panel test");
        GameObject primaryObject = new GameObject("Primary", typeof(RectTransform), typeof(Image), typeof(Button));
        GameObject secondaryObject = new GameObject("Secondary", typeof(RectTransform), typeof(Image), typeof(Button));
        primaryObject.transform.SetParent(root.transform, false);
        secondaryObject.transform.SetParent(root.transform, false);
        Component panel = root.AddComponent(panelType);
        object row = Activator.CreateInstance(rowType, true);
        rowType.GetField("action").SetValue(row, Enum.Parse(actionType, "MoveRight"));
        rowType.GetField("primary").SetValue(row, primaryObject.GetComponent<Button>());
        rowType.GetField("secondary").SetValue(row, secondaryObject.GetComponent<Button>());
        IList rows = (IList)Activator.CreateInstance(typeof(List<>).MakeGenericType(rowType));
        rows.Add(row);
        U.Set(panel, "rows", rows);
        int oldBlocks = (int)U.Get(bindingsType, "gameplayBlockCount");
        Array allActions = U.Get(bindingsType, "AllActions") as Array;
        object[,] oldKeys = new object[allActions.Length, 2];
        for (int i = 0; i < allActions.Length; i++)
            for (int slot = 0; slot < 2; slot++)
                oldKeys[i, slot] = U.Call(bindingsType, "GetKey", allActions.GetValue(i), slot);
        try
        {
            U.Call(panel, "Open");
            Assert.IsTrue((bool)U.Get(panel, "IsOpen"));
            secondaryObject.GetComponent<Button>().onClick.Invoke();
            Assert.IsTrue((bool)U.Get(panel, "IsListening"));
            U.Call(panel, "ClearListeningSlot");
            Assert.IsFalse((bool)U.Get(panel, "IsListening"));
            Assert.AreEqual("None", U.Call(bindingsType, "GetKey", Enum.Parse(actionType, "MoveRight"), 1).ToString());

            int backCount = 0;
            Action back = () => backCount++;
            panelType.GetEvent("BackRequested").AddEventHandler(panel, back);
            Assert.IsTrue((bool)U.Call(panel, "HandleEscape"));
            Assert.AreEqual(1, backCount);

            primaryObject.GetComponent<Button>().onClick.Invoke();
            Assert.IsTrue((bool)U.Get(panel, "IsListening"));
            Assert.IsTrue((bool)U.Call(panel, "HandleEscape"));
            Assert.IsFalse((bool)U.Get(panel, "IsListening"));

            U.Call(panel, "OnResetClicked");
            Assert.AreEqual("D", U.Call(bindingsType, "GetKey", Enum.Parse(actionType, "MoveRight"), 0).ToString());
            U.Call(panel, "Close");
            Assert.IsFalse((bool)U.Get(panel, "IsOpen"));
            Assert.IsFalse((bool)U.Call(panel, "HandleEscape"));
        }
        finally
        {
            U.Call(bindingsType, "ResetAllToDefault");
            object none = Enum.Parse(U.GameType("UnityEngine.InputSystem.Key"), "None");
            for (int i = 0; i < allActions.Length; i++)
                for (int slot = 0; slot < 2; slot++)
                    U.Call(bindingsType, "TryRebind", allActions.GetValue(i), slot,
                        none, allActions.GetValue(i), -1);
            for (int i = 0; i < allActions.Length; i++)
                for (int slot = 0; slot < 2; slot++)
                    if (!oldKeys[i, slot].Equals(none))
                        U.Call(bindingsType, "TryRebind", allActions.GetValue(i), slot,
                            oldKeys[i, slot], allActions.GetValue(i), -1);
            U.Call(bindingsType, "ClearGameplayBlocks");
            U.Set(bindingsType, "gameplayBlockCount", oldBlocks);
            UnityEngine.Object.DestroyImmediate(root);
        }
    }

    [Test]
    public void CORE05_OnlinePlayerMotor_ReadsReboundKeyboardInputAndHonorsBlocks()
    {
        Type inputSystem = Type.GetType("UnityEngine.InputSystem.InputSystem, Unity.InputSystem");
        Type keyboardType = Type.GetType("UnityEngine.InputSystem.Keyboard, Unity.InputSystem");
        Type stateType = Type.GetType("UnityEngine.InputSystem.LowLevel.KeyboardState, Unity.InputSystem");
        Type keyType = Type.GetType("UnityEngine.InputSystem.Key, Unity.InputSystem");
        Type bindings = U.GameType("ZimboInputBindings");
        Assert.IsNotNull(inputSystem);

        MethodInfo add = inputSystem.GetMethods(BindingFlags.Public | BindingFlags.Static)
            .First(m => m.Name == "AddDevice" && m.IsGenericMethodDefinition && m.GetParameters().Length == 1)
            .MakeGenericMethod(keyboardType);
        MethodInfo queue = inputSystem.GetMethods(BindingFlags.Public | BindingFlags.Static)
            .First(m => m.Name == "QueueStateEvent" && m.IsGenericMethodDefinition && m.GetParameters().Length == 3)
            .MakeGenericMethod(stateType);
        MethodInfo update = inputSystem.GetMethod("Update", BindingFlags.Public | BindingFlags.Static,
            null, Type.EmptyTypes, null);
        MethodInfo remove = inputSystem.GetMethods(BindingFlags.Public | BindingFlags.Static)
            .First(m => m.Name == "RemoveDevice" && m.GetParameters().Length == 1);
        ConstructorInfo stateConstructor = stateType.GetConstructor(new[] { keyType.MakeArrayType() });
        object keyboard = add.Invoke(null, new object[] { "Online motor movement coverage" });
        int oldBlocks = (int)U.Get(bindings, "gameplayBlockCount");
        Type actionType = U.GameType("ZimboInputAction");
        object oldRightKey = U.Call(bindings, "GetKey", Enum.Parse(actionType, "MoveRight"), 0);
        try
        {
            U.Call(bindings, "ClearGameplayBlocks");
            bool changed = (bool)U.Call(bindings, "TryRebind",
                Enum.Parse(actionType, "MoveRight"), 0, Enum.Parse(keyType, "L"),
                Enum.Parse(actionType, "MoveUp"), -1);
            Assert.IsTrue(changed, "Test the configured binding rather than a hard-coded key.");

            Array keys = Array.CreateInstance(keyType, 2);
            keys.SetValue(Enum.Parse(keyType, "L"), 0);
            keys.SetValue(Enum.Parse(keyType, "W"), 1);
            queue.Invoke(null, new[] { keyboard, stateConstructor.Invoke(new object[] { keys }), (object)(-1d) });
            update.Invoke(null, null);
            Vector2 diagonal = (Vector2)U.Call(U.GameType("ZimboOnlinePlayerMotor"), "ReadMovementInput");
            Assert.AreEqual(1f, diagonal.magnitude, 0.001f);
            Assert.Greater(diagonal.x, 0f);
            Assert.Greater(diagonal.y, 0f);

            U.Call(bindings, "PushGameplayBlock");
            Assert.AreEqual(Vector2.zero,
                U.Call(U.GameType("ZimboOnlinePlayerMotor"), "ReadMovementInput"),
                "Pause/menu blocks online movement input too.");
        }
        finally
        {
            U.Call(bindings, "TryRebind", Enum.Parse(actionType, "MoveRight"), 0,
                oldRightKey, Enum.Parse(actionType, "MoveUp"), -1);
            U.Set(bindings, "gameplayBlockCount", oldBlocks);
            remove.Invoke(null, new[] { keyboard });
        }
    }

    [Test]
    public void CORE05_OnlinePlayerMotor_UnspawnedLifecycleAndConfigValidation()
    {
        Type motorType = U.GameType("ZimboOnlinePlayerMotor");
        GameObject root = new GameObject("Online motor unspawned lifecycle");
        try
        {
            Component motor = root.AddComponent(motorType);
            U.Set(motor, "serverMoveSpeed", -5f);
            U.Set(motor, "inputTimeoutSeconds", 0f);
            U.Set(motor, "maxAcceptedInputsPerSecond", 0f);
            U.Set(motor, "inputSendRate", 0f);
            U.Set(motor, "clientInterpolation", 0f);
            U.Set(motor, "testSpawnSpacing", -2f);
            U.Call(motor, "OnValidate");
            Assert.AreEqual(0f, U.Get(motor, "serverMoveSpeed"));
            Assert.AreEqual(0.05f, U.Get(motor, "inputTimeoutSeconds"));
            Assert.AreEqual(1f, U.Get(motor, "maxAcceptedInputsPerSecond"));
            Assert.AreEqual(1f, U.Get(motor, "inputSendRate"));
            Assert.AreEqual(0.1f, U.Get(motor, "clientInterpolation"));
            Assert.AreEqual(0f, U.Get(motor, "testSpawnSpacing"));

            U.Call(motor, "Update");
            U.Call(motor, "FixedUpdate");
            U.Call(motor, "OnNetworkDespawn");
            Assert.IsTrue((bool)U.Get(motor, "controller").GetType()
                .GetProperty("enabled").GetValue(U.Get(motor, "controller")));
        }
        finally
        {
            UnityEngine.Object.DestroyImmediate(root);
        }
    }

    [Test]
    public void CORE05_OnlinePlayerBridge_ReadsKeyboardMovementAndHonorsGameplayBlocks()
    {
        Type inputSystemType = Type.GetType("UnityEngine.InputSystem.InputSystem, Unity.InputSystem");
        Type keyboardType = Type.GetType("UnityEngine.InputSystem.Keyboard, Unity.InputSystem");
        Type keyboardStateType = Type.GetType("UnityEngine.InputSystem.LowLevel.KeyboardState, Unity.InputSystem");
        Type keyType = Type.GetType("UnityEngine.InputSystem.Key, Unity.InputSystem");
        Type bindingsType = U.GameType("ZimboInputBindings");
        Assert.IsNotNull(inputSystemType);
        Assert.IsNotNull(keyboardType);
        Assert.IsNotNull(keyboardStateType);

        MethodInfo addDevice = inputSystemType.GetMethods(BindingFlags.Public | BindingFlags.Static)
            .First(method => method.Name == "AddDevice" && method.IsGenericMethodDefinition &&
                             method.GetParameters().Length == 1);
        MethodInfo queueState = inputSystemType.GetMethods(BindingFlags.Public | BindingFlags.Static)
            .First(method => method.Name == "QueueStateEvent" && method.IsGenericMethodDefinition &&
                             method.GetParameters().Length == 3);
        MethodInfo inputUpdate = inputSystemType.GetMethod("Update", BindingFlags.Public | BindingFlags.Static,
            null, Type.EmptyTypes, null);
        MethodInfo removeDevice = inputSystemType.GetMethods(BindingFlags.Public | BindingFlags.Static)
            .First(method => method.Name == "RemoveDevice" && method.GetParameters().Length == 1);
        ConstructorInfo stateConstructor = keyboardStateType.GetConstructor(new[] { keyType.MakeArrayType() });
        object keyboard = addDevice.MakeGenericMethod(keyboardType).Invoke(null, new object[] { "Bridge movement coverage" });
        int oldBlocks = (int)U.Get(bindingsType, "gameplayBlockCount");
        Type actionType = U.GameType("ZimboInputAction");
        object rightKey = U.Call(bindingsType, "GetKey", Enum.Parse(actionType, "MoveRight"), 0);
        object upKey = U.Call(bindingsType, "GetKey", Enum.Parse(actionType, "MoveUp"), 0);
        object leftKey = U.Call(bindingsType, "GetKey", Enum.Parse(actionType, "MoveLeft"), 0);
        object downKey = U.Call(bindingsType, "GetKey", Enum.Parse(actionType, "MoveDown"), 0);

        void QueueEmpty()
        {
            queueState.MakeGenericMethod(keyboardStateType).Invoke(null,
                new[] { keyboard, stateConstructor.Invoke(new object[] { Array.CreateInstance(keyType, 0) }), (object)(-1d) });
            inputUpdate.Invoke(null, null);
        }

        try
        {
            U.Call(bindingsType, "ClearGameplayBlocks");
            QueueEmpty();
            Assert.AreEqual(Vector3.zero, U.Call(U.GameType("ZimboOnlinePlayerBridge"), "ReadKeyboardMovement"));
            Array oneKey = Array.CreateInstance(keyType, 1);
            oneKey.SetValue(rightKey, 0);
            queueState.MakeGenericMethod(keyboardStateType).Invoke(null,
                new[] { keyboard, stateConstructor.Invoke(new object[] { oneKey }), (object)(-1d) });
            inputUpdate.Invoke(null, null);
            Vector3 right = (Vector3)U.Call(U.GameType("ZimboOnlinePlayerBridge"), "ReadKeyboardMovement");
            Assert.AreEqual(1f, right.magnitude, 0.001f);
            Array leftOnly = Array.CreateInstance(keyType, 1);
            leftOnly.SetValue(leftKey, 0);
            queueState.MakeGenericMethod(keyboardStateType).Invoke(null,
                new[] { keyboard, stateConstructor.Invoke(new object[] { leftOnly }), (object)(-1d) });
            inputUpdate.Invoke(null, null);
            Assert.AreEqual(1f, ((Vector3)U.Call(U.GameType("ZimboOnlinePlayerBridge"), "ReadKeyboardMovement")).magnitude,
                0.001f);
            Array twoKeys = Array.CreateInstance(keyType, 2);
            twoKeys.SetValue(upKey, 0);
            twoKeys.SetValue(rightKey, 1);
            queueState.MakeGenericMethod(keyboardStateType).Invoke(null,
                new[] { keyboard, stateConstructor.Invoke(new object[] { twoKeys }), (object)(-1d) });
            inputUpdate.Invoke(null, null);
            Vector3 diagonal = (Vector3)U.Call(U.GameType("ZimboOnlinePlayerBridge"), "ReadKeyboardMovement");
            Assert.AreEqual(1f, diagonal.magnitude, 0.001f,
                "Diagonal movement must be clamped to the same max speed as straight movement.");
            Array downOnly = Array.CreateInstance(keyType, 1);
            downOnly.SetValue(downKey, 0);
            queueState.MakeGenericMethod(keyboardStateType).Invoke(null,
                new[] { keyboard, stateConstructor.Invoke(new object[] { downOnly }), (object)(-1d) });
            inputUpdate.Invoke(null, null);
            Assert.AreEqual(1f, ((Vector3)U.Call(U.GameType("ZimboOnlinePlayerBridge"), "ReadKeyboardMovement")).magnitude,
                0.001f);

            U.Call(bindingsType, "PushGameplayBlock");
            Assert.AreEqual(Vector3.zero, U.Call(U.GameType("ZimboOnlinePlayerBridge"), "ReadKeyboardMovement"),
                "Pause/menu input blocks movement even while a key is held.");
        }
        finally
        {
            U.Set(bindingsType, "gameplayBlockCount", oldBlocks);
            removeDevice.Invoke(null, new[] { keyboard });
        }
    }

    [Test]
    public void CORE05_OnlineWeaponCombat_StopsUnspawnedAndUIBlockedCombatInput()
    {
        Type combatType = U.GameType("ZimboOnlineWeaponCombat");
        Type bindingsType = U.GameType("ZimboInputBindings");
        Type builderType = U.GameType("ZimboOnlinePlayerBuilder");
        var root = new GameObject("Weapon combat input gate coverage");
        Component combat = root.AddComponent(combatType);
        object previousBuildMode = U.Get(builderType, "LocalBuildModeActive");
        PropertyInfo buildMode = builderType.GetProperty("LocalBuildModeActive");
        try
        {
            Assert.IsFalse((bool)U.Call(combat, "IsLocalCombatBlocked"));
            U.Call(combat, "Update");
            U.Call(combat, "LateUpdate");
            U.Call(combat, "OnValidate");
            U.Call(combat, "OnGUI");

            U.Call(bindingsType, "PushGameplayBlock");
            Assert.IsTrue((bool)U.Call(combat, "IsLocalCombatBlocked"),
                "An open pause/settings panel blocks local combat input.");
            U.Call(bindingsType, "PopGameplayBlock");

            buildMode.GetSetMethod(true).Invoke(null, new object[] { true });
            Assert.IsTrue((bool)U.Call(combat, "IsLocalCombatBlocked"),
                "Build mode blocks combat input while selecting a structure.");
        }
        finally
        {
            buildMode.GetSetMethod(true).Invoke(null, new[] { previousBuildMode });
            U.Call(bindingsType, "ClearGameplayBlocks");
            UnityEngine.Object.DestroyImmediate(root);
        }
    }

    [UnityTest]
    public System.Collections.IEnumerator CORE05_OnlineWeaponCombat_LocalInputUnblocksAndThrottles()
    {
        yield return U.LoadWorldTime();
        GameObject player = U.LocalPlayerGameObject();
        Component combat = player.GetComponent(U.GameType("ZimboOnlineWeaponCombat"));
        Type bindingsType = U.GameType("ZimboInputBindings");
        Type inputType = U.GameType("UnityEngine.InputSystem.InputSystem");
        Type keyboardType = U.GameType("UnityEngine.InputSystem.Keyboard");
        Type mouseType = U.GameType("UnityEngine.InputSystem.Mouse");
        Type mouseStateType = U.GameType("UnityEngine.InputSystem.LowLevel.MouseState");
        Type mouseButtonType = U.GameType("UnityEngine.InputSystem.LowLevel.MouseButton");
        PropertyInfo currentKeyboard = keyboardType.GetProperty("current", BindingFlags.Public | BindingFlags.Static);
        PropertyInfo currentMouse = mouseType.GetProperty("current", BindingFlags.Public | BindingFlags.Static);
        MethodInfo setCurrentKeyboard = currentKeyboard.GetSetMethod(true);
        MethodInfo setCurrentMouse = currentMouse.GetSetMethod(true);
        MethodInfo addKeyboard = inputType.GetMethods(BindingFlags.Public | BindingFlags.Static)
            .First(method => method.Name == "AddDevice" && method.IsGenericMethodDefinition &&
                             method.GetParameters().Length == 1).MakeGenericMethod(keyboardType);
        MethodInfo removeKeyboard = inputType.GetMethods(BindingFlags.Public | BindingFlags.Static)
            .First(method => method.Name == "RemoveDevice" && method.GetParameters().Length == 1);
        object previousKeyboard = currentKeyboard.GetValue(null);
        object previousMouse = currentMouse.GetValue(null);
        object keyboard = addKeyboard.Invoke(null, new object[] { "Combat local input coverage" });
        MethodInfo addMouse = inputType.GetMethods(BindingFlags.Public | BindingFlags.Static)
            .First(method => method.Name == "AddDevice" && method.IsGenericMethodDefinition &&
                             method.GetParameters().Length == 1).MakeGenericMethod(mouseType);
        object mouse = addMouse.Invoke(null, new object[] { "Combat fire release coverage" });
        MethodInfo queueMouseState = inputType.GetMethods(BindingFlags.Public | BindingFlags.Static)
            .First(method => method.Name == "QueueStateEvent" && method.IsGenericMethodDefinition &&
                             method.GetParameters().Length == 3).MakeGenericMethod(mouseStateType);
        MethodInfo inputUpdate = inputType.GetMethod("Update", BindingFlags.Public | BindingFlags.Static,
            null, Type.EmptyTypes, null);
        MethodInfo withButton = mouseStateType.GetMethod("WithButton");
        void QueueMouse(bool held)
        {
            object state = Activator.CreateInstance(mouseStateType);
            state = withButton.Invoke(state, new[] { Enum.Parse(mouseButtonType, "Left"), (object)held });
            queueMouseState.Invoke(null, new[] { mouse, state, (object)(-1d) });
            inputUpdate.Invoke(null, null);
        }
        Assert.IsNotNull(combat);
        object originalLogging = U.Get(combat, "logUIInputBlocking");
        object[] originalState =
        {
            U.Get(combat, "clientWasUIBlocked"), U.Get(combat, "clientRequireFireRelease"),
            U.Get(combat, "clientPressedLatch"), U.Get(combat, "clientReloadLatch"),
            U.Get(combat, "nextClientSendTime"), U.Get(combat, "serverUIBlocked"),
            U.Get(combat, "serverTriggerHeld"), U.Get(combat, "serverPressed"),
            U.Get(combat, "serverReloadRequested")
        };
        try
        {
            U.Set(combat, "clientWasUIBlocked", false);
            U.Set(combat, "nextClientSendTime", 0f);
            U.Set(combat, "logUIInputBlocking", true);
            U.Call(bindingsType, "ClearGameplayBlocks");
            U.Call(keyboard, "MakeCurrent");
            U.Call(mouse, "MakeCurrent");
            QueueMouse(false);
            QueueMouse(true);
            U.Call(bindingsType, "PushGameplayBlock");
            LogAssert.Expect(LogType.Log, "[Zimbo Combat Input] Khóa input vì Inventory/Hotbar.");
            U.Call(combat, "SendLocalCombatInput");
            Assert.IsTrue((bool)U.Get(combat, "clientWasUIBlocked"),
                "Entering a blocked UI state must release local fire input.");

            U.Call(bindingsType, "PopGameplayBlock");
            Assert.IsTrue((bool)U.Get(combat, "clientRequireFireRelease"),
                "A held click during a UI lock requires release before firing again.");
            U.Set(combat, "clientPressedLatch", true);
            U.Set(combat, "clientReloadLatch", true);
            LogAssert.Expect(LogType.Log, "[Zimbo Combat Input] Đã rời vùng khóa input.");
            U.Call(combat, "SendLocalCombatInput");
            Assert.IsFalse((bool)U.Get(combat, "clientWasUIBlocked"),
                "Leaving a blocked UI state must resume combat input.");
            Assert.IsTrue((bool)U.Get(combat, "clientRequireFireRelease"),
                "Holding the mouse through the UI transition must not resume automatic fire.");

            QueueMouse(false);
            U.Set(combat, "nextClientSendTime", 0f);
            U.Set(combat, "clientPressedLatch", true);
            U.Set(combat, "clientReloadLatch", true);
            U.Call(combat, "SendLocalCombatInput");
            Assert.IsFalse((bool)U.Get(combat, "clientPressedLatch"));
            Assert.IsFalse((bool)U.Get(combat, "clientReloadLatch"));
            Assert.IsFalse((bool)U.Get(combat, "clientRequireFireRelease"));

            U.Call(bindingsType, "PushGameplayBlock");
            LogAssert.Expect(LogType.Log, "[Zimbo Combat Input] Khóa input vì Inventory/Hotbar.");
            U.Call(combat, "SendLocalCombatInput");
            Assert.IsFalse((bool)U.Get(combat, "clientRequireFireRelease"),
                "A UI lock entered with the mouse already released must not wait for another release.");
            U.Call(bindingsType, "PopGameplayBlock");
            LogAssert.Expect(LogType.Log, "[Zimbo Combat Input] Đã rời vùng khóa input.");
            U.Call(combat, "SendLocalCombatInput");

            U.Set(combat, "clientPressedLatch", true);
            U.Set(combat, "nextClientSendTime", Time.unscaledTime + 10f);
            U.Call(combat, "SendLocalCombatInput");
            Assert.IsTrue((bool)U.Get(combat, "clientPressedLatch"),
                "Rate-limited input remains latched until the next network send window.");
        }
        finally
        {
            U.Call(bindingsType, "ClearGameplayBlocks");
            setCurrentKeyboard.Invoke(null, new[] { previousKeyboard });
            setCurrentMouse.Invoke(null, new[] { previousMouse });
            removeKeyboard.Invoke(null, new[] { keyboard });
            removeKeyboard.Invoke(null, new[] { mouse });
            U.Set(combat, "logUIInputBlocking", originalLogging);
            U.Set(combat, "clientWasUIBlocked", originalState[0]);
            U.Set(combat, "clientRequireFireRelease", originalState[1]);
            U.Set(combat, "clientPressedLatch", originalState[2]);
            U.Set(combat, "clientReloadLatch", originalState[3]);
            U.Set(combat, "nextClientSendTime", originalState[4]);
            U.Set(combat, "serverUIBlocked", originalState[5]);
            U.Set(combat, "serverTriggerHeld", originalState[6]);
            U.Set(combat, "serverPressed", originalState[7]);
            U.Set(combat, "serverReloadRequested", originalState[8]);
        }
    }

    [Test]
    public void CORE05_DebugOverlay_PreservesVisibilityAndResetsStatics()
    {
        Type overlayType = U.GameType("ZimboDebugOverlay");
        Assert.IsFalse((bool)U.Call(overlayType, "ShouldToggle", false, 7, 6));
        Assert.IsTrue((bool)U.Call(overlayType, "ShouldToggle", true, 7, 6));
        Assert.IsFalse((bool)U.Call(overlayType, "ShouldToggle", true, 7, 7),
            "F3 may only toggle the overlay once per frame.");

        object originalVisible = U.Get(overlayType, "visible");
        object originalFrame = U.Get(overlayType, "toggledFrame");
        Type inputType = U.GameType("UnityEngine.InputSystem.InputSystem");
        Type keyboardType = U.GameType("UnityEngine.InputSystem.Keyboard");
        System.Reflection.PropertyInfo currentKeyboard = keyboardType.GetProperty(
            "current", BindingFlags.Public | BindingFlags.Static);
        MethodInfo setCurrentKeyboard = currentKeyboard.GetSetMethod(true);
        MethodInfo addKeyboard = inputType.GetMethods(BindingFlags.Public | BindingFlags.Static)
            .First(method => method.Name == "AddDevice" && method.IsGenericMethod &&
                method.GetGenericArguments().Length == 1 && method.GetParameters().Length == 1)
            .MakeGenericMethod(keyboardType);
        MethodInfo removeKeyboard = inputType.GetMethods(BindingFlags.Public | BindingFlags.Static)
            .First(method => method.Name == "RemoveDevice" && method.GetParameters().Length == 1 &&
                method.GetParameters()[0].ParameterType.IsAssignableFrom(keyboardType));
        object previousKeyboard = currentKeyboard.GetValue(null);
        object testKeyboard = null;
        try
        {
            testKeyboard = addKeyboard.Invoke(null, new object[] { "DebugOverlayCoverage" });
            U.Call(testKeyboard, "MakeCurrent");
            Assert.AreSame(testKeyboard, currentKeyboard.GetValue(null));
            U.Set(overlayType, "visible", false);
            setCurrentKeyboard.Invoke(null, new object[] { null });
            Assert.IsFalse((bool)U.Get(overlayType, "Visible"),
                "Without a keyboard the overlay remains in its current state.");
            setCurrentKeyboard.Invoke(null, new[] { testKeyboard });
            U.Set(overlayType, "visible", false);
            U.Set(overlayType, "toggledFrame", Time.frameCount);
            Assert.IsFalse((bool)U.Get(overlayType, "Visible"),
                "An available keyboard with F3 released must leave visibility unchanged.");

            U.Set(overlayType, "visible", false);
            U.Set(overlayType, "toggledFrame", Time.frameCount);
            Assert.IsFalse((bool)U.Get(overlayType, "Visible"));
            U.Set(overlayType, "visible", true);
            Assert.IsTrue((bool)U.Get(overlayType, "Visible"));
            U.Call(overlayType, "ResetStatics");
            Assert.IsFalse((bool)U.Get(overlayType, "visible"));
            Assert.AreEqual(-1, U.Get(overlayType, "toggledFrame"));
        }
        finally
        {
            setCurrentKeyboard.Invoke(null, new[] { previousKeyboard });
            if (testKeyboard != null)
                removeKeyboard.Invoke(null, new[] { testKeyboard });
            U.Set(overlayType, "visible", originalVisible);
            U.Set(overlayType, "toggledFrame", originalFrame);
        }
    }

    [Test]
    public void CORE05_RewardDirector_EnsureInstanceCoversExistingQuitAndCreatePaths()
    {
        Type type = U.GameType("ZimboOnlineRewardDirector");
        System.Reflection.PropertyInfo instanceProperty = type.GetProperty(
            "Instance", BindingFlags.Public | BindingFlags.Static);
        MethodInfo setInstance = instanceProperty.GetSetMethod(true);
        object originalInstance = instanceProperty.GetValue(null);
        object originalQuitting = U.Get(type, "applicationQuitting");
        GameObject existingRoot = null;
        GameObject duplicateRoot = null;
        GameObject createdRoot = null;

        try
        {
            setInstance.Invoke(null, new object[] { null });
            U.Set(type, "applicationQuitting", true);
            Assert.IsNull(U.Call(type, "EnsureInstance"),
                "The director must not be created during application shutdown.");

            U.Set(type, "applicationQuitting", false);
            existingRoot = new GameObject("Existing reward director coverage");
            Component existing = existingRoot.AddComponent(type);
            Assert.AreSame(existing, instanceProperty.GetValue(null));
            Assert.AreSame(existing, U.Call(type, "EnsureInstance"),
                "An already cached director instance should be returned directly.");

            duplicateRoot = new GameObject("Duplicate reward director coverage");
            Component duplicate = duplicateRoot.AddComponent(type);
            Assert.IsFalse(((Behaviour)duplicate).enabled);
            Assert.AreSame(existing, instanceProperty.GetValue(null));

            UnityEngine.Object.DestroyImmediate(duplicateRoot);
            duplicateRoot = null;
            setInstance.Invoke(null, new object[] { null });
            Assert.AreSame(existing, U.Call(type, "EnsureInstance"),
                "An existing scene director should be reused.");

            UnityEngine.Object.DestroyImmediate(existingRoot);
            existingRoot = null;
            setInstance.Invoke(null, new object[] { null });

            object created = U.Call(type, "EnsureInstance");
            Assert.IsNotNull(created);
            createdRoot = ((Component)created).gameObject;
            Assert.AreEqual("Zimbo Reward Director (Auto)", createdRoot.name);
            Assert.AreSame(created, instanceProperty.GetValue(null));
        }
        finally
        {
            if (existingRoot)
                UnityEngine.Object.DestroyImmediate(existingRoot);
            if (duplicateRoot)
                UnityEngine.Object.DestroyImmediate(duplicateRoot);
            if (createdRoot)
                UnityEngine.Object.DestroyImmediate(createdRoot);
            setInstance.Invoke(null, new[] { originalInstance });
            U.Set(type, "applicationQuitting", originalQuitting);
        }
    }

    [Test]
    public void CORE05_EnemyAttack_MapsKnockbackDirectionsAndOptionalMissLog()
    {
        Type attackType = U.GameType("ZimboEnemyAttack");
        Assert.AreEqual("Right", U.Call(attackType, "GetDirectionName", Vector3.right));
        Assert.AreEqual("Left", U.Call(attackType, "GetDirectionName", Vector3.left));
        Assert.AreEqual("Up", U.Call(attackType, "GetDirectionName", Vector3.forward));
        Assert.AreEqual("Down", U.Call(attackType, "GetDirectionName", Vector3.back));

        GameObject root = new GameObject("Enemy attack miss log coverage");
        root.SetActive(false);
        try
        {
            Component attack = root.AddComponent(attackType);
            U.Call(attack, "LogMiss", "test miss");
            U.Set(attack, "logAttackEvents", true);
            LogAssert.Expect(LogType.Log, "[Zimbo M04] Enemy attack miss log coverage đánh trượt: test miss");
            U.Call(attack, "LogMiss", "test miss");
        }
        finally
        {
            UnityEngine.Object.DestroyImmediate(root);
        }
    }

    [Test]
    public void CORE05_OnlineWeaponCombat_MapsProjectileTypesAndEnableFlags()
    {
        Type combatType = U.GameType("ZimboOnlineWeaponCombat");
        Type projectileType = U.GameType("ZimboProjectile");
        Type weaponType = U.GameType("WeaponType");
        GameObject combatObject = new GameObject("Weapon projectile mapping coverage");
        combatObject.SetActive(false);
        GameObject[] projectileObjects = new GameObject[3];
        try
        {
            Component combat = combatObject.AddComponent(combatType);
            string[] names = { "Pistol", "Rifle", "Shotgun" };
            string[] fields = { "pistolProjectilePrefab", "akProjectilePrefab", "shotgunProjectilePrefab" };
            for (int i = 0; i < names.Length; i++)
            {
                projectileObjects[i] = new GameObject("Projectile " + names[i]);
                projectileObjects[i].SetActive(false);
                Component projectile = projectileObjects[i].AddComponent(projectileType);
                U.Set(combat, fields[i], projectile);
                object kind = Enum.Parse(weaponType, names[i]);
                Assert.AreSame(projectile, U.Call(combat, "GetProjectilePrefab", kind));
                Assert.IsTrue((bool)U.Call(combat, "ShouldSpawnProjectiles", kind));
            }

            U.Set(combat, "enableAKProjectiles", false);
            U.Set(combat, "enablePistolProjectiles", false);
            U.Set(combat, "enableShotgunProjectiles", false);
            foreach (string name in names)
                Assert.IsFalse((bool)U.Call(combat, "ShouldSpawnProjectiles", Enum.Parse(weaponType, name)));

            object melee = Enum.Parse(weaponType, "Melee");
            Assert.IsNull(U.Call(combat, "GetProjectilePrefab", melee));
            Assert.IsFalse((bool)U.Call(combat, "ShouldSpawnProjectiles", melee));
        }
        finally
        {
            UnityEngine.Object.DestroyImmediate(combatObject);
            foreach (GameObject projectile in projectileObjects)
                if (projectile)
                    UnityEngine.Object.DestroyImmediate(projectile);
        }
    }

    [UnityTest]
    public System.Collections.IEnumerator CORE05_PlayerBridge_CleansUpRuntimeObjectAfterDespawn()
    {
        GameObject runtimePlayer = new GameObject("Runtime player cleanup coverage");
        runtimePlayer.AddComponent(U.GameType("ZimboOnlinePlayerBridge"));
        Component bridge = runtimePlayer.GetComponent(U.GameType("ZimboOnlinePlayerBridge"));
        System.Collections.IEnumerator registration = U.Call(bridge,
            "RegisterSessionAfterSpawn") as System.Collections.IEnumerator;
        Assert.IsTrue(registration.MoveNext());
        Assert.IsFalse(registration.MoveNext(),
            "A despawned or non-owner bridge must not register a session token.");
        System.Collections.IEnumerator cleanup = U.Call(bridge,
            "CleanupRuntimePlayerAfterDespawn") as System.Collections.IEnumerator;
        Assert.IsNotNull(cleanup);

        Assert.IsTrue(cleanup.MoveNext(), "Cleanup waits one frame for NGO despawn to finish.");
        Assert.IsFalse(cleanup.MoveNext(), "An unspawned runtime player should be destroyed.");
        yield return null;
        Assert.IsTrue(runtimePlayer == null, "The old runtime player should be removed after the frame.");
    }

    [UnityTest]
    public System.Collections.IEnumerator CORE05_OnlineSurvival_DeathTimersHandleUnsetAndActiveDeathTime()
    {
        yield return U.LoadWorldTime();
        GameObject player = U.LocalPlayerGameObject();
        Component survival = player.GetComponent(U.GameType("ZimboOnlinePlayerSurvival"));
        Assert.IsNotNull(survival);
        object deathTime = U.Get(survival, "syncedDeathTime");
        PropertyInfo valueProperty = deathTime.GetType().GetProperty("Value");
        object originalDeathTime = valueProperty.GetValue(deathTime);
        float originalAutoRespawn = (float)U.Get(survival, "autoRespawnSeconds");
        try
        {
            valueProperty.SetValue(deathTime, -1d);
            Assert.AreEqual(0f, U.Get(survival, "ReviveSecondsLeft"));
            Assert.AreEqual(0f, U.Get(survival, "AutoRespawnSecondsLeft"));

            valueProperty.SetValue(deathTime, U.Call(survival, "NowTime"));
            Assert.Greater((float)U.Get(survival, "ReviveSecondsLeft"), 0f);
            Assert.Greater((float)U.Get(survival, "AutoRespawnSecondsLeft"), 0f);

            U.Set(survival, "autoRespawnSeconds", 0f);
            Assert.AreEqual(0f, U.Get(survival, "AutoRespawnSecondsLeft"));
        }
        finally
        {
            valueProperty.SetValue(deathTime, originalDeathTime);
            U.Set(survival, "autoRespawnSeconds", originalAutoRespawn);
        }
    }

    [UnityTest]
    public System.Collections.IEnumerator CORE05_Survival_FoodUseCompletesAfterDurationAndRestoresStats()
    {
        yield return U.LoadWorldTime();
        GameObject player = U.LocalPlayerGameObject();
        Component survival = player.GetComponent(U.GameType("ZimboOnlinePlayerSurvival"));
        Component inventory = player.GetComponent(U.GameType("ZimboOnlineInventory"));
        Assert.IsNotNull(survival);
        Assert.IsNotNull(inventory);
        object database = U.Get(inventory, "Database");
        object food = ((System.Collections.IEnumerable)U.Get(database, "Items"))
            .Cast<object>()
            .FirstOrDefault(item => (bool)U.Get(item, "IsFoodOrDrink") &&
                ((float)U.Get(item, "HungerRestore") > 0f ||
                 (float)U.Get(item, "ThirstRestore") > 0f));
        Assert.IsNotNull(food, "Item database needs a food/drink definition with a stat restore.");
        string itemId = (string)U.Get(food, "ItemId");
        int originalCount = (int)U.Call(inventory, "CountItem", itemId);
        object hunger = U.Get(survival, "syncedHunger");
        object thirst = U.Get(survival, "syncedThirst");
        PropertyInfo hungerValue = hunger.GetType().GetProperty("Value");
        PropertyInfo thirstValue = thirst.GetType().GetProperty("Value");
        object originalHunger = hungerValue.GetValue(hunger);
        object originalThirst = thirstValue.GetValue(thirst);
        object selectedHotbar = U.Get(inventory, "selectedHotbar");
        PropertyInfo selectedValue = selectedHotbar.GetType().GetProperty("Value");
        object originalSelected = selectedValue.GetValue(selectedHotbar);
        bool inventoryWasReady = (bool)U.Get(inventory, "IsPersistenceReady");

        try
        {
            U.Call(inventory, "MarkPersistenceReadyServer");
            Assert.AreEqual(1, U.Call(inventory, "TryAddItemServer", itemId, 1),
                "The test food should be inserted into the Host inventory.");
            hungerValue.SetValue(hunger, 40f);
            thirstValue.SetValue(thirst, 40f);

            Assert.AreEqual("Started", U.Call(survival, "TryStartUseItemServer", itemId, -2).ToString());
            Assert.IsTrue((bool)U.Get(survival, "IsUsing"));
            Assert.AreEqual("Busy", U.Call(survival, "TryStartUseItemServer", itemId, -2).ToString(),
                "A second use must be rejected while the first item is being consumed.");

            U.Call(survival, "ServerUseTick");
            Assert.IsTrue((bool)U.Get(survival, "IsUsing"),
                "The item must not be consumed before its use duration finishes.");
            object useEnd = U.Get(survival, "syncedUseEnd");
            useEnd.GetType().GetProperty("Value")
                .SetValue(useEnd, (double)U.Call(survival, "NowTime") - 1d);
            U.Call(survival, "ServerUseTick");

            Assert.IsFalse((bool)U.Get(survival, "IsUsing"));
            Assert.AreEqual(originalCount, U.Call(inventory, "CountItem", itemId),
                "Completing use consumes exactly the one test item.");
            Assert.GreaterOrEqual((float)hungerValue.GetValue(hunger), 40f);
            Assert.GreaterOrEqual((float)thirstValue.GetValue(thirst), 40f);
            Assert.Less((float)U.Get(survival, "UseProgress01"), 0.01f,
                "A completed use clears the replicated progress state.");

            Assert.AreEqual("NotUsable", U.Call(survival, "TryStartUseItemServer", "missing.food", -2).ToString(),
                "A missing item must not start a use transaction.");
            Assert.AreEqual(1, U.Call(inventory, "TryAddItemServer", itemId, 1));
            selectedValue.SetValue(selectedHotbar, 0);
            Assert.AreEqual("Started", U.Call(survival, "TryStartUseItemServer", itemId, 0).ToString());
            selectedValue.SetValue(selectedHotbar, 1);
            U.Call(survival, "ServerUseTick");
            Assert.IsFalse((bool)U.Get(survival, "IsUsing"),
                "Changing the selected hotbar slot cancels a normal consume transaction.");
            Assert.AreEqual(originalCount + 1, U.Call(inventory, "CountItem", itemId),
                "Cancelling use must preserve the item in the inventory.");
        }
        finally
        {
            U.Call(survival, "CancelUseServer", false);
            selectedValue.SetValue(selectedHotbar, originalSelected);
            int remaining = (int)U.Call(inventory, "CountItem", itemId);
            if (remaining > originalCount)
                U.Call(inventory, "TryRemoveItemServer", itemId, remaining - originalCount);
            if (!inventoryWasReady)
                U.Call(inventory, "ClearPersistenceReadyServer");
            hungerValue.SetValue(hunger, originalHunger);
            thirstValue.SetValue(thirst, originalThirst);
        }
    }

    [UnityTest]
    public System.Collections.IEnumerator CORE05_Survival_ServerTickDamagesOnlyAfterStarvationInterval()
    {
        yield return U.LoadWorldTime();
        GameObject player = U.LocalPlayerGameObject();
        Component survival = player.GetComponent(U.GameType("ZimboOnlinePlayerSurvival"));
        Component health = player.GetComponent(U.GameType("ZimboOnlinePlayerHealth"));
        Component movement = player.GetComponent(U.GameType("ZimboPlayerMovement"));
        Assert.IsNotNull(survival);
        Assert.IsNotNull(health);
        Assert.IsNotNull(movement);

        object hunger = U.Get(survival, "syncedHunger");
        object thirst = U.Get(survival, "syncedThirst");
        PropertyInfo hungerValue = hunger.GetType().GetProperty("Value");
        PropertyInfo thirstValue = thirst.GetType().GetProperty("Value");
        object originalHunger = hungerValue.GetValue(hunger);
        object originalThirst = thirstValue.GetValue(thirst);
        float originalHealth = (float)U.Get(health, "CurrentHealth");
        float originalStarvationTimer = (float)U.Get(survival, "starvationTimer");
        int originalStarvationTick = (int)U.Get(survival, "starvationTick");
        float originalPendingHunger = (float)U.Get(survival, "pendingHungerDrain");
        float originalPendingThirst = (float)U.Get(survival, "pendingThirstDrain");
        float originalHungerRate = (float)U.Get(survival, "hungerDrainPerMinute");
        float originalThirstRate = (float)U.Get(survival, "thirstDrainPerMinute");
        float originalDamageRate = (float)U.Get(survival, "starvationDamagePerSecond");
        float originalRecordInterval = (float)U.Get(survival, "recordInterval");
        float originalRecordTimer = (float)U.Get(survival, "recordTimer");
        float originalSpeed = (float)U.Get(movement, "ExternalSpeedMultiplier");

        try
        {
            U.Set(survival, "hungerDrainPerMinute", 0f);
            U.Set(survival, "thirstDrainPerMinute", 0f);
            U.Set(survival, "starvationDamagePerSecond", 1f);
            U.Set(survival, "starvationTimer", 0f);
            U.Set(survival, "pendingHungerDrain", 0f);
            U.Set(survival, "pendingThirstDrain", 0f);
            U.Set(survival, "recordInterval", 1000f);
            U.Set(survival, "recordTimer", 0f);
            hungerValue.SetValue(hunger, 0f);
            thirstValue.SetValue(thirst, 0f);

            U.Call(survival, "ServerTick", 0.5f);
            Assert.AreEqual(originalHealth, (float)U.Get(health, "CurrentHealth"), 0.01f,
                "Starvation damage should wait until its one-second interval elapses.");
            U.Call(survival, "ServerTick", 0.5f);
            Assert.AreEqual(originalHealth - 2f, (float)U.Get(health, "CurrentHealth"), 0.05f,
                "When hunger and thirst are both empty, one tick damages twice the configured rate.");
            Assert.AreEqual(originalStarvationTick + 1, U.Get(survival, "starvationTick"));

            hungerValue.SetValue(hunger, 20f);
            thirstValue.SetValue(thirst, 20f);
            U.Call(survival, "ServerTick", 0.25f);
            Assert.AreEqual(0f, (float)U.Get(survival, "starvationTimer"), 0.001f,
                "Recovering both stats resets the starvation accumulator.");
            Assert.AreEqual(originalHealth - 2f, (float)U.Get(health, "CurrentHealth"), 0.05f);
        }
        finally
        {
            float healthToRestore = Mathf.Max(0f, originalHealth - (float)U.Get(health, "CurrentHealth"));
            if (healthToRestore > 0f)
                U.Call(health, "HealOnServer", healthToRestore,
                    Enum.Parse(U.GameType("ZimboHealingSource"), "Bandage"));
            hungerValue.SetValue(hunger, originalHunger);
            thirstValue.SetValue(thirst, originalThirst);
            U.Set(survival, "starvationTimer", originalStarvationTimer);
            U.Set(survival, "starvationTick", originalStarvationTick);
            U.Set(survival, "pendingHungerDrain", originalPendingHunger);
            U.Set(survival, "pendingThirstDrain", originalPendingThirst);
            U.Set(survival, "hungerDrainPerMinute", originalHungerRate);
            U.Set(survival, "thirstDrainPerMinute", originalThirstRate);
            U.Set(survival, "starvationDamagePerSecond", originalDamageRate);
            U.Set(survival, "recordInterval", originalRecordInterval);
            U.Set(survival, "recordTimer", originalRecordTimer);
            movement.GetType().GetProperty("ExternalSpeedMultiplier")
                .SetValue(movement, originalSpeed);
        }
    }

    [UnityTest]
    public System.Collections.IEnumerator CORE05_WorldPlayerStatsStore_ClonesOrdersAndNormalizesSnapshots()
    {
        yield return U.LoadWorldTime();
        Type storeType = U.GameType("ZimboOnlineWorldPlayerStatsStore");
        Type dataType = U.GameType("ZimboPlayerStatsData");
        Component store = U.Call(storeType, "EnsureInstance") as Component;
        Assert.IsNotNull(store);
        string originalState = (string)U.Call(store, "CaptureWorldState");
        System.Collections.IDictionary stats = U.Get(store, "stats") as System.Collections.IDictionary;

        object MakeData(string id, int money, int xp, int level, string cards)
        {
            object data = Activator.CreateInstance(dataType);
            U.Set(data, "id", id);
            U.Set(data, "hunger", 42f);
            U.Set(data, "thirst", 67f);
            U.Set(data, "money", money);
            U.Set(data, "xp", xp);
            U.Set(data, "level", level);
            U.Set(data, "pendingCards", 2);
            U.Set(data, "cards", cards);
            return data;
        }

        try
        {
            stats.Clear();
            Assert.IsFalse((bool)U.Call(store, "TryGetServer", new object[] { " ", null }));
            Assert.IsFalse((bool)U.Call(store, "TryGetServer", new object[] { "missing.stats", null }));
            U.Call(store, "RecordServer", new object[] { null });
            U.Call(store, "RecordServer", MakeData(" ", 0, 0, 1, ""));
            Assert.AreEqual(0, stats.Count);

            object original = MakeData("stats-b", 120, 45, 3, "card.a,card.b");
            U.Call(store, "RecordServer", original);
            U.Set(original, "money", 9999);
            object[] foundArgs = { "stats-b", null };
            Assert.IsTrue((bool)U.Call(store, "TryGetServer", foundArgs));
            object found = foundArgs[1];
            Assert.AreEqual(120, U.Get(found, "money"),
                "The store keeps a copy rather than the caller's mutable object.");
            U.Set(found, "money", 8888);
            foundArgs = new object[] { "stats-b", null };
            Assert.IsTrue((bool)U.Call(store, "TryGetServer", foundArgs));
            Assert.AreEqual(120, U.Get(foundArgs[1], "money"),
                "Reads must return an independent copy.");

            U.Call(store, "RecordServer", MakeData("stats-a", 7, 9, 1, ""));
            stats["invalid.stats"] = MakeData(" ", 1, 0, 1, "");
            stats["null.stats"] = null;
            string snapshot = (string)U.Call(store, "CaptureWorldState");
            Assert.IsFalse(snapshot.Contains("invalid.stats"));
            Assert.IsFalse(snapshot.Contains("null.stats"));
            Assert.Less(snapshot.IndexOf("stats-a", StringComparison.Ordinal),
                snapshot.IndexOf("stats-b", StringComparison.Ordinal));
            U.Call(store, "ApplyWorldState", snapshot);
            Assert.AreEqual(2, stats.Count);

            const string normalizedState =
                "{\"version\":1,\"entries\":[{\"id\":\"stats-normalized\",\"level\":0,\"cards\":null},{\"id\":\" \",\"level\":3}]}";
            U.Call(store, "ApplyWorldState", normalizedState);
            Assert.AreEqual(1, stats.Count);
            object normalized = stats["stats-normalized"];
            Assert.AreEqual(1, U.Get(normalized, "level"));
            Assert.AreEqual(string.Empty, U.Get(normalized, "cards"));

            Assert.Throws<InvalidOperationException>(
                () => U.Call(store, "ApplyWorldState", "{\"version\":2,\"entries\":[]}"));
            Assert.AreEqual(1, stats.Count,
                "Invalid document headers must not erase the current snapshot.");

            U.Call(store, "InitializeForNewWorld");
            Assert.AreEqual(0, stats.Count);
        }
        finally
        {
            U.Call(store, "ApplyWorldState", originalState);
        }
    }

    [Test]
    public void CORE05_WorldPlayerStatsStore_EnsureInstanceCoversLifecyclePaths()
    {
        Type type = U.GameType("ZimboOnlineWorldPlayerStatsStore");
        System.Reflection.PropertyInfo instanceProperty = type.GetProperty(
            "Instance", BindingFlags.Public | BindingFlags.Static);
        MethodInfo setInstance = instanceProperty.GetSetMethod(true);
        object originalInstance = instanceProperty.GetValue(null);
        object originalQuitting = U.Get(type, "applicationQuitting");
        GameObject existingRoot = null;
        GameObject duplicateRoot = null;
        GameObject createdRoot = null;

        try
        {
            setInstance.Invoke(null, new object[] { null });
            U.Set(type, "applicationQuitting", true);
            Assert.IsNull(U.Call(type, "EnsureInstance"));

            U.Set(type, "applicationQuitting", false);
            existingRoot = new GameObject("Existing player stats store coverage");
            Component existing = existingRoot.AddComponent(type);
            Assert.AreSame(existing, instanceProperty.GetValue(null));
            Assert.AreSame(existing, U.Call(type, "EnsureInstance"));

            duplicateRoot = new GameObject("Duplicate player stats store coverage");
            Component duplicate = duplicateRoot.AddComponent(type);
            Assert.IsFalse(((Behaviour)duplicate).enabled);
            Assert.AreSame(existing, instanceProperty.GetValue(null));

            UnityEngine.Object.DestroyImmediate(duplicateRoot);
            duplicateRoot = null;
            setInstance.Invoke(null, new object[] { null });
            Assert.AreSame(existing, U.Call(type, "EnsureInstance"));

            UnityEngine.Object.DestroyImmediate(existingRoot);
            existingRoot = null;
            setInstance.Invoke(null, new object[] { null });
            object created = U.Call(type, "EnsureInstance");
            Assert.IsNotNull(created);
            createdRoot = ((Component)created).gameObject;
            Assert.AreEqual("Zimbo Player Stats Store (Auto)", createdRoot.name);
            Assert.AreSame(created, instanceProperty.GetValue(null));
        }
        finally
        {
            if (existingRoot)
                UnityEngine.Object.DestroyImmediate(existingRoot);
            if (duplicateRoot)
                UnityEngine.Object.DestroyImmediate(duplicateRoot);
            if (createdRoot)
                UnityEngine.Object.DestroyImmediate(createdRoot);
            setInstance.Invoke(null, new[] { originalInstance });
            U.Set(type, "applicationQuitting", originalQuitting);
        }
    }

    [UnityTest]
    public System.Collections.IEnumerator CORE05_SaveStores_DoNotRegisterOnClient()
    {
        yield return U.LoadWorldTime();
        Type networkType = U.GameType("Unity.Netcode.NetworkManager");
        object network = U.Get(networkType, "Singleton");
        Assert.IsNotNull(network);
        Assert.IsTrue((bool)U.Get(network, "IsListening"));
        Assert.IsTrue((bool)U.Get(network, "IsServer"));

        object connectionManager = U.Get(network, "ConnectionManager");
        object localClient = U.Get(connectionManager, "LocalClient");
        System.Reflection.PropertyInfo isServerProperty = localClient.GetType().GetProperty(
            "IsServer", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
        MethodInfo setIsServer = isServerProperty.GetSetMethod(true);
        bool originalServerState = (bool)isServerProperty.GetValue(localClient);

        Type statsType = U.GameType("ZimboOnlineWorldPlayerStatsStore");
        Type positionType = U.GameType("ZimboOnlineWorldPlayerPositionStore");
        Component stats = U.Call(statsType, "EnsureInstance") as Component;
        Component position = U.Get(positionType, "Instance") as Component;
        Assert.IsNotNull(stats);
        Assert.IsNotNull(position);
        bool statsWasRegistered = (bool)U.Get(stats, "registered");
        bool positionWasRegistered = (bool)U.Get(position, "registered");

        try
        {
            setIsServer.Invoke(localClient, new object[] { false });
            Assert.IsFalse((bool)U.Get(network, "IsServer"));
            U.Call(stats, "TryRegister");
            U.Call(position, "TryRegister");
            Assert.AreEqual(statsWasRegistered, U.Get(stats, "registered"));
            Assert.AreEqual(positionWasRegistered, U.Get(position, "registered"));
        }
        finally
        {
            setIsServer.Invoke(localClient, new object[] { originalServerState });
        }
        Assert.IsTrue((bool)U.Get(network, "IsServer"),
            "The Host network role must be restored after the client-guard check.");
    }

    [Test]
    public void CORE05_InventorySlot_InitializeMigratesLegacyVisualsAndLabels()
    {
        Type slotType = U.GameType("ZimboInventorySlotView");
        Type tmpType = Type.GetType("TMPro.TextMeshProUGUI, Unity.TextMeshPro");
        GameObject root = new GameObject("Inventory slot initialize coverage",
            typeof(RectTransform), typeof(Image));
        GameObject legacySelection = new GameObject("Legacy selection visual");
        GameObject nameRoot = new GameObject("Legacy item name", typeof(RectTransform));
        GameObject numberRoot = new GameObject("Hotbar slot number", typeof(RectTransform));
        Texture2D texture = new Texture2D(2, 2);
        Sprite sprite = Sprite.Create(texture, new Rect(0f, 0f, 2f, 2f), Vector2.one * 0.5f);
        try
        {
            Image background = root.GetComponent<Image>();
            background.sprite = sprite;
            Component itemName = nameRoot.AddComponent(tmpType);
            Component slotNumber = numberRoot.AddComponent(tmpType);
            itemName.GetType().GetProperty("text").SetValue(itemName, "Old name");
            slotNumber.GetType().GetProperty("text").SetValue(slotNumber, "Old number");
            Component slot = root.AddComponent(slotType);
            U.Set(slot, "slotBackground", null);
            U.Set(slot, "normalSprite", null);
            U.Set(slot, "selectionVisual", legacySelection);
            U.Set(slot, "itemNameText", itemName);
            U.Set(slot, "slotNumberText", slotNumber);

            U.Call(slot, "Initialize", null, true, 2);

            Assert.AreSame(background, U.Get(slot, "slotBackground"));
            Assert.AreSame(sprite, U.Get(slot, "normalSprite"));
            Assert.IsFalse(legacySelection.activeSelf);
            Assert.AreEqual(string.Empty, U.Get(itemName, "text"));
            Assert.IsFalse((bool)U.Get(itemName, "enabled"));
            Assert.AreEqual("3", U.Get(slotNumber, "text"));
        }
        finally
        {
            UnityEngine.Object.DestroyImmediate(root);
            UnityEngine.Object.DestroyImmediate(legacySelection);
            UnityEngine.Object.DestroyImmediate(nameRoot);
            UnityEngine.Object.DestroyImmediate(numberRoot);
            UnityEngine.Object.DestroyImmediate(sprite);
            UnityEngine.Object.DestroyImmediate(texture);
        }
    }

    [Test]
    public void CORE05_DeathAnimation_ValidatesVariantsFacingAndWeaponFrames()
    {
        Type deathType = U.GameType("ZimboPlayerDeathAnimation");
        Type movementType = U.GameType("ZimboPlayerMovement");
        Type animationType = U.GameType("WeaponAnimation");
        var root = new GameObject("Death animation helper coverage");
        root.SetActive(false);
        root.AddComponent(movementType);
        Component death = root.AddComponent(deathType);
        Component movement = root.GetComponent(movementType);
        Texture2D texture = new Texture2D(2, 2);
        Sprite sprite = Sprite.Create(texture, new Rect(0, 0, 2, 2), Vector2.one * 0.5f);
        try
        {
            U.Set(death, "showBloodEffects", false);
            Assert.AreEqual(1, Convert.ToInt32(U.Call(death, "ChooseDeathVariant")));
            U.Set(death, "showBloodEffects", true);
            U.Set(death, "editorForcedNextVariant", 2);
            Assert.AreEqual(2, Convert.ToInt32(U.Call(death, "ChooseDeathVariant")));
            Assert.AreEqual(0, U.Get(death, "editorForcedNextVariant"));
            U.Set(death, "editorForcedNextVariant", 3);
            Assert.AreEqual(3, Convert.ToInt32(U.Call(death, "ChooseDeathVariant")));
            for (int i = 0; i < 32; i++)
            {
                int variant = Convert.ToInt32(U.Call(death, "ChooseDeathVariant"));
                Assert.Contains(variant, new[] { 2, 3 });
            }
            Assert.AreEqual("Death_Unarmed_Left", U.Call(deathType, "GetStateName", 1, false, true));
            Assert.AreEqual("Death3_Armed_Right", U.Call(deathType, "GetStateName", 3, true, false));

            Assert.IsFalse((bool)U.Call(deathType, "ValidWeaponDeath", new object[] { null }));
            object animation = Activator.CreateInstance(animationType);
            U.Set(animation, "frames", null);
            Assert.IsFalse((bool)U.Call(deathType, "ValidWeaponDeath", animation));
            U.Set(animation, "frames", Array.Empty<Sprite>());
            Assert.IsFalse((bool)U.Call(deathType, "ValidWeaponDeath", animation));
            U.Set(animation, "frames", new Sprite[] { sprite, null });
            Assert.IsFalse((bool)U.Call(deathType, "ValidWeaponDeath", animation));
            U.Set(animation, "frames", new[] { sprite, sprite });
            Assert.IsTrue((bool)U.Call(deathType, "ValidWeaponDeath", animation));

            Assert.IsFalse((bool)U.Call(death, "IsFacingLeft"), "No movement component defaults to right-facing.");
            U.Set(death, "playerMovement", movement);
            PropertyInfo facing = movementType.GetProperty("FacingDirection");
            PropertyInfo aim = movementType.GetProperty("AimDirectionWorldXZ");
            facing.GetSetMethod(true).Invoke(movement, new object[] { "Left" });
            Assert.IsTrue((bool)U.Call(death, "IsFacingLeft"));
            facing.GetSetMethod(true).Invoke(movement, new object[] { "Right" });
            Assert.IsFalse((bool)U.Call(death, "IsFacingLeft"));
            facing.GetSetMethod(true).Invoke(movement, new object[] { "Up" });
            aim.GetSetMethod(true).Invoke(movement, new object[] { Vector3.left });
            Assert.IsTrue((bool)U.Call(death, "IsFacingLeft"),
                "Up/down sprites choose their death side from the last horizontal aim.");
            aim.GetSetMethod(true).Invoke(movement, new object[] { Vector3.right });
            Assert.IsFalse((bool)U.Call(death, "IsFacingLeft"));

            U.Call(death, "SetBloodEffectsEnabled", false);
            Assert.IsFalse((bool)U.Get(death, "BloodEffectsEnabled"));
            LogAssert.Expect(LogType.Error, "[Zimbo Death] Thiếu Body Animator hợp lệ tại Player/Visual/Body.");
            U.Call(death, "BeginDeath");
            Assert.IsFalse((bool)U.Get(death, "IsPlayingDeath"),
                "Death must not begin without a usable body animator.");
            U.Call(death, "SynchronizeLifeState");
        }
        finally
        {
            UnityEngine.Object.DestroyImmediate(root);
            UnityEngine.Object.DestroyImmediate(sprite);
            UnityEngine.Object.DestroyImmediate(texture);
        }
    }

    [UnityTest]
    public IEnumerator CORE05_PlayerDeathAnimation_StartsFromInitializedHostPlayerDeath()
    {
        yield return U.LoadWorldTime();
        GameObject player = U.LocalPlayerGameObject();
        Assert.IsNotNull(player);
        Component death = player.GetComponent(U.GameType("ZimboPlayerDeathAnimation"));
        Component health = player.GetComponent(U.GameType("ZimboPlayerHealth"));
        Assert.IsNotNull(death);
        Assert.IsTrue((bool)U.Get(health, "IsInitialized"));
        Assert.IsFalse((bool)U.Get(death, "IsPlayingDeath"));

        U.Set(death, "showBloodEffects", false);
        U.Call(health, "TakeDamage", 10000f, "coverage-death");
        yield return null;

        Assert.IsTrue((bool)U.Get(health, "IsDead"), "The host-authoritative lethal hit should mark the local player dead.");
        Assert.IsTrue((bool)U.Get(death, "IsPlayingDeath"), "Health death should begin the configured player death animation.");
        Assert.AreEqual(1, U.Get(death, "CurrentDeathVariant"), "Blood-disabled deaths always select Death1.");
    }

    [Test]
    public void CORE05_AimDebug_HandlesMissingSetupWithoutStartingCapture()
    {
        Type type = U.GameType("ZimboAimDebug");
        var root = new GameObject("Aim debug missing setup");
        try
        {
            Component debug = root.AddComponent(type);
            U.Call(debug, "ResolveReferences");
            LogAssert.Expect(LogType.Error, "[ZimboAimDebug] Missing references.");
            U.Call(debug, "StartRecording");
            Assert.IsFalse((bool)U.Get(debug, "recording"));
            LogAssert.Expect(LogType.Warning, "[ZimboAimDebug] No report yet.");
            U.Call(debug, "CopyLastReport");
            U.Call(debug, "FinishRecording");
            U.Call(debug, "OnDisable");
            U.Call(debug, "OnGUI");
        }
        finally
        {
            UnityEngine.Object.DestroyImmediate(root);
        }
    }

    [Test]
    public void CORE05_AimDebug_UpdateAndOverlayHonorInputAndVisibilityGuards()
    {
        Type inputType = U.GameType("UnityEngine.InputSystem.InputSystem");
        Type keyboardType = U.GameType("UnityEngine.InputSystem.Keyboard");
        PropertyInfo currentKeyboard = keyboardType.GetProperty("current", BindingFlags.Public | BindingFlags.Static);
        MethodInfo setCurrentKeyboard = currentKeyboard.GetSetMethod(true);
        MethodInfo addKeyboard = inputType.GetMethods(BindingFlags.Public | BindingFlags.Static)
            .First(method => method.Name == "AddDevice" && method.IsGenericMethod &&
                method.GetGenericArguments().Length == 1 && method.GetParameters().Length == 1)
            .MakeGenericMethod(keyboardType);
        MethodInfo removeKeyboard = inputType.GetMethods(BindingFlags.Public | BindingFlags.Static)
            .First(method => method.Name == "RemoveDevice" && method.GetParameters().Length == 1);
        object previousKeyboard = currentKeyboard.GetValue(null);
        Type overlayType = U.GameType("ZimboDebugOverlay");
        object previousVisible = U.Get(overlayType, "visible");
        object keyboard = null;
        var root = new GameObject("Aim debug Update and overlay guards");
        try
        {
            Component debug = root.AddComponent(U.GameType("ZimboAimDebug"));
            setCurrentKeyboard.Invoke(null, new object[] { null });
            U.Call(debug, "Update");

            keyboard = addKeyboard.Invoke(null, new object[] { "AimDebugReleasedKeys" });
            U.Call(keyboard, "MakeCurrent");
            U.Call(debug, "Update");
            Assert.IsFalse((bool)U.Get(debug, "recording"),
                "Released F8/F9 keys must not start or stop recording.");

            U.Set(overlayType, "visible", false);
            U.Call(debug, "OnGUI");
            U.Set(overlayType, "visible", true);
            U.Set(debug, "showOverlay", false);
            U.Call(debug, "OnGUI");
            U.Set(debug, "showOverlay", true);
            U.Call(debug, "OnGUI");
        }
        finally
        {
            setCurrentKeyboard.Invoke(null, new[] { previousKeyboard });
            if (keyboard != null)
                removeKeyboard.Invoke(null, new[] { keyboard });
            U.Set(overlayType, "visible", previousVisible);
            UnityEngine.Object.DestroyImmediate(root);
        }
    }

    [Test]
    public void CORE05_AimDebug_SavesAndCopiesLastReport()
    {
        Type type = U.GameType("ZimboAimDebug");
        GameObject root = new GameObject("Aim debug report export coverage");
        root.SetActive(false);
        string outputPath = null;
        try
        {
            Component debug = root.AddComponent(type);
            var report = U.Get(debug, "report") as System.Text.StringBuilder;
            Assert.IsNotNull(report);
            report.AppendLine("Frame,Angle");
            report.AppendLine("1,90");
            U.Set(debug, "recording", true);
            U.Set(debug, "sampleCount", 2);

            LogAssert.Expect(LogType.Log,
                new System.Text.RegularExpressions.Regex("\\[ZimboAimDebug\\] SAVED 2 FRAMES"));
            U.Call(debug, "FinishRecording");

            outputPath = (string)U.Get(debug, "latestPath");
            Assert.IsTrue(System.IO.File.Exists(outputPath));
            Assert.AreEqual(report.ToString(), U.Get(debug, "latestReport"));
            Assert.AreEqual(report.ToString(), GUIUtility.systemCopyBuffer);
            Assert.IsFalse((bool)U.Get(debug, "recording"));

            LogAssert.Expect(LogType.Log, "[ZimboAimDebug] Report copied.");
            U.Call(debug, "CopyLastReport");
            U.Set(debug, "latestReport", string.Empty);
            LogAssert.Expect(LogType.Warning, "[ZimboAimDebug] No report yet.");
            U.Call(debug, "CopyLastReport");
            U.Call(debug, "OnDisable");
        }
        finally
        {
            if (!string.IsNullOrEmpty(outputPath) && System.IO.File.Exists(outputPath))
                System.IO.File.Delete(outputPath);
            UnityEngine.Object.DestroyImmediate(root);
        }
    }

    [Test]
    public void CORE05_AimDebug_RecordsAFrameWithLiveReferences()
    {
        Type inputSystemType = Type.GetType("UnityEngine.InputSystem.InputSystem, Unity.InputSystem");
        Type mouseType = Type.GetType("UnityEngine.InputSystem.Mouse, Unity.InputSystem");
        Type mouseStateType = Type.GetType("UnityEngine.InputSystem.LowLevel.MouseState, Unity.InputSystem");
        Assert.IsNotNull(inputSystemType);
        Assert.IsNotNull(mouseType);
        Assert.IsNotNull(mouseStateType);

        MethodInfo addDevice = inputSystemType.GetMethods(BindingFlags.Public | BindingFlags.Static)
            .First(method => method.Name == "AddDevice" && method.IsGenericMethodDefinition &&
                             method.GetParameters().Length == 1);
        MethodInfo queueState = inputSystemType.GetMethods(BindingFlags.Public | BindingFlags.Static)
            .First(method => method.Name == "QueueStateEvent" && method.IsGenericMethodDefinition &&
                             method.GetParameters().Length == 3);
        MethodInfo inputUpdate = inputSystemType.GetMethod("Update", BindingFlags.Public | BindingFlags.Static,
            null, Type.EmptyTypes, null);
        MethodInfo removeDevice = inputSystemType.GetMethods(BindingFlags.Public | BindingFlags.Static)
            .First(method => method.Name == "RemoveDevice" && method.GetParameters().Length == 1);
        object mouse = addDevice.MakeGenericMethod(mouseType).Invoke(null, new object[] { "Aim frame coverage" });

        GameObject player = new GameObject("Aim frame player");
        GameObject weaponObject = new GameObject("Aim frame weapon");
        weaponObject.transform.SetParent(player.transform, false);
        GameObject cameraObject = new GameObject("Aim frame camera");
        cameraObject.transform.SetPositionAndRotation(new Vector3(0f, 10f, 0f), Quaternion.Euler(90f, 0f, 0f));
        Camera camera = cameraObject.AddComponent<Camera>();
        Component movement = player.AddComponent(U.GameType("ZimboPlayerMovement"));
        Component visual = weaponObject.AddComponent(U.GameType("WeaponVisualDirection"));
        Component debug = player.AddComponent(U.GameType("ZimboAimDebug"));
        string outputPath = null;

        try
        {
            U.Set(debug, "player", player.transform);
            U.Set(debug, "gameplayCamera", camera);
            U.Set(debug, "playerMovement", movement);
            U.Set(debug, "weaponVisual", visual);
            U.Set(debug, "logDirectionChanges", false);
            U.Set(debug, "recordSeconds", 0.001f);

            object state = Activator.CreateInstance(mouseStateType);
            U.Set(state, "position", new Vector2(Screen.width * 0.5f, Screen.height * 0.5f));
            queueState.MakeGenericMethod(mouseStateType).Invoke(null, new[] { mouse, state, (object)(-1d) });
            inputUpdate.Invoke(null, null);

            LogAssert.Expect(LogType.Log,
                "[ZimboAimDebug] START. Recording EVERY rendered frame. Press F9 to save.");
            U.Call(debug, "StartRecording");
            Assert.IsTrue((bool)U.Get(debug, "recording"));

            U.Set(debug, "startTime", Time.unscaledTime - 1f);
            IEnumerator recorder = U.Call(debug, "RecordEveryFrame") as IEnumerator;
            Assert.IsNotNull(recorder);
            Assert.IsTrue(recorder.MoveNext(), "Recorder initially waits until end of frame.");
            LogAssert.Expect(LogType.Log,
                new System.Text.RegularExpressions.Regex("\\[ZimboAimDebug\\] SAVED 1 FRAMES"));
            Assert.IsFalse(recorder.MoveNext(), "Elapsed duration should finish and save the recording.");

            Assert.AreEqual(1, U.Get(debug, "sampleCount"));
            StringAssert.Contains("Frame,Seconds,DeltaTime", U.Get(debug, "report").ToString());
            Assert.IsFalse((bool)U.Get(debug, "recording"),
                "The coroutine should stop and save when recordSeconds elapses.");
            outputPath = (string)U.Get(debug, "latestPath");
            Assert.IsTrue(System.IO.File.Exists(outputPath));
            StringAssert.Contains("MouseAimAngle", U.Get(debug, "latestReport").ToString());
        }
        finally
        {
            if (debug && (bool)U.Get(debug, "recording"))
                U.Call(debug, "FinishRecording");
            if (!string.IsNullOrEmpty(outputPath) && System.IO.File.Exists(outputPath))
                System.IO.File.Delete(outputPath);
            UnityEngine.Object.DestroyImmediate(player);
            UnityEngine.Object.DestroyImmediate(cameraObject);
            removeDevice.Invoke(null, new[] { mouse });
        }
    }

    [Test]
    public void CORE05_AimDebug_CoversDirectionAndReportFormattingHelpers()
    {
        Type type = U.GameType("ZimboAimDebug");
        Assert.AreEqual("Right", U.Call(type, "GetDirectionFromAim", Vector3.right));
        Assert.AreEqual("Left", U.Call(type, "GetDirectionFromAim", Vector3.left));
        Assert.AreEqual("Up", U.Call(type, "GetDirectionFromAim", Vector3.forward));
        Assert.AreEqual("Down", U.Call(type, "GetDirectionFromAim", Vector3.back));
        Assert.AreEqual("Left", U.Call(type, "GetDirectionFromSpriteName", "Hero_Side-Left_00"));
        Assert.AreEqual("Right", U.Call(type, "GetDirectionFromSpriteName", "Hero_Side_00"));
        Assert.AreEqual("Up", U.Call(type, "GetDirectionFromSpriteName", "Hero_Up_00"));
        Assert.AreEqual("Down", U.Call(type, "GetDirectionFromSpriteName", "Hero_Down_00"));
        Assert.AreEqual("Unknown", U.Call(type, "GetDirectionFromSpriteName", "unknown"));
        Assert.AreEqual(0f, U.Call(type, "GetSpriteCenterAngle", "Right"));
        Assert.AreEqual(90f, U.Call(type, "GetSpriteCenterAngle", "Up"));
        Assert.AreEqual(180f, U.Call(type, "GetSpriteCenterAngle", "Left"));
        Assert.AreEqual(-90f, U.Call(type, "GetSpriteCenterAngle", "other"));
        Assert.AreEqual(Vector3.zero, U.Call(type, "FlatNormalized", Vector3.zero));
        Assert.AreEqual(Vector3.right, U.Call(type, "FlatNormalized", new Vector3(2f, 7f, 0f)));
        Assert.AreEqual(0f, U.Call(type, "WorldAngle", Vector3.zero));
        Assert.AreEqual(90f, Convert.ToSingle(U.Call(type, "WorldAngle", Vector3.forward)), 0.001f);
        Assert.AreEqual(0f, U.Call(type, "SignedAngleXZ", Vector3.zero, Vector3.right));
        Assert.AreEqual(-90f, Convert.ToSingle(U.Call(type, "SignedAngleXZ", Vector3.right, Vector3.forward)), 0.001f);
        Assert.AreEqual("1.2500", U.Call(type, "F", 1.25f));
        Assert.AreEqual("1.0000;2.0000;3.0000", U.Call(type, "Vec3", new Vector3(1f, 2f, 3f)));
        Assert.AreEqual("0.0000;0.0000;0.0000;1.0000", U.Call(type, "Quat", Quaternion.identity));
        Assert.AreEqual("\"a,\"\"b\"\"\"", U.Call(type, "Csv", "a,\"b\""));
        Assert.AreEqual("\"\"", U.Call(type, "Csv", new object[] { null }));
    }

    [Test]
    public void CORE05_PlayerIndicator_PlacesVisibleEdgeAndBehindTargets()
    {
        Type indicatorType = U.GameType("ZimboPlayerIndicatorHUD");
        Type progressionType = U.GameType("ZimboOnlinePlayerProgression");
        Type imageType = Type.GetType("UnityEngine.UI.Image, UnityEngine.UI");
        Type tmpType = Type.GetType("TMPro.TextMeshProUGUI, Unity.TextMeshPro");
        var canvasRoot = new GameObject("Indicator coverage canvas", typeof(RectTransform), typeof(Canvas));
        var cameraObject = new GameObject("Indicator coverage camera");
        cameraObject.transform.position = new Vector3(0f, 0f, -10f);
        Camera camera = cameraObject.AddComponent<Camera>();
        var targetRoot = new GameObject("Indicator coverage teammate");
        NetworkObject targetNetwork = targetRoot.AddComponent<NetworkObject>();
        Component target = targetRoot.AddComponent(progressionType);
        var localRoot = new GameObject("Indicator coverage local player");
        NetworkObject localNetwork = localRoot.AddComponent<NetworkObject>();
        Component localPlayer = localRoot.AddComponent(progressionType);
        GameObject indicatorObject = null;
        GameObject fallbackIndicatorObject = null;
        Sprite generatedSprite = null;
        try
        {
            var template = new GameObject("Template", typeof(RectTransform), typeof(CanvasGroup));
            template.transform.SetParent(canvasRoot.transform, false);
            var arrowObject = new GameObject("Arrow", typeof(RectTransform));
            arrowObject.transform.SetParent(template.transform, false);
            arrowObject.AddComponent(imageType);
            var labelObject = new GameObject("Label", typeof(RectTransform));
            labelObject.transform.SetParent(template.transform, false);
            labelObject.AddComponent(tmpType);

            indicatorObject = new GameObject("Player indicators", typeof(RectTransform));
            indicatorObject.transform.SetParent(canvasRoot.transform, false);
            indicatorObject.GetComponent<RectTransform>().sizeDelta = new Vector2(900f, 700f);
            Component indicator = indicatorObject.AddComponent(indicatorType);
            U.Set(indicator, "template", template.transform);
            U.Set(indicator, "cachedCamera", camera);
            U.Call(indicator, "Awake");

            object item = U.Call(indicator, "GetItem", 0);
            generatedSprite = U.Get(indicator, "arrowSprite") as Sprite;
            Assert.IsNotNull(generatedSprite, "An unarticulated arrow creates the fallback pixel sprite.");
            Assert.AreSame(generatedSprite, U.Call(indicator, "ArrowSprite"),
                "Generated arrow pixels should be cached and reused.");
            object[] args = { item, target, camera.transform.position + camera.transform.forward * 12f,
                12f, new Vector2(10000f, 10000f) };
            U.Call(indicator, "Place", args);
            RectTransform itemRoot = U.Get(item, "root") as RectTransform;
            RectTransform arrow = U.Get(item, "arrow") as RectTransform;
            Component label = U.Get(item, "label") as Component;
            Assert.IsTrue(itemRoot.gameObject.activeSelf);
            Assert.AreEqual(180f, Mathf.Abs(Mathf.DeltaAngle(0f, arrow.localEulerAngles.z)), 0.1f);
            Assert.AreEqual(Vector3.one * 0.7f, arrow.localScale);
            Assert.IsTrue(label.GetType().GetProperty("text").GetValue(label).ToString().Contains("12m"));

            args[2] = camera.transform.position + camera.transform.forward * 12f + Vector3.right * 30f;
            args[4] = new Vector2(100f, 70f);
            U.Call(indicator, "Place", args);
            Assert.AreEqual(Vector3.one, arrow.localScale, "Off-screen targets use the edge-arrow size.");

            args[2] = camera.transform.position - camera.transform.forward * 12f;
            args[4] = new Vector2(100f, 70f);
            U.Call(indicator, "Place", args);
            Assert.IsTrue(float.IsFinite(itemRoot.anchoredPosition.x));
            U.Set(indicator, "showNames", false);
            args[2] = camera.transform.position + camera.transform.forward * 12f;
            U.Call(indicator, "Place", args);
            Assert.AreEqual("12m", label.GetType().GetProperty("text").GetValue(label));

            Type localPropertyType = progressionType;
            PropertyInfo localProperty = localPropertyType.GetProperty("Local", BindingFlags.Static | BindingFlags.Public);
            object previousLocal = U.Get(localPropertyType, "Local");
            System.Collections.IList activePlayers = U.Get(localPropertyType, "Active") as System.Collections.IList;
            var previousPlayers = new ArrayList(activePlayers);
            try
            {
                activePlayers.Clear();
                localRoot.transform.position = Vector3.zero;
                targetRoot.transform.position = new Vector3(0f, 0f, 20f);
                localNetwork.GetType().GetProperty("IsSpawned").SetValue(localNetwork, true);
                targetNetwork.GetType().GetProperty("IsSpawned").SetValue(targetNetwork, true);
                localNetwork.GetType().GetProperty("OwnerClientId").SetValue(localNetwork, (ulong)0);
                targetNetwork.GetType().GetProperty("OwnerClientId").SetValue(targetNetwork, (ulong)1);
                localPlayer.GetType().GetProperty("IsSpawned").SetValue(localPlayer, true);
                target.GetType().GetProperty("IsSpawned").SetValue(target, true);
                localPlayer.GetType().GetProperty("OwnerClientId").SetValue(localPlayer, (ulong)0);
                target.GetType().GetProperty("OwnerClientId").SetValue(target, (ulong)1);
                activePlayers.Add(localPlayer);
                activePlayers.Add(target);
                localProperty.GetSetMethod(true).Invoke(null, new[] { localPlayer });
                U.Call(indicator, "LateUpdate");
                Assert.IsTrue(itemRoot.gameObject.activeSelf,
                    "A spawned teammate outside the hide radius receives a visible marker.");
                Assert.IsTrue(label.GetType().GetProperty("text").GetValue(label).ToString().Contains("20m"));
                targetRoot.transform.position = new Vector3(0f, 0f, 5f);
                U.Call(indicator, "LateUpdate");
                Assert.IsFalse(itemRoot.gameObject.activeSelf,
                    "Teammate markers hide inside the configured distance.");
            }
            finally
            {
                activePlayers.Clear();
                foreach (object player in previousPlayers) activePlayers.Add(player);
                localProperty.GetSetMethod(true).Invoke(null, new[] { previousLocal });
            }

            fallbackIndicatorObject = new GameObject("Indicator fallback coverage", typeof(RectTransform));
            Component fallbackIndicator = fallbackIndicatorObject.AddComponent(indicatorType);
            var bareTemplate = new GameObject("Bare template", typeof(RectTransform));
            bareTemplate.transform.SetParent(fallbackIndicatorObject.transform, false);
            U.Set(fallbackIndicator, "template", bareTemplate.transform);
            object fallbackItem = U.Call(fallbackIndicator, "GetItem", 0);
            Assert.AreSame(U.Get(fallbackItem, "root"), U.Get(fallbackItem, "arrow"),
                "Missing arrow nodes fall back to the row root.");
            Assert.IsNotNull(U.Get(fallbackItem, "group"),
                "Missing row CanvasGroups are added so indicators can fade.");
            Assert.IsNull(U.Get(fallbackItem, "arrowImage"));

            var pauseRoot = new GameObject("Pause menu owner coverage");
            try
            {
                pauseRoot.AddComponent(U.GameType("ZimboPauseMenu"));
                var excludedIndicator = new GameObject("Indicator under pause menu", typeof(RectTransform));
                excludedIndicator.transform.SetParent(pauseRoot.transform, false);
                excludedIndicator.AddComponent(indicatorType);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(pauseRoot);
            }
        }
        finally
        {
            if (generatedSprite)
            {
                Texture2D texture = generatedSprite.texture;
                UnityEngine.Object.DestroyImmediate(generatedSprite);
                if (texture) UnityEngine.Object.DestroyImmediate(texture);
            }
            UnityEngine.Object.DestroyImmediate(canvasRoot);
            if (fallbackIndicatorObject) UnityEngine.Object.DestroyImmediate(fallbackIndicatorObject);
            UnityEngine.Object.DestroyImmediate(cameraObject);
            UnityEngine.Object.DestroyImmediate(targetRoot);
            UnityEngine.Object.DestroyImmediate(localRoot);
            if (indicatorObject) UnityEngine.Object.DestroyImmediate(indicatorObject);
        }
    }

    [Test]
    public void CORE05_CraftingStation_BuildsBlockbenchVisualWhenMaterialAndMeshExist()
    {
        Type stationType = U.GameType("ZimboCraftingStation");
        Type blockType = U.GameType("ZimboBlockModel");
        System.Collections.IDictionary cache = U.Get(blockType, "materials") as System.Collections.IDictionary;
        var original = new Dictionary<object, object>();
        foreach (System.Collections.DictionaryEntry entry in cache)
            original.Add(entry.Key, entry.Value);
        var root = new GameObject("Coverage modeled workbench");
        var visual = new GameObject("Legacy Sprite", typeof(SpriteRenderer));
        visual.transform.SetParent(root.transform, false);
        Shader shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
        Assert.IsNotNull(shader);
        Material source = new Material(shader);
        try
        {
            Component station = root.AddComponent(stationType);
            U.Set(station, "cubeMaterial", source);
            U.Call(station, "Awake");
            Assert.IsNotNull(U.Get(blockType, "CubeMesh"), "Unity's built-in Cube mesh is required by the model builder.");
            Assert.IsFalse(visual.GetComponent<SpriteRenderer>().enabled,
                "Successful 3D model generation disables the legacy sprite.");
            Assert.IsNull(U.Get(station, "faceCameraVisual"));
            Assert.IsNotNull(root.transform.Find("Model3D/Cube"));
            Color accent = new Color(0.91f, 0.13f, 0.77f);
            object firstMaterial = U.Call(blockType, "MaterialFor", source, accent, false);
            object cachedMaterial = U.Call(blockType, "MaterialFor", source, accent, false);
            Assert.AreSame(firstMaterial, cachedMaterial, "Repeated block colors reuse their cached material.");
            Transform glowBox = U.Call(blockType, "Box", root.transform, Vector3.zero,
                Vector3.one, accent, source, true) as Transform;
            Assert.IsNotNull(glowBox);
            Type rendererType = Type.GetType("UnityEngine.MeshRenderer, UnityEngine.CoreModule");
            object shadowMode = rendererType.GetProperty("shadowCastingMode").GetValue(glowBox.GetComponent(rendererType));
            Assert.AreEqual("Off", shadowMode.ToString(), "Emissive block boxes do not cast shadows.");
        }
        finally
        {
            UnityEngine.Object.DestroyImmediate(root);
            UnityEngine.Object.DestroyImmediate(source);
            foreach (System.Collections.DictionaryEntry entry in cache)
            {
                if (!original.ContainsKey(entry.Key))
                {
                    if (entry.Value is UnityEngine.Object created && created)
                        UnityEngine.Object.DestroyImmediate(created);
                }
            }
            cache.Clear();
            foreach (var entry in original)
                cache.Add(entry.Key, entry.Value);
        }
    }

    [Test]
    public void CORE05_DayNightWeather_RestoresCapturedLightingAndReusesInstance()
    {
        Type type = U.GameType("ZimboDayNightWeather");
        Component oldInstance = U.Get(type, "Instance") as Component;
        bool oldQuitting = (bool)U.Get(type, "applicationQuitting");
        PropertyInfo instanceProperty = type.GetProperty("Instance", BindingFlags.Static | BindingFlags.Public);
        instanceProperty.GetSetMethod(true).Invoke(null, new object[] { null });
        Component weather = new GameObject("Coverage weather restore").AddComponent(type);

        Light oldSun = RenderSettings.sun;
        Color oldAmbient = RenderSettings.ambientLight;
        Color oldSky = RenderSettings.ambientSkyColor;
        Color oldEquator = RenderSettings.ambientEquatorColor;
        Color oldGround = RenderSettings.ambientGroundColor;
        bool oldFog = RenderSettings.fog;
        Color oldFogColor = RenderSettings.fogColor;
        FogMode oldFogMode = RenderSettings.fogMode;
        float oldFogDensity = RenderSettings.fogDensity;
        Color oldSunColor = oldSun ? oldSun.color : Color.white;
        float oldSunIntensity = oldSun ? oldSun.intensity : 1f;
        var sunObject = new GameObject("Coverage directional sun");
        Light sun = sunObject.AddComponent<Light>();
        sun.type = LightType.Directional;
        try
        {
            RenderSettings.sun = sun;
            sun.color = new Color(0.2f, 0.3f, 0.4f);
            sun.intensity = 1.7f;
            RenderSettings.ambientLight = new Color(0.1f, 0.2f, 0.3f);
            RenderSettings.ambientSkyColor = Color.blue;
            RenderSettings.ambientEquatorColor = Color.green;
            RenderSettings.ambientGroundColor = Color.red;
            RenderSettings.fog = true;
            RenderSettings.fogColor = Color.cyan;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogDensity = 0.17f;

            RenderSettings.sun = null;
            U.Call(weather, "Capture");
            Assert.IsTrue((bool)U.Get(weather, "captured"));
            Assert.AreSame(sun, U.Get(weather, "sun"),
                "Capture falls back to the scene's directional light when RenderSettings.sun is unset.");
            Color capturedAmbient = (Color)U.Get(weather, "baseAmbient");
            Color capturedSky = (Color)U.Get(weather, "baseAmbientSky");
            Color capturedEquator = (Color)U.Get(weather, "baseAmbientEquator");
            Color capturedGround = (Color)U.Get(weather, "baseAmbientGround");
            RenderSettings.ambientLight = Color.black;
            RenderSettings.fog = false;
            sun.color = Color.black;
            sun.intensity = 0f;
            U.Call(weather, "Capture");
            U.Call(weather, "Restore");
            Assert.AreEqual(capturedAmbient, RenderSettings.ambientLight);
            Assert.AreEqual(capturedSky, RenderSettings.ambientSkyColor);
            Assert.AreEqual(capturedEquator, RenderSettings.ambientEquatorColor);
            Assert.AreEqual(capturedGround, RenderSettings.ambientGroundColor);
            Assert.IsTrue(RenderSettings.fog);
            Assert.AreEqual(Color.cyan, RenderSettings.fogColor);
            Assert.AreEqual(FogMode.ExponentialSquared, RenderSettings.fogMode);
            Assert.AreEqual(0.17f, RenderSettings.fogDensity);
            Assert.AreEqual(new Color(0.2f, 0.3f, 0.4f), sun.color);
            Assert.AreEqual(1.7f, sun.intensity);

            U.Set(weather, "captured", false);
            RenderSettings.ambientLight = Color.magenta;
            U.Call(weather, "Restore");
            Assert.AreEqual(Color.magenta, RenderSettings.ambientLight,
                "Restore without a captured snapshot must be a no-op.");

            Assert.AreSame(weather, U.Call(type, "EnsureInstance"));

            var duplicateRoot = new GameObject("Duplicate day night weather");
            try
            {
                Component duplicate = duplicateRoot.AddComponent(type);
                Assert.AreSame(weather, U.Get(type, "Instance"));
                U.Call(duplicate, "OnDestroy");
                Assert.AreSame(weather, U.Get(type, "Instance"),
                    "Destroying a non-owner must not clear the active singleton.");
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(duplicateRoot);
            }

            instanceProperty.GetSetMethod(true).Invoke(null, new object[] { null });
            U.Set(type, "applicationQuitting", true);
            Assert.IsNull(U.Call(type, "EnsureInstance"),
                "EnsureInstance must not recreate the service during application shutdown.");
            U.Set(type, "applicationQuitting", false);
            instanceProperty.GetSetMethod(true).Invoke(null, new object[] { weather });
        }
        finally
        {
            RenderSettings.sun = oldSun;
            RenderSettings.ambientLight = oldAmbient;
            RenderSettings.ambientSkyColor = oldSky;
            RenderSettings.ambientEquatorColor = oldEquator;
            RenderSettings.ambientGroundColor = oldGround;
            RenderSettings.fog = oldFog;
            RenderSettings.fogColor = oldFogColor;
            RenderSettings.fogMode = oldFogMode;
            RenderSettings.fogDensity = oldFogDensity;
            if (oldSun)
            {
                oldSun.color = oldSunColor;
                oldSun.intensity = oldSunIntensity;
            }
            UnityEngine.Object.DestroyImmediate(sunObject);
            UnityEngine.Object.DestroyImmediate(weather.gameObject);
            instanceProperty.GetSetMethod(true).Invoke(null, new object[] { oldInstance });
            U.Set(type, "applicationQuitting", oldQuitting);
        }
    }

    [Test]
    public void CORE05_BuildPalette_BuildsRowsFromDisplayNameAndItemFallback()
    {
        Type paletteType = U.GameType("ZimboBuildPalette");
        Type catalogType = U.GameType("ZimboBuildCatalog");
        Type pieceType = catalogType.GetNestedType("Piece");
        Type imageType = Type.GetType("UnityEngine.UI.Image, UnityEngine.UI");
        Type buttonType = Type.GetType("UnityEngine.UI.Button, UnityEngine.UI");
        Type tmpType = Type.GetType("TMPro.TextMeshProUGUI, Unity.TextMeshPro");
        Assert.IsNotNull(imageType);
        Assert.IsNotNull(buttonType);
        Assert.IsNotNull(tmpType);

        var root = new GameObject("Build palette coverage root");
        var catalog = ScriptableObject.CreateInstance(catalogType);
        var item = ScriptableObject.CreateInstance(U.GameType("ZimboItemDefinition"));
        try
        {
            U.Set(item, "itemId", "coverage_item");
            U.Set(item, "displayName", "Fallback Item");
            object namedPiece = Activator.CreateInstance(pieceType);
            pieceType.GetField("displayName").SetValue(namedPiece, "Named Structure");
            object fallbackPiece = Activator.CreateInstance(pieceType);
            pieceType.GetField("displayName").SetValue(fallbackPiece, "");
            pieceType.GetField("item").SetValue(fallbackPiece, item);
            var pieces = (System.Collections.IList)Activator.CreateInstance(typeof(List<>).MakeGenericType(pieceType));
            pieces.Add(namedPiece);
            pieces.Add(fallbackPiece);
            U.Set(catalog, "pieces", pieces);

            var listObject = new GameObject("List", typeof(RectTransform));
            listObject.transform.SetParent(root.transform, false);
            var rowObject = new GameObject("RowTemplate", typeof(RectTransform));
            rowObject.transform.SetParent(listObject.transform, false);
            rowObject.AddComponent(imageType);
            rowObject.AddComponent(buttonType);
            AddChild(rowObject.transform, "Icon", imageType);
            AddChild(rowObject.transform, "Name", tmpType);
            AddChild(rowObject.transform, "Count", tmpType);
            var palette = root.AddComponent(paletteType);
            U.Set(palette, "list", listObject.transform);
            U.Set(palette, "rowTemplate", rowObject.transform);

            paletteType.GetMethod("Build", BindingFlags.Instance | BindingFlags.NonPublic)
                .Invoke(palette, new[] { catalog });
            System.Collections.IList rows = U.Get(palette, "rows") as System.Collections.IList;
            Assert.AreEqual(2, rows.Count);
            Assert.AreEqual("Named Structure", ReadChildText(listObject.transform.GetChild(1), "Name", tmpType));
            Assert.AreEqual("Fallback Item", ReadChildText(listObject.transform.GetChild(2), "Name", tmpType));
            Assert.IsFalse((bool)imageType.GetProperty("enabled").GetValue(
                listObject.transform.GetChild(1).Find("Icon").GetComponent(imageType)));
            paletteType.GetMethod("Build", BindingFlags.Instance | BindingFlags.NonPublic)
                .Invoke(palette, new[] { catalog });
            Assert.AreEqual(2, rows.Count, "Rebuilding replaces old rows rather than appending duplicates.");
            U.Set(palette, "group", root.AddComponent<CanvasGroup>());
            U.Set(palette, "panel", null);
            U.Call(palette, "Awake");
            U.Call(palette, "Update");
            CanvasGroup group = root.GetComponent<CanvasGroup>();
            Assert.AreEqual(0f, group.alpha);
            Assert.IsFalse(group.blocksRaycasts);
            Assert.IsFalse(group.interactable);

            Type builderType = U.GameType("ZimboOnlinePlayerBuilder");
            Type storeType = U.GameType("ZimboOnlineStructureStore");
            object previousBuilder = U.Get(builderType, "Local");
            object previousStore = U.Get(storeType, "Instance");
            var builderRoot = new GameObject("Coverage local builder");
            Type networkObjectType = U.GameType("Unity.Netcode.NetworkObject");
            builderRoot.AddComponent(networkObjectType);
            Component builder = builderRoot.AddComponent(builderType);
            var storeRoot = new GameObject("Coverage structure store");
            Component store = storeRoot.AddComponent(storeType);
            try
            {
                builderType.GetProperty("Local").GetSetMethod(true).Invoke(null, new[] { builder });
                storeType.GetProperty("Instance").GetSetMethod(true).Invoke(null, new[] { store });
                U.Set(builder, "buildMode", true);
                U.Set(builder, "selectedPiece", 1);
                U.Set(store, "catalog", catalog);
                U.Set(palette, "builtFor", null);
                U.Call(palette, "Update");
                Assert.IsTrue(group.blocksRaycasts);
                Assert.IsTrue(group.interactable);
                object firstRow = rows[0];
                object secondRow = rows[1];
                Component firstBackground = U.Get(firstRow, "background") as Component;
                Component secondBackground = U.Get(secondRow, "background") as Component;
                Assert.AreEqual(U.Get(palette, "rowColor"), firstBackground.GetType().GetProperty("color").GetValue(firstBackground));
                Assert.AreEqual(U.Get(palette, "selectedColor"), secondBackground.GetType().GetProperty("color").GetValue(secondBackground));
                Assert.AreEqual("x0", ((Component)U.Get(firstRow, "count")).GetType()
                    .GetProperty("text").GetValue(U.Get(firstRow, "count")));
                U.Set(palette, "refreshTimer", 1f);
                U.Call(palette, "Update");
            }
            finally
            {
                builderType.GetProperty("Local").GetSetMethod(true).Invoke(null, new[] { previousBuilder });
                storeType.GetProperty("Instance").GetSetMethod(true).Invoke(null, new[] { previousStore });
                UnityEngine.Object.DestroyImmediate(builderRoot);
                UnityEngine.Object.DestroyImmediate(storeRoot);
            }
            U.Call(palette, "OnDisable");
            Assert.IsFalse((bool)U.Get(paletteType, "PointerOver"));

            var incompleteRoot = new GameObject("Incomplete build palette");
            try
            {
                Component incomplete = incompleteRoot.AddComponent(paletteType);
                U.Call(incomplete, "Update");
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(incompleteRoot);
            }
        }
        finally
        {
            UnityEngine.Object.DestroyImmediate(root);
            UnityEngine.Object.DestroyImmediate(catalog);
            UnityEngine.Object.DestroyImmediate(item);
        }
    }

    private static GameObject AddChild(Transform parent, string name, Type component)
    {
        var child = new GameObject(name, typeof(RectTransform));
        child.transform.SetParent(parent, false);
        child.AddComponent(component);
        return child;
    }

    private static string ReadChildText(Transform parent, string childName, Type tmpType)
    {
        return (string)tmpType.GetProperty("text").GetValue(parent.Find(childName).GetComponent(tmpType));
    }

    [Test]
    public void CORE05_DayNightWeather_DeterministicWeatherCoversWeightEdges()
    {
        Type type = U.GameType("ZimboDayNightWeather");
        Component weather = U.Get(type, "Instance") as Component;
        bool ownsInstance = !weather;
        if (ownsInstance)
            weather = new GameObject("Coverage day night weather").AddComponent(type);

        object originalWeights = U.Get(weather, "weatherWeights");
        object originalHours = U.Get(weather, "hoursPerWeather");
        MethodInfo pick = type.GetMethod("PickWeather", BindingFlags.Instance | BindingFlags.NonPublic);
        try
        {
            U.Set(weather, "hoursPerWeather", 6);
            U.Set(weather, "weatherWeights", new[] { 1, 1, 1, 1, 1 });
            var observed = new HashSet<int>();
            for (int seed = 0; seed < 256 && observed.Count < 5; seed++)
            {
                for (int segment = 0; segment < 8 && observed.Count < 5; segment++)
                {
                    object value = pick.Invoke(weather, new object[] { segment * 21600d, seed });
                    observed.Add(Convert.ToInt32(value));
                }
            }
            CollectionAssert.AreEquivalent(new[] { 0, 1, 2, 3, 4 }, observed,
                "Every configured weather type must be reachable from deterministic seeds.");

            U.Set(weather, "weatherWeights", new[] { 0, -1, 0, 0, 0 });
            Assert.AreEqual(0, Convert.ToInt32(pick.Invoke(weather, new object[] { 0d, 7 })),
                "All-zero effective weights should fall back to clear weather.");
            U.Set(weather, "weatherWeights", new[] { 0, 0, 0, 0, 0, 4 });
            Assert.AreEqual(0, Convert.ToInt32(pick.Invoke(weather, new object[] { 0d, 7 })),
                "Weights beyond the five supported weather values cannot select an enum value.");

            MethodInfo resetQuit = type.GetMethod("ResetQuitFlag", BindingFlags.Static | BindingFlags.NonPublic);
            U.Set(type, "applicationQuitting", true);
            resetQuit.Invoke(null, null);
            Assert.IsFalse((bool)U.Get(type, "applicationQuitting"),
                "Subsystem registration must clear the stale quit flag.");
        }
        finally
        {
            U.Set(weather, "weatherWeights", originalWeights);
            U.Set(weather, "hoursPerWeather", originalHours);
            if (ownsInstance)
                UnityEngine.Object.DestroyImmediate(weather.gameObject);
        }
    }

    [Test]
    public void CORE05_CraftingStation_RegistryRangeAndCameraFacingStayConsistent()
    {
        Type type = U.GameType("ZimboCraftingStation");
        var nearRoot = new GameObject("Coverage workbench near");
        var farRoot = new GameObject("Coverage workbench far");
        var ghostRoot = new GameObject("BuildGhost");
        var visual = new GameObject("Workbench visual", typeof(SpriteRenderer));
        visual.transform.SetParent(nearRoot.transform, false);
        nearRoot.transform.position = new Vector3(1f, 0f, 0f);
        farRoot.transform.position = new Vector3(2f, 0f, 0f);
        ghostRoot.transform.position = Vector3.zero;
        Component near = nearRoot.AddComponent(type);
        Component far = farRoot.AddComponent(type);
        Component ghost = ghostRoot.AddComponent(type);
        try
        {
            Assert.Contains(near, (System.Collections.ICollection)U.Get(type, "Active"));
            Assert.AreSame(near, U.Call(type, "FindNearest", Vector3.zero, 0f));
            Assert.IsTrue((bool)U.Call(type, "AnyInRange", Vector3.zero, 0f));
            Assert.IsNull(U.Call(type, "FindNearest", Vector3.zero, -3f),
                "Padding below the workbench use radius can make the candidate out of range.");
            Assert.IsNull(U.Call(type, "FindNearest", Vector3.zero, -2f),
                "Negative padding may reduce the eligible radius below its distance.");

            visual.transform.rotation = Quaternion.Euler(0f, 90f, 0f);
            U.Call(near, "LateUpdate");
            Assert.Less(Quaternion.Angle(Quaternion.identity, visual.transform.rotation), 0.01f,
                "Workbench sprite should face world forward rather than inherit structure rotation.");

            U.Call(near, "OnDisable");
            Assert.IsFalse(((System.Collections.IList)U.Get(type, "Active")).Contains(near));
            Assert.AreSame(far, U.Call(type, "FindNearest", Vector3.zero, 0f));
            U.Call(far, "OnDisable");
            Assert.IsNull(U.Call(type, "FindNearest", Vector3.zero, 0f));
            Assert.IsNull(U.Call(type, "FindNearest", Vector3.zero, 100f),
                "The temporary BuildGhost must never be treated as a usable station.");
            Assert.IsFalse((bool)U.Call(type, "AnyInRange", Vector3.zero, 100f));
        }
        finally
        {
            UnityEngine.Object.DestroyImmediate(nearRoot);
            UnityEngine.Object.DestroyImmediate(farRoot);
            UnityEngine.Object.DestroyImmediate(ghostRoot);
        }
    }

    [Test]
    public void CORE05_AimDebug_FormattingAndDirectionHelpersCoverBoundaries()
    {
        Type type = U.GameType("ZimboAimDebug");
        object Call(string method, params object[] args) =>
            type.GetMethod(method, BindingFlags.NonPublic | BindingFlags.Static).Invoke(null, args);

        Assert.AreEqual("Right", Call("GetDirectionFromAim", Vector3.right));
        Assert.AreEqual("Left", Call("GetDirectionFromAim", Vector3.left));
        Assert.AreEqual("Up", Call("GetDirectionFromAim", Vector3.forward));
        Assert.AreEqual("Down", Call("GetDirectionFromAim", Vector3.back));
        Assert.AreEqual("Left", Call("GetDirectionFromSpriteName", "body_side-left_01"));
        Assert.AreEqual("Right", Call("GetDirectionFromSpriteName", "body_side_01"));
        Assert.AreEqual("Up", Call("GetDirectionFromSpriteName", "body_up_01"));
        Assert.AreEqual("Down", Call("GetDirectionFromSpriteName", "body_down_01"));
        Assert.AreEqual("Unknown", Call("GetDirectionFromSpriteName", "idle"));
        Assert.AreEqual(0f, (float)Call("GetSpriteCenterAngle", "Right"));
        Assert.AreEqual(90f, (float)Call("GetSpriteCenterAngle", "Up"));
        Assert.AreEqual(180f, (float)Call("GetSpriteCenterAngle", "Left"));
        Assert.AreEqual(-90f, (float)Call("GetSpriteCenterAngle", "other"));
        Assert.AreEqual(Vector3.zero, Call("FlatNormalized", Vector3.zero));
        Assert.AreEqual(Vector3.right, Call("FlatNormalized", new Vector3(2f, 8f, 0f)));
        Assert.AreEqual(0f, (float)Call("WorldAngle", Vector3.zero));
        Assert.AreEqual(90f, (float)Call("WorldAngle", Vector3.forward), 0.001f);
        Assert.AreEqual(0f, (float)Call("SignedAngleXZ", Vector3.zero, Vector3.right));
        Assert.AreEqual(-90f, (float)Call("SignedAngleXZ", Vector3.right, Vector3.forward), 0.001f);
        Assert.AreEqual("1.2500", Call("F", 1.25f));
        Assert.AreEqual("1.0000;2.0000;3.0000", Call("Vec3", new Vector3(1f, 2f, 3f)));
        Assert.AreEqual("0.0000;0.0000;0.0000;1.0000", Call("Quat", Quaternion.identity));
        Assert.AreEqual("\"a\"\"b\"", Call("Csv", "a\"b"));
        Assert.AreEqual("\"\"", Call("Csv", new object[] { null }));
    }

    [Test]
    public void CORE05_PlayerSettings_CoversSanitizingPersistenceAndDefaults()
    {
        const string nameKey = "Zimbo.Player.Name";
        const string onlineKey = "Zimbo.Menu.AllowOnline";
        const string codeKey = "Zimbo.Menu.JoinCode";
        const string addressKey = "Zimbo.Menu.Address";
        const string portKey = "Zimbo.Menu.Port";
        var keys = new[] { nameKey, onlineKey, codeKey, addressKey, portKey };
        var existed = keys.ToDictionary(k => k, PlayerPrefs.HasKey);
        var values = keys.ToDictionary(k => k, k => PlayerPrefs.GetString(k, string.Empty));
        int online = PlayerPrefs.GetInt(onlineKey, 1);
        Type settings = U.GameType("ZimboPlayerSettings");

        try
        {
            foreach (string key in keys)
                PlayerPrefs.DeleteKey(key);

            Assert.AreEqual("", settings.GetMethod("Sanitize").Invoke(null, new object[] { null }));
            Assert.AreEqual("Ab_19-x", settings.GetMethod("Sanitize").Invoke(null, new object[] { "  Ab 19-x!  " }));
            Assert.AreEqual(16, ((string)settings.GetMethod("Sanitize").Invoke(null,
                new object[] { "abcdefghijklmnopQRST" })).Length);
            Assert.AreEqual("Name must have 3-16 letters or numbers.",
                settings.GetMethod("TrySetPlayerName").Invoke(null, new object[] { "x!" }));
            Assert.AreEqual("", settings.GetMethod("TrySetPlayerName").Invoke(null, new object[] { "A Good_Name-1" }));
            Assert.AreEqual("A_Good_Name-1", settings.GetProperty("PlayerName").GetValue(null));
            Assert.AreEqual(settings.GetProperty("PlayerName").GetValue(null), settings.GetProperty("Profile").GetValue(null));

            Assert.AreEqual("", settings.GetProperty("LastJoinCode").GetValue(null));
            Assert.AreEqual("127.0.0.1", settings.GetProperty("LastAddress").GetValue(null));
            Assert.AreEqual("7777", settings.GetProperty("LastPort").GetValue(null));
            settings.GetProperty("LastJoinCode").SetValue(null, "join-code");
            settings.GetProperty("LastAddress").SetValue(null, null);
            settings.GetProperty("LastPort").SetValue(null, "28015");
            Assert.AreEqual("join-code", settings.GetProperty("LastJoinCode").GetValue(null));
            Assert.AreEqual("", settings.GetProperty("LastAddress").GetValue(null));
            Assert.AreEqual("28015", settings.GetProperty("LastPort").GetValue(null));
            settings.GetProperty("AllowOnline").SetValue(null, false);
            Assert.IsFalse((bool)settings.GetProperty("AllowOnline").GetValue(null));
            settings.GetProperty("AllowOnline").SetValue(null, true);
            Assert.IsTrue((bool)settings.GetProperty("AllowOnline").GetValue(null));

            PlayerPrefs.SetString(nameKey, "!?");
            string fallback = (string)settings.GetProperty("PlayerName").GetValue(null);
            StringAssert.StartsWith("Player", fallback);
            Assert.AreEqual(10, fallback.Length);
        }
        finally
        {
            for (int i = 0; i < keys.Length; i++)
            {
                if (existed[keys[i]])
                {
                    if (keys[i] == onlineKey)
                        PlayerPrefs.SetInt(keys[i], online);
                    else
                        PlayerPrefs.SetString(keys[i], values[keys[i]]);
                }
                else
                    PlayerPrefs.DeleteKey(keys[i]);
            }
            PlayerPrefs.Save();
        }
    }

    [Test]
    public void CORE05_PanelGroup_OpeningClosesPreviousAndCloseIsOwnerScoped()
    {
        Type type = U.GameType("ZimboPanelGroup");
        MethodInfo opened = type.GetMethod("Opened", BindingFlags.Public | BindingFlags.Static);
        MethodInfo closed = type.GetMethod("Closed", BindingFlags.Public | BindingFlags.Static);
        MethodInfo closeCurrent = type.GetMethod("CloseCurrent", BindingFlags.Public | BindingFlags.Static);
        closeCurrent.Invoke(null, null);

        object first = new object();
        object second = new object();
        int callbacks = 0;
        Action firstCallback = () => callbacks++;
        Action replacementCallback = () => callbacks += 10;
        Action secondCallback = () => callbacks += 2;

        opened.Invoke(null, new object[] { null, firstCallback });
        opened.Invoke(null, new object[] { first, firstCallback });
        opened.Invoke(null, new object[] { first, replacementCallback });
        Assert.AreEqual(0, callbacks, "Reopening the same panel must not close it.");

        opened.Invoke(null, new object[] { second, secondCallback });
        Assert.AreEqual(10, callbacks, "Opening another panel closes the previous callback once.");
        closed.Invoke(null, new[] { first });
        closeCurrent.Invoke(null, null);
        Assert.AreEqual(12, callbacks, "Stale owner close must not clear the current panel.");
        closeCurrent.Invoke(null, null);
        Assert.AreEqual(12, callbacks, "CloseCurrent after closing is a no-op.");
    }

    [Test]
    public void CORE05_UIFit_HandlesNullFreeLayoutAndStretchCases()
    {
        Type fitType = U.GameType("ZimboUIFit");
        MethodInfo fitButton = fitType.GetMethod("FitButton", BindingFlags.Public | BindingFlags.Static);
        MethodInfo fitLabel = fitType.GetMethod("FitLabel", BindingFlags.Public | BindingFlags.Static);
        fitButton.Invoke(null, new object[] { null, 100f, 40f, 18f });
        fitLabel.Invoke(null, new object[] { null, 18f });

        Type buttonType = Type.GetType("UnityEngine.UI.Button, UnityEngine.UI");
        Type imageType = Type.GetType("UnityEngine.UI.Image, UnityEngine.UI");
        Type layoutType = Type.GetType("UnityEngine.UI.LayoutElement, UnityEngine.UI");
        Type layoutGroupType = Type.GetType("UnityEngine.UI.VerticalLayoutGroup, UnityEngine.UI");
        Type tmpType = Type.GetType("TMPro.TextMeshProUGUI, Unity.TextMeshPro");
        Assert.IsNotNull(buttonType);
        Assert.IsNotNull(imageType);
        Assert.IsNotNull(layoutType);
        Assert.IsNotNull(layoutGroupType);
        Assert.IsNotNull(tmpType);

        var root = new GameObject("UIFit Coverage Root");
        try
        {
            var buttonObject = new GameObject("Button", typeof(RectTransform));
            buttonObject.transform.SetParent(root.transform, false);
            buttonObject.AddComponent(imageType);
            Component button = buttonObject.AddComponent(buttonType);
            Component layout = buttonObject.AddComponent(layoutType);
            layoutType.GetProperty("preferredWidth").SetValue(layout, 160f);
            layoutType.GetProperty("minHeight").SetValue(layout, 60f);

            var labelObject = new GameObject("Label", typeof(RectTransform));
            labelObject.transform.SetParent(buttonObject.transform, false);
            Component label = labelObject.AddComponent(tmpType);
            tmpType.GetProperty("fontSize").SetValue(label, 20f);
            fitButton.Invoke(null, new object[] { button, 120f, 40f, 12f });
            RectTransform rect = buttonObject.GetComponent<RectTransform>();
            Assert.AreEqual(new Vector2(160f, 100f), rect.sizeDelta, "Free buttons only grow and preserve a larger authored size.");
            Assert.IsTrue((bool)tmpType.GetProperty("enableAutoSizing").GetValue(label));
            Assert.AreEqual(12f, ((Vector4)tmpType.GetProperty("margin").GetValue(label)).x);

            var layoutParent = new GameObject("Layout", typeof(RectTransform));
            layoutParent.transform.SetParent(root.transform, false);
            layoutParent.AddComponent(layoutGroupType);
            buttonObject.transform.SetParent(layoutParent.transform, false);
            rect.sizeDelta = new Vector2(25f, 25f);
            fitButton.Invoke(null, new object[] { button, 200f, 100f, 18f });
            Assert.AreEqual(new Vector2(25f, 25f), rect.sizeDelta);

            buttonObject.transform.SetParent(root.transform, false);
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.sizeDelta = new Vector2(30f, 30f);
            fitButton.Invoke(null, new object[] { button, 200f, 100f, 18f });
            Assert.AreEqual(new Vector2(30f, 30f), rect.sizeDelta);
            RectTransform labelRect = labelObject.GetComponent<RectTransform>();
            Assert.AreEqual(Vector2.zero, labelRect.anchorMin);
            Assert.AreEqual(Vector2.one, labelRect.anchorMax);
        }
        finally
        {
            UnityEngine.Object.DestroyImmediate(root);
        }
    }

    [UnityTest]
    public System.Collections.IEnumerator CORE05_ZimboDead_EndingDeathSequenceDespawnsOffline()
    {
        var root = new GameObject("CORE05 Death Sequence");
        Component health = root.AddComponent(U.GameType("ZimboEnemyHealth"));
        U.Set(health, "deathHoldTime", 0f);
        U.Set(health, "disappearMode", "None");

        health.GetType().GetMethod("TakeDamage", new[] { typeof(float) }).Invoke(health, new object[] { 10000f });
        Assert.IsTrue((bool)U.Get(health, "IsDead"));

        yield return null;
        Assert.IsTrue(root == null, "Offline death sequence should destroy the enemy.");
    }

    [UnityTest]
    public System.Collections.IEnumerator CORE05_ZimboDead_ScaleBlinkDisappearanceCompletes()
    {
        var root = new GameObject("CORE05 Death Visual Sequence");
        var visual = new GameObject("Visual");
        visual.transform.SetParent(root.transform, false);
        visual.AddComponent<SpriteRenderer>();
        Component health = root.AddComponent(U.GameType("ZimboEnemyHealth"));
        U.Set(health, "deathHoldTime", 0f);
        U.Set(health, "disappearMode", "ScaleAndBlink");
        U.Set(health, "disappearDuration", 0.08f);
        U.Set(health, "blinkFrequency", 20f);

        health.GetType().GetMethod("TakeDamage", new[] { typeof(float) }).Invoke(health, new object[] { 10000f });
        yield return new WaitForSeconds(0.2f);
        Assert.IsTrue(root == null, "Visual disappearance should finish and destroy the offline enemy.");
    }

    [UnityTest]
    public System.Collections.IEnumerator CORE05_WorldTime_AdvanceSecondsKeepsFractionAndRejectsInvalidInput()
    {
        yield return U.LoadWorldTime();
        MonoBehaviour clock = U.Get(U.GameType("ZimboWorldTime"), "Instance") as MonoBehaviour;
        Assert.IsNotNull(clock);
        object originalTime = U.Get(clock, "currentTime");
        object originalFraction = U.Get(clock, "fractionalTicks");
        object originalInitialized = U.Get(clock, "initialized");

        try
        {
            DateTime baseline = new DateTime(2050, 1, 1, 6, 0, 0, DateTimeKind.Unspecified);
            U.Set(clock, "currentTime", baseline);
            U.Set(clock, "fractionalTicks", 0d);
            U.Set(clock, "initialized", true);
            U.Call(clock, "AdvanceWorldSeconds", -1d);
            U.Call(clock, "AdvanceWorldSeconds", double.NaN);
            U.Call(clock, "AdvanceWorldSeconds", double.PositiveInfinity);
            Assert.AreEqual(baseline, U.Get(clock, "currentTime"));

            const double halfTick = 0.5d / TimeSpan.TicksPerSecond;
            U.Call(clock, "AdvanceWorldSeconds", halfTick);
            Assert.AreEqual(baseline, U.Get(clock, "currentTime"));
            Assert.AreEqual(0.5d, (double)U.Get(clock, "fractionalTicks"), 0.0001d);

            U.Call(clock, "AdvanceWorldSeconds", 60d - halfTick);
            Assert.AreEqual(baseline.AddMinutes(1), U.Get(clock, "currentTime"));
            Assert.AreEqual(0d, (double)U.Get(clock, "fractionalTicks"), 0.0001d);
        }
        finally
        {
            U.Set(clock, "currentTime", originalTime);
            U.Set(clock, "fractionalTicks", originalFraction);
            U.Set(clock, "initialized", originalInitialized);
        }
    }

    [UnityTest]
    public System.Collections.IEnumerator CORE05_WorldTime_AdvanceCrossesDayNightAndGuardsLimits()
    {
        yield return U.LoadWorldTime();
        MonoBehaviour clock = U.Get(U.GameType("ZimboWorldTime"), "Instance") as MonoBehaviour;
        object originalTime = U.Get(clock, "currentTime");
        object originalFraction = U.Get(clock, "fractionalTicks");
        object originalInitialized = U.Get(clock, "initialized");
        object originalLog = U.Get(clock, "logWorldEvents");
        object originalMoonYear = U.Get(clock, "selectedMoonYear");
        object originalMoonMonth = U.Get(clock, "selectedMoonMonth");
        object originalMoonDay = U.Get(clock, "selectedMoonDay");
        bool wasEnabled = clock.enabled;
        var instanceProperty = clock.GetType().GetProperty("Instance",
            System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Static);

        try
        {
            U.Set(clock, "initialized", true);
            U.Set(clock, "fractionalTicks", 0d);
            U.Set(clock, "logWorldEvents", true);

            U.Set(clock, "initialized", false);
            DateTime uninitializedTime = (DateTime)U.Get(clock, "currentTime");
            U.Call(clock, "AdvanceWorldSeconds", 60d);
            Assert.AreEqual(uninitializedTime, U.Get(clock, "currentTime"),
                "Uninitialized clock must ignore elapsed time.");
            U.Set(clock, "initialized", true);

            U.Set(clock, "selectedMoonYear", 2050);
            U.Set(clock, "selectedMoonMonth", 1);
            U.Set(clock, "selectedMoonDay", 15);

            U.Set(clock, "currentTime", new DateTime(2050, 1, 15, 18, 59, 59));
            UnityEngine.TestTools.LogAssert.Expect(LogType.Log, "[Zimbo Time] Bắt đầu ban đêm.");
            UnityEngine.TestTools.LogAssert.Expect(LogType.Log, "[Zimbo Time] Blood Moon bắt đầu.");
            U.Call(clock, "AdvanceWorldSeconds", 1d);

            U.Set(clock, "currentTime", new DateTime(2050, 1, 16, 4, 59, 59));
            UnityEngine.TestTools.LogAssert.Expect(LogType.Log, "[Zimbo Time] Bắt đầu ban ngày.");
            UnityEngine.TestTools.LogAssert.Expect(LogType.Log, "[Zimbo Time] Blood Moon kết thúc.");
            U.Call(clock, "AdvanceWorldSeconds", 1d);

            U.Set(clock, "currentTime", new DateTime(2050, 1, 31, 23, 59, 59));
            UnityEngine.TestTools.LogAssert.Expect(LogType.Log,
                new System.Text.RegularExpressions.Regex("\\[Zimbo Time\\] Ngày mới:"));
            U.Call(clock, "AdvanceWorldSeconds", 1d);
            Assert.AreEqual(new DateTime(2050, 2, 1), U.Get(clock, "currentTime"));

            // Detach the singleton during this guard test so disabling the
            // component cannot persist the deliberately invalid test date.
            instanceProperty.SetValue(null, null, null);
            U.Set(clock, "currentTime", DateTime.MaxValue.AddSeconds(-1d));
            UnityEngine.TestTools.LogAssert.Expect(LogType.Error,
                new System.Text.RegularExpressions.Regex("World Time vượt giới hạn"));
            U.Call(clock, "AdvanceWorldSeconds", 2d);
            Assert.IsFalse(clock.enabled, "Overflow must disable the clock safely.");
        }
        finally
        {
            U.Set(clock, "currentTime", originalTime);
            U.Set(clock, "fractionalTicks", originalFraction);
            U.Set(clock, "initialized", originalInitialized);
            U.Set(clock, "logWorldEvents", originalLog);
            U.Set(clock, "selectedMoonYear", originalMoonYear);
            U.Set(clock, "selectedMoonMonth", originalMoonMonth);
            U.Set(clock, "selectedMoonDay", originalMoonDay);
            instanceProperty.SetValue(null, clock, null);
            clock.enabled = wasEnabled;
        }
    }

    [Test]
    public void CORE05_HeldItemVisual_ResolveShapesAndBuildAllModels()
    {
        Type visualType = U.GameType("ZimboHeldItemVisual");
        Type shapeType = visualType.GetNestedType("Shape", System.Reflection.BindingFlags.NonPublic);
        GameObject actor = new GameObject("Held item model coverage actor");
        Component inventory = actor.AddComponent(U.GameType("ZimboOnlineInventory"));
        Component survival = actor.AddComponent(U.GameType("ZimboOnlinePlayerSurvival"));
        Component visual = actor.AddComponent(visualType);
        GameObject models = new GameObject("Held item model variants");
        ScriptableObject database = ScriptableObject.CreateInstance(U.GameType("ZimboItemDatabase"));
        ScriptableObject healingItem = U.CreateItem("medical.coverage", "Material");
        try
        {
            U.Set(healingItem, "healAmount", 10f);
            IList items = U.CreateList(U.GameType("ZimboItemDefinition"));
            items.Add(healingItem);
            U.Set(database, "items", items);
            U.Set(inventory, "database", database);
            Assert.IsTrue((bool)U.Call(database, "ValidateDatabase", false));

            Assert.AreEqual("None", U.Call(visual, "ResolveShape", (object)null).ToString());
            Assert.AreEqual("Bottle", U.Call(visual, "ResolveShape", "water_flask").ToString());
            Assert.AreEqual("Bottle", U.Call(visual, "ResolveShape", "soda_can").ToString());
            Assert.AreEqual("Can", U.Call(visual, "ResolveShape", "canned_beans").ToString());
            Assert.AreEqual("Bandage", U.Call(visual, "ResolveShape", "splint").ToString());
            Assert.AreEqual("MedKitWhite", U.Call(visual, "ResolveShape", "first_aid").ToString());
            Assert.AreEqual("MedKitRed", U.Call(visual, "ResolveShape", "medkit_red").ToString());
            Assert.AreEqual("Medical", U.Call(visual, "ResolveShape", "medical.coverage").ToString());
            Assert.AreEqual("Food", U.Call(visual, "ResolveShape", "unknown_food").ToString());

            foreach (string shapeName in new[] { "Can", "Bottle", "Bandage", "MedKitWhite", "MedKitRed", "Medical", "Food" })
            {
                object shape = System.Enum.Parse(shapeType, shapeName);
                int before = models.GetComponentsInChildren<MeshRenderer>(true).Length;
                U.Call(visualType, "Build", models.transform, shape);
                int after = models.GetComponentsInChildren<MeshRenderer>(true).Length;
                Assert.Greater(after, before, "Shape should generate a visible model: " + shapeName);
            }

            U.Call(visual, "Rebuild", "can_food");
            Assert.IsNotNull(U.Get(visual, "model"));
            U.Call(visual, "Rebuild", (object)null);
            Assert.IsNull(U.Get(visual, "model"), "Switching to no held item should remove the old model.");

            object heldItemVariable = U.Get(survival, "syncedHeldItem");
            heldItemVariable.GetType().GetProperty("Value").SetValue(
                heldItemVariable, new FixedString64Bytes("water_flask"), null);
            U.Set(visual, "show", 1f);
            U.Call(visual, "LateUpdate");
            Transform anchor = U.Get(visual, "anchor") as Transform;
            Assert.IsNotNull(anchor);
            Assert.IsTrue(anchor.gameObject.activeSelf,
                "A held item should be shown at the actor's hand anchor.");

            heldItemVariable.GetType().GetProperty("Value").SetValue(
                heldItemVariable, default(FixedString64Bytes), null);
            U.Call(visual, "LateUpdate");
            Assert.IsFalse(anchor.gameObject.activeSelf,
                "Clearing the held item should hide its anchor.");
        }
        finally
        {
            Transform anchor = U.Get(visual, "anchor") as Transform;
            UnityEngine.Object.DestroyImmediate(models);
            UnityEngine.Object.DestroyImmediate(actor);
            if (anchor)
                UnityEngine.Object.DestroyImmediate(anchor.gameObject);
            UnityEngine.Object.DestroyImmediate(database);
            UnityEngine.Object.DestroyImmediate(healingItem);
        }
    }

    [Test]
    public void CORE05_Vfx_EmitAllSharedParticleEffectsInCoverageMode()
    {
        Type vfx = U.GameType("ZimboVfx");
        string[] cachedFields = { "debris", "dust", "sparkle", "groundPlane", "cubeMesh", "softTexture" };
        var oldValues = new object[cachedFields.Length];
        for (int i = 0; i < cachedFields.Length; i++)
        {
            oldValues[i] = U.Get(vfx, cachedFields[i]);
            U.Set(vfx, cachedFields[i], null);
        }
        bool oldEnabled = (bool)U.Get(vfx, "Enabled");
        float oldDensity = (float)U.Get(vfx, "Density");
        object oldForce = U.Get(vfx, "forceCanPlayForCoverage");
        object oldUnavailable = U.Get(vfx, "forceParticleSystemUnavailableForCoverage");
        GameObject rootBefore = GameObject.Find("Zimbo VFX");
        var oldChildren = new System.Collections.Generic.HashSet<int>();
        if (rootBefore)
            foreach (Transform child in rootBefore.transform)
                oldChildren.Add(child.gameObject.GetInstanceID());
        Material soft = null;
        Material solid = null;
        Material fallback = null;
        try
        {
            U.Set(vfx, "Enabled", true);
            U.Set(vfx, "Density", 0f);
            U.Set(vfx, "forceCanPlayForCoverage", true);

            U.Call(vfx, "Debris", Vector3.one, null, 2, 4f, 0.1f, float.NaN, Vector3.forward);
            U.Call(vfx, "Debris", Vector3.zero, new[] { Color.red }, 1, 0f, 0.1f, 0f, Vector3.zero);
            U.Call(vfx, "Dust", Vector3.zero, Color.gray, 2, 0.5f, 1f);
            U.Call(vfx, "Sparkle", Vector3.one, Color.cyan, 2, 0.5f, 0.1f);
            U.Call(vfx, "Pillar", Vector3.zero, Color.yellow, 2, 2f);
            U.Call(vfx, "Shockwave", Vector3.zero, Color.white, 3f, 2);
            U.Call(vfx, "Debris", Vector3.zero, null, 0, 1f, 0.1f, 0f, Vector3.zero);
            U.Call(vfx, "Dust", Vector3.zero, Color.white, 0, 1f, 1f);
            U.Call(vfx, "Sparkle", Vector3.zero, Color.white, 0, 1f, 1f);
            U.Call(vfx, "Pillar", Vector3.zero, Color.white, 0, 1f);
            U.Call(vfx, "Shockwave", Vector3.zero, Color.white, 1f, 0);
            U.Call(vfx, "Dust", Vector3.zero, Color.gray, 1, 0.5f, 1f);

            ParticleSystem debris = U.Get(vfx, "debris") as ParticleSystem;
            ParticleSystem dust = U.Get(vfx, "dust") as ParticleSystem;
            ParticleSystem sparkle = U.Get(vfx, "sparkle") as ParticleSystem;
            Assert.IsNotNull(debris);
            Assert.IsNotNull(dust);
            Assert.IsNotNull(sparkle);
            Assert.Greater(debris.particleCount, 0);
            Assert.Greater(dust.particleCount, 0);
            Assert.Greater(sparkle.particleCount, 0);

            Texture2D texture = U.Call(vfx, "GetSoftTexture") as Texture2D;
            Assert.AreSame(texture, U.Call(vfx, "GetSoftTexture"), "Soft texture should be cached.");
            soft = U.Call(vfx, "CreateParticleMaterial", true, texture) as Material;
            solid = U.Call(vfx, "CreateParticleMaterial", false, texture) as Material;
            fallback = U.Call(vfx, "LoadMaterial", "missing/coverage-material", true) as Material;
            Assert.IsNotNull(soft);
            Assert.IsNotNull(solid);
            Assert.IsNotNull(fallback);
            Assert.IsNotNull(U.Call(vfx, "CreateSoftSystem", "Coverage Soft System", 16));

            U.Set(vfx, "debris", null);
            U.Set(vfx, "dust", null);
            U.Set(vfx, "sparkle", null);
            U.Set(vfx, "forceParticleSystemUnavailableForCoverage", true);
            U.Call(vfx, "Debris", Vector3.zero, null, 1, 1f, 0.1f, 0f, Vector3.zero);
            U.Call(vfx, "Dust", Vector3.zero, Color.white, 1, 1f, 1f);
            U.Call(vfx, "Sparkle", Vector3.zero, Color.white, 1, 1f, 1f);
            U.Call(vfx, "Pillar", Vector3.zero, Color.white, 1, 1f);
            U.Call(vfx, "Shockwave", Vector3.zero, Color.white, 1f, 8);
            U.Set(vfx, "forceParticleSystemUnavailableForCoverage", false);

            U.Set(vfx, "forceCanPlayForCoverage", false);
            Assert.IsNull(U.Call(vfx, "CreateSoftSystem", "Disabled Coverage System", 16));
            U.Call(vfx, "Debris", Vector3.zero, null, 0, 1f, 0.1f, 0f, Vector3.zero);
            U.Call(vfx, "Dust", Vector3.zero, Color.white, 0, 1f, 1f);
            U.Call(vfx, "Sparkle", Vector3.zero, Color.white, 0, 1f, 1f);
            U.Call(vfx, "Pillar", Vector3.zero, Color.white, 0, 1f);
            U.Call(vfx, "Shockwave", Vector3.zero, Color.white, 1f, 0);
        }
        finally
        {
            U.Set(vfx, "forceParticleSystemUnavailableForCoverage", oldUnavailable);
            U.Set(vfx, "forceCanPlayForCoverage", oldForce);
            U.Set(vfx, "Enabled", oldEnabled);
            U.Set(vfx, "Density", oldDensity);
            if (soft) UnityEngine.Object.DestroyImmediate(soft);
            if (solid) UnityEngine.Object.DestroyImmediate(solid);
            if (fallback) UnityEngine.Object.DestroyImmediate(fallback);

            GameObject rootAfter = GameObject.Find("Zimbo VFX");
            if (rootAfter)
            {
                for (int i = rootAfter.transform.childCount - 1; i >= 0; i--)
                {
                    GameObject child = rootAfter.transform.GetChild(i).gameObject;
                    if (!oldChildren.Contains(child.GetInstanceID()))
                        UnityEngine.Object.DestroyImmediate(child);
                }
                if (!rootBefore)
                    UnityEngine.Object.DestroyImmediate(rootAfter);
            }
            for (int i = 0; i < cachedFields.Length; i++)
                U.Set(vfx, cachedFields[i], oldValues[i]);
        }
    }

    [UnityTest]
    public System.Collections.IEnumerator CORE05_WeaponGroundCollider_OfflineProbeTracksWallAndDisablesSafely()
    {
        GameObject actor = new GameObject("Offline weapon probe actor");
        actor.transform.position = new Vector3(25000f, 0f, 25000f);
        actor.SetActive(false);
        CharacterController controller = actor.AddComponent<CharacterController>();
        Component playerMovement = actor.AddComponent(U.GameType("ZimboPlayerMovement"));

        GameObject probeObject = new GameObject("Weapon wall probe");
        probeObject.transform.SetParent(actor.transform, false);
        probeObject.transform.localPosition = new Vector3(0f, 3f, -2f);
        SphereCollider probe = probeObject.AddComponent<SphereCollider>();
        probe.radius = 0.22f;
        Component solver = probeObject.AddComponent(U.GameType("ZimboWeaponGroundCollider"));
        U.Set(solver, "onlyWhenHoldingGun", false);

        GameObject wall = GameObject.CreatePrimitive(PrimitiveType.Cube);
        wall.name = "Probe test wall";
        wall.transform.position = actor.transform.position + new Vector3(0f, 3f, -1.2f);
        wall.transform.localScale = new Vector3(2f, 2f, 0.1f);
        GameObject missingPlayer = null;
        GameObject wrongParentActor = null;

        try
        {
            actor.SetActive(true);
            yield return null;
            playerMovement.GetType().GetProperty("AimDirectionWorldXZ").GetSetMethod(true)
                .Invoke(playerMovement, new object[] { Vector3.back });
            Physics.SyncTransforms();

            Assert.IsTrue((bool)U.Call(solver, "CanSimulateCollision"),
                "Offline player should own collision resolution.");
            U.Call(solver, "LateUpdate");
            Assert.IsTrue(probe.isTrigger, "The probe must not be pushed by PhysX independently.");
            Assert.IsTrue(probe.enabled, "The offline probe should activate when enabled for all items.");
            Assert.IsTrue((bool)U.Get(solver, "pushedThisFrame"),
                "The wall between Player and the probe should push the Player back.");

            Collider wallCollider = wall.GetComponent<Collider>();
            Assert.IsTrue((bool)U.Call(solver, "IsValidObstacle", wallCollider));
            Assert.IsFalse((bool)U.Call(solver, "IsValidObstacle", probe),
                "Player child colliders must not be treated as obstacles.");
            Assert.IsFalse((bool)U.Call(solver, "IsValidObstacle", (object)null));
            GameObject ignoredObject = new GameObject("Ignored probe trigger");
            SphereCollider ignoredCollider = ignoredObject.AddComponent<SphereCollider>();
            ignoredCollider.isTrigger = true;
            Assert.IsFalse((bool)U.Call(solver, "IsValidObstacle", ignoredCollider));
            ignoredCollider.isTrigger = false;
            ignoredCollider.enabled = false;
            Assert.IsFalse((bool)U.Call(solver, "IsValidObstacle", ignoredCollider));

            float nearest = 10f;
            Assert.IsTrue(Physics.Raycast(wall.transform.position + Vector3.up * 2f, Vector3.down,
                out RaycastHit horizontalHit, 10f));
            object[] castArgs = { horizontalHit, nearest };
            U.FindMethod(solver.GetType(), "CheckCastHit", 2).Invoke(solver, castArgs);
            Assert.AreEqual(nearest, (float)castArgs[1],
                "Horizontal floor or ceiling hits should be ignored.");
            Assert.IsTrue(Physics.Raycast(wall.transform.position + Vector3.right * 2f, Vector3.left,
                out RaycastHit sideHit, 5f));
            castArgs = new object[] { sideHit, nearest };
            U.FindMethod(solver.GetType(), "CheckCastHit", 2).Invoke(solver, castArgs);
            Assert.Less((float)castArgs[1], nearest,
                "The nearest vertical obstacle should be retained.");
            UnityEngine.Object.DestroyImmediate(ignoredObject);

            controller.enabled = false;
            Assert.IsFalse((bool)U.Call(solver, "CanSimulateCollision"));
            U.Call(solver, "LateUpdate");
            Assert.IsFalse(probe.enabled, "Probe should turn off when its CharacterController is disabled.");

            controller.enabled = true;
            U.Set(solver, "onlyWhenHoldingGun", true);
            U.Call(solver, "LateUpdate");
            Assert.IsFalse(probe.enabled, "Gun-only probe should stay off without a weapon visual.");

            Component onlineBridge = actor.AddComponent(U.GameType("ZimboOnlinePlayerBridge"));
            U.Set(solver, "onlineBridge", onlineBridge);
            Assert.IsFalse((bool)U.Call(solver, "CanSimulateCollision"),
                "An unspawned online Player must not resolve collisions locally.");
            U.Call(solver, "LateUpdate");
            Assert.IsFalse(probe.enabled);
            U.Set(solver, "onlineBridge", null);

            missingPlayer = new GameObject("Missing weapon collider player");
            missingPlayer.SetActive(false);
            missingPlayer.AddComponent<SphereCollider>();
            Component invalidSolver = missingPlayer.AddComponent(U.GameType("ZimboWeaponGroundCollider"));
            UnityEngine.TestTools.LogAssert.Expect(LogType.Error,
                new System.Text.RegularExpressions.Regex("Thiếu Player, CharacterController hoặc SphereCollider"));
            missingPlayer.SetActive(true);
            Assert.IsFalse((bool)U.Call(invalidSolver, "CanSimulateCollision"));
            U.Call(invalidSolver, "LateUpdate");

            wrongParentActor = new GameObject("Nested weapon collider player");
            wrongParentActor.SetActive(false);
            wrongParentActor.AddComponent<CharacterController>();
            wrongParentActor.AddComponent(U.GameType("ZimboPlayerMovement"));
            GameObject middle = new GameObject("Invalid extra hierarchy level");
            middle.transform.SetParent(wrongParentActor.transform, false);
            GameObject nestedProbe = new GameObject("Nested probe");
            nestedProbe.transform.SetParent(middle.transform, false);
            nestedProbe.AddComponent<SphereCollider>();
            Component nestedSolver = nestedProbe.AddComponent(U.GameType("ZimboWeaponGroundCollider"));
            UnityEngine.TestTools.LogAssert.Expect(LogType.Error,
                new System.Text.RegularExpressions.Regex("Hãy đặt GameObject này làm con trực tiếp"));
            wrongParentActor.SetActive(true);
            Assert.IsFalse((bool)U.Call(nestedSolver, "CanSimulateCollision"));
        }
        finally
        {
            UnityEngine.Object.DestroyImmediate(wall);
            if (wrongParentActor)
                UnityEngine.Object.DestroyImmediate(wrongParentActor);
            if (missingPlayer)
                UnityEngine.Object.DestroyImmediate(missingPlayer);
            UnityEngine.Object.DestroyImmediate(actor);
        }
    }

    [UnityTest]
    public System.Collections.IEnumerator CORE05_MenuKhoiDongDuocHostVaPlayer()
    {
        yield return U.LoadWorldTime();

        Type networkType = U.GameType("Unity.Netcode.NetworkManager");
        object network = U.Get(networkType, "Singleton");
        Assert.IsNotNull(network, "Menu chưa tạo NetworkManager.");
        Assert.IsTrue((bool)U.Get(network, "IsListening"), "Host chưa bắt đầu lắng nghe.");
        Assert.IsTrue((bool)U.Get(network, "IsServer"), "Phiên từ menu không chạy server/Host.");
        Assert.IsTrue((bool)U.Get(network, "IsHost"), "Phiên offline phải chạy ở chế độ Host.");

        object localClient = U.Get(network, "LocalClient");
        Assert.IsNotNull(localClient, "Host chưa tạo LocalClient.");
        object playerObject = U.Get(localClient, "PlayerObject");
        Assert.IsNotNull(playerObject, "Host chưa spawn PlayerObject.");

        Component builder = ((Component)playerObject).GetComponent(
            U.GameType("ZimboOnlinePlayerBuilder"));
        Assert.IsNotNull(builder, "Host player needs the online builder component.");
        U.Call(builder, "RequestCraft", -1);
        U.Call(builder, "RequestCraft", int.MaxValue, 1);
        U.Call(builder, "RequestLoadTurret", int.MaxValue);
        U.Call(builder, "RequestToggleGate", int.MaxValue);
        U.Call(builder, "RequestSleep", int.MaxValue);
        Type structureDataType = U.GameType("ZimboStructureNet");
        object structureData = Activator.CreateInstance(structureDataType);
        U.Call(builder, "BroadcastStructure", structureData, false);
        U.Call(builder, "BroadcastTurretShot", Vector3.zero, Vector3.zero);

        U.Call(builder, "FullStateRpc", Array.CreateInstance(structureDataType, 0));
        U.Call(builder, "StructureRpc", structureData, false);

        object rpcParams = Activator.CreateInstance(U.GameType("Unity.Netcode.RpcParams"));
        U.Call(builder, "PlaceRpc", -1, Vector3.zero, 0, rpcParams);
        U.Call(builder, "LoadTurretRpc", int.MaxValue, rpcParams);
        U.Call(builder, "ToggleGateRpc", int.MaxValue, rpcParams);
        U.Call(builder, "SleepRpc", int.MaxValue, rpcParams);
        U.Call(builder, "RemoveRpc", int.MaxValue, rpcParams);
        U.Call(builder, "TurretShotRpc", Vector3.zero, Vector3.zero, 18f, 18f);
    }

    [UnityTest]
    public System.Collections.IEnumerator CORE05_NetcodeBootstrap_HostRejectsDuplicateStartWhileNetworkActive()
    {
        yield return U.LoadWorldTime();
        Type bootstrapType = U.GameType("ZimboNetcodeBootstrap");
        Component bootstrap = UnityEngine.Object.FindFirstObjectByType(bootstrapType) as Component;
        object network = U.Get(U.GameType("Unity.Netcode.NetworkManager"), "Singleton");
        Assert.IsNotNull(bootstrap);
        Assert.IsNotNull(network);
        Assert.IsTrue((bool)U.Get(network, "IsListening"), "Host test must begin with its menu-launched session active.");

        var task = U.Call(bootstrap, "StartHostFromMenuAsync", "", null, "second-host", false, 2, (ushort)7777)
            as System.Threading.Tasks.Task;
        Assert.IsNotNull(task);
        while (!task.IsCompleted)
            yield return null;

        object result = task.GetType().GetProperty("Result").GetValue(task);
        Assert.IsFalse((bool)U.Get(result, "success"));
        Assert.AreEqual("The network is busy. Please try again.", U.Get(bootstrap, "LastMenuError"));
        Assert.IsTrue((bool)U.Get(network, "IsListening"), "A rejected duplicate start must preserve the active Host.");
    }

    [UnityTest]
    public System.Collections.IEnumerator CORE05_NetcodeBootstrap_HostApiStartsPreparedWorldAfterShutdown()
    {
        yield return U.LoadWorldTime();

        Type bootstrapType = U.GameType("ZimboNetcodeBootstrap");
        Type saveType = U.GameType("ZimboWorldSaveSystem");
        Component bootstrap = UnityEngine.Object.FindFirstObjectByType(bootstrapType) as Component;
        object network = U.Get(U.GameType("Unity.Netcode.NetworkManager"), "Singleton");
        Component save = U.Get(saveType, "Instance") as Component;
        Assert.IsNotNull(bootstrap);
        Assert.IsNotNull(network);
        Assert.IsNotNull(save);
        Assert.IsTrue((bool)U.Get(save, "IsReady"));

        U.Call(network, "Shutdown", false);
        float shutdownTimeout = Time.realtimeSinceStartup + 8f;
        while (Time.realtimeSinceStartup < shutdownTimeout &&
               ((bool)U.Get(network, "IsListening") || (bool)U.Get(network, "ShutdownInProgress")))
            yield return null;
        Assert.IsFalse((bool)U.Get(network, "IsListening"), "The old Host must stop before the restart.");

        string worldId = (string)U.Get(save, "WorldId");
        var task = U.Call(bootstrap, "StartHostFromMenuAsync",
            worldId, null, "coverage-restart", false, 1, (ushort)7778)
            as System.Threading.Tasks.Task;
        Assert.IsNotNull(task);
        float startTimeout = Time.realtimeSinceStartup + 10f;
        while (Time.realtimeSinceStartup < startTimeout && !task.IsCompleted)
            yield return null;
        Assert.IsTrue(task.IsCompleted, "Host start should finish without a Relay await.");

        object result = task.GetType().GetProperty("Result").GetValue(task);
        Assert.IsTrue((bool)U.Get(result, "success"), (string)U.Get(result, "error"));
        Assert.IsTrue((bool)U.Get(network, "IsHost"));
        Assert.AreEqual((ushort)7778, U.Get(bootstrap, "LanPort"));
        Assert.IsFalse((bool)U.Get(bootstrap, "UsesRelay"));

        U.Call(network, "Shutdown", false);
        shutdownTimeout = Time.realtimeSinceStartup + 8f;
        while (Time.realtimeSinceStartup < shutdownTimeout &&
               ((bool)U.Get(network, "IsListening") || (bool)U.Get(network, "ShutdownInProgress")))
            yield return null;
        Assert.IsFalse((bool)U.Get(network, "IsListening"));

        U.Set(bootstrap, "portInput", "7779");
        Assert.IsTrue((bool)U.Call(bootstrap, "StartDedicatedServer"),
            (string)U.Get(bootstrap, "status"));
        Assert.IsTrue((bool)U.Get(network, "IsServer"));
        Assert.IsFalse((bool)U.Get(network, "IsHost"));
    }

    [UnityTest]
    public System.Collections.IEnumerator CORE05_OnlinePlayerHealth_ServerDamageHealingAndMaxHealthRestore()
    {
        yield return U.LoadWorldTime();
        GameObject player = U.LocalPlayerGameObject();
        Component onlineHealth = player.GetComponent(U.GameType("ZimboOnlinePlayerHealth"));
        Component playerHealth = player.GetComponent(U.GameType("ZimboPlayerHealth"));
        Behaviour onlineCombat = player.GetComponent(U.GameType("ZimboOnlineWeaponCombat")) as Behaviour;
        Assert.IsNotNull(onlineHealth);
        Assert.IsNotNull(playerHealth);
        Assert.IsNotNull(onlineCombat);
        Assert.IsTrue((bool)U.Get(onlineHealth, "IsServer"));
        Assert.IsTrue((bool)U.Get(onlineHealth, "IsSpawned"));

        string originalState = (string)U.Call(playerHealth, "CaptureWorldState");
        float originalMaximum = (float)U.Get(onlineHealth, "MaxHealth");
        object originalDead = U.Get(playerHealth, "isDead");
        bool originalCombatEnabled = onlineCombat.enabled;
        try
        {
            Assert.IsFalse((bool)U.Call(onlineHealth, "TakeServerDamage", 0f, "coverage-invalid"));
            Assert.IsFalse((bool)U.Call(onlineHealth, "HealOnServer", 0f,
                System.Enum.Parse(U.GameType("ZimboHealingSource"), "Other")));
            Assert.IsTrue((bool)U.Call(onlineHealth, "TakeServerDamage", 2f, "coverage-damage"));
            Assert.IsFalse((bool)U.Call(onlineHealth, "TakeServerDamage", 2f, "coverage-damage"),
                "The same hit key must not apply damage twice.");
            Assert.IsTrue((bool)U.Call(onlineHealth, "HealOnServer", 1f,
                System.Enum.Parse(U.GameType("ZimboHealingSource"), "Bandage")));

            Assert.IsFalse((bool)U.Call(onlineHealth, "SetMaxHealthOnServer", 0f, true));
            Assert.IsTrue((bool)U.Call(onlineHealth, "SetMaxHealthOnServer", originalMaximum + 50f, true));
            Assert.AreEqual(originalMaximum + 50f, U.Get(onlineHealth, "MaxHealth"));
            Assert.IsTrue((bool)U.Call(onlineHealth, "SetMaxHealthOnServer", originalMaximum + 25f, false));
            Assert.AreEqual(originalMaximum + 25f, U.Get(onlineHealth, "MaxHealth"));

            U.Set(playerHealth, "isDead", true);
            U.Call(onlineHealth, "UpdateServerCombatState");
            Assert.IsFalse(onlineCombat.enabled, "Combat should stop while the server health is dead.");
            U.Set(playerHealth, "isDead", false);
            U.Call(onlineHealth, "UpdateServerCombatState");
            Assert.IsTrue(onlineCombat.enabled, "Combat should resume only after this bridge disabled it.");
        }
        finally
        {
            U.Set(playerHealth, "isDead", originalDead);
            U.Call(playerHealth, "ApplyWorldState", originalState);
            U.Call(onlineHealth, "UpdateServerCombatState");
            onlineCombat.enabled = originalCombatEnabled;
        }

        Assert.AreEqual(originalMaximum, U.Get(onlineHealth, "MaxHealth"),
            "Test must restore the spawned player's persisted health state.");

        GameObject unspawnedPlayer = new GameObject("Unspawned online health guard");
        unspawnedPlayer.SetActive(false);
        Component unspawnedHealth = unspawnedPlayer.AddComponent(U.GameType("ZimboOnlinePlayerHealth"));
        U.Call(unspawnedHealth, "UpdateServerCombatState");
        UnityEngine.Object.DestroyImmediate(unspawnedPlayer);
    }

    [UnityTest]
    public System.Collections.IEnumerator CORE05_PlayerRegistry_IndexesOnlySpawnedHostPlayers()
    {
        yield return U.LoadWorldTime();
        Type registry = U.GameType("ZimboOnlinePlayerRegistry");
        GameObject player = U.LocalPlayerGameObject();
        Type onlineType = U.GameType("ZimboOnlinePlayerHealth");
        Type legacyType = U.GameType("ZimboPlayerHealth");
        Component online = player.GetComponent(onlineType);
        Component legacy = player.GetComponent(legacyType);
        Assert.IsNotNull(online);
        Assert.IsNotNull(legacy);
        Assert.IsTrue((bool)U.Get(online, "IsSpawned"));
        Assert.IsTrue((bool)U.Get(online, "IsServer"));

        Type entryType = registry.GetNestedType("PlayerEntry");
        Type listType = typeof(List<>).MakeGenericType(entryType);
        IList entries = (IList)Activator.CreateInstance(listType);
        try
        {
            U.Call(registry, "CopyServerPlayersTo", new object[] { null });
            object[] nullTransformArgs = { null, Activator.CreateInstance(entryType) };
            Assert.IsFalse((bool)registry.GetMethod("TryGetServerPlayer").Invoke(null, nullTransformArgs));
            U.Call(registry, "Register", null, legacy);
            U.Call(registry, "Register", online, null);
            U.Call(registry, "Unregister", new object[] { null });

            // A despawned entry must be pruned during the next server snapshot.
            FieldInfo registryEntries = registry.GetField("serverPlayers", BindingFlags.Static | BindingFlags.NonPublic);
            IList liveRegistry = (IList)registryEntries.GetValue(null);
            liveRegistry.Add(Activator.CreateInstance(entryType));
            U.Call(registry, "CopyServerPlayersTo", entries);
            Assert.Greater(entries.Count, 0, "Host spawn should be registered for enemy targeting.");
            Assert.IsFalse(liveRegistry.Contains(Activator.CreateInstance(entryType)),
                "Copy must prune stale entries whose NetworkObject has despawned.");
            bool found = false;
            foreach (object entry in entries)
            {
                if ((Transform)U.Get(entry, "Transform") == player.transform)
                {
                    found = true;
                    Assert.IsTrue((bool)U.Get(entry, "IsRegistered"));
                    Assert.IsTrue((bool)U.Get(entry, "IsValid"));
                }
            }
            Assert.IsTrue(found);

            object result = Activator.CreateInstance(entryType);
            object[] args = { player.transform, result };
            Assert.IsTrue((bool)registry.GetMethod("TryGetServerPlayer").Invoke(null, args));
            Assert.AreEqual(player.transform, U.Get(args[1], "Transform"));

            U.Call(registry, "Register", online, legacy);
            U.Call(registry, "CopyServerPlayersTo", entries);
            int matchingEntries = 0;
            foreach (object entry in entries)
                if ((Transform)U.Get(entry, "Transform") == player.transform)
                    matchingEntries++;
            Assert.AreEqual(1, matchingEntries,
                "Registering the same NetworkObject again must update rather than duplicate the entry.");

            U.Call(registry, "Unregister", online);
            args = new object[] { player.transform, Activator.CreateInstance(entryType) };
            Assert.IsFalse((bool)registry.GetMethod("TryGetServerPlayer").Invoke(null, args));
            U.Call(registry, "Register", online, legacy);
        }
        finally
        {
            // Restore the live host player's registration for subsequent checks.
            U.Call(registry, "Register", online, legacy);
        }
    }

    [Test]
    public void CORE05_ItemRoi_HetHanDungTaiMocThoiGian()
    {
        Type store = U.GameType("ZimboOnlineWorldItemStore");
        const long now = 100_000_000L;
        const long lifetime = 10_000L;

        Assert.IsTrue((bool)U.Call(store, "HasExpired", now - lifetime, now, lifetime),
            "Item phải hết hạn đúng tại ngưỡng TTL.");
        Assert.IsFalse((bool)U.Call(store, "HasExpired", now - lifetime + 1, now, lifetime),
            "Item chưa đủ TTL không được dọn.");
        Assert.IsFalse((bool)U.Call(store, "HasExpired", now + 1, now, lifetime),
            "Mốc thời gian tương lai không được xem là hết hạn.");
    }

    [Test]
    public void CORE05_XpOrb_ClientSnapshotVaThuHoiCapNhatDanhSach()
    {
        GameObject host = new GameObject("CORE05 XP Orb Test");
        Component director = host.AddComponent(U.GameType("ZimboOnlineXpDirector"));

        try
        {
            U.Call(director, "ClientSpawnSnapshot", 731, Vector3.zero, 5, 0f);
            U.Call(director, "ClientSpawnSnapshot", 731, Vector3.one, 9, 0f);
            IList orbs = (IList)U.Get(director, "orbs");
            Assert.AreEqual(1, orbs.Count, "Snapshot trùng ID không được tạo thêm viên XP.");

            U.Call(director, "ClientCollect", 731, 0UL);
            Assert.AreEqual(0, orbs.Count, "Xác nhận nhặt phải xóa viên XP phía Client.");
        }
        finally
        {
            UnityEngine.Object.DestroyImmediate(host);
        }
    }

    [Test]
    public void CORE05_XpOrb_ClientMoPhongVatLyVaNhayMatKhiHetHan()
    {
        GameObject host = new GameObject("CORE05 XP Simulation Test");
        Component director = host.AddComponent(U.GameType("ZimboOnlineXpDirector"));

        try
        {
            U.Call(director, "ClientSpawn", 732, Vector3.zero, 5);
            IList orbs = (IList)U.Get(director, "orbs");
            Assert.AreEqual(1, orbs.Count);

            // Tạo trạng thái rơi chạm đất để kiểm tra nhánh nảy và render client.
            object orb = orbs[0];
            U.Set(orb, "position", Vector3.zero);
            U.Set(orb, "groundY", 1f);
            U.Set(orb, "velocity", Vector3.zero);
            orbs[0] = orb;
            U.Call(director, "Update");

            orb = orbs[0];
            Assert.AreEqual(1f, ((Vector3)U.Get(orb, "position")).y, 0.001f,
                "XP phải được giữ trên mặt đất sau mô phỏng.");
            Assert.AreEqual(0f, ((Vector3)U.Get(orb, "velocity")).y, 0.001f,
                "Nảy yếu phải được triệt tiêu.");

            U.Set(orb, "age", (float)U.Get(director, "orbLifetime"));
            orbs[0] = orb;
            U.Call(director, "Update");
            Assert.AreEqual(0, orbs.Count, "XP quá TTL phải bị loại khỏi mô phỏng.");
        }
        finally
        {
            UnityEngine.Object.DestroyImmediate(host);
        }
    }

    [UnityTest]
    public System.Collections.IEnumerator CORE05_XpOrb_HostSinhVaCongXPKhiNhat()
    {
        yield return U.LoadWorldTime();

        GameObject player = U.LocalPlayerGameObject();
        Component progression = player.GetComponent(U.GameType("ZimboOnlinePlayerProgression"));
        Assert.IsNotNull(progression, "Player Host thiếu progression.");
        int before = (int)U.Get(progression, "Xp");

        Type directorType = U.GameType("ZimboOnlineXpDirector");
        object director = U.Call(directorType, "EnsureInstance");
        Assert.IsNotNull(director, "Host chưa tạo XP Director.");
        U.Set(director, "collectRadius", 100f);
        U.Call(director, "SpawnXpServer", player.transform.position, 12);

        float timeout = Time.realtimeSinceStartup + 3f;
        while (Time.realtimeSinceStartup < timeout &&
               (int)U.Get(progression, "Xp") < before + 12)
            yield return null;

        Assert.AreEqual(before + 12, U.Get(progression, "Xp"),
            "Host phải cộng XP đúng lúc viên XP chạm Player.");
    }

    [Test]
    public void CORE05_SaveCu_ThieuMocTao_DuocCapMocMoiAnToan()
    {
        Type store = U.GameType("ZimboOnlineWorldItemStore");
        const long now = 987_654_321L;

        Assert.AreEqual(now, U.Call(store, "NormalizeCreatedUtcTicks", 0L, now),
            "Save cũ chưa có timestamp cần được giữ thêm một chu kỳ TTL.");
        Assert.AreEqual(123L, U.Call(store, "NormalizeCreatedUtcTicks", 123L, now),
            "Không được làm mới tuổi của item đã có timestamp.");
    }

    [Test]
    public void CORE05_Netcode_ProfileValidationVaUpgradeCardDescription()
    {
        Type bootstrap = U.GameType("ZimboNetcodeBootstrap");
        Assert.IsTrue((bool)U.Call(bootstrap, "IsValidProfile", "Player_123"));
        Assert.IsTrue((bool)U.Call(bootstrap, "IsValidPlayerProfile", "Player_123"));
        Assert.IsFalse((bool)U.Call(bootstrap, "IsValidProfile", ""));
        Assert.IsFalse((bool)U.Call(bootstrap, "IsValidPlayerProfile", ""));
        Assert.IsFalse((bool)U.Call(bootstrap, "IsValidProfile", new string('x', 33)));
        Assert.IsFalse((bool)U.Call(bootstrap, "IsValidProfile", "player name"));
        Assert.IsFalse((bool)U.Call(bootstrap, "IsValidProfile", "player!"));

        Type statType = U.GameType("ZimboUpgradeStat");
        Type cardType = U.GameType("ZimboUpgradeCard");
        object card = Activator.CreateInstance(cardType, new object[]
        {
            "coverage", "Coverage", "Damage +{0}%", Enum.Parse(statType, "Damage"),
            0.2f, 5, 1, Color.white
        });
        Assert.AreEqual("Damage +20%", U.Call(card, "FormatDescription"));

        U.Set(card, "description", "Broken {");
        Assert.AreEqual("Broken {", U.Call(card, "FormatDescription"),
            "Mô tả lỗi format phải giữ nguyên thay vì làm hỏng UI.");
    }

    [Test]
    public void CORE05_ItemDatabase_TimItemVaTuChoiDuLieuLoi()
    {
        ScriptableObject database = ScriptableObject.CreateInstance(U.GameType("ZimboItemDatabase"));
        ScriptableObject valid = U.CreateItem("material.coverage", "Material");
        ScriptableObject duplicate = U.CreateItem("material.coverage", "Material");
        ScriptableObject invalid = U.CreateItem(" ", "Material");
        Type itemType = U.GameType("ZimboItemDefinition");

        try
        {
            IList mixed = U.CreateList(itemType);
            mixed.Add(valid);
            mixed.Add(duplicate);
            mixed.Add(null);
            mixed.Add(invalid);
            U.Set(database, "items", mixed);
            Assert.IsFalse((bool)U.Call(database, "ValidateDatabase", false),
                "Database phải từ chối ID trùng, item null và item lỗi.");
            object[] query = { "material.coverage", null };
            bool found = (bool)U.FindMethod(database.GetType(), "TryGetItem", 2).Invoke(database, query);
            Assert.IsTrue(found,
                "Item hợp lệ đầu tiên vẫn cần được tra cứu.");
            Assert.AreSame(valid, query[1]);

            query = new object[] { " ", null };
            Assert.IsFalse((bool)U.FindMethod(database.GetType(), "TryGetItem", 2).Invoke(database, query),
                "ID rỗng hoặc chỉ có khoảng trắng phải bị từ chối.");

            IList onlyValid = U.CreateList(itemType);
            onlyValid.Add(valid);
            U.Set(database, "items", onlyValid);
            Assert.IsTrue((bool)U.Call(database, "ValidateDatabase", false));

            U.Set(database, "items", null);
            Assert.IsFalse((bool)U.Call(database, "ValidateDatabase", false),
                "Database thiếu danh sách item phải không hợp lệ.");
        }
        finally
        {
            UnityEngine.Object.DestroyImmediate(database);
            UnityEngine.Object.DestroyImmediate(valid);
            UnityEngine.Object.DestroyImmediate(duplicate);
            UnityEngine.Object.DestroyImmediate(invalid);
        }
    }

    [Test]
    public void CORE05_ItemDefinition_ValidateCategoryVaDuLieuDan()
    {
        ScriptableObject item = U.CreateItem("material.coverage", "Material");
        ScriptableObject weapon = ScriptableObject.CreateInstance(U.GameType("WeaponData"));
        System.Reflection.MethodInfo validate = U.FindMethod(item.GetType(), "ValidateDefinition", 1);

        bool IsValid() => (bool)validate.Invoke(item, new object[] { null });

        try
        {
            Assert.IsTrue(IsValid());
            U.Set(item, "itemId", "");
            Assert.IsFalse(IsValid(), "ID rỗng phải bị từ chối.");
            U.Set(item, "itemId", " material.coverage");
            Assert.IsFalse(IsValid(), "ID có khoảng trắng đầu/cuối phải bị từ chối.");
            U.Set(item, "itemId", "material.coverage");
            U.Set(item, "displayName", " ");
            Assert.IsFalse(IsValid(), "Tên hiển thị rỗng phải bị từ chối.");
            U.Set(item, "displayName", "Coverage item");

            U.Set(item, "category", "Firearm");
            Assert.IsFalse(IsValid(), "Firearm thiếu WeaponData phải bị từ chối.");
            U.Set(item, "weaponData", weapon);
            Assert.IsTrue(IsValid(), "Firearm hợp lệ phải được chấp nhận.");

            U.Set(item, "category", "MeleeWeapon");
            Assert.IsFalse(IsValid(), "Melee phải dùng WeaponData loại Melee.");
            U.Set(weapon, "weaponType", "Melee");
            Assert.IsTrue(IsValid());

            U.Set(item, "category", "Consumable");
            U.Set(item, "ammoType", "Rifle");
            U.Set(item, "weaponData", null);
            Assert.IsFalse(IsValid(), "Đạn phải thuộc loại Material.");
            U.Set(item, "category", "Material");
            Assert.IsTrue(IsValid(), "Ammo Material không có WeaponData là hợp lệ.");
            U.Set(item, "weaponData", null);
            U.Set(item, "ammoStackLimit", 26);
            Assert.IsFalse(IsValid(), "Ammo Stack vượt 25 phải bị từ chối.");
            U.Set(item, "ammoStackLimit", 0);
            Assert.IsFalse(IsValid(), "Ammo Stack nhỏ hơn 1 phải bị từ chối.");
            U.Set(item, "ammoStackLimit", 25);
            U.Set(item, "weaponData", weapon);
            Assert.IsFalse(IsValid(), "Item đạn không được chứa WeaponData.");
        }
        finally
        {
            UnityEngine.Object.DestroyImmediate(item);
            UnityEngine.Object.DestroyImmediate(weapon);
        }
    }

    [Test]
    public void CORE05_ItemScene_HetHanThanhTombstoneVaKhongHoiSinh()
    {
        Type store = U.GameType("ZimboOnlineWorldItemStore");
        Type entryType = U.GameType("ZimboOnlineWorldItemStore+ItemEntry");
        object entry = Activator.CreateInstance(entryType, true);
        U.Set(entry, "id", "scene:chunk_a:crate_01");
        U.Set(entry, "itemId", "material.wood");
        U.Set(entry, "amount", 0);
        U.Set(entry, "position", Vector3.zero);

        Assert.IsTrue((bool)U.Call(store, "KeepExpiredRecord", "scene:chunk_a:crate_01"),
            "Item đặt sẵn cần giữ tombstone để không hồi sinh khi Chunk tải lại.");
        Assert.IsTrue((bool)U.Call(store, "ValidateEntry", entry),
            "Save phải chấp nhận scene item rỗng đã hết hạn.");
        Assert.IsFalse((bool)U.Call(store, "KeepExpiredRecord", "drop:11111111111111111111111111111111"),
            "Item rơi động hết hạn cần xóa hẳn khỏi Save.");
        Assert.IsFalse((bool)U.Call(store, "ValidateEntry", (object)null),
            "Entry null không hợp lệ.");

        U.Set(entry, "id", "drop:not-a-guid");
        U.Set(entry, "amount", 1);
        Assert.IsFalse((bool)U.Call(store, "ValidateEntry", entry),
            "Dynamic ID phải chứa GUID dạng N.");
        U.Set(entry, "id", "scene:chunk_a:crate_01");
        U.Set(entry, "itemId", " ");
        Assert.IsFalse((bool)U.Call(store, "ValidateEntry", entry),
            "Entry không có Item ID phải bị từ chối.");
        U.Set(entry, "itemId", new string('x', 61));
        Assert.IsFalse((bool)U.Call(store, "ValidateEntry", entry),
            "Item ID vượt giới hạn byte phải bị từ chối.");
        U.Set(entry, "itemId", "material.wood");
        U.Set(entry, "amount", -1);
        Assert.IsFalse((bool)U.Call(store, "ValidateEntry", entry),
            "Stack âm không hợp lệ.");
        U.Set(entry, "amount", 1);
        U.Set(entry, "position", new Vector3(float.NaN, 0f, 0f));
        Assert.IsFalse((bool)U.Call(store, "ValidateEntry", entry),
            "Vị trí không hữu hạn phải bị từ chối.");

        Type stackType = U.GameType("ZimboItemStack");
        System.Reflection.MethodInfo attach = store.GetMethod("TryAttachServer");
        Component storeInstance = U.Get(store, "Instance") as Component;
        GameObject temporaryStore = null;
        if (!storeInstance)
        {
            temporaryStore = new GameObject("Item store attach guard");
            temporaryStore.SetActive(false);
            storeInstance = temporaryStore.AddComponent(store);
        }
        object[] attachArgs =
        {
            null, false, null, null, Activator.CreateInstance(stackType), null,
            Activator.CreateInstance(stackType), Vector3.one
        };
        try
        {
            Assert.IsFalse((bool)attach.Invoke(storeInstance, attachArgs),
                "Attach phải từ chối đối tượng không có NetworkItem authoritative.");
            Assert.IsNull(attachArgs[5]);
            Assert.AreEqual(Vector3.zero, attachArgs[7]);
        }
        finally
        {
            if (temporaryStore) UnityEngine.Object.DestroyImmediate(temporaryStore);
        }
    }

    [Test]
    public void CORE05_Cleanup_HetHanXoaDropVaTombstoneItemScene()
    {
        Type storeType = U.GameType("ZimboOnlineWorldItemStore");
        Component store = U.Get(storeType, "Instance") as Component;
        GameObject temporaryHost = null;
        bool ownsStore = !store;

        if (ownsStore)
        {
            temporaryHost = new GameObject("CORE05 Item Cleanup Test");
            store = temporaryHost.AddComponent(storeType);
        }

        IDictionary records = (IDictionary)U.Get(store, "records");
        DictionaryEntry[] original = new DictionaryEntry[records.Count];
        records.CopyTo(original, 0);
        object oldNextCleanup = U.Get(store, "nextCleanupTime");
        object oldLifetime = U.Get(store, "dynamicItemLifetimeMinutes");

        try
        {
            records.Clear();
            long oldTicks = DateTime.UtcNow.AddMinutes(-31).Ticks;
            Type entryType = U.GameType("ZimboOnlineWorldItemStore+ItemEntry");

            object sceneEntry = Activator.CreateInstance(entryType, true);
            U.Set(sceneEntry, "id", "scene:chunk_a:crate_cleanup_test");
            U.Set(sceneEntry, "itemId", "material.wood");
            U.Set(sceneEntry, "amount", 2);
            U.Set(sceneEntry, "position", Vector3.zero);
            U.Set(sceneEntry, "createdUtcTicks", oldTicks);
            records.Add("scene:chunk_a:crate_cleanup_test", sceneEntry);

            object dropEntry = Activator.CreateInstance(entryType, true);
            U.Set(dropEntry, "id", "drop:11111111111111111111111111111111");
            U.Set(dropEntry, "itemId", "material.wood");
            U.Set(dropEntry, "amount", 2);
            U.Set(dropEntry, "position", Vector3.zero);
            U.Set(dropEntry, "createdUtcTicks", oldTicks);
            records.Add("drop:11111111111111111111111111111111", dropEntry);

            U.Set(store, "dynamicItemLifetimeMinutes", 30f);
            U.Set(store, "nextCleanupTime", 0f);
            U.Call(store, "CleanupExpiredDynamicItems");

            Assert.IsTrue(records.Contains("scene:chunk_a:crate_cleanup_test"),
                "Scene item cần giữ tombstone để không hồi sinh khi Chunk tải lại.");
            Assert.AreEqual(0, U.Get(sceneEntry, "amount"),
                "Scene item hết hạn phải bị ẩn bằng Stack rỗng.");
            Assert.IsFalse(records.Contains("drop:11111111111111111111111111111111"),
                "Drop động hết hạn cần bị xóa khỏi Save.");
        }
        finally
        {
            records.Clear();
            foreach (DictionaryEntry entry in original)
                records.Add(entry.Key, entry.Value);
            U.Set(store, "nextCleanupTime", oldNextCleanup);
            U.Set(store, "dynamicItemLifetimeMinutes", oldLifetime);

            if (ownsStore && temporaryHost)
                UnityEngine.Object.DestroyImmediate(temporaryHost);
        }
    }

    [Test]
    public void CORE05_ItemRoiDong_HetHanKhongGiuBanGhiRong()
    {
        Type store = U.GameType("ZimboOnlineWorldItemStore");
        Type entryType = U.GameType("ZimboOnlineWorldItemStore+ItemEntry");
        object entry = Activator.CreateInstance(entryType, true);
        U.Set(entry, "id", "drop:11111111111111111111111111111111");
        U.Set(entry, "itemId", "material.wood");
        U.Set(entry, "amount", 0);
        U.Set(entry, "position", Vector3.zero);

        Assert.IsFalse((bool)U.Call(store, "ValidateEntry", entry),
            "Item rơi động hết hạn phải bị xóa khỏi Save, không lưu Stack rỗng.");
    }

    [Test]
    public void CORE05_LootSource_GeneratedDuocLuuDeKhongSinhLai()
    {
        Type storeType = U.GameType("ZimboOnlineLootSourceStore");
        Component store = U.Get(storeType, "Instance") as Component;
        GameObject temporaryHost = null;
        bool ownsStore = !store;

        if (ownsStore)
        {
            temporaryHost = new GameObject("CORE05 Loot Save Test");
            store = temporaryHost.AddComponent(storeType);
        }

        IDictionary states = (IDictionary)U.Get(store, "serverStates");
        DictionaryEntry[] original = new DictionaryEntry[states.Count];
        states.CopyTo(original, 0);
        IDictionary releaseTimes = (IDictionary)U.Get(store, "releasedAt");
        DictionaryEntry[] originalReleaseTimes = new DictionaryEntry[releaseTimes.Count];
        releaseTimes.CopyTo(originalReleaseTimes, 0);
        object originalClock = U.Get(store, "playClock");

        try
        {
            states.Clear();
            Type stateType = U.GameType("ZimboLootSourceState");
            object generated = Enum.Parse(stateType, "Generated");
            states.Add("1:2:surface_test", generated);

            string snapshot = (string)U.Call(store, "CaptureWorldState");
            states.Clear();
            U.Call(store, "ApplyWorldState", snapshot);

            Assert.AreEqual(1, U.Get(store, "SavedSourceCount"),
                "Nguồn đã sinh Loot phải tồn tại trong World Save.");
            Assert.AreEqual(generated, states["1:2:surface_test"],
                "Tải lại World không được sinh Loot của nguồn lần nữa.");
            Assert.AreEqual("network.online-world-loot-sources", U.Get(store, "SaveKey"));
        }
        finally
        {
            states.Clear();
            foreach (DictionaryEntry entry in original)
                states.Add(entry.Key, entry.Value);
            releaseTimes.Clear();
            foreach (DictionaryEntry entry in originalReleaseTimes)
                releaseTimes.Add(entry.Key, entry.Value);
            U.Set(store, "playClock", originalClock);

            if (ownsStore && temporaryHost)
                UnityEngine.Object.DestroyImmediate(temporaryHost);
        }
    }

    [Test]
    public void CORE05_LootVuotMaxStack_DuocChiaThanhNhieuStack()
    {
        ScriptableObject item = U.CreateItem("material.test_core05", "Material");
        ScriptableObject table = U.CreateLootTable(0f, 1, 1, false, item, 1, 60, 60);

        try
        {
            List<KeyValuePair<string, int>> loot = U.RollLoot(table, 42);
            CollectionAssert.AreEqual(new[] { 25, 25, 10 }, loot.ConvertAll(stack => stack.Value),
                "GDD yêu cầu Stack World Item không vượt MaxStack và không làm mất vật phẩm.");
        }
        finally
        {
            UnityEngine.Object.DestroyImmediate(table);
            UnityEngine.Object.DestroyImmediate(item);
        }
    }

    [Test]
    public void CORE05_SupplyDrop_GiamTanSuatXuatHienVaGiuSoVatPhamMoiDot()
    {
        Type supplyDrop = U.GameType("ZimboSupplyDropEvent");
        float minimumInterval = (float)U.Get(supplyDrop, "MinInterval");
        float maximumInterval = (float)U.Get(supplyDrop, "MaxInterval");
        Assert.AreEqual(720f, minimumInterval, "Tiếp tế xuất hiện cách nhau ít nhất 12 phút.");
        Assert.AreEqual(1020f, maximumInterval, "Tiếp tế xuất hiện cách nhau tối đa 17 phút.");

        var source = System.IO.File.ReadAllText(
            System.IO.Path.Combine(Application.dataPath, "_Project/Scripts/Network/ZimboSupplyDropEvent.cs"));
        StringAssert.Contains("Random.Range(3, 6)", source,
            "Giữ nguyên 3–5 stack vật phẩm trong mỗi đợt tiếp tế.");
    }

    [Test]
    public void CORE05_EquipmentNetworkState_EqualsHashCodeVaKhacTrangThai()
    {
        Type type = U.GameType("ZimboNetworkEquipmentState");
        object first = Activator.CreateInstance(type);
        U.Set(first, "Slot", 2);
        U.Set(first, "Equipped", true);
        object same = Activator.CreateInstance(type);
        U.Set(same, "Slot", 2);
        U.Set(same, "Equipped", true);
        object different = Activator.CreateInstance(type);
        U.Set(different, "Slot", 3);
        U.Set(different, "Equipped", true);

        Assert.IsTrue((bool)U.Call(first, "Equals", same));
        Assert.AreEqual(U.Call(first, "GetHashCode"), U.Call(same, "GetHashCode"));
        Assert.IsFalse((bool)U.Call(first, "Equals", different));
        Assert.IsFalse((bool)type.GetMethod("Equals", new[] { typeof(object) })
            .Invoke(first, new object[] { "not equipment state" }));
    }

    [UnityTest]
    public System.Collections.IEnumerator CORE05_OnlineEquipmentBridge_SyncsRealHotbarAndPreservesDragState()
    {
        yield return U.LoadWorldTime();
        GameObject player = U.LocalPlayerGameObject();
        Type bridgeType = U.GameType("ZimboOnlineEquipmentBridge");
        Component bridge = player.GetComponent(bridgeType);
        Component inventory = player.GetComponent(U.GameType("ZimboOnlineInventory"));
        Assert.IsNotNull(bridge);
        Assert.IsNotNull(inventory);
        for (int frame = 0; frame < 120 && !(bool)U.Get(inventory, "IsPersistenceReady"); frame++)
            yield return null;
        Assert.IsTrue((int)U.Get(inventory, "HotbarCount") > 0,
            "Host player must have an initialized hotbar before equipment synchronization.");

        object database = U.Get(inventory, "Database");
        IEnumerable definitions = U.Get(database, "Items") as IEnumerable;
        string itemId = null;
        int slotIndex = -1;
        int originalSelected = (int)U.Get(inventory, "SelectedHotbar");
        int hotbarCount = (int)U.Get(inventory, "HotbarCount");
        int bagCount = (int)U.Get(inventory, "BagCount");

        foreach (object definition in definitions)
        {
            object weaponData = U.Get(definition, "WeaponData");
            if (!(bool)U.Get(definition, "IsWeapon") || weaponData == null ||
                (bool)U.Get(weaponData, "IsMelee"))
                continue;
            string candidateId = (string)U.Get(definition, "ItemId");
            bool alreadyOwned = false;
            for (int i = 0; i < hotbarCount + bagCount; i++)
            {
                bool fromHotbar = i < hotbarCount;
                int index = fromHotbar ? i : i - hotbarCount;
                object stack = U.Call(inventory, "GetSlot", fromHotbar, index);
                if (!(bool)U.Get(stack, "IsEmpty") &&
                    U.Call(U.Get(stack, "ItemId"), "ToString").ToString() == candidateId)
                {
                    alreadyOwned = true;
                    break;
                }
            }
            if (alreadyOwned)
                continue;

            for (int i = 0; i < hotbarCount; i++)
            {
                object stack = U.Call(inventory, "GetSlot", true, i);
                if ((bool)U.Get(stack, "IsEmpty") &&
                    (bool)U.Call(definition, "CanPlaceInHotbarSlot", i + 1))
                {
                    itemId = candidateId;
                    slotIndex = i;
                    break;
                }
            }
            if (slotIndex >= 0)
                break;
        }

        Assert.IsNotNull(itemId, "Test world needs one unowned weapon and an empty compatible hotbar slot.");
        object selectedNetworkVariable = U.Get(inventory, "selectedHotbar");
        PropertyInfo selectedValue = selectedNetworkVariable.GetType().GetProperty("Value");
        object stateNetworkVariable = U.Get(bridge, "equipmentState");
        PropertyInfo stateValue = stateNetworkVariable.GetType().GetProperty("Value");
        object originalEquipmentState = stateValue.GetValue(stateNetworkVariable);
        bool originalDrag = (bool)U.Get(bridge, "serverDragActive");

        try
        {
            selectedValue.SetValue(selectedNetworkVariable, slotIndex);
            Assert.AreEqual(1, U.Call(inventory, "TryAddItemToSlotServer",
                itemId, 1, true, slotIndex));

            U.Call(bridge, "SynchronizeEquipmentServer");
            Assert.AreEqual(slotIndex + 1, U.Get(bridge, "CurrentSlot"));
            Assert.AreEqual(itemId, U.Get(bridge, "CurrentItemId"));
            Assert.IsTrue((bool)U.Get(bridge, "IsWeaponEquipped"));

            Type equipmentStateType = U.GameType("ZimboNetworkEquipmentState");
            object unequippedState = Activator.CreateInstance(equipmentStateType,
                slotIndex + 1, new FixedString64Bytes(itemId), false);
            U.Call(bridge, "SetEquipmentStateServer", unequippedState);
            U.Call(bridge, "OnInventoryChanged");
            Assert.IsFalse((bool)U.Get(bridge, "IsWeaponEquipped"),
                "A same-weapon inventory update must preserve the server unequip state.");

            U.Set(bridge, "serverDragActive", true);
            object equippedState = Activator.CreateInstance(equipmentStateType,
                slotIndex + 1, new FixedString64Bytes(itemId), true);
            U.Call(bridge, "SetEquipmentStateServer", equippedState);
            U.Call(bridge, "OnInventoryChanged");
            Assert.IsFalse((bool)U.Get(bridge, "IsWeaponEquipped"),
                "Inventory synchronization must not re-equip a weapon during a server-confirmed drag.");
            U.Set(bridge, "serverDragActive", false);

            U.Call(bridge, "SetEquipmentStateServer", equippedState);
            U.Call(bridge, "ApplyEquipmentState", equippedState);
            Assert.IsTrue((bool)U.Get(bridge, "IsWeaponEquipped"));
            Component combat = player.GetComponent(U.GameType("ZimboOnlineWeaponCombat"));
            object serverWeapon = U.Call(combat, "GetServerEquippedWeapon");
            Assert.IsNotNull(serverWeapon,
                "Authoritative combat resolves the weapon when the selected hotbar item and visuals agree.");
            Assert.AreSame(U.Get(U.Get(combat, "weaponVisual"), "EquippedWeapon"), serverWeapon);

            object originalCombatWeapon = U.Get(combat, "activeWeapon");
            object originalCombatStage = U.Get(combat, "stage");
            object originalCombatStageEnd = U.Get(combat, "stageEndTime");
            object originalCombatAmmo = U.Call(combat, "GetAmmo", serverWeapon);
            object originalCombatPressed = U.Get(combat, "serverPressed");
            object originalCombatTrigger = U.Get(combat, "serverTriggerHeld");
            object originalCombatReload = U.Get(combat, "serverReloadRequested");
            object originalCombatInputTime = U.Get(combat, "lastServerInputTime");
            object originalConsumeAmmo = U.Get(combat, "consumeInventoryAmmo");
            try
            {
                U.Set(combat, "activeWeapon", serverWeapon);
                U.Set(combat, "stage", "Ready");
                U.Set(combat, "lastServerInputTime",
                    Time.unscaledTime - (float)U.Get(combat, "inputTimeoutSeconds") - 1f);
                U.Set(combat, "serverTriggerHeld", true);
                U.Set(combat, "serverPressed", true);
                U.Set(combat, "serverReloadRequested", true);
                U.Call(combat, "Update");
                Assert.IsFalse((bool)U.Get(combat, "serverTriggerHeld"));
                Assert.IsFalse((bool)U.Get(combat, "serverPressed"));
                Assert.IsFalse((bool)U.Get(combat, "serverReloadRequested"),
                    "Expired combat input must be cleared before it can attack or reload.");

                U.Set(combat, "consumeInventoryAmmo", false);
                Assert.AreEqual(0, U.Call(combat, "TakeReserveAmmoServer", serverWeapon, 0),
                    "Taking a non-positive reserve amount must not consume inventory.");
                Assert.AreEqual(2, U.Call(combat, "TakeReserveAmmoServer", serverWeapon, 2),
                    "Weapons configured for unlimited reserve ammo receive the requested amount.");
                U.Call(combat, "SetAmmo", serverWeapon, 0);
                U.Set(combat, "lastServerInputTime", Time.unscaledTime);
                U.Set(combat, "serverReloadRequested", true);
                U.Call(combat, "Update");
                Assert.AreEqual("Magazine", U.Get(combat, "stage").ToString(),
                    "A valid reload request starts the server reload sequence.");

                U.Call(combat, "FinishReloadServer");
                U.Set(combat, "stage", "Ready");
                U.Set(combat, "serverReloadRequested", false);
                U.Call(combat, "Update");
                Assert.AreEqual("Magazine", U.Get(combat, "stage").ToString(),
                    "An empty automatic weapon reloads when the server still has it equipped.");
            }
            finally
            {
                if (U.Get(combat, "stage").ToString() != "Ready")
                    U.Call(combat, "FinishReloadServer");
                U.Set(combat, "activeWeapon", originalCombatWeapon);
                U.Set(combat, "stage", originalCombatStage);
                U.Set(combat, "stageEndTime", originalCombatStageEnd);
                U.Call(combat, "SetAmmo", serverWeapon, originalCombatAmmo);
                U.Set(combat, "serverPressed", originalCombatPressed);
                U.Set(combat, "serverTriggerHeld", originalCombatTrigger);
                U.Set(combat, "serverReloadRequested", originalCombatReload);
                U.Set(combat, "lastServerInputTime", originalCombatInputTime);
                U.Set(combat, "consumeInventoryAmmo", originalConsumeAmmo);
            }

            object originalActiveWeapon = U.Get(combat, "activeWeapon");
            object originalPendingWeapon = U.Get(combat, "pendingWeapon");
            object originalPendingAttack = U.Get(combat, "hasPendingAttack");
            try
            {
                U.Set(combat, "activeWeapon", serverWeapon);
                U.Set(combat, "pendingWeapon", null);
                U.Set(combat, "hasPendingAttack", true);
                U.Call(combat, "LateUpdate");
                Assert.IsFalse((bool)U.Get(combat, "hasPendingAttack"),
                    "A missing queued weapon must cancel the pending server attack.");

                U.Set(combat, "activeWeapon", null);
                U.Set(combat, "pendingWeapon", serverWeapon);
                U.Set(combat, "hasPendingAttack", true);
                U.Call(combat, "LateUpdate");
                Assert.IsFalse((bool)U.Get(combat, "hasPendingAttack"),
                    "A weapon changed after input acceptance must cancel the pending attack.");

                U.Set(combat, "activeWeapon", serverWeapon);
                U.Set(bridge, "serverDragActive", true);
                U.Set(combat, "hasPendingAttack", true);
                U.Call(combat, "LateUpdate");
                Assert.IsFalse((bool)U.Get(combat, "hasPendingAttack"),
                    "A drag that starts before LateUpdate must invalidate a queued attack.");
            }
            finally
            {
                U.Set(combat, "activeWeapon", originalActiveWeapon);
                U.Set(combat, "pendingWeapon", originalPendingWeapon);
                U.Set(combat, "hasPendingAttack", originalPendingAttack);
                U.Set(bridge, "serverDragActive", false);
            }

            Component equipment = U.Get(combat, "equipment") as Component;
            Behaviour visual = U.Get(combat, "weaponVisual") as Behaviour;
            object selectedWeapon = U.Get(equipment, "selectedWeapon");
            bool visualEnabled = visual.enabled;
            object databaseBeforeCombatGuards = U.Get(inventory, "database");
            object persistenceBeforeCombatGuards = U.Get(inventory, "persistenceReady");
            try
            {
                U.Set(bridge, "serverDragActive", true);
                Assert.IsNull(U.Call(combat, "GetServerEquippedWeapon"),
                    "Combat must reject a weapon while its hotbar slot is being dragged.");
                U.Set(bridge, "serverDragActive", false);

                visual.enabled = false;
                Assert.IsNull(U.Call(combat, "GetServerEquippedWeapon"),
                    "A disabled weapon visual cannot authorize combat damage.");
                visual.enabled = visualEnabled;

                U.Set(equipment, "selectedWeapon", null);
                Assert.IsNull(U.Call(combat, "GetServerEquippedWeapon"),
                    "Combat must reject equipment state without a selected weapon.");
                U.Set(equipment, "selectedWeapon", selectedWeapon);

                U.Set(inventory, "persistenceReady", false);
                Assert.IsNull(U.Call(combat, "GetServerEquippedWeapon"),
                    "Combat must wait until the persistent inventory has loaded.");
                U.Set(inventory, "persistenceReady", persistenceBeforeCombatGuards);

                U.Set(inventory, "database", null);
                Assert.IsNull(U.Call(combat, "GetServerEquippedWeapon"),
                    "Combat cannot validate a hotbar weapon without its item database.");
            }
            finally
            {
                visual.enabled = visualEnabled;
                U.Set(equipment, "selectedWeapon", selectedWeapon);
                U.Set(inventory, "database", databaseBeforeCombatGuards);
                U.Set(inventory, "persistenceReady", persistenceBeforeCombatGuards);
                U.Set(bridge, "serverDragActive", false);
            }

            object hotbar = U.Get(inventory, "hotbar");
            PropertyInfo hotbarItem = hotbar.GetType().GetProperty("Item");
            Type stackType = U.GameType("ZimboItemStack");
            object originalHotbarStack = U.Call(inventory, "GetSlot", true, slotIndex);
            string nonWeaponItemId = null;
            foreach (object definition in definitions)
            {
                if (!(bool)U.Get(definition, "IsWeapon"))
                {
                    nonWeaponItemId = (string)U.Get(definition, "ItemId");
                    break;
                }
            }

            try
            {
                hotbarItem.SetValue(hotbar, Activator.CreateInstance(stackType), new object[] { slotIndex });
                U.Call(bridge, "SetEquipmentStateServer", equippedState);
                Assert.IsNull(U.Call(combat, "GetServerEquippedWeapon"),
                    "An empty selected hotbar slot cannot authorize an attack.");

                hotbarItem.SetValue(hotbar, Activator.CreateInstance(stackType, itemId, 2), new object[] { slotIndex });
                U.Call(bridge, "SetEquipmentStateServer", equippedState);
                Assert.IsNull(U.Call(combat, "GetServerEquippedWeapon"),
                    "A stack containing multiple weapons cannot be used as an equipped weapon.");

                hotbarItem.SetValue(hotbar, Activator.CreateInstance(stackType, "coverage.missing.item", 1), new object[] { slotIndex });
                U.Call(bridge, "SetEquipmentStateServer", equippedState);
                Assert.IsNull(U.Call(combat, "GetServerEquippedWeapon"),
                    "Unknown item IDs in the hotbar cannot authorize combat.");

                if (!string.IsNullOrEmpty(nonWeaponItemId))
                {
                    hotbarItem.SetValue(hotbar, Activator.CreateInstance(stackType, nonWeaponItemId, 1), new object[] { slotIndex });
                    U.Call(bridge, "SetEquipmentStateServer", equippedState);
                    Assert.IsNull(U.Call(combat, "GetServerEquippedWeapon"),
                        "A valid nonweapon item cannot authorize combat.");
                }
            }
            finally
            {
                hotbarItem.SetValue(hotbar, originalHotbarStack, new object[] { slotIndex });
                U.Call(bridge, "SetEquipmentStateServer", equippedState);
                U.Call(bridge, "ApplyEquipmentState", equippedState);
            }

            object invalidState = Activator.CreateInstance(equipmentStateType,
                slotIndex + 1, new FixedString64Bytes("missing.weapon.coverage"), true);
            LogAssert.Expect(LogType.Warning,
                "[Zimbo Equipment] Thiếu WeaponData: missing.weapon.coverage");
            U.Call(bridge, "ApplyEquipmentState", invalidState);
            Assert.IsTrue((bool)U.Get(bridge, "IsWeaponEquipped"),
                "Invalid remote state must not replace authoritative server equipment.");

            U.Call(bridge, "SetEquipmentStateServer", originalEquipmentState);
            U.Call(bridge, "ApplyEquipmentState", originalEquipmentState);
        }
        finally
        {
            selectedValue.SetValue(selectedNetworkVariable, originalSelected);
            U.Set(bridge, "serverDragActive", originalDrag);
            U.Call(inventory, "TryRemoveItemServer", itemId, 1);
            U.Call(bridge, "SetEquipmentStateServer", originalEquipmentState);
            U.Call(bridge, "ApplyEquipmentState", originalEquipmentState);
        }
    }

    [UnityTest]
    public System.Collections.IEnumerator CORE05_EquipmentVisual_OfflineHotbarSelectEquipAndClear()
    {
        Type weaponType = U.GameType("WeaponData");
        ScriptableObject firstWeapon = ScriptableObject.CreateInstance(weaponType);
        ScriptableObject secondWeapon = ScriptableObject.CreateInstance(weaponType);
        var root = new GameObject("Offline equipment visual coverage");
        root.SetActive(false);
        var visual = new GameObject("Visual");
        visual.transform.SetParent(root.transform, false);
        var weaponObject = new GameObject("Weapon");
        weaponObject.transform.SetParent(visual.transform, false);
        weaponObject.AddComponent<SpriteRenderer>();
        Component weaponVisual = weaponObject.AddComponent(U.GameType("WeaponVisualDirection"));
        U.Set(weaponVisual, "equippedWeapon", firstWeapon);
        weaponObject.SetActive(false);
        Component equipment = root.AddComponent(U.GameType("PlayerEquipmentVisual"));

        U.Set(equipment, "slot1AK", firstWeapon);
        U.Set(equipment, "slot2Pistol", secondWeapon);
        try
        {
            root.SetActive(true);
            yield return null;
            Assert.AreEqual(1, U.Get(equipment, "SelectedSlot"));
            Assert.AreSame(firstWeapon, U.Get(equipment, "SelectedWeapon"));
            Assert.IsTrue((bool)U.Get(equipment, "IsEquipped"),
                "Offline start equips the first configured weapon by default.");
            Assert.IsTrue(weaponObject.activeSelf);

            U.Call(equipment, "SetEquipped", true, false);
            Assert.IsTrue((bool)U.Get(equipment, "IsEquipped"),
                "A redundant non-forced visual update should preserve the current equipped state.");

            Assert.IsTrue((bool)U.Call(equipment, "HasAssignedSlot", 1));
            Assert.IsFalse((bool)U.Call(equipment, "HasAssignedSlot", 4));
            Assert.AreEqual(1, U.Call(equipment, "GetConfiguredInitialSlot"));
            U.Set(equipment, "selectedSlot", 4);
            Assert.AreEqual(1, U.Call(equipment, "GetConfiguredInitialSlot"),
                "An empty current slot should fall back to the first assigned slot.");
            U.Set(equipment, "selectedSlot", 1);
            Assert.IsNull(U.Call(equipment, "GetSlot", 0),
                "Unknown hotbar slot indices must not resolve a weapon.");

            U.Call(equipment, "EquipSlot", 0);
            Assert.AreEqual(1, U.Get(equipment, "SelectedSlot"),
                "Invalid hotbar indices must not alter equipment.");
            UnityEngine.TestTools.LogAssert.Expect(LogType.Warning,
                new System.Text.RegularExpressions.Regex("Chưa gán WeaponData Offline"));
            U.Call(equipment, "EquipSlot", 4);
            Assert.AreEqual(1, U.Get(equipment, "SelectedSlot"),
                "An empty slot must not replace the current weapon.");

            U.Call(equipment, "EquipSlot", 2);
            Assert.AreEqual(2, U.Get(equipment, "SelectedSlot"));
            Assert.AreSame(secondWeapon, U.Get(equipment, "SelectedWeapon"));
            U.Call(equipment, "Unequip");
            Assert.IsFalse((bool)U.Get(equipment, "IsEquipped"));
            Assert.IsFalse(weaponObject.activeSelf);
            U.Call(equipment, "ToggleEquipment");
            Assert.IsTrue((bool)U.Get(equipment, "IsEquipped"));
            Assert.IsTrue(weaponObject.activeSelf);

            U.Call(equipment, "ClearNetworkEquipmentState");
            Assert.IsFalse((bool)U.Get(equipment, "IsEquipped"));
            Assert.AreEqual(0, U.Get(equipment, "SelectedSlot"));
            Assert.IsNull(U.Get(equipment, "SelectedWeapon"));
            U.Call(equipment, "ApplyNetworkEquipmentState", 2, secondWeapon, true);
            Assert.IsFalse((bool)U.Get(equipment, "IsEquipped"),
                "Offline instances must ignore network equipment updates.");
        }
        finally
        {
            UnityEngine.Object.Destroy(root);
            UnityEngine.Object.Destroy(firstWeapon);
            UnityEngine.Object.Destroy(secondWeapon);
        }
    }

    [UnityTest]
    public System.Collections.IEnumerator CORE05_EquipmentVisual_AppliesOnlyValidSpawnedServerState()
    {
        yield return U.LoadWorldTime();
        GameObject player = U.LocalPlayerGameObject();
        Assert.IsNotNull(player, "Host test must spawn the local player.");
        Type equipmentType = U.GameType("PlayerEquipmentVisual");
        Component equipment = player.GetComponent(equipmentType);
        Assert.IsNotNull(equipment);
        ScriptableObject weapon = ScriptableObject.CreateInstance(U.GameType("WeaponData"));
        MethodInfo apply = equipmentType.GetMethod("ApplyNetworkEquipmentState",
            BindingFlags.Instance | BindingFlags.NonPublic);
        MethodInfo clear = equipmentType.GetMethod("ClearNetworkEquipmentState",
            BindingFlags.Instance | BindingFlags.NonPublic);
        Assert.IsNotNull(apply);
        Assert.IsNotNull(clear);

        try
        {
            apply.Invoke(equipment, new object[] { -1, weapon, true });
            Assert.AreEqual(0, U.Get(equipment, "SelectedSlot"),
                "An invalid network hotbar slot must be ignored.");
            Assert.IsFalse((bool)U.Get(equipment, "IsEquipped"));

            apply.Invoke(equipment, new object[] { 2, weapon, true });
            Assert.AreEqual(2, U.Get(equipment, "SelectedSlot"));
            Assert.AreSame(weapon, U.Get(equipment, "SelectedWeapon"));
            Assert.IsTrue((bool)U.Get(equipment, "IsEquipped"));

            apply.Invoke(equipment, new object[] { 0, weapon, true });
            Assert.AreEqual(0, U.Get(equipment, "SelectedSlot"));
            Assert.IsNull(U.Get(equipment, "SelectedWeapon"));
            Assert.IsFalse((bool)U.Get(equipment, "IsEquipped"),
                "Network slot zero must always clear the weapon.");

            apply.Invoke(equipment, new object[] { 2, weapon, false });
            Assert.IsFalse((bool)U.Get(equipment, "IsEquipped"),
                "An unequipped server state must keep the owned slot without showing the weapon.");
            clear.Invoke(equipment, null);
            Assert.AreEqual(0, U.Get(equipment, "SelectedSlot"));
            Assert.IsNull(U.Get(equipment, "SelectedWeapon"));
        }
        finally
        {
            clear.Invoke(equipment, null);
            UnityEngine.Object.Destroy(weapon);
        }
    }

    [UnityTest]
    public System.Collections.IEnumerator CORE05_EnemyAttack_MissingVisualDataDisablesWithoutStickingMovement()
    {
        var root = new GameObject("Incomplete enemy attack validation");
        root.SetActive(false);
        var visualRoot = new GameObject("Visual");
        visualRoot.transform.SetParent(root.transform, false);
        visualRoot.AddComponent<SpriteRenderer>();
        MonoBehaviour attack = root.AddComponent(U.GameType("ZimboEnemyAttack")) as MonoBehaviour;

        try
        {
            UnityEngine.TestTools.LogAssert.Expect(LogType.Error,
                new System.Text.RegularExpressions.Regex("\\[Zimbo M04\\].*thiếu component hoặc Visual Data"));
            root.SetActive(true);
            yield return null;
            Assert.IsFalse(attack.enabled,
                "Attack must disable itself when the visual data contract is incomplete.");
            Component movement = root.GetComponent(U.GameType("ZimboEnemyMovement"));
            Assert.IsNotNull(movement);
            Assert.IsTrue(((MonoBehaviour)movement).enabled,
                "Failing the visual-data check must not leave enemy movement locked.");
            U.Call(attack, "Update");
            U.Call(attack, "LateUpdate");
            Assert.IsFalse((bool)U.Get(attack, "IsAttacking"),
                "An invalid attack component must remain idle and safe.");
        }
        finally
        {
            UnityEngine.Object.Destroy(root);
        }
    }

    [UnityTest]
    public System.Collections.IEnumerator CORE05_EnemyAttack_LocksDirectionAndRestoresMovementWhenInterrupted()
    {
        Type assetDatabaseType = U.GameType("UnityEditor.AssetDatabase");
        Type visualDataType = U.GameType("ZimboEnemyVisualData");
        MethodInfo loadAsset = assetDatabaseType.GetMethods(BindingFlags.Public | BindingFlags.Static)
            .First(method => method.Name == "LoadAssetAtPath" && method.IsGenericMethodDefinition &&
                             method.GetParameters().Length == 1);
        UnityEngine.Object visualData = loadAsset.MakeGenericMethod(visualDataType)
            .Invoke(null, new object[] { "Assets/_Project/Data/Enemies/ZV_ZimboSmall.asset" }) as UnityEngine.Object;
        Assert.IsNotNull(visualData, "Use the production Zimbo Small animation data.");

        var enemyRoot = new GameObject("Attack sequence coverage enemy");
        enemyRoot.SetActive(false);
        var visualRoot = new GameObject("Visual");
        visualRoot.transform.SetParent(enemyRoot.transform, false);
        visualRoot.AddComponent<SpriteRenderer>();
        MonoBehaviour movement = enemyRoot.AddComponent(U.GameType("ZimboEnemyMovement")) as MonoBehaviour;
        Component enemyVisual = enemyRoot.AddComponent(U.GameType("ZimboEnemyVisual"));
        U.Set(enemyVisual, "visualData", visualData);
        Component attack = enemyRoot.AddComponent(U.GameType("ZimboEnemyAttack"));
        U.Set(attack, "damageFrame", 1);

        var playerRoot = new GameObject("Attack sequence coverage player");
        MethodInfo beginAttack = attack.GetType().GetMethod("BeginAttack",
            BindingFlags.Instance | BindingFlags.NonPublic);
        try
        {
            enemyRoot.SetActive(true);
            yield return null;
            Assert.IsTrue(((MonoBehaviour)attack).enabled,
                "Valid production Visual Data should satisfy attack initialization.");
            Assert.Greater(((Array)U.Call(visualData, "GetFirstAttackFrames", "Down")).Length, 0);

            Vector3 expectedDirection = (Vector3)U.Get(movement, "LookDirection");
            beginAttack.Invoke(attack, new object[] { playerRoot.transform, null });
            Assert.IsTrue((bool)U.Get(attack, "IsAttacking"));
            Assert.IsFalse(((MonoBehaviour)movement).enabled,
                "Beginning an attack should temporarily lock movement.");
            Assert.AreEqual(expectedDirection.normalized, U.Get(attack, "LockedDirection"));

            U.Call(attack, "LateUpdate");
            Assert.IsTrue((bool)U.Get(attack, "damageChecked"),
                "The configured impact frame is processed only once.");
            U.Call(attack, "InterruptAttack");
            Assert.IsFalse((bool)U.Get(attack, "IsAttacking"));
            Assert.IsTrue(((MonoBehaviour)movement).enabled,
                "Interrupting an attack must restore movement.");
            U.Call(attack, "LateUpdate");

            U.Set(attack, "enableSecondAttack", true);
            U.Set(attack, "firstAttacksPerCombo", 2);
            beginAttack.Invoke(attack, new object[] { playerRoot.transform, null });
            U.Set(attack, "attackStartTime", Time.time - 2f);
            U.Call(attack, "LateUpdate");
            Assert.IsFalse((bool)U.Get(attack, "IsAttacking"),
                "An elapsed first attack should finish after its last animation frame.");
            Assert.AreEqual(1, U.Get(attack, "CompletedFirstAttacksInCombo"));
            Assert.IsTrue(((MonoBehaviour)movement).enabled);
        }
        finally
        {
            UnityEngine.Object.Destroy(enemyRoot);
            UnityEngine.Object.Destroy(playerRoot);
        }
    }

    [UnityTest]
    public System.Collections.IEnumerator CORE05_EnemyAttack_UpdateRequiresDirectSightAndInitializedPlayerHealth()
    {
        yield return U.LoadWorldTime();
        GameObject player = U.LocalPlayerGameObject();
        Assert.IsNotNull(player);
        Component playerHealth = player.GetComponent(U.GameType("ZimboPlayerHealth"));
        Assert.IsNotNull(playerHealth);
        Assert.IsTrue((bool)U.Get(playerHealth, "IsInitialized"),
            "Host player health must be initialized before testing attack eligibility.");

        Type assetDatabaseType = U.GameType("UnityEditor.AssetDatabase");
        Type visualDataType = U.GameType("ZimboEnemyVisualData");
        MethodInfo loadAsset = assetDatabaseType.GetMethods(BindingFlags.Public | BindingFlags.Static)
            .First(method => method.Name == "LoadAssetAtPath" && method.IsGenericMethodDefinition &&
                             method.GetParameters().Length == 1);
        UnityEngine.Object visualData = loadAsset.MakeGenericMethod(visualDataType)
            .Invoke(null, new object[] { "Assets/_Project/Data/Enemies/ZV_ZimboSmall.asset" }) as UnityEngine.Object;
        Assert.IsNotNull(visualData);

        var enemyRoot = new GameObject("Attack Update eligibility enemy");
        enemyRoot.SetActive(false);
        enemyRoot.transform.position = player.transform.position + Vector3.left;
        var visualRoot = new GameObject("Visual");
        visualRoot.transform.SetParent(enemyRoot.transform, false);
        visualRoot.AddComponent<SpriteRenderer>();
        MonoBehaviour movement = enemyRoot.AddComponent(U.GameType("ZimboEnemyMovement")) as MonoBehaviour;
        Component enemyVisual = enemyRoot.AddComponent(U.GameType("ZimboEnemyVisual"));
        U.Set(enemyVisual, "visualData", visualData);
        MonoBehaviour attack = enemyRoot.AddComponent(U.GameType("ZimboEnemyAttack")) as MonoBehaviour;
        U.Set(attack, "attackRange", 5f);
        U.Set(attack, "damageFrame", 4);

        Type awarenessType = U.GameType("ZimboEnemyMovement+AwarenessMode");
        PropertyInfo mode = movement.GetType().GetProperty("CurrentMode");
        PropertyInfo canSee = movement.GetType().GetProperty("CanSeePlayer");
        PropertyInfo playerCurrentHealth = playerHealth.GetType().GetProperty("CurrentHealth");
        float originalPlayerHealth = (float)playerCurrentHealth.GetValue(playerHealth, null);
        try
        {
            enemyRoot.SetActive(true);
            yield return null;
            Assert.IsTrue(attack.enabled);

            mode.SetValue(movement, Enum.Parse(awarenessType, "Chasing"), null);
            canSee.SetValue(movement, false, null);
            U.Set(movement, "target", player.transform);
            U.Call(attack, "Update");
            Assert.IsFalse((bool)U.Get(attack, "IsAttacking"),
                "Chasing without direct sight must not start an attack.");

            canSee.SetValue(movement, true, null);
            mode.SetValue(movement, Enum.Parse(awarenessType, "Investigating"), null);
            U.Call(attack, "Update");
            Assert.IsFalse((bool)U.Get(attack, "IsAttacking"),
                "Hearing or investigating a player cue alone is not enough to attack.");

            mode.SetValue(movement, Enum.Parse(awarenessType, "Chasing"), null);
            U.Set(movement, "target", null);
            U.Call(attack, "Update");
            Assert.IsFalse((bool)U.Get(attack, "IsAttacking"));

            U.Set(movement, "target", player.transform);
            U.Call(attack, "Update");
            Assert.IsTrue((bool)U.Get(attack, "IsAttacking"),
                "A visible, in-range player with initialized HP should start an attack.");
            Assert.IsFalse(movement.enabled);
            U.Call(attack, "InterruptAttack");
            Assert.IsTrue(movement.enabled);

            U.Call(attack, "Update");
            Assert.IsFalse((bool)U.Get(attack, "IsAttacking"),
                "The attack cooldown must prevent immediate restart.");
            U.Set(attack, "nextAttackTime", 0f);
            U.Set(attack, "enableAttack", false);
            U.Call(attack, "Update");
            Assert.IsFalse((bool)U.Get(attack, "IsAttacking"),
                "Disabling first attack must keep the enemy out of attack state.");
            U.Set(attack, "enableAttack", true);

            Component enemyHealth = enemyRoot.GetComponent(U.GameType("ZimboEnemyHealth"));
            U.Set(enemyHealth, "knockbackTimer", 1f);
            U.Call(attack, "Update");
            Assert.IsFalse((bool)U.Get(attack, "IsAttacking"),
                "Knockback must suppress attack start.");
            U.Set(attack, "waitingForKnockback", true);
            U.Call(attack, "Update");
            Assert.IsTrue((bool)U.Get(attack, "waitingForKnockback"));
            U.Set(enemyHealth, "knockbackTimer", 0f);
            U.Call(attack, "Update");
            Assert.IsFalse((bool)U.Get(attack, "waitingForKnockback"),
                "Movement is restored once the knockback interval expires.");

            MethodInfo beginAttack = attack.GetType().GetMethod("BeginAttack",
                BindingFlags.Instance | BindingFlags.NonPublic);
            beginAttack.Invoke(attack, new object[] { player.transform, playerHealth });
            Assert.IsTrue((bool)U.Get(attack, "IsAttacking"));

            U.Set(attack, "attackAngle", 360f);
            U.Set(attack, "attackDamage", 1f);
            U.Set(attack, "lockedDirection", Vector3.right);
            U.Set(attack, "attackStartTime", Time.time - 0.34f);
            float healthBeforeImpact = (float)playerCurrentHealth.GetValue(playerHealth, null);
            U.Call(attack, "LateUpdate");
            Assert.AreEqual(healthBeforeImpact - 1f,
                (float)playerCurrentHealth.GetValue(playerHealth, null), 0.01f,
                "The configured impact frame should damage a visible Player in range and angle.");
            Assert.IsTrue((bool)U.Get(attack, "damageChecked"));
            float healthAfterImpact = (float)playerCurrentHealth.GetValue(playerHealth, null);
            U.Call(attack, "LateUpdate");
            Assert.AreEqual(healthAfterImpact,
                (float)playerCurrentHealth.GetValue(playerHealth, null), 0.01f,
                "One attack sequence must not apply its impact twice.");

            beginAttack.Invoke(attack, new object[] { player.transform, playerHealth });
            Assert.IsTrue((bool)U.Get(attack, "IsAttacking"));
            U.Call(enemyHealth, "TakeDamage", 10000f);
            Assert.IsTrue((bool)U.Get(enemyHealth, "IsDead"));
            U.Call(attack, "LateUpdate");
            Assert.IsFalse((bool)U.Get(attack, "IsAttacking"),
                "Death during an attack must clear the animation immediately.");
            U.Set(attack, "waitingForKnockback", true);
            U.Call(attack, "Update");
            Assert.IsFalse((bool)U.Get(attack, "waitingForKnockback"),
                "Death takes priority over the knockback recovery wait.");
        }
        finally
        {
            playerCurrentHealth.SetValue(playerHealth, originalPlayerHealth, null);
            UnityEngine.Object.Destroy(enemyRoot);
        }
    }

    [UnityTest]
    public System.Collections.IEnumerator CORE05_PlayerVisualAim_TracksMouseAndHonorsInversion()
    {
        Type inputSystemType = Type.GetType("UnityEngine.InputSystem.InputSystem, Unity.InputSystem");
        Type mouseType = Type.GetType("UnityEngine.InputSystem.Mouse, Unity.InputSystem");
        Type mouseStateType = Type.GetType("UnityEngine.InputSystem.LowLevel.MouseState, Unity.InputSystem");
        Assert.IsNotNull(inputSystemType);
        Assert.IsNotNull(mouseType);
        Assert.IsNotNull(mouseStateType);

        MethodInfo addDevice = inputSystemType.GetMethods(BindingFlags.Public | BindingFlags.Static)
            .First(method => method.Name == "AddDevice" && method.IsGenericMethodDefinition &&
                             method.GetParameters().Length == 1);
        object mouse = addDevice.MakeGenericMethod(mouseType).Invoke(null, new object[] { "Aim coverage mouse" });
        MethodInfo queueState = inputSystemType.GetMethods(BindingFlags.Public | BindingFlags.Static)
            .First(method => method.Name == "QueueStateEvent" && method.IsGenericMethodDefinition &&
                             method.GetParameters().Length == 3);
        MethodInfo inputUpdate = inputSystemType.GetMethod("Update", BindingFlags.Public | BindingFlags.Static,
            null, Type.EmptyTypes, null);
        MethodInfo removeDevice = inputSystemType.GetMethods(BindingFlags.Public | BindingFlags.Static)
            .First(method => method.Name == "RemoveDevice" && method.GetParameters().Length == 1);

        var target = new GameObject("Aim target");
        var cameraObject = new GameObject("Aim camera");
        cameraObject.transform.position = new Vector3(0f, 0f, -10f);
        Camera camera = cameraObject.AddComponent<Camera>();
        var root = new GameObject("Player visual aim coverage");
        root.SetActive(false);
        Component aim = root.AddComponent(U.GameType("PlayerVisualAim"));
        U.Set(aim, "player", target.transform);
        U.Set(aim, "gameplayCamera", camera);
        U.Set(aim, "smoothSpeed", 1000f);
        U.Set(aim, "maxRotation", 20f);

        void MoveMouse(Vector2 position)
        {
            object state = Activator.CreateInstance(mouseStateType);
            mouseStateType.GetField("position").SetValue(state, position);
            queueState.MakeGenericMethod(mouseStateType).Invoke(null,
                new object[] { mouse, state, -1d });
            inputUpdate.Invoke(null, null);
        }

        try
        {
            root.SetActive(true);
            yield return null;
            Vector3 screen = camera.WorldToScreenPoint(target.transform.position);
            MoveMouse(new Vector2(screen.x + 100f, screen.y + 58f));
            U.Call(aim, "LateUpdate");
            float normalYaw = Mathf.DeltaAngle(0f, root.transform.localEulerAngles.y);
            Assert.Less(normalYaw, -1f,
                "A 30-degree aim angle should rotate the sprite toward its calibrated facing direction.");

            U.Set(aim, "invertRotation", true);
            MoveMouse(new Vector2(screen.x + 100f, screen.y + 58f));
            U.Call(aim, "LateUpdate");
            float invertedYaw = Mathf.DeltaAngle(0f, root.transform.localEulerAngles.y);
            Assert.Greater(invertedYaw, normalYaw,
                "Inverting aim must reverse the sign of the applied yaw.");

            Quaternion beforeCenterAim = root.transform.localRotation;
            MoveMouse(new Vector2(screen.x, screen.y));
            U.Call(aim, "LateUpdate");
            Assert.AreEqual(beforeCenterAim, root.transform.localRotation,
                "A near-zero aim vector must preserve the current visual rotation.");
        }
        finally
        {
            removeDevice.Invoke(null, new[] { mouse });
            UnityEngine.Object.Destroy(root);
            UnityEngine.Object.Destroy(target);
            UnityEngine.Object.Destroy(cameraObject);
        }
    }

    [Test]
    public void CORE05_MenuUIBuilder_SetupCanvasVaLayLaiComponentCu()
    {
        Type builderType = U.GameType("ZimboMenuUIBuilder");
        object builder = Activator.CreateInstance(builderType, new object[] { null });
        ScriptableObject style = U.Get(builder, "Style") as ScriptableObject;
        GameObject root = new GameObject("Menu builder coverage");

        try
        {
            object canvasRect = U.Call(builder, "SetupCanvas", root, 7, new Vector2(1280f, 720f));
            Component canvas = root.GetComponent(U.GameType("UnityEngine.Canvas"));
            Assert.IsNotNull(canvas, "Builder phải tạo Canvas.");
            Assert.AreEqual(7, U.Get(canvas, "sortingOrder"));
            Assert.IsNotNull(root.GetComponent(U.GameType("UnityEngine.UI.GraphicRaycaster")));

            System.Reflection.MethodInfo getOrAdd = builderType.GetMethod("GetOrAdd",
                System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.NonPublic);
            Component sameCanvas = getOrAdd.MakeGenericMethod(canvas.GetType())
                .Invoke(null, new object[] { root }) as Component;
            Assert.AreSame(canvas, sameCanvas, "GetOrAdd không được tạo component trùng.");

            Component progressionHud = U.Call(
                U.GameType("ZimboProgressionHUD"), "Build", builder, canvasRect) as Component;
            Assert.IsNotNull(progressionHud,
                "Builder phải dựng HUD progression có thể dùng được.");
            Assert.IsFalse((bool)U.Call(progressionHud, "EnsureCardExtras"),
                "Builder đã dựng đầy đủ thành phần thẻ nâng cấp.");
        }
        finally
        {
            UnityEngine.Object.DestroyImmediate(root);
            if (style) UnityEngine.Object.DestroyImmediate(style);
        }
    }

    [UnityTest]
    public System.Collections.IEnumerator CORE05_VendingUI_CapNhatLayoutCuMotLan()
    {
        yield return U.LoadWorldTime();
        Component ui = UnityEngine.Object.FindFirstObjectByType(
            U.GameType("ZimboVendingMachineUI")) as Component;
        Assert.IsNotNull(ui, "World phải có Vending UI để kiểm tra nâng cấp layout.");

        U.Set(ui, "layoutVersion", 1);
        Assert.IsTrue((bool)U.Call(ui, "UpgradeLayout"),
            "Layout phiên bản cũ phải được nâng lên v2.");
        Assert.AreEqual(2, U.Get(ui, "layoutVersion"));
        Assert.IsFalse((bool)U.Call(ui, "UpgradeLayout"),
            "Layout đã nâng không được xử lý lặp lại.");
    }

    [Test]
    public unsafe void CORE05_NetworkSerializable_RoundTripCaBoTrangThai()
    {
        object structure = RoundTrip("ZimboStructureNet", value =>
        {
            U.Set(value, "id", 41);
            U.Set(value, "piece", (byte)3);
            U.Set(value, "rotation", (byte)2);
            U.Set(value, "position", new Vector3(4f, 1.5f, -7f));
            U.Set(value, "health", 36f);
            U.Set(value, "open", true);
            U.Set(value, "ammo", (short)9);
        });
        Assert.AreEqual(41, U.Get(structure, "id"));
        Assert.AreEqual((byte)3, U.Get(structure, "piece"));
        Assert.AreEqual((byte)2, U.Get(structure, "rotation"));
        Assert.AreEqual(new Vector3(4f, 1.5f, -7f), U.Get(structure, "position"));
        Assert.AreEqual(36f, U.Get(structure, "health"));
        Assert.AreEqual(true, U.Get(structure, "open"));
        Assert.AreEqual((short)9, U.Get(structure, "ammo"));

        object equipment = RoundTrip("ZimboNetworkEquipmentState", value =>
        {
            U.Set(value, "Slot", 5);
            U.Set(value, "Equipped", true);
        });
        Assert.AreEqual(5, U.Get(equipment, "Slot"));
        Assert.AreEqual(true, U.Get(equipment, "Equipped"));

        object health = RoundTrip("ZimboOnlinePlayerHealth+HealthState", value =>
        {
            U.Set(value, "current", 35f);
            U.Set(value, "maximum", 80f);
            U.Set(value, "dead", false);
        });
        Assert.AreEqual(35f, U.Get(health, "current"));
        Assert.AreEqual(80f, U.Get(health, "maximum"));
        Assert.AreEqual(false, U.Get(health, "dead"));

        object disappear = RoundTrip("ZimboOnlineEnemyBridge+DisappearState", value =>
        {
            U.Set(value, "active", true);
            U.Set(value, "mode", (byte)2);
            U.Set(value, "startServerTime", 123.5d);
            U.Set(value, "duration", 4f);
            U.Set(value, "finalScale", 0.2f);
            U.Set(value, "blinkFrequency", 11f);
        });
        Assert.AreEqual(true, U.Get(disappear, "active"));
        Assert.AreEqual((byte)2, U.Get(disappear, "mode"));
        Assert.AreEqual(123.5d, U.Get(disappear, "startServerTime"));
        Assert.AreEqual(4f, U.Get(disappear, "duration"));
        Assert.AreEqual(0.2f, U.Get(disappear, "finalScale"));
        Assert.AreEqual(11f, U.Get(disappear, "blinkFrequency"));
    }

    private static unsafe object RoundTrip(string typeName, System.Action<object> initialize)
    {
        Type valueType = U.GameType(typeName);
        object source = Activator.CreateInstance(valueType);
        initialize(source);
        FastBufferWriter writer = new FastBufferWriter(256, Allocator.Temp, -1);
        FastBufferReader reader = default;
        bool readerCreated = false;

        try
        {
            System.Reflection.MethodInfo writeMethod = typeof(FastBufferWriter).GetMethods()
                .First(method => method.Name == "WriteNetworkSerializable" &&
                    method.IsGenericMethodDefinition &&
                    method.GetParameters().Length == 1 &&
                    method.GetParameters()[0].ParameterType.IsByRef);
            object boxedWriter = writer;
            writeMethod.MakeGenericMethod(valueType).Invoke(boxedWriter, new[] { source });
            writer = (FastBufferWriter)boxedWriter;

            reader = new FastBufferReader(writer, Allocator.Temp);
            readerCreated = true;
            System.Reflection.MethodInfo readMethod = typeof(FastBufferReader).GetMethods()
                .First(method => method.Name == "ReadNetworkSerializable" &&
                    method.IsGenericMethodDefinition &&
                    method.GetParameters().Length == 1 &&
                    method.GetParameters()[0].IsOut);
            object boxedReader = reader;
            object[] result = { null };
            readMethod.MakeGenericMethod(valueType).Invoke(boxedReader, result);
            reader = (FastBufferReader)boxedReader;
            Assert.IsNotNull(result[0], typeName + " deserialize không trả dữ liệu.");
            return result[0];
        }
        finally
        {
            if (readerCreated)
                reader.Dispose();
            writer.Dispose();
        }
    }

    [Test]
    public void CORE05_NoiseSignals_DungNguonViTriVaChanBanKinhKhongHopLe()
    {
        Type signals = U.GameType("ZimboWorldNoiseSignals");
        System.Reflection.EventInfo noiseEvent = signals.GetEvent("NoiseEmitted");
        System.Reflection.EventInfo alertEvent = signals.GetEvent("DirectAlertRaised");
        Delegate noiseHandler = CaptureDelegate(noiseEvent.EventHandlerType);
        Delegate alertHandler = CaptureDelegate(alertEvent.EventHandlerType);
        noiseEvent.AddEventHandler(null, noiseHandler);
        alertEvent.AddEventHandler(null, alertHandler);
        GameObject sourceObject = new GameObject("Noise source");
        GameObject enemyObject = new GameObject("Direct alert source");

        try
        {
            U.Call(signals, "EmitNoise", Vector3.one, 0f,
                Enum.Parse(U.GameType("ZimboNoiseKind"), "Gunshot"), sourceObject.transform);
            Assert.IsNull(lastCapturedSignal, "Bán kính bằng 0 không phát tiếng động.");
            Vector3 noisePosition = new Vector3(3f, 0f, 8f);
            U.Call(signals, "EmitNoise", noisePosition, 14f,
                Enum.Parse(U.GameType("ZimboNoiseKind"), "Footstep"), sourceObject.transform);
            Assert.IsNotNull(lastCapturedSignal);
            Assert.AreEqual(noisePosition, U.Get(lastCapturedSignal, "position"));
            Assert.AreEqual(14f, U.Get(lastCapturedSignal, "radius"));
            Assert.AreSame(sourceObject.transform, U.Get(lastCapturedSignal, "source"));
            Assert.AreEqual("Footstep", U.Get(lastCapturedSignal, "kind").ToString());

            lastCapturedSignal = null;
            Component sender = enemyObject.AddComponent(U.GameType("ZimboEnemyMovement"));
            U.Call(signals, "EmitDirectAlert", null, Vector3.zero, Vector3.one, 5f);
            Assert.IsNull(lastCapturedSignal, "Zimbo không hợp lệ không được phát cảnh báo.");
            U.Call(signals, "EmitDirectAlert", sender, Vector3.right, Vector3.forward, 9f);
            Assert.IsNotNull(lastCapturedSignal);
            Assert.AreSame(sender, U.Get(lastCapturedSignal, "sender"));
            Assert.AreEqual(Vector3.right, U.Get(lastCapturedSignal, "senderPosition"));
            Assert.AreEqual(Vector3.forward, U.Get(lastCapturedSignal, "reportedPosition"));
            Assert.AreEqual(9f, U.Get(lastCapturedSignal, "radius"));
        }
        finally
        {
            noiseEvent.RemoveEventHandler(null, noiseHandler);
            alertEvent.RemoveEventHandler(null, alertHandler);
            lastCapturedSignal = null;
            UnityEngine.Object.DestroyImmediate(sourceObject);
            UnityEngine.Object.DestroyImmediate(enemyObject);
        }
    }

    private static object lastCapturedSignal;

    private static Delegate CaptureDelegate(Type delegateType)
    {
        Type signalType = delegateType.GetMethod("Invoke").GetParameters()[0].ParameterType;
        System.Linq.Expressions.ParameterExpression parameter =
            System.Linq.Expressions.Expression.Parameter(signalType, "signal");
        System.Reflection.MethodInfo capture = typeof(ZimboCore05GddTests).GetMethod(
            nameof(CaptureSignal), System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.NonPublic);
        var body = System.Linq.Expressions.Expression.Call(
            capture, System.Linq.Expressions.Expression.Convert(parameter, typeof(object)));
        return System.Linq.Expressions.Expression.Lambda(delegateType, body, parameter).Compile();
    }

    private static void CaptureSignal(object signal)
    {
        lastCapturedSignal = signal;
    }

    private static object lastPickupResult;
    private static int lastPickupAmount;

    private static void CapturePickupResult(object result, int amount)
    {
        lastPickupResult = result;
        lastPickupAmount = amount;
    }

    [Test]
    public void CORE05_Sfx_SynthesizesEveryKindWithFiniteBoundedSamples()
    {
        Type sfx = U.GameType("ZimboSfx");
        Type kindType = U.GameType("ZimboSfx+Kind");
        Array kinds = Enum.GetValues(kindType);
        try
        {
            foreach (object kind in kinds)
            {
                float[] samples = U.Call(sfx, "Synthesize", kind) as float[];
                Assert.IsNotNull(samples, kind.ToString());
                Assert.Greater(samples.Length, 1, kind + " should have an audible duration.");
                bool audible = false;
                for (int i = 0; i < samples.Length; i++)
                {
                    Assert.IsFalse(float.IsNaN(samples[i]) || float.IsInfinity(samples[i]),
                        kind + " contains a non-finite sample at " + i);
                    Assert.LessOrEqual(Mathf.Abs(samples[i]), 1f,
                        kind + " exceeds the normalized audio range at " + i);
                    audible |= Mathf.Abs(samples[i]) > 0.00001f;
                }
                Assert.IsTrue(audible, kind + " should not synthesize silence.");
                Assert.Greater((float)U.Call(sfx, "BaseGain", kind), 0f,
                    kind + " should have a positive mix gain.");
            }

            Assert.AreEqual(1, ((float[])U.Call(sfx, "Buffer", 0f)).Length,
                "Degenerate sample duration must still produce a safe buffer.");
            Assert.AreEqual(1, ((float[])U.Call(sfx, "Buffer", -1f)).Length,
                "Negative sample duration must not request a negative allocation.");
        }
        finally
        {
            U.Call(sfx, "CancelDelayed", 0);
        }
    }

    [Test]
    public void CORE05_Sfx_DelayedOwnerDuocThayTheVaHuyDung()
    {
        Type sfx = U.GameType("ZimboSfx");
        System.Collections.ICollection pending = U.Get(sfx, "pending") as System.Collections.ICollection;
        int originalCount = pending.Count;
        const int owner = 654321;

        try
        {
            U.Call(sfx, "PlayMagazineReload", Vector3.zero, 2f, owner);
            Assert.AreEqual(originalCount + 2, pending.Count,
                "Reload phải lên lịch âm lắp băng và kéo khóa.");

            U.Call(sfx, "PlayShotgunStage", false, Vector3.zero, 2f, owner);
            Assert.AreEqual(originalCount + 1, pending.Count,
                "Bước shotgun mới phải thay âm đang chờ của cùng chủ.");
            object scheduled = pending.GetType().GetProperty("Item")
                .GetValue(pending, new object[] { originalCount });
            Assert.AreEqual("ShellInsert", U.Get(scheduled, "kind").ToString());

            U.Call(sfx, "PlayShotgunStage", true, Vector3.zero, 2f, owner);
            scheduled = pending.GetType().GetProperty("Item")
                .GetValue(pending, new object[] { originalCount });
            Assert.AreEqual("PumpRack", U.Get(scheduled, "kind").ToString());

            U.Call(sfx, "CancelDelayed", owner);
            Assert.AreEqual(originalCount, pending.Count);
            U.Call(sfx, "CancelDelayed", 0);
            U.Call(sfx, "PlayDelayed", Enum.Parse(U.GameType("ZimboSfx+Kind"), "Reload"),
                Vector3.zero, 0f, 1f, owner);
            Assert.AreEqual(originalCount, pending.Count,
                "Âm không có độ trễ được phát ngay, không giữ trong hàng chờ.");
        }
        finally
        {
            U.Call(sfx, "CancelDelayed", owner);
            GameObject audioRoot = GameObject.Find("Zimbo SFX");
            if (audioRoot) UnityEngine.Object.DestroyImmediate(audioRoot);
        }
    }

    [Test]
    public void CORE05_Vfx_TexturePaletteVaBatchGuard()
    {
        Type vfx = U.GameType("ZimboVfx");
        Texture2D texture = U.Call(vfx, "GetSoftTexture") as Texture2D;
        Material soft = null;
        Material opaque = null;
        ParticleSystem system = null;
        try
        {
            Assert.IsNotNull(texture);
            Assert.AreEqual(32, texture.width);
            Assert.AreEqual(32, texture.height);
            Assert.AreEqual(0f, texture.GetPixel(0, 0).a, 0.001f);
            Assert.Greater(texture.GetPixel(16, 16).a, 0.8f);

            Color fallback = new Color(0.1f, 0.2f, 0.3f, 0.5f);
            Color picked = (Color)U.Call(vfx, "PickColor", new[] { Color.red }, fallback);
            Assert.AreEqual(1f, picked.a);
            Assert.GreaterOrEqual(picked.r, 0.8f);
            Assert.LessOrEqual(picked.r, 1.1f);
            Color emptyPalette = (Color)U.Call(vfx, "PickColor", null, fallback);
            Assert.AreEqual(1f, emptyPalette.a);

            soft = U.Call(vfx, "CreateParticleMaterial", true, texture) as Material;
            opaque = U.Call(vfx, "CreateParticleMaterial", false, texture) as Material;
            Assert.IsNotNull(soft);
            Assert.IsNotNull(opaque);
            Assert.AreEqual((int)UnityEngine.Rendering.RenderQueue.Transparent, soft.renderQueue);
            Assert.AreEqual((int)UnityEngine.Rendering.RenderQueue.Geometry, opaque.renderQueue);

            system = U.Call(vfx, "CreateSystem", "Coverage test", soft, 24) as ParticleSystem;
            Assert.IsNotNull(system);
            Assert.AreEqual(24, system.main.maxParticles);
            Assert.IsFalse(system.main.playOnAwake);
            Assert.IsFalse(system.emission.enabled);
            Assert.IsFalse(system.shape.enabled);

            Assert.IsNull(U.Call(vfx, "CreateSoftSystem", "Test soft particles", 8),
                "Batch mode phải bỏ qua ParticleSystem API.");
            U.Call(vfx, "Debris", Vector3.zero, null, 0, 4f, 0.12f, float.NaN, Vector3.zero);
            U.Call(vfx, "Dust", Vector3.zero, Color.white, 8, 0.6f, 1.2f);
            U.Call(vfx, "Sparkle", Vector3.zero, Color.white, 12, 0.5f, 0.09f);
            U.Call(vfx, "Pillar", Vector3.zero, Color.white, 60, 4f);
            U.Call(vfx, "Shockwave", Vector3.zero, Color.white, 3f, 48);
        }
        finally
        {
            GameObject root = GameObject.Find("Zimbo VFX");
            if (root) UnityEngine.Object.DestroyImmediate(root);
            if (soft) UnityEngine.Object.DestroyImmediate(soft);
            if (opaque) UnityEngine.Object.DestroyImmediate(opaque);
            U.Set(vfx, "debris", null);
            U.Set(vfx, "dust", null);
            U.Set(vfx, "sparkle", null);
            U.Set(vfx, "groundPlane", null);
            U.Set(vfx, "softTexture", null);
            if (texture) UnityEngine.Object.DestroyImmediate(texture);
        }
    }

    [Test]
    public void CORE05_ChunkReplica_FindChunkContainingTransformVaXoaCacheKhiDoiWorld()
    {
        Type replicaType = U.GameType("ZimboOnlineWorldChunkReplica");
        GameObject replicaObject = new GameObject("Chunk replica helper test");
        GameObject chunk = new GameObject("Replicated chunk");
        GameObject child = new GameObject("Chunk child");
        GameObject outside = new GameObject("Outside chunk");
        child.transform.SetParent(chunk.transform, false);
        Component replica = replicaObject.AddComponent(replicaType);
        System.Collections.IDictionary chunks =
            U.Get(replica, "clientChunks") as System.Collections.IDictionary;
        System.Collections.IDictionary clientIds =
            U.Get(replica, "clientChunkIds") as System.Collections.IDictionary;
        System.Collections.IList active =
            U.Get(replicaType, "activeClientReplicas") as System.Collections.IList;
        Vector2Int coordinate = new Vector2Int(4, -2);
        GameObject chunkToClear = new GameObject("Chunk removed on world change");
        chunks.Add(coordinate, chunk);
        chunks.Add(new Vector2Int(-1, -1), null);
        active.Add(replica);
        active.Add(null);

        try
        {
            U.Call(replica, "CreateClientRootIfNeeded");
            Transform clientRoot = U.Get(replica, "clientChunkRoot") as Transform;
            Assert.IsNotNull(clientRoot);
            Assert.AreEqual("Online Client World Chunks", clientRoot.name);
            U.Call(replica, "CreateClientRootIfNeeded");
            Assert.AreSame(clientRoot, U.Get(replica, "clientChunkRoot"),
                "Client root should not be duplicated.");

            System.Reflection.MethodInfo find = replicaType.GetMethod(
                "TryGetClientChunkContaining",
                System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Static);
            object[] args = { child.transform, Vector2Int.zero, null };
            Assert.IsTrue((bool)find.Invoke(null, args),
                "Replica phải nhận ra Transform con của Chunk đã đồng bộ.");
            Assert.AreEqual(coordinate, args[1]);
            Assert.AreSame(chunk, args[2]);

            args = new object[] { outside.transform, Vector2Int.one, chunk };
            Assert.IsFalse((bool)find.Invoke(null, args),
                "Transform ngoài các Chunk không được gán nhầm tọa độ.");
            Assert.AreEqual(Vector2Int.zero, args[1]);
            Assert.IsNull(args[2]);
            args = new object[] { null, Vector2Int.one, chunk };
            Assert.IsFalse((bool)find.Invoke(null, args), "Target null không có Chunk.");

            clientIds.Add(coordinate, "prefab.test");
            U.Call(replica, "RemoveClientChunk", coordinate);
            Assert.IsFalse(chunks.Contains(coordinate));
            Assert.IsFalse(clientIds.Contains(coordinate));

            Vector2Int staleCoordinate = new Vector2Int(8, 9);
            clientIds.Add(staleCoordinate, "stale.prefab");
            U.Call(replica, "RemoveClientChunk", staleCoordinate);
            Assert.IsFalse(clientIds.Contains(staleCoordinate),
                "ACK removal for an unknown Chunk must still clear the stale ID.");

            Vector2Int changeWorldCoordinate = new Vector2Int(2, 3);
            chunks.Add(changeWorldCoordinate, chunkToClear);
            clientIds.Add(changeWorldCoordinate, "world-change.prefab");

            U.Call(replica, "OnWorldIdChanged",
                new FixedString64Bytes("old-world"),
                new FixedString64Bytes("new-world"));
            Assert.AreEqual(0, chunks.Count,
                "Đổi World phải xóa cache Chunk cục bộ để Client tải lại.");
            Assert.AreEqual(0, clientIds.Count,
                "Đổi World phải xóa cả các prefab ID đã cache.");
            Assert.IsFalse((bool)U.Get(replica, "hasReceivedAnyChunk"));
        }
        finally
        {
            active.Remove(replica);
            active.Remove(null);
            Transform clientRoot = U.Get(replica, "clientChunkRoot") as Transform;
            UnityEngine.Object.DestroyImmediate(replicaObject);
            if (clientRoot)
                UnityEngine.Object.DestroyImmediate(clientRoot.gameObject);
            UnityEngine.Object.DestroyImmediate(chunk);
            UnityEngine.Object.DestroyImmediate(chunkToClear);
            UnityEngine.Object.DestroyImmediate(outside);
        }
    }

    [UnityTest]
    public System.Collections.IEnumerator CORE05_ChunkReplica_ServerWorldReloadClearsSentAcknowledgements()
    {
        yield return U.LoadWorldTime();
        Type replicaType = U.GameType("ZimboOnlineWorldChunkReplica");
        Component replica = UnityEngine.Object.FindFirstObjectByType(replicaType) as Component;
        Assert.IsNotNull(replica);
        Assert.IsTrue((bool)U.Get(replica, "IsServer"));
        Assert.IsTrue((bool)U.Get(replica, "IsSpawned"));

        System.Collections.IDictionary sent =
            U.Get(replica, "sentByClient") as System.Collections.IDictionary;
        var cached = new Dictionary<Vector2Int, string>
        {
            [new Vector2Int(3, 4)] = "stale.prefab"
        };
        sent[ulong.MaxValue - 1] = cached;

        Component save = U.Get(U.GameType("ZimboWorldSaveSystem"), "Instance") as Component;
        string activeWorldId = (string)U.Get(save, "WorldId");
        object originalSave = U.Get(replica, "worldSave");
        object originalCurrentWorldId = U.Get(replica, "currentServerWorldId");
        object replicatedWorldId = U.Get(replica, "serverWorldId");
        object originalReplicatedId = replicatedWorldId.GetType().GetProperty("Value").GetValue(replicatedWorldId);
        try
        {
            U.Set(replica, "currentServerWorldId", "stale-world-id");
            U.Call(replica, "OnServerWorldLoaded");

            Assert.AreEqual(0, sent.Count,
                "World reload must invalidate all per-client ACK state.");
            Assert.AreEqual(activeWorldId, U.Get(replica, "currentServerWorldId"));
            Assert.AreEqual(activeWorldId, U.Get(replicatedWorldId, "Value").ToString());

            U.Set(replica, "worldSave", null);
            U.Call(replica, "OnServerWorldLoaded");
            Assert.AreEqual(string.Empty, U.Get(replica, "currentServerWorldId"));
            Assert.AreEqual(string.Empty, U.Get(replicatedWorldId, "Value").ToString());
        }
        finally
        {
            U.Set(replica, "worldSave", originalSave);
            U.Set(replica, "currentServerWorldId", originalCurrentWorldId);
            replicatedWorldId.GetType().GetProperty("Value").SetValue(
                replicatedWorldId, originalReplicatedId, null);
            sent.Clear();
        }
    }

    [UnityTest]
    public System.Collections.IEnumerator CORE05_ChunkReplica_ServerUpdateTracksReadyAndDisconnectedClients()
    {
        yield return U.LoadWorldTime();
        Type replicaType = U.GameType("ZimboOnlineWorldChunkReplica");
        Component replica = UnityEngine.Object.FindFirstObjectByType(replicaType) as Component;
        object network = U.Get(U.GameType("Unity.Netcode.NetworkManager"), "Singleton");
        Assert.IsNotNull(replica);
        Assert.IsNotNull(network);
        Assert.IsTrue((bool)U.Get(replica, "IsServer"));

        const ulong fakeClientId = ulong.MaxValue - 5;
        IList clients = U.Get(network, "ConnectedClientsList") as IList;
        Assert.IsNotNull(clients, "NGO must expose the live connected client list to the server.");
        object fakeClient = Activator.CreateInstance(U.GameType("Unity.Netcode.NetworkClient"));
        U.Set(fakeClient, "ClientId", fakeClientId);
        U.Set(fakeClient, "PlayerObject", U.LocalPlayerGameObject().GetComponent(
            U.GameType("Unity.Netcode.NetworkObject")));
        var sent = U.Get(replica, "sentByClient") as IDictionary;
        var ready = U.Get(replica, "readyClientIds") as HashSet<ulong>;
        int oldBudget = (int)U.Get(replica, "maxChunkMessagesPerClientPerUpdate");
        float oldNextSync = (float)U.Get(replica, "nextSyncAt");

        try
        {
            Assert.IsFalse(ready.Contains(fakeClientId));
            clients.Add(fakeClient);
            ready.Add(fakeClientId);
            U.Set(replica, "maxChunkMessagesPerClientPerUpdate", 0);
            U.Set(replica, "nextSyncAt", Time.unscaledTime - 1f);
            U.Call(replica, "Update");

            Assert.IsTrue(sent.Contains(fakeClientId),
                "A Ready client should receive a per-client chunk ACK ledger.");
            Assert.IsTrue(((System.Collections.IDictionary)sent[fakeClientId]).Count == 0,
                "A zero send budget must defer Chunk RPCs without prematurely recording ACK state.");
            Assert.IsTrue(ready.Contains(fakeClientId));

            clients.Remove(fakeClient);
            U.Set(replica, "nextSyncAt", Time.unscaledTime - 1f);
            U.Call(replica, "Update");
            Assert.IsFalse(sent.Contains(fakeClientId),
                "Disconnected clients must not retain sent Chunk IDs.");
            Assert.IsFalse(ready.Contains(fakeClientId),
                "Disconnected clients must be removed from the Ready registry.");
        }
        finally
        {
            clients.Remove(fakeClient);
            sent.Remove(fakeClientId);
            ready.Remove(fakeClientId);
            U.Set(replica, "maxChunkMessagesPerClientPerUpdate", oldBudget);
            U.Set(replica, "nextSyncAt", oldNextSync);
        }
    }

    [Test]
    public void CORE05_SaveDocument_TuChoiFileSaiVaChapNhanSeedAm()
    {
        Type saveSystem = U.GameType("ZimboWorldSaveSystem");
        System.Reflection.MethodInfo tryRead = saveSystem.GetMethod(
            "TryReadFile", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static);
        string folder = System.IO.Path.Combine(
            System.IO.Path.GetTempPath(), "ZimboSaveCoverage_" + Guid.NewGuid().ToString("N"));
        System.IO.Directory.CreateDirectory(folder);
        string path = System.IO.Path.Combine(folder, "world.json");
        string id = Guid.NewGuid().ToString("N");

        try
        {
            Assert.IsFalse(TryRead(tryRead, path, id, null), "File không tồn tại phải thất bại an toàn.");
            System.IO.File.WriteAllText(path, "not json");
            Assert.IsFalse(TryRead(tryRead, path, id, null), "JSON hỏng phải bị bỏ qua.");

            System.IO.File.WriteAllText(path,
                "{\"version\":1,\"worldId\":\"" + id + "\",\"worldSeed\":-43,\"entries\":[]}");
            object valid = null;
            Assert.IsTrue(TryRead(tryRead, path, id, value => valid = value),
                "Seed âm hợp lệ phải đọc được.");
            Assert.AreEqual(-43, U.Get(valid, "worldSeed"));

            string[] invalidDocuments =
            {
                "{\"version\":2,\"worldId\":\"" + id + "\",\"worldSeed\":7,\"entries\":[]}",
                "{\"version\":1,\"worldId\":\"" + Guid.NewGuid().ToString("N") + "\",\"worldSeed\":7,\"entries\":[]}",
                "{\"version\":1,\"worldId\":\"" + id + "\",\"worldSeed\":0,\"entries\":[]}",
                "{\"version\":1,\"worldId\":\"" + id + "\",\"worldSeed\":7,\"entries\":[null]}",
                "{\"version\":1,\"worldId\":\"" + id + "\",\"worldSeed\":7,\"entries\":[{\"key\":\"same\",\"json\":\"{}\"},{\"key\":\"same\",\"json\":\"{}\"}]}",
                "{\"version\":1,\"worldId\":\"" + id + "\",\"worldSeed\":7,\"entries\":[{\"key\":\"  \",\"json\":\"{}\"}]}",
                "{\"version\":1,\"worldId\":\"" + id + "\",\"worldSeed\":7,\"entries\":[{}]}"
            };

            foreach (string invalid in invalidDocuments)
            {
                System.IO.File.WriteAllText(path, invalid);
                Assert.IsFalse(TryRead(tryRead, path, id, null),
                    "Save có version, id, seed hoặc entry sai không được chấp nhận: " + invalid);
            }
        }
        finally
        {
            if (System.IO.Directory.Exists(folder))
                System.IO.Directory.Delete(folder, true);
        }
    }

    private static bool TryRead(
        System.Reflection.MethodInfo method,
        string path,
        string expectedId,
        System.Action<object> receive)
    {
        object[] arguments = { path, expectedId, null };
        bool result = (bool)method.Invoke(null, arguments);
        receive?.Invoke(arguments[2]);
        return result;
    }

    [Test]
    public void CORE05_StructureGeometry_RotationSnapFootprintVaOverlap()
    {
        Type storeType = U.GameType("ZimboOnlineStructureStore");
        GameObject host = new GameObject("Structure geometry test");
        Component store = host.AddComponent(storeType);

        try
        {
            Assert.AreEqual(Quaternion.Euler(0f, 270f, 0f), U.Call(store, "RotationOf", -1));
            Assert.AreEqual(Quaternion.Euler(0f, 90f, 0f), U.Call(store, "RotationOf", 5));
            Assert.AreEqual(new Vector3(2f, 1.2f, -3f),
                U.Call(store, "Snap", new Vector3(2.4f, 1.2f, -2.6f)));
            U.Set(store, "gridSize", 0f);
            Assert.AreEqual(new Vector3(0.25f, 0f, 0.5f),
                U.Call(store, "Snap", new Vector3(0.3f, 0f, 0.4f)));

            Type defense = U.GameType("ZimboDefenseKind");
            System.Reflection.MethodInfo isTurret = storeType.GetMethod(
                "IsTurret", System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.NonPublic);
            foreach (string name in new[] { "Turret", "RapidTurret", "HeavyTurret" })
                Assert.IsTrue((bool)isTurret.Invoke(null, new[] { Enum.Parse(defense, name) }), name);
            Assert.IsFalse((bool)isTurret.Invoke(null, new[] { Enum.Parse(defense, "BearTrap") }));

            Type storeTypeInfo = storeType;
            System.Reflection.MethodInfo inside = storeTypeInfo.GetMethod(
                "InsideFootprint", System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.NonPublic);
            Assert.IsTrue((bool)inside.Invoke(null, new object[]
                { new Vector3(2f, 0f, 1f), Vector3.zero, Quaternion.identity, new Vector2(4f, 2f), 0f }));
            Assert.IsFalse((bool)inside.Invoke(null, new object[]
                { new Vector3(2.1f, 0f, 0f), Vector3.zero, Quaternion.identity, new Vector2(4f, 2f), 0f }));

            System.Reflection.MethodInfo overlaps = storeTypeInfo.GetMethod(
                "Overlaps", System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.NonPublic);
            Vector2 size = new Vector2(2f, 2f);
            Assert.IsTrue((bool)overlaps.Invoke(null, new object[]
                { Vector3.zero, Quaternion.identity, size, new Vector3(1.2f, 0f, 0f), Quaternion.identity, size }),
                "Nối tường được phép chồng trong ngưỡng.");
            Assert.IsFalse((bool)overlaps.Invoke(null, new object[]
                { Vector3.zero, Quaternion.identity, size, new Vector3(1.6f, 0f, 0f), Quaternion.identity, size }),
                "Không cho phép chồng quá sâu.");
            Assert.IsFalse((bool)overlaps.Invoke(null, new object[]
                { Vector3.zero, Quaternion.identity, size, new Vector3(3f, 0f, 0f), Quaternion.identity, size }),
                "Công trình rời nhau không bị xem là chồng lấn.");

            object reason = null;
            object[] placeArgs = { -1, Vector3.one * 100f, 0, null };
            Assert.IsFalse((bool)storeType.GetMethod("CanPlace").Invoke(store, placeArgs));
            reason = placeArgs[3];
            Assert.AreEqual("Unknown piece", reason);
            Assert.AreEqual(0, ((Array)U.Call(store, "Snapshot")).Length);
        }
        finally
        {
            UnityEngine.Object.DestroyImmediate(host);
        }
    }

    [UnityTest]
    public System.Collections.IEnumerator CORE05_StructureStore_CanPlaceKiemTraVisualVatCanMarkerVaPlayer()
    {
        yield return U.LoadWorldTime();
        Type storeType = U.GameType("ZimboOnlineStructureStore");
        Component store = U.Call(storeType, "EnsureInstance") as Component;
        GameObject player = U.LocalPlayerGameObject();
        Assert.IsNotNull(store);

        object catalog = U.Get(store, "Catalog");
        System.Collections.IEnumerable pieces = U.Get(catalog, "Pieces") as System.Collections.IEnumerable;
        int index = -1;
        foreach (object piece in pieces)
        {
            if ((bool)U.Get(piece, "HasVisual"))
            {
                index++;
                break;
            }
            index++;
        }
        Assert.GreaterOrEqual(index, 0, "Catalog phải có Piece hiển thị để kiểm tra đặt công trình.");

        Vector3 target = new Vector3(10000f, 0f, 10000f);
        Vector3 oldPosition = player.transform.position;
        LayerMask oldMask = (LayerMask)U.Get(store, "blockingLayers");
        GameObject blocker = null;

        try
        {
            U.Set(store, "blockingLayers", (LayerMask)~0);
            object[] args = { index, target, 0, null };
            Assert.IsTrue((bool)storeType.GetMethod("CanPlace").Invoke(store, args),
                "Vị trí trống, có Piece hợp lệ thì phải cho đặt.");

            System.Collections.IDictionary structures = U.Get(store, "structures") as System.Collections.IDictionary;
            Type liveType = storeType.GetNestedType("Live", System.Reflection.BindingFlags.NonPublic);
            object live = Activator.CreateInstance(liveType, true);
            object data = Activator.CreateInstance(U.GameType("ZimboStructureNet"));
            U.Set(data, "piece", (byte)index);
            U.Set(data, "position", target);
            U.Set(data, "rotation", (byte)0);
            U.Set(live, "data", data);
            structures.Add(987656, live);
            args = new object[] { index, target, 0, null };
            Assert.IsFalse((bool)storeType.GetMethod("CanPlace").Invoke(store, args));
            Assert.AreEqual("Blocked by a structure", args[3]);
            structures.Remove(987656);

            blocker = GameObject.CreatePrimitive(PrimitiveType.Cube);
            blocker.transform.position = target + Vector3.up * 0.9f;
            Physics.SyncTransforms();
            args = new object[] { index, target, 0, null };
            Assert.IsFalse((bool)storeType.GetMethod("CanPlace").Invoke(store, args));
            Assert.AreEqual("Blocked", args[3]);

            blocker.AddComponent(U.GameType("ZimboStructureMarker"));
            args = new object[] { index, target, 0, null };
            Assert.IsTrue((bool)storeType.GetMethod("CanPlace").Invoke(store, args),
                "Collider thuộc công trình không được tự chặn vị trí của nó.");

            blocker.SetActive(false);
            U.Set(store, "blockingLayers", (LayerMask)0);
            player.transform.position = target;
            args = new object[] { index, target, 0, null };
            Assert.IsFalse((bool)storeType.GetMethod("CanPlace").Invoke(store, args));
            Assert.AreEqual("Someone is standing there", args[3]);

            player.transform.position = oldPosition;
            args = new object[] { index, target, 0, null };
            Assert.IsTrue((bool)storeType.GetMethod("CanPlace").Invoke(store, args));

            GameObject enemyObject = new GameObject("Structure placement enemy blocker");
            Component enemyBridge = enemyObject.AddComponent(U.GameType("ZimboOnlineEnemyBridge"));
            enemyObject.transform.position = target;
            System.Collections.IList spawnedEnemies = U.Get(
                U.GameType("ZimboOnlineEnemyBridge"), "AllSpawned") as System.Collections.IList;
            spawnedEnemies.Add(enemyBridge);
            try
            {
                args = new object[] { index, target, 0, null };
                Assert.IsFalse((bool)storeType.GetMethod("CanPlace").Invoke(store, args));
                Assert.AreEqual("A Zimbo is in the way", args[3]);
            }
            finally
            {
                spawnedEnemies.Remove(enemyBridge);
                UnityEngine.Object.DestroyImmediate(enemyObject);
            }
        }
        finally
        {
            player.transform.position = oldPosition;
            U.Set(store, "blockingLayers", oldMask);
            if (blocker) UnityEngine.Object.DestroyImmediate(blocker);
        }
    }

    [UnityTest]
    public System.Collections.IEnumerator CORE05_StructureStore_CollectGateTurretAndBedByRange()
    {
        yield return U.LoadWorldTime();
        Type storeType = U.GameType("ZimboOnlineStructureStore");
        Component store = U.Get(storeType, "Instance") as Component;
        Assert.IsNotNull(store);
        System.Collections.IEnumerable pieces = U.Get(U.Get(store, "Catalog"), "Pieces") as System.Collections.IEnumerable;
        int gatePiece = -1, turretPiece = -1, bedPiece = -1, index = 0;
        foreach (object piece in pieces)
        {
            if ((bool)U.Get(piece, "isGate")) gatePiece = index;
            string defense = U.Get(piece, "defense").ToString();
            if (defense == "Turret") turretPiece = index;
            if (defense == "Bed") bedPiece = index;
            index++;
        }
        Assert.GreaterOrEqual(gatePiece, 0);
        Assert.GreaterOrEqual(turretPiece, 0);
        Assert.GreaterOrEqual(bedPiece, 0);

        System.Collections.IDictionary structures = U.Get(store, "structures") as System.Collections.IDictionary;
        Type liveType = storeType.GetNestedType("Live", System.Reflection.BindingFlags.NonPublic);
        int gateId = int.MaxValue - 21, turretId = int.MaxValue - 22;
        int nearBedId = int.MaxValue - 23, farBedId = int.MaxValue - 24;
        void AddLive(int id, int piece, string defense, Vector3 position, bool gate)
        {
            object live = Activator.CreateInstance(liveType, true);
            U.Set(live, "isGate", gate);
            U.Set(live, "defense", Enum.Parse(U.GameType("ZimboDefenseKind"), defense));
            object data = Activator.CreateInstance(U.GameType("ZimboStructureNet"));
            U.Set(data, "id", id);
            U.Set(data, "piece", (byte)piece);
            U.Set(data, "position", position);
            U.Set(data, "health", 100f);
            U.Set(live, "data", data);
            structures.Add(id, live);
        }

        try
        {
            AddLive(gateId, gatePiece, "None", Vector3.zero, true);
            AddLive(turretId, turretPiece, "Turret", new Vector3(2f, 1f, 0f), false);
            AddLive(nearBedId, bedPiece, "Bed", new Vector3(1f, 0f, 0f), false);
            AddLive(farBedId, bedPiece, "Bed", new Vector3(20f, 0f, 0f), false);

            List<int> results = new List<int> { -1 };
            U.Call(store, "CollectGatesNear", Vector3.zero, results);
            CollectionAssert.AreEqual(new[] { gateId }, results);
            U.Call(store, "CollectTurretsNear", Vector3.zero, 3f, results);
            CollectionAssert.AreEqual(new[] { turretId }, results,
                "Turret trong tầm XZ phải tính bỏ qua độ cao.");
            U.Call(store, "CollectBedsNear", Vector3.zero, 3f, results);
            CollectionAssert.AreEqual(new[] { nearBedId }, results,
                "Chỉ giường trong bán kính được trả về.");
        }
        finally
        {
            structures.Remove(gateId);
            structures.Remove(turretId);
            structures.Remove(nearBedId);
            structures.Remove(farBedId);
        }
    }

    [UnityTest]
    public System.Collections.IEnumerator CORE05_StructureStore_UpsertAnimateGateHitAndDestroy()
    {
        yield return U.LoadWorldTime();
        Type storeType = U.GameType("ZimboOnlineStructureStore");
        Component store = U.Get(storeType, "Instance") as Component;
        Assert.IsNotNull(store);
        System.Collections.IEnumerable pieces = U.Get(U.Get(store, "Catalog"), "Pieces") as System.Collections.IEnumerable;
        int gatePiece = -1, index = 0;
        foreach (object piece in pieces)
        {
            if ((bool)U.Get(piece, "isGate") && (bool)U.Get(piece, "HasVisual"))
            {
                gatePiece = index;
                break;
            }
            index++;
        }
        Assert.GreaterOrEqual(gatePiece, 0, "Catalog phải có gate có visual.");

        int id = int.MaxValue - 31;
        Vector3 position = new Vector3(12000f, 0f, 12000f);
        object structures = U.Get(store, "structures");
        GameObject attackerRoot = null;
        System.Collections.IList serverEnemies = U.Get(
            U.GameType("ZimboOnlineEnemyBridge"), "ServerActive") as System.Collections.IList;
        Component attacker = null;
        object MakeData(float health, bool open)
        {
            object data = Activator.CreateInstance(U.GameType("ZimboStructureNet"));
            U.Set(data, "id", id);
            U.Set(data, "piece", (byte)gatePiece);
            U.Set(data, "rotation", (byte)0);
            U.Set(data, "position", position);
            U.Set(data, "health", health);
            U.Set(data, "open", open);
            return data;
        }

        try
        {
            U.Call(store, "Upsert", MakeData(100f, false), false);
            GameObject instance = U.Call(store, "StructureInstance", id) as GameObject;
            Assert.IsNotNull(instance, "Upsert phải dựng visual cho gate hợp lệ.");
            object live = ((System.Collections.IDictionary)structures)[id];
            U.Set(live, "openT", 0f);

            U.Call(store, "Upsert", MakeData(90f, true), false);
            Assert.AreEqual(1f, (float)U.Get(live, "hitFlash"), 0.01f,
                "HP giảm phải kích hoạt hit flash.");
            U.Call(store, "AnimateHits");
            Assert.Greater((float)U.Get(live, "openT"), 0f,
                "Gate mở phải được animate theo thời gian.");
            U.Set(store, "tickTimer", 1f);
            U.Call(store, "Update");
            Assert.AreEqual(90f, (float)U.Get(U.Get(live, "data"), "health"), 0.01f,
                "Structure không bị Zimbo đánh thì không mất HP trong server tick.");

            attackerRoot = new GameObject("Structure attacker coverage");
            attackerRoot.transform.position = position;
            attackerRoot.AddComponent<CharacterController>();
            attackerRoot.AddComponent<UnityEngine.AI.NavMeshAgent>();
            Component movement = attackerRoot.AddComponent(U.GameType("ZimboEnemyMovement"));
            attacker = attackerRoot.AddComponent(U.GameType("ZimboOnlineEnemyBridge"));
            U.Set(attacker, "movement", movement);
            movement.GetType().GetProperty("CurrentMode").SetValue(movement,
                Enum.Parse(U.GameType("ZimboEnemyMovement+AwarenessMode"), "Chasing"), null);
            serverEnemies.Add(attacker);
            U.Set(store, "tickTimer", 1f);
            U.Call(store, "Update");
            Assert.Less((float)U.Get(U.Get(live, "data"), "health"), 90f,
                "Zimbo đang truy đuổi và đứng sát cổng phải phá công trình theo server tick.");

            U.Call(store, "DestroyStructure", id, false);
            Assert.IsNull(U.Call(store, "StructureInstance", id));
        }
        finally
        {
            if (attacker) serverEnemies.Remove(attacker);
            if (attackerRoot) UnityEngine.Object.DestroyImmediate(attackerRoot);
            if (((System.Collections.IDictionary)structures).Contains(id))
                U.Call(store, "DestroyStructure", id, false);
        }
    }

    [UnityTest]
    public System.Collections.IEnumerator CORE05_Enemy_NgheTiengTrongTamVaBoQuaKhiTatThinhGiac()
    {
        GameObject enemyObject = new GameObject("Noise hearing coverage enemy");
        GameObject playerObject = null;
        GameObject nonPlayerObject = null;
        enemyObject.AddComponent<CharacterController>();
        enemyObject.AddComponent<UnityEngine.AI.NavMeshAgent>();
        Component enemy = enemyObject.AddComponent(U.GameType("ZimboEnemyMovement"));
        yield return null;

        try
        {
            Type noiseType = U.GameType("ZimboNoiseSignal");
            object noise = Activator.CreateInstance(noiseType);
            U.Set(noise, "position", enemyObject.transform.position + Vector3.right);
            U.Set(noise, "radius", 4f);
            U.Set(noise, "kind", Enum.GetValues(U.GameType("ZimboNoiseKind")).GetValue(0));
            U.Set(noise, "source", null);

            U.Call(enemy, "OnWorldNoise", noise);
            Assert.AreEqual("Investigating", U.Get(enemy, "CurrentMode").ToString(),
                "Tiếng động trong bán kính phải chuyển Zimbo sang điều tra.");

            U.Set(enemy, "enableHearing", false);
            U.Call(enemy, "ChangeMode", Enum.Parse(U.GameType("ZimboEnemyMovement+AwarenessMode"), "Wandering"));
            U.Call(enemy, "OnWorldNoise", noise);
            Assert.AreEqual("Wandering", U.Get(enemy, "CurrentMode").ToString(),
                "Tắt thính giác phải bỏ qua tiếng động.");

            U.Set(enemy, "enableHearing", true);
            U.Set(noise, "position", enemyObject.transform.position + Vector3.right * 10f);
            U.Call(enemy, "OnWorldNoise", noise);
            Assert.AreEqual("Wandering", U.Get(enemy, "CurrentMode").ToString(),
                "Tiếng động ngoài bán kính không được kích hoạt điều tra.");

            U.Set(noise, "position", enemyObject.transform.position);
            U.Set(noise, "radius", 0f);
            U.Call(enemy, "OnWorldNoise", noise);
            Assert.AreEqual("Wandering", U.Get(enemy, "CurrentMode").ToString(),
                "Tín hiệu không có bán kính không được kích hoạt điều tra.");

            playerObject = new GameObject("Noise source player coverage");
            playerObject.transform.position = enemyObject.transform.position + Vector3.right;
            playerObject.AddComponent<CharacterController>();
            MonoBehaviour playerMovement = playerObject.AddComponent(U.GameType("ZimboPlayerMovement")) as MonoBehaviour;
            Assert.IsTrue((bool)U.Call(enemy, "TryAssignPlayerFromNoise", playerObject.transform),
                "An active offline player source must be assigned as the noise target.");
            playerMovement.enabled = false;
            Assert.IsFalse((bool)U.Call(enemy, "TryAssignPlayerFromNoise", playerObject.transform),
                "A disabled player controller must not be accepted as an audible player source.");
            playerMovement.enabled = true;
            nonPlayerObject = new GameObject("Noise source without player controller");
            Assert.IsFalse((bool)U.Call(enemy, "TryAssignPlayerFromNoise", nonPlayerObject.transform),
                "An ordinary transform must not be mistaken for a player noise source.");
            U.Set(noise, "position", playerObject.transform.position);
            U.Set(noise, "radius", 4f);
            U.Set(noise, "source", playerObject.transform);
            U.Set(enemy, "nextInvestigationRetargetTime", 0f);
            U.Call(enemy, "OnWorldNoise", noise);
            Assert.AreSame(playerObject.transform, U.Get(enemy, "Target"),
                "A nearby player sound must restore the player's identity as the investigation target.");
            Assert.AreEqual("Investigating", U.Get(enemy, "CurrentMode").ToString(),
                "Hearing a nearby player must start an investigation.");

            U.Call(enemy, "ChangeMode", Enum.Parse(U.GameType("ZimboEnemyMovement+AwarenessMode"), "Wandering"));
            U.Set(noise, "source", null);
            U.Set(enemy, "nextInvestigationRetargetTime", Time.time + 5f);
            U.Call(enemy, "OnWorldNoise", noise);
            Assert.AreEqual("Wandering", U.Get(enemy, "CurrentMode").ToString(),
                "A new noise must respect the investigation retarget cooldown.");

            U.Set(enemy, "detectionRange", 6f);
            U.Set(enemy, "near360DetectionRadius", 3f);
            U.Set(enemy, "target", playerObject.transform);
            U.Set(enemy, "targetHealth", null);
            U.Call(enemy, "UpdatePerception");
            Assert.IsTrue((bool)U.Get(enemy, "CanSeePlayer"));
            Assert.AreEqual("Chasing", U.Get(enemy, "CurrentMode").ToString(),
                "Direct visual contact must promote investigation to a chase.");
            Assert.AreEqual(playerObject.transform.position, U.Get(enemy, "LastSeenPosition"));

            Vector3 lastSeen = (Vector3)U.Get(enemy, "LastSeenPosition");
            playerObject.transform.position = enemyObject.transform.position + Vector3.right * 20f;
            U.Call(enemy, "UpdatePerception");
            Assert.IsFalse((bool)U.Get(enemy, "CanSeePlayer"));
            Assert.AreEqual("Searching", U.Get(enemy, "CurrentMode").ToString(),
                "Losing direct sight without an allied witness resumes last-seen searching.");
            Assert.AreEqual(lastSeen, U.Get(enemy, "LastSeenPosition"),
                "The enemy retains the last position it actually saw.");

            U.Set(enemy, "target", null);
            U.Call(enemy, "UpdatePerception");
            Assert.AreEqual("Wandering", U.Get(enemy, "CurrentMode").ToString(),
                "Searching ends when no player target remains.");
        }
        finally
        {
            if (playerObject) UnityEngine.Object.Destroy(playerObject);
            if (nonPlayerObject) UnityEngine.Object.Destroy(nonPlayerObject);
            UnityEngine.Object.Destroy(enemyObject);
        }
    }

    [Test]
    public void CORE05_OnlineEnemySpawner_ValidatesPrefabRegistry()
    {
        Type spawnerType = U.GameType("ZimboOnlineWorldEnemySpawner");
        Type entryType = U.GameType("ZimboOnlineEnemySpawnEntry");
        Type networkObjectType = U.GameType("Unity.Netcode.NetworkObject");
        Type assetDatabaseType = U.GameType("UnityEditor.AssetDatabase");
        MethodInfo loadAsset = assetDatabaseType.GetMethods(BindingFlags.Public | BindingFlags.Static)
            .First(method => method.Name == "LoadAssetAtPath" && method.IsGenericMethodDefinition &&
                             method.GetParameters().Length == 1);
        GameObject prefab = loadAsset.MakeGenericMethod(typeof(GameObject))
            .Invoke(null, new object[] { "Assets/_Project/Prefabs/Enemies/PF_ZimboSmall_Online.prefab" }) as GameObject;
        Assert.IsNotNull(prefab, "Load the production network Zimbo prefab.");
        Component networkPrefab = prefab.GetComponent(networkObjectType);
        Assert.IsNotNull(networkPrefab);

        GameObject root = new GameObject("Enemy spawn registry validation");
        root.SetActive(false);
        Component spawner = root.AddComponent(spawnerType);
        GameObject incompletePrefab = new GameObject("Incomplete enemy network prefab");
        incompletePrefab.SetActive(false);
        Component incompleteNetworkObject = incompletePrefab.AddComponent(networkObjectType);

        object MakeEntry(string id, Component prefabReference)
        {
            object entry = Activator.CreateInstance(entryType);
            U.Set(entry, "id", id);
            U.Set(entry, "prefab", prefabReference);
            return entry;
        }

        try
        {
            U.Set(spawner, "enemyTypes", null);
            UnityEngine.TestTools.LogAssert.Expect(LogType.Error,
                new System.Text.RegularExpressions.Regex("Chưa cấu hình thư viện Zimbo"));
            Assert.IsFalse((bool)U.Call(spawner, "ValidateConfiguration"));

            U.Set(spawner, "enemyTypes", Array.CreateInstance(entryType, 0));
            UnityEngine.TestTools.LogAssert.Expect(LogType.Error,
                new System.Text.RegularExpressions.Regex("Chưa cấu hình thư viện Zimbo"));
            Assert.IsFalse((bool)U.Call(spawner, "ValidateConfiguration"));

            Array missingEntry = Array.CreateInstance(entryType, 1);
            missingEntry.SetValue(null, 0);
            U.Set(spawner, "enemyTypes", missingEntry);
            UnityEngine.TestTools.LogAssert.Expect(LogType.Error,
                new System.Text.RegularExpressions.Regex("Loại Zimbo thiếu ID hoặc Prefab"));
            Assert.IsFalse((bool)U.Call(spawner, "ValidateConfiguration"));

            Array duplicateEntries = Array.CreateInstance(entryType, 2);
            duplicateEntries.SetValue(MakeEntry("zimbo_small", networkPrefab), 0);
            duplicateEntries.SetValue(MakeEntry("zimbo_small", networkPrefab), 1);
            U.Set(spawner, "enemyTypes", duplicateEntries);
            UnityEngine.TestTools.LogAssert.Expect(LogType.Error,
                new System.Text.RegularExpressions.Regex("Trùng ID: zimbo_small"));
            Assert.IsFalse((bool)U.Call(spawner, "ValidateConfiguration"));

            Array incompleteEntries = Array.CreateInstance(entryType, 1);
            incompleteEntries.SetValue(MakeEntry("missing_components", incompleteNetworkObject), 0);
            U.Set(spawner, "enemyTypes", incompleteEntries);
            UnityEngine.TestTools.LogAssert.Expect(LogType.Error,
                new System.Text.RegularExpressions.Regex("Prefab thiếu component: missing_components"));
            Assert.IsFalse((bool)U.Call(spawner, "ValidateConfiguration"));

            Array validEntries = Array.CreateInstance(entryType, 1);
            object validEntry = MakeEntry("zimbo_small", networkPrefab);
            U.Set(validEntry, "unlockDay", 4);
            validEntries.SetValue(validEntry, 0);
            U.Set(spawner, "enemyTypes", validEntries);
            Assert.IsTrue((bool)U.Call(spawner, "ValidateConfiguration"),
                "The registered online Zimbo prefab satisfies the server spawner contract.");
            Assert.IsNull(U.Call(spawner, "SelectEnemyType", 3),
                "An enemy type stays locked before its configured unlock day.");
            Assert.AreSame(validEntry, U.Call(spawner, "SelectEnemyType", 4),
                "A single unlocked positive-weight type is selected deterministically.");
            U.Set(validEntry, "spawnWeight", float.NaN);
            Assert.IsNull(U.Call(spawner, "SelectEnemyType", 4),
                "Invalid spawn weights are excluded from the weighted selection.");
            U.Set(validEntry, "spawnWeight", 1f);

            Assert.AreEqual(1f, (float)U.Call(spawner, "IntensityMultiplier", 1), 0.001f);
            Assert.AreEqual(1.24f, (float)U.Call(spawner, "IntensityMultiplier", 4), 0.001f,
                "World intensity grows from the configured per-day multiplier.");
        }
        finally
        {
            UnityEngine.Object.DestroyImmediate(root);
            UnityEngine.Object.DestroyImmediate(incompletePrefab);
        }
    }

    [UnityTest]
    public System.Collections.IEnumerator CORE05_OnlineEnemySpawner_RetainsUnrestorableSavedRecordsForRetry()
    {
        yield return U.LoadWorldTime();
        Type spawnerType = U.GameType("ZimboOnlineWorldEnemySpawner");
        Type entryType = U.GameType("ZimboOnlineEnemySpawnEntry");
        Type assetDatabaseType = U.GameType("UnityEditor.AssetDatabase");
        MethodInfo loadAsset = assetDatabaseType.GetMethods(BindingFlags.Public | BindingFlags.Static)
            .First(method => method.Name == "LoadAssetAtPath" && method.IsGenericMethodDefinition &&
                             method.GetParameters().Length == 1);
        GameObject prefab = loadAsset.MakeGenericMethod(typeof(GameObject))
            .Invoke(null, new object[] { "Assets/_Project/Prefabs/Enemies/PF_ZimboSmall_Online.prefab" }) as GameObject;
        Assert.IsNotNull(prefab);
        object entry = Activator.CreateInstance(entryType);
        U.Set(entry, "id", "zimbo_small");
        U.Set(entry, "prefab", prefab.GetComponent(U.GameType("Unity.Netcode.NetworkObject")));
        Array entries = Array.CreateInstance(entryType, 1);
        entries.SetValue(entry, 0);

        GameObject root = new GameObject("Enemy save restore retry coverage");
        root.SetActive(false);
        Component spawner = root.AddComponent(spawnerType);
        IList pending = U.Get(spawner, "pendingRestore") as IList;
        IList activeEnemies = U.Get(spawner, "activeEnemies") as IList;
        object networkManager = U.Get(U.GameType("Unity.Netcode.NetworkManager"), "Singleton");
        Component worldTime = UnityEngine.Object.FindFirstObjectByType(U.GameType("ZimboWorldTime")) as Component;
        try
        {
            U.Set(spawner, "enemyTypes", entries);
            U.Set(spawner, "networkManager", networkManager);
            U.Set(spawner, "worldTime", worldTime);

            U.Call(spawner, "ApplyWorldState",
                "{\"version\":1,\"enemies\":[{\"typeId\":\"removed_type\",\"position\":{\"x\":0,\"y\":0,\"z\":0}}]}");
            U.Call(spawner, "RestoreSavedEnemies");
            Assert.AreEqual(0, pending.Count,
                "Saved records for an enemy type removed from the catalog are discarded.");

            U.Call(spawner, "ApplyWorldState",
                "{\"version\":1,\"enemies\":[{\"typeId\":\"zimbo_small\",\"position\":{\"x\":50000,\"y\":0,\"z\":50000}}]}");
            U.Call(spawner, "RestoreSavedEnemies");
            Assert.AreEqual(1, pending.Count,
                "A known enemy with no NavMesh location remains pending for the next restore attempt.");

            U.Set(spawner, "networkManager", null);
            Assert.IsFalse((bool)U.Call(spawner, "SpawnEnemy", entry,
                new Vector3(50000f, 0f, 50000f), 4),
                "Only the authoritative server can spawn a saved enemy.");
            U.Set(spawner, "networkManager", networkManager);
            Vector3 spawnPosition = U.LocalPlayerGameObject().transform.position + Vector3.right * 40f;
            Assert.IsTrue((bool)U.Call(spawner, "SpawnEnemy", entry, spawnPosition, 4),
                "A valid network enemy prefab should spawn on the host.");
            Assert.AreEqual(1, U.Get(spawner, "ActiveEnemyCount"));
            Assert.AreEqual(1, U.Call(spawner, "CountEnemiesAround", spawnPosition));
            Assert.AreEqual(0, U.Call(spawner, "CountEnemiesAround", spawnPosition + Vector3.right * 100f));
            Assert.IsTrue((bool)U.Call(spawner, "IsTooCloseToEnemy", spawnPosition + Vector3.right));
            Assert.IsFalse((bool)U.Call(spawner, "IsTooCloseToEnemy", spawnPosition + Vector3.right * 4f));
        }
        finally
        {
            foreach (object record in activeEnemies)
            {
                Component instance = U.Get(record, "instance") as Component;
                if (instance)
                {
                    if ((bool)U.Get(instance, "IsSpawned"))
                        U.Call(instance, "Despawn", true);
                }
            }
            activeEnemies.Clear();
            UnityEngine.Object.DestroyImmediate(root);
        }
    }

    [UnityTest]
    public System.Collections.IEnumerator CORE05_Enemy_InvestigationHandlesArrivalPauseAndTimeout()
    {
        GameObject root = new GameObject("Investigation state coverage enemy");
        root.transform.position = new Vector3(40000f, 5f, 40000f);
        root.AddComponent<CharacterController>();
        UnityEngine.AI.NavMeshAgent agent = root.AddComponent<UnityEngine.AI.NavMeshAgent>();
        Component enemy = root.AddComponent(U.GameType("ZimboEnemyMovement"));
        GameObject floor = null;
        UnityEngine.AI.NavMeshDataInstance navInstance = default;
        yield return null;

        try
        {
            Type modeType = U.GameType("ZimboEnemyMovement+AwarenessMode");
            object investigating = Enum.Parse(modeType, "Investigating");
            object wandering = Enum.Parse(modeType, "Wandering");
            PropertyInfo currentMode = enemy.GetType().GetProperty("CurrentMode");

            currentMode.SetValue(enemy, investigating, null);
            U.Set(enemy, "resumeMode", wandering);
            U.Set(enemy, "maxInvestigationTravel", 0f);
            U.Set(enemy, "investigationTravelClock", 0f);
            U.Call(enemy, "UpdateInvestigating");
            Assert.AreEqual("Wandering", U.Get(enemy, "CurrentMode").ToString(),
                "An investigation must end when its travel time expires.");

            currentMode.SetValue(enemy, investigating, null);
            U.Set(enemy, "maxInvestigationTravel", 10f);
            U.Set(enemy, "investigationTravelClock", 0f);
            U.Set(enemy, "reachedInvestigation", false);
            U.Set(enemy, "investigationCenter", root.transform.position);
            U.Call(enemy, "UpdateInvestigating");
            Assert.IsTrue((bool)U.Get(enemy, "reachedInvestigation"),
                "Reaching the investigation center must switch to local searching.");

            U.Set(enemy, "investigationClock", 0f);
            U.Set(enemy, "investigationDuration", 10f);
            U.Set(enemy, "hasWaypoint", true);
            U.Set(enemy, "waypoint", root.transform.position);
            U.Set(enemy, "pauseUntil", 0f);
            U.Call(enemy, "UpdateInvestigating");
            Assert.IsFalse((bool)U.Get(enemy, "hasWaypoint"),
                "Reaching an investigation waypoint must request a new point after a pause.");
            Assert.Greater((float)U.Get(enemy, "pauseUntil"), Time.time);

            U.Set(enemy, "hasWaypoint", false);
            U.Set(enemy, "pauseUntil", 0f);
            U.Set(enemy, "destinationAttempts", 1);
            U.Call(enemy, "UpdateInvestigating");
            Assert.IsFalse((bool)U.Get(enemy, "hasWaypoint"),
                "Investigation must pause safely when no reachable NavMesh point exists.");
            Assert.Greater((float)U.Get(enemy, "pauseUntil"), Time.time);

            floor = GameObject.CreatePrimitive(PrimitiveType.Plane);
            floor.name = "Investigation point NavMesh floor";
            floor.transform.position = root.transform.position - Vector3.up * 0.1f;
            floor.transform.localScale = Vector3.one * 10f;
            var source = new UnityEngine.AI.NavMeshBuildSource
            {
                shape = UnityEngine.AI.NavMeshBuildSourceShape.Mesh,
                sourceObject = floor.GetComponent<MeshFilter>().sharedMesh,
                transform = floor.transform.localToWorldMatrix,
                area = 0
            };
            var settings = UnityEngine.AI.NavMesh.GetSettingsByID(agent.agentTypeID);
            var bounds = new Bounds(root.transform.position, new Vector3(100f, 10f, 100f));
            UnityEngine.AI.NavMeshData data = UnityEngine.AI.NavMeshBuilder.BuildNavMeshData(
                settings, new List<UnityEngine.AI.NavMeshBuildSource> { source },
                bounds, Vector3.zero, Quaternion.identity);
            Assert.IsNotNull(data);
            navInstance = UnityEngine.AI.NavMesh.AddNavMeshData(data);
            Assert.IsTrue(agent.Warp(root.transform.position));
            U.Set(enemy, "reachedInvestigation", false);
            U.Set(enemy, "investigationTravelClock", 0f);
            U.Set(enemy, "maxInvestigationTravel", 10f);
            U.Set(enemy, "investigationCenter", root.transform.position + Vector3.right * 5f);
            U.Set(enemy, "investigationClock", 0f);
            U.Set(enemy, "investigationDuration", 10f);
            U.Call(enemy, "UpdateInvestigating");
            Assert.IsFalse((bool)U.Get(enemy, "reachedInvestigation"),
                "An investigation still in progress must navigate toward its center.");

            U.Set(enemy, "destinationAttempts", 20);
            U.Set(enemy, "investigationStepRadius", 5f);
            U.Set(enemy, "reachedInvestigation", true);
            U.Set(enemy, "investigationCenter", root.transform.position + Vector3.right * 5f);
            U.Set(enemy, "investigationClock", 0f);
            U.Set(enemy, "investigationDuration", 10f);
            U.Set(enemy, "hasWaypoint", false);
            U.Set(enemy, "pauseUntil", 0f);
            U.Call(enemy, "UpdateInvestigating");
            Assert.IsTrue((bool)U.Get(enemy, "hasWaypoint"),
                "A reachable point on the NavMesh must become the next investigation waypoint.");

            U.Set(enemy, "investigationClock", 20f);
            U.Call(enemy, "UpdateInvestigating");
            Assert.AreEqual("Wandering", U.Get(enemy, "CurrentMode").ToString(),
                "Investigation duration expiry must return to the saved awareness mode.");
        }
        finally
        {
            if (navInstance.valid)
                navInstance.Remove();
            if (floor)
                UnityEngine.Object.DestroyImmediate(floor);
            UnityEngine.Object.Destroy(root);
        }
    }

    [UnityTest]
    public System.Collections.IEnumerator CORE05_Enemy_SearchingStopsOnTimeoutAndSearchesLastSeenPoint()
    {
        var root = new GameObject("Enemy searching timeout coverage");
        root.AddComponent<CharacterController>();
        root.AddComponent<UnityEngine.AI.NavMeshAgent>();
        Component enemy = root.AddComponent(U.GameType("ZimboEnemyMovement"));
        yield return null;

        try
        {
            object searching = Enum.Parse(
                U.GameType("ZimboEnemyMovement+AwarenessMode"), "Searching");
            U.Call(enemy, "ChangeMode", searching);
            U.Set(enemy, "reachedLastSeen", false);
            U.Set(enemy, "travelClock", 0f);
            U.Set(enemy, "maxTravelToLastSeen", 0f);
            U.Call(enemy, "UpdateSearching");
            Assert.AreEqual("Wandering", U.Get(enemy, "CurrentMode").ToString(),
                "The search should stop when travel to the last seen point times out.");

            U.Call(enemy, "ChangeMode", searching);
            U.Set(enemy, "reachedLastSeen", false);
            U.Set(enemy, "maxTravelToLastSeen", 10f);
            U.Set(enemy, "waypointArrivalDistance", 1f);
            enemy.GetType().GetProperty("LastSeenPosition")
                .GetSetMethod(true).Invoke(enemy, new object[] { root.transform.position });
            U.Call(enemy, "UpdateSearching");
            Assert.IsTrue((bool)U.Get(enemy, "reachedLastSeen"),
                "Reaching the last seen point should begin the local search.");

            U.Set(enemy, "searchDuration", 0f);
            U.Set(enemy, "searchClock", 0f);
            U.Call(enemy, "UpdateSearching");
            Assert.AreEqual("Wandering", U.Get(enemy, "CurrentMode").ToString(),
                "The search should return to wandering when its duration expires.");

            U.Call(enemy, "ChangeMode", searching);
            U.Set(enemy, "reachedLastSeen", true);
            U.Set(enemy, "searchDuration", 20f);
            U.Set(enemy, "searchClock", 0f);
            U.Set(enemy, "hasWaypoint", false);
            U.Set(enemy, "pauseUntil", Time.time + 5f);
            U.Call(enemy, "UpdateSearching");
            Assert.AreEqual("Searching", U.Get(enemy, "CurrentMode").ToString(),
                "An active pause should preserve the local search mode.");

            U.Set(enemy, "pauseUntil", 0f);
            U.Set(enemy, "hasWaypoint", true);
            U.Set(enemy, "waypoint", root.transform.position);
            U.Call(enemy, "UpdateSearching");
            Assert.IsFalse((bool)U.Get(enemy, "hasWaypoint"),
                "Reaching a search waypoint should clear it and pause before the next one.");

            U.Set(enemy, "pauseUntil", 0f);
            U.Call(enemy, "UpdateSearching");
            Assert.IsFalse((bool)U.Get(enemy, "hasWaypoint"),
                "Without a reachable NavMesh point, the search should pause and retry.");
        }
        finally
        {
            UnityEngine.Object.Destroy(root);
        }
    }

    [UnityTest]
    public System.Collections.IEnumerator CORE05_Enemy_DirectAlertUsesReportedSuspicionArea()
    {
        var root = new GameObject("Direct alert receiver coverage");
        root.AddComponent<CharacterController>();
        root.AddComponent<UnityEngine.AI.NavMeshAgent>();
        Component enemy = root.AddComponent(U.GameType("ZimboEnemyMovement"));
        yield return null;

        try
        {
            Type alertType = U.GameType("ZimboDirectAlert");
            object alert = Activator.CreateInstance(alertType);
            Vector3 senderPosition = root.transform.position + Vector3.right * 2f;
            Vector3 reportedPosition = root.transform.position + Vector3.forward * 8f;
            U.Set(alert, "senderPosition", senderPosition);
            U.Set(alert, "reportedPosition", reportedPosition);
            U.Set(alert, "radius", 1f);
            U.Call(enemy, "OnDirectAlert", alert);
            Assert.AreEqual("Wandering", U.Get(enemy, "CurrentMode").ToString(),
                "An alert outside its sender radius must be ignored.");

            U.Set(alert, "radius", 5f);
            U.Set(alert, "senderPosition", root.transform.position + Vector3.right * 8f);
            U.Call(enemy, "OnDirectAlert", alert);
            Assert.AreEqual("Wandering", U.Get(enemy, "CurrentMode").ToString(),
                "The reported point is outside the sender radius even when the receiver is near.");

            U.Set(alert, "senderPosition", root.transform.position + Vector3.right);
            U.Call(enemy, "OnDirectAlert", alert);
            Assert.AreEqual("Investigating", U.Get(enemy, "CurrentMode").ToString(),
                "A valid nearby ally alert should start investigation.");
            Assert.IsNull(U.Get(enemy, "Target"),
                "An offline alert reports a suspicion area, not a precise player target.");
            Vector3 investigationCenter = (Vector3)U.Get(enemy, "investigationCenter");
            Assert.LessOrEqual(Vector3.Distance(investigationCenter, reportedPosition), 5f,
                "The investigation should remain within the reported suspicion radius.");
        }
        finally
        {
            UnityEngine.Object.Destroy(root);
        }
    }

    [UnityTest]
    public System.Collections.IEnumerator CORE05_Enemy_DirectAlertRejectsSelfZeroRadiusAndDisabledReceiver()
    {
        var root = new GameObject("Direct alert rejection coverage");
        root.AddComponent<CharacterController>();
        root.AddComponent<UnityEngine.AI.NavMeshAgent>();
        Component enemy = root.AddComponent(U.GameType("ZimboEnemyMovement"));
        yield return null;

        try
        {
            Type alertType = U.GameType("ZimboDirectAlert");
            object alert = Activator.CreateInstance(alertType);
            U.Set(alert, "senderPosition", root.transform.position);
            U.Set(alert, "reportedPosition", root.transform.position + Vector3.forward * 3f);
            U.Set(alert, "radius", 5f);
            U.Set(alert, "sender", enemy);
            U.Call(enemy, "OnDirectAlert", alert);
            Assert.AreEqual("Wandering", U.Get(enemy, "CurrentMode").ToString(),
                "An enemy must ignore its own alert event.");

            U.Set(alert, "sender", null);
            U.Set(alert, "radius", 0f);
            U.Call(enemy, "OnDirectAlert", alert);
            Assert.AreEqual("Wandering", U.Get(enemy, "CurrentMode").ToString(),
                "An alert without a positive radius cannot start an investigation.");

            U.Set(alert, "radius", 5f);
            ((Behaviour)enemy).enabled = false;
            U.Call(enemy, "OnDirectAlert", alert);
            Assert.AreEqual("Wandering", U.Get(enemy, "CurrentMode").ToString(),
                "A disabled receiver must not process alerts.");
        }
        finally
        {
            UnityEngine.Object.Destroy(root);
        }
    }

    [UnityTest]
    public System.Collections.IEnumerator CORE05_Enemy_PackLeaderChiDuocTimKhiCoCuePlayerVaTrongTam()
    {
        GameObject seekerRoot = new GameObject("Pack seeker coverage");
        GameObject leaderRoot = new GameObject("Pack leader coverage");
        GameObject targetRoot = new GameObject("Pack player target");
        seekerRoot.AddComponent<CharacterController>();
        seekerRoot.AddComponent<UnityEngine.AI.NavMeshAgent>();
        leaderRoot.AddComponent<CharacterController>();
        leaderRoot.AddComponent<UnityEngine.AI.NavMeshAgent>();
        Component seeker = seekerRoot.AddComponent(U.GameType("ZimboEnemyMovement"));
        Component leader = leaderRoot.AddComponent(U.GameType("ZimboEnemyMovement"));
        yield return null;

        try
        {
            Transform target = targetRoot.transform;
            U.Call(seeker, "ChangeMode", Enum.Parse(
                U.GameType("ZimboEnemyMovement+AwarenessMode"), "Chasing"));
            U.Call(seeker, "UpdateChasing");
            Assert.AreEqual("Wandering", U.Get(seeker, "CurrentMode").ToString(),
                "Chasing without a valid player target must fall back to wandering.");

            U.Set(seeker, "target", target);
            U.Set(leader, "target", target);
            U.Set(seeker, "lastPlayerCueTime", Time.time);
            U.Set(seeker, "packFollowRadius", 10f);
            U.Set(seeker, "packAwarenessMemorySeconds", 10f);
            leader.GetType().GetProperty("CanSeePlayer").SetValue(leader, true, null);
            U.Call(leader, "ChangeMode", Enum.Parse(
                U.GameType("ZimboEnemyMovement+AwarenessMode"), "Chasing"));

            leaderRoot.transform.position = seekerRoot.transform.position;
            Assert.IsTrue((bool)U.Call(seeker, "TryFindPackLeader"));
            Assert.AreSame(leader, U.Get(seeker, "packLeader"));
            PropertyInfo following = seeker.GetType().GetProperty("IsFollowingPack");
            following.GetSetMethod(true).Invoke(seeker, new object[] { true });
            U.Call(seeker, "ChangeMode", Enum.Parse(
                U.GameType("ZimboEnemyMovement+AwarenessMode"), "Chasing"));
            U.Call(seeker, "UpdateChasing");
            Assert.IsTrue((bool)U.Get(seeker, "IsFollowingPack"),
                "A valid pack leader should keep this Zimbo following the pack during chase updates.");

            following.GetSetMethod(true).Invoke(seeker, new object[] { false });
            seeker.GetType().GetProperty("CanSeePlayer").SetValue(seeker, true, null);
            seeker.GetType().GetProperty("LastSeenPosition").SetValue(
                seeker, seekerRoot.transform.position, null);
            U.Call(seeker, "UpdateChasing");
            Assert.AreEqual("Chasing", U.Get(seeker, "CurrentMode").ToString(),
                "A Zimbo with direct sight that has reached stopping distance must stop without changing mode.");
            seeker.GetType().GetProperty("LastSeenPosition").SetValue(
                seeker, seekerRoot.transform.position + Vector3.right * 10f, null);
            U.Call(seeker, "UpdateChasing");
            seeker.GetType().GetProperty("CanSeePlayer").SetValue(seeker, false, null);
            U.Call(seeker, "UpdateChasing");

            U.Set(seeker, "lastPlayerCueTime", Time.time - 20f);
            Assert.IsFalse((bool)U.Call(seeker, "TryFindPackLeader"),
                "Không được biết Player chỉ nhờ đứng gần Zimbo đang đuổi.");

            U.Set(seeker, "lastPlayerCueTime", Time.time);
            leaderRoot.transform.position = seekerRoot.transform.position + Vector3.right * 20f;
            Assert.IsFalse((bool)U.Call(seeker, "TryFindPackLeader"),
                "Không được bám Leader ở ngoài phạm vi đàn.");
            following.GetSetMethod(true).Invoke(seeker, new object[] { true });
            U.Call(seeker, "ChangeMode", Enum.Parse(
                U.GameType("ZimboEnemyMovement+AwarenessMode"), "Chasing"));
            U.Call(seeker, "UpdateChasing");
            Assert.AreEqual("Investigating", U.Get(seeker, "CurrentMode").ToString(),
                "When the leader becomes unusable, a Zimbo without its own sight should investigate the last heard area.");
        }
        finally
        {
            UnityEngine.Object.Destroy(seekerRoot);
            UnityEngine.Object.Destroy(leaderRoot);
            UnityEngine.Object.Destroy(targetRoot);
        }
    }

    [Test]
    public void CORE05_CameraOcclusion_LocVatCanTheoDoCaoChieuRongRayVaMaterial()
    {
        GameObject host = new GameObject("Camera occlusion coverage");
        GameObject prop = GameObject.CreatePrimitive(PrimitiveType.Cube);
        GameObject player = null;
        Material material = null;
        try
        {
            Component occlusion = host.AddComponent(U.GameType("ZimboCameraOcclusion"));
            Renderer renderer = prop.GetComponent<Renderer>();
            prop.transform.position = new Vector3(0f, 0f, 5f);
            Ray ray = new Ray(Vector3.zero, Vector3.forward);

            Assert.IsTrue((bool)U.Call(occlusion, "CoversPlayer",
                new Bounds(Vector3.zero, new Vector3(2f, 2f, 2f)), 0f, Vector3.right));
            Assert.IsFalse((bool)U.Call(occlusion, "CoversPlayer",
                new Bounds(Vector3.zero, new Vector3(2f, 1f, 2f)), 1f, Vector3.right));
            Assert.IsFalse((bool)U.Call(occlusion, "CoversPlayer",
                new Bounds(Vector3.zero, new Vector3(0.5f, 2f, 2f)), 0f, Vector3.right));

            Assert.IsTrue((bool)U.Call(U.GameType("ZimboCameraOcclusion"),
                "StillBlocks", renderer, ray, 10f));
            Assert.IsFalse((bool)U.Call(U.GameType("ZimboCameraOcclusion"),
                "StillBlocks", renderer, ray, 0.1f));
            renderer.enabled = false;
            Assert.IsFalse((bool)U.Call(U.GameType("ZimboCameraOcclusion"),
                "StillBlocks", renderer, ray, 10f));
            renderer.enabled = true;

            renderer.sharedMaterials = Array.Empty<Material>();
            Assert.IsFalse((bool)U.Call(U.GameType("ZimboCameraOcclusion"),
                "HasLitMaterial", renderer));
            renderer.sharedMaterials = new Material[] { null };
            Assert.IsNull(U.Call(occlusion, "Begin", renderer),
                "A renderer without a Lit material cannot begin dithering.");
            U.Set(occlusion, "supported", false);
            U.Call(occlusion, "LateUpdate");
            U.Set(occlusion, "supported", true);
            Shader lit = Shader.Find("Universal Render Pipeline/Lit");
            if (lit)
            {
                material = new Material(lit);
                renderer.sharedMaterial = material;
                Assert.IsTrue((bool)U.Call(U.GameType("ZimboCameraOcclusion"),
                    "HasLitMaterial", renderer));

                Shader ditherShader = Shader.Find("Zimbo/OccluderDitherLit");
                if (ditherShader)
                {
                    U.Set(occlusion, "ditherShader", ditherShader);
                    renderer.SetPropertyBlock(null);
                    object trackedWithoutBlock = U.Call(occlusion, "Begin", renderer);
                    Assert.IsNotNull(trackedWithoutBlock);
                    U.Call(occlusion, "Restore", trackedWithoutBlock);
                    Assert.IsFalse(renderer.HasPropertyBlock());

                    renderer.SetPropertyBlock(new MaterialPropertyBlock());
                    object tracked = U.Call(occlusion, "Begin", renderer);
                    Assert.IsNotNull(tracked);
                    Material swapped = renderer.sharedMaterial;
                    Assert.AreNotSame(material, swapped);
                    U.Call(occlusion, "Restore", tracked);
                    Assert.AreSame(material, renderer.sharedMaterial);
                    Assert.IsTrue(renderer.HasPropertyBlock(),
                        "A pre-existing property block must be preserved when restoring.");

                    object trackedAgain = U.Call(occlusion, "Begin", renderer);
                    Assert.IsNotNull(trackedAgain);
                    System.Collections.IDictionary trackedMap =
                        U.Get(occlusion, "tracked") as System.Collections.IDictionary;
                    trackedMap.Add(renderer, trackedAgain);
                    U.Call(occlusion, "RestoreAll");
                    Assert.AreEqual(0, trackedMap.Count);
                    Assert.AreSame(material, renderer.sharedMaterial);

                    player = new GameObject("Camera occlusion target");
                    player.transform.position = new Vector3(0f, 0f, 10f);
                    U.Call(occlusion, "Probe", Vector3.zero, Vector3.zero, player.transform);
                    Assert.AreEqual(0, trackedMap.Count,
                        "A ray too short to probe must not track an occluder.");

                    prop.transform.position = new Vector3(0f, 0.5f, 5f);
                    prop.transform.localScale = new Vector3(3f, 2f, 0.8f);
                    prop.GetComponent<Collider>().enabled = false;
                    GameObject childColliderObject = new GameObject("Occluder child collider");
                    childColliderObject.transform.SetParent(prop.transform, false);
                    childColliderObject.AddComponent<BoxCollider>();
                    GameObject extraVisual = GameObject.CreatePrimitive(PrimitiveType.Cube);
                    extraVisual.name = "Occluder extra renderer";
                    extraVisual.transform.SetParent(prop.transform, false);
                    extraVisual.transform.localScale = Vector3.one * 0.25f;
                    extraVisual.GetComponent<Collider>().enabled = false;
                    extraVisual.GetComponent<Renderer>().sharedMaterial = material;
                    Physics.SyncTransforms();

                    U.Call(occlusion, "RestoreAll");
                    Component networkObject = prop.AddComponent(U.GameType("Unity.Netcode.NetworkObject"));
                    U.Call(occlusion, "Probe", Vector3.zero,
                        player.transform.position + Vector3.up, player.transform);
                    Assert.AreEqual(0, trackedMap.Count,
                        "Networked world objects that are not player structures must be skipped.");
                    UnityEngine.Object.DestroyImmediate(networkObject);

                    U.Call(occlusion, "Probe", Vector3.zero,
                        player.transform.position + Vector3.up, player.transform);
                    Assert.AreEqual(2, trackedMap.Count,
                        "A child collider uses its parent renderers, and all wall renderers are tracked.");
                    U.Call(occlusion, "Probe", Vector3.zero,
                        player.transform.position + Vector3.up, player.transform);
                    Assert.AreEqual(2, trackedMap.Count,
                        "A wall already tracked must not create a duplicate entry.");

                    prop.transform.position = new Vector3(50f, 0.5f, 5f);
                    Physics.SyncTransforms();
                    foreach (object trackedEntry in trackedMap.Values)
                        U.Set(trackedEntry, "lastSeen", Time.unscaledTime - 2f);
                    U.Call(occlusion, "Probe", Vector3.zero,
                        player.transform.position + Vector3.up, player.transform);
                    foreach (object trackedEntry in trackedMap.Values)
                        Assert.IsFalse((bool)U.Get(trackedEntry, "wanted"),
                            "An occluder that left the ray should expire after its hold time.");
                    U.Call(occlusion, "Animate");
                    Assert.AreEqual(0, trackedMap.Count);
                    Assert.AreSame(material, renderer.sharedMaterial);

                    Type trackedType = U.GameType("ZimboCameraOcclusion+Tracked");
                    object staleTracked = Activator.CreateInstance(trackedType, true);
                    U.Set(staleTracked, "renderer", null);
                    trackedMap.Add(renderer, staleTracked);
                    U.Call(occlusion, "Probe", Vector3.zero, Vector3.zero, player.transform);
                    U.Call(occlusion, "Animate");
                    Assert.AreEqual(0, trackedMap.Count,
                        "Destroyed renderers are removed from the tracked set.");

                    int originalMaxRenderers = (int)U.Get(occlusion, "maxRenderers");
                    U.Set(occlusion, "maxRenderers", 0);
                    prop.transform.position = new Vector3(0f, 0.5f, 5f);
                    Physics.SyncTransforms();
                    U.Call(occlusion, "Probe", Vector3.zero,
                        player.transform.position + Vector3.up, player.transform);
                    Assert.AreEqual(0, trackedMap.Count,
                        "A zero renderer cap prevents tracked occluder creation.");
                    U.Set(occlusion, "maxRenderers", originalMaxRenderers);

                    prop.transform.position = new Vector3(50f, 0.5f, 5f);
                    Physics.SyncTransforms();
                    Texture2D spriteTexture = new Texture2D(20, 20);
                    Sprite sprite = Sprite.Create(spriteTexture,
                        new Rect(0f, 0f, 20f, 20f), new Vector2(0.5f, 0.5f), 10f);
                    GameObject spriteObject = new GameObject("Sprite occluder");
                    try
                    {
                        spriteObject.transform.position = new Vector3(0.9f, 0.5f, 5f);
                        SpriteRenderer spriteRenderer = spriteObject.AddComponent<SpriteRenderer>();
                        spriteRenderer.sprite = sprite;
                        spriteRenderer.sharedMaterial = material;
                        BoxCollider spriteCollider = spriteObject.AddComponent<BoxCollider>();
                        spriteCollider.size = new Vector3(0.1f, 1f, 0.1f);
                        Physics.SyncTransforms();
                        U.Call(occlusion, "Probe", Vector3.zero,
                            player.transform.position + Vector3.up, player.transform);
                        Assert.IsTrue(trackedMap.Contains(spriteRenderer),
                            "A SpriteRenderer whose collider misses the narrow ray is found by the overlap probe.");
                        U.Call(occlusion, "RestoreAll");
                    }
                    finally
                    {
                        UnityEngine.Object.DestroyImmediate(spriteObject);
                        UnityEngine.Object.DestroyImmediate(sprite);
                        UnityEngine.Object.DestroyImmediate(spriteTexture);
                    }
                }
            }

            Type comparerType = U.GameType("ZimboCameraOcclusion+HitDistanceComparer");
            object comparer = U.Get(comparerType, "Instance");
            RaycastHit near = default;
            RaycastHit far = default;
            near.distance = 2f;
            far.distance = 5f;
            Assert.Less((int)U.Call(comparer, "Compare", near, far), 0);
            Assert.Greater((int)U.Call(comparer, "Compare", far, near), 0);
            Assert.AreEqual(0, U.Call(comparer, "Compare", near, near));
        }
        finally
        {
            if (material) UnityEngine.Object.DestroyImmediate(material);
            if (player) UnityEngine.Object.DestroyImmediate(player);
            UnityEngine.Object.DestroyImmediate(prop);
            UnityEngine.Object.DestroyImmediate(host);
        }
    }

    [Test]
    public void CORE05_InteractionTargeting_ScoresRangeAndIgnoresNonBlockingColliders()
    {
        Type targeting = U.GameType("ZimboInteractionTargeting");
        GameObject player = new GameObject("Interaction targeting player");
        GameObject target = new GameObject("Interaction targeting target");
        GameObject wall = GameObject.CreatePrimitive(PrimitiveType.Cube);
        GameObject playerChild = null;
        Component wallNetworkObject = null;
        try
        {
            target.transform.position = new Vector3(0f, 0f, 5f);
            wall.transform.position = new Vector3(0f, 0.75f, 2.5f);
            wall.transform.localScale = new Vector3(2f, 2f, 0.2f);
            Physics.SyncTransforms();

            Assert.IsTrue((bool)U.Call(targeting, "IsBlocked", Vector3.zero,
                target.transform.position, player.transform, target.transform));

            Collider wallCollider = wall.GetComponent<Collider>();
            wallCollider.isTrigger = true;
            Physics.SyncTransforms();
            Assert.IsFalse((bool)U.Call(targeting, "IsBlocked", Vector3.zero,
                target.transform.position, player.transform, target.transform),
                "Trigger volumes do not block interactions.");

            wallCollider.isTrigger = false;
            wallNetworkObject = wall.AddComponent(U.GameType("Unity.Netcode.NetworkObject"));
            Physics.SyncTransforms();
            Assert.IsFalse((bool)U.Call(targeting, "IsBlocked", Vector3.zero,
                target.transform.position, player.transform, target.transform),
                "A networked enemy or player does not block the interaction ray.");
            UnityEngine.Object.DestroyImmediate(wallNetworkObject);
            wallNetworkObject = null;

            wallCollider.enabled = false;
            playerChild = GameObject.CreatePrimitive(PrimitiveType.Cube);
            playerChild.name = "Player child collider on interaction ray";
            playerChild.transform.SetParent(player.transform, false);
            playerChild.transform.position = new Vector3(0f, 0.75f, 2.5f);
            playerChild.transform.localScale = new Vector3(2f, 2f, 0.2f);
            Physics.SyncTransforms();
            Assert.IsFalse((bool)U.Call(targeting, "IsBlocked", Vector3.zero,
                target.transform.position, player.transform, target.transform),
                "Colliders attached to the player are ignored.");

            UnityEngine.Object.DestroyImmediate(playerChild);
            playerChild = null;
            Collider targetCollider = target.AddComponent<BoxCollider>();
            target.transform.localScale = new Vector3(1f, 2f, 1f);
            Physics.SyncTransforms();
            Assert.IsFalse((bool)U.Call(targeting, "IsBlocked", Vector3.zero,
                target.transform.position, player.transform, target.transform),
                "The target's own collider is ignored.");

            Type targetType = U.GameType("ZimboInteractionTargeting+Target");
            Type kindType = U.GameType("ZimboInteractionTargeting+Kind");
            MethodInfo consider = targeting.GetMethod("Consider",
                BindingFlags.NonPublic | BindingFlags.Static);
            object[] args = {
                Activator.CreateInstance(targetType), float.MaxValue,
                Enum.Parse(kindType, "Item"), target, Vector3.forward * 2f,
                -1, 1f, Vector3.zero, Vector3.forward, false, Vector3.zero,
                player.transform, target.transform, false
            };
            consider.Invoke(null, args);
            Assert.AreEqual("None", U.Get(args[0], "kind").ToString(),
                "Out-of-range targets are rejected unless already validated in range.");

            args[1] = float.MaxValue;
            args[6] = 3f;
            consider.Invoke(null, args);
            Assert.AreEqual("Item", U.Get(args[0], "kind").ToString());
            Assert.AreSame(target, U.Get(args[0], "obj"));
            Assert.Less((float)args[1], float.MaxValue);

            args[0] = Activator.CreateInstance(targetType);
            args[1] = -1f;
            consider.Invoke(null, args);
            Assert.AreEqual("None", U.Get(args[0], "kind").ToString(),
                "A candidate that already scores worse is rejected before its blocker test.");

            args[1] = float.MaxValue;
            args[5] = 7;
            args[6] = 1f;
            args[13] = true;
            consider.Invoke(null, args);
            Assert.AreEqual(7, U.Get(args[0], "gateId"),
                "A server-validated nearby target may be scored beyond its nominal radius.");

            object noPickup = U.Call(targeting, "Compute", (object)null);
            Assert.AreEqual("None", U.Get(noPickup, "kind").ToString());

            args[0] = Activator.CreateInstance(targetType);
            args[1] = float.MaxValue;
            args[4] = Vector3.forward * 2f;
            args[5] = -1;
            args[6] = 3f;
            args[9] = true;
            args[10] = Vector3.forward * 2f;
            args[13] = false;
            consider.Invoke(null, args);
            Assert.AreEqual("Item", U.Get(args[0], "kind").ToString(),
                "A cursor positioned on a valid target improves its score.");

            wall.transform.position = new Vector3(0f, 0.75f, 1f);
            wallCollider.enabled = true;
            Physics.SyncTransforms();
            args[0] = Activator.CreateInstance(targetType);
            args[1] = 2f;
            args[9] = false;
            args[13] = false;
            consider.Invoke(null, args);
            Assert.AreEqual("None", U.Get(args[0], "kind").ToString(),
                "A blocker penalty can make a candidate lose to the existing best score.");
            Assert.AreEqual(2f, (float)args[1]);
        }
        finally
        {
            if (wallNetworkObject)
                UnityEngine.Object.DestroyImmediate(wallNetworkObject);
            if (playerChild)
                UnityEngine.Object.DestroyImmediate(playerChild);
            UnityEngine.Object.DestroyImmediate(wall);
            UnityEngine.Object.DestroyImmediate(target);
            UnityEngine.Object.DestroyImmediate(player);
        }
    }

    [Test]
    public void CORE05_WeaponVisualDirection_TransitionsAttackAndReloadStates()
    {
        Type weaponType = U.GameType("WeaponData");
        Type weaponKind = U.GameType("WeaponType");
        Type animationType = U.GameType("WeaponAnimationType");
        Type animationClass = U.GameType("WeaponAnimation");
        Type directionClass = U.GameType("WeaponDirectionVisual");
        GameObject player = new GameObject("Weapon visual state player");
        player.SetActive(false);
        player.AddComponent<CharacterController>();
        Component movement = player.AddComponent(U.GameType("ZimboPlayerMovement"));
        GameObject weaponRoot = new GameObject("Weapon visual state view");
        weaponRoot.transform.SetParent(player.transform, false);
        weaponRoot.AddComponent<SpriteRenderer>();
        Component visual = weaponRoot.AddComponent(U.GameType("WeaponVisualDirection"));
        ScriptableObject visualData = ScriptableObject.CreateInstance(U.GameType("WeaponVisualData"));
        ScriptableObject rifle = ScriptableObject.CreateInstance(weaponType);
        ScriptableObject shotgun = ScriptableObject.CreateInstance(weaponType);
        ScriptableObject melee = ScriptableObject.CreateInstance(weaponType);
        Texture2D texture = new Texture2D(2, 2);
        Sprite sprite = Sprite.Create(texture, new Rect(0, 0, 2, 2), new Vector2(0.5f, 0.5f));
        try
        {
            U.Set(visual, "playerMovement", movement);
            U.Set(rifle, "weaponName", "Visual test rifle");
            U.Set(rifle, "weaponType", Enum.Parse(weaponKind, "Rifle"));
            U.Set(shotgun, "weaponType", Enum.Parse(weaponKind, "Shotgun"));
            U.Set(melee, "weaponType", Enum.Parse(weaponKind, "Melee"));
            foreach (ScriptableObject weapon in new[] { rifle, shotgun, melee })
                U.Set(weapon, "visualData", visualData);

            object down = U.Get(visualData, "down");
            Array animations = Array.CreateInstance(animationClass, 4);
            string[] types = { "Shoot", "Attack", "Reload", "Reload1" };
            for (int i = 0; i < types.Length; i++)
            {
                object animation = Activator.CreateInstance(animationClass);
                U.Set(animation, "type", Enum.Parse(animationType, types[i]));
                U.Set(animation, "frames", new[] { sprite, sprite });
                U.Set(animation, "framesPerSecond", 10f);
                animations.SetValue(animation, i);
            }
            U.Set(down, "animations", animations);

            player.SetActive(true);
            U.Call(visual, "EquipWeapon", rifle);
            Assert.AreEqual(0.2f,
                (float)U.Call(visual, "GetAnimationDuration", Enum.Parse(animationType, "Reload")),
                0.001f);
            Assert.IsTrue((bool)U.Call(visual, "TryPlayShootAnimation"));
            Assert.IsTrue((bool)U.Get(visual, "IsShootAnimationPlaying"));
            Assert.IsFalse((bool)U.Call(visual, "TryPlayAttackAnimation"),
                "Fire-rate cooldown prevents a second animation from starting immediately.");
            U.Call(visual, "BeginReloadAnimation", 0f);
            Assert.IsFalse((bool)U.Get(visual, "IsShootAnimationPlaying"));
            Assert.IsTrue((bool)U.Get(visual, "IsReloadAnimationPlaying"));
            Assert.AreEqual(0.01f, U.Get(visual, "reloadDuration"));

            U.Call(visual, "BeginShotgunStage", Enum.Parse(animationType, "Reload1"), 0.4f);
            Assert.IsFalse((bool)U.Get(visual, "shotgunStagePlaying"),
                "A rifle must reject a shotgun reload stage.");
            U.Call(visual, "StopReloadAnimation");
            U.Call(visual, "EquipWeapon", shotgun);
            U.Call(visual, "BeginShotgunStage", Enum.Parse(animationType, "Reload1"), 0.4f);
            Assert.IsTrue((bool)U.Get(visual, "IsReloadAnimationPlaying"));
            Assert.IsTrue((bool)U.Get(visual, "shotgunStagePlaying"));
            U.Call(visual, "StopReloadAnimation");
            U.Call(visual, "EquipWeapon", melee);
            U.Call(visual, "BeginReloadAnimation", 0.5f);
            Assert.IsFalse((bool)U.Get(visual, "IsReloadAnimationPlaying"),
                "Melee weapons have no reload animation.");
            U.Call(visual, "UnequipWeapon");
            Assert.IsNull(U.Get(visual, "EquippedWeapon"));
            Assert.IsFalse((bool)U.Get(visual, "SupportsMuzzlePoint"));
        }
        finally
        {
            UnityEngine.Object.DestroyImmediate(player);
            UnityEngine.Object.DestroyImmediate(rifle);
            UnityEngine.Object.DestroyImmediate(shotgun);
            UnityEngine.Object.DestroyImmediate(melee);
            UnityEngine.Object.DestroyImmediate(visualData);
            UnityEngine.Object.DestroyImmediate(sprite);
            UnityEngine.Object.DestroyImmediate(texture);
        }
    }

    [Test]
    public void CORE05_WeaponVisualDirection_CoversPosesBarrelAndMuzzleEditing()
    {
        Type movementType = U.GameType("ZimboPlayerMovement");
        Type visualType = U.GameType("WeaponVisualDirection");
        Type weaponType = U.GameType("WeaponData");
        Type visualDataType = U.GameType("WeaponVisualData");
        Type animationType = U.GameType("WeaponAnimationType");
        Type animationClass = U.GameType("WeaponAnimation");
        Type weaponKind = U.GameType("WeaponType");
        GameObject player = new GameObject("Weapon pose coverage player");
        player.SetActive(false);
        player.AddComponent<CharacterController>();
        Component movement = player.AddComponent(movementType);
        GameObject weaponRoot = new GameObject("Weapon pose coverage view");
        weaponRoot.transform.SetParent(player.transform, false);
        SpriteRenderer renderer = weaponRoot.AddComponent<SpriteRenderer>();
        Component visual = weaponRoot.AddComponent(visualType);
        ScriptableObject rifle = ScriptableObject.CreateInstance(weaponType);
        ScriptableObject visualData = ScriptableObject.CreateInstance(visualDataType);
        Texture2D texture = new Texture2D(2, 2);
        Sprite sprite = Sprite.Create(texture, new Rect(0, 0, 2, 2), Vector2.one * 0.5f);
        try
        {
            U.Set(visual, "playerMovement", movement);
            U.Set(movement, "<FacingDirection>k__BackingField", "Right");
            U.Set(rifle, "weaponType", Enum.Parse(weaponKind, "Rifle"));
            U.Set(rifle, "visualData", visualData);
            player.SetActive(true);
            U.Call(visual, "EquipWeapon", rifle);

            object downVisual = U.Get(visualData, "down");
            object reloadAnimation = Activator.CreateInstance(animationClass);
            U.Set(reloadAnimation, "type", Enum.Parse(animationType, "Reload"));
            U.Set(reloadAnimation, "frames", new[] { sprite, sprite });
            U.Set(reloadAnimation, "framesPerSecond", 10f);
            Array reloadAnimations = Array.CreateInstance(animationClass, 1);
            reloadAnimations.SetValue(reloadAnimation, 0);
            U.Set(downVisual, "animations", reloadAnimations);
            U.Set(downVisual, "idleRun", new[] { sprite });

            U.Call(visual, "BeginReloadAnimation", 2f);
            U.Set(visual, "reloadStartedAt", Time.time - 0.5f);
            Assert.IsTrue((bool)U.Call(visual, "TryUpdateReloadSprite", downVisual));
            Assert.AreSame(sprite, renderer.sprite);
            U.Call(visual, "StopReloadAnimation");
            Assert.IsFalse((bool)U.Call(visual, "TryUpdateReloadSprite", downVisual));
            U.Set(downVisual, "animations", Array.CreateInstance(animationClass, 0));
            U.Call(visual, "BeginReloadAnimation", 1f);
            Assert.IsFalse((bool)U.Call(visual, "TryUpdateReloadSprite", downVisual),
                "Missing reload frames leave the current sprite untouched.");
            U.Set(downVisual, "idleRun", Array.Empty<Sprite>());
            U.Call(visual, "UpdateWeaponSprite", downVisual);
            Assert.IsNull(renderer.sprite);
            U.Set(downVisual, "idleRun", new[] { sprite });
            U.Call(visual, "StopReloadAnimation");
            U.Call(visual, "UpdateWeaponSprite", downVisual);
            Assert.AreSame(sprite, renderer.sprite);
            U.Call(visual, "LateUpdate");
            Assert.IsTrue(renderer.enabled);

            MethodInfo getPose = U.FindMethod(visualType, "GetDefaultPose", 3);
            object[] pose = { "Up", Vector3.zero, 0f };
            getPose.Invoke(visual, pose);
            Assert.AreEqual(new Vector3(0f, 0.4f, 0.7f), pose[1]);
            Assert.AreEqual(-75f, pose[2]);
            pose[0] = "Left";
            getPose.Invoke(visual, pose);
            Assert.AreEqual(new Vector3(-0.3f, 0.4f, -0.3f), pose[1]);
            Assert.AreEqual(75f, pose[2]);
            pose[0] = "Right";
            getPose.Invoke(visual, pose);
            Assert.AreEqual(new Vector3(0.3f, 0.4f, -0.3f), pose[1]);
            pose[0] = "Down";
            getPose.Invoke(visual, pose);
            Assert.AreEqual(new Vector3(0f, 0.4f, -0.7f), pose[1]);

            U.Set(rifle, "useCustomWeaponPositions", true);
            U.Set(rifle, "rightPosition", new Vector3(2f, 3f, 4f));
            U.Set(rifle, "useCustomWeaponRotationX", true);
            U.Set(rifle, "rightRotationX", 23f);
            pose[0] = "Right";
            getPose.Invoke(visual, pose);
            Assert.AreEqual(new Vector3(2f, 3f, 4f), pose[1]);
            Assert.AreEqual(23f, pose[2]);

            MethodInfo getAxis = U.FindMethod(visualType, "GetBarrelAxis", 1);
            Assert.AreEqual(Vector3.up, getAxis.Invoke(null, new object[] { "Up" }));
            Assert.AreEqual(Vector3.down, getAxis.Invoke(null, new object[] { "Down" }));
            Assert.AreEqual(Vector3.left, getAxis.Invoke(null, new object[] { "Left" }));
            Assert.AreEqual(Vector3.right, getAxis.Invoke(null, new object[] { "Right" }));
            Assert.AreEqual(Vector3.down, getAxis.Invoke(null, new object[] { "Other" }));

            U.Set(movement, "<AimDirectionWorldXZ>k__BackingField", Vector3.zero);
            U.Call(visual, "UpdateWeaponTransform", "Up");
            Assert.AreEqual(-1f, U.Get(visual, "CurrentBarrelAimError"));
            weaponRoot.transform.rotation = Quaternion.Euler(0f, 90f, 0f);
            Vector3 worldBarrel = (Vector3)U.Call(visual, "GetWorldBarrelDirection", "Right");
            Assert.AreEqual(0f, worldBarrel.y, 0.0001f);
            Assert.AreEqual(1f, worldBarrel.magnitude, 0.0001f);

            Transform muzzle = U.Get(visual, "MuzzlePoint") as Transform;
            Assert.IsNotNull(muzzle, "Awake creates the muzzle point when prefab data omits one.");
            Assert.IsTrue((bool)U.Call(visual, "BeginPoseEditing"));
            U.Call(visual, "SetPoseEditingValues", new Vector3(5f, 6f, 7f), 31f);
            U.Call(visual, "SetPoseEditingMuzzlePosition", new Vector3(8f, 9f, 10f));
            Assert.AreEqual(new Vector3(5f, 6f, 7f), U.Get(visual, "PoseEditingPosition"));
            Assert.AreEqual(new Vector3(8f, 9f, 10f), muzzle.localPosition);
            U.Call(visual, "ReloadPoseEditingFromData");
            Assert.AreEqual(new Vector3(2f, 3f, 4f), U.Get(visual, "PoseEditingPosition"));
            Assert.AreEqual(Vector3.zero, muzzle.localPosition,
                "Reloading a pose uses the saved muzzle position or its zero fallback.");
            U.Call(visual, "EndPoseEditing");
            Assert.IsFalse((bool)U.Get(visual, "IsPoseEditing"));
            Assert.IsTrue(((Behaviour)movement).enabled,
                "Ending pose editing restores the player's prior enabled state.");

            MethodInfo getSavedMuzzle = U.FindMethod(visualType, "GetSavedMuzzlePosition", 1);
            Assert.AreEqual(Vector3.zero, getSavedMuzzle.Invoke(visual, new object[] { "Up" }));
            U.Call(visual, "UpdateMuzzlePoint", "Up");
            Assert.IsTrue(muzzle.gameObject.activeSelf);
            U.Call(visual, "SetMuzzleDatabase", (object)null);
            Assert.IsTrue(muzzle.gameObject.activeSelf);

            GameObject body = new GameObject("Weapon sorting body");
            try
            {
                U.Set(visual, "bodyRenderer", body.AddComponent<SpriteRenderer>());
                renderer.sortingOrder = 10;
                U.Call(visual, "UpdateSorting", "Up");
                Assert.AreEqual(0, renderer.sortingOrder);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(body);
            }
        }
        finally
        {
            UnityEngine.Object.DestroyImmediate(player);
            UnityEngine.Object.DestroyImmediate(rifle);
            UnityEngine.Object.DestroyImmediate(visualData);
            UnityEngine.Object.DestroyImmediate(sprite);
            UnityEngine.Object.DestroyImmediate(texture);
        }
    }

    [Test]
    public void CORE05_MainMenu_FormatsWorldNamesAndTogglesOfflineOnlineState()
    {
        Type menuType = U.GameType("ZimboMainMenu");
        Type worldInfoType = U.GameType("ZimboWorldInfo");
        Type settingsType = U.GameType("ZimboPlayerSettings");
        GameObject root = new GameObject("Main menu pure workflow coverage");
        root.SetActive(false);
        GameObject toggleObject = new GameObject("Online toggle", typeof(RectTransform), typeof(Image), typeof(Button));
        GameObject labelObject = new GameObject("Toggle label", typeof(RectTransform));
        GameObject statusObject = new GameObject("World status", typeof(RectTransform));
        GameObject nameObject = new GameObject("Player name", typeof(RectTransform));
        labelObject.transform.SetParent(toggleObject.transform, false);
        Component label = labelObject.AddComponent(U.GameType("TMPro.TextMeshPro"));
        Component status = statusObject.AddComponent(U.GameType("TMPro.TextMeshPro"));
        Component playerName = nameObject.AddComponent(U.GameType("TMPro.TextMeshPro"));
        Component menu = root.AddComponent(menuType);
        object world = Activator.CreateInstance(worldInfoType);
        object oldOnline = U.Get(settingsType, "AllowOnline");
        object oldName = U.Get(settingsType, "PlayerName");
        try
        {
            Assert.AreEqual(DateTime.MinValue, U.Call(menuType, "ParseUtc", "not-a-date"));
            Assert.AreEqual(DateTime.MinValue, U.Call(menuType, "ParseUtc", ""));
            DateTime parsed = (DateTime)U.Call(menuType, "ParseUtc", "2024-03-01T12:30:00Z");
            Assert.AreEqual(DateTimeKind.Utc, parsed.Kind);
            Assert.AreEqual("World", U.Call(menuType, "DisplayName", world));
            U.Set(world, "worldName", "<Unsafe World>");
            U.Set(world, "lastSavedUtc", "invalid");
            string line = (string)U.Call(menu, "FormatWorldLine", world);
            StringAssert.Contains("(Unsafe World)", line,
                "Angle brackets in a world name must not be interpreted as rich text.");
            StringAssert.Contains("Last played: never", line);
            U.Set(world, "lastSavedUtc", "2024-03-01T12:30:00Z");
            StringAssert.Contains("Last played:", (string)U.Call(menu, "FormatWorldLine", world));

            U.Set(menu, "onlineToggleButton", toggleObject.GetComponent<Button>());
            U.Set(menu, "worldStatusText", status);
            U.Set(menu, "playerNameText", playerName);
            PropertyInfo online = settingsType.GetProperty("AllowOnline");
            online.GetSetMethod(true).Invoke(null, new object[] { false });
            U.Call(menu, "RefreshOnlineToggle");
            Assert.AreEqual("World Mode: Offline", U.Get(label, "text"));
            U.Call(menu, "OnOnlineToggleClicked");
            Assert.IsTrue((bool)U.Get(settingsType, "AllowOnline"));
            Assert.AreEqual("World Mode: Online", U.Get(label, "text"));
            Assert.AreEqual("Friends anywhere can join with your invite code.", U.Get(status, "text"));
            U.Call(menu, "OnOnlineToggleClicked");
            Assert.IsFalse((bool)U.Get(settingsType, "AllowOnline"));
            Assert.AreEqual("Only you can join this world.", U.Get(status, "text"));

            U.Call(menu, "RefreshPlayerName");
            Assert.AreEqual("Player: " + U.Get(settingsType, "PlayerName"), U.Get(playerName, "text"));
        }
        finally
        {
            settingsType.GetProperty("AllowOnline").GetSetMethod(true).Invoke(null, new object[] { oldOnline });
            U.Call(settingsType, "TrySetPlayerName", oldName);
            UnityEngine.Object.DestroyImmediate(root);
            UnityEngine.Object.DestroyImmediate(toggleObject);
            UnityEngine.Object.DestroyImmediate(statusObject);
            UnityEngine.Object.DestroyImmediate(nameObject);
        }
    }

    [Test]
    public void CORE05_MainMenu_SwitchesBetweenSettingsOnlineAndTitleScreens()
    {
        Type menuType = U.GameType("ZimboMainMenu");
        Component menu = UnityEngine.Object.FindObjectOfType(menuType) as Component;
        Assert.IsNotNull(menu, "PlayMode tests begin on the application's main menu scene.");

        GameObject title = U.Get(menu, "titleScreen") as GameObject;
        GameObject worlds = U.Get(menu, "worldsScreen") as GameObject;
        GameObject multiplayer = U.Get(menu, "multiplayerScreen") as GameObject;
        GameObject settings = U.Get(menu, "settingsScreen") as GameObject;
        Component worldEmptyText = U.Get(menu, "worldEmptyText") as Component;
        Component playWorldButton = U.Get(menu, "playWorldButton") as Component;
        Component deleteWorldButton = U.Get(menu, "deleteWorldButton") as Component;
        Component onlineStatus = U.Get(menu, "multiplayerStatusText") as Component;
        Component settingsStatus = U.Get(menu, "settingsStatusText") as Component;
        Component playerName = U.Get(menu, "playerNameField") as Component;
        Component playerNameLabel = U.Get(menu, "playerNameText") as Component;
        Assert.IsNotNull(title);
        Assert.IsNotNull(worlds);
        Assert.IsNotNull(multiplayer);
        Assert.IsNotNull(settings);
        Assert.IsNotNull(worldEmptyText);
        Assert.IsNotNull(playWorldButton);
        Assert.IsNotNull(deleteWorldButton);
        Assert.IsNotNull(onlineStatus);
        Assert.IsNotNull(settingsStatus);
        Assert.IsNotNull(playerName);
        Assert.IsNotNull(playerNameLabel);

        onlineStatus.GetType().GetProperty("text").SetValue(onlineStatus, "stale online status");
        settingsStatus.GetType().GetProperty("text").SetValue(settingsStatus, "stale settings status");

        U.Call(menu, "ShowScreen", worlds);
        Assert.IsTrue(worlds.activeSelf);
        System.Collections.IList savedWorlds = U.Get(menu, "worlds") as System.Collections.IList;
        Assert.IsNotNull(savedWorlds);
        Assert.AreEqual(savedWorlds.Count == 0, (bool)U.Get(worldEmptyText.gameObject, "activeSelf"));
        Assert.AreEqual(savedWorlds.Count > 0, (bool)U.Get(playWorldButton, "interactable"));
        Assert.AreEqual(savedWorlds.Count > 0, (bool)U.Get(deleteWorldButton, "interactable"));

        if (savedWorlds.Count > 0)
        {
            string firstWorldId = (string)U.Get(savedWorlds[0], "worldId");
            U.Set(menu, "lastClickedWorldId", "previous-world-click");
            U.Set(menu, "lastClickTime", Time.unscaledTime);
            U.Call(menu, "OnWorldItemClicked", firstWorldId);
            Assert.AreEqual(firstWorldId, U.Get(menu, "selectedWorldId"));
            Assert.IsTrue((bool)U.Get(playWorldButton, "interactable"));
        }

        U.Call(menu, "ShowScreen", multiplayer);
        Assert.IsTrue(multiplayer.activeSelf);
        Assert.IsFalse(settings.activeSelf);
        Assert.AreEqual(string.Empty, U.Get(onlineStatus, "text"));

        U.Call(menu, "ShowScreen", settings);
        Assert.IsTrue(settings.activeSelf);
        Assert.IsFalse(multiplayer.activeSelf);
        Assert.AreEqual(string.Empty, U.Get(settingsStatus, "text"));

        U.Call(menu, "ShowScreen", title);
        Assert.IsTrue(title.activeSelf);
        Assert.IsFalse(settings.activeSelf);
        StringAssert.StartsWith("Player: ", U.Get(playerNameLabel, "text") as string);

        Type settingsType = U.GameType("ZimboPlayerSettings");
        string originalName = (string)U.Get(settingsType, "PlayerName");
        try
        {
            U.Call(menu, "ShowScreen", settings);
            U.Call(menu, "OnPlayerNameEdited", "Coverage Player!");
            Assert.AreEqual("Coverage_Player", U.Get(playerName, "text"),
                "Invalid characters are removed and spaces become underscores as the name is typed.");

            playerName.GetType().GetProperty("text").SetValue(playerName, "ab");
            U.Call(menu, "OnSettingsBackClicked");
            Assert.IsTrue(settings.activeSelf, "An invalid name must keep Settings open.");
            Assert.IsFalse(string.IsNullOrEmpty(U.Get(settingsStatus, "text") as string));

            playerName.GetType().GetProperty("text").SetValue(playerName, "Coverage_User");
            U.Call(menu, "OnPlayerNameEdited", "Coverage_User");
            U.Call(menu, "OnSettingsBackClicked");
            Assert.IsTrue(title.activeSelf, "A valid name should save and return to the title screen.");
            Assert.AreEqual("Coverage_User", U.Get(settingsType, "PlayerName"));
        }
        finally
        {
            U.Call(settingsType, "TrySetPlayerName", originalName);
            playerName.GetType().GetProperty("text").SetValue(playerName, originalName);
            U.Call(menu, "RefreshPlayerName");
        }
    }

    [Test]
    public void CORE05_OnlineItemPickup_UnspawnedGuardsAndPublishesEachResult()
    {
        Type pickupType = U.GameType("ZimboOnlineItemPickup");
        Type resultType = U.GameType("ZimboOnlineItemPickup+PickupResult");
        GameObject player = new GameObject("Unspawned item pickup coverage");
        GameObject itemRoot = new GameObject("Unavailable pickup candidate");
        player.SetActive(false);
        itemRoot.SetActive(false);
        Component pickup = player.AddComponent(pickupType);
        Component item = itemRoot.AddComponent(U.GameType("ZimboWorldItem"));
        EventInfo completed = pickupType.GetEvent("PickupCompleted");
        ParameterInfo[] eventParameters = completed.EventHandlerType.GetMethod("Invoke").GetParameters();
        var resultParameter = System.Linq.Expressions.Expression.Parameter(eventParameters[0].ParameterType, "result");
        var amountParameter = System.Linq.Expressions.Expression.Parameter(eventParameters[1].ParameterType, "amount");
        MethodInfo capture = typeof(ZimboCore05GddTests).GetMethod(
            nameof(CapturePickupResult), BindingFlags.Static | BindingFlags.NonPublic);
        Delegate handler = System.Linq.Expressions.Expression.Lambda(
            completed.EventHandlerType,
            System.Linq.Expressions.Expression.Call(capture,
                System.Linq.Expressions.Expression.Convert(resultParameter, typeof(object)), amountParameter),
            resultParameter, amountParameter).Compile();
        int originalAmount = lastPickupAmount;
        object originalResult = lastPickupResult;
        try
        {
            U.Call(pickup, "ResolveReferences");
            Assert.IsNotNull(U.Get(pickup, "inventory"));
            Assert.AreEqual(2f, U.Get(pickup, "PickupRadius"));
            Assert.IsFalse((bool)U.Call(pickup, "CanSendPickupRequest"));

            IList nearby = U.Get(pickup, "nearbyItems") as IList;
            nearby.Add(item);
            U.Call(pickup, "RefreshNearbyItems");
            Assert.AreEqual(0, nearby.Count,
                "An unspawned player cannot publish stale nearby item candidates.");
            U.Call(pickup, "RequestPickupNearest");
            U.Call(pickup, "RequestPickupItem", item);

            U.Set(pickup, "pickupRadius", -1f);
            U.Set(pickup, "pickupCooldown", 0f);
            U.Call(pickup, "OnValidate");
            Assert.AreEqual(0.1f, U.Get(pickup, "pickupRadius"));
            Assert.AreEqual(0.01f, U.Get(pickup, "pickupCooldown"));

            U.Set(pickup, "logPickup", false);
            completed.AddEventHandler(pickup, handler);
            foreach (object result in Enum.GetValues(resultType))
            {
                U.Call(pickup, "PublishResult", result, 7);
                Assert.AreEqual(result, lastPickupResult);
                Assert.AreEqual(7, lastPickupAmount);
            }

            nearby.Add(item);
            U.Call(pickup, "OnNetworkDespawn");
            Assert.AreEqual(0, nearby.Count);
            completed.RemoveEventHandler(pickup, handler);
        }
        finally
        {
            completed.RemoveEventHandler(pickup, handler);
            lastPickupResult = originalResult;
            lastPickupAmount = originalAmount;
            UnityEngine.Object.DestroyImmediate(player);
            UnityEngine.Object.DestroyImmediate(itemRoot);
        }
    }

    [UnityTest]
    public System.Collections.IEnumerator CORE05_OnlineItemPickup_ServerValidatesRangeAndCollectsWorldItems()
    {
        yield return U.LoadWorldTime();
        GameObject player = U.LocalPlayerGameObject();
        Component pickup = player.GetComponent(U.GameType("ZimboOnlineItemPickup"));
        Component inventory = player.GetComponent(U.GameType("ZimboOnlineInventory"));
        Component store = U.Get(U.GameType("ZimboOnlineWorldItemStore"), "Instance") as Component;
        Assert.IsNotNull(pickup);
        Assert.IsNotNull(inventory);
        Assert.IsNotNull(store);
        for (int frame = 0; frame < 120 && !(bool)U.Get(inventory, "IsPersistenceReady"); frame++)
            yield return null;
        Assert.IsTrue((bool)U.Get(inventory, "IsPersistenceReady"));

        Component prefab = U.Get(store, "WorldItemPrefab") as Component;
        Assert.IsNotNull(prefab);
        int originalWood = (int)U.Call(inventory, "CountItem", "material.wood");
        Vector3 origin = player.transform.position;
        object originalResult = lastPickupResult;
        int originalResultAmount = lastPickupAmount;
        Type pickupType = pickup.GetType();
        EventInfo completed = pickupType.GetEvent("PickupCompleted");
        ParameterInfo[] eventParameters = completed.EventHandlerType.GetMethod("Invoke").GetParameters();
        var resultParameter = System.Linq.Expressions.Expression.Parameter(eventParameters[0].ParameterType, "result");
        var amountParameter = System.Linq.Expressions.Expression.Parameter(eventParameters[1].ParameterType, "amount");
        MethodInfo capture = typeof(ZimboCore05GddTests).GetMethod(
            nameof(CapturePickupResult), BindingFlags.Static | BindingFlags.NonPublic);
        Delegate handler = System.Linq.Expressions.Expression.Lambda(
            completed.EventHandlerType,
            System.Linq.Expressions.Expression.Call(capture,
                System.Linq.Expressions.Expression.Convert(resultParameter, typeof(object)), amountParameter),
            resultParameter, amountParameter).Compile();
        Component spawned = null;
        try
        {
            U.Set(pickup, "logPickup", false);
            completed.AddEventHandler(pickup, handler);
            player.transform.position = new Vector3(25000f, 0f, 25000f);

            spawned = U.Call(U.GameType("ZimboWorldItem"), "SpawnServer", prefab,
                "material.wood", 1, player.transform.position + Vector3.forward * 20f, false, null) as Component;
            Assert.IsNotNull(spawned);
            U.Call(pickup, "ExecutePickupServer", spawned);
            Assert.AreEqual("OutOfRange", lastPickupResult.ToString());
            Assert.AreEqual(0, lastPickupAmount);
            U.Call(U.Get(spawned, "NetworkObject"), "Despawn", true);
            spawned = null;

            spawned = U.Call(U.GameType("ZimboWorldItem"), "SpawnServer", prefab,
                "material.wood", 2, player.transform.position + Vector3.forward * 0.5f, false, null) as Component;
            Assert.IsNotNull(spawned);
            U.Call(pickup, "ExecutePickupServer", spawned);
            Assert.AreEqual("Success", lastPickupResult.ToString());
            Assert.AreEqual(2, lastPickupAmount);
            Assert.AreEqual(originalWood + 2, U.Call(inventory, "CountItem", "material.wood"));
        }
        finally
        {
            completed.RemoveEventHandler(pickup, handler);
            if (spawned)
            {
                object networkObject = U.Get(spawned, "NetworkObject");
                if ((bool)U.Get(networkObject, "IsSpawned"))
                    U.Call(networkObject, "Despawn", true);
                if (spawned) UnityEngine.Object.Destroy(spawned.gameObject);
            }
            int addedWood = (int)U.Call(inventory, "CountItem", "material.wood") - originalWood;
            if (addedWood > 0)
                Assert.IsTrue((bool)U.Call(inventory, "TryRemoveItemServer", "material.wood", addedWood));
            player.transform.position = origin;
            lastPickupResult = originalResult;
            lastPickupAmount = originalResultAmount;
        }
    }

    [UnityTest]
    public System.Collections.IEnumerator CORE05_InteractionTargeting_SelectsActiveStationAndVendingAndCachesFrame()
    {
        yield return U.LoadWorldTime();
        GameObject player = U.LocalPlayerGameObject();
        Component pickup = player.GetComponent(U.GameType("ZimboOnlineItemPickup"));
        Assert.IsNotNull(pickup);
        Type targeting = U.GameType("ZimboInteractionTargeting");
        Type stationType = U.GameType("ZimboCraftingStation");
        Type vendingType = U.GameType("ZimboVendingMachine");
        Type storeType = U.GameType("ZimboOnlineStructureStore");
        Type liveType = storeType.GetNestedType("Live", BindingFlags.NonPublic);
        Type structureDataType = U.GameType("ZimboStructureNet");
        Type defenseType = U.GameType("ZimboDefenseKind");
        Component store = U.Call(storeType, "EnsureInstance") as Component;
        Assert.IsNotNull(store);
        System.Collections.IDictionary structures = U.Get(store, "structures") as System.Collections.IDictionary;
        var originalStructures = new ArrayList();
        foreach (System.Collections.DictionaryEntry entry in structures)
            originalStructures.Add(entry);
        object catalog = U.Get(store, "Catalog");
        IEnumerable pieces = U.Get(catalog, "Pieces") as IEnumerable;
        int gatePiece = -1;
        int turretPiece = -1;
        int bedPiece = -1;
        int pieceIndex = 0;
        foreach (object piece in pieces)
        {
            string defense = U.Get(piece, "defense").ToString();
            if (gatePiece < 0 && (bool)U.Get(piece, "isGate")) gatePiece = pieceIndex;
            if (turretPiece < 0 && defense == "Turret") turretPiece = pieceIndex;
            if (bedPiece < 0 && defense == "Bed") bedPiece = pieceIndex;
            pieceIndex++;
        }
        Assert.GreaterOrEqual(gatePiece, 0);
        Assert.GreaterOrEqual(turretPiece, 0);
        Assert.GreaterOrEqual(bedPiece, 0);
        var injectedStructures = new List<GameObject>();
        Vector3 originalPosition = player.transform.position;
        System.Collections.IList nearbyItems = U.Get(pickup, "nearbyItems") as System.Collections.IList;
        var originalItems = new ArrayList(nearbyItems);
        object oldCachedOwner = U.Get(targeting, "cachedOwner");
        object oldCached = U.Get(targeting, "cached");
        object oldCachedFrame = U.Get(targeting, "cachedFrame");
        GameObject stationObject = new GameObject("Interaction test station");
        GameObject ghostObject = new GameObject("BuildGhost");
        GameObject vendingObject = new GameObject("Interaction test vending machine");
        try
        {
            player.transform.position = new Vector3(20000f, 0f, 20000f);
            nearbyItems.Clear();

            stationObject.transform.position = player.transform.position + Vector3.forward * 0.1f;
            Component station = stationObject.AddComponent(stationType);
            U.Set(station, "useRadius", 3f);
            ghostObject.transform.position = player.transform.position + Vector3.forward * 0.1f;
            ghostObject.AddComponent(stationType);
            vendingObject.transform.position = player.transform.position + Vector3.right * 1.1f;
            Component vending = vendingObject.AddComponent(vendingType);

            object first = U.Call(targeting, "Resolve", pickup);
            Assert.AreEqual("Station", U.Get(first, "kind").ToString());
            Assert.AreSame(station, U.Get(first, "obj"));
            Assert.AreEqual(first, U.Call(targeting, "Resolve", pickup),
                "Repeated interaction queries for the same player are cached for the current frame.");

            ((Behaviour)station).enabled = false;
            U.Set(targeting, "cachedFrame", -1);
            object vendingTarget = U.Call(targeting, "Compute", pickup);
            Assert.AreEqual("Vending", U.Get(vendingTarget, "kind").ToString());
            Assert.AreSame(vending, U.Get(vendingTarget, "obj"));

            ((Behaviour)vending).enabled = false;

            void AddLive(int id, int piece, string defense, bool isGate, Vector3 position)
            {
                object data = Activator.CreateInstance(structureDataType);
                U.Set(data, "id", id);
                U.Set(data, "piece", (byte)piece);
                U.Set(data, "position", position);
                GameObject instance = new GameObject("Interaction target structure " + id);
                instance.transform.position = position;
                injectedStructures.Add(instance);
                object live = Activator.CreateInstance(liveType, true);
                U.Set(live, "data", data);
                U.Set(live, "instance", instance);
                U.Set(live, "isGate", isGate);
                U.Set(live, "defense", Enum.Parse(defenseType, defense));
                structures.Add(id, live);
            }

            AddLive(900101, gatePiece, "None", true,
                player.transform.position + Vector3.forward * 0.2f);
            AddLive(900102, turretPiece, "Turret", false,
                player.transform.position + Vector3.forward * 0.4f);
            AddLive(900103, bedPiece, "Bed", false,
                player.transform.position + Vector3.left * 2f);
            object gateLive = structures[900101];
            object turretLive = structures[900102];
            object bedLive = structures[900103];

            object gateTarget = U.Call(targeting, "Compute", pickup);
            Assert.AreEqual("Gate", U.Get(gateTarget, "kind").ToString());
            U.Set(gateLive, "isGate", false);
            U.Set(bedLive, "defense", Enum.Parse(defenseType, "None"));
            object turretTarget = U.Call(targeting, "Compute", pickup);
            Assert.AreEqual("Turret", U.Get(turretTarget, "kind").ToString());
            U.Set(turretLive, "defense", Enum.Parse(defenseType, "None"));
            U.Set(bedLive, "defense", Enum.Parse(defenseType, "Bed"));
            object bedTarget = U.Call(targeting, "Compute", pickup);
            Assert.AreEqual("Bed", U.Get(bedTarget, "kind").ToString());

            U.Set(bedLive, "defense", Enum.Parse(defenseType, "None"));
            System.Collections.IList activeVending = U.Get(vendingType, "active")
                as System.Collections.IList;
            activeVending.Add(null);
            try
            {
                object none = U.Call(targeting, "Compute", pickup);
                Assert.AreEqual("None", U.Get(none, "kind").ToString());
            }
            finally
            {
                activeVending.Remove(null);
            }
        }
        finally
        {
            player.transform.position = originalPosition;
            nearbyItems.Clear();
            foreach (object item in originalItems)
                nearbyItems.Add(item);
            U.Set(targeting, "cachedOwner", oldCachedOwner);
            U.Set(targeting, "cached", oldCached);
            U.Set(targeting, "cachedFrame", oldCachedFrame);
            structures.Clear();
            foreach (System.Collections.DictionaryEntry entry in originalStructures)
                structures.Add(entry.Key, entry.Value);
            foreach (GameObject instance in injectedStructures)
                if (instance)
                    UnityEngine.Object.DestroyImmediate(instance);
            UnityEngine.Object.DestroyImmediate(stationObject);
            UnityEngine.Object.DestroyImmediate(ghostObject);
            UnityEngine.Object.DestroyImmediate(vendingObject);
        }
    }

    [Test]
    public void CORE05_ProgressionHUD_TaoDuIconDoHiemVaOutlineNeuThieu()
    {
        GameObject root = new GameObject("Progression HUD coverage");
        try
        {
            Component hud = root.AddComponent(U.GameType("ZimboProgressionHUD"));
            Type buttonType = U.GameType("UnityEngine.UI.Button");
            Type imageType = U.GameType("UnityEngine.UI.Image");
            Array buttons = Array.CreateInstance(buttonType, 5);
            for (int i = 0; i < buttons.Length; i++)
            {
                GameObject card = new GameObject("Card " + i,
                    typeof(RectTransform), typeof(CanvasRenderer));
                card.AddComponent(imageType);
                object button = card.AddComponent(buttonType);
                card.transform.SetParent(root.transform, false);
                buttons.SetValue(button, i);
            }

            U.Set(hud, "cardButtons", buttons);
            Assert.IsTrue((bool)U.Call(hud, "EnsureCardExtras"),
                "Thiếu icon/nhãn/outline thì HUD phải tạo bổ sung.");
            Assert.IsFalse((bool)U.Call(hud, "EnsureCardExtras"),
                "HUD đã đủ thành phần thì lần kế tiếp không cần sửa.");

            Array icons = U.Get(hud, "cardIcons") as Array;
            Array rarity = U.Get(hud, "cardRarities") as Array;
            Array frames = U.Get(hud, "cardFrames") as Array;
            Assert.AreEqual(5, icons.Length);
            Assert.AreEqual(5, rarity.Length);
            Assert.AreEqual(5, frames.Length);
            for (int i = 0; i < buttons.Length; i++)
            {
                Assert.IsNotNull(icons.GetValue(i));
                Assert.IsNotNull(rarity.GetValue(i));
                Assert.IsNotNull(frames.GetValue(i));
            }
        }
        finally
        {
            UnityEngine.Object.DestroyImmediate(root);
        }
    }

    [UnityTest]
    public System.Collections.IEnumerator CORE05_ProgressionHUD_UpdatesUpgradePanelForPendingCards()
    {
        yield return U.LoadWorldTime();
        GameObject player = U.LocalPlayerGameObject();
        Component progression = player.GetComponent(U.GameType("ZimboOnlinePlayerProgression"));
        Assert.IsNotNull(progression);

        Type hudType = U.GameType("ZimboProgressionHUD");
        GameObject hudRoot = new GameObject("Progression HUD panel update coverage");
        object builder = Activator.CreateInstance(U.GameType("ZimboMenuUIBuilder"), new object[] { null });
        ScriptableObject style = U.Get(builder, "Style") as ScriptableObject;
        RectTransform canvas = U.Call(builder, "SetupCanvas", hudRoot, 17, new Vector2(1280f, 720f)) as RectTransform;
        Component hud = U.Call(hudType, "Build", builder, canvas) as Component;
        Assert.IsNotNull(hud);
        object pendingVariable = U.Get(progression, "syncedPending");
        object offerVariable = U.Get(progression, "syncedOffer");
        object originalPending = U.Get(pendingVariable, "Value");
        object originalOffer = U.Get(offerVariable, "Value");
        PropertyInfo pendingValue = pendingVariable.GetType().GetProperty("Value");
        PropertyInfo offerValue = offerVariable.GetType().GetProperty("Value");

        try
        {
            U.Call(hud, "Bind", progression);
            pendingValue.SetValue(pendingVariable, 0, null);
            U.Call(hud, "SetOpen", false);
            U.Call(hud, "UpdatePanel", 0.1f);
            Assert.IsFalse((bool)U.Get(hud, "panelOpen"),
                "The upgrade panel stays closed when there are no pending choices.");

            pendingValue.SetValue(pendingVariable, 1, null);
            offerValue.SetValue(offerVariable, new FixedString32Bytes("0"), null);
            U.Call(hud, "SetOpen", true);
            U.Call(hud, "OnXpGained", 10);
            U.Call(hud, "OnLeveledUp", 2);
            U.Call(hud, "OnCardFound");
            U.Call(hud, "UpdateXp", 0.2f);
            U.Call(hud, "UpdateLevelUp", 0.2f);
            U.Call(hud, "UpdatePanel", 0.1f);
            Assert.IsTrue((bool)U.Get(hud, "panelOpen"));
            Assert.AreEqual(1, (U.Get(hud, "offer") as IList).Count,
                "A new server offer should populate the displayed card slots.");
            Assert.AreEqual("0|1", U.Get(hud, "lastOfferKey"));

            pendingValue.SetValue(pendingVariable, 0, null);
            U.Call(hud, "UpdatePanel", 0.1f);
            Assert.IsFalse((bool)U.Get(hud, "panelOpen"),
                "The panel closes when the last pending choice is consumed elsewhere.");
        }
        finally
        {
            U.Call(hud, "SetOpen", false);
            U.Call(hud, "Bind", (object)null);
            pendingValue.SetValue(pendingVariable, originalPending, null);
            offerValue.SetValue(offerVariable, originalOffer, null);
            UnityEngine.Object.DestroyImmediate(hudRoot);
            if (style) UnityEngine.Object.DestroyImmediate(style);
        }
    }

    [Test]
    public void CORE05_WorldItem_ValidateStackAndItemDatabaseBeforeSpawn()
    {
        GameObject root = new GameObject("World item validation coverage");
        Component worldItem = root.AddComponent(U.GameType("ZimboWorldItem"));
        ScriptableObject invalidDatabase = ScriptableObject.CreateInstance(U.GameType("ZimboItemDatabase"));
        ScriptableObject iconlessDatabase = ScriptableObject.CreateInstance(U.GameType("ZimboItemDatabase"));
        ScriptableObject iconlessItem = U.CreateItem("coverage.iconless", "Material");
        try
        {
            Assert.IsFalse((bool)U.Call(worldItem, "InitializeItemStateServer"),
                "An unspawned World Item must not initialize NetworkVariables as a server item.");
            Assert.IsFalse((bool)U.Call(worldItem, "InitializeBeforeSpawnServer", "weapon.bat", 1),
                "Runtime initialization requires a listening server and an unspawned object.");

            U.Set(worldItem, "logWorldItem", true);
            UnityEngine.TestTools.LogAssert.Expect(LogType.Log,
                new System.Text.RegularExpressions.Regex("Initialization"));
            U.Call(worldItem, "LogInitializationState");
            U.Set(worldItem, "logWorldItem", false);

            U.Set(worldItem, "database", null);
            UnityEngine.TestTools.LogAssert.Expect(LogType.Error,
                new System.Text.RegularExpressions.Regex("Database chưa được gán"));
            Assert.IsFalse((bool)U.Call(worldItem, "ValidateDatabase"));
            UnityEngine.TestTools.LogAssert.Expect(LogType.Error,
                new System.Text.RegularExpressions.Regex("Database NULL"));
            Assert.IsFalse((bool)U.Call(worldItem, "TryValidateItem", "weapon.bat", 1));

            U.Set(worldItem, "database", invalidDatabase);
            U.Set(invalidDatabase, "items", null);
            UnityEngine.TestTools.LogAssert.Expect(LogType.Error,
                new System.Text.RegularExpressions.Regex("Database không hợp lệ"));
            Assert.IsFalse((bool)U.Call(worldItem, "ValidateDatabase"),
                "World Item must reject a database whose item list is missing.");
            UnityEngine.TestTools.LogAssert.Expect(LogType.Error,
                new System.Text.RegularExpressions.Regex("Database không hợp lệ"));
            Assert.IsFalse((bool)U.Call(worldItem, "TryValidateItem", "coverage.invalid", 1),
                "Item validation must stop when it cannot rebuild an invalid database.");

            ScriptableObject database = U.LoadItemDatabase();
            U.Set(worldItem, "database", database);
            Assert.IsTrue((bool)U.Get(database, "IsValid"));
            Assert.IsTrue((bool)U.Call(worldItem, "ValidateDatabase"));
            string validId = null;
            foreach (object item in (System.Collections.IEnumerable)U.Get(database, "Items"))
            {
                UnityEngine.Object icon = U.Get(item, "Icon") as UnityEngine.Object;
                if (icon)
                {
                    validId = (string)U.Get(item, "ItemId");
                    break;
                }
            }
            Assert.IsNotNull(validId, "Database phải có Item hợp lệ kèm Icon.");

            IList iconlessItems = U.CreateList(U.GameType("ZimboItemDefinition"));
            iconlessItems.Add(iconlessItem);
            U.Set(iconlessDatabase, "items", iconlessItems);
            Assert.IsTrue((bool)U.Call(iconlessDatabase, "ValidateDatabase", false));
            U.Set(worldItem, "database", iconlessDatabase);
            UnityEngine.TestTools.LogAssert.Expect(LogType.Error,
                new System.Text.RegularExpressions.Regex("Item chưa có Sprite Icon"));
            Assert.IsFalse((bool)U.Call(worldItem, "TryValidateItem", "coverage.iconless", 1),
                "Items without an icon must not be accepted for world spawning.");
            U.Set(worldItem, "database", database);

            UnityEngine.TestTools.LogAssert.Expect(LogType.Error,
                new System.Text.RegularExpressions.Regex("Item ID đang trống"));
            Assert.IsFalse((bool)U.Call(worldItem, "TryValidateItem", "  ", 1));
            UnityEngine.TestTools.LogAssert.Expect(LogType.Error,
                new System.Text.RegularExpressions.Regex("Item ID quá dài"));
            Assert.IsFalse((bool)U.Call(worldItem, "TryValidateItem", new string('x', 61), 1));
            UnityEngine.TestTools.LogAssert.Expect(LogType.Error,
                new System.Text.RegularExpressions.Regex("Số lượng không hợp lệ"));
            Assert.IsFalse((bool)U.Call(worldItem, "TryValidateItem", validId, 0));
            UnityEngine.TestTools.LogAssert.Expect(LogType.Error,
                new System.Text.RegularExpressions.Regex("Item không tồn tại"));
            Assert.IsFalse((bool)U.Call(worldItem, "TryValidateItem", "coverage.missing", 1));
            Assert.IsTrue((bool)U.Call(worldItem, "TryValidateItem", validId, 1));
        }
        finally
        {
            UnityEngine.Object.DestroyImmediate(iconlessItem);
            UnityEngine.Object.DestroyImmediate(iconlessDatabase);
            UnityEngine.Object.DestroyImmediate(invalidDatabase);
            UnityEngine.Object.DestroyImmediate(root);
        }
    }

    [UnityTest]
    public System.Collections.IEnumerator CORE05_WorldItem_RestoredDropCannotStartLaunchFlight()
    {
        yield return U.LoadWorldTime();
        Type itemType = U.GameType("ZimboWorldItem");
        Component store = U.Get(U.GameType("ZimboOnlineWorldItemStore"), "Instance") as Component;
        Assert.IsNotNull(store);
        object prefab = U.Get(store, "WorldItemPrefab");
        Assert.IsNotNull(prefab);

        Component spawned = U.Call(itemType, "SpawnServer", prefab,
            "material.wood", 1, new Vector3(20000f, 20f, 20000f), true,
            "drop:" + Guid.NewGuid().ToString("N")) as Component;
        Assert.IsNull(spawned,
            "Restoring a saved drop with launch enabled must be rejected before instantiation.");
    }

    [Test]
    public void CORE05_WorldItem_PrepareFlightRejectsInvalidAndMissingNetworkTransform()
    {
        GameObject root = new GameObject("World item flight preparation coverage");
        GameObject blocker = null;
        GameObject ground = null;
        Component item = root.AddComponent(U.GameType("ZimboWorldItem"));
        MethodInfo prepare = U.FindMethod(item.GetType(), "TryPrepareFlight", 3);
        Vector3 source = new Vector3(20000f, 20f, 20000f);
        try
        {
            U.Set(item, "logWorldItem", false);
            object[] invalidPosition = { new Vector3(float.NaN, 0f, 0f), Vector3.zero, Vector3.zero };
            Assert.IsFalse((bool)prepare.Invoke(item, invalidPosition));
            Assert.IsTrue(float.IsNaN(((Vector3)invalidPosition[1]).x));
            Assert.IsTrue(float.IsNaN(((Vector3)invalidPosition[2]).x));

            U.Set(item, "dropLaunchHeight", -1f);
            UnityEngine.TestTools.LogAssert.Expect(LogType.Error,
                new System.Text.RegularExpressions.Regex("Cấu hình.*không hợp lệ"));
            object[] invalidSettings = { source, Vector3.zero, Vector3.zero };
            Assert.IsFalse((bool)prepare.Invoke(item, invalidSettings));
            Assert.AreEqual(source, (Vector3)invalidSettings[1]);

            U.Set(item, "dropLaunchHeight", 1f);
            UnityEngine.TestTools.LogAssert.Expect(LogType.Error,
                new System.Text.RegularExpressions.Regex("Thiếu hoặc chưa bật NetworkTransform"));
            object[] missingTransform = { source, Vector3.zero, Vector3.zero };
            Assert.IsFalse((bool)prepare.Invoke(item, missingTransform));
            Assert.AreEqual(source, (Vector3)missingTransform[1]);

            root.AddComponent(U.GameType("Unity.Netcode.Components.NetworkTransform"));
            U.Set(item, "logWorldItem", true);
            blocker = GameObject.CreatePrimitive(PrimitiveType.Cube);
            blocker.transform.position = source + Vector3.up;
            blocker.transform.localScale = Vector3.one;
            Physics.SyncTransforms();
            UnityEngine.TestTools.LogAssert.Expect(LogType.Warning,
                new System.Text.RegularExpressions.Regex("Vị trí bắt đầu.*bị vật cản"));
            object[] blockedLaunch = { source, Vector3.zero, Vector3.zero };
            Assert.IsFalse((bool)prepare.Invoke(item, blockedLaunch));
            Assert.AreEqual(source + Vector3.up, (Vector3)blockedLaunch[1]);

            UnityEngine.Object.DestroyImmediate(blocker);
            blocker = null;
            Physics.SyncTransforms();
            UnityEngine.TestTools.LogAssert.Expect(LogType.Warning,
                new System.Text.RegularExpressions.Regex("Không tìm thấy.*mặt đất hợp lệ"));
            object[] unsupportedLaunch = { source, Vector3.zero, Vector3.zero };
            Assert.IsFalse((bool)prepare.Invoke(item, unsupportedLaunch));

            ground = GameObject.CreatePrimitive(PrimitiveType.Plane);
            ground.transform.position = source - Vector3.up * 0.5f;
            ground.transform.localScale = Vector3.one * 2f;
            Physics.SyncTransforms();
            object[] supportedLaunch = { source, Vector3.zero, Vector3.zero };
            Assert.IsTrue((bool)prepare.Invoke(item, supportedLaunch),
                "A clear launch position above walkable ground should be accepted.");
            Assert.AreEqual(source + Vector3.up, (Vector3)supportedLaunch[1]);
            Assert.Less(((Vector3)supportedLaunch[2]).y, ((Vector3)supportedLaunch[1]).y,
                "The safe drop position should settle below the launch point.");
            UnityEngine.Object.DestroyImmediate(ground);
            ground = null;
        }
        finally
        {
            if (blocker) UnityEngine.Object.DestroyImmediate(blocker);
            if (ground) UnityEngine.Object.DestroyImmediate(ground);
            UnityEngine.Object.DestroyImmediate(root);
        }
    }

    [Test]
    public void CORE05_WorldItem_SweepsAndRejectsBlockedOrInvalidDropPositions()
    {
        GameObject root = new GameObject("World item collision query coverage");
        GameObject blocker = GameObject.CreatePrimitive(PrimitiveType.Cube);
        GameObject fartherBlocker = GameObject.CreatePrimitive(PrimitiveType.Cube);
        GameObject character = new GameObject("Non-environment character controller");
        GameObject ground = GameObject.CreatePrimitive(PrimitiveType.Plane);
        GameObject triggerObject = null;
        GameObject onlinePlayerObject = null;
        GameObject onlineEnemyObject = null;
        GameObject otherWorldItemObject = null;
        Component item = root.AddComponent(U.GameType("ZimboWorldItem"));
        Vector3 origin = new Vector3(20000f, 20f, 20000f);
        try
        {
            U.Set(item, "dropCollisionRadius", 0.1f);
            U.Set(item, "dropCollisionLayers", (LayerMask)~0);
            blocker.transform.position = origin + Vector3.right * 2f;
            blocker.transform.localScale = Vector3.one * 0.5f;
            fartherBlocker.transform.position = origin + Vector3.right * 3.5f;
            fartherBlocker.transform.localScale = Vector3.one * 0.5f;
            character.transform.position = origin + Vector3.right;
            character.AddComponent<CharacterController>();
            ground.name = "Supported drop destination floor";
            ground.transform.position = origin - Vector3.up * 1.5f;
            ground.transform.localScale = Vector3.one * 2f;
            Physics.SyncTransforms();

            Assert.IsTrue((bool)U.Call(item, "IsPositionClear", origin),
                "An unobstructed destination should be accepted.");
            MethodInfo isEnvironment = U.FindMethod(item.GetType(), "IsEnvironmentCollider", 1);
            Assert.IsFalse((bool)isEnvironment.Invoke(item, new object[] { null }),
                "Missing colliders must not count as environment geometry.");
            Assert.IsTrue((bool)isEnvironment.Invoke(item, new object[] { blocker.GetComponent<Collider>() }));
            Collider disabledCollider = fartherBlocker.GetComponent<Collider>();
            disabledCollider.enabled = false;
            Assert.IsFalse((bool)isEnvironment.Invoke(item, new object[] { disabledCollider }));
            disabledCollider.enabled = true;
            triggerObject = new GameObject("Trigger is not environment geometry");
            triggerObject.transform.position = origin + Vector3.left * 3f;
            Collider triggerCollider = triggerObject.AddComponent<BoxCollider>();
            triggerCollider.isTrigger = true;
            Assert.IsFalse((bool)isEnvironment.Invoke(item, new object[] { triggerCollider }));
            GameObject childObject = GameObject.CreatePrimitive(PrimitiveType.Cube);
            childObject.transform.SetParent(root.transform, false);
            Assert.IsFalse((bool)isEnvironment.Invoke(item, new object[] { childObject.GetComponent<Collider>() }),
                "Colliders on the world item itself must not block its placement.");
            onlinePlayerObject = new GameObject("Online player collider owner");
            onlinePlayerObject.SetActive(false);
            Collider onlinePlayerCollider = onlinePlayerObject.AddComponent<BoxCollider>();
            onlinePlayerObject.AddComponent(U.GameType("ZimboOnlinePlayerBridge"));
            Assert.IsNotNull(onlinePlayerObject.GetComponent(U.GameType("ZimboOnlinePlayerBridge")));
            onlinePlayerObject.SetActive(true);
            Assert.IsFalse((bool)isEnvironment.Invoke(item, new object[] { onlinePlayerCollider }),
                "An online Player must not count as a static world obstruction.");
            onlineEnemyObject = new GameObject("Online enemy collider owner");
            onlineEnemyObject.SetActive(false);
            Collider onlineEnemyCollider = onlineEnemyObject.AddComponent<BoxCollider>();
            onlineEnemyObject.AddComponent(U.GameType("ZimboOnlineEnemyBridge"));
            onlineEnemyObject.SetActive(true);
            Assert.IsFalse((bool)isEnvironment.Invoke(item, new object[] { onlineEnemyCollider }),
                "An online enemy must not count as static world geometry.");
            otherWorldItemObject = new GameObject("Other world item collider owner");
            otherWorldItemObject.SetActive(false);
            Collider otherWorldItemCollider = otherWorldItemObject.AddComponent<BoxCollider>();
            otherWorldItemObject.AddComponent(U.GameType("ZimboWorldItem"));
            otherWorldItemObject.SetActive(true);
            Assert.IsFalse((bool)isEnvironment.Invoke(item, new object[] { otherWorldItemCollider }),
                "A dropped item must not obstruct another dropped item's collision checks.");
            Assert.IsFalse((bool)U.Call(item, "IsPositionClear", new Vector3(float.NaN, 0f, 0f)),
                "Non-finite destinations must be rejected before physics queries.");
            Assert.IsTrue((bool)U.Call(item, "IsPositionClear", character.transform.position),
                "Character controllers must not count as static drop obstructions.");
            Assert.IsFalse((bool)U.Call(item, "IsPositionClear", blocker.transform.position),
                "A destination overlapping solid environment geometry must be rejected.");

            object[] supportedArgs = { origin, Vector3.zero };
            MethodInfo findSupport = U.FindMethod(item.GetType(), "TryFindSupportedPosition", 2);
            Assert.IsTrue((bool)findSupport.Invoke(item, supportedArgs),
                "A clear point above a walkable collider should settle onto supported ground.");
            Assert.Less(((Vector3)supportedArgs[1]).y, origin.y);

            Assert.IsFalse((bool)findSupport.Invoke(item,
                new object[] { blocker.transform.position, Vector3.zero }),
                "A starting point already inside an obstacle cannot be used as a drop origin.");

            GameObject wall = GameObject.CreatePrimitive(PrimitiveType.Cube);
            wall.name = "Steep side surface under drop path";
            wall.transform.position = origin + Vector3.right * 0.19f - Vector3.up * 0.8f;
            wall.transform.localScale = new Vector3(0.2f, 1.2f, 0.2f);
            Physics.SyncTransforms();
            Assert.IsFalse((bool)findSupport.Invoke(item, supportedArgs),
                "A vertical face below a drop must not count as walkable ground.");
            UnityEngine.Object.DestroyImmediate(wall);

            supportedArgs = new object[] { origin + Vector3.right * 10f + Vector3.up * 10f, Vector3.zero };
            Assert.IsFalse((bool)findSupport.Invoke(item, supportedArgs),
                "A drop without ground inside the support search range must be rejected.");

            MethodInfo sweep = U.FindMethod(item.GetType(), "TrySweep", 4);
            object[] args = { origin, Vector3.right, 5f, default(RaycastHit) };
            Assert.IsTrue((bool)sweep.Invoke(item, args),
                "A valid sphere sweep should report the obstacle along its path.");
            Assert.Less(((RaycastHit)args[3]).distance, 5f);
            Assert.AreEqual(blocker.transform.position.x - origin.x - 0.25f,
                ((RaycastHit)args[3]).distance, 0.12f,
                "The sweep must ignore the character and select the nearest environment hit.");

            MethodInfo selectHit = U.FindMethod(item.GetType(), "TrySelectNearestSweepHit", 2);
            RaycastHit validHit = (RaycastHit)args[3];
            RaycastHit fartherHit = validHit;
            fartherHit.distance += 0.5f;
            object[] selectArgs = { new[] { fartherHit, validHit }, default(RaycastHit) };
            Assert.IsTrue((bool)selectHit.Invoke(item, selectArgs));
            Assert.AreEqual(validHit.distance, ((RaycastHit)selectArgs[1]).distance, 0.001f,
                "Among multiple surfaces, the nearest valid hit must win.");

            RaycastHit invalidSweepHit = validHit;
            invalidSweepHit.distance = float.NaN;
            selectArgs = new object[] { new[] { invalidSweepHit, validHit }, default(RaycastHit) };
            Assert.IsTrue((bool)selectHit.Invoke(item, selectArgs),
                "An invalid hit must be skipped while a later valid hit is retained.");
            selectArgs = new object[] { new[] { invalidSweepHit }, default(RaycastHit) };
            Assert.IsFalse((bool)selectHit.Invoke(item, selectArgs));
            selectArgs = new object[] { Array.Empty<RaycastHit>(), default(RaycastHit) };
            Assert.IsFalse((bool)selectHit.Invoke(item, selectArgs));

            MethodInfo validateHit = U.FindMethod(item.GetType(), "IsValidSweepHit", 1);
            Assert.IsTrue((bool)validateHit.Invoke(null, new object[] { validHit }));
            Assert.IsFalse((bool)validateHit.Invoke(null, new object[] { default(RaycastHit) }),
                "A hit without a surface normal must be rejected.");
            RaycastHit nonFiniteHit = validHit;
            nonFiniteHit.distance = float.NaN;
            Assert.IsFalse((bool)validateHit.Invoke(null, new object[] { nonFiniteHit }),
                "A hit with a non-finite distance must be rejected.");
            RaycastHit negativeHit = validHit;
            negativeHit.distance = -1f;
            Assert.IsFalse((bool)validateHit.Invoke(null, new object[] { negativeHit }),
                "A negative hit distance must be rejected.");

            args = new object[] { new Vector3(float.NaN, 0f, 0f), Vector3.right, 5f, default(RaycastHit) };
            Assert.IsFalse((bool)sweep.Invoke(item, args),
                "Non-finite origins must be rejected before querying physics.");
            args = new object[] { origin, Vector3.zero, 5f, default(RaycastHit) };
            Assert.IsFalse((bool)sweep.Invoke(item, args),
                "A zero-length direction cannot form a sweep.");
            args = new object[] { origin, Vector3.right, -1f, default(RaycastHit) };
            Assert.IsFalse((bool)sweep.Invoke(item, args),
                "A non-positive sweep distance cannot form a sweep.");
        }
        finally
        {
            UnityEngine.Object.DestroyImmediate(blocker);
            UnityEngine.Object.DestroyImmediate(fartherBlocker);
            UnityEngine.Object.DestroyImmediate(character);
            UnityEngine.Object.DestroyImmediate(ground);
            if (triggerObject) UnityEngine.Object.DestroyImmediate(triggerObject);
            if (onlinePlayerObject) UnityEngine.Object.DestroyImmediate(onlinePlayerObject);
            if (onlineEnemyObject) UnityEngine.Object.DestroyImmediate(onlineEnemyObject);
            if (otherWorldItemObject) UnityEngine.Object.DestroyImmediate(otherWorldItemObject);
            UnityEngine.Object.DestroyImmediate(root);
        }
    }

    [UnityTest]
    public System.Collections.IEnumerator CORE05_InventoryUI_MoDongChanCombatInputChoInventoryChu()
    {
        yield return U.LoadWorldTime();
        GameObject player = U.LocalPlayerGameObject();
        Component inventory = player.GetComponent(U.GameType("ZimboOnlineInventory"));
        Type uiType = U.GameType("ZimboOnlineInventoryUI");
        Assert.IsNull(U.Call(uiType, "Create", (object)null),
            "Inventory UI creation must reject a missing inventory.");
        Component ui = U.Call(uiType, "Create", inventory) as Component;
        Assert.IsNotNull(ui, "Menu World phải tạo UI Inventory cho Player host.");
        Assert.AreSame(ui, U.Call(uiType, "Create", inventory),
            "Creating the UI twice for the same owner must return its existing view.");
        Component combat = player.GetComponent(U.GameType("ZimboOnlineWeaponCombat"));
        Assert.IsNotNull(combat);

        GameObject statusObject = new GameObject("Inventory status coverage");
        Type tmpTextType = Type.GetType("TMPro.TextMeshPro, Unity.TextMeshPro");
        Component status = statusObject.AddComponent(tmpTextType);
        object originalStatus = U.Get(ui, "statusText");

        try
        {
            U.Call(ui, "SetInventoryOpen", false);
            Assert.IsFalse((bool)U.Call(combat, "IsLocalCombatBlocked"),
                "Inventory đóng và không kéo vật phẩm thì local combat được phép.");
            U.Call(ui, "SetInventoryOpen", true);
            Assert.IsTrue((bool)U.Get(ui, "inventoryOpen"));
            Assert.IsTrue((bool)U.Call(ui, "BlocksCombatInput"),
                "Inventory đang mở phải khóa Combat.");
            Assert.IsTrue((bool)U.Call(combat, "IsLocalCombatBlocked"),
                "Combat phải đọc trạng thái khóa từ Inventory UI.");

            U.Set(ui, "statusText", status);
            U.Set(ui, "transferPending", true);
            U.Set(ui, "pendingWorldTransfer", true);
            U.Set(ui, "pendingSourceIndex", -1);
            U.Set(ui, "pendingTargetIndex", -1);
            U.Call(ui, "Refresh");
            Assert.AreEqual("Đang chuyển vật phẩm...", U.Get(status, "text"));

            U.Set(ui, "transferPending", false);
            U.Set(ui, "pendingWorldTransfer", false);
            U.Set(ui, "dragging", true);
            U.Set(ui, "hasSource", false);
            U.Call(ui, "Refresh");
            Assert.AreEqual("Đang giữ vật phẩm", U.Get(status, "text"));

            U.Set(ui, "dragging", false);
            U.Set(ui, "hasSource", true);
            U.Set(ui, "splitMode", true);
            U.Call(ui, "Refresh");
            Assert.AreEqual("Chọn ô đích để chia Stack", U.Get(status, "text"));

            U.Set(ui, "splitMode", false);
            U.Call(ui, "Refresh");
            Assert.AreEqual("Chọn ô đích", U.Get(status, "text"));

            U.Set(ui, "hasSource", false);
            U.Call(ui, "Refresh");
            Assert.AreEqual("", U.Get(status, "text"));

            U.Call(ui, "Update");
            U.Call(ui, "ToggleInventory");
            Assert.IsFalse((bool)U.Get(ui, "inventoryOpen"));
            U.Call(ui, "SetInventoryOpen", false);
            Assert.IsFalse((bool)U.Get(ui, "inventoryOpen"));
        }
        finally
        {
            U.Set(ui, "statusText", originalStatus);
            U.Set(ui, "transferPending", false);
            U.Set(ui, "pendingWorldTransfer", false);
            U.Set(ui, "dragging", false);
            U.Set(ui, "hasSource", false);
            U.Set(ui, "splitMode", false);
            UnityEngine.Object.Destroy(statusObject);
        }
    }

    [UnityTest]
    public System.Collections.IEnumerator CORE05_SurvivalHUD_ShowsEveryWeatherLabel()
    {
        yield return U.LoadWorldTime();
        Type weatherType = U.GameType("ZimboDayNightWeather");
        Component weather = U.Get(weatherType, "Instance") as Component;
        bool createdWeather = !weather;
        if (!weather)
            weather = new GameObject("HUD weather coverage").AddComponent(weatherType);

        object originalWeather = U.Get(weather, "CurrentWeather");
        PropertyInfo weatherProperty = weatherType.GetProperty("CurrentWeather");
        MethodInfo setWeather = weatherProperty.GetSetMethod(true);
        GameObject hudRoot = new GameObject("HUD world event coverage");
        Component hud = hudRoot.AddComponent(U.GameType("ZimboSurvivalHUD"));
        Type labelType = Type.GetType("TMPro.TextMeshProUGUI, Unity.TextMeshPro");
        Component weatherLabel = new GameObject("Weather label").AddComponent(labelType);
        weatherLabel.transform.SetParent(hudRoot.transform, false);
        U.Set(hud, "weatherText", weatherLabel);

        string[] labels = { "Clear", "Cloudy", "Rain", "Storm", "Fog" };
        try
        {
            for (int i = 0; i < labels.Length; i++)
            {
                setWeather.Invoke(weather, new[] { Enum.ToObject(weatherProperty.PropertyType, i) });
                U.Call(hud, "UpdateWorldEvents", 0.1f, 0.5f);
                StringAssert.EndsWith(labels[i], (string)U.Get(weatherLabel, "text"),
                    "HUD weather text must represent the active weather enum.");
            }
        }
        finally
        {
            setWeather.Invoke(weather, new[] { originalWeather });
            UnityEngine.Object.DestroyImmediate(hudRoot);
            if (createdWeather && weather)
                UnityEngine.Object.DestroyImmediate(weather.gameObject);
        }
    }

    [UnityTest]
    public System.Collections.IEnumerator CORE05_WeaponCombat_ClampVaXuatBanSaoAmmoTheoWeapon()
    {
        yield return U.LoadWorldTime();
        GameObject player = U.LocalPlayerGameObject();
        Component combat = player.GetComponent(U.GameType("ZimboOnlineWeaponCombat"));
        Assert.IsNotNull(combat);

        System.Collections.IDictionary ammo = U.Get(combat, "ammoByWeapon") as System.Collections.IDictionary;
        System.Collections.IDictionary original = new System.Collections.Hashtable();
        foreach (System.Collections.DictionaryEntry entry in ammo)
            original.Add(entry.Key, entry.Value);

        ScriptableObject weapon = ScriptableObject.CreateInstance(U.GameType("WeaponData"));
        U.Set(weapon, "weaponName", "Coverage Weapon");
        U.Set(weapon, "weaponType", "Rifle");
        U.Set(weapon, "magazineSize", 5);
        U.Set(weapon, "ammoType", "None");
        object originalActiveWeapon = U.Get(combat, "activeWeapon");
        object originalStage = U.Get(combat, "stage");
        object originalStageEnd = U.Get(combat, "stageEndTime");
        object originalRackStart = U.Get(combat, "rackStartTime");
        object originalVisual = U.Get(combat, "weaponVisual");
        object[] originalInputState =
        {
            U.Get(combat, "serverUIBlocked"), U.Get(combat, "serverTriggerHeld"),
            U.Get(combat, "serverPressed"), U.Get(combat, "serverReloadRequested"),
            U.Get(combat, "lastServerInputTime"), U.Get(combat, "nextAllowedInputTime")
        };
        GameObject temporaryVisualRoot = null;
        GameObject temporaryAmmoHudRoot = null;
        try
        {
            Assert.AreEqual(5, U.Call(combat, "GetAmmo", weapon),
                "Vũ khí chưa có trạng thái riêng dùng đạn mặc định đầy băng.");
            U.Call(combat, "SetAmmo", weapon, 99);
            Assert.AreEqual(5, U.Call(combat, "GetAmmo", weapon), "Đạn không vượt sức chứa băng.");
            U.Call(combat, "SetAmmo", weapon, -4);
            Assert.AreEqual(0, U.Call(combat, "GetAmmo", weapon), "Đạn không thể nhỏ hơn 0.");
            U.Call(combat, "SetAmmo", weapon, 3);

            U.Set(combat, "activeWeapon", weapon);
            U.Set(combat, "stage", "Ready");
            U.Call(combat, "UpdateServerSnapshot");
            Assert.AreEqual(3, U.Get(combat, "CurrentAmmo"));
            Assert.AreEqual(5, U.Get(combat, "MagazineSize"));
            Assert.AreEqual(-1, U.Get(combat, "ReserveAmmo"),
                "Súng không dùng đạn dự trữ phải đồng bộ reserve = -1.");
            Assert.IsFalse((bool)U.Get(combat, "IsReloading"));

            temporaryAmmoHudRoot = new GameObject("HUD ammunition coverage");
            Component hud = temporaryAmmoHudRoot.AddComponent(U.GameType("ZimboSurvivalHUD"));
            GameObject ammoPanel = new GameObject("Ammo panel");
            ammoPanel.transform.SetParent(temporaryAmmoHudRoot.transform, false);
            Component ammoLabel = ammoPanel.AddComponent(
                Type.GetType("TMPro.TextMeshProUGUI, Unity.TextMeshPro"));
            Component ammoState = new GameObject("Ammo state").AddComponent(
                Type.GetType("TMPro.TextMeshProUGUI, Unity.TextMeshPro"));
            ammoState.transform.SetParent(temporaryAmmoHudRoot.transform, false);
            U.Set(hud, "combat", combat);
            U.Set(hud, "ammoRoot", ammoPanel.transform);
            U.Set(hud, "ammoText", ammoLabel);
            U.Set(hud, "ammoStateText", ammoState);
            U.Call(hud, "UpdateAmmo", 0.1f, 1f);
            StringAssert.Contains("3", (string)U.Get(ammoLabel, "text"));
            Assert.AreEqual(string.Empty, (string)U.Get(ammoState, "text"),
                "Loaded ammunition should clear the empty/reloading prompt.");

            U.Set(combat, "stage", "Magazine");
            U.Call(combat, "UpdateServerSnapshot");
            Assert.IsTrue((bool)U.Get(combat, "IsReloading"));
            U.Call(hud, "UpdateAmmo", 0.1f, 1f);
            Assert.AreEqual("RELOADING", (string)U.Get(ammoState, "text"));
            Assert.AreEqual(0, U.Call(combat, "GetAmmo", (object)null));
            U.Set(combat, "stage", "Ready");
            U.Call(combat, "SetAmmo", weapon, 0);
            U.Call(combat, "UpdateServerSnapshot");
            U.Call(hud, "UpdateAmmo", 0.1f, 1f);
            Assert.AreEqual("PRESS R", (string)U.Get(ammoState, "text"));
            (U.Get(combat, "syncedReserve") as NetworkVariable<int>).Value = 0;
            U.Call(hud, "UpdateAmmo", 0.1f, 1f);
            Assert.AreEqual("NO AMMO", (string)U.Get(ammoState, "text"));
            U.Call(combat, "SetAmmo", weapon, 3);
            U.Call(combat, "UpdateServerSnapshot");

            Component visual = originalVisual as Component;
            if (!visual)
            {
                temporaryVisualRoot = new GameObject("Reload branch visual");
                temporaryVisualRoot.SetActive(false);
                visual = temporaryVisualRoot.AddComponent(U.GameType("WeaponVisualDirection"));
                U.Set(combat, "weaponVisual", visual);
            }
            U.Set(combat, "stage", "RackPending");
            U.Set(combat, "rackStartTime", Time.time + 10f);
            U.Call(combat, "UpdateReloadServer");
            Assert.AreEqual("RackPending", U.Get(combat, "stage").ToString(),
                "Rack pending chưa tới giờ phải chờ.");
            U.Set(combat, "stage", "Magazine");
            U.Set(combat, "stageEndTime", Time.time + 10f);
            U.Call(combat, "UpdateReloadServer");
            Assert.AreEqual(3, U.Call(combat, "GetAmmo", weapon),
                "Bước reload chưa hết giờ không được nạp sớm.");
            U.Set(combat, "stage", "Ready");
            U.Call(combat, "UpdateReloadServer");

            U.Set(weapon, "weaponType", "Shotgun");
            U.Set(weapon, "magazineSize", 3);
            U.Call(combat, "SetAmmo", weapon, 0);
            U.Set(combat, "stage", "ShotgunFirst");
            U.Set(combat, "stageEndTime", Time.time - 1f);
            U.Call(combat, "UpdateReloadServer");
            Assert.AreEqual("ShotgunInsert", U.Get(combat, "stage").ToString());

            U.Set(combat, "stageEndTime", Time.time - 1f);
            U.Call(combat, "UpdateReloadServer");
            Assert.AreEqual("ShotgunInsert", U.Get(combat, "stage").ToString(),
                "An unfilled shotgun advances to its next shell insertion stage.");

            U.Call(combat, "SetAmmo", weapon, 3);
            U.Set(combat, "stageEndTime", Time.time - 1f);
            U.Call(combat, "UpdateReloadServer");
            Assert.AreEqual("ShotgunThird", U.Get(combat, "stage").ToString(),
                "A full shotgun proceeds to its closing animation.");
            U.Set(combat, "stageEndTime", Time.time - 1f);
            U.Call(combat, "UpdateReloadServer");
            Assert.AreEqual("RackAfterReload", U.Get(combat, "stage").ToString());
            U.Set(combat, "stageEndTime", Time.time - 1f);
            U.Call(combat, "UpdateReloadServer");
            Assert.AreEqual("Ready", U.Get(combat, "stage").ToString());

            U.Set(combat, "stage", "RackPending");
            U.Set(combat, "rackStartTime", Time.time - 1f);
            U.Call(combat, "UpdateReloadServer");
            Assert.AreEqual("RackAfterShot", U.Get(combat, "stage").ToString());
            U.Set(combat, "stageEndTime", Time.time - 1f);
            U.Call(combat, "UpdateReloadServer");
            Assert.AreEqual("Ready", U.Get(combat, "stage").ToString());

            U.Set(weapon, "weaponType", "Rifle");
            U.Call(combat, "SetAmmo", weapon, 1);
            U.Set(combat, "stage", "Magazine");
            U.Set(combat, "stageEndTime", Time.time - 1f);
            U.Call(combat, "UpdateReloadServer");
            Assert.AreEqual("Ready", U.Get(combat, "stage").ToString(),
                "Magazine reload completes after its timer.");

            object rpcParams = Activator.CreateInstance(U.GameType("Unity.Netcode.RpcParams"));
            U.Set(combat, "serverTriggerHeld", true);
            U.Set(combat, "serverPressed", true);
            U.Set(combat, "serverReloadRequested", true);
            U.Call(combat, "SubmitCombatInputRpc", false, false, false, true, rpcParams);
            Assert.IsTrue((bool)U.Get(combat, "serverUIBlocked"));
            Assert.IsFalse((bool)U.Get(combat, "serverTriggerHeld"));
            Assert.IsFalse((bool)U.Get(combat, "serverPressed"));
            Assert.IsFalse((bool)U.Get(combat, "serverReloadRequested"));

            U.Set(combat, "nextAllowedInputTime", 0f);
            U.Call(combat, "SubmitCombatInputRpc", true, true, true, false, rpcParams);
            Assert.IsFalse((bool)U.Get(combat, "serverUIBlocked"));
            Assert.IsTrue((bool)U.Get(combat, "serverTriggerHeld"));
            Assert.IsTrue((bool)U.Get(combat, "serverPressed"));
            Assert.IsTrue((bool)U.Get(combat, "serverReloadRequested"));
            float acceptedAt = (float)U.Get(combat, "lastServerInputTime");
            U.Set(combat, "nextAllowedInputTime", Time.unscaledTime + 10f);
            U.Call(combat, "SubmitCombatInputRpc", false, false, false, false, rpcParams);
            Assert.AreEqual(acceptedAt, U.Get(combat, "lastServerInputTime"),
                "Input đến trước cooldown bị giới hạn không được chấp nhận.");

            U.Call(combat, "ExportAmmoServer", (object)null);
            Type magazineType = U.GameType("ZimboSavedMagazine");
            System.Collections.IList exported = U.CreateList(magazineType);
            U.Call(combat, "ExportAmmoServer", exported);
            object saved = null;
            foreach (object entry in exported)
            {
                if ((string)U.Get(entry, "weapon") == weapon.name)
                {
                    saved = entry;
                    break;
                }
            }
            Assert.IsNotNull(saved);
            Assert.AreEqual(3, U.Get(saved, "ammo"));
        }
        finally
        {
            U.Set(combat, "activeWeapon", originalActiveWeapon);
            U.Set(combat, "stage", originalStage);
            U.Set(combat, "stageEndTime", originalStageEnd);
            U.Set(combat, "rackStartTime", originalRackStart);
            U.Set(combat, "weaponVisual", originalVisual);
            U.Set(combat, "serverUIBlocked", originalInputState[0]);
            U.Set(combat, "serverTriggerHeld", originalInputState[1]);
            U.Set(combat, "serverPressed", originalInputState[2]);
            U.Set(combat, "serverReloadRequested", originalInputState[3]);
            U.Set(combat, "lastServerInputTime", originalInputState[4]);
            U.Set(combat, "nextAllowedInputTime", originalInputState[5]);
            ammo.Clear();
            foreach (System.Collections.DictionaryEntry entry in original)
                ammo.Add(entry.Key, entry.Value);
            U.Call(combat, "UpdateServerSnapshot");
            if (temporaryVisualRoot) UnityEngine.Object.DestroyImmediate(temporaryVisualRoot);
            if (temporaryAmmoHudRoot) UnityEngine.Object.DestroyImmediate(temporaryAmmoHudRoot);
            UnityEngine.Object.DestroyImmediate(weapon);
        }
    }

    [Test]
    public void CORE05_InventoryUI_KiemTraPanelHitVaConTrucTiep()
    {
        GameObject panelObject = new GameObject("Inventory panel hit test", typeof(RectTransform));
        GameObject childObject = new GameObject("Inventory panel child", typeof(RectTransform));
        GameObject outsideObject = new GameObject("Other UI");
        try
        {
            RectTransform panel = panelObject.GetComponent<RectTransform>();
            panel.sizeDelta = new Vector2(200f, 100f);
            childObject.transform.SetParent(panel, false);
            Type uiType = U.GameType("ZimboOnlineInventoryUI");

            Assert.IsTrue((bool)U.Call(uiType, "ContainsPointer", panel, Vector2.zero, null));
            Assert.IsFalse((bool)U.Call(uiType, "ContainsPointer", panel, new Vector2(1000f, 1000f), null));
            panelObject.SetActive(false);
            Assert.IsFalse((bool)U.Call(uiType, "ContainsPointer", panel, Vector2.zero, null));
            Assert.IsFalse((bool)U.Call(uiType, "ContainsPointer", null, Vector2.zero, null));
            panelObject.SetActive(true);

            Assert.IsTrue((bool)U.Call(uiType, "IsInsidePanel", panel, panel));
            Assert.IsTrue((bool)U.Call(uiType, "IsInsidePanel", childObject.transform, panel));
            Assert.IsFalse((bool)U.Call(uiType, "IsInsidePanel", outsideObject.transform, panel));
            panelObject.SetActive(false);
            Assert.IsFalse((bool)U.Call(uiType, "IsInsidePanel", childObject.transform, panel));
            Assert.IsFalse((bool)U.Call(uiType, "IsInsidePanel", null, panel));
        }
        finally
        {
            UnityEngine.Object.DestroyImmediate(panelObject);
            UnityEngine.Object.DestroyImmediate(outsideObject);
        }
    }

    [UnityTest]
    public System.Collections.IEnumerator CORE05_InventoryUI_MouseTrongPanelThiKhoaCombatVaNgoaiPanelThiKhong()
    {
        yield return U.LoadWorldTime();
        GameObject player = U.LocalPlayerGameObject();
        Component inventory = player.GetComponent(U.GameType("ZimboOnlineInventory"));
        Type uiType = U.GameType("ZimboOnlineInventoryUI");
        Component ui = U.Call(uiType, "Create", inventory) as Component;
        Assert.IsNotNull(ui);

        GameObject canvasRoot = new GameObject("Pointer coverage Canvas", typeof(RectTransform), typeof(Canvas));
        Canvas canvas = canvasRoot.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        GameObject panelObject = new GameObject("Pointer coverage panel", typeof(RectTransform));
        panelObject.transform.SetParent(canvasRoot.transform, false);
        RectTransform panel = panelObject.GetComponent<RectTransform>();
        panel.sizeDelta = new Vector2(300f, 300f);

        Type inputType = U.GameType("UnityEngine.InputSystem.InputSystem");
        Type mouseType = U.GameType("UnityEngine.InputSystem.Mouse");
        System.Reflection.MethodInfo addDevice = inputType.GetMethods(
                System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Static)
            .First(method => method.Name == "AddDevice" && method.IsGenericMethod &&
                method.GetGenericArguments().Length == 1 &&
                (method.GetParameters().Length == 0 ||
                 (method.GetParameters().Length == 1 && method.GetParameters()[0].ParameterType == typeof(string))))
            .MakeGenericMethod(mouseType);
        System.Reflection.MethodInfo removeDevice = inputType.GetMethods(
                System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Static)
            .First(method => method.Name == "RemoveDevice" && method.GetParameters().Length == 1 &&
                method.GetParameters()[0].ParameterType.IsAssignableFrom(mouseType));
        System.Reflection.MethodInfo queuePointer = inputType.GetMethods(
                System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Static)
            .First(method => method.Name == "QueueDeltaStateEvent" && method.IsGenericMethod &&
                method.GetGenericArguments().Length == 1 && method.GetParameters().Length >= 2 &&
                method.GetParameters()[0].ParameterType.Name == "InputControl")
            .MakeGenericMethod(typeof(Vector2));
        object mouse = null;

        try
        {
            U.Set(ui, "rootCanvas", canvas);
            U.Set(ui, "inventoryCombatRect", panel);
            U.Set(ui, "hotbarPanel", null);
            U.Set(ui, "nearbyCombatRect", null);

            mouse = addDevice.Invoke(null, addDevice.GetParameters().Length == 0
                ? Array.Empty<object>()
                : new object[] { "CoverageMouse" });
            object pointer = U.Get(mouse, "position");
            Vector2 center = new Vector2(Screen.width * 0.5f, Screen.height * 0.5f);
            object[] pointerArgs = queuePointer.GetParameters().Length == 2
                ? new object[] { pointer, center }
                : new object[] { pointer, center, -1d };
            queuePointer.Invoke(null, pointerArgs);
            U.Call(inputType, "Update");
            Assert.IsTrue((bool)U.Call(ui, "IsPointerOverInventoryUI"),
                "Con trỏ nằm trong panel Inventory phải được nhận diện.");

            pointerArgs[1] = new Vector2(-10000f, -10000f);
            queuePointer.Invoke(null, pointerArgs);
            U.Call(inputType, "Update");
            Assert.IsFalse((bool)U.Call(ui, "IsPointerOverInventoryUI"),
                "Con trỏ ngoài mọi panel Inventory không khóa combat.");

            pointerArgs[1] = center;
            queuePointer.Invoke(null, pointerArgs);
            U.Call(inputType, "Update");
            U.Set(ui, "inventoryCombatRect", null);
            U.Set(ui, "hotbarPanel", panel);
            Assert.IsTrue((bool)U.Call(ui, "IsPointerOverInventoryUI"),
                "Hotbar phải khóa Combat cả khi Inventory lớn đóng.");

            U.Set(ui, "hotbarPanel", null);
            U.Set(ui, "nearbyCombatRect", panel);
            Assert.IsTrue((bool)U.Call(ui, "IsPointerOverInventoryUI"),
                "Panel Nearby đang hiển thị cũng phải khóa Combat.");
        }
        finally
        {
            if (mouse != null)
                removeDevice.Invoke(null, new[] { mouse });
            UnityEngine.Object.DestroyImmediate(canvasRoot);
        }
    }

    [UnityTest]
    public System.Collections.IEnumerator CORE05_InventoryUI_HuyDragLoiThoiVaTransferNeuSlotKhongHopLe()
    {
        yield return U.LoadWorldTime();
        Component inventory = U.LocalPlayerGameObject().GetComponent(
            U.GameType("ZimboOnlineInventory"));
        Type uiType = U.GameType("ZimboOnlineInventoryUI");
        Component ui = U.Call(uiType, "Create", inventory) as Component;
        Assert.IsNotNull(ui);

        try
        {
            Assert.IsTrue((bool)U.Get(U.Call(ui, "GetDisplayStack", true, -1), "IsEmpty"),
                "Slot ngoài giới hạn không được hiển thị Item.");
            U.Call(ui, "UpdatePendingTransfer");
            U.Set(ui, "transferPending", true);
            U.Set(ui, "pendingTransferDeadline", Time.unscaledTime + 30f);
            U.Call(ui, "UpdatePendingTransfer");
            Assert.IsTrue((bool)U.Get(ui, "transferPending"), "Transfer chưa hết hạn phải tiếp tục chờ.");
            U.Set(ui, "pendingTransferDeadline", Time.unscaledTime - 1f);
            U.Call(ui, "UpdatePendingTransfer");
            Assert.IsFalse((bool)U.Get(ui, "transferPending"), "Transfer quá hạn phải được hủy.");

            U.Call(ui, "ValidateCurrentDrag");
            U.Set(ui, "dragging", true);
            U.Set(ui, "hasSource", false);
            U.Call(ui, "ValidateCurrentDrag");
            Assert.IsTrue((bool)U.Get(ui, "dragging"), "Incomplete drag source is left untouched until it is resolved.");

            U.Set(ui, "hasSource", true);
            U.Set(ui, "inventory", null);
            U.Call(ui, "ValidateCurrentDrag");
            Assert.IsFalse((bool)U.Get(ui, "dragging"), "Missing inventory must cancel the drag.");
            U.Set(ui, "inventory", inventory);

            U.Set(ui, "dragging", true);
            U.Set(ui, "hasSource", true);
            U.Set(ui, "sourceNearby", true);
            U.Set(ui, "nearbySourceItem", null);
            U.Call(ui, "ValidateCurrentDrag");
            Assert.IsFalse((bool)U.Get(ui, "dragging"), "A vanished Nearby item must cancel the drag.");

            U.Set(ui, "dragging", true);
            U.Set(ui, "hasSource", true);
            U.Set(ui, "sourceNearby", false);
            U.Set(ui, "sourceHotbar", true);
            U.Set(ui, "sourceIndex", -1);
            U.Call(ui, "ValidateCurrentDrag");
            Assert.IsFalse((bool)U.Get(ui, "dragging"), "An invalid slot must cancel the drag.");

            U.Call(ui, "ResolvePendingTransfer");
            U.Set(ui, "transferPending", true);
            U.Set(ui, "pendingWorldTransfer", true);
            U.Set(ui, "pendingSourceIndex", -1);
            U.Set(ui, "pendingTargetIndex", -1);
            U.Call(ui, "ResolvePendingTransfer");
            Assert.IsTrue((bool)U.Get(ui, "transferPending"),
                "World transfer không có slot inventory phải chờ kết quả server.");
            U.Call(ui, "ClearPendingTransfer");
            U.Set(ui, "transferPending", true);
            U.Set(ui, "pendingWorldTransfer", true);
            U.Set(ui, "pendingSourceIndex", 999);
            U.Set(ui, "pendingTargetIndex", -1);
            U.Call(ui, "ResolvePendingTransfer");
            Assert.IsFalse((bool)U.Get(ui, "transferPending"),
                "World drop từ slot nguồn đã đổi phải kết thúc trạng thái chờ.");
            U.Set(ui, "transferPending", true);
            U.Set(ui, "pendingWorldTransfer", true);
            U.Set(ui, "pendingSourceIndex", -1);
            U.Set(ui, "pendingTargetIndex", 999);
            U.Call(ui, "ResolvePendingTransfer");
            Assert.IsFalse((bool)U.Get(ui, "transferPending"),
                "World pickup vào slot đích không hợp lệ phải kết thúc trạng thái chờ.");
            U.Set(ui, "transferPending", true);
            U.Set(ui, "pendingWorldTransfer", false);
            U.Set(ui, "pendingSourceIndex", -1);
            U.Set(ui, "pendingTargetIndex", -1);
            U.Call(ui, "ResolvePendingTransfer");
            Assert.IsFalse((bool)U.Get(ui, "transferPending"),
                "Transfer không hợp lệ phải được dọn khỏi trạng thái chờ.");
        }
        finally
        {
            U.Set(ui, "inventory", inventory);
            U.Call(ui, "CancelInteraction", true);
            U.Call(ui, "ClearPendingTransfer");
        }
    }

    [UnityTest]
    public System.Collections.IEnumerator CORE05_StructureStore_SaveRoundTripAndRejectBadVersion()
    {
        yield return U.LoadWorldTime();
        Type storeType = U.GameType("ZimboOnlineStructureStore");
        Component store = U.Call(storeType, "EnsureInstance") as Component;
        Assert.IsNotNull(store);
        string original = (string)U.Call(store, "CaptureWorldState");

        try
        {
            object catalog = U.Get(store, "Catalog");
            System.Collections.IEnumerable pieces = U.Get(catalog, "Pieces") as System.Collections.IEnumerable;
            object piece = null;
            int pieceIndex = -1;
            int index = 0;
            foreach (object candidate in pieces)
            {
                GameObject prefab = U.Get(candidate, "prefab") as GameObject;
                if (prefab)
                {
                    piece = candidate;
                    pieceIndex = index;
                    break;
                }
                index++;
            }
            Assert.IsNotNull(piece, "Build catalog thiếu cấu trúc có Prefab để round-trip.");
            string itemId = (string)U.Get(U.Get(piece, "item"), "ItemId");

            Type documentType = storeType.GetNestedType(
                "StructureDocument", System.Reflection.BindingFlags.NonPublic);
            Type entryType = storeType.GetNestedType(
                "SavedStructure", System.Reflection.BindingFlags.NonPublic);
            object document = Activator.CreateInstance(documentType, true);
            object entry = Activator.CreateInstance(entryType, true);
            U.Set(document, "nextId", 12);
            U.Set(entry, "id", 7);
            U.Set(entry, "itemId", itemId);
            U.Set(entry, "rotation", 5);
            U.Set(entry, "position", new Vector3(22f, 0f, 18f));
            U.Set(entry, "health", 83f);
            U.Set(entry, "open", true);
            U.Set(entry, "ammo", 6);
            (U.Get(document, "entries") as System.Collections.IList).Add(entry);

            U.Call(store, "ApplyWorldState", JsonUtility.ToJson(document));
            Array snapshot = U.Call(store, "Snapshot") as Array;
            Assert.AreEqual(1, snapshot.Length);
            object structure = snapshot.GetValue(0);
            Assert.AreEqual(7, U.Get(structure, "id"));
            Assert.AreEqual((byte)pieceIndex, U.Get(structure, "piece"));
            Assert.AreEqual((byte)1, U.Get(structure, "rotation"),
                "Rotation phải được chuẩn hóa modulo 4.");
            Assert.AreEqual(new Vector3(22f, 0f, 18f), U.Get(structure, "position"));
            Assert.AreEqual(83f, U.Get(structure, "health"));
            Assert.AreEqual(true, U.Get(structure, "open"));
            Assert.AreEqual((short)6, U.Get(structure, "ammo"));
            StringAssert.Contains(itemId, (string)U.Call(store, "CaptureWorldState"));

            Assert.Throws<System.InvalidOperationException>(
                () => U.Call(store, "ApplyWorldState", "{\"version\":2,\"entries\":[]}"));
            Assert.AreEqual(1, ((Array)U.Call(store, "Snapshot")).Length,
                "Save sai version không được xóa trạng thái đang chạy.");

            object unknown = Activator.CreateInstance(documentType, true);
            U.Set(unknown, "nextId", 4);
            object unknownEntry = Activator.CreateInstance(entryType, true);
            U.Set(unknownEntry, "id", 99);
            U.Set(unknownEntry, "itemId", "missing.build.item");
            (U.Get(unknown, "entries") as System.Collections.IList).Add(unknownEntry);
            U.Call(store, "ApplyWorldState", JsonUtility.ToJson(unknown));
            Assert.AreEqual(0, ((Array)U.Call(store, "Snapshot")).Length,
                "Item công trình không còn trong catalog phải được bỏ qua.");
            Assert.AreEqual(4, U.Get(store, "nextId"));
            U.Call(store, "InitializeForNewWorld");
            Assert.AreEqual(1, U.Get(store, "nextId"));
        }
        finally
        {
            U.Call(store, "ApplyWorldState", original);
        }
    }

    [UnityTest]
    public System.Collections.IEnumerator CORE05_Crafting_ChecksLevelWorkbenchMaterialsAndMaxCount()
    {
        yield return U.LoadWorldTime();
        GameObject player = U.LocalPlayerGameObject();
        Type builderType = U.GameType("ZimboOnlinePlayerBuilder");
        Component builder = player.GetComponent(builderType);
        Component inventory = player.GetComponent(U.GameType("ZimboOnlineInventory"));
        Component progression = player.GetComponent(U.GameType("ZimboOnlinePlayerProgression"));
        Assert.IsNotNull(builder);
        Assert.IsNotNull(inventory);
        Assert.IsNotNull(progression);

        Vector3 oldPosition = player.transform.position;
        object database = U.Get(inventory, "database");
        Assert.IsNotNull(database, "Inventory thiếu Item Database.");
        System.Collections.IEnumerable items = U.Get(database, "Items") as System.Collections.IEnumerable;
        object material = null;
        foreach (object candidate in items)
        {
            string category = U.Get(candidate, "Category").ToString();
            if ((category == "Material" || category == "Materials") &&
                (int)U.Get(candidate, "MaxStack") >= 12 &&
                !(bool)U.Get(candidate, "IsCurrency") &&
                !(bool)U.Get(candidate, "IsUpgradeCard"))
            {
                material = candidate;
                break;
            }
        }
        Assert.IsNotNull(material, "Database thiếu nguyên liệu để test công thức.");
        string itemId = (string)U.Get(material, "ItemId");
        int added = 0;

        try
        {
            // Test setup bypasses the async save restore; prepare the server inventory through its public gate.
            U.Call(inventory, "MarkPersistenceReadyServer");
            added = (int)U.Call(inventory, "TryAddItemServer", itemId, 12);
            Assert.AreEqual(12, added, "Host phải có thể thêm nguyên liệu test vào túi.");

            Type recipeType = U.GameType("ZimboRecipeBook+Recipe");
            Type ingredientType = U.GameType("ZimboRecipeBook+Ingredient");
            object recipe = Activator.CreateInstance(recipeType);
            object ingredient = Activator.CreateInstance(ingredientType);
            U.Set(recipe, "result", material);
            U.Set(recipe, "unlockLevel", (int)U.Get(progression, "Level") + 1);
            U.Set(ingredient, "item", material);
            U.Set(ingredient, "amount", 3);
            (U.Get(recipe, "ingredients") as System.Collections.IList).Add(ingredient);
            System.Reflection.MethodInfo canCraft = builderType.GetMethods()
                .First(method => method.Name == "CanCraft" && method.GetParameters().Length == 2);

            player.transform.position = new Vector3(10000f, 0f, 10000f);
            object[] args = { recipe, null };
            Assert.IsFalse((bool)canCraft.Invoke(builder, args));
            Assert.AreEqual("Unlocks at level " + U.Get(recipe, "unlockLevel"), args[1]);
            Assert.IsFalse((bool)U.Call(builder, "IsUnlocked", recipe));

            U.Set(recipe, "unlockLevel", 1);
            U.Set(recipe, "requiresStation", true);
            args = new object[] { recipe, null };
            Assert.IsFalse((bool)canCraft.Invoke(builder, args));
            Assert.AreEqual("Needs a Workbench", args[1]);

            U.Set(recipe, "requiresStation", false);
            Assert.AreEqual(4, U.Call(builder, "MaxCraftable", recipe));
            U.Set(ingredient, "amount", 20);
            args = new object[] { recipe, null };
            Assert.IsFalse((bool)canCraft.Invoke(builder, args));
            Assert.AreEqual("Missing materials", args[1]);

            U.Set(ingredient, "amount", 3);
            Assert.IsTrue((bool)canCraft.Invoke(builder, new object[] { recipe, null }));
            Assert.IsTrue((bool)U.Call(builder, "CanCraft", recipe),
                "The public convenience check must match the detailed crafting check.");
            Assert.IsTrue((bool)U.Call(builder, "IsUnlocked", (object)null),
                "Recipe null không yêu cầu cấp mở khóa.");

            int feedbackCount = 0;
            bool feedbackSuccess = true;
            string feedbackMessage = null;
            Action<bool, string> captureFeedback = (success, message) =>
            {
                feedbackCount++;
                feedbackSuccess = success;
                feedbackMessage = message;
            };
            System.Reflection.EventInfo feedbackEvent = builderType.GetEvent("Feedback");
            feedbackEvent.AddEventHandler(builder, captureFeedback);
            try
            {
                U.Call(builder, "FeedbackRpc", false, "coverage rejection");
                Assert.AreEqual(1, feedbackCount);
                Assert.IsFalse(feedbackSuccess);
                Assert.AreEqual("coverage rejection", feedbackMessage);

                object rpcParams = Activator.CreateInstance(U.GameType("Unity.Netcode.RpcParams"));
                U.Call(builder, "CraftRpc", -1, 1, rpcParams);
                U.Call(builder, "CraftRpc", int.MaxValue, 1, rpcParams);
            }
            finally
            {
                feedbackEvent.RemoveEventHandler(builder, captureFeedback);
            }

            U.Set(recipe, "result", null);
            args = new object[] { recipe, null };
            Assert.IsFalse((bool)canCraft.Invoke(builder, args));
            Assert.AreEqual("Unknown recipe", args[1]);
        }
        finally
        {
            if (added > 0)
                U.Call(inventory, "TryRemoveItemServer", itemId, added);
            player.transform.position = oldPosition;
        }
    }

    [UnityTest]
    public System.Collections.IEnumerator CORE05_OnlineBuilder_TogglesBuildModeAndRejectsInvalidPieces()
    {
        yield return U.LoadWorldTime();
        GameObject player = U.LocalPlayerGameObject();
        Type builderType = U.GameType("ZimboOnlinePlayerBuilder");
        Component builder = player.GetComponent(builderType);
        Assert.IsNotNull(builder);

        try
        {
            Assert.AreEqual(0, U.Call(builder, "CountFor", -1));
            U.Call(builder, "SelectPiece", -1);
            U.Call(builder, "SelectPiece", 9999);

            U.Call(builder, "SetBuildMode", true);
            Assert.IsTrue((bool)U.Get(builder, "BuildMode"));
            Assert.AreEqual((bool)U.Get(builder, "IsOwner"),
                U.Get(builderType, "LocalBuildModeActive"));

            U.Call(builder, "SetBuildMode", false);
            Assert.IsFalse((bool)U.Get(builder, "BuildMode"));
            Assert.IsFalse((bool)U.Get(builderType, "LocalBuildModeActive"));
        }
        finally
        {
            U.Call(builder, "SetBuildMode", false);
        }
    }

    [UnityTest]
    public System.Collections.IEnumerator CORE05_OnlineBuilder_CreatesAndMovesBuildGhost()
    {
        yield return U.LoadWorldTime();
        GameObject player = U.LocalPlayerGameObject();
        Type builderType = U.GameType("ZimboOnlinePlayerBuilder");
        Type storeType = U.GameType("ZimboOnlineStructureStore");
        Component builder = player.GetComponent(builderType);
        Component store = U.Call(storeType, "EnsureInstance") as Component;
        Assert.IsNotNull(builder);
        Assert.IsNotNull(store);

        object previousGhost = U.Get(builder, "ghost");
        object previousMaterial = U.Get(builder, "ghostMaterial");
        int previousPiece = (int)U.Get(builder, "selectedPiece");
        int previousGhostPiece = (int)U.Get(builder, "ghostPiece");
        bool previousValidity = (bool)U.Get(builder, "ghostValid");
        GameObject createdGhost = null;
        Material createdMaterial = null;
        try
        {
            object catalog = U.Get(store, "Catalog");
            IEnumerable pieces = U.Get(catalog, "Pieces") as IEnumerable;
            int selected = -1;
            int index = 0;
            foreach (object piece in pieces)
            {
                GameObject prefab = U.Get(piece, "prefab") as GameObject;
                if (prefab)
                {
                    selected = index;
                    break;
                }
                index++;
            }
            Assert.GreaterOrEqual(selected, 0,
                "The build catalog needs at least one prefab-backed structure.");

            U.Set(builder, "selectedPiece", selected);
            U.Set(builder, "ghostPiece", -1);
            U.Set(builder, "ghostValid", true);
            Vector3 firstPosition = player.transform.position + Vector3.forward * 2f;
            U.Call(builder, "UpdateGhost", store, firstPosition);
            createdGhost = U.Get(builder, "ghost") as GameObject;
            createdMaterial = U.Get(builder, "ghostMaterial") as Material;
            Assert.IsNotNull(createdGhost);
            Assert.AreEqual("BuildGhost", createdGhost.name);
            Assert.IsTrue(createdGhost.activeSelf);
            Assert.IsNotNull(createdMaterial);

            Vector3 secondPosition = firstPosition + Vector3.right * 4f;
            float oldDistance = Vector3.Distance(createdGhost.transform.position, secondPosition);
            U.Call(builder, "UpdateGhost", store, secondPosition);
            Assert.Less(Vector3.Distance(createdGhost.transform.position, secondPosition), oldDistance,
                "Repeated ghost updates interpolate toward the latest snapped placement point.");

            foreach (Renderer renderer in createdGhost.GetComponentsInChildren<Renderer>(true))
            {
                foreach (Material material in renderer.sharedMaterials)
                    Assert.AreSame(createdMaterial, material,
                        "Ghost materials are replaced with the shared transparent preview material.");
                Assert.AreEqual(UnityEngine.Rendering.ShadowCastingMode.Off, renderer.shadowCastingMode);
            }
        }
        finally
        {
            U.Set(builder, "ghost", previousGhost);
            U.Set(builder, "ghostMaterial", previousMaterial);
            U.Set(builder, "selectedPiece", previousPiece);
            U.Set(builder, "ghostPiece", previousGhostPiece);
            U.Set(builder, "ghostValid", previousValidity);
            if (createdGhost)
                UnityEngine.Object.DestroyImmediate(createdGhost);
            if (createdMaterial && createdMaterial != previousMaterial)
                UnityEngine.Object.DestroyImmediate(createdMaterial);
        }
    }

    [UnityTest]
    public System.Collections.IEnumerator CORE05_SaveSystem_SaveNowGhiFileVaGiuBanBackup()
    {
        yield return U.LoadWorldTime();
        Type saveType = U.GameType("ZimboWorldSaveSystem");
        MonoBehaviour save = U.Get(saveType, "Instance") as MonoBehaviour;
        Assert.IsNotNull(save, "Host phải có SaveSystem sẵn sàng.");
        Assert.IsTrue((bool)U.Get(save, "IsReady"), "SaveSystem Host phải được cấp quyền ghi.");

        string originalDirectory = (string)U.Get(save, "worldsDirectory");
        string testDirectory = System.IO.Path.Combine(
            System.IO.Path.GetTempPath(), "ZimboWriteCoverage_" + Guid.NewGuid().ToString("N"));
        bool originalReadOnly = (bool)U.Get(save, "readOnlyNetworkClientMode");
        bool originalOnline = (bool)U.Get(save, "onlineScene");
        bool originalAuthorized = (bool)U.Get(save, "serverStorageAuthorized");
        bool originalReady = (bool)U.Get(save, "isReady");
        bool originalSwitching = (bool)U.Get(save, "isSwitchingWorld");
        System.IO.Directory.CreateDirectory(testDirectory);

        try
        {
            U.Set(save, "worldsDirectory", testDirectory);
            U.Set(save, "isSwitchingWorld", true);
            Assert.IsFalse((bool)U.Call(save, "SaveNow"),
                "SaveNow must reject writes while a World transition is in progress.");
            U.Set(save, "isSwitchingWorld", false);
            U.Set(save, "isReady", false);
            Assert.IsFalse((bool)U.Call(save, "SaveNow"),
                "SaveNow must reject writes before World participants are ready.");
            U.Set(save, "isReady", originalReady);
            U.Set(save, "readOnlyNetworkClientMode", true);
            Assert.IsFalse((bool)U.Call(save, "SaveNow"),
                "A read-only network client must never write a World Save.");
            U.Set(save, "readOnlyNetworkClientMode", false);
            Assert.IsTrue((bool)U.Call(save, "SaveNow"),
                "SaveNow phải ghi snapshot Host thành công.");
            string activeId = (string)U.Get(save, "WorldId");
            Assert.IsTrue(System.IO.File.Exists(
                System.IO.Path.Combine(testDirectory, activeId + ".json")));

            Type documentType = U.GameType("ZimboWorldSaveDocument");
            object document = Activator.CreateInstance(documentType);
            string id = Guid.NewGuid().ToString("N");
            U.Set(document, "worldId", id);
            U.Set(document, "worldName", "first write");
            U.Set(document, "worldSeed", 17);
            U.Call(save, "WriteDocument", document);
            U.Set(document, "worldName", "second write");
            U.Call(save, "WriteDocument", document);
            string primary = System.IO.Path.Combine(testDirectory, id + ".json");
            string backup = System.IO.Path.Combine(testDirectory, id + ".backup.json");
            MethodInfo getWorldPath = saveType.GetMethod("GetWorldPath",
                BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.AreEqual(primary, getWorldPath.Invoke(save, new object[] { id }),
                "Valid world IDs must map to their own save file.");
            System.Reflection.TargetInvocationException pathError = Assert.Throws<System.Reflection.TargetInvocationException>(
                () => getWorldPath.Invoke(save, new object[] { "invalid-world-id" }));
            Assert.IsInstanceOf<System.ArgumentException>(pathError.InnerException,
                "Invalid IDs must be rejected before creating a filesystem path.");
            Assert.IsTrue(System.IO.File.Exists(primary));
            Assert.IsTrue(System.IO.File.Exists(backup),
                "Ghi lần hai phải giữ bản Save hợp lệ trước đó.");
            StringAssert.Contains("first write", System.IO.File.ReadAllText(backup));

            System.IO.File.WriteAllText(primary, "corrupt primary");
            UnityEngine.TestTools.LogAssert.Expect(LogType.Warning,
                new System.Text.RegularExpressions.Regex("\\[Zimbo Save\\] (Document null|Không đọc được file)"));
            U.Call(save, "WriteDocument", document);
            StringAssert.Contains("second write", System.IO.File.ReadAllText(primary),
                "A valid document must replace the corrupt primary.");
            StringAssert.Contains("first write", System.IO.File.ReadAllText(backup),
                "Recovering a corrupt primary must preserve the known-good backup.");
            Assert.AreEqual(1, System.IO.Directory.GetFiles(testDirectory, id + ".json.corrupt-*").Length,
                "The rejected primary should be retained for diagnosis.");

            System.IO.File.Delete(backup);
            System.IO.File.WriteAllText(primary, "corrupt primary without backup");
            UnityEngine.TestTools.LogAssert.Expect(LogType.Warning,
                new System.Text.RegularExpressions.Regex("\\[Zimbo Save\\] (Document null|Không đọc được file)"));
            U.Call(save, "WriteDocument", document);
            StringAssert.Contains("second write", System.IO.File.ReadAllText(backup),
                "When no backup exists, recovery should seed it from the new valid primary.");

            object invalidDocument = Activator.CreateInstance(documentType);
            U.Set(invalidDocument, "worldId", id);
            U.Set(invalidDocument, "worldName", "invalid seed");
            U.Set(invalidDocument, "worldSeed", 0);
            UnityEngine.TestTools.LogAssert.Expect(LogType.Warning,
                new System.Text.RegularExpressions.Regex("Seed hoặc danh sách.*không hợp lệ"));
            Assert.Throws<System.IO.IOException>(
                () => U.Call(save, "WriteDocument", invalidDocument),
                "Không được thay Save hợp lệ bằng document không thể đọc lại.");
            StringAssert.Contains("second write", System.IO.File.ReadAllText(primary));

            U.Set(save, "readOnlyNetworkClientMode", true);
            Assert.Throws<System.InvalidOperationException>(
                () => U.Call(save, "WriteDocument", document),
                "Client không được ghi Save.");

            U.Set(save, "readOnlyNetworkClientMode", false);
            U.Set(save, "onlineScene", true);
            U.Set(save, "serverStorageAuthorized", false);
            Assert.IsFalse((bool)U.Call(save, "CanAccessStorage"),
                "Online chưa được Server cấp quyền phải khóa Save.");
            U.Set(save, "serverStorageAuthorized", true);
            Assert.IsTrue((bool)U.Call(save, "CanAccessStorage"));
            U.Set(save, "onlineScene", false);
            U.Set(save, "serverStorageAuthorized", false);
            Assert.IsTrue((bool)U.Call(save, "CanAccessStorage"),
                "Offline không phụ thuộc cờ cấp quyền Server.");

            U.Set(save, "pendingSoonSave", -1f);
            U.Call(saveType, "RequestSaveSoon", 0.2f);
            Assert.AreEqual(0.5f, U.Get(save, "pendingSoonSave"));
            U.Call(saveType, "RequestSaveSoon", 1f);
            Assert.AreEqual(0.5f, U.Get(save, "pendingSoonSave"),
                "Yêu cầu trễ hơn không được trì hoãn Save đã hẹn.");

            string blockedDirectory = System.IO.Path.Combine(testDirectory, "file-is-not-directory");
            System.IO.File.WriteAllText(blockedDirectory, "blocked");
            U.Set(save, "worldsDirectory", blockedDirectory);
            UnityEngine.TestTools.LogAssert.Expect(LogType.Error,
                new System.Text.RegularExpressions.Regex("\\[Zimbo Save\\] Lưu World thất bại"));
            Assert.IsFalse((bool)U.Call(save, "SaveNow"),
                "Lỗi filesystem phải được SaveNow báo thất bại thay vì ném ra ngoài.");
            U.Set(save, "worldsDirectory", testDirectory);
        }
        finally
        {
            U.Set(save, "worldsDirectory", originalDirectory);
            U.Set(save, "readOnlyNetworkClientMode", originalReadOnly);
            U.Set(save, "onlineScene", originalOnline);
            U.Set(save, "serverStorageAuthorized", originalAuthorized);
            U.Set(save, "isReady", originalReady);
            U.Set(save, "isSwitchingWorld", originalSwitching);
            if (System.IO.Directory.Exists(testDirectory))
                System.IO.Directory.Delete(testDirectory, true);
        }
    }

    [UnityTest]
    public System.Collections.IEnumerator CORE05_SaveSystem_UpdateRunsQueuedAndPeriodicAutoSaves()
    {
        yield return U.LoadWorldTime();
        Type saveType = U.GameType("ZimboWorldSaveSystem");
        MonoBehaviour save = U.Get(saveType, "Instance") as MonoBehaviour;
        Assert.IsNotNull(save);

        string originalDirectory = (string)U.Get(save, "worldsDirectory");
        float originalInterval = (float)U.Get(save, "autoSaveIntervalSeconds");
        float originalTimer = (float)U.Get(save, "autoSaveTimer");
        float originalPending = (float)U.Get(save, "pendingSoonSave");
        bool originalEnabled = (bool)U.Get(save, "enableAutoSave");
        bool originalReady = (bool)U.Get(save, "isReady");
        bool originalSwitching = (bool)U.Get(save, "isSwitchingWorld");
        bool componentEnabled = save.enabled;
        string testDirectory = System.IO.Path.Combine(
            System.IO.Path.GetTempPath(), "ZimboAutoSaveCoverage_" + Guid.NewGuid().ToString("N"));
        System.IO.Directory.CreateDirectory(testDirectory);

        try
        {
            save.enabled = false;
            U.Set(save, "worldsDirectory", testDirectory);
            U.Set(save, "enableAutoSave", true);
            U.Set(save, "autoSaveIntervalSeconds", 120f);
            U.Set(save, "autoSaveTimer", 0f);
            U.Set(save, "pendingSoonSave", 0f);
            yield return new WaitForSecondsRealtime(0.05f);
            U.Call(save, "Update");
            string worldId = (string)U.Get(save, "WorldId");
            string worldFile = System.IO.Path.Combine(testDirectory, worldId + ".json");
            Assert.IsTrue(System.IO.File.Exists(worldFile),
                "A queued important change must trigger SaveNow from Update.");
            Assert.AreEqual(0f, (float)U.Get(save, "autoSaveTimer"), 0.01f,
                "A successful queued save resets the periodic timer.");

            System.IO.File.Delete(worldFile);
            U.Set(save, "pendingSoonSave", -1f);
            U.Set(save, "autoSaveTimer", 31f);
            yield return new WaitForSecondsRealtime(0.05f);
            U.Call(save, "Update");
            Assert.IsTrue(System.IO.File.Exists(worldFile),
                "The periodic timer is capped at 30 seconds even for old 120-second scene settings.");
            Assert.AreEqual(0f, (float)U.Get(save, "autoSaveTimer"), 0.01f);

            U.Set(save, "enableAutoSave", false);
            U.Set(save, "autoSaveTimer", 4f);
            U.Call(save, "Update");
            Assert.AreEqual(4f, (float)U.Get(save, "autoSaveTimer"), 0.01f,
                "Disabled automatic saving must leave the timer untouched.");

            U.Set(save, "enableAutoSave", true);
            U.Set(save, "autoSaveIntervalSeconds", 0f);
            U.Call(save, "Update");
            Assert.AreEqual(4f, (float)U.Get(save, "autoSaveTimer"), 0.01f,
                "A non-positive interval disables periodic saves.");

            U.Set(save, "autoSaveIntervalSeconds", 30f);
            U.Set(save, "isSwitchingWorld", true);
            U.Call(save, "Update");
            Assert.AreEqual(4f, (float)U.Get(save, "autoSaveTimer"), 0.01f,
                "Saving must pause during a world switch.");
            U.Set(save, "isSwitchingWorld", false);
            U.Set(save, "isReady", false);
            U.Call(save, "Update");
            Assert.AreEqual(4f, (float)U.Get(save, "autoSaveTimer"), 0.01f,
                "Saving must remain idle before startup participants finish loading.");
        }
        finally
        {
            U.Set(save, "worldsDirectory", originalDirectory);
            U.Set(save, "autoSaveIntervalSeconds", originalInterval);
            U.Set(save, "autoSaveTimer", originalTimer);
            U.Set(save, "pendingSoonSave", originalPending);
            U.Set(save, "enableAutoSave", originalEnabled);
            U.Set(save, "isReady", originalReady);
            U.Set(save, "isSwitchingWorld", originalSwitching);
            save.enabled = componentEnabled;
            if (System.IO.Directory.Exists(testDirectory))
                System.IO.Directory.Delete(testDirectory, true);
        }
    }

    [UnityTest]
    public System.Collections.IEnumerator CORE05_SaveSystem_PreparesDedicatedServerWorldBeforeAcceptingClients()
    {
        Type saveType = U.GameType("ZimboWorldSaveSystem");
        GameObject root = new GameObject("Dedicated Server Save Coverage");
        root.SetActive(false);
        Component save = root.AddComponent(saveType);
        string directory = System.IO.Path.Combine(
            System.IO.Path.GetTempPath(), "ZimboDedicatedSaveCoverage_" + Guid.NewGuid().ToString("N"));
        const string serverKey = "Zimbo.Server.ActiveWorldId.V1";
        bool hadServerChoice = PlayerPrefs.HasKey(serverKey);
        string originalServerChoice = PlayerPrefs.GetString(serverKey, string.Empty);
        System.IO.Directory.CreateDirectory(directory);

        try
        {
            PlayerPrefs.DeleteKey(serverKey);
            U.Set(save, "worldsDirectory", directory);
            U.Set(save, "onlineScene", true);
            U.Set(save, "serverStoragePrepared", false);
            U.Set(save, "startupParticipantsRegistered", true);

            Assert.IsTrue((bool)U.Call(save, "PrepareDedicatedServerNewWorld", "  Dedicated Coverage  "));
            Assert.IsTrue((bool)U.Get(save, "IsReady"));
            Assert.AreEqual("Dedicated Coverage", U.Get(save, "WorldName"));
            string worldId = (string)U.Get(save, "WorldId");
            Assert.IsTrue(System.IO.File.Exists(System.IO.Path.Combine(directory, worldId + ".json")),
                "The dedicated server must persist its initial world before accepting clients.");

            Assert.IsTrue((bool)U.Call(save, "PrepareDedicatedServer", worldId),
                "Retrying startup for the already prepared world should remain idempotent.");
            U.Set(save, "onlineScene", false);
            Assert.IsFalse((bool)U.Call(save, "PrepareDedicatedServer", worldId),
                "Dedicated storage cannot be prepared from the offline scene.");
            U.Set(save, "onlineScene", true);
            U.Set(save, "readOnlyNetworkClientMode", true);
            Assert.IsFalse((bool)U.Call(save, "PrepareDedicatedServer", worldId),
                "A read-only network client cannot prepare server storage.");
            U.Set(save, "readOnlyNetworkClientMode", false);
            U.Set(save, "isReady", false);
            Assert.IsFalse((bool)U.Call(save, "PrepareDedicatedServer", worldId),
                "A prepared server cannot accept another start until storage is ready.");
            U.Set(save, "isReady", true);
            Assert.IsTrue((bool)U.Call(save, "PrepareDedicatedServer", string.Empty),
                "Retry with no explicit World ID should reuse the prepared World.");
            UnityEngine.TestTools.LogAssert.Expect(LogType.Error,
                new System.Text.RegularExpressions.Regex("World đã được chuẩn bị"));
            Assert.IsFalse((bool)U.Call(save, "PrepareDedicatedServer", Guid.NewGuid().ToString("N")),
                "A prepared server session cannot silently switch to another world.");
            Assert.IsFalse((bool)U.Call(save, "PrepareDedicatedServerNewWorld", "Second World"),
                "A server session can prepare only one world.");

            PlayerPrefs.SetString(serverKey, Guid.NewGuid().ToString("N"));
            U.Set(save, "serverStoragePrepared", false);
            U.Set(save, "isReady", false);
            U.Set(save, "saveBlocked", false);
            UnityEngine.TestTools.LogAssert.Expect(LogType.Warning,
                new System.Text.RegularExpressions.Regex("Khôi phục lựa chọn Server World không còn tồn tại"));
            U.Call(save, "InitializeWorldStorage", string.Empty, true);
            Assert.AreEqual(worldId, U.Get(save, "WorldId"),
                "With one valid world available, startup should recover a stale saved server selection.");
        }
        finally
        {
            if (hadServerChoice)
                PlayerPrefs.SetString(serverKey, originalServerChoice);
            else
                PlayerPrefs.DeleteKey(serverKey);
            PlayerPrefs.Save();
            UnityEngine.Object.DestroyImmediate(root);
            if (System.IO.Directory.Exists(directory))
                System.IO.Directory.Delete(directory, true);
        }
        yield return null;
    }

    [UnityTest]
    public System.Collections.IEnumerator CORE05_SaveSystem_InitializesEmptyAndAmbiguousStorageSafely()
    {
        Type saveType = U.GameType("ZimboWorldSaveSystem");
        GameObject root = new GameObject("Save storage initialization coverage");
        root.SetActive(false);
        Component save = root.AddComponent(saveType);
        string directory = System.IO.Path.Combine(
            System.IO.Path.GetTempPath(), "ZimboStorageInitCoverage_" + Guid.NewGuid().ToString("N"));
        const string offlineKey = "Zimbo.ActiveWorldId.V1";
        const string serverKey = "Zimbo.Server.ActiveWorldId.V1";
        bool hadOfflineChoice = PlayerPrefs.HasKey(offlineKey);
        string originalOfflineChoice = PlayerPrefs.GetString(offlineKey, string.Empty);
        bool hadServerChoice = PlayerPrefs.HasKey(serverKey);
        string originalServerChoice = PlayerPrefs.GetString(serverKey, string.Empty);
        bool originalReadOnly = (bool)U.Get(save, "readOnlyNetworkClientMode");
        bool originalOnline = (bool)U.Get(save, "onlineScene");
        bool originalAuthorized = (bool)U.Get(save, "serverStorageAuthorized");
        System.IO.Directory.CreateDirectory(directory);

        try
        {
            U.Set(save, "worldsDirectory", directory);
            U.Set(save, "readOnlyNetworkClientMode", false);
            U.Set(save, "onlineScene", false);
            U.Set(save, "serverStorageAuthorized", false);
            U.Set(save, "saveBlocked", false);
            U.Set(save, "isReady", false);
            U.Set(save, "currentDocument", null);
            PlayerPrefs.SetString(offlineKey, string.Empty);
            PlayerPrefs.SetString(serverKey, string.Empty);

            U.Call(save, "InitializeWorldStorage", string.Empty, false);
            Assert.IsTrue((bool)U.Get(save, "IsReady"));
            Assert.AreEqual("World 1", U.Get(save, "WorldName"));
            string firstId = (string)U.Get(save, "WorldId");
            Assert.IsTrue(System.IO.File.Exists(System.IO.Path.Combine(directory, firstId + ".json")),
                "An empty offline storage should create its first world and persist it.");

            Assert.IsTrue((bool)U.Call(save, "CreateNewWorld", "Second stored world"));
            PlayerPrefs.SetString(offlineKey, string.Empty);
            PlayerPrefs.SetString(serverKey, string.Empty);
            U.Set(save, "currentDocument", null);
            U.Set(save, "isReady", false);
            U.Set(save, "saveBlocked", false);
            U.Call(save, "InitializeWorldStorage", string.Empty, false);
            IList worlds = U.Call(save, "GetWorlds") as IList;
            Assert.AreEqual(2, worlds.Count);
            Assert.AreEqual(U.Get(worlds[0], "worldId"), U.Get(save, "WorldId"),
                "Offline startup with no saved selection loads the most recently saved world.");

            PlayerPrefs.SetString(offlineKey, string.Empty);
            PlayerPrefs.SetString(serverKey, string.Empty);
            U.Set(save, "onlineScene", true);
            U.Set(save, "serverStorageAuthorized", true);
            U.Set(save, "currentDocument", null);
            U.Set(save, "isReady", false);
            U.Set(save, "saveBlocked", false);
            UnityEngine.TestTools.LogAssert.Expect(LogType.Error,
                new System.Text.RegularExpressions.Regex("Có nhiều World hợp lệ"));
            U.Call(save, "InitializeWorldStorage", string.Empty, true);
            Assert.IsTrue((bool)U.Get(save, "saveBlocked"),
                "Dedicated startup must require an explicit selection when multiple worlds exist.");

            foreach (string path in System.IO.Directory.GetFiles(directory, "*.json"))
                System.IO.File.Delete(path);
            System.IO.File.WriteAllText(System.IO.Path.Combine(directory, "broken.json"), "not a world save");
            U.Set(save, "onlineScene", false);
            U.Set(save, "serverStorageAuthorized", false);
            U.Set(save, "saveBlocked", false);
            U.Set(save, "isReady", false);
            PlayerPrefs.SetString(offlineKey, string.Empty);
            UnityEngine.TestTools.LogAssert.Expect(LogType.Error,
                new System.Text.RegularExpressions.Regex("Có dữ liệu World nhưng không đọc được"));
            U.Call(save, "InitializeWorldStorage", string.Empty, false);
            Assert.IsTrue((bool)U.Get(save, "saveBlocked"),
                "Corrupt save files must block startup rather than be overwritten by a new world.");
        }
        finally
        {
            if (hadOfflineChoice) PlayerPrefs.SetString(offlineKey, originalOfflineChoice);
            else PlayerPrefs.DeleteKey(offlineKey);
            if (hadServerChoice) PlayerPrefs.SetString(serverKey, originalServerChoice);
            else PlayerPrefs.DeleteKey(serverKey);
            PlayerPrefs.Save();
            UnityEngine.Object.DestroyImmediate(root);
            if (System.IO.Directory.Exists(directory))
                System.IO.Directory.Delete(directory, true);
        }
        yield return null;
    }

    [UnityTest]
    public System.Collections.IEnumerator CORE05_SaveSystem_ListsAndDeletesOnlyInactiveWorldFiles()
    {
        Type saveType = U.GameType("ZimboWorldSaveSystem");
        GameObject root = new GameObject("Save list and delete coverage");
        root.SetActive(false);
        Component save = root.AddComponent(saveType);
        string directory = System.IO.Path.Combine(
            System.IO.Path.GetTempPath(), "ZimboSaveListCoverage_" + Guid.NewGuid().ToString("N"));
        const string offlineKey = "Zimbo.ActiveWorldId.V1";
        bool hadChoice = PlayerPrefs.HasKey(offlineKey);
        string originalChoice = PlayerPrefs.GetString(offlineKey, string.Empty);
        System.IO.Directory.CreateDirectory(directory);

        try
        {
            U.Set(save, "worldsDirectory", directory);
            U.Set(save, "onlineScene", false);
            U.Set(save, "readOnlyNetworkClientMode", false);
            U.Set(save, "serverStorageAuthorized", false);
            U.Set(save, "saveBlocked", false);
            U.Set(save, "isReady", false);
            U.Set(save, "currentDocument", null);
            PlayerPrefs.SetString(offlineKey, string.Empty);
            Assert.IsTrue((bool)U.Call(save, "CreateNewWorld", "World to keep"));
            string keepId = (string)U.Get(save, "WorldId");
            Assert.IsTrue((bool)U.Call(save, "CreateNewWorld", "World to delete"));
            string deleteId = (string)U.Get(save, "WorldId");
            Assert.AreNotEqual(keepId, deleteId);

            string tmpId = Guid.NewGuid().ToString("N");
            System.IO.File.WriteAllText(System.IO.Path.Combine(directory, "not-a-guid.json"), "{}");
            System.IO.File.WriteAllText(System.IO.Path.Combine(directory, tmpId + ".tmp.json"), "{}");
            IList worlds = U.Call(save, "GetWorlds") as IList;
            Assert.AreEqual(2, worlds.Count,
                "Primary and backup files should deduplicate; invalid IDs and temporary files are ignored.");

            Assert.IsFalse((bool)U.Call(save, "DeleteWorld", "not-a-guid"));
            Assert.IsFalse((bool)U.Call(save, "DeleteWorld", deleteId),
                "The currently loaded world cannot be deleted.");
            U.Set(save, "isReady", false);
            Assert.IsFalse((bool)U.Call(save, "DeleteWorld", keepId),
                "World files cannot be deleted before SaveSystem is ready.");
            U.Set(save, "isReady", true);

            U.Set(save, "readOnlyNetworkClientMode", true);
            Assert.AreEqual(0, (U.Call(save, "GetWorlds") as IList).Count,
                "A read-only network client cannot enumerate local saves.");
            Assert.IsFalse((bool)U.Call(save, "DeleteWorld", keepId));
            U.Set(save, "readOnlyNetworkClientMode", false);

            Assert.IsTrue((bool)U.Call(save, "DeleteWorld", keepId));
            Assert.IsFalse(System.IO.File.Exists(System.IO.Path.Combine(directory, keepId + ".json")));
            Assert.IsFalse(System.IO.File.Exists(System.IO.Path.Combine(directory, keepId + ".backup.json")));
            Assert.AreEqual(1, (U.Call(save, "GetWorlds") as IList).Count);
        }
        finally
        {
            if (hadChoice) PlayerPrefs.SetString(offlineKey, originalChoice);
            else PlayerPrefs.DeleteKey(offlineKey);
            PlayerPrefs.Save();
            UnityEngine.Object.DestroyImmediate(root);
            if (System.IO.Directory.Exists(directory))
                System.IO.Directory.Delete(directory, true);
        }
        yield return null;
    }

    [UnityTest]
    public System.Collections.IEnumerator CORE05_SaveSystem_ChuyenWorldThanhCongVaRollbackKhiStateLoi()
    {
        yield return U.LoadWorldTime();
        Type saveType = U.GameType("ZimboWorldSaveSystem");
        Component save = U.Get(saveType, "Instance") as Component;
        Assert.IsNotNull(save);
        string originalId = (string)U.Get(save, "WorldId");
        string originalDirectory = (string)U.Get(save, "worldsDirectory");
        Component worldTime = UnityEngine.Object.FindFirstObjectByType(U.GameType("ZimboWorldTime")) as Component;
        string worldTimeKey = (string)U.Get(worldTime, "SaveKey");
        System.Collections.IDictionary storedStates = U.Get(save, "storedStates") as System.Collections.IDictionary;
        string originalWorldTimeState = storedStates[worldTimeKey] as string;
        object originalBlocked = U.Get(save, "saveBlocked");
        object originalSwitching = U.Get(save, "isSwitchingWorld");
        string testDirectory = System.IO.Path.Combine(
            System.IO.Path.GetTempPath(), "ZimboSwitchCoverage_" + Guid.NewGuid().ToString("N"));
        System.IO.Directory.CreateDirectory(testDirectory);

        try
        {
            U.Set(save, "worldsDirectory", testDirectory);
            U.Set(save, "saveBlocked", true);
            Assert.IsFalse((bool)U.Call(save, "SwitchToDocument", null, false),
                "A blocked SaveSystem must reject a World switch before mutating state.");
            U.Set(save, "saveBlocked", false);
            U.Set(save, "isSwitchingWorld", true);
            Assert.IsFalse((bool)U.Call(save, "SwitchToDocument", null, false),
                "Reentrant World switches must be rejected.");
            U.Set(save, "isSwitchingWorld", false);
            Assert.IsTrue((bool)U.Call(save, "SaveNow"),
                "Phải snapshot World cũ trước khi đổi World.");
            Assert.IsTrue((bool)U.Call(save, "CreateNewWorld", "  Coverage World  "));
            string createdId = (string)U.Get(save, "WorldId");
            Assert.AreNotEqual(originalId, createdId);
            Assert.AreEqual("Coverage World", U.Get(save, "WorldName"));
            Assert.IsTrue((bool)U.Get(save, "IsReady"));

            Assert.IsFalse((bool)U.Call(save, "LoadWorld", "not-a-guid"),
                "World ID không hợp lệ phải bị từ chối.");
            Assert.IsTrue((bool)U.Call(save, "LoadWorld", originalId),
                "Save cũ phải tải lại sau khi chuyển World.");
            Assert.AreEqual(originalId, U.Get(save, "WorldId"));

            string badId = Guid.NewGuid().ToString("N");
            string badPath = System.IO.Path.Combine(testDirectory, badId + ".json");
            System.IO.File.WriteAllText(badPath,
                "{\"version\":1,\"worldId\":\"" + badId + "\",\"worldSeed\":5," +
                "\"entries\":[{\"key\":\"core.world-time\",\"json\":\"bad-state\"}]}");

            storedStates.Remove(worldTimeKey);

            UnityEngine.TestTools.LogAssert.Expect(
                LogType.Error,
                new System.Text.RegularExpressions.Regex("\\[Zimbo Save\\] Chuyển World thất bại"));
            Assert.IsFalse((bool)U.Call(save, "LoadWorld", badId),
                "Participant từ chối dữ liệu phải làm giao dịch đổi World rollback.");
            Assert.AreEqual(originalId, U.Get(save, "WorldId"));
            Assert.IsTrue((bool)U.Get(save, "IsReady"),
                "Rollback thành công phải giữ SaveSystem hoạt động.");
            U.Call(worldTime, "ApplyWorldState", originalWorldTimeState);
            storedStates[worldTimeKey] = originalWorldTimeState;
        }
        finally
        {
            if (worldTime && !storedStates.Contains(worldTimeKey))
            {
                U.Call(worldTime, "ApplyWorldState", originalWorldTimeState);
                storedStates[worldTimeKey] = originalWorldTimeState;
            }

            if ((string)U.Get(save, "WorldId") != originalId &&
                System.IO.Directory.Exists(testDirectory))
            {
                U.Call(save, "LoadWorld", originalId);
            }

            U.Set(save, "worldsDirectory", originalDirectory);
            U.Set(save, "saveBlocked", originalBlocked);
            U.Set(save, "isSwitchingWorld", originalSwitching);
            if (System.IO.Directory.Exists(testDirectory))
                System.IO.Directory.Delete(testDirectory, true);
        }
    }

    [Test]
    public void CORE05_SaveSystem_TryReadFileTuChoiDocumentLoiVaNhanDocumentHopLe()
    {
        Type saveType = U.GameType("ZimboWorldSaveSystem");
        System.Reflection.MethodInfo read = saveType.GetMethod(
            "TryReadFile", System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.NonPublic);
        string directory = System.IO.Path.Combine(
            System.IO.Path.GetTempPath(), "ZimboReadCoverage_" + Guid.NewGuid().ToString("N"));
        System.IO.Directory.CreateDirectory(directory);
        string path = System.IO.Path.Combine(directory, "world.json");
        string id = Guid.NewGuid().ToString("N");
        int version = (int)saveType.GetField(
            "SaveVersion", System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.Public |
            System.Reflection.BindingFlags.NonPublic).GetRawConstantValue();

        bool Read(string expectedId)
        {
            object[] args = { path, expectedId, null };
            return (bool)read.Invoke(null, args);
        }

        void Reject(string json, string warningPattern)
        {
            System.IO.File.WriteAllText(path, json);
            UnityEngine.TestTools.LogAssert.Expect(LogType.Warning,
                new System.Text.RegularExpressions.Regex(warningPattern));
            Assert.IsFalse(Read(id));
        }

        try
        {
            Assert.IsFalse(Read(id), "File không tồn tại không được đọc thành công.");
            Reject(string.Empty, "Document null|Không đọc được file");
            Reject("{\"version\":999,\"worldId\":\"" + id + "\",\"worldSeed\":1,\"entries\":[]}",
                "Save Version không hợp lệ");
            Reject("{\"version\":" + version + ",\"worldId\":\"wrong\",\"worldSeed\":1,\"entries\":[]}",
                "World ID không hợp lệ");
            Reject("{\"version\":" + version + ",\"worldId\":\"" + id + "\",\"worldSeed\":0,\"entries\":[]}",
                "Seed hoặc danh sách");
            Reject("{\"version\":" + version + ",\"worldId\":\"" + id + "\",\"worldSeed\":1," +
                "\"entries\":[{\"key\":\"same\",\"json\":\"{}\"},{\"key\":\"same\",\"json\":\"{}\"}]}",
                "Save Entry không hợp lệ hoặc trùng");

            System.IO.File.WriteAllText(path,
                "{\"version\":" + version + ",\"worldId\":\"" + id + "\",\"worldSeed\":-5," +
                "\"entries\":[{\"key\":\"valid\",\"json\":\"{}\"}]}");
            Assert.IsTrue(Read(id), "Seed âm và entry hợp lệ phải được chấp nhận.");
            UnityEngine.TestTools.LogAssert.Expect(LogType.Warning,
                new System.Text.RegularExpressions.Regex("World ID không hợp lệ"));
            Assert.IsFalse(Read(Guid.NewGuid().ToString("N")),
                "World ID khác expected ID phải bị từ chối.");
        }
        finally
        {
            if (System.IO.Directory.Exists(directory))
                System.IO.Directory.Delete(directory, true);
        }
    }

    [UnityTest]
    public System.Collections.IEnumerator CORE05_SaveSystem_RegisterParticipantIdempotentVaUnregisterAnToan()
    {
        yield return U.LoadWorldTime();
        Type saveType = U.GameType("ZimboWorldSaveSystem");
        Component save = U.Get(saveType, "Instance") as Component;
        Type participantType = U.GameType("ZimboWorldTime");
        Component playerHealth = UnityEngine.Object.FindFirstObjectByType(participantType) as Component;
        Assert.IsNotNull(save);
        Assert.IsNotNull(playerHealth);
        System.Collections.IDictionary participants = U.Get(save, "participants") as System.Collections.IDictionary;
        string key = (string)U.Get(playerHealth, "SaveKey");
        Assert.IsTrue(participants.Contains(key), "HP Player phải đang đăng ký vào SaveSystem.");

        GameObject stagedRoot = new GameObject("Temporary health save participant");
        stagedRoot.SetActive(false);
        Component stagedHealth = stagedRoot.AddComponent(participantType);
        GameObject unrelatedRoot = new GameObject("Unrelated health participant");
        unrelatedRoot.SetActive(false);
        Component unrelatedHealth = unrelatedRoot.AddComponent(participantType);
        try
        {
            Assert.IsFalse((bool)U.Call(save, "Register", (object)null),
                "Null participants must be rejected.");
            U.Call(save, "Unregister", (object)null);
            U.Set(save, "isSwitchingWorld", true);
            Assert.IsFalse((bool)U.Call(save, "Register", stagedHealth),
                "Registration must be rejected while a world switch is in progress.");
            U.Set(save, "isSwitchingWorld", false);

            U.Call(save, "Unregister", playerHealth);
            Assert.IsFalse(participants.Contains(key));
            Assert.IsTrue((bool)U.Call(save, "Register", stagedHealth),
                "Participant mới phải nhận được state đang lưu.");
            Assert.IsTrue((bool)U.Call(save, "Register", stagedHealth),
                "Đăng ký lại chính participant phải idempotent.");

            U.Call(save, "Unregister", unrelatedHealth);
            Assert.IsTrue(participants.Contains(key),
                "Unregister component khác cùng SaveKey không được xóa participant hiện tại.");
            Assert.IsTrue(ReferenceEquals(participants[key], stagedHealth));

        }
        finally
        {
            U.Set(save, "isSwitchingWorld", false);
            U.Call(save, "Unregister", stagedHealth);
            Assert.IsTrue((bool)U.Call(save, "Register", playerHealth),
                "Phải khôi phục HP Player gốc vào SaveSystem.");
            UnityEngine.Object.DestroyImmediate(stagedRoot);
            UnityEngine.Object.DestroyImmediate(unrelatedRoot);
        }
    }

    [UnityTest]
    public System.Collections.IEnumerator CORE05_DormantEnemy_ResetWorldClearsRoutesAndDisposesDormant()
    {
        yield return U.LoadWorldTime();
        Type dormancyType = U.GameType("ZimboEnemyChunkDormancy");
        Component dormancy = UnityEngine.Object.FindFirstObjectByType(dormancyType) as Component;
        System.Collections.IDictionary enemies = U.Get(dormancy, "enemies") as System.Collections.IDictionary;
        Type enemyType = dormancyType.GetNestedType("Enemy", System.Reflection.BindingFlags.NonPublic);
        var original = new System.Collections.Hashtable();
        foreach (System.Collections.DictionaryEntry entry in enemies) original.Add(entry.Key, entry.Value);
        string oldWorld = (string)U.Get(dormancy, "activeWorldId");
        float oldAccumulator = (float)U.Get(dormancy, "simulationAccumulator");
        float oldDiscovery = (float)U.Get(dormancy, "nextDiscovery");
        const int crossingId = 987680, dormantId = 987681, missingId = 987682;
        GameObject crossingRoot = new GameObject("World reset crossing enemy");
        GameObject dormantRoot = new GameObject("World reset dormant enemy");
        try
        {
            enemies.Clear();
            object crossing = Activator.CreateInstance(enemyType, true);
            U.Set(crossing, "root", crossingRoot);
            U.Set(crossing, "crossing", true);
            U.Set(crossing, "hasGoal", true);
            U.Set(crossing, "movementWasEnabled", true);
            (U.Get(crossing, "route") as System.Collections.IList).Add(123L);
            enemies.Add(crossingId, crossing);

            object dormant = Activator.CreateInstance(enemyType, true);
            U.Set(dormant, "root", dormantRoot);
            U.Set(dormant, "dormant", true);
            enemies.Add(dormantId, dormant);

            object missingRoot = Activator.CreateInstance(enemyType, true);
            U.Set(missingRoot, "root", null);
            enemies.Add(missingId, missingRoot);

            U.Set(dormancy, "simulationAccumulator", 8f);
            U.Set(dormancy, "nextDiscovery", 99f);
            U.Call(dormancy, "ResetForWorld", "coverage-world-reset");
            Assert.AreEqual(0, enemies.Count);
            Assert.AreEqual("coverage-world-reset", U.Get(dormancy, "activeWorldId"));
            Assert.AreEqual(0f, U.Get(dormancy, "simulationAccumulator"));
            Assert.AreEqual(0f, U.Get(dormancy, "nextDiscovery"));
            Assert.IsFalse((bool)U.Get(crossing, "crossing"));
            Assert.IsFalse((bool)U.Get(crossing, "hasGoal"));
            Assert.AreEqual(0, (U.Get(crossing, "route") as System.Collections.IList).Count);
            yield return null;
            Assert.IsTrue(dormantRoot == null, "Dormant Zimbo phải bị hủy khi chuyển World.");
        }
        finally
        {
            enemies.Clear();
            foreach (System.Collections.DictionaryEntry entry in original) enemies.Add(entry.Key, entry.Value);
            U.Set(dormancy, "activeWorldId", oldWorld);
            U.Set(dormancy, "simulationAccumulator", oldAccumulator);
            U.Set(dormancy, "nextDiscovery", oldDiscovery);
            if (crossingRoot) UnityEngine.Object.Destroy(crossingRoot);
            if (dormantRoot) UnityEngine.Object.Destroy(dormantRoot);
        }
    }

    [Test]
    public void CORE05_Dormancy_SyncSpeedReadsOnlyActiveMovementAgent()
    {
        Type dormancyType = U.GameType("ZimboEnemyChunkDormancy");
        Type agentType = U.GameType("UnityEngine.AI.NavMeshAgent");
        GameObject host = new GameObject("Dormancy speed sync test");
        Component agent = host.AddComponent(agentType);
        MonoBehaviour movement = host.AddComponent(U.GameType("ZimboEnemyMovement")) as MonoBehaviour;
        GameObject axeRoot = new GameObject("Dormant Axe state probe");
        axeRoot.SetActive(false);
        Component axeCombat = axeRoot.AddComponent(U.GameType("ZimboAxeCombat"));
        Component dormancy = host.AddComponent(dormancyType);
        Type enemyType = dormancyType.GetNestedType("Enemy", System.Reflection.BindingFlags.NonPublic);
        object enemy = Activator.CreateInstance(enemyType, true);
        try
        {
            agentType.GetProperty("speed").SetValue(agent, 4.5f, null);
            U.Set(enemy, "root", host);
            U.Set(enemy, "agent", agent);
            U.Set(enemy, "movement", movement);
            U.Set(enemy, "axeCombat", axeCombat);
            U.Set(enemy, "movementSpeed", 99f);
            U.Call(dormancy, "SyncMovementSpeed", enemy);
            Assert.AreEqual(4.5f, U.Get(enemy, "movementSpeed"));

            U.Set(enemy, "movementSpeed", 3f);
            Type axeActionType = axeCombat.GetType().GetNestedType("AxeAction", BindingFlags.NonPublic);
            U.Set(axeCombat, "state", Enum.Parse(axeActionType, "Melee"));
            U.Call(dormancy, "SyncMovementSpeed", enemy);
            Assert.AreEqual(3f, U.Get(enemy, "movementSpeed"),
                "An active Axe action must retain its action-specific movement speed.");
            U.Set(axeCombat, "state", Enum.Parse(axeActionType, "Free"));

            U.Set(enemy, "movementSpeed", 2f);
            (agent as Behaviour).enabled = false;
            U.Call(dormancy, "SyncMovementSpeed", enemy);
            Assert.AreEqual(2f, U.Get(enemy, "movementSpeed"),
                "Agent tắt không được đồng bộ tốc độ.");

            (agent as Behaviour).enabled = true;
            movement.enabled = false;
            U.Set(enemy, "movementSpeed", 1f);
            U.Call(dormancy, "SyncMovementSpeed", enemy);
            Assert.AreEqual(1f, U.Get(enemy, "movementSpeed"),
                "Inactive movement must not overwrite the dormant speed snapshot.");
        }
        finally
        {
            UnityEngine.Object.DestroyImmediate(host);
            UnityEngine.Object.DestroyImmediate(axeRoot);
        }
    }

    [Test]
    public void CORE05_Dormancy_CanStartCrossingRejectsMissingOrDisabledMovement()
    {
        Type dormancyType = U.GameType("ZimboEnemyChunkDormancy");
        Type enemyType = dormancyType.GetNestedType("Enemy", System.Reflection.BindingFlags.NonPublic);
        GameObject dormancyRoot = new GameObject("Crossing eligibility coverage");
        dormancyRoot.SetActive(false);
        Component dormancy = dormancyRoot.AddComponent(dormancyType);
        GameObject enemyRoot = new GameObject("Crossing eligibility enemy");
        enemyRoot.SetActive(false);
        CharacterController controller = enemyRoot.AddComponent<CharacterController>();
        UnityEngine.AI.NavMeshAgent agent = enemyRoot.AddComponent<UnityEngine.AI.NavMeshAgent>();
        MonoBehaviour movement = enemyRoot.AddComponent(U.GameType("ZimboEnemyMovement")) as MonoBehaviour;
        Component health = enemyRoot.AddComponent(U.GameType("ZimboEnemyHealth"));
        Type assetDatabaseType = U.GameType("UnityEditor.AssetDatabase");
        Type visualDataType = U.GameType("ZimboEnemyVisualData");
        MethodInfo loadAsset = assetDatabaseType.GetMethods(BindingFlags.Public | BindingFlags.Static)
            .First(method => method.Name == "LoadAssetAtPath" && method.IsGenericMethodDefinition &&
                method.GetParameters().Length == 1);
        UnityEngine.Object visualData = loadAsset.MakeGenericMethod(visualDataType)
            .Invoke(null, new object[] { "Assets/_Project/Data/Enemies/ZV_ZimboSmall.asset" }) as UnityEngine.Object;
        Assert.IsNotNull(visualData);
        GameObject visualRoot = new GameObject("Crossing eligibility visual");
        visualRoot.transform.SetParent(enemyRoot.transform, false);
        SpriteRenderer spriteRenderer = visualRoot.AddComponent<SpriteRenderer>();
        Component visual = enemyRoot.AddComponent(U.GameType("ZimboEnemyVisual"));
        U.Set(visual, "visualData", visualData);
        U.Set(visual, "visualRoot", visualRoot.transform);
        U.Set(visual, "spriteRenderer", spriteRenderer);
        Component attack = enemyRoot.AddComponent(U.GameType("ZimboEnemyAttack"));
        Component axeCombat = enemyRoot.AddComponent(U.GameType("ZimboAxeCombat"));
        GameObject floor = GameObject.CreatePrimitive(PrimitiveType.Plane);
        floor.name = "Crossing eligibility NavMesh floor";
        floor.transform.position = new Vector3(30000f, -0.1f, 30000f);
        floor.transform.localScale = Vector3.one * 2f;
        UnityEngine.AI.NavMeshDataInstance navInstance = default;
        object enemy = Activator.CreateInstance(enemyType, true);
        try
        {
            Assert.IsFalse((bool)U.Call(dormancy, "CanStartCrossing", enemy));

            U.Set(enemy, "controller", controller);
            controller.enabled = false;
            Assert.IsFalse((bool)U.Call(dormancy, "CanStartCrossing", enemy));

            controller.enabled = true;
            U.Set(enemy, "agent", agent);
            agent.enabled = false;
            Assert.IsFalse((bool)U.Call(dormancy, "CanStartCrossing", enemy));

            agent.enabled = true;
            Assert.IsFalse((bool)U.Call(dormancy, "CanStartCrossing", enemy));

            var source = new UnityEngine.AI.NavMeshBuildSource
            {
                shape = UnityEngine.AI.NavMeshBuildSourceShape.Mesh,
                sourceObject = floor.GetComponent<MeshFilter>().sharedMesh,
                transform = floor.transform.localToWorldMatrix,
                area = 0
            };
            var settings = UnityEngine.AI.NavMesh.GetSettingsByID(agent.agentTypeID);
            var bounds = new Bounds(new Vector3(30000f, 0f, 30000f), new Vector3(20f, 10f, 20f));
            UnityEngine.AI.NavMeshData data = UnityEngine.AI.NavMeshBuilder.BuildNavMeshData(
                settings, new List<UnityEngine.AI.NavMeshBuildSource> { source },
                bounds, Vector3.zero, Quaternion.identity);
            Assert.IsNotNull(data);
            navInstance = UnityEngine.AI.NavMesh.AddNavMeshData(data);
            enemyRoot.transform.position = new Vector3(30000f, 0f, 30000f);
            enemyRoot.SetActive(true);
            Assert.IsTrue(agent.Warp(enemyRoot.transform.position));
            U.Set(enemy, "root", enemyRoot);
            U.Set(enemy, "movement", movement);
            U.Set(enemy, "health", health);
            U.Set(enemy, "meleeAttack", attack);
            U.Set(enemy, "axeCombat", axeCombat);
            Assert.IsTrue((bool)U.Call(dormancy, "CanStartCrossing", enemy),
                "A fully initialized Zimbo on a valid NavMesh should be eligible to cross.");

            movement.enabled = false;
            Assert.IsFalse((bool)U.Call(dormancy, "CanStartCrossing", enemy),
                "Disabled AI movement must block chunk crossing.");
            movement.enabled = true;
            U.Set(health, "knockbackTimer", 1f);
            Assert.IsFalse((bool)U.Call(dormancy, "CanStartCrossing", enemy),
                "Chunk crossing must wait for knockback to finish.");
            U.Set(health, "knockbackTimer", 0f);

            PropertyInfo attacking = attack.GetType().GetProperty("IsAttacking");
            attacking.GetSetMethod(true).Invoke(attack, new object[] { true });
            Assert.IsFalse((bool)U.Call(dormancy, "CanStartCrossing", enemy),
                "Chunk crossing must wait until a melee attack ends.");
            attacking.GetSetMethod(true).Invoke(attack, new object[] { false });

            Type axeActionType = axeCombat.GetType().GetNestedType("AxeAction", BindingFlags.NonPublic);
            U.Set(axeCombat, "state", Enum.Parse(axeActionType, "Melee"));
            Assert.IsFalse((bool)U.Call(dormancy, "CanStartCrossing", enemy),
                "Chunk crossing must wait until an Axe action ends.");
            U.Set(axeCombat, "state", Enum.Parse(axeActionType, "Free"));

            IList route = U.Get(enemy, "route") as IList;
            U.Set(enemy, "crossing", true);
            U.Set(enemy, "movementWasEnabled", true);
            route.Add(1L);
            U.Call(dormancy, "AdvanceCrossing", enemy, 0f);
            Assert.IsFalse((bool)U.Get(enemy, "crossing"),
                "A crossing must be cancelled when its frame delta is zero.");
            Assert.AreEqual(0, route.Count,
                "Cancelling a crossing must discard its stale route.");

            controller.enabled = false;
            U.Set(enemy, "crossing", true);
            route.Add(1L);
            U.Call(dormancy, "AdvanceCrossing", enemy, 0.1f);
            Assert.IsFalse((bool)U.Get(enemy, "crossing"),
                "A disabled CharacterController must cancel chunk traversal.");
            Assert.AreEqual(0, route.Count);

            controller.enabled = true;
            U.Set(enemy, "crossing", true);
            U.Set(enemy, "crossingSeconds", 0f);
            U.Set(enemy, "movementSpeed", 0f);
            U.Set(enemy, "stuckSeconds", 0f);
            U.Call(dormancy, "AdvanceCrossing", enemy, 0.1f);
            Assert.IsFalse((bool)U.Get(enemy, "crossing"),
                "A crossing with no remaining route must be cancelled after detecting no movement.");

            U.Set(enemy, "crossing", true);
            U.Set(enemy, "crossingSeconds", (float)U.Get(dormancy, "maxCrossingSeconds") + 1f);
            U.Call(dormancy, "AdvanceCrossing", enemy, 0.1f);
            Assert.IsFalse((bool)U.Get(enemy, "crossing"),
                "Crossings exceeding their time budget must be cancelled.");

            U.Set(enemy, "crossing", true);
            U.Set(enemy, "crossingSeconds", 0f);
            U.Set(health, "knockbackTimer", 1f);
            U.Call(dormancy, "AdvanceCrossing", enemy, 0.1f);
            Assert.IsFalse((bool)U.Get(enemy, "crossing"),
                "A Zimbo being knocked back must not continue chunk traversal.");
            U.Set(health, "knockbackTimer", 0f);

            attacking.GetSetMethod(true).Invoke(attack, new object[] { true });
            U.Set(enemy, "crossing", true);
            U.Call(dormancy, "AdvanceCrossing", enemy, 0.1f);
            Assert.IsFalse((bool)U.Get(enemy, "crossing"),
                "A Zimbo in a melee attack must cancel chunk traversal.");
            attacking.GetSetMethod(true).Invoke(attack, new object[] { false });

            U.Set(axeCombat, "state", Enum.Parse(axeActionType, "Melee"));
            U.Set(enemy, "crossing", true);
            U.Call(dormancy, "AdvanceCrossing", enemy, 0.1f);
            Assert.IsFalse((bool)U.Get(enemy, "crossing"),
                "A Zimbo performing an Axe action must cancel chunk traversal.");
            U.Set(axeCombat, "state", Enum.Parse(axeActionType, "Free"));
        }
        finally
        {
            if (navInstance.valid) navInstance.Remove();
            UnityEngine.Object.DestroyImmediate(enemyRoot);
            UnityEngine.Object.DestroyImmediate(floor);
            UnityEngine.Object.DestroyImmediate(dormancyRoot);
        }
    }

    [UnityTest]
    public System.Collections.IEnumerator CORE05_Dormancy_TryStartCrossingRequiresEligibleAwarenessAndUnloadedTarget()
    {
        yield return U.LoadWorldTime();
        Type dormancyType = U.GameType("ZimboEnemyChunkDormancy");
        Type navigationType = U.GameType("ZimboWorldNavigation");
        Type enemyType = dormancyType.GetNestedType("Enemy", BindingFlags.NonPublic);
        Component dormancy = UnityEngine.Object.FindFirstObjectByType(dormancyType) as Component;
        Component navigation = U.Get(navigationType, "Instance") as Component;
        GameObject player = U.LocalPlayerGameObject();
        Assert.IsNotNull(dormancy);
        Assert.IsNotNull(navigation);
        Assert.IsNotNull(player);

        Vector3 position = player.transform.position;
        object[] nodeArgs = { position, 0, 0 };
        Assert.IsTrue((bool)navigationType.GetMethod("TryGetWorldNode").Invoke(navigation, nodeArgs),
            "Place the probe at a coordinate available to the loaded world navigation.");

        var root = new GameObject("Chunk crossing eligibility probe");
        root.transform.position = position;
        root.AddComponent<CharacterController>();
        root.AddComponent<UnityEngine.AI.NavMeshAgent>();
        MonoBehaviour movement = root.AddComponent(U.GameType("ZimboEnemyMovement")) as MonoBehaviour;
        object enemy = Activator.CreateInstance(enemyType, true);
        U.Set(enemy, "root", root);
        U.Set(enemy, "movement", movement);
        U.Set(enemy, "health", root.AddComponent(U.GameType("ZimboEnemyHealth")));
        try
        {
            movement.GetType().GetProperty("CurrentMode").SetValue(movement,
                Enum.Parse(U.GameType("ZimboEnemyMovement+AwarenessMode"), "Investigating"), null);
            Assert.IsFalse((bool)U.Call(dormancy, "TryStartCrossing", enemy),
                "An investigating Zimbo must not leave its loaded chunk.");

            movement.GetType().GetProperty("CurrentMode").SetValue(movement,
                Enum.Parse(U.GameType("ZimboEnemyMovement+AwarenessMode"), "Chasing"), null);
            movement.GetType().GetProperty("LastSeenPosition").SetValue(
                movement, position + Vector3.forward * 2f, null);
            Assert.IsFalse((bool)U.Call(dormancy, "TryStartCrossing", enemy),
                "Pursuit must stay in the normal navigation system while the target chunk is loaded.");
            Assert.IsFalse((bool)U.Get(enemy, "crossing"));
            Assert.IsTrue(movement.enabled);

            movement.GetType().GetProperty("CurrentMode").SetValue(movement,
                Enum.Parse(U.GameType("ZimboEnemyMovement+AwarenessMode"), "Wandering"), null);
            Component manager = U.Get(U.GameType("ZimboWorldChunkManager"), "Instance") as Component;
            Assert.IsNotNull(manager);
            float oldEdgeActivation = (float)U.Get(dormancy, "edgeActivationDistance");
            float oldRoamingChance = (float)U.Get(dormancy, "roamingChancePerSecond");
            float oldBoundaryInterval = (float)U.Get(dormancy, "boundaryCheckInterval");
            try
            {
                U.Set(dormancy, "edgeActivationDistance", 0f);
                U.Set(dormancy, "roamingChancePerSecond", 1f);
                U.Set(dormancy, "boundaryCheckInterval", 1f);
                Assert.IsFalse((bool)U.Call(dormancy, "TryStartCrossing", enemy),
                    "A wandering Zimbo in the chunk interior must wait until it reaches a boundary.");
                Assert.IsFalse((bool)U.Get(enemy, "crossing"));
            }
            finally
            {
                U.Set(dormancy, "edgeActivationDistance", oldEdgeActivation);
                U.Set(dormancy, "roamingChancePerSecond", oldRoamingChance);
                U.Set(dormancy, "boundaryCheckInterval", oldBoundaryInterval);
            }
        }
        finally
        {
            UnityEngine.Object.Destroy(root);
        }
    }

    [UnityTest]
    public System.Collections.IEnumerator CORE05_DormantEnemy_StartsCrossingTowardWalkableUnloadedNeighbor()
    {
        yield return U.LoadWorldTime();
        Type dormancyType = U.GameType("ZimboEnemyChunkDormancy");
        Type navigationType = U.GameType("ZimboWorldNavigation");
        Type enemyType = dormancyType.GetNestedType("Enemy", BindingFlags.NonPublic);
        Component dormancy = UnityEngine.Object.FindFirstObjectByType(dormancyType) as Component;
        Component navigation = U.Get(U.GameType("ZimboWorldNavigation"), "Instance") as Component;
        Component manager = U.Get(U.GameType("ZimboWorldChunkManager"), "Instance") as Component;
        Assert.IsNotNull(dormancy);
        Assert.IsNotNull(navigation);
        Assert.IsNotNull(manager);

        GameObject root = new GameObject("Crossing successful transition probe");
        CharacterController controller = root.AddComponent<CharacterController>();
        controller.center = Vector3.up;
        var agent = root.AddComponent<UnityEngine.AI.NavMeshAgent>();
        GameObject navFloor = GameObject.CreatePrimitive(PrimitiveType.Plane);
        UnityEngine.AI.NavMeshDataInstance navMeshInstance = default;
        Component movement = root.AddComponent(U.GameType("ZimboEnemyMovement"));
        Component health = root.AddComponent(U.GameType("ZimboEnemyHealth"));
        object enemy = Activator.CreateInstance(enemyType, true);
        IList route = U.Get(enemy, "route") as IList;
        Vector2Int currentChunk = (Vector2Int)U.Call(manager, "WorldToChunkCoordinate",
            U.LocalPlayerGameObject().transform.position);
        object[] currentGridArgs = { currentChunk, null };
        MethodInfo tryGetGrid = navigationType.GetMethod("TryGetGrid");
        Assert.IsTrue((bool)tryGetGrid.Invoke(navigation, currentGridArgs));
        object currentGrid = currentGridArgs[1];
        int columns = (int)U.Get(currentGrid, "Columns");
        int rows = (int)U.Get(currentGrid, "Rows");
        int baseX = currentChunk.x * columns;
        int baseZ = currentChunk.y * rows;
        var sides = new[] { Vector2Int.right, Vector2Int.left, Vector2Int.up, Vector2Int.down };
        Vector3 start = default;
        Vector3 target = default;
        bool foundCandidate = false;
        var pathProbe = new List<long>();

        foreach (Vector2Int side in sides)
        {
            Vector2Int neighbor = currentChunk + side;
            Vector3 neighborCenter = (Vector3)U.Call(manager, "ChunkCoordinateToWorld", neighbor);
            if ((bool)U.Call(dormancy, "IsChunkLoaded", neighborCenter))
                continue;
            object[] neighborArgs = { neighbor, null };
            if (!(bool)tryGetGrid.Invoke(navigation, neighborArgs))
                continue;
            object neighborGrid = neighborArgs[1];
            if ((int)U.Get(neighborGrid, "Columns") != columns ||
                (int)U.Get(neighborGrid, "Rows") != rows)
                continue;

            int length = side.x != 0 ? rows : columns;
            for (int i = 0; i < length; i++)
            {
                int fromX, fromZ, toX, toZ;
                if (side.x > 0)
                {
                    toX = neighbor.x * columns; toZ = baseZ + i;
                    fromX = toX - 1; fromZ = toZ;
                }
                else if (side.x < 0)
                {
                    toX = currentChunk.x * columns - 1; toZ = baseZ + i;
                    fromX = toX + 1; fromZ = toZ;
                }
                else if (side.y > 0)
                {
                    toX = baseX + i; toZ = neighbor.y * rows;
                    fromX = toX; fromZ = toZ - 1;
                }
                else
                {
                    toX = baseX + i; toZ = currentChunk.y * rows - 1;
                    fromX = toX; fromZ = toZ + 1;
                }

                pathProbe.Clear();
                if (!(bool)U.Call(navigation, "IsWalkable", fromX, fromZ) ||
                    !(bool)U.Call(navigation, "IsWalkable", toX, toZ) ||
                    !(bool)U.Call(navigation, "FindPathNodes", fromX, fromZ, toX, toZ, pathProbe, 256) ||
                    pathProbe.Count == 0)
                    continue;

                object[] startArgs = { fromX, fromZ, Vector3.zero };
                object[] targetArgs = { toX, toZ, Vector3.zero };
                MethodInfo nodePosition = navigationType.GetMethod("TryGetNodePosition");
                if (!(bool)nodePosition.Invoke(navigation, startArgs) ||
                    !(bool)nodePosition.Invoke(navigation, targetArgs))
                    continue;
                start = (Vector3)startArgs[2];
                target = (Vector3)targetArgs[2];
                target += (target - start).normalized;
                foundCandidate = true;
                break;
            }
            if (foundCandidate)
                break;
        }
        Assert.IsTrue(foundCandidate, "Loaded navigation should have a walkable border into an unloaded chunk.");

        try
        {
            root.transform.position = start;
            navFloor.transform.position = start - Vector3.up * 0.1f;
            navFloor.transform.localScale = new Vector3(10f, 1f, 10f);
            var navSource = new UnityEngine.AI.NavMeshBuildSource
            {
                shape = UnityEngine.AI.NavMeshBuildSourceShape.Mesh,
                sourceObject = navFloor.GetComponent<MeshFilter>().sharedMesh,
                transform = navFloor.transform.localToWorldMatrix,
                area = 0
            };
            var navSettings = UnityEngine.AI.NavMesh.GetSettingsByID(agent.agentTypeID);
            var navBounds = new Bounds(start, new Vector3(120f, 10f, 120f));
            UnityEngine.AI.NavMeshData navData = UnityEngine.AI.NavMeshBuilder.BuildNavMeshData(
                navSettings, new List<UnityEngine.AI.NavMeshBuildSource> { navSource },
                navBounds, Vector3.zero, Quaternion.identity);
            Assert.IsNotNull(navData, "A temporary flat NavMesh is needed by the crossing agent.");
            navMeshInstance = UnityEngine.AI.NavMesh.AddNavMeshData(navData);
            Assert.IsTrue(agent.Warp(start));
            Assert.IsTrue(agent.isOnNavMesh);
            U.Set(enemy, "root", root);
            U.Set(enemy, "movement", movement);
            U.Set(enemy, "health", health);
            U.Set(enemy, "agent", agent);
            U.Set(enemy, "controller", root.GetComponent<CharacterController>());
            U.Set(enemy, "movementSpeed", 3f);
            movement.GetType().GetProperty("CurrentMode").SetValue(movement,
                Enum.Parse(U.GameType("ZimboEnemyMovement+AwarenessMode"), "Chasing"), null);
            movement.GetType().GetProperty("LastSeenPosition").SetValue(movement, target, null);

            object[] startNode = { start, 0, 0 };
            Assert.IsTrue((bool)navigationType.GetMethod("TryGetWorldNode").Invoke(navigation, startNode));
            Assert.IsTrue((bool)U.Call(navigation, "IsWalkable", (int)startNode[1], (int)startNode[2]));
            Assert.IsFalse((bool)U.Call(dormancy, "IsChunkLoaded", target));
            Assert.IsFalse((bool)U.Get(movement, "IsFollowingPack"));
            Assert.AreEqual("Chasing", U.Get(movement, "CurrentMode").ToString());

            Assert.IsTrue((bool)U.Call(dormancy, "TryStartCrossing", enemy),
                $"Pursuit should enter crossing from {start} toward unloaded target {target}; current={currentChunk}, neighbor grid dims={columns}x{rows}.");
            Assert.IsTrue((bool)U.Get(enemy, "crossing"));
            Assert.Greater(route.Count, 0);
            Assert.IsFalse((movement as Behaviour).enabled);
            Vector3 beforeAdvance = root.transform.position;
            U.Call(dormancy, "AdvanceCrossing", enemy, 0.1f);
            Assert.Greater((root.transform.position - beforeAdvance).sqrMagnitude, 0f,
                "A valid crossing route must move its CharacterController toward the next navigation node.");
            Assert.IsTrue((bool)U.Get(enemy, "crossing"),
                "A crossing remains active while its route still has nodes and its Zimbo is moving.");

            route.Clear();
            route.Add((long)navigationType.GetMethod("Pack").Invoke(null,
                new object[] { (int)startNode[1], (int)startNode[2] }));
            U.Set(enemy, "routeIndex", 0);
            U.Set(enemy, "stuckSeconds", 0f);
            root.transform.position = start;
            U.Set(enemy, "crossing", true);
            U.Set(enemy, "movementSpeed", 3f);
            U.Call(dormancy, "AdvanceCrossing", enemy, 0.1f);
            Assert.IsFalse((bool)U.Get(enemy, "crossing"),
                "Reaching the next route node must advance the cursor and complete this one-node crossing.");

            U.Call(dormancy, "AdvanceCrossing", enemy, 0f);
            Assert.IsFalse((bool)U.Get(enemy, "crossing"));
            Assert.IsTrue((movement as Behaviour).enabled);

            int blockedX = 0;
            int blockedZ = 0;
            bool foundBlockedNode = false;
            for (int z = -rows; z <= rows && !foundBlockedNode; z++)
            {
                for (int x = -columns; x <= columns; x++)
                {
                    int gx = (int)startNode[1] + x;
                    int gz = (int)startNode[2] + z;
                    if ((bool)U.Call(navigation, "IsWalkable", gx, gz))
                        continue;
                    blockedX = gx;
                    blockedZ = gz;
                    foundBlockedNode = true;
                    break;
                }
            }
            Assert.IsTrue(foundBlockedNode, "Navigation must expose blocked cells for invalid-route coverage.");
            route.Clear();
            route.Add((long)navigationType.GetMethod("Pack").Invoke(null,
                new object[] { blockedX, blockedZ }));
            U.Set(enemy, "routeIndex", 0);
            U.Set(enemy, "crossing", true);
            U.Call(dormancy, "AdvanceCrossing", enemy, 0.1f);
            Assert.IsFalse((bool)U.Get(enemy, "crossing"),
                "Crossing must abort when its route contains blocked navigation data.");
            Assert.AreEqual(0, route.Count);

            Assert.IsTrue((bool)U.Call(dormancy, "TryStartCrossing", enemy));
            U.Call(dormancy, "PutToSleep", enemy, start);
            Assert.IsTrue((bool)U.Get(enemy, "dormant"),
                "Crossing out of a loaded chunk should transition into background simulation.");
            Assert.IsFalse((bool)U.Get(enemy, "crossing"));
            Assert.IsFalse(root.activeSelf);
            Assert.IsTrue((bool)U.Get(enemy, "hasGoal"));
            Assert.IsTrue((bool)U.Get(enemy, "pursuingLastSeen"));
            Assert.Greater(route.Count, 0,
                "Sleep must preserve the unfinished crossing route for background simulation.");
        }
        finally
        {
            route.Clear();
            if (navMeshInstance.valid)
                navMeshInstance.Remove();
            UnityEngine.Object.DestroyImmediate(navFloor);
            UnityEngine.Object.DestroyImmediate(root);
        }
    }

    [UnityTest]
    public System.Collections.IEnumerator CORE05_DormantEnemy_FocusPauseVaRetryGiamTheoThoiGian()
    {
        yield return U.LoadWorldTime();
        Type dormancyType = U.GameType("ZimboEnemyChunkDormancy");
        Component dormancy = UnityEngine.Object.FindFirstObjectByType(dormancyType) as Component;
        Assert.IsNotNull(dormancy, "World thiếu Enemy Chunk Dormancy.");

        System.Collections.IDictionary enemies =
            U.Get(dormancy, "enemies") as System.Collections.IDictionary;
        Type enemyType = dormancyType.GetNestedType(
            "Enemy", System.Reflection.BindingFlags.NonPublic);
        object enemy = Activator.CreateInstance(enemyType, true);
        GameObject root = new GameObject("Dormant simulation test enemy");
        root.transform.position = U.LocalPlayerGameObject().transform.position;
        Component health = root.AddComponent(U.GameType("ZimboEnemyHealth"));
        U.Set(enemy, "root", root);
        U.Set(enemy, "health", health);
        U.Set(enemy, "position", root.transform.position);
        U.Set(enemy, "dormant", true);
        U.Set(enemy, "enteredLoadedChunk", true);
        U.Set(enemy, "pursuingLastSeen", true);
        U.Set(enemy, "focusSeconds", 0.1f);
        U.Set(enemy, "pauseSeconds", 0.5f);
        U.Set(enemy, "hasGoal", true);
        U.Set(enemy, "movementSpeed", 1f);
        enemies.Add(987654, enemy);
        U.Set(dormancy, "pathBudget", 0);

        try
        {
            U.Call(dormancy, "SimulateDormant", 0.2f);
            Assert.IsFalse((bool)U.Get(enemy, "pursuingLastSeen"),
                "Focus cuối cùng phải kết thúc khi hết thời gian.");
            Assert.LessOrEqual((float)U.Get(enemy, "pauseSeconds"), 0.31f,
                "Thời gian nghỉ của Zimbo ngủ đông phải giảm theo delta time.");

            U.Set(enemy, "pauseSeconds", 0f);
            U.Set(enemy, "retrySeconds", 0.5f);
            U.Call(dormancy, "SimulateDormant", 0.2f);
            Assert.AreEqual(0.3f, (float)U.Get(enemy, "retrySeconds"), 0.01f,
                "Thời gian thử tìm đường lại phải giảm theo delta time.");

            U.Set(enemy, "retrySeconds", 0f);
            U.Set(enemy, "hasGoal", true);
            U.Call(dormancy, "SimulateDormant", 0.2f);
            Assert.IsTrue((bool)U.Get(enemy, "hasGoal"),
                "Không được xóa mục tiêu khi hết ngân sách tìm đường trong bước này.");

            Vector3 outsidePosition = new Vector3(10000f, 0f, 10000f);
            root.transform.position = outsidePosition;
            U.Set(enemy, "position", outsidePosition);
            U.Set(enemy, "enteredLoadedChunk", true);
            U.Set(enemy, "pauseSeconds", 0f);
            U.Call(dormancy, "SimulateDormant", 0.1f);
            Assert.IsFalse((bool)U.Get(enemy, "enteredLoadedChunk"),
                "A dormant Zimbo outside loaded chunks must clear the loaded-chunk entry state.");

            Type navigationType = U.GameType("ZimboWorldNavigation");
            Component navigation = U.Get(navigationType, "Instance") as Component;
            Vector3 loadedPosition = U.LocalPlayerGameObject().transform.position;
            object[] nodeArgs = { loadedPosition, 0, 0 };
            Assert.IsTrue((bool)navigationType.GetMethod("TryGetWorldNode").Invoke(navigation, nodeArgs));
            int originX = (int)nodeArgs[1];
            int originZ = (int)nodeArgs[2];
            int blockedX = 0;
            int blockedZ = 0;
            bool foundBlockedNode = false;
            for (int dz = -24; dz <= 24 && !foundBlockedNode; dz++)
            {
                for (int dx = -24; dx <= 24; dx++)
                {
                    int gx = originX + dx;
                    int gz = originZ + dz;
                    if ((bool)U.Call(navigation, "IsWalkable", gx, gz))
                        continue;
                    blockedX = gx;
                    blockedZ = gz;
                    foundBlockedNode = true;
                    break;
                }
            }
            Assert.IsTrue(foundBlockedNode, "Loaded navigation must expose blocked cells for stale-route validation.");
            root.transform.position = loadedPosition;
            U.Set(enemy, "position", loadedPosition);
            U.Set(enemy, "enteredLoadedChunk", true);
            U.Set(enemy, "movementSpeed", 1f);
            U.Set(enemy, "hasGoal", true);
            U.Set(enemy, "retrySeconds", 0f);
            U.Set(enemy, "routeIndex", 0);
            IList route = U.Get(enemy, "route") as IList;
            route.Add((long)navigationType.GetMethod("Pack").Invoke(null,
                new object[] { blockedX, blockedZ }));
            U.Call(dormancy, "SimulateDormant", 0.2f);
            Assert.AreEqual(0, route.Count,
                "A route whose next navigation cell becomes blocked must be discarded.");
            Assert.Greater((float)U.Get(enemy, "retrySeconds"), 0f,
                "A discarded route must enter the retry cooldown.");
        }
        finally
        {
            enemies.Remove(987654);
            UnityEngine.Object.DestroyImmediate(root);
        }
    }

    [UnityTest]
    public System.Collections.IEnumerator CORE05_DormantEnemy_SimulateFollowsPlannedRoute()
    {
        yield return U.LoadWorldTime();
        Type dormancyType = U.GameType("ZimboEnemyChunkDormancy");
        Type navigationType = U.GameType("ZimboWorldNavigation");
        Type enemyType = dormancyType.GetNestedType("Enemy", System.Reflection.BindingFlags.NonPublic);
        Component dormancy = UnityEngine.Object.FindFirstObjectByType(dormancyType) as Component;
        Component navigation = U.Get(navigationType, "Instance") as Component;
        GameObject player = U.LocalPlayerGameObject();
        Assert.IsNotNull(dormancy);
        Assert.IsNotNull(navigation);
        Assert.IsNotNull(player);

        object[] worldNodeArgs = { player.transform.position, 0, 0 };
        Assert.IsTrue((bool)navigationType.GetMethod("TryGetWorldNode").Invoke(navigation, worldNodeArgs));
        int x = (int)worldNodeArgs[1];
        int z = (int)worldNodeArgs[2];
        Vector3 startPosition = ReadNodePosition(navigationType, navigation, x, z);
        Vector3 endPosition = startPosition;
        int endX = x;
        int endZ = z;
        int[,] directions = { { 1, 0 }, { 0, 1 }, { -1, 0 }, { 0, -1 } };
        for (int i = 0; i < directions.GetLength(0); i++)
        {
            int candidateX = x + directions[i, 0];
            int candidateZ = z + directions[i, 1];
            if (!(bool)U.Call(navigation, "IsWalkable", candidateX, candidateZ))
                continue;
            endPosition = ReadNodePosition(navigationType, navigation, candidateX, candidateZ);
            endX = candidateX;
            endZ = candidateZ;
            break;
        }
        Assert.AreNotEqual(startPosition, endPosition, "Need an adjacent walkable navigation node.");

        var path = new List<long> { 123L };
        Assert.IsFalse((bool)U.Call(navigation, "FindPathNodes", x, z, x, z, null, 0),
            "A null path buffer must be rejected safely.");
        Assert.IsTrue((bool)U.Call(navigation, "FindPathNodes", x, z, x, z, path, 0),
            "A walkable node is already a valid zero-length path to itself.");
        Assert.AreEqual(0, path.Count, "FindPathNodes must clear stale results for a zero-length path.");
        Assert.IsTrue((bool)U.Call(navigation, "FindPathNodes", x, z, endX, endZ, path, 1),
            "A* must find the selected adjacent walkable node even with the minimum search budget.");
        Assert.AreEqual(U.Call(navigationType, "Pack", endX, endZ), path[path.Count - 1]);
        path.Add(456L);
        Assert.IsFalse((bool)U.Call(navigation, "FindPathNodes", x + 100000, z, endX, endZ, path, 0),
            "A non-walkable start node must be rejected.");
        Assert.AreEqual(0, path.Count, "Rejected paths must not leave stale route nodes behind.");

        object[] dimensions = { 0, 0 };
        MethodInfo getDimensions = navigationType.GetMethod("TryGetGridDimensions",
            System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
        Assert.IsTrue((bool)getDimensions.Invoke(navigation, dimensions));
        Assert.Greater((int)dimensions[0], 0);
        Assert.Greater((int)dimensions[1], 0);
        object[] invalidNodePosition = { x + 100000, z, Vector3.zero };
        Assert.IsTrue((bool)navigationType.GetMethod("TryGetNodePosition").Invoke(navigation, invalidNodePosition),
            "Navigation resolves distant coordinates using the generated chunk catalog.");

        System.Collections.IDictionary enemies = U.Get(dormancy, "enemies") as System.Collections.IDictionary;
        object enemy = Activator.CreateInstance(enemyType, true);
        GameObject root = new GameObject("Dormant route simulation enemy");
        Component health = root.AddComponent(U.GameType("ZimboEnemyHealth"));
        int id = 987653;
        var route = U.Get(enemy, "route") as System.Collections.IList;
        route.Add(U.Call(navigationType, "Pack", x, z));
        route.Add(U.Call(navigationType, "Pack", endX, endZ));
        root.transform.position = startPosition;
        U.Set(enemy, "root", root);
        U.Set(enemy, "health", health);
        U.Set(enemy, "position", startPosition);
        U.Set(enemy, "dormant", true);
        U.Set(enemy, "enteredLoadedChunk", true);
        U.Set(enemy, "routeIndex", 0);
        U.Set(enemy, "hasGoal", true);
        U.Set(enemy, "movementSpeed", 100f);
        enemies.Add(id, enemy);

        try
        {
            U.Call(dormancy, "SimulateDormant", 1f);
            Assert.AreEqual(endPosition, U.Get(enemy, "position"),
                "Dormant navigation should advance along its planned route.");
            Assert.AreEqual(endPosition, root.transform.position);
            Assert.AreEqual(0, route.Count, "Completed route should be retired.");
            Assert.IsFalse((bool)U.Get(enemy, "hasGoal"));

            U.Set(dormancy, "pathBudget", 1);
            U.Set(enemy, "goal", startPosition);
            U.Set(enemy, "hasGoal", true);
            U.Set(enemy, "pauseSeconds", 0f);
            U.Set(enemy, "retrySeconds", 0f);
            U.Call(dormancy, "SimulateDormant", 1f);
            Assert.AreEqual(startPosition, U.Get(enemy, "position"),
                "Dormant Zimbo should create and follow a navigation path to its goal.");
            Assert.AreEqual(0, route.Count, "Generated route should clear after reaching its goal.");

        }
        finally
        {
            enemies.Remove(id);
            UnityEngine.Object.Destroy(root);
        }
    }

    [UnityTest]
    public System.Collections.IEnumerator CORE05_DormantEnemy_PlansLongTripsInWalkableSegments()
    {
        yield return U.LoadWorldTime();
        Type dormancyType = U.GameType("ZimboEnemyChunkDormancy");
        Type navigationType = U.GameType("ZimboWorldNavigation");
        Type enemyType = dormancyType.GetNestedType("Enemy", BindingFlags.NonPublic);
        Component dormancy = UnityEngine.Object.FindFirstObjectByType(dormancyType) as Component;
        Component navigation = U.Get(navigationType, "Instance") as Component;
        Assert.IsNotNull(dormancy);
        Assert.IsNotNull(navigation);

        Vector3 playerPosition = U.LocalPlayerGameObject().transform.position;
        object[] startNodeArgs = { playerPosition, 0, 0 };
        Assert.IsTrue((bool)navigationType.GetMethod("TryGetWorldNode").Invoke(navigation, startNodeArgs));
        int sx = (int)startNodeArgs[1];
        int sz = (int)startNodeArgs[2];
        Vector3 start = ReadNodePosition(navigationType, navigation, sx, sz);
        Vector3 destination = default;
        Vector3 projected = default;
        bool found = false;
        float oldSegmentDistance = (float)U.Get(dormancy, "planningSegmentDistance");
        const float segmentDistance = 3f;

        foreach (Vector2Int direction in new[] { Vector2Int.right, Vector2Int.left, Vector2Int.up, Vector2Int.down })
        {
            for (int distance = 12; distance <= 48; distance += 4)
            {
                int x = sx + direction.x * distance;
                int z = sz + direction.y * distance;
                if (!(bool)U.Call(navigation, "IsWalkable", x, z))
                    continue;
                Vector3 candidate = ReadNodePosition(navigationType, navigation, x, z);
                Vector3 flatDirection = candidate - start;
                flatDirection.y = 0f;
                if (flatDirection.magnitude <= segmentDistance * 2f)
                    continue;
                Vector3 candidateProjection = start + flatDirection.normalized * segmentDistance;
                if (!(bool)U.Call(navigation, "IsWalkable", candidateProjection))
                    continue;
                destination = candidate;
                projected = candidateProjection;
                found = true;
                break;
            }
            if (found)
                break;
        }
        Assert.IsTrue(found, "The world navigation should offer a walkable long-range segment from the loaded area.");

        object enemy = Activator.CreateInstance(enemyType, true);
        IList route = U.Get(enemy, "route") as IList;
        try
        {
            U.Set(dormancy, "planningSegmentDistance", segmentDistance);
            U.Set(enemy, "position", start);
            U.Set(enemy, "goal", destination);
            Assert.IsTrue((bool)U.Call(dormancy, "CreateSimulationPath", enemy));
            Assert.Greater(route.Count, 0);
            long last = (long)route[route.Count - 1];
            int endX = (int)U.Call(navigationType, "UnpackX", last);
            int endZ = (int)U.Call(navigationType, "UnpackZ", last);
            Vector3 segmentEnd = ReadNodePosition(navigationType, navigation, endX, endZ);
            Assert.LessOrEqual(Vector3.Distance(start, segmentEnd), segmentDistance + 1f,
                "Long trips must be split at the configured planning distance.");
            Assert.LessOrEqual(Vector3.Distance(projected, segmentEnd), 1f,
                "The first route segment should approach its projected walkable waypoint.");

            int blockedX = 0;
            int blockedZ = 0;
            bool foundBlockedNode = false;
            for (int dz = -48; dz <= 48 && !foundBlockedNode; dz++)
            {
                for (int dx = -48; dx <= 48; dx++)
                {
                    int gx = sx + dx;
                    int gz = sz + dz;
                    if ((bool)U.Call(navigation, "IsWalkable", gx, gz))
                        continue;
                    blockedX = gx;
                    blockedZ = gz;
                    foundBlockedNode = true;
                    break;
                }
            }
            Assert.IsTrue(foundBlockedNode, "The baked world navigation should contain blocked nodes.");
            U.Set(dormancy, "planningSegmentDistance", 1000f);
            U.Set(enemy, "position", start);
            U.Set(enemy, "goal", ReadNodePosition(navigationType, navigation, blockedX, blockedZ));
            Assert.IsFalse((bool)U.Call(dormancy, "CreateSimulationPath", enemy),
                "A dormant Zimbo must not create a route to a blocked goal node.");
            Assert.AreEqual(0, route.Count);

            Vector3 fallbackGoal = default;
            Vector3 fallbackPoint = default;
            Vector3 fallbackStart = default;
            bool foundFallback = false;
            Vector2Int[] directions = { Vector2Int.right, Vector2Int.left, Vector2Int.up, Vector2Int.down };
            for (int startDz = -16; startDz <= 16 && !foundFallback; startDz += 4)
            {
                for (int startDx = -16; startDx <= 16 && !foundFallback; startDx += 4)
                {
                    int candidateStartX = sx + startDx;
                    int candidateStartZ = sz + startDz;
                    if (!(bool)U.Call(navigation, "IsWalkable", candidateStartX, candidateStartZ))
                        continue;
                    Vector3 candidateStart = ReadNodePosition(
                        navigationType, navigation, candidateStartX, candidateStartZ);

                    foreach (Vector2Int direction in directions)
                    {
                        for (int distance = 12; distance <= 48 && !foundFallback; distance += 4)
                        {
                            int gx = candidateStartX + direction.x * distance;
                            int gz = candidateStartZ + direction.y * distance;
                            if (!(bool)U.Call(navigation, "IsWalkable", gx, gz))
                                continue;
                            Vector3 candidateGoal = ReadNodePosition(navigationType, navigation, gx, gz);
                            Vector3 flatDirection = candidateGoal - candidateStart;
                            flatDirection.y = 0f;
                            if (flatDirection.magnitude <= segmentDistance * 2f)
                                continue;
                            Vector3 blockedProjection = candidateStart + flatDirection.normalized * segmentDistance;
                            if ((bool)U.Call(navigation, "IsWalkable", blockedProjection))
                                continue;

                            for (int radius = 1; radius <= 4 && !foundFallback; radius++)
                            {
                                for (int i = 0; i < 8; i++)
                                {
                                    float angle = i * Mathf.PI / 4f;
                                    Vector3 detour = blockedProjection + new Vector3(
                                        Mathf.Cos(angle), 0f, Mathf.Sin(angle)) * radius;
                                    if (!(bool)U.Call(navigation, "IsWalkable", detour))
                                        continue;
                                    fallbackStart = candidateStart;
                                    fallbackGoal = candidateGoal;
                                    fallbackPoint = detour;
                                    foundFallback = true;
                                    break;
                                }
                            }
                        }
                        if (foundFallback)
                            break;
                    }
                }
            }
            Assert.IsTrue(foundFallback,
                "World navigation should contain a blocked projected point with a nearby walkable detour.");
            U.Set(dormancy, "planningSegmentDistance", segmentDistance);
            U.Set(enemy, "position", fallbackStart);
            U.Set(enemy, "goal", fallbackGoal);
            Assert.IsTrue((bool)U.Call(dormancy, "CreateSimulationPath", enemy),
                "A blocked projection should recover by routing to a nearby walkable detour.");
            Assert.Greater(route.Count, 0);
            long fallbackEndKey = (long)route[route.Count - 1];
            Vector3 fallbackEnd = ReadNodePosition(navigationType, navigation,
                (int)U.Call(navigationType, "UnpackX", fallbackEndKey),
                (int)U.Call(navigationType, "UnpackZ", fallbackEndKey));
            Assert.LessOrEqual(Vector3.Distance(fallbackEnd, fallbackPoint), 1.5f,
                "The generated route should end near the selected walkable detour.");

            Component manager = U.Get(U.GameType("ZimboWorldChunkManager"), "Instance") as Component;
            Vector2Int coordinate = (Vector2Int)U.Call(manager, "WorldToChunkCoordinate", start);
            object[] gridArgs = { coordinate, null };
            Assert.IsTrue((bool)navigationType.GetMethod("TryGetGrid").Invoke(navigation, gridArgs));
            UnityEngine.Object originalGrid = gridArgs[1] as UnityEngine.Object;
            Assert.IsNotNull(originalGrid);
            IDictionary lookup = U.Get(navigation, "lookup") as IDictionary;
            string chunkId = U.Get(originalGrid, "ChunkId") as string;
            int columns = (int)U.Get(originalGrid, "Columns");
            int rows = (int)U.Get(originalGrid, "Rows");
            float chunkWidth = (float)U.Get(originalGrid, "ChunkWidth");
            float chunkDepth = (float)U.Get(originalGrid, "ChunkDepth");
            float groundLocalY = (float)U.Get(originalGrid, "GroundLocalY");
            Type gridType = U.GameType("ZimboChunkNavigationData");
            UnityEngine.Object blockedGrid = ScriptableObject.CreateInstance(gridType);
            try
            {
                U.Set(blockedGrid, "chunkId", chunkId);
                U.Set(blockedGrid, "version", 1);
                U.Set(blockedGrid, "columns", columns);
                U.Set(blockedGrid, "rows", rows);
                U.Set(blockedGrid, "chunkWidth", chunkWidth);
                U.Set(blockedGrid, "chunkDepth", chunkDepth);
                U.Set(blockedGrid, "groundLocalY", groundLocalY);
                U.Set(blockedGrid, "blockedBits", Enumerable.Repeat((byte)255,
                    ((columns * rows) + 7) / 8).ToArray());
                U.Set(blockedGrid, "contentHash", "test-blocked-grid");
                lookup[chunkId] = blockedGrid;

                Vector3 chunkCenter = (Vector3)U.Call(manager, "ChunkCoordinateToWorld", coordinate);
                Vector3 blockedGoal = chunkCenter + Vector3.right * (segmentDistance * 2f);
                U.Set(enemy, "position", chunkCenter);
                U.Set(enemy, "goal", blockedGoal);
                Assert.IsFalse((bool)U.Call(dormancy, "CreateSimulationPath", enemy),
                    "Long-range planning must fail when the projected region and all detours are blocked.");
                Assert.AreEqual(0, route.Count);
            }
            finally
            {
                lookup[chunkId] = originalGrid;
                UnityEngine.Object.DestroyImmediate(blockedGrid);
            }
        }
        finally
        {
            U.Set(dormancy, "planningSegmentDistance", oldSegmentDistance);
        }
    }

    private static Vector3 ReadNodePosition(Type navigationType, Component navigation, int x, int z)
    {
        object[] args = { x, z, Vector3.zero };
        bool found = (bool)navigationType.GetMethod("TryGetNodePosition").Invoke(navigation, args);
        Assert.IsTrue(found, "Navigation node should have a world position.");
        return (Vector3)args[2];
    }

    [UnityTest]
    public System.Collections.IEnumerator CORE05_DormantEnemy_CancelCrossingXoaRouteVaPhucHoiMovement()
    {
        yield return U.LoadWorldTime();
        Type dormancyType = U.GameType("ZimboEnemyChunkDormancy");
        Component dormancy = UnityEngine.Object.FindFirstObjectByType(dormancyType) as Component;
        Type enemyType = dormancyType.GetNestedType("Enemy", System.Reflection.BindingFlags.NonPublic);
        GameObject root = new GameObject("Crossing cancel coverage");
        root.AddComponent<CharacterController>();
        root.AddComponent<UnityEngine.AI.NavMeshAgent>();
        Component movement = root.AddComponent(U.GameType("ZimboEnemyMovement"));
        object enemy = Activator.CreateInstance(enemyType, true);
        try
        {
            System.Collections.IList route = U.Get(enemy, "route") as System.Collections.IList;
            route.Add(101L);
            route.Add(102L);
            U.Set(enemy, "root", root);
            U.Set(enemy, "movement", movement);
            U.Set(enemy, "movementWasEnabled", false);
            U.Set(enemy, "crossing", true);
            U.Set(enemy, "hasGoal", true);
            U.Set(enemy, "routeIndex", 1);

            U.Call(dormancy, "CancelCrossing", enemy);
            Assert.IsFalse((bool)U.Get(enemy, "crossing"));
            Assert.IsFalse((bool)U.Get(enemy, "hasGoal"));
            Assert.AreEqual(0, route.Count);
            Assert.AreEqual(0, U.Get(enemy, "routeIndex"));
            Assert.IsFalse((movement as Behaviour).enabled,
                "Cancel crossing phải phục hồi trạng thái Movement trước khi unload.");

            U.Set(enemy, "crossing", false);
            U.Set(enemy, "hasGoal", true);
            U.Call(dormancy, "CancelCrossing", enemy);
            Assert.IsTrue((bool)U.Get(enemy, "hasGoal"),
                "Không có crossing thì không được sửa trạng thái enemy.");
        }
        finally
        {
            UnityEngine.Object.Destroy(root);
        }
    }

    [UnityTest]
    public System.Collections.IEnumerator CORE05_DormantEnemy_TamDungAxeNgoaiChunkVaResetKhiVaoChunkDaTai()
    {
        yield return U.LoadWorldTime();
        Type dormancyType = U.GameType("ZimboEnemyChunkDormancy");
        Component dormancy = UnityEngine.Object.FindFirstObjectByType(dormancyType) as Component;
        GameObject player = U.LocalPlayerGameObject();
        System.Collections.IDictionary enemies = U.Get(dormancy, "enemies") as System.Collections.IDictionary;
        Type enemyType = dormancyType.GetNestedType("Enemy", System.Reflection.BindingFlags.NonPublic);
        object enemy = Activator.CreateInstance(enemyType, true);
        GameObject root = new GameObject("Dormant axe transition test enemy");
        Component health = root.AddComponent(U.GameType("ZimboEnemyHealth"));
        int id = 987655;

        try
        {
            U.Set(dormancy, "pathBudget", 0);
            U.Set(enemy, "root", root);
            U.Set(enemy, "health", health);
            U.Set(enemy, "dormant", true);
            U.Set(enemy, "pausedAxeAction", true);
            U.Set(enemy, "position", new Vector3(10000f, 0f, 10000f));
            enemies.Add(id, enemy);

            U.Call(dormancy, "SimulateDormant", 0.5f);
            Assert.IsTrue((bool)U.Get(enemy, "pausedAxeAction"));
            Assert.AreEqual(new Vector3(10000f, 0f, 10000f), U.Get(enemy, "position"),
                "Axe action phải chờ Chunk được load, không mô phỏng thay thế.");

            U.Set(enemy, "pausedAxeAction", false);
            U.Set(enemy, "position", player.transform.position);
            U.Set(enemy, "enteredLoadedChunk", false);
            U.Set(enemy, "pursuingLastSeen", true);
            U.Set(enemy, "hasGoal", true);
            U.Set(enemy, "routeIndex", 1);
            System.Collections.IList route = U.Get(enemy, "route") as System.Collections.IList;
            route.Add(123L);
            U.Set(enemy, "pauseSeconds", 0.5f);

            U.Call(dormancy, "SimulateDormant", 0.1f);
            Assert.IsTrue((bool)U.Get(enemy, "enteredLoadedChunk"));
            Assert.IsFalse((bool)U.Get(enemy, "pursuingLastSeen"));
            Assert.IsFalse((bool)U.Get(enemy, "hasGoal"));
            Assert.AreEqual(0, route.Count);
            Assert.AreEqual(0, U.Get(enemy, "routeIndex"));
        }
        finally
        {
            enemies.Remove(id);
            UnityEngine.Object.DestroyImmediate(root);
        }
    }

    [UnityTest]
    public System.Collections.IEnumerator CORE05_DormantEnemy_WakeBoQuaChetChuaDuThoiGianDangChoVaNgoaiChunk()
    {
        yield return U.LoadWorldTime();
        Type dormancyType = U.GameType("ZimboEnemyChunkDormancy");
        Component dormancy = UnityEngine.Object.FindFirstObjectByType(dormancyType) as Component;
        System.Collections.IDictionary enemies = U.Get(dormancy, "enemies") as System.Collections.IDictionary;
        Type enemyType = dormancyType.GetNestedType("Enemy", System.Reflection.BindingFlags.NonPublic);
        List<GameObject> roots = new List<GameObject>();
        List<int> ids = new List<int>();
        float oldWakeInterior = (float)U.Get(dormancy, "wakeInteriorDistance");
        bool oldLogEvents = (bool)U.Get(dormancy, "logEvents");

        try
        {
            object notDormant = Activator.CreateInstance(enemyType, true);
            GameObject notDormantRoot = new GameObject("Wake skip active enemy");
            roots.Add(notDormantRoot);
            U.Set(notDormant, "root", notDormantRoot);
            U.Set(notDormant, "health", notDormantRoot.AddComponent(U.GameType("ZimboEnemyHealth")));
            U.Set(notDormant, "dormant", false);
            enemies.Add(987660, notDormant);
            ids.Add(987660);

            object missingHealth = Activator.CreateInstance(enemyType, true);
            GameObject missingHealthRoot = new GameObject("Wake skip missing health");
            roots.Add(missingHealthRoot);
            U.Set(missingHealth, "root", missingHealthRoot);
            U.Set(missingHealth, "dormant", true);
            enemies.Add(987661, missingHealth);
            ids.Add(987661);

            object dead = Activator.CreateInstance(enemyType, true);
            GameObject deadRoot = new GameObject("Wake skip dead enemy");
            roots.Add(deadRoot);
            Component deadHealth = deadRoot.AddComponent(U.GameType("ZimboEnemyHealth"));
            U.Call(deadHealth, "TakeDamage", 1000f);
            Assert.IsTrue((bool)U.Get(deadHealth, "IsDead"));
            U.Set(dead, "root", deadRoot);
            U.Set(dead, "health", deadHealth);
            U.Set(dead, "dormant", true);
            enemies.Add(987662, dead);
            ids.Add(987662);

            object tooRecent = Activator.CreateInstance(enemyType, true);
            GameObject recentRoot = new GameObject("Wake skip short dormancy");
            roots.Add(recentRoot);
            U.Set(tooRecent, "root", recentRoot);
            U.Set(tooRecent, "health", recentRoot.AddComponent(U.GameType("ZimboEnemyHealth")));
            U.Set(tooRecent, "dormant", true);
            U.Set(tooRecent, "dormantSeconds", 0.1f);
            enemies.Add(987663, tooRecent);
            ids.Add(987663);

            object retry = Activator.CreateInstance(enemyType, true);
            GameObject retryRoot = new GameObject("Wake skip retry cooldown");
            roots.Add(retryRoot);
            U.Set(retry, "root", retryRoot);
            U.Set(retry, "health", retryRoot.AddComponent(U.GameType("ZimboEnemyHealth")));
            U.Set(retry, "dormant", true);
            U.Set(retry, "dormantSeconds", 5f);
            U.Set(retry, "nextWakeAttempt", Time.time + 10f);
            enemies.Add(987664, retry);
            ids.Add(987664);

            object outside = Activator.CreateInstance(enemyType, true);
            GameObject outsideRoot = new GameObject("Wake skip unloaded chunk");
            roots.Add(outsideRoot);
            Vector3 outsidePosition = new Vector3(10000f, 0f, 10000f);
            outsideRoot.transform.position = outsidePosition;
            U.Set(outside, "root", outsideRoot);
            U.Set(outside, "health", outsideRoot.AddComponent(U.GameType("ZimboEnemyHealth")));
            U.Set(outside, "dormant", true);
            U.Set(outside, "dormantSeconds", 5f);
            U.Set(outside, "position", outsidePosition);
            enemies.Add(987665, outside);
            ids.Add(987665);

            Vector3 loadedPosition = U.LocalPlayerGameObject().transform.position;
            Assert.IsTrue((bool)U.Call(U.Get(dormancy, "navigation"), "IsWalkable", loadedPosition),
                "Điểm Player trong Chunk đã tải phải có node walkable cho test Wake.");
            object noNavMesh = Activator.CreateInstance(enemyType, true);
            GameObject noNavMeshRoot = new GameObject("Wake skip without nearby NavMesh");
            roots.Add(noNavMeshRoot);
            noNavMeshRoot.transform.position = loadedPosition + Vector3.up * 10f;
            U.Set(noNavMesh, "root", noNavMeshRoot);
            U.Set(noNavMesh, "health", noNavMeshRoot.AddComponent(U.GameType("ZimboEnemyHealth")));
            U.Set(noNavMesh, "dormant", true);
            U.Set(noNavMesh, "dormantSeconds", 5f);
            U.Set(noNavMesh, "position", noNavMeshRoot.transform.position);
            enemies.Add(987667, noNavMesh);
            ids.Add(987667);

            object warpFail = Activator.CreateInstance(enemyType, true);
            GameObject warpFailRoot = new GameObject("Wake retry after failed agent Warp");
            roots.Add(warpFailRoot);
            warpFailRoot.transform.position = loadedPosition;
            UnityEngine.AI.NavMeshAgent warpFailAgent = warpFailRoot.AddComponent<UnityEngine.AI.NavMeshAgent>();
            U.Set(warpFail, "root", warpFailRoot);
            U.Set(warpFail, "agent", warpFailAgent);
            U.Set(warpFail, "health", warpFailRoot.AddComponent(U.GameType("ZimboEnemyHealth")));
            U.Set(warpFail, "dormant", true);
            U.Set(warpFail, "dormantSeconds", 5f);
            U.Set(warpFail, "position", loadedPosition);
            enemies.Add(987668, warpFail);
            ids.Add(987668);

            object ready = Activator.CreateInstance(enemyType, true);
            GameObject readyRoot = new GameObject("Wake eligible enemy");
            roots.Add(readyRoot);
            readyRoot.transform.position = loadedPosition;
            UnityEngine.AI.NavMeshAgent readyAgent = readyRoot.AddComponent<UnityEngine.AI.NavMeshAgent>();
            readyAgent.enabled = false;
            U.Set(ready, "root", readyRoot);
            U.Set(ready, "agent", readyAgent);
            U.Set(ready, "health", readyRoot.AddComponent(U.GameType("ZimboEnemyHealth")));
            U.Set(ready, "dormant", true);
            U.Set(ready, "dormantSeconds", 5f);
            U.Set(ready, "position", loadedPosition);
            U.Set(ready, "hasGoal", true);
            (U.Get(ready, "route") as System.Collections.IList).Add(5L);
            enemies.Add(987666, ready);
            ids.Add(987666);
            U.Set(dormancy, "wakeInteriorDistance", 0f);
            U.Set(dormancy, "logEvents", true);
            UnityEngine.TestTools.LogAssert.Expect(LogType.Log,
                new System.Text.RegularExpressions.Regex("\\[Zimbo Dormancy\\] Wake: Wake eligible enemy"));

            U.Call(dormancy, "TryWakeEnemies");
            foreach (int id in ids)
            {
                if (id == 987660)
                {
                    Assert.IsFalse((bool)U.Get(enemies[id], "dormant"));
                    continue;
                }
                if (id == 987666)
                {
                    Assert.IsFalse((bool)U.Get(enemies[id], "dormant"));
                    continue;
                }
                if (id == 987668)
                {
                    Assert.IsTrue((bool)U.Get(enemies[id], "dormant"));
                    Assert.IsFalse(warpFailRoot.activeSelf);
                    Assert.Greater((float)U.Get(enemies[id], "nextWakeAttempt"), Time.time);
                    continue;
                }
                Assert.IsTrue((bool)U.Get(enemies[id], "dormant"),
                    "Enemy không đủ điều kiện phải tiếp tục Dormant.");
            }
            Assert.IsFalse((bool)U.Get(ready, "dormant"),
                "Enemy đủ điều kiện trong Chunk hợp lệ phải Wake.");
            Assert.IsTrue(readyRoot.activeSelf);
            Assert.IsFalse((bool)U.Get(ready, "hasGoal"));
            Assert.AreEqual(0, (U.Get(ready, "route") as System.Collections.IList).Count);
            Assert.IsTrue((bool)U.Get(deadHealth, "IsDead"));
        }
        finally
        {
            U.Set(dormancy, "wakeInteriorDistance", oldWakeInterior);
            U.Set(dormancy, "logEvents", oldLogEvents);
            foreach (int id in ids)
                enemies.Remove(id);
            foreach (GameObject root in roots)
                if (root) UnityEngine.Object.DestroyImmediate(root);
        }
    }

    [UnityTest]
    public System.Collections.IEnumerator CORE05_DormantEnemy_DonCaTheChetVaHetHanGiuCaTheConHan()
    {
        yield return U.LoadWorldTime();
        Type dormancyType = U.GameType("ZimboEnemyChunkDormancy");
        Component dormancy = UnityEngine.Object.FindFirstObjectByType(dormancyType) as Component;
        System.Collections.IDictionary enemies = U.Get(dormancy, "enemies") as System.Collections.IDictionary;
        Type enemyType = dormancyType.GetNestedType("Enemy", System.Reflection.BindingFlags.NonPublic);
        float oldMaxDormantSeconds = (float)U.Get(dormancy, "maxDormantSeconds");
        object oldLogEvents = U.Get(dormancy, "logEvents");
        U.Set(dormancy, "maxDormantSeconds", 5f);
        U.Set(dormancy, "logEvents", true);
        int expiredId = 987670, deadId = 987671, aliveId = 987672;
        var roots = new List<GameObject>();
        try
        {
            object expired = Activator.CreateInstance(enemyType, true);
            GameObject expiredRoot = new GameObject("Dormant expired enemy"); roots.Add(expiredRoot);
            U.Set(expired, "root", expiredRoot);
            U.Set(expired, "health", expiredRoot.AddComponent(U.GameType("ZimboEnemyHealth")));
            U.Set(expired, "dormant", true); U.Set(expired, "dormantSeconds", 4.9f);
            enemies.Add(expiredId, expired);

            object dead = Activator.CreateInstance(enemyType, true);
            GameObject deadRoot = new GameObject("Dormant dead enemy"); roots.Add(deadRoot);
            Component deadHealth = deadRoot.AddComponent(U.GameType("ZimboEnemyHealth"));
            U.Call(deadHealth, "TakeDamage", 10000f);
            U.Set(dead, "root", deadRoot); U.Set(dead, "health", deadHealth);
            enemies.Add(deadId, dead);

            object alive = Activator.CreateInstance(enemyType, true);
            GameObject aliveRoot = new GameObject("Dormant alive enemy"); roots.Add(aliveRoot);
            U.Set(alive, "root", aliveRoot);
            U.Set(alive, "health", aliveRoot.AddComponent(U.GameType("ZimboEnemyHealth")));
            U.Set(alive, "dormant", true); U.Set(alive, "dormantSeconds", 1f);
            enemies.Add(aliveId, alive);

            UnityEngine.TestTools.LogAssert.Expect(LogType.Log,
                new System.Text.RegularExpressions.Regex("Timeout: Dormant expired enemy"));
            U.Call(dormancy, "RemoveExpiredEnemies", 0.2f);
            Assert.IsFalse(enemies.Contains(expiredId), "Ca thể ngủ đông vượt TTL phải bị xóa.");
            Assert.IsFalse(enemies.Contains(deadId), "Ca thể đã chết phải bị xóa khỏi registry.");
            Assert.IsTrue(enemies.Contains(aliveId), "Ca thể còn hạn phải được giữ lại.");
            Assert.AreEqual(1.2f, (float)U.Get(alive, "dormantSeconds"), 0.01f);

            float fixedValue = (float)U.Call(dormancyType, "RandomRange", alive, 3f, 3f);
            Assert.AreEqual(3f, fixedValue, "Khoảng random rỗng phải trả min.");
            float sampled = (float)U.Call(dormancyType, "RandomRange", alive, 2f, 4f);
            Assert.That(sampled, Is.InRange(2f, 4f));
            Assert.AreNotEqual(0u, U.Get(alive, "randomState"));
        }
        finally
        {
            U.Set(dormancy, "maxDormantSeconds", oldMaxDormantSeconds);
            U.Set(dormancy, "logEvents", oldLogEvents);
            enemies.Remove(expiredId); enemies.Remove(deadId); enemies.Remove(aliveId);
            foreach (GameObject root in roots) if (root) UnityEngine.Object.Destroy(root);
        }
    }

    [Test]
    public void CORE05_PlayerHealthDebugHotkeys_ExerciseEditorActionsAndValidation()
    {
        GameObject root = new GameObject("HP debug hotkeys coverage");
        root.SetActive(false);
        Component health = root.AddComponent(U.GameType("ZimboPlayerHealth"));
        Component hotkeys = root.AddComponent(U.GameType("ZimboPlayerHealthDebugHotkeys"));
        try
        {
            U.Call(health, "InitializeForNewWorld");
            U.Set(hotkeys, "playerHealth", health);
            U.Set(hotkeys, "logDebugActions", false);
            U.Set(hotkeys, "damageAmount", 20f);
            U.Call(hotkeys, "TestDamage");
            Assert.AreEqual(80f, U.Get(health, "CurrentHealth"));

            U.Call(hotkeys, "TestHeal");
            Assert.AreEqual(100f, U.Get(health, "CurrentHealth"),
                "Default heal action should select a Health ContextMenu heal method.");
            U.Call(hotkeys, "TestDamage");
            U.Call(hotkeys, "TestReset");
            Assert.AreEqual(100f, U.Get(health, "CurrentHealth"),
                "Reset should invoke the Health editor reset action.");

            U.Call(hotkeys, "TestInstantDeath");
            Assert.IsTrue((bool)U.Get(health, "IsDead"));
            U.Call(hotkeys, "TestDamage");
            U.Call(hotkeys, "TestHeal");
            Assert.IsTrue((bool)U.Get(health, "IsDead"),
                "Damage and heal shortcuts must not alter a dead Player.");
            U.Call(hotkeys, "TestReset");
            Assert.IsFalse((bool)U.Get(health, "IsDead"));

            Assert.IsTrue((bool)U.Call(hotkeys, "InvokeExistingContextMenu", "heal"));
            Assert.IsTrue((bool)U.Call(hotkeys, "InvokeExistingContextMenu", "reset"));
            Assert.IsFalse((bool)U.Call(hotkeys, "InvokeFloatHeal", 10f),
                "The helper must reject Heal overloads requiring a non-optional source.");
            U.Set(hotkeys, "damageAmount", -1f);
            U.Set(hotkeys, "healAmount", 0f);
            U.Call(hotkeys, "OnValidate");
            Assert.AreEqual(0.01f, U.Get(hotkeys, "damageAmount"));
            Assert.AreEqual(0.01f, U.Get(hotkeys, "healAmount"));
        }
        finally
        {
            UnityEngine.Object.DestroyImmediate(root);
        }
    }

    [Test]
    public void CORE05_PlayerHealth_DamageHealDeathReviveVaSaveState()
    {
        var host = new GameObject("CORE05 Player Health state test");
        host.SetActive(false);
        Component health = host.AddComponent(U.GameType("ZimboPlayerHealth"));
        Type healingSource = U.GameType("ZimboHealingSource");
        object bandage = Enum.Parse(healingSource, "Bandage");
        object food = Enum.Parse(healingSource, "FoodOrDrink");
        try
        {
            U.Call(health, "InitializeForNewWorld");
            Assert.AreEqual(100f, U.Get(health, "CurrentHealth"));
            Assert.IsFalse((bool)U.Call(health, "TakeDamage", 0f, "zero"));
            Assert.IsFalse((bool)U.Call(health, "TakeDamage", float.NaN, "nan"));
            U.Call(health, "set_DamageTakenMultiplier", 0.5f);
            Assert.IsTrue((bool)U.Call(health, "TakeDamage", 160f, "hit-1"));
            Assert.AreEqual(20f, U.Get(health, "CurrentHealth"));
            Assert.IsFalse((bool)U.Call(health, "TakeDamage", 160f, "hit-1"), "Hit key trùng phải bị chặn.");
            Assert.IsFalse((bool)U.Call(health, "Heal", 0f, bandage));
            Assert.IsTrue((bool)U.Call(health, "Heal", 100f, food));
            Assert.AreEqual(50f, U.Get(health, "CurrentHealth"), "Food/drink phải bị giới hạn bởi cap.");
            Assert.IsTrue((bool)U.Call(health, "Heal", 100f, bandage));
            Assert.AreEqual(100f, U.Get(health, "CurrentHealth"));

            Assert.IsTrue((bool)U.Call(health, "SetMaxHealth", 200f, true));
            Assert.AreEqual(200f, U.Get(health, "CurrentHealth"), "Giữ tỷ lệ HP khi tăng MaxHP.");
            Assert.IsTrue((bool)U.Call(health, "SetMaxHealth", 100f, false));
            Assert.IsFalse((bool)U.Call(health, "SetMaxHealth", 100f, false), "MaxHP không đổi không tạo mutation.");
            Assert.IsFalse((bool)U.Call(health, "AddMaxHealth", float.PositiveInfinity, true));
            Assert.IsTrue((bool)U.Call(health, "AddMaxHealth", 10f, false));
            Assert.AreEqual(110f, U.Get(health, "MaxHealth"));
            U.Call(health, "RegisterHitKey", "");
            for (int i = 0; i < 257; i++) U.Call(health, "RegisterHitKey", "capacity-" + i);
            var recentKeys = U.Get(health, "recentHitKeys") as System.Collections.Generic.HashSet<string>;
            Assert.AreEqual(256, recentKeys.Count, "Hit key history phải giữ giới hạn bộ nhớ.");
            Assert.IsFalse(recentKeys.Contains("capacity-0"), "Hit key cũ nhất phải bị loại khỏi cửa sổ.");

            Assert.IsTrue((bool)U.Call(health, "TakeDamage", 1000f, "lethal"));
            Assert.IsTrue((bool)U.Get(health, "IsDead"));
            Assert.IsFalse((bool)U.Call(health, "Heal", 10f, bandage));
            Assert.IsFalse((bool)U.Call(health, "TakeDamage", 10f, "after-death"));
            string deadSave = (string)U.Call(health, "CaptureWorldState");
            U.Call(health, "Revive", 0.25f);
            Assert.IsFalse((bool)U.Get(health, "IsDead"));
            Assert.AreEqual(27.5f, U.Get(health, "CurrentHealth"));
            U.Call(health, "ApplyWorldState", deadSave);
            Assert.IsTrue((bool)U.Get(health, "IsDead"));
            Assert.Throws<System.InvalidOperationException>(() => U.Call(health, "ApplyWorldState", "{}"));
        }
        finally
        {
            UnityEngine.Object.DestroyImmediate(host);
        }
    }

    [Test]
    public void CORE05_PlayerMovement_SanitizeAimVaChonHuongTheoSector()
    {
        Type movement = U.GameType("ZimboPlayerMovement");
        Vector3 flat = (Vector3)U.Call(movement, "SanitizeWorldDirection", new Vector3(3f, 9f, 4f), false);
        Assert.AreEqual(1f, flat.magnitude, 0.001f);
        Assert.AreEqual(0f, flat.y);
        Assert.AreEqual(Vector3.zero,
            U.Call(movement, "SanitizeWorldDirection", new Vector3(float.NaN, 0f, 1f), true));
        Assert.AreEqual(Vector3.zero,
            U.Call(movement, "SanitizeWorldDirection", Vector3.zero, false));
        Assert.AreEqual("Right", U.Call(movement, "GetNearestDirection", new Vector3(1f, 0f, 0f)));
        Assert.AreEqual("Left", U.Call(movement, "GetNearestDirection", new Vector3(-1f, 0f, 0f)));
        Assert.AreEqual("Up", U.Call(movement, "GetNearestDirection", new Vector3(0f, 0f, 1f)));
        Assert.AreEqual("Down", U.Call(movement, "GetNearestDirection", new Vector3(0f, 0f, -1f)));
        Assert.AreEqual(0f, U.Call(movement, "GetSectorCenter", "Right"));
        Assert.AreEqual(90f, U.Call(movement, "GetSectorCenter", "Up"));
        Assert.AreEqual(180f, U.Call(movement, "GetSectorCenter", "Left"));
        Assert.AreEqual(-90f, U.Call(movement, "GetSectorCenter", "unknown"));
    }

    [Test]
    public void CORE05_PlayerMovement_RecoilPulseProducesAndCompletesVelocity()
    {
        Type movementType = U.GameType("ZimboPlayerMovement");
        Type pulseType = movementType.GetNestedType("RecoilPulse", BindingFlags.NonPublic);
        GameObject root = new GameObject("Player recoil coverage");
        root.SetActive(false);
        Component movement = root.AddComponent(movementType);
        IList pulses = U.Get(movement, "recoilPulses") as IList;
        try
        {
            U.Set(movement, "recoilDecelerationPower", 1f);
            Assert.AreEqual(Vector3.zero, U.Call(movement, "CalculateRecoilVelocity", 0.1f),
                "No active recoil pulse produces no velocity.");
            Assert.AreEqual(Vector3.zero, U.Call(movement, "CalculateRecoilVelocity", 0f),
                "A zero timestep must not advance recoil.");

            object pulse = Activator.CreateInstance(pulseType);
            U.Set(pulse, "direction", Vector3.back);
            U.Set(pulse, "distance", 2f);
            U.Set(pulse, "duration", 1f);
            U.Set(pulse, "elapsed", 0f);
            pulses.Add(pulse);

            Vector3 initialVelocity = (Vector3)U.Call(movement, "CalculateRecoilVelocity", 0.25f);
            Assert.AreEqual(Vector3.back * 3.5f, initialVelocity,
                "A recoil pulse should convert eased displacement into frame velocity.");
            Assert.AreEqual(1, pulses.Count, "An unfinished pulse remains active for the next frame.");

            Vector3 finalVelocity = (Vector3)U.Call(movement, "CalculateRecoilVelocity", 0.75f);
            Assert.AreEqual(Vector3.back * 1.5f, finalVelocity,
                "The remaining pulse displacement should be conserved as it reaches completion.");
            Assert.AreEqual(0, pulses.Count, "A completed recoil pulse must be removed.");
        }
        finally
        {
            pulses.Clear();
            UnityEngine.Object.DestroyImmediate(root);
        }
    }

    [UnityTest]
    public System.Collections.IEnumerator CORE05_WorldChunks_CoordinateHashAndResolveAreStable()
    {
        yield return U.LoadWorldTime();
        Type managerType = U.GameType("ZimboWorldChunkManager");
        GameObject host = new GameObject("Chunk manager deterministic helpers");
        host.SetActive(false);
        Component manager = host.AddComponent(managerType);
        Type optionType = U.GameType("ZimboChunkPrefabOption");
        Type saveType = U.GameType("ZimboWorldSaveSystem");
        Component save = U.Get(saveType, "Instance") as Component;
        try
        {
            U.Set(manager, "saveSystem", save);
            U.Set(manager, "worldOrigin", new Vector3(100f, 0f, 200f));
            U.Set(manager, "chunkLocalMinimum", new Vector2(-5f, -6f));
            U.Set(manager, "chunkSize", new Vector2(10f, 20f));
            Assert.AreEqual(new Vector2Int(-1, -1),
                U.Call(manager, "WorldToChunkCoordinate", new Vector3(94.99f, 0f, 193.99f)));
            Assert.AreEqual(new Vector3(110f, 0f, 160f),
                U.Call(manager, "ChunkCoordinateToWorld", new Vector2Int(1, -2)));
            Assert.AreEqual(new Vector3(105f, 0f, 154f),
                U.Call(manager, "NavigationChunkMinimumWorld", new Vector2Int(1, -2)));

            Assert.AreEqual(-2, U.Call(managerType, "FloorDivideByTwo", -3));
            Assert.AreEqual(-1, U.Call(managerType, "FloorDivideByTwo", -2));
            Assert.AreEqual(1, U.Call(managerType, "FloorDivideByTwo", 3));
            uint hash = (uint)U.Call(managerType, "HashCoordinate", -908, new Vector2Int(-4, 12));
            Assert.AreEqual(hash, U.Call(managerType, "HashCoordinate", -908, new Vector2Int(-4, 12)));
            Assert.AreNotEqual(hash, U.Call(managerType, "HashCoordinate", -908, new Vector2Int(-3, 12)));

            IList options = U.CreateList(optionType);
            Assert.IsNull(U.Call(manager, "SelectWeightedPrefab", new Vector2Int(0, 0), options));
            object onlyOption = Activator.CreateInstance(optionType);
            U.Set(onlyOption, "id", "  chunk_one  ");
            options.Add(onlyOption);
            Assert.AreEqual("chunk_one", U.Call(manager, "SelectWeightedPrefab", new Vector2Int(0, 0), options));
            object secondOption = Activator.CreateInstance(optionType);
            U.Set(secondOption, "id", "chunk_two");
            U.Set(secondOption, "weight", 0);
            U.Set(onlyOption, "weight", 2);
            options.Add(secondOption);
            Assert.AreEqual("chunk_one", U.Call(manager, "SelectWeightedPrefab", new Vector2Int(0, 0), options),
                "Weight bằng 0 không được chọn khi tổng trọng số còn hợp lệ.");
            U.Set(onlyOption, "weight", 0);
            Assert.IsNull(U.Call(manager, "SelectWeightedPrefab", new Vector2Int(0, 0), options),
                "Tổng weight 0 không thể chọn prefab.");

            U.Set(manager, "enableAdjacencyRules", false);
            Assert.IsTrue((bool)U.Call(manager, "CanNeighbor", "", ""));
            U.Set(manager, "enableAdjacencyRules", true);
            Assert.IsFalse((bool)U.Call(manager, "CanNeighbor", "", "chunk_one"));
            System.Collections.Generic.HashSet<string> blocked =
                U.Get(manager, "blockedPairLookup") as System.Collections.Generic.HashSet<string>;
            blocked.Add((string)U.Call(managerType, "MakePairKey", "chunk_one", "chunk_two"));
            Assert.IsFalse((bool)U.Call(manager, "CanNeighbor", " chunk_two ", "chunk_one"),
                "Luật kề phải đối xứng và bỏ khoảng trắng.");
            Assert.IsTrue((bool)U.Call(manager, "CanNeighbor", "chunk_one", "chunk_three"));

            U.Set(manager, "configurationValid", true);
            System.Collections.IDictionary lookup = U.Get(manager, "prefabLookup") as System.Collections.IDictionary;
            lookup.Add("chunk_one", onlyOption);
            var discovered = U.Get(manager, "discoveredChunks") as System.Collections.IDictionary;
            Vector2Int coordinate = new Vector2Int(-7, 4);
            discovered[coordinate] = "  chunk_one  ";
            object[] args = { coordinate, null };
            Assert.IsTrue((bool)managerType.GetMethod("TryResolveChunkPrefabId").Invoke(manager, args));
            Assert.AreEqual("chunk_one", args[1]);
            discovered[coordinate] = "unknown";
            args[1] = null;
            Assert.IsFalse((bool)managerType.GetMethod("TryResolveChunkPrefabId").Invoke(manager, args));
            U.Set(manager, "configurationValid", false);
            args[1] = null;
            Assert.IsFalse((bool)managerType.GetMethod("TryResolveChunkPrefabId").Invoke(manager, args));

            IList validPrefabs = U.Get(manager, "validPrefabs") as IList;
            validPrefabs.Clear();
            validPrefabs.Add(onlyOption);
            U.Set(manager, "saveSystem", save);
            U.Set(manager, "useBalancedDistribution", false);
            Assert.AreEqual("chunk_one", U.Call(manager, "SelectPrefabId", new Vector2Int(2, 2)),
                "A single configured prefab is selected directly.");

            U.Set(onlyOption, "weight", 1);
            U.Set(secondOption, "weight", 1);
            validPrefabs.Add(secondOption);
            U.Set(manager, "useBalancedDistribution", true);
            var balancedIds = new HashSet<string>();
            balancedIds.Add((string)U.Call(manager, "SelectPrefabId", new Vector2Int(-2, -2)));
            balancedIds.Add((string)U.Call(manager, "SelectPrefabId", new Vector2Int(-1, -2)));
            balancedIds.Add((string)U.Call(manager, "SelectPrefabId", new Vector2Int(-2, -1)));
            balancedIds.Add((string)U.Call(manager, "SelectPrefabId", new Vector2Int(-1, -1)));
            Assert.AreEqual(2, balancedIds.Count,
                "Balanced prefab selection distributes both IDs across a 2x2 block, including negative coordinates.");

            U.Set(manager, "useBalancedDistribution", false);
            U.Set(manager, "enableAdjacencyRules", false);
            string weighted = (string)U.Call(manager, "SelectPrefabId", new Vector2Int(5, 5));
            Assert.Contains(weighted, new[] { "chunk_one", "chunk_two" });

            U.Set(manager, "enableAdjacencyRules", true);
            blocked.Add((string)U.Call(managerType, "MakePairKey", "chunk_two", "chunk_three"));
            discovered.Clear();
            foreach (Vector2Int offset in new[]
                     { Vector2Int.up, Vector2Int.down, Vector2Int.left, Vector2Int.right })
                discovered[offset] = "chunk_three";
            Assert.AreEqual("chunk_one", U.Call(manager, "SelectPrefabId", Vector2Int.zero),
                "Adjacency rules retain the compatible candidate.");
            blocked.Add((string)U.Call(managerType, "MakePairKey", "chunk_one", "chunk_three"));
            U.Set(manager, "universalConnectorChunkId", "chunk_connector");
            UnityEngine.TestTools.LogAssert.Expect(LogType.Warning,
                new System.Text.RegularExpressions.Regex("Không có ứng viên phù hợp"));
            Assert.AreEqual("chunk_connector", U.Call(manager, "SelectPrefabId", Vector2Int.zero),
                "The configured connector is used when every prefab violates adjacent saved chunks.");
        }
        finally
        {
            UnityEngine.Object.DestroyImmediate(host);
        }
    }

    [Test]
    public void CORE05_WorldChunks_ValidatePrefabAndAdjacencyConfiguration()
    {
        Type managerType = U.GameType("ZimboWorldChunkManager");
        Type optionType = U.GameType("ZimboChunkPrefabOption");
        Type ruleType = U.GameType("ZimboChunkAdjacencyBlock");
        GameObject host = new GameObject("Chunk configuration validation");
        host.SetActive(false);
        Component manager = host.AddComponent(managerType);
        GameObject prefabA = new GameObject("coverage connector prefab");
        GameObject prefabB = new GameObject("coverage other prefab");
        try
        {
            U.Set(manager, "chunkPrefabs", null);
            Assert.IsFalse((bool)U.Call(manager, "BuildPrefabLookup"), "Không có prefab phải từ chối cấu hình.");
            U.Set(manager, "chunkPrefabs", Array.CreateInstance(optionType, 0));
            Assert.IsFalse((bool)U.Call(manager, "BuildPrefabLookup"), "Danh sách prefab rỗng phải bị từ chối.");
            object invalid = Activator.CreateInstance(optionType);
            U.Set(invalid, "prefab", null);
            Array invalidOptions = Array.CreateInstance(optionType, 1);
            invalidOptions.SetValue(invalid, 0);
            U.Set(manager, "chunkPrefabs", invalidOptions);
            Assert.IsFalse((bool)U.Call(manager, "BuildPrefabLookup"), "Option không có prefab không hợp lệ.");

            object bridge = Activator.CreateInstance(optionType);
            U.Set(bridge, "id", " bridge ");
            U.Set(bridge, "prefab", prefabA);
            U.Set(bridge, "weight", 2);
            object other = Activator.CreateInstance(optionType);
            U.Set(other, "id", "other");
            U.Set(other, "prefab", prefabB);
            U.Set(other, "weight", 2);
            Array options = Array.CreateInstance(optionType, 2);
            options.SetValue(bridge, 0);
            options.SetValue(other, 1);
            U.Set(manager, "chunkPrefabs", options);
            U.Set(manager, "enableAdjacencyRules", false);
            Assert.IsTrue((bool)U.Call(manager, "BuildPrefabLookup"));
            Assert.IsTrue((bool)U.Get(manager, "useBalancedDistribution"),
                "Hai đến bốn prefab đồng trọng số dùng bộ chia cân bằng.");

            U.Set(other, "weight", 1);
            options.SetValue(other, 1);
            U.Set(manager, "chunkPrefabs", options);
            Assert.IsTrue((bool)U.Call(manager, "BuildPrefabLookup"));
            Assert.IsFalse((bool)U.Get(manager, "useBalancedDistribution"));

            U.Set(other, "id", "bridge");
            options.SetValue(other, 1);
            U.Set(manager, "chunkPrefabs", options);
            UnityEngine.TestTools.LogAssert.Expect(LogType.Error,
                new System.Text.RegularExpressions.Regex("ID Chunk bị trùng"));
            Assert.IsFalse((bool)U.Call(manager, "BuildPrefabLookup"));

            U.Set(other, "id", "other");
            options.SetValue(other, 1);
            U.Set(manager, "chunkPrefabs", options);
            U.Set(manager, "enableAdjacencyRules", true);
            U.Set(manager, "universalConnectorChunkId", "missing");
            UnityEngine.TestTools.LogAssert.Expect(LogType.Error,
                new System.Text.RegularExpressions.Regex("Chunk chuyển tiếp không tồn tại"));
            Assert.IsFalse((bool)U.Call(manager, "BuildPrefabLookup"));

            U.Set(manager, "universalConnectorChunkId", "bridge");
            IList rules = U.CreateList(ruleType);
            object badRule = Activator.CreateInstance(ruleType);
            U.Set(badRule, "firstChunkId", "bridge");
            U.Set(badRule, "secondChunkId", "unknown");
            rules.Add(badRule);
            U.Set(manager, "blockedNeighborPairs", rules);
            UnityEngine.TestTools.LogAssert.Expect(LogType.Error,
                new System.Text.RegularExpressions.Regex("Luật kề tham chiếu Chunk không tồn tại"));
            Assert.IsFalse((bool)U.Call(manager, "BuildPrefabLookup"));

            U.Set(badRule, "secondChunkId", "other");
            U.Set(manager, "blockedNeighborPairs", rules);
            UnityEngine.TestTools.LogAssert.Expect(LogType.Error,
                new System.Text.RegularExpressions.Regex("Không thể cấm Chunk chuyển tiếp"));
            Assert.IsFalse((bool)U.Call(manager, "BuildPrefabLookup"));

            U.Set(badRule, "firstChunkId", " ");
            UnityEngine.TestTools.LogAssert.Expect(LogType.Error,
                new System.Text.RegularExpressions.Regex("Có luật kề thiếu ID"));
            Assert.IsFalse((bool)U.Call(manager, "BuildPrefabLookup"));

            U.Set(manager, "blockedNeighborPairs", null);
            U.Set(manager, "universalConnectorChunkId", " ");
            UnityEngine.TestTools.LogAssert.Expect(LogType.Error,
                new System.Text.RegularExpressions.Regex("Thiếu ID Chunk chuyển tiếp"));
            Assert.IsFalse((bool)U.Call(manager, "BuildPrefabLookup"));
        }
        finally
        {
            UnityEngine.Object.DestroyImmediate(prefabA);
            UnityEngine.Object.DestroyImmediate(prefabB);
            UnityEngine.Object.DestroyImmediate(host);
        }
    }

    [UnityTest]
    public System.Collections.IEnumerator CORE05_WorldChunks_OnlineRequestsCoverEachPlayerAndUnloadOnlyDistantChunks()
    {
        yield return U.LoadWorldTime();
        Component manager = U.Get(U.GameType("ZimboWorldChunkManager"), "Instance") as Component;
        Assert.IsNotNull(manager);

        IDictionary loaded = U.Get(manager, "loadedChunks") as IDictionary;
        IList centers = U.Get(manager, "onlineCenters") as IList;
        IList pending = U.Get(manager, "pendingLoads") as IList;
        object wanted = U.Get(manager, "onlineWanted");
        object failed = U.Get(manager, "failedCoordinates");
        var originalLoaded = new Hashtable();
        var originalCenters = new List<object>();
        var originalPending = new List<object>();
        var originalWanted = new List<object>();
        var originalFailed = new List<object>();
        foreach (DictionaryEntry entry in loaded) originalLoaded.Add(entry.Key, entry.Value);
        foreach (object value in centers) originalCenters.Add(value);
        foreach (object value in pending) originalPending.Add(value);
        foreach (object value in wanted as IEnumerable) originalWanted.Add(value);
        foreach (object value in failed as IEnumerable) originalFailed.Add(value);

        int originalLoadRadius = (int)U.Get(manager, "loadRadius");
        int originalUnloadRadius = (int)U.Get(manager, "unloadRadius");
        bool originalNavDirty = (bool)U.Get(manager, "navMeshDirty");
        GameObject alreadyLoaded = new GameObject("Already loaded online chunk");
        GameObject retained = new GameObject("Online chunk retained near second player");
        GameObject distant = new GameObject("Online chunk unloaded far from players");
        Vector2Int retainedCoordinate = new Vector2Int(12, 10);
        Vector2Int distantCoordinate = new Vector2Int(50, 50);

        try
        {
            loaded.Clear();
            centers.Clear();
            pending.Clear();
            U.Call(wanted, "Clear");
            U.Call(failed, "Clear");
            U.Set(manager, "loadRadius", 1);
            U.Set(manager, "unloadRadius", 2);
            centers.Add(Vector2Int.zero);
            centers.Add(new Vector2Int(10, 10));
            loaded.Add(new Vector2Int(1, 0), alreadyLoaded);
            loaded.Add(retainedCoordinate, retained);
            loaded.Add(distantCoordinate, distant);
            U.Call(failed, "Add", new Vector2Int(0, 1));

            U.Call(manager, "RefreshOnlineChunkRequests");

            Assert.AreEqual(18, U.Get(wanted, "Count"),
                "Load radius must form a 3x3 region around both separated players.");
            Assert.AreEqual(16, pending.Count,
                "Already loaded and previously failed coordinates are not requested again.");
            Assert.IsTrue(loaded.Contains(new Vector2Int(1, 0)));
            Assert.IsTrue(loaded.Contains(retainedCoordinate),
                "A loaded chunk near any player remains loaded.");
            Assert.IsFalse(loaded.Contains(distantCoordinate),
                "A chunk outside every player's unload radius is removed.");
        }
        finally
        {
            loaded.Clear();
            foreach (DictionaryEntry entry in originalLoaded) loaded.Add(entry.Key, entry.Value);
            centers.Clear();
            foreach (object value in originalCenters) centers.Add(value);
            pending.Clear();
            foreach (object value in originalPending) pending.Add(value);
            U.Call(wanted, "Clear");
            foreach (object value in originalWanted) U.Call(wanted, "Add", value);
            U.Call(failed, "Clear");
            foreach (object value in originalFailed) U.Call(failed, "Add", value);
            U.Set(manager, "loadRadius", originalLoadRadius);
            U.Set(manager, "unloadRadius", originalUnloadRadius);
            U.Set(manager, "navMeshDirty", originalNavDirty);
            if (alreadyLoaded) UnityEngine.Object.DestroyImmediate(alreadyLoaded);
            if (retained) UnityEngine.Object.DestroyImmediate(retained);
            if (distant) UnityEngine.Object.DestroyImmediate(distant);
        }

        yield return null;
    }

    [Test]
    public void CORE05_WorldItem_DistanceNearbyGuardsAndReleaseMergePair()
    {
        Type itemType = U.GameType("ZimboWorldItem");
        GameObject rootA = new GameObject("Nearby merge item A"); rootA.SetActive(false);
        GameObject rootB = new GameObject("Nearby merge item B"); rootB.SetActive(false);
        GameObject rootC = new GameObject("Nearby merge item C"); rootC.SetActive(false);
        Component itemA = rootA.AddComponent(itemType);
        Component itemB = rootB.AddComponent(itemType);
        Component itemC = rootC.AddComponent(itemType);
        try
        {
            rootA.transform.position = new Vector3(2f, 3f, 4f);
            Assert.AreEqual(5f, U.Call(itemA, "GetSqrDistanceXZ", new Vector3(1f, 99f, 2f)));

            IList nearby = U.CreateList(itemType);
            nearby.Add(itemA);
            System.Reflection.MethodInfo nearbyMethod = itemType.GetMethod("GetNearbyItems");
            nearbyMethod.Invoke(null, new object[] { Vector3.zero, 0f, nearby });
            Assert.AreEqual(0, nearby.Count, "Radius không hợp lệ vẫn phải xóa kết quả cũ.");
            nearby.Add(itemA);
            nearbyMethod.Invoke(null, new object[] { Vector3.zero, float.NaN, nearby });
            Assert.AreEqual(0, nearby.Count);
            nearby.Add(itemA);
            nearbyMethod.Invoke(null, new object[] { Vector3.zero, 2f, null });
            Assert.AreEqual(1, nearby.Count, "List null phải trả về mà không sửa danh sách caller.");

            U.Set(itemA, "mergeTarget", itemB);
            U.Set(itemB, "mergeIncoming", itemA);
            U.Set(itemA, "mergeIncoming", itemC);
            U.Set(itemC, "mergeTarget", itemA);
            U.Call(itemA, "UpdateAutoMergeServer", 0.02f);
            Assert.IsNull(U.Get(itemA, "mergeTarget"));
            Assert.IsNull(U.Get(itemA, "mergeIncoming"));
            Assert.IsNull(U.Get(itemB, "mergeIncoming"));
            Assert.IsNull(U.Get(itemC, "mergeTarget"));
        }
        finally
        {
            UnityEngine.Object.DestroyImmediate(rootA);
            UnityEngine.Object.DestroyImmediate(rootB);
            UnityEngine.Object.DestroyImmediate(rootC);
        }
    }

    [UnityTest]
    public System.Collections.IEnumerator CORE05_WorldItemStore_DonDropHetHanVaTombstoneSceneItem()
    {
        yield return U.LoadWorldTime();
        Type storeType = U.GameType("ZimboOnlineWorldItemStore");
        Component store = U.Get(storeType, "Instance") as Component;
        Assert.IsNotNull(store);
        System.Collections.IDictionary records = U.Get(store, "records") as System.Collections.IDictionary;
        Type entryType = storeType.GetNestedType("ItemEntry", System.Reflection.BindingFlags.NonPublic);
        string dropId = "drop:" + Guid.NewGuid().ToString("N");
        const string sceneId = "scene:coverage_expired_scene_item";
        const string legacyId = "drop:11111111111111111111111111111111";
        const string unrelatedId = "other:coverage_not_a_world_item_drop";
        float oldLifetime = (float)U.Get(store, "dynamicItemLifetimeMinutes");
        float oldNextCleanup = (float)U.Get(store, "nextCleanupTime");
        long expiredTicks = DateTime.UtcNow.Ticks - TimeSpan.FromMinutes(2).Ticks;

        object MakeEntry(string id, int amount, long createdTicks)
        {
            object entry = Activator.CreateInstance(entryType, true);
            U.Set(entry, "id", id);
            U.Set(entry, "itemId", "resource.wood");
            U.Set(entry, "amount", amount);
            U.Set(entry, "position", Vector3.zero);
            U.Set(entry, "createdUtcTicks", createdTicks);
            return entry;
        }

        records[dropId] = MakeEntry(dropId, 3, expiredTicks);
        records[sceneId] = MakeEntry(sceneId, 1, expiredTicks);
        records[legacyId] = MakeEntry(legacyId, 1, 0L);
        records[unrelatedId] = MakeEntry(unrelatedId, 1, expiredTicks);
        try
        {
            U.Set(store, "dynamicItemLifetimeMinutes", 1f);
            U.Set(store, "nextCleanupTime", 0f);
            U.Call(store, "CleanupExpiredDynamicItems");

            Assert.IsFalse(records.Contains(dropId), "Drop runtime đã hết hạn phải bị xóa khỏi Save.");
            Assert.IsTrue(records.Contains(sceneId), "Item đặt sẵn phải giữ tombstone để không hồi sinh.");
            Assert.AreEqual(0, U.Get(records[sceneId], "amount"));
            Assert.IsTrue((long)U.Get(records[legacyId], "createdUtcTicks") > 0,
                "Save cũ thiếu thời điểm tạo phải được chuẩn hóa trước khi tính TTL.");
            Assert.IsTrue(records.Contains(legacyId), "Item legacy mới chuẩn hóa chưa hết TTL.");
            Assert.IsTrue(records.Contains(unrelatedId), "TTL cleanup must ignore records owned by other systems.");
        }
        finally
        {
            records.Remove(dropId);
            records.Remove(sceneId);
            records.Remove(legacyId);
            records.Remove(unrelatedId);
            U.Set(store, "dynamicItemLifetimeMinutes", oldLifetime);
            U.Set(store, "nextCleanupTime", oldNextCleanup);
        }
    }

    [UnityTest]
    public System.Collections.IEnumerator CORE05_WorldItemStore_DespawnsExpiredLiveDropWithoutResavingIt()
    {
        yield return U.LoadWorldTime();
        Type storeType = U.GameType("ZimboOnlineWorldItemStore");
        Type itemType = U.GameType("ZimboWorldItem");
        Component store = U.Get(storeType, "Instance") as Component;
        Assert.IsNotNull(store);
        string originalState = (string)U.Call(store, "CaptureWorldState");
        System.Collections.IDictionary records = U.Get(store, "records") as System.Collections.IDictionary;
        System.Collections.IDictionary liveItems = U.Get(store, "liveItems") as System.Collections.IDictionary;
        float oldLifetime = (float)U.Get(store, "dynamicItemLifetimeMinutes");
        float oldNextCleanup = (float)U.Get(store, "nextCleanupTime");
        string id = null;
        Component item = null;
        GameObject duplicateRoot = null;

        try
        {
            ScriptableObject database = U.LoadItemDatabase();
            string itemId = ((System.Collections.IEnumerable)U.Get(database, "Items"))
                .Cast<object>()
                .Where(definition => (bool)U.Get(definition, "IsStackable") &&
                                     (int)U.Get(definition, "MaxStack") > 1)
                .Select(definition => (string)U.Get(definition, "ItemId"))
                .First();
            GameObject player = U.LocalPlayerGameObject();
            object prefab = U.Get(store, "WorldItemPrefab");
            Assert.IsNotNull(prefab);
            item = U.Call(itemType, "SpawnServer", prefab, itemId, 1,
                player.transform.position + Vector3.up * 0.5f, false, null) as Component;
            Assert.IsNotNull(item, "The Host should spawn the dynamic test drop.");
            id = (string)U.Get(item, "persistentId");
            Assert.IsTrue(liveItems.Contains(id));

            Type stackType = U.GameType("ZimboItemStack");
            System.Reflection.MethodInfo attach = storeType.GetMethod("TryAttachServer");
            object[] attachArgs = { item, false, null, "drop:" + Guid.NewGuid().ToString("N"),
                U.Get(item, "Stack"), null, Activator.CreateInstance(stackType), Vector3.zero };
            Assert.IsFalse((bool)attach.Invoke(store, attachArgs),
                "A restore ID absent from saved records must be rejected.");

            attachArgs[3] = id;
            Assert.IsTrue((bool)attach.Invoke(store, attachArgs),
                "Reattaching the same live object to its saved ID is idempotent.");
            Assert.AreEqual(id, attachArgs[5]);
            Assert.AreEqual(U.Get(item, "Stack"), attachArgs[6]);

            attachArgs[1] = true;
            attachArgs[2] = " ";
            attachArgs[3] = null;
            UnityEngine.TestTools.LogAssert.Expect(LogType.Error,
                new System.Text.RegularExpressions.Regex("World Item đặt trong Scene chưa có Persistent Scene Id"));
            Assert.IsFalse((bool)attach.Invoke(store, attachArgs));

            Vector3 originalItemPosition = item.transform.position;
            ConstructorInfo stackConstructor = stackType.GetConstructor(new[] { typeof(string), typeof(int) });
            attachArgs[4] = stackConstructor.Invoke(new object[] { new string('x', 61), 1 });
            attachArgs[2] = "coverage_invalid_scene_position";
            Assert.IsFalse((bool)attach.Invoke(store, attachArgs),
                "A new scene entry with an invalid item ID must not be recorded.");
            attachArgs[4] = U.Get(item, "Stack");

            Type entryType = storeType.GetNestedType("ItemEntry", BindingFlags.NonPublic);
            const string invalidSceneId = "scene:coverage_invalid_existing_entry";
            object invalidEntry = Activator.CreateInstance(entryType, true);
            U.Set(invalidEntry, "id", invalidSceneId);
            U.Set(invalidEntry, "itemId", itemId);
            U.Set(invalidEntry, "amount", -1);
            U.Set(invalidEntry, "position", originalItemPosition);
            records[invalidSceneId] = invalidEntry;
            attachArgs[2] = "coverage_invalid_existing_entry";
            Assert.IsFalse((bool)attach.Invoke(store, attachArgs),
                "An invalid saved entry must be rejected before it becomes live.");
            records.Remove(invalidSceneId);

            object validEntry = records[id];
            object missingDefinition = Activator.CreateInstance(entryType, true);
            U.Set(missingDefinition, "id", id);
            U.Set(missingDefinition, "itemId", "missing.coverage.definition");
            U.Set(missingDefinition, "amount", 1);
            U.Set(missingDefinition, "position", originalItemPosition);
            U.Set(missingDefinition, "createdUtcTicks", DateTime.UtcNow.Ticks);
            records[id] = missingDefinition;
            attachArgs[1] = false;
            attachArgs[2] = null;
            attachArgs[3] = id;
            UnityEngine.TestTools.LogAssert.Expect(LogType.Error,
                new System.Text.RegularExpressions.Regex("Item không tồn tại\\. \\| ID=missing\\.coverage\\.definition"));
            UnityEngine.TestTools.LogAssert.Expect(LogType.Error,
                new System.Text.RegularExpressions.Regex("Không khôi phục được Item: missing\\.coverage\\.definition"));
            Assert.IsFalse((bool)attach.Invoke(store, attachArgs),
                "A missing saved item definition must keep the record but reject live attachment.");
            records[id] = validEntry;

            duplicateRoot = new GameObject("Duplicate world item link");
            duplicateRoot.SetActive(false);
            Component duplicate = duplicateRoot.AddComponent(itemType);
            liveItems[id] = duplicate;
            attachArgs[3] = id;
            UnityEngine.TestTools.LogAssert.Expect(LogType.Error,
                new System.Text.RegularExpressions.Regex("\\[Zimbo World Item Save\\] Trùng ID:"));
            Assert.IsFalse((bool)attach.Invoke(store, attachArgs),
                "A second object must not claim a live persistent ID.");
            liveItems[id] = item;

            object entry = records[id];
            U.Set(entry, "createdUtcTicks", DateTime.UtcNow.Ticks - TimeSpan.FromMinutes(2).Ticks);
            U.Set(store, "dynamicItemLifetimeMinutes", 1f);
            U.Set(store, "nextCleanupTime", 0f);
            U.Call(store, "CleanupExpiredDynamicItems");

            Assert.IsFalse(records.Contains(id), "Expired dynamic drops must leave the saved records.");
            Assert.IsFalse(liveItems.Contains(id), "Remove the live link before despawning to avoid re-saving it.");
            Assert.IsFalse((bool)U.Get(U.Get(item, "NetworkObject"), "IsSpawned"));
        }
        finally
        {
            if (item && (bool)U.Get(U.Get(item, "NetworkObject"), "IsSpawned"))
                U.Call(U.Get(item, "NetworkObject"), "Despawn", true);
            if (duplicateRoot)
                UnityEngine.Object.DestroyImmediate(duplicateRoot);
            U.Call(store, "ApplyWorldState", originalState);
            U.Set(store, "dynamicItemLifetimeMinutes", oldLifetime);
            U.Set(store, "nextCleanupTime", oldNextCleanup);
        }
    }

    [UnityTest]
    public System.Collections.IEnumerator CORE05_WorldItemStore_RecordsUpdatesAndEmptyStacksCorrectly()
    {
        yield return U.LoadWorldTime();
        Type storeType = U.GameType("ZimboOnlineWorldItemStore");
        Type itemType = U.GameType("ZimboWorldItem");
        Type stackType = U.GameType("ZimboItemStack");
        Component store = U.Get(storeType, "Instance") as Component;
        Assert.IsNotNull(store);
        string originalState = (string)U.Call(store, "CaptureWorldState");
        IDictionary records = (IDictionary)U.Get(store, "records");
        IDictionary liveItems = (IDictionary)U.Get(store, "liveItems");
        string id = null;
        Component item = null;
        GameObject staleRoot = null;
        string sceneId = "scene:coverage_record_empty_" + Guid.NewGuid().ToString("N");

        try
        {
            ScriptableObject database = U.LoadItemDatabase();
            string itemId = ((IEnumerable)U.Get(database, "Items"))
                .Cast<object>()
                .Where(definition => (bool)U.Get(definition, "IsStackable") &&
                                     (int)U.Get(definition, "MaxStack") > 2)
                .Select(definition => (string)U.Get(definition, "ItemId"))
                .First();
            GameObject player = U.LocalPlayerGameObject();
            item = U.Call(itemType, "SpawnServer", U.Get(store, "WorldItemPrefab"), itemId, 1,
                player.transform.position + Vector3.up * 0.5f, false, null) as Component;
            Assert.IsNotNull(item);
            id = (string)U.Get(item, "persistentId");
            object entry = records[id];
            Vector3 originalPosition = (Vector3)U.Get(entry, "position");

            Assert.IsTrue((bool)U.Call(store, "IsAttached", id, item));
            Assert.IsFalse((bool)U.Call(store, "IsAttached", id + "missing", item));
            Assert.IsFalse((bool)U.Call(store, "IsAttached", "", item));
            Assert.IsFalse((bool)U.FindMethod(store.GetType(), "IsAttached", 2)
                .Invoke(store, new object[] { id, null }));
            bool wasRegistered = (bool)U.Get(store, "registered");
            object saveSystem = U.Get(store, "saveSystem");
            try
            {
                U.Set(store, "registered", false);
                Assert.IsFalse((bool)U.Call(store, "IsAttached", id, item));
                U.Set(store, "registered", wasRegistered);
                U.Set(store, "saveSystem", null);
                Assert.IsFalse((bool)U.Call(store, "IsAttached", id, item));
            }
            finally
            {
                U.Set(store, "registered", wasRegistered);
                U.Set(store, "saveSystem", saveSystem);
            }

            string staleId = "drop:stale_" + Guid.NewGuid().ToString("N");
            staleRoot = new GameObject("Destroyed world item snapshot");
            staleRoot.SetActive(false);
            Component staleItem = staleRoot.AddComponent(itemType);
            liveItems[staleId] = staleItem;
            UnityEngine.Object.DestroyImmediate(staleRoot);
            staleRoot = null;
            U.Call(store, "RefreshLiveRecords");
            Assert.IsTrue(liveItems.Contains(staleId),
                "An unexpectedly destroyed live object must not delete its last saved snapshot.");
            liveItems.Remove(staleId);

            U.Call(store, "RecordServer", null, item, U.Get(item, "Stack"), originalPosition);
            U.Call(store, "RecordServer", id, null, U.Get(item, "Stack"), originalPosition);
            records.Remove(id);
            U.Call(store, "RecordServer", id, item, U.Get(item, "Stack"), originalPosition);
            Assert.IsFalse(records.Contains(id), "An absent entry must not be recreated by a snapshot update.");
            records[id] = entry;

            Vector3 movedPosition = originalPosition + Vector3.right * 2f;
            object largerStack = Activator.CreateInstance(stackType, new object[] { itemId, 2 });
            U.Call(store, "RecordServer", id, item, largerStack, movedPosition);
            Assert.AreEqual(2, U.Get(entry, "amount"));
            Assert.AreEqual(itemId, U.Get(entry, "itemId"));
            Assert.AreEqual(movedPosition, U.Get(entry, "position"));

            UnityEngine.TestTools.LogAssert.Expect(LogType.Warning,
                new System.Text.RegularExpressions.Regex("Vị trí không hợp lệ, giữ vị trí cũ"));
            U.Call(store, "RecordServer", id, item,
                Activator.CreateInstance(stackType, new object[] { itemId, 3 }),
                new Vector3(float.NaN, 0f, 0f));
            Assert.AreEqual(3, U.Get(entry, "amount"));
            Assert.AreEqual(movedPosition, U.Get(entry, "position"));

            Type entryType = storeType.GetNestedType("ItemEntry", BindingFlags.NonPublic);
            object sceneEntry = Activator.CreateInstance(entryType, true);
            U.Set(sceneEntry, "id", sceneId);
            U.Set(sceneEntry, "itemId", itemId);
            U.Set(sceneEntry, "amount", 1);
            U.Set(sceneEntry, "position", originalPosition);
            records[sceneId] = sceneEntry;
            liveItems[sceneId] = item;
            U.Call(store, "RecordServer", sceneId, item,
                Activator.CreateInstance(stackType), movedPosition);
            Assert.AreEqual(0, U.Get(sceneEntry, "amount"),
                "An empty scene stack remains as a tombstone.");
            Assert.AreEqual(movedPosition, U.Get(sceneEntry, "position"));
            liveItems.Remove(sceneId);

            U.Call(store, "RecordServer", id, item,
                Activator.CreateInstance(stackType), movedPosition);
            Assert.IsFalse(records.Contains(id),
                "An empty runtime stack must remove its save record.");
            liveItems.Remove(id);
        }
        finally
        {
            if (item && (bool)U.Get(U.Get(item, "NetworkObject"), "IsSpawned"))
                U.Call(U.Get(item, "NetworkObject"), "Despawn", true);
            if (staleRoot)
                UnityEngine.Object.DestroyImmediate(staleRoot);
            U.Call(store, "ApplyWorldState", originalState);
            records.Remove(sceneId);
        }
    }

    [UnityTest]
    public System.Collections.IEnumerator CORE05_WorldItem_HostSpawnCoarseNearbyVaSapTheoKhoangCach()
    {
        yield return U.LoadWorldTime();
        Type itemType = U.GameType("ZimboWorldItem");
        Type storeType = U.GameType("ZimboOnlineWorldItemStore");
        Component store = U.Get(storeType, "Instance") as Component;
        Assert.IsNotNull(store);
        Assert.IsNotNull(U.Get(store, "WorldItemPrefab"), "World Item prefab phải được cấu hình trên Host.");
        string original = (string)U.Call(store, "CaptureWorldState");
        ScriptableObject database = U.LoadItemDatabase();
        string itemId = null;
        string upgradeCardId = null;
        int maxStack = 0;
        foreach (object definition in (System.Collections.IEnumerable)U.Get(database, "Items"))
        {
            if (upgradeCardId == null && (bool)U.Get(definition, "IsUpgradeCard"))
                upgradeCardId = (string)U.Get(definition, "ItemId");
            if ((bool)U.Get(definition, "IsStackable") && (int)U.Get(definition, "MaxStack") >= 4)
            {
                itemId = (string)U.Get(definition, "ItemId");
                maxStack = (int)U.Get(definition, "MaxStack");
                break;
            }
        }
        Assert.IsNotNull(itemId, "Database phải có vật phẩm stackable.");

        Vector3 center = new Vector3(4321f, 0f, 4321f);
        var spawned = new List<Component>();
        GameObject mergeGround = GameObject.CreatePrimitive(PrimitiveType.Plane);
        mergeGround.name = "World item auto merge support coverage";
        mergeGround.transform.position = center;
        mergeGround.transform.localScale = Vector3.one * 10f;
        Physics.SyncTransforms();
        try
        {
            object prefab = U.Get(store, "WorldItemPrefab");
            Assert.IsNull(U.Call(itemType, "SpawnServer", null,
                itemId, 1, center, false, null));
            Assert.IsNull(U.Call(itemType, "SpawnServer", prefab,
                itemId, 0, center, false, null));
            Assert.IsNull(U.Call(itemType, "SpawnServer", prefab,
                itemId, 1, new Vector3(float.NaN, 0f, 0f), false, null));
            Assert.IsNull(U.Call(itemType, "SpawnServer", prefab,
                itemId, 1, center, true, "drop:" + Guid.NewGuid().ToString("N")),
                "Restore không được phát lại hiệu ứng văng.");

            Component probeItem = UnityEngine.Object.Instantiate(prefab as Component);
            Assert.IsTrue((bool)U.Call(probeItem, "InitializeBeforeSpawnServer", itemId, 1));
            UnityEngine.Object.Destroy(probeItem.gameObject);

            Component nearOne = U.Call(itemType, "SpawnServer", U.Get(store, "WorldItemPrefab"),
                itemId, 1, center + Vector3.right * 2f, false, null) as Component;
            if (nearOne) spawned.Add(nearOne);
            Assert.IsNotNull(nearOne, "Host phải Spawn vật phẩm test đầu tiên.");
            Component nearTwo = U.Call(itemType, "SpawnServer", U.Get(store, "WorldItemPrefab"),
                itemId, 3, center + Vector3.right * 1f, false, null) as Component;
            if (nearTwo) spawned.Add(nearTwo);
            Assert.IsNotNull(nearTwo, "Host phải Spawn vật phẩm test thứ hai.");
            Component far = U.Call(itemType, "SpawnServer", U.Get(store, "WorldItemPrefab"),
                itemId, 1, center + Vector3.right * 5f, false, null) as Component;
            if (far) spawned.Add(far);
            Assert.IsNotNull(far, "Host phải Spawn vật phẩm test xa.");

            Component launched = U.Call(itemType, "SpawnServer", prefab,
                itemId, 1, center + Vector3.right * 8f, true, null) as Component;
            if (launched) spawned.Add(launched);
            Assert.IsNotNull(launched, "A valid supported drop should spawn with its launch effect.");
            Assert.IsTrue((bool)U.Get(launched, "IsFlying"),
                "A launched drop should enter authoritative flight after network spawn.");
            Assert.Greater(((Vector3)U.Get(launched, "flightVelocity")).sqrMagnitude, 0f);

            U.Call(nearOne, "LateUpdate");
            Assert.IsFalse((bool)U.Get(nearOne, "isRareDrop"),
                "A regular item should take the non-rare glow branch.");
            if (!string.IsNullOrEmpty(upgradeCardId))
            {
                Component card = U.Call(itemType, "SpawnServer", prefab, upgradeCardId, 1,
                    center + Vector3.forward * 12f, false, null) as Component;
                if (card) spawned.Add(card);
                Assert.IsNotNull(card, "An upgrade card should spawn for its rare-glow coverage.");
                U.Set(card, "nextGlowTime", Time.time + 10f);
                U.Call(card, "LateUpdate");
                Assert.IsTrue((bool)U.Get(card, "isRareDrop"),
                    "Upgrade cards should activate the rare-drop visual branch.");
            }

            IList nearby = U.CreateList(itemType);
            U.Call(itemType, "GetNearbyItems", center, 3f, nearby);
            Assert.AreEqual(2, nearby.Count, "Radius phải lọc item xa khỏi danh sách.");
            Assert.AreSame(nearTwo, nearby[0], "Danh sách Nearby phải sắp xếp từ gần đến xa.");
            Assert.AreSame(nearOne, nearby[1]);

            U.Set(nearOne, "mergeReadyTime", Time.time - 1f);
            U.Set(nearTwo, "mergeReadyTime", Time.time - 1f);
            U.Set(nearOne, "nextMergeScanTime", 0f);
            U.Call(nearOne, "UpdateAutoMergeServer", 0.02f);
            Assert.AreSame(nearTwo, U.Get(nearOne, "mergeTarget"),
                "A smaller stack with valid support should select the nearby larger stack.");
            Assert.AreSame(nearOne, U.Get(nearTwo, "mergeIncoming"));
            Vector3 beforeAttraction = nearOne.transform.position;
            U.Call(nearOne, "UpdateAutoMergeServer", 0.05f);
            Assert.Greater((nearOne.transform.position - beforeAttraction).sqrMagnitude, 0.001f,
                "The accepted merge pair should move the smaller stack along the supported path.");
            for (int step = 0; step < 20 && nearOne; step++)
                U.Call(nearOne, "UpdateAutoMergeServer", 0.1f);
            Assert.AreEqual(4, U.Get(nearTwo, "Amount"),
                "The incoming stack should merge only the amount the target can contain.");
            Assert.AreEqual(0, U.Get(nearOne, "Amount"));
            Assert.IsFalse((bool)U.Get(U.Get(nearOne, "NetworkObject"), "IsSpawned"),
                "An empty runtime item should be despawned after its full stack merges.");

            Vector3 partialPosition = center + Vector3.forward * 3f;
            Component partialSource = U.Call(itemType, "SpawnServer", prefab,
                itemId, 3, partialPosition, false, null) as Component;
            if (partialSource) spawned.Add(partialSource);
            Component partialTarget = U.Call(itemType, "SpawnServer", prefab,
                itemId, maxStack - 1, partialPosition, false, null) as Component;
            if (partialTarget) spawned.Add(partialTarget);
            Assert.IsNotNull(partialSource);
            Assert.IsNotNull(partialTarget);
            U.Set(partialSource, "mergeReadyTime", Time.time - 1f);
            U.Set(partialTarget, "mergeReadyTime", Time.time - 1f);
            U.Set(partialSource, "nextMergeScanTime", 0f);
            U.Call(partialSource, "UpdateAutoMergeServer", 0.02f);
            Assert.AreSame(partialTarget, U.Get(partialSource, "mergeTarget"));
            U.Call(partialSource, "UpdateAutoMergeServer", 0.02f);
            Assert.AreEqual(maxStack, U.Get(partialTarget, "Amount"));
            Assert.AreEqual(2, U.Get(partialSource, "Amount"),
                "A partial merge preserves the source remainder instead of dropping it.");
            Assert.Greater((partialSource.transform.position - partialTarget.transform.position).sqrMagnitude,
                0.001f, "A remainder that starts overlapped should be separated onto clear ground.");
        }
        finally
        {
            foreach (Component item in spawned)
            {
                object networkObject = U.Get(item, "NetworkObject");
                if (networkObject != null && (bool)U.Get(networkObject, "IsSpawned"))
                    U.Call(networkObject, "Despawn", true);
            }
            U.Call(store, "ApplyWorldState", original);
            if (mergeGround) UnityEngine.Object.DestroyImmediate(mergeGround);
        }
    }

    [UnityTest]
    public System.Collections.IEnumerator CORE05_WorldItem_FixedFlightMovesAndRecoversToSupport()
    {
        yield return U.LoadWorldTime();
        Type itemType = U.GameType("ZimboWorldItem");
        Component store = U.Get(U.GameType("ZimboOnlineWorldItemStore"), "Instance") as Component;
        Assert.IsNotNull(store);
        object prefab = U.Get(store, "WorldItemPrefab");
        string originalState = (string)U.Call(store, "CaptureWorldState");
        object database = U.LoadItemDatabase();
        string itemId = ((System.Collections.IEnumerable)U.Get(database, "Items"))
            .Cast<object>()
            .Where(definition => (bool)U.Get(definition, "IsStackable") && (int)U.Get(definition, "MaxStack") >= 2)
            .Select(definition => (string)U.Get(definition, "ItemId"))
            .First();
        GameObject ground = GameObject.CreatePrimitive(PrimitiveType.Plane);
        ground.name = "World item physics support coverage";
        ground.transform.position = new Vector3(10000f, 0f, 10000f);
        ground.transform.localScale = new Vector3(8f, 1f, 8f);
        Physics.SyncTransforms();
        bool originalLog = false;
        float originalBounciness = 0f;
        float originalSurfaceFriction = 0f;
        Component item = null;
        GameObject wall = null;

        try
        {
            Vector3 origin = ground.transform.position + Vector3.up;
            item = U.Call(itemType, "SpawnServer", prefab, itemId, 2, origin, false, null) as Component;
            Assert.IsNotNull(item);
            originalBounciness = (float)U.Get(item, "dropBounciness");
            originalSurfaceFriction = (float)U.Get(item, "dropSurfaceFriction");
            var flying = U.Get(item, "flyingState") as NetworkVariable<bool>;
            Assert.IsNotNull(flying);
            SpriteRenderer renderer = U.Get(item, "itemRenderer") as SpriteRenderer;
            Assert.IsNotNull(renderer, "World item prefab must have its configured renderer.");
            object itemState = U.Get(item, "itemState");
            object originalStack = U.Get(itemState, "Value");
            U.Call(item, "RefreshVisual");
            Assert.IsTrue(renderer.enabled && renderer.sprite,
                "A valid non-empty stack must show its database icon.");
            string upgradeCardId = ((System.Collections.IEnumerable)U.Get(database, "Items"))
                .Cast<object>()
                .Where(definition => (bool)U.Get(definition, "IsUpgradeCard"))
                .Select(definition => (string)U.Get(definition, "ItemId"))
                .First();
            Type itemStackType = U.GameType("ZimboItemStack");
            U.Set(item, "nextGlowTime", Time.time + 10f);
            itemState.GetType().GetProperty("Value").SetValue(
                itemState, Activator.CreateInstance(itemStackType,
                    new object[] { upgradeCardId, 1 }));
            U.Call(item, "UpdateRareGlow", renderer.transform);
            Assert.IsTrue((bool)U.Get(item, "isRareDrop"),
                "Upgrade cards should be classified as rare drops for their glow effect.");
            Color groundedGlow = renderer.color;
            flying.Value = true;
            U.Call(item, "UpdateRareGlow", renderer.transform);
            Assert.AreEqual(groundedGlow, renderer.color,
                "A flying drop should not update its grounded glow pulse.");
            flying.Value = false;
            itemState.GetType().GetProperty("Value").SetValue(itemState, originalStack);
            U.Call(item, "RefreshVisual");
            U.Set(item, "enableFloating", true);
            U.Call(item, "LateUpdate");
            Assert.IsTrue(renderer.enabled);
            U.Set(item, "faceCamera", false);
            U.Set(item, "enableFloating", false);

            itemState.GetType().GetProperty("Value").SetValue(
                itemState, Activator.CreateInstance(U.GameType("ZimboItemStack")));
            U.Call(item, "RefreshVisual");
            Assert.IsFalse(renderer.enabled,
                "An empty stack must hide its renderer.");
            itemState.GetType().GetProperty("Value").SetValue(itemState, originalStack);
            U.Call(item, "RefreshVisual");

            float delta = Time.fixedDeltaTime;
            Vector3 idlePosition = item.transform.position;
            U.Set(item, "flightVelocity", Vector3.zero);
            U.Call(item, "SimulateFlightStepServer", 0f);
            U.Call(item, "SimulateFlightStepServer", delta);
            Assert.AreEqual(idlePosition, item.transform.position,
                "A zero-duration or zero-velocity simulation step must not move the drop.");
            U.Set(item, "lastSupportedPosition", origin - Vector3.up);
            U.Set(item, "flightVelocity", Vector3.right);
            U.Set(item, "flightElapsedTime", 0f);
            U.Set(item, "dropMaxFlightTime", 10f);
            flying.Value = true;
            U.Call(item, "LateUpdate");
            Assert.AreEqual(0f, renderer.transform.localPosition.y, 0.001f,
                "A flying item must suppress its floating visual offset.");

            Vector3 supportedPosition = origin - Vector3.up;
            Assert.AreEqual(supportedPosition, U.Call(item, "GetPersistentPosition"),
                "A flying drop should persist at its most recent supported position.");
            U.Set(item, "lastSupportedPosition", new Vector3(float.NaN, 0f, 0f));
            Assert.AreEqual(item.transform.position, U.Call(item, "GetPersistentPosition"),
                "A non-finite support position should fall back to the live transform.");
            U.Set(item, "lastSupportedPosition", supportedPosition);

            Vector3 before = item.transform.position;
            U.Call(item, "FixedUpdate");
            Assert.Greater(item.transform.position.x, before.x,
                "Attached Server flight should advance the item with its velocity.");
            Assert.IsTrue(flying.Value);

            wall = GameObject.CreatePrimitive(PrimitiveType.Cube);
            wall.name = "World item wall sweep coverage";
            wall.transform.position = origin + Vector3.right;
            Physics.SyncTransforms();
            item.transform.position = origin;
            U.Set(item, "flightVelocity", Vector3.right * 50f);
            U.Set(item, "flightElapsedTime", 0f);
            flying.Value = true;
            U.Call(item, "FixedUpdate");
            Assert.Less(((Vector3)U.Get(item, "flightVelocity")).x, 0f,
                "A swept wall impact should reflect horizontal velocity instead of tunneling through.");

            item.transform.position = ground.transform.position + Vector3.up * 0.5f;
            U.Set(item, "flightVelocity", Vector3.down * 30f);
            U.Set(item, "flightElapsedTime", 0f);
            U.Call(item, "FixedUpdate");
            Assert.IsTrue(flying.Value,
                "A ground impact with remaining bounce speed should keep simulating flight.");
            Assert.Greater(((Vector3)U.Get(item, "flightVelocity")).y, 0f,
                "Ground contact should reflect vertical velocity upward.");

            U.Set(item, "dropBounciness", 0f);
            U.Set(item, "dropSurfaceFriction", 1f);
            item.transform.position = ground.transform.position + Vector3.up * 0.13f;
            U.Set(item, "flightVelocity", Vector3.down);
            U.Set(item, "flightElapsedTime", 0f);
            flying.Value = true;
            U.Call(item, "SimulateFlightStepServer", delta);
            Assert.IsFalse(flying.Value,
                "A low speed ground impact with no retained bounce or slide should finish flight.");

            U.Set(item, "lastSupportedPosition", origin - Vector3.up);
            flying.Value = true;
            item.transform.position = origin;
            U.Set(item, "flightVelocity", Vector3.zero);
            U.Set(item, "flightElapsedTime", 0f);
            U.Set(item, "dropMaxFlightTime", delta * 0.5f);
            U.Call(item, "FixedUpdate");
            Assert.IsFalse(flying.Value,
                "A flight exceeding its time budget should settle through safe-position recovery.");
            Assert.LessOrEqual(Mathf.Abs(item.transform.position.y - 0.2f), 0.15f,
                "Recovery should place the item at the support surface plus collision radius.");

            flying.Value = true;
            U.Set(item, "flightVelocity", new Vector3(float.NaN, 0f, 0f));
            U.Set(item, "flightElapsedTime", 0f);
            U.Set(item, "dropMaxFlightTime", 10f);
            U.Call(item, "FixedUpdate");
            Assert.IsFalse(flying.Value,
                "Non-finite velocity must recover the attached item to its last safe support.");

            originalLog = (bool)U.Get(item, "logWorldItem");
            Vector3 unsupportedPosition = new Vector3(50000f, 20f, 50000f);
            item.transform.position = unsupportedPosition;
            U.Set(item, "lastSupportedPosition", supportedPosition);
            flying.Value = true;
            U.Call(item, "RecoverFlightPositionServer");
            Assert.IsFalse(flying.Value);
            Assert.AreEqual(supportedPosition.y, item.transform.position.y, 0.15f,
                "When current Chunk support is gone, recovery falls back to the last known supported position.");

            Vector3 noLongerLoadedPosition = new Vector3(50000f, 2f, 50000f);
            item.transform.position = unsupportedPosition;
            U.Set(item, "lastSupportedPosition", noLongerLoadedPosition);
            U.Set(item, "logWorldItem", true);
            flying.Value = true;
            UnityEngine.TestTools.LogAssert.Expect(LogType.Warning,
                new System.Text.RegularExpressions.Regex("Không tìm lại được nền"));
            U.Call(item, "RecoverFlightPositionServer");
            Assert.IsFalse(flying.Value);
            Assert.AreEqual(noLongerLoadedPosition, item.transform.position,
                "If both support searches fail, retain the last safe location for the unloaded Chunk.");
        }
        finally
        {
            if (item)
            {
                U.Set(item, "logWorldItem", originalLog);
                U.Set(item, "dropBounciness", originalBounciness);
                U.Set(item, "dropSurfaceFriction", originalSurfaceFriction);
                object networkObject = U.Get(item, "NetworkObject");
                if ((bool)U.Get(networkObject, "IsSpawned"))
                    U.Call(networkObject, "Despawn", true);
            }
            U.Call(store, "ApplyWorldState", originalState);
            UnityEngine.Object.DestroyImmediate(ground);
            if (wall) UnityEngine.Object.DestroyImmediate(wall);
        }
    }

    [UnityTest]
    public System.Collections.IEnumerator CORE05_WorldItemStore_RejectsCorruptSnapshotsAtomically()
    {
        yield return U.LoadWorldTime();
        Type storeType = U.GameType("ZimboOnlineWorldItemStore");
        Component store = U.Get(storeType, "Instance") as Component;
        Assert.IsNotNull(store);
        string originalState = (string)U.Call(store, "CaptureWorldState");
        IDictionary records = (IDictionary)U.Get(store, "records");
        int originalCount = records.Count;
        Type documentType = storeType.GetNestedType("ItemDocument", BindingFlags.NonPublic);
        Type entryType = storeType.GetNestedType("ItemEntry", BindingFlags.NonPublic);

        object MakeDocument()
        {
            object document = Activator.CreateInstance(documentType, true);
            U.Set(document, "version", 1);
            return document;
        }

        object MakeEntry(string id)
        {
            object entry = Activator.CreateInstance(entryType, true);
            U.Set(entry, "id", id);
            U.Set(entry, "itemId", "material.wood");
            U.Set(entry, "amount", 1);
            U.Set(entry, "position", Vector3.zero);
            return entry;
        }

        string invalidRecordKey = "drop:invalid_snapshot_test";
        object invalidRecord = MakeEntry(invalidRecordKey);
        try
        {
            Assert.Throws<InvalidOperationException>(() => U.Call(store, "ApplyWorldState", " "));
            Assert.Throws<InvalidOperationException>(() => U.Call(store, "ApplyWorldState",
                "{\"version\":2,\"entries\":[]}"));
            Assert.Throws<ArgumentException>(() => U.Call(store, "ApplyWorldState",
                "null"), "JsonUtility rejects a non-object document before deserialization.");
            Assert.AreEqual(originalCount, records.Count,
                "Rejected blank or incomplete documents must leave live records unchanged.");

            object duplicateDocument = MakeDocument();
            string duplicateId = "drop:" + Guid.NewGuid().ToString("N");
            IList duplicateEntries = (IList)U.Get(duplicateDocument, "entries");
            duplicateEntries.Add(MakeEntry(duplicateId));
            duplicateEntries.Add(MakeEntry(duplicateId));
            Assert.Throws<InvalidOperationException>(() => U.Call(store, "ApplyWorldState",
                JsonUtility.ToJson(duplicateDocument)));
            Assert.AreEqual(originalCount, records.Count,
                "Duplicate IDs must be rejected before records are replaced.");

            object invalidDocument = MakeDocument();
            (U.Get(invalidDocument, "entries") as IList).Add(MakeEntry("drop:not-a-guid"));
            Assert.Throws<InvalidOperationException>(() => U.Call(store, "ApplyWorldState",
                JsonUtility.ToJson(invalidDocument)));
            Assert.AreEqual(originalCount, records.Count);

            records[invalidRecordKey] = invalidRecord;
            Assert.Throws<InvalidOperationException>(() => U.Call(store, "CaptureWorldState"),
                "Capture must stop instead of persisting a malformed in-memory record.");
        }
        finally
        {
            records.Remove(invalidRecordKey);
            U.Call(store, "ApplyWorldState", originalState);
        }
    }

    [UnityTest]
    public System.Collections.IEnumerator CORE05_WorldItemStore_UnloadsDistantDropsAndRestoresLoadedItemsWithinBudget()
    {
        yield return U.LoadWorldTime();
        Type storeType = U.GameType("ZimboOnlineWorldItemStore");
        Type itemType = U.GameType("ZimboWorldItem");
        Component store = U.Get(storeType, "Instance") as Component;
        Assert.IsNotNull(store);
        object prefab = U.Get(store, "WorldItemPrefab");
        Assert.IsNotNull(prefab);
        string originalState = (string)U.Call(store, "CaptureWorldState");
        System.Collections.IDictionary records = U.Get(store, "records") as System.Collections.IDictionary;
        System.Collections.IDictionary live = U.Get(store, "liveItems") as System.Collections.IDictionary;
        Type entryType = storeType.GetNestedType("ItemEntry", BindingFlags.NonPublic);
        object database = U.LoadItemDatabase();
        string itemId = ((System.Collections.IEnumerable)U.Get(database, "Items"))
            .Cast<object>()
            .Where(definition => (bool)U.Get(definition, "IsStackable") && (int)U.Get(definition, "MaxStack") >= 2)
            .Select(definition => (string)U.Get(definition, "ItemId"))
            .First();
        int oldBudget = (int)U.Get(store, "maxRestoresPerPass");
        object originalChunkManager = U.Get(store, "chunkManager");
        string distantId = "drop:" + Guid.NewGuid().ToString("N");
        string restoreA = "drop:" + Guid.NewGuid().ToString("N");
        string restoreB = "drop:" + Guid.NewGuid().ToString("N");
        string invalidRestore = "drop:" + Guid.NewGuid().ToString("N");
        Component movingDrop = null;

        object MakeEntry(string id, Vector3 position)
        {
            object entry = Activator.CreateInstance(entryType, true);
            U.Set(entry, "id", id);
            U.Set(entry, "itemId", itemId);
            U.Set(entry, "amount", 2);
            U.Set(entry, "position", position);
            U.Set(entry, "createdUtcTicks", DateTime.UtcNow.Ticks);
            return entry;
        }

        try
        {
            Vector3 loadedPosition = U.LocalPlayerGameObject().transform.position;
            Assert.IsTrue((bool)U.Call(store, "IsChunkLoaded", loadedPosition),
                "The Host spawn chunk must be available for restore coverage.");
            Assert.IsFalse((bool)U.Call(store, "IsChunkLoaded", new Vector3(4321f, 0f, 4321f)),
                "The far test location must be outside the Host's loaded chunks.");
            Assert.IsFalse((bool)U.Call(store, "IsChunkLoaded", new Vector3(float.NaN, 0f, 0f)),
                "Non-finite coordinates cannot belong to a loaded Chunk.");
            U.Set(store, "chunkManager", null);
            Assert.IsFalse((bool)U.Call(store, "IsChunkLoaded", loadedPosition),
                "Without a ChunkManager, no World Item may be classified as loaded.");
            U.Set(store, "chunkManager", originalChunkManager);

            records[distantId] = MakeEntry(distantId, loadedPosition + Vector3.up * 0.5f);
            movingDrop = U.Call(itemType, "SpawnServer", prefab, itemId, 2,
                loadedPosition + Vector3.up * 0.5f, false, distantId) as Component;
            Assert.IsNotNull(movingDrop);
            Assert.IsTrue(live.Contains(distantId));

            movingDrop.transform.position = new Vector3(4321f, 0f, 4321f);
            U.Call(store, "UnloadDistantItemsServer");
            Assert.IsFalse((bool)U.Get(U.Get(movingDrop, "NetworkObject"), "IsSpawned"),
                "A stationary runtime drop outside loaded chunks should despawn.");
            Assert.IsTrue(records.Contains(distantId),
                "Unloading the NetworkObject must retain its saved item record.");
            Assert.IsFalse(live.Contains(distantId));

            U.Set(store, "maxRestoresPerPass", 1);
            records[restoreA] = MakeEntry(restoreA, loadedPosition);
            records[restoreB] = MakeEntry(restoreB, loadedPosition + Vector3.right * 0.25f);
            int beforeRestore = live.Count;
            U.Call(store, "RestoreLoadedItemsServer");
            Assert.AreEqual(beforeRestore + 1, live.Count,
                "A restore pass must respect its configured item budget.");
            Assert.IsTrue(live.Contains(restoreA) || live.Contains(restoreB));

            U.Call(store, "RestoreLoadedItemsServer");
            Assert.IsTrue(live.Contains(restoreA) && live.Contains(restoreB),
                "A later pass must restore the remaining loaded-chunk item.");

            // A missing prefab disables restoration without mutating saved records.
            U.Set(store, "worldItemPrefab", null);
            U.Call(store, "RestoreLoadedItemsServer");
            U.Set(store, "worldItemPrefab", prefab);

            object invalidEntry = MakeEntry(invalidRestore, loadedPosition);
            U.Set(invalidEntry, "itemId", "missing.restore.coverage");
            records[invalidRestore] = invalidEntry;
            U.Set(store, "maxRestoresPerPass", 0);
            LogAssert.Expect(LogType.Error,
                new System.Text.RegularExpressions.Regex("\\[Zimbo World Item\\] Item không tồn tại\\. \\| ID=missing\\.restore\\.coverage"));
            U.Call(store, "RestoreLoadedItemsServer");
            Assert.IsTrue(records.Contains(invalidRestore),
                "A record must remain available if its item definition cannot be restored.");
            Assert.IsFalse(live.Contains(invalidRestore));
        }
        finally
        {
            foreach (string id in new[] { distantId, restoreA, restoreB, invalidRestore })
            {
                Component liveItem = live.Contains(id) ? live[id] as Component : null;
                if (liveItem)
                {
                    object networkObject = U.Get(liveItem, "NetworkObject");
                    if ((bool)U.Get(networkObject, "IsSpawned"))
                        U.Call(networkObject, "Despawn", true);
                }
                records.Remove(id);
            }
            if (movingDrop && (bool)U.Get(U.Get(movingDrop, "NetworkObject"), "IsSpawned"))
                U.Call(U.Get(movingDrop, "NetworkObject"), "Despawn", true);
            U.Set(store, "maxRestoresPerPass", oldBudget);
            U.Set(store, "chunkManager", originalChunkManager);
            U.Set(store, "worldItemPrefab", prefab);
            U.Call(store, "ApplyWorldState", originalState);
        }
    }

    [UnityTest]
    public System.Collections.IEnumerator CORE05_WorldPositionStore_ValidatesRecordsAndSnapshots()
    {
        yield return U.LoadWorldTime();
        Type storeType = U.GameType("ZimboOnlineWorldPlayerPositionStore");
        Component store = U.Get(storeType, "Instance") as Component;
        Assert.IsNotNull(store);
        string originalState = (string)U.Call(store, "CaptureWorldState");
        System.Collections.IDictionary positions = U.Get(store, "positions") as System.Collections.IDictionary;
        Component saveSystem = U.Get(store, "saveSystem") as Component;
        Type saveSystemType = U.GameType("ZimboWorldSaveSystem");
        System.Reflection.PropertyInfo saveInstance = saveSystemType.GetProperty(
            "Instance", BindingFlags.Public | BindingFlags.Static);
        MethodInfo setSaveInstance = saveInstance.GetSetMethod(true);
        object originalSaveInstance = saveInstance.GetValue(null);
        bool originalLogging = (bool)U.Get(store, "logPositionStore");
        bool originalDisconnectSave = (bool)U.Get(store, "saveOnPlayerDisconnect");

        try
        {
            positions.Clear();
            object[] lookup = { "missing.coverage", Vector3.one };
            Assert.IsFalse((bool)U.Call(store, "TryGetServerPosition", lookup));
            Assert.AreEqual(Vector3.zero, lookup[1]);
            lookup = new object[] { " ", Vector3.one };
            Assert.IsFalse((bool)U.Call(store, "TryGetServerPosition", lookup));
            Assert.AreEqual(Vector3.zero, lookup[1]);

            U.Call(store, "RecordServerPosition", "", Vector3.one);
            U.Call(store, "RecordServerPosition", "invalid.coverage",
                new Vector3(float.NaN, 0f, 0f));
            Assert.AreEqual(0, positions.Count,
                "Empty identity and non-finite server positions must be ignored.");

            U.Set(store, "registered", false);
            U.Set(store, "saveSystem", null);
            setSaveInstance.Invoke(null, new object[] { null });
            try
            {
                U.Call(store, "RecordServerPosition", "unregistered.coverage", Vector3.one);
                Assert.IsFalse(positions.Contains("unregistered.coverage"),
                    "Server position updates are ignored until the save participant registers.");
            }
            finally
            {
                setSaveInstance.Invoke(null, new[] { originalSaveInstance });
                U.Call(store, "TryRegister");
            }

            Vector3 first = new Vector3(11f, 2f, -8f);
            Vector3 second = new Vector3(-3f, 4f, 9f);
            U.Call(store, "RecordServerPosition", "coverage-position-b", second);
            U.Call(store, "RecordServerPosition", "coverage-position-a", first);
            positions["bad.coverage"] = new Vector3(float.NaN, 0f, 0f);
            lookup = new object[] { "coverage-position-a", Vector3.zero };
            Assert.IsTrue((bool)U.Call(store, "TryGetServerPosition", lookup));
            Assert.AreEqual(first, lookup[1]);
            lookup = new object[] { "bad.coverage", Vector3.zero };
            Assert.IsFalse((bool)U.Call(store, "TryGetServerPosition", lookup));

            string captured = (string)U.Call(store, "CaptureWorldState");
            Assert.IsFalse(captured.Contains("bad.coverage"),
                "Snapshots must filter records with non-finite coordinates.");
            Assert.Less(captured.IndexOf("coverage-position-a", StringComparison.Ordinal),
                captured.IndexOf("coverage-position-b", StringComparison.Ordinal),
                "Position snapshots should sort entries by identity.");
            positions.Remove("bad.coverage");

            U.Set(store, "saveOnPlayerDisconnect", false);
            U.Call(store, "SaveDisconnect");
            U.Set(store, "saveOnPlayerDisconnect", true);

            bool originalSwitching = (bool)U.Get(saveSystem, "isSwitchingWorld");
            try
            {
                U.Set(saveSystem, "isSwitchingWorld", true);
                LogAssert.Expect(LogType.Warning,
                    "[Zimbo Online Save] Save World khi disconnect thất bại.");
                U.Call(store, "SaveDisconnect");
            }
            finally
            {
                U.Set(saveSystem, "isSwitchingWorld", originalSwitching);
            }

            const string validState = "{\"version\":1,\"entries\":[{\"id\":\"restored.coverage\",\"position\":{\"x\":1,\"y\":2,\"z\":3}}]}";
            U.Call(store, "ApplyWorldState", validState);
            lookup = new object[] { "restored.coverage", Vector3.zero };
            Assert.IsTrue((bool)U.Call(store, "TryGetServerPosition", lookup));
            Assert.AreEqual(new Vector3(1f, 2f, 3f), lookup[1]);

            U.Set(store, "logPositionStore", true);
            LogAssert.Expect(LogType.Log, "[Zimbo Online Save] Đã khôi phục 1 vị trí Player.");
            U.Call(store, "ApplyWorldState", validState);
            U.Set(store, "logPositionStore", false);

            Assert.Throws<ArgumentException>(
                () => U.Call(store, "ApplyWorldState", "null"),
                "JsonUtility rejects a non-object document before store validation.");

            string[] corruptStates =
            {
                "{\"version\":2,\"entries\":[]}",
                "{\"version\":1,\"entries\":[null]}",
                "{\"version\":1,\"entries\":[{\"id\":\" \"}]}",
                "{\"version\":1,\"entries\":[{\"id\":\"duplicate\",\"position\":{\"x\":0,\"y\":0,\"z\":0}},{\"id\":\"duplicate\",\"position\":{\"x\":1,\"y\":0,\"z\":0}}]}"
            };
            foreach (string corrupt in corruptStates)
            {
                Assert.Throws<InvalidOperationException>(
                    () => U.Call(store, "ApplyWorldState", corrupt),
                    "Corrupt position payload should be rejected: " + corrupt);
                Assert.AreEqual(1, positions.Count,
                    "A corrupt position document must not partially replace the live snapshot.");
                Assert.AreEqual(new Vector3(1f, 2f, 3f), positions["restored.coverage"]);
            }

            U.Call(store, "InitializeForNewWorld");
            Assert.AreEqual(0, positions.Count);
        }
        finally
        {
            U.Set(store, "logPositionStore", originalLogging);
            U.Set(store, "saveOnPlayerDisconnect", originalDisconnectSave);
            U.Call(store, "ApplyWorldState", originalState);
        }
    }

    [UnityTest]
    public System.Collections.IEnumerator CORE05_WorldPositionStore_DisablesDuplicateSingleton()
    {
        yield return U.LoadWorldTime();
        Type storeType = U.GameType("ZimboOnlineWorldPlayerPositionStore");
        object original = U.Get(storeType, "Instance");
        Assert.IsNotNull(original);
        GameObject duplicateRoot = new GameObject("Duplicate position store coverage");
        try
        {
            LogAssert.Expect(LogType.Error,
                "[Zimbo Online Save] Trùng Player Position Store.");
            Component duplicate = duplicateRoot.AddComponent(storeType);
            Assert.IsFalse(((Behaviour)duplicate).enabled);
            Assert.AreSame(original, U.Get(storeType, "Instance"));
        }
        finally
        {
            UnityEngine.Object.DestroyImmediate(duplicateRoot);
        }
    }

    [Test]
    public void CORE05_WorldInventoryStore_ValidatesAndPersistsSnapshotsAtomically()
    {
        Type storeType = U.GameType("ZimboOnlineWorldPlayerInventoryStore");
        Type inventoryType = U.GameType("ZimboSavedInventory");
        Type slotType = U.GameType("ZimboSavedInventorySlot");
        Type magazineType = U.GameType("ZimboSavedMagazine");
        GameObject root = new GameObject("Inventory store snapshot coverage");
        root.SetActive(false);
        Component store = root.AddComponent(storeType);
        System.Collections.IDictionary inventories = U.Get(store, "inventories") as System.Collections.IDictionary;

        object MakeSlot(string itemId, int amount)
        {
            object slot = Activator.CreateInstance(slotType);
            U.Set(slot, "itemId", itemId);
            U.Set(slot, "amount", amount);
            return slot;
        }

        object MakeInventory()
        {
            object inventory = Activator.CreateInstance(inventoryType);
            IList bag = U.CreateList(slotType);
            bag.Add(MakeSlot("material.scrap", 2));
            bag.Add(MakeSlot(string.Empty, 0));
            IList hotbar = U.CreateList(slotType);
            hotbar.Add(MakeSlot("weapon.bat", 1));
            for (int i = 1; i < 4; i++)
                hotbar.Add(MakeSlot(string.Empty, 0));
            U.Set(inventory, "bagCapacity", 2);
            U.Set(inventory, "selectedHotbar", -1);
            U.Set(inventory, "bag", bag);
            U.Set(inventory, "hotbar", hotbar);
            U.Set(inventory, "magazines", U.CreateList(magazineType));
            return inventory;
        }

        try
        {
            U.Set(store, "logInventoryStore", false);
            Assert.IsFalse((bool)U.Call(store, "TryRegister"),
                "A non-singleton Inventory Store cannot register with the World Save.");
            Assert.IsFalse((bool)U.Call(store, "BindPlayer", "invalid-token", null),
                "A disconnected store cannot bind Player Inventory data.");
            U.Call(store, "UnbindPlayer", "", null);
            object valid = MakeInventory();
            Assert.IsTrue((bool)U.Call(storeType, "IsValidToken", "00000000000000000000000000000001"));
            Assert.IsFalse((bool)U.Call(storeType, "IsValidToken", "invalid-token"));
            Assert.IsTrue((bool)U.Call(storeType, "ValidateDocumentInventory", valid));
            Assert.IsFalse((bool)U.Call(storeType, "ValidateDocumentInventory", new object[] { null }));
            Assert.AreEqual(1, U.Call(storeType, "CountOccupiedSlots", U.Get(valid, "bag")));
            Assert.AreEqual(0, U.Call(storeType, "CountOccupiedSlots", new object[] { null }));
            Assert.AreEqual(0, U.Call(storeType, "CountOccupiedSlots", U.CreateList(slotType)));

            IList invalidSlots = U.CreateList(slotType);
            invalidSlots.Add(MakeSlot("bad", 0));
            Assert.IsFalse((bool)U.Call(storeType, "ValidateSlots", invalidSlots));
            invalidSlots[0] = MakeSlot("bad", -1);
            Assert.IsFalse((bool)U.Call(storeType, "ValidateSlots", invalidSlots));
            invalidSlots[0] = MakeSlot(" ", 1);
            Assert.IsFalse((bool)U.Call(storeType, "ValidateSlots", invalidSlots));
            invalidSlots[0] = MakeSlot(new string('é', 31), 1);
            Assert.IsFalse((bool)U.Call(storeType, "ValidateSlots", invalidSlots),
                "Item IDs are limited by UTF-8 bytes, not character count.");
            invalidSlots[0] = null;
            Assert.IsFalse((bool)U.Call(storeType, "ValidateSlots", invalidSlots));

            object badCapacity = MakeInventory();
            U.Set(badCapacity, "bagCapacity", (int)U.Get(badCapacity, "bagCapacity") + 1);
            Assert.IsFalse((bool)U.Call(storeType, "ValidateDocumentInventory", badCapacity));
            object badHotbar = MakeInventory();
            (U.Get(badHotbar, "hotbar") as IList).RemoveAt(3);
            Assert.IsFalse((bool)U.Call(storeType, "ValidateDocumentInventory", badHotbar));
            object badSelection = MakeInventory();
            U.Set(badSelection, "selectedHotbar", 4);
            Assert.IsFalse((bool)U.Call(storeType, "ValidateDocumentInventory", badSelection));

            const string tokenA = "00000000000000000000000000000001";
            const string tokenB = "00000000000000000000000000000002";
            inventories[tokenB] = MakeInventory();
            inventories[tokenA] = valid;
            string captured = (string)U.Call(store, "CaptureWorldState");
            Assert.Less(captured.IndexOf(tokenA, StringComparison.Ordinal),
                captured.IndexOf(tokenB, StringComparison.Ordinal));
            U.Call(store, "ApplyWorldState", captured);
            Assert.AreEqual(2, inventories.Count);

            inventories["invalid token"] = valid;
            Assert.Throws<InvalidOperationException>(() => U.Call(store, "CaptureWorldState"));
            inventories.Remove("invalid token");

            string goodInventory = JsonUtility.ToJson(valid);
            string entryA = "{\"id\":\"" + tokenA + "\",\"inventory\":" + goodInventory + "}";
            string entryB = "{\"id\":\"" + tokenB + "\",\"inventory\":" + goodInventory + "}";
            string invalidTokenEntry = "{\"id\":\"bad\",\"inventory\":" + goodInventory + "}";
            object malformed = MakeInventory();
            U.Set(malformed, "selectedHotbar", 4);
            string badInventory = JsonUtility.ToJson(malformed);
            string[] invalidDocuments =
            {
                string.Empty,
                "{\"version\":2,\"entries\":[]}",
                "{\"version\":1,\"entries\":[null]}",
                "{\"version\":1,\"entries\":[" + entryA + "," + entryA + "]}",
                "{\"version\":1,\"entries\":[" + invalidTokenEntry + "]}",
                "{\"version\":1,\"entries\":[{\"id\":\"" + tokenA + "\",\"inventory\":" + badInventory + "}]}"
            };
            foreach (string invalid in invalidDocuments)
            {
                Assert.Throws<InvalidOperationException>(() => U.Call(store, "ApplyWorldState", invalid), invalid);
                Assert.AreEqual(2, inventories.Count,
                    "Invalid snapshots must not replace the current inventory map.");
            }

            System.Collections.IDictionary activeSessions = U.Get(store, "activeSessions") as System.Collections.IDictionary;
            Type activeSessionType = storeType.GetNestedType("ActiveSession", BindingFlags.NonPublic);
            object staleSession = Activator.CreateInstance(activeSessionType, true);
            U.Set(staleSession, "Inventory", null);
            activeSessions["stale.coverage"] = staleSession;

            U.Set(store, "logInventoryStore", true);
            LogAssert.Expect(LogType.Log,
                "[Zimbo Inventory Save] Khởi tạo Inventory Store cho World mới.");
            U.Call(store, "InitializeForNewWorld");
            Assert.AreEqual(0, inventories.Count);
            Assert.AreEqual(0, activeSessions.Count);
        }
        finally
        {
            U.Set(store, "logInventoryStore", false);
            UnityEngine.Object.DestroyImmediate(root);
        }
    }

    [UnityTest]
    public System.Collections.IEnumerator CORE05_WorldInventoryStore_BindsAndRebindsHostPlayerInventory()
    {
        yield return U.LoadWorldTime();
        Type storeType = U.GameType("ZimboOnlineWorldPlayerInventoryStore");
        Type inventoryType = U.GameType("ZimboOnlineInventory");
        GameObject player = U.LocalPlayerGameObject();
        Component inventory = player.GetComponent(inventoryType);
        Component store = U.Get(storeType, "Instance") as Component;
        Assert.IsNotNull(inventory, "The Host player prefab should have an Online Inventory.");
        Assert.IsNotNull(store);

        GameObject duplicateStoreRoot = new GameObject("Duplicate inventory store coverage");
        try
        {
            LogAssert.Expect(LogType.Error, "[Zimbo Inventory Save] Trùng Inventory Store.");
            Component duplicateStore = duplicateStoreRoot.AddComponent(storeType);
            Assert.IsFalse(((Behaviour)duplicateStore).enabled);
            Assert.AreSame(store, U.Get(storeType, "Instance"));
        }
        finally
        {
            UnityEngine.Object.DestroyImmediate(duplicateStoreRoot);
        }

        Assert.IsTrue((bool)U.Get(inventory, "IsSpawned"));
        Assert.IsTrue((bool)U.Get(inventory, "IsServer"));
        Assert.IsTrue((bool)U.Get(U.Get(inventory, "Database"), "IsValid"));

        string originalState = (string)U.Call(store, "CaptureWorldState");
        bool wasPersistenceReady = (bool)U.Get(inventory, "IsPersistenceReady");
        object originalInventory = null;
        try
        {
            if (!wasPersistenceReady)
                U.Call(inventory, "MarkPersistenceReadyServer");
            originalInventory = U.Call(inventory, "CaptureSavedInventoryServer");
        }
        finally
        {
            if (!wasPersistenceReady)
                U.Call(inventory, "ClearPersistenceReadyServer");
        }
        Assert.IsNotNull(originalInventory);
        object originalDatabase = U.Get(inventory, "Database");
        System.Collections.IDictionary activeSessions = U.Get(store, "activeSessions") as System.Collections.IDictionary;
        System.Collections.IDictionary savedInventories = U.Get(store, "inventories") as System.Collections.IDictionary;
        Type saveSystemType = U.GameType("ZimboWorldSaveSystem");
        System.Reflection.PropertyInfo saveInstance = saveSystemType.GetProperty(
            "Instance", BindingFlags.Public | BindingFlags.Static);
        MethodInfo setSaveInstance = saveInstance.GetSetMethod(true);
        object originalSaveInstance = saveInstance.GetValue(null);
        object originalStoreSave = U.Get(store, "saveSystem");
        string token = Guid.NewGuid().ToString("N");
        bool oldSaveOnDisconnect = (bool)U.Get(store, "saveOnPlayerDisconnect");
        bool oldLogging = (bool)U.Get(store, "logInventoryStore");
        bool bound = false;

        try
        {
            U.Set(store, "saveOnPlayerDisconnect", false);
            U.Set(store, "logInventoryStore", false);

            U.Set(store, "saveSystem", null);
            setSaveInstance.Invoke(null, new object[] { null });
            try
            {
                Assert.IsFalse((bool)U.Call(store, "TryRegister"),
                    "Inventory persistence must not register before World Save is ready.");
                LogAssert.Expect(LogType.Error,
                    "[Zimbo Inventory Save] World Save chưa sẵn sàng.");
                Assert.IsFalse((bool)U.Call(store, "BindPlayer", token, inventory));
            }
            finally
            {
                setSaveInstance.Invoke(null, new[] { originalSaveInstance });
                U.Set(store, "saveSystem", originalStoreSave);
            }
            Assert.IsTrue((bool)U.Call(store, "TryRegister"));

            Assert.IsFalse((bool)U.Call(store, "BindPlayer", "invalid-token", inventory));
            U.Call(store, "RecordInventory", new object[] { Guid.NewGuid().ToString("N"), inventory });
            U.Set(inventory, "database", null);
            LogAssert.Expect(LogType.Error, "[Zimbo Inventory Save] Item Database không hợp lệ.");
            Assert.IsFalse((bool)U.Call(store, "BindPlayer", token, inventory));
            U.Set(inventory, "database", originalDatabase);

            U.Call(store, "RecordInventory", new object[] { token, null });
            U.Call(store, "RecordInventory", "unknown.coverage", inventory);
            U.Call(store, "RemoveSession", "missing.coverage");
            U.Call(store, "UnbindPlayer", "unknown.coverage", inventory);
            U.Call(store, "UnbindPlayer", new object[] { "", null });

            Type activeSessionType = storeType.GetNestedType("ActiveSession", BindingFlags.NonPublic);
            object staleSession = Activator.CreateInstance(activeSessionType, true);
            U.Set(staleSession, "Inventory", null);
            activeSessions[token] = staleSession;

            Type savedInventoryType = U.GameType("ZimboSavedInventory");
            object invalidSavedInventory = JsonUtility.FromJson(
                JsonUtility.ToJson(originalInventory), savedInventoryType);
            U.Set(invalidSavedInventory, "bagCapacity",
                (int)U.Get(invalidSavedInventory, "bagCapacity") + 1);
            savedInventories[token] = invalidSavedInventory;
            LogAssert.Expect(LogType.Error,
                "[Zimbo Inventory Save] Không thể khôi phục Inventory.\n" +
                "Giữ nguyên Save cũ để bảo vệ dữ liệu.");
            Assert.IsFalse((bool)U.Call(store, "BindPlayer", token, inventory));
            Assert.IsFalse(activeSessions.Contains(token));
            Assert.AreSame(invalidSavedInventory, savedInventories[token]);
            savedInventories.Remove(token);

            U.Set(store, "logInventoryStore", true);
            LogAssert.Expect(LogType.Log,
                new System.Text.RegularExpressions.Regex("\\[Zimbo Inventory Save\\] Player "));
            Assert.IsTrue((bool)U.Call(store, "BindPlayer", token, inventory));
            bound = true;
            U.Set(store, "logInventoryStore", false);
            Assert.IsTrue((bool)U.Get(inventory, "IsPersistenceReady"));
            Assert.IsTrue((bool)U.Call(store, "BindPlayer", token, inventory),
                "Binding an already active token/inventory pair is idempotent.");
            U.Call(store, "UnbindPlayer", new object[] { token, null });
            Assert.IsTrue(activeSessions.Contains(token),
                "A mismatched Inventory cannot unbind another active session.");

            U.Call(store, "RecordInventory", "unknown.coverage", inventory);
            U.Call(store, "RecordInventory", token, inventory);

            U.Call(store, "ApplyWorldState", originalState);
            bound = false;
            Assert.IsFalse(activeSessions.Contains(token),
                "Loading a World snapshot must remove live Player bindings.");
            Assert.IsFalse((bool)U.Get(inventory, "IsPersistenceReady"));

            savedInventories[token] = originalInventory;
            Assert.IsTrue((bool)U.Call(store, "BindPlayer", token, inventory),
                "A valid saved Inventory should restore during a later bind.");
            bound = true;
            Assert.IsTrue((bool)U.Get(inventory, "IsPersistenceReady"));
            U.Set(store, "logInventoryStore", true);
            U.Set(store, "saveOnPlayerDisconnect", true);
            object saveSystem = U.Get(store, "saveSystem");
            bool originalSwitching = (bool)U.Get(saveSystem, "isSwitchingWorld");
            U.Set(saveSystem, "isSwitchingWorld", true);
            LogAssert.Expect(LogType.Warning,
                "[Zimbo Inventory Save] Chưa ghi được World khi disconnect. " +
                "Snapshot vẫn được giữ trong bộ nhớ.");
            LogAssert.Expect(LogType.Log,
                "[Zimbo Inventory Save] Đã kết thúc phiên Inventory.");
            try
            {
                U.Call(store, "UnbindPlayer", token, inventory);
            }
            finally
            {
                U.Set(saveSystem, "isSwitchingWorld", originalSwitching);
            }
            bound = false;
            U.Set(store, "logInventoryStore", false);

            U.Call(store, "OnDisable");
            Assert.IsFalse((bool)U.Get(store, "registered"));
            Assert.IsTrue((bool)U.Call(store, "TryRegister"),
                "An active store should re-register after disable cleanup.");
        }
        finally
        {
            if (bound)
                U.Call(store, "UnbindPlayer", token, inventory);
            U.Call(store, "ApplyWorldState", originalState);
            U.Set(inventory, "database", originalDatabase);
            U.Call(inventory, "TryRestoreSavedInventoryServer", originalInventory);
            if (wasPersistenceReady)
                U.Call(inventory, "MarkPersistenceReadyServer");
            else
                U.Call(inventory, "ClearPersistenceReadyServer");
            U.Set(store, "saveOnPlayerDisconnect", oldSaveOnDisconnect);
            U.Set(store, "logInventoryStore", oldLogging);
        }
    }

    [UnityTest]
    public System.Collections.IEnumerator CORE05_SpawnDirector_GroundAndCapsuleValidation()
    {
        yield return U.LoadWorldTime();
        Type directorType = U.GameType("ZimboOnlineWorldSpawnDirector");
        Type bridgeType = U.GameType("ZimboOnlinePlayerBridge");
        GameObject directorRoot = new GameObject("Spawn director validation");
        directorRoot.SetActive(false);
        Component director = directorRoot.AddComponent(directorType);
        GameObject chunk = new GameObject("Spawn validation chunk");
        chunk.transform.position = new Vector3(10000f, 0f, 10000f);
        GameObject wrongChunk = new GameObject("Wrong ground owner");
        GameObject ground = new GameObject("Ground collider");
        ground.transform.SetParent(chunk.transform, false);
        ground.transform.localPosition = new Vector3(0f, -0.5f, 0f);
        BoxCollider groundCollider = ground.AddComponent<BoxCollider>();
        groundCollider.size = new Vector3(20f, 1f, 20f);
        GameObject obstacle = new GameObject("Spawn capsule blocker");
        GameObject trigger = null;
        try
        {
            U.Set(director, "groundProbeHeight", 5f);
            U.Set(director, "spawnHeightOffset", 0.15f);
            U.Set(director, "bodyRadius", 0.35f);
            U.Set(director, "bodyHeight", 1.8f);
            U.Set(director, "groundLayers", (LayerMask)1);
            U.Set(director, "blockingLayers", (LayerMask)1);
            Physics.SyncTransforms();
            Component player = U.LocalPlayerGameObject().GetComponent(bridgeType);
            Vector3 wanted = chunk.transform.position;
            System.Reflection.MethodInfo validate = directorType.GetMethod("TryGroundAndValidate", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);

            object[] args = { player, chunk, wanted, Vector3.zero };
            Assert.IsTrue((bool)validate.Invoke(director, args), "Đất thuộc đúng Chunk phải được chấp nhận.");
            Assert.AreEqual(0.15f, ((Vector3)args[3]).y, 0.02f);

            args = new object[] { player, wrongChunk, wanted, Vector3.zero };
            Assert.IsFalse((bool)validate.Invoke(director, args),
                "Ground collider ở Chunk khác không được dùng làm điểm Spawn.");

            obstacle.transform.position = wanted + new Vector3(0.3f, 0.8f, 0f);
            BoxCollider solid = obstacle.AddComponent<BoxCollider>();
            solid.size = new Vector3(0.3f, 1f, 0.3f);
            Physics.SyncTransforms();
            args = new object[] { player, chunk, wanted, Vector3.zero };
            Assert.IsFalse((bool)validate.Invoke(director, args),
                "Vật cản chạm Capsule phải từ chối điểm Spawn.");

            UnityEngine.Object.DestroyImmediate(obstacle);
            trigger = new GameObject("Spawn trigger ignored");
            trigger.transform.position = wanted + new Vector3(0.3f, 0.8f, 0f);
            BoxCollider triggerCollider = trigger.AddComponent<BoxCollider>();
            triggerCollider.size = new Vector3(0.3f, 1f, 0.3f);
            triggerCollider.isTrigger = true;
            Physics.SyncTransforms();
            args = new object[] { player, chunk, wanted, Vector3.zero };
            Assert.IsTrue((bool)validate.Invoke(director, args),
                "Trigger không được xem là vật cản khi tìm điểm Spawn.");

            args = new object[] { player, chunk, wanted + Vector3.up * 100f, Vector3.zero };
            Assert.IsFalse((bool)validate.Invoke(director, args), "Không có ground bên dưới thì không Spawn.");
        }
        finally
        {
            if (obstacle) UnityEngine.Object.DestroyImmediate(obstacle);
            if (trigger) UnityEngine.Object.DestroyImmediate(trigger);
            UnityEngine.Object.DestroyImmediate(wrongChunk);
            UnityEngine.Object.DestroyImmediate(chunk);
            UnityEngine.Object.DestroyImmediate(directorRoot);
        }
    }

    [Test]
    public void CORE05_PlayerBridge_LocalSessionTokenReusesValidAndReplacesInvalid()
    {
        Type bridgeType = U.GameType("ZimboOnlinePlayerBridge");
        Type bootstrapType = U.GameType("ZimboNetcodeBootstrap");
        PropertyInfo profileProperty = bootstrapType.GetProperty("ActiveClientProfile",
            BindingFlags.Public | BindingFlags.Static);
        MethodInfo setProfile = profileProperty.GetSetMethod(true);
        MethodInfo getToken = bridgeType.GetMethod("GetOrCreateLocalSessionToken",
            BindingFlags.NonPublic | BindingFlags.Static);
        Assert.IsNotNull(setProfile);
        Assert.IsNotNull(getToken);

        string originalProfile = (string)profileProperty.GetValue(null);
        const string fallbackKey = "zimbo.online.test.session.client-1";
        string originalFallback = PlayerPrefs.GetString(fallbackKey, null);
        const string customKey = "zimbo.online.test.session.coverage-profile";
        string originalCustom = PlayerPrefs.GetString(customKey, null);
        try
        {
            setProfile.Invoke(null, new object[] { "" });
            PlayerPrefs.SetString(fallbackKey, "invalid-token");
            string created = (string)getToken.Invoke(null, null);
            Assert.IsTrue(Guid.TryParseExact(created, "N", out _));
            Assert.AreEqual(created, PlayerPrefs.GetString(fallbackKey));
            Assert.AreEqual(created, getToken.Invoke(null, null),
                "A valid saved token should be reused for the fallback profile.");

            setProfile.Invoke(null, new object[] { "coverage-profile" });
            string existing = Guid.NewGuid().ToString("N");
            PlayerPrefs.SetString(customKey, existing);
            Assert.AreEqual(existing, getToken.Invoke(null, null),
                "A valid token should be reused for the named client profile.");
        }
        finally
        {
            setProfile.Invoke(null, new object[] { originalProfile });
            if (originalFallback == null) PlayerPrefs.DeleteKey(fallbackKey);
            else PlayerPrefs.SetString(fallbackKey, originalFallback);
            if (originalCustom == null) PlayerPrefs.DeleteKey(customKey);
            else PlayerPrefs.SetString(customKey, originalCustom);
            PlayerPrefs.Save();
        }
    }

    [Test]
    public void CORE05_CameraShake_AddFalloffAndRemovePreviousOffset()
    {
        Type shakeType = U.GameType("ZimboCameraShake");
        float oldScale = (float)U.Get(shakeType, "GlobalScale");
        U.Set(shakeType, "GlobalScale", 1f);
        U.Set(shakeType, "instance", null);
        Camera[] previousCameras = UnityEngine.Object.FindObjectsByType<Camera>(
            FindObjectsInactive.Include, FindObjectsSortMode.None);
        string[] previousTags = previousCameras
            .Select(camera => camera.gameObject.tag)
            .ToArray();
        foreach (Camera existingCamera in previousCameras)
            existingCamera.gameObject.tag = "Untagged";
        GameObject cameraObject = null;

        try
        {
            U.Call(shakeType, "Add", 0f, (Vector3?)Vector3.zero);
            Assert.IsNull(U.Get(shakeType, "instance"),
                "Zero-strength noise must not create a camera effect.");

            U.Set(shakeType, "GlobalScale", 0f);
            U.Call(shakeType, "Add", 1f, null);
            Assert.IsNull(U.Get(shakeType, "instance"),
                "A disabled global shake scale must not create an effect.");
            U.Set(shakeType, "GlobalScale", 1f);
            U.Call(shakeType, "Add", 1f, null);
            Assert.IsNull(U.Get(shakeType, "instance"),
                "Noise must be ignored when no main camera exists.");

            cameraObject = new GameObject("Camera shake coverage");
            cameraObject.tag = "MainCamera";
            cameraObject.transform.position = new Vector3(0f, 5f, 0f);
            cameraObject.transform.rotation = Quaternion.Euler(30f, 0f, 0f);
            cameraObject.AddComponent<Camera>();

            U.Call(shakeType, "Add", 0.4f, (Vector3?)Vector3.zero);
            Component shake = cameraObject.GetComponent(shakeType);
            Assert.IsNotNull(shake);
            Vector3 listener = (Vector3)U.Call(shake, "GetListenerPosition");
            Assert.That(listener.y, Is.EqualTo(0f).Within(0.01f),
                "A downward-facing camera should measure noise at ground level.");
            Assert.Greater((float)U.Get(shake, "trauma"), 0f);

            float trauma = (float)U.Get(shake, "trauma");
            U.Call(shakeType, "Add", 1f,
                (Vector3?)(listener + Vector3.right * 14f));
            Assert.AreEqual(trauma, U.Get(shake, "trauma"),
                "Noise at the maximum distance should have no falloff contribution.");
            cameraObject.transform.rotation = Quaternion.identity;
            Assert.That(((Vector3)U.Call(shake, "GetListenerPosition")).y,
                Is.EqualTo(5f).Within(0.01f),
                "A horizontal camera should use its origin as the listener point.");
            cameraObject.transform.rotation = Quaternion.Euler(30f, 0f, 0f);

            Vector3 beforeShake = cameraObject.transform.position;
            U.Call(shake, "LateUpdate");
            U.Call(shake, "Update");
            Assert.That(Vector3.Distance(beforeShake, cameraObject.transform.position),
                Is.LessThan(0.0001f),
                "The shake offset must be removed before camera follow updates.");
            U.Call(shake, "OnDisable");
            Assert.AreEqual(0f, U.Get(shake, "trauma"));
        }
        finally
        {
            U.Set(shakeType, "instance", null);
            U.Set(shakeType, "GlobalScale", oldScale);
            if (cameraObject)
                UnityEngine.Object.DestroyImmediate(cameraObject);
            for (int i = 0; i < previousCameras.Length; i++)
            {
                if (previousCameras[i])
                    previousCameras[i].gameObject.tag = previousTags[i];
            }
        }
    }

    [Test]
    public void CORE05_HitFlash_TintsSpriteAndRestoresAfterDisable()
    {
        Type flashType = U.GameType("ZimboHitFlash");
        GameObject target = new GameObject("Hit flash coverage");
        SpriteRenderer sprite = target.AddComponent<SpriteRenderer>();
        sprite.color = Color.cyan;
        GameObject meshObject = GameObject.CreatePrimitive(PrimitiveType.Cube);
        meshObject.transform.SetParent(target.transform, false);
        GameObject particleObject = new GameObject("Particle renderer child");
        particleObject.transform.SetParent(target.transform, false);
        particleObject.AddComponent<ParticleSystem>();

        try
        {
            U.Call(flashType, "Play", null, 1f, Color.red);
            Assert.IsNull(target.GetComponent(flashType),
                "A missing hit target must be ignored.");

            Component uninitialized = target.AddComponent(flashType);
            U.Call(uninitialized, "Update");
            Assert.IsFalse(((MonoBehaviour)uninitialized).enabled,
                "An unused flash component should disable itself.");

            U.Call(flashType, "Play", target, 1f, Color.red);
            Component flash = target.GetComponent(flashType);
            Assert.IsNotNull(flash);
            Assert.AreNotEqual(Color.cyan, sprite.color,
                "A hit should tint the sprite renderer.");

            U.Set(flash, "flashUntil", Time.unscaledTime - 1f);
            U.Call(flash, "Update");
            Assert.AreEqual(Color.cyan, sprite.color,
                "The flash should restore the original sprite color.");

            U.Call(flash, "Trigger", 0.5f, Color.white);
            ((MonoBehaviour)flash).enabled = false;
            Assert.AreEqual(Color.cyan, sprite.color,
                "Disabling an active flash must restore its renderer state.");
            U.Set(flash, "squash", 0f);
            U.Set(flash, "squashVelocity", 0f);
            U.Call(flash, "Update");
            Assert.IsFalse(((MonoBehaviour)flash).enabled,
                "A settled squash animation should disable itself.");
        }
        finally
        {
            UnityEngine.Object.DestroyImmediate(target);
        }
    }

    [Test]
    public void CORE05_LootSurfacePoint_ClampsSettingsAndSurvivesStateChanges()
    {
        Type surfaceType = U.GameType("ZimboLootSurfacePoint");
        GameObject surfaceObject = new GameObject("Loot surface coverage");
        Component surface = surfaceObject.AddComponent(surfaceType);

        try
        {
            U.Set(surface, "spawnChance", 150f);
            U.Set(surface, "stackSpacing", -2f);
            U.Call(surface, "OnValidate");
            Assert.AreEqual(100f, U.Get(surface, "SpawnChance"));
            Assert.AreEqual(0f, U.Get(surface, "StackSpacing"));
            Assert.IsNull(U.Get(surface, "LootTable"));

            Type stateType = U.GameType("ZimboLootSourceState");
            U.Call(surface, "OnStateApplied", Enum.ToObject(stateType, 0));
        }
        finally
        {
            UnityEngine.Object.DestroyImmediate(surfaceObject);
        }
    }

    [Test]
    public void CORE05_BatArcWave_BuildsPixelAndStripMeshes()
    {
        Type waveType = U.GameType("ZimboBatArcWaveVisual");
        Mesh mesh = new Mesh();
        GameObject waveObject = new GameObject("Bat arc coverage");

        try
        {
            U.Call(waveType, "BuildArcMesh", null, 2f, 0.8f, 90f, 0.25f, 32);
            U.Call(waveType, "BuildArcMesh", mesh, 2f, 0.8f, 120f, 0.25f, 32);
            Assert.Greater(mesh.vertexCount, 0,
                "Pixel cells should create a mesh for a valid arc.");

            U.Call(waveType, "BuildArcMesh", mesh, 2f, 0.8f, 0f, 0.25f, 32);
            Assert.AreEqual(0, mesh.vertexCount,
                "A zero angle should clear the previous pixel mesh.");

            U.Call(waveType, "BuildArcMesh", mesh, 2f, 0.8f, 360f, 0f, 32);
            Assert.AreEqual(66, mesh.vertexCount,
                "The polygon fallback should build a closed, segmented ring.");

            Component wave = waveObject.AddComponent(waveType);
            U.Set(wave, "colorOverLifetime", null);
            U.Call(wave, "OnValidate");
            U.Call(wave, "SetNormalizedLifetime", -1f);
            U.Call(wave, "SetNormalizedLifetime", 1f);

            Type snapType = U.GameType("ZimboBatArcWaveVisual+PixelSnapMode");
            object manualWorldStep = Enum.ToObject(snapType, 1);
            U.Call(wave, "SetArc", 2f, 0.8f, 180f, 0.25f, 32,
                manualWorldStep, null, 1);
            Mesh runtimeMesh = waveObject.GetComponent<MeshFilter>().sharedMesh;
            Assert.IsNotNull(runtimeMesh);
            Assert.Greater(runtimeMesh.vertexCount, 0);
        }
        finally
        {
            UnityEngine.Object.DestroyImmediate(waveObject);
            UnityEngine.Object.DestroyImmediate(mesh);
        }
    }

    [Test]
    public void CORE05_AxeProjectile_FallsLandsAndOnlyOwnerCollects()
    {
        Type assetDatabaseType = U.GameType("UnityEditor.AssetDatabase");
        Type visualDataType = U.GameType("ZimboEnemyVisualData");
        MethodInfo loadAsset = assetDatabaseType.GetMethods(
                BindingFlags.Public | BindingFlags.Static)
            .First(method => method.Name == "LoadAssetAtPath" &&
                             method.IsGenericMethodDefinition &&
                             method.GetParameters().Length == 1);
        UnityEngine.Object visualData = loadAsset
            .MakeGenericMethod(visualDataType)
            .Invoke(null, new object[]
            {
                "Assets/_Project/Data/Enemies/ZV_ZimboSmall.asset"
            }) as UnityEngine.Object;
        Assert.IsNotNull(visualData);

        Type projectileType = U.GameType("ZimboAxeProjectile");
        Type ownerType = U.GameType("ZimboAxeCombat");
        GameObject ownerRoot = new GameObject("Axe owner coverage");
        ownerRoot.SetActive(false);
        Component owner = ownerRoot.AddComponent(ownerType);
        GameObject otherOwnerRoot = new GameObject("Other axe owner coverage");
        otherOwnerRoot.SetActive(false);
        Component otherOwner = otherOwnerRoot.AddComponent(ownerType);
        GameObject projectileRoot = new GameObject("Axe projectile coverage");
        Component projectile = projectileRoot.AddComponent(projectileType);

        try
        {
            LayerMask noLayers = 0;
            U.Call(projectile, "Initialize", owner, visualData, "Down",
                Vector3.zero, 0f, 0f, 0f, 0f, 0.1f, 0f, 0f,
                noLayers, noLayers, -1, "coverage-axe", false);
            Assert.IsTrue((bool)U.Get(projectile, "IsFlying"));
            Assert.AreEqual(Vector3.forward, U.Get(projectile, "flightDirection"),
                "A zero launch direction should use the safe forward fallback.");
            Assert.IsFalse((bool)U.Call(projectile, "TryCollect", (object)null));

            U.Set(projectile, "travelledDistance", U.Get(projectile, "maximumFlightDistance"));
            U.Call(projectile, "Update");
            Assert.AreEqual("Falling", U.Get(projectile, "state").ToString());

            U.Set(projectile, "fallingElapsed", 3f);
            U.Call(projectile, "UpdateFalling", 0.01f);
            U.Call(projectile, "UpdateLanding", 100f);
            Assert.IsTrue((bool)U.Get(projectile, "IsLanded"));
            Assert.IsFalse((bool)U.Call(projectile, "TryCollect", otherOwner));
            Assert.IsTrue((bool)U.Call(projectile, "TryCollect", owner));
            Assert.IsTrue((bool)U.Get(projectile, "IsCollected"));
        }
        finally
        {
            UnityEngine.Object.DestroyImmediate(projectileRoot);
            UnityEngine.Object.DestroyImmediate(ownerRoot);
            UnityEngine.Object.DestroyImmediate(otherOwnerRoot);
        }
    }

    [Test]
    public void CORE05_DefenseVisual_BuildsAndUpdatesTrapsAndTurrets()
    {
        Type visualType = U.GameType("ZimboDefenseVisual");
        Type kindType = U.GameType("ZimboDefenseKind");
        Shader shader = Shader.Find("Standard");
        Assert.IsNotNull(shader);
        Material material = new Material(shader);
        List<GameObject> objects = new List<GameObject>();

        GameObject Create(string kindName)
        {
            object kind = Enum.Parse(kindType, kindName);
            GameObject built = (GameObject)U.Call(visualType, "Create", kind, material);
            objects.Add(built);
            return built;
        }

        try
        {
            GameObject spikes = Create("SpikeTrap");
            Component spikeVisual = spikes.GetComponent(visualType);
            U.Call(spikeVisual, "PulseSpikes");
            Transform spikeRoot = U.Get(spikeVisual, "spikes") as Transform;
            Assert.IsNotNull(spikeRoot);
            U.Call(spikeVisual, "Update");
            Assert.GreaterOrEqual(spikeRoot.localPosition.y, 0f);

            GameObject bearTrap = Create("BearTrap");
            Component bearVisual = bearTrap.GetComponent(visualType);
            U.Call(bearVisual, "SetSprung", false);
            U.Call(bearVisual, "SetSprung", true);
            Transform leftJaw = U.Get(bearVisual, "jawLeft") as Transform;
            Transform rightJaw = U.Get(bearVisual, "jawRight") as Transform;
            Assert.IsNotNull(leftJaw);
            U.Call(bearVisual, "Update");
            U.Call(bearVisual, "SetSprung", true);
            U.Call(bearVisual, "SetSprung", false);
            Assert.IsFalse((bool)U.Get(bearVisual, "sprung"));

            GameObject turret = Create("Turret");
            Component turretVisual = turret.GetComponent(visualType);
            U.Call(turretVisual, "SetSprung", true);
            U.Call(turretVisual, "PlayShot");
            GameObject flash = U.Get(turretVisual, "flash") as GameObject;
            Assert.IsNotNull(flash);
            Assert.IsTrue(flash.activeSelf);
            U.Call(turretVisual, "UpdateTurret", 0.1f);
            U.Set(turretVisual, "lastShotTime", -10f);
            U.Call(turretVisual, "Update");
            U.Call(turretVisual, "UpdateTurret", 1f);
            Assert.IsFalse(flash.activeSelf);

            foreach (string kind in new[] { "RapidTurret", "HeavyTurret", "Bed", "None" })
                Create(kind);
        }
        finally
        {
            foreach (GameObject instance in objects)
            {
                if (instance)
                    UnityEngine.Object.DestroyImmediate(instance);
            }

            UnityEngine.Object.DestroyImmediate(material);
        }
    }

    [Test]
    public void CORE05_TilemapGridGuide_ClampsSettingsAndHonorsVisibility()
    {
        Type guideType = U.GameType("ZimboTilemapGridGuide");
        GameObject gridObject = new GameObject(
            "Tilemap grid guide coverage", typeof(UnityEngine.Grid), typeof(UnityEngine.Tilemaps.Tilemap));
        Component guide = gridObject.AddComponent(guideType);
        Color previousColor = Gizmos.color;
        Matrix4x4 previousMatrix = Gizmos.matrix;

        try
        {
            U.Set(guide, "columns", -4);
            U.Set(guide, "rows", 600);
            U.Set(guide, "surfaceOffset", -1f);
            U.Call(guide, "OnValidate");
            Assert.AreEqual(1, U.Get(guide, "columns"));
            Assert.AreEqual(512, U.Get(guide, "rows"));
            Assert.AreEqual(0f, U.Get(guide, "surfaceOffset"));

            U.Set(guide, "showGrid", false);
            U.Call(guide, "OnDrawGizmos");
            Assert.AreEqual(previousColor, Gizmos.color);
            Assert.AreEqual(previousMatrix, Gizmos.matrix);

            U.Set(guide, "columns", 3);
            U.Set(guide, "rows", 2);
            U.Set(guide, "showGrid", true);
            var drawnLines = new List<Vector3[]>();
            U.Call(guide, "DrawGrid", gridObject.GetComponent<UnityEngine.Tilemaps.Tilemap>(),
                new Action<Vector3, Vector3>((start, end) => drawnLines.Add(new[] { start, end })));
            Assert.AreEqual(7, drawnLines.Count,
                "A 3 by 2 grid contains two inner verticals, one inner horizontal and four outline edges.");
            Assert.AreEqual(previousColor, Gizmos.color,
                "Drawing the guide restores the caller's Gizmos color.");
            Assert.AreEqual(previousMatrix, Gizmos.matrix,
                "Drawing the guide restores the caller's Gizmos matrix.");
        }
        finally
        {
            Gizmos.color = previousColor;
            Gizmos.matrix = previousMatrix;
            UnityEngine.Object.DestroyImmediate(gridObject);
        }
    }

    [Test]
    public void CORE05_RecipeBook_LoadsAndCachesItsResourcesAsset()
    {
        Type bookType = U.GameType("ZimboRecipeBook");
        object originalCache = U.Get(bookType, "cached");
        try
        {
            U.Set(bookType, "cached", null);
            object loaded = U.Call(bookType, "Load");
            Assert.IsNotNull(loaded,
                "The recipe book must load from its Resources path.");
            Assert.AreSame(loaded, U.Call(bookType, "Load"),
                "The loaded resource should be reused from the static cache.");
            Assert.IsNotNull(U.Get(loaded, "Recipes"));
            Assert.Greater(((System.Collections.ICollection)U.Get(loaded, "Recipes")).Count, 0);
        }
        finally
        {
            U.Set(bookType, "cached", originalCache);
        }
    }

    [Test]
    public void CORE05_LootFeedback_IgnoresMissingSourcesAndFindsContainerCenter()
    {
        Type feedbackType = U.GameType("ZimboLootFeedback");
        Type containerType = U.GameType("ZimboLootContainer");
        Type stateType = U.GameType("ZimboLootSourceState");
        object initial = Enum.Parse(stateType, "Untouched");
        object opened = Enum.Parse(stateType, "Opened");
        GameObject root = new GameObject("Loot feedback coverage");
        root.transform.position = new Vector3(3f, 1f, -2f);
        Component container = root.AddComponent(containerType);
        GameObject visual = GameObject.CreatePrimitive(PrimitiveType.Cube);
        visual.transform.SetParent(root.transform, false);
        visual.transform.localPosition = new Vector3(0f, 1f, 0f);
        visual.transform.localScale = new Vector3(2f, 1f, 1f);

        try
        {
            U.Call(feedbackType, "OnContainerHit", (object)null, 0.5f, Vector3.zero);
            U.Call(feedbackType, "OnLiveStateChanged", (object)null, initial, opened);

            Vector3 center = (Vector3)U.Call(feedbackType, "GetCenter", container);
            Assert.That(center.x, Is.EqualTo(3f).Within(0.01f));
            Assert.That(center.y, Is.EqualTo(2f).Within(0.01f));
            Assert.That(center.z, Is.EqualTo(-2f).Within(0.01f));

            U.Call(feedbackType, "OnContainerHit", container, 0.25f,
                root.transform.position + Vector3.left);
            U.Call(feedbackType, "OnLiveStateChanged", container, initial,
                Enum.Parse(stateType, "Broken"));
            U.Call(feedbackType, "OnLiveStateChanged", container, initial, opened);
            Assert.IsNotNull(root.GetComponent(U.GameType("ZimboHitFlash")),
                "Hit and open events should attach their visual flash to the container.");

            UnityEngine.Object.DestroyImmediate(visual);
            Vector3 fallback = (Vector3)U.Call(feedbackType, "GetCenter", container);
            Assert.AreEqual(root.transform.position + Vector3.up * 0.4f, fallback);
        }
        finally
        {
            if (root)
                UnityEngine.Object.DestroyImmediate(root);
        }
    }

    [UnityTest]
    public System.Collections.IEnumerator CORE05_CosmeticProjectile_FliesBillboardsAndExpiresSafely()
    {
        yield return null;

        Type projectileType = U.GameType("ZimboOnlineCosmeticProjectile");
        Camera[] previousCameras = UnityEngine.Object.FindObjectsByType<Camera>(
            FindObjectsInactive.Include, FindObjectsSortMode.None);
        string[] previousTags = previousCameras
            .Select(camera => camera.gameObject.tag).ToArray();
        foreach (Camera camera in previousCameras)
            camera.gameObject.tag = "Untagged";

        GameObject cameraObject = null;
        GameObject projectileObject = null;
        GameObject noVisualObject = null;
        GameObject noCameraVisualObject = null;
        GameObject invalidObject = null;

        try
        {
            cameraObject = new GameObject("Cosmetic projectile camera");
            cameraObject.tag = "MainCamera";
            cameraObject.AddComponent<Camera>();

            projectileObject = new GameObject("Cosmetic projectile coverage");
            GameObject visual = new GameObject("Sprite visual");
            visual.transform.SetParent(projectileObject.transform, false);
            visual.AddComponent<SpriteRenderer>();
            Component projectile = projectileObject.AddComponent(projectileType);
            U.Call(projectile, "Initialize", new Vector3(1f, 8f, 0f), 12f, 0.5f);
            Assert.IsTrue((bool)U.Get(projectile, "initialized"));
            Assert.AreEqual(Vector3.right, U.Get(projectile, "direction"));
            U.Call(projectile, "LateUpdate");
            U.Set(projectile, "remainingRange", 0.01f);
            U.Set(projectile, "speed", 100f);
            U.Call(projectile, "Update");
            U.Set(projectile, "remainingRange", 0f);
            U.Call(projectile, "Update");

            noVisualObject = new GameObject("Projectile without sprite");
            Component noVisual = noVisualObject.AddComponent(projectileType);
            U.Call(noVisual, "Initialize", Vector3.forward, 0f, 0f);
            Assert.IsTrue((bool)U.Get(noVisual, "initialized"));
            U.Call(noVisual, "UpdateBillboard");
            U.Call(noVisual, "LateUpdate");

            UnityEngine.Object.DestroyImmediate(cameraObject);
            cameraObject = null;
            U.Call(noVisual, "UpdateBillboard");

            noCameraVisualObject = new GameObject("Projectile with no camera");
            GameObject noCameraSprite = new GameObject("Sprite without camera");
            noCameraSprite.transform.SetParent(noCameraVisualObject.transform, false);
            noCameraSprite.AddComponent<SpriteRenderer>();
            Component noCameraProjectile = noCameraVisualObject.AddComponent(projectileType);
            U.Call(noCameraProjectile, "Initialize", Vector3.right, 2f, 1f);
            U.Call(noCameraProjectile, "UpdateBillboard");

            invalidObject = new GameObject("Invalid projectile");
            Component invalid = invalidObject.AddComponent(projectileType);
            U.Call(invalid, "Update");
            U.Call(invalid, "LateUpdate");
            U.Call(invalid, "Initialize", Vector3.zero, 10f, 10f);
            Assert.IsFalse((bool)U.Get(invalid, "initialized"));
        }
        finally
        {
            foreach (GameObject instance in new[]
                     { projectileObject, noVisualObject, noCameraVisualObject,
                       invalidObject, cameraObject })
            {
                if (instance)
                    UnityEngine.Object.DestroyImmediate(instance);
            }

            for (int i = 0; i < previousCameras.Length; i++)
            {
                if (previousCameras[i])
                    previousCameras[i].gameObject.tag = previousTags[i];
            }
        }
    }

    [UnityTest]
    public System.Collections.IEnumerator CORE05_GroundShockwave_ValidatesContactsAndTracksLaunches()
    {
        yield return null;

        Type waveType = U.GameType("ZimboGroundShockwave");
        GameObject waveRoot = new GameObject("Ground shockwave coverage");
        GameObject sourceRoot = new GameObject("Shockwave source");
        GameObject bodyObject = GameObject.CreatePrimitive(PrimitiveType.Cube);
        GameObject highObject = GameObject.CreatePrimitive(PrimitiveType.Cube);
        GameObject characterObject = new GameObject("Shockwave character");
        GameObject childOfSource = new GameObject("Source child");
        childOfSource.transform.SetParent(sourceRoot.transform, false);
        Component wave = waveRoot.AddComponent(waveType);
        Rigidbody body = bodyObject.AddComponent<Rigidbody>();
        CharacterController character = characterObject.AddComponent<CharacterController>();
        IList activeFlights = U.Get(wave, "activeFlights") as IList;
        ISet<int> affected = U.Get(wave, "affectedObjects") as ISet<int>;

        try
        {
            U.Set(wave, "center", Vector3.zero);
            U.Set(wave, "contactHeight", 2f);
            U.Set(wave, "hitBand", 0.1f);
            U.Set(wave, "maxRadius", 5f);
            U.Set(wave, "source", sourceRoot.transform);
            bodyObject.transform.position = new Vector3(2f, 0f, 0f);
            highObject.transform.position = new Vector3(2f, 10f, 0f);
            Physics.SyncTransforms();

            Assert.IsTrue((bool)U.Call(wave, "IsSourceObject", sourceRoot.transform));
            Assert.IsTrue((bool)U.Call(wave, "IsSourceObject", childOfSource.transform));
            Assert.IsFalse((bool)U.Call(wave, "IsSourceObject", bodyObject.transform));
            Assert.IsFalse((bool)U.Call(wave, "IsSourceObject", (object)null));
            Assert.IsTrue((bool)U.Call(wave, "TouchesWave", body.GetComponent<Collider>(), 0f, 1.6f));
            Assert.IsFalse((bool)U.Call(wave, "TouchesWave", highObject.GetComponent<Collider>(), 0f, 3f));
            Assert.IsFalse((bool)U.Call(wave, "TouchesWave", body.GetComponent<Collider>(), 7f, 8f));
            U.Call(wave, "ProcessContact", highObject.GetComponent<Collider>());

            U.Set(wave, "source", null);
            U.Set(wave, "upwardVelocity", 5f);
            U.Set(wave, "outwardVelocity", 2f);
            U.Call(wave, "LaunchRigidbody", body);
            Assert.IsTrue(affected.Contains(body.GetInstanceID()));
            U.Call(wave, "LaunchRigidbody", body);
            Assert.AreEqual(1, affected.Count,
                "A rigidbody should only be registered once per wave.");

            U.Set(wave, "source", sourceRoot.transform);
            U.Call(wave, "LaunchRigidbody", body);
            Assert.AreEqual(1, affected.Count,
                "The shockwave source must not receive its own launch impulse.");

            U.Set(wave, "source", null);
            U.Call(wave, "LaunchCharacter", character);
            Assert.AreEqual(1, activeFlights.Count);
            U.Call(wave, "LaunchCharacter", character);
            Assert.AreEqual(1, activeFlights.Count,
                "A character should only be launched once per wave.");
            character.enabled = false;
            U.Call(wave, "UpdateCharacterFlights", 0.02f);
            Assert.AreEqual(0, activeFlights.Count,
                "Disabled CharacterControllers should be removed from flight tracking.");

            U.Call(wave, "UpdateRing", 1f, 0.5f);
            U.Call(wave, "SpawnDirt", 1f, 0.1f);
            U.Call(wave, "FinishWave");
            U.Call(wave, "Cancel");
            Assert.IsTrue((bool)U.Get(wave, "IsFinished"));

            if (!Shader.Find("Universal Render Pipeline/Particles/Simple Lit") &&
                !Shader.Find("Universal Render Pipeline/Simple Lit"))
            {
                LogAssert.Expect(LogType.Warning,
                    "[Zimbo M04] Không tìm thấy Shader cho sóng xung kích. Damage và Knockup vẫn hoạt động.");
            }

            U.Call(wave, "Initialize", Vector3.zero, (object)null,
                10f, "coverage-wave", 8f, 1f, 0.3f, 0.2f, 0.1f,
                Color.red, Color.gray, 0, (Transform)null, (LayerMask)0,
                5f, 2f, 9.81f, 1.5f, 2f);
            Assert.IsFalse((bool)U.Get(wave, "IsFinished"));
            Assert.AreEqual(0f, U.Get(wave, "dustPerSecond"));
            U.Call(wave, "LateUpdate");
            U.Set(wave, "elapsed", U.Get(wave, "travelSeconds"));
            U.Call(wave, "Update");
            Assert.IsTrue((bool)U.Get(wave, "IsFinished"));
        }
        finally
        {
            foreach (GameObject instance in new[]
                     { waveRoot, sourceRoot, bodyObject, highObject, characterObject })
            {
                if (instance)
                    UnityEngine.Object.DestroyImmediate(instance);
            }
        }
    }

    [UnityTest]
    public System.Collections.IEnumerator CORE05_MuzzleFlash_AnimatesFramesAndSupportsLegacySetup()
    {
        yield return null;

        Type flashType = U.GameType("ZimboMuzzleFlash");
        Texture2D texture = new Texture2D(4, 2);
        Sprite firstFrame = Sprite.Create(texture,
            new Rect(0f, 0f, 2f, 2f), new Vector2(0.5f, 0.5f));
        Sprite secondFrame = Sprite.Create(texture,
            new Rect(2f, 0f, 2f, 2f), new Vector2(0.5f, 0.5f));
        GameObject oneShotRoot = new GameObject("Muzzle flash one shot coverage");
        GameObject previewRoot = new GameObject("Muzzle flash preview coverage");
        GameObject legacyRoot = new GameObject("Muzzle flash legacy coverage");
        GameObject invalidRoot = new GameObject("Muzzle flash invalid coverage");
        GameObject missingRendererRoot = new GameObject("Muzzle flash missing renderer coverage");

        try
        {
            SpriteRenderer main = oneShotRoot.AddComponent<SpriteRenderer>();
            main.sortingOrder = 5;
            GameObject glowObject = new GameObject("Glow renderer");
            glowObject.transform.SetParent(oneShotRoot.transform, false);
            SpriteRenderer glow = glowObject.AddComponent<SpriteRenderer>();
            glow.sortingOrder = 8;
            Component oneShot = oneShotRoot.AddComponent(flashType);
            U.Set(oneShot, "spriteRenderers", new List<SpriteRenderer> { null, main, glow });
            U.Set(oneShot, "frames", new[] { firstFrame, secondFrame });
            U.Call(oneShot, "Initialize", Vector3.right, "Right", (Camera)null, 4, 10);
            Assert.AreSame(firstFrame, main.sprite);
            Assert.AreSame(firstFrame, glow.sprite);
            Assert.AreEqual(0, main.sortingOrder);
            Assert.AreEqual(0, glow.sortingOrder);

            Quaternion baseRotation = (Quaternion)U.Get(oneShot, "BaseLocalRotation");
            U.Call(oneShot, "ApplyManualRotation", new Vector3(0f, 0f, 30f));
            Assert.That(Quaternion.Angle(oneShotRoot.transform.localRotation,
                baseRotation * Quaternion.Euler(0f, 0f, 30f)), Is.LessThan(0.01f));
            U.Set(oneShot, "framesPerSecond", 1f);
            U.Set(oneShot, "elapsed", 1f);
            U.Call(oneShot, "Update");
            Assert.AreSame(secondFrame, main.sprite);
            U.Set(oneShot, "elapsed", 2f);
            U.Call(oneShot, "Update");

            SpriteRenderer previewRenderer = previewRoot.AddComponent<SpriteRenderer>();
            Component preview = previewRoot.AddComponent(flashType);
            U.Set(preview, "spriteRenderers", new List<SpriteRenderer> { previewRenderer });
            U.Set(preview, "frames", new[] { firstFrame, secondFrame });
            U.Call(preview, "InitializePreview", 3, 12);
            U.Set(preview, "framesPerSecond", 1f);
            U.Set(preview, "elapsed", 1f);
            U.Call(preview, "Update");
            Assert.AreSame(secondFrame, previewRenderer.sprite);
            U.Set(preview, "frames", new Sprite[] { null });
            U.Call(preview, "ApplyFrame", 0);

            SpriteRenderer legacyRenderer = legacyRoot.AddComponent<SpriteRenderer>();
            Component legacy = legacyRoot.AddComponent(flashType);
            U.Set(legacy, "spriteRenderers", null);
            U.Set(legacy, "spriteRenderer", legacyRenderer);
            U.Set(legacy, "frames", new[] { firstFrame });
            U.Call(legacy, "ApplyFrame", 0);
            Assert.AreSame(firstFrame, legacyRenderer.sprite);
            U.Set(legacy, "matchWeaponSorting", false);
            U.Call(legacy, "ConfigureSorting", 2, 9);

            SpriteRenderer invalidRenderer = invalidRoot.AddComponent<SpriteRenderer>();
            Component invalid = invalidRoot.AddComponent(flashType);
            U.Set(invalid, "spriteRenderers", new List<SpriteRenderer> { invalidRenderer });
            U.Set(invalid, "frames", new Sprite[0]);
            LogAssert.Expect(LogType.Error, "[Zimbo Fire] Chưa gán Frames.");
            U.Call(invalid, "InitializePreview", 0, 0);
            Assert.IsFalse((bool)U.Get(invalid, "initialized"));

            Component missingRenderer = missingRendererRoot.AddComponent(flashType);
            U.Set(missingRenderer, "spriteRenderers", new List<SpriteRenderer>());
            U.Set(missingRenderer, "frames", new[] { firstFrame });
            U.Call(missingRenderer, "ConfigureSorting", 0, 0);
            LogAssert.Expect(LogType.Error, "[Zimbo Fire] Chưa gán SpriteRenderer.");
            LogAssert.Expect(LogType.Error, "[Zimbo Fire] Chưa gán SpriteRenderer.");
            Assert.IsFalse((bool)U.Call(missingRenderer, "ValidateSetup"));
            U.Call(missingRenderer, "Initialize", Vector3.right, "Right", (Camera)null, 0, 0);
        }
        finally
        {
            foreach (GameObject instance in new[]
                     { oneShotRoot, previewRoot, legacyRoot, invalidRoot, missingRendererRoot })
            {
                if (instance)
                    UnityEngine.Object.DestroyImmediate(instance);
            }

            UnityEngine.Object.DestroyImmediate(firstFrame);
            UnityEngine.Object.DestroyImmediate(secondFrame);
            UnityEngine.Object.DestroyImmediate(texture);
        }
    }

    [Test]
    public void CORE05_PlayerProjectile_InitializesOnXZAndAppliesPelletFalloff()
    {
        Type projectileType = U.GameType("ZimboProjectile");
        Type weaponType = U.GameType("WeaponData");
        GameObject root = new GameObject("Player projectile initialization coverage");
        root.transform.position = new Vector3(6000f, 0f, 0f);
        SpriteRenderer renderer = root.AddComponent<SpriteRenderer>();
        Texture2D texture = new Texture2D(2, 2);
        Sprite sprite = Sprite.Create(texture, new Rect(0, 0, 2, 2), Vector2.one * 0.5f);
        renderer.sprite = sprite;
        Component projectile = root.AddComponent(projectileType);
        ScriptableObject weapon = ScriptableObject.CreateInstance(weaponType);
        try
        {
            U.Set(projectile, "billboardToCamera", false);
            U.Call(projectile, "Initialize", new Vector3(3f, 9f, 0f), 0f, 20f, 0f,
                (LayerMask)0, null, null, 99, 99, false);
            Assert.IsTrue((bool)U.Get(projectile, "initialized"));
            Assert.AreEqual(Vector3.right, U.Get(projectile, "moveDirection"),
                "Projectile motion is flattened to the XZ plane before normalization.");
            Assert.AreEqual(0.1f, U.Get(projectile, "speed"));
            Assert.AreEqual(20f, U.Get(projectile, "maxDistance"));
            Assert.AreEqual(0.005f, U.Get(projectile, "collisionRadius"));
            Assert.AreEqual(20f, U.Call(projectile, "DamageAtDistance"),
                "Without weapon data a projectile uses its fallback damage.");

            U.Set(weapon, "projectileDamage", 40f);
            U.Set(weapon, "knockbackForce", 6f);
            U.Set(weapon, "projectilesPerShot", 5);
            U.Call(projectile, "ConfigureWeaponImpact", weapon);
            U.Call(projectile, "ScaleDamage", 0.5f);
            Assert.AreEqual(28f, U.Call(projectile, "DamageAtDistance"),
                "Shotgun pellets start at 1.4x scaled damage.");
            U.Set(projectile, "traveledDistance", 10f);
            Assert.AreEqual(24f, U.Call(projectile, "DamageAtDistance"));
            U.Set(projectile, "traveledDistance", 20f);
            Assert.AreEqual(12f, U.Call(projectile, "DamageAtDistance"),
                "Pellet damage falls to 0.6x at maximum range.");
            U.Call(projectile, "ScaleDamage", -1f);
            Assert.AreEqual(0f, U.Call(projectile, "DamageAtDistance"),
                "Negative upgrade multipliers clamp to zero damage.");

            U.Set(projectile, "initialized", false);
            U.Call(projectile, "Initialize", Vector3.up, 10f, 5f, 0.1f,
                (LayerMask)0, null, null, 0, 0, false);
            Assert.IsFalse((bool)U.Get(projectile, "initialized"),
                "A direction with no XZ component must not initialize a projectile.");
        }
        finally
        {
            UnityEngine.Object.DestroyImmediate(root);
            UnityEngine.Object.DestroyImmediate(weapon);
            UnityEngine.Object.DestroyImmediate(sprite);
            UnityEngine.Object.DestroyImmediate(texture);
        }
    }

    [Test]
    public void CORE05_PlayerProjectile_IgnoresShooterAndGrassButFindsNearestSolid()
    {
        Type projectileType = U.GameType("ZimboProjectile");
        GameObject root = new GameObject("Projectile collision query");
        GameObject shooter = new GameObject("Projectile shooter");
        GameObject grassRoot = new GameObject("Projectile grass trigger");
        GameObject farSolid = new GameObject("Far projectile wall");
        GameObject nearSolid = new GameObject("Near projectile wall");
        root.transform.position = new Vector3(6000f, 0f, 0f);
        shooter.transform.position = root.transform.position;
        grassRoot.transform.position = root.transform.position + Vector3.forward * 1.2f;
        farSolid.transform.position = root.transform.position + Vector3.forward * 5f;
        nearSolid.transform.position = root.transform.position + Vector3.forward * 3f;
        Component projectile = root.AddComponent(projectileType);
        shooter.AddComponent<BoxCollider>();
        SphereCollider grassCollider = grassRoot.AddComponent<SphereCollider>();
        grassCollider.isTrigger = true;
        Component grass = grassRoot.AddComponent(U.GameType("ZimboGrassBulletPassThrough"));
        farSolid.AddComponent<BoxCollider>();
        BoxCollider nearCollider = nearSolid.AddComponent<BoxCollider>();
        Component nearGrassMarker = nearSolid.AddComponent(U.GameType("ZimboGrassBulletPassThrough"));
        try
        {
            U.Set(projectile, "collisionRadius", 0.05f);
            U.Set(projectile, "moveDirection", Vector3.forward);
            U.Set(projectile, "hitLayers", (LayerMask)(-1));
            U.Set(projectile, "shooterRoot", shooter.transform);
            Physics.SyncTransforms();

            MethodInfo findSolidHit = U.FindMethod(projectileType, "TryFindSolidHit", 2);
            object[] hitArgs = { 8f, default(RaycastHit) };
            Assert.IsTrue((bool)findSolidHit.Invoke(projectile, hitArgs));
            Assert.AreSame(nearCollider, ((RaycastHit)hitArgs[1]).collider,
                "The query ignores the shooter and grass trigger, then selects the nearest wall.");

            U.Call(projectile, "ScanGrassOnPath", 4f);
            HashSet<int> touched = U.Get(projectile, "touchedGrass") as HashSet<int>;
            Assert.IsTrue(touched.Contains(grass.GetInstanceID()));
            U.Call(projectile, "ScanGrassOnPath", 4f);
            Assert.AreEqual(1, touched.Count,
                "A projectile triggers a grass bush at most once even when paths overlap.");

            Assert.IsNotNull(nearGrassMarker);
            hitArgs[1] = default(RaycastHit);
            Assert.IsTrue((bool)findSolidHit.Invoke(projectile, hitArgs));
            Assert.AreSame(nearCollider, ((RaycastHit)hitArgs[1]).collider,
                "A grass marker on a non-trigger collider does not make a wall pass-through.");

            U.Set(projectile, "hitLayers", (LayerMask)0);
            hitArgs[1] = default(RaycastHit);
            Assert.IsFalse((bool)findSolidHit.Invoke(projectile, hitArgs));
            Assert.IsFalse(((RaycastHit)hitArgs[1]).collider);
        }
        finally
        {
            UnityEngine.Object.DestroyImmediate(root);
            UnityEngine.Object.DestroyImmediate(shooter);
            UnityEngine.Object.DestroyImmediate(grassRoot);
            UnityEngine.Object.DestroyImmediate(farSolid);
            UnityEngine.Object.DestroyImmediate(nearSolid);
        }
    }

    [Test]
    public void CORE05_PlayerProjectile_FliesOnXZAndExpiresAtRange()
    {
        Type projectileType = U.GameType("ZimboProjectile");
        GameObject root = new GameObject("Projectile flight lifecycle");
        root.transform.position = new Vector3(8000f, 0f, 0f);
        SpriteRenderer renderer = root.AddComponent<SpriteRenderer>();
        Texture2D texture = new Texture2D(2, 2);
        Sprite sprite = Sprite.Create(texture, new Rect(0, 0, 2, 2), Vector2.one * 0.5f);
        renderer.sprite = sprite;
        Component projectile = root.AddComponent(projectileType);
        projectile.GetType().GetMethod("Update", BindingFlags.Instance | BindingFlags.NonPublic)
            .Invoke(projectile, null);
        Assert.AreEqual(new Vector3(8000f, 0f, 0f), root.transform.position,
            "An uninitialized projectile does not move.");

        try
        {
            U.Set(projectile, "billboardToCamera", false);
            U.Set(projectile, "enableGrassInteraction", false);
            U.Call(projectile, "Initialize", Vector3.forward, 100f, 0.1f, 0f,
                (LayerMask)0, null, null, 0, 0, false);
            U.Call(projectile, "Update");

            Assert.AreEqual(0.1f, (float)U.Get(projectile, "traveledDistance"), 0.0001f);
            Assert.AreEqual(0.1f, root.transform.position.z, 0.001f,
                "The projectile advances only on its initialized XZ direction.");

            U.Call(projectile, "Update");
            Assert.AreEqual(0.1f, (float)U.Get(projectile, "traveledDistance"), 0.0001f,
                "A projectile already at its range schedules destruction without moving again.");
        }
        finally
        {
            if (root)
                UnityEngine.Object.DestroyImmediate(root);
            UnityEngine.Object.DestroyImmediate(sprite);
            UnityEngine.Object.DestroyImmediate(texture);
        }
    }

    [Test]
    public void CORE05_ImpactEffects_SelectsSurfacesAndReusesBoundedPool()
    {
        Type effectsType = U.GameType("ZimboImpactEffects");
        Type surfaceType = U.GameType("ZimboImpactSurfaceType");
        GameObject managerRoot = new GameObject("Impact effect pool coverage");
        managerRoot.SetActive(false);
        Component manager = managerRoot.AddComponent(effectsType);
        GameObject[] prefabRoots = new GameObject[5];
        ParticleSystem[] prefabs = new ParticleSystem[5];
        string[] surfaces = { "Default", "Ground", "Wood", "Metal", "Stone" };
        string[] prefabFields =
        {
            "defaultImpactPrefab", "groundImpactPrefab", "woodImpactPrefab",
            "metalImpactPrefab", "stoneImpactPrefab"
        };
        try
        {
            for (int i = 0; i < prefabs.Length; i++)
            {
                prefabRoots[i] = new GameObject("Impact prefab " + surfaces[i]);
                prefabs[i] = prefabRoots[i].AddComponent<ParticleSystem>();
                U.Set(manager, prefabFields[i], prefabs[i]);
            }

            MethodInfo isEnabled = U.FindMethod(effectsType, "IsSurfaceEnabled", 1);
            MethodInfo getPrefab = U.FindMethod(effectsType, "GetPrefab", 1);
            foreach (string surface in surfaces)
            {
                object value = Enum.Parse(surfaceType, surface);
                Assert.IsTrue((bool)isEnabled.Invoke(manager, new[] { value }));
                int expected = Array.IndexOf(surfaces, surface);
                Assert.AreSame(prefabs[expected], getPrefab.Invoke(manager, new[] { value }));
            }

            U.Set(manager, "enableGround", false);
            U.Set(manager, "enableWood", false);
            U.Set(manager, "enableMetal", false);
            U.Set(manager, "enableStone", false);
            U.Set(manager, "enableDefault", false);
            foreach (string surface in surfaces)
                Assert.IsFalse((bool)isEnabled.Invoke(manager,
                    new[] { Enum.Parse(surfaceType, surface) }));

            HashSet<ParticleSystem> prefabSet = new HashSet<ParticleSystem>();
            MethodInfo addPrefab = U.FindMethod(effectsType, "AddPrefab", 2);
            addPrefab.Invoke(null, new object[] { prefabSet, null });
            Assert.AreEqual(0, prefabSet.Count, "Null prefabs are excluded from prewarming.");
            addPrefab.Invoke(null, new object[] { prefabSet, prefabs[0] });
            addPrefab.Invoke(null, new object[] { prefabSet, prefabs[0] });
            Assert.AreEqual(1, prefabSet.Count, "Shared prefabs are prewarmed only once.");

            U.Set(manager, "maxInactivePerPrefab", 1);
            Queue<ParticleSystem> pool = U.Call(manager, "GetPool", prefabs[0]) as Queue<ParticleSystem>;
            Assert.IsNotNull(pool);
            ParticleSystem first = U.Call(manager, "Acquire", prefabs[0]) as ParticleSystem;
            Assert.IsNotNull(first);
            U.Call(manager, "ReturnToPool", prefabs[0], first);
            Assert.AreEqual(1, pool.Count);
            Assert.IsFalse(first.gameObject.activeSelf);

            ParticleSystem reused = U.Call(manager, "Acquire", prefabs[0]) as ParticleSystem;
            Assert.AreSame(first, reused, "Acquire reuses an available pooled instance.");
            U.Call(manager, "ReturnToPool", prefabs[0], reused);

            ParticleSystem overflow = U.Call(manager, "CreateInstance", prefabs[0]) as ParticleSystem;
            U.Call(manager, "ReturnToPool", prefabs[0], overflow);
            Assert.AreEqual(1, pool.Count, "The per-prefab inactive pool limit is enforced.");
        }
        finally
        {
            UnityEngine.Object.DestroyImmediate(managerRoot);
            foreach (GameObject prefabRoot in prefabRoots)
            {
                if (prefabRoot)
                    UnityEngine.Object.DestroyImmediate(prefabRoot);
            }
        }
    }

    [Test]
    public void CORE05_ImpactEffects_SpawnsSurfaceEffectsAndRecyclesFinishedParticles()
    {
        Type effectsType = U.GameType("ZimboImpactEffects");
        Type surfaceType = U.GameType("ZimboImpactSurfaceType");
        object previousInstance = U.Get(effectsType, "Instance");
        U.Set(effectsType, "<Instance>k__BackingField", null);

        GameObject managerRoot = new GameObject("Impact effect spawn coverage");
        managerRoot.SetActive(false);
        Component manager = managerRoot.AddComponent(effectsType);
        GameObject defaultPrefabRoot = new GameObject("Impact default prefab");
        GameObject woodPrefabRoot = new GameObject("Impact wood prefab");
        ParticleSystem defaultPrefab = defaultPrefabRoot.AddComponent<ParticleSystem>();
        ParticleSystem woodPrefab = woodPrefabRoot.AddComponent<ParticleSystem>();
        GameObject wall = new GameObject("Wood impact wall");
        wall.transform.position = new Vector3(12000f, 0f, 0f);
        BoxCollider wallCollider = wall.AddComponent<BoxCollider>();
        Component surface = wall.AddComponent(U.GameType("ZimboImpactSurface"));
        try
        {
            U.Set(surface, "surfaceType", Enum.Parse(surfaceType, "Wood"));
            U.Set(manager, "defaultImpactPrefab", defaultPrefab);
            U.Set(manager, "woodImpactPrefab", woodPrefab);
            U.Set(manager, "zimboImpactPrefab", defaultPrefab);
            U.Set(manager, "prewarmPerPrefab", 0);
            U.Set(manager, "surfaceOffset", 0.1f);
            U.Set(manager, "prefabEmissionAxis", Vector3.zero);
            U.Set(manager, "maxActiveEffects", 1);
            U.Set(manager, "maxInactivePerPrefab", 1);
            managerRoot.SetActive(true);

            Physics.SyncTransforms();
            Assert.IsTrue(Physics.Raycast(
                new Vector3(12000f, 3f, 0f), Vector3.down, out RaycastHit hit, 5f));
            Assert.AreSame(wallCollider, hit.collider);

            U.Call(effectsType, "PlayImpact", hit, false);
            IList active = U.Get(manager, "activeEffects") as IList;
            Assert.AreEqual(1, active.Count);
            object activeEffect = active[0];
            ParticleSystem spawned = U.Get(activeEffect, "instance") as ParticleSystem;
            Assert.IsNotNull(spawned);
            Assert.AreEqual(woodPrefab.name + " (Pooled)", spawned.name);
            Assert.AreEqual(hit.point + hit.normal.normalized * 0.1f,
                spawned.transform.position);

            U.Set(activeEffect, "spawnFrame", Time.frameCount - 5);
            spawned.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            U.Call(manager, "Update");
            Assert.AreEqual(0, active.Count,
                "Finished particle systems are removed from the active list.");
            Queue<ParticleSystem> woodPool = U.Call(manager, "GetPool", woodPrefab)
                as Queue<ParticleSystem>;
            Assert.AreEqual(1, woodPool.Count);
            Assert.IsFalse(spawned.gameObject.activeSelf);

            U.Call(effectsType, "PlayImpact", hit, false);
            Assert.AreEqual(1, active.Count);
            Assert.AreSame(spawned, U.Get(active[0], "instance"),
                "The next surface impact reuses the returned particle instance.");

            U.Set(manager, "enableZimbo", false);
            U.Call(manager, "SpawnImpact", hit, true);
            Assert.AreEqual(1, active.Count,
                "Zimbo impacts respect their independent enable flag.");
            U.Set(manager, "enableImpacts", false);
            U.Call(manager, "SpawnImpact", hit, false);
            Assert.AreEqual(1, active.Count,
                "Disabling all impact effects leaves active and gameplay state unchanged.");
        }
        finally
        {
            UnityEngine.Object.DestroyImmediate(managerRoot);
            UnityEngine.Object.DestroyImmediate(defaultPrefabRoot);
            UnityEngine.Object.DestroyImmediate(woodPrefabRoot);
            UnityEngine.Object.DestroyImmediate(wall);
            U.Set(effectsType, "<Instance>k__BackingField", previousInstance);
        }
    }

    [Test]
    public void CORE05_WeaponMuzzleDatabase_StoresDirectionalOffsetsAndFlashRotations()
    {
        Type databaseType = U.GameType("WeaponMuzzleDatabase");
        Type weaponType = U.GameType("WeaponData");
        UnityEngine.Object weapon = ScriptableObject.CreateInstance(weaponType);
        UnityEngine.Object missingWeapon = ScriptableObject.CreateInstance(weaponType);
        ScriptableObject database = ScriptableObject.CreateInstance(databaseType);

        try
        {
            IList entries = U.Get(database, "weapons") as IList;
            Assert.IsNotNull(entries);
            Assert.AreEqual(0, entries.Count);

            Assert.IsFalse((bool)U.Call(database, "TryGetPosition",
                weapon, "Up", Vector3.zero));
            Assert.IsFalse((bool)U.Call(database, "TryGetFlashRotation",
                weapon, "Diagonal", Vector3.zero));
            U.Call(database, "SetPosition", (object)null, "Up", Vector3.one);
            U.Call(database, "SetFlashRotation", weapon, "Forward", Vector3.one);
            Assert.AreEqual(0, entries.Count,
                "Invalid weapon or direction input must not create database entries.");

            string[] directions = { "Up", "Down", "Left", "Right" };
            for (int i = 0; i < directions.Length; i++)
            {
                Vector3 offset = new Vector3(i + 1f, i + 2f, i + 3f);
                Vector3 rotation = new Vector3(i * 10f, i * 20f, i * 30f);
                U.Call(database, "SetPosition", weapon, directions[i], offset);
                U.Call(database, "SetFlashRotation", weapon, directions[i], rotation);

                MethodInfo positionMethod = U.FindMethod(databaseType, "TryGetPosition", 3);
                object[] positionArgs = { weapon, directions[i], Vector3.zero };
                Assert.IsTrue((bool)positionMethod.Invoke(database, positionArgs));
                Assert.AreEqual(offset, positionArgs[2]);

                MethodInfo rotationMethod = U.FindMethod(databaseType, "TryGetFlashRotation", 3);
                object[] rotationArgs = { weapon, directions[i], Vector3.zero };
                Assert.IsTrue((bool)rotationMethod.Invoke(database, rotationArgs));
                Assert.AreEqual(rotation, rotationArgs[2]);
            }

            Assert.AreEqual(1, entries.Count,
                "All four directions for the same weapon should share one entry.");
            Assert.IsFalse((bool)U.Call(database, "TryGetPosition",
                missingWeapon, "Up", Vector3.zero));
            Assert.IsFalse((bool)U.Call(database, "TryGetFlashRotation",
                missingWeapon, "Up", Vector3.zero));
            Assert.IsTrue((bool)U.Call(database, "TryGetPosition",
                weapon, "forward", Vector3.zero),
                "Position lookup reports whether the weapon entry exists; unknown directions default to zero.");
            Assert.IsFalse((bool)U.Call(database, "TryGetFlashRotation",
                weapon, "", Vector3.zero));
            Assert.AreEqual(1, entries.Count);
        }
        finally
        {
            UnityEngine.Object.DestroyImmediate(database);
            UnityEngine.Object.DestroyImmediate(weapon);
            UnityEngine.Object.DestroyImmediate(missingWeapon);
        }
    }

    [Test]
    public void CORE05_ItemTooltipStats_RendersNormalFirearmAndMeleeValues()
    {
        Type statsType = U.GameType("ZimboItemTooltipStats");
        Type definitionType = U.GameType("ZimboItemDefinition");
        Type weaponType = U.GameType("WeaponData");
        Type categoryType = U.GameType("ZimboItemCategory");
        Type weaponKindType = U.GameType("WeaponType");
        Type textType = U.GameType("TMPro.TextMeshPro");

        GameObject statsRoot = new GameObject("Tooltip stats coverage");
        Component stats = statsRoot.AddComponent(statsType);
        ScriptableObject definition = ScriptableObject.CreateInstance(definitionType);
        ScriptableObject weapon = ScriptableObject.CreateInstance(weaponType);
        GameObject descriptionObject = new GameObject("Description TMP");
        GameObject ammoObject = new GameObject("Ammo TMP");
        GameObject damageObject = new GameObject("Damage TMP");
        GameObject magazineObject = new GameObject("Magazine TMP");
        GameObject rateObject = new GameObject("Rate TMP");
        Component description = descriptionObject.AddComponent(textType);
        Component ammo = ammoObject.AddComponent(textType);
        Component damage = damageObject.AddComponent(textType);
        Component magazine = magazineObject.AddComponent(textType);
        Component rate = rateObject.AddComponent(textType);
        GameObject rowObject = new GameObject("Weapon description row", typeof(RectTransform));
        RectTransform row = rowObject.GetComponent<RectTransform>();
        GameObject emptyStatsRoot = new GameObject("Empty tooltip stats coverage");

        try
        {
            U.Set(stats, "descriptionText", description);
            U.Set(stats, "descriptionRow", row);
            U.Set(stats, "ammoTypeText", ammo);
            U.Set(stats, "damageText", damage);
            U.Set(stats, "magazineText", magazine);
            U.Set(stats, "fireRateText", rate);

            U.Set(definition, "category", Enum.Parse(categoryType, "Material"));
            U.Set(definition, "description", "A useful material.");
            U.Call(stats, "Render", definition);
            Assert.AreEqual("A useful material.", U.Get(description, "text"));
            Assert.IsTrue(descriptionObject.activeSelf);
            Assert.IsFalse(row.gameObject.activeSelf);
            Assert.AreEqual("", U.Get(ammo, "text"));

            U.Call(stats, "Render", (object)null);
            Assert.AreEqual("", U.Get(description, "text"));
            Assert.IsFalse(descriptionObject.activeSelf);

            U.Set(definition, "category", Enum.Parse(categoryType, "Firearm"));
            U.Set(definition, "weaponData", weapon);
            U.Set(weapon, "weaponType", Enum.Parse(weaponKindType, "Rifle"));
            U.Set(weapon, "projectileDamage", 12.5f);
            U.Set(weapon, "projectilesPerShot", 3);
            U.Set(weapon, "magazineSize", 30);
            U.Set(weapon, "fireRate", 5f);
            U.Call(stats, "Render", definition);
            Assert.IsTrue(row.gameObject.activeSelf);
            Assert.IsFalse(descriptionObject.activeSelf);
            Assert.AreEqual("Rifle Ammo", U.Get(ammo, "text"));
            Assert.AreEqual("DMG <b>12.5×3</b>", U.Get(damage, "text"));
            Assert.AreEqual("MAG <b>30</b>", U.Get(magazine, "text"));
            Assert.AreEqual("<b>300</b> RPM", U.Get(rate, "text"));

            U.Set(weapon, "weaponType", Enum.Parse(weaponKindType, "Pistol"));
            U.Set(weapon, "projectilesPerShot", 1);
            U.Set(stats, "boldValues", false);
            U.Call(stats, "Render", definition);
            Assert.AreEqual("Pistol Ammo", U.Get(ammo, "text"));
            Assert.AreEqual("DMG 12.5", U.Get(damage, "text"));

            U.Set(weapon, "weaponType", Enum.Parse(weaponKindType, "Shotgun"));
            U.Call(stats, "Render", definition);
            Assert.AreEqual("Shotgun Shell", U.Get(ammo, "text"));

            U.Set(weapon, "weaponType", Enum.ToObject(weaponKindType, 99));
            U.Call(stats, "Render", definition);
            Assert.AreEqual("", U.Get(ammo, "text"));

            U.Set(definition, "category", Enum.Parse(categoryType, "MeleeWeapon"));
            U.Set(weapon, "weaponType", Enum.Parse(weaponKindType, "Melee"));
            U.Set(weapon, "meleeDamage", 18f);
            U.Set(weapon, "meleeRange", 2.25f);
            U.Set(weapon, "fireRate", 1.5f);
            U.Set(stats, "meleeLabel", "Close Combat");
            U.Set(stats, "boldValues", true);
            U.Call(stats, "Render", definition);
            Assert.AreEqual("Close Combat", U.Get(ammo, "text"));
            Assert.AreEqual("DMG <b>18</b>", U.Get(damage, "text"));
            Assert.AreEqual("RNG <b>2.25</b>", U.Get(magazine, "text"));
            Assert.AreEqual("<b>1.5</b> ATK/s", U.Get(rate, "text"));

            Component emptyStats = emptyStatsRoot.AddComponent(statsType);
            U.Call(emptyStats, "Render", (object)null);
        }
        finally
        {
            foreach (GameObject instance in new[]
                     { statsRoot, descriptionObject, ammoObject, damageObject,
                       magazineObject, rateObject, rowObject, emptyStatsRoot })
            {
                if (instance)
                    UnityEngine.Object.DestroyImmediate(instance);
            }

            UnityEngine.Object.DestroyImmediate(definition);
            UnityEngine.Object.DestroyImmediate(weapon);
        }
    }

    [Test]
    public void CORE05_Music_ComposesMenuAndWorldClipsAndClampsVolume()
    {
        Type musicType = U.GameType("ZimboMusic");
        const string volumeKey = "Zimbo.MusicVolume";
        bool hadSavedVolume = PlayerPrefs.HasKey(volumeKey);
        float savedVolume = PlayerPrefs.GetFloat(volumeKey, 0.5f);
        object oldRuntimeVolume = U.Get(musicType, "volume");
        PropertyInfo volumeProperty = musicType.GetProperty(
            "Volume", BindingFlags.Public | BindingFlags.Static);
        AudioClip menu = null;
        AudioClip world = null;
        GameObject musicRoot = null;
        AudioListener[] previousListeners = UnityEngine.Object.FindObjectsByType<AudioListener>(
            FindObjectsInactive.Include, FindObjectsSortMode.None);
        bool[] previousListenerStates = previousListeners.Select(listener => listener.enabled).ToArray();

        try
        {
            PlayerPrefs.DeleteKey(volumeKey);
            U.Set(musicType, "volume", -1f);
            Assert.AreEqual(0.5f, U.Get(musicType, "Volume"));
            volumeProperty.SetValue(null, 1.5f);
            Assert.AreEqual(1f, U.Get(musicType, "Volume"));
            volumeProperty.SetValue(null, 0.35f);
            U.Set(musicType, "volume", -1f);
            Assert.AreEqual(0.35f, U.Get(musicType, "Volume"));
            Assert.That((float)U.Call(musicType, "Midi", 69), Is.EqualTo(440f).Within(0.01f));

            menu = U.Call(musicType, "Compose", false) as AudioClip;
            world = U.Call(musicType, "Compose", true) as AudioClip;
            Assert.IsNotNull(menu);
            Assert.IsNotNull(world);
            Assert.AreEqual("Music_Menu", menu.name);
            Assert.AreEqual("Music_World", world.name);
            Assert.AreEqual(22050, menu.frequency);
            Assert.AreEqual(1, menu.channels);
            Assert.Greater(menu.samples, 500000);
            Assert.Greater(world.samples, 500000);

            float[] probe = new float[64];
            Assert.IsTrue(menu.GetData(probe, 0));
            Assert.IsTrue(probe.Any(sample => Mathf.Abs(sample) > 0.001f),
                "The synthesized menu clip should contain audible samples.");

            foreach (AudioListener listener in previousListeners)
            {
                if (listener)
                    listener.enabled = false;
            }

            musicRoot = new GameObject("Music runtime coverage");
            Component music = musicRoot.AddComponent(musicType);
            U.Set(music, "menuClip", menu);
            U.Set(music, "worldClip", world);
            U.Set(music, "nextListenerCheck", -1f);
            U.Call(music, "EnsureListener");
            AudioListener fallback = U.Get(music, "fallbackListener") as AudioListener;
            Assert.IsNotNull(fallback);
            Assert.IsTrue(fallback.enabled);
            U.Call(music, "Update");
            AudioSource[] sources = U.Get(music, "sources") as AudioSource[];
            Assert.IsNotNull(sources);
            Assert.AreSame(U.Get(music, "wanted"), sources[(int)U.Get(music, "active")].clip);
        }
        finally
        {
            U.Set(musicType, "volume", oldRuntimeVolume);
            if (hadSavedVolume)
                PlayerPrefs.SetFloat(volumeKey, savedVolume);
            else
                PlayerPrefs.DeleteKey(volumeKey);

            if (musicRoot)
                UnityEngine.Object.DestroyImmediate(musicRoot);
            for (int i = 0; i < previousListeners.Length; i++)
            {
                if (previousListeners[i])
                    previousListeners[i].enabled = previousListenerStates[i];
            }

            if (menu)
                UnityEngine.Object.DestroyImmediate(menu);
            if (world)
                UnityEngine.Object.DestroyImmediate(world);
        }
    }

    [UnityTest]
    public System.Collections.IEnumerator CORE05_GrassLeafPool_ReusesEffectsAndEnforcesPoolLimits()
    {
        yield return null;

        Type poolType = U.GameType("ZimboGrassLeafPool");
        Type passType = U.GameType("ZimboGrassBulletPassThrough");
        GameObject prefabRoot = new GameObject("Grass leaf prefab coverage");
        ParticleSystem prefab = prefabRoot.AddComponent<ParticleSystem>();
        GameObject dustObject = new GameObject("Dust child");
        dustObject.transform.SetParent(prefabRoot.transform, false);
        ParticleSystem dustPrefab = dustObject.AddComponent<ParticleSystem>();
        var main = prefab.main;
        main.loop = false;
        main.startLifetime = 0.05f;
        main.startSpeed = 0f;
        main.startColor = Color.green;
        var dustMain = dustPrefab.main;
        dustMain.startColor = Color.gray;

        GameObject grassRoot = new GameObject("Grass FX coverage");
        Component passThrough = grassRoot.AddComponent(passType);
        GameObject poolRoot = null;
        List<GameObject> overflowObjects = new List<GameObject>();

        try
        {
            U.Call(poolType, "Play", (ParticleSystem)null, Vector3.zero,
                Vector3.forward, Color.green, true);
            U.Set(passThrough, "leafBurstPrefab", null);
            U.Call(passThrough, "OnBulletPassed", Vector3.zero, Vector3.forward);
            U.Set(passThrough, "leafBurstPrefab", prefab);
            U.Set(passThrough, "effectHeightOffset", 0.25f);
            U.Set(passThrough, "leafTint", Color.yellow);
            Assert.AreEqual(Color.yellow, U.Get(passThrough, "LeafTint"));
            U.Set(passThrough, "applyLeafTint", true);
            U.Call(passThrough, "OnBulletPassed", Vector3.one, Vector3.zero);

            Component pool = U.Get(poolType, "instance") as Component;
            Assert.IsNotNull(pool);
            poolRoot = pool.gameObject;
            IList active = U.Get(pool, "active") as IList;
            Assert.AreEqual(1, active.Count);
            ParticleSystem first = U.Get(active[0], "instance") as ParticleSystem;
            Assert.IsNotNull(first);
            Assert.AreEqual(new Vector3(1f, 1.25f, 1f), first.transform.position);
            Assert.AreEqual(Vector3.forward,
                Vector3.ProjectOnPlane(first.transform.up, Vector3.up).normalized,
                "A zero horizontal direction must use the forward fallback.");

            U.Call(pool, "Update");
            Assert.AreEqual(1, active.Count,
                "Effects spawned this frame must not return to the pool immediately.");
            yield return null;
            U.Set(active[0], "spawnFrame", Time.frameCount - 2);
            first.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            U.Call(pool, "Update");
            Assert.AreEqual(0, active.Count);

            IDictionary inactive = U.Get(pool, "inactive") as IDictionary;
            Queue<ParticleSystem> queue = inactive[prefab] as Queue<ParticleSystem>;
            Assert.IsNotNull(queue);
            Assert.AreEqual(1, queue.Count);

            U.Call(poolType, "Play", prefab, Vector3.right, Vector3.right,
                Color.cyan, false);
            Assert.AreEqual(1, active.Count);
            ParticleSystem reused = U.Get(active[0], "instance") as ParticleSystem;
            Assert.AreSame(first, reused,
                "A completed effect should be reused for the same prefab.");
            U.Set(active[0], "spawnFrame", Time.frameCount - 2);
            reused.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            U.Call(pool, "Update");
            Assert.AreEqual(0, active.Count);

            queue.Clear();
            queue.Enqueue(null);
            U.Call(poolType, "Play", prefab, Vector3.zero, Vector3.forward,
                Color.white, true);
            ParticleSystem replacement = U.Get(active[0], "instance") as ParticleSystem;
            Assert.IsNotNull(replacement);
            Assert.AreNotSame(first, replacement,
                "Destroyed entries in the inactive queue should be skipped and replaced.");
            U.Set(active[0], "spawnFrame", Time.frameCount - 2);
            U.Call(pool, "Update");
            Assert.AreEqual(1, active.Count,
                "A still-playing particle effect must remain active.");
            replacement.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            U.Call(pool, "Update");
            Assert.AreEqual(0, active.Count);

            U.Set(passThrough, "applyLeafTint", false);
            U.Set(passThrough, "logBulletPassThrough", true);
            LogAssert.Expect(LogType.Log,
                new System.Text.RegularExpressions.Regex(@"\[Zimbo Grass\] Leaf FX: Grass FX coverage \| Color:.*"));
            U.Call(passThrough, "OnBulletPassed", Vector3.zero, Vector3.right);
            passThrough.gameObject.SetActive(false);
            int beforeDisabledHit = active.Count;
            U.Call(passThrough, "OnBulletPassed", Vector3.zero, Vector3.right);
            Assert.AreEqual(beforeDisabledHit, active.Count);
            passThrough.gameObject.SetActive(true);

            // Exercise the hard concurrent-effect cap without creating 96 live particles.
            Type effectType = poolType.GetNestedType("ActiveEffect",
                BindingFlags.NonPublic);
            active.Clear();
            for (int i = 0; i < 96; i++)
                active.Add(Activator.CreateInstance(effectType));
            U.Call(pool, "Spawn", prefab, Vector3.zero, Vector3.forward, Color.white, true);
            Assert.AreEqual(96, active.Count);
            active.Clear();

            // A full inactive queue destroys excess effects instead of growing unbounded.
            for (int i = 0; i < 33; i++)
            {
                GameObject overflow = new GameObject("Grass overflow " + i);
                overflowObjects.Add(overflow);
                ParticleSystem overflowEffect = overflow.AddComponent<ParticleSystem>();
                U.Call(pool, "ReturnToPool", prefab, overflowEffect);
            }
            Assert.AreEqual(32, queue.Count);

            GameObject doomed = new GameObject("Destroyed active grass effect");
            ParticleSystem doomedEffect = doomed.AddComponent<ParticleSystem>();
            Type activeEffectType = effectType;
            object destroyedEntry = Activator.CreateInstance(activeEffectType);
            U.Set(destroyedEntry, "prefab", prefab);
            U.Set(destroyedEntry, "instance", doomedEffect);
            U.Set(destroyedEntry, "spawnFrame", Time.frameCount - 2);
            active.Add(destroyedEntry);
            UnityEngine.Object.DestroyImmediate(doomed);
            U.Call(pool, "Update");
            Assert.AreEqual(0, active.Count,
                "Destroyed active instances should be removed from tracking.");
        }
        finally
        {
            if (poolRoot)
                UnityEngine.Object.DestroyImmediate(poolRoot);
            foreach (GameObject overflow in overflowObjects)
            {
                if (overflow)
                    UnityEngine.Object.DestroyImmediate(overflow);
            }

            if (grassRoot)
                UnityEngine.Object.DestroyImmediate(grassRoot);
            if (prefabRoot)
                UnityEngine.Object.DestroyImmediate(prefabRoot);
        }
    }

    [UnityTest]
    public System.Collections.IEnumerator CORE05_PlayerNoiseEmitter_ReportsWeaponsAndOnlineFootsteps()
    {
        yield return null;

        Type emitterType = U.GameType("ZimboPlayerNoiseEmitter");
        Type weaponVisualType = U.GameType("WeaponVisualDirection");
        Type weaponType = U.GameType("WeaponData");
        Type weaponKindType = U.GameType("WeaponType");
        Type noiseType = U.GameType("ZimboWorldNoiseSignals");
        EventInfo noiseEvent = noiseType.GetEvent("NoiseEmitted");
        Delegate noiseHandler = CaptureDelegate(noiseEvent.EventHandlerType);
        noiseEvent.AddEventHandler(null, noiseHandler);

        GameObject playerRoot = new GameObject("Player noise emitter coverage");
        GameObject ground = null;
        GameObject visualRoot = new GameObject("Weapon visual coverage");
        visualRoot.transform.SetParent(playerRoot.transform, false);
        GameObject muzzleRoot = new GameObject("Muzzle coverage");
        muzzleRoot.transform.SetParent(visualRoot.transform, false);
        muzzleRoot.transform.position = new Vector3(4f, 1f, 7f);
        Component emitter = playerRoot.AddComponent(emitterType);
        Behaviour visual = (Behaviour)visualRoot.AddComponent(weaponVisualType);
        ScriptableObject weapon = ScriptableObject.CreateInstance(weaponType);

        try
        {
            U.Set(visual, "muzzlePoint", muzzleRoot.transform);
            U.Set(visual, "equippedWeapon", weapon);
            U.Set(emitter, "weaponVisual", visual);
            U.Set(visual, "attackPlaying", true);
            U.Set(visual, "<CurrentAttackEndTime>k__BackingField", 1f);
            U.Set(weapon, "weaponType", Enum.Parse(weaponKindType, "Pistol"));

            U.Call(emitter, "UpdateWeaponNoise");
            Assert.IsNotNull(lastCapturedSignal);
            Assert.AreEqual("Gunshot", U.Get(lastCapturedSignal, "kind").ToString());
            Assert.AreEqual(12f, U.Get(lastCapturedSignal, "radius"));
            Assert.AreEqual(muzzleRoot.transform.position, U.Get(lastCapturedSignal, "position"));
            Assert.AreSame(playerRoot.transform, U.Get(lastCapturedSignal, "source"));

            lastCapturedSignal = null;
            U.Call(emitter, "UpdateWeaponNoise");
            Assert.IsNull(lastCapturedSignal,
                "An unchanged attack animation timestamp must not emit twice.");

            U.Set(visual, "<CurrentAttackEndTime>k__BackingField", 0f);
            U.Call(emitter, "UpdateWeaponNoise");
            U.Set(visual, "<CurrentAttackEndTime>k__BackingField", 2f);
            U.Set(weapon, "weaponType", Enum.Parse(weaponKindType, "Rifle"));
            U.Call(emitter, "UpdateWeaponNoise");
            Assert.AreEqual(18f, U.Get(lastCapturedSignal, "radius"));

            lastCapturedSignal = null;
            U.Set(visual, "<CurrentAttackEndTime>k__BackingField", 3f);
            U.Set(weapon, "weaponType", Enum.Parse(weaponKindType, "Shotgun"));
            U.Call(emitter, "UpdateWeaponNoise");
            Assert.AreEqual(20f, U.Get(lastCapturedSignal, "radius"));

            lastCapturedSignal = null;
            U.Set(visual, "<CurrentAttackEndTime>k__BackingField", 4f);
            U.Set(weapon, "weaponType", Enum.Parse(weaponKindType, "Melee"));
            U.Call(emitter, "UpdateWeaponNoise");
            Assert.AreEqual("Melee", U.Get(lastCapturedSignal, "kind").ToString());
            Assert.AreEqual(5f, U.Get(lastCapturedSignal, "radius"));
            Assert.AreEqual(playerRoot.transform.position, U.Get(lastCapturedSignal, "position"),
                "Melee sound originates at the Player, not the gun muzzle.");

            lastCapturedSignal = null;
            U.Set(visual, "<CurrentAttackEndTime>k__BackingField", 5f);
            U.Set(visual, "equippedWeapon", null);
            U.Call(emitter, "UpdateWeaponNoise");
            Assert.IsNull(lastCapturedSignal,
                "An attack without an equipped weapon must not create noise.");
            U.Set(visual, "equippedWeapon", weapon);
            visual.enabled = false;
            U.Set(visual, "<CurrentAttackEndTime>k__BackingField", 6f);
            U.Call(emitter, "UpdateWeaponNoise");
            visual.enabled = true;
            Assert.IsNull(lastCapturedSignal,
                "Disabled weapon visuals must not generate attack noise.");

            foreach (string typeName in new[] { "Pistol", "Rifle", "Shotgun", "Melee" })
            {
                object type = Enum.Parse(weaponKindType, typeName);
                Assert.Greater((float)U.Call(emitter, "GetWeaponNoiseRadius", type), 0f);
            }
            Assert.AreEqual(0f, U.Call(emitter, "GetWeaponNoiseRadius",
                Enum.ToObject(weaponKindType, 99)));

            lastCapturedSignal = null;
            U.Set(emitter, "pistolNoiseRadius", 0f);
            U.Call(emitter, "EmitWeaponNoise",
                Enum.Parse(weaponKindType, "Pistol"), Vector3.one);
            Assert.IsNull(lastCapturedSignal,
                "A zero configured radius disables the emitted sound signal.");

            U.Set(emitter, "pistolNoiseRadius", -1f);
            U.Set(emitter, "rifleNoiseRadius", -2f);
            U.Set(emitter, "shotgunNoiseRadius", -3f);
            U.Set(emitter, "meleeNoiseRadius", -4f);
            U.Set(emitter, "footstepNoiseRadius", -5f);
            U.Set(emitter, "footstepInterval", 0f);
            U.Set(emitter, "footstepMinSpeed", -1f);
            U.Call(emitter, "OnValidate");
            Assert.AreEqual(0f, U.Get(emitter, "pistolNoiseRadius"));
            Assert.AreEqual(0f, U.Get(emitter, "rifleNoiseRadius"));
            Assert.AreEqual(0f, U.Get(emitter, "shotgunNoiseRadius"));
            Assert.AreEqual(0f, U.Get(emitter, "meleeNoiseRadius"));
            Assert.AreEqual(0f, U.Get(emitter, "footstepNoiseRadius"));
            Assert.AreEqual(0.05f, U.Get(emitter, "footstepInterval"));
            Assert.AreEqual(0f, U.Get(emitter, "footstepMinSpeed"));

            U.Call(emitter, "UpdateFootstepNoise");
            ground = GameObject.CreatePrimitive(PrimitiveType.Cube);
            ground.name = "Footstep ground coverage";
            ground.transform.position = new Vector3(0f, -0.5f, 0f);
            ground.transform.localScale = new Vector3(20f, 1f, 20f);
            CharacterController controller = playerRoot.AddComponent<CharacterController>();
            controller.height = 2f;
            controller.center = Vector3.up;
            playerRoot.transform.position = Vector3.zero;
            Physics.SyncTransforms();
            controller.Move(Vector3.down * 0.05f);
            Assert.IsTrue(controller.isGrounded,
                "The footstep test requires a grounded CharacterController.");
            controller.Move(Vector3.right * 0.2f);
            Assert.IsTrue(controller.isGrounded);
            U.Set(emitter, "playerController", controller);
            U.Set(emitter, "footstepNoiseRadius", 3f);
            U.Set(emitter, "footstepInterval", 0.05f);
            U.Set(emitter, "footstepMinSpeed", 0.01f);
            U.Set(emitter, "enableFootstepNoise", true);
            U.Set(emitter, "nextFootstepTime", -1f);
            lastCapturedSignal = null;
            U.Call(emitter, "UpdateFootstepNoise");
            Assert.IsNotNull(lastCapturedSignal,
                "Ground movement above the speed threshold should emit footstep noise.");
            Assert.AreEqual("Footstep", U.Get(lastCapturedSignal, "kind").ToString());
            lastCapturedSignal = null;
            U.Set(emitter, "nextFootstepTime", Time.time + 1f);
            U.Call(emitter, "UpdateFootstepNoise");
            Assert.IsNull(lastCapturedSignal,
                "Footsteps must respect their configured interval.");

            U.Set(emitter, "nextFootstepTime", -1f);
            U.Set(emitter, "footstepMinSpeed", 1000f);
            U.Call(emitter, "UpdateFootstepNoise");
            Assert.IsNull(lastCapturedSignal,
                "Movement below the configured minimum speed must remain quiet.");

            U.Set(emitter, "playerMovement", null);
            U.Call(emitter, "LateUpdate");
            Behaviour disabledMovement = (Behaviour)playerRoot.AddComponent(
                U.GameType("ZimboPlayerMovement"));
            disabledMovement.enabled = false;
            U.Set(emitter, "playerMovement", disabledMovement);
            U.Call(emitter, "LateUpdate");

            lastCapturedSignal = null;
            U.Set(emitter, "footstepNoiseRadius", 3f);
            U.Set(emitter, "footstepInterval", 0.5f);
            U.Set(emitter, "footstepMinSpeed", 0.2f);
            U.Set(emitter, "enableFootstepNoise", true);
            U.Set(emitter, "hasOnlinePosition", false);
            U.Set(emitter, "nextFootstepTime", -1f);
            U.Call(emitter, "UpdateFootstepNoiseOnline");
            Assert.IsNull(lastCapturedSignal,
                "Online footsteps should first record the initial position.");

            playerRoot.transform.position += Vector3.up * 2f;
            U.Set(emitter, "nextFootstepTime", -1f);
            U.Call(emitter, "UpdateFootstepNoiseOnline");
            Assert.IsNull(lastCapturedSignal,
                "Vertical movement must not produce horizontal footstep noise.");

            playerRoot.transform.position += Vector3.right;
            U.Set(emitter, "nextFootstepTime", -1f);
            U.Call(emitter, "UpdateFootstepNoiseOnline");
            Assert.IsNotNull(lastCapturedSignal);
            Assert.AreEqual("Footstep", U.Get(lastCapturedSignal, "kind").ToString());
            Assert.AreEqual(3f, U.Get(lastCapturedSignal, "radius"));

            lastCapturedSignal = null;
            playerRoot.transform.position += Vector3.right;
            U.Set(emitter, "nextFootstepTime", -1f);
            U.Set(emitter, "footstepMinSpeed", 5f);
            U.Call(emitter, "UpdateFootstepNoiseOnline");
            Assert.IsNull(lastCapturedSignal,
                "Slow movement below the configured threshold must remain quiet.");

            U.Set(emitter, "enableFootstepNoise", false);
            playerRoot.transform.position += Vector3.right;
            U.Set(emitter, "nextFootstepTime", -1f);
            U.Call(emitter, "UpdateFootstepNoiseOnline");
            Assert.IsNull(lastCapturedSignal);

            U.Set(emitter, "logNoiseEvents", true);
            U.Set(emitter, "footstepNoiseRadius", 1f);
            LogAssert.Expect(LogType.Log, "[Zimbo Noise] Gunshot | radius=2");
            U.Call(emitter, "Emit", Vector3.zero, 2f,
                Enum.Parse(U.GameType("ZimboNoiseKind"), "Gunshot"));
        }
        finally
        {
            noiseEvent.RemoveEventHandler(null, noiseHandler);
            lastCapturedSignal = null;
            if (playerRoot)
                UnityEngine.Object.DestroyImmediate(playerRoot);
            if (visualRoot)
                UnityEngine.Object.DestroyImmediate(visualRoot);
            if (ground)
                UnityEngine.Object.DestroyImmediate(ground);
            UnityEngine.Object.DestroyImmediate(weapon);
        }
    }

    [Test]
    public void CORE05_ImpactSurface_ExposesOverridesAndResolvesSpriteHierarchy()
    {
        Type surfaceType = U.GameType("ZimboImpactSurface");
        Type surfaceEnum = U.GameType("ZimboImpactSurfaceType");
        GameObject parent = new GameObject("Impact surface parent");
        GameObject marked = new GameObject("Impact surface marker");
        GameObject child = new GameObject("Impact surface sprite child");
        marked.transform.SetParent(parent.transform);
        child.transform.SetParent(marked.transform);

        Component surface = marked.AddComponent(surfaceType);
        SpriteRenderer parentRenderer = parent.AddComponent<SpriteRenderer>();
        SpriteRenderer markedRenderer = marked.AddComponent<SpriteRenderer>();
        SpriteRenderer childRenderer = child.AddComponent<SpriteRenderer>();
        Color customColor = new Color(0.2f, 0.4f, 0.6f, 0.8f);
        U.Set(surface, "surfaceType", Enum.Parse(surfaceEnum, "Metal"));
        U.Set(surface, "overrideImpactColor", true);
        U.Set(surface, "impactColor", customColor);
        U.Set(surface, "useSourceSpriteTexture", true);

        try
        {
            Assert.AreEqual("Metal", U.Get(surface, "SurfaceType").ToString());
            Assert.IsTrue((bool)U.Get(surface, "OverrideImpactColor"));
            Assert.AreEqual(customColor, U.Get(surface, "ImpactColor"));
            Assert.IsTrue((bool)U.Get(surface, "UseSourceSpriteTexture"));

            // Explicit renderer wins, then same object, parent, and child.
            U.Set(surface, "sourceSpriteRenderer", childRenderer);
            Assert.AreSame(childRenderer, U.Call(surface, "ResolveSpriteRenderer"));
            U.Set(surface, "sourceSpriteRenderer", null);
            Assert.AreSame(markedRenderer, U.Call(surface, "ResolveSpriteRenderer"));
            UnityEngine.Object.DestroyImmediate(markedRenderer);
            Assert.AreSame(parentRenderer, U.Call(surface, "ResolveSpriteRenderer"));
            UnityEngine.Object.DestroyImmediate(parentRenderer);
            Assert.AreSame(childRenderer, U.Call(surface, "ResolveSpriteRenderer"));

            UnityEngine.Object.DestroyImmediate(childRenderer);
            Assert.IsNull(U.Call(surface, "ResolveSpriteRenderer"));
        }
        finally
        {
            UnityEngine.Object.DestroyImmediate(parent);
            UnityEngine.Object.DestroyImmediate(marked);
            UnityEngine.Object.DestroyImmediate(child);
        }
    }

    [Test]
    public void CORE05_OfflineWeaponCombat_CoversMagazineReloadAndPrefabRouting()
    {
        Type combatType = U.GameType("ZimboWeaponCombat");
        Type weaponType = U.GameType("WeaponData");
        Type weaponKind = U.GameType("WeaponType");
        GameObject root = new GameObject("Offline weapon combat coverage");
        root.SetActive(false);
        Component combat = root.AddComponent(combatType);
        ScriptableObject rifle = ScriptableObject.CreateInstance(weaponType);
        ScriptableObject pistol = ScriptableObject.CreateInstance(weaponType);
        ScriptableObject unlimited = ScriptableObject.CreateInstance(weaponType);
        GameObject akRoot = new GameObject("AK projectile prefab");
        GameObject pistolRoot = new GameObject("Pistol projectile prefab");
        GameObject shotgunRoot = new GameObject("Shotgun projectile prefab");
        GameObject upRoot = new GameObject("Up muzzle prefab");
        GameObject downRoot = new GameObject("Down muzzle prefab");
        GameObject leftRoot = new GameObject("Left muzzle prefab");
        GameObject rightRoot = new GameObject("Right muzzle prefab");
        foreach (GameObject item in new[] { akRoot, pistolRoot, shotgunRoot,
                     upRoot, downRoot, leftRoot, rightRoot })
            item.SetActive(false);

        Component ak = akRoot.AddComponent(U.GameType("ZimboProjectile"));
        Component pistolProjectile = pistolRoot.AddComponent(U.GameType("ZimboProjectile"));
        Component shotgun = shotgunRoot.AddComponent(U.GameType("ZimboProjectile"));
        Component up = upRoot.AddComponent(U.GameType("ZimboMuzzleFlash"));
        Component down = downRoot.AddComponent(U.GameType("ZimboMuzzleFlash"));
        Component left = leftRoot.AddComponent(U.GameType("ZimboMuzzleFlash"));
        Component right = rightRoot.AddComponent(U.GameType("ZimboMuzzleFlash"));

        U.Set(rifle, "weaponType", Enum.Parse(weaponKind, "Rifle"));
        U.Set(rifle, "magazineSize", 30);
        U.Set(pistol, "weaponType", Enum.Parse(weaponKind, "Pistol"));
        U.Set(pistol, "magazineSize", 12);
        U.Set(unlimited, "weaponType", Enum.Parse(weaponKind, "Melee"));
        U.Set(unlimited, "magazineSize", 0);
        try
        {
            Assert.IsTrue((bool)U.Call(combatType, "UsesMagazine", rifle));
            Assert.IsFalse((bool)U.Call(combatType, "UsesMagazine", unlimited));
            Assert.IsFalse((bool)U.Call(combatType, "UsesMagazine", (object)null));
            Assert.AreEqual(30, U.Call(combat, "GetAmmo", rifle),
                "Untracked weapons start at their configured magazine capacity.");
            Assert.AreEqual(0, U.Call(combat, "GetAmmo", (object)null));

            U.Call(combat, "OnWeaponChanged", rifle);
            IDictionary ammo = U.Get(combat, "ammoByWeapon") as IDictionary;
            Assert.AreEqual(30, ammo[rifle]);
            ammo[rifle] = -5;
            U.Set(combat, "ammoWeapon", rifle);
            U.Set(combat, "isReloading", true);
            U.Set(combat, "reloadCompleteTime", Time.time - 1f);
            LogAssert.Expect(LogType.Log,
                new System.Text.RegularExpressions.Regex("\\[Zimbo Reload\\].*Hoàn tất: 30/30"));
            U.Call(combat, "UpdateGunReload");
            Assert.AreEqual(30, U.Call(combat, "GetAmmo", rifle));
            Assert.IsFalse((bool)U.Get(combat, "isReloading"));

            U.Set(combat, "akProjectilePrefab", ak);
            U.Set(combat, "pistolProjectilePrefab", pistolProjectile);
            U.Set(combat, "shotgunProjectilePrefab", shotgun);
            U.Set(combat, "flashUpPrefab", up);
            U.Set(combat, "flashDownPrefab", down);
            U.Set(combat, "flashLeftPrefab", left);
            U.Set(combat, "flashRightPrefab", right);
            foreach (string kind in new[] { "Rifle", "Pistol", "Shotgun" })
            {
                object value = Enum.Parse(weaponKind, kind);
                Assert.IsNotNull(U.Call(combat, "GetProjectilePrefab", value));
                Assert.IsTrue((bool)U.Call(combat, "ShouldSpawnProjectiles", value));
            }
            Assert.IsNull(U.Call(combat, "GetProjectilePrefab",
                Enum.Parse(weaponKind, "Melee")));
            Assert.IsFalse((bool)U.Call(combat, "ShouldSpawnProjectiles",
                Enum.Parse(weaponKind, "Melee")));
            U.Set(combat, "enableAKProjectiles", false);
            U.Set(combat, "enablePistolProjectiles", false);
            U.Set(combat, "enableShotgunProjectiles", false);
            Assert.IsFalse((bool)U.Call(combat, "ShouldSpawnProjectiles",
                Enum.Parse(weaponKind, "Rifle")));
            Assert.AreSame(up, U.Call(combat, "GetFlashPrefab", "Up"));
            Assert.AreSame(left, U.Call(combat, "GetFlashPrefab", "Left"));
            Assert.AreSame(right, U.Call(combat, "GetFlashPrefab", "Right"));
            Assert.AreSame(down, U.Call(combat, "GetFlashPrefab", "unknown"));

            U.Set(combat, "isReloading", true);
            U.Set(combat, "pendingShot", true);
            U.Set(combat, "pendingMelee", true);
            U.Call(combat, "OnDisable");
            Assert.IsFalse((bool)U.Get(combat, "isReloading"));
            Assert.IsFalse((bool)U.Get(combat, "pendingShot"));
            Assert.IsFalse((bool)U.Get(combat, "pendingMelee"));
        }
        finally
        {
            UnityEngine.Object.DestroyImmediate(root);
            UnityEngine.Object.DestroyImmediate(rifle);
            UnityEngine.Object.DestroyImmediate(pistol);
            UnityEngine.Object.DestroyImmediate(unlimited);
            foreach (GameObject item in new[] { akRoot, pistolRoot, shotgunRoot,
                         upRoot, downRoot, leftRoot, rightRoot })
                UnityEngine.Object.DestroyImmediate(item);
        }
    }

    [Test]
    public void CORE05_OfflineWeaponCombat_ExercisesReloadAndShotgunStateTransitions()
    {
        Type combatType = U.GameType("ZimboWeaponCombat");
        Type weaponType = U.GameType("WeaponData");
        Type weaponKind = U.GameType("WeaponType");
        Type actionType = U.GameType("ZimboWeaponCombat+ShotgunAction");
        GameObject root = new GameObject("Offline reload state coverage");
        root.SetActive(false);
        Component combat = root.AddComponent(combatType);
        Component visual = root.AddComponent(U.GameType("WeaponVisualDirection"));
        ScriptableObject rifle = ScriptableObject.CreateInstance(weaponType);
        ScriptableObject shotgun = ScriptableObject.CreateInstance(weaponType);
        ScriptableObject melee = ScriptableObject.CreateInstance(weaponType);
        U.Set(rifle, "weaponName", "Coverage rifle");
        U.Set(rifle, "weaponType", Enum.Parse(weaponKind, "Rifle"));
        U.Set(rifle, "magazineSize", 5);
        U.Set(rifle, "reloadTime", 1f);
        U.Set(shotgun, "weaponName", "Coverage shotgun");
        U.Set(shotgun, "weaponType", Enum.Parse(weaponKind, "Shotgun"));
        U.Set(shotgun, "magazineSize", 2);
        U.Set(shotgun, "reloadTime", 0.1f);
        U.Set(melee, "weaponType", Enum.Parse(weaponKind, "Melee"));
        U.Set(melee, "magazineSize", 5);
        U.Set(combat, "weaponVisual", visual);

        try
        {
            U.Set(combat, "ammoWeapon", rifle);
            U.Call(combat, "OnWeaponChanged", rifle);
            ((IDictionary)U.Get(combat, "ammoByWeapon"))[rifle] = 0;

            U.Set(combat, "enableReload", false);
            U.Call(combat, "StartReload");
            Assert.IsFalse((bool)U.Get(combat, "isReloading"));
            U.Set(combat, "enableReload", true);
            U.Set(combat, "ammoWeapon", null);
            U.Call(combat, "StartReload");
            Assert.IsFalse((bool)U.Get(combat, "isReloading"));
            U.Set(combat, "ammoWeapon", melee);
            U.Call(combat, "StartReload");
            Assert.IsFalse((bool)U.Get(combat, "isReloading"));
            U.Set(combat, "ammoWeapon", rifle);
            ((IDictionary)U.Get(combat, "ammoByWeapon"))[rifle] = 5;
            U.Call(combat, "StartReload");
            Assert.IsFalse((bool)U.Get(combat, "isReloading"),
                "A full magazine must not start another reload.");
            ((IDictionary)U.Get(combat, "ammoByWeapon"))[rifle] = 0;
            U.Set(combat, "isReloading", true);
            U.Call(combat, "StartReload");
            Assert.IsTrue((bool)U.Get(combat, "isReloading"),
                "A duplicate reload request must preserve the active reload.");
            U.Set(combat, "isReloading", false);

            LogAssert.Expect(LogType.Log,
                new System.Text.RegularExpressions.Regex("\\[Zimbo Reload\\] Coverage rifle.*Nạp cả băng"));
            U.Call(combat, "StartReload");
            Assert.IsTrue((bool)U.Get(combat, "isReloading"));

            U.Set(combat, "reloadCompleteTime", Time.time + 10f);
            U.Call(combat, "UpdateGunReload");
            Assert.IsTrue((bool)U.Get(combat, "isReloading"),
                "Reload must remain active until its timer expires.");
            U.Set(combat, "reloadCompleteTime", Time.time - 1f);
            LogAssert.Expect(LogType.Log,
                new System.Text.RegularExpressions.Regex("\\[Zimbo Reload\\] Coverage rifle.*Hoàn tất: 5/5"));
            U.Call(combat, "UpdateGunReload");
            Assert.AreEqual(5, U.Call(combat, "GetAmmo", rifle));

            U.Call(combat, "OnWeaponChanged", shotgun);
            ((IDictionary)U.Get(combat, "ammoByWeapon"))[shotgun] = 0;
            U.Set(combat, "ammoWeapon", shotgun);
            U.Call(combat, "StartReload");
            Assert.AreEqual("ReloadFirst", U.Get(combat, "shotgunAction").ToString());
            Assert.IsTrue((bool)U.Get(combat, "IsReloading"));

            U.Set(combat, "shotgunAction", Enum.Parse(actionType, "ReloadFirst"));
            U.Set(combat, "shotgunActionEndTime", Time.time - 1f);
            U.Call(combat, "UpdateShotgunAction");
            Assert.AreEqual("ReloadInsert", U.Get(combat, "shotgunAction").ToString());

            for (int loaded = 1; loaded <= 2; loaded++)
            {
                U.Set(combat, "shotgunActionEndTime", Time.time - 1f);
                U.Call(combat, "UpdateShotgunAction");
                Assert.AreEqual(loaded, U.Call(combat, "GetAmmo", shotgun));
                Assert.AreEqual(loaded < 2 ? "ReloadInsert" : "ReloadThird",
                    U.Get(combat, "shotgunAction").ToString());
            }

            U.Set(combat, "shotgunActionEndTime", Time.time - 1f);
            U.Call(combat, "UpdateShotgunAction");
            Assert.AreEqual("RackAfterReload", U.Get(combat, "shotgunAction").ToString());
            U.Set(combat, "shotgunActionEndTime", Time.time - 1f);
            U.Call(combat, "UpdateShotgunAction");
            Assert.AreEqual("None", U.Get(combat, "shotgunAction").ToString());

            U.Set(combat, "shotgunRackPending", true);
            U.Set(combat, "shotgunRackStartTime", Time.time - 1f);
            U.Call(combat, "UpdateShotgunAction");
            Assert.IsFalse((bool)U.Get(combat, "shotgunRackPending"));
            Assert.AreEqual("RackAfterShot", U.Get(combat, "shotgunAction").ToString());

            U.Set(combat, "shotgunAction", Enum.Parse(actionType, "ReloadInsert"));
            U.Set(combat, "shotgunActionEndTime", Time.time - 1f);
            ((IDictionary)U.Get(combat, "ammoByWeapon"))[shotgun] = 2;
            U.Call(combat, "UpdateShotgunAction");
            Assert.AreEqual("ReloadThird", U.Get(combat, "shotgunAction").ToString(),
                "A full magazine advances directly to the closing phase.");

            U.Call(combat, "CancelReload");
            Assert.AreEqual("None", U.Get(combat, "shotgunAction").ToString());
            Assert.AreEqual(0f, U.Get(combat, "shotgunRackStartTime"));

            ((IDictionary)U.Get(combat, "ammoByWeapon"))[shotgun] = 0;
            U.Set(combat, "shotgunRackPending", true);
            U.Call(combat, "StartReload");
            Assert.AreEqual("None", U.Get(combat, "shotgunAction").ToString(),
                "A shotgun cannot start reloading while its shot is still racking.");
        }
        finally
        {
            UnityEngine.Object.DestroyImmediate(root);
            UnityEngine.Object.DestroyImmediate(rifle);
            UnityEngine.Object.DestroyImmediate(shotgun);
            UnityEngine.Object.DestroyImmediate(melee);
        }
    }

    [Test]
    public void CORE05_OfflineWeaponCombat_SpawnsConfiguredProjectileBursts()
    {
        Type combatType = U.GameType("ZimboWeaponCombat");
        Type projectileType = U.GameType("ZimboProjectile");
        Type weaponType = U.GameType("WeaponData");
        GameObject combatRoot = new GameObject("Projectile burst combat");
        combatRoot.SetActive(false);
        Component combat = combatRoot.AddComponent(combatType);
        GameObject prefabRoot = new GameObject("Coverage projectile prefab");
        prefabRoot.SetActive(false);
        SpriteRenderer renderer = prefabRoot.AddComponent<SpriteRenderer>();
        Component projectilePrefab = prefabRoot.AddComponent(projectileType);
        Texture2D texture = new Texture2D(2, 2);
        Sprite sprite = Sprite.Create(texture, new Rect(0, 0, 2, 2), Vector2.one * 0.5f);
        renderer.sprite = sprite;
        U.Set(projectilePrefab, "spriteRenderer", renderer);
        U.Set(projectilePrefab, "visualRoot", prefabRoot.transform);
        U.Set(projectilePrefab, "billboardToCamera", false);
        ScriptableObject weapon = ScriptableObject.CreateInstance(weaponType);
        U.Set(weapon, "projectilesPerShot", 3);
        U.Set(weapon, "spreadAngle", 16f);
        U.Set(weapon, "projectileRange", 24f);
        U.Set(weapon, "projectileDamage", 7f);
        var spawned = new List<GameObject>();

        try
        {
            U.Call(combat, "SpawnProjectiles", projectilePrefab, weapon,
                new Vector3(2f, 1f, 3f), Vector3.forward, 0, 4);
            CaptureSpawned();
            Assert.AreEqual(3, spawned.Count,
                "A burst creates one projectile per configured pellet.");
            foreach (GameObject instance in spawned)
            {
                Component projectile = instance.GetComponent(projectileType);
                Assert.IsTrue((bool)U.Get(projectile, "initialized"));
                Assert.AreEqual(7f, U.Get(projectile, "impactDamage"));
                Assert.AreEqual(24f, U.Get(projectile, "maxDistance"));
                Assert.AreEqual(1f, ((Vector3)U.Get(projectile, "moveDirection")).magnitude,
                    0.001f);
            }

            foreach (GameObject instance in spawned)
                UnityEngine.Object.DestroyImmediate(instance);
            spawned.Clear();

            U.Set(weapon, "projectilesPerShot", 0);
            U.Set(weapon, "spreadAngle", 0f);
            U.Set(weapon, "projectileRange", 0f);
            U.Call(combat, "SpawnProjectiles", projectilePrefab, weapon,
                Vector3.zero, Vector3.right, 0, 0);
            CaptureSpawned();
            Assert.AreEqual(1, spawned.Count,
                "Projectile count and range are clamped to valid minimums.");
            Assert.AreEqual(Vector3.right,
                U.Get(spawned[0].GetComponent(projectileType), "moveDirection"));
            Assert.AreEqual(0.1f,
                U.Get(spawned[0].GetComponent(projectileType), "maxDistance"));
        }
        finally
        {
            foreach (GameObject instance in spawned)
            {
                if (instance)
                    UnityEngine.Object.DestroyImmediate(instance);
            }
            UnityEngine.Object.DestroyImmediate(combatRoot);
            UnityEngine.Object.DestroyImmediate(prefabRoot);
            UnityEngine.Object.DestroyImmediate(weapon);
            UnityEngine.Object.DestroyImmediate(sprite);
            UnityEngine.Object.DestroyImmediate(texture);
        }

        void CaptureSpawned()
        {
            foreach (UnityEngine.Object item in Resources.FindObjectsOfTypeAll(projectileType))
            {
                Component component = item as Component;
                if (component && component.gameObject != prefabRoot &&
                    component.gameObject.scene.IsValid() &&
                    component.gameObject.name.Contains("(Clone)") &&
                    !spawned.Contains(component.gameObject))
                    spawned.Add(component.gameObject);
            }
        }
    }

    [Test]
    public void CORE05_OfflineWeaponCombat_MeleeHonorsRangeArcAndDeduplicatesTargets()
    {
        Type combatType = U.GameType("ZimboWeaponCombat");
        Type healthType = U.GameType("ZimboEnemyHealth");
        Type weaponType = U.GameType("WeaponData");
        GameObject combatRoot = new GameObject("Melee combat origin");
        combatRoot.transform.position = new Vector3(100f, 0f, 100f);
        combatRoot.SetActive(false);
        Component combat = combatRoot.AddComponent(combatType);
        ScriptableObject weapon = ScriptableObject.CreateInstance(weaponType);
        U.Set(weapon, "meleeRange", 3f);
        U.Set(weapon, "meleeDamage", 10f);
        var targets = new List<GameObject>();

        GameObject MakeTarget(string name, Vector3 position, bool hasHealth, bool addSecondCollider = false)
        {
            var target = new GameObject(name);
            target.transform.position = combatRoot.transform.position + position;
            target.AddComponent<CapsuleCollider>();
            if (addSecondCollider)
            {
                GameObject second = new GameObject("Additional hit collider");
                second.transform.SetParent(target.transform, false);
                second.transform.localPosition = Vector3.zero;
                second.AddComponent<SphereCollider>().radius = 0.4f;
            }
            if (hasHealth)
                target.AddComponent(healthType);
            targets.Add(target);
            return target;
        }

        GameObject front = MakeTarget("Front enemy", new Vector3(0f, 0f, 1f), true, true);
        Component frontHealth = front.GetComponent(healthType);
        GameObject side = MakeTarget("Inside arc enemy", new Vector3(1f, 0f, 1f), true);
        Component sideHealth = side.GetComponent(healthType);
        GameObject rear = MakeTarget("Outside arc enemy", new Vector3(0f, 0f, -1f), true);
        Component rearHealth = rear.GetComponent(healthType);
        GameObject far = MakeTarget("Out of range enemy", new Vector3(0f, 0f, 5f), true);
        Component farHealth = far.GetComponent(healthType);
        MakeTarget("Collider without health", new Vector3(-0.5f, 0f, 0.8f), false);

        try
        {
            Physics.SyncTransforms();
            U.Set(weapon, "meleeDamage", 0f);
            U.Call(combat, "PerformMeleeHit", weapon, Vector3.forward);
            Assert.AreEqual(100f, U.Get(frontHealth, "CurrentHealth"),
                "A zero-damage weapon must not apply melee damage.");

            U.Set(weapon, "meleeDamage", 10f);
            U.Call(combat, "PerformMeleeHit", weapon, Vector3.forward);
            Assert.AreEqual(90f, U.Get(frontHealth, "CurrentHealth"),
                "Multiple colliders belonging to one enemy must only deal one hit.");
            Assert.AreEqual(90f, U.Get(sideHealth, "CurrentHealth"));
            Assert.AreEqual(100f, U.Get(rearHealth, "CurrentHealth"),
                "Targets behind the melee arc must not be hit.");
            Assert.AreEqual(100f, U.Get(farHealth, "CurrentHealth"),
                "Targets outside melee range must not be hit.");

            U.Set(weapon, "meleeRange", -1f);
            U.Call(combat, "PerformMeleeHit", weapon, Vector3.forward);
            Assert.AreEqual(90f, U.Get(frontHealth, "CurrentHealth"));
        }
        finally
        {
            UnityEngine.Object.DestroyImmediate(combatRoot);
            UnityEngine.Object.DestroyImmediate(weapon);
            foreach (GameObject target in targets)
            {
                if (target)
                    UnityEngine.Object.DestroyImmediate(target);
            }
        }
    }

    [Test]
    public void CORE05_TilemapMeshCollider_CoversGeometryAndStableNamingHelpers()
    {
        Type type = U.GameType("TilemapToMeshCollider");
        var triangle = new List<Vector2>
        {
            Vector2.zero, Vector2.right, Vector2.up
        };
        var concave = new List<Vector2>
        {
            new Vector2(0, 0), new Vector2(2, 0), new Vector2(2, 2),
            new Vector2(1, 1), new Vector2(0, 2)
        };
        var clockwise = new List<Vector2>
        {
            Vector2.zero, Vector2.up, Vector2.right
        };

        Assert.IsNull(U.Call(type, "Triangulate", new List<Vector2>()));
        Assert.IsNull(U.Call(type, "Triangulate",
            new List<Vector2> { Vector2.zero, Vector2.right }));
        Assert.IsNull(U.Call(type, "Triangulate",
            new List<Vector2> { Vector2.zero, Vector2.right, Vector2.right * 2f }));

        var triangleIndices = U.Call(type, "Triangulate", triangle) as List<int>;
        Assert.IsNotNull(triangleIndices);
        Assert.AreEqual(3, triangleIndices.Count);
        Assert.AreEqual(9, ((List<int>)U.Call(type, "Triangulate", concave)).Count,
            "A simple concave five point shape should produce three triangles.");
        Assert.AreEqual(3, ((List<int>)U.Call(type, "Triangulate", clockwise)).Count,
            "Ear clipping must support either polygon winding.");

        Assert.AreEqual(1f, U.Call(type, "Cross", Vector2.right, Vector2.up));
        Assert.IsTrue((bool)U.Call(type, "PointInTriangle", new Vector2(0.2f, 0.2f),
            Vector2.zero, Vector2.right, Vector2.up));
        Assert.IsTrue((bool)U.Call(type, "PointInTriangle", Vector2.right,
            Vector2.zero, Vector2.right, Vector2.up),
            "Triangle edges count as contained points.");
        Assert.IsFalse((bool)U.Call(type, "PointInTriangle", new Vector2(2f, 2f),
            Vector2.zero, Vector2.right, Vector2.up));

        Assert.AreEqual("Tilemap", U.Call(type, "MakeSafeAssetName", (object)null));
        Assert.AreEqual("Tilemap", U.Call(type, "MakeSafeAssetName", string.Empty));
        Assert.AreEqual("Grass___Chunk-2", U.Call(type, "MakeSafeAssetName", "Grass / Chunk-2"));
        uint stable = (uint)U.Call(type, "StableHash", "Grass___Chunk-2");
        Assert.AreEqual(stable, U.Call(type, "StableHash", "Grass___Chunk-2"));
        Assert.AreNotEqual(stable, U.Call(type, "StableHash", "Grass___Chunk-3"));

        GameObject root = new GameObject("Tilemap root");
        GameObject first = new GameObject("First sibling");
        GameObject second = new GameObject("Second sibling");
        GameObject nested = new GameObject("Nested tilemap");
        first.transform.SetParent(root.transform);
        second.transform.SetParent(root.transform);
        nested.transform.SetParent(second.transform);
        try
        {
            Assert.AreEqual("root", U.Call(type, "GetRelativeHierarchyPath",
                root.transform, root.transform));
            Assert.AreEqual("1", U.Call(type, "GetRelativeHierarchyPath",
                second.transform, root.transform));
            Assert.AreEqual("1_0", U.Call(type, "GetRelativeHierarchyPath",
                nested.transform, root.transform));
        }
        finally
        {
            UnityEngine.Object.DestroyImmediate(root);
        }
    }

    [UnityTest]
    public IEnumerator CORE05_EnemyTestSpawner_ValidatesServerPrefabAndNavMeshBranches()
    {
        yield return U.LoadWorldTime();
        Type spawnerType = U.GameType("ZimboOnlineEnemyTestSpawner");
        Type networkType = U.GameType("Unity.Netcode.NetworkManager");
        Type networkObjectType = U.GameType("Unity.Netcode.NetworkObject");
        Type bridgeType = U.GameType("ZimboOnlineEnemyBridge");
        Component manager = U.Get(networkType, "Singleton") as Component;
        Assert.IsNotNull(manager);
        Assert.IsTrue((bool)U.Get(manager, "IsServer"));
        Assert.IsTrue((bool)U.Get(manager, "IsListening"));

        GameObject root = new GameObject("Test spawner coverage");
        root.SetActive(false);
        Component spawner = root.AddComponent(spawnerType);
        GameObject incompleteRoot = new GameObject("Incomplete enemy prefab");
        incompleteRoot.SetActive(false);
        Component incompletePrefab = incompleteRoot.AddComponent(networkObjectType);
        GameObject completeRoot = new GameObject("Complete enemy prefab");
        completeRoot.SetActive(false);
        Component completePrefab = completeRoot.AddComponent(networkObjectType);
        completeRoot.AddComponent(bridgeType);
        GameObject spawnPointRoot = new GameObject("Test spawn point");
        spawnPointRoot.transform.position = new Vector3(100000f, 0f, 100000f);
        GameObject validSpawnPointRoot = new GameObject("Valid test spawn point");
        GameObject navMeshFloor = null;
        UnityEngine.AI.NavMeshDataInstance navMeshInstance = default;
        GameObject retainedRoot = new GameObject("Unspawned reference cleanup");
        Component retainedNetworkObject = retainedRoot.AddComponent(networkObjectType);

        try
        {
            U.Set(spawner, "navMeshSearchRadius", -3f);
            U.Call(spawner, "OnValidate");
            Assert.AreEqual(0.1f, U.Get(spawner, "navMeshSearchRadius"));

            U.Set(spawner, "networkManager", null);
            U.Call(spawner, "Awake");
            Assert.AreSame(manager, U.Get(spawner, "networkManager"));
            U.Call(spawner, "OnEnable");
            Assert.AreSame(manager, U.Get(spawner, "subscribedManager"));
            U.Call(spawner, "SubscribeEvents");
            LogAssert.Expect(LogType.Error,
                new System.Text.RegularExpressions.Regex("Chưa gán Enemy Prefab"));
            U.Call(spawner, "Start");
            U.Call(spawner, "OnDisable");
            Assert.IsNull(U.Get(spawner, "subscribedManager"));

            U.Set(spawner, "networkManager", manager);
            U.Set(spawner, "networkManager", null);
            U.Call(spawner, "SpawnEnemyOnServer");
            U.Set(spawner, "networkManager", manager);
            LogAssert.Expect(LogType.Error,
                new System.Text.RegularExpressions.Regex("Chưa gán Enemy Prefab"));
            U.Call(spawner, "OnServerStarted");

            U.Set(spawner, "enemyPrefab", incompletePrefab);
            LogAssert.Expect(LogType.Error,
                new System.Text.RegularExpressions.Regex("Prefab thiếu ZimboOnlineEnemyBridge"));
            U.Call(spawner, "SpawnEnemyOnServer");

            U.Set(spawner, "enemyPrefab", completePrefab);
            U.Set(spawner, "spawnPoint", spawnPointRoot.transform);
            LogAssert.Expect(LogType.Error,
                new System.Text.RegularExpressions.Regex("Không tìm thấy NavMesh gần vị trí Spawn"));
            U.Call(spawner, "SpawnEnemyOnServer");

            U.Set(spawner, "spawnPoint", null);
            root.transform.position = new Vector3(-100000f, 0f, -100000f);
            LogAssert.Expect(LogType.Error,
                new System.Text.RegularExpressions.Regex("Không tìm thấy NavMesh gần vị trí Spawn"));
            U.Call(spawner, "SpawnEnemyOnServer");

            Type assetDatabaseType = U.GameType("UnityEditor.AssetDatabase");
            MethodInfo loadAsset = assetDatabaseType.GetMethods(BindingFlags.Public | BindingFlags.Static)
                .First(method => method.Name == "LoadAssetAtPath" &&
                                 method.IsGenericMethodDefinition &&
                                 method.GetParameters().Length == 1);
            GameObject enemyPrefab = loadAsset.MakeGenericMethod(typeof(GameObject))
                .Invoke(null, new object[] {
                    "Assets/_Project/Prefabs/Enemies/PF_ZimboSmall_Online.prefab"
                }) as GameObject;
            Assert.IsNotNull(enemyPrefab);
            Component enemyNetworkPrefab = enemyPrefab.GetComponent(networkObjectType);
            Assert.IsNotNull(enemyNetworkPrefab);
            UnityEngine.AI.NavMeshAgent prefabAgent =
                enemyPrefab.GetComponent<UnityEngine.AI.NavMeshAgent>();
            Assert.IsNotNull(prefabAgent);
            Vector3 validPosition = new Vector3(30000f, 0f, 30000f);
            navMeshFloor = GameObject.CreatePrimitive(PrimitiveType.Plane);
            navMeshFloor.name = "Test spawner NavMesh floor";
            navMeshFloor.transform.position = validPosition - Vector3.up * 0.1f;
            navMeshFloor.transform.localScale = Vector3.one * 10f;
            var source = new UnityEngine.AI.NavMeshBuildSource
            {
                shape = UnityEngine.AI.NavMeshBuildSourceShape.Mesh,
                sourceObject = navMeshFloor.GetComponent<MeshFilter>().sharedMesh,
                transform = navMeshFloor.transform.localToWorldMatrix,
                area = 0
            };
            var settings = UnityEngine.AI.NavMesh.GetSettingsByID(prefabAgent.agentTypeID);
            var bounds = new Bounds(validPosition, new Vector3(100f, 10f, 100f));
            UnityEngine.AI.NavMeshData navMeshData =
                UnityEngine.AI.NavMeshBuilder.BuildNavMeshData(
                    settings,
                    new List<UnityEngine.AI.NavMeshBuildSource> { source },
                    bounds,
                    Vector3.zero,
                    Quaternion.identity);
            Assert.IsNotNull(navMeshData);
            navMeshInstance = UnityEngine.AI.NavMesh.AddNavMeshData(navMeshData);
            validSpawnPointRoot.transform.position = validPosition;
            U.Set(spawner, "enemyPrefab", enemyNetworkPrefab);
            U.Set(spawner, "spawnPoint", validSpawnPointRoot.transform);
            U.Set(spawner, "navMeshSearchRadius", 3f);
            U.Set(spawner, "logSpawn", true);
            LogAssert.Expect(LogType.Log,
                new System.Text.RegularExpressions.Regex("\\[Zimbo Online Spawner\\] Spawn .* \\| NetworkId="));
            U.Call(spawner, "SpawnEnemyOnServer");
            Component spawned = U.Get(spawner, "spawnedEnemy") as Component;
            Assert.IsNotNull(spawned);
            Assert.IsTrue((bool)U.Get(spawned, "IsSpawned"),
                "The host should spawn the configured enemy on a valid NavMesh point.");
            U.Call(spawner, "OnServerStarted");
            Assert.AreSame(spawned, U.Get(spawner, "spawnedEnemy"),
                "Server-start callbacks must not duplicate a live enemy.");
            U.Call(spawned, "Despawn", true);
            U.Set(spawner, "spawnedEnemy", null);

            U.Set(spawner, "spawnedEnemy", retainedNetworkObject);
            U.Call(spawner, "SpawnEnemyOnServer");
            Assert.AreSame(retainedNetworkObject, U.Get(spawner, "spawnedEnemy"),
                "One spawner must not duplicate an existing enemy reference.");
            U.Call(spawner, "OnServerStopped", false);
            Assert.IsNull(U.Get(spawner, "spawnedEnemy"));
            yield return null;
            Assert.IsTrue(retainedRoot == null,
                "An unspawned NetworkObject reference should be cleaned up on server stop.");
        }
        finally
        {
            Component liveSpawn = U.Get(spawner, "spawnedEnemy") as Component;
            if (liveSpawn && (bool)U.Get(liveSpawn, "IsSpawned"))
                U.Call(liveSpawn, "Despawn", true);
            if (navMeshInstance.valid)
                navMeshInstance.Remove();
            if (root)
                UnityEngine.Object.DestroyImmediate(root);
            if (incompleteRoot)
                UnityEngine.Object.DestroyImmediate(incompleteRoot);
            if (completeRoot)
                UnityEngine.Object.DestroyImmediate(completeRoot);
            if (spawnPointRoot)
                UnityEngine.Object.DestroyImmediate(spawnPointRoot);
            if (validSpawnPointRoot)
                UnityEngine.Object.DestroyImmediate(validSpawnPointRoot);
            if (navMeshFloor)
                UnityEngine.Object.DestroyImmediate(navMeshFloor);
            if (retainedRoot)
                UnityEngine.Object.DestroyImmediate(retainedRoot);
        }
    }

    [Test]
    public void CORE05_SupplyDrop_CoversWeightedPoolCompassAndDropPointValidation()
    {
        Type type = U.GameType("ZimboSupplyDropEvent");
        Vector3[] directions =
        {
            Vector3.forward,
            new Vector3(1f, 0f, 1f),
            Vector3.right,
            new Vector3(1f, 0f, -1f),
            Vector3.back,
            new Vector3(-1f, 0f, -1f),
            Vector3.left,
            new Vector3(-1f, 0f, 1f)
        };
        string[] names =
        {
            "north", "north-east", "east", "south-east",
            "south", "south-west", "west", "north-west"
        };
        for (int i = 0; i < directions.Length; i++)
            Assert.AreEqual(names[i], U.Call(type, "Compass", directions[i]));

        UnityEngine.Random.State previousRandomState = UnityEngine.Random.state;
        var selectedIds = new HashSet<string>();
        try
        {
            UnityEngine.Random.InitState(860521);
            for (int i = 0; i < 1000; i++)
            {
                object entry = U.Call(type, "PickEntry");
                string id = (string)U.Get(entry, "Item1");
                int min = (int)U.Get(entry, "Item2");
                int max = (int)U.Get(entry, "Item3");
                int weight = (int)U.Get(entry, "Item4");
                Assert.IsNotEmpty(id);
                Assert.Greater(min, 0);
                Assert.GreaterOrEqual(max, min);
                Assert.Greater(weight, 0);
                selectedIds.Add(id);
            }
            Assert.AreEqual(8, selectedIds.Count,
                "A fixed deterministic sample must reach every weighted supply item.");
        }
        finally
        {
            UnityEngine.Random.state = previousRandomState;
        }

        Vector3 emptyOrigin = new Vector3(30000f, 100f, 30000f);
        object[] args = { emptyOrigin, Vector3.zero };
        Assert.IsFalse((bool)U.Call(type, "TryFindDropPoint", args),
            "No ground collider must reject all drop point probes.");

        var floors = new List<GameObject>();
        GameObject MakePlane(string name, Vector3 position, Quaternion rotation)
        {
            GameObject floor = GameObject.CreatePrimitive(PrimitiveType.Plane);
            floor.name = name;
            floor.transform.position = position;
            floor.transform.rotation = rotation;
            floor.transform.localScale = Vector3.one * 10f;
            floors.Add(floor);
            return floor;
        }

        try
        {
            Vector3 flatOrigin = new Vector3(32000f, 0f, 32000f);
            MakePlane("Supply drop flat ground", flatOrigin, Quaternion.identity);
            Physics.SyncTransforms();
            args = new object[] { flatOrigin, Vector3.zero };
            Assert.IsTrue((bool)U.Call(type, "TryFindDropPoint", args));
            Vector3 point = (Vector3)args[1];
            float distance = Vector2.Distance(
                new Vector2(flatOrigin.x, flatOrigin.z),
                new Vector2(point.x, point.z));
            Assert.That(distance, Is.InRange(14f, 22f));
            Assert.AreEqual(flatOrigin.y, point.y, 0.01f);

            floors[0].GetComponent<Collider>().enabled = false;
            Vector3 steepOrigin = new Vector3(34000f, 0f, 34000f);
            MakePlane("Supply drop steep slope", steepOrigin,
                Quaternion.Euler(0f, 0f, 45f));
            Physics.SyncTransforms();
            args = new object[] { steepOrigin, Vector3.zero };
            Assert.IsFalse((bool)U.Call(type, "TryFindDropPoint", args),
                "A slope with a normal below the 0.8 threshold is unsafe.");

            floors[1].GetComponent<Collider>().enabled = false;
            Vector3 highOrigin = new Vector3(36000f, 0f, 36000f);
            MakePlane("Supply drop high platform", highOrigin + Vector3.up * 5f,
                Quaternion.identity);
            Physics.SyncTransforms();
            args = new object[] { highOrigin, Vector3.zero };
            Assert.IsFalse((bool)U.Call(type, "TryFindDropPoint", args),
                "A platform more than 1.5 units above the survivor is rejected.");
        }
        finally
        {
            foreach (GameObject floor in floors)
            {
                if (floor)
                    UnityEngine.Object.DestroyImmediate(floor);
            }
        }

        Type storeType = U.GameType("ZimboOnlineWorldItemStore");
        PropertyInfo storeInstance = storeType.GetProperty("Instance");
        object previousStore = U.Get(storeType, "Instance");
        GameObject eventRoot = new GameObject("Supply drop early return coverage");
        eventRoot.SetActive(false);
        Component supplyEvent = eventRoot.AddComponent(type);
        GameObject bootstrapRoot = new GameObject("Supply drop bootstrap duplicate guard");
        bootstrapRoot.AddComponent(type);
        try
        {
            storeInstance.GetSetMethod(true).Invoke(null, new object[] { null });
            U.Call(supplyEvent, "TryDrop");
            U.Set(supplyEvent, "nextDropAt", 100f);
            U.Call(supplyEvent, "Update");
            Assert.AreEqual(-1f, U.Get(supplyEvent, "nextDropAt"),
                "Offline/menu time must clear an outdated host timer.");
            U.Call(type, "Bootstrap");
        }
        finally
        {
            storeInstance.GetSetMethod(true).Invoke(null, new[] { previousStore });
            UnityEngine.Object.DestroyImmediate(eventRoot);
            UnityEngine.Object.DestroyImmediate(bootstrapRoot);
        }
    }

    [UnityTest]
    public IEnumerator CORE05_SupplyDrop_SchedulesOnlyForAnActiveHost()
    {
        yield return U.LoadWorldTime();
        Type eventType = U.GameType("ZimboSupplyDropEvent");
        Type storeType = U.GameType("ZimboOnlineWorldItemStore");
        Component supplyEvent = UnityEngine.Object.FindFirstObjectByType(eventType) as Component;
        bool created = !supplyEvent;
        if (!supplyEvent)
        {
            GameObject root = new GameObject("Supply drop schedule coverage");
            root.SetActive(false);
            supplyEvent = root.AddComponent(eventType);
        }

        PropertyInfo storeInstance = storeType.GetProperty("Instance");
        object previousStore = U.Get(storeType, "Instance");
        float previousDropAt = (float)U.Get(supplyEvent, "nextDropAt");
        try
        {
            storeInstance.GetSetMethod(true).Invoke(null, new object[] { null });
            U.Set(supplyEvent, "nextDropAt", -1f);
            U.Call(supplyEvent, "Update");
            float firstDrop = (float)U.Get(supplyEvent, "nextDropAt");
            Assert.That(firstDrop, Is.GreaterThanOrEqualTo(Time.unscaledTime + 359f),
                "The first drop should wait six real-time minutes after Host starts.");

            U.Call(supplyEvent, "Update");
            Assert.AreEqual(firstDrop, U.Get(supplyEvent, "nextDropAt"),
                "The scheduled event should wait until its timer expires.");

            U.Set(supplyEvent, "nextDropAt", Time.unscaledTime - 1f);
            U.Call(supplyEvent, "Update");
            float followingDrop = (float)U.Get(supplyEvent, "nextDropAt");
            Assert.That(followingDrop, Is.InRange(
                Time.unscaledTime + 719f, Time.unscaledTime + 1021f),
                "After a scheduled attempt, the next interval is randomized from 12 to 17 minutes.");
        }
        finally
        {
            storeInstance.GetSetMethod(true).Invoke(null, new[] { previousStore });
            U.Set(supplyEvent, "nextDropAt", previousDropAt);
            if (created && supplyEvent)
                UnityEngine.Object.DestroyImmediate(supplyEvent.gameObject);
        }
    }

    [UnityTest]
    public IEnumerator CORE05_SupplyDrop_DoesNotDropWithoutPlayersOrSafeGround()
    {
        yield return U.LoadWorldTime();
        Type eventType = U.GameType("ZimboSupplyDropEvent");
        Type storeType = U.GameType("ZimboOnlineWorldItemStore");
        Type itemType = U.GameType("ZimboWorldItem");
        Type registryType = U.GameType("ZimboOnlinePlayerRegistry");
        Component supplyEvent = UnityEngine.Object.FindFirstObjectByType(eventType) as Component;
        if (!supplyEvent)
        {
            GameObject eventRoot = new GameObject("Supply drop no-target coverage");
            eventRoot.SetActive(false);
            supplyEvent = eventRoot.AddComponent(eventType);
        }

        Type assetDatabaseType = U.GameType("UnityEditor.AssetDatabase");
        MethodInfo loadAsset = assetDatabaseType.GetMethods(BindingFlags.Public | BindingFlags.Static)
            .First(method => method.Name == "LoadAssetAtPath" && method.IsGenericMethodDefinition &&
                             method.GetParameters().Length == 1);
        GameObject prefab = loadAsset.MakeGenericMethod(typeof(GameObject))
            .Invoke(null, new object[] {
                "Assets/_Project/Prefabs/Items/ZimboWorldItem.prefab"
            }) as GameObject;
        Assert.IsNotNull(prefab);
        Component itemPrefab = prefab.GetComponent(itemType);
        Assert.IsNotNull(itemPrefab);

        GameObject fakeStoreRoot = new GameObject("Supply drop store stub");
        fakeStoreRoot.SetActive(false);
        Component fakeStore = fakeStoreRoot.AddComponent(storeType);
        U.Set(fakeStore, "worldItemPrefab", itemPrefab);
        PropertyInfo storeInstance = storeType.GetProperty("Instance");
        object previousStore = U.Get(storeType, "Instance");
        IList players = U.Get(registryType, "serverPlayers") as IList;
        object[] previousPlayers = players.Cast<object>().ToArray();
        GameObject player = U.LocalPlayerGameObject();
        Vector3 originalPosition = player.transform.position;

        try
        {
            storeInstance.GetSetMethod(true).Invoke(null, new[] { fakeStore });
            players.Clear();
            U.Call(supplyEvent, "TryDrop");

            foreach (object entry in previousPlayers)
                players.Add(entry);
            player.transform.position = new Vector3(50000f, 0f, 50000f);
            Physics.SyncTransforms();
            U.Call(supplyEvent, "TryDrop");
        }
        finally
        {
            players.Clear();
            foreach (object entry in previousPlayers)
                players.Add(entry);
            player.transform.position = originalPosition;
            Physics.SyncTransforms();
            storeInstance.GetSetMethod(true).Invoke(null, new[] { previousStore });
            UnityEngine.Object.DestroyImmediate(fakeStoreRoot);
            if (supplyEvent && supplyEvent.gameObject.name == "Supply drop no-target coverage")
                UnityEngine.Object.DestroyImmediate(supplyEvent.gameObject);
        }
    }

    [Test]
    public void CORE05_VendingStore_RestoresCardPricingAndRoundTripsWorldState()
    {
        Type storeType = U.GameType("ZimboOnlineVendingStore");
        Type savedMachineType = U.GameType("ZimboOnlineVendingStore+SavedMachine");
        Type documentType = U.GameType("ZimboOnlineVendingStore+VendingDocument");
        Type slotType = U.GameType("ZimboVendingSlot");
        GameObject root = new GameObject("Vending save coverage");
        root.SetActive(false);
        Component store = root.AddComponent(storeType);
        const string saved = "{\"version\":1,\"nextId\":3,\"spawnTimer\":9999,\"machines\":[{\"id\":7,\"position\":{\"x\":12,\"y\":0,\"z\":-5},\"rotation\":7,\"style\":5,\"slots\":[{\"itemId\":\"card:damage\",\"amount\":1,\"price\":3500,\"stock\":1},{\"itemId\":\"material.wood\",\"amount\":2,\"price\":60,\"stock\":0}]}]}";

        try
        {
            Assert.AreEqual(1000, U.Get(storeType, "UpgradePrice"));
            Assert.Throws<ArgumentException>(() => U.Call(store, "ApplyWorldState", "null"));
            Assert.Throws<InvalidOperationException>(() => U.Call(store, "ApplyWorldState",
                "{\"version\":2,\"machines\":[]}"));
            U.Call(store, "ApplyWorldState", "{\"version\":1,\"machines\":null}");
            Assert.AreEqual(0, (U.Get(store, "machines") as IDictionary).Count,
                "Unity normalizes a null serialized machine list to an empty list.");

            U.Call(store, "ApplyWorldState", saved);
            IDictionary machines = U.Get(store, "machines") as IDictionary;
            Assert.AreEqual(1, machines.Count);
            Assert.AreEqual(8, U.Get(store, "nextId"),
                "The next ID advances beyond every restored machine ID.");
            Assert.AreEqual(150f, U.Get(store, "spawnTimer"),
                "Saved spawn timers are clamped to the configured spawn interval.");

            object live = machines[7];
            object data = U.Get(live, "data");
            IList slots = U.Get(data, "slots") as IList;
            Assert.AreEqual(1000, U.Get(slots[0], "price"),
                "Legacy saved card prices migrate to the current price.");
            Assert.AreEqual(60, U.Get(slots[1], "price"),
                "Ordinary item prices are preserved.");

            object originalView = U.Get(live, "view");
            object replacement = Activator.CreateInstance(savedMachineType, true);
            U.Set(replacement, "id", 7);
            U.Set(replacement, "position", new Vector3(20f, 0f, 30f));
            U.Set(replacement, "rotation", 2);
            U.Set(replacement, "style", 1);
            IList replacementSlots = U.Get(replacement, "slots") as IList;
            object replacementSlot = Activator.CreateInstance(slotType);
            U.Set(replacementSlot, "itemId", "material.cloth");
            U.Set(replacementSlot, "amount", 4);
            U.Set(replacementSlot, "price", 10);
            U.Set(replacementSlot, "stock", 3);
            replacementSlots.Add(replacementSlot);
            U.Call(store, "Upsert", replacement);
            Assert.AreSame(originalView, U.Get(machines[7], "view"),
                "Updating a machine record should reuse its existing view.");
            Assert.AreEqual(new Vector3(20f, 0f, 30f),
                U.Get(U.Get(machines[7], "data"), "position"));

            FastBufferWriter writer = new FastBufferWriter(512, Allocator.Temp, -1);
            FastBufferReader reader = default;
            bool readerCreated = false;
            try
            {
                U.Call(storeType, "Write", writer, U.Get(machines[7], "data"));
                reader = new FastBufferReader(writer, Allocator.Temp);
                readerCreated = true;
                object decoded = U.Call(storeType, "Read", reader);
                Assert.AreEqual(7, U.Get(decoded, "id"));
                Assert.AreEqual(new Vector3(20f, 0f, 30f), U.Get(decoded, "position"));
                Assert.AreEqual(2, U.Get(decoded, "rotation"));
                Assert.AreEqual(1, (U.Get(decoded, "slots") as IList).Count);
            }
            finally
            {
                if (readerCreated)
                    reader.Dispose();
                writer.Dispose();
            }

            string capturedJson = (string)U.Call(store, "CaptureWorldState");
            object document = JsonUtility.FromJson(capturedJson, documentType);
            Assert.AreEqual(8, U.Get(document, "nextId"));
            Assert.AreEqual(150f, U.Get(document, "spawnTimer"));
            IList capturedMachines = U.Get(document, "machines") as IList;
            Assert.AreEqual(1, capturedMachines.Count);
            Assert.AreEqual(7, U.Get(capturedMachines[0], "id"));

            U.Call(store, "InitializeForNewWorld");
            Assert.AreEqual(0, machines.Count);
            Assert.AreEqual(1, U.Get(store, "nextId"));
            Assert.AreEqual(75f, U.Get(store, "spawnTimer"));
        }
        finally
        {
            UnityEngine.Object.DestroyImmediate(root);
        }
    }

    [UnityTest]
    public IEnumerator CORE05_VendingStore_AppliesServerDamageAndHitFeedback()
    {
        yield return U.LoadWorldTime();
        Type storeType = U.GameType("ZimboOnlineVendingStore");
        Type machineType = U.GameType("ZimboVendingMachine");
        Component store = U.Get(storeType, "Instance") as Component;
        Assert.IsNotNull(store);
        string originalState = (string)U.Call(store, "CaptureWorldState");
        object originalMachineHealth = U.Get(store, "machineHealth");
        object originalStoreReference = U.Get(U.GameType("ZimboOnlineWorldItemStore"), "Instance");
        const int id = 987654;
        string testState = "{\"version\":1,\"nextId\":1,\"spawnTimer\":100,\"machines\":[{\"id\":" +
            id + ",\"position\":{\"x\":0,\"y\":0,\"z\":0},\"rotation\":0,\"style\":0,\"slots\":[{" +
            "\"itemId\":\"material.wood\",\"amount\":1,\"price\":1,\"stock\":2}]}]}";
        GameObject unregisteredRoot = new GameObject("Unregistered vending machine");
        Component unregistered = unregisteredRoot.AddComponent(machineType);
        PropertyInfo itemStoreInstance = U.GameType("ZimboOnlineWorldItemStore").GetProperty("Instance");

        try
        {
            itemStoreInstance.GetSetMethod(true).Invoke(null, new object[] { null });
            U.Set(store, "machineHealth", 100f);
            U.Call(store, "ApplyWorldState", testState);
            IDictionary machines = U.Get(store, "machines") as IDictionary;
            IDictionary damage = U.Get(store, "machineDamage") as IDictionary;
            Component view = U.Get(machines[id], "view") as Component;
            Assert.IsNotNull(view);

            U.Call(store, "DamageMachineServer", (object)null, 25f);
            U.Call(store, "DamageMachineServer", unregistered, 25f);
            U.Call(store, "DamageMachineServer", view, 0f);
            Assert.IsFalse(damage.Contains(id),
                "Invalid targets and nonpositive hits must not change machine health.");

            U.Call(store, "DamageMachineServer", view, 40f);
            Assert.AreEqual(40f, damage[id]);
            Assert.Greater((float)U.Get(view, "hitFeedbackTimer"), 0f,
                "A valid server hit should trigger the vending machine hit animation.");

            U.Call(store, "DamageMachineServer", view, 59f);
            Assert.AreEqual(99f, damage[id]);
            Assert.IsTrue(machines.Contains(id),
                "A machine remains until accumulated damage reaches its health.");
        }
        finally
        {
            U.Set(store, "machineHealth", originalMachineHealth);
            IDictionary damage = U.Get(store, "machineDamage") as IDictionary;
            damage.Remove(id);
            U.Call(store, "ApplyWorldState", originalState);
            itemStoreInstance.GetSetMethod(true).Invoke(null, new[] { originalStoreReference });
            UnityEngine.Object.DestroyImmediate(unregisteredRoot);
        }
    }

    [UnityTest]
    public IEnumerator CORE05_VendingStore_ValidatesBuyAndDismantleTransactions()
    {
        yield return U.LoadWorldTime();
        Type storeType = U.GameType("ZimboOnlineVendingStore");
        Type inventoryType = U.GameType("ZimboOnlineInventory");
        Type survivalType = U.GameType("ZimboOnlinePlayerSurvival");
        Component store = U.Get(storeType, "Instance") as Component;
        GameObject player = U.LocalPlayerGameObject();
        Component inventory = player.GetComponent(inventoryType);
        Component survival = player.GetComponent(survivalType);
        Assert.IsNotNull(store);
        Assert.IsNotNull(inventory);
        Assert.IsNotNull(survival);
        for (int frame = 0; frame < 120 && !(bool)U.Get(inventory, "IsPersistenceReady"); frame++)
            yield return null;
        Assert.IsTrue((bool)U.Get(inventory, "IsPersistenceReady"));

        string originalState = (string)U.Call(store, "CaptureWorldState");
        Vector3 originalPosition = player.transform.position;
        NetworkVariable<int> money = U.Get(survival, "syncedMoney") as NetworkVariable<int>;
        Assert.IsNotNull(money);
        int originalMoney = money.Value;
        int originalWood = (int)U.Call(inventory, "CountItem", "material.wood");
        object originalItemStore = U.Get(U.GameType("ZimboOnlineWorldItemStore"), "Instance");
        PropertyInfo itemStoreInstance = U.GameType("ZimboOnlineWorldItemStore").GetProperty("Instance");
        const int id = 987655;
        string testState = "{\"version\":1,\"nextId\":1,\"spawnTimer\":100,\"machines\":[{\"id\":" +
            id + ",\"position\":{\"x\":" + originalPosition.x + ",\"y\":" + originalPosition.y +
            ",\"z\":" + originalPosition.z + "},\"rotation\":0,\"style\":0,\"slots\":[{" +
            "\"itemId\":\"material.wood\",\"amount\":1,\"price\":1,\"stock\":2}]}]}";

        try
        {
            itemStoreInstance.GetSetMethod(true).Invoke(null, new object[] { null });
            U.Call(store, "ApplyWorldState", testState);
            IDictionary machines = U.Get(store, "machines") as IDictionary;
            object live = machines[id];
            object data = U.Get(live, "data");
            IList slots = U.Get(data, "slots") as IList;
            ulong clientId = 0UL;

            U.Call(store, "HandleDismantle", clientId, id);
            Assert.AreEqual(2, U.Get(slots[0], "stock"),
                "Machines with remaining stock cannot be dismantled.");

            money.Value = 0;
            U.Call(store, "HandleBuy", clientId, id, 0);
            Assert.AreEqual(2, U.Get(slots[0], "stock"),
                "An unaffordable purchase must not consume stock.");
            Assert.AreEqual(originalWood, U.Call(inventory, "CountItem", "material.wood"));

            money.Value = originalMoney + 100;
            U.Call(store, "HandleBuy", clientId, id, 0);
            Assert.AreEqual(1, U.Get(slots[0], "stock"));
            Assert.AreEqual(originalWood + 1,
                U.Call(inventory, "CountItem", "material.wood"));
            Assert.AreEqual(originalMoney + 99, money.Value);

            player.transform.position = originalPosition + Vector3.right * 100f;
            U.Call(store, "HandleBuy", clientId, id, 0);
            Assert.AreEqual(1, U.Get(slots[0], "stock"),
                "Out-of-range buyers must not consume stock.");
            player.transform.position = originalPosition;

            U.Call(store, "HandleBuy", clientId, id, 0);
            Assert.AreEqual(0, U.Get(slots[0], "stock"));
            U.Call(store, "HandleBuy", clientId, id, 0);
            Assert.IsTrue(machines.Contains(id),
                "A sold-out machine remains until the player dismantles it.");
            U.Call(store, "HandleDismantle", clientId, id);
            Assert.IsFalse(machines.Contains(id));
        }
        finally
        {
            int addedWood = (int)U.Call(inventory, "CountItem", "material.wood") - originalWood;
            if (addedWood > 0)
                U.Call(inventory, "TryRemoveItemServer", "material.wood", addedWood);
            money.Value = originalMoney;
            player.transform.position = originalPosition;
            U.Call(store, "ApplyWorldState", originalState);
            itemStoreInstance.GetSetMethod(true).Invoke(null, new[] { originalItemStore });
        }
    }

}


