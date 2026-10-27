
using UnityEngine;
using UnityEngine.InputSystem;

[DefaultExecutionOrder(1000)]
public class WeaponVisualDirection : MonoBehaviour
{
    [Header("1. References")]

    [SerializeField]
    private ZimboPlayerMovement playerMovement;

    [SerializeField]
    private Animator bodyAnimator;

    [SerializeField]
    private SpriteRenderer bodyRenderer;

    [SerializeField]
    private SpriteRenderer weaponRenderer;

    [Header("2. Equipped Weapon")]

    [Tooltip("WD cua vu khi hien tai.")]
    [SerializeField]
    private WeaponData equippedWeapon;

    [Header("3. Weapon Rotation")]

    [Tooltip(
        "Dao chieu xoay sung khi ngam.\n" +
        "Chi bat neu nong sung quay nguoc huong chuot."
    )]
    [SerializeField]
    private bool invertWeaponYaw = false;

    [Header("4. MuzzlePoint")]

    [Tooltip(
        "Transform danh dau dau nong.\n" +
        "Phai la object con cua Weapon.\n" +
        "Neu de trong, he thong tu tim hoac tao MuzzlePoint."
    )]
    [SerializeField]
    private Transform muzzlePoint;

    [Tooltip(
        "Database luu MuzzlePoint theo tung WD va huong.\n" +
        "De trong de tu tim ZimboWeaponMuzzles trong Resources."
    )]
    [SerializeField]
    private WeaponMuzzleDatabase muzzleDatabase;

    [Header("5. Debug")]

    [Tooltip(
        "Hien thi tia ngam mau xanh, huong nong mau vang " +
        "va vi tri MuzzlePoint mau do trong Scene View."
    )]
    [SerializeField]
    private bool showAimGizmos = true;

    [Tooltip("Ghi canh bao neu huong nong sai lech qua 2 do.")]
    [SerializeField]
    private bool logAimErrors = false;

    public WeaponData EquippedWeapon => equippedWeapon;

    public Transform MuzzlePoint => muzzlePoint;

    public Vector3 MuzzleWorldPosition =>
        muzzlePoint ? muzzlePoint.position : transform.position;

    public float CurrentWeaponYaw { get; private set; }

    public float CurrentBarrelAimError { get; private set; }

    public bool IsPoseEditing => poseEditing;

    public string PoseEditingDirection => poseEditingDirection;

    public Vector3 PoseEditingPosition => poseEditingPosition;

    public float PoseEditingRotationX => poseEditingRotationX;

    public Vector3 PoseEditingMuzzlePosition =>
        poseEditingMuzzlePosition;

    public string CurrentFacingDirection =>
        playerMovement
            ? playerMovement.FacingDirection
            : "None";

    public bool SupportsMuzzlePoint =>
        equippedWeapon &&
        equippedWeapon.weaponType != WeaponType.Melee;

    private bool poseEditing;
    private string poseEditingDirection;
    private WeaponData poseEditingWeapon;

    private Vector3 poseEditingPosition;
    private float poseEditingRotationX;
    private Vector3 poseEditingMuzzlePosition;

