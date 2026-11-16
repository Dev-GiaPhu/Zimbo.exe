
using UnityEngine;

/// <summary>
/// Phản ứng hình ảnh và di chuyển khi Player mất HP.
///
/// Dùng sự kiện DamageTaken của ZimboPlayerHealth:
/// - Không sửa hệ thống HP hoặc Save/Load.
/// - Không thay recoil của vũ khí.
/// - Knockback dùng CharacterController và giảm tốc mượt.
/// - Nháy trắng bằng SpriteRenderer phủ lên Body/Weapon.
/// - Không chỉnh màu SpriteRenderer gốc.
/// - Khi chết, lập tức dừng hiệu ứng.
///
/// Hướng Knockback:
/// Ưu tiên Zimbo gần nhất đang thực hiện Attack.
/// Nếu không có, sử dụng hướng ngược hướng ngắm Player.
/// </summary>
[DisallowMultipleComponent]
[RequireComponent(typeof(ZimboPlayerHealth))]
[RequireComponent(typeof(CharacterController))]
[DefaultExecutionOrder(1200)]
public class ZimboPlayerDamageFeedback : MonoBehaviour
{
    [Header("1. Tham chiếu")]

    [Tooltip(
        "ZimboPlayerHealth trên GameObject Player.\n" +
        "Nhận DamageTaken mỗi khi HP thực sự giảm.\n" +
        "Để trống sẽ tự tìm trên Player."
    )]
    [SerializeField]
    private ZimboPlayerHealth playerHealth;

    [Tooltip(
        "CharacterController của Player.\n" +
        "Được dùng cho Knockback có kiểm tra va chạm.\n" +
        "Để trống sẽ tự tìm trên Player.\n" +
        "Không dùng Rigidbody để đẩy Player."
    )]
    [SerializeField]
    private CharacterController characterController;

    [Tooltip(
        "ZimboPlayerMovement trên GameObject Player.\n" +
        "Dùng hướng ngắm làm hướng Knockback dự phòng\n" +
        "khi không xác định được Zimbo tấn công.\n" +
        "Để trống sẽ tự tìm."
    )]
    [SerializeField]
    private ZimboPlayerMovement playerMovement;

    [Header("2. Sprite nháy trắng")]

    [Tooltip(
        "SpriteRenderer của thân Player tại Visual/Body.\n" +
        "Để trống sẽ tự tìm theo đường dẫn Visual/Body.\n" +
        "Hiệu ứng luôn sử dụng Sprite hiện tại của Animator.\n" +
        "Không thay Sprite, Material hoặc màu của Body gốc."
    )]
    [SerializeField]
    private SpriteRenderer bodyRenderer;

    [Tooltip(
        "SpriteRenderer của vũ khí tại Visual/Weapon.\n" +
        "Để trống sẽ tự tìm theo đường dẫn Visual/Weapon.\n" +
        "Chỉ sử dụng khi Flash Weapon bật.\n" +
        "Không thay đổi Weapon Data."
    )]
    [SerializeField]
    private SpriteRenderer weaponRenderer;

    [Tooltip(
        "Shader dùng tạo hình bóng trắng của Sprite.\n" +
        "Gán asset ZimboPlayerHitWhiteFlash.shader.\n" +
        "Nếu bỏ trống, script thử tìm shader theo tên.\n" +
        "Nên gán trực tiếp để shader được giữ khi Build.\n" +
        "Không dùng material trắng nhân màu vì cách đó\n" +
        "không thể làm trắng hoàn toàn Sprite nhiều màu."
    )]
    [SerializeField]
    private Shader whiteFlashShader;

    [Header("3. Knockback khi nhận Damage")]

    [Tooltip(
        "Bật/tắt Knockback khi Player bị trừ HP.\n" +
        "Bật: đẩy Player ra xa Zimbo tấn công.\n" +
        "Tắt: chỉ chạy hiệu ứng hình ảnh nếu được bật.\n" +
        "Không ảnh hưởng HP, Collider hay recoil khi bắn."
    )]
    [SerializeField]
    private bool enableDamageKnockback = true;

    [Tooltip(
        "Quãng đường Knockback tối đa khi không bị vật cản.\n" +
        "Đơn vị: Unity Unit. Giá trị thử: 0.65.\n" +
        "Tăng: Player bị đẩy xa hơn.\n" +
        "Giảm: Player bị đẩy ít hơn.\n" +
        "0: không dịch chuyển.\n" +
        "CharacterController vẫn kiểm tra va chạm."
    )]
    [Min(0f)]
    [SerializeField]
    private float knockbackDistance = 0.65f;

