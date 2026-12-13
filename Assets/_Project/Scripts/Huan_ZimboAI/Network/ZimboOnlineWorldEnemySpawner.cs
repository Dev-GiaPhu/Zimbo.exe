using System;
using System.Collections.Generic;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.AI;

/// <summary>
/// Cấu hình từng loại Zimbo được phép xuất hiện trong World.
/// </summary>
[Serializable]
public sealed class ZimboOnlineEnemySpawnEntry
{
    [Tooltip(
        "ID duy nhất và ổn định của loại Zimbo.\n" +
        "Không thay đổi ID khi đã có dữ liệu World Save."
    )]
    public string id = "zimbo_small";

    [Tooltip(
        "Prefab Zimbo Online có NetworkObject, " +
        "NetworkTransform và ZimboOnlineEnemyBridge.\n" +
        "Prefab phải được đăng ký trong Network Prefabs List."
    )]
    public NetworkObject prefab;

    [Tooltip(
        "Ngày World bắt đầu cho phép loại Zimbo này xuất hiện.\n" +
        "Day 1 là ngày đầu tiên của World.\n" +
        "Sau khi mở khóa, loại Zimbo này tiếp tục xuất hiện " +
        "trong những ngày tiếp theo."
    )]
    public int unlockDay = 1;

    [Tooltip(
        "Trọng số xuất hiện sau khi được mở khóa.\n" +
        "Ví dụ: hai loại có Weight 80 và 20 sẽ có tỷ lệ " +
        "80% và 20% khi cả hai đủ điều kiện.\n" +
        "Giá trị bằng 0 sẽ không cho phép loại này xuất hiện."
    )]
    public float spawnWeight = 1f;

    [Tooltip(
        "Số lượng tối đa của loại Zimbo này tồn tại cùng lúc.\n" +
        "Tính trên toàn bộ World đang hoạt động.\n" +
        "Giá trị 0 nghĩa là không giới hạn riêng theo loại, " +
        "nhưng vẫn chịu giới hạn tổng của Spawner."
    )]
    public int maximumAlive = 0;
}

/// <summary>
/// Server-authoritative Zimbo Spawner.
///
/// Sử dụng Player Registry, World Time, Chunk Manager
/// và World Navigation hiện có.
///
/// Client không tự sinh Zimbo.
/// </summary>
[DisallowMultipleComponent]
[DefaultExecutionOrder(1000)]
public sealed class ZimboOnlineWorldEnemySpawner : MonoBehaviour, IZimboWorldSaveParticipant
{
    [Serializable]
    private sealed class SavedEnemy
    {
        public string typeId;
        public Vector3 position;
    }

    [Serializable]
    private sealed class EnemySaveDocument
    {
        public int version = 1;
        public List<SavedEnemy> enemies = new List<SavedEnemy>();
    }

    private readonly List<SavedEnemy> pendingRestore = new List<SavedEnemy>();

    public string SaveKey => "network.online-enemies";

    [Header("1. Tham chiếu hệ thống")]

    [Tooltip(
        "Chunk Manager quản lý các Chunk đang được Server tải.\n" +
        "Spawner chỉ chọn vị trí thuộc Chunk đang tồn tại.\n" +
        "Để trống sẽ tự tìm Instance."
    )]
    [SerializeField]
    private ZimboWorldChunkManager chunkManager;

    [Tooltip(
        "World Navigation chứa dữ liệu ô đi được của Chunk.\n" +
        "Dùng để loại bỏ vị trí nằm trong công trình hoặc vật cản.\n" +
        "Để trống sẽ tự tìm Instance."
    )]
    [SerializeField]
    private ZimboWorldNavigation worldNavigation;

    [Tooltip(
        "Đồng hồ World gốc trên Server.\n" +
        "Dùng ngày World để xác định loại Zimbo đã mở khóa.\n" +
        "Để trống sẽ tự tìm Instance."
    )]
    [SerializeField]
    private ZimboWorldTime worldTime;

    [Header("2. Thư viện Zimbo")]

    [Tooltip(
        "Danh sách các loại Zimbo được phép sinh trong World.\n" +
        "Mỗi loại có Prefab, ngày mở khóa, trọng số " +
        "và giới hạn số lượng riêng."
    )]
    [SerializeField]
    private ZimboOnlineEnemySpawnEntry[] enemyTypes =
        new ZimboOnlineEnemySpawnEntry[0];

    [Header("3. Số lượng và tần suất")]

    [Tooltip(
        "Giới hạn tổng số Zimbo do Spawner quản lý.\n" +
        "Tính chung cho toàn bộ Player và tất cả loại Zimbo.\n" +
        "Tăng giá trị sẽ tăng tải AI, Physics và Network."
    )]
    [SerializeField]
    private int maximumWorldEnemies = 100;

