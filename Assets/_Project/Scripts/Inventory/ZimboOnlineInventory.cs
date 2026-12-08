
using System;
using System.Collections.Generic;
using System.Text;
using Unity.Collections;
using Unity.Netcode;
using UnityEngine;

/// <summary>
/// Dữ liệu một ô vật phẩm được đồng bộ qua NGO.
/// </summary>
public struct ZimboItemStack :
    INetworkSerializable, IEquatable<ZimboItemStack>
{
    public FixedString64Bytes ItemId;
    public int Amount;

    public bool IsEmpty =>
        ItemId.Length == 0 || Amount <= 0;

    public ZimboItemStack(string id, int amount)
    {
        ItemId = new FixedString64Bytes(id);
        Amount = amount;
    }

    public void NetworkSerialize<T>(
        BufferSerializer<T> serializer)
        where T : IReaderWriter
    {
        serializer.SerializeValue(ref ItemId);
        serializer.SerializeValue(ref Amount);
    }

    public bool Equals(ZimboItemStack other)
    {
        return ItemId.Equals(other.ItemId) &&
               Amount == other.Amount;
    }

    public override bool Equals(object obj)
    {
        return obj is ZimboItemStack other &&
               Equals(other);
    }

    public override int GetHashCode()
    {
        unchecked
        {
            return ItemId.GetHashCode() * 397 ^ Amount;
        }
    }
}

/// <summary>
/// Quản lý Inventory và Hotbar của Player Online.
///
/// Server xác thực mọi thao tác thay đổi vật phẩm.
/// Chỉ cho phép thao tác sau khi dữ liệu Save
/// đã được khôi phục hoặc khởi tạo thành công.
///
/// Hỗ trợ chuyển Stack, nhặt vào đúng Slot và
/// thả vật phẩm từ đúng Slot trở lại World.
/// </summary>
[DisallowMultipleComponent]
[RequireComponent(typeof(NetworkObject))]
public sealed class ZimboOnlineInventory : NetworkBehaviour
{
    [Header("1. Item Database")]

    [Tooltip(
        "Database chứa toàn bộ định nghĩa vật phẩm.\n" +
        "Server sử dụng để xác thực ID, Stack và loại Item."
    )]
    [SerializeField]
    private ZimboItemDatabase database;

    [Header("2. Sức chứa")]

    [Tooltip(
        "Số ô Inventory ban đầu của Player mới.\n" +
        "Player cũ sử dụng sức chứa được lưu trong World.\n" +
        "Có thể chỉnh trong Play Mode trên Server " +
        "khi bật Runtime Capacity Editing."
    )]
    [SerializeField]
    [Min(1)]
    private int bagCapacity = 24;

    [Tooltip(
        "Giới hạn kỹ thuật của số ô Inventory.\n" +
        "Không phải giới hạn nâng cấp chính thức."
    )]
    [SerializeField]
    [Min(1)]
    private int maxBagCapacity = 240;

    [Header("3. Kiểm tra yêu cầu")]

    [Tooltip(
        "Thời gian tối thiểu giữa hai yêu cầu " +
        "chuyển vật phẩm, tính bằng giây.\n" +
        "Áp dụng cả chuyển Slot, kéo Nearby vào Slot " +
        "và thả đồ xuống World.\n" +
        "Tăng giá trị để hạn chế gửi yêu cầu liên tục; " +
        "giá trị quá lớn có thể làm thao tác UI chậm."
    )]
    [SerializeField]
    [Min(0f)]
    private float requestCooldown = 0.03f;

    [Header("4. Debug")]

    [Tooltip(
        "Cho phép chỉnh Bag Capacity trong Play Mode " +
        "trên Server trong Unity Editor.\n" +
        "Không có hiệu lực trên Client hoặc bản Build."
    )]
    [SerializeField]
    private bool allowRuntimeCapacityEditing = true;

    [Tooltip(
        "Ghi log khi thêm, chuyển, xóa vật phẩm, " +
        "thay đổi sức chứa hoặc khôi phục Inventory."
    )]
    [SerializeField]
    private bool logInventory = false;

    [Header("5. Thả vật phẩm xuống World")]

    [Tooltip(
        "Prefab World Item dùng chung cho vật phẩm rơi.\n" +
        "Gán ZimboWorldItem.prefab đã có trong thư mục " +
        "Assets/_Project/Prefabs/Items.\n" +
        "Prefab phải chứa NetworkObject, ZimboWorldItem " +
        "và được đăng ký trong Network Prefabs của NGO.\n" +
        "Server sử dụng Prefab này để sinh vật phẩm " +
        "tại chân Player khi thả đồ.\n" +
        "Nếu chưa gán hoặc không thể Spawn, thao tác " +
        "bị từ chối và vật phẩm vẫn nằm trong túi."
    )]
    [SerializeField]
    private ZimboWorldItem worldItemPrefab;

    private const int HotbarCapacity = 4;

    private NetworkList<ZimboItemStack> bag;
    private NetworkList<ZimboItemStack> hotbar;

    private readonly NetworkVariable<int> selectedHotbar =
        new NetworkVariable<int>(
            -1,
            NetworkVariableReadPermission.Owner,
            NetworkVariableWritePermission.Server
        );

    private float nextRequestTime;

    private ZimboOnlineInventoryUI localUI;

    private int appliedBagCapacity;

    private int mutationDepth;
    private bool pendingChanged;

    // Chỉ Server quản lý trạng thái khôi phục dữ liệu.
    // Không cho Client tự bật trạng thái này.
    private bool persistenceReady;

    public event Action Changed;

    /// <summary>
    /// Thông báo kết quả giao dịch World cho UI của Owner.
    /// Tham số đầu là ID yêu cầu.
    /// Tham số thứ hai là số lượng thực tế được chuyển.
    /// Giá trị 0 nghĩa là yêu cầu không thành công.
    /// </summary>
    public event Action<uint, int> WorldTransferCompleted;

