
using System;
using System.Collections.Generic;
using System.Text;
using Unity.Netcode;
using UnityEngine;

/// <summary>
/// Lưu vật phẩm trên mặt đất theo từng World.
///
/// Sử dụng chung ZimboWorldSaveSystem.
/// Không tạo file Save riêng và không lưu NetworkObject ID.
///
/// Vật phẩm đặt sẵn trong Scene sử dụng ID cố định.
/// Vật phẩm sinh trong gameplay sử dụng GUID.
///
/// Server giữ dữ liệu kể cả khi World Item bị Despawn
/// do Chunk unload hoặc Server Shutdown.
/// </summary>
[DisallowMultipleComponent]
[DefaultExecutionOrder(600)]
public sealed class ZimboOnlineWorldItemStore :
    MonoBehaviour, IZimboWorldSaveParticipant
{
    [Serializable]
    private sealed class ItemEntry
    {
        public string id;
        public string itemId;
        public int amount;
        public Vector3 position;
        public long createdUtcTicks;
    }

    [Serializable]
    private sealed class ItemDocument
    {
        public int version = 1;

        public List<ItemEntry> entries =
            new List<ItemEntry>();
    }

    [Header("1. Tham chiếu")]

    [Tooltip(
        "Prefab World Item dùng để khôi phục vật phẩm " +
        "đã được lưu trong World.\n" +
        "Gán ZimboWorldItem.prefab hiện có, chứa " +
        "NetworkObject, NetworkTransform và ZimboWorldItem.\n" +
        "Prefab phải được đăng ký trong Network Prefabs.\n" +
        "Không gán một vật phẩm đang nằm trong Scene."
    )]
    [SerializeField]
    private ZimboWorldItem worldItemPrefab;

    [Tooltip(
        "Chunk Manager của World hiện tại.\n" +
        "Sử dụng để xác định Chunk chứa vật phẩm " +
        "đã được tải hay chưa.\n" +
        "Vật phẩm trong Chunk chưa tải chỉ tồn tại " +
        "trong dữ liệu Save, không cần NetworkObject.\n" +
        "Nếu để trống, script tự tìm Instance hiện có."
    )]
    [SerializeField]
    private ZimboWorldChunkManager chunkManager;

    [Header("2. Tải và giải phóng vật phẩm")]

    [Tooltip(
        "Khoảng thời gian giữa các lần kiểm tra " +
        "Chunk và khôi phục World Item, đơn vị giây thực.\n" +
        "Ví dụ 0.25 giây: kiểm tra khoảng 4 lần mỗi giây.\n" +
        "Giảm để vật phẩm xuất hiện nhanh hơn khi vào Chunk; " +
        "tăng để giảm tần suất kiểm tra trên Server."
    )]
    [SerializeField]
    private float streamingInterval = 0.25f;

    [Tooltip("Thời gian World Item còn nằm trong World trước khi tự dọn, tính bằng phút thực. Áp dụng cho cả vật phẩm đặt sẵn trong Chunk/Scene và vật phẩm rơi động; 30 phút mặc định. Item đặt sẵn được đánh dấu đã nhặt để không hồi sinh khi tải lại Chunk.")]
    [Min(1f)]
    [SerializeField]
    private float dynamicItemLifetimeMinutes = 30f;

    [Tooltip("Khoảng thời gian giữa các lượt tìm và dọn vật phẩm hết hạn.")]
    [Min(1f)]
    [SerializeField]
    private float cleanupIntervalSeconds = 30f;

    [Tooltip(
        "Số World Item tối đa được khôi phục trong " +
        "mỗi lượt kiểm tra Chunk.\n" +
        "Ví dụ 16 giúp chia việc Spawn nhiều vật phẩm " +
        "thành các lượt nhỏ để giảm giật khung hình.\n" +
        "Đặt 0 để khôi phục tất cả trong một lượt.\n" +
        "Đây không phải giới hạn số lượng vật phẩm " +
        "được lưu hoặc tồn tại trong World."
    )]
    [SerializeField]
    private int maxRestoresPerPass = 16;

    [Header("3. Lưu dữ liệu")]

    [Tooltip(
        "Lưu World khi Server kết thúc phiên mạng " +
        "nhưng Unity vẫn đang chạy.\n" +
        "Khi thoát ứng dụng hoặc dừng Play Mode, " +
        "WorldSaveSystem vẫn xử lý Save On Exit.\n" +
        "Không ghi Save từ Client."
    )]
    [SerializeField]
    private bool saveOnServerStop = true;

    [Header("4. Debug")]

    [Tooltip(
        "Ghi Console khi tải dữ liệu World Item, " +
        "khôi phục vật phẩm hoặc giải phóng chúng " +
        "do Chunk unload.\n" +
        "Tắt khi không cần theo dõi các thao tác này."
    )]
    [SerializeField]
    private bool logWorldItemStore = false;

    public static ZimboOnlineWorldItemStore Instance
    {
        get;
        private set;
    }

    private const string ScenePrefix = "scene:";
    private const string DynamicPrefix = "drop:";

    public string SaveKey =>
        "network.online-world-items";

    // Dữ liệu của tất cả vật phẩm thuộc World hiện tại.
    // Bao gồm vật phẩm trong Chunk chưa được tải.
    private readonly Dictionary<string, ItemEntry> records =
        new Dictionary<string, ItemEntry>(
            StringComparer.Ordinal
        );

    // Những vật phẩm hiện đang có NetworkObject trên Server.
    private readonly Dictionary<string, ZimboWorldItem> liveItems =
        new Dictionary<string, ZimboWorldItem>(
            StringComparer.Ordinal
        );

    // Những đối tượng thuộc World cũ cần được dọn
    // sau khi WorldSaveSystem hoàn tất chuyển World.
    private readonly HashSet<ZimboWorldItem> resetItems =
        new HashSet<ZimboWorldItem>();

    private readonly List<string> unloadBuffer =
        new List<string>();

    private readonly List<ItemEntry> restoreBuffer =
        new List<ItemEntry>();

    private readonly List<string> expiredBuffer =
        new List<string>();

    private ZimboWorldSaveSystem saveSystem;

    private bool registered;
    private bool wasRunningServer;

    private float nextStreamingTime;
    private float nextCleanupTime;

    public int SavedItemCount => records.Count;

    public int LiveItemCount => liveItems.Count;

    /// <summary>
    /// Prefab World Item dùng chung cho các hệ sinh vật phẩm
    /// khác trên Server (ví dụ Loot từ vật chứa và bề mặt).
    /// </summary>
    public ZimboWorldItem WorldItemPrefab => worldItemPrefab;

    private void Awake()
    {
        if (Instance && Instance != this)
        {
            Debug.LogError(
                "[Zimbo World Item Save] " +
                "Trùng World Item Store.",
                this
            );

            enabled = false;

            return;
        }

        Instance = this;

        ResolveReferences();
    }

    private void Start()
    {
        TryRegister();
    }

    private void ResolveReferences()
    {
        if (!saveSystem)
        {
            saveSystem =
                ZimboWorldSaveSystem.Instance;
        }

        if (!chunkManager)
        {
            chunkManager =
                ZimboWorldChunkManager.Instance;
        }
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

        // Client không được đăng ký để thay đổi
        // hoặc ghi dữ liệu World trên máy của nó.
        if (network &&
            network.IsListening &&
            !network.IsServer)
        {
            return false;
        }

        ResolveReferences();

        if (!saveSystem || !saveSystem.IsReady)
            return false;

        if (registered)
            return true;

        // WorldSaveSystem có thể đã tự đăng ký
        // Component này trong Start của nó.
        // Register cùng Participant là thao tác hợp lệ.
        registered =
            saveSystem.Register(this);

        return registered;
    }

    // ==================================================
    // XÁC THỰC DỮ LIỆU SAVE
    // ==================================================

    private static bool IsFinite(float value)
    {
        return !float.IsNaN(value) &&
               !float.IsInfinity(value);
    }

    private static bool IsFinite(Vector3 value)
    {
        return IsFinite(value.x) &&
               IsFinite(value.y) &&
               IsFinite(value.z);
    }

    private static bool IsSceneId(string id)
    {
        return !string.IsNullOrWhiteSpace(id) &&
               id.StartsWith(
                   ScenePrefix,
                   StringComparison.Ordinal
               ) &&
               id.Length > ScenePrefix.Length;
    }

    private static bool IsDynamicId(string id)
    {
        if (string.IsNullOrWhiteSpace(id) ||
            !id.StartsWith(
                DynamicPrefix,
                StringComparison.Ordinal))
        {
            return false;
        }

        return Guid.TryParseExact(
            id.Substring(DynamicPrefix.Length),
            "N",
            out _
        );
    }

    private static bool ValidateEntry(
        ItemEntry entry)
    {
        if (entry == null ||
            string.IsNullOrWhiteSpace(entry.id) ||
            string.IsNullOrWhiteSpace(entry.itemId) ||
            entry.amount < 0 ||
            Encoding.UTF8.GetByteCount(entry.itemId) > 60 ||
            !IsFinite(entry.position))
        {
            return false;
        }

        // Vật phẩm Scene được giữ bản ghi amount = 0
        // sau khi bị nhặt hết.
        //
        // Nếu xóa bản ghi này, lần sau mở Scene
        // vật phẩm gốc sẽ tự xuất hiện lại.
        if (IsSceneId(entry.id))
            return true;

        // Vật phẩm sinh runtime không có bản ghi
        // khi đã bị nhặt hết.
        return IsDynamicId(entry.id) &&
               entry.amount > 0;
    }

    private static string CreateDynamicId()
    {
        return DynamicPrefix +
               Guid.NewGuid().ToString("N");
    }

    // ==================================================
    // ĐĂNG KÝ WORLD ITEM TRÊN SERVER
    // ==================================================

    /// <summary>
    /// Được ZimboWorldItem gọi khi NetworkObject Spawn.
    ///
    /// Vật phẩm Scene:
    /// khôi phục theo ID cố định trong Inspector.
    ///
    /// Vật phẩm runtime mới:
    /// tạo GUID mới.
    ///
    /// Vật phẩm runtime từ Save:
    /// sử dụng lại GUID đã được lưu.
    /// </summary>
    public bool TryAttachServer(
        ZimboWorldItem item,
        bool isSceneItem,
        string sceneItemId,
        string restoredId,
        ZimboItemStack initialStack,
        out string persistentId,
        out ZimboItemStack restoredStack,
        out Vector3 restoredPosition)
    {
        persistentId = null;
        restoredStack = default;
        restoredPosition = Vector3.zero;

        if (!IsRunningServer() ||
            !item ||
            !item.IsServer ||
            !item.IsSpawned ||
            !TryRegister() ||
            initialStack.IsEmpty)
        {
            return false;
        }

        string id;

        if (isSceneItem)
        {
            if (string.IsNullOrWhiteSpace(sceneItemId))
            {
                Debug.LogError(
                    "[Zimbo World Item Save] " +
                    "World Item đặt trong Scene chưa có " +
                    "Persistent Scene Id.",
                    item
                );

                return false;
            }

            id = ScenePrefix + sceneItemId.Trim();
        }
        else if (!string.IsNullOrEmpty(restoredId))
        {
            if (!IsDynamicId(restoredId) ||
                !records.ContainsKey(restoredId))
            {
                return false;
            }

            id = restoredId;
        }
        else
        {
            do
            {
                id = CreateDynamicId();
            }
            while (records.ContainsKey(id));
        }

        // Không cho hai NetworkObject cùng sử dụng
        // một ID lưu trữ.
        if (liveItems.TryGetValue(
            id,
            out ZimboWorldItem existing) &&
            existing &&
            existing != item)
        {
            Debug.LogError(
                "[Zimbo World Item Save] Trùng ID: " + id,
                item
            );

            return false;
        }

        if (!records.TryGetValue(
            id,
            out ItemEntry entry))
        {
            // Vật phẩm chưa từng được lưu.
            entry = new ItemEntry
            {
                id = id,
                itemId = initialStack.ItemId.ToString(),
                amount = initialStack.Amount,
                position = item.transform.position,
                createdUtcTicks = DateTime.UtcNow.Ticks
            };

            if (!ValidateEntry(entry))
                return false;

            records.Add(id, entry);
        }
        else
        {
            if (!ValidateEntry(entry))
                return false;

            // Dữ liệu chưa nhặt hết phải có
            // Item Definition hợp lệ.
            //
            // Bản ghi amount = 0 được giữ kể cả
            // khi Item Definition cũ không còn tồn tại.
            if (entry.amount > 0 &&
                !item.CanRestoreSavedItemServer(
                    entry.itemId,
                    entry.amount))
            {
                Debug.LogError(
                    "[Zimbo World Item Save] " +
                    "Không khôi phục được Item: " +
                    entry.itemId +
                    ". Giữ nguyên dữ liệu Save.",
                    item
                );

                return false;
            }
        }

        liveItems[id] = item;

        persistentId = id;

        restoredPosition = entry.position;

        restoredStack =
            entry.amount > 0
                ? new ZimboItemStack(
                    entry.itemId,
                    entry.amount
                )
                : default;

        return true;
    }

    /// <summary>
    /// Kiểm tra World Item đang thuộc dữ liệu World
    /// hiện hành, không phải đối tượng của World cũ.
    /// </summary>
    public bool IsAttached(
        string id,
        ZimboWorldItem item)
    {
        if (!registered ||
            !isActiveAndEnabled ||
            !saveSystem ||
            !saveSystem.IsReady ||
            string.IsNullOrEmpty(id))
        {
            return false;
        }

        return liveItems.TryGetValue(
            id,
            out ZimboWorldItem current
        ) &&
        current == item;
    }

    // ==================================================
    // CẬP NHẬT SNAPSHOT
    // ==================================================

    /// <summary>
    /// Cập nhật dữ liệu trong bộ nhớ.
    ///
    /// Không ghi file tại mỗi lần vật phẩm di chuyển.
    /// WorldSaveSystem sẽ ghi chung dữ liệu này
    /// cùng Inventory, Position và World Time.
    /// </summary>
    public void RecordServer(
        string id,
        ZimboWorldItem item,
        ZimboItemStack stack,
        Vector3 position)
    {
        if (string.IsNullOrEmpty(id) ||
            !liveItems.TryGetValue(
                id,
                out ZimboWorldItem current) ||
            !ReferenceEquals(current, item))
        {
            return;
        }

        if (!records.TryGetValue(
            id,
            out ItemEntry entry))
        {
            return;
        }

        if (stack.IsEmpty)
        {
            if (IsSceneId(id))
            {
                // Giữ dấu xác nhận vật phẩm gốc
                // đã được nhặt hết.
                entry.amount = 0;

                if (IsFinite(position))
                    entry.position = position;
            }
            else
            {
                // Vật phẩm runtime đã nhặt hết:
                // không khôi phục ở lần Load tiếp theo.
                records.Remove(id);
            }

            return;
        }

        if (!IsFinite(position))
        {
            Debug.LogWarning(
                "[Zimbo World Item Save] " +
                "Vị trí không hợp lệ, giữ vị trí cũ.",
                item
            );
        }
        else
        {
            entry.position = position;
        }

        entry.itemId = stack.ItemId.ToString();
        entry.amount = stack.Amount;
    }

    /// <summary>
    /// Được gọi trước khi World Item bị giải phóng.
    ///
    /// Nếu Stack vẫn còn vật phẩm thì đây là
    /// Despawn do streaming hoặc kết thúc phiên mạng.
    /// Không xóa dữ liệu đã lưu.
    ///
    /// Nếu Stack rỗng thì ghi nhận đã nhặt hết.
    /// </summary>
    public void DetachServer(
        string id,
        ZimboWorldItem item,
        ZimboItemStack stack,
        Vector3 position)
    {
        if (string.IsNullOrEmpty(id) ||
            !liveItems.TryGetValue(
                id,
                out ZimboWorldItem current) ||
            !ReferenceEquals(current, item))
        {
            return;
        }

        RecordServer(
            id,
            item,
            stack,
            position
        );

        liveItems.Remove(id);
    }

    /// <summary>
    /// Hủy đăng ký nếu Spawn gặp lỗi.
    ///
    /// Vật phẩm mới sinh bị hủy bản ghi vì Inventory
    /// sẽ hoàn lại số lượng đã trừ.
    ///
    /// Vật phẩm khôi phục từ Save được giữ bản ghi
    /// để không mất dữ liệu chỉ vì Spawn thất bại.
    /// </summary>
    public void AbortSpawn(
        string id,
        ZimboWorldItem item,
        bool restoring)
    {
        if (string.IsNullOrEmpty(id) ||
            !liveItems.TryGetValue(
                id,
                out ZimboWorldItem current) ||
            !ReferenceEquals(current, item))
        {
            return;
        }

        liveItems.Remove(id);

        if (!restoring && IsDynamicId(id))
            records.Remove(id);
    }

    private void RefreshLiveRecords()
    {
        foreach (var pair in liveItems)
        {
            ZimboWorldItem item = pair.Value;

            // Nếu đối tượng đã bị Destroy bất thường,
            // giữ Snapshot gần nhất thay vì xóa dữ liệu.
            if (!item)
                continue;

            RecordServer(
                pair.Key,
                item,
                item.Stack,
                item.GetPersistentPosition()
            );
        }
    }

    // ==================================================
    // CHUNK STREAMING
    // ==================================================

    private void LateUpdate()
    {
        if (Instance != this)
            return;

        bool runningServer =
            IsRunningServer();

        if (!runningServer)
        {
            // Server vừa dừng nhưng ứng dụng vẫn chạy.
            // Các World Item đã Despawn sẽ giữ
            // Snapshot thông qua DetachServer.
            if (wasRunningServer)
            {
                wasRunningServer = false;

                NetworkManager network =
                    NetworkManager.Singleton;

                // Không ghi giữa lúc NGO vẫn đang
                // xử lý Shutdown.
                if (network &&
                    network.ShutdownInProgress)
                {
                    wasRunningServer = true;
                    return;
                }

                if (saveOnServerStop &&
                    registered &&
                    saveSystem &&
                    saveSystem.IsReady)
                {
                    saveSystem.SaveNow();
                }
            }

            return;
        }

        if (!wasRunningServer)
        {
            wasRunningServer = true;
            nextStreamingTime = 0f;
        }

        if (!TryRegister())
            return;

        ReconcileWorldChangeServer();

        CleanupExpiredDynamicItems();

        if (!IsFinite(streamingInterval) ||
            streamingInterval <= 0f)
        {
            return;
        }

        if (Time.unscaledTime < nextStreamingTime)
            return;

        nextStreamingTime =
            Time.unscaledTime + streamingInterval;

        RefreshLiveRecords();

        if (!chunkManager)
            chunkManager =
                ZimboWorldChunkManager.Instance;

        if (!chunkManager)
            return;

        UnloadDistantItemsServer();

        RestoreLoadedItemsServer();
    }

    private void CleanupExpiredDynamicItems()
    {
        if (Time.unscaledTime < nextCleanupTime)
            return;

        nextCleanupTime = Time.unscaledTime + Mathf.Max(1f, cleanupIntervalSeconds);
        long nowTicks = DateTime.UtcNow.Ticks;
        long lifetimeTicks = (long)(Mathf.Clamp(dynamicItemLifetimeMinutes, 1f, 10080f) * TimeSpan.TicksPerMinute);
        expiredBuffer.Clear();

        foreach (KeyValuePair<string, ItemEntry> pair in records)
        {
            ItemEntry entry = pair.Value;
            if ((!IsDynamicId(pair.Key) && !IsSceneId(pair.Key)) || entry == null || entry.amount <= 0)
                continue;

            // Bản Save cũ chưa có thời điểm tạo: bắt đầu tính TTL sau khi nâng phiên bản.
            if (entry.createdUtcTicks <= 0)
            {
                entry.createdUtcTicks = NormalizeCreatedUtcTicks(entry.createdUtcTicks, nowTicks);
                continue;
            }

            if (HasExpired(entry.createdUtcTicks, nowTicks, lifetimeTicks))
                expiredBuffer.Add(pair.Key);
        }

        if (expiredBuffer.Count == 0)
            return;

        foreach (string id in expiredBuffer)
        {
            if (KeepExpiredRecord(id) && records.TryGetValue(id, out ItemEntry sceneEntry))
                sceneEntry.amount = 0; // Tombstone: ngăn item prefab xuất hiện lại sau Chunk reload.
            else
                records.Remove(id);

            if (!liveItems.TryGetValue(id, out ZimboWorldItem item))
                continue;

            // Remove the link first so OnNetworkDespawn does not re-save an expired drop.
            liveItems.Remove(id);
            if (item && item.IsSpawned && item.NetworkObject)
                item.NetworkObject.Despawn(true);
        }

        if (logWorldItemStore)
            Debug.Log("[Zimbo World Item Save] Đã dọn " + expiredBuffer.Count + " vật phẩm rơi hết hạn.", this);

        ZimboWorldSaveSystem.RequestSaveSoon();
    }

    private static long NormalizeCreatedUtcTicks(long createdUtcTicks, long nowUtcTicks) =>
        createdUtcTicks > 0 ? createdUtcTicks : nowUtcTicks;

    private static bool HasExpired(long createdUtcTicks, long nowUtcTicks, long lifetimeTicks) =>
        createdUtcTicks > 0 && nowUtcTicks >= createdUtcTicks &&
        nowUtcTicks - createdUtcTicks >= lifetimeTicks;

    private static bool KeepExpiredRecord(string id) => IsSceneId(id);

    private bool IsChunkLoaded(
        Vector3 position)
    {
        if (!chunkManager ||
            !IsFinite(position))
        {
            return false;
        }

        Vector2Int coordinate =
            chunkManager.WorldToChunkCoordinate(
                position
            );

        return chunkManager.TryGetLoadedChunk(
            coordinate,
            out GameObject chunk
        ) &&
        chunk &&
        chunk.activeInHierarchy;
    }

    /// <summary>
    /// Vật phẩm runtime đứng yên không cần tiếp tục
    /// tồn tại dưới dạng NetworkObject nếu Chunk
    /// chứa nó đã bị unload.
    ///
    /// Không giải phóng vật phẩm đang bay giữa
    /// các Chunk. Chờ hiệu ứng văng kết thúc.
    /// </summary>
    private void UnloadDistantItemsServer()
    {
        unloadBuffer.Clear();

        foreach (var pair in liveItems)
        {
            // Scene Item được giữ làm đối tượng gốc,
            // kể cả khi số lượng của nó bằng 0.
            if (!IsDynamicId(pair.Key))
                continue;

            ZimboWorldItem item = pair.Value;

            if (!item)
            {
                unloadBuffer.Add(pair.Key);
                continue;
            }

            if (!item.IsSpawned ||
                item.IsFlying)
            {
                continue;
            }

            if (!IsChunkLoaded(
                item.transform.position))
            {
                unloadBuffer.Add(pair.Key);
            }
        }

        // Không thay đổi Dictionary trong lúc
        // đang duyệt các phần tử của nó.
        foreach (string id in unloadBuffer)
        {
            if (!liveItems.TryGetValue(
                id,
                out ZimboWorldItem item))
            {
                continue;
            }

            if (!item)
            {
                liveItems.Remove(id);
                continue;
            }

            RecordServer(
                id,
                item,
                item.Stack,
                item.GetPersistentPosition()
            );

            // OnNetworkDespawn tiếp tục giữ
            // bản ghi và gỡ liên kết NetworkObject.
            if (item.IsSpawned)
                item.NetworkObject.Despawn(true);

            if (logWorldItemStore)
            {
                Debug.Log(
                    "[Zimbo World Item Save] Unload: " +
                    id,
                    this
                );
            }
        }
    }

    /// <summary>
    /// Chỉ tạo lại vật phẩm đã lưu khi Chunk
    /// tương ứng thực sự có mặt trên Server.
    ///
    /// Khôi phục đứng yên, không phát lại animation
    /// văng đồ của lần chơi trước.
    /// </summary>
    private void RestoreLoadedItemsServer()
    {
        if (!worldItemPrefab)
            return;

        restoreBuffer.Clear();

        foreach (var pair in records)
        {
            ItemEntry entry = pair.Value;

            if (!IsDynamicId(entry.id) ||
                entry.amount <= 0 ||
                liveItems.ContainsKey(entry.id) ||
                !IsChunkLoaded(entry.position))
            {
                continue;
            }

            restoreBuffer.Add(entry);
        }

        restoreBuffer.Sort(
            (a, b) =>
                string.CompareOrdinal(a.id, b.id)
        );

        int restoredCount = 0;

        foreach (ItemEntry entry in restoreBuffer)
        {
            if (maxRestoresPerPass > 0 &&
                restoredCount >= maxRestoresPerPass)
            {
                break;
            }

            // Phòng trường hợp bản ghi đã thay đổi
            // trong lúc khôi phục các vật phẩm khác.
            if (!records.ContainsKey(entry.id) ||
                liveItems.ContainsKey(entry.id))
            {
                continue;
            }

            restoredCount++;

            ZimboWorldItem restored =
                ZimboWorldItem.SpawnServer(
                    worldItemPrefab,
                    entry.itemId,
                    entry.amount,
                    entry.position,
                    false,
                    entry.id
                );

            if (!restored)
            {
                // Không xóa bản ghi chỉ vì không
                // thể tạo NetworkObject ở lượt này.
                continue;
            }

            if (logWorldItemStore)
            {
                Debug.Log(
                    "[Zimbo World Item Save] Restore" +
                    " | ID=" + entry.itemId +
                    " | Amount=" + entry.amount +
                    " | Position=" + entry.position,
                    restored
                );
            }
        }
    }

    // ==================================================
    // WORLD SAVE PARTICIPANT
    // ==================================================

    /// <summary>
    /// Tạo Snapshot của toàn bộ World Item,
    /// bao gồm cả những vật phẩm chưa Spawn.
    ///
    /// Không chỉ tìm GameObject trong Scene vì
    /// làm như vậy sẽ bỏ sót các Chunk đã unload.
    /// </summary>
    public string CaptureWorldState()
    {
        RefreshLiveRecords();

        ItemDocument document =
            new ItemDocument();

        foreach (var pair in records)
        {
            if (!ValidateEntry(pair.Value))
            {
                throw new InvalidOperationException(
                    "World Item Snapshot không hợp lệ: " +
                    pair.Key +
                    ". Dừng lưu để bảo vệ dữ liệu."
                );
            }

            document.entries.Add(pair.Value);
        }

        document.entries.Sort(
            (a, b) =>
                string.CompareOrdinal(a.id, b.id)
        );

        return JsonUtility.ToJson(document);
    }

    /// <summary>
    /// Kiểm tra toàn bộ tài liệu trước khi
    /// thay thế dữ liệu World hiện tại.
    /// </summary>
    public void ApplyWorldState(string json)
    {
        if (string.IsNullOrWhiteSpace(json))
        {
            throw new InvalidOperationException(
                "World Item Save trống."
            );
        }

        ItemDocument document =
            JsonUtility.FromJson<ItemDocument>(
                json
            );

        if (document == null ||
            document.version != 1 ||
            document.entries == null)
        {
            throw new InvalidOperationException(
                "World Item Save không hợp lệ."
            );
        }

        Dictionary<string, ItemEntry> validated =
            new Dictionary<string, ItemEntry>(
                StringComparer.Ordinal
            );

        foreach (ItemEntry entry in document.entries)
        {
            if (!ValidateEntry(entry) ||
                validated.ContainsKey(entry.id))
            {
                throw new InvalidOperationException(
                    "World Item Save có dữ liệu lỗi " +
                    "hoặc ID bị trùng."
                );
            }

            validated.Add(entry.id, entry);
        }

        QueueWorldReset();

        records.Clear();

        foreach (var pair in validated)
            records.Add(pair.Key, pair.Value);

        nextStreamingTime = 0f;

        if (logWorldItemStore)
        {
            Debug.Log(
                "[Zimbo World Item Save] Đã đọc " +
                records.Count +
                " bản ghi từ World Save.",
                this
            );
        }
    }

    /// <summary>
    /// World mới không sử dụng dữ liệu vật phẩm
    /// của World trước đó.
    /// </summary>
    public void InitializeForNewWorld()
    {
        QueueWorldReset();

        records.Clear();

        nextStreamingTime = 0f;

        if (logWorldItemStore)
        {
            Debug.Log(
                "[Zimbo World Item Save] " +
                "Khởi tạo dữ liệu World Item mới.",
                this
            );
        }
    }

    // ==================================================
    // ĐỔI WORLD
    // ==================================================

    /// <summary>
    /// Gỡ liên kết các NetworkObject của World cũ.
    ///
    /// Chưa Despawn ngay trong ApplyWorldState,
    /// vì WorldSaveSystem có thể đang áp dụng
    /// hoặc hoàn tác nhiều Participant khác.
    /// </summary>
    private void QueueWorldReset()
    {
        foreach (ZimboWorldItem item in liveItems.Values)
        {
            if (item)
                resetItems.Add(item);
        }

        liveItems.Clear();
    }

    private void ReconcileWorldChangeServer()
    {
        if (resetItems.Count == 0)
            return;

        ZimboWorldItem[] previousItems =
            new ZimboWorldItem[resetItems.Count];

        resetItems.CopyTo(previousItems);

        resetItems.Clear();

        foreach (ZimboWorldItem item in previousItems)
        {
            if (!item || !item.IsSpawned)
                continue;

            // Scene Item được khôi phục theo dữ liệu
            // World mới. Runtime Item của World cũ
            // được giải phóng.
            item.ReconcileWorldChangeServer();
        }
    }

    // ==================================================
    // GIẢI PHÓNG SAVE PARTICIPANT
    // ==================================================

    private void OnDisable()
    {
        if (Instance != this)
            return;

        // Unregister sẽ giữ Snapshot cuối cùng
        // trong WorldSaveSystem trước khi Store
        // bị giải phóng.
        ZimboWorldSaveSystem target =
            saveSystem
                ? saveSystem
                : ZimboWorldSaveSystem.Instance;

        if (target)
            target.Unregister(this);

        registered = false;
    }

    private void OnDestroy()
    {
        if (Instance == this)
            Instance = null;
    }

    // ==================================================
    // DEBUG
    // ==================================================

    [ContextMenu("DEBUG - Save World Items (Server)")]
    private void DebugSaveWorldItems()
    {
        if (!Application.isPlaying ||
            !IsRunningServer() ||
            !TryRegister())
        {
            return;
        }

        if (saveSystem.SaveNow())
        {
            Debug.Log(
                "[Zimbo World Item Save] Save thành công." +
                "\nWorld: " + saveSystem.WorldName +
                "\nSaved Records: " + records.Count +
                "\nLive Items: " + liveItems.Count +
                "\nDirectory: " +
                saveSystem.WorldsDirectory,
                this
            );
        }
        else
        {
            Debug.LogError(
                "[Zimbo World Item Save] Save thất bại.",
                this
            );
        }
    }
}
