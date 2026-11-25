
using UnityEngine;
using Unity.Netcode;

/// <summary>
/// Đồng bộ trang bị Player qua NGO.
///
/// Client:
/// - Chỉ gửi yêu cầu đổi/cất/lấy vũ khí.
/// - Không được ghi trạng thái trang bị.
///
/// Server:
/// - Xác minh Client sở hữu Player.
/// - Kiểm tra slot được cấu hình.
/// - Quyết định trạng thái cuối cùng.
/// - Đồng bộ kết quả tới mọi Client.
///
/// Mã trạng thái:
///  1..4  = đang cầm vũ khí ở slot tương ứng.
/// -1..-4 = đã cất vũ khí, giữ slot đang chọn.
///  0     = không có vũ khí hợp lệ.
///
/// Đây là hệ trang bị thử nghiệm hiện hành.
/// Inventory/Hotbar thật sẽ quản lý quyền sở hữu
/// từng vật phẩm khi được triển khai.
/// </summary>
[DisallowMultipleComponent]
[RequireComponent(typeof(NetworkObject))]
[RequireComponent(typeof(PlayerEquipmentVisual))]
[DefaultExecutionOrder(600)]
public sealed class ZimboOnlineEquipmentBridge :
    NetworkBehaviour
{
    private const byte ActionSelectSlot = 1;
    private const byte ActionEquip = 2;
    private const byte ActionUnequip = 3;
    private const byte ActionToggle = 4;

    [Header("1. Tham chiếu")]

    [Tooltip(
        "PlayerEquipmentVisual trên Player root. " +
        "Để trống sẽ tự tìm trên cùng GameObject."
    )]
    [SerializeField]
    private PlayerEquipmentVisual equipment;

    [Tooltip("Inventory server-authoritative trên cùng Player.")]
    [SerializeField]
    private ZimboPlayerInventory inventory;

    [Header("2. Kiểm tra yêu cầu")]

    [Tooltip(
        "Khoảng thời gian tối thiểu giữa hai yêu cầu " +
        "trang bị mà Server chấp nhận từ một Player. " +
        "Đơn vị giây thực. Mặc định 0.08 giây."
    )]
    [SerializeField]
    private float requestCooldownSeconds = 0.08f;

    [Header("3. Debug")]

    [Tooltip(
        "Bật log khi Server thay đổi vũ khí " +
        "đang trang bị của Player."
    )]
    [SerializeField]
    private bool logEquipmentChanges = false;

    // Chỉ Server được ghi.
    // Dùng một NetworkVariable để trạng thái
    // chọn slot và cầm/cất luôn đồng bộ cùng nhau.
    private readonly NetworkVariable<int> equipmentCode =
        new NetworkVariable<int>(
            0,
            NetworkVariableReadPermission.Everyone,
            NetworkVariableWritePermission.Server
        );

    public int CurrentSlot =>
        Mathf.Abs(equipmentCode.Value);

    public bool IsWeaponEquipped =>
        equipmentCode.Value > 0;

    private float nextAcceptedRequestTime;
    private int lastAppliedCode = int.MinValue;

    private void Awake()
    {
        if (!equipment)
        {
            equipment =
                GetComponent<PlayerEquipmentVisual>();
        }
    }

    public override void OnNetworkSpawn()
    {
        if (!equipment)
        {
            equipment =
                GetComponent<PlayerEquipmentVisual>();
        }

        if (!inventory)
            inventory = GetComponent<ZimboPlayerInventory>();

        if (!equipment)
        {
            Debug.LogError(
                "[Zimbo Online Equipment] " +
                "Thiếu PlayerEquipmentVisual.",
                this
            );

            return;
        }

        lastAppliedCode = int.MinValue;
        nextAcceptedRequestTime = 0f;

        equipmentCode.OnValueChanged +=
            OnEquipmentCodeChanged;

        if (inventory)
        {
            inventory.Stacks.OnListChanged += OnInventoryChanged;
            inventory.HotbarIndices.OnListChanged += OnInventoryChanged;
        }

        if (IsServer)
        {
            // Chỉ Server chọn trang bị ban đầu.
            int initialSlot = inventory
                ? FindFirstValidHotbarSlot()
                : equipment.GetConfiguredInitialSlot();

            if (initialSlot >= 1 &&
                initialSlot <= 4 &&
                HasSelectableSlot(initialSlot))
            {
                bool canEquipWeapon = IsHotbarWeapon(initialSlot);
                equipmentCode.Value =
                    equipment.StartEquipped && canEquipWeapon
                        ? initialSlot
                        : -initialSlot;
            }
            else
            {
                equipmentCode.Value = 0;
            }
        }

        ApplyEquipmentCode(equipmentCode.Value);
    }

    public override void OnNetworkDespawn()
    {
        equipmentCode.OnValueChanged -=
            OnEquipmentCodeChanged;

        if (inventory)
        {
            inventory.Stacks.OnListChanged -= OnInventoryChanged;
            inventory.HotbarIndices.OnListChanged -= OnInventoryChanged;
        }

        lastAppliedCode = int.MinValue;
        nextAcceptedRequestTime = 0f;
    }

    /// <summary>
    /// Yêu cầu chọn vũ khí từ phím 1-4.
    /// Gọi qua PlayerEquipmentVisual.
    /// </summary>
    public void RequestEquipSlot(int slot)
    {
        if (!CanSendRequest())
            return;

        if (slot < 1 || slot > 4)
            return;

        SubmitEquipmentRequestRpc(
            ActionSelectSlot,
            slot
        );
    }

    /// <summary>
    /// Yêu cầu lấy lại vũ khí đã chọn.
    /// </summary>
    public void RequestEquip()
    {
        if (!CanSendRequest())
            return;

        SubmitEquipmentRequestRpc(
            ActionEquip,
            0
        );
    }

    /// <summary>
    /// Yêu cầu cất vũ khí.
    /// </summary>
    public void RequestUnequip()
    {
        if (!CanSendRequest())
            return;

        SubmitEquipmentRequestRpc(
            ActionUnequip,
            0
        );
    }

    /// <summary>
    /// Yêu cầu chuyển giữa cầm/cất vũ khí.
    /// </summary>
    public void RequestToggleEquipment()
    {
        if (!CanSendRequest())
            return;

        SubmitEquipmentRequestRpc(
            ActionToggle,
            0
        );
    }

    private bool CanSendRequest()
    {
        // Dedicated Server không tự đọc phím
        // thay cho một Player đang kết nối.
        return IsSpawned &&
               IsClient &&
               IsOwner;
    }

    [Rpc(SendTo.Server)]
    private void SubmitEquipmentRequestRpc(
        byte action,
        int slot,
        RpcParams rpcParams = default)
    {
        if (!IsSpawned ||
            !IsServer ||
            !equipment)
        {
            return;
        }

        // Phải dùng Client ID do NGO xác định,
        // không nhận ID do người gửi tự truyền.
        if (rpcParams.Receive.SenderClientId !=
            OwnerClientId)
        {
            return;
        }

        float now = Time.unscaledTime;

        if (now < nextAcceptedRequestTime)
            return;

        // Giới hạn yêu cầu liên tục.
        nextAcceptedRequestTime =
            now +
            Mathf.Max(
                0.01f,
                requestCooldownSeconds
            );

        int currentCode = equipmentCode.Value;
        int currentSlot = Mathf.Abs(currentCode);

        int nextCode = currentCode;

        switch (action)
        {
            case ActionSelectSlot:
            {
                // Server kiểm tra slot có thật
                // trên Player prefab của Server.
                if (!HasSelectableSlot(slot))
                    return;

                nextCode = IsHotbarWeapon(slot) ? slot : -slot;
                break;
            }

            case ActionEquip:
            {
                if (currentSlot == 0)
                {
                    currentSlot = inventory
                        ? FindFirstValidHotbarSlot()
                        : equipment.GetConfiguredInitialSlot();
                }

                if (!HasSelectableSlot(currentSlot) || !IsHotbarWeapon(currentSlot))
                    return;

                nextCode = currentSlot;
                break;
            }

            case ActionUnequip:
            {
                if (currentSlot == 0)
                    return;

                nextCode = -currentSlot;
                break;
            }

            case ActionToggle:
            {
                if (currentSlot == 0)
                {
                    currentSlot = inventory
                        ? FindFirstValidHotbarSlot()
                        : equipment.GetConfiguredInitialSlot();
                }

                if (!HasSelectableSlot(currentSlot))
                    return;

                nextCode = currentCode > 0 || !IsHotbarWeapon(currentSlot)
                    ? -currentSlot
                    : currentSlot;

                break;
            }

            default:
                return;
        }

        if (nextCode == currentCode)
            return;

        // Chỉ Server có quyền ghi.
        equipmentCode.Value = nextCode;

        if (logEquipmentChanges)
        {
            Debug.Log(
                "[Zimbo Online Equipment] Player " +
                OwnerClientId +
                " | Slot=" +
                Mathf.Abs(nextCode) +
                " | Equipped=" +
                (nextCode > 0),
                this
            );
        }
    }

    private void OnInventoryChanged(
        Unity.Netcode.NetworkListEvent<ZimboInventoryStack> change)
    {
        RefreshInventoryEquipment();
    }

    private void OnInventoryChanged(
        Unity.Netcode.NetworkListEvent<int> change)
    {
        RefreshInventoryEquipment();
    }

    private void RefreshInventoryEquipment()
    {
        if (!inventory || !IsSpawned)
            return;

        // Cùng một Hotbar slot có thể được gán Item khác
        // mà equipmentCode không đổi; buộc resolve lại item.
        lastAppliedCode = int.MinValue;
        ApplyEquipmentCode(equipmentCode.Value);
    }

    private void OnEquipmentCodeChanged(
        int previous,
        int current)
    {
        ApplyEquipmentCode(current);
    }

    private void ApplyEquipmentCode(int code)
    {
        if (!equipment || !IsSpawned)
            return;

        if (lastAppliedCode == code)
            return;

        lastAppliedCode = code;

        int slot = Mathf.Abs(code);
        bool equipped = code > 0;

        // Client chỉ cập nhật Visual/WeaponData.
        // Không thực hiện bắn hay thay đổi HP.
        if (inventory)
        {
            if (inventory.TryGetHotbarItem(
                slot,
                out ZimboItemDefinition definition,
                out _))
            {
                WeaponData data = definition.WeaponData;
                equipment.ApplyInventoryEquipmentState(
                    slot,
                    data,
                    equipped && data != null
                );
            }
            else
            {
                equipment.ApplyInventoryEquipmentState(slot, null, false);
            }

            return;
        }

        // Backward-compatible fallback for prefabs not yet migrated.
        equipment.ApplyNetworkEquipmentState(
            slot,
            equipped
        );
    }


    private bool HasSelectableSlot(int slot)
    {
        return inventory
            ? inventory.HasValidHotbarItem(slot)
            : equipment && equipment.HasAssignedSlot(slot);
    }

    private bool IsHotbarWeapon(int slot)
    {
        if (!inventory)
            return equipment && equipment.HasAssignedSlot(slot);

        return inventory.TryGetHotbarItem(
                   slot,
                   out ZimboItemDefinition definition,
                   out _) &&
               definition &&
               definition.WeaponData;
    }

    private int FindFirstValidHotbarSlot()
    {
        if (!inventory)
            return equipment ? equipment.GetConfiguredInitialSlot() : 0;

        for (int slot = 1; slot <= 4; slot++)
        {
            if (inventory.HasValidHotbarItem(slot))
                return slot;
        }

        return 0;
    }

    private void Reset()
    {
        equipment =
            GetComponent<PlayerEquipmentVisual>();
        inventory =
            GetComponent<ZimboPlayerInventory>();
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
