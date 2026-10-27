
using UnityEngine;

public class WeaponVisualDirection : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private ZimboPlayerMovement playerMovement;
    [SerializeField] private Animator bodyAnimator;
    [SerializeField] private SpriteRenderer bodyRenderer;
    [SerializeField] private SpriteRenderer weaponRenderer;

    [Header("Equipped Weapon")]
    [SerializeField] private WeaponData equippedWeapon;

    [Header("Rotation")]
    [SerializeField] private bool invertWeaponYaw = false;

    public WeaponData EquippedWeapon => equippedWeapon;

    public float CurrentWeaponYaw { get; private set; }

    private void Awake()
    {
        if (!playerMovement)
            playerMovement =
                GetComponentInParent<ZimboPlayerMovement>();

        if (!bodyAnimator && playerMovement)
            bodyAnimator = playerMovement.BodyAnimator;

        if (!bodyRenderer && bodyAnimator)
            bodyRenderer =
                bodyAnimator.GetComponent<SpriteRenderer>();

        if (!weaponRenderer)
            weaponRenderer = GetComponent<SpriteRenderer>();
    }

    private void LateUpdate()
    {
        if (!playerMovement || !weaponRenderer)
            return;

        if (!equippedWeapon || !equippedWeapon.visualData)
        {
            weaponRenderer.enabled = false;
            return;
        }

        string direction = playerMovement.FacingDirection;

        WeaponDirectionVisual directionData =
            equippedWeapon.visualData.GetDirection(direction);

        if (directionData == null)
        {
            weaponRenderer.enabled = false;
            return;
        }

        weaponRenderer.enabled = true;

        UpdateSprite(directionData);
        UpdateTransform(direction);
        UpdateSorting(direction);
    }

    private void UpdateSprite(
        WeaponDirectionVisual directionData)
    {
        Sprite[] frames = directionData.idleRun;

        if (frames == null || frames.Length == 0)
        {
            weaponRenderer.sprite = null;
            return;
        }

        int frameIndex = 0;

        if (bodyAnimator && bodyAnimator.isActiveAndEnabled)
        {
            AnimatorStateInfo state =
                bodyAnimator.GetCurrentAnimatorStateInfo(0);

            float progress = Mathf.Repeat(
                state.normalizedTime,
                1f
            );

            frameIndex = Mathf.Clamp(
                Mathf.FloorToInt(progress * frames.Length),
                0,
                frames.Length - 1
            );
        }

        weaponRenderer.sprite = frames[frameIndex];
    }

    private void UpdateTransform(string direction)
    {
        Vector3 position;
        float rotationX;
        float rotationY;

        switch (direction)
        {
            case "Up":
                position = new Vector3(0f, 0.4f, 0.7f);
                rotationX = -75f;
                rotationY = 180f;
                break;

            case "Left":
                position = new Vector3(-0.3f, 0.4f, -0.3f);
                rotationX = 75f;
                rotationY = 0f;
                break;

            case "Right":
                position = new Vector3(0.3f, 0.4f, -0.3f);
                rotationX = 75f;
                rotationY = 0f;
                break;

            default:
                position = new Vector3(0f, 0.4f, -0.7f);
                rotationX = 75f;
                rotationY = 0f;
                break;
        }

        // Position rieng cho tung vu khi va tung huong.
        if (equippedWeapon.useCustomWeaponPositions)
        {
            position =
                equippedWeapon.GetWeaponPosition(direction);
        }

        // Rotation X rieng cho tung vu khi va tung huong.
        if (equippedWeapon.useCustomWeaponRotationX)
        {
            rotationX =
                equippedWeapon.GetWeaponRotationX(direction);
        }

        // Giu co che xoay theo chuot.
        // Xoay tuc thi, khong smooth.
        CurrentWeaponYaw = Mathf.DeltaAngle(
            playerMovement.CurrentVisualYaw,
            playerMovement.DesiredYawRelativeToSprite
        );

        if (invertWeaponYaw)
            CurrentWeaponYaw = -CurrentWeaponYaw;

        transform.localPosition = position;

        Quaternion baseRotation =
            Quaternion.Euler(rotationX, rotationY, 0f);

        transform.localRotation =
            Quaternion.Euler(0f, CurrentWeaponYaw, 0f)
            * baseRotation;
    }

    private void UpdateSorting(string direction)
    {
        if (!bodyRenderer)
            return;

        weaponRenderer.sortingLayerID =
            bodyRenderer.sortingLayerID;

        weaponRenderer.sortingOrder =
            bodyRenderer.sortingOrder +
            (direction == "Up" ? -1 : 1);
    }

    public void EquipWeapon(WeaponData weapon)
    {
        equippedWeapon = weapon;
    }

    public void UnequipWeapon()
    {
        equippedWeapon = null;

        if (weaponRenderer)
            weaponRenderer.enabled = false;
    }
}
