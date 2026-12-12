#if UNITY_EDITOR
using System;
using System.Reflection;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.Tilemaps;
using U = ZimboAutoTestUtil;
using System.Text.RegularExpressions;

public sealed class ZimboCoverageOnlyMarker : MonoBehaviour { }
public sealed class ZimboCoverageAbsentMarker : MonoBehaviour { }

public sealed class ZimboEditorCoverageTests
{
    [Test]
    public void InventoryUI_DoesNotCreateForNullOrUnspawnedInventory()
    {
        Type uiType = U.GameType("ZimboOnlineInventoryUI");
        Type inventoryType = U.GameType("ZimboOnlineInventory");
        GameObject root = new GameObject("Unspawned inventory coverage");
        root.SetActive(false);
        try
        {
            Component inventory = root.AddComponent(inventoryType);
            Assert.IsNull(U.Call(uiType, "Create", (object)null));
            Assert.IsNull(U.Call(uiType, "Create", inventory),
                "An unspawned inventory must not create a runtime UI.");
        }
        finally
        {
            UnityEngine.Object.DestroyImmediate(root);
        }
    }

    [Test]
    public void WorldTime_RejectsInvalidClockConfiguration()
    {
        Type timeType = U.GameType("ZimboWorldTime");
        GameObject root = new GameObject("World time configuration coverage");
        root.SetActive(false);
        try
        {
            Component clock = root.AddComponent(timeType);
            U.Set(clock, "realMinutesPerWorldDay", float.NaN);
            LogAssert.Expect(LogType.Error,
                "[Zimbo Time] Real Minutes Per World Day phải là số dương hữu hạn.");
            Assert.IsFalse((bool)U.Call(clock, "ValidateConfiguration"));

            U.Set(clock, "realMinutesPerWorldDay", 15f);
            U.Set(clock, "dayStartHour", 19);
            U.Set(clock, "nightStartHour", 19);
            LogAssert.Expect(LogType.Error, "[Zimbo Time] Giờ sáng/tối không hợp lệ.");
            Assert.IsFalse((bool)U.Call(clock, "ValidateConfiguration"));

            U.Set(clock, "dayStartHour", 5);
            U.Set(clock, "nightStartHour", 19);
            Assert.IsTrue((bool)U.Call(clock, "ValidateConfiguration"));
        }
        finally
        {
            UnityEngine.Object.DestroyImmediate(root);
        }
    }

    [Test]
    public void WorldTime_DisablesDuplicateClockWithoutReplacingSingleton()
    {
        Type timeType = U.GameType("ZimboWorldTime");
        PropertyInfo instance = timeType.GetProperty("Instance");
        MethodInfo setInstance = instance.GetSetMethod(true);
        object original = instance.GetValue(null);
        GameObject firstRoot = new GameObject("Primary World time");
        GameObject duplicateRoot = new GameObject("Duplicate World time");
        firstRoot.SetActive(false);
        duplicateRoot.SetActive(false);
        try
        {
            Component first = firstRoot.AddComponent(timeType);
            Component duplicate = duplicateRoot.AddComponent(timeType);
            setInstance.Invoke(null, new[] { (object)first });
            LogAssert.Expect(LogType.Error, "[Zimbo Time] Đồng hồ World bị trùng.");
            U.Call(duplicate, "OnEnable");
            Assert.IsFalse(((Behaviour)duplicate).enabled,
                "Duplicate clock disables itself and leaves the primary instance intact.");
            Assert.AreSame(first, instance.GetValue(null));
        }
        finally
        {
            setInstance.Invoke(null, new[] { original });
            UnityEngine.Object.DestroyImmediate(firstRoot);
            UnityEngine.Object.DestroyImmediate(duplicateRoot);
        }
    }

    [Test]
    public void WorldTime_EditorDayAdvanceDoesNotChangeEditModeClock()
    {
        GameObject root = new GameObject("World time Editor advance coverage");
        root.SetActive(false);
        try
        {
            Component clock = root.AddComponent(U.GameType("ZimboWorldTime"));
            DateTime before = new DateTime(2050, 1, 1, 6, 0, 0);
            U.Set(clock, "currentTime", before);
            U.Set(clock, "initialized", true);
            U.Call(clock, "EditorAdvanceOneDay");
            Assert.AreEqual(before, U.Get(clock, "currentTime"),
                "The Editor-only day shortcut is inert outside Play Mode.");
        }
        finally
        {
            UnityEngine.Object.DestroyImmediate(root);
        }
    }

