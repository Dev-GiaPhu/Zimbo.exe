
using UnityEngine;
using UnityEngine.InputSystem;

public class PlayerEquipmentVisual : MonoBehaviour
{
    [Header("References")]

    [Tooltip("Animator cua Body, thuong nam tai Player/Visual/Body.")]
    [SerializeField] private Animator bodyAnimator;

    [Tooltip(
        "GameObject Weapon trong Player/Visual. " +
        "Khi khong mang trang bi, object nay duoc tat."
    )]
    [SerializeField] private GameObject weapon;

    [Tooltip("Animator Controller cho Body khi khong cam vu khi.")]
    [SerializeField] private RuntimeAnimatorController unarmed;

    [Tooltip(
        "Animator Override Controller cho Body khi cam vu khi. " +
        "Thuong la AOC_Player_Armed."
    )]
    [SerializeField] private AnimatorOverrideController armed;

    [Header("Trang bi khi bat dau")]

    [Tooltip(
        "BAT: Player cam vu khi ngay khi nhan Play.\n" +
        "TAT: Player bat dau voi hai tay khong.\n\n" +
        "Dung de debug vi tri va goc xoay cua sung."
    )]
    [SerializeField] private bool startEquipped = true;

    [Header("Debug trong Play Mode")]

    [Tooltip(
        "Cho phep nhan F6 de bat/tat trang bi khi dang Play.\n" +
        "Khong thay doi du lieu WD hay WV."
    )]
    [SerializeField] private bool enableDebugToggleKey = true;

    public bool IsEquipped { get; private set; }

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
            Transform weaponTransform =
                transform.Find("Visual/Weapon");

            if (weaponTransform)
                weapon = weaponTransform.gameObject;
        }

        // Neu Unarmed chua duoc gan, dung controller
        // dang co tren Body lam mac dinh.
        if (!unarmed && bodyAnimator)
        {
            unarmed = bodyAnimator.runtimeAnimatorController;
        }
    }

    private void Start()
    {
        SetEquipped(startEquipped, true);
    }

    private void Update()
    {
        if (!enableDebugToggleKey || Keyboard.current == null)
            return;

        if (Keyboard.current.f6Key.wasPressedThisFrame)
        {
            ToggleEquipment();
        }
    }

    [ContextMenu("Equip")]
    public void Equip()
    {
        SetEquipped(true, false);
    }

    [ContextMenu("Unequip")]
    public void Unequip()
    {
        SetEquipped(false, false);
    }

    [ContextMenu("Toggle Equipment")]
    public void ToggleEquipment()
    {
        SetEquipped(!IsEquipped, false);
    }

    private void SetEquipped(bool equipped, bool force)
    {
        if (!force && IsEquipped == equipped)
            return;

        IsEquipped = equipped;

        RuntimeAnimatorController controller = equipped
            ? armed
            : unarmed;

        SwitchController(controller);

        if (weapon)
        {
            weapon.SetActive(equipped);
        }
    }

    private void SwitchController(
        RuntimeAnimatorController targetController)
    {
        if (!bodyAnimator || !targetController)
            return;

        if (bodyAnimator.runtimeAnimatorController ==
            targetController)
            return;

        bool canRestoreState =
            bodyAnimator.isActiveAndEnabled &&
            bodyAnimator.layerCount > 0;

        int previousStateHash = 0;
        float previousNormalizedTime = 0f;

        if (canRestoreState)
        {
            AnimatorStateInfo previousState =
                bodyAnimator.GetCurrentAnimatorStateInfo(0);

            previousStateHash = previousState.fullPathHash;

            previousNormalizedTime =
                Mathf.Repeat(previousState.normalizedTime, 1f);
        }

        bodyAnimator.runtimeAnimatorController =
            targetController;

        // Giu lai state va thoi diem animation
        // neu state do cung ton tai trong controller moi.
        if (canRestoreState &&
            previousStateHash != 0 &&
            bodyAnimator.HasState(0, previousStateHash))
        {
            bodyAnimator.Play(
                previousStateHash,
                0,
                previousNormalizedTime
            );
        }
    }
}
