
using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Quản lý trang bị và hiển thị vũ khí của Player.
///
/// Offline:
/// - Giữ phím 1-4 và F6 như code cũ.
///
/// Online:
/// - Chỉ Player có quyền sở hữu đọc phím.
/// - Yêu cầu đổi vũ khí được gửi đến Server.
/// - Chỉ trạng thái Server xác nhận mới được áp dụng.
///
/// Không thực hiện bắn hoặc gây sát thương.
/// </summary>
[DisallowMultipleComponent]
public class PlayerEquipmentVisual : MonoBehaviour
{
    [Header("1. Tham chiếu")]

    [Tooltip(
        "Animator tại Player/Visual/Body. " +
        "Để trống sẽ tự tìm."
    )]
    [SerializeField]
    private Animator bodyAnimator;

    [Tooltip(
        "GameObject Player/Visual/Weapon. " +
        "Được bật khi cầm vũ khí và tắt khi tay không."
    )]
    [SerializeField]
    private GameObject weapon;

    [Tooltip(
        "Animator Controller của Body khi không cầm vũ khí."
    )]
    [SerializeField]
    private RuntimeAnimatorController unarmed;

    [Tooltip(
        "Animator Override Controller của Body " +
        "khi đang cầm vũ khí."
    )]
    [SerializeField]
    private AnimatorOverrideController armed;

    [Header("2. Trang bị khi bắt đầu")]

    [Tooltip(
        "BẬT: Bắt đầu với vũ khí được chọn. " +
        "TẮT: Bắt đầu tay không. " +
        "Trong Online, chỉ Server áp dụng thiết lập này."
    )]
    [SerializeField]
    private bool startEquipped = true;

    [Header("3. Phím tắt trong Play Mode")]

    [Tooltip(
        "Cho phép dùng F6 để cất hoặc lấy lại vũ khí. " +
        "Trong Online, phím F6 gửi yêu cầu đến Server."
    )]
    [SerializeField]
    private bool enableDebugToggleKey = true;

    [Tooltip(
        "Cho phép dùng phím 1-4 để đổi vũ khí. " +
        "1: AK, 2: Pistol, 3: Shotgun, 4: Bat. " +
        "Đây là hotkey kiểm thử; sau này sẽ thay bằng " +
        "Inventory và Hotbar theo GDD."
    )]
    [SerializeField]
    private bool enableWeaponHotkeys = true;

    [Header("4. Gán WeaponData cho phím 1-4")]

    [Tooltip("Dữ liệu vũ khí AK dùng cho phím 1.")]
    [SerializeField]
    private WeaponData slot1AK;

    [Tooltip("Dữ liệu Pistol dùng cho phím 2.")]
    [SerializeField]
    private WeaponData slot2Pistol;

    [Tooltip("Dữ liệu Shotgun dùng cho phím 3.")]
    [SerializeField]
    private WeaponData slot3Shotgun;

    [Tooltip("Dữ liệu Bat dùng cho phím 4.")]
    [SerializeField]
    private WeaponData slot4Bat;

    public bool IsEquipped { get; private set; }

    public WeaponData SelectedWeapon => selectedWeapon;

    public int SelectedSlot => selectedSlot;

    public bool StartEquipped => startEquipped;

    private WeaponVisualDirection weaponVisual;
    private WeaponData selectedWeapon;

    private ZimboOnlineEquipmentBridge onlineBridge;

    private int selectedSlot;
    private bool receivedNetworkState;

    private void Awake()
    {
        if (!bodyAnimator)
        {
            Transform body =
                transform.Find("Visual/Body");

            if (body)
                bodyAnimator =
                    body.GetComponent<Animator>();
        }

        if (!weapon)
        {
            Transform found =
                transform.Find("Visual/Weapon");

            if (found)
                weapon = found.gameObject;
        }

        if (weapon)
        {
            weaponVisual =
                weapon.GetComponent<WeaponVisualDirection>();
        }

        if (!weaponVisual)
        {
            weaponVisual =
                GetComponentInChildren<WeaponVisualDirection>(
                    true
                );
        }

        if (!unarmed && bodyAnimator)
        {
            unarmed =
                bodyAnimator.runtimeAnimatorController;
        }

        onlineBridge =
            GetComponent<ZimboOnlineEquipmentBridge>();

        // Giữ WD đã có trên prefab, nếu hợp lệ.
        if (weaponVisual)
        {
            selectedWeapon =
                weaponVisual.EquippedWeapon;
        }

        selectedSlot = FindSlotForWeapon(selectedWeapon);

        if (selectedSlot == 0)
        {
            selectedSlot = GetFirstAssignedSlotIndex();
            selectedWeapon = GetSlot(selectedSlot);
        }
    }

