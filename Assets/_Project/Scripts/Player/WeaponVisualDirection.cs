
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

    [Header("2. Weapon")]

    [Tooltip(
        "WeaponData hiện tại. Có thể đổi nhanh bằng " +
        "phím 1-4 trong PlayerEquipmentVisual."
    )]
    [SerializeField]
    private WeaponData equippedWeapon;

    [Header("3. Ngắm súng")]

    [Tooltip(
        "Đảo chiều xoay nếu nòng súng quay ngược chuột."
    )]
    [SerializeField]
    private bool invertWeaponYaw = false;

    [Header("4. Animation tấn công")]

    [Tooltip(
        "BẬT: Chuột trái phát Shoot cho súng " +
        "hoặc Attack cho Bat.\n\n" +
        "AK: giữ chuột để bắn liên tục.\n" +
        "Pistol/Shotgun/Bat: mỗi lần nhấn một lượt.\n\n" +
        "Chưa tạo đạn hoặc sát thương."
    )]
    [SerializeField]
    private bool playShootOnLeftClick = true;

    [Tooltip(
        "In Console khi bắt đầu lượt tấn công " +
        "hoặc khi thiếu sprite Shoot/Attack."
    )]
    [SerializeField]
    private bool logShootAnimation = false;

    [Header("5. Tần suất tấn công (lần/giây)")]

    [Tooltip(
        "AK / Rifle: số lượt bắn mỗi giây " +
        "khi giữ chuột trái.\n\n" +
        "Ví dụ 8 = tối đa 8 lượt/giây."
    )]
    [Min(0.1f)]
    [SerializeField]
    private float rifleAttacksPerSecond = 8f;

    [Tooltip(
        "Pistol: số lượt bắn tối đa mỗi giây.\n" +
        "Cần nhả và nhấn chuột lại cho lượt tiếp theo."
    )]
    [Min(0.1f)]
    [SerializeField]
    private float pistolAttacksPerSecond = 3f;

    [Tooltip(
        "Shotgun: số lượt bắn tối đa mỗi giây.\n" +
        "Hiện tại chưa có logic lên đạn hoặc nạp đạn."
    )]
    [Min(0.1f)]
    [SerializeField]
    private float shotgunAttacksPerSecond = 1f;

    [Tooltip(
        "Bat: số lượt đánh tối đa mỗi giây.\n" +
        "Mỗi lần nhấn chuột trái phát Attack."
    )]
    [Min(0.1f)]
    [SerializeField]
    private float meleeAttacksPerSecond = 2f;

    [Header("6. MuzzlePoint")]

    [Tooltip(
        "Điểm đầu nòng, là object con của Weapon. " +
        "Nếu để trống sẽ tự tìm hoặc tạo."
    )]
    [SerializeField]
    private Transform muzzlePoint;

    [Tooltip(
        "Database lưu vị trí Muzzle theo WD và hướng. " +
        "Để trống sẽ tự tìm trong Resources."
    )]
    [SerializeField]
    private WeaponMuzzleDatabase muzzleDatabase;

    [Header("7. Debug Scene View")]

    [Tooltip(
        "Hiện tia ngắm xanh lá, hướng nòng vàng " +
        "và vị trí MuzzlePoint màu đỏ."
    )]
    [SerializeField]
    private bool showAimGizmos = true;

    [Tooltip(
        "Cảnh báo khi hướng nòng lệch chuột hơn 2 độ."
    )]
    [SerializeField]
    private bool logAimErrors = false;

    // ==========================================
    // PUBLIC PROPERTIES
    // ==========================================

    public WeaponData EquippedWeapon => equippedWeapon;

    public Transform MuzzlePoint => muzzlePoint;

    public Vector3 MuzzleWorldPosition =>
        muzzlePoint
            ? muzzlePoint.position
            : transform.position;

    public float CurrentWeaponYaw { get; private set; }

    public float CurrentBarrelAimError { get; private set; }

    public bool IsShootAnimationPlaying => attackPlaying;

    public int CurrentShootFrame { get; private set; } = -1;

    public bool IsPoseEditing => poseEditing;

    public string PoseEditingDirection =>
        poseEditingDirection;

    public Vector3 PoseEditingPosition =>
        poseEditingPosition;

    public float PoseEditingRotationX =>
        poseEditingRotationX;

    public Vector3 PoseEditingMuzzlePosition =>
        poseEditingMuzzlePosition;

    public string CurrentFacingDirection =>
        playerMovement
            ? playerMovement.FacingDirection
            : "None";

    public bool SupportsMuzzlePoint =>
        equippedWeapon &&
        equippedWeapon.weaponType != WeaponType.Melee;

    // ==========================================
    // ATTACK STATE
    // ==========================================

    private bool attackPlaying;
    private WeaponAnimationType activeAttackType;

    private float attackStartedAt;
    private float attackPlaybackFps;
    private float nextAttackTime;

    private string lastMissingAnimation;

    // ==========================================
    // POSE EDITOR STATE
    // ==========================================

    private bool poseEditing;

    private string poseEditingDirection;
    private WeaponData poseEditingWeapon;

    private Vector3 poseEditingPosition;
    private float poseEditingRotationX;
    private Vector3 poseEditingMuzzlePosition;

    private bool playerWasEnabled;
    private bool pendingF7Toggle;
    private bool databaseSearched;

    // ==========================================
    // UNITY
    // ==========================================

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

        LoadMuzzleDatabase();
        EnsureMuzzlePoint();
    }

    private void Update()
    {
#if UNITY_EDITOR
        if (Keyboard.current != null &&
            Keyboard.current.f7Key.wasPressedThisFrame)
        {
            pendingF7Toggle = true;
        }
#endif

        if (!playShootOnLeftClick ||
            Mouse.current == null ||
            !equippedWeapon)
        {
            return;
        }

        // Rifle: giữ chuột để bắn liên tục.
        // Pistol / Shotgun / Bat: mỗi lần nhấn một lượt.
        bool isAutomatic =
            equippedWeapon.weaponType == WeaponType.Rifle;

        bool attackInput = isAutomatic
            ? Mouse.current.leftButton.isPressed
            : Mouse.current.leftButton.wasPressedThisFrame;

        if (attackInput)
        {
            TryPlayAttackAnimation();
        }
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

        if (poseEditing &&
            poseEditingWeapon != equippedWeapon)
        {
            EndPoseEditing();
        }

        if (!equippedWeapon ||
            !equippedWeapon.visualData)
        {
            ResetAttackAnimation();

            weaponRenderer.enabled = false;

            if (muzzlePoint)
                muzzlePoint.gameObject.SetActive(false);

            return;
        }

        string direction = poseEditing
            ? poseEditingDirection
            : playerMovement.FacingDirection;

        WeaponDirectionVisual visual =
            equippedWeapon.visualData.GetDirection(direction);

        if (visual == null)
        {
            ResetAttackAnimation();

            weaponRenderer.enabled = false;

            if (muzzlePoint)
                muzzlePoint.gameObject.SetActive(false);

            return;
        }

        weaponRenderer.enabled = true;

        UpdateWeaponSprite(visual);
        UpdateWeaponTransform(direction);
        UpdateSorting(direction);
        UpdateMuzzlePoint(direction);
    }

    // ==========================================
    // SHOOT / ATTACK
    // ==========================================

    public bool TryPlayAttackAnimation()
    {
        if (!isActiveAndEnabled ||
            !gameObject.activeInHierarchy ||
            !playerMovement ||
            !playerMovement.enabled ||
            !equippedWeapon ||
            !equippedWeapon.visualData ||
            poseEditing ||
            pendingF7Toggle ||
            Time.time < nextAttackTime)
        {
            return false;
        }

        string direction =
            playerMovement.FacingDirection;

        WeaponDirectionVisual directionData =
            equippedWeapon.visualData.GetDirection(direction);

        if (directionData == null)
            return false;

        // Bat = Attack, các súng = Shoot.
        WeaponAnimationType type =
            equippedWeapon.weaponType == WeaponType.Melee
                ? WeaponAnimationType.Attack
                : WeaponAnimationType.Shoot;

        WeaponAnimation animation =
            directionData.GetAnimation(type);

        if (animation == null ||
            animation.frames == null ||
            animation.frames.Length == 0)
        {
            string missing =
                equippedWeapon.name + "/" +
                direction + "/" + type;

            if (logShootAnimation &&
                lastMissingAnimation != missing)
            {
                lastMissingAnimation = missing;

                Debug.LogWarning(
                    "[Zimbo Attack] Chưa có animation: " +
                    missing,
                    this
                );
            }

            return false;
        }

        lastMissingAnimation = null;

        float rate = Mathf.Max(
            0.1f,
            GetAttacksPerSecond()
        );

        float interval = 1f / rate;

        nextAttackTime = Time.time + interval;

        // Bảo đảm animation có thể phát trọn vẹn
        // trong khoảng thời gian giữa hai lượt.
        // Quan trọng khi AK có Fire Rate cao.
        float sourceFps = Mathf.Max(
            0.1f,
            animation.framesPerSecond
        );

        float minFpsToFitInterval =
            animation.frames.Length / interval;

        attackPlaybackFps = Mathf.Max(
            sourceFps,
            minFpsToFitInterval
        );

        attackStartedAt = Time.time;
        activeAttackType = type;
        attackPlaying = true;

        CurrentShootFrame = 0;

        if (logShootAnimation)
        {
            Debug.Log(
                "[Zimbo Attack] " +
                equippedWeapon.name +
                " | " + type +
                " | " + direction +
                " | " + rate.ToString("F1") +
                " lần/giây",
                this
            );
        }

        return true;
    }

    // Giữ tên hàm cũ để các script khác vẫn tương thích.
    public bool TryPlayShootAnimation()
    {
        return TryPlayAttackAnimation();
    }

    private float GetAttacksPerSecond()
    {
        switch (equippedWeapon.weaponType)
        {
            case WeaponType.Rifle:
                return rifleAttacksPerSecond;

            case WeaponType.Pistol:
                return pistolAttacksPerSecond;

            case WeaponType.Shotgun:
                return shotgunAttacksPerSecond;

            case WeaponType.Melee:
                return meleeAttacksPerSecond;

            default:
                return pistolAttacksPerSecond;
        }
    }

    private void UpdateWeaponSprite(
        WeaponDirectionVisual data)
    {
        if (attackPlaying)
        {
            WeaponAnimation animation =
                data.GetAnimation(activeAttackType);

            if (animation == null ||
                animation.frames == null ||
                animation.frames.Length == 0)
            {
                FinishAttackAnimation();
            }
            else
            {
                int index = Mathf.FloorToInt(
                    (Time.time - attackStartedAt) *
                    attackPlaybackFps
                );

                if (index >= animation.frames.Length)
                {
                    FinishAttackAnimation();
                }
                else
                {
                    CurrentShootFrame = index;

                    weaponRenderer.sprite =
                        animation.frames[index];

                    return;
                }
            }
        }

        // Không tấn công: trở về Idle/Run.
        Sprite[] frames = data.idleRun;

        if (frames == null || frames.Length == 0)
        {
            weaponRenderer.sprite = null;
            return;
        }

        int frameIndex = 0;

        if (bodyAnimator &&
            bodyAnimator.isActiveAndEnabled)
        {
            AnimatorStateInfo state =
                bodyAnimator.GetCurrentAnimatorStateInfo(0);

            float progress = Mathf.Repeat(
                state.normalizedTime,
                1f
            );

            frameIndex = Mathf.Clamp(
                Mathf.FloorToInt(
                    progress * frames.Length
                ),
                0,
                frames.Length - 1
            );
        }

        weaponRenderer.sprite = frames[frameIndex];
    }

    private void FinishAttackAnimation()
    {
        attackPlaying = false;
        CurrentShootFrame = -1;
    }

    private void ResetAttackAnimation()
    {
        FinishAttackAnimation();
        nextAttackTime = 0f;
    }

    // ==========================================
    // POSITION / ROTATION
    // ==========================================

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

        bool frontBack =
            direction == "Up" ||
            direction == "Down";

        float baseRotationY =
            frontBack && rotationX < 0f
                ? 180f
                : 0f;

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
        {
            CurrentWeaponYaw = -CurrentWeaponYaw;
        }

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

    // ==========================================
    // MUZZLE POINT
    // ==========================================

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

    private Vector3 GetSavedMuzzlePosition(
        string direction)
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

    public void SetMuzzleDatabase(
        WeaponMuzzleDatabase database)
    {
        muzzleDatabase = database;
        databaseSearched = true;

        if (Application.isPlaying &&
            !poseEditing &&
            playerMovement &&
            SupportsMuzzlePoint)
        {
            UpdateMuzzlePoint(
                playerMovement.FacingDirection
            );
        }
    }

    // ==========================================
    // F7 - POSE EDITOR
    // ==========================================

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

        FinishAttackAnimation();

        poseEditing = true;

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

    public void SetPoseEditingMuzzlePosition(
        Vector3 position)
    {
        if (!poseEditing)
            return;

        poseEditingMuzzlePosition = position;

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
            GetSavedMuzzlePosition(
                poseEditingDirection
            )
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
        ResetAttackAnimation();
        EndPoseEditing();
    }

    // ==========================================
    // DEBUG GIZMOS
    // ==========================================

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

            Gizmos.DrawRay(
                origin,
                aim.normalized * 2f
            );
        }

        Vector3 barrel =
            GetWorldBarrelDirection(direction);

        if (barrel.sqrMagnitude > 0.000001f)
        {
            Gizmos.color = Color.yellow;

            Gizmos.DrawRay(
                origin,
                barrel * 2f
            );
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

    // ==========================================
    // EQUIPMENT
    // ==========================================

    public void EquipWeapon(WeaponData weapon)
    {
        EndPoseEditing();
        ResetAttackAnimation();

        equippedWeapon = weapon;
        lastMissingAnimation = null;
    }

    public void UnequipWeapon()
    {
        EndPoseEditing();
        ResetAttackAnimation();

        equippedWeapon = null;

        CurrentWeaponYaw = 0f;
        CurrentBarrelAimError = 0f;

        if (weaponRenderer)
            weaponRenderer.enabled = false;

        if (muzzlePoint)
            muzzlePoint.gameObject.SetActive(false);
    }
}