    [Tooltip(
        "Số Zimbo mục tiêu quanh mỗi Player còn sống.\n" +
        "Nếu vùng của nhiều Player chồng nhau, " +
        "Zimbo hiện có sẽ được tính chung trong các vùng đó.\n" +
        "Không vượt quá giới hạn tổng của World."
    )]
    [SerializeField]
    private int targetEnemiesPerPlayer = 12;

    [Tooltip(
        "Thời gian giữa hai đợt kiểm tra sinh Zimbo.\n" +
        "Đơn vị: giây thực.\n" +
        "Giá trị nhỏ giúp bổ sung Zimbo nhanh hơn " +
        "nhưng tăng chi phí xử lý trên Server."
    )]
    [SerializeField]
    private float spawnInterval = 2f;

    [Tooltip(
        "Số Zimbo tối đa được tạo trong một đợt kiểm tra.\n" +
        "Giới hạn để tránh Instantiate và Network Spawn " +
        "quá nhiều đối tượng cùng lúc."
    )]
    [SerializeField]
    private int maximumSpawnsPerCycle = 3;

    [Header("3b. Mật độ (cân bằng v2)")]

    [Tooltip("Nhân số Zimbo mục tiêu quanh mỗi Player (1 = như cũ).")]
    [Min(0.1f)]
    [SerializeField]
    private float populationScale = 1.6f;

    [Tooltip("Nhân tốc độ bổ sung Zimbo (chia nhỏ Spawn Interval, 1 = như cũ).")]
    [Min(0.1f)]
    [SerializeField]
    private float spawnRateScale = 1.6f;

    [Tooltip(
        "Giới hạn tổng tối thiểu: nếu Maximum World Enemies nhỏ hơn số này " +
        "thì dùng số này (World cũ đặt 10 quá ít).")]
    [Min(0)]
    [SerializeField]
    private int minimumWorldCap = 40;

    [Tooltip("Trần cứng vì hiệu năng (AI, Physics, Network). Không bao giờ vượt.")]
    [Min(1)]
    [SerializeField]
    private int performanceCap = 64;

    [Header("Áp lực sinh tồn")]

    [Tooltip("Nhân thêm số Zimbo quanh mỗi Player (chồng lên Population Scale). Tăng để game căng hơn.")]
    [Min(0.1f)]
    [SerializeField]
    private float survivalPressure = 1.8f;

    [Tooltip("Nhân thêm tốc độ bổ sung Zimbo (chồng lên Spawn Rate Scale).")]
    [Min(0.1f)]
    [SerializeField]
    private float survivalSpawnSpeed = 1.6f;

    [Tooltip("Số Zimbo tối thiểu được sinh thêm mỗi đợt.")]
    [Min(1)]
    [SerializeField]
    private int survivalSpawnsPerCycle = 5;

    [Tooltip("Trần tổng số Zimbo khi bật áp lực sinh tồn (vẫn giới hạn vì hiệu năng).")]
    [Min(1)]
    [SerializeField]
    private int survivalWorldCap = 100;

    /// <summary>Giới hạn tổng thật sự đang dùng.</summary>
    private int WorldCap =>
        maximumWorldEnemies <= 0
            ? 0
            : Mathf.Min(
                Mathf.Max(1, performanceCap),
                Mathf.Max(maximumWorldEnemies, Mathf.Max(minimumWorldCap, survivalWorldCap)));

    private int SpawnsPerCycle => Mathf.Max(maximumSpawnsPerCycle, survivalSpawnsPerCycle);

    [Tooltip(
        "Số lần thử tìm vị trí cho mỗi Zimbo.\n" +
        "Nếu không tìm được vị trí hợp lệ, " +
        "Spawner bỏ qua và thử lại ở đợt sau."
    )]
    [SerializeField]
    private int positionAttempts = 20;

    [Header("4. Phạm vi xuất hiện")]

    [Tooltip(
        "Khoảng cách tối thiểu từ vị trí Spawn " +
        "đến bất kỳ Player còn sống nào.\n" +
        "Đơn vị Unity trên mặt phẳng XZ.\n" +
        "Ngăn Zimbo xuất hiện ngay cạnh Player."
    )]
    [SerializeField]
    private float minimumSpawnDistance = 10f;

    [Tooltip(
        "Khoảng cách tối đa tìm vị trí Spawn quanh Player.\n" +
        "Đơn vị Unity trên mặt phẳng XZ.\n" +
        "Vị trí vẫn phải nằm trong Chunk đang được tải."
    )]
    [SerializeField]
    private float maximumSpawnDistance = 22f;

    [Tooltip(
        "Bán kính tính số Zimbo đang tồn tại quanh Player.\n" +
        "Khi đủ số lượng mục tiêu trong bán kính này, " +
        "Spawner không bổ sung thêm cho Player đó."
    )]
    [SerializeField]
    private float populationRadius = 26f;

