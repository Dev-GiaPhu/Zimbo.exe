
using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(CharacterController))]
public class ZimboPlayerMovement : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private Camera gameplayCamera;
    [SerializeField] private Transform visual;
    [SerializeField] private Animator bodyAnimator;

    [Header("Movement")]
    [SerializeField] private float moveSpeed = 4f;

    [Header("Body Aiming")]
    [Range(0f, 45f)]
    [SerializeField] private float maxVisualYaw = 35f;

    [SerializeField] private float turnSmoothness = 12f;
    [SerializeField] private bool invertVisualYaw = false;

    // Dữ liệu ngắm dùng chung cho Body, Weapon và đạn.
    public Vector3 AimPointWorld { get; private set; }

    public Vector3 AimDirectionWorldXZ { get; private set; }
        = Vector3.back;

    public string FacingDirection { get; private set; } = "Down";

    // Tổng góc cần xoay so với hướng Sprite hiện tại.
    public float DesiredYawRelativeToSprite { get; private set; }

    // Góc Body thực sự đã xoay.
    public float CurrentVisualYaw { get; private set; }

    public Animator BodyAnimator => bodyAnimator;

    private CharacterController controller;
    private Quaternion baseVisualRotation;

    private string currentAnimation = "";
    private string lastDirection = "";

    private void Awake()
    {
        controller = GetComponent<CharacterController>();

        if (!gameplayCamera)
            gameplayCamera = Camera.main;

        if (visual)
            baseVisualRotation = visual.localRotation;

        AimPointWorld = transform.position + Vector3.back;
    }

    private void Update()
    {
        if (!gameplayCamera)
            return;

        UpdateMovement();
        UpdateMouseAim();
        UpdateFacingAndRotation();
    }

    // =========================================
    // MOVEMENT
    // =========================================

    private void UpdateMovement()
    {
        Vector2 input = ReadMovementInput();

        Vector3 forward = gameplayCamera.transform.forward;
        Vector3 right = gameplayCamera.transform.right;

        forward.y = 0f;
        right.y = 0f;

        forward.Normalize();
        right.Normalize();

        Vector3 movement =
            forward * input.y +
            right * input.x;

        movement = Vector3.ClampMagnitude(movement, 1f);

        controller.SimpleMove(movement * moveSpeed);
    }

    // =========================================
    // MOUSE AIM - WORLD XZ
    // =========================================

    private void UpdateMouseAim()
    {
        if (Mouse.current == null)
            return;

        Vector2 mousePosition =
            Mouse.current.position.ReadValue();

        // Ray từ camera xuyên qua con trỏ chuột.
        Ray ray = gameplayCamera.ScreenPointToRay(
            mousePosition
        );

        // Mặt phẳng XZ đi qua Player.
        Plane aimPlane = new Plane(
            Vector3.up,
            transform.position
        );

        if (!aimPlane.Raycast(ray, out float distance))
            return;

        if (distance < 0f)
            return;

        // Điểm chuột thực tế trên mặt đất.
        Vector3 hitPoint = ray.GetPoint(distance);

        Vector3 direction = hitPoint - transform.position;
        direction.y = 0f;

        if (direction.sqrMagnitude < 0.0001f)
            return;

        AimPointWorld = hitPoint;
        AimDirectionWorldXZ = direction.normalized;
    }

    // =========================================
    // DIRECTION + BODY AIMING
    // =========================================

    private void UpdateFacingAndRotation()
    {
        Vector2 aimXZ = new Vector2(
            AimDirectionWorldXZ.x,
            AimDirectionWorldXZ.z
        );

        string direction = DetermineDirection(aimXZ);
        FacingDirection = direction;

        Vector2 input = ReadMovementInput();

        bool isMoving = input.sqrMagnitude > 0.0001f;

        string animationName =
            (isMoving ? "Run_" : "Idle_") + direction;

        if (bodyAnimator &&
            currentAnimation != animationName)
        {
            currentAnimation = animationName;
            bodyAnimator.Play(animationName, 0, 0f);
        }

        // Góc ngắm thực tế trên mặt đất.
        float aimAngle = Mathf.Atan2(
            aimXZ.y,
            aimXZ.x
        ) * Mathf.Rad2Deg;

        // Góc trung tâm của Sprite.
        float spriteAngle = direction switch
        {
            "Right" => 0f,
            "Up"    => 90f,
            "Left"  => 180f,
            "Down"  => -90f,
            _       => 0f
        };

        // Sai lệch giữa Sprite và hướng ngắm thật.
        float difference = Mathf.DeltaAngle(
            spriteAngle,
            aimAngle
        );

        // Góc Y cần xoay để hướng về mục tiêu.
        DesiredYawRelativeToSprite = -difference;

        if (invertVisualYaw)
            DesiredYawRelativeToSprite *= -1f;

        // Body chỉ xoay trong giới hạn cho phép.
        float bodyTargetYaw = Mathf.Clamp(
            DesiredYawRelativeToSprite,
            -maxVisualYaw,
            maxVisualYaw
        );

        bool directionChanged =
            direction != lastDirection;

        if (directionChanged)
        {
            // Đổi Sprite: đặt góc mới NGAY LẬP TỨC.
            CurrentVisualYaw = bodyTargetYaw;
        }
        else
        {
            // Cùng Sprite: xoay mượt.
            float blend = 1f - Mathf.Exp(
                -turnSmoothness * Time.deltaTime
            );

            CurrentVisualYaw = Mathf.LerpAngle(
                CurrentVisualYaw,
                bodyTargetYaw,
                blend
            );
        }

        lastDirection = direction;

        if (visual)
        {
            visual.localRotation =
                baseVisualRotation *
                Quaternion.Euler(
                    0f,
                    CurrentVisualYaw,
                    0f
                );
        }
    }

    // =========================================
    // HELPERS
    // =========================================

    private static string DetermineDirection(Vector2 aim)
    {
        if (Mathf.Abs(aim.x) > Mathf.Abs(aim.y))
            return aim.x > 0f ? "Right" : "Left";

        return aim.y > 0f ? "Up" : "Down";
    }

    private static Vector2 ReadMovementInput()
    {
        if (Keyboard.current == null)
            return Vector2.zero;

        Keyboard kb = Keyboard.current;

        float x =
            (kb.dKey.isPressed ? 1f : 0f) -
            (kb.aKey.isPressed ? 1f : 0f);

        float y =
            (kb.wKey.isPressed ? 1f : 0f) -
            (kb.sKey.isPressed ? 1f : 0f);

        return Vector2.ClampMagnitude(
            new Vector2(x, y),
            1f
        );
    }

    // Hiển thị hướng ngắm thật trong Scene View.
    private void OnDrawGizmosSelected()
    {
        if (!Application.isPlaying)
            return;

        Gizmos.color = Color.cyan;

        Vector3 start = transform.position;
        start.y += 0.05f;

        Gizmos.DrawRay(
            start,
            AimDirectionWorldXZ * 4f
        );

        Gizmos.DrawSphere(
            AimPointWorld + Vector3.up * 0.05f,
            0.08f
        );
    }
}
