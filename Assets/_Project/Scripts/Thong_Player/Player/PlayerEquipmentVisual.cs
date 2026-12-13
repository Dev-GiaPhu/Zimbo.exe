using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Quản lý trạng thái trang bị và hiển thị vũ khí.
///
/// Offline:
/// - Giữ hệ thống phím kiểm thử cũ.
///
/// Online:
/// - Phím 1-4 chọn Hotbar thật của Inventory.
/// - F6 cất hoặc lấy lại vũ khí đang chọn.
/// - Chỉ áp dụng WeaponData được Server xác nhận.
/// - Không tự trang bị vũ khí mặc định.
///
/// Không thực hiện bắn hoặc gây sát thương.
/// </summary>
[DisallowMultipleComponent]
public class PlayerEquipmentVisual : MonoBehaviour
{
    [Header("1. Tham chiếu")]

    [Tooltip(
        "Animator tại Player/Visual/Body.\n" +
        "Để trống sẽ tự tìm."
    )]
    [SerializeField]
    private Animator bodyAnimator;

    [Tooltip(
        "GameObject Player/Visual/Weapon.\n" +
        "Bật khi cầm vũ khí, tắt khi tay không."
    )]
    [SerializeField]
    private GameObject weapon;

    [Tooltip(
        "Animator Controller của Body " +
        "khi không cầm vũ khí."
    )]
    [SerializeField]
    private RuntimeAnimatorController unarmed;

    [Tooltip(
        "Animator Override Controller của Body " +
        "khi đang cầm vũ khí."
    )]
    [SerializeField]
    private AnimatorOverrideController armed;

    [Header("2. Trang bị khi bắt đầu - Offline")]

    [Tooltip(
        "Chỉ sử dụng trong chế độ Offline.\n" +
        "Online sẽ lấy trạng thái trang bị từ Server " +
        "và vật phẩm thật trong Hotbar."
    )]
    [SerializeField]
    private bool startEquipped = true;

    [Header("3. Phím tắt trang bị")]

    [Tooltip(
        "Cho phép dùng F6 để cất hoặc lấy lại " +
        "vũ khí đang chọn.\n" +
        "Online không thể dùng F6 để tạo vũ khí " +
        "nếu Hotbar đang chọn không có vật phẩm hợp lệ."
    )]
    [SerializeField]
    private bool enableDebugToggleKey = true;

    [Tooltip(
        "Cho phép sử dụng phím 1-4.\n" +
        "Online: chọn ô Hotbar thật của Inventory.\n" +
        "Offline: dùng WeaponData kiểm thử bên dưới."
    )]
    [SerializeField]
    private bool enableWeaponHotkeys = true;

    [Header("4. WeaponData kiểm thử - Chỉ Offline")]

    [Tooltip(
        "WeaponData AK cho phím 1 trong Offline.\n" +
        "Không được sử dụng để trang bị Online."
    )]
    [SerializeField]
    private WeaponData slot1AK;

    [Tooltip(
        "WeaponData Pistol cho phím 2 trong Offline.\n" +
        "Không được sử dụng để trang bị Online."
    )]
    [SerializeField]
    private WeaponData slot2Pistol;

    [Tooltip(
        "WeaponData Shotgun cho phím 3 trong Offline.\n" +
        "Không được sử dụng để trang bị Online."
    )]
    [SerializeField]
    private WeaponData slot3Shotgun;

    [Tooltip(
        "WeaponData Bat cho phím 4 trong Offline.\n" +
        "Không được sử dụng để trang bị Online."
    )]
    [SerializeField]
    private WeaponData slot4Bat;

    public bool IsEquipped
    {
        get;
        private set;
    }

    public WeaponData SelectedWeapon =>
        selectedWeapon;

    public int SelectedSlot =>
        selectedSlot;

    public bool StartEquipped =>
        startEquipped;

    private WeaponVisualDirection weaponVisual;

    private WeaponData selectedWeapon;

    private ZimboOnlineEquipmentBridge onlineBridge;

    private int selectedSlot;

    private bool receivedNetworkState;

    private void Awake()
    {
        ResolveReferences();

        if (onlineBridge)
        {
            // Online tuyệt đối không lấy WeaponData
            // mặc định đang gán trên Prefab.
            selectedSlot = 0;
            selectedWeapon = null;

            SetEquipped(false, true);

            return;
        }

        // Giữ hành vi Offline cũ.
        InitializeOfflineEquipment();
    }

    /// <summary>
    /// Tìm các tham chiếu hiển thị đã tồn tại.
    /// Không tự tạo GameObject hoặc Animator mới.
    /// </summary>
    private void ResolveReferences()
    {
        if (!bodyAnimator)
        {
            Transform body =
                transform.Find("Visual/Body");

            if (body)
            {
                bodyAnimator =
                    body.GetComponent<Animator>();
            }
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
                weapon.GetComponent<
                    WeaponVisualDirection>();
        }

        if (!weaponVisual)
        {
            weaponVisual =
                GetComponentInChildren<
                    WeaponVisualDirection>(
                        true
                    );
        }

        if (!unarmed && bodyAnimator)
        {
            unarmed =
                bodyAnimator.runtimeAnimatorController;
        }

        onlineBridge =
            GetComponent<
                ZimboOnlineEquipmentBridge>();
    }

    /// <summary>
    /// Khởi tạo vũ khí kiểm thử cho chế độ Offline.
    /// Không gọi hàm này trên Player Online.
    /// </summary>
    private void InitializeOfflineEquipment()
    {
        if (weaponVisual)
        {
            selectedWeapon =
                weaponVisual.EquippedWeapon;
        }

        selectedSlot =
            FindSlotForWeapon(
                selectedWeapon
            );

        if (selectedSlot == 0)
        {
            selectedSlot =
                GetFirstAssignedSlotIndex();

            selectedWeapon =
                GetSlot(selectedSlot);
        }
    }

    private void Start()
    {
        if (onlineBridge)
        {
            // Không ghi đè trạng thái đã nhận từ Server.
            if (!receivedNetworkState)
            {
                selectedSlot = 0;
                selectedWeapon = null;

                SetEquipped(false, true);
            }

            return;
        }

        if (!selectedWeapon)
        {
            selectedSlot =
                GetFirstAssignedSlotIndex();

            selectedWeapon =
                GetSlot(selectedSlot);
        }

        SetEquipped(
            startEquipped &&
            selectedWeapon != null,
            true
        );
    }

    private void Update()
    {
        if (onlineBridge)
        {
            // Chỉ Owner đọc bàn phím.
            // Không đọc Input trên Dedicated Server
            // hoặc Player thuộc Client khác.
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

        // Menu/Pause/Settings đang mở: không đổi Hotbar.
        if (ZimboInputBindings.GameplayInputBlocked)
            return;

        // Phím Hotbar đọc từ Settings (gán lại được).
        if (ZimboInputBindings.WasPressedThisFrame(
            ZimboInputAction.Hotbar1))
        {
            EquipSlot(1);
        }
        else if (ZimboInputBindings.WasPressedThisFrame(
            ZimboInputAction.Hotbar2))
        {
            EquipSlot(2);
        }
        else if (ZimboInputBindings.WasPressedThisFrame(
            ZimboInputAction.Hotbar3))
        {
            EquipSlot(3);
        }
        else if (ZimboInputBindings.WasPressedThisFrame(
            ZimboInputAction.Hotbar4))
        {
            EquipSlot(4);
        }
        else
        {
            HandleScrollHotbar();
        }
    }

    // UT-DF-PS40: con lăn chuột đổi ô Hotbar (vòng 1..4).
    // Bỏ qua khi mở túi hoặc đang ở Build Mode (cuộn đổi khối).
    private void HandleScrollHotbar()
    {
        Mouse mouse = Mouse.current;

        if (mouse == null ||
            ZimboOnlinePlayerBuilder.LocalBuildModeActive)
        {
            return;
        }

        ZimboOnlineInventoryUI ui = ZimboOnlineInventoryUI.LocalInstance;

        if (ui && ui.IsInventoryOpen)
            return;

        float scroll = mouse.scroll.ReadValue().y;

        if (Mathf.Abs(scroll) < 0.01f)
            return;

        int current = 1;

        if (onlineBridge)
        {
            ZimboOnlineInventory inv =
                onlineBridge.GetComponent<ZimboOnlineInventory>();

            if (inv)
                current = inv.SelectedHotbar + 1;
        }
        else
        {
            current = Mathf.Clamp(selectedSlot, 1, 4);
        }

        // Cuộn lên = ô trước, cuộn xuống = ô sau.
        int next = current + (scroll > 0f ? -1 : 1);

        if (next < 1) next = 4;
        if (next > 4) next = 1;

        EquipSlot(next);
    }

    /// <summary>
    /// Kiểm tra WeaponData gán cứng trong Offline.
    /// Online không sử dụng hàm này để xác thực
    /// quyền sở hữu vũ khí.
    /// </summary>
    public bool HasAssignedSlot(int slot)
    {
        return GetSlot(slot) != null;
    }

    /// <summary>
    /// Lấy slot kiểm thử ban đầu cho Offline.
    /// Giữ API cũ để bảo toàn tương thích.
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

    /// <summary>
    /// Online: gửi yêu cầu chọn Hotbar thật.
    /// Offline: sử dụng WeaponData kiểm thử.
    /// </summary>
    public void EquipSlot(int slot)
    {
        if (slot < 1 || slot > 4)
            return;

        if (onlineBridge)
        {
            onlineBridge.RequestEquipSlot(slot);

            return;
        }

        WeaponData data = GetSlot(slot);

        if (!data)
        {
            Debug.LogWarning(
                "[Zimbo Equipment] " +
                "Chưa gán WeaponData Offline cho phím " +
                slot,
                this
            );

            return;
        }

        selectedSlot = slot;
        selectedWeapon = data;

        SetEquipped(true, true);
    }

    /// <summary>
    /// Lấy lại vũ khí đang chọn.
    /// Trong Online, Server kiểm tra Hotbar.
    /// </summary>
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
            selectedSlot =
                GetFirstAssignedSlotIndex();

            selectedWeapon =
                GetSlot(selectedSlot);
        }