    [Tooltip(
        "Thời gian thực hiện một lần Knockback.\n" +
        "Đơn vị: giây. Giá trị thử: 0.22.\n" +
        "Tăng: cùng quãng đường nhưng đẩy chậm hơn.\n" +
        "Giảm: đẩy nhanh và mạnh hơn.\n" +
        "0: không thực hiện Knockback.\n" +
        "Thời gian kết thúc không tạo cú dừng đột ngột."
    )]
    [Min(0f)]
    [SerializeField]
    private float knockbackDuration = 0.22f;

    [Tooltip(
        "Độ mạnh giảm tốc trong lúc Knockback.\n" +
        "Giá trị thử: 1.5.\n" +
        "1: tốc độ giảm đều từ đầu đến cuối.\n" +
        "Lớn hơn 1: đẩy mạnh ở đầu, nhẹ dần ở cuối.\n" +
        "Chỉ thay đường cong tốc độ, không đổi tổng\n" +
        "quãng đường Knockback đã cấu hình."
    )]
    [Range(1f, 4f)]
    [SerializeField]
    private float knockbackDecelerationPower = 1.5f;

    [Tooltip(
        "Bán kính tìm Zimbo đang Attack khi Player mất HP.\n" +
        "Đơn vị: Unity Unit. Giá trị thử: 2.5.\n" +
        "Script chọn Zimbo đang Attack gần nhất để lấy\n" +
        "hướng đẩy ra xa nguồn tấn công.\n" +
        "Tăng nếu vũ khí Zimbo có Attack Range lớn hơn.\n" +
        "Nếu không tìm được, dùng hướng ngắm làm dự phòng.\n" +
        "Không thay tầm nhìn hay khả năng tấn công của AI."
    )]
    [Min(0.1f)]
    [SerializeField]
    private float attackerSearchRadius = 2.5f;

    [Header("4. Hiệu ứng nháy trắng")]

    [Tooltip(
        "Bật/tắt hiệu ứng nháy trắng trên Sprite Player.\n" +
        "Bật: tạo lớp Sprite trắng phủ thân Player.\n" +
        "Tắt: Player vẫn Knockback nếu Knockback bật.\n" +
        "Không ảnh hưởng hiệu ứng thanh HP."
    )]
    [SerializeField]
    private bool enableWhiteFlash = true;

    [Tooltip(
        "Có nháy trắng cả vũ khí đang cầm hay không.\n" +
        "Bật: Body và Weapon đều nháy trắng.\n" +
        "Tắt: chỉ Body nháy trắng.\n" +
        "Nếu Weapon đang ẩn thì không hiện thêm hình vũ khí."
    )]
    [SerializeField]
    private bool flashWeapon = true;

    [Tooltip(
        "Tổng thời gian hiệu ứng nháy trắng.\n" +
        "Đơn vị: giây. Giá trị thử: 0.3.\n" +
        "Tăng: hiệu ứng kéo dài hơn.\n" +
        "Giảm: hiệu ứng kết thúc nhanh hơn.\n" +
        "0: không phát hiệu ứng."
    )]
    [Min(0f)]
    [SerializeField]
    private float flashDuration = 0.3f;

    [Tooltip(
        "Số nhịp nháy trắng chính trong một hiệu ứng.\n" +
        "Giá trị thử: 2.\n" +
        "1: một nhịp sáng ban đầu.\n" +
        "2: nháy sáng rồi sáng lại một lần.\n" +
        "Tăng để nháy nhanh và nhiều hơn trong cùng thời gian."
    )]
    [Range(1, 8)]
    [SerializeField]
    private int flashCount = 2;

    [Tooltip(
        "Độ đậm tối đa của lớp Sprite trắng.\n" +
        "0: hoàn toàn trong suốt.\n" +
        "1: trắng toàn bộ phần Sprite không trong suốt.\n" +
        "Giá trị thử: 1.\n" +
        "Không sửa màu hay Alpha của SpriteRenderer gốc."
    )]
    [Range(0f, 1f)]
    [SerializeField]
    private float flashOpacity = 1f;

    [Tooltip(
        "Độ mạnh giảm dần cường độ nháy trắng.\n" +
        "Giá trị thử: 1.\n" +
        "1: độ sáng giảm tuyến tính về cuối.\n" +
        "Lớn hơn 1: hiệu ứng mờ nhanh hơn.\n" +
        "Kết thúc sẽ tắt hoàn toàn lớp Sprite trắng."
    )]
    [Range(0.1f, 4f)]
    [SerializeField]
    private float flashFadePower = 1f;