    public ZimboItemDatabase Database => database;

    public int BagCount =>
        bag != null ? bag.Count : 0;

    public int HotbarCount =>
        hotbar != null ? hotbar.Count : 0;

    public int SelectedHotbar =>
        selectedHotbar.Value;

    public int MaxBagCapacity =>
        maxBagCapacity;

    public bool IsPersistenceReady =>
        IsServer && persistenceReady;

    private void Awake()
    {
        bag = new NetworkList<ZimboItemStack>(
            null,
            NetworkVariableReadPermission.Owner,
            NetworkVariableWritePermission.Server
        );

        hotbar = new NetworkList<ZimboItemStack>(
            null,
            NetworkVariableReadPermission.Owner,
            NetworkVariableWritePermission.Server
        );
    }

    public override void OnNetworkSpawn()
    {
        bag.OnListChanged += OnSlotsChanged;
        hotbar.OnListChanged += OnSlotsChanged;

        selectedHotbar.OnValueChanged +=
            OnSelectionChanged;

        mutationDepth = 0;
        pendingChanged = false;
        persistenceReady = false;

        if (IsServer)
        {
            if (!database ||
                !database.ValidateDatabase())
            {
                Debug.LogError(
                    "[Zimbo Inventory] Database không hợp lệ.",
                    this
                );
            }

            nextRequestTime = 0f;

            int initialCapacity = Mathf.Clamp(
                bagCapacity,
                1,
                Mathf.Max(1, maxBagCapacity)
            );

            BeginMutation();

            try
            {
                // Khởi tạo các ô tạm thời.
                // Inventory Store sẽ khôi phục dữ liệu
                // sau khi Session Token được xác nhận.
                bag.Clear();
                hotbar.Clear();

                for (int i = 0; i < initialCapacity; i++)
                    bag.Add(default);

                for (int i = 0; i < HotbarCapacity; i++)
                    hotbar.Add(default);

                appliedBagCapacity = initialCapacity;
                bagCapacity = initialCapacity;

                selectedHotbar.Value = -1;
            }
            finally
            {
                EndMutation();
            }
        }

        if (IsClient && IsOwner)
        {
            localUI =
                ZimboOnlineInventoryUI.Create(this);
        }

        NotifyChanged();
    }

    public override void OnNetworkDespawn()
    {
        bag.OnListChanged -= OnSlotsChanged;
        hotbar.OnListChanged -= OnSlotsChanged;

        selectedHotbar.OnValueChanged -=
            OnSelectionChanged;

        // Không xóa Canvas hoặc Inventory UI.
        if (localUI)
            localUI.Release(this);

        localUI = null;

        mutationDepth = 0;
        pendingChanged = false;

        // Inventory Store đã giữ Snapshot sau mỗi
        // thao tác hoàn chỉnh. PlayerBridge chịu trách
        // nhiệm kết thúc liên kết Session khi Despawn.
    }

    public override void OnDestroy()
    {
        if (localUI)
            localUI.Release(this);

        localUI = null;
        persistenceReady = false;

        base.OnDestroy();
    }

    private void Update()
    {
#if UNITY_EDITOR
        UpdateRuntimeCapacityEditing();
#endif
    }

    private bool CanModifyInventoryServer()
    {
        return IsServer &&
               IsSpawned &&
               persistenceReady &&
               database &&
               database.IsValid;
    }

    // ==================================================
    // INVENTORY PERSISTENCE
    // ==================================================

    /// <summary>
    /// Được Inventory Store gọi trên Server
    /// sau khi khôi phục dữ liệu thành công.
    /// </summary>
    public void MarkPersistenceReadyServer()
    {
        if (!IsServer || !IsSpawned)
            return;

        persistenceReady = true;

        NotifyChanged();
    }

    /// <summary>
    /// Khóa các thao tác Inventory khi phiên kết thúc.
    /// Không tự xóa vật phẩm.
    /// </summary>
    public void ClearPersistenceReadyServer()
    {
        persistenceReady = false;
    }

    /// <summary>
    /// Tạo bản sao dữ liệu Inventory trên Server.
    /// Lưu cả những ô trống để giữ nguyên vị trí.
    /// Không gửi hoặc nhận dữ liệu Save từ Client.
    /// </summary>
    public ZimboSavedInventory CaptureSavedInventoryServer()
    {
        if (!CanModifyInventoryServer())
            return null;

        ZimboSavedInventory result =
            new ZimboSavedInventory
            {
                bagCapacity = bag.Count,
                selectedHotbar = selectedHotbar.Value
            };

        for (int i = 0; i < bag.Count; i++)
        {
            result.bag.Add(
                CreateSavedSlot(bag[i])
            );
        }

        for (int i = 0; i < hotbar.Count; i++)
        {
            result.hotbar.Add(
                CreateSavedSlot(hotbar[i])
            );
        }

        // ADV-DF-18: lưu đạn trong băng.
        ZimboOnlineWeaponCombat combat = GetComponent<ZimboOnlineWeaponCombat>();

        if (combat)
            combat.ExportAmmoServer(result.magazines);

        return result;
    }

    private static ZimboSavedInventorySlot CreateSavedSlot(
        ZimboItemStack stack)
    {
        if (stack.IsEmpty)
        {
            return new ZimboSavedInventorySlot
            {
                itemId = string.Empty,
                amount = 0
            };
        }

        return new ZimboSavedInventorySlot
        {
            itemId = stack.ItemId.ToString(),
            amount = stack.Amount
        };
    }

