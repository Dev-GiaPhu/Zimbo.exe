
using UnityEngine;
using UnityEngine.InputSystem;

public class PlayerEquipmentVisual : MonoBehaviour
{
    [Header("1. Tham chiếu")]

    [Tooltip(
        "Animator của Body tại Player/Visual/Body. " +
        "Nếu để trống, hệ thống sẽ tự tìm."
    )]
    [SerializeField] private Animator bodyAnimator;

    [Tooltip(
        "Object Player/Visual/Weapon. " +
        "Khi cất vũ khí, object này được tắt."
    )]
    [SerializeField] private GameObject weapon;

    [Tooltip("Animator Controller của Body khi không mang vũ khí.")]
    [SerializeField] private RuntimeAnimatorController unarmed;

    [Tooltip("Animator Override Controller khi đang mang vũ khí.")]
    [SerializeField] private AnimatorOverrideController armed;

    [Header("2. Trang bị khi bắt đầu")]

    [Tooltip(
        "BẬT: Player bắt đầu với vũ khí đang chọn.\n" +
        "TẮT: Player bắt đầu tay không.\n\n" +
        "Dù tắt, bạn vẫn có thể nhấn phím 1-4 để trang bị."
    )]
    [SerializeField] private bool startEquipped = true;

    [Header("3. Phím tắt trong Play Mode")]

    [Tooltip(
        "Cho phép nhấn F6 để cất hoặc lấy lại " +
        "vũ khí đang chọn."
    )]
    [SerializeField] private bool enableDebugToggleKey = true;

    [Tooltip(
        "Bật phím 1-4 để đổi nhanh giữa bốn vũ khí.\n\n" +
        "1: AK\n" +
        "2: Pistol\n" +
        "3: Shotgun\n" +
        "4: Bat\n\n" +
        "Khi chọn vũ khí, Player tự động trang bị."
    )]
    [SerializeField] private bool enableWeaponHotkeys = true;

    [Header("4. Gán WeaponData cho phím 1-4")]

    [Tooltip("Phím 1: Kéo WD_AK vào đây.")]
    [SerializeField] private WeaponData slot1AK;

    [Tooltip("Phím 2: Kéo WD_Pistol vào đây.")]
    [SerializeField] private WeaponData slot2Pistol;

    [Tooltip("Phím 3: Kéo WD_Shotgun vào đây.")]
    [SerializeField] private WeaponData slot3Shotgun;

    [Tooltip("Phím 4: Kéo WD_Bat vào đây.")]
    [SerializeField] private WeaponData slot4Bat;

    public bool IsEquipped { get; private set; }

    public WeaponData SelectedWeapon => selectedWeapon;

    private WeaponVisualDirection weaponVisual;
    private WeaponData selectedWeapon;

    private void Awake()
    {
        if (!bodyAnimator)
        {
            Transform body = transform.Find("Visual/Body");

            if (body)
                bodyAnimator = body.GetComponent<Animator>();
        }

        if (!weapon)
        {
            Transform found = transform.Find("Visual/Weapon");

            if (found)
                weapon = found.gameObject;
        }

        if (weapon)
        {
            weaponVisual =
                weapon.GetComponent<WeaponVisualDirection>();
        }

        if (!unarmed && bodyAnimator)
        {
            unarmed = bodyAnimator.runtimeAnimatorController;
        }

        // Ưu tiên WD đã gán trước đó trên Weapon.
        if (weaponVisual)
        {
            selectedWeapon = weaponVisual.EquippedWeapon;
        }
    }

    private void Start()
    {
        if (!selectedWeapon)
            selectedWeapon = GetFirstAssignedSlot();

        SetEquipped(startEquipped, true);
    }

    private void Update()
    {
        Keyboard keyboard = Keyboard.current;

        if (keyboard == null)
            return;

        // F6: cất / lấy lại vũ khí.
        if (enableDebugToggleKey &&
            keyboard.f6Key.wasPressedThisFrame)
        {
            ToggleEquipment();
        }

        if (!enableWeaponHotkeys)
            return;

        // Phím 1-4, hỗ trợ cả Numpad.
        if (keyboard.digit1Key.wasPressedThisFrame ||
            keyboard.numpad1Key.wasPressedThisFrame)
        {
            EquipSlot(1);
        }
        else if (keyboard.digit2Key.wasPressedThisFrame ||
                 keyboard.numpad2Key.wasPressedThisFrame)
        {
            EquipSlot(2);
        }
        else if (keyboard.digit3Key.wasPressedThisFrame ||
                 keyboard.numpad3Key.wasPressedThisFrame)
        {
            EquipSlot(3);
        }
        else if (keyboard.digit4Key.wasPressedThisFrame ||
                 keyboard.numpad4Key.wasPressedThisFrame)
        {
            EquipSlot(4);
        }
    }

    public void EquipSlot(int slot)
    {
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

        selectedWeapon = data;

        // Tự động trang bị khi chọn phím 1-4.
        SetEquipped(true, true);
    }

    [ContextMenu("Equip")]
    public void Equip()
    {
        if (!selectedWeapon)
            selectedWeapon = GetFirstAssignedSlot();

        SetEquipped(true, true);
    }

    [ContextMenu("Unequip")]
    public void Unequip()
    {
        SetEquipped(false, true);
    }

    [ContextMenu("Toggle Equipment")]
    public void ToggleEquipment()
    {
        SetEquipped(!IsEquipped, true);
    }

    private void SetEquipped(bool equipped, bool force)
    {
        if (!force && IsEquipped == equipped)
            return;

        IsEquipped = equipped;

        // Đổi WD trong WeaponVisualDirection.
        if (equipped &&
            weaponVisual &&
            selectedWeapon)
        {
            weaponVisual.EquipWeapon(selectedWeapon);
        }

        RuntimeAnimatorController controller =
            equipped ? armed : unarmed;

        SwitchController(controller);

        // Tắt Weapon khi tay không.
        if (weapon && weapon.activeSelf != equipped)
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

    private WeaponData GetFirstAssignedSlot()
    {
        if (slot1AK)
            return slot1AK;

        if (slot2Pistol)
            return slot2Pistol;

        if (slot3Shotgun)
            return slot3Shotgun;

        return slot4Bat;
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

        // Giữ thời điểm animation nếu state cũ
        // cũng tồn tại trong controller mới.
        if (canRestore &&
            previousStateHash != 0 &&
            bodyAnimator.HasState(0, previousStateHash))
        {
            bodyAnimator.Play(
                previousStateHash,
                0,
                normalizedTime
            );
        }
    }
}