    [Header("5. Debug")]

    [Tooltip(
        "Bật ghi Console khi Player nhận Damage và kích hoạt\n" +
        "Knockback hoặc Flash.\n" +
        "Mặc định: tắt.\n" +
        "Chỉ bật khi kiểm thử để tránh nhiều Stack Trace."
    )]
    [SerializeField]
    private bool logDamageFeedback = false;

    private ZimboSpriteHitFlash bodyFlash;
    private ZimboSpriteHitFlash weaponFlash;

    private Material runtimeFlashMaterial;

    private readonly Collider[] nearbyColliders =
        new Collider[32];

    private Vector3 knockbackDirection;

    private float knockbackElapsed;
    private float flashElapsed;

    private bool knockbackActive;
    private bool flashActive;

    private void Awake()
    {
        if (!playerHealth)
            playerHealth = GetComponent<ZimboPlayerHealth>();

        if (!characterController)
        {
            characterController =
                GetComponent<CharacterController>();
        }

        if (!playerMovement)
        {
            playerMovement =
                GetComponent<ZimboPlayerMovement>();
        }

        if (!bodyRenderer)
        {
            Transform body = transform.Find("Visual/Body");

            if (body)
                bodyRenderer = body.GetComponent<SpriteRenderer>();
        }

        if (!weaponRenderer)
        {
            Transform weapon = transform.Find("Visual/Weapon");

            if (weapon)
                weaponRenderer = weapon.GetComponent<SpriteRenderer>();
        }
    }

    private void Start()
    {
        CreateFlashOverlays();
    }

    private void OnEnable()
    {
        if (playerHealth)
        {
            playerHealth.DamageTaken += OnDamageTaken;
            playerHealth.Died += OnPlayerDied;
        }
    }

    private void OnDisable()
    {
        if (playerHealth)
        {
            playerHealth.DamageTaken -= OnDamageTaken;
            playerHealth.Died -= OnPlayerDied;
        }

        StopAllFeedback();
    }

    /// <summary>
    /// Chỉ DamageTaken hợp lệ mới khởi động hiệu ứng.
    /// Heal hoặc SetMaxHealth không kích hoạt.
    /// </summary>
    private void OnDamageTaken(float damage)
    {
        if (damage <= 0f)
            return;

        if (enableDamageKnockback &&
            knockbackDistance > 0f &&
            knockbackDuration > 0f)
        {
            BeginKnockback();
        }

        if (enableWhiteFlash &&
            flashDuration > 0f)
        {
            flashElapsed = 0f;
            flashActive = true;
        }

        if (logDamageFeedback)
        {
            Debug.Log(
                "[Player Damage Feedback] -" + damage +
                " HP | Knockback: " + knockbackActive +
                " | Flash: " + flashActive,
                this
            );
        }
    }

    private void OnPlayerDied()
    {
        StopAllFeedback();
    }

    /// <summary>
    /// Chọn hướng ra xa Zimbo đang tấn công.
    /// Không đọc vị trí Player từ hệ thống Enemy AI.
    /// </summary>
    private void BeginKnockback()
    {
        knockbackDirection = FindKnockbackDirection();

        knockbackElapsed = 0f;

        knockbackActive =
            knockbackDirection.sqrMagnitude > 0.000001f;
    }

    private Vector3 FindKnockbackDirection()
    {
        Vector3 playerPosition = transform.position;

        int hitCount = Physics.OverlapSphereNonAlloc(
            playerPosition,
            Mathf.Max(0.1f, attackerSearchRadius),
            nearbyColliders,
            ~0,
            QueryTriggerInteraction.Ignore
        );

        ZimboEnemyAttack closestAttacker = null;
        float closestDistanceSqr = float.MaxValue;

        for (int i = 0; i < hitCount; i++)
        {
            Collider hit = nearbyColliders[i];

            if (!hit)
                continue;

            ZimboEnemyAttack candidate =
                hit.GetComponentInParent<ZimboEnemyAttack>();

            if (!candidate ||
                !candidate.isActiveAndEnabled ||
                !candidate.IsAttacking)
            {
                continue;
            }

            ZimboEnemyHealth enemyHealth =
                candidate.GetComponent<ZimboEnemyHealth>();

            if (enemyHealth && enemyHealth.IsDead)
                continue;

            Vector3 fromAttacker =
                playerPosition - candidate.transform.position;

            fromAttacker.y = 0f;

            float distanceSqr = fromAttacker.sqrMagnitude;

            if (distanceSqr <= 0.000001f ||
                distanceSqr >= closestDistanceSqr)
            {
                continue;
            }

            closestDistanceSqr = distanceSqr;
            closestAttacker = candidate;
        }

        if (closestAttacker)
        {
            Vector3 away =
                playerPosition - closestAttacker.transform.position;

            away.y = 0f;

            if (away.sqrMagnitude > 0.000001f)
                return away.normalized;
        }

        // Nguồn không phải Zimbo cận chiến,
        // hoặc không tìm thấy đối tượng tấn công.
        // Dùng hướng ngược hướng ngắm làm dự phòng.
        if (playerMovement)
        {
            Vector3 fallback =
                -playerMovement.AimDirectionWorldXZ;

            fallback.y = 0f;

            if (fallback.sqrMagnitude > 0.000001f)
                return fallback.normalized;
        }

        return Vector3.back;
    }