    /// <summary>
    /// Khôi phục toàn bộ Inventory từ World Save.
    ///
    /// Kiểm tra tất cả dữ liệu trước khi thay đổi
    /// NetworkList hiện tại.
    ///
    /// Nếu dữ liệu không hợp lệ thì từ chối toàn bộ,
    /// không tự xóa Item hoặc ghi đè Save cũ.
    /// </summary>
    public bool TryRestoreSavedInventoryServer(
        ZimboSavedInventory saved)
    {
        if (!IsServer ||
            !IsSpawned ||
            persistenceReady ||
            !database ||
            !database.IsValid ||
            saved == null)
        {
            return false;
        }

        // ADV-DF-18: nạp lại đạn trong băng đã lưu.
        ZimboOnlineWeaponCombat savedCombat = GetComponent<ZimboOnlineWeaponCombat>();

        if (savedCombat)
            savedCombat.ImportAmmoServer(saved.magazines);

        if (saved.bagCapacity < 1 ||
            saved.bagCapacity > maxBagCapacity ||
            saved.bag == null ||
            saved.hotbar == null ||
            saved.bag.Count != saved.bagCapacity ||
            saved.hotbar.Count != HotbarCapacity)
        {
            return false;
        }

        if (saved.selectedHotbar < -1 ||
            saved.selectedHotbar >= HotbarCapacity)
        {
            return false;
        }

        List<ZimboItemStack> restoredBag =
            new List<ZimboItemStack>(
                saved.bagCapacity
            );

        List<ZimboItemStack> restoredHotbar =
            new List<ZimboItemStack>(
                HotbarCapacity
            );

        // Xác thực dữ liệu túi trước.
        for (int i = 0; i < saved.bag.Count; i++)
        {
            if (!TryConvertSavedSlot(
                saved.bag[i],
                false,
                i,
                out ZimboItemStack stack))
            {
                return false;
            }

            restoredBag.Add(stack);
        }

        // Xác thực dữ liệu Hotbar và loại vật phẩm.
        for (int i = 0; i < saved.hotbar.Count; i++)
        {
            if (!TryConvertSavedSlot(
                saved.hotbar[i],
                true,
                i,
                out ZimboItemStack stack))
            {
                return false;
            }

            restoredHotbar.Add(stack);
        }

        // Chỉ áp dụng sau khi toàn bộ dữ liệu hợp lệ.
        BeginMutation();

        try
        {
            bag.Clear();
            hotbar.Clear();

            foreach (ZimboItemStack stack in restoredBag)
                bag.Add(stack);

            foreach (ZimboItemStack stack in restoredHotbar)
                hotbar.Add(stack);

            appliedBagCapacity = bag.Count;
            bagCapacity = appliedBagCapacity;

            selectedHotbar.Value =
                saved.selectedHotbar;
        }
        finally
        {
            EndMutation();
        }

        if (logInventory)
        {
            Debug.Log(
                "[Zimbo Inventory] Restore thành công." +
                " | Player=" + OwnerClientId +
                " | BagCapacity=" + BagCount +
                " | SelectedHotbar=" + SelectedHotbar,
                this
            );
        }

        return true;
    }

    /// <summary>
    /// Chuyển dữ liệu JSON thành Stack dùng trong NGO.
    /// Không chấp nhận Item ID hoặc số lượng sai.
    /// </summary>
    private bool TryConvertSavedSlot(
        ZimboSavedInventorySlot saved,
        bool isHotbar,
        int index,
        out ZimboItemStack stack)
    {
        stack = default;

        if (saved == null || saved.amount < 0)
            return false;

        if (saved.amount == 0)
            return string.IsNullOrEmpty(saved.itemId);

        if (string.IsNullOrWhiteSpace(saved.itemId))
            return false;

        if (Encoding.UTF8.GetByteCount(
            saved.itemId) > 60)
        {
            return false;
        }

        if (!database.TryGetItem(
            saved.itemId,
            out ZimboItemDefinition definition))
        {
            return false;
        }

        if (saved.amount > definition.MaxStack)
            return false;

        if (isHotbar &&
            !definition.CanPlaceInHotbarSlot(index + 1))
        {
            return false;
        }

        stack = new ZimboItemStack(
            saved.itemId,
            saved.amount
        );

        return true;
    }

    // ==================================================
    // THAY ĐỔI SỨC CHỨA INVENTORY
    // ==================================================

#if UNITY_EDITOR

    /// <summary>
    /// Theo dõi thay đổi Bag Capacity trong Inspector
    /// của Player đã Spawn trên Server.
    /// </summary>
    private void UpdateRuntimeCapacityEditing()
    {
        if (!allowRuntimeCapacityEditing ||
            !CanModifyInventoryServer())
        {
            return;
        }

        if (bagCapacity == appliedBagCapacity)
            return;

        int requestedCapacity = bagCapacity;

        if (!TrySetBagCapacityServer(requestedCapacity))
        {
            bagCapacity = appliedBagCapacity;

            Debug.LogWarning(
                "[Zimbo Inventory] Không thể thay đổi " +
                "sức chứa thành " + requestedCapacity +
                ". Sức chứa hiện tại: " +
                appliedBagCapacity,
                this
            );
        }
    }

#endif

