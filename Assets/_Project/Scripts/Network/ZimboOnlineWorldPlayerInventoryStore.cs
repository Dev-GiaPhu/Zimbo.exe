using System;
using System.Collections.Generic;
using System.Text;
using Unity.Netcode;
using UnityEngine;

/// <summary>
/// Dữ liệu một ô vật phẩm được lưu trong World.
/// Không sử dụng NetworkObject ID vì ID có thể
/// thay đổi khi Player kết nối lại.
/// </summary>
[Serializable]
public sealed class ZimboSavedInventorySlot
{
    public string itemId;
    public int amount;
}

/// <summary>
/// Dữ liệu Inventory của một Player.
/// Giữ nguyên vị trí vật phẩm và các ô trống.
/// </summary>
[Serializable]
public sealed class ZimboSavedInventory
{
    public int bagCapacity;

    public int selectedHotbar = -1;

    public List<ZimboSavedInventorySlot> bag =
        new List<ZimboSavedInventorySlot>();

    public List<ZimboSavedInventorySlot> hotbar =
        new List<ZimboSavedInventorySlot>();

    // ADV-DF-18: số đạn còn trong băng của từng vũ khí.
    public List<ZimboSavedMagazine> magazines =
        new List<ZimboSavedMagazine>();
}

[Serializable]
public sealed class ZimboSavedMagazine
{
    public string weapon;
    public int ammo;
}

