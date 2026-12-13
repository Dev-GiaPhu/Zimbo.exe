
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// ZIMBO IMPACT MANAGER - PREFAB FIRST
///
/// NGUYÊN TẮC:
/// Prefab là nơi lưu toàn bộ cấu hình Particle.
///
/// Manager chỉ:
/// 1. Nhận sự kiện va chạm từ Projectile.
/// 2. Xác định loại bề mặt.
/// 3. Lấy prefab tương ứng.
/// 4. Phát hiệu ứng tại điểm trúng đạn.
/// 5. Thu hồi hiệu ứng vào Object Pool.
///
/// KHÔNG chỉnh:
/// - Kích thước hạt
/// - Số lượng hạt
/// - Gravity / Collision
/// - Rotation / Lifetime
/// - Texture / Material
/// - Render Mode / Sorting
///
/// Nhờ vậy, Preview của Prefab và cấu hình
/// Particle trong game dùng cùng một nguồn dữ liệu.
/// </summary>
[DisallowMultipleComponent]
[DefaultExecutionOrder(-300)]
public class ZimboImpactEffects : MonoBehaviour
{
    public static ZimboImpactEffects Instance
    {
        get;
        private set;
    }

    // ==========================================
    // 1. ENABLE
    // ==========================================

    [Header("1. Enable Impact Effects")]

    [Tooltip(
        "Bật hoặc tắt toàn bộ hiệu ứng Impact.\n\n" +
        "OFF: Không tạo Particle khi đạn trúng vật thể.\n" +
        "Sát thương và va chạm của đạn không bị thay đổi."
    )]
    [SerializeField]
    private bool enableImpacts = true;

    [Tooltip(
        "Cho phép hiệu ứng khi trúng Zimbo.\n" +
        "Hình dạng và vật lý được chỉnh trực tiếp " +
        "trong PF_ImpactV3_Zimbo."
    )]
    [SerializeField]
    private bool enableZimbo = true;

    [Tooltip(
        "Cho phép hiệu ứng khi trúng đất."
    )]
    [SerializeField]
    private bool enableGround = true;

    [Tooltip(
        "Cho phép hiệu ứng khi trúng gỗ."
    )]
    [SerializeField]
    private bool enableWood = true;

    [Tooltip(
        "Cho phép hiệu ứng khi trúng kim loại."
    )]
    [SerializeField]
    private bool enableMetal = true;

    [Tooltip(
        "Cho phép hiệu ứng khi trúng đá."
    )]
    [SerializeField]
    private bool enableStone = true;

    [Tooltip(
        "Cho phép hiệu ứng khi trúng vật thể chưa phân loại."
    )]
    [SerializeField]
    private bool enableDefault = true;

    // ==========================================
    // 2. PREFAB REFERENCES
    // ==========================================

    [Header("2. Particle Prefabs")]

    [Tooltip(
        "Prefab hiệu ứng mặc định.\n" +
        "Manager chỉ Instantiate và Play, " +
        "không thay đổi cấu hình bên trong."
    )]
    [SerializeField]
    private ParticleSystem defaultImpactPrefab;

    [Tooltip(
        "Prefab dùng riêng cho va chạm Zimbo.\n" +
        "Chỉnh trực tiếp tại PF_ImpactV3_Zimbo."
    )]
    [SerializeField]
    private ParticleSystem zimboImpactPrefab;

    [Tooltip(
        "Prefab hiệu ứng đất và bụi đất."
    )]
    [SerializeField]
    private ParticleSystem groundImpactPrefab;

    [Tooltip(
        "Prefab mảnh gỗ.\n" +
        "Giữ Texture Sheet gồm nhiều hình mảnh gỗ."
    )]
    [SerializeField]
    private ParticleSystem woodImpactPrefab;

    [Tooltip(
        "Prefab hiệu ứng kim loại.\n" +
        "Chứa cả Metal_Fragments và Metal_Fast_Sparks.\n" +
        "Hai Particle System được chỉnh độc lập."
    )]
    [SerializeField]
    private ParticleSystem metalImpactPrefab;