    [Tooltip(
        "Khoảng cách tối thiểu giữa hai Zimbo khi Spawn.\n" +
        "Giúp tránh nhiều Zimbo xuất hiện chồng lên nhau."
    )]
    [SerializeField]
    private float enemySeparation = 1.5f;

    [Header("5. Kiểm tra địa hình")]

    [Tooltip(
        "Các Layer đại diện cho mặt đất hợp lệ của World.\n" +
        "Sử dụng NavGround của dự án.\n" +
        "Spawner Raycast xuống để xác nhận có mặt đất thật."
    )]
    [SerializeField]
    private LayerMask groundLayers;

    [Tooltip(
        "Các Layer không được phép chồng lên Zimbo khi Spawn.\n" +
        "Bao gồm công trình, vật cản, Player và Zimbo.\n" +
        "Không đưa Layer mặt đất vào đây."
    )]
    [SerializeField]
    private LayerMask blockingLayers;

    [Tooltip(
        "Độ cao bắt đầu Raycast tính từ vị trí dự kiến.\n" +
        "Đơn vị Unity. Tăng nếu địa hình có chênh lệch độ cao."
    )]
    [SerializeField]
    private float groundProbeHeight = 5f;

    [Tooltip(
        "Khoảng cách Raycast tối đa để tìm mặt đất.\n" +
        "Đơn vị Unity."
    )]
    [SerializeField]
    private float groundProbeDistance = 12f;

    [Tooltip(
        "Bán kính tìm điểm NavMesh gần vị trí dự kiến.\n" +
        "Không nên quá lớn vì có thể làm điểm Spawn " +
        "dịch sang vị trí ngoài phạm vi mong muốn."
    )]
    [SerializeField]
    private float navMeshSearchRadius = 1f;

    [Tooltip(
        "Bán kính Capsule dùng kiểm tra vật cản.\n" +
        "Điều chỉnh theo kích thước Collider lớn nhất " +
        "của các Zimbo đang dùng."
    )]
    [SerializeField]
    private float clearanceRadius = 0.4f;

    [Tooltip(
        "Chiều cao Capsule dùng kiểm tra khoảng trống Spawn.\n" +
        "Điều chỉnh theo chiều cao Collider của Zimbo."
    )]
    [SerializeField]
    private float clearanceHeight = 1.8f;

    [Header("6. Debug")]

    [Tooltip(
        "In Console khi Server sinh Zimbo thành công.\n" +
        "Bao gồm loại, ngày World, vị trí và tổng số lượng."
    )]
    [SerializeField]
    private bool logSpawnEvents = false;

    private sealed class EnemyRecord
    {
        public NetworkObject instance;
        public ZimboEnemyHealth health;
        public string typeId;
    }

    private readonly List<EnemyRecord> activeEnemies =
        new List<EnemyRecord>();

    private readonly List<
        ZimboOnlinePlayerRegistry.PlayerEntry> players =
        new List<ZimboOnlinePlayerRegistry.PlayerEntry>();

    private readonly List<ZimboOnlineEnemySpawnEntry>
        eligibleTypes =
            new List<ZimboOnlineEnemySpawnEntry>();

    private readonly HashSet<string> validatedIds =
        new HashSet<string>(StringComparer.Ordinal);

    private static readonly DateTime WorldStartDate =
        new DateTime(2050, 1, 1);

    [Header("7. Đêm / Blood Moon / Độ khó theo ngày")]

    [Tooltip("Nhân số Zimbo mỗi Player vào ban đêm.")]
    [Min(1f)]
    [SerializeField]
    private float nightMultiplier = 1.4f;

    [Tooltip("Nhân số Zimbo mỗi Player trong đêm Blood Moon.")]
    [Min(1f)]
    [SerializeField]
    private float bloodMoonMultiplier = 2.5f;

    [Tooltip("Blood Moon: chia thời gian giữa các lượt Spawn (2 = nhanh gấp đôi).")]
    [Min(1f)]
    [SerializeField]
    private float bloodMoonSpawnSpeed = 2f;

    [Tooltip("Mỗi ngày World tăng thêm tỉ lệ này số Zimbo (0.08 = +8%/ngày).")]
    [Min(0f)]
    [SerializeField]
    private float perDayGrowth = 0.08f;

    [Header("Khởi đầu an toàn (mới vào World)")]

    [Tooltip("Số giây đầu sau khi vào World không sinh Zimbo mới (Zimbo đã lưu vẫn được khôi phục).")]
    [Min(0f)]
    [SerializeField]
    private float startGraceSeconds = 40f;

    [Tooltip("Sau thời gian an toàn, số Zimbo mục tiêu tăng dần từ Start Population trong khoảng thời gian này (giây).")]
    [Min(0f)]
    [SerializeField]
    private float startRampSeconds = 240f;