/// <summary>
/// Quản lý Inventory của các Player trong World.
///
/// Sử dụng chung ZimboWorldSaveSystem hiện tại.
/// Chỉ Server được thay đổi dữ liệu Inventory.
///
/// Mỗi Session Token có một Inventory riêng.
/// Session Token hiện chỉ dành cho kiểm thử,
/// chưa thay thế hệ thống tài khoản chính thức.
/// </summary>
[DisallowMultipleComponent]
[DefaultExecutionOrder(500)]
public sealed class ZimboOnlineWorldPlayerInventoryStore :
    MonoBehaviour, IZimboWorldSaveParticipant
{
    [Serializable]
    private sealed class PlayerEntry
    {
        public string id;

        public ZimboSavedInventory inventory;
    }

    [Serializable]
    private sealed class InventoryDocument
    {
        public int version = 1;

        public List<PlayerEntry> entries =
            new List<PlayerEntry>();
    }

    /// <summary>
    /// Liên kết giữa Session Token và Player
    /// đang hoạt động trên Server.
    /// </summary>
    private sealed class ActiveSession
    {
        public ZimboOnlineInventory Inventory;

        public Action ChangedHandler;
    }

    public static ZimboOnlineWorldPlayerInventoryStore Instance
    {
        get;
        private set;
    }

    [Header("1. Lưu Inventory")]

    [Tooltip(
        "Lưu World ngay khi Player ngắt kết nối.\n" +
        "AutoSave của World vẫn hoạt động độc lập.\n" +
        "Bật để giảm khả năng mất vật phẩm gần nhất."
    )]
    [SerializeField]
    private bool saveOnPlayerDisconnect = true;

    [Tooltip("Vũ khí mặc định cho Player mới (chưa có Save). Để trống = không tặng.")]
    [SerializeField]
    private string starterWeaponId = "weapon.bat";

    [Tooltip("Ô Hotbar (1-4) đặt vũ khí mặc định. GDD: ô 3 = cận chiến.")]
    [Range(1, 4)]
    [SerializeField]
    private int starterHotbarSlot = 3;

    [Header("2. Debug")]

    [Tooltip(
        "Ghi Console khi Inventory được đăng ký, " +
        "khôi phục hoặc lưu khi disconnect.\n" +
        "Không tạo log liên tục mỗi frame."
    )]
    [SerializeField]
    private bool logInventoryStore = false;

    // Dữ liệu mới nhất của từng Player,
    // bao gồm cả Player đã disconnect.
    private readonly Dictionary<string, ZimboSavedInventory>
        inventories =
            new Dictionary<string, ZimboSavedInventory>(
                StringComparer.Ordinal
            );

    // Những Player đang kết nối và được phép
    // thay đổi Inventory tương ứng.
    private readonly Dictionary<string, ActiveSession>
        activeSessions =
            new Dictionary<string, ActiveSession>(
                StringComparer.Ordinal
            );

    private ZimboWorldSaveSystem saveSystem;

    private bool registered;

    public string SaveKey =>
        "network.online-player-inventories";

    private void Awake()
    {
        if (Instance && Instance != this)
        {
            Debug.LogError(
                "[Zimbo Inventory Save] " +
                "Trùng Inventory Store.",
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
               network.IsServer;
    }

    /// <summary>
    /// Đăng ký với WorldSave hiện có.
    ///
    /// WorldSave có thể tự đăng ký Component
    /// trong Scene trước khi Start được gọi.
    /// Register hỗ trợ trường hợp đăng ký lại
    /// cùng một Participant.
    /// </summary>
    private bool TryRegister()
    {
        if (Instance != this)
            return false;

        NetworkManager network =
            NetworkManager.Singleton;

        if (network &&
            network.IsListening &&
            !network.IsServer)
        {
            return false;
        }

        if (!saveSystem)
        {
            saveSystem =
                ZimboWorldSaveSystem.Instance;
        }

        if (!saveSystem || !saveSystem.IsReady)
            return false;

        if (registered)
            return true;

        registered =
            saveSystem.Register(this);

        return registered;
    }

    /// <summary>
    /// Đăng ký Inventory sau khi Session Token
    /// được PlayerBridge chấp nhận trên Server.
    ///
    /// Không nhận dữ liệu vật phẩm từ Client.
    /// Không ghi đè Save cũ nếu khôi phục thất bại.
    /// </summary>
    public bool BindPlayer(
        string token,
        ZimboOnlineInventory inventory)
    {
        if (!IsRunningServer() ||
            !inventory ||
            !inventory.IsSpawned ||
            !inventory.IsServer ||
            !IsValidToken(token))
        {
            return false;
        }

        if (!inventory.Database ||
            !inventory.Database.IsValid)
        {
            Debug.LogError(
                "[Zimbo Inventory Save] " +
                "Item Database không hợp lệ.",
                inventory
            );

            return false;
        }

        if (!TryRegister())
        {
            Debug.LogError(
                "[Zimbo Inventory Save] " +
                "World Save chưa sẵn sàng.",
                this
            );

            return false;
        }

        // Không cho hai Player đang kết nối
        // cùng sử dụng một Inventory.
        if (activeSessions.TryGetValue(
            token,
            out ActiveSession existing))
        {
            if (existing.Inventory == inventory)
                return inventory.IsPersistenceReady;

            if (existing.Inventory &&
                existing.Inventory.IsSpawned)
            {
                Debug.LogWarning(
                    "[Zimbo Inventory Save] " +
                    "Session đang được sử dụng.",
                    this
                );

                return false;
            }

            RemoveSession(token);
        }

        bool hasSave =
            inventories.TryGetValue(
                token,
                out ZimboSavedInventory saved
            );

        // Chỉ khôi phục dữ liệu do Server lưu.
        // Không tạo túi mới nếu Save hiện có bị lỗi.
        if (hasSave)
        {
            if (!inventory.TryRestoreSavedInventoryServer(
                saved))
            {
                Debug.LogError(
                    "[Zimbo Inventory Save] " +
                    "Không thể khôi phục Inventory.\n" +
                    "Giữ nguyên Save cũ để bảo vệ dữ liệu.",
                    inventory
                );

                return false;
            }
        }

        ActiveSession session =
            new ActiveSession
            {
                Inventory = inventory
            };

        session.ChangedHandler = () =>
        {
            RecordInventory(
                token,
                inventory
            );
        };

        activeSessions.Add(
            token,
            session
        );

        inventory.Changed +=
            session.ChangedHandler;

        // Chỉ cho phép gameplay thay đổi Inventory
        // sau khi Session đã đăng ký thành công.
        inventory.MarkPersistenceReadyServer();

        // Player mới: tặng vũ khí cận chiến mặc định (Bat).
        if (!hasSave && !string.IsNullOrWhiteSpace(starterWeaponId))
        {
            int added = inventory.TryAddItemToSlotServer(starterWeaponId, 1, true, starterHotbarSlot - 1);

            if (added <= 0)
                inventory.TryAddItemServer(starterWeaponId, 1);
        }

        RecordInventory(
            token,
            inventory
        );

        if (logInventoryStore)
        {
            Debug.Log(
                "[Zimbo Inventory Save] Player " +
                inventory.OwnerClientId +
                (hasSave
                    ? " đã khôi phục Inventory."
                    : " đã tạo Inventory mới.") +
                "\nBag Capacity: " +
                inventory.BagCount +
                "\nBag Items: " +
                CountOccupiedSlots(
                    inventories[token].bag
                ) +
                "\nHotbar Items: " +
                CountOccupiedSlots(
                    inventories[token].hotbar
                ),
                inventory
            );
        }

        return true;
    }

    /// <summary>
    /// Ghi Snapshot mới nhất trong bộ nhớ Server.
    ///
    /// Không ghi file liên tục khi kéo thả Item.
    /// WorldSave sẽ ghi Snapshot theo chu kỳ AutoSave
    /// hoặc khi Player ngắt kết nối.
    /// </summary>
    private void RecordInventory(
        string token,
        ZimboOnlineInventory inventory)
    {
        if (!inventory ||
            !inventory.IsServer ||
            !inventory.IsSpawned ||
            !inventory.IsPersistenceReady)
        {
            return;
        }

        if (!activeSessions.TryGetValue(
            token,
            out ActiveSession session) ||
            session.Inventory != inventory)
        {
            return;
        }

        ZimboSavedInventory snapshot =
            inventory.CaptureSavedInventoryServer();

        if (snapshot == null)
            return;

        if (!ValidateDocumentInventory(snapshot))
        {
            Debug.LogError(
                "[Zimbo Inventory Save] " +
                "Snapshot mới không hợp lệ. " +
                "Không thay thế Snapshot cũ.",
                inventory
            );

            return;
        }

        inventories[token] = snapshot;
    }

    /// <summary>
    /// Kết thúc phiên Player và giữ lại Inventory.
    ///
    /// Khi NGO đã chuyển sang trạng thái Despawn,
    /// sử dụng Snapshot gần nhất được ghi từ Changed.
    ///
    /// Không phụ thuộc hoàn toàn vào IsListening
    /// vì Server có thể đang trong quá trình Shutdown.
    /// </summary>
    public void UnbindPlayer(
        string token,
        ZimboOnlineInventory inventory)
    {
        if (string.IsNullOrEmpty(token))
            return;

        if (!activeSessions.TryGetValue(
            token,
            out ActiveSession session))
        {
            return;
        }

        if (session.Inventory != inventory)
            return;

        // Nếu Player vẫn Spawn, cập nhật lần cuối.
        // Nếu đã Despawn, giữ Snapshot đã lưu trước đó.
        RecordInventory(
            token,
            inventory
        );

        RemoveSession(token);

        if (inventory)
            inventory.ClearPersistenceReadyServer();

        if (saveOnPlayerDisconnect &&
            registered &&
            saveSystem &&
            saveSystem.IsReady)
        {
            // Chỉ Session đã được Server đăng ký
            // mới có thể đi đến đoạn lưu này.
            bool saved =
                saveSystem.SaveNow();

            if (!saved)
            {
                Debug.LogWarning(
                    "[Zimbo Inventory Save] " +
                    "Chưa ghi được World khi disconnect. " +
                    "Snapshot vẫn được giữ trong bộ nhớ.",
                    this
                );
            }
            else if (logInventoryStore)
            {
                Debug.Log(
                    "[Zimbo Inventory Save] " +
                    "Đã ghi Inventory vào World Save.",
                    this
                );
            }
        }

        if (logInventoryStore)
        {
            Debug.Log(
                "[Zimbo Inventory Save] " +
                "Đã kết thúc phiên Inventory.",
                this
            );
        }
    }

    private void RemoveSession(string token)
    {
        if (!activeSessions.TryGetValue(
            token,
            out ActiveSession session))
        {
            return;
        }

        if (session.Inventory)
        {
            session.Inventory.Changed -=
                session.ChangedHandler;
        }

        activeSessions.Remove(token);
    }

    private void ClearActiveSessions()
    {
        foreach (
            KeyValuePair<string, ActiveSession> pair
            in activeSessions)
        {
            ActiveSession session = pair.Value;

            if (!session.Inventory)
                continue;

            session.Inventory.Changed -=
                session.ChangedHandler;

            session.Inventory.ClearPersistenceReadyServer();
        }

        activeSessions.Clear();
    }

    /// <summary>
    /// WorldSave gọi khi tạo tài liệu Save.
    ///
    /// Lưu Inventory của cả Player đang Online
    /// và Player đã ngắt kết nối.
    /// </summary>
    public string CaptureWorldState()
    {
        InventoryDocument document =
            new InventoryDocument();

        foreach (
            KeyValuePair<string, ZimboSavedInventory> pair
            in inventories)
        {
            if (!IsValidToken(pair.Key) ||
                !ValidateDocumentInventory(pair.Value))
            {
                throw new InvalidOperationException(
                    "Inventory Snapshot không hợp lệ. " +
                    "Dừng lưu để bảo vệ dữ liệu."
                );
            }

            document.entries.Add(
                new PlayerEntry
                {
                    id = pair.Key,
                    inventory = pair.Value
                }
            );
        }

        // Cố định thứ tự để dễ kiểm tra dữ liệu.
        document.entries.Sort(
            (a, b) =>
                string.CompareOrdinal(
                    a.id,
                    b.id
                )
        );

        return JsonUtility.ToJson(document);
    }

    /// <summary>
    /// Đọc dữ liệu Inventory thuộc World đã chọn.
    ///
    /// Kiểm tra toàn bộ tài liệu trước khi
    /// thay thế dữ liệu đang giữ trong bộ nhớ.
    /// </summary>
    public void ApplyWorldState(string json)
    {
        if (string.IsNullOrWhiteSpace(json))
        {
            throw new InvalidOperationException(
                "Inventory Save trống."
            );
        }

        InventoryDocument document =
            JsonUtility.FromJson<InventoryDocument>(
                json
            );

        if (document == null ||
            document.version != 1 ||
            document.entries == null)
        {
            throw new InvalidOperationException(
                "Inventory Save không hợp lệ."
            );
        }

        Dictionary<string, ZimboSavedInventory> restored =
            new Dictionary<string, ZimboSavedInventory>(
                StringComparer.Ordinal
            );

        foreach (PlayerEntry entry in document.entries)
        {
            if (entry == null ||
                !IsValidToken(entry.id) ||
                !ValidateDocumentInventory(
                    entry.inventory) ||
                restored.ContainsKey(entry.id))
            {
                throw new InvalidOperationException(
                    "Inventory Save chứa Player trùng ID " +
                    "hoặc dữ liệu vật phẩm không hợp lệ."
                );
            }

            restored.Add(
                entry.id,
                entry.inventory
            );
        }

        // Không mang liên kết Player của World cũ
        // sang World mới.
        ClearActiveSessions();

        inventories.Clear();

        foreach (
            KeyValuePair<string, ZimboSavedInventory> pair
            in restored)
        {
            inventories.Add(
                pair.Key,
                pair.Value
            );
        }

        if (logInventoryStore)
        {
            Debug.Log(
                "[Zimbo Inventory Save] Đã tải " +
                inventories.Count +
                " Inventory từ World Save.",
                this
            );
        }
    }

    /// <summary>
    /// Kiểm tra cấu trúc tài liệu Inventory.
    ///
    /// Việc kiểm tra Item Database và loại Hotbar
    /// được thực hiện khi khôi phục Player.
    /// </summary>
    private static bool ValidateDocumentInventory(
        ZimboSavedInventory inventory)
    {
        if (inventory == null ||
            inventory.bagCapacity <= 0 ||
            inventory.bag == null ||
            inventory.hotbar == null)
        {
            return false;
        }

        if (inventory.bag.Count !=
            inventory.bagCapacity)
        {
            return false;
        }

        if (inventory.hotbar.Count != 4)
            return false;

        if (inventory.selectedHotbar < -1 ||
            inventory.selectedHotbar >= 4)
        {
            return false;
        }

        return
            ValidateSlots(inventory.bag) &&
            ValidateSlots(inventory.hotbar);
    }

    private static bool ValidateSlots(
        List<ZimboSavedInventorySlot> slots)
    {
        foreach (ZimboSavedInventorySlot slot in slots)
        {
            if (slot == null ||
                slot.amount < 0)
            {
                return false;
            }

            if (slot.amount == 0)
            {
                if (!string.IsNullOrEmpty(slot.itemId))
                    return false;

                continue;
            }

            if (string.IsNullOrWhiteSpace(slot.itemId))
                return false;

            if (Encoding.UTF8.GetByteCount(
                slot.itemId) > 60)
            {
                return false;
            }
        }

        return true;
    }

    private static int CountOccupiedSlots(
        List<ZimboSavedInventorySlot> slots)
    {
        if (slots == null)
            return 0;

        int count = 0;

        foreach (ZimboSavedInventorySlot slot in slots)
        {
            if (slot != null &&
                slot.amount > 0)
            {
                count++;
            }
        }

        return count;
    }

    /// <summary>
    /// World mới không sử dụng Inventory
    /// của World đã chơi trước đó.
    /// </summary>
    public void InitializeForNewWorld()
    {
        ClearActiveSessions();

        inventories.Clear();

        if (logInventoryStore)
        {
            Debug.Log(
                "[Zimbo Inventory Save] " +
                "Khởi tạo Inventory Store cho World mới.",
                this
            );
        }
    }

    private static bool IsValidToken(string token)
    {
        return !string.IsNullOrEmpty(token) &&
               Guid.TryParseExact(
                   token,
                   "N",
                   out _
               );
    }

    /// <summary>
    /// Hủy đăng ký trước khi Component bị Destroy.
    /// WorldSave giữ lại Snapshot khi Unregister.
    /// </summary>
    private void OnDisable()
    {
        if (Instance != this)
            return;

        ClearActiveSessions();

        ZimboWorldSaveSystem targetSaveSystem =
            saveSystem
                ? saveSystem
                : ZimboWorldSaveSystem.Instance;

        if (targetSaveSystem)
        {
            targetSaveSystem.Unregister(this);
        }

        registered = false;
        saveSystem = null;
    }

    private void OnDestroy()
    {
        if (Instance == this)
            Instance = null;
    }

    /// <summary>
    /// Lưu World thủ công để kiểm thử dữ liệu Inventory.
    /// Chỉ sử dụng trên Server.
    /// </summary>
    [ContextMenu("DEBUG - Save Inventory World (Server)")]
    private void DebugSaveInventoryWorld()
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
                "[Zimbo Inventory Save] Save thành công." +
                "\nWorld: " + saveSystem.WorldName +
                "\nDirectory: " +
                saveSystem.WorldsDirectory,
                this
            );
        }
        else
        {
            Debug.LogError(
                "[Zimbo Inventory Save] Save thất bại.",
                this
            );
        }
    }
}