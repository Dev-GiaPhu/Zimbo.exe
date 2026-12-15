
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(CharacterController))]
[DefaultExecutionOrder(900)]
public class ZimboPlayerMovement : MonoBehaviour
{
    [Header("1. Tham chiếu")]

    [SerializeField]
    private Camera gameplayCamera;

    [SerializeField]
    private Transform visual;

    [SerializeField]
    private Animator bodyAnimator;

    [Tooltip("Vị trí thân nhân vật khi nằm, tính từ tâm chân giường, theo hướng giường (mét):\n" +
             "X = sang ngang giường (+ bên phải).\n" +
             "Y = độ cao (nệm 0.47, gối 0.53, mặt chăn 0.57: để giữa gối và chăn thì chỉ lộ đầu).\n" +
             "Z = dọc giường (+ về phía chân giường, - về phía gối).\n" +
             "Chỉnh được trực tiếp lúc đang nằm trong Play Mode.")]
    [SerializeField]
    private Vector3 sleepBodyOffset = new Vector3(0f, 0.545f, 0.35f);

    private Transform bodyVisual;
    private ZimboPlayerBodyFaceCamera bodyFaceCamera;
    private Quaternion bodyVisualRestRotation;
    private Vector3 bodyVisualRestPosition;
    private bool sleepingVisual;
    // Renderer súng / vật phẩm cầm tay đã bị ẩn khi ngủ (khôi phục khi xuống giường).
    private readonly System.Collections.Generic.List<Renderer> sleepHiddenRenderers =
        new System.Collections.Generic.List<Renderer>();

    [Tooltip(
        "PlayerEquipmentVisual trên Player: xác định đang cầm " +
        "súng hay tay không. Để trống sẽ tự tìm."
    )]
    [SerializeField]
    private PlayerEquipmentVisual playerEquipment;

    [Tooltip(
        "WeaponVisualDirection trong Visual/Weapon. " +
        "Dùng để đọc WeaponData đang trang bị."
    )]
    [SerializeField]
    private WeaponVisualDirection weaponVisual;

    [Header("2. Di chuyển")]

    [Tooltip(
        "Tốc độ di chuyển gốc khi tay không. " +
        "Khi cầm súng sẽ nhân hệ số trong WeaponData."
    )]
    [SerializeField]
    private float moveSpeed = 4f;

    /// <summary>
    /// Hệ số tốc độ do hệ thống khác đặt trên Server
    /// (đói/khát cạn, đang ăn uống...). 1 = bình thường.
    /// </summary>
    public float ExternalSpeedMultiplier { get; set; } = 1f;

    [Header("3. Cầm súng và bật lùi")]

    [Tooltip(
        "Bật/tắt recoil của Player khi bắn. " +
        "Không ảnh hưởng hệ số tốc độ khi cầm súng."
    )]
    [SerializeField]
    private bool enablePlayerRecoil = true;

    [Tooltip(
        "Bật log khi một phát bắn tạo recoil."
    )]
    [SerializeField]
    private bool logRecoil = false;

    [Tooltip(
        "Độ mạnh quá trình giảm tốc bật lùi. " +
        "1 = giảm tuyến tính về 0; " +
        "2 = giảm nhanh hơn ở đầu và nhẹ ở cuối. " +
        "Quãng đường và thời gian lấy từ WeaponData."
    )]
    [SerializeField]
    private float recoilDecelerationPower = 1f;

    [Header("4. Xoay Body 2.5D")]

    [Tooltip(
        "Góc xoay Y tối đa của Visual theo hướng ngắm."
    )]
    [SerializeField]
    private float maxVisualYaw = 30f;

    [Tooltip(
        "Đảo hướng xoay Y của Visual."
    )]
    [SerializeField]
    private bool invertVisualYaw = false;

    [Header("5. Chuyển hướng Sprite")]

    [Tooltip(
        "Khoảng góc bổ sung khi chuyển hướng Sprite. " +
        "0 = chuyển theo góc gần nhất."
    )]
    [SerializeField]
    private float directionSwitchMargin = 0f;

    [Header("6. Debug Animation")]

    [Tooltip(
        "Bật log khi Animator chuyển trạng thái."
    )]
    [SerializeField]
    private bool logAnimationChanges = false;

