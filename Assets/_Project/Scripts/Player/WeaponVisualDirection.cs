
using UnityEngine;

public class WeaponVisualDirection : MonoBehaviour
{
    [Header("References")]
    public ZimboPlayerMovement playerMovement;
    public Animator bodyAnimator;
    public SpriteRenderer bodyRenderer;
    public SpriteRenderer weaponRenderer;

    [Header("Weapon Sprites - 6 Frames")]
    public Sprite[] down = new Sprite[6];
    public Sprite[] up = new Sprite[6];
    public Sprite[] left = new Sprite[6];
    public Sprite[] right = new Sprite[6];

    [Header("Weapon Aiming")]
    [Range(0f, 30f)]
    public float maxWeaponYaw = 10f;

    public bool invertWeaponYaw = false;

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
            weaponRenderer =
                GetComponent<SpriteRenderer>();
    }

    private void LateUpdate()
    {
        if (!playerMovement || !weaponRenderer)
            return;

        string direction = playerMovement.FacingDirection;

        Sprite[] sprites;
        Vector3 presetPosition;
        Quaternion presetRotation;

        // =========================================
        // 1. DIRECTION PRESETS
        // =========================================

        switch (direction)
        {
            case "Up":
                sprites = up;

                presetPosition =
                    new Vector3(0f, 0.4f, 0.7f);

                presetRotation =
                    Quaternion.Euler(-75f, 180f, 0f);

                break;

            case "Left":
                sprites = left;

                presetPosition =
                    new Vector3(-0.3f, 0.4f, -0.3f);

                presetRotation =
                    Quaternion.Euler(75f, 0f, 0f);

                break;

            case "Right":
                sprites = right;

                presetPosition =
                    new Vector3(0.3f, 0.4f, -0.3f);

                presetRotation =
                    Quaternion.Euler(75f, 0f, 0f);

                break;

            default:
                sprites = down;

                presetPosition =
                    new Vector3(0f, 0.4f, -0.7f);

                presetRotation =
                    Quaternion.Euler(75f, 0f, 0f);

                break;
        }

        // =========================================
        // 2. WEAPON ANIMATION
        // =========================================

        if (bodyAnimator &&
            sprites != null &&
            sprites.Length > 0)
        {
            AnimatorStateInfo state =
                bodyAnimator.IsInTransition(0)
                    ? bodyAnimator.GetNextAnimatorStateInfo(0)
                    : bodyAnimator.GetCurrentAnimatorStateInfo(0);

            float progress = Mathf.Repeat(
                state.normalizedTime,
                1f
            );

            int frame = Mathf.Clamp(
                Mathf.FloorToInt(
                    progress * sprites.Length
                ),
                0,
                sprites.Length - 1
            );

            if (sprites[frame] != null)
                weaponRenderer.sprite = sprites[frame];
        }

        // =========================================
        // 3. CALCULATE EXTRA WEAPON YAW
        // =========================================

        // Góc ngắm thật so với Sprite hiện tại.
        float desiredYaw =
            playerMovement.DesiredYawRelativeToSprite;

        // Góc Body đã xoay thực tế.
        float bodyYaw =
            playerMovement.CurrentVisualYaw;

        // Phần góc Body chưa xoay đến.
        float remainingYaw = Mathf.DeltaAngle(
            bodyYaw,
            desiredYaw
        );

        // Giới hạn phần bù của súng.
        CurrentWeaponYaw = Mathf.Clamp(
            remainingYaw,
            -maxWeaponYaw,
            maxWeaponYaw
        );

        if (invertWeaponYaw)
            CurrentWeaponYaw *= -1f;

        // =========================================
        // 4. APPLY WEAPON TRANSFORM
        // =========================================

        transform.localPosition = presetPosition;

        // Xoay thêm quanh trục Y của Visual,
        // giữ nguyên góc nghiêng đã căn của súng.
        transform.localRotation =
            Quaternion.Euler(
                0f,
                CurrentWeaponYaw,
                0f
            ) * presetRotation;

        // =========================================
        // 5. SORTING
        // =========================================

        if (bodyRenderer)
        {
            weaponRenderer.sortingLayerID =
                bodyRenderer.sortingLayerID;

            weaponRenderer.sortingOrder =
                bodyRenderer.sortingOrder +
                (direction == "Up" ? -1 : 1);
        }
    }
}
