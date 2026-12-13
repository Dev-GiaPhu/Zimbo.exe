using System;
using System.Collections.Generic;
using System.Text;
using Unity.Collections;
using Unity.Netcode;
using UnityEngine;

/// <summary>
/// Quản lý nguồn Loot của World Online (CORE-05/M11):
/// vật chứa mở/phá được và điểm Loot trên bề mặt đồ vật.
///
/// Server:
/// - Quyết định Loot, giải phóng vật phẩm bằng cơ chế văng đồ
///   của ZimboWorldItem, xác thực khoảng cách/trạng thái.
/// - Lưu trạng thái từng nguồn theo World qua ZimboWorldSaveSystem
///   (dùng chung file Save, không tạo file riêng).
///
/// Client:
/// - Chỉ nhận trạng thái để hiển thị (thùng vỡ, nắp mở).
/// - Không bao giờ tự sinh Loot hoặc tự đổi trạng thái.
///
/// Đồng bộ bằng Named Message của NGO nên không cần
/// NetworkObject đặt trong Scene. Nếu Scene chưa có Store,
/// nguồn Loot đầu tiên sẽ tự tạo một Store với giá trị mặc định.
/// </summary>
[DisallowMultipleComponent]
[DefaultExecutionOrder(610)]
public sealed class ZimboOnlineLootSourceStore :
    MonoBehaviour, IZimboWorldSaveParticipant
{
    [Serializable]
    private sealed class SourceEntry
    {
        public string key;
        public int state;
        public double releasedAt;
    }

    [Serializable]
    private sealed class SourceDocument
    {
        public int version = 1;
        public double playClock;

        public List<SourceEntry> entries =
            new List<SourceEntry>();
    }

    [Header("1. Xử lý nguồn Loot")]

    [Tooltip(
        "Khoảng thời gian giữa các lượt kiểm tra nguồn Loot, " +
        "đơn vị giây thực.\n" +
        "Mỗi lượt: xác định Chunk của nguồn mới tải, áp dụng " +
        "trạng thái (vỡ/mở) và sinh Loot bề mặt chưa xử lý.\n" +
        "Giảm để Loot bề mặt xuất hiện nhanh hơn khi vào Chunk; " +
        "tăng để giảm tải Server."
    )]
    [Min(0.02f)]
    [SerializeField]
    private float processInterval = 0.2f;

    [Tooltip(
        "Số điểm Loot bề mặt tối đa được xử lý trong một lượt.\n" +
        "Chia nhỏ việc Spawn khi nhiều Chunk tải cùng lúc.\n" +
        "Đặt 0 để xử lý tất cả trong một lượt."
    )]
    [Min(0)]
    [SerializeField]
    private int maxSurfacePointsPerPass = 8;

    [Tooltip(
        "Nhân tỉ lệ có Loot của mọi điểm Loot bề mặt (cân bằng độ khan hiếm). " +
        "1 = đúng Spawn Chance của từng điểm. Điểm đã sinh trong World cũ không đổi.")]
    [Range(0f, 1f)]
    [SerializeField]
    private float surfaceSpawnScale = 0.6f;

    [Header("2. Đồng bộ Client")]

    [Tooltip(
        "Thời gian chờ trước khi Client hỏi lại toàn bộ trạng " +
        "nguồn Loot nếu chưa nhận được, đơn vị giây thực.\n" +
        "Chỉ ảnh hưởng lúc Client mới kết nối."
    )]
    [Min(0.1f)]
    [SerializeField]
    private float clientRequestRetry = 2f;

    [Header("3. Debug")]

    [Tooltip(
        "Ghi Console khi mở/phá vật chứa, sinh Loot bề mặt, " +
        "đọc/ghi Save và đồng bộ trạng thái."
    )]
    [SerializeField]
    private bool logLootStore = false;

    private const string RequestMessage = "Zimbo.Loot.Request";
    private const string FullStateMessage = "Zimbo.Loot.Full";
    private const string DeltaMessage = "Zimbo.Loot.Delta";
    private const string HitMessage = "Zimbo.Loot.Hit";

    // Giới hạn kỹ thuật bảo vệ dữ liệu mạng/Save lỗi.
    private const int MaxKeyBytes = 120;
    private const int MaxNetworkEntries = 1000000;

    public static ZimboOnlineLootSourceStore Instance
    {
        get;
        private set;
    }

    public string SaveKey =>
        "network.online-world-loot-sources";

    // Trạng thái chính thức (chỉ Server).
    private readonly Dictionary<string, ZimboLootSourceState>
        serverStates =
        new Dictionary<string, ZimboLootSourceState>(
            StringComparer.Ordinal
        );

    // Bản sao hiển thị (chỉ Client thuần).
    private readonly Dictionary<string, ZimboLootSourceState>
        clientStates =
        new Dictionary<string, ZimboLootSourceState>(
            StringComparer.Ordinal
        );

    private readonly List<ZimboLootSourceBase> sourceBuffer =
        new List<ZimboLootSourceBase>();

    private readonly List<ZimboItemStack> lootBuffer =
        new List<ZimboItemStack>();

    private ZimboWorldSaveSystem saveSystem;

    private bool registered;

    private CustomMessagingManager registeredMessaging;

    private bool clientHasFullState;
    private float nextClientRequestTime;
    private float nextProcessTime;

    // Đồng hồ thời gian chơi của World (Server) để tái tạo tài nguyên.
    private double playClock;

    private readonly Dictionary<string, double> releasedAt =
        new Dictionary<string, double>(StringComparer.Ordinal);

    private static bool applicationQuitting;

    // Enter Play Mode tắt Domain Reload: biến static giữ giá trị "đang thoát" từ lần Play trước,
    // khiến hệ thống không tự tạo lại (mất XP, công trình, lưu). Reset mỗi lần Play.
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetQuitFlag() { applicationQuitting = false; }

    public int SavedSourceCount => serverStates.Count;

    // ==================================================
    // KHỞI TẠO
    // ==================================================

    [RuntimeInitializeOnLoadMethod(
        RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        Instance = null;
        applicationQuitting = false;

        Application.quitting -= OnApplicationQuitting;
        Application.quitting += OnApplicationQuitting;
    }

    private static void OnApplicationQuitting()
    {
        applicationQuitting = true;
    }

    /// <summary>
    /// Đảm bảo có một Store trong Play Mode.
    /// Ưu tiên Store đặt sẵn trong Scene (chỉnh Inspector được).
    /// </summary>
    public static void EnsureInstance()
    {
        if (Instance ||
            !Application.isPlaying ||
            applicationQuitting)
        {
            return;
        }

        ZimboOnlineLootSourceStore existing =
            FindFirstObjectByType<ZimboOnlineLootSourceStore>();

        if (existing)
            return;

        GameObject host =
            new GameObject("Zimbo Loot Source Store (Auto)");

        host.AddComponent<ZimboOnlineLootSourceStore>();
    }

    private void Awake()
    {
        if (Instance && Instance != this)
        {
            Debug.LogError(
                "[Zimbo Loot] Trùng Loot Source Store.",
                this
            );

            enabled = false;
            return;
        }

        Instance = this;
    }

    private void Start()
    {
        TryRegister();
    }

    private static bool IsRunningServer()
    {
        NetworkManager network =
            NetworkManager.Singleton;

        return network &&
               network.IsListening &&
               network.IsServer &&
               !network.ShutdownInProgress;
    }

    private bool TryRegister()
    {
        if (Instance != this ||
            !isActiveAndEnabled)
        {
            return false;
        }

        NetworkManager network =
            NetworkManager.Singleton;

        // Client không ghi dữ liệu World.
        if (network &&
            network.IsListening &&
            !network.IsServer)
        {
            return false;
        }

        if (!saveSystem)
            saveSystem = ZimboWorldSaveSystem.Instance;

        if (!saveSystem || !saveSystem.IsReady)
            return false;

        if (registered)
            return true;

        registered = saveSystem.Register(this);

        return registered;
    }

    // ==================================================
    // TRẠNG THÁI
    // ==================================================

    /// <summary>
    /// Trạng thái dùng cho máy hiện tại.
    /// Server/Host đọc bản chính thức, Client đọc bản sao.
    /// </summary>
    public ZimboLootSourceState GetState(string key)
    {
        if (string.IsNullOrEmpty(key))
            return ZimboLootSourceState.Untouched;

        Dictionary<string, ZimboLootSourceState> source =
            IsRunningServer()
                ? serverStates
                : clientStates;

        return source.TryGetValue(
            key,
            out ZimboLootSourceState state)
            ? state
            : ZimboLootSourceState.Untouched;
    }

    private static bool IsValidKey(string key)
    {
        return !string.IsNullOrWhiteSpace(key) &&
               Encoding.UTF8.GetByteCount(key) <= MaxKeyBytes;
    }

    private static bool IsStoredState(int state)
    {
        return state == (int)ZimboLootSourceState.Opened ||
               state == (int)ZimboLootSourceState.Broken ||
               state == (int)ZimboLootSourceState.Generated;
    }

    /// <summary>
    /// Ghi trạng thái chính thức, áp dụng cho đối tượng
    /// trên Server và gửi cho mọi Client.
    /// </summary>
    private void SetServerState(
        string key,
        ZimboLootSourceState state)
    {
        serverStates[key] = state;
        releasedAt[key] = playClock;

        ApplyStateToSources(key, state);

        BroadcastDelta(key, state);
    }

    /// <summary>
    /// Server: đủ thời gian thì đưa nguồn về trạng thái ban đầu
    /// (cây mọc lại, đá/kim loại xuất hiện lại) và báo mọi Client.
    /// </summary>
    private void TryRespawnServer(ZimboLootSourceBase source)
    {
        string key = source.SourceKey;

        if (!releasedAt.TryGetValue(key, out double at))
        {
            // Save cũ chưa có mốc thời gian: bắt đầu đếm từ bây giờ.
            releasedAt[key] = playClock;
            return;
        }

        if (playClock - at < source.RespawnSeconds)
            return;

        // Không hồi sinh đè lên công trình người chơi đã xây: hoãn lại, thử lại sau.
        ZimboOnlineStructureStore structureStore = ZimboOnlineStructureStore.Instance;

        if (structureStore && structureStore.IsBlockedByStructure(source.transform.position, 1f))
        {
            releasedAt[key] = playClock;
            return;
        }

        serverStates.Remove(key);
        releasedAt.Remove(key);

        ApplyStateToSources(key, ZimboLootSourceState.Untouched);
        BroadcastDelta(key, ZimboLootSourceState.Untouched);

        if (source is ZimboLootContainer container)
            container.ResetHealthServer();

        ZimboVfx.Dust(source.transform.position, new Color(0.6f, 0.75f, 0.45f));
    }

    private void ApplyStateToSources(
        string key,
        ZimboLootSourceState state)
    {
        CopySources();

        foreach (ZimboLootSourceBase source in sourceBuffer)
        {
            if (source &&
                source.HasSourceKey &&
                string.Equals(
                    source.SourceKey,
                    key,
                    StringComparison.Ordinal))
            {
                // Đổi trạng thái trong lúc chơi: phát hiệu ứng.
                source.ApplyState(state, true);
            }
        }
    }

    private void ApplyAllStates()
    {
        bool server = IsRunningServer();

        CopySources();

        foreach (ZimboLootSourceBase source in sourceBuffer)
        {
            if (!source || !source.HasSourceKey)
                continue;

            source.ApplyState(GetState(source.SourceKey));

            if (server &&
                source is ZimboLootContainer container)
            {
                container.ResetHealthServer();
            }
        }
    }

    private void CopySources()
    {
        sourceBuffer.Clear();

        foreach (ZimboLootSourceBase source in
            ZimboLootSourceBase.ActiveSources)
        {
            sourceBuffer.Add(source);
        }
    }

    // ==================================================
    // VÒNG LẶP
    // ==================================================

    private void Update()
    {
        if (Instance != this)
            return;

        UpdateMessaging();

        if (IsRunningServer())
            playClock += Time.unscaledDeltaTime;

        bool server = IsRunningServer();

        if (server)
            TryRegister();

        if (Time.unscaledTime < nextProcessTime)
            return;

        nextProcessTime =
            Time.unscaledTime +
            Mathf.Max(0.02f, processInterval);

        ProcessSources(server && registered);
    }

    private void ProcessSources(bool serverReady)
    {
        bool server = IsRunningServer();

        int surfaceBudget =
            maxSurfacePointsPerPass > 0
                ? maxSurfacePointsPerPass
                : int.MaxValue;

        CopySources();

        // Duyệt theo chỉ số: áp trạng thái có thể gọi lại CopySources (đổi danh sách giữa chừng).
        for (int index = 0; index < sourceBuffer.Count; index++)
        {
            ZimboLootSourceBase source = sourceBuffer[index];

            if (!source || !source.isActiveAndEnabled)
                continue;

            if (!source.HasSourceKey)
            {
                if (!source.TryResolveSourceKey())
                    continue;

                source.ApplyState(GetState(source.SourceKey));

                if (server &&
                    source is ZimboLootContainer container)
                {
                    container.ResetHealthServer();
                }
            }
            else
            {
                ZimboLootSourceState state =
                    GetState(source.SourceKey);

                if (source.AppliedState != state)
                    source.ApplyState(state);

                // Tài nguyên tái tạo (cây, đá, kim loại...).
                if (serverReady &&
                    state != ZimboLootSourceState.Untouched &&
                    source.RespawnSeconds > 0f)
                {
                    TryRespawnServer(source);
                }
            }

            if (!serverReady ||
                surfaceBudget <= 0 ||
                !(source is ZimboLootSurfacePoint point) ||
                GetState(point.SourceKey) !=
                    ZimboLootSourceState.Untouched)
            {
                continue;
            }

            if (TryGenerateSurfaceServer(point))
                surfaceBudget--;
        }
    }

    // ==================================================
    // LOOT BỀ MẶT (SERVER)
    // ==================================================

    private bool TryGenerateSurfaceServer(
        ZimboLootSurfacePoint point)
    {
        // Chỉ sinh khi Chunk chứa điểm đang thực sự tải.
        ZimboWorldChunkManager manager =
            ZimboWorldChunkManager.Instance;

        if (!manager ||
            !manager.TryGetLoadedChunk(
                point.ChunkCoordinate,
                out GameObject chunk) ||
            chunk != point.ChunkRoot ||
            !chunk.activeInHierarchy)
        {
            return false;
        }

        if (!TryGetWorldItemPrefab(
            out ZimboWorldItem prefab))
        {
            return false;
        }

        string key = point.SourceKey;

        // Đánh dấu trước khi Spawn: dù có Loot hay không,
        // điểm này không được tung lại trong World này.
        SetServerState(
            key,
            ZimboLootSourceState.Generated
        );

        System.Random random =
            CreateRandom(key, "surface");

        bool hasLoot =
            point.LootTable &&
            random.NextDouble() * 100.0 < point.SpawnChance * surfaceSpawnScale;

        lootBuffer.Clear();

        if (hasLoot)
            point.LootTable.Roll(random, lootBuffer);

        int spawned = 0;

        for (int i = 0; i < lootBuffer.Count; i++)
        {
            Vector3 position =
                point.transform.position +
                GetStackOffset(i, point.StackSpacing);

            ZimboWorldItem item =
                ZimboWorldItem.SpawnServer(
                    prefab,
                    lootBuffer[i].ItemId.ToString(),
                    lootBuffer[i].Amount,
                    position,
                    false
                );

            if (item)
            {
                spawned++;
            }
            else
            {
                Debug.LogWarning(
                    "[Zimbo Loot] Không sinh được Loot bề mặt" +
                    " | Key=" + key +
                    " | Item=" + lootBuffer[i].ItemId +
                    ". Kiểm tra Item có trong Item Database " +
                    "của World Item Prefab và có Icon.",
                    point
                );
            }
        }

        if (logLootStore)
        {
            Debug.Log(
                "[Zimbo Loot] Loot bề mặt" +
                " | Key=" + key +
                " | Stack=" + spawned + "/" + lootBuffer.Count,
                point
            );
        }

        return true;
    }

    private static Vector3 GetStackOffset(
        int index,
        float spacing)
    {
        if (index <= 0 || spacing <= 0f)
            return Vector3.zero;

        // Xếp vòng quanh điểm, 6 Stack mỗi vòng.
        int ring = (index - 1) / 6 + 1;
        int slot = (index - 1) % 6;

        float angle = slot * Mathf.PI / 3f;

        return new Vector3(
            Mathf.Cos(angle),
            0f,
            Mathf.Sin(angle)
        ) * (spacing * ring);
    }

    // ==================================================
    // VẬT CHỨA (SERVER)
    // ==================================================

    /// <summary>
    /// Được gọi từ đạn và vũ khí cận chiến phía Server.
    /// </summary>
    public void DamageContainerServer(
        ZimboLootContainer container,
        float damage,
        Vector3 sourcePosition)
    {
        if (!IsRunningServer() ||
            !TryRegister() ||
            !container ||
            !container.CanBeBroken ||
            !container.TryResolveSourceKey())
        {
            return;
        }

        ZimboLootSourceState current = GetState(container.SourceKey);

        if (current != ZimboLootSourceState.Untouched &&
            current != ZimboLootSourceState.Opened)
        {
            return;
        }

        if (!container.ConsumeHealthServer(damage))
        {
            // Chưa vỡ: báo cho mọi máy để rung, chớp sáng.
            BroadcastHit(container, sourcePosition);
            return;
        }

        // Đã mở lấy đồ rồi: phá chỉ làm vỡ, không ra thêm Loot.
        if (current == ZimboLootSourceState.Opened)
        {
            SetServerState(container.SourceKey, ZimboLootSourceState.Broken);
            return;
        }

        ReleaseContainerServer(
            container,
            ZimboLootSourceState.Broken,
            sourcePosition
        );
    }

    /// <summary>
    /// Yêu cầu mở vật chứa từ Player (đã qua RPC).
    /// Server tự tìm vật chứa theo Key và kiểm tra lại
    /// khoảng cách, chế độ truy cập và trạng thái.
    /// </summary>
    public bool TryOpenContainerServer(
        string key,
        Vector3 playerPosition,
        float playerRadius,
        out string reason)
    {
        reason = null;

        if (!IsRunningServer() || !TryRegister())
        {
            reason = "Server chưa sẵn sàng";
            return false;
        }

        if (!IsValidKey(key))
        {
            reason = "Key không hợp lệ";
            return false;
        }

        ZimboLootContainer target = null;

        foreach (ZimboLootSourceBase source in
            ZimboLootSourceBase.ActiveSources)
        {
            if (source is ZimboLootContainer container &&
                container &&
                container.isActiveAndEnabled &&
                container.HasSourceKey &&
                string.Equals(
                    container.SourceKey,
                    key,
                    StringComparison.Ordinal))
            {
                target = container;
                break;
            }
        }

        if (!target)
        {
            reason = "Không tìm thấy vật chứa";
            return false;
        }

        if (!target.CanBeOpened)
        {
            reason = "Vật chứa không mở được";
            return false;
        }

        if (GetState(key) != ZimboLootSourceState.Untouched)
        {
            reason = "Vật chứa đã được mở hoặc phá";
            return false;
        }

        float limit =
            Mathf.Max(0f, playerRadius) +
            target.InteractionPadding;

        if (target.GetSqrDistanceXZ(playerPosition) >
            limit * limit)
        {
            reason = "Ngoài phạm vi";
            return false;
        }

        return ReleaseContainerServer(
            target,
            ZimboLootSourceState.Opened,
            playerPosition
        );
    }

    private bool ReleaseContainerServer(
        ZimboLootContainer container,
        ZimboLootSourceState state,
        Vector3 actorPosition)
    {
        if (!TryGetWorldItemPrefab(
            out ZimboWorldItem prefab))
        {
            Debug.LogError(
                "[Zimbo Loot] Thiếu World Item Prefab trong " +
                "ZimboOnlineWorldItemStore, không giải phóng Loot.",
                container
            );

            return false;
        }

        string key = container.SourceKey;

        // Cập nhật trạng thái và hình ảnh trước khi Spawn,
        // để Collider của thùng vỡ không chặn điểm văng.
        SetServerState(key, state);

        Physics.SyncTransforms();

        System.Random random =
            CreateRandom(key, "container");

        lootBuffer.Clear();

        if (container.LootTable)
        {
            container.LootTable.Roll(random, lootBuffer);
        }

        int spawned = 0;

        foreach (ZimboItemStack stack in lootBuffer)
        {
            if (SpawnLaunchedServer(
                prefab,
                stack,
                container,
                actorPosition))
            {
                spawned++;
            }
        }

        if (logLootStore)
        {
            Debug.Log(
                "[Zimbo Loot] " +
                (state == ZimboLootSourceState.Broken
                    ? "Phá vật chứa"
                    : "Mở vật chứa") +
                " | Key=" + key +
                " | Stack=" + spawned + "/" + lootBuffer.Count,
                container
            );
        }

        return true;
    }

    /// <summary>
    /// Văng vật phẩm từ vật chứa. Thử lần lượt:
    /// điểm văng → vòng quanh vật chứa → vị trí Player.
    /// Cuối cùng đặt đứng yên tại Player để không mất đồ.
    /// </summary>
    private bool SpawnLaunchedServer(
        ZimboWorldItem prefab,
        ZimboItemStack stack,
        ZimboLootContainer container,
        Vector3 actorPosition)
    {
        string itemId = stack.ItemId.ToString();

        // Thùng mở bình thường (vẫn còn thân): văng ra ở phía người chơi
        // đứng mở, ngang mặt đất. Thùng vỡ: văng từ chỗ thùng từng đứng.
        Vector3 start =
            container.AppliedState == ZimboLootSourceState.Broken
                ? container.LaunchPosition
                : container.OpeningPosition(actorPosition);

        if (ZimboWorldItem.SpawnServer(
            prefab,
            itemId,
            stack.Amount,
            start,
            true))
        {
            return true;
        }

        float radius = container.RingRadiusOutsideBody();

        if (radius > 0f)
        {
            for (int i = 0; i < 8; i++)
            {
                float angle = i * Mathf.PI * 0.25f;

                Vector3 position =
                    container.transform.position +
                    new Vector3(
                        Mathf.Cos(angle),
                        0f,
                        Mathf.Sin(angle)
                    ) * radius;

                if (ZimboWorldItem.SpawnServer(
                    prefab,
                    itemId,
                    stack.Amount,
                    position,
                    true))
                {
                    return true;
                }
            }
        }

        bool validActor =
            !float.IsNaN(actorPosition.x) &&
            !float.IsInfinity(actorPosition.x) &&
            !float.IsNaN(actorPosition.y) &&
            !float.IsInfinity(actorPosition.y) &&
            !float.IsNaN(actorPosition.z) &&
            !float.IsInfinity(actorPosition.z);

        if (validActor)
        {
            if (ZimboWorldItem.SpawnServer(
                prefab,
                itemId,
                stack.Amount,
                actorPosition,
                true))
            {
                return true;
            }

            if (ZimboWorldItem.SpawnServer(
                prefab,
                itemId,
                stack.Amount,
                actorPosition,
                false))
            {
                return true;
            }
        }

        Debug.LogError(
            "[Zimbo Loot] Không sinh được Loot từ vật chứa" +
            " | Key=" + container.SourceKey +
            " | Item=" + itemId +
            " | Amount=" + stack.Amount +
            ". Kiểm tra Item Database và Icon của vật phẩm.",
            container
        );

        return false;
    }

    private static bool TryGetWorldItemPrefab(
        out ZimboWorldItem prefab)
    {
        ZimboOnlineWorldItemStore itemStore =
            ZimboOnlineWorldItemStore.Instance;

        prefab = itemStore
            ? itemStore.WorldItemPrefab
            : null;

        return prefab;
    }

    /// <summary>
    /// Bộ sinh số ngẫu nhiên xác định theo World + nguồn.
    /// Cùng World và cùng nguồn luôn cho cùng kết quả,
    /// Client không tham gia quyết định.
    /// </summary>
    private System.Random CreateRandom(
        string key,
        string salt)
    {
        string worldId =
            saveSystem ? saveSystem.WorldId : string.Empty;

        int worldSeed =
            saveSystem ? saveSystem.WorldSeed : 0;

        string text =
            worldId + "|" + worldSeed + "|" + salt + "|" + key;

        // FNV-1a 32 bit: ổn định giữa các phiên chạy,
        // khác với string.GetHashCode.
        unchecked
        {
            uint hash = 2166136261;

            foreach (char character in text)
            {
                hash ^= character;
                hash *= 16777619;
            }

            return new System.Random((int)hash);
        }
    }

    // ==================================================
    // ĐỒNG BỘ CLIENT BẰNG NAMED MESSAGE
    // ==================================================

    private void UpdateMessaging()
    {
        NetworkManager network =
            NetworkManager.Singleton;

        if (!network ||
            !network.IsListening ||
            network.ShutdownInProgress ||
            network.CustomMessagingManager == null)
        {
            if (registeredMessaging != null)
            {
                registeredMessaging = null;
                clientHasFullState = false;
                clientStates.Clear();
            }

            return;
        }

        CustomMessagingManager messaging =
            network.CustomMessagingManager;

        if (!ReferenceEquals(registeredMessaging, messaging))
        {
            registeredMessaging = messaging;

            clientHasFullState = false;
            clientStates.Clear();
            nextClientRequestTime = 0f;

            if (network.IsServer)
            {
                messaging.RegisterNamedMessageHandler(
                    RequestMessage,
                    OnRequestMessage
                );
            }

            if (network.IsClient)
            {
                messaging.RegisterNamedMessageHandler(
                    FullStateMessage,
                    OnFullStateMessage
                );

                messaging.RegisterNamedMessageHandler(
                    DeltaMessage,
                    OnDeltaMessage
                );

                messaging.RegisterNamedMessageHandler(
                    HitMessage,
                    OnHitMessage
                );
            }
        }

        // Client thuần: hỏi toàn bộ trạng thái sau khi
        // đã đăng ký Handler, tránh mất gói gửi quá sớm.
        if (!network.IsServer &&
            network.IsConnectedClient &&
            !clientHasFullState &&
            Time.unscaledTime >= nextClientRequestTime)
        {
            nextClientRequestTime =
                Time.unscaledTime +
                Mathf.Max(0.1f, clientRequestRetry);

            using (FastBufferWriter writer =
                new FastBufferWriter(4, Allocator.Temp))
            {
                messaging.SendNamedMessage(
                    RequestMessage,
                    NetworkManager.ServerClientId,
                    writer,
                    NetworkDelivery.Reliable
                );
            }
        }
    }

    private void OnRequestMessage(
        ulong senderClientId,
        FastBufferReader reader)
    {
        NetworkManager network =
            NetworkManager.Singleton;

        // Chưa đọc Save xong: không trả lời,
        // Client sẽ hỏi lại sau.
        if (!IsRunningServer() ||
            !registered ||
            senderClientId == network.LocalClientId)
        {
            return;
        }

        SendFullState(senderClientId);
    }

    private void SendFullState(ulong clientId)
    {
        NetworkManager network =
            NetworkManager.Singleton;

        if (!network ||
            network.CustomMessagingManager == null)
        {
            return;
        }

        int size = 8;

        foreach (var pair in serverStates)
            size += 8 + Encoding.UTF8.GetByteCount(pair.Key) * 2;

        using (FastBufferWriter writer =
            new FastBufferWriter(
                size,
                Allocator.Temp,
                Mathf.Max(size, 1024)
            ))
        {
            writer.WriteValueSafe(serverStates.Count);

            foreach (var pair in serverStates)
            {
                writer.WriteValueSafe(pair.Key);
                writer.WriteValueSafe((byte)pair.Value);
            }

            network.CustomMessagingManager.SendNamedMessage(
                FullStateMessage,
                clientId,
                writer,
                NetworkDelivery.ReliableFragmentedSequenced
            );
        }

        if (logLootStore)
        {
            Debug.Log(
                "[Zimbo Loot] Gửi trạng thái nguồn Loot" +
                " | Client=" + clientId +
                " | Count=" + serverStates.Count,
                this
            );
        }
    }

    private void BroadcastFullState()
    {
        NetworkManager network =
            NetworkManager.Singleton;

        if (!IsRunningServer() ||
            network.CustomMessagingManager == null)
        {
            return;
        }

        foreach (ulong clientId in network.ConnectedClientsIds)
        {
            if (clientId == network.LocalClientId)
                continue;

            SendFullState(clientId);
        }
    }

    private void BroadcastDelta(
        string key,
        ZimboLootSourceState state)
    {
        NetworkManager network =
            NetworkManager.Singleton;

        if (!IsRunningServer() ||
            network.CustomMessagingManager == null)
        {
            return;
        }

        int size =
            16 + Encoding.UTF8.GetByteCount(key) * 2;

        foreach (ulong clientId in network.ConnectedClientsIds)
        {
            if (clientId == network.LocalClientId)
                continue;

            using (FastBufferWriter writer =
                new FastBufferWriter(size, Allocator.Temp))
            {
                writer.WriteValueSafe(key);
                writer.WriteValueSafe((byte)state);

                network.CustomMessagingManager.SendNamedMessage(
                    DeltaMessage,
                    clientId,
                    writer,
                    NetworkDelivery.ReliableFragmentedSequenced
                );
            }
        }
    }

    // ==================================================
    // HIỆU ỨNG TRÚNG ĐÒN (CHỈ HÌNH ẢNH, KHÔNG LƯU)
    // ==================================================

    /// <summary>
    /// Vật chứa trúng đòn nhưng chưa vỡ
    /// (vật chứa, % HP còn lại 0..1, vị trí nguồn đòn).
    /// Phát trên Server/Host và mọi Client.
    /// </summary>
    public static event Action<ZimboLootContainer, float, Vector3> ContainerHit;

    private void BroadcastHit(
        ZimboLootContainer container,
        Vector3 sourcePosition)
    {
        float fraction = container.HealthFraction;

        // Host / Server có màn hình: phát ngay tại chỗ.
        ContainerHit?.Invoke(container, fraction, sourcePosition);

        NetworkManager network =
            NetworkManager.Singleton;

        if (!IsRunningServer() ||
            network.CustomMessagingManager == null)
        {
            return;
        }

        string key = container.SourceKey;

        int size =
            32 + Encoding.UTF8.GetByteCount(key) * 2;

        foreach (ulong clientId in network.ConnectedClientsIds)
        {
            if (clientId == network.LocalClientId)
                continue;

            using (FastBufferWriter writer =
                new FastBufferWriter(size, Allocator.Temp))
            {
                writer.WriteValueSafe(key);
                writer.WriteValueSafe((byte)Mathf.RoundToInt(fraction * 255f));
                writer.WriteValueSafe(sourcePosition);

                // Hiệu ứng: mất gói cũng không sao.
                network.CustomMessagingManager.SendNamedMessage(
                    HitMessage,
                    clientId,
                    writer,
                    NetworkDelivery.Unreliable
                );
            }
        }
    }

    private void OnHitMessage(
        ulong senderClientId,
        FastBufferReader reader)
    {
        if (senderClientId != NetworkManager.ServerClientId ||
            IsRunningServer())
        {
            return;
        }

        string key;
        byte fraction;
        Vector3 sourcePosition;

        try
        {
            reader.ReadValueSafe(out key);
            reader.ReadValueSafe(out fraction);
            reader.ReadValueSafe(out sourcePosition);
        }
        catch (Exception)
        {
            return;
        }

        if (!IsValidKey(key))
            return;

        foreach (ZimboLootSourceBase source in
            ZimboLootSourceBase.ActiveSources)
        {
            if (source is ZimboLootContainer container &&
                container &&
                container.HasSourceKey &&
                string.Equals(container.SourceKey, key, StringComparison.Ordinal))
            {
                ContainerHit?.Invoke(container, fraction / 255f, sourcePosition);
                return;
            }
        }
    }

    private void OnFullStateMessage(
        ulong senderClientId,
        FastBufferReader reader)
    {
        if (senderClientId != NetworkManager.ServerClientId ||
            IsRunningServer())
        {
            return;
        }

        Dictionary<string, ZimboLootSourceState> received =
            new Dictionary<string, ZimboLootSourceState>(
                StringComparer.Ordinal
            );

        try
        {
            reader.ReadValueSafe(out int count);

            if (count < 0 || count > MaxNetworkEntries)
                return;

            for (int i = 0; i < count; i++)
            {
                reader.ReadValueSafe(out string key);
                reader.ReadValueSafe(out byte state);

                if (IsValidKey(key) && IsStoredState(state))
                    received[key] = (ZimboLootSourceState)state;
            }
        }
        catch (Exception exception)
        {
            Debug.LogException(exception, this);
            return;
        }

        clientStates.Clear();

        foreach (var pair in received)
            clientStates.Add(pair.Key, pair.Value);

        clientHasFullState = true;

        ApplyAllStates();

        if (logLootStore)
        {
            Debug.Log(
                "[Zimbo Loot] Nhận trạng thái nguồn Loot" +
                " | Count=" + clientStates.Count,
                this
            );
        }
    }

    private void OnDeltaMessage(
        ulong senderClientId,
        FastBufferReader reader)
    {
        if (senderClientId != NetworkManager.ServerClientId ||
            IsRunningServer())
        {
            return;
        }

        string key;
        byte state;

        try
        {
            reader.ReadValueSafe(out key);
            reader.ReadValueSafe(out state);
        }
        catch (Exception exception)
        {
            Debug.LogException(exception, this);
            return;
        }

        if (!IsValidKey(key))
            return;

        if (IsStoredState(state))
            clientStates[key] = (ZimboLootSourceState)state;
        else
            clientStates.Remove(key);

        ApplyStateToSources(key, GetState(key));
    }

    // ==================================================
    // WORLD SAVE PARTICIPANT
    // ==================================================

    public string CaptureWorldState()
    {
        SourceDocument document = new SourceDocument { playClock = playClock };

        foreach (var pair in serverStates)
        {
            document.entries.Add(
                new SourceEntry
                {
                    key = pair.Key,
                    state = (int)pair.Value,
                    releasedAt = releasedAt.TryGetValue(pair.Key, out double at) ? at : 0d
                }
            );
        }

        document.entries.Sort(
            (a, b) => string.CompareOrdinal(a.key, b.key)
        );

        return JsonUtility.ToJson(document);
    }

    public void ApplyWorldState(string json)
    {
        if (string.IsNullOrWhiteSpace(json))
        {
            throw new InvalidOperationException(
                "Loot Source Save trống."
            );
        }

        SourceDocument document =
            JsonUtility.FromJson<SourceDocument>(json);

        if (document == null ||
            document.version != 1 ||
            document.entries == null)
        {
            throw new InvalidOperationException(
                "Loot Source Save không hợp lệ."
            );
        }

        Dictionary<string, ZimboLootSourceState> validated =
            new Dictionary<string, ZimboLootSourceState>(
                StringComparer.Ordinal
            );

        foreach (SourceEntry entry in document.entries)
        {
            if (entry == null ||
                !IsValidKey(entry.key) ||
                !IsStoredState(entry.state) ||
                validated.ContainsKey(entry.key))
            {
                throw new InvalidOperationException(
                    "Loot Source Save có dữ liệu lỗi " +
                    "hoặc Key bị trùng."
                );
            }

            validated.Add(
                entry.key,
                (ZimboLootSourceState)entry.state
            );
        }

        serverStates.Clear();

        foreach (var pair in validated)
            serverStates.Add(pair.Key, pair.Value);

        releasedAt.Clear();
        playClock = Math.Max(0d, document.playClock);

        foreach (SourceEntry entry in document.entries)
            releasedAt[entry.key] = entry.releasedAt;

        OnWorldStateReplaced();

        if (logLootStore)
        {
            Debug.Log(
                "[Zimbo Loot] Đã đọc " + serverStates.Count +
                " nguồn Loot từ World Save.",
                this
            );
        }
    }

    public void InitializeForNewWorld()
    {
        serverStates.Clear();
        releasedAt.Clear();
        playClock = 0d;

        OnWorldStateReplaced();

        if (logLootStore)
        {
            Debug.Log(
                "[Zimbo Loot] Khởi tạo nguồn Loot cho World mới.",
                this
            );
        }
    }

    private void OnWorldStateReplaced()
    {
        nextProcessTime = 0f;

        if (!IsRunningServer())
            return;

        ApplyAllStates();
        BroadcastFullState();
    }

    // ==================================================
    // GIẢI PHÓNG
    // ==================================================

    private void OnDisable()
    {
        if (Instance != this)
            return;

        ZimboWorldSaveSystem target =
            saveSystem
                ? saveSystem
                : ZimboWorldSaveSystem.Instance;

        if (target && registered)
            target.Unregister(this);

        registered = false;
    }

    private void OnDestroy()
    {
        if (Instance != this)
            return;

        NetworkManager network =
            NetworkManager.Singleton;

        if (registeredMessaging != null &&
            network &&
            ReferenceEquals(
                network.CustomMessagingManager,
                registeredMessaging))
        {
            registeredMessaging.UnregisterNamedMessageHandler(
                RequestMessage
            );

            registeredMessaging.UnregisterNamedMessageHandler(
                FullStateMessage
            );

            registeredMessaging.UnregisterNamedMessageHandler(
                DeltaMessage
            );

            registeredMessaging.UnregisterNamedMessageHandler(
                HitMessage
            );
        }

        registeredMessaging = null;

        Instance = null;
    }

    private void OnValidate()
    {
        processInterval = Mathf.Max(0.02f, processInterval);
        maxSurfacePointsPerPass = Mathf.Max(0, maxSurfacePointsPerPass);
        clientRequestRetry = Mathf.Max(0.1f, clientRequestRetry);
    }
}
