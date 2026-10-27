
using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(CharacterController))]
[DefaultExecutionOrder(900)]
public class ZimboPlayerMovement : MonoBehaviour
{
    [Header("1. Tham chiếu")]

    [Tooltip(
        "Camera dùng để xác định hướng di chuyển và vị trí " +
        "chuột trên mặt phẳng XZ. Để trống sẽ tự tìm Camera.main."
    )]
    [SerializeField] private Camera gameplayCamera;

    [Tooltip(
        "Transform Visual chứa Body và Weapon. " +
        "Visual được xoay quanh trục Y để tạo hiệu ứng 2.5D."
    )]
    [SerializeField] private Transform visual;

    [Tooltip(
        "Animator điều khiển sprite Body. " +
        "Hệ thống tự tìm trong Visual/Body nếu để trống."
    )]
    [SerializeField] private Animator bodyAnimator;

    [Header("2. Di chuyển")]

    [Tooltip(
        "Tốc độ di chuyển bằng WASD hoặc phím mũi tên. " +
        "Đơn vị là Unity unit/giây."
    )]
    [Min(0f)]
    [SerializeField] private float moveSpeed = 4f;

    [Header("3. Xoay Body 2.5D")]

    [Tooltip(
        "Giới hạn góc xoay Y của Body trong một hướng sprite.\n\n" +
        "Ví dụ 30 độ:\n" +
        "Down 0 -> Down +30 -> Left -30 -> Left 0.\n\n" +
        "Khi đổi hướng sprite, góc được cập nhật ngay lập tức. " +
        "Không dùng Lerp hoặc làm mượt."
    )]
    [Range(0f, 45f)]
    [SerializeField] private float maxVisualYaw = 30f;

    [Tooltip(
        "Đảo chiều xoay Y của Body nếu góc nghiêng " +
        "đang ngược với hướng mong muốn.\n\n" +
        "Không đảo hướng di chuyển hoặc hướng chuột."
    )]
    [SerializeField] private bool invertVisualYaw = false;

    [Header("4. Chuyển hướng Sprite")]

    [Tooltip(
        "Khoảng đệm góc chống nhấp nháy khi đổi sprite.\n\n" +
        "0 độ: đổi ngay tại ranh giới 45 độ.\n" +
        "2 độ: phải vượt 47 độ mới đổi.\n\n" +
        "Không làm mượt góc xoay.\n" +
        "Khuyến nghị: 0 độ, hoặc 1-2 độ nếu nhấp nháy."
    )]
    [Range(0f, 10f)]
    [SerializeField] private float directionSwitchMargin = 0f;

    [Header("5. Debug Animation")]

    [Tooltip(
        "Bật để ghi Console mỗi lần Body thật sự chuyển " +
        "Animator State. Không in mỗi frame."
    )]
    [SerializeField] private bool logAnimationChanges = false;

    public string FacingDirection { get; private set; } = "Down";

    public Vector3 AimDirectionWorldXZ { get; private set; } =
        Vector3.back;

    public Vector3 AimPointWorld { get; private set; }

    public float DesiredYawRelativeToSprite { get; private set; }

    public float CurrentVisualYaw { get; private set; }

    public Animator BodyAnimator => bodyAnimator;

    private CharacterController controller;

    private Quaternion baseVisualRotation;

    private Vector2 movementInput;

    // Luu hash cua state THUC SU da chon.
    // Khong luu chuoi yeu cau roi so sanh
    // voi ten state fallback khac nhau.
    private int activeAnimationHash = 0;

    private string lastMissingAnimation = "";

    private void Awake()
    {
        controller = GetComponent<CharacterController>();

        if (!gameplayCamera)
            gameplayCamera = Camera.main;

        if (!visual)
            visual = transform.Find("Visual");

        if (!bodyAnimator && visual)
        {
            Transform body = visual.Find("Body");

            if (body)
            {
                bodyAnimator =
                    body.GetComponent<Animator>();
            }
        }

        if (visual)
        {
            baseVisualRotation = visual.localRotation;
        }

        AimPointWorld =
            transform.position + Vector3.back;
    }

    private void Update()
    {
        UpdateMovement();
        UpdateMouseAim();
        UpdateFacingDirection();
        UpdateBodyAnimation();
        CalculateBodyYaw();
    }

    private void LateUpdate()
    {
        ApplyBodyYawImmediately();
    }

    private void UpdateMovement()
    {
        movementInput = ReadMovementInput();

        if (!gameplayCamera)
            gameplayCamera = Camera.main;

        Vector3 forward = gameplayCamera
            ? gameplayCamera.transform.forward
            : Vector3.forward;

        Vector3 right = gameplayCamera
            ? gameplayCamera.transform.right
            : Vector3.right;

        forward.y = 0f;
        right.y = 0f;

        forward.Normalize();
        right.Normalize();

        Vector3 movement =
            right * movementInput.x +
            forward * movementInput.y;

        if (movement.sqrMagnitude > 1f)
            movement.Normalize();

        controller.SimpleMove(movement * moveSpeed);
    }

    private void UpdateMouseAim()
    {
        if (!gameplayCamera || Mouse.current == null)
            return;

        Vector2 mousePosition =
            Mouse.current.position.ReadValue();

        Ray ray =
            gameplayCamera.ScreenPointToRay(mousePosition);

        Plane groundPlane = new Plane(
            Vector3.up,
            transform.position
        );

        if (!groundPlane.Raycast(ray, out float distance))
            return;

        if (distance < 0f)
            return;

        Vector3 hitPoint = ray.GetPoint(distance);

        Vector3 direction =
            hitPoint - transform.position;

        direction.y = 0f;

        if (direction.sqrMagnitude < 0.0001f)
            return;

        AimDirectionWorldXZ = direction.normalized;
        AimPointWorld = hitPoint;
    }

    private void UpdateFacingDirection()
    {
        Vector3 aim = AimDirectionWorldXZ;

        string nearestDirection =
            GetNearestDirection(aim);

        if (directionSwitchMargin <= 0f)
        {
            FacingDirection = nearestDirection;
            return;
        }

        float aimAngle = GetAimAngle(aim);

        float center =
            GetSectorCenter(FacingDirection);

        float difference = Mathf.Abs(
            Mathf.DeltaAngle(center, aimAngle)
        );

        if (difference > 45f + directionSwitchMargin)
        {
            FacingDirection = nearestDirection;
        }
    }

    private void UpdateBodyAnimation()
    {
        if (!bodyAnimator ||
            !bodyAnimator.isActiveAndEnabled ||
            !bodyAnimator.runtimeAnimatorController)
        {
            return;
        }

        bool moving =
            movementInput.sqrMagnitude > 0.0001f;

        string action = moving ? "Run_" : "Idle_";

        string preferredState =
            action + FacingDirection + "_NoHands";

        string fallbackState =
            action + FacingDirection;

        int stateHash =
            FindAnimatorState(preferredState);

        if (stateHash == 0)
        {
            stateHash =
                FindAnimatorState(fallbackState);
        }

        if (stateHash == 0)
        {
            if (lastMissingAnimation != preferredState)
            {
                lastMissingAnimation = preferredState;

                Debug.LogWarning(
                    "[Zimbo Animator] Không tìm thấy " +
                    "state: " + preferredState +
                    " hoặc " + fallbackState +
                    ". Kiểm tra Animator Controller " +
                    "của Body.",
                    this
                );
            }

            return;
        }

        lastMissingAnimation = "";

        // QUAN TRONG:
        //
        // Neu state dang yeu cau khong thay doi,
        // TUYET DOI KHONG goi Animator.Play nua.
        //
        // Animator.Play(..., 0f) goi moi frame
        // se khien animation luon dung o frame 0.
        if (activeAnimationHash == stateHash)
        {
            return;
        }

        // Chi cap nhat state khi that su thay doi
        // Idle -> Run, hoac Down -> Left...
        activeAnimationHash = stateHash;

        bodyAnimator.Play(
            stateHash,
            0,
            0f
        );

        if (logAnimationChanges)
        {
            Debug.Log(
                "[Zimbo Animator] Chuyển sang: " +
                preferredState +
                " | Hash: " + stateHash,
                this
            );
        }
    }

    private int FindAnimatorState(string shortName)
    {
        if (!bodyAnimator ||
            bodyAnimator.layerCount == 0)
        {
            return 0;
        }

        // Unity dung ten day du gom:
        // Ten Layer + "." + Ten State.
        //
        // Vi du:
        // Base Layer.Idle_Down_NoHands
        string layerName =
            bodyAnimator.GetLayerName(0);

        string fullPath =
            layerName + "." + shortName;

        int hash =
            Animator.StringToHash(fullPath);

        if (bodyAnimator.HasState(0, hash))
        {
            return hash;
        }

        return 0;
    }

    private void CalculateBodyYaw()
    {
        float aimAngle =
            GetAimAngle(AimDirectionWorldXZ);

        float sectorCenter =
            GetSectorCenter(FacingDirection);

        float delta = Mathf.DeltaAngle(
            sectorCenter,
            aimAngle
        );

        float limitedDelta =
            Mathf.Clamp(delta, -45f, 45f);

        float targetYaw =
            -(limitedDelta / 45f) * maxVisualYaw;

        if (invertVisualYaw)
            targetYaw = -targetYaw;

        // Xoay tuc thi, khong noi suy.
        DesiredYawRelativeToSprite = targetYaw;
        CurrentVisualYaw = targetYaw;
    }

    private void ApplyBodyYawImmediately()
    {
        if (!visual)
            return;

        visual.localRotation =
            baseVisualRotation *
            Quaternion.Euler(
                0f,
                CurrentVisualYaw,
                0f
            );
    }

    private static float GetAimAngle(Vector3 aim)
    {
        return Mathf.Atan2(
            aim.z,
            aim.x
        ) * Mathf.Rad2Deg;
    }

    private static string GetNearestDirection(Vector3 aim)
    {
        if (Mathf.Abs(aim.x) > Mathf.Abs(aim.z))
        {
            return aim.x >= 0f
                ? "Right"
                : "Left";
        }

        return aim.z >= 0f
            ? "Up"
            : "Down";
    }

    private static float GetSectorCenter(string direction)
    {
        switch (direction)
        {
            case "Right":
                return 0f;

            case "Up":
                return 90f;

            case "Left":
                return 180f;

            default:
                return -90f;
        }
    }

    private static Vector2 ReadMovementInput()
    {
        Keyboard keyboard = Keyboard.current;

        if (keyboard == null)
            return Vector2.zero;

        float horizontal =
            (keyboard.dKey.isPressed ||
             keyboard.rightArrowKey.isPressed ? 1f : 0f)
            -
            (keyboard.aKey.isPressed ||
             keyboard.leftArrowKey.isPressed ? 1f : 0f);

        float vertical =
            (keyboard.wKey.isPressed ||
             keyboard.upArrowKey.isPressed ? 1f : 0f)
            -
            (keyboard.sKey.isPressed ||
             keyboard.downArrowKey.isPressed ? 1f : 0f);

        return Vector2.ClampMagnitude(
            new Vector2(horizontal, vertical),
            1f
        );
    }
}
