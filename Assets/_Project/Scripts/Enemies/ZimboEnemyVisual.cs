
using UnityEngine;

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
    [SerializeField] private ZimboEnemyVisualData visualData;
    [SerializeField] private Transform visualRoot;
    [SerializeField] private SpriteRenderer spriteRenderer;
    [SerializeField] private ZimboEnemyMovement movement;
    [SerializeField] private Camera gameplayCamera;

    [Header("2. Idle / Walk")]
    [Min(0.1f)]
    [SerializeField] private float framesPerSecond = 8f;

    [SerializeField] private bool randomizeAnimationPhase = true;

    [Header("3. Death")]

    [Tooltip(
        "Chỉ dùng khi không có WD quyết định kiểu Death."
    )]
    [SerializeField]
    private DeathAnimationSelection deathSelection =
        DeathAnimationSelection.Random;

    [Min(0.1f)]
    [SerializeField] private float deathFramesPerSecond = 8f;

    [Header("4. Camera Face")]
    [SerializeField] private bool faceCamera = true;

    [Range(0f, 45f)]
    [SerializeField] private float maxVisualYaw = 30f;

    [Header("5. Camera Pitch X")]
    [Range(-90f, 90f)]
    [SerializeField] private float minCameraPitchX = -90f;

    [Range(-90f, 90f)]
    [SerializeField] private float maxCameraPitchX = 90f;

    public string FacingDirection { get; private set; } = "Down";
    public string DeathSide { get; private set; } = "Right";

    public bool IsPlayingDeath { get; private set; }
    public bool IsDeathFinished { get; private set; }

    public Transform VisualRoot => visualRoot;
    public SpriteRenderer MainSpriteRenderer => spriteRenderer;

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
