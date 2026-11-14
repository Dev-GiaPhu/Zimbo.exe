
using System.Collections.Generic;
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

    [Tooltip(
        "PlayerEquipmentVisual trên Player: xác định đang cầm súng hay tay không.\n" +
        "Để trống sẽ tự lấy trên cùng GameObject."
    )]
    [SerializeField] private PlayerEquipmentVisual playerEquipment;

    [Tooltip(
        "WeaponVisualDirection tại Player/Visual/Weapon: đọc WD đang cầm.\n" +
        "Để trống sẽ tự tìm, kể cả khi Weapon bị tắt."
    )]
    [SerializeField] private WeaponVisualDirection weaponVisual;

    [Header("2. Di chuyển")]

    [Tooltip(
        "Tốc độ di chuyển gốc khi tay không. " +
        "Khi cầm súng sẽ nhân hệ số trong WD."
    )]
    [Min(0f)]
    [SerializeField] private float moveSpeed = 4f;

    [Header("3. Cầm súng và bật lùi")]

    [Tooltip(
        "Bật/tắt recoil của Player khi bắn. " +
        "Không ảnh hưởng hệ số tốc độ khi đang cầm súng."
    )]
    [SerializeField] private bool enablePlayerRecoil = true;

    [Tooltip(
        "Bật log khi một phát bắn tạo recoil."
    )]
    [SerializeField] private bool logRecoil = false;

    [Tooltip(
        "Độ mạnh của quá trình giảm tốc bật lùi.\n" +
        "1 = tốc độ giảm tuyến tính từ đầu đến 0 khi hết thời gian.\n" +
        "2 = giảm nhanh hơn ở đầu, rất nhẹ ở cuối.\n" +
        "Khoảng cách và thời gian vẫn lấy riêng từ từng WD."
    )]
    [Range(1f, 3f)]
    [SerializeField] private float recoilDecelerationPower = 1f;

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

    // Mỗi phát bắn có tiến trình recoil riêng.
    // Bắn tiếp không reset thời gian của các phát trước.
    private struct RecoilPulse
    {
        public Vector3 direction;
        public float distance;
        public float duration;
        public float elapsed;
    }

    private readonly List<RecoilPulse> recoilPulses =
        new List<RecoilPulse>();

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

        if (!playerEquipment)
            playerEquipment = GetComponent<PlayerEquipmentVisual>();

        if (!weaponVisual)
        {
            weaponVisual =
                GetComponentInChildren<WeaponVisualDirection>(true);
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

    private void OnDisable()
    {
        // Không để recoil tiếp tục sau khi
        // Player bị vô hiệu hóa hoặc chết.
        recoilPulses.Clear();
    }

    private WeaponData GetEquippedGun()
    {
        if (!playerEquipment)
            playerEquipment = GetComponent<PlayerEquipmentVisual>();

        if (!weaponVisual)
        {
            weaponVisual =
                GetComponentInChildren<WeaponVisualDirection>(true);
        }

        if (!playerEquipment ||
            !playerEquipment.IsEquipped ||
            !weaponVisual ||
            !weaponVisual.gameObject.activeInHierarchy)
        {
            return null;
        }

        WeaponData data = weaponVisual.EquippedWeapon;

        return data && !data.IsMelee ? data : null;
    }

    /// <summary>
    /// API giữ tên cũ để tương thích ZimboWeaponCombat.
    /// Hiện chỉ kích hoạt recoil, không giảm tốc khi bắn.
    /// </summary>
    public void ApplyShootingSlowdown()
    {
        ApplyWeaponRecoil();
    }

    /// <summary>
    /// Tạo một đợt bật lùi theo WD.
    /// Mỗi phát giảm tốc độc lập, không reset các phát trước.
    /// </summary>
    public void ApplyWeaponRecoil()
    {
        if (!enablePlayerRecoil || !isActiveAndEnabled)
            return;

        WeaponData gun = GetEquippedGun();

        if (!gun ||
            gun.playerRecoilDistance <= 0f ||
            gun.playerRecoilDuration <= 0f)
        {
            return;
        }

        Vector3 aim = AimDirectionWorldXZ;
        aim.y = 0f;

        if (aim.sqrMagnitude < 0.000001f)
            return;

        // Tính tổng quãng recoil chưa thực hiện
        // để tuân thủ Stack Limit của WD.
        float pendingDistance = 0f;

        for (int i = 0; i < recoilPulses.Count; i++)
        {
            RecoilPulse pulse = recoilPulses[i];

            float progress = Mathf.Clamp01(
                pulse.elapsed / pulse.duration
            );

            pendingDistance += pulse.distance *
                (1f - EvaluateRecoilProgress(progress));
        }

        float cap = gun.playerRecoilDistance *
            Mathf.Max(1f, gun.playerRecoilStackLimit);

        float allowedDistance = Mathf.Min(
            gun.playerRecoilDistance,
            Mathf.Max(0f, cap - pendingDistance)
        );

        if (allowedDistance <= 0.00001f)
            return;

        // Lưu một recoil mới với thời gian riêng.
        recoilPulses.Add(new RecoilPulse
        {
            direction = -aim.normalized,
            distance = allowedDistance,
            duration = gun.playerRecoilDuration,
            elapsed = 0f
        });

        if (logRecoil)
        {
            Debug.Log(
                "[Zimbo Recoil] " + gun.weaponName +
                " | Quang duong=" +
                allowedDistance.ToString("F3") +
                " | Thoi gian=" +
                gun.playerRecoilDuration.ToString("F2") +
                " | Giam toc=" +
                recoilDecelerationPower.ToString("F2"),
                this
            );
        }
    }

    /// <summary>
    /// Trả về tỷ lệ quãng đường đã dịch chuyển.
    ///
    /// p = 1: tốc độ giảm tuyến tính từ đầu đến 0.
    /// p = 2: tốc độ giảm mạnh hơn ở đầu,
    ///        giảm rất nhẹ ở cuối.
    ///
    /// Vận tốc luôn tiến về 0 khi t tiến đến 1.
    /// </summary>
    private float EvaluateRecoilProgress(float t)
    {
        t = Mathf.Clamp01(t);

        return 1f - Mathf.Pow(
            1f - t,
            Mathf.Max(1f, recoilDecelerationPower) + 1f
        );
    }

    private Vector3 CalculateRecoilVelocity(float deltaTime)
    {
        if (deltaTime <= 0f || recoilPulses.Count == 0)
            return Vector3.zero;

        Vector3 displacement = Vector3.zero;

        // Mỗi recoil được cập nhật độc lập.
        for (int i = recoilPulses.Count - 1; i >= 0; i--)
        {
            RecoilPulse pulse = recoilPulses[i];

            float from = Mathf.Clamp01(
                pulse.elapsed / pulse.duration
            );

            float to = Mathf.Clamp01(
                (pulse.elapsed + deltaTime) / pulse.duration
            );

            // Tính đúng lượng dịch chuyển trong frame.
            // Không cắt vận tốc đột ngột ở frame cuối.
            float traveled =
                EvaluateRecoilProgress(to) -
                EvaluateRecoilProgress(from);

            displacement +=
                pulse.direction * pulse.distance * traveled;

            pulse.elapsed += deltaTime;

            if (pulse.elapsed >= pulse.duration)
            {
                recoilPulses.RemoveAt(i);
            }
            else
            {
                recoilPulses[i] = pulse;
            }
        }

        return displacement / deltaTime;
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

        WeaponData gun = GetEquippedGun();

        float equippedSpeedMultiplier = gun
            ? Mathf.Clamp(
                gun.equippedMoveSpeedMultiplier,
                0.1f,
                1f
            )
            : 1f;

        // Tốc độ đi bộ khi cầm súng lấy từ WD.
        // Recoil chỉ cộng một vận tốc bật lùi riêng.
        Vector3 velocity =
            movement * moveSpeed * equippedSpeedMultiplier;

        velocity += CalculateRecoilVelocity(Time.deltaTime);

        // Chỉ gọi SimpleMove một lần mỗi frame.
        controller.SimpleMove(velocity);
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

        if (!groundPlane.Raycast(ray, out float distance) ||
            distance < 0f)
        {
            return;
        }

        Vector3 hitPoint = ray.GetPoint(distance);
        Vector3 direction = hitPoint - transform.position;

        direction.y = 0f;

        if (direction.sqrMagnitude < 0.0001f)
            return;

        AimDirectionWorldXZ = direction.normalized;
        AimPointWorld = hitPoint;
    }

    private void UpdateFacingDirection()
    {
        Vector3 aim = AimDirectionWorldXZ;

        string nearestDirection = GetNearestDirection(aim);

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

        int stateHash = FindAnimatorState(preferredState);

        if (stateHash == 0)
            stateHash = FindAnimatorState(fallbackState);

        if (stateHash == 0)
        {
            if (lastMissingAnimation != preferredState)
            {
                lastMissingAnimation = preferredState;

                Debug.LogWarning(
                    "[Zimbo Animator] Không tìm thấy state: " +
                    preferredState + " hoặc " + fallbackState,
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
        if (!bodyAnimator || bodyAnimator.layerCount == 0)
            return 0;

        string fullPath =
            bodyAnimator.GetLayerName(0) + "." + shortName;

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