    [Tooltip(
        "Prefab mảnh đá và bụi đá."
    )]
    [SerializeField]
    private ParticleSystem stoneImpactPrefab;

    // ==========================================
    // 3. SURFACE DETECTION
    // ==========================================

    [Header("3. Surface Detection")]

    [Tooltip(
        "Loại bề mặt dùng khi vật thể không có " +
        "ZimboImpactSurface hoặc đang để Default.\n\n" +
        "Nên để Default."
    )]
    [SerializeField]
    private ZimboImpactSurfaceType unmarkedSurface =
        ZimboImpactSurfaceType.Default;

    [Tooltip(
        "Khoảng cách đẩy hiệu ứng ra khỏi bề mặt.\n\n" +
        "0 = Ngay điểm va chạm.\n" +
        "0.025 = Hơi lệch khỏi Collider để tránh chìm.\n\n" +
        "Đây là vị trí spawn, không thay đổi Particle."
    )]
    [Min(0f)]
    [SerializeField]
    private float surfaceOffset = 0.025f;

    [Tooltip(
        "Trục định hướng prefab khi tạo hiệu ứng.\n\n" +
        "Prefab Impact V3 dùng local +Y.\n" +
        "Thông thường giữ X=0, Y=1, Z=0."
    )]
    [SerializeField]
    private Vector3 prefabEmissionAxis = Vector3.up;

    // ==========================================
    // 4. OBJECT POOL
    // ==========================================

    [Header("4. Object Pool")]

    [Tooltip(
        "Số hiệu ứng tạo sẵn cho mỗi loại prefab.\n\n" +
        "0 = Chỉ tạo khi cần.\n" +
        "2 = Tạo sẵn 2 instance.\n" +
        "Giúp giảm Instantiate khi bắn lần đầu."
    )]
    [Range(0, 10)]
    [SerializeField]
    private int prewarmPerPrefab = 2;

    [Tooltip(
        "Giới hạn số hiệu ứng đang phát đồng thời.\n\n" +
        "Khi đạt giới hạn, Impact mới bị bỏ qua.\n" +
        "Không ảnh hưởng sát thương."
    )]
    [Range(1, 200)]
    [SerializeField]
    private int maxActiveEffects = 64;

    [Tooltip(
        "Số hiệu ứng đã phát xong giữ trong pool " +
        "cho mỗi prefab.\n\n" +
        "0 = Hủy instance khi kết thúc.\n" +
        "16 = Giữ tối đa 16 để dùng lại."
    )]
    [Range(0, 100)]
    [SerializeField]
    private int maxInactivePerPrefab = 16;

    // ==========================================
    // 5. DEBUG
    // ==========================================

    [Header("5. Debug")]

    [Tooltip(
        "In loại bề mặt và tên Collider vào Console.\n" +
        "Nên tắt khi không kiểm thử."
    )]
    [SerializeField]
    private bool logImpacts = false;

    [Tooltip(
        "Cảnh báo khi thiếu prefab.\n" +
        "Chỉ hiển thị một lần để tránh spam Console."
    )]
    [SerializeField]
    private bool warnMissingPrefabs = true;

    // ==========================================
    // 6. RUNTIME
    // ==========================================

    private sealed class ActiveEffect
    {
        public ParticleSystem sourcePrefab;
        public ParticleSystem instance;
        public int spawnFrame;
    }

    private readonly Dictionary<
        ParticleSystem,
        Queue<ParticleSystem>
    > pools = new();

    private readonly List<ActiveEffect> activeEffects = new();

    private bool hasWarnedMissingPrefab;

    // ==========================================
    // 7. LIFECYCLE
    // ==========================================

    private void Awake()
    {
        if (Instance && Instance != this)
        {
            Debug.LogWarning(
                "[Zimbo Impact] Có nhiều manager trong Scene.",
                this
            );

            enabled = false;
            return;
        }

        Instance = this;
    }