    [Tooltip("Tỉ lệ số Zimbo mục tiêu ngay khi hết thời gian an toàn (0.15 = 15% so với bình thường).")]
    [Range(0f, 1f)]
    [SerializeField]
    private float startPopulation = 0.15f;

    private float sessionStartAt = -1f;

    // Hệ số số lượng Zimbo theo thời gian từ lúc vào World: 0 trong lúc an toàn, rồi tăng dần tới 1.
    private float StartRamp()
    {
        float elapsed = Time.unscaledTime - sessionStartAt - startGraceSeconds;
        if (elapsed < 0f)
            return 0f;
        if (startRampSeconds <= 0f)
            return 1f;
        float k = Mathf.Clamp01(elapsed / startRampSeconds);
        return Mathf.Lerp(startPopulation, 1f, k * k);
    }

    [Tooltip("Giới hạn hệ số tăng theo ngày.")]
    [Min(1f)]
    [SerializeField]
    private float maxDayMultiplier = 2.5f;

    [Header("Blood Moon: tăng sức mạnh Zimbo (ADV-DF-36)")]

    [Tooltip("Hệ số máu của Zimbo sinh ra trong đêm Blood Moon.")]
    [Min(1f)]
    [SerializeField]
    private float bloodMoonHealthMultiplier = 1.5f;

    [Tooltip("Hệ số sát thương của Zimbo sinh ra trong đêm Blood Moon.")]
    [Min(1f)]
    [SerializeField]
    private float bloodMoonDamageMultiplier = 1.3f;

    [Tooltip("Hệ số tốc độ của Zimbo sinh ra trong đêm Blood Moon.")]
    [Min(1f)]
    [SerializeField]
    private float bloodMoonSpeedMultiplier = 1.2f;

    private void ApplyBloodMoonBuff(NetworkObject enemy)
    {
        if (!enemy || !worldTime || !worldTime.IsBloodMoonNight)
            return;

        ZimboEnemyHealth health = enemy.GetComponent<ZimboEnemyHealth>();
        if (health) health.ApplyHealthMultiplier(bloodMoonHealthMultiplier);

        ZimboEnemyMovement movement = enemy.GetComponent<ZimboEnemyMovement>();
        if (movement) movement.ApplySpeedMultiplier(bloodMoonSpeedMultiplier);

        ZimboEnemyAttack attack = enemy.GetComponent<ZimboEnemyAttack>();
        if (attack) attack.ApplyDamageMultiplier(bloodMoonDamageMultiplier);

        ZimboAxeCombat axe = enemy.GetComponent<ZimboAxeCombat>();
        if (axe) axe.ApplyDamageMultiplier(bloodMoonDamageMultiplier);
    }

    private float IntensityMultiplier(int worldDay)
    {
        float multiplier = Mathf.Min(maxDayMultiplier, 1f + perDayGrowth * Mathf.Max(0, worldDay - 1));

        if (worldTime && worldTime.IsBloodMoonNight)
            multiplier *= bloodMoonMultiplier;
        else if (worldTime && worldTime.IsNighttime)
            multiplier *= nightMultiplier;

        return multiplier;
    }

    private NetworkManager networkManager;

    private float nextSpawnAt;
    private int nextPlayerIndex;
    private bool configurationValid;

    public int ActiveEnemyCount => activeEnemies.Count;

    // ==================================================
    // ADMIN (Server)
    // ==================================================

    /// <summary>Admin: tạm dừng sinh Zimbo tự nhiên (Zimbo đang có vẫn hoạt động).</summary>
    public static bool AdminSpawningPaused;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetAdminStatics()
    {
        AdminSpawningPaused = false;
    }

    /// <summary>ID các loại Zimbo có thể triệu hồi (cả Client đọc được vì Spawner nằm trong Scene).</summary>
    public void CopyEnemyTypeIds(List<string> output)
    {
        output.Clear();

        if (enemyTypes == null)
            return;

        foreach (ZimboOnlineEnemySpawnEntry entry in enemyTypes)
        {
            if (entry != null && entry.prefab && !string.IsNullOrEmpty(entry.id) && !output.Contains(entry.id))
                output.Add(entry.id);
        }
    }