    /// <summary>
    /// Thay đổi sức chứa túi trên Server.
    /// Không thu nhỏ túi nếu các ô bị loại bỏ
    /// vẫn chứa vật phẩm.
    /// </summary>
    public bool TrySetBagCapacityServer(
        int newCapacity)
    {
        if (!CanModifyInventoryServer() ||
            bag == null)
        {
            return false;
        }

        if (newCapacity < 1 ||
            newCapacity > maxBagCapacity)
        {
            return false;
        }

        int oldCapacity = bag.Count;

        if (newCapacity == oldCapacity)
        {
            appliedBagCapacity = oldCapacity;
            bagCapacity = oldCapacity;

            return true;
        }

        if (newCapacity < oldCapacity)
        {
            for (int i = newCapacity; i < oldCapacity; i++)
            {
                if (!bag[i].IsEmpty)
                {
                    Debug.LogWarning(
                        "[Zimbo Inventory] Không thể " +
                        "thu nhỏ túi vì ô " + i +
                        " vẫn chứa vật phẩm.",
                        this
                    );

                    return false;
                }
            }
        }

        BeginMutation();

        try
        {
            if (newCapacity > oldCapacity)
            {
                for (int i = oldCapacity;
                     i < newCapacity;
                     i++)
                {
                    bag.Add(default);
                }
            }
            else
            {
                for (int i = oldCapacity - 1;
                     i >= newCapacity;
                     i--)
                {
                    bag.RemoveAt(i);
                }
            }

            appliedBagCapacity = bag.Count;
            bagCapacity = appliedBagCapacity;
        }
        finally
        {
            EndMutation();
        }

        if (logInventory)
        {
            Debug.Log(
                "[Zimbo Inventory] Capacity Changed" +
                " | Player=" + OwnerClientId +
                " | Old=" + oldCapacity +
                " | New=" + appliedBagCapacity,
                this
            );
        }

        return true;
    }

    /// <summary>
    /// API nâng cấp sức chứa túi trong gameplay.
    /// Server phải kiểm tra điều kiện và chi phí
    /// nâng cấp trước khi gọi.
    /// </summary>
    public bool TryExpandBagServer(int additionalSlots)
    {
        if (!CanModifyInventoryServer() ||
            additionalSlots <= 0)
        {
            return false;
        }

        if (additionalSlots >
            maxBagCapacity - BagCount)
        {
            return false;
        }

        return TrySetBagCapacityServer(
            BagCount + additionalSlots
        );
    }

    // ==================================================
    // ĐỒNG BỘ THAY ĐỔI
    // ==================================================

    private void OnSlotsChanged(
        NetworkListEvent<ZimboItemStack> change)
    {
        weightDirty = true;
        NotifyChanged();
    }

    private void OnSelectionChanged(
        int oldValue,
        int newValue)
    {
        NotifyChanged();
    }

    private void BeginMutation()
    {
        mutationDepth++;
    }

    /// <summary>
    /// Chỉ thông báo sau khi một thao tác hoàn chỉnh.
    /// Tránh lưu Snapshot ở giữa quá trình chuyển Item,
    /// khi dữ liệu nguồn và đích chưa cập nhật xong.
    /// </summary>
    private void EndMutation()
    {
        if (mutationDepth <= 0)
            return;

        mutationDepth--;

        if (mutationDepth == 0 &&
            pendingChanged)
        {
            pendingChanged = false;

            Changed?.Invoke();
        }
    }

    private void NotifyChanged()
    {
        if (mutationDepth > 0)
        {
            pendingChanged = true;
            return;
        }

        Changed?.Invoke();
    }

    // ==================================================
    // ĐỌC DỮ LIỆU SLOT
    // ==================================================

    public ZimboItemStack GetSlot(
        bool fromHotbar,
        int index)
    {
        NetworkList<ZimboItemStack> list =
            fromHotbar ? hotbar : bag;

        if (list == null ||
            index < 0 ||
            index >= list.Count)
        {
            return default;
        }

        return list[index];
    }

    private bool IsValidSlot(
        bool isHotbar,
        int index)
    {
        NetworkList<ZimboItemStack> list =
            isHotbar ? hotbar : bag;

        return list != null &&
               index >= 0 &&
               index < list.Count;
    }

    // ==================================================
    // CHUYỂN VẬT PHẨM
    // ==================================================

    /// <summary>
    /// Client gửi yêu cầu chuyển Item.
    /// amount = 0: chuyển toàn bộ Stack.
    /// amount > 0: chuyển số lượng yêu cầu.
    /// </summary>
    public void RequestTransfer(
        bool sourceHotbar,
        int sourceIndex,
        bool targetHotbar,
        int targetIndex,
        int amount = 0)
    {
        if (!IsSpawned ||
            !IsClient ||
            !IsOwner)
        {
            return;
        }

        TransferRpc(
            sourceHotbar,
            sourceIndex,
            targetHotbar,
            targetIndex,
            amount
        );
    }

    [Rpc(SendTo.Server)]
    private void TransferRpc(
        bool sourceHotbar,
        int sourceIndex,
        bool targetHotbar,
        int targetIndex,
        int amount,
        RpcParams rpcParams = default)
    {
        if (!CanAcceptRequest(rpcParams))
            return;

        BeginMutation();

        try
        {
            TryTransferServer(
                sourceHotbar,
                sourceIndex,
                targetHotbar,
                targetIndex,
                amount
            );
        }
        finally
        {
            EndMutation();
        }
    }

    private bool CanAcceptRequest(
        RpcParams rpcParams)
    {
        if (!CanModifyInventoryServer() ||
            rpcParams.Receive.SenderClientId !=
                OwnerClientId)
        {
            return false;
        }

        if (Time.unscaledTime < nextRequestTime)
            return false;

        nextRequestTime =
            Time.unscaledTime +
            Mathf.Max(0f, requestCooldown);

        return true;
    }