        if (!selectedWeapon)
            return;

        SetEquipped(true, true);
    }

    /// <summary>
    /// Cất vũ khí hiện tại.
    /// Không xóa hoặc tiêu thụ vật phẩm.
    /// </summary>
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

    /// <summary>
    /// Chuyển giữa trạng thái cầm/cất vũ khí.
    /// Online không tự cấp WeaponData mặc định.
    /// </summary>
    [ContextMenu("Toggle Equipment")]
    public void ToggleEquipment()
    {
        if (onlineBridge)
        {
            onlineBridge.RequestToggleEquipment();

            return;
        }

        if (!IsEquipped && !selectedWeapon)
            return;

        SetEquipped(
            !IsEquipped,
            true
        );
    }

    /// <summary>
    /// Áp dụng trạng thái do Server xác nhận.
    ///
    /// WeaponData được truyền từ EquipmentBridge
    /// sau khi tra Item Database bằng ItemId thật.
    ///
    /// Không tìm WeaponData bằng slot Offline.
    /// Không gửi RPC từ hàm này.
    /// </summary>
    internal void ApplyNetworkEquipmentState(
        int slot,
        WeaponData data,
        bool equipped)
    {
        if (!onlineBridge ||
            !onlineBridge.IsSpawned)
        {
            return;
        }

        if (slot < 0 || slot > 4)
            return;

        receivedNetworkState = true;

        if (slot == 0)
        {
            data = null;
            equipped = false;
        }

        selectedSlot = slot;

        selectedWeapon = data;

        SetEquipped(
            equipped &&
            selectedWeapon != null,
            true
        );
    }

    /// <summary>
    /// Dọn trạng thái trang bị khi Player Despawn.
    /// Không ảnh hưởng đến vật phẩm được lưu trong World.
    /// </summary>
    internal void ClearNetworkEquipmentState()
    {
        receivedNetworkState = false;

        selectedSlot = 0;

        selectedWeapon = null;

        SetEquipped(false, true);
    }

    /// <summary>
    /// Cập nhật Weapon Visual và Animator Controller.
    ///
    /// Chỉ bật Weapon GameObject nếu có WeaponData
    /// hợp lệ và Player thực sự đang trang bị.
    /// </summary>
    private void SetEquipped(
        bool equipped,
        bool force)
    {
        equipped =
            equipped &&
            selectedWeapon != null;

        if (!force &&
            IsEquipped == equipped)
        {
            return;
        }

        IsEquipped = equipped;

        // Cập nhật WeaponData trước khi bật Visual.
        if (equipped &&
            weaponVisual &&
            selectedWeapon)
        {
            weaponVisual.EquipWeapon(
                selectedWeapon
            );
        }

        RuntimeAnimatorController targetController =
            equipped
                ? armed
                : unarmed;

        SwitchController(
            targetController
        );

        if (weapon &&
            weapon.activeSelf != equipped)
        {
            weapon.SetActive(equipped);
        }
    }

    /// <summary>
    /// Lấy WeaponData kiểm thử của chế độ Offline.
    /// Online không gọi hàm này để trang bị.
    /// </summary>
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

    private int FindSlotForWeapon(
        WeaponData data)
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
        return GetSlot(
            GetFirstAssignedSlotIndex()
        );
    }

    /// <summary>
    /// Chuyển Animator Controller giữa trạng thái
    /// tay không và đang cầm vũ khí.
    ///
    /// Cố gắng giữ tiến trình Animation hiện tại
    /// nếu State còn tồn tại trong Controller mới.
    /// </summary>
    private void SwitchController(
        RuntimeAnimatorController target)
    {
        if (!bodyAnimator ||
            !target ||
            bodyAnimator.runtimeAnimatorController ==
                target)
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
                bodyAnimator
                    .GetCurrentAnimatorStateInfo(0);

            previousStateHash =
                state.fullPathHash;

            normalizedTime =
                Mathf.Repeat(
                    state.normalizedTime,
                    1f
                );
        }

        bodyAnimator.runtimeAnimatorController =
            target;

        if (canRestore &&
            previousStateHash != 0 &&
            bodyAnimator.HasState(
                0,
                previousStateHash))
        {
            bodyAnimator.Play(
                previousStateHash,
                0,
                normalizedTime
            );
        }
    }
}