
using UnityEngine;

/// <summary>
/// Điều khiển Sprite Animation và Camera Face của Zimbo.
/// Giữ nguyên Idle, Walk, Death và cách xoay Visual hiện tại.
///
/// M04/1: cho phép hệ thống Attack đọc chung Visual Data.
/// Không lưu thêm bất kỳ danh sách Sprite Animation nào
/// ngoài ZimboEnemyVisualData.
/// </summary>
[DefaultExecutionOrder(200)]
public class ZimboEnemyVisual : MonoBehaviour
{
    public enum DeathAnimationSelection
    {
        Random,
        First,
        Second
    }

    [Header("1. Tham chiếu")]

    [Tooltip(
        "Visual Data chứa toàn bộ các Sprite Animation của Zimbo.\n" +
        "Ví dụ Zombie_Small dùng ZV_ZimboSmall.\n" +
        "Idle, Walk, Death và First-Attack cùng lấy từ asset này.\n" +
        "Không tạo một bộ Sprite Animation riêng ở Attack."
    )]
    [SerializeField]
    private ZimboEnemyVisualData visualData;

    [Tooltip(
        "Transform gốc của phần hình ảnh Zimbo.\n" +
        "Dùng để xoay hình ảnh theo Camera và hướng nhìn.\n" +
        "Không phải Transform vật lý chứa CharacterController."
    )]
    [SerializeField] private Transform visualRoot;

    [Tooltip(
        "SpriteRenderer chính dùng để hiển thị Zimbo.\n" +
        "Idle, Walk, Attack và Death dùng chung renderer này.\n" +
        "Để trống sẽ tự tìm SpriteRenderer trong các object con."
    )]
    [SerializeField] private SpriteRenderer spriteRenderer;

    [Tooltip(
        "Component điều khiển AI và hướng nhìn của Zimbo.\n" +
        "Dùng để xác định hướng animation Idle/Walk.\n" +
        "Để trống sẽ tự tìm trên GameObject gốc."
    )]
    [SerializeField] private ZimboEnemyMovement movement;

    [Tooltip(
        "Camera dùng để tính hướng Camera Face.\n" +
        "Để trống sẽ tự tìm Camera.main.\n" +
        "Không thay đổi Camera của Player."
    )]
    [SerializeField] private Camera gameplayCamera;

    [Header("2. Idle / Walk")]

    [Tooltip(
        "Tốc độ phát Idle và Walk, tính bằng frame/giây.\n" +
        "Mặc định: 8 FPS.\n" +
        "Tăng để hoạt ảnh chạy nhanh hơn.\n" +
        "Giảm để hoạt ảnh chạy chậm hơn.\n" +
        "Attack có FPS riêng trong ZimboEnemyAttack."
    )]
    [Min(0.1f)]
    [SerializeField] private float framesPerSecond = 8f;

    [Tooltip(
        "Bật để mỗi Zimbo bắt đầu Idle/Walk ở một pha ngẫu nhiên.\n" +
        "Giúp nhiều Zimbo không phát animation hoàn toàn đồng bộ.\n" +
        "Không ảnh hưởng thời điểm damage của Attack."
    )]
    [SerializeField] private bool randomizeAnimationPhase = true;

    [Header("3. Death")]

    [Tooltip(
        "Chỉ dùng khi không có WD quyết định kiểu Death.\n" +
        "Random: chọn ngẫu nhiên First hoặc Second Death.\n" +
        "First: luôn dùng First Death.\n" +
        "Second: luôn dùng Second Death."
    )]
    [SerializeField]
    private DeathAnimationSelection deathSelection =
        DeathAnimationSelection.Random;

    [Tooltip(
        "Tốc độ phát animation Death, tính bằng frame/giây.\n" +
        "Mặc định: 8 FPS.\n" +
        "Tăng để animation chết nhanh hơn.\n" +
        "Giảm để animation chết chậm hơn.\n" +
        "ZimboEnemyHealth chờ animation hoàn tất."
    )]
    [Min(0.1f)]
    [SerializeField] private float deathFramesPerSecond = 8f;

    [Header("4. Camera Face")]

    [Tooltip(
        "Bật để Visual hướng theo Camera gameplay.\n" +
        "Tắt để dùng Local Rotation gốc và độ lệch Yaw.\n" +
        "Không xoay CharacterController hoặc NavMeshAgent."
    )]
    [SerializeField] private bool faceCamera = true;

    [Tooltip(
        "Độ lệch góc Yaw tối đa của sprite trong mỗi hướng.\n" +
        "Đơn vị: độ.\n" +
        "0: không có độ lệch Yaw trong từng hướng.\n" +
        "Tăng để sprite xoay theo hướng nhìn linh hoạt hơn.\n" +
        "Không ảnh hưởng hướng tính damage của Attack."
    )]
    [Range(0f, 45f)]
    [SerializeField] private float maxVisualYaw = 30f;

    [Header("5. Camera Pitch X")]

    [Tooltip(
        "Giới hạn dưới của góc Camera Pitch X áp dụng lên Visual.\n" +
        "Đơn vị: độ.\n" +
        "Mặc định: -90.\n" +
        "Giá trị này chỉ giới hạn Camera Face của Sprite,\n" +
        "không giới hạn góc nhìn Camera của Player."
    )]
    [Range(-90f, 90f)]
    [SerializeField] private float minCameraPitchX = -90f;

    [Tooltip(
        "Giới hạn trên của góc Camera Pitch X áp dụng lên Visual.\n" +
        "Đơn vị: độ.\n" +
        "Mặc định: 90.\n" +
        "Đặt cùng Min Camera Pitch X để khóa trục Pitch Visual.\n" +
        "Không ảnh hưởng hệ thống di chuyển hoặc collider."
    )]
    [Range(-90f, 90f)]
    [SerializeField] private float maxCameraPitchX = 90f;

    public string FacingDirection { get; private set; } = "Down";
    public string DeathSide { get; private set; } = "Right";

    public bool IsPlayingDeath { get; private set; }
    public bool IsDeathFinished { get; private set; }

    public Transform VisualRoot => visualRoot;
    public SpriteRenderer MainSpriteRenderer => spriteRenderer;

    /// <summary>
    /// Nguồn dữ liệu Sprite Animation duy nhất của Zimbo.
    /// M04 Attack truy cập qua property này.
    /// Không tạo thêm mảng Sprite ở Attack.
    /// </summary>
    public ZimboEnemyVisualData VisualData => visualData;

    private Quaternion initialLocalRotation;
    private float animationPhase;

    private string lastSideDirection = "Right";

    private Sprite[] activeDeathFrames;
    private float deathTimer;

    private void Awake()
    {
        if (!movement)
            movement = GetComponent<ZimboEnemyMovement>();

        if (!spriteRenderer)
        {
            spriteRenderer =
                GetComponentInChildren<SpriteRenderer>(true);
        }

        if (!visualRoot && spriteRenderer)
            visualRoot = spriteRenderer.transform;

        if (!gameplayCamera)
            gameplayCamera = Camera.main;

        if (visualRoot)
            initialLocalRotation = visualRoot.localRotation;

        animationPhase = randomizeAnimationPhase
            ? Random.Range(0f, 1f)
            : 0f;
    }

    private void LateUpdate()
    {
        if (IsPlayingDeath)
        {
            Vector3 sideAim = DeathSide == "Left"
                ? Vector3.left
                : Vector3.right;

            UpdateRotation(sideAim, DeathSide);
            UpdateDeathAnimation();
            return;
        }

        if (!visualData || !spriteRenderer || !movement)
            return;

        Vector3 aim = movement.LookDirection;
        aim.y = 0f;

        if (aim.sqrMagnitude < 0.0001f)
            aim = Vector3.back;

        aim.Normalize();

        FacingDirection = GetDirection(aim);

        if (FacingDirection == "Left" ||
            FacingDirection == "Right")
        {
            lastSideDirection = FacingDirection;
        }
        else if (Mathf.Abs(aim.x) > 0.05f)
        {
            lastSideDirection = aim.x < 0f
                ? "Left"
                : "Right";
        }

        UpdateSprite(
            FacingDirection,
            movement.IsMoving
        );

        UpdateRotation(aim, FacingDirection);
    }

    public void PlayDeath()
    {
        PlayDeath(ZimboDeathVariant.Auto);
    }

    public void PlayDeath(ZimboDeathVariant variant)
    {
        if (IsPlayingDeath)
            return;

        IsPlayingDeath = true;
        IsDeathFinished = false;
        deathTimer = 0f;

        DeathSide = ResolveDeathSide();

        bool useSecondDeath;

        switch (variant)
        {
            case ZimboDeathVariant.First:
                useSecondDeath = false;
                break;

            case ZimboDeathVariant.Second:
                useSecondDeath = true;
                break;

            default:
                useSecondDeath = ResolveDefaultDeathSelection();
                break;
        }

        activeDeathFrames = visualData
            ? visualData.GetDeathFrames(
                DeathSide,
                useSecondDeath
            )
            : null;

        if (!spriteRenderer ||
            activeDeathFrames == null ||
            activeDeathFrames.Length == 0)
        {
            IsDeathFinished = true;

            Debug.LogWarning(
                "[Zimbo Visual] Thiếu Death Frames: " +
                DeathSide +
                (useSecondDeath
                    ? " / Second Death"
                    : " / First Death"),
                this
            );

            return;
        }

        if (activeDeathFrames[0])
        {
            spriteRenderer.sprite =
                activeDeathFrames[0];
        }
    }