    public string FacingDirection
    {
        get;
        private set;
    } = "Down";

    public Vector3 AimDirectionWorldXZ
    {
        get;
        private set;
    } = Vector3.back;

    public Vector3 AimPointWorld
    {
        get;
        private set;
    }

    public float DesiredYawRelativeToSprite
    {
        get;
        private set;
    }

    public float CurrentVisualYaw
    {
        get;
        private set;
    }

    public Animator BodyAnimator => bodyAnimator;

    private CharacterController controller;
    private Quaternion baseVisualRotation;
    private Vector2 movementInput;
    private sealed class DashAfterimage
    {
        public GameObject root;
        public SpriteRenderer[] renderers;
        public float[] startAlpha;
        public Vector3 rootScale;
        public float age;
    }

    private readonly List<DashAfterimage> dashAfterimages =
        new List<DashAfterimage>();
    private SpriteRenderer[] dashSourceSprites;
    private ZimboOnlinePlayerProgression progression;
    private float dashUntil;
    private float nextDashAt;
    private float nextDashAfterimageAt;
    private const float DashDuration = 0.18f;
    private const float DashCooldown = 2.5f;
    private const float DashSpeedMultiplier = 2.4f;
    private const float ToxicCloudInterval = 0.08f;
    private float nextToxicCloudAt;
    // Bóng mờ khi lướt: bóng một màu (cyan → tím), mờ dần và thu nhỏ nhẹ.
    private const float DashAfterimageInterval = 0.04f;
    private const float DashAfterimageLifetime = 0.34f;
    private const float DashAfterimageAlpha = 0.55f;
    private static readonly Color DashGhostColorA = new Color(0.35f, 0.9f, 1f);
    private static readonly Color DashGhostColorB = new Color(0.75f, 0.45f, 1f);
    private static Material dashGhostMaterial;
    private int dashGhostIndex;

    private int activeAnimationHash;
    private string lastMissingAnimation = "";

    // Chỉ được cấp bởi ZimboOnlinePlayerBridge.
    // Dữ liệu điều khiển này KHÔNG chứa tốc độ hay vị trí.
    private ZimboOnlinePlayerBridge onlineBridge;
    private Vector3 networkMovement;
    private bool networkDash;
    private Vector3 networkAim = Vector3.back;

    // Mỗi phát có một tiến trình recoil độc lập.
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

        onlineBridge =
            GetComponent<ZimboOnlinePlayerBridge>();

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

        CacheBodyVisual();

        progression = GetComponent<ZimboOnlinePlayerProgression>();

        if (!playerEquipment)
            playerEquipment = GetComponent<PlayerEquipmentVisual>();

        if (!weaponVisual)
        {
            weaponVisual =
                GetComponentInChildren<WeaponVisualDirection>(
                    true
                );
        }

        if (visual)
            baseVisualRotation = visual.localRotation;

