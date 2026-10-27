
using UnityEngine;

[DefaultExecutionOrder(1000)]
public class WeaponVisualDirection : MonoBehaviour
{
    [Header("References")]
    [SerializeField]
    private ZimboPlayerMovement playerMovement;

    [SerializeField]
    private Animator bodyAnimator;

    [SerializeField]
    private SpriteRenderer bodyRenderer;

    [SerializeField]
    private SpriteRenderer weaponRenderer;

    [Header("Equipped Weapon")]
    [SerializeField]
    private WeaponData equippedWeapon;

    [Header("Rotation")]
    [SerializeField]
    private bool invertWeaponYaw = false;

    [Header("Debug")]
    [SerializeField]
    private bool showAimGizmos = true;

    [SerializeField]
    private bool logAimErrors = false;

    public WeaponData EquippedWeapon => equippedWeapon;

    public float CurrentWeaponYaw { get; private set; }

    public float CurrentBarrelAimError { get; private set; }

    private void Awake()
    {
        if (!playerMovement)
        {
            playerMovement =
                GetComponentInParent<ZimboPlayerMovement>();
        }

        if (!bodyAnimator && playerMovement)
        {
            bodyAnimator = playerMovement.BodyAnimator;
        }

        if (!bodyRenderer && bodyAnimator)
        {
            bodyRenderer =
                bodyAnimator.GetComponent<SpriteRenderer>();
        }

        if (!weaponRenderer)
        {
            weaponRenderer =
                GetComponent<SpriteRenderer>();
        }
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

        // Chi co Player quyet dinh huong sprite.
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
        UpdateWeaponTransform(direction);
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

    private void UpdateWeaponTransform(string direction)
    {
        Vector3 position;
        float rotationX;

        switch (direction)
        {
            case "Up":
                position = new Vector3(
                    0f, 0.4f, 0.7f
                );
                rotationX = -75f;
                break;

            case "Left":
                position = new Vector3(
                    -0.3f, 0.4f, -0.3f
                );
                rotationX = 75f;
                break;

            case "Right":
                position = new Vector3(
                    0.3f, 0.4f, -0.3f
                );
                rotationX = 75f;
                break;

            default:
                position = new Vector3(
                    0f, 0.4f, -0.7f
                );
                rotationX = 75f;
                break;
        }

        // Giu toan bo Position da can trong WD.
        if (equippedWeapon.useCustomWeaponPositions)
        {
            position =
                equippedWeapon.GetWeaponPosition(direction);
        }

        // Giu Rotation X rieng tung huong va vu khi.
        if (equippedWeapon.useCustomWeaponRotationX)
        {
            rotationX =
                equippedWeapon.GetWeaponRotationX(direction);
        }

        transform.localPosition = position;

        // Truc nong theo anh sprite.
        Vector3 barrelAxis =
            GetBarrelAxis(direction);

        // Rotation goc cua tung sprite.
        // Neu Rotation X am, Up/Down can dao Y 180.
        float baseRotationY = 0f;

        bool frontBack =
            direction == "Up" || direction == "Down";

        if (frontBack && rotationX < 0f)
        {
            baseRotationY = 180f;
        }

        Quaternion baseLocalRotation =
            Quaternion.Euler(
                rotationX,
                baseRotationY,
                0f
            );

        Vector3 aimWorld =
            playerMovement.AimDirectionWorldXZ;

        aimWorld.y = 0f;

        if (aimWorld.sqrMagnitude < 0.000001f)
        {
            CurrentWeaponYaw = 0f;
            CurrentBarrelAimError = -1f;

            transform.localRotation = baseLocalRotation;
            return;
        }

        aimWorld.Normalize();

        // Rotation thuc te cua Visual sau khi Body
        // da chuyen goc +30 -> -30 trong LateUpdate.
        Quaternion parentRotation =
            transform.parent
                ? transform.parent.rotation
                : Quaternion.identity;

        Quaternion baseWorldRotation =
            parentRotation * baseLocalRotation;

        Vector3 barrelWorldBeforeAim =
            baseWorldRotation * barrelAxis;

        barrelWorldBeforeAim.y = 0f;

        if (barrelWorldBeforeAim.sqrMagnitude < 0.000001f)
        {
            CurrentWeaponYaw = 0f;
            CurrentBarrelAimError = -1f;

            transform.localRotation = baseLocalRotation;

            if (logAimErrors &&
                Time.frameCount % 60 == 0)
            {
                Debug.LogWarning(
                    "[Zimbo Weapon] Invalid barrel XZ axis. " +
                    "Check Rotation X for " + direction,
                    this
                );
            }

            return;
        }

        barrelWorldBeforeAim.Normalize();

        // Tinh goc trong WORLD de huong nong
        // khop voi huong ngam cua chuot.
        //
        // Phan bu tu dong tinh ca rotation Body,
        // rotation cha va rotation cua sprite moi.
        CurrentWeaponYaw = Vector3.SignedAngle(
            barrelWorldBeforeAim,
            aimWorld,
            Vector3.up
        );

        if (invertWeaponYaw)
            CurrentWeaponYaw = -CurrentWeaponYaw;

        Quaternion correctedWorldRotation =
            Quaternion.AngleAxis(
                CurrentWeaponYaw,
                Vector3.up
            ) * baseWorldRotation;

        // World rotation giup huong nong khong
        // bi lech khi local rotation Body nhay goc.
        transform.rotation = correctedWorldRotation;

        Vector3 actualBarrel =
            GetWorldBarrelDirection(direction);

        if (actualBarrel.sqrMagnitude < 0.000001f)
        {
            CurrentBarrelAimError = -1f;
            return;
        }

        CurrentBarrelAimError =
            Vector3.Angle(actualBarrel, aimWorld);

        if (logAimErrors &&
            CurrentBarrelAimError > 2f &&
            Time.frameCount % 30 == 0)
        {
            Debug.LogWarning(
                "[Zimbo Weapon] " +
                "Direction=" + direction +
                " | BarrelAimError=" +
                CurrentBarrelAimError.ToString("F2"),
                this
            );
        }
    }

    private static Vector3 GetBarrelAxis(
        string direction)
    {
        switch (direction)
        {
            case "Up":
                return Vector3.up;

            case "Down":
                return Vector3.down;

            case "Left":
                return Vector3.left;

            case "Right":
                return Vector3.right;

            default:
                return Vector3.down;
        }
    }

    private Vector3 GetWorldBarrelDirection(
        string direction)
    {
        Vector3 worldAxis =
            transform.TransformDirection(
                GetBarrelAxis(direction)
            );

        worldAxis.y = 0f;

        if (worldAxis.sqrMagnitude < 0.000001f)
            return Vector3.zero;

        return worldAxis.normalized;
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

    private void OnDrawGizmosSelected()
    {
        if (!showAimGizmos ||
            !Application.isPlaying ||
            !playerMovement)
            return;

        Vector3 origin =
            transform.position + Vector3.up * 0.15f;

        Vector3 aim =
            playerMovement.AimDirectionWorldXZ;

        aim.y = 0f;

        if (aim.sqrMagnitude > 0.000001f)
        {
            Gizmos.color = Color.green;

            Gizmos.DrawRay(
                origin,
                aim.normalized * 2f
            );
        }

        Vector3 barrel =
            GetWorldBarrelDirection(
                playerMovement.FacingDirection
            );

        if (barrel.sqrMagnitude > 0.000001f)
        {
            Gizmos.color = Color.yellow;

            Gizmos.DrawRay(
                origin,
                barrel * 2f
            );
        }
    }

    public void EquipWeapon(WeaponData weapon)
    {
        equippedWeapon = weapon;
    }

    public void UnequipWeapon()
    {
        equippedWeapon = null;

        CurrentWeaponYaw = 0f;
        CurrentBarrelAimError = 0f;

        if (weaponRenderer)
        {
            weaponRenderer.enabled = false;
        }
    }
}