    private bool ResolveDefaultDeathSelection()
    {
        switch (deathSelection)
        {
            case DeathAnimationSelection.First:
                return false;

            case DeathAnimationSelection.Second:
                return true;

            default:
                return Random.value >= 0.5f;
        }
    }

    private string ResolveDeathSide()
    {
        if (FacingDirection == "Left" ||
            FacingDirection == "Right")
        {
            return FacingDirection;
        }

        if (movement)
        {
            Vector3 aim = movement.LookDirection;

            if (Mathf.Abs(aim.x) > 0.05f)
            {
                return aim.x < 0f
                    ? "Left"
                    : "Right";
            }
        }

        return lastSideDirection;
    }

    private void UpdateDeathAnimation()
    {
        if (IsDeathFinished)
            return;

        if (!spriteRenderer ||
            activeDeathFrames == null ||
            activeDeathFrames.Length == 0)
        {
            IsDeathFinished = true;
            return;
        }

        deathTimer += Time.deltaTime;

        float fps =
            Mathf.Max(0.1f, deathFramesPerSecond);

        int frame = Mathf.FloorToInt(deathTimer * fps);

        if (frame >= activeDeathFrames.Length)
        {
            frame = activeDeathFrames.Length - 1;
            IsDeathFinished = true;
        }

        Sprite current = activeDeathFrames[frame];

        if (current && spriteRenderer.sprite != current)
        {
            spriteRenderer.sprite = current;
        }
    }

    private void UpdateSprite(
        string direction,
        bool moving)
    {
        Sprite[] animation =
            visualData.GetFrames(direction, moving);

        if (animation == null || animation.Length == 0)
            return;

        float timeline =
            (Time.time + animationPhase) *
            Mathf.Max(0.1f, framesPerSecond);

        int frame = Mathf.FloorToInt(timeline);
        frame %= animation.Length;

        Sprite current = animation[frame];

        if (current && spriteRenderer.sprite != current)
            spriteRenderer.sprite = current;
    }

    private void UpdateRotation(
        Vector3 aim,
        string direction)
    {
        if (!visualRoot)
            return;

        float angle =
            Mathf.Atan2(aim.z, aim.x) * Mathf.Rad2Deg;

        float sectorCenter;

        switch (direction)
        {
            case "Right":
                sectorCenter = 0f;
                break;

            case "Up":
                sectorCenter = 90f;
                break;

            case "Left":
                sectorCenter = 180f;
                break;

            default:
                sectorCenter = -90f;
                break;
        }

        float difference = Mathf.Clamp(
            Mathf.DeltaAngle(sectorCenter, angle),
            -45f,
            45f
        );

        float yaw =
            -difference / 45f * maxVisualYaw;

        if (faceCamera)
        {
            if (!gameplayCamera)
                gameplayCamera = Camera.main;

            if (gameplayCamera)
            {
                Quaternion cameraRotation =
                    GetLimitedCameraRotation();

                visualRoot.rotation =
                    cameraRotation *
                    Quaternion.Euler(0f, yaw, 0f);

                return;
            }
        }

        visualRoot.localRotation =
            initialLocalRotation *
            Quaternion.Euler(0f, yaw, 0f);
    }

    private Quaternion GetLimitedCameraRotation()
    {
        Quaternion originalRotation =
            gameplayCamera.transform.rotation;

        float cameraPitchX = Mathf.DeltaAngle(
            0f,
            gameplayCamera.transform.eulerAngles.x
        );

        float minimum = Mathf.Min(
            minCameraPitchX,
            maxCameraPitchX
        );

        float maximum = Mathf.Max(
            minCameraPitchX,
            maxCameraPitchX
        );

        float limitedPitchX = Mathf.Clamp(
            cameraPitchX,
            minimum,
            maximum
        );

        float pitchDifference =
            limitedPitchX - cameraPitchX;

        return originalRotation *
            Quaternion.AngleAxis(
                pitchDifference,
                Vector3.right
            );
    }

    private static string GetDirection(Vector3 aim)
    {
        if (Mathf.Abs(aim.x) >= Mathf.Abs(aim.z))
        {
            return aim.x >= 0f
                ? "Right"
                : "Left";
        }

        return aim.z >= 0f
            ? "Up"
            : "Down";
    }
}
