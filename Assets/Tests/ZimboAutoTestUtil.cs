using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using System.Runtime.ExceptionServices;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

/// <summary>
/// Hàm dùng chung cho các test tích hợp / nâng cao.
/// Assembly Tests không tham chiếu trực tiếp code game
/// nên mọi truy cập đều đi qua Reflection.
/// </summary>
public static class ZimboAutoTestUtil
{
    public const string ItemDatabasePath =
        "Assets/_Project/Data/Items/ZimboItemDatabase.asset";

    public const string InputPrefKey = "Zimbo.InputBindings.V1";

    private const BindingFlags AllFlags =
        BindingFlags.Public |
        BindingFlags.NonPublic |
        BindingFlags.Instance |
        BindingFlags.Static;

    // ==================================================
    // REFLECTION
    // ==================================================

    public static Type GameType(string fullName)
    {
        foreach (Assembly assembly in
                 AppDomain.CurrentDomain.GetAssemblies())
        {
            Type type = assembly.GetType(fullName, false);

            if (type != null)
                return type;
        }

        Assert.Fail("Không tìm thấy class " + fullName);
        return null;
    }

    public static object Call(
        object target,
        string methodName,
        params object[] args)
    {
        Type type = target as Type ?? target.GetType();
        object instance = target is Type ? null : target;

        MethodInfo method = FindMethod(type, methodName, args.Length);

        try
        {
            return method.Invoke(instance, args);
        }
        catch (TargetInvocationException exception)
        {
            ExceptionDispatchInfo
                .Capture(exception.InnerException)
                .Throw();

            throw;
        }
    }

    public static MethodInfo FindMethod(
        Type type,
        string methodName,
        int parameterCount)
    {
        for (Type current = type;
             current != null;
             current = current.BaseType)
        {
            foreach (MethodInfo method in current.GetMethods(
                         AllFlags | BindingFlags.DeclaredOnly))
            {
                if (method.Name == methodName &&
                    method.GetParameters().Length == parameterCount)
                {
                    return method;
                }
            }
        }

        Assert.Fail(
            "Không tìm thấy hàm " + type.Name + "." + methodName
        );

        return null;
    }

    public static object Get(object target, string memberName)
    {
        Type type = target as Type ?? target.GetType();
        object instance = target is Type ? null : target;

        for (Type current = type;
             current != null;
             current = current.BaseType)
        {
            PropertyInfo property = current.GetProperty(
                memberName,
                AllFlags | BindingFlags.DeclaredOnly
            );

            if (property != null)
                return property.GetValue(instance);

            FieldInfo field = current.GetField(
                memberName,
                AllFlags | BindingFlags.DeclaredOnly
            );

            if (field != null)
                return field.GetValue(instance);
        }

        Assert.Fail(
            "Không tìm thấy thuộc tính " + type.Name + "." + memberName
        );

        return null;
    }

    public static void Set(
        object target,
        string fieldName,
        object value)
    {
        Type type = target as Type ?? target.GetType();
        object instance = target is Type ? null : target;

        for (Type current = type;
             current != null;
             current = current.BaseType)
        {
            FieldInfo field = current.GetField(
                fieldName,
                AllFlags | BindingFlags.DeclaredOnly
            );

            if (field == null)
                continue;

            if (field.FieldType.IsEnum && !(value is Enum))
                value = Enum.Parse(field.FieldType, value.ToString());

            field.SetValue(instance, value);
            return;
        }

        Assert.Fail(
            "Không tìm thấy field " + type.Name + "." + fieldName
        );
    }

    public static IList CreateList(Type elementType)
    {
        return (IList)Activator.CreateInstance(
            typeof(List<>).MakeGenericType(elementType)
        );
    }

    // ==================================================
    // VẬT PHẨM VÀ LOOT
    // ==================================================

    public static ScriptableObject CreateItem(
        string itemId,
        string category)
    {
        ScriptableObject item = ScriptableObject.CreateInstance(
            GameType("ZimboItemDefinition")
        );

        Set(item, "itemId", itemId);
        Set(item, "displayName", itemId);
        Set(item, "category", category);

        return item;
    }

    public static ScriptableObject CreateLootTable(
        float emptyChance,
        int minRolls,
        int maxRolls,
        bool allowDuplicates,
        params object[] entries)
    {
        Type tableType = GameType("ZimboLootTable");
        Type entryType = GameType("ZimboLootTable+Entry");

        ScriptableObject table =
            ScriptableObject.CreateInstance(tableType);

        IList list = CreateList(entryType);

        // entries: item, weight, min, max lặp lại.
        for (int i = 0; i + 3 < entries.Length; i += 4)
        {
            object entry = Activator.CreateInstance(entryType);

            Set(entry, "item", entries[i]);
            Set(entry, "weight", entries[i + 1]);
            Set(entry, "minAmount", entries[i + 2]);
            Set(entry, "maxAmount", entries[i + 3]);

            list.Add(entry);
        }

        Set(table, "entries", list);
        Set(table, "emptyChance", emptyChance);
        Set(table, "minRolls", minRolls);
        Set(table, "maxRolls", maxRolls);
        Set(table, "allowDuplicateEntries", allowDuplicates);

        return table;
    }

    /// <summary>
    /// Trả về danh sách (ItemId, Amount) sau khi rút Loot.
    /// </summary>
    public static List<KeyValuePair<string, int>> RollLoot(
        ScriptableObject table,
        int seed)
    {
        IList results = CreateList(GameType("ZimboItemStack"));

        Call(table, "Roll", new System.Random(seed), results);

        List<KeyValuePair<string, int>> output =
            new List<KeyValuePair<string, int>>();

        foreach (object stack in results)
        {
            output.Add(
                new KeyValuePair<string, int>(
                    Get(stack, "ItemId").ToString(),
                    (int)Get(stack, "Amount")
                )
            );
        }

        return output;
    }

    public static ScriptableObject LoadItemDatabase()
    {
#if UNITY_EDITOR
        ScriptableObject database =
            UnityEditor.AssetDatabase.LoadAssetAtPath<ScriptableObject>(
                ItemDatabasePath
            );

        Assert.IsNotNull(
            database,
            "Không tải được Item Database tại " + ItemDatabasePath
        );

        return database;
#else
        Assert.Ignore("Chỉ chạy được trong Unity Editor.");
        return null;
#endif
    }

    // ==================================================
    // PHÍM
    // ==================================================

    public static object Key(string keyName)
    {
        return Enum.Parse(
            GameType("UnityEngine.InputSystem.Key"),
            keyName
        );
    }

    public static object Action(string actionName)
    {
        return Enum.Parse(GameType("ZimboInputAction"), actionName);
    }

    public static Type Bindings => GameType("ZimboInputBindings");

    /// <summary>
    /// Xóa bộ nhớ tạm để lần đọc kế tiếp lấy lại từ PlayerPrefs,
    /// giống như mở lại game.
    /// </summary>
    public static void ReloadBindings()
    {
        Call(Bindings, "ResetStatics");
    }

    public static string GetBoundKey(string action, int slot)
    {
        return Call(Bindings, "GetKey", Action(action), slot)
            .ToString();
    }

    public static bool TryRebind(
        string action,
        int slot,
        string key)
    {
        object[] args =
        {
            Action(action),
            slot,
            Key(key),
            Action(action),
            0
        };

        MethodInfo method = FindMethod(Bindings, "TryRebind", 5);

        return (bool)method.Invoke(null, args);
    }

    // ==================================================
    // WORLD TIME (Menu -> Online World)
    // ==================================================

    public static Component WorldTime;

    public static GameObject LocalPlayerGameObject()
    {
        object network = Get(GameType("Unity.Netcode.NetworkManager"), "Singleton");
        Assert.IsNotNull(network, "Chưa có NetworkManager trong World.");
        object client = Get(network, "LocalClient");
        Assert.IsNotNull(client, "Host chưa tạo LocalClient.");
        Component playerObject = Get(client, "PlayerObject") as Component;
        Assert.IsNotNull(playerObject, "Host chưa spawn PlayerObject.");
        return playerObject.gameObject;
    }

    public static IEnumerator LoadWorldTime()
    {
        WorldTime = null;

        // Enter gameplay through the same Menu -> Host World flow as players.
        Type sessionType = GameType("ZimboMenuSession");
        Type requestType = GameType("ZimboMenuLaunchRequest");
        object request = Activator.CreateInstance(requestType);
        Set(request, "mode", Enum.Parse(GameType("ZimboMenuLaunchMode"), "HostWorld"));
        Set(request, "profile", Get(GameType("ZimboPlayerSettings"), "Profile"));
        Set(request, "newWorldName", "AutoTest_" + Guid.NewGuid().ToString("N"));
        Set(request, "allowOnline", false);
        Set(request, "maxPlayers", 1);
        Set(request, "lanPort", (ushort)7777);
        Call(sessionType, "Launch", request);

        float worldTimeout = Time.realtimeSinceStartup + 30f;
        while (Time.realtimeSinceStartup < worldTimeout &&
               SceneManager.GetActiveScene().name != "ZimboOnlineWorld")
            yield return null;

        Assert.AreEqual("ZimboOnlineWorld", SceneManager.GetActiveScene().name,
            "Menu không chuyển được vào World qua luồng khởi chạy thật.");

        // UI auto-create intentionally skips batch mode. Wait until the World
        // scene has loaded, then create the same menu prefab as the real flow.
        if (Application.isBatchMode)
        {
            GameObject pausePrefab = Resources.Load<GameObject>("UI/PF_ZimboPauseMenu");
            Assert.IsNotNull(pausePrefab, "Thiếu prefab menu World cho Test Runner.");
            Object.Instantiate(pausePrefab);
        }

        Type type = GameType("ZimboWorldTime");
        float timeout = Time.realtimeSinceStartup + 8f;

        while (Time.realtimeSinceStartup < timeout)
        {
            Component instance = Get(type, "Instance") as Component;

            if (instance && (bool)Get(instance, "IsInitialized"))
            {
                WorldTime = instance;
                // Wait for the rest of the Host world to finish its first
                // frame: player placement, chunk loading, and server stores
                // are initialized independently from the world clock.
                yield return null;
                yield return null;
                yield break;
            }

            yield return null;
        }

        Component bootstrap = Object.FindFirstObjectByType(GameType("ZimboNetcodeBootstrap")) as Component;
        Component menu = Object.FindFirstObjectByType(GameType("ZimboPauseMenu")) as Component;
        object network = Get(GameType("Unity.Netcode.NetworkManager"), "Singleton");
        Component save = Object.FindFirstObjectByType(GameType("ZimboWorldSaveSystem")) as Component;
        string details = "World Time chưa khởi tạo sau khi Menu mở World." +
            " NetworkListening=" + (network != null && (bool)Get(network, "IsListening")) +
            "; Bootstrap=" + (bootstrap ? Get(bootstrap, "status") : "missing") +
            "; Menu=" + (menu ? "present" : "missing") +
            "; Save=" + (save ? "present" : "missing");
        Assert.Fail(details);
    }

    public static DateTime CurrentWorldTime()
    {
        return (DateTime)Get(WorldTime, "CurrentDateTime");
    }

    public static int MoonDay(int year, int month)
    {
        return (int)Call(
            WorldTime,
            "GetBloodMoonDayForMonth",
            year,
            month
        );
    }

    public static string BuildWorldTimeState(
        DateTime time,
        int moonDay)
    {
        object state = Activator.CreateInstance(
            GameType("ZimboWorldTimeState")
        );

        Set(state, "version", 1);
        Set(state, "worldTicks", time.Ticks);
        Set(state, "moonYear", time.Year);
        Set(state, "moonMonth", time.Month);
        Set(state, "moonDay", moonDay);

        return JsonUtility.ToJson(state);
    }

    public static void ApplyWorldTime(DateTime time)
    {
        Call(
            WorldTime,
            "ApplyWorldState",
            BuildWorldTimeState(time, MoonDay(time.Year, time.Month))
        );
    }

    public static void AdvanceWorldSeconds(double seconds)
    {
        Call(WorldTime, "AdvanceWorldSeconds", seconds);
    }

    // ==================================================
    // SPAWNER ZIMBO
    // ==================================================

    /// <summary>
    /// Tạo Spawner ở trạng thái tắt để Awake không chạy
    /// (không cần NetworkManager, Chunk hoặc NavMesh),
    /// chỉ dùng để kiểm tra logic chọn loại Zimbo.
    /// </summary>
    public static Component CreateSpawner(
        List<GameObject> cleanup,
        params object[] types)
    {
        GameObject root = new GameObject("Test Spawner");
        root.SetActive(false);
        cleanup.Add(root);

        Component spawner =
            root.AddComponent(GameType("ZimboOnlineWorldEnemySpawner"));

        Type entryType = GameType("ZimboOnlineEnemySpawnEntry");
        Type networkObjectType = GameType("Unity.Netcode.NetworkObject");

        // types: id, unlockDay, weight lặp lại.
        int count = types.Length / 3;
        Array entries = Array.CreateInstance(entryType, count);

        for (int i = 0; i < count; i++)
        {
            GameObject prefab = new GameObject("Fake " + types[i * 3]);
            prefab.SetActive(false);
            cleanup.Add(prefab);

            object entry = Activator.CreateInstance(entryType);

            Set(entry, "id", types[i * 3]);
            Set(entry, "unlockDay", types[i * 3 + 1]);
            Set(entry, "spawnWeight", types[i * 3 + 2]);
            Set(entry, "maximumAlive", 0);
            Set(entry, "prefab", prefab.AddComponent(networkObjectType));

            entries.SetValue(entry, i);
        }

        Set(spawner, "enemyTypes", entries);

        return spawner;
    }

    /// <summary>
    /// Chọn loại Zimbo nhiều lần, trả về số lần mỗi ID được chọn.
    /// ID "null" là lần không có loại nào hợp lệ.
    /// </summary>
    public static Dictionary<string, int> SampleEnemyTypes(
        Component spawner,
        int worldDay,
        int samples)
    {
        Dictionary<string, int> counts = new Dictionary<string, int>();

        for (int i = 0; i < samples; i++)
        {
            object picked = Call(spawner, "SelectEnemyType", worldDay);

            string id = picked == null
                ? "null"
                : (string)Get(picked, "id");

            counts.TryGetValue(id, out int value);
            counts[id] = value + 1;
        }

        return counts;
    }

    public static int CountOf(Dictionary<string, int> counts, string id)
    {
        return counts.TryGetValue(id, out int value) ? value : 0;
    }

    public static void DestroyAll(List<GameObject> objects)
    {
        foreach (GameObject obj in objects)
        {
            if (obj)
                Object.DestroyImmediate(obj);
        }

        objects.Clear();
    }
}
