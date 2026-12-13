
using System;
using System.Collections.Generic;
using Unity.Netcode;
using UnityEngine;

/// <summary>
/// Server quản lý vị trí xuất hiện của Player trong World thật.
///
/// Chỉ Server được:
/// - Chọn điểm Spawn.
/// - Xác nhận ô Navigation có thể đi được.
/// - Kiểm tra mặt đất, công trình và Player khác.
/// - Khôi phục vị trí được lưu trên Server.
/// - Bật di chuyển sau khi Chunk đã sẵn sàng.
///
/// Client không được tự gửi tọa độ để dịch chuyển.
/// </summary>
[DisallowMultipleComponent]
[DefaultExecutionOrder(680)]
public sealed class ZimboOnlineWorldSpawnDirector : MonoBehaviour, IZimboWorldSaveParticipant
{
    [Serializable]
    private sealed class StarterLootDocument
    {
        public int version = 1;
        public bool pistolSpawned;
        public bool ammoSpawned;
    }

    private sealed class PendingPlacement
    {
        public Vector3 Requested;
        public Vector3 Candidate;

        public bool HasRequest;
        public bool HasCandidate;

        public bool MovementEnabledBeforeHold;
        public bool ControllerEnabledBeforeHold;

        public float NextSearchAt;
        public float BeganAt;
    }

    public static ZimboOnlineWorldSpawnDirector Instance
    {
        get;
        private set;
    }

    [Header("1. World thật")]

    [Tooltip(
        "Chunk Manager chính thức của World.\n" +
        "Quản lý Seed, Save, Chunk ID và Streaming.\n" +
        "Để trống sẽ tự tìm."
    )]
    [SerializeField]
    private ZimboWorldChunkManager chunkManager;

    [Tooltip(
        "Hệ thống World Navigation đã Bake dữ liệu " +
        "các ô có thể đi được cho từng loại Chunk.\n" +
        "Để trống sẽ tự tìm."
    )]
    [SerializeField]
    private ZimboWorldNavigation worldNavigation;

    [Tooltip(
        "Hệ thống lưu World của Dedicated Server.\n" +
        "Chỉ Server được quyết định dữ liệu gameplay.\n" +
        "Để trống sẽ tự tìm."
    )]
    [SerializeField]
    private ZimboWorldSaveSystem worldSave;

    [Header("2. Spawn trong World")]

    [Tooltip(
        "Tọa độ Chunk xuất phát khi Player mới kết nối " +
        "và chưa có vị trí Save.\n" +
        "X/Z là tọa độ Chunk, không phải World Position.\n" +
        "(0,0) là Chunk đầu tiên."
    )]
    [SerializeField]
    private Vector2Int firstSpawnChunk = Vector2Int.zero;

    [Tooltip(
        "Số vòng Chunk tối đa được tìm kiếm " +
        "khi Chunk ban đầu không có điểm phù hợp.\n" +
        "Giá trị thử nghiệm: 4.\n" +
        "Tăng để cho phép tìm vị trí xa hơn."
    )]
    [Min(0)]
    [SerializeField]
    private int maximumSearchChunkRadius = 4;

    [Tooltip(
        "Giới hạn số ô Navigation kiểm tra trong mỗi Chunk.\n" +
        "0: kiểm tra toàn bộ ô.\n" +
        "Chỉ giới hạn khi dữ liệu Navigation quá lớn."
    )]
    [Min(0)]
    [SerializeField]
    private int maximumCellsPerChunk = 0;

    [Tooltip(
        "Khoảng cách tối thiểu giữa Player đang Spawn " +
        "và các Player khác.\n" +
        "Đơn vị Unity World.\n" +
        "Mặc định: 1.35."
    )]
    [Min(0.1f)]
    [SerializeField]
    private float playerSpacing = 1.35f;

    [Header("3. Kiểm tra vật cản")]

    [Tooltip(
        "Layer mặt đất của Chunk.\n" +
        "Scene hiện tại sử dụng NavGround, Layer 6.\n" +
        "Không chọn Everything để tránh tia chạm vật cản."
    )]
    [SerializeField]
    private LayerMask groundLayers = 1 << 6;

