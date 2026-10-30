
using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(CharacterController))]
[DefaultExecutionOrder(900)]
public class ZimboPlayerMovement : MonoBehaviour
{
    [Header("1. Tham chiếu")]

    [SerializeField] private Camera gameplayCamera;
    [SerializeField] private Transform visual;
    [SerializeField] private Animator bodyAnimator;

    [Header("2. Di chuyển")]

    [Min(0f)]
    [SerializeField] private float moveSpeed = 4f;

    [Header("3. Làm chậm khi bắn")]

    [Tooltip("0.85 = Player còn 85% tốc độ khi bắn.")]
    [Range(0.1f, 1f)]
    [SerializeField] private float shootingSpeedMultiplier = 0.85f;

    [Tooltip("Thời gian giảm tốc sau mỗi lần bắn.")]
    [Min(0f)]
    [SerializeField] private float shootingSlowDuration = 0.12f;

    [Header("4. Xoay Body 2.5D")]

    [Range(0f, 45f)]
    [SerializeField] private float maxVisualYaw = 30f;

    [SerializeField] private bool invertVisualYaw = false;

    [Header("5. Chuyển hướng Sprite")]

    [Range(0f, 10f)]
    [SerializeField] private float directionSwitchMargin = 0f;

    [Header("6. Debug Animation")]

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

    private int activeAnimationHash;
    private string lastMissingAnimation = "";

    private float shootingSlowUntil;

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

    public void ApplyShootingSlowdown()
    {
        shootingSlowUntil = Mathf.Max(
            shootingSlowUntil,
            Time.time + shootingSlowDuration
        );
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

        float speedMultiplier =
            Time.time < shootingSlowUntil
            ? shootingSpeedMultiplier
            : 1f;

        controller.SimpleMove(
            movement * moveSpeed * speedMultiplier
        );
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
        float center = GetSectorCenter(FacingDirection);

        float difference = Mathf.Abs(
            Mathf.DeltaAngle(center, aimAngle)
        );

        if (difference > 45f + directionSwitchMargin)
            FacingDirection = nearestDirection;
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
            stateHash = FindAnimatorState(fallbackState);

        if (stateHash == 0)
        {
            if (lastMissingAnimation != preferredState)
            {
                lastMissingAnimation = preferredState;

                Debug.LogWarning(
                    "[Zimbo Animator] Không tìm thấy state: " +
                    preferredState + " hoặc " +
                    fallbackState,
                    this
                );
            }

            return;
        }

        lastMissingAnimation = "";

        if (activeAnimationHash == stateHash)
            return;

        activeAnimationHash = stateHash;

        bodyAnimator.Play(stateHash, 0, 0f);

        if (logAnimationChanges)
        {
            Debug.Log(
                "[Zimbo Animator] Chuyển sang: " +
                preferredState,
                this
            );
        }
    }

    private int FindAnimatorState(string shortName)
    {
        if (!bodyAnimator ||
            bodyAnimator.layerCount == 0)
            return 0;

        string layerName =
            bodyAnimator.GetLayerName(0);

        string fullPath =
            layerName + "." + shortName;

        int hash = Animator.StringToHash(fullPath);

        return bodyAnimator.HasState(0, hash)
            ? hash
            : 0;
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
            return aim.x >= 0f ? "Right" : "Left";
        }

        return aim.z >= 0f ? "Up" : "Down";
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