    [Test]
    public void MainMenuBuilder_CreatesAllMenuScreensAndControls()
    {
        GameObject root = new GameObject("Coverage Main Menu", typeof(RectTransform));
        root.SetActive(false);
        ScriptableObject style = ScriptableObject.CreateInstance(
            U.GameType("ZimboGameMenuStyle"));
        try
        {
            object builder = Activator.CreateInstance(
                U.GameType("ZimboMenuUIBuilder"), new object[] { style });
            Component menu = root.AddComponent(U.GameType("ZimboMainMenu"));
            U.Call(menu, "Build", builder, "Coverage Game");

            foreach (string field in new[]
                     {
                         "titleScreen", "worldsScreen", "multiplayerScreen",
                         "settingsScreen", "loadingScreen", "controlsPanel", "dialog"
                     })
                Assert.IsNotNull(U.Get(menu, field), "Build must create " + field + ".");

            Assert.IsTrue(((GameObject)U.Get(menu, "titleScreen")).activeSelf);
            Assert.IsFalse(((GameObject)U.Get(menu, "worldsScreen")).activeSelf);
            Assert.IsFalse(((GameObject)U.Get(menu, "multiplayerScreen")).activeSelf);
            Assert.IsFalse(((GameObject)U.Get(menu, "settingsScreen")).activeSelf);
            Assert.IsFalse(((GameObject)U.Get(menu, "loadingScreen")).activeSelf);
            Assert.AreEqual("WorldItemTemplate",
                ((Component)U.Get(menu, "worldItemTemplate")).gameObject.name);
        }
        finally
        {
            UnityEngine.Object.DestroyImmediate(root);
            UnityEngine.Object.DestroyImmediate(style);
        }
    }

    [Test]
    public void SurvivalHudBuilder_CreatesCoordinatesAmmoAndPlayerFeedback()
    {
        GameObject canvasObject = new GameObject(
            "Coverage Survival HUD Canvas", typeof(RectTransform), typeof(Canvas));
        ScriptableObject style = ScriptableObject.CreateInstance(
            U.GameType("ZimboGameMenuStyle"));
        try
        {
            object builder = Activator.CreateInstance(
                U.GameType("ZimboMenuUIBuilder"), new object[] { style });
            Component hud = U.Call(U.GameType("ZimboSurvivalHUD"), "Build", builder,
                canvasObject.GetComponent<RectTransform>()) as Component;
            Assert.IsNotNull(hud);
            Assert.AreEqual(ZimboSurvivalHudVersion(), U.Get(hud, "BuiltVersion"));
            Assert.IsNotNull(U.Get(hud, "coordinateText"));
            Assert.AreEqual("X 0   Z 0", U.Get(U.Get(hud, "coordinateText"), "text"));
            Assert.IsNotNull(U.Get(hud, "hungerFill"));
            Assert.IsNotNull(U.Get(hud, "thirstFill"));
            Assert.IsNotNull(U.Get(hud, "moneyText"));
            Assert.IsNotNull(U.Get(hud, "ammoText"));
            Assert.AreEqual(12, ((Array)U.Get(hud, "ammoIcons")).Length);
            Assert.IsNotNull(U.Get(hud, "useFill"));
            Assert.IsNotNull(U.Get(hud, "toastText"));
            Assert.IsNotNull(U.Get(hud, "respawnButton"));
            Assert.IsNotNull(U.Get(hud, "reviveButton"));

            Component deathGroup = U.Get(hud, "deathGroup") as Component;
            Assert.AreEqual(0f, U.Get(deathGroup, "alpha"));
            Assert.IsFalse((bool)U.Get(deathGroup, "blocksRaycasts"));
            Assert.IsFalse((bool)U.Get(deathGroup, "interactable"));
        }
        finally
        {
            UnityEngine.Object.DestroyImmediate(canvasObject);
            UnityEngine.Object.DestroyImmediate(style);
        }
    }

    private static int ZimboSurvivalHudVersion()
    {
        return (int)U.Get(U.GameType("ZimboSurvivalHUD"), "HudVersion");
    }

    [Test]
    public void RewardDirector_DoesNotCreateRuntimeServiceInEditMode()
    {
        Type type = U.GameType("ZimboOnlineRewardDirector");
        PropertyInfo instanceProperty = type.GetProperty(
            "Instance", BindingFlags.Public | BindingFlags.Static);
        MethodInfo setInstance = instanceProperty.GetSetMethod(true);
        object original = instanceProperty.GetValue(null);
        try
        {
            setInstance.Invoke(null, new object[] { null });
            Assert.IsFalse(Application.isPlaying);
            Assert.IsNull(U.Call(type, "EnsureInstance"),
                "EditMode must not create runtime services or mutate the scene.");
        }
        finally
        {
            setInstance.Invoke(null, new[] { original });
        }
    }