    private bool TryTransferServer(
        bool sourceHotbar,
        int sourceIndex,
        bool targetHotbar,
        int targetIndex,
        int amount)
    {
        if (!CanModifyInventoryServer())
            return false;

        NetworkList<ZimboItemStack> source =
            sourceHotbar ? hotbar : bag;

        NetworkList<ZimboItemStack> target =
            targetHotbar ? hotbar : bag;

        if (sourceIndex < 0 ||
            sourceIndex >= source.Count ||
            targetIndex < 0 ||
            targetIndex >= target.Count)
        {
            return false;
        }

        if (sourceHotbar == targetHotbar &&
            sourceIndex == targetIndex)
        {
            return false;
        }

        if (amount < 0)
            return false;

        ZimboItemStack from =
            source[sourceIndex];

        ZimboItemStack to =
            target[targetIndex];

        if (from.IsEmpty)
            return false;

        if (!database.TryGetItem(
            from.ItemId.ToString(),
            out ZimboItemDefinition item))
        {
            return false;
        }

        if (from.Amount > item.MaxStack)
            return false;

        if (targetHotbar &&
            !item.CanPlaceInHotbarSlot(
                targetIndex + 1))
        {
            return false;
        }

        int moving = amount == 0
            ? from.Amount
            : amount;

        if (moving <= 0 ||
            moving > from.Amount)
        {
            return false;
        }

        // Trường hợp 1: Chuyển vào ô trống.
        if (to.IsEmpty)
        {
            int transfer =
                Mathf.Min(moving, item.MaxStack);

            target[targetIndex] =
                new ZimboItemStack(
                    item.ItemId,
                    transfer
                );

            from.Amount -= transfer;

            source[sourceIndex] =
                from.Amount > 0
                    ? from
                    : default;

            LogTransfer(
                "Move",
                item.ItemId,
                transfer
            );

            return true;
        }

        if (!database.TryGetItem(
            to.ItemId.ToString(),
            out ZimboItemDefinition targetItem))
        {
            return false;
        }

        if (to.Amount > targetItem.MaxStack)
            return false;

        // Trường hợp 2: Gộp hai Stack cùng loại.
        if (from.ItemId.Equals(to.ItemId))
        {
            int freeSpace =
                item.MaxStack - to.Amount;

            int transfer =
                Mathf.Min(moving, freeSpace);

            if (transfer <= 0)
                return false;

            to.Amount += transfer;
            from.Amount -= transfer;

            target[targetIndex] = to;

            source[sourceIndex] =
                from.Amount > 0
                    ? from
                    : default;

            LogTransfer(
                "Merge",
                item.ItemId,
                transfer
            );

            return true;
        }

        // Trường hợp 3: Đổi vị trí hai Stack.
        // Không đổi chỗ khi chỉ chuyển một phần Stack.
        if (moving != from.Amount)
            return false;

        if (sourceHotbar &&
            !targetItem.CanPlaceInHotbarSlot(
                sourceIndex + 1))
        {
            return false;
        }

        source[sourceIndex] = to;
        target[targetIndex] = from;

        LogTransfer(
            "Swap",
            item.ItemId,
            moving
        );

        return true;
    }

    // ==================================================
    // THÊM VẬT PHẨM
    // ==================================================

    /// <summary>
    /// Item đặc biệt không vào túi (tiền, thẻ hiếm).
    /// </summary>
    private int AddCurrencyServer(ZimboItemDefinition definition, int amount)
    {
        // Thẻ hiếm: mỗi thẻ = một lượt chọn thẻ nâng cấp.
        if (definition.IsUpgradeCard)
        {
            ZimboOnlinePlayerProgression progression =
                GetComponent<ZimboOnlinePlayerProgression>();

            if (!progression)
                return 0;

            for (int i = 0; i < amount; i++)
                progression.AddPendingCardServer();

            return amount;
        }

        // Tiền: cộng thẳng vào ví.
        ZimboOnlinePlayerSurvival survival =
            GetComponent<ZimboOnlinePlayerSurvival>();

        if (!survival)
            return 0;

        survival.AddMoneyServer(amount);
        return amount;
    }

    /// <summary>
    /// Thêm Item vào túi trên Server.
    /// Trả về số lượng thực tế đã thêm thành công.
    /// </summary>
    public int TryAddItemServer(
        string itemId,
        int amount)
    {
        if (!CanModifyInventoryServer() ||
            string.IsNullOrEmpty(itemId) ||
            amount <= 0)
        {
            return 0;
        }

        if (!database.TryGetItem(
            itemId,
            out ZimboItemDefinition definition))
        {
            return 0;
        }

        // Tiền không vào túi: cộng thẳng vào ví.
        if (definition && (definition.IsCurrency || definition.IsUpgradeCard))
            return AddCurrencyServer(definition, amount);

        if (Encoding.UTF8.GetByteCount(itemId) > 60)
            return 0;

        int remaining = amount;

        BeginMutation();

        try
        {
            // Ưu tiên gộp vào Stack hiện có.
            for (int i = 0;
                 i < bag.Count && remaining > 0;
                 i++)
            {
                ZimboItemStack stack = bag[i];

                if (stack.IsEmpty ||
                    stack.ItemId.ToString() != itemId)
                {
                    continue;
                }

                int free =
                    definition.MaxStack -
                    stack.Amount;

                int add =
                    Mathf.Min(free, remaining);

                if (add <= 0)
                    continue;

                stack.Amount += add;
                remaining -= add;

                bag[i] = stack;
            }

            // Dùng ô trống nếu Stack cũ đã đầy.
            for (int i = 0;
                 i < bag.Count && remaining > 0;
                 i++)
            {
                if (!bag[i].IsEmpty)
                    continue;

                int add = Mathf.Min(
                    definition.MaxStack,
                    remaining
                );

                bag[i] = new ZimboItemStack(
                    itemId,
                    add
                );

                remaining -= add;
            }
        }
        finally
        {
            EndMutation();
        }

        int inserted = amount - remaining;

        if (inserted > 0)
            LogTransfer("Add", itemId, inserted);

        return inserted;
    }

