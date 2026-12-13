using System;
using Unity.Collections;
using Unity.Netcode;
using UnityEngine;

/// <summary>
/// Trạng thái trang bị được Server đồng bộ
/// cho tất cả Client.
/// </summary>
public struct ZimboNetworkEquipmentState :
    INetworkSerializable,
    IEquatable<ZimboNetworkEquipmentState>
{
    public int Slot;
    public FixedString64Bytes ItemId;
    public bool Equipped;

    public ZimboNetworkEquipmentState(
        int slot,
        FixedString64Bytes itemId,
        bool equipped)
    {
        Slot = slot;
        ItemId = itemId;
        Equipped = equipped;
    }

    public void NetworkSerialize<T>(
        BufferSerializer<T> serializer)
        where T : IReaderWriter
    {
        serializer.SerializeValue(ref Slot);
        serializer.SerializeValue(ref ItemId);
        serializer.SerializeValue(ref Equipped);
    }

    public bool Equals(ZimboNetworkEquipmentState other)
    {
        return Slot == other.Slot &&
               ItemId.Equals(other.ItemId) &&
               Equipped == other.Equipped;
    }

    public override bool Equals(object obj)
    {
        return obj is ZimboNetworkEquipmentState other &&
               Equals(other);
    }

    public override int GetHashCode()
    {
        unchecked
        {
            int hash = Slot;
            hash = hash * 397 ^ ItemId.GetHashCode();
            hash = hash * 397 ^ Equipped.GetHashCode();
            return hash;
        }
    }
}