    private void Start()
    {
        if (!selectedWeapon)
        {
            selectedSlot = GetFirstAssignedSlotIndex();
            selectedWeapon = GetSlot(selectedSlot);
        }

        if (onlineBridge)
        {
            // Không để Start() ghi đè trạng thái
            // mà NGO đã nhận trong OnNetworkSpawn().
            if (!receivedNetworkState)
                SetEquipped(false, true);

            return;
        }

        // Giữ nguyên hành vi Offline.
        SetEquipped(startEquipped, true);
    }

    private void Update()
    {
        if (onlineBridge)
        {
            // Server và các Player khác không
            // đọc bàn phím của máy đang chạy.
            if (!onlineBridge.IsSpawned ||
                !onlineBridge.IsClient ||
                !onlineBridge.IsOwner)
            {
                return;
            }
        }

        Keyboard keyboard = Keyboard.current;

        if (keyboard == null)
            return;

        if (enableDebugToggleKey &&
            keyboard.f6Key.wasPressedThisFrame)
        {
            ToggleEquipment();
        }

        if (!enableWeaponHotkeys)
            return;

        if (keyboard.digit1Key.wasPressedThisFrame ||
            keyboard.numpad1Key.wasPressedThisFrame)
        {
            EquipSlot(1);
        }
        else if (
            keyboard.digit2Key.wasPressedThisFrame ||
            keyboard.numpad2Key.wasPressedThisFrame)
        {
            EquipSlot(2);
        }
        else if (
            keyboard.digit3Key.wasPressedThisFrame ||
            keyboard.numpad3Key.wasPressedThisFrame)
        {
            EquipSlot(3);
        }
        else if (
            keyboard.digit4Key.wasPressedThisFrame ||
            keyboard.numpad4Key.wasPressedThisFrame)
        {
            EquipSlot(4);
        }
    }

    /// <summary>
    /// Kiểm tra slot được cấu hình trên prefab.
    /// Server dùng để từ chối slot không hợp lệ.
    /// </summary>
    public bool HasAssignedSlot(int slot)
    {
        return GetSlot(slot) != null;
    }

    /// <summary>
    /// Lấy slot ban đầu từ WD hiện có.
    /// Nếu WD không nằm trong bốn slot,
    /// dùng slot đã gán đầu tiên.
    /// </summary>
    public int GetConfiguredInitialSlot()
    {
        if (selectedSlot >= 1 &&
            selectedSlot <= 4 &&
            HasAssignedSlot(selectedSlot))
        {
            return selectedSlot;
        }

        return GetFirstAssignedSlotIndex();
    }

    public void EquipSlot(int slot)
    {
        if (onlineBridge)
        {
            onlineBridge.RequestEquipSlot(slot);
            return;
        }

        WeaponData data = GetSlot(slot);

        if (!data)
        {
            Debug.LogWarning(
                "[Zimbo Equipment] Chưa gán WD cho phím " +
                slot + ".",
                this
            );

            return;
        }

        selectedSlot = slot;
        selectedWeapon = data;

        SetEquipped(true, true);
    }

    [ContextMenu("Equip")]
    public void Equip()
    {
        if (onlineBridge)
        {
            onlineBridge.RequestEquip();
            return;
        }

        if (!selectedWeapon)
        {
            selectedSlot = GetFirstAssignedSlotIndex();
            selectedWeapon = GetSlot(selectedSlot);
        }

        if (!selectedWeapon)
            return;

        SetEquipped(true, true);
    }

    [ContextMenu("Unequip")]
    public void Unequip()
    {
        if (onlineBridge)
        {
            onlineBridge.RequestUnequip();
            return;
        }

        SetEquipped(false, true);
    }

    [ContextMenu("Toggle Equipment")]
    public void ToggleEquipment()
    {
        if (onlineBridge)
        {
            onlineBridge.RequestToggleEquipment();
            return;
        }

        SetEquipped(!IsEquipped, true);
    }

    /// <summary>
    /// Được gọi bởi NetworkEquipmentBridge
    /// để hiển thị trạng thái Server xác nhận.
    ///
    /// Hàm này không gửi RPC và không tự
    /// lựa chọn vũ khí theo Input.
    /// </summary>
    internal void ApplyNetworkEquipmentState(
        int slot,
        bool equipped)
    {
        if (!onlineBridge || !onlineBridge.IsSpawned)
            return;

        if (slot < 0 || slot > 4)
            return;

        if (slot != 0 && !HasAssignedSlot(slot))
            return;

        receivedNetworkState = true;

        selectedSlot = slot;
        selectedWeapon = GetSlot(slot);

        SetEquipped(
            equipped && selectedWeapon != null,
            true
        );
    }

    /// <summary>
    /// Áp dụng WeaponData được resolve từ Item Database/Hotbar.
    /// Không thay đổi combat; WeaponVisualDirection vẫn nhận WeaponData cũ.
    /// </summary>
    internal void ApplyInventoryEquipmentState(
        int hotbarSlot,
        WeaponData data,
        bool equipped)
    {
        if (!onlineBridge || !onlineBridge.IsSpawned)
            return;

        if (hotbarSlot < 0 || hotbarSlot > 4)
            return;

        receivedNetworkState = true;
        selectedSlot = hotbarSlot;
        selectedWeapon = data;

        SetEquipped(equipped && data != null, true);
    }

    private void SetEquipped(bool equipped, bool force)
    {
        if (!force && IsEquipped == equipped)
            return;

        IsEquipped = equipped;

        // Khi trang bị, cập nhật WeaponData
        // trước khi bật Visual/Weapon.
        if (equipped &&
            weaponVisual &&
            selectedWeapon)
        {
            weaponVisual.EquipWeapon(selectedWeapon);
        }

        RuntimeAnimatorController targetController =
            equipped ? armed : unarmed;

        SwitchController(targetController);

        if (weapon &&
            weapon.activeSelf != equipped)
        {
            weapon.SetActive(equipped);
        }
    }

    private WeaponData GetSlot(int slot)
    {
        switch (slot)
        {
            case 1:
                return slot1AK;

            case 2:
                return slot2Pistol;

            case 3:
                return slot3Shotgun;

            case 4:
                return slot4Bat;

            default:
                return null;
        }
    }

    private int FindSlotForWeapon(WeaponData data)
    {
        if (!data)
            return 0;

        for (int slot = 1; slot <= 4; slot++)
        {
            if (GetSlot(slot) == data)
                return slot;
        }

        return 0;
    }

    private int GetFirstAssignedSlotIndex()
    {
        for (int slot = 1; slot <= 4; slot++)
        {
            if (GetSlot(slot))
                return slot;
        }

        return 0;
    }

    private WeaponData GetFirstAssignedSlot()
    {
        return GetSlot(GetFirstAssignedSlotIndex());
    }

    private void SwitchController(
        RuntimeAnimatorController target)
    {
        if (!bodyAnimator ||
            !target ||
            bodyAnimator.runtimeAnimatorController == target)
        {
            return;
        }

        bool canRestore =
            bodyAnimator.isActiveAndEnabled &&
            bodyAnimator.layerCount > 0;

        int previousStateHash = 0;
        float normalizedTime = 0f;

        if (canRestore)
        {
            AnimatorStateInfo state =
                bodyAnimator.GetCurrentAnimatorStateInfo(0);

            previousStateHash = state.fullPathHash;

            normalizedTime = Mathf.Repeat(
                state.normalizedTime,
                1f
            );
        }

        bodyAnimator.runtimeAnimatorController = target;

        // Giữ tiến trình animation nếu state
        // còn tồn tại trong controller mới.
        if (canRestore &&
            previousStateHash != 0 &&
            bodyAnimator.HasState(
                0,
                previousStateHash
            ))
        {
            bodyAnimator.Play(
                previousStateHash,
                0,
                normalizedTime
            );
        }
    }
}