    /// <summary>
    /// Thêm Item vào đúng một Slot chỉ định.
    ///
    /// Khác với TryAddItemServer, hàm này không tự tìm
    /// ô trống hoặc tự chuyển sang những Stack khác.
    ///
    /// Dùng khi kéo một vật phẩm Nearby vào Slot.
    /// Phần vượt sức chứa vẫn được giữ trên World.
    /// </summary>
    public int TryAddItemToSlotServer(
        string itemId,
        int amount,
        bool targetHotbar,
        int targetIndex)
    {
        if (!CanModifyInventoryServer() ||
            !IsValidSlot(targetHotbar, targetIndex) ||
            string.IsNullOrWhiteSpace(itemId) ||
            amount <= 0 ||
            Encoding.UTF8.GetByteCount(itemId) > 60)
        {
            return 0;
        }

        if (!database.TryGetItem(
            itemId,
            out ZimboItemDefinition definition))
        {
            return 0;
        }

        // Tiền không vào túi: cộng thẳng vào ví.
        if (definition && (definition.IsCurrency || definition.IsUpgradeCard))
            return AddCurrencyServer(definition, amount);

        // Hotbar phải tiếp tục tuân theo phân loại
        // vũ khí, công cụ và vật phẩm sử dụng của GDD.
        if (targetHotbar &&
            !definition.CanPlaceInHotbarSlot(
                targetIndex + 1))
        {
            return 0;
        }

        NetworkList<ZimboItemStack> target =
            targetHotbar ? hotbar : bag;

        ZimboItemStack current =
            target[targetIndex];

        // Không tự đổi một vật phẩm khác trong túi
        // thành vật phẩm đang nằm trên World.
        if (!current.IsEmpty &&
            current.ItemId.ToString() != itemId)
        {
            return 0;
        }

        int currentAmount =
            current.IsEmpty ? 0 : current.Amount;

        int free =
            definition.MaxStack - currentAmount;

        int inserted =
            Mathf.Min(free, amount);

        if (inserted <= 0)
            return 0;

        BeginMutation();

        try
        {
            target[targetIndex] =
                new ZimboItemStack(
                    itemId,
                    currentAmount + inserted
                );
        }
        finally
        {
            EndMutation();
        }

        LogTransfer(
            "Pickup To Slot",
            itemId,
            inserted
        );

        return inserted;
    }

    // ==================================================
    // KÉO NEARBY VÀO INVENTORY / HOTBAR
    // ==================================================

    /// <summary>
    /// Owner yêu cầu nhặt World Item vào đúng Slot.
    ///
    /// Client chỉ gửi đối tượng được chọn, Slot đích
    /// và dữ liệu mà UI đang nhìn thấy.
    /// Server tự xác thực trạng thái thật trước khi nhặt.
    /// </summary>
    public bool RequestPickupToSlot(
        uint requestId,
        ZimboWorldItem worldItem,
        ZimboItemStack expectedWorldStack,
        bool targetHotbar,
        int targetIndex,
        ZimboItemStack expectedTarget,
        int amount)
    {
        if (!IsSpawned ||
            !IsClient ||
            !IsOwner ||
            !worldItem ||
            !worldItem.IsAvailable ||
            !IsValidSlot(targetHotbar, targetIndex) ||
            amount <= 0)
        {
            return false;
        }

        PickupToSlotRpc(
            requestId,
            new NetworkObjectReference(
                worldItem.NetworkObject
            ),
            expectedWorldStack,
            targetHotbar,
            targetIndex,
            expectedTarget,
            amount
        );

        return true;
    }

    [Rpc(SendTo.Server)]
    private void PickupToSlotRpc(
        uint requestId,
        NetworkObjectReference itemReference,
        ZimboItemStack expectedWorldStack,
        bool targetHotbar,
        int targetIndex,
        ZimboItemStack expectedTarget,
        int amount,
        RpcParams rpcParams = default)
    {
        // Không phản hồi cho Owner nếu một Client
        // không sở hữu Player cố gọi RPC này.
        if (rpcParams.Receive.SenderClientId !=
            OwnerClientId)
        {
            return;
        }

        if (!CanAcceptRequest(rpcParams) ||
            !IsAliveForWorldTransfer() ||
            !IsValidSlot(targetHotbar, targetIndex) ||
            amount <= 0)
        {
            WorldTransferResultRpc(requestId, 0);
            return;
        }

        // Nếu Slot đích đã thay đổi trong thời gian
        // truyền mạng thì hủy giao dịch, tránh ghi đè
        // dữ liệu mới bằng Snapshot cũ của Client.
        if (!GetSlot(targetHotbar, targetIndex)
            .Equals(expectedTarget))
        {
            WorldTransferResultRpc(requestId, 0);
            return;
        }

        if (!itemReference.TryGet(
            out NetworkObject targetObject,
            NetworkManager) ||
            !targetObject ||
            !targetObject.TryGetComponent(
                out ZimboWorldItem worldItem))
        {
            WorldTransferResultRpc(requestId, 0);
            return;
        }

        // Hai Player có thể cùng kéo một World Item.
        // Nếu Player khác đã nhặt trước, Snapshot không
        // còn khớp và yêu cầu đến sau sẽ bị từ chối.
        if (!worldItem.IsAvailable ||
            !worldItem.Stack.Equals(expectedWorldStack) ||
            amount > worldItem.Amount)
        {
            WorldTransferResultRpc(requestId, 0);
            return;
        }

        ZimboOnlineItemPickup pickup =
            GetComponent<ZimboOnlineItemPickup>();

        if (!pickup || !pickup.isActiveAndEnabled)
        {
            WorldTransferResultRpc(requestId, 0);
            return;
        }

        int inserted;

        // Trì hoãn Changed để Inventory Store và
        // Equipment Bridge nhận trạng thái cuối cùng,
        // sau khi World Item đã giảm số lượng.
        BeginMutation();

        try
        {
            inserted = worldItem.TryPickupToSlotServer(
                this,
                pickup.PickupRadius,
                targetHotbar,
                targetIndex,
                amount
            );
        }
        finally
        {
            EndMutation();
        }

        WorldTransferResultRpc(
            requestId,
            inserted
        );
    }

