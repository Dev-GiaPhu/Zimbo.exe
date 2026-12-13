using System;
using System.Collections;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using U = ZimboAutoTestUtil;

/// <summary>
/// Test cho các tối ưu hiệu suất: pool đạn, HUD không gán lại text,
/// LOD AI zombie và thiết lập hiển thị.
/// </summary>
public class ZimboPerformanceTests
{
    // ------------------------------------------------------------
    // Pool đạn
    // ------------------------------------------------------------

    private static Component PoolGet(Component prefab, int variant, Vector3 position, out bool reused)
    {
        Type poolType = U.GameType("ZimboObjectPool");
        MethodInfo get = null;

        foreach (MethodInfo method in poolType.GetMethods(BindingFlags.Public | BindingFlags.Static))
        {
            if (method.Name == "Get" && method.IsGenericMethodDefinition)
                get = method.MakeGenericMethod(prefab.GetType());
        }

        Assert.IsNotNull(get, "ZimboObjectPool.Get<T> không tồn tại.");

        object[] args = { prefab, variant, position, Quaternion.identity, false };
        Component result = get.Invoke(null, args) as Component;
        reused = (bool)args[4];
        return result;
    }

    private static Component CreateProjectilePrefab(string name)
    {
        GameObject root = new GameObject(name);
        GameObject visual = new GameObject("Visual");
        visual.transform.SetParent(root.transform, false);
        SpriteRenderer renderer = visual.AddComponent<SpriteRenderer>();
        Texture2D texture = new Texture2D(2, 2);
        renderer.sprite = Sprite.Create(texture, new Rect(0, 0, 2, 2), Vector2.one * 0.5f);
        root.SetActive(false);
        return root.AddComponent(U.GameType("ZimboProjectile"));
    }

    [UnityTest]
    public IEnumerator ProjectilePool_ReusesInstanceAndResetsState()
    {
        Type poolType = U.GameType("ZimboObjectPool");
        Component prefab = CreateProjectilePrefab("Pool test projectile prefab");
        GameObject spawnedObject = null;

        try
        {
            Component first = PoolGet(prefab, 0, new Vector3(1f, 0f, 2f), out bool firstReused);
            Assert.IsNotNull(first);
            Assert.IsFalse(firstReused, "Lần đầu phải tạo bản mới.");
            spawnedObject = first.gameObject;
            Assert.AreNotSame(prefab.gameObject, spawnedObject);
            Assert.IsNotNull(spawnedObject.GetComponent(U.GameType("ZimboPooledObject")));

            // Làm bẩn trạng thái như một viên đạn đã bay và trúng.
            U.Set(first, "impactDamage", 999f);
            U.Set(first, "impactKnockbackForce", 50f);
            U.Set(first, "pelletFalloff", true);
            U.Set(first, "traveledDistance", 7f);
            U.Set(first, "initialized", true);

            U.Call(poolType, "Release", spawnedObject);
            Assert.IsFalse(spawnedObject.activeSelf, "Đạn trả về pool phải bị tắt.");
            Assert.AreEqual(1, U.Call(poolType, "CountPooled", prefab, 0));

            // Biến thể khác (đạn hiển thị) không lấy nhầm bản của đạn thật.
            Assert.AreEqual(0, U.Call(poolType, "CountPooled", prefab, 1));

            Component second = PoolGet(prefab, 0, new Vector3(5f, 0f, 6f), out bool secondReused);
            Assert.IsTrue(secondReused, "Lần sau phải dùng lại bản trong pool.");
            Assert.AreSame(first, second);
            Assert.IsTrue(second.gameObject.activeSelf);
            Assert.AreEqual(new Vector3(5f, 0f, 6f), second.transform.position);
            Assert.AreEqual(0, U.Call(poolType, "CountPooled", prefab, 0));

            U.Call(second, "ResetForReuse");
            Assert.AreEqual((float)U.Get(second, "damage"), (float)U.Get(second, "impactDamage"), 0.0001f);
            Assert.AreEqual(0f, (float)U.Get(second, "impactKnockbackForce"), 0.0001f);
            Assert.IsFalse((bool)U.Get(second, "pelletFalloff"));
            Assert.AreEqual(0f, (float)U.Get(second, "traveledDistance"), 0.0001f);
            Assert.IsFalse((bool)U.Get(second, "initialized"));

            // Release hai lần không được nhân đôi trong pool.
            U.Call(poolType, "Release", spawnedObject);
            U.Call(poolType, "Release", spawnedObject);
            Assert.AreEqual(1, U.Call(poolType, "CountPooled", prefab, 0));

            // Object không do pool tạo thì vẫn bị Destroy như trước.
            GameObject loose = new GameObject("Not pooled");
            U.Call(poolType, "Release", loose);
            yield return null;
            Assert.IsTrue(loose == null, "Object ngoài pool phải bị Destroy.");
        }
        finally
        {
            if (spawnedObject)
                UnityEngine.Object.Destroy(spawnedObject);
            UnityEngine.Object.Destroy(prefab.gameObject);
        }
    }

    [UnityTest]
    public IEnumerator CosmeticBullet_ReuseKeepsDisplayOnlySetup()
    {
        Type combatType = U.GameType("ZimboOnlineWeaponCombat");
        Type projectileType = U.GameType("ZimboProjectile");
        Type cosmeticType = U.GameType("ZimboOnlineCosmeticProjectile");
        Component prefab = CreateProjectilePrefab("Pool test cosmetic prefab");
        prefab.gameObject.AddComponent<BoxCollider>();
        GameObject spawned = null;

        try
        {
            U.Call(combatType, "SpawnCosmeticBullet", prefab, Vector3.zero, Vector3.right, 400f, 0.5f);
            Component cosmetic = null;

            foreach (UnityEngine.Object item in UnityEngine.Object.FindObjectsByType(
                         cosmeticType, FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                Component candidate = item as Component;
                if (candidate && candidate.gameObject.name.StartsWith("Pool test cosmetic prefab"))
                    cosmetic = candidate;
            }

            Assert.IsNotNull(cosmetic);
            spawned = cosmetic.gameObject;
            spawned.SetActive(true);

            // Hết tầm bay rất nhanh → trả về pool.
            for (int i = 0; i < 10 && spawned.activeSelf; i++)
                yield return null;

            Assert.IsFalse(spawned.activeSelf, "Đạn hiển thị hết tầm phải về pool.");

            U.Call(combatType, "SpawnCosmeticBullet", prefab, Vector3.one, Vector3.forward, 8f, 12f);
            Assert.IsTrue(spawned.activeSelf, "Viên tiếp theo dùng lại bản trong pool.");
            Assert.AreEqual(1, spawned.GetComponents(cosmeticType).Length, "Không gắn thêm component hiển thị.");
            Assert.IsFalse((spawned.GetComponent(projectileType) as Behaviour).enabled);
            Assert.IsFalse(spawned.GetComponent<Collider>().enabled);
            Assert.IsTrue((bool)U.Get(spawned.GetComponent(cosmeticType), "initialized"));
        }
        finally
        {
            if (spawned)
                UnityEngine.Object.Destroy(spawned);
            UnityEngine.Object.Destroy(prefab.gameObject);
        }
    }

    // ------------------------------------------------------------
    // HUD
    // ------------------------------------------------------------

    [Test]
    public void WorldTimeHud_CoordinatesOnlyAssignedWhenValueChanges()
    {
        Type hudType = U.GameType("ZimboOnlineWorldTimeHUD");
        Type tmpType = Type.GetType("TMPro.TextMeshProUGUI, Unity.TextMeshPro");
        GameObject root = new GameObject("Perf HUD", typeof(RectTransform));
        root.SetActive(false);
        GameObject player = new GameObject("Perf HUD player");

        try
        {
            Component hud = root.AddComponent(hudType);
            GameObject labelObject = new GameObject("Coordinates", typeof(RectTransform));
            labelObject.transform.SetParent(root.transform, false);
            Component label = labelObject.AddComponent(tmpType);

            U.Set(hud, "coordinateText", label);
            U.Set(hud, "localPlayer", player.transform);
            player.transform.position = new Vector3(1.2f, 0f, 2.4f);

            U.Call(hud, "RefreshCoordinates");
            Assert.AreEqual("X 1   Z 2", U.Get(label, "text"));

            // Cùng giá trị: không gán lại (giữ nguyên chuỗi đánh dấu).
            tmpType.GetProperty("text").SetValue(label, "sentinel");
            player.transform.position = new Vector3(1.4f, 0f, 2.1f);
            U.Call(hud, "RefreshCoordinates");
            Assert.AreEqual("sentinel", U.Get(label, "text"));

            // Giá trị đổi: cập nhật.
            player.transform.position = new Vector3(3f, 0f, -4f);
            U.Call(hud, "RefreshCoordinates");
            Assert.AreEqual("X 3   Z -4", U.Get(label, "text"));
        }
        finally
        {
            UnityEngine.Object.DestroyImmediate(root);
            UnityEngine.Object.DestroyImmediate(player);
        }
    }

    // ------------------------------------------------------------
    // LOD AI
    // ------------------------------------------------------------

    private static Component CreateDormantEnemy(out GameObject root)
    {
        root = new GameObject("Perf LOD zombie");
        root.SetActive(false);
        root.AddComponent<CharacterController>();
        root.AddComponent<UnityEngine.AI.NavMeshAgent>();
        return root.AddComponent(U.GameType("ZimboEnemyMovement"));
    }

    [Test]
    public void EnemyLod_FarZombieUsesLongerIntervals()
    {
        Component movement = CreateDormantEnemy(out GameObject root);
        GameObject player = new GameObject("Perf LOD player");

        try
        {
            float vision = (float)U.Get(movement, "visionCheckInterval");
            float repath = (float)U.Get(movement, "repathInterval");

            // Player ở gần: giữ nguyên nhịp gốc.
            player.transform.position = root.transform.position + new Vector3(5f, 0f, 0f);
            U.Set(movement, "target", player.transform);
            U.Set(movement, "nextLodRefresh", 0f);
            U.Call(movement, "RefreshDistanceLod");
            Assert.IsFalse((bool)U.Get(movement, "IsDistanceLodFar"));
            Assert.AreEqual(Mathf.Max(0.02f, vision), (float)U.Get(movement, "EffectiveVisionInterval"), 0.0001f);
            Assert.AreEqual(Mathf.Max(0.05f, repath), (float)U.Get(movement, "EffectiveRepathInterval"), 0.0001f);

            // Player ở xa: nhịp thưa hơn.
            player.transform.position = root.transform.position + new Vector3(120f, 0f, 0f);
            U.Set(movement, "nextLodRefresh", 0f);
            U.Call(movement, "RefreshDistanceLod");
            Assert.IsTrue((bool)U.Get(movement, "IsDistanceLodFar"));
            Assert.AreEqual(Mathf.Max(0.02f, vision) * (float)U.Get(movement, "lodFarVisionMultiplier"),
                (float)U.Get(movement, "EffectiveVisionInterval"), 0.0001f);
            Assert.AreEqual(Mathf.Max(0.05f, repath) * (float)U.Get(movement, "lodFarRepathMultiplier"),
                (float)U.Get(movement, "EffectiveRepathInterval"), 0.0001f);
        }
        finally
        {
            UnityEngine.Object.DestroyImmediate(root);
            UnityEngine.Object.DestroyImmediate(player);
        }
    }

    [Test]
    public void EnemyLod_NoiseOrAlertWakesZombieImmediately()
    {
        Component movement = CreateDormantEnemy(out GameObject root);

        try
        {
            U.Set(movement, "lodFar", true);
            U.Set(movement, "nextVisionCheck", Time.time + 10f);
            U.Set(movement, "nextRepathTime", Time.time + 10f);
            U.Set(movement, "nextPlayerSearchTime", Time.time + 10f);

            U.Call(movement, "WakeFromDistanceLod");

            Assert.IsFalse((bool)U.Get(movement, "IsDistanceLodFar"));
            Assert.LessOrEqual((float)U.Get(movement, "nextVisionCheck"), Time.time);
            Assert.LessOrEqual((float)U.Get(movement, "nextRepathTime"), Time.time);
            Assert.LessOrEqual((float)U.Get(movement, "nextPlayerSearchTime"), Time.time);

            // Trong thời gian cảnh giác, LOD không quay lại mức xa dù không có Player.
            U.Set(movement, "nextLodRefresh", 0f);
            U.Call(movement, "RefreshDistanceLod");
            Assert.IsFalse((bool)U.Get(movement, "IsDistanceLodFar"));
        }
        finally
        {
            UnityEngine.Object.DestroyImmediate(root);
        }
    }

    [Test]
    public void EnemyLod_ChasingZombieAlwaysNear()
    {
        Component movement = CreateDormantEnemy(out GameObject root);

        try
        {
            Type modeType = U.GameType("ZimboEnemyMovement+AwarenessMode");
            U.Set(movement, "<CurrentMode>k__BackingField", Enum.Parse(modeType, "Chasing"));
            U.Set(movement, "lodFar", true);
            U.Set(movement, "nextLodRefresh", 0f);
            U.Call(movement, "RefreshDistanceLod");
            Assert.IsFalse((bool)U.Get(movement, "IsDistanceLodFar"));
        }
        finally
        {
            UnityEngine.Object.DestroyImmediate(root);
        }
    }

    // ------------------------------------------------------------
    // Thiết lập hiển thị
    // ------------------------------------------------------------

    [Test]
    public void DisplaySettings_FrameModesAndGraphicsProfiles()
    {
        Type settings = U.GameType("ZimboDisplaySettings");
        Type frameMode = U.GameType("ZimboDisplaySettings+FrameMode");
        Type level = U.GameType("ZimboDisplaySettings+GraphicsLevel");
        Type profileType = U.GameType("ZimboDisplaySettings+GraphicsProfile");
        MethodInfo frame = settings.GetMethod("GetFrameSettings");

        object[] args = { Enum.Parse(frameMode, "VSync"), 0, 0 };
        frame.Invoke(null, args);
        Assert.AreEqual(1, args[1]);
        Assert.AreEqual(-1, args[2]);

        args = new object[] { Enum.Parse(frameMode, "Fps144"), 0, 0 };
        frame.Invoke(null, args);
        Assert.AreEqual(0, args[1]);
        Assert.AreEqual(144, args[2]);

        args = new object[] { Enum.Parse(frameMode, "Unlimited"), 0, 0 };
        frame.Invoke(null, args);
        Assert.AreEqual(0, args[1]);
        Assert.AreEqual(-1, args[2]);

        object high = Activator.CreateInstance(profileType);
        profileType.GetField("renderScale").SetValue(high, 1f);
        profileType.GetField("shadowDistance").SetValue(high, 35f);
        profileType.GetField("shadowCascadeCount").SetValue(high, 2);
        profileType.GetField("mainLightShadowmapResolution").SetValue(high, 2048);
        profileType.GetField("msaaSampleCount").SetValue(high, 1);
        profileType.GetField("ssao").SetValue(high, true);
        profileType.GetField("cinematicPost").SetValue(high, true);

        MethodInfo profileFor = settings.GetMethod("ProfileFor");
        object same = profileFor.Invoke(null, new[] { Enum.Parse(level, "High"), high });
        Assert.AreEqual(35f, profileType.GetField("shadowDistance").GetValue(same));
        Assert.AreEqual(true, profileType.GetField("ssao").GetValue(same));

        object low = profileFor.Invoke(null, new[] { Enum.Parse(level, "Low"), high });
        Assert.AreEqual(1, profileType.GetField("shadowCascadeCount").GetValue(low));
        Assert.LessOrEqual((float)profileType.GetField("shadowDistance").GetValue(low), 35f);
        Assert.Less((float)profileType.GetField("renderScale").GetValue(low), 1f);
        Assert.AreEqual(false, profileType.GetField("ssao").GetValue(low));
        Assert.AreEqual(false, profileType.GetField("cinematicPost").GetValue(low));

        object medium = profileFor.Invoke(null, new[] { Enum.Parse(level, "Medium"), high });
        Assert.AreEqual(1024, profileType.GetField("mainLightShadowmapResolution").GetValue(medium));
        Assert.AreEqual(true, profileType.GetField("ssao").GetValue(medium));
    }
}