    private bool playerWasEnabled;
    private bool pendingF7Toggle;
    private bool databaseSearched;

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
            weaponRenderer = GetComponent<SpriteRenderer>();
        }

        LoadMuzzleDatabase();
        EnsureMuzzlePoint();
    }

    private void Update()
    {
#if UNITY_EDITOR
        if (Application.isPlaying &&
            Keyboard.current != null &&
            Keyboard.current.f7Key.wasPressedThisFrame)
        {
            pendingF7Toggle = true;
        }
#endif
    }

    private void LateUpdate()
    {
        if (pendingF7Toggle)
        {
            pendingF7Toggle = false;

            if (poseEditing)
                EndPoseEditing();
            else
                BeginPoseEditing();
        }

        if (!playerMovement || !weaponRenderer)
            return;

        // Neu doi WD giua luc can chinh,
        // dung preview cu de tranh luu nham.
        if (poseEditing && poseEditingWeapon != equippedWeapon)
        {
            EndPoseEditing();
        }

        if (!equippedWeapon || !equippedWeapon.visualData)
        {
            weaponRenderer.enabled = false;

            if (muzzlePoint)
                muzzlePoint.gameObject.SetActive(false);

            return;
        }

        string direction = poseEditing
            ? poseEditingDirection
            : playerMovement.FacingDirection;

        WeaponDirectionVisual data =
            equippedWeapon.visualData.GetDirection(direction);

        if (data == null)
        {
            weaponRenderer.enabled = false;

            if (muzzlePoint)
                muzzlePoint.gameObject.SetActive(false);

            return;
        }

        weaponRenderer.enabled = true;

        UpdateSprite(data);
        UpdateWeaponTransform(direction);
        UpdateSorting(direction);
        UpdateMuzzlePoint(direction);
    }

    private void UpdateSprite(WeaponDirectionVisual data)
    {
        Sprite[] frames = data.idleRun;

        if (frames == null || frames.Length == 0)
        {
            weaponRenderer.sprite = null;
            return;
        }

        int index = 0;

        if (bodyAnimator && bodyAnimator.isActiveAndEnabled)
        {
            AnimatorStateInfo state =
                bodyAnimator.GetCurrentAnimatorStateInfo(0);

            float progress =
                Mathf.Repeat(state.normalizedTime, 1f);

            index = Mathf.Clamp(
                Mathf.FloorToInt(progress * frames.Length),
                0,
                frames.Length - 1
            );
        }

        weaponRenderer.sprite = frames[index];
    }

    private void GetDefaultPose(
        string direction,
        out Vector3 position,
        out float rotationX)
    {
        switch (direction)
        {
            case "Up":
                position = new Vector3(0f, 0.4f, 0.7f);
                rotationX = -75f;
                break;

            case "Left":
                position = new Vector3(-0.3f, 0.4f, -0.3f);
                rotationX = 75f;
                break;

            case "Right":
                position = new Vector3(0.3f, 0.4f, -0.3f);
                rotationX = 75f;
                break;

            default:
                position = new Vector3(0f, 0.4f, -0.7f);
                rotationX = 75f;
                break;
        }

        if (!equippedWeapon)
            return;

        if (equippedWeapon.useCustomWeaponPositions)
        {
            position =
                equippedWeapon.GetWeaponPosition(direction);
        }

        if (equippedWeapon.useCustomWeaponRotationX)
        {
            rotationX =
                equippedWeapon.GetWeaponRotationX(direction);
        }
    }

    private void UpdateWeaponTransform(string direction)
    {
        GetDefaultPose(
            direction,
            out Vector3 position,
            out float rotationX
        );

        if (poseEditing)
        {
            position = poseEditingPosition;
            rotationX = poseEditingRotationX;
        }

        transform.localPosition = position;

        Vector3 barrelAxis =
            GetBarrelAxis(direction);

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

        Quaternion parentRotation =
            transform.parent
                ? transform.parent.rotation
                : Quaternion.identity;

        Quaternion baseWorldRotation =
            parentRotation * baseLocalRotation;

        Vector3 barrelWorld =
            baseWorldRotation * barrelAxis;

        barrelWorld.y = 0f;

        if (barrelWorld.sqrMagnitude < 0.000001f)
        {
            CurrentWeaponYaw = 0f;
            CurrentBarrelAimError = -1f;

            transform.localRotation = baseLocalRotation;
            return;
        }

        barrelWorld.Normalize();

        CurrentWeaponYaw = Vector3.SignedAngle(
            barrelWorld,
            aimWorld,
            Vector3.up
        );

        if (invertWeaponYaw)
            CurrentWeaponYaw = -CurrentWeaponYaw;

        transform.rotation =
            Quaternion.AngleAxis(
                CurrentWeaponYaw,
                Vector3.up
            ) * baseWorldRotation;

        Vector3 actualBarrel =
            GetWorldBarrelDirection(direction);

        CurrentBarrelAimError =
            actualBarrel.sqrMagnitude > 0.000001f
                ? Vector3.Angle(actualBarrel, aimWorld)
                : -1f;

        if (logAimErrors &&
            CurrentBarrelAimError > 2f &&
            Time.frameCount % 30 == 0)
        {
            Debug.LogWarning(
                "[Zimbo Weapon] Aim error: " +
                CurrentBarrelAimError.ToString("F2") +
                " | Direction: " + direction,
                this
            );
        }
    }

    private static Vector3 GetBarrelAxis(string direction)
    {
        switch (direction)
        {
            case "Up": return Vector3.up;
            case "Down": return Vector3.down;
            case "Left": return Vector3.left;
            case "Right": return Vector3.right;
            default: return Vector3.down;
        }
    }

    private Vector3 GetWorldBarrelDirection(string direction)
    {
        Vector3 result =
            transform.TransformDirection(
                GetBarrelAxis(direction)
            );

        result.y = 0f;

        return result.sqrMagnitude > 0.000001f
            ? result.normalized
            : Vector3.zero;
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

    // ========================================
    // MUZZLE POINT
    // ========================================

    private void LoadMuzzleDatabase()
    {
        if (muzzleDatabase || databaseSearched)
            return;

        databaseSearched = true;

        muzzleDatabase =
            Resources.Load<WeaponMuzzleDatabase>(
                "ZimboWeaponMuzzles"
            );
    }

    private void EnsureMuzzlePoint()
    {
        if (muzzlePoint)
            return;

        Transform existing =
            transform.Find("MuzzlePoint");

        if (existing)
        {
            muzzlePoint = existing;
            return;
        }

        GameObject point =
            new GameObject("MuzzlePoint");

        muzzlePoint = point.transform;

        muzzlePoint.SetParent(transform, false);

        muzzlePoint.localPosition = Vector3.zero;
        muzzlePoint.localRotation = Quaternion.identity;
        muzzlePoint.localScale = Vector3.one;
    }

    private Vector3 GetSavedMuzzlePosition(string direction)
    {
        LoadMuzzleDatabase();

        if (muzzleDatabase &&
            muzzleDatabase.TryGetPosition(
                equippedWeapon,
                direction,
                out Vector3 position
            ))
        {
            return position;
        }

        return Vector3.zero;
    }

    private void UpdateMuzzlePoint(string direction)
    {
        EnsureMuzzlePoint();

        if (!muzzlePoint)
            return;

        bool active = SupportsMuzzlePoint;

        if (muzzlePoint.gameObject.activeSelf != active)
        {
            muzzlePoint.gameObject.SetActive(active);
        }

        if (!active)
            return;

        Vector3 position = poseEditing
            ? poseEditingMuzzlePosition
            : GetSavedMuzzlePosition(direction);

        muzzlePoint.localPosition = position;
        muzzlePoint.localRotation = Quaternion.identity;
    }

    public void SetMuzzleDatabase(WeaponMuzzleDatabase database)
    {
        muzzleDatabase = database;
        databaseSearched = true;

        if (Application.isPlaying && !poseEditing &&
            playerMovement && SupportsMuzzlePoint)
        {
            UpdateMuzzlePoint(playerMovement.FacingDirection);
        }
    }

    // ========================================
    // F7 - CAN CHINH TRONG PLAY MODE
    // ========================================

    public bool BeginPoseEditing()
    {
        if (!Application.isPlaying ||
            !playerMovement ||
            !equippedWeapon)
        {
            return false;
        }

        if (poseEditing)
            return true;

        poseEditingDirection =
            playerMovement.FacingDirection;

        poseEditingWeapon = equippedWeapon;

        GetDefaultPose(
            poseEditingDirection,
            out poseEditingPosition,
            out poseEditingRotationX
        );

        poseEditingMuzzlePosition =
            GetSavedMuzzlePosition(poseEditingDirection);

        playerWasEnabled = playerMovement.enabled;
        playerMovement.enabled = false;

        poseEditing = true;

        Debug.Log(
            "[Zimbo Pose] Dang can: " +
            equippedWeapon.name + " / " +
            poseEditingDirection,
            this
        );

        return true;
    }

    public void SetPoseEditingValues(
        Vector3 position,
        float rotationX)
    {
        if (!poseEditing)
            return;

        poseEditingPosition = position;
        poseEditingRotationX = rotationX;
    }

    public void SetPoseEditingMuzzlePosition(Vector3 position)
    {
        if (!poseEditing)
            return;

        poseEditingMuzzlePosition = position;

        // Cap nhat ngay vi tri dau nong,
        // khong can doi frame tiep theo.
        EnsureMuzzlePoint();

        if (muzzlePoint)
            muzzlePoint.localPosition = position;
    }

    public void ReloadPoseEditingFromData()
    {
        if (!poseEditing || !equippedWeapon)
            return;

        GetDefaultPose(
            poseEditingDirection,
            out poseEditingPosition,
            out poseEditingRotationX
        );

        SetPoseEditingMuzzlePosition(
            GetSavedMuzzlePosition(poseEditingDirection)
        );
    }

    public void EndPoseEditing()
    {
        if (!poseEditing)
            return;

        poseEditing = false;
        poseEditingWeapon = null;

        if (playerMovement)
            playerMovement.enabled = playerWasEnabled;
    }

    private void OnDisable()
    {
        EndPoseEditing();
    }

    // ========================================
    // DEBUG GIZMOS
    // ========================================

    private void OnDrawGizmosSelected()
    {
        if (!showAimGizmos ||
            !Application.isPlaying ||
            !playerMovement)
        {
            return;
        }

        string direction = poseEditing
            ? poseEditingDirection
            : playerMovement.FacingDirection;

        Vector3 origin =
            transform.position + Vector3.up * 0.15f;

        Vector3 aim =
            playerMovement.AimDirectionWorldXZ;

        aim.y = 0f;

        if (aim.sqrMagnitude > 0.000001f)
        {
            Gizmos.color = Color.green;
            Gizmos.DrawRay(origin, aim.normalized * 2f);
        }

        Vector3 barrel =
            GetWorldBarrelDirection(direction);

        if (barrel.sqrMagnitude > 0.000001f)
        {
            Gizmos.color = Color.yellow;
            Gizmos.DrawRay(origin, barrel * 2f);
        }

        if (muzzlePoint && SupportsMuzzlePoint)
        {
            Gizmos.color = Color.red;

            Gizmos.DrawWireSphere(
                muzzlePoint.position,
                0.07f
            );

            if (barrel.sqrMagnitude > 0.000001f)
            {
                Gizmos.DrawRay(
                    muzzlePoint.position,
                    barrel * 0.45f
                );
            }
        }
    }

    // ========================================
    // EQUIPMENT
    // ========================================

    public void EquipWeapon(WeaponData weapon)
    {
        EndPoseEditing();
        equippedWeapon = weapon;
    }

    public void UnequipWeapon()
    {
        EndPoseEditing();
        equippedWeapon = null;

        CurrentWeaponYaw = 0f;
        CurrentBarrelAimError = 0f;

        if (weaponRenderer)
            weaponRenderer.enabled = false;

        if (muzzlePoint)
            muzzlePoint.gameObject.SetActive(false);
    }
}