    [Tooltip(
        "Layer của công trình và các vật cản Spawn.\n" +
        "Mặc định gồm Default và NavObstacle.\n" +
        "Có thể bổ sung Layer công trình sau này."
    )]
    [SerializeField]
    private LayerMask blockingLayers =
        (1 << 0) | (1 << 7);

    [Tooltip(
        "Bán kính cần có khoảng trống quanh Player.\n" +
        "Đơn vị Unity World.\n" +
        "Mặc định: 0.34, khớp CharacterController."
    )]
    [Min(0.1f)]
    [SerializeField]
    private float bodyRadius = 0.34f;

    [Tooltip(
        "Chiều cao vùng trống cần thiết khi Spawn.\n" +
        "Đơn vị Unity World.\n" +
        "Mặc định: 1, khớp CharacterController."
    )]
    [Min(0.2f)]
    [SerializeField]
    private float bodyHeight = 1f;

    [Tooltip(
        "Độ cao bắt đầu Raycast để tìm mặt đất.\n" +
        "Đơn vị Unity World.\n" +
        "Tăng nếu địa hình Chunk có chênh lệch Y lớn."
    )]
    [Min(0.5f)]
    [SerializeField]
    private float groundProbeHeight = 4f;

    [Tooltip(
        "Độ cao cộng vào vị trí gốc Player " +
        "so với bề mặt Collider của Chunk.\n" +
        "Mặc định: 0.02 Unity Unit."
    )]
    [SerializeField]
    private float spawnHeightOffset = 0.02f;

    [Header("4. Chờ Chunk và phiên Client")]

    [Tooltip(
        "Số giây chờ Client đăng ký mã phiên.\n" +
        "Nếu Client không đăng ký được do token trùng " +
        "hoặc RPC không thành công, Server cho phép Spawn mới " +
        "trên World để Player không bị khóa di chuyển mãi.\n" +
        "Không khôi phục Save từ token chưa xác thực.\n" +
        "Mặc định: 2 giây thực."
    )]
    [Min(0.1f)]
    [SerializeField]
    private float registrationFallbackSeconds = 2f;

    [Tooltip(
        "Số giây giữa các lần tìm lại điểm Spawn " +
        "khi Chunk hoặc Collider chưa sẵn sàng.\n" +
        "Mặc định: 0.5 giây."
    )]
    [Min(0.05f)]
    [SerializeField]
    private float retrySeconds = 0.5f;

    [Tooltip(
        "Bật Console Log khi Spawn, reconnect hoặc " +
        "không đăng ký được phiên.\n" +
        "Nên bật khi kiểm thử hai Client."
    )]
    [SerializeField]
    private bool logSpawning = false;

    private readonly Dictionary<
        ZimboOnlinePlayerBridge,
        PendingPlacement> pending =
        new Dictionary<
            ZimboOnlinePlayerBridge,
            PendingPlacement>();

    private readonly List<ZimboOnlinePlayerBridge> completed =
        new List<ZimboOnlinePlayerBridge>();

    private readonly Collider[] overlapHits =
        new Collider[64];

    private bool starterPistolSpawned;
    private bool starterAmmoSpawned;
    private bool saveRegistered;

    public string SaveKey => "network.online-starter-loot";

    private void Awake()
    {
        if (Instance && Instance != this)
        {
            Debug.LogError(
                "[Zimbo World Spawn] " +
                "Có hai World Spawn Director.",
                this
            );

            enabled = false;
            return;
        }

        Instance = this;

        ResolveReferences();
    }

    private void OnEnable()
    {
        ResolveReferences();

        if (worldSave)
            worldSave.WorldLoaded += OnWorldChanged;
    }

    private void OnDisable()
    {
        if (worldSave)
            worldSave.WorldLoaded -= OnWorldChanged;

        pending.Clear();
        completed.Clear();
    }

    private void OnDestroy()
    {
        if (Instance == this)
            Instance = null;
    }

    private void ResolveReferences()
    {
        if (!chunkManager)
            chunkManager = ZimboWorldChunkManager.Instance;

        if (!worldNavigation)
            worldNavigation = ZimboWorldNavigation.Instance;

        if (!worldSave)
            worldSave = ZimboWorldSaveSystem.Instance;
    }

    private bool IsAuthoritativeWorld()
    {
        NetworkManager network = NetworkManager.Singleton;

        return enabled &&
               network &&
               network.IsListening &&
               network.IsServer &&
               chunkManager &&
               worldNavigation &&
               worldSave &&
               worldSave.IsReady;
    }

    /// <summary>
    /// Server giữ Player bất động từ lúc NetworkObject Spawn,
    /// tới khi xác định được vị trí thuộc Chunk hợp lệ.
    /// </summary>
    public static void HoldPlayer(
        ZimboOnlinePlayerBridge player)
    {
        if (!Instance || !player || !player.IsServer)
            return;

        Instance.HoldInternal(player);
    }

    /// <summary>
    /// Yêu cầu Spawn từ Player Bridge.
    /// Vị trí Save phải do Server cung cấp, không do Client.
    /// </summary>
    public static bool RequestPlacement(
        ZimboOnlinePlayerBridge player,
        Vector3 savedPosition,
        bool preferSavedPosition)
    {
        if (!Instance || !player || !player.IsServer)
            return false;

        Instance.RequestInternal(
            player,
            savedPosition,
            preferSavedPosition
        );

        return true;
    }

    public static bool IsWaiting(
        ZimboOnlinePlayerBridge player)
    {
        return Instance &&
               player &&
               Instance.pending.ContainsKey(player);
    }

    public static void ForgetPlayer(
        ZimboOnlinePlayerBridge player)
    {
        if (Instance && player)
            Instance.pending.Remove(player);
    }

    private void HoldInternal(
        ZimboOnlinePlayerBridge player)
    {
        if (!player || pending.ContainsKey(player))
            return;

        ZimboPlayerMovement movement =
            player.GetComponent<ZimboPlayerMovement>();

        CharacterController controller =
            player.GetComponent<CharacterController>();

        PendingPlacement state =
            new PendingPlacement
            {
                MovementEnabledBeforeHold =
                    movement && movement.enabled,

                ControllerEnabledBeforeHold =
                    controller && controller.enabled,

                BeganAt = Time.unscaledTime,
                NextSearchAt = 0f
            };

        pending.Add(player, state);

        if (movement)
            movement.enabled = false;

        if (controller)
            controller.enabled = false;

        // Đặt Player ở tâm Chunk xuất phát để
        // Chunk Manager tải khu vực khi chờ phiên.
        if (chunkManager)
        {
            player.transform.position =
                chunkManager.ChunkCoordinateToWorld(
                    firstSpawnChunk
                );
        }
    }

    private void RequestInternal(
        ZimboOnlinePlayerBridge player,
        Vector3 requested,
        bool preferSaved)
    {
        if (!pending.TryGetValue(
            player,
            out PendingPlacement state))
        {
            HoldInternal(player);
            state = pending[player];
        }

        Vector3 origin = chunkManager
            ? chunkManager.ChunkCoordinateToWorld(
                firstSpawnChunk
            )
            : Vector3.zero;

        state.Requested =
            preferSaved && IsFinite(requested)
                ? requested
                : origin;

        state.HasRequest = true;
        state.HasCandidate = false;
        state.NextSearchAt = 0f;

        // Chunk Manager phải biết vùng cần tải
        // ngay cả khi chưa Instantiate địa hình.
        player.transform.position =
            state.Requested;
    }

    private void LateUpdate()
    {
        TryRegisterSave();

        if (!IsAuthoritativeWorld() ||
            pending.Count == 0)
        {
            return;
        }

        completed.Clear();

        foreach (
            KeyValuePair<
                ZimboOnlinePlayerBridge,
                PendingPlacement> pair
            in pending)
        {
            ZimboOnlinePlayerBridge player = pair.Key;
            PendingPlacement state = pair.Value;

            if (!player ||
                !player.IsSpawned ||
                !player.IsServer)
            {
                completed.Add(player);
                continue;
            }

            if (!state.HasRequest)
            {
                // Không để Player bị khóa vĩnh viễn khi
                // RPC đăng ký phiên chưa thành công.
                //
                // Fallback này không lấy dữ liệu từ Save:
                // chỉ dùng điểm xuất phát mặc định của World.
                if (Time.unscaledTime - state.BeganAt <
                    registrationFallbackSeconds)
                {
                    continue;
                }

                Vector3 origin =
                    chunkManager.ChunkCoordinateToWorld(
                        firstSpawnChunk
                    );

                state.Requested = origin;
                state.HasRequest = true;
                state.HasCandidate = false;
                state.NextSearchAt = 0f;

                player.transform.position = origin;

                if (logSpawning)
                {
                    Debug.LogWarning(
                        "[Zimbo World Spawn] Client " +
                        player.OwnerClientId +
                        " không đăng ký được session. " +
                        "Thử Spawn mới, không sử dụng Save cũ. " +
                        "Kiểm tra Client Test Profile.",
                        player
                    );
                }
            }

            if (!state.HasCandidate)
            {
                if (Time.unscaledTime <
                    state.NextSearchAt)
                {
                    continue;
                }

                state.NextSearchAt =
                    Time.unscaledTime + retrySeconds;

                if (!TryFindWalkableLocation(
                    player,
                    state.Requested,
                    out Vector3 candidate))
                {
                    continue;
                }

                state.Candidate = candidate;
                state.HasCandidate = true;

                player.transform.position = candidate;
            }

            Vector2Int coordinate =
                chunkManager.WorldToChunkCoordinate(
                    state.Candidate
                );

            if (!chunkManager.TryGetLoadedChunk(
                coordinate,
                out GameObject chunk))
            {
                continue;
            }

            if (!TryGroundAndValidate(
                player,
                chunk,
                state.Candidate,
                out Vector3 grounded))
            {
                state.HasCandidate = false;
                continue;
            }

            // Chỉ Server dịch chuyển đến vị trí đã được
            // xác nhận từ Collider của Chunk thật.
            player.transform.position = grounded;

            SpawnStarterLootOnce(grounded);

            ZimboOnlinePlayerHealth hp =
                player.GetComponent<ZimboOnlinePlayerHealth>();

            bool alive = !hp || !hp.IsDead;

            CharacterController controller =
                player.GetComponent<CharacterController>();

            ZimboPlayerMovement movement =
                player.GetComponent<ZimboPlayerMovement>();

            if (controller)
            {
                controller.enabled =
                    state.ControllerEnabledBeforeHold &&
                    alive;
            }

            if (movement)
            {
                movement.enabled =
                    state.MovementEnabledBeforeHold &&
                    alive;
            }

            completed.Add(player);

            if (logSpawning)
            {
                Debug.Log(
                    "[Zimbo World Spawn] Player " +
                    player.OwnerClientId +
                    " Spawn thành công ở Chunk " +
                    coordinate +
                    ", vị trí " + grounded,
                    player
                );
            }
        }

        for (int i = 0;
             i < completed.Count;
             i++)
        {
            pending.Remove(completed[i]);
        }
    }

    private void TryRegisterSave()
    {
        if (saveRegistered)
            return;

        ResolveReferences();
        if (worldSave && worldSave.IsReady)
            saveRegistered = worldSave.Register(this);
    }

    private void SpawnStarterLootOnce(Vector3 playerPosition)
    {
        if ((starterPistolSpawned && starterAmmoSpawned) ||
            !IsAuthoritativeWorld())
            return;

        ZimboOnlineWorldItemStore itemStore =
            ZimboOnlineWorldItemStore.Instance;
        if (!itemStore || !itemStore.WorldItemPrefab)
            return;

        Vector3 pistolPosition = playerPosition + new Vector3(-0.85f, 0.35f, 0.35f);
        Vector3 ammoPosition = playerPosition + new Vector3(0.85f, 0.35f, 0.35f);

        bool changed = false;
        if (!starterPistolSpawned && ZimboWorldItem.SpawnServer(
            itemStore.WorldItemPrefab,
            "weapon.pistol", 1, pistolPosition, true))
        {
            starterPistolSpawned = true;
            changed = true;
        }

        if (!starterAmmoSpawned && ZimboWorldItem.SpawnServer(
            itemStore.WorldItemPrefab,
            "ammo.box_blue", 1, ammoPosition, true))
        {
            starterAmmoSpawned = true;
            changed = true;
        }

        if (changed)
            worldSave.SaveNow();
    }

    public string CaptureWorldState()
    {
        return JsonUtility.ToJson(new StarterLootDocument
        {
            pistolSpawned = starterPistolSpawned,
            ammoSpawned = starterAmmoSpawned
        });
    }

    public void ApplyWorldState(string json)
    {
        StarterLootDocument document =
            JsonUtility.FromJson<StarterLootDocument>(json);
        starterPistolSpawned = document != null && document.pistolSpawned;
        starterAmmoSpawned = document != null && document.ammoSpawned;
    }

    public void InitializeForNewWorld()
    {
        starterPistolSpawned = false;
        starterAmmoSpawned = false;
    }

    /// <summary>
    /// Ưu tiên vị trí reconnect còn hợp lệ.
    /// Nếu bị chặn, tìm ô Navigation gần nhất.
    /// </summary>
    private bool TryFindWalkableLocation(
        ZimboOnlinePlayerBridge player,
        Vector3 wanted,
        out Vector3 result)
    {
        result = default;

        Vector2Int center =
            chunkManager.WorldToChunkCoordinate(wanted);

        if (worldNavigation.IsWalkable(wanted) &&
            !IsNearAnotherPlayer(player, wanted))
        {
            if (!chunkManager.TryGetLoadedChunk(
                center,
                out GameObject existing) ||
                TryGroundAndValidate(
                    player,
                    existing,
                    wanted,
                    out Vector3 _))
            {
                result = wanted;
                return true;
            }
        }

        float bestScore = float.MaxValue;
        bool found = false;

        for (int ring = 0;
             ring <= maximumSearchChunkRadius;
             ring++)
        {
            bool foundOnRing = false;

            for (int dx = -ring;
                 dx <= ring;
                 dx++)
            {
                for (int dz = -ring;
                     dz <= ring;
                     dz++)
                {
                    if (ring > 0 &&
                        Mathf.Abs(dx) != ring &&
                        Mathf.Abs(dz) != ring)
                    {
                        continue;
                    }

                    Vector2Int coordinate =
                        center + new Vector2Int(dx, dz);

                    if (!worldNavigation.TryGetGrid(
                        coordinate,
                        out ZimboChunkNavigationData data))
                    {
                        continue;
                    }

                    int total =
                        data.Columns * data.Rows;

                    if (total <= 0)
                        continue;

                    int limit =
                        maximumCellsPerChunk > 0
                            ? Mathf.Min(
                                maximumCellsPerChunk,
                                total
                            )
                            : total;

                    // Duyệt ô theo thứ tự xác định,
                    // không làm ảnh hưởng UnityEngine.Random.
                    int offset = (int)(
                        (
                            player.OwnerClientId * 1103515245UL +
                            (ulong)(uint)coordinate.x * 16777619UL +
                            (ulong)(uint)coordinate.y * 2166136261UL
                        ) %
                        (ulong)total
                    );

                    for (int i = 0;
                         i < limit;
                         i++)
                    {
                        int index =
                            (offset + i) % total;

                        int x = index % data.Columns;
                        int z = index / data.Columns;

                        if (!data.IsWalkable(x, z))
                            continue;

                        int globalX =
                            coordinate.x * data.Columns + x;

                        int globalZ =
                            coordinate.y * data.Rows + z;

                        if (!worldNavigation.TryGetNodePosition(
                            globalX,
                            globalZ,
                            out Vector3 point))
                        {
                            continue;
                        }

                        if (IsNearAnotherPlayer(
                            player,
                            point))
                        {
                            continue;
                        }

                        if (chunkManager.TryGetLoadedChunk(
                            coordinate,
                            out GameObject loaded) &&
                            !TryGroundAndValidate(
                                player,
                                loaded,
                                point,
                                out Vector3 _))
                        {
                            continue;
                        }

                        float score = new Vector2(
                            point.x - wanted.x,
                            point.z - wanted.z
                        ).sqrMagnitude;

                        if (score >= bestScore)
                            continue;

                        bestScore = score;
                        result = point;
                        found = true;
                        foundOnRing = true;
                    }
                }
            }

            if (foundOnRing)
                return true;
        }

        return found;
    }