/// <summary>
/// Trang bị Online dựa trên Hotbar thật.
///
/// Server quản lý trạng thái trang bị.
/// Trong lúc kéo vũ khí đang chọn, tạm cất vũ khí.
/// Khi kết thúc kéo, kiểm tra lại vật phẩm thật
/// trước khi khôi phục trang bị.
///
/// Không xóa hoặc thay đổi Inventory trong lúc kéo.
/// </summary>
[DisallowMultipleComponent]
[RequireComponent(typeof(NetworkObject))]
[RequireComponent(typeof(PlayerEquipmentVisual))]
[DefaultExecutionOrder(600)]
public sealed class ZimboOnlineEquipmentBridge :
    NetworkBehaviour
{
    private const byte ActionEquip = 2;
    private const byte ActionUnequip = 3;
    private const byte ActionToggle = 4;

    [Header("1. Tham chiếu")]

    [Tooltip(
        "PlayerEquipmentVisual trên Player root.\n" +
        "Để trống sẽ tự tìm."
    )]
    [SerializeField]
    private PlayerEquipmentVisual equipment;

    [Tooltip(
        "Inventory thật của Player.\n" +
        "Để trống sẽ tự tìm trên cùng GameObject."
    )]
    [SerializeField]
    private ZimboOnlineInventory inventory;

    [Header("2. Kiểm tra yêu cầu")]

    [Tooltip(
        "Khoảng thời gian tối thiểu giữa hai yêu cầu " +
        "cầm hoặc cất vũ khí trên Server."
    )]
    [SerializeField]
    [Min(0.01f)]
    private float requestCooldownSeconds = 0.08f;

    [Header("3. Debug")]

    [Tooltip(
        "Ghi Console khi trang bị thay đổi " +
        "hoặc bắt đầu và kết thúc kéo vũ khí."
    )]
    [SerializeField]
    private bool logEquipmentChanges = false;

    private readonly NetworkVariable<ZimboNetworkEquipmentState>
        equipmentState =
            new NetworkVariable<ZimboNetworkEquipmentState>(
                default,
                NetworkVariableReadPermission.Everyone,
                NetworkVariableWritePermission.Server
            );

    private float nextAcceptedRequestTime;

    // Trạng thái kéo được Server xác nhận.
    private bool serverDragActive;
    private int serverDragSequence;
    private int serverDragSlot;
    private FixedString64Bytes serverDragItemId;
    private bool serverDragWasEquipped;

    // Owner tạm ẩn vũ khí ngay lập tức để không
    // phải đợi một vòng gửi và nhận dữ liệu mạng.
    // Không sử dụng trạng thái này để quyết định damage.
    private bool localDragSuppressed;
    private bool localDragEndSent;
    private int localDragSequence;

    public int CurrentSlot =>
        equipmentState.Value.Slot;

    public bool IsWeaponEquipped =>
        equipmentState.Value.Equipped &&
        !serverDragActive &&
        !(IsOwner && localDragSuppressed);

    public string CurrentItemId =>
        equipmentState.Value.ItemId.ToString();

    public bool IsHotbarDragActive =>
        IsServer ? serverDragActive : localDragSuppressed;

    private void Awake()
    {
        ResolveReferences();
    }

    private void ResolveReferences()
    {
        if (!equipment)
        {
            equipment =
                GetComponent<PlayerEquipmentVisual>();
        }

        if (!inventory)
        {
            inventory =
                GetComponent<ZimboOnlineInventory>();
        }
    }

    public override void OnNetworkSpawn()
    {
        ResolveReferences();

        nextAcceptedRequestTime = 0f;

        ResetServerDrag();

        localDragSuppressed = false;
        localDragEndSent = false;
        localDragSequence = 0;

        if (!equipment)
        {
            Debug.LogError(
                "[Zimbo Online Equipment] " +
                "Thiếu PlayerEquipmentVisual.",
                this
            );

            return;
        }

        equipmentState.OnValueChanged +=
            OnEquipmentStateChanged;

        if (IsServer)
        {
            equipmentState.Value = default;

            if (inventory)
            {
                inventory.Changed +=
                    OnInventoryChanged;

                SynchronizeEquipmentServer();
            }
            else
            {
                Debug.LogError(
                    "[Zimbo Online Equipment] " +
                    "Thiếu ZimboOnlineInventory.",
                    this
                );
            }
        }

        ApplyEquipmentState(
            equipmentState.Value
        );
    }

    public override void OnNetworkDespawn()
    {
        equipmentState.OnValueChanged -=
            OnEquipmentStateChanged;

        if (inventory)
        {
            inventory.Changed -=
                OnInventoryChanged;
        }

        ResetServerDrag();

        localDragSuppressed = false;
        localDragEndSent = false;
        nextAcceptedRequestTime = 0f;

        if (equipment)
            equipment.ClearNetworkEquipmentState();
    }

    private void OnInventoryChanged()
    {
        if (!IsServer || !IsSpawned)
            return;

        SynchronizeEquipmentServer();
    }

    /// <summary>
    /// Đồng bộ vũ khí dựa trên Hotbar thực tế.
    /// Trong lúc kéo, không tự lấy lại vũ khí.
    /// </summary>
    private void SynchronizeEquipmentServer()
    {
        if (!IsServer || !IsSpawned)
            return;

        if (!inventory ||
            !inventory.IsSpawned ||
            !inventory.IsPersistenceReady)
        {
            ResetServerDrag();

            SetEquipmentStateServer(default);
            return;
        }

        int index = inventory.SelectedHotbar;

        if (index < 0 ||
            index >= inventory.HotbarCount ||
            index >= 4)
        {
            SetEquipmentStateServer(default);
            return;
        }

        int slot = index + 1;

        if (!TryGetHotbarWeapon(
            index,
            out ZimboItemStack stack,
            out _))
        {
            SetEquipmentStateServer(
                new ZimboNetworkEquipmentState(
                    slot,
                    default,
                    false
                )
            );

            return;
        }

        ZimboNetworkEquipmentState current =
            equipmentState.Value;

        bool sameWeapon =
            current.Slot == slot &&
            current.ItemId.Equals(stack.ItemId);

        bool equipped = sameWeapon
            ? current.Equipped
            : true;

        // Dữ liệu Inventory vẫn còn Item khi kéo.
        // Không cho Changed tự trang bị lại Item đó.
        if (serverDragActive)
            equipped = false;

        SetEquipmentStateServer(
            new ZimboNetworkEquipmentState(
                slot,
                stack.ItemId,
                equipped
            )
        );
    }

    private bool TryGetHotbarWeapon(
        int index,
        out ZimboItemStack stack,
        out ZimboItemDefinition definition)
    {
        stack = default;
        definition = null;

        if (!IsServer ||
            !IsSpawned ||
            !inventory ||
            !inventory.IsPersistenceReady ||
            !inventory.Database ||
            !inventory.Database.IsValid)
        {
            return false;
        }

        if (index < 0 ||
            index >= inventory.HotbarCount ||
            index >= 4)
        {
            return false;
        }

        stack = inventory.GetSlot(
            true,
            index
        );

        if (stack.IsEmpty ||
            stack.Amount != 1)
        {
            return false;
        }

        if (!inventory.Database.TryGetItem(
            stack.ItemId.ToString(),
            out definition))
        {
            return false;
        }

        return definition &&
               definition.IsWeapon &&
               definition.WeaponData &&
               definition.CanPlaceInHotbarSlot(
                   index + 1
               );
    }

    // ==================================================
    // KÉO VŨ KHÍ KHỎI HOTBAR
    // ==================================================

    /// <summary>
    /// UI gọi khi bắt đầu kéo vật phẩm từ Hotbar.
    ///
    /// Chỉ tạm cất khi nguồn là Hotbar đang chọn
    /// và thực sự chứa vũ khí.
    ///
    /// index sử dụng thứ tự 0 đến 3.
    /// </summary>
    public bool RequestBeginHotbarDrag(int index)
    {
        if (!CanSendRequest() ||
            !inventory ||
            localDragSuppressed ||
            index != inventory.SelectedHotbar)
        {
            return false;
        }

        if (index < 0 ||
            index >= inventory.HotbarCount)
        {
            return false;
        }

        ZimboItemStack stack =
            inventory.GetSlot(true, index);

        if (stack.IsEmpty ||
            !inventory.Database)
        {
            return false;
        }

        if (!inventory.Database.TryGetItem(
            stack.ItemId.ToString(),
            out ZimboItemDefinition definition))
        {
            return false;
        }

        if (!definition ||
            !definition.IsWeapon ||
            !definition.WeaponData)
        {
            return false;
        }

        // Chỉ dự đoán việc ẩn Visual trên Owner.
        // Server vẫn phải xác nhận quyền trang bị.
        unchecked
        {
            localDragSequence++;
        }

        localDragSuppressed = true;
        localDragEndSent = false;

        ApplyEquipmentState(
            equipmentState.Value
        );

        BeginHotbarDragRpc(
            index,
            localDragSequence
        );

        return true;
    }

    [Rpc(SendTo.Server)]
    private void BeginHotbarDragRpc(
        int index,
        int sequence,
        RpcParams rpcParams = default)
    {
        if (!IsServer ||
            !IsSpawned ||
            !inventory ||
            rpcParams.Receive.SenderClientId !=
                OwnerClientId)
        {
            return;
        }

        if (serverDragActive ||
            index != inventory.SelectedHotbar)
        {
            return;
        }

        if (!TryGetHotbarWeapon(
            index,
            out ZimboItemStack stack,
            out _))
        {
            return;
        }

        ZimboNetworkEquipmentState current =
            equipmentState.Value;

        serverDragActive = true;
        serverDragSequence = sequence;
        serverDragSlot = index + 1;
        serverDragItemId = stack.ItemId;

        // Nhớ trạng thái trước khi kéo.
        // Nếu trước đó đã cất bằng F6 thì khi hủy
        // kéo cũng không được tự lấy vũ khí ra.
        serverDragWasEquipped =
            current.Equipped &&
            current.Slot == serverDragSlot &&
            current.ItemId.Equals(stack.ItemId);

        SetEquipmentStateServer(
            new ZimboNetworkEquipmentState(
                serverDragSlot,
                serverDragItemId,
                false
            )
        );

        if (logEquipmentChanges)
        {
            Debug.Log(
                "[Zimbo Equipment] Bắt đầu kéo Hotbar " +
                serverDragSlot +
                " | Tạm cất vũ khí.",
                this
            );
        }
    }

    /// <summary>
    /// UI gọi khi thả Item hoặc hủy kéo.
    ///
    /// Nếu có yêu cầu chuyển Item, UI phải gửi
    /// yêu cầu chuyển trước khi gọi hàm này.
    /// </summary>
    public void RequestEndHotbarDrag()
    {
        if (!CanSendRequest() ||
            !localDragSuppressed ||
            localDragEndSent)
        {
            return;
        }

        localDragEndSent = true;

        EndHotbarDragRpc(
            localDragSequence
        );
    }

    [Rpc(SendTo.Server)]
    private void EndHotbarDragRpc(
        int sequence,
        RpcParams rpcParams = default)
    {
        if (!IsServer ||
            !IsSpawned ||
            rpcParams.Receive.SenderClientId !=
                OwnerClientId)
        {
            return;
        }

        if (serverDragActive &&
            sequence == serverDragSequence)
        {
            int previousSlot = serverDragSlot;

            FixedString64Bytes previousItem =
                serverDragItemId;

            bool wasEquipped =
                serverDragWasEquipped;

            ResetServerDrag();

            if (!inventory ||
                !inventory.IsPersistenceReady)
            {
                SetEquipmentStateServer(default);
            }
            else
            {
                int index =
                    inventory.SelectedHotbar;

                if (TryGetHotbarWeapon(
                    index,
                    out ZimboItemStack stack,
                    out _))
                {
                    int slot = index + 1;

                    bool sameOriginalWeapon =
                        slot == previousSlot &&
                        stack.ItemId.Equals(previousItem);

                    // Hủy kéo: khôi phục trạng thái cũ.
                    // Nếu ô đã đổi sang vũ khí khác:
                    // trang bị theo vật phẩm mới.
                    bool equipped =
                        sameOriginalWeapon
                            ? wasEquipped
                            : true;

                    SetEquipmentStateServer(
                        new ZimboNetworkEquipmentState(
                            slot,
                            stack.ItemId,
                            equipped
                        )
                    );
                }
                else
                {
                    // Item đã được chuyển ra khỏi Hotbar,
                    // hoặc Hotbar đang chọn không còn vũ khí.
                    SynchronizeEquipmentServer();
                }
            }

            if (logEquipmentChanges)
            {
                Debug.Log(
                    "[Zimbo Equipment] Kết thúc kéo Hotbar." +
                    " | Equipped=" +
                    equipmentState.Value.Equipped,
                    this
                );
            }
        }

        // Phản hồi cho Owner ngay cả khi yêu cầu bắt đầu
        // kéo trước đó không được Server chấp nhận.
        FinishHotbarDragVisualRpc(
            sequence,
            equipmentState.Value
        );
    }

    /// <summary>
    /// Chỉ Owner nhận xác nhận kết thúc kéo.
    /// Tránh hiện lại vũ khí cũ trước khi Server
    /// xác nhận kết quả chuyển Item.
    /// </summary>
    [Rpc(SendTo.Owner)]
    private void FinishHotbarDragVisualRpc(
        int sequence,
        ZimboNetworkEquipmentState state)
    {
        if (!IsClient ||
            !IsOwner ||
            !IsSpawned ||
            sequence != localDragSequence)
        {
            return;
        }

        localDragSuppressed = false;
        localDragEndSent = false;

        ApplyEquipmentState(state);
    }

    private void ResetServerDrag()
    {
        serverDragActive = false;
        serverDragSequence = 0;
        serverDragSlot = 0;
        serverDragItemId = default;
        serverDragWasEquipped = false;
    }

    // ==================================================
    // YÊU CẦU TRANG BỊ
    // ==================================================

    public void RequestEquipSlot(int slot)
    {
        if (!CanSendRequest() ||
            localDragSuppressed ||
            !inventory ||
            !inventory.IsSpawned ||
            !inventory.IsOwner)
        {
            return;
        }

        if (slot < 1 || slot > 4)
            return;

        inventory.RequestSelectHotbar(
            slot - 1
        );
    }

    public void RequestEquip()
    {
        if (!CanSendRequest() ||
            localDragSuppressed)
        {
            return;
        }

        SubmitEquipmentRequestRpc(
            ActionEquip
        );
    }

    public void RequestUnequip()
    {
        if (!CanSendRequest() ||
            localDragSuppressed)
        {
            return;
        }

        SubmitEquipmentRequestRpc(
            ActionUnequip
        );
    }

    public void RequestToggleEquipment()
    {
        if (!CanSendRequest() ||
            localDragSuppressed)
        {
            return;
        }

        SubmitEquipmentRequestRpc(
            ActionToggle
        );
    }

    private bool CanSendRequest()
    {
        return IsSpawned &&
               IsClient &&
               IsOwner;
    }

    [Rpc(SendTo.Server)]
    private void SubmitEquipmentRequestRpc(
        byte action,
        RpcParams rpcParams = default)
    {
        if (!IsSpawned ||
            !IsServer ||
            !equipment ||
            !inventory ||
            !inventory.IsPersistenceReady ||
            serverDragActive)
        {
            return;
        }

        if (rpcParams.Receive.SenderClientId !=
            OwnerClientId)
        {
            return;
        }

        if (action != ActionEquip &&
            action != ActionUnequip &&
            action != ActionToggle)
        {
            return;
        }

        float now = Time.unscaledTime;

        if (now < nextAcceptedRequestTime)
            return;

        nextAcceptedRequestTime =
            now +
            Mathf.Max(
                0.01f,
                requestCooldownSeconds
            );

        int index = inventory.SelectedHotbar;

        if (!TryGetHotbarWeapon(
            index,
            out ZimboItemStack stack,
            out _))
        {
            SynchronizeEquipmentServer();
            return;
        }

        SynchronizeEquipmentServer();

        bool nextEquipped =
            equipmentState.Value.Equipped;

        switch (action)
        {
            case ActionEquip:
                nextEquipped = true;
                break;

            case ActionUnequip:
                nextEquipped = false;
                break;

            case ActionToggle:
                nextEquipped = !nextEquipped;
                break;
        }

        SetEquipmentStateServer(
            new ZimboNetworkEquipmentState(
                index + 1,
                stack.ItemId,
                nextEquipped
            )
        );
    }

    // ==================================================
    // ĐỒNG BỘ HIỂN THỊ
    // ==================================================

    private void SetEquipmentStateServer(
        ZimboNetworkEquipmentState next)
    {
        if (!IsServer || !IsSpawned)
            return;

        if (equipmentState.Value.Equals(next))
            return;

        equipmentState.Value = next;

        if (logEquipmentChanges)
        {
            Debug.Log(
                "[Zimbo Online Equipment]" +
                " | Player=" + OwnerClientId +
                " | Slot=" + next.Slot +
                " | Item=" + next.ItemId +
                " | Equipped=" + next.Equipped,
                this
            );
        }
    }

    private void OnEquipmentStateChanged(
        ZimboNetworkEquipmentState previous,
        ZimboNetworkEquipmentState current)
    {
        ApplyEquipmentState(current);
    }

    private void ApplyEquipmentState(
        ZimboNetworkEquipmentState state)
    {
        if (!equipment || !IsSpawned)
            return;

        WeaponData weaponData = null;

        if (state.ItemId.Length > 0 &&
            inventory &&
            inventory.Database)
        {
            if (inventory.Database.TryGetItem(
                state.ItemId.ToString(),
                out ZimboItemDefinition definition))
            {
                if (definition &&
                    definition.IsWeapon &&
                    definition.CanPlaceInHotbarSlot(
                        state.Slot))
                {
                    weaponData = definition.WeaponData;
                }
            }
        }

        if (state.ItemId.Length > 0 &&
            !weaponData)
        {
            Debug.LogWarning(
                "[Zimbo Equipment] Thiếu WeaponData: " +
                state.ItemId,
                this
            );
        }

        bool equipped =
            state.Equipped &&
            weaponData != null;

        // Chỉ Owner tạm ẩn Visual trong khoảng thời gian
        // đợi Server xác nhận thao tác kéo.
        if (IsOwner && localDragSuppressed)
            equipped = false;

        equipment.ApplyNetworkEquipmentState(
            state.Slot,
            weaponData,
            equipped
        );
    }

    private void Reset()
    {
        ResolveReferences();
    }

    private void OnValidate()
    {
        requestCooldownSeconds =
            Mathf.Max(
                0.01f,
                requestCooldownSeconds
            );
    }
}