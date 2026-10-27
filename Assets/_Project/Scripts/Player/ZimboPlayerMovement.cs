
using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(CharacterController))]
[DefaultExecutionOrder(900)]
public class ZimboPlayerMovement : MonoBehaviour
{
    [Header("1. Tham chieu")]
    [Tooltip(
        "Camera dung de xac dinh huong di chuyen WASD " +
        "va chieu tia tu vi tri chuot xuong mat phang XZ. " +
        "Neu de trong, he thong se tu tim Camera.main."
    )]
    [SerializeField] private Camera gameplayCamera;

    [Tooltip(
        "Transform Visual chua cac Sprite Body va Weapon. " +
        "He thong se xoay Visual quanh truc Y de tao " +
        "cam giac nhan vat quay trong khong gian 2.5D. " +
        "Neu de trong, tu tim object con ten Visual."
    )]
    [SerializeField] private Transform visual;

    [Tooltip(
        "Animator dieu khien animation Idle/Run cua Body. " +
        "Huong animation duoc chon theo vi tri chuot. " +
        "Neu de trong, tu tim trong Visual/Body."
    )]
    [SerializeField] private Animator bodyAnimator;

    [Header("2. Di chuyen")]
    [Tooltip(
        "Toc do di chuyen nhan vat, don vi Unity/giay. " +
        "Di chuyen bang WASD hoac cac phim mui ten. " +
        "Huong di chuyen duoc tinh theo camera " +
        "va khong phu thuoc vao huong nhan vat dang ngam."
    )]
    [Min(0f)]
    [SerializeField] private float moveSpeed = 4f;

    [Header("3. Xoay Body 2.5D")]
    [Tooltip(
        "GOC XOAY Y TOI DA cua Body trong moi huong sprite.\n\n" +
        "Vi du dat 30 do:\n" +
        "- Chuot o giua huong Down: Body xoay 0 do.\n" +
        "- Chuot lech dan sang Left: Body xoay toi +30 do.\n" +
        "- Khi chuyen sang sprite Left: Body nhay ngay ve -30 do.\n" +
        "- Chuot tiep tuc ve giua Left: Body xoay ve 0 do.\n\n" +
        "Khong co noi suy khi chuyen sprite.\n" +
        "Gia tri de xuat: 30 do."
    )]
    [Range(0f, 45f)]
    [SerializeField] private float maxVisualYaw = 30f;

    [Tooltip(
        "DAO CHIEU XOAY BODY quanh truc Y.\n\n" +
        "Tat: su dung chieu xoay mac dinh.\n" +
        "Bat: dao nguoc dau cua goc xoay.\n\n" +
        "Chi bat khi Body xoay nguoc chieu mong muon " +
        "khi chuot di chuyen trong cung mot huong sprite.\n" +
        "Khong anh huong den WASD hay cach chon sprite."
    )]
    [SerializeField] private bool invertVisualYaw = false;

    [Header("4. Chuyen huong Sprite")]
    [Tooltip(
        "KHOANG GOC CHONG NHAP NHAY khi chuyen " +
        "giua Down, Up, Left va Right.\n\n" +
        "Ranh gioi binh thuong nam cach tam huong 45 do.\n\n" +
        "0 do: doi sprite ngay khi chuot vuot ranh gioi.\n" +
        "2 do: phai vuot 47 do moi doi sprite.\n" +
        "5 do: phai vuot 50 do moi doi sprite.\n\n" +
        "Khoang dem nay cung ap dung khi doi nguoc lai, " +
        "giup sprite khong nhap nhay neu chuot rung o mep.\n\n" +
        "Khong lam muot rotation, chi thay doi " +
        "thoi diem chuyen sprite.\n\n" +
        "De xuat cho Zimbo.exe: 0 do. " +
        "Neu nhap nhay thi thu 1-2 do."
    )]
    [Range(0f, 10f)]
    [SerializeField] private float directionSwitchMargin = 0f;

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
    private string currentAnimation;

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
                bodyAnimator = body.GetComponent<Animator>();
        }

        if (visual)
            baseVisualRotation = visual.localRotation;

        AimPointWorld = transform.position + Vector3.back;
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

        Ray ray = gameplayCamera.ScreenPointToRay(
            mousePosition
        );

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

        float currentCenter =
            GetSectorCenter(FacingDirection);

        float difference = Mathf.Abs(
            Mathf.DeltaAngle(
                currentCenter,
                aimAngle
            )
        );

        if (difference > 45f + directionSwitchMargin)
            FacingDirection = nearestDirection;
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

        DesiredYawRelativeToSprite = targetYaw;

        // Ap dung goc ngay lap tuc, khong Lerp.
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

    private void UpdateBodyAnimation()
    {
        if (!bodyAnimator)
            return;

        bool moving =
            movementInput.sqrMagnitude > 0.0001f;

        string animationName =
            (moving ? "Run_" : "Idle_") +
            FacingDirection +
            "_NoHands";

        if (animationName == currentAnimation)
            return;

        int stateHash =
            Animator.StringToHash(animationName);

        if (!bodyAnimator.HasState(0, stateHash))
        {
            string fallback =
                (moving ? "Run_" : "Idle_") +
                FacingDirection;

            int fallbackHash =
                Animator.StringToHash(fallback);

            if (!bodyAnimator.HasState(0, fallbackHash))
                return;

            animationName = fallback;
        }

        currentAnimation = animationName;

        bodyAnimator.Play(
            animationName,
            0,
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