    /// <summary>
    /// Tiến độ quãng đường với vận tốc giảm mượt về 0.
    /// Dùng chênh lệch tiến độ giữa hai frame
    /// để không phụ thuộc FPS và không khựng cuối đòn.
    /// </summary>
    private float EvaluateKnockbackProgress(float t)
    {
        t = Mathf.Clamp01(t);

        return 1f - Mathf.Pow(
            1f - t,
            Mathf.Max(1f, knockbackDecelerationPower) + 1f
        );
    }

    private void Update()
    {
        if (!playerHealth ||
            !playerHealth.IsInitialized ||
            playerHealth.IsDead)
        {
            StopAllFeedback();
            return;
        }

        UpdateKnockback();
    }

    private void UpdateKnockback()
    {
        if (!knockbackActive)
            return;

        if (!characterController ||
            !characterController.enabled)
        {
            knockbackActive = false;
            return;
        }

        float duration = Mathf.Max(
            0.001f,
            knockbackDuration
        );

        float previous = Mathf.Clamp01(
            knockbackElapsed / duration
        );

        float next = Mathf.Clamp01(
            (knockbackElapsed + Time.deltaTime) / duration
        );

        float distanceFraction =
            EvaluateKnockbackProgress(next) -
            EvaluateKnockbackProgress(previous);

        Vector3 displacement =
            knockbackDirection *
            knockbackDistance *
            Mathf.Max(0f, distanceFraction);

        // Chỉ đẩy theo mặt phẳng XZ.
        // CharacterController giữ va chạm với World.
        characterController.Move(displacement);

        knockbackElapsed += Time.deltaTime;

        if (knockbackElapsed >= duration)
            knockbackActive = false;
    }

    private void LateUpdate()
    {
        if (!flashActive)
        {
            SetFlashAlpha(0f);
            return;
        }

        if (!playerHealth ||
            playerHealth.IsDead ||
            !enableWhiteFlash ||
            flashDuration <= 0f)
        {
            StopFlash();
            return;
        }

        flashElapsed += Time.deltaTime;

        float t = Mathf.Clamp01(
            flashElapsed / Mathf.Max(0.001f, flashDuration)
        );

        // Đầu hiệu ứng sáng trắng ngay lập tức.
        // Các nhịp sau sáng/tắt theo Flash Count.
        float pulse = Mathf.Max(
            0f,
            Mathf.Cos(
                t * Mathf.PI * 2f * flashCount
            )
        );

        float fade = Mathf.Pow(
            1f - t,
            Mathf.Max(0.1f, flashFadePower)
        );

        float alpha =
            Mathf.Clamp01(flashOpacity * pulse * fade);

        SetFlashAlpha(alpha);

        if (t >= 1f)
            StopFlash();
    }

    /// <summary>
    /// Tạo overlay tại runtime.
    /// Không thay Renderer hoặc Animator của Player.
    /// </summary>
    private void CreateFlashOverlays()
    {
        if (!whiteFlashShader)
        {
            whiteFlashShader = Shader.Find(
                "Zimbo/PlayerHitWhiteFlashLit"
            );
        }

        if (!whiteFlashShader)
        {
            Debug.LogWarning(
                "[Player Damage Feedback] " +
                "Không tìm thấy shader Zimbo/PlayerHitWhiteFlash. " +
                "Knockback vẫn hoạt động nhưng không nháy trắng.",
                this
            );

            return;
        }

        runtimeFlashMaterial =
            new Material(whiteFlashShader);

        runtimeFlashMaterial.name =
            "M_PlayerHitWhiteFlash_Runtime";

        if (bodyRenderer)
        {
            bodyFlash = CreateOverlay(
                bodyRenderer,
                "FX_PlayerHitFlash_Body"
            );
        }

        if (weaponRenderer)
        {
            weaponFlash = CreateOverlay(
                weaponRenderer,
                "FX_PlayerHitFlash_Weapon"
            );
        }

        if (!bodyRenderer)
        {
            Debug.LogWarning(
                "[Player Damage Feedback] " +
                "Không tìm thấy SpriteRenderer Visual/Body.",
                this
            );
        }
    }