        AimPointWorld =
            transform.position + Vector3.back;
    }

    private void Update()
    {
        // Khi có Bridge, Player chỉ hoạt động
        // sau khi đã được NGO Spawn.
        if (onlineBridge)
        {
            if (!onlineBridge.IsSpawned)
                return;

            if (onlineBridge.IsServer)
            {
                // Chỉ Server được thực sự di chuyển.
                UpdateMovement();
            }
            else
            {
                // Client chỉ cập nhật animation.
                movementInput = new Vector2(
                    networkMovement.x,
                    networkMovement.z
                );

                UpdateDashAfterimages(networkDash);
            }

            ApplyNetworkAim();
        }
        else
        {
            // Giữ chế độ điều khiển cũ
            // cho Scene không dùng NGO.
            UpdateMovement();
            UpdateMouseAim();
        }

        UpdateFacingDirection();
        UpdateBodyAnimation();
        CalculateBodyYaw();
    }

    private void LateUpdate()
    {
        // Tư thế ngủ lấy theo trạng thái đồng bộ của Server (mọi máy, kể cả người vào sau).
        if (!sleepBuilder)
            sleepBuilder = GetComponent<ZimboOnlinePlayerBuilder>();

        bool sleepingNow = sleepBuilder && sleepBuilder.IsSleeping;
        if (sleepingNow != sleepingVisual)
        {
            SetSleepingVisual(sleepingNow);
            Debug.Log($"[Zimbo Sleep] Tư thế ngủ = {sleepingNow} (Body {(bodyVisual ? "OK" : "KHÔNG TÌM THẤY")}).");
        }

        if (sleepingVisual)
        {
            // Nằm yên trên giường: không xoay theo chuột, thân nằm ngang trên màn hình.
            HideHeldVisualsForSleep();
            ApplySleepPose();
            return;
        }

        if (onlineBridge && !onlineBridge.IsSpawned)
            return;

        ApplyBodyYawImmediately();
    }

    private ZimboOnlinePlayerBuilder sleepBuilder;

    private void ApplySleepPose()
    {
        if (visual)
            visual.localRotation = baseVisualRotation;

        CacheBodyVisual();
        Camera view = Camera.main;

        if (bodyVisual && view)
        {
            // Nằm phẳng trên mặt giường, đầu về phía gối (gối ở -Z cục bộ của giường),
            // xoay theo hướng giường đã đặt.
            float yaw = sleepBuilder ? sleepBuilder.SleepBedYaw : 0f;
            Vector3 headDir = Quaternion.Euler(0f, yaw, 0f) * Vector3.back;
            bodyVisual.rotation = Quaternion.LookRotation(Vector3.down, headDir);

            // Đặt thân theo 3 trục của giường (gốc Player nằm ngay trên tâm giường).
            Vector3 bedBase = transform.position - Vector3.up * ZimboOnlinePlayerBuilder.SleepRootLift;
            bodyVisual.position = bedBase + Quaternion.Euler(0f, yaw, 0f) * sleepBodyOffset;
        }
    }

    private void OnDisable()
    {
        recoilPulses.Clear();
        networkMovement = Vector3.zero;
    }

    /// <summary>
    /// Server nhận input đã kiểm tra từ Bridge.
    /// Client không thể gọi hàm này để tự di chuyển.
    /// </summary>
    public void SetAuthoritativeNetworkInput(
        Vector3 worldMovement,
        Vector3 aimDirection,
        bool dashing)
    {
        if (!onlineBridge ||
            !onlineBridge.IsSpawned ||
            !onlineBridge.IsServer)
        {
            return;
        }

        networkMovement =
            SanitizeWorldDirection(
                worldMovement,
                true
            );
        networkDash = dashing;

        Vector3 normalizedAim =
            SanitizeWorldDirection(
                aimDirection,
                false
            );

        if (normalizedAim.sqrMagnitude > 0.0001f)
            networkAim = normalizedAim;
    }

    /// <summary>
    /// Client nhận dữ liệu để hiển thị.
    /// Không thực hiện CharacterController.Move
    /// hoặc CharacterController.SimpleMove.
    /// </summary>
    public void SetClientNetworkVisualInput(
        Vector3 worldMovement,
        Vector3 aimDirection,
        bool dashing)
    {
        if (!onlineBridge ||
            !onlineBridge.IsSpawned ||
            onlineBridge.IsServer)
        {
            return;
        }

        networkMovement =
            SanitizeWorldDirection(
                worldMovement,
                true
            );
        networkDash = dashing;

        Vector3 normalizedAim =
            SanitizeWorldDirection(
                aimDirection,
                false
            );

        if (normalizedAim.sqrMagnitude > 0.0001f)
            networkAim = normalizedAim;
    }

    private static Vector3 SanitizeWorldDirection(
        Vector3 direction,
        bool allowZero)
    {
        if (float.IsNaN(direction.x) ||
            float.IsNaN(direction.y) ||
            float.IsNaN(direction.z) ||
            float.IsInfinity(direction.x) ||
            float.IsInfinity(direction.y) ||
            float.IsInfinity(direction.z))
        {
            return Vector3.zero;
        }

        direction.y = 0f;

        if (direction.sqrMagnitude < 0.0001f)
        {
            return allowZero
                ? Vector3.zero
                : Vector3.zero;
        }

        return Vector3.ClampMagnitude(direction, 1f);
    }

    private void ApplyNetworkAim()
    {
        Vector3 aim = networkAim;
        aim.y = 0f;

        if (aim.sqrMagnitude < 0.0001f)
            return;

        AimDirectionWorldXZ = aim.normalized;

        // Client và Server cùng tính điểm ngắm
        // cho việc hiển thị. Combat Online sau này
        // sẽ dùng hướng được Server xác nhận.
        AimPointWorld =
            transform.position +
            AimDirectionWorldXZ * 10f;
    }

    private WeaponData GetEquippedGun()
    {
        if (!playerEquipment)
        {
            playerEquipment =
                GetComponent<PlayerEquipmentVisual>();
        }

        if (!weaponVisual)
        {
            weaponVisual =
                GetComponentInChildren<WeaponVisualDirection>(
                    true
                );
        }

        if (!playerEquipment ||
            !playerEquipment.IsEquipped ||
            !weaponVisual ||
            !weaponVisual.gameObject.activeInHierarchy)
        {
            return null;
        }

        WeaponData data =
            weaponVisual.EquippedWeapon;

        return data && !data.IsMelee
            ? data
            : null;
    }

    /// <summary>
    /// API cũ cho ZimboWeaponCombat.
    /// Bắn chỉ tạo recoil, không làm giảm tốc chạy.
    /// </summary>
    public void ApplyShootingSlowdown()
    {
        ApplyWeaponRecoil();
    }

    /// <summary>
    /// Tạo bật lùi theo WeaponData.
    /// Trong Online, chỉ Server được áp dụng
    /// recoil vào chuyển động thực.
    /// </summary>
    public void ApplyWeaponRecoil()
    {
        if (!enablePlayerRecoil ||
            !isActiveAndEnabled)
        {
            return;
        }

        if (onlineBridge &&
            (!onlineBridge.IsSpawned ||
             !onlineBridge.IsServer))
        {
            return;
        }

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

        float pendingDistance = 0f;

        for (int i = 0; i < recoilPulses.Count; i++)
        {
            RecoilPulse pulse = recoilPulses[i];

            float progress = Mathf.Clamp01(
                pulse.elapsed / pulse.duration
            );

            pendingDistance +=
                pulse.distance *
                (1f - EvaluateRecoilProgress(progress));
        }

        float cap =
            gun.playerRecoilDistance *
            Mathf.Max(
                1f,
                gun.playerRecoilStackLimit
            );

        float allowedDistance = Mathf.Min(
            gun.playerRecoilDistance,
            Mathf.Max(
                0f,
                cap - pendingDistance
            )
        );

        if (allowedDistance <= 0.00001f)
            return;

        recoilPulses.Add(
            new RecoilPulse
            {
                direction = -aim.normalized,
                distance = allowedDistance,
                duration = gun.playerRecoilDuration,
                elapsed = 0f
            }
        );

        if (logRecoil)
        {
            Debug.Log(
                "[Zimbo Recoil] " +
                gun.weaponName +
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

    private float EvaluateRecoilProgress(float t)
    {
        t = Mathf.Clamp01(t);

        return 1f - Mathf.Pow(
            1f - t,
            Mathf.Max(
                1f,
                recoilDecelerationPower
            ) + 1f
        );
    }

    private Vector3 CalculateRecoilVelocity(
        float deltaTime)
    {
        if (deltaTime <= 0f ||
            recoilPulses.Count == 0)
        {
            return Vector3.zero;
        }

        Vector3 displacement = Vector3.zero;

        for (int i = recoilPulses.Count - 1;
             i >= 0;
             i--)
        {
            RecoilPulse pulse = recoilPulses[i];

            float from = Mathf.Clamp01(
                pulse.elapsed / pulse.duration
            );

            float to = Mathf.Clamp01(
                (pulse.elapsed + deltaTime) /
                pulse.duration
            );

            float traveled =
                EvaluateRecoilProgress(to) -
                EvaluateRecoilProgress(from);

            displacement +=
                pulse.direction *
                pulse.distance *
                traveled;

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
        Vector3 movement;

        if (onlineBridge)
        {
            // Hướng thế giới do Bridge đã nhận từ
            // Client và Server kiểm tra.
            movement = networkMovement;

            movementInput = new Vector2(
                movement.x,
                movement.z
            );
        }
        else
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

            movement =
                right * movementInput.x +
                forward * movementInput.y;
        }

        if (movement.sqrMagnitude > 1f)
            movement.Normalize();

        if (!onlineBridge || onlineBridge.IsOwner)
        {
            Keyboard keyboard = Keyboard.current;

            if (movement.sqrMagnitude > 0.01f &&
                keyboard != null &&
                keyboard.leftShiftKey.wasPressedThisFrame &&
                Time.time >= nextDashAt)
            {
                float cooldownMultiplier = progression ? progression.DashCooldownMultiplier : 1f;
                dashUntil = Time.time + DashDuration;
                nextDashAt = Time.time + DashCooldown * cooldownMultiplier;
                PlayDashEffect();
            }
        }

        bool dashing = networkDash || Time.time < dashUntil;
        UpdateDashAfterimages(dashing);

        // Thẻ Toxic Trail: Server thả khói độc dọc quãng lướt.
        if (dashing &&
            progression &&
            progression.ToxicDashDamagePerSecond > 0f &&
            Time.time >= nextToxicCloudAt)
        {
            nextToxicCloudAt = Time.time + ToxicCloudInterval;
            progression.SpawnToxicCloudServer(transform.position);
        }

        WeaponData gun = GetEquippedGun();

        float equippedSpeedMultiplier = gun
            ? Mathf.Clamp(
                gun.equippedMoveSpeedMultiplier,
                0.1f,
                1f
            )
            : 1f;

        Vector3 velocity =
            movement *
            moveSpeed *
            equippedSpeedMultiplier *
            Mathf.Clamp(ExternalSpeedMultiplier, 0f, 2f);

        if (dashing)
            velocity *= DashSpeedMultiplier * (progression ? progression.DashPowerMultiplier : 1f);

        velocity +=
            CalculateRecoilVelocity(Time.deltaTime);

        if (controller && controller.enabled)
            controller.SimpleMove(velocity);
    }

    /// <summary>Tạo các bóng mờ của nhân vật dọc theo quãng lướt.</summary>
    public void PlayDashEffect()
    {
        CreateDashAfterimage();
        nextDashAfterimageAt =
            Time.unscaledTime + DashAfterimageInterval;
    }

    public void SetSleepingVisual(bool sleeping)
    {
        sleepingVisual = sleeping;
        CacheBodyVisual();
        if (!bodyVisual)
            return;

        if (bodyFaceCamera)
            bodyFaceCamera.enabled = !sleeping;

        if (!sleeping)
        {
            bodyVisual.localRotation = bodyVisualRestRotation;
            bodyVisual.localPosition = bodyVisualRestPosition;
        }

        if (sleeping)
            HideHeldVisualsForSleep();
        else
            RestoreHeldVisualsAfterSleep();
    }

    /// <summary>
    /// Ẩn mọi Renderer trong Visual trừ thân nhân vật (súng, vật phẩm đang cầm, tay...).
    /// Dùng forceRenderingOff để không đụng tới enabled/SetActive của các script trang bị.
    /// </summary>
    private void HideHeldVisualsForSleep()
    {
        if (!visual)
            return;

        foreach (Renderer renderer in visual.GetComponentsInChildren<Renderer>(true))
        {
            if (!renderer || renderer.forceRenderingOff ||
                (bodyVisual && renderer.transform.IsChildOf(bodyVisual)))
            {
                continue;
            }

            renderer.forceRenderingOff = true;
            sleepHiddenRenderers.Add(renderer);
        }
    }

    private void RestoreHeldVisualsAfterSleep()
    {
        foreach (Renderer renderer in sleepHiddenRenderers)
        {
            if (renderer)
                renderer.forceRenderingOff = false;
        }

        sleepHiddenRenderers.Clear();

    }

    private void CacheBodyVisual()
    {
        if (bodyVisual || !visual)
            return;

        bodyVisual = visual.Find("Body");
        if (!bodyVisual)
            return;

        bodyVisualRestRotation = bodyVisual.localRotation;
        bodyVisualRestPosition = bodyVisual.localPosition;
        bodyFaceCamera = bodyVisual.GetComponent<ZimboPlayerBodyFaceCamera>();
    }

    private void UpdateDashAfterimages(bool dashing)
    {
        if (dashing && Time.unscaledTime >= nextDashAfterimageAt)
        {
            CreateDashAfterimage();
            nextDashAfterimageAt =
                Time.unscaledTime + DashAfterimageInterval;
        }

        for (int i = dashAfterimages.Count - 1; i >= 0; i--)
        {
            DashAfterimage image = dashAfterimages[i];
            image.age += Time.unscaledDeltaTime;
            float age01 = Mathf.Clamp01(
                image.age / DashAfterimageLifetime);
            float fade = 1f - Mathf.SmoothStep(0f, 1f, age01);

            if (image.root)
                image.root.transform.localScale = image.rootScale * Mathf.Lerp(1f, 0.88f, age01);

            for (int rendererIndex = 0;
                 rendererIndex < image.renderers.Length;
                 rendererIndex++)
            {
                SpriteRenderer renderer = image.renderers[rendererIndex];
                if (!renderer)
                    continue;

                Color color = renderer.color;
                color.a = image.startAlpha[rendererIndex] * fade;
                renderer.color = color;
            }

            if (fade <= 0f)
            {
                if (image.root)
                    Destroy(image.root);
                dashAfterimages.RemoveAt(i);
            }
        }
    }

    private void CreateDashAfterimage()
    {
        if (!visual)
            return;

        if (dashSourceSprites == null)
        {
            dashSourceSprites =
                visual.GetComponentsInChildren<SpriteRenderer>(true);
        }

        List<SpriteRenderer> sources =
            new List<SpriteRenderer>(dashSourceSprites.Length);
        foreach (SpriteRenderer source in dashSourceSprites)
        {
            if (source && source.enabled && source.sprite)
                sources.Add(source);
        }

        if (sources.Count == 0)
            return;

        GameObject root = new GameObject("Dash Afterimage");
        root.transform.position = transform.position;

        // Shader tô đặc theo màu đỉnh → bóng silhouette một màu, sạch hơn bản sao mờ.
        if (!dashGhostMaterial)
        {
            // Shader của dự án (Resources/Shaders) để có trong bản build.
            Shader solid = Resources.Load<Shader>("Shaders/ZimboSolidSilhouette");
            if (solid)
                dashGhostMaterial = new Material(solid) { name = "Dash Ghost (Runtime)" };
        }

        Color tint = Color.Lerp(DashGhostColorA, DashGhostColorB, (dashGhostIndex++ % 5) / 4f);

        DashAfterimage image = new DashAfterimage
        {
            root = root,
            renderers = new SpriteRenderer[sources.Count],
            startAlpha = new float[sources.Count]
        };

        for (int i = 0; i < sources.Count; i++)
        {
            SpriteRenderer source = sources[i];
            GameObject ghostObject = new GameObject("Sprite");
            Transform ghostTransform = ghostObject.transform;
            ghostTransform.SetParent(root.transform, false);
            ghostTransform.SetPositionAndRotation(
                source.transform.position,
                source.transform.rotation);
            ghostTransform.localScale = source.transform.lossyScale;

            SpriteRenderer ghost =
                ghostObject.AddComponent<SpriteRenderer>();
            ghost.sprite = source.sprite;
            ghost.sharedMaterial = dashGhostMaterial ? dashGhostMaterial : source.sharedMaterial;
            ghost.flipX = source.flipX;
            ghost.flipY = source.flipY;
            ghost.drawMode = source.drawMode;
            ghost.size = source.size;
            ghost.sortingLayerID = source.sortingLayerID;
            ghost.sortingOrder = source.sortingOrder - 2;
            ghost.maskInteraction = source.maskInteraction;

            Color color = tint;
            color.a = source.color.a * DashAfterimageAlpha;
            ghost.color = color;

            image.renderers[i] = ghost;
            image.startAlpha[i] = color.a;
        }

        image.rootScale = root.transform.localScale;
        dashAfterimages.Add(image);
    }

    private void OnDestroy()
    {
        foreach (DashAfterimage image in dashAfterimages)
        {
            if (image.root)
                Destroy(image.root);
        }

        dashAfterimages.Clear();
    }

    private void UpdateMouseAim()
    {
        if (!gameplayCamera ||
            Mouse.current == null)
        {
            return;
        }

        Vector2 mousePosition =
            Mouse.current.position.ReadValue();

        Ray ray =
            gameplayCamera.ScreenPointToRay(
                mousePosition
            );

        Plane groundPlane = new Plane(
            Vector3.up,
            transform.position
        );

        if (!groundPlane.Raycast(
            ray,
            out float distance) ||
            distance < 0f)
        {
            return;
        }

        Vector3 hitPoint =
            ray.GetPoint(distance);

        Vector3 direction =
            hitPoint - transform.position;

        direction.y = 0f;

        if (direction.sqrMagnitude < 0.0001f)
            return;

        AimDirectionWorldXZ =
            direction.normalized;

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

        float aimAngle =
            GetAimAngle(aim);

        float center =
            GetSectorCenter(FacingDirection);

        float difference = Mathf.Abs(
            Mathf.DeltaAngle(
                center,
                aimAngle
            )
        );

        if (difference >
            45f + directionSwitchMargin)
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
            !sleepingVisual && movementInput.sqrMagnitude > 0.0001f;

        string action =
            moving ? "Run_" : "Idle_";

        string preferredState =
            action +
            FacingDirection +
            "_NoHands";

        string fallbackState =
            action +
            FacingDirection;

        int stateHash =
            FindAnimatorState(preferredState);

        if (stateHash == 0)
            stateHash =
                FindAnimatorState(fallbackState);

        if (stateHash == 0)
        {
            if (lastMissingAnimation !=
                preferredState)
            {
                lastMissingAnimation =
                    preferredState;

                Debug.LogWarning(
                    "[Zimbo Animator] " +
                    "Không tìm thấy state: " +
                    preferredState +
                    " hoặc " +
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

        bodyAnimator.Play(
            stateHash,
            0,
            0f
        );

        if (logAnimationChanges)
        {
            Debug.Log(
                "[Zimbo Animator] Chuyển sang: " +
                preferredState,
                this
            );
        }
    }

    private int FindAnimatorState(
        string shortName)
    {
        if (!bodyAnimator ||
            bodyAnimator.layerCount == 0)
        {
            return 0;
        }

        string fullPath =
            bodyAnimator.GetLayerName(0) +
            "." +
            shortName;

        int hash =
            Animator.StringToHash(fullPath);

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

        float limitedDelta = Mathf.Clamp(
            delta,
            -45f,
            45f
        );

        float targetYaw =
            -(limitedDelta / 45f) *
            maxVisualYaw;

        if (invertVisualYaw)
            targetYaw = -targetYaw;

        DesiredYawRelativeToSprite =
            targetYaw;

        CurrentVisualYaw =
            targetYaw;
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

    private static string GetNearestDirection(
        Vector3 aim)
    {
        if (Mathf.Abs(aim.x) >
            Mathf.Abs(aim.z))
        {
            return aim.x >= 0f
                ? "Right"
                : "Left";
        }

        return aim.z >= 0f
            ? "Up"
            : "Down";
    }

    private static float GetSectorCenter(
        string direction)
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
        Keyboard keyboard =
            Keyboard.current;

        if (keyboard == null)
            return Vector2.zero;

        float horizontal =
            (keyboard.dKey.isPressed ||
             keyboard.rightArrowKey.isPressed
                ? 1f
                : 0f)
            -
            (keyboard.aKey.isPressed ||
             keyboard.leftArrowKey.isPressed
                ? 1f
                : 0f);

        float vertical =
            (keyboard.wKey.isPressed ||
             keyboard.upArrowKey.isPressed
                ? 1f
                : 0f)
            -
            (keyboard.sKey.isPressed ||
             keyboard.downArrowKey.isPressed
                ? 1f
                : 0f);

        return Vector2.ClampMagnitude(
            new Vector2(
                horizontal,
                vertical
            ),
            1f
        );
    }

    private void OnValidate()
    {
        moveSpeed =
            Mathf.Max(0f, moveSpeed);

        recoilDecelerationPower =
            Mathf.Clamp(
                recoilDecelerationPower,
                1f,
                3f
            );

        maxVisualYaw =
            Mathf.Clamp(
                maxVisualYaw,
                0f,
                45f
            );

        directionSwitchMargin =
            Mathf.Clamp(
                directionSwitchMargin,
                0f,
                10f
            );
    }
}