    /// <summary>
    /// Admin: triệu hồi Zimbo quanh một điểm. typeId rỗng = chọn ngẫu nhiên.
    /// Bỏ qua ngày mở khóa, giới hạn số lượng và khoảng cách an toàn với Player.
    /// Trả về số Zimbo sinh được.
    /// </summary>
    public int AdminSpawnServer(string typeId, Vector3 center, int count, out string error)
    {
        error = null;
        ResolveReferences();

        if (!networkManager || !networkManager.IsServer)
        {
            error = "Server is not running";
            return 0;
        }

        if (!chunkManager || !worldNavigation)
        {
            error = "World is not ready";
            return 0;
        }

        List<ZimboOnlineEnemySpawnEntry> candidates = new List<ZimboOnlineEnemySpawnEntry>();

        foreach (ZimboOnlineEnemySpawnEntry entry in enemyTypes)
        {
            if (entry == null || !entry.prefab || string.IsNullOrEmpty(entry.id))
                continue;

            if (string.IsNullOrEmpty(typeId) ||
                string.Equals(entry.id, typeId, StringComparison.OrdinalIgnoreCase))
            {
                candidates.Add(entry);
            }
        }

        if (candidates.Count == 0)
        {
            error = "Unknown Zimbo type: " + typeId;
            return 0;
        }

        int spawned = 0;
        int day = worldTime && worldTime.IsInitialized
            ? Mathf.Max(1, (int)(worldTime.TotalWorldSeconds / 86400d) + 1)
            : 1;

        for (int i = 0; i < Mathf.Clamp(count, 1, 50); i++)
        {
            ZimboOnlineEnemySpawnEntry type = candidates[UnityEngine.Random.Range(0, candidates.Count)];

            if (!TryFindAdminSpawnPosition(center, out Vector3 position))
                continue;

            if (SpawnEnemy(type, position, day))
                spawned++;
        }

        if (spawned == 0)
            error = "No free walkable ground near the target";

        return spawned;
    }

    /// <summary>Admin: giết mọi Zimbo (radius &lt;= 0 = toàn World). Trả về số Zimbo bị giết.</summary>
    public int AdminKillServer(Vector3 center, float radius)
    {
        if (!networkManager || !networkManager.IsServer)
            return 0;

        RemoveDestroyedEnemies();

        int killed = 0;
        float squared = radius * radius;

        foreach (EnemyRecord enemy in new List<EnemyRecord>(activeEnemies))
        {
            if (!IsAlive(enemy) || !enemy.health)
                continue;

            if (radius > 0f &&
                PlanarDistanceSquared(center, enemy.instance.transform.position) > squared)
            {
                continue;
            }

            enemy.health.TakeDamage(enemy.health.MaxHealth * 100f + 100000f);
            killed++;
        }

        return killed;
    }

    private bool TryFindAdminSpawnPosition(Vector3 center, out Vector3 result)
    {
        result = default;

        for (int i = 0; i < Mathf.Max(8, positionAttempts); i++)
        {
            float angle = UnityEngine.Random.Range(0f, Mathf.PI * 2f);
            float distance = UnityEngine.Random.Range(3f, 9f);
            Vector3 candidate = center + new Vector3(Mathf.Cos(angle) * distance, 0f, Mathf.Sin(angle) * distance);

            if (!IsLoadedAndWalkable(candidate))
                continue;

            Vector3 point = candidate;

            if (Physics.Raycast(
                    candidate + Vector3.up * groundProbeHeight,
                    Vector3.down,
                    out RaycastHit groundHit,
                    groundProbeDistance,
                    groundLayers,
                    QueryTriggerInteraction.Ignore))
            {
                point = groundHit.point;
            }

            if (NavMesh.SamplePosition(point, out NavMeshHit navHit, Mathf.Max(0.5f, navMeshSearchRadius), NavMesh.AllAreas))
                point = navHit.position;

            if (!IsLoadedAndWalkable(point) || !HasClearance(point))
                continue;

            result = point;
            return true;
        }

        return false;
    }

    private void Awake()
    {
        ResolveReferences();
        configurationValid = ValidateConfiguration();
    }

    private void ResolveReferences()
    {
        if (!networkManager)
            networkManager = NetworkManager.Singleton;

        if (!chunkManager)
            chunkManager = ZimboWorldChunkManager.Instance;

        if (!worldNavigation)
            worldNavigation = ZimboWorldNavigation.Instance;

        if (!worldTime)
            worldTime = ZimboWorldTime.Instance;
    }

    private bool ValidateConfiguration()
    {
        validatedIds.Clear();

        if (enemyTypes == null || enemyTypes.Length == 0)
        {
            Debug.LogError(
                "[Zimbo World Spawner] Chưa cấu hình thư viện Zimbo.",
                this
            );

            return false;
        }

        foreach (ZimboOnlineEnemySpawnEntry entry in enemyTypes)
        {
            if (entry == null ||
                string.IsNullOrWhiteSpace(entry.id) ||
                !entry.prefab)
            {
                Debug.LogError(
                    "[Zimbo World Spawner] Loại Zimbo thiếu ID hoặc Prefab.",
                    this
                );

                return false;
            }

            if (!validatedIds.Add(entry.id))
            {
                Debug.LogError(
                    "[Zimbo World Spawner] Trùng ID: " + entry.id,
                    this
                );

                return false;
            }

            if (!entry.prefab.GetComponent<ZimboOnlineEnemyBridge>() ||
                !entry.prefab.GetComponent<ZimboEnemyHealth>() ||
                !entry.prefab.GetComponent<NavMeshAgent>())
            {
                Debug.LogError(
                    "[Zimbo World Spawner] Prefab thiếu component: " +
                    entry.id,
                    this
                );

                return false;
            }
        }

        return true;
    }