    // ==================================================
    // THẢ VẬT PHẨM XUỐNG WORLD
    // ==================================================

    /// <summary>
    /// Yêu cầu thả vật phẩm từ một Slot cụ thể.
    /// Không sử dụng TryRemoveItemServer theo Item ID,
    /// vì nhiều Slot có thể chứa cùng một loại vật phẩm.
    /// </summary>
    public bool RequestDropToWorld(
        uint requestId,
        bool sourceHotbar,
        int sourceIndex,
        ZimboItemStack expectedSource,
        int amount)
    {
        if (!IsSpawned ||
            !IsClient ||
            !IsOwner ||
            !IsValidSlot(sourceHotbar, sourceIndex) ||
            expectedSource.IsEmpty ||
            amount <= 0 ||
            amount > expectedSource.Amount)
        {
            return false;
        }

        DropToWorldRpc(
            requestId,
            sourceHotbar,
            sourceIndex,
            expectedSource,
            amount
        );

        return true;
    }

    [Rpc(SendTo.Server)]
    private void DropToWorldRpc(
        uint requestId,
        bool sourceHotbar,
        int sourceIndex,
        ZimboItemStack expectedSource,
        int amount,
        RpcParams rpcParams = default)
    {
        if (rpcParams.Receive.SenderClientId !=
            OwnerClientId)
        {
            return;
        }

        if (!CanAcceptRequest(rpcParams) ||
            !IsAliveForWorldTransfer())
        {
            WorldTransferResultRpc(requestId, 0);
            return;
        }

        int dropped = TryDropFromSlotServer(
            sourceHotbar,
            sourceIndex,
            expectedSource,
            amount
        );

        WorldTransferResultRpc(
            requestId,
            dropped
        );
    }

    /// <summary>
    /// Server thực hiện giao dịch thả đồ.
    ///
    /// Kiểm tra toàn bộ dữ liệu trước khi thay đổi.
    /// Giảm số lượng ở đúng Slot nguồn rồi Spawn
    /// World Item bằng Prefab có sẵn.
    ///
    /// Nếu Spawn thất bại, khôi phục nguyên Slot nguồn.
    /// Inventory Store chỉ nhận thông báo khi giao dịch
    /// hoàn thành hoặc đã được khôi phục.
    /// </summary>
    private int TryDropFromSlotServer(
        bool sourceHotbar,
        int sourceIndex,
        ZimboItemStack expectedSource,
        int amount)
    {
        if (!CanModifyInventoryServer() ||
            !worldItemPrefab ||
            !IsValidSlot(sourceHotbar, sourceIndex) ||
            amount <= 0)
        {
            return 0;
        }

        NetworkList<ZimboItemStack> source =
            sourceHotbar ? hotbar : bag;

        ZimboItemStack original =
            source[sourceIndex];

        if (original.IsEmpty ||
            !original.Equals(expectedSource) ||
            amount > original.Amount)
        {
            return 0;
        }

        string itemId =
            original.ItemId.ToString();

        if (!database.TryGetItem(
            itemId,
            out ZimboItemDefinition definition) ||
            original.Amount > definition.MaxStack ||
            amount > definition.MaxStack)
        {
            return 0;
        }

        // Player prefab hiện tại có gốc Transform
        // ở chân CharacterController. Dùng vị trí thật
        // trên Server, không nhận vị trí từ Client.
        Vector3 dropPosition =
            transform.position;

        ZimboItemStack remaining = original;
        remaining.Amount -= amount;

        ZimboWorldItem spawnedItem = null;

        BeginMutation();

        try
        {
            source[sourceIndex] =
                remaining.Amount > 0
                    ? remaining
                    : default;

            spawnedItem = ZimboWorldItem.SpawnServer(
                worldItemPrefab,
                itemId,
                amount,
                dropPosition
            );

            // Spawn không thành công thì không được
            // làm mất vật phẩm của Player.
            if (!spawnedItem)
            {
                source[sourceIndex] = original;
                return 0;
            }
        }
        catch (Exception exception)
        {
            // Chỉ hoàn trả nếu chưa có World Item
            // được tạo thành công.
            if (!spawnedItem)
                source[sourceIndex] = original;

            Debug.LogException(exception, this);

            return spawnedItem ? amount : 0;
        }
        finally
        {
            EndMutation();
        }

        LogTransfer(
            "Drop To World",
            itemId,
            amount
        );

        return amount;
    }

    private bool IsAliveForWorldTransfer()
    {
        // Kiểm tra Health thật trên Server.
        // Không cho Player đã chết thực hiện nhặt/thả đồ
        // bằng cách gửi RPC thủ công.
        ZimboOnlinePlayerHealth health =
            GetComponent<ZimboOnlinePlayerHealth>();

        return health && !health.IsDead;
    }

    [Rpc(SendTo.Owner)]
    private void WorldTransferResultRpc(
        uint requestId,
        int amount)
    {
        if (IsOwner)
        {
            WorldTransferCompleted?.Invoke(
                requestId,
                amount
            );
        }
    }

    // ==================================================
    // XÓA VẬT PHẨM
    // ==================================================

    /// <summary>
    /// Chỉ xóa Item sau khi Server xác nhận tiêu thụ.
    /// Không thay đổi dữ liệu nếu số lượng không đủ.
    /// </summary>
    public bool TryRemoveItemServer(
        string itemId,
        int amount)
    {
        if (!CanModifyInventoryServer() ||
            amount <= 0 ||
            string.IsNullOrEmpty(itemId))
        {
            return false;
        }

        int available = CountItem(itemId);

        if (available < amount)
            return false;

        int remaining = amount;

        BeginMutation();

        try
        {
            remaining = RemoveFromList(
                bag,
                itemId,
                remaining
            );

            remaining = RemoveFromList(
                hotbar,
                itemId,
                remaining
            );
        }
        finally
        {
            EndMutation();
        }

        if (remaining == 0)
        {
            LogTransfer(
                "Remove",
                itemId,
                amount
            );

            return true;
        }

        return false;
    }

    // ==================================================
    // TRỌNG LƯỢNG BALO
    // ==================================================

    /// <summary>Ngưỡng nặng (kg): dưới Light không bị phạt, tới Heavy là phạt tối đa.</summary>
    public const float LightLoad = 12f;
    public const float HeavyLoad = 40f;

    private float cachedWeight;
    private bool weightDirty = true;

    /// <summary>Tổng khối lượng (kg) của túi và Hotbar. Client và Server tính giống nhau từ NetworkList.</summary>
    public float TotalWeight
    {
        get
        {
            if (weightDirty)
            {
                weightDirty = false;
                cachedWeight = WeightOf(bag) + WeightOf(hotbar);
            }

            return cachedWeight;
        }
    }

    /// <summary>0 = nhẹ, 1 = rất nặng (nội suy mượt giữa Light và Heavy).</summary>
    public float LoadFactor =>
        Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(LightLoad, HeavyLoad, TotalWeight));

    /// <summary>Hệ số tốc độ đói/khát theo độ nặng: 1 (nhẹ) → 1.35 (vừa) → 1.8 (nặng).</summary>
    public float WeightDrainMultiplier => 1f + 0.8f * LoadFactor;

    private float WeightOf(NetworkList<ZimboItemStack> list)
    {
        if (list == null || !database)
            return 0f;

        float total = 0f;

        for (int i = 0; i < list.Count; i++)
        {
            ZimboItemStack stack = list[i];

            if (!stack.IsEmpty &&
                database.TryGetItem(stack.ItemId.ToString(), out ZimboItemDefinition definition) &&
                definition)
            {
                total += definition.UnitWeight * stack.Amount;
            }
        }

        return total;
    }

    public int CountItem(string itemId)
    {
        if (string.IsNullOrEmpty(itemId))
            return 0;

        return CountInList(bag, itemId) +
               CountInList(hotbar, itemId);
    }

    private static int CountInList(
        NetworkList<ZimboItemStack> list,
        string itemId)
    {
        if (list == null)
            return 0;

        int count = 0;

        for (int i = 0; i < list.Count; i++)
        {
            ZimboItemStack stack = list[i];

            if (!stack.IsEmpty &&
                stack.ItemId.ToString() == itemId)
            {
                count += stack.Amount;
            }
        }

        return count;
    }

    private static int RemoveFromList(
        NetworkList<ZimboItemStack> list,
        string itemId,
        int remaining)
    {
        for (int i = 0;
             i < list.Count && remaining > 0;
             i++)
        {
            ZimboItemStack stack = list[i];

            if (stack.IsEmpty ||
                stack.ItemId.ToString() != itemId)
            {
                continue;
            }

            int remove =
                Mathf.Min(stack.Amount, remaining);

            stack.Amount -= remove;
            remaining -= remove;

            list[i] =
                stack.Amount > 0
                    ? stack
                    : default;
        }

        return remaining;
    }

    // ==================================================
    // CHỌN HOTBAR
    // ==================================================

    public void RequestSelectHotbar(int index)
    {
        if (!IsSpawned ||
            !IsClient ||
            !IsOwner)
        {
            return;
        }

        SelectHotbarRpc(index);
    }

    [Rpc(SendTo.Server)]
    private void SelectHotbarRpc(
        int index,
        RpcParams rpcParams = default)
    {
        if (!CanModifyInventoryServer() ||
            rpcParams.Receive.SenderClientId !=
                OwnerClientId)
        {
            return;
        }

        if (index < -1 ||
            index >= HotbarCapacity)
        {
            return;
        }

        selectedHotbar.Value = index;
    }

    // ==================================================
    // DEBUG
    // ==================================================

    /// <summary>
    /// Thêm mỗi loại Item trong Database một cái.
    /// Không cấp Item khi dữ liệu chưa khôi phục.
    /// </summary>
    [ContextMenu("DEBUG - Give Database Items (Server)")]
    private void DebugGiveItems()
    {
        if (!Application.isPlaying ||
            !CanModifyInventoryServer())
        {
            return;
        }

        BeginMutation();

        try
        {
            foreach (
                ZimboItemDefinition item
                in database.Items)
            {
                if (item)
                {
                    TryAddItemServer(
                        item.ItemId,
                        1
                    );
                }
            }
        }
        finally
        {
            EndMutation();
        }
    }

    /// <summary>
    /// Thêm 6 ô để kiểm thử nâng cấp Inventory.
    /// </summary>
    [ContextMenu("DEBUG - Expand Bag +6 Slots (Server)")]
    private void DebugExpandBag()
    {
#if UNITY_EDITOR
        if (!Application.isPlaying ||
            !CanModifyInventoryServer())
        {
            return;
        }

        if (!TryExpandBagServer(6))
        {
            Debug.LogWarning(
                "[Zimbo Inventory] Không thể thêm 6 ô.",
                this
            );
        }
#endif
    }

    private void LogTransfer(
        string operation,
        string itemId,
        int amount)
    {
        if (!logInventory)
            return;

        Debug.Log(
            "[Zimbo Inventory] " + operation +
            " | Player=" + OwnerClientId +
            " | Item=" + itemId +
            " | Amount=" + amount,
            this
        );
    }

    private void OnValidate()
    {
        maxBagCapacity =
            Mathf.Max(1, maxBagCapacity);

        bagCapacity = Mathf.Clamp(
            bagCapacity,
            1,
            maxBagCapacity
        );

        requestCooldown =
            Mathf.Max(0f, requestCooldown);
    }
}