    private bool IsNearAnotherPlayer(
        ZimboOnlinePlayerBridge player,
        Vector3 point)
    {
        NetworkManager manager = NetworkManager.Singleton;

        if (!manager)
            return false;

        float limit =
            playerSpacing * playerSpacing;

        foreach (
            NetworkClient client
            in manager.ConnectedClientsList)
        {
            if (client == null ||
                !client.PlayerObject ||
                !client.PlayerObject.IsSpawned ||
                client.PlayerObject.gameObject ==
                    player.gameObject)
            {
                continue;
            }

            Vector3 delta =
                client.PlayerObject.transform.position -
                point;

            delta.y = 0f;

            if (delta.sqrMagnitude < limit)
                return true;
        }

        return false;
    }

    /// <summary>
    /// Đảm bảo vị trí nằm trên Collider đất của
    /// đúng Chunk và không chồng lên vật cản.
    /// </summary>
    private bool TryGroundAndValidate(
        ZimboOnlinePlayerBridge player,
        GameObject chunk,
        Vector3 location,
        out Vector3 result)
    {
        result = default;

        Vector3 start =
            location +
            Vector3.up * groundProbeHeight;

        float length =
            groundProbeHeight * 2f + 2f;

        if (!Physics.Raycast(
            start,
            Vector3.down,
            out RaycastHit hit,
            length,
            groundLayers,
            QueryTriggerInteraction.Ignore))
        {
            return false;
        }

        if (!hit.collider ||
            !hit.collider.transform.IsChildOf(
                chunk.transform))
        {
            return false;
        }

        result = new Vector3(
            location.x,
            hit.point.y + spawnHeightOffset,
            location.z
        );

        float radius = Mathf.Min(
            bodyRadius,
            bodyHeight * 0.49f
        );

        Vector3 bottom =
            result + Vector3.up * radius;

        Vector3 top =
            result +
            Vector3.up * (bodyHeight - radius);

        int count = Physics.OverlapCapsuleNonAlloc(
            bottom,
            top,
            radius,
            overlapHits,
            blockingLayers,
            QueryTriggerInteraction.Ignore
        );

        if (count >= overlapHits.Length)
            return false;

        for (int i = 0; i < count; i++)
        {
            Collider obstacle = overlapHits[i];

            if (!obstacle || obstacle.isTrigger)
                continue;

            if (obstacle.transform == player.transform ||
                obstacle.transform.IsChildOf(
                    player.transform))
            {
                continue;
            }

            return false;
        }

        return !IsNearAnotherPlayer(
            player,
            result
        );
    }

    private void OnWorldChanged()
    {
        if (!IsAuthoritativeWorld())
            return;

        NetworkManager network = NetworkManager.Singleton;

        foreach (
            NetworkClient client
            in network.ConnectedClientsList)
        {
            if (client == null ||
                !client.PlayerObject)
            {
                continue;
            }

            ZimboOnlinePlayerBridge bridge =
                client.PlayerObject.GetComponent<
                    ZimboOnlinePlayerBridge>();

            if (!bridge)
                continue;

            HoldInternal(bridge);

            RequestInternal(
                bridge,
                Vector3.zero,
                false
            );
        }
    }

    private static bool IsFinite(Vector3 value)
    {
        return
            !float.IsNaN(value.x) &&
            !float.IsNaN(value.y) &&
            !float.IsNaN(value.z) &&
            !float.IsInfinity(value.x) &&
            !float.IsInfinity(value.y) &&
            !float.IsInfinity(value.z);
    }

    private void OnValidate()
    {
        maximumSearchChunkRadius =
            Mathf.Max(0, maximumSearchChunkRadius);

        maximumCellsPerChunk =
            Mathf.Max(0, maximumCellsPerChunk);

        playerSpacing =
            Mathf.Max(0.1f, playerSpacing);

        bodyRadius =
            Mathf.Max(0.1f, bodyRadius);

        bodyHeight =
            Mathf.Max(0.2f, bodyHeight);

        groundProbeHeight =
            Mathf.Max(0.5f, groundProbeHeight);

        retrySeconds =
            Mathf.Max(0.05f, retrySeconds);

        registrationFallbackSeconds =
            Mathf.Max(
                0.1f,
                registrationFallbackSeconds
            );
    }
}