    [Test]
    public void TilemapGenerator_BuildsAndAssignsAnOwnedMeshCollider()
    {
        GameObject gridObject = new GameObject("Coverage Tilemap Grid", typeof(Grid));
        GameObject tilemapObject = new GameObject("Coverage Tilemap", typeof(Tilemap));
        tilemapObject.transform.SetParent(gridObject.transform, false);
        Tilemap tilemap = tilemapObject.GetComponent<Tilemap>();
        tilemap.orientation = Tilemap.Orientation.XZ;
        Component generator = tilemapObject.AddComponent(U.GameType("TilemapToMeshCollider"));
        Texture2D texture = new Texture2D(8, 8, TextureFormat.RGBA32, false);
        Sprite sprite = Sprite.Create(texture, new Rect(0, 0, 8, 8), new Vector2(0.5f, 0.5f), 8f);
        Tile tile = ScriptableObject.CreateInstance<Tile>();
        tile.sprite = sprite;
        U.Set(generator, "autoRebuild", false);
        U.Set(generator, "heightOffset", 0f);

        try
        {
            tilemap.SetTile(Vector3Int.zero, tile);
            tilemap.CompressBounds();

            U.Call(generator, "Generate3DCollider");

            Mesh mesh = U.Get(generator, "generatedMesh") as Mesh;
            Assert.IsNotNull(mesh, "The editor generator should create a mesh asset for valid XZ tiles.");
            Vector3[] baselineVertices = mesh.vertices;
            U.Set(generator, "heightOffset", 0.25f);
            U.Call(generator, "Generate3DCollider");

            MeshCollider collider = tilemapObject.GetComponent<MeshCollider>();
            Assert.AreSame(mesh, U.Get(generator, "generatedMesh"),
                "Rebuilding a Tilemap must update its owned mesh asset instead of creating a duplicate.");
            Assert.IsTrue(AssetDatabase.GetAssetPath(mesh).StartsWith("Assets/GeneratedTilemapMeshes/"));
            Assert.IsNotNull(collider);
            Assert.AreSame(mesh, collider.sharedMesh);
            Assert.IsTrue(collider.enabled);
            Assert.That(mesh.bounds.size.z, Is.GreaterThan(0.001f));
            Vector3[] offsetVertices = mesh.vertices;
            Assert.AreEqual(baselineVertices.Length, offsetVertices.Length);
            for (int i = 0; i < offsetVertices.Length; i++)
                Assert.That(offsetVertices[i].y - baselineVertices[i].y,
                    Is.EqualTo(0.25f).Within(0.0001f));
        }
        finally
        {
            string meshPath = U.Get(generator, "generatedMesh") is Mesh generated
                ? AssetDatabase.GetAssetPath(generated)
                : string.Empty;
            UnityEngine.Object.DestroyImmediate(gridObject);
            UnityEngine.Object.DestroyImmediate(tile);
            UnityEngine.Object.DestroyImmediate(sprite);
            UnityEngine.Object.DestroyImmediate(texture);
            if (!string.IsNullOrEmpty(meshPath))
                AssetDatabase.DeleteAsset(meshPath);
            AssetDatabase.SaveAssets();
        }
    }

    [Test]
    public void TilemapGenerator_QueuesOnlyItsOwnChangesAndSkipsEmptyRebuild()
    {
        GameObject gridObject = new GameObject("Coverage Tilemap Queue Grid", typeof(Grid));
        GameObject tilemapObject = new GameObject("Coverage Tilemap Queue", typeof(Tilemap));
        GameObject otherObject = new GameObject("Coverage Other Tilemap", typeof(Tilemap));
        tilemapObject.transform.SetParent(gridObject.transform, false);
        Component generator = tilemapObject.AddComponent(U.GameType("TilemapToMeshCollider"));
        Tilemap tilemap = tilemapObject.GetComponent<Tilemap>();
        Tilemap other = otherObject.GetComponent<Tilemap>();
        Array changes = Array.CreateInstance(typeof(Tilemap.SyncTile), 0);

        try
        {
            U.Set(generator, "autoRebuild", true);
            U.Call(generator, "OnTilesChanged", other, changes);
            Assert.IsFalse((bool)U.Get(generator, "rebuildQueued"),
                "Changes from another Tilemap must be ignored.");

            U.Set(generator, "autoRebuild", false);
            U.Call(generator, "OnTilesChanged", tilemap, changes);
            Assert.IsFalse((bool)U.Get(generator, "rebuildQueued"),
                "Disabled automatic rebuilding must ignore Tilemap changes.");

            U.Set(generator, "autoRebuild", true);
            U.Call(generator, "OnTilesChanged", tilemap, changes);
            Assert.IsTrue((bool)U.Get(generator, "rebuildQueued"));
            U.Call(generator, "OnTilesChanged", tilemap, changes);
            Assert.IsTrue((bool)U.Get(generator, "rebuildQueued"),
                "Repeated changes should keep a single queued rebuild.");

            LogAssert.Expect(LogType.Error,
                new Regex(@"\[Zimbo Tilemap\] Không tạo được Mesh\."));
            U.Call(generator, "DelayedRebuild");
            Assert.IsFalse((bool)U.Get(generator, "rebuildQueued"));
            Assert.IsNull(U.Get(generator, "generatedMesh"));

            U.Call(generator, "OnDrawGizmosSelected");
        }
        finally
        {
            UnityEngine.Object.DestroyImmediate(gridObject);
            UnityEngine.Object.DestroyImmediate(otherObject);
        }
    }

    [Test]
    public void EditorHelpers_FindSceneRemoveObjectsAndReadSerializedReferences()
    {
        GameObject canvasObject = new GameObject("Editor helper coverage canvas", typeof(RectTransform));
        GameObject hudObject = new GameObject("Editor helper coverage HUD", typeof(RectTransform));
        GameObject markerObject = new GameObject("Editor helper coverage marker");
        hudObject.transform.SetParent(canvasObject.transform, false);
        Component hud = hudObject.AddComponent(U.GameType("ZimboProgressionHUD"));
        markerObject.AddComponent<ZimboCoverageOnlyMarker>();

        try
        {
            Type hudTools = U.GameType("ZimboHudSceneTools");
            MethodInfo sceneHas = hudTools.GetMethod("SceneHas",
                BindingFlags.NonPublic | BindingFlags.Static);
            UnityEngine.SceneManagement.Scene scene = canvasObject.scene;
            Assert.IsTrue((bool)sceneHas.MakeGenericMethod(U.GameType("ZimboProgressionHUD"))
                .Invoke(null, new object[] { scene }));
            Assert.IsFalse((bool)sceneHas.MakeGenericMethod(typeof(ZimboCoverageAbsentMarker))
                .Invoke(null, new object[] { scene }));

            Type serializedObjectType = U.GameType("UnityEditor.SerializedObject");
            object serialized = Activator.CreateInstance(serializedObjectType, new object[] { hud });
            Component group = hudObject.AddComponent(U.GameType("UnityEngine.CanvasGroup"));
            object property = U.Call(serialized, "FindProperty", "rootGroup");
            property.GetType().GetProperty("objectReferenceValue").SetValue(property, group, null);
            U.Call(serialized, "ApplyModifiedProperties");

            MethodInfo getReference = U.GameType("ZimboInventoryUIPrefabTools").GetMethod(
                "GetReference", BindingFlags.NonPublic | BindingFlags.Static);
            Assert.AreSame(group, getReference.MakeGenericMethod(group.GetType())
                .Invoke(null, new object[] { serialized, "rootGroup" }));
            TargetInvocationException missing = Assert.Throws<TargetInvocationException>(() =>
                getReference.MakeGenericMethod(group.GetType())
                    .Invoke(null, new object[] { serialized, "missingField" }));
            Assert.IsInstanceOf<InvalidOperationException>(missing.InnerException);

            MethodInfo readReference = U.GameType("ZimboNearbyUIPrefabTools").GetMethod(
                "ReadReference", BindingFlags.NonPublic | BindingFlags.Static);
            Assert.AreSame(group, readReference.MakeGenericMethod(group.GetType())
                .Invoke(null, new object[] { serialized, "rootGroup" }));
            missing = Assert.Throws<TargetInvocationException>(() =>
                readReference.MakeGenericMethod(group.GetType())
                    .Invoke(null, new object[] { serialized, "missingField" }));
            Assert.IsInstanceOf<InvalidOperationException>(missing.InnerException);

            MethodInfo remove = hudTools.GetMethod("Remove",
                BindingFlags.NonPublic | BindingFlags.Static)
                .MakeGenericMethod(U.GameType("ZimboProgressionHUD"));
            Assert.IsTrue((bool)remove.Invoke(null, new object[] { canvasObject.transform }));
            Assert.IsFalse((bool)remove.Invoke(null, new object[] { canvasObject.transform }));
        }
        finally
        {
            UnityEngine.Object.DestroyImmediate(canvasObject);
            UnityEngine.Object.DestroyImmediate(markerObject);
        }
    }
}
#endif