    private void Start()
    {
        if (Instance != this)
            return;

        // Không tạo pool trùng nếu nhiều bề mặt
        // cùng dùng một prefab.
        HashSet<ParticleSystem> uniquePrefabs = new();

        AddPrefab(uniquePrefabs, defaultImpactPrefab);
        AddPrefab(uniquePrefabs, zimboImpactPrefab);
        AddPrefab(uniquePrefabs, groundImpactPrefab);
        AddPrefab(uniquePrefabs, woodImpactPrefab);
        AddPrefab(uniquePrefabs, metalImpactPrefab);
        AddPrefab(uniquePrefabs, stoneImpactPrefab);

        foreach (ParticleSystem prefab in uniquePrefabs)
        {
            Queue<ParticleSystem> pool = GetPool(prefab);

            int count = Mathf.Min(
                prewarmPerPrefab,
                maxInactivePerPrefab
            );

            for (int i = 0; i < count; i++)
                pool.Enqueue(CreateInstance(prefab));
        }
    }

    private static void AddPrefab(
        HashSet<ParticleSystem> set,
        ParticleSystem prefab)
    {
        if (prefab)
            set.Add(prefab);
    }

    private void Update()
    {
        // Chỉ thu hồi khi tất cả Particle cha và con
        // đã thực sự kết thúc.
        for (int i = activeEffects.Count - 1; i >= 0; i--)
        {
            ActiveEffect item = activeEffects[i];

            if (!item.instance)
            {
                activeEffects.RemoveAt(i);
                continue;
            }

            if (Time.frameCount <= item.spawnFrame + 1)
                continue;

            if (item.instance.IsAlive(true))
                continue;

            ReturnToPool(
                item.sourcePrefab,
                item.instance
            );

            activeEffects.RemoveAt(i);
        }
    }

    private void OnDestroy()
    {
        if (Instance == this)
            Instance = null;
    }

    private void OnValidate()
    {
        surfaceOffset = Mathf.Max(0f, surfaceOffset);
        maxActiveEffects =
            Mathf.Clamp(maxActiveEffects, 1, 200);
        maxInactivePerPrefab =
            Mathf.Clamp(maxInactivePerPrefab, 0, 100);
    }

    // ==========================================
    // 8. API GỌI TỪ PROJECTILE
    // ==========================================

    /// <summary>
    /// Giữ nguyên API cũ.
    ///
    /// isZimbo = true:
    ///   Dùng prefab Zimbo.
    ///
    /// isZimbo = false:
    ///   Dựa vào ZimboImpactSurface.
    ///
    /// Không sửa hệ thống sát thương.
    /// </summary>
    public static void PlayImpact(
        RaycastHit hit,
        bool isZimbo)
    {
        if (isZimbo)
            ZimboSfx.Play(ZimboSfx.Kind.Hit, hit.point);

        if (!Instance || !Instance.isActiveAndEnabled)
            return;

        Instance.SpawnImpact(hit, isZimbo);
    }

