
using UnityEngine;

[DefaultExecutionOrder(200)]
public class ZimboEnemyVisual : MonoBehaviour
{
    [Header("1. Tham chiếu")]

    [Tooltip(
        "Asset chứa các frame Idle/Walk theo 4 hướng."
    )]
    [SerializeField]
    private ZimboEnemyVisualData visualData;

    [Tooltip(
        "Transform Visual của Zimbo.\n" +
        "Chỉ Visual xoay, không xoay CharacterController."
    )]
    [SerializeField]
    private Transform visualRoot;

    [Tooltip(
        "SpriteRenderer hiển thị Zimbo."
    )]
    [SerializeField]
    private SpriteRenderer spriteRenderer;

    [Tooltip(
        "Script Movement cung cấp hướng nhìn và trạng thái chạy."
    )]
    [SerializeField]
    private ZimboEnemyMovement movement;

    [Tooltip(
        "Camera của game. Để trống sẽ dùng Camera.main."
    )]
    [SerializeField]
    private Camera gameplayCamera;

    [Header("2. Animation")]

    [Tooltip(
        "Tốc độ phát Idle và Walk, tính bằng frame/giây.\n" +
        "Giá trị đề xuất: 8 FPS."
    )]
    [Min(0.1f)]
    [SerializeField]
    private float framesPerSecond = 8f;

    [Tooltip(
        "Bật để mỗi Zimbo bắt đầu animation ở " +
        "một thời điểm khác nhau.\n" +
        "Tránh cả đàn Zimbo bước cùng một nhịp."
    )]
    [SerializeField]
    private bool randomizeAnimationPhase = true;

    [Header("3. Hiển thị 2.5D")]

    [Tooltip(
        "Bật để mặt Sprite luôn hướng về Camera.\n" +
        "Phù hợp góc nhìn 2.5D của game."
    )]
    [SerializeField]
    private bool faceCamera = true;

    [Tooltip(
        "Góc xoay Y tối đa trong mỗi hướng sprite.\n" +
        "30 độ giống cách Player đang xoay.\n" +
        "Đặt 0 nếu muốn sprite không xoay thêm."
    )]
    [Range(0f, 45f)]
    [SerializeField]
    private float maxVisualYaw = 30f;

    public string FacingDirection { get; private set; } = "Down";

    private Quaternion initialLocalRotation;
    private float animationPhase;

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
        if (!visualData || !spriteRenderer || !movement)
            return;

        Vector3 aim = movement.LookDirection;
        aim.y = 0f;

        if (aim.sqrMagnitude < 0.0001f)
            aim = Vector3.back;

        aim.Normalize();

        FacingDirection = GetDirection(aim);

        UpdateSprite(FacingDirection, movement.IsMoving);
        UpdateRotation(aim, FacingDirection);
    }

    private void UpdateSprite(
        string direction,
        bool moving)
    {
        Sprite[] animation =
            visualData.GetFrames(direction, moving);

        if (animation == null || animation.Length == 0)
            return;

        float timeline = (
            Time.time + animationPhase
        ) * Mathf.Max(0.1f, framesPerSecond);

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

        float angle = Mathf.Atan2(
            aim.z,
            aim.x
        ) * Mathf.Rad2Deg;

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
                visualRoot.rotation =
                    gameplayCamera.transform.rotation *
                    Quaternion.Euler(0f, yaw, 0f);

                return;
            }
        }

        visualRoot.localRotation =
            initialLocalRotation *
            Quaternion.Euler(0f, yaw, 0f);
    }

    private static string GetDirection(Vector3 aim)
    {
        if (Mathf.Abs(aim.x) >= Mathf.Abs(aim.z))
            return aim.x >= 0f ? "Right" : "Left";

        return aim.z >= 0f ? "Up" : "Down";
    }
}