    private void Update()
    {
        ResolveReferences();

        // Chỉ Server được quyết định sinh Zimbo.
        if (!networkManager ||
            !networkManager.IsListening ||
            !networkManager.IsServer ||
            !configurationValid)
        {
            // Thoát phiên: lần vào World sau tính lại thời gian an toàn.
            sessionStartAt = -1f;
            return;
        }

        if (!chunkManager ||
            !worldNavigation ||
            !worldTime ||
            !worldTime.IsInitialized)
        {
            return;
        }

        RestoreSavedEnemies();

        if (sessionStartAt < 0f)
            sessionStartAt = Time.unscaledTime;

        if (AdminSpawningPaused)
            return;

        if (Time.unscaledTime < nextSpawnAt)
            return;

        nextSpawnAt =
            Time.unscaledTime +
            Mathf.Max(0.01f, spawnInterval) /
            (Mathf.Max(0.1f, spawnRateScale) * Mathf.Max(0.1f, survivalSpawnSpeed) *
             (worldTime.IsBloodMoonNight ? bloodMoonSpawnSpeed : 1f));

        RunSpawnCycle();
    }

    private void RestoreSavedEnemies()
    {
        if (pendingRestore.Count == 0 || !networkManager.IsServer)
            return;

        int day = Mathf.Max(1, (worldTime.CurrentDateTime.Date - WorldStartDate).Days + 1);
        for (int i = pendingRestore.Count - 1; i >= 0; i--)
        {
            SavedEnemy saved = pendingRestore[i];
            ZimboOnlineEnemySpawnEntry type = Array.Find(enemyTypes, x => x != null && x.id == saved.typeId && x.prefab);
            if (type == null)
            {
                pendingRestore.RemoveAt(i);
                continue;
            }

            if (!NavMesh.SamplePosition(saved.position, out NavMeshHit hit, Mathf.Max(2f, navMeshSearchRadius * 4f), NavMesh.AllAreas))
                continue;

            if (!SpawnEnemy(type, hit.position, day))
                continue;

            pendingRestore.RemoveAt(i);
        }
    }

    public string CaptureWorldState()
    {
        RemoveDestroyedEnemies();
        EnemySaveDocument document = new EnemySaveDocument();
        foreach (EnemyRecord enemy in activeEnemies)
        {
            if (!IsAlive(enemy))
                continue;

            document.enemies.Add(new SavedEnemy
            {
                typeId = enemy.typeId,
                position = enemy.instance.transform.position
            });
        }

        // Giữ cả Zimbo chờ Chunk/NavMesh tải xong sau khi World mở lại.
        document.enemies.AddRange(pendingRestore);

        return JsonUtility.ToJson(document);
    }

    public void ApplyWorldState(string json)
    {
        EnemySaveDocument document = JsonUtility.FromJson<EnemySaveDocument>(json);
        if (document == null || document.version != 1 || document.enemies == null)
            throw new InvalidOperationException("Enemy Save không hợp lệ.");

        pendingRestore.Clear();
        pendingRestore.AddRange(document.enemies);
    }

    public void InitializeForNewWorld()
    {
        pendingRestore.Clear();
        sessionStartAt = -1f;
    }

    private void RunSpawnCycle()
    {
        RemoveDestroyedEnemies();

        int worldCap = WorldCap;

        if (worldCap <= 0 ||
            activeEnemies.Count >= worldCap)
        {
            return;
        }

        // Tái sử dụng Registry thay vì tìm toàn bộ Player
        // trong Scene mỗi lần Spawn.
        ZimboOnlinePlayerRegistry.CopyServerPlayersTo(players);

        for (int i = players.Count - 1; i >= 0; i--)
        {
            if (!players[i].IsValid ||
                !players[i].Transform)
            {
                players.RemoveAt(i);
            }
        }

        if (players.Count == 0)
            return;

        int worldDay = Mathf.Max(
            1,
            (worldTime.CurrentDateTime.Date -
             WorldStartDate).Days + 1
        );

        int spawnedThisCycle = 0;

        // Round-robin giúp nhiều Player đều có cơ hội
        // được bổ sung Zimbo thay vì ưu tiên Player đầu tiên.
        for (int i = 0; i < players.Count; i++)
        {
            if (spawnedThisCycle >= SpawnsPerCycle ||
                activeEnemies.Count >= worldCap)
            {
                break;
            }

            int index =
                (nextPlayerIndex + i) % players.Count;

            Transform player = players[index].Transform;

            int existingEnemies =
                CountEnemiesAround(player.position);

            // Blood Moon không giảm theo khởi đầu an toàn.
            float ramp = worldTime.IsBloodMoonNight ? 1f : StartRamp();
            int missing =
                Mathf.RoundToInt(targetEnemiesPerPlayer * populationScale * survivalPressure * IntensityMultiplier(worldDay) * ramp) - existingEnemies;

            while (missing > 0 &&
                   spawnedThisCycle < SpawnsPerCycle &&
                   activeEnemies.Count < worldCap)
            {
                ZimboOnlineEnemySpawnEntry type =
                    SelectEnemyType(worldDay);

                if (type == null)
                    break;

                if (!TryFindSpawnPosition(
                    player.position,
                    out Vector3 position))
                {
                    break;
                }

                if (!SpawnEnemy(type, position, worldDay))
                    break;

                missing--;
                spawnedThisCycle++;
            }
        }

        nextPlayerIndex =
            (nextPlayerIndex + 1) % players.Count;
    }

    private ZimboOnlineEnemySpawnEntry SelectEnemyType(
        int worldDay)
    {
        eligibleTypes.Clear();

        double totalWeight = 0d;

        foreach (ZimboOnlineEnemySpawnEntry type in enemyTypes)
        {
            if (type == null ||
                !type.prefab ||
                worldDay < type.unlockDay ||
                type.spawnWeight <= 0f ||
                float.IsNaN(type.spawnWeight) ||
                float.IsInfinity(type.spawnWeight))
            {
                continue;
            }

            if (type.maximumAlive > 0 &&
                CountAliveOfType(type.id) >= type.maximumAlive)
            {
                continue;
            }

            eligibleTypes.Add(type);
            totalWeight += type.spawnWeight;
        }

        if (eligibleTypes.Count == 0 ||
            totalWeight <= 0d)
        {
            return null;
        }

        double roll =
            UnityEngine.Random.value * totalWeight;

        foreach (ZimboOnlineEnemySpawnEntry type
                 in eligibleTypes)
        {
            roll -= type.spawnWeight;

            if (roll <= 0d)
                return type;
        }

        return eligibleTypes[eligibleTypes.Count - 1];
    }

    private bool TryFindSpawnPosition(
        Vector3 playerPosition,
        out Vector3 result)
    {
        result = default;

        float minDistance =
            Mathf.Max(0f, minimumSpawnDistance);

        float maxDistance =
            Mathf.Max(minDistance, maximumSpawnDistance);

        if (maxDistance <= 0f)
            return false;

        for (int i = 0; i < positionAttempts; i++)
        {
            float angle =
                UnityEngine.Random.Range(0f, Mathf.PI * 2f);

            // Căn bậc hai giúp phân bố đều theo diện tích
            // của vùng hình vành khăn quanh Player.
            float distance = Mathf.Sqrt(
                UnityEngine.Random.Range(
                    minDistance * minDistance,
                    maxDistance * maxDistance
                )
            );

            Vector3 candidate = playerPosition +
                new Vector3(
                    Mathf.Cos(angle) * distance,
                    0f,
                    Mathf.Sin(angle) * distance
                );

            if (!IsLoadedAndWalkable(candidate))
                continue;

            // Xác nhận mặt đất vật lý thật sự tồn tại.
            Vector3 rayOrigin =
                candidate +
                Vector3.up * groundProbeHeight;

            if (!Physics.Raycast(
                rayOrigin,
                Vector3.down,
                out RaycastHit groundHit,
                groundProbeDistance,
                groundLayers,
                QueryTriggerInteraction.Ignore))
            {
                continue;
            }

            if (!NavMesh.SamplePosition(
                groundHit.point,
                out NavMeshHit navHit,
                Mathf.Max(0.01f, navMeshSearchRadius),
                NavMesh.AllAreas))
            {
                continue;
            }

            Vector3 finalPosition = navHit.position;

            // Kiểm tra lại sau khi NavMesh điều chỉnh vị trí.
            if (!IsLoadedAndWalkable(finalPosition))
                continue;

            if (PlanarDistanceSquared(
                    finalPosition,
                    playerPosition) >
                maxDistance * maxDistance)
            {
                continue;
            }

            if (IsTooCloseToAnyPlayer(
                finalPosition,
                minDistance))
            {
                continue;
            }

            if (IsTooCloseToEnemy(finalPosition))
                continue;

            if (!HasClearance(finalPosition))
                continue;

            result = finalPosition;
            return true;
        }

        return false;
    }

    private bool IsLoadedAndWalkable(Vector3 position)
    {
        Vector2Int coordinate =
            chunkManager.WorldToChunkCoordinate(position);

        if (!chunkManager.TryGetLoadedChunk(
            coordinate,
            out GameObject chunk))
        {
            return false;
        }

        return chunk &&
               worldNavigation.IsWalkable(position);
    }

    private bool HasClearance(Vector3 position)
    {
        float radius =
            Mathf.Max(0.01f, clearanceRadius);

        float height =
            Mathf.Max(radius * 2f, clearanceHeight);

        Vector3 bottom =
            position + Vector3.up * radius;

        Vector3 top =
            position + Vector3.up * (height - radius);

        return !Physics.CheckCapsule(
            bottom,
            top,
            radius,
            blockingLayers,
            QueryTriggerInteraction.Ignore
        );
    }

    private bool IsTooCloseToAnyPlayer(
        Vector3 position,
        float distance)
    {
        float squaredDistance = distance * distance;

        foreach (var player in players)
        {
            if (!player.IsValid || !player.Transform)
                continue;

            if (PlanarDistanceSquared(
                    position,
                    player.Transform.position) <
                squaredDistance)
            {
                return true;
            }
        }

        return false;
    }

    private bool IsTooCloseToEnemy(Vector3 position)
    {
        float distance =
            Mathf.Max(0f, enemySeparation);

        float squaredDistance = distance * distance;

        foreach (EnemyRecord enemy in activeEnemies)
        {
            if (!enemy.instance ||
                !enemy.instance.IsSpawned)
            {
                continue;
            }

            if (PlanarDistanceSquared(
                    position,
                    enemy.instance.transform.position) <
                squaredDistance)
            {
                return true;
            }
        }

        return false;
    }

    private bool SpawnEnemy(
        ZimboOnlineEnemySpawnEntry type,
        Vector3 position,
        int worldDay)
    {
        if (!networkManager || !networkManager.IsServer)
            return false;

        NetworkObject enemy = null;

        try
        {
            enemy = Instantiate(
                type.prefab,
                position,
                Quaternion.identity
            );

            ApplyBloodMoonBuff(enemy);

            // NGO tự tạo bản sao tương ứng trên Client.
            // Không cho Client Instantiate thêm Zimbo.
            enemy.Spawn(true);

            activeEnemies.Add(
                new EnemyRecord
                {
                    instance = enemy,
                    health = enemy.GetComponent<ZimboEnemyHealth>(),
                    typeId = type.id
                }
            );
        }
        catch (Exception exception)
        {
            if (enemy)
            {
                if (enemy.IsSpawned)
                    enemy.Despawn(true);
                else
                    Destroy(enemy.gameObject);
            }

            Debug.LogError(
                "[Zimbo World Spawner] Spawn thất bại: " +
                type.id + "\n" + exception,
                this
            );

            return false;
        }

        if (logSpawnEvents)
        {
            Debug.Log(
                "[Zimbo World Spawner] " +
                type.id +
                " | Day=" + worldDay +
                " | Position=" + position +
                " | Total=" + activeEnemies.Count,
                this
            );
        }

        return true;
    }

    private int CountEnemiesAround(Vector3 position)
    {
        float radius =
            Mathf.Max(0f, populationRadius);

        float squaredRadius = radius * radius;

        int count = 0;

        foreach (EnemyRecord enemy in activeEnemies)
        {
            if (!IsAlive(enemy))
                continue;

            if (PlanarDistanceSquared(
                    position,
                    enemy.instance.transform.position) <=
                squaredRadius)
            {
                count++;
            }
        }

        return count;
    }

    private int CountAliveOfType(string typeId)
    {
        int count = 0;

        foreach (EnemyRecord enemy in activeEnemies)
        {
            if (enemy.typeId == typeId &&
                IsAlive(enemy))
            {
                count++;
            }
        }

        return count;
    }

    private static bool IsAlive(EnemyRecord enemy)
    {
        return enemy.instance &&
               enemy.instance.IsSpawned &&
               enemy.health &&
               !enemy.health.IsDead;
    }

    private void RemoveDestroyedEnemies()
    {
        // Không tự xóa Zimbo vừa chết.
        // EnemyHealth chịu trách nhiệm hoàn tất Death Animation
        // và hiệu ứng biến mất trước khi NGO Despawn.
        for (int i = activeEnemies.Count - 1; i >= 0; i--)
        {
            EnemyRecord enemy = activeEnemies[i];

            if (!enemy.instance ||
                !enemy.instance.IsSpawned)
            {
                activeEnemies.RemoveAt(i);
            }
        }
    }

    private static float PlanarDistanceSquared(
        Vector3 first,
        Vector3 second)
    {
        float x = first.x - second.x;
        float z = first.z - second.z;

        return x * x + z * z;
    }
}