    private ZimboSpriteHitFlash CreateOverlay(
        SpriteRenderer source,
        string overlayName)
    {
        GameObject overlayObject = new GameObject(
            overlayName
        );

        Transform overlayTransform = overlayObject.transform;

        overlayTransform.SetParent(
            source.transform,
            false
        );

        overlayTransform.localPosition = Vector3.zero;
        Camera overlayCamera = Camera.main;
        if (overlayCamera)
            overlayTransform.position -=
                overlayCamera.transform.forward * 0.01f;
        overlayTransform.localRotation = Quaternion.identity;
        overlayTransform.localScale = Vector3.one;

        SpriteRenderer overlayRenderer =
            overlayObject.AddComponent<SpriteRenderer>();

        overlayRenderer.sharedMaterial =
            runtimeFlashMaterial;

        overlayRenderer.enabled = false;

        return new ZimboSpriteHitFlash(
            source,
            overlayRenderer
        );
    }

    private void SetFlashAlpha(float alpha)
    {
        if (bodyFlash != null)
            bodyFlash.Update(alpha);

        if (weaponFlash != null)
        {
            weaponFlash.Update(
                flashWeapon ? alpha : 0f
            );
        }
    }

    private void StopFlash()
    {
        flashActive = false;
        flashElapsed = 0f;
        SetFlashAlpha(0f);
    }

    private void StopAllFeedback()
    {
        knockbackActive = false;
        knockbackElapsed = 0f;
        StopFlash();
    }

    private void OnDestroy()
    {
        if (!runtimeFlashMaterial)
            return;

        if (Application.isPlaying)
            Destroy(runtimeFlashMaterial);
        else
            DestroyImmediate(runtimeFlashMaterial);
    }

    private void OnValidate()
    {
        knockbackDistance =
            Mathf.Max(0f, knockbackDistance);

        knockbackDuration =
            Mathf.Max(0f, knockbackDuration);

        knockbackDecelerationPower =
            Mathf.Clamp(knockbackDecelerationPower, 1f, 4f);

        attackerSearchRadius =
            Mathf.Max(0.1f, attackerSearchRadius);

        flashDuration =
            Mathf.Max(0f, flashDuration);

        flashCount =
            Mathf.Clamp(flashCount, 1, 8);

        flashOpacity =
            Mathf.Clamp01(flashOpacity);

        flashFadePower =
            Mathf.Clamp(flashFadePower, 0.1f, 4f);
    }

    /// <summary>
    /// Liên kết SpriteRenderer nguồn và overlay trắng.
    /// Đồng bộ Sprite của Animator ngay trong LateUpdate.
    /// </summary>
    private sealed class ZimboSpriteHitFlash
    {
        private readonly SpriteRenderer source;
        private readonly SpriteRenderer overlay;

        public ZimboSpriteHitFlash(
            SpriteRenderer source,
            SpriteRenderer overlay)
        {
            this.source = source;
            this.overlay = overlay;
        }

        public void Update(float alpha)
        {
            if (!source || !overlay)
                return;

            bool visible =
                alpha > 0.001f &&
                source.enabled &&
                source.gameObject.activeInHierarchy &&
                source.sprite != null;

            if (!visible)
            {
                overlay.enabled = false;
                return;
            }

            // Giữ nguyên animation, Flip, Sorting và hình dạng.
            overlay.sprite = source.sprite;

            overlay.flipX = source.flipX;
            overlay.flipY = source.flipY;

            overlay.drawMode = source.drawMode;
            overlay.size = source.size;

            overlay.sortingLayerID = 0;
            overlay.sortingOrder = 0;

            overlay.spriteSortPoint = source.spriteSortPoint;
            overlay.maskInteraction = source.maskInteraction;

            // Shader đọc alpha từ SpriteRenderer.color.
            overlay.color = new Color(
                1f,
                1f,
                1f,
                alpha
            );

            overlay.enabled = true;
        }
    }
}