    private void SpawnImpact(
        RaycastHit hit,
        bool isZimbo)
    {
        if (!enableImpacts || !hit.collider)
            return;

        // Chỉ chọn loại bề mặt.
        // Không thay đổi cấu hình Particle.
        ZimboImpactSurface marker =
            hit.collider.GetComponentInParent<
                ZimboImpactSurface>();

        ZimboImpactSurfaceType surface =
            marker &&
            marker.SurfaceType != ZimboImpactSurfaceType.Default
                ? marker.SurfaceType
                : unmarkedSurface;

        ParticleSystem prefab;

        if (isZimbo)
        {
            if (!enableZimbo)
                return;

            prefab = zimboImpactPrefab;
        }
        else
        {
            if (!IsSurfaceEnabled(surface))
                return;

            prefab = GetPrefab(surface);
        }

        if (!prefab)
            prefab = defaultImpactPrefab;

        if (!prefab)
        {
            if (warnMissingPrefabs &&
                !hasWarnedMissingPrefab)
            {
                hasWarnedMissingPrefab = true;

                Debug.LogWarning(
                    "[Zimbo Impact] Chưa gán Impact Prefab.",
                    this
                );
            }

            return;
        }

        if (activeEffects.Count >= maxActiveEffects)
            return;

        ParticleSystem fx = Acquire(prefab);

        if (!fx)
            return;

        Vector3 normal = hit.normal;

        if (normal.sqrMagnitude < 0.0001f)
            normal = Vector3.up;

        Vector3 axis = prefabEmissionAxis;

        if (axis.sqrMagnitude < 0.0001f)
            axis = Vector3.up;

        // Chỉ thay đổi vị trí và hướng của
        // GameObject chứa ParticleSystem.
        // Không sửa bất kỳ module Particle nào.
        fx.transform.SetPositionAndRotation(
            hit.point +
            normal.normalized * surfaceOffset,
            Quaternion.FromToRotation(
                axis.normalized,
                normal.normalized
            )
        );

        fx.gameObject.SetActive(true);

        fx.Stop(
            true,
            ParticleSystemStopBehavior.StopEmittingAndClear
        );

        // Play(true): phát cả các Particle System con.
        // Bao gồm Fragment, Dust và Sparks
        // đã được cấu hình sẵn trong prefab.
        fx.Play(true);

        activeEffects.Add(new ActiveEffect
        {
            sourcePrefab = prefab,
            instance = fx,
            spawnFrame = Time.frameCount
        });

        if (logImpacts)
        {
            Debug.Log(
                "[Zimbo Impact] " +
                (isZimbo ? "Zimbo" : surface.ToString()) +
                " | " + hit.collider.name,
                hit.collider
            );
        }
    }

    // ==========================================
    // 9. SURFACE SELECTION
    // ==========================================

    private bool IsSurfaceEnabled(
        ZimboImpactSurfaceType type)
    {
        switch (type)
        {
            case ZimboImpactSurfaceType.Ground:
                return enableGround;

            case ZimboImpactSurfaceType.Wood:
                return enableWood;

            case ZimboImpactSurfaceType.Metal:
                return enableMetal;

            case ZimboImpactSurfaceType.Stone:
                return enableStone;

            default:
                return enableDefault;
        }
    }

    private ParticleSystem GetPrefab(
        ZimboImpactSurfaceType type)
    {
        switch (type)
        {
            case ZimboImpactSurfaceType.Ground:
                return groundImpactPrefab;

            case ZimboImpactSurfaceType.Wood:
                return woodImpactPrefab;

            case ZimboImpactSurfaceType.Metal:
                return metalImpactPrefab;

            case ZimboImpactSurfaceType.Stone:
                return stoneImpactPrefab;

            default:
                return defaultImpactPrefab;
        }
    }

    // ==========================================
    // 10. POOL
    // ==========================================

    private Queue<ParticleSystem> GetPool(
        ParticleSystem prefab)
    {
        if (!pools.TryGetValue(
            prefab,
            out Queue<ParticleSystem> pool))
        {
            pool = new Queue<ParticleSystem>();
            pools.Add(prefab, pool);
        }

        return pool;
    }

    private ParticleSystem CreateInstance(
        ParticleSystem prefab)
    {
        // Clone giữ nguyên thiết lập prefab.
        ParticleSystem instance =
            Instantiate(prefab, transform);

        instance.name = prefab.name + " (Pooled)";

        instance.Stop(
            true,
            ParticleSystemStopBehavior.StopEmittingAndClear
        );

        instance.gameObject.SetActive(false);

        return instance;
    }

    private ParticleSystem Acquire(
        ParticleSystem prefab)
    {
        Queue<ParticleSystem> pool = GetPool(prefab);

        while (pool.Count > 0)
        {
            ParticleSystem fx = pool.Dequeue();

            if (fx)
                return fx;
        }

        return CreateInstance(prefab);
    }

    private void ReturnToPool(
        ParticleSystem prefab,
        ParticleSystem fx)
    {
        if (!fx)
            return;

        fx.Stop(
            true,
            ParticleSystemStopBehavior.StopEmittingAndClear
        );

        Queue<ParticleSystem> pool = GetPool(prefab);

        if (pool.Count >= maxInactivePerPrefab)
        {
            Destroy(fx.gameObject);
            return;
        }

        fx.gameObject.SetActive(false);
        pool.Enqueue(fx);
    }
}
