
using UnityEngine;
using UnityEngine.AI;

/// <summary>
/// M04 - First-Attack dùng chung cho Zimbo Small
/// và Zimbo Big.
///
/// Sprite Animation lấy từ ZimboEnemyVisualData.
/// Không lưu danh sách Sprite riêng tại Attack.
///
/// Quy tắc:
/// - Chỉ tấn công khi trực tiếp nhìn thấy Player.
/// - Đứng yên trong toàn bộ animation.
/// - Khóa hướng đánh từ khi bắt đầu.
/// - Kiểm tra phạm vi và góc tại Damage Frame.
/// - Mỗi đòn gây damage tối đa một lần.
/// - Damage thông thường không ngắt đòn.
/// - Knockback hợp lệ hoặc Death hủy đòn.
/// - Không gây sát thương cho Zimbo đồng loại.
///
/// Sửa lỗi:
/// - Sprite Attack được giữ ổn định trong mỗi frame.
/// - Visual không được ghi đè bằng Idle/Walk.
/// - Camera Face dùng hướng đánh đã khóa.
/// - Không tự reset animation khi Player dịch chuyển.
///
/// M04/2.2:
/// - Zimbo Big thực hiện 3 First -> 1 Second.
/// - Second-Attack tạo sóng nện đất lan theo thời gian.
/// - Damage khi sóng chạm Player.
/// - Hất tung Rigidbody và CharacterController hợp lệ.
/// - Đòn bị ngắt không được tính hoàn tất combo.
///
/// Tooltip:
/// - Không dùng MinAttribute hoặc RangeAttribute.
/// - Giới hạn giá trị được bảo vệ bằng OnValidate.
/// </summary>
[DisallowMultipleComponent]
[DefaultExecutionOrder(300)]
[RequireComponent(typeof(ZimboEnemyMovement))]
[RequireComponent(typeof(ZimboEnemyVisual))]
[RequireComponent(typeof(ZimboEnemyHealth))]
[RequireComponent(typeof(CharacterController))]
[RequireComponent(typeof(NavMeshAgent))]
public class ZimboEnemyAttack : MonoBehaviour
{
    [Header("1. Attack Settings")]

    [Tooltip(
        "Bật hoặc tắt khả năng First-Attack của Zimbo.\n" +
        "Áp dụng cho Small và Big khi sử dụng component này.\n" +
        "Bật: được tấn công khi trực tiếp thấy Player và đủ gần.\n" +
        "Tắt: chỉ Movement và Awareness hoạt động.\n" +
        "Không thay đổi Sprite trong Visual Data."
    )]
    [SerializeField]
    private bool enableAttack = true;

    [Tooltip(
        "Khoảng cách tối đa để bắt đầu và gây sát thương cận chiến.\n" +
        "Đơn vị: Unity Unit.\n" +
        "Giá trị mặc định thử nghiệm: 1.05.\n" +
        "Cần phù hợp Stopping Distance của Movement.\n" +
        "Tăng để đánh từ xa hơn; giảm để đánh gần hơn.\n" +
        "Tại Damage Frame kiểm tra lại khoảng cách này.\n" +
        "Player né ra ngoài vùng sẽ không nhận damage."
    )]
    [SerializeField]
    private float attackRange = 1.05f;

    [Tooltip(
        "Góc mở toàn phần của vùng đánh cận chiến.\n" +
        "Đơn vị: độ.\n" +
        "90: góc 45 độ mỗi bên.\n" +
        "180: nửa vòng tròn phía trước.\n" +
        "360: toàn bộ xung quanh.\n" +
        "Mặc định: 100 độ.\n" +
        "Góc đánh tính theo hướng đã khóa khi bắt đầu animation.\n" +
        "Player né ra ngoài góc tại Damage Frame sẽ không mất HP."
    )]
    [SerializeField]
    private float attackAngle = 100f;

    [Tooltip(
        "Sát thương First-Attack gây cho Player.\n" +
        "Đơn vị: HP.\n" +
        "Mặc định thử nghiệm: 10 HP.\n" +
        "Tăng để đòn mạnh hơn; giảm để đòn yếu hơn.\n" +
        "0: animation vẫn phát nhưng không gây damage.\n" +
        "Mỗi đòn chỉ được áp dụng sát thương một lần."
    )]
    [SerializeField]
    private float attackDamage = 10f;

    [Tooltip(
        "Khoảng cách thời gian tối thiểu giữa hai lần BẮT ĐẦU đánh.\n" +
        "Đơn vị: giây.\n" +
        "Mặc định: 1.2 giây.\n" +
        "Tăng để đánh thưa hơn; giảm để đánh thường xuyên hơn.\n" +
        "0: không có khoảng nghỉ do cooldown.\n" +
        "Đòn mới vẫn không bắt đầu khi animation cũ đang chạy.\n" +
        "Không làm thay đổi Attack Frames Per Second."
    )]
    [SerializeField]
    private float attackCooldown = 1.2f;

    [Header("2. Animation Timing")]

    [Tooltip(
        "Tốc độ phát các frame First-Attack từ Visual Data.\n" +
        "Đơn vị: frame/giây.\n" +
        "Mặc định thử nghiệm: 12 FPS.\n" +
        "Small có 4 frame; Big có 8 frame First-Attack.\n" +
        "Tăng để animation đánh nhanh hơn.\n" +
        "Giảm để animation đánh chậm hơn.\n" +
        "Thời lượng = số Sprite / FPS.\n" +
        "Không ảnh hưởng FPS của Idle, Walk hoặc Death."
    )]
    [SerializeField]
    private float attackFramesPerSecond = 12f;

    [Tooltip(
        "Frame kiểm tra sát thương trong First-Attack.\n" +
        "Đếm từ 1, không phải 0.\n" +
        "Small và Big có thể đặt Damage Frame khác nhau.\n" +
        "Mặc định thử nghiệm: 2.\n" +
        "Cần chỉnh đúng khoảnh khắc Sprite chạm Player.\n" +
        "Nếu nhập lớn hơn tổng frame, dùng frame cuối.\n" +
        "Chỉ kiểm tra damage một lần trong mỗi đòn."
    )]
    [SerializeField]
    private int damageFrame = 2;

    [Header("3. Zimbo Big: Combo va Second-Attack")]

    [Tooltip(
        "Chỉ bật trên PF_ZimboBig. Small V1 không sử dụng.\n" +
        "Sau số First-Attack HOÀN TẤT cấu hình,\n" +
        "Big phát một Second-Attack nện đất."
    )]
    [SerializeField]
    private bool enableSecondAttack = false;

    [Tooltip(
        "Số First-Attack hoàn tất trước một Second-Attack.\n" +
        "Mặc định Big: 3.\n" +
        "Đòn bị ngắt không tính combo.\n" +
        "Second-Attack hoàn tất sẽ đặt lại bộ đếm."
    )]
    [SerializeField]
    private int firstAttacksPerCombo = 3;

    [Tooltip(
        "Tốc độ animation Second-Attack.\n" +
        "Đơn vị: frame/giây.\n" +
        "Sprite Zimbo Big có 15 frame mỗi hướng.\n" +
        "Không thay đổi tốc độ First-Attack."
    )]
    [SerializeField]
    private float secondAttackFramesPerSecond = 15f;

    [Tooltip(
        "FRAME BẮT ĐẦU PHÁT SÓNG XUNG KÍCH.\n" +
        "Đếm từ 1, không phải 0.\n" +
        "Ví dụ 9: tại frame thứ 9, Big tạo sóng.\n" +
        "Sát thương không xảy ra tức thời trong cả vùng.\n" +
        "Player chỉ mất HP khi mép sóng chạm Collider.\n" +
        "Cần chỉnh theo đúng frame Big nện xuống đất."
    )]
    [SerializeField]
    private int secondAttackImpactFrame = 9;

    [Tooltip(
        "Sát thương khi mép sóng chạm Player.\n" +
        "Đơn vị: HP.\n" +
        "Không gây ngay cho toàn bộ vòng tròn ở frame Impact.\n" +
        "Một lần phát sóng chỉ gây một hit lên Player.\n" +
        "0: sóng không gây sát thương nhưng vẫn có lực hất."
    )]
    [SerializeField]
    private float secondAttackDamage = 20f;

    [Tooltip(
        "Bán kính tối đa của sóng đất.\n" +
        "Đơn vị: Unity Unit.\n" +
        "Giá trị thử nghiệm: 3.5.\n" +
        "Đối tượng ở ngoài bán kính không bị tác động.\n" +
        "Không ảnh hưởng phạm vi First-Attack."
    )]
    [SerializeField]
    private float shockwaveRadius = 3.5f;

    [Tooltip(
        "Thời gian sóng lan từ tâm ra bán kính tối đa.\n" +
        "Đơn vị: giây.\n" +
        "Giá trị thử nghiệm: 0.55.\n" +
        "Giảm để sóng di chuyển nhanh hơn.\n" +
        "Tăng để sóng lan chậm hơn."
    )]
    [SerializeField]
    private float shockwaveTravelSeconds = 0.55f;

    [Tooltip(
        "Nửa độ dày vùng hit ở mép sóng.\n" +
        "Đơn vị: Unity Unit.\n" +
        "Dùng để kiểm tra Player khi FPS thấp.\n" +
        "Tăng sẽ làm vùng tiếp xúc dễ trúng hơn.\n" +
        "Không thay đổi bán kính tối đa."
    )]
    [SerializeField]
    private float shockwaveHitBand = 0.25f;

    [Header("4. Zimbo Big: Hieu ung song")]

    [Tooltip(
        "Bề rộng viền sóng nhìn thấy.\n" +
        "Đơn vị: Unity Unit.\n" +
        "Không thay đổi vùng gây damage.\n" +
        "Tăng để viền sóng dày hơn."
    )]
    [SerializeField]
    private float shockwaveVisualWidth = 0.12f;

    [Tooltip(
        "Độ cao viền sóng so với chân Zimbo.\n" +
        "Đơn vị: Unity Unit.\n" +
        "Tăng nếu viền bị chìm dưới nền.\n" +
        "Không ảnh hưởng độ cao hất tung."
    )]
    [SerializeField]
    private float shockwaveVisualHeight = 0.08f;

    [Tooltip(
        "Màu và độ trong suốt của vòng sóng lan.\n" +
        "Hiệu ứng giảm alpha về cuối.\n" +
        "Không làm thay đổi sát thương hoặc lực hất."
    )]
    [SerializeField]
    private Color shockwaveColor =
        new Color(0.85f, 0.70f, 0.40f, 0.85f);

    [Tooltip(
        "Màu hạt đất văng dọc theo mép sóng.\n" +
        "Không ảnh hưởng sát thương hoặc lực hất.\n" +
        "Có thể chỉnh độc lập với màu viền sóng."
    )]
    [SerializeField]
    private Color dirtColor =
        new Color(0.45f, 0.30f, 0.16f, 0.9f);

    [Tooltip(
        "Số hạt đất văng mỗi giây.\n" +
        "Giá trị thử nghiệm: 60.\n" +
        "0: tắt hạt đất.\n" +
        "Sóng hình tròn, damage và lực hất vẫn hoạt động.\n" +
        "Giá trị được giới hạn từ 0 đến 300."
    )]
    [SerializeField]
    private int dirtParticlesPerSecond = 60;

    [Header("5. Zimbo Big: Luc hat tung")]

    [Tooltip(
        "Các Layer có thể bị sóng tác động.\n" +
        "Mặc định Everything.\n" +
        "Chỉ Collider thuộc Layer được chọn mới xét hit.\n" +
        "Collider tĩnh không có Rigidbody/CharacterController\n" +
        "sẽ không bị hất tung.\n" +
        "Hãy giữ Layer của Player trong danh sách."
    )]
    [SerializeField]
    private LayerMask shockwaveAffectedLayers = ~0;

    [Tooltip(
        "Vận tốc hất LÊN khi mép sóng chạm đối tượng.\n" +
        "Đơn vị: Unity Unit/giây.\n" +
        "Giá trị thử nghiệm: 6.5.\n" +
        "Tăng: vật thể bay lên cao hơn.\n" +
        "Giảm: vật thể chỉ nảy nhẹ khỏi mặt đất.\n" +
        "0: không có lực đẩy theo chiều lên."
    )]
    [SerializeField]
    private float shockwaveUpwardVelocity = 6.5f;

    [Tooltip(
        "Vận tốc hất NGANG, hướng ra xa tâm sóng.\n" +
        "Đơn vị: Unity Unit/giây.\n" +
        "Giá trị thử nghiệm: 1.5.\n" +
        "0: chỉ hất lên theo trục Y.\n" +
        "Không làm thay đổi bán kính sát thương."
    )]
    [SerializeField]
    private float shockwaveOutwardVelocity = 1.5f;

    [Tooltip(
        "Gia tốc trọng lực khi hất CharacterController.\n" +
        "Đơn vị: Unity Unit/giây bình phương.\n" +
        "Giá trị thử nghiệm: 18.\n" +
        "Lớn hơn: Player/Zimbo rơi nhanh hơn.\n" +
        "Nhỏ hơn: thời gian bay trên không dài hơn.\n" +
        "Không sửa trọng lực của Rigidbody."
    )]
    [SerializeField]
    private float shockwaveControllerGravity = 18f;

    [Tooltip(
        "Thời gian tối đa theo dõi một CharacterController\n" +
        "đang bay do sóng xung kích.\n" +
        "Đơn vị: giây.\n" +
        "Giá trị thử nghiệm: 2.\n" +
        "Đã chạm đất thì kết thúc sớm hơn.\n" +
        "Giới hạn này tránh giữ chuyển động vô hạn."
    )]
    [SerializeField]
    private float shockwaveMaxFlightSeconds = 2f;

    [Tooltip(
        "Độ cao tối đa so với mặt đất để Collider\n" +
        "được xem là tiếp xúc với sóng.\n" +
        "Đơn vị: Unity Unit.\n" +
        "Mặc định: 1.4.\n" +
        "Giúp tránh hất vật thể đang bay quá cao.\n" +
        "Tăng nếu collider Player hoặc vật thể lớn\n" +
        "không nhận được sóng ở mặt đất."
    )]
    [SerializeField]
    private float shockwaveContactHeight = 1.4f;

    [Header("6. Debug")]

    [Tooltip(
        "Bật ghi log khi bắt đầu, trúng, trượt,\n" +
        "bị ngắt hoặc hoàn tất Attack.\n" +
        "Không thay đổi damage hoặc animation.\n" +
        "Nên TẮT khi test nhiều Zimbo đồng thời.\n" +
        "Debug.Log kèm Stack Trace liên tục có thể\n" +
        "gây khựng hình trong Unity Editor."
    )]
    [SerializeField]
    private bool logAttackEvents = false;

    [Tooltip(
        "Vẽ Attack Range trong Scene View.\n" +
        "Khi đang đánh, đường đỏ thể hiện hướng đã khóa.\n" +
        "Vòng lớn thể hiện bán kính sóng tối đa.\n" +
        "Không tạo thêm Collider hay thay đổi Physics.\n" +
        "Chỉ dùng để kiểm thử."
    )]
    [SerializeField]
    private bool showDebugGizmos = true;

    /// <summary>
    /// True từ BeginAttack đến Finish/Cancel.
    /// Visual sử dụng cờ này để không ghi Idle/Walk
    /// đè lên Sprite đang phát của Attack.
    /// </summary>
    public bool IsAttacking { get; private set; }

    /// <summary>
    /// Hướng đánh trên mặt phẳng XZ, khóa từ đầu animation.
    /// ZimboEnemyVisual dùng để tiếp tục Camera Face.
    /// </summary>
    public Vector3 LockedDirection => lockedDirection;

    /// <summary>
    /// Hướng Sprite đã khóa: Down, Up, Left hoặc Right.
    /// Không cập nhật lại theo Player trong lúc đánh.
    /// </summary>
    public string LockedDirectionName => lockedDirectionName;

    /// <summary>
    /// True khi đang phát Second-Attack của Zimbo Big.
    /// </summary>
    public bool IsSecondAttack =>
        IsAttacking && usingSecondAttack;

    /// <summary>
    /// Số First-Attack đã hoàn tất trong combo.
    /// </summary>
    public int CompletedFirstAttacksInCombo =>
        completedFirstAttacks;

    private ZimboEnemyMovement movement;
    private ZimboEnemyVisual visual;
    private ZimboEnemyHealth health;

    private CharacterController controller;
    private NavMeshAgent agent;
    private SpriteRenderer spriteRenderer;

    private ZimboPlayerHealth targetHealth;
    private Transform attackTarget;

    // Chỉ tham chiếu mảng trong Visual Data tại runtime.
    // Không Serialize, không tạo mảng Sprite trong Inspector.
    private Sprite[] activeFrames;

    private Vector3 lockedDirection;
    private string lockedDirectionName = "Down";

    private float attackStartTime;
    private float nextAttackTime;

    private int currentFrame = -1;
    private int activeDamageFrame;
    private int attackSequence;

    private string currentHitKey;

    private bool damageChecked;
    private bool movementWasEnabled;
    private bool waitingForKnockback;
    private bool missingFramesWarningShown;

    // Combo và sóng chỉ dùng khi bật Second-Attack.
    private bool usingSecondAttack;
    private int completedFirstAttacks;
    private float activeFramesPerSecond;
    private ZimboGroundShockwave activeWave;

    private void Awake()
    {
        movement = GetComponent<ZimboEnemyMovement>();
        visual = GetComponent<ZimboEnemyVisual>();
        health = GetComponent<ZimboEnemyHealth>();

        controller = GetComponent<CharacterController>();
        agent = GetComponent<NavMeshAgent>();

        if (visual)
            spriteRenderer = visual.MainSpriteRenderer;

        if (!spriteRenderer)
        {
            spriteRenderer =
                GetComponentInChildren<SpriteRenderer>(true);
        }

        if (!movement ||
            !visual ||
            !health ||
            !controller ||
            !agent ||
            !spriteRenderer ||
            !visual.VisualData)
        {
            Debug.LogError(
                "[Zimbo M04] " + name +
                " thiếu component hoặc Visual Data. " +
                "Kiểm tra ZimboEnemyVisual và Prefab.",
                this
            );

            enabled = false;
        }
    }

    private void Update()
    {
        // Death có độ ưu tiên cao nhất.
        if (health.IsDead)
        {
            ClearAttack();
            waitingForKnockback = false;
            return;
        }

        // Khi bị Knockback hủy đòn, chờ cho
        // hiệu ứng đẩy kết thúc rồi mới bật lại Movement.
        if (waitingForKnockback)
        {
            if (health.IsKnockedBack)
                return;

            waitingForKnockback = false;
            RestoreMovement();
            return;
        }

        // Damage thông thường không hủy đòn.
        // Chỉ Knockback hợp lệ mới hủy.
        if (health.IsKnockedBack)
        {
            if (IsAttacking)
                CancelAttackForKnockback();

            return;
        }

        if (!enableAttack)
        {
            if (IsAttacking)
                InterruptAttack();

            return;
        }

        // Không cho Update khởi động lại animation
        // khi một animation Attack còn đang phát.
        if (IsAttacking)
            return;

        if (Time.time < nextAttackTime)
            return;

        if (!movement || !movement.enabled)
            return;

        // Chỉ cá thể thật sự nhìn thấy Player mới đánh.
        // Nhận cảnh báo hoặc đi theo đàn không đủ điều kiện.
        if (movement.CurrentMode !=
                ZimboEnemyMovement.AwarenessMode.Chasing ||
            !movement.CanSeePlayer)
        {
            return;
        }

        Transform candidate = movement.Target;

        if (!candidate)
            return;

        ZimboPlayerHealth candidateHealth =
            candidate.GetComponent<ZimboPlayerHealth>();

        if (!candidateHealth)
        {
            candidateHealth =
                candidate.GetComponentInParent<ZimboPlayerHealth>();
        }

        if (!candidateHealth ||
            !candidateHealth.IsInitialized ||
            candidateHealth.IsDead)
        {
            return;
        }

        Vector3 toPlayer = Flat(
            candidate.position - transform.position
        );

        if (toPlayer.magnitude > attackRange)
            return;

        BeginAttack(candidate, candidateHealth);
    }

    private void LateUpdate()
    {
        if (!IsAttacking)
            return;

        if (health.IsDead)
        {
            ClearAttack();
            return;
        }

        if (health.IsKnockedBack)
        {
            CancelAttackForKnockback();
            return;
        }

        if (activeFrames == null ||
            activeFrames.Length == 0)
        {
            FinishAttack();
            return;
        }

        float fps = Mathf.Max(
            0.1f,
            activeFramesPerSecond
        );

        float elapsed = Mathf.Max(
            0f,
            Time.time - attackStartTime
        );

        float duration = activeFrames.Length / fps;

        int frame = Mathf.Min(
            Mathf.FloorToInt(elapsed * fps),
            activeFrames.Length - 1
        );

        // Ghi nhớ frame đang phát để kiểm tra/debug.
        currentFrame = frame;

        // Giữ Sprite Attack trong toàn bộ thời lượng frame.
        // Visual không được ghi Idle/Walk đè lên.
        Sprite currentAttackSprite = activeFrames[frame];

        if (currentAttackSprite &&
            spriteRenderer.sprite != currentAttackSprite)
        {
            spriteRenderer.sprite = currentAttackSprite;
        }

        // Chỉ kiểm tra Impact một lần trong mỗi đòn.
        if (!damageChecked &&
            frame >= activeDamageFrame - 1)
        {
            if (usingSecondAttack)
            {
                // Frame này chỉ BẮT ĐẦU sóng.
                // Damage thực tế nằm ở mép sóng.
                damageChecked = true;
                SpawnShockwaveAtImpact();
            }
            else
            {
                ApplyDamageAtImpact();
            }
        }

        // Second-Attack đứng yên cho đến khi
        // animation và vòng sóng đều hoàn tất.
        bool waveFinished =
            !usingSecondAttack ||
            !activeWave ||
            activeWave.IsFinished;

        if (elapsed >= duration && waveFinished)
            FinishAttack();
    }

    private void BeginAttack(
        Transform target,
        ZimboPlayerHealth playerHealth)
    {
        if (!movement || !movement.enabled)
            return;

        // Khóa hướng ngay khi bắt đầu Attack.
        // Không cập nhật hướng khi Player chạy vòng qua.
        lockedDirection = Flat(
            movement.LookDirection
        );

        if (lockedDirection.sqrMagnitude < 0.0001f)
        {
            lockedDirection = Flat(
                target.position - transform.position
            );
        }

        if (lockedDirection.sqrMagnitude < 0.0001f)
            lockedDirection = Vector3.back;

        lockedDirection.Normalize();

        lockedDirectionName =
            GetDirectionName(lockedDirection);

        // Chỉ Big được dùng Second-Attack trong M04/2.2.
        bool isBigVisual =
            visual.VisualData.name.StartsWith("ZV_ZimboBig");

        usingSecondAttack =
            enableSecondAttack &&
            isBigVisual &&
            completedFirstAttacks >=
                Mathf.Max(1, firstAttacksPerCombo);

        // Mọi frame lấy từ đúng Visual Data.
        activeFrames = usingSecondAttack
            ? visual.VisualData.GetSecondAttackFrames(
                lockedDirectionName
            )
            : visual.VisualData.GetFirstAttackFrames(
                lockedDirectionName
            );

        if (activeFrames == null ||
            activeFrames.Length == 0)
        {
            if (!missingFramesWarningShown)
            {
                missingFramesWarningShown = true;

                Debug.LogError(
                    "[Zimbo M04] Thiếu " +
                    (usingSecondAttack
                        ? "Second-Attack "
                        : "First-Attack ") +
                    "hướng " + lockedDirectionName +
                    " trong Visual Data: " +
                    visual.VisualData.name,
                    this
                );
            }

            return;
        }

        attackTarget = target;
        targetHealth = playerHealth;

        attackSequence++;

        // Mỗi đòn một khóa riêng để PlayerHealth
        // không tính trùng sát thương.
        currentHitKey =
            GetInstanceID() +
            (usingSecondAttack
                ? "_SecondAttack_"
                : "_FirstAttack_") +
            attackSequence;

        activeDamageFrame = Mathf.Clamp(
            usingSecondAttack
                ? secondAttackImpactFrame
                : damageFrame,
            1,
            activeFrames.Length
        );

        activeFramesPerSecond = usingSecondAttack
            ? secondAttackFramesPerSecond
            : attackFramesPerSecond;

        attackStartTime = Time.time;

        nextAttackTime =
            Time.time + Mathf.Max(0f, attackCooldown);

        currentFrame = -1;
        damageChecked = false;
        IsAttacking = true;

        movementWasEnabled = movement.enabled;

        if (agent && agent.enabled && agent.isOnNavMesh)
        {
            agent.isStopped = true;

            if (agent.hasPath)
                agent.ResetPath();

            agent.nextPosition = transform.position;
        }

        if (controller && controller.enabled)
        {
            controller.SimpleMove(Vector3.zero);
        }

        // Giữ logic M04 đã hoạt động:
        // khóa Movement nhưng không tắt Controller/Agent.
        movement.enabled = false;

        if (logAttackEvents)
        {
            Debug.Log(
                "[Zimbo M04] " + name +
                (usingSecondAttack
                    ? " bắt đầu Second-Attack. Direction: "
                    : " bắt đầu First-Attack. Direction: ") +
                lockedDirectionName +
                " | Damage Frame: " + activeDamageFrame +
                " | Visual Data: " + visual.VisualData.name,
                this
            );
        }
    }

    private void ApplyDamageAtImpact()
    {
        // Đánh dấu trước khi kiểm tra,
        // không cho cùng đòn áp dụng damage hai lần.
        damageChecked = true;

        if (!attackTarget ||
            !targetHealth ||
            !targetHealth.IsInitialized ||
            targetHealth.IsDead ||
            attackDamage <= 0f)
        {
            LogMiss("Không còn Player hợp lệ.");
            return;
        }

        Vector3 toPlayer = Flat(
            attackTarget.position - transform.position
        );

        float distance = toPlayer.magnitude;

        if (distance > attackRange)
        {
            LogMiss("Player đã ra ngoài Attack Range.");
            return;
        }

        if (toPlayer.sqrMagnitude > 0.0001f)
        {
            float halfAngle = attackAngle * 0.5f;

            float actualAngle = Vector3.Angle(
                lockedDirection,
                toPlayer
            );

            if (actualAngle > halfAngle)
            {
                LogMiss("Player đã ra ngoài Attack Angle.");
                return;
            }
        }

        // First-Attack giữ nguyên cách gây damage cũ.
        bool applied = targetHealth.TakeDamage(
            attackDamage,
            currentHitKey
        );

        if (logAttackEvents)
        {
            Debug.Log(
                applied
                    ? "[Zimbo M04] " + name +
                      " đánh trúng Player: -" +
                      attackDamage + " HP."
                    : "[Zimbo M04] " +
                      "Player Health từ chối hit.",
                this
            );
        }
    }

    /// <summary>
    /// Bắt đầu sóng tại frame đã chọn.
    ///
    /// Không trực tiếp trừ HP ở đây:
    /// ZimboGroundShockwave sẽ kiểm tra tiếp xúc
    /// khi vòng sóng thực sự quét qua Collider.
    /// </summary>
    /// <summary>
    /// INT-DF-14: Client dựng sóng chỉ để hiển thị
    /// (không mục tiêu, không sát thương, không đẩy vật thể).
    /// </summary>
    public void ClientSpawnVisualShockwave(Vector3 impactPosition)
    {
        GameObject waveObject =
            new GameObject("ZimboBig_GroundShockwave_Visual");

        waveObject.transform.position = impactPosition;

        ZimboGroundShockwave wave =
            waveObject.AddComponent<ZimboGroundShockwave>();

        wave.Initialize(
            impactPosition,
            null,
            0,
            currentHitKey + "_Visual",
            shockwaveRadius,
            shockwaveTravelSeconds,
            shockwaveHitBand,
            shockwaveVisualWidth,
            shockwaveVisualHeight,
            shockwaveColor,
            dirtColor,
            dirtParticlesPerSecond,
            transform,
            0,
            shockwaveUpwardVelocity,
            shockwaveOutwardVelocity,
            shockwaveControllerGravity,
            shockwaveMaxFlightSeconds,
            shockwaveContactHeight
        );
    }

    /// <summary>Server, trước khi Spawn: nhân sát thương (ADV-DF-36).</summary>
    public void ApplyDamageMultiplier(float multiplier)
    {
        multiplier = Mathf.Max(0f, multiplier);
        attackDamage *= multiplier;
        secondAttackDamage *= multiplier;
    }

    private void SpawnShockwaveAtImpact()
    {
        Vector3 impactPosition = transform.position;

        // INT-DF-14: Client dựng sóng chỉ để hiển thị.
        ZimboOnlineEnemyBridge bridge = GetComponent<ZimboOnlineEnemyBridge>();

        if (bridge && bridge.IsSpawned && bridge.IsServer)
            bridge.ServerBroadcastShockwave(impactPosition);

        GameObject waveObject =
            new GameObject("ZimboBig_GroundShockwave");

        waveObject.transform.position = impactPosition;

        activeWave =
            waveObject.AddComponent<ZimboGroundShockwave>();

        activeWave.Initialize(
            impactPosition,
            targetHealth,
            secondAttackDamage,
            currentHitKey,
            shockwaveRadius,
            shockwaveTravelSeconds,
            shockwaveHitBand,
            shockwaveVisualWidth,
            shockwaveVisualHeight,
            shockwaveColor,
            dirtColor,
            dirtParticlesPerSecond,
            transform,
            shockwaveAffectedLayers,
            shockwaveUpwardVelocity,
            shockwaveOutwardVelocity,
            shockwaveControllerGravity,
            shockwaveMaxFlightSeconds,
            shockwaveContactHeight
        );

        if (logAttackEvents)
        {
            Debug.Log(
                "[Zimbo M04] " + name +
                " bắt đầu sóng tại frame " +
                activeDamageFrame + ".",
                this
            );
        }
    }

    private void FinishAttack()
    {
        if (!IsAttacking)
            return;

        bool finishedSecond = usingSecondAttack;

        // First-Attack phải hoàn tất mới cộng combo.
        // Second-Attack hoàn tất sẽ reset combo.
        if (finishedSecond)
        {
            completedFirstAttacks = 0;
        }
        else if (enableSecondAttack)
        {
            completedFirstAttacks = Mathf.Min(
                completedFirstAttacks + 1,
                Mathf.Max(1, firstAttacksPerCombo)
            );
        }

        // Không hủy các đối tượng đã bị hất tung.
        // Sóng đã quét hết, hạt đất được rơi tiếp.
        ClearAttack(false);
        RestoreMovement();

        if (logAttackEvents)
        {
            Debug.Log(
                "[Zimbo M04] " + name +
                (finishedSecond
                    ? " hoàn tất Second-Attack."
                    : " hoàn tất First-Attack. Combo: " +
                      completedFirstAttacks + "/" +
                      firstAttacksPerCombo),
                this
            );
        }
    }

    private void CancelAttackForKnockback()
    {
        if (!IsAttacking)
            return;

        // Hủy animation và sóng còn đang lan.
        // Đối tượng đã bị hất vẫn rơi tự nhiên.
        ClearAttack();

        waitingForKnockback = true;

        if (logAttackEvents)
        {
            Debug.Log(
                "[Zimbo M04] " + name +
                " bị Knockback ngắt Attack.",
                this
            );
        }
    }

    /// <summary>
    /// API cho Stun hoặc hiệu ứng ngắt đòn hợp lệ.
    /// Không tự tạo hệ thống Stun ở bước này.
    /// </summary>
    public void InterruptAttack()
    {
        if (!IsAttacking)
            return;

        ClearAttack();

        if (health && health.IsKnockedBack)
        {
            waitingForKnockback = true;
            return;
        }

        RestoreMovement();
    }

    /// <summary>
    /// Dọn trạng thái Attack và hủy sóng nếu cần.
    /// Không reset hướng khóa cuối cùng.
    /// </summary>
    private void ClearAttack(bool cancelWave = true)
    {
        if (cancelWave &&
            activeWave &&
            !activeWave.IsFinished)
        {
            activeWave.Cancel();
        }

        activeWave = null;
        usingSecondAttack = false;

        IsAttacking = false;
        damageChecked = true;
        currentFrame = -1;

        activeFrames = null;
        attackTarget = null;
        targetHealth = null;
        currentHitKey = null;
    }

    private void RestoreMovement()
    {
        if (health && health.IsDead)
            return;

        if (movement && movementWasEnabled)
            movement.enabled = true;

        if (agent && agent.enabled && agent.isOnNavMesh)
        {
            agent.nextPosition = transform.position;
            agent.isStopped = false;
        }

        movementWasEnabled = false;
        waitingForKnockback = false;
    }

    private static Vector3 Flat(Vector3 value)
    {
        value.y = 0f;
        return value;
    }

    private static string GetDirectionName(
        Vector3 direction)
    {
        if (Mathf.Abs(direction.x) >=
            Mathf.Abs(direction.z))
        {
            return direction.x >= 0f
                ? "Right"
                : "Left";
        }

        return direction.z >= 0f
            ? "Up"
            : "Down";
    }

    private void LogMiss(string reason)
    {
        if (!logAttackEvents)
            return;

        Debug.Log(
            "[Zimbo M04] " + name +
            " đánh trượt: " + reason,
            this
        );
    }

    private void OnDisable()
    {
        // Khi Attack bị vô hiệu hóa giữa animation,
        // không để Movement bị tắt vĩnh viễn.
        if (gameObject.activeInHierarchy &&
            movementWasEnabled &&
            health &&
            !health.IsDead)
        {
            RestoreMovement();
        }

        ClearAttack();
    }

    private void OnDrawGizmosSelected()
    {
        if (!showDebugGizmos)
            return;

        Gizmos.color = Color.yellow;

        Gizmos.DrawWireSphere(
            transform.position,
            Mathf.Max(0f, attackRange)
        );

        if (enableSecondAttack)
        {
            Gizmos.color =
                new Color(0.85f, 0.7f, 0.4f, 0.7f);

            Gizmos.DrawWireSphere(
                transform.position,
                Mathf.Max(0f, shockwaveRadius)
            );
        }

        if (IsAttacking)
        {
            Gizmos.color = Color.red;

            Gizmos.DrawLine(
                transform.position,
                transform.position +
                lockedDirection * attackRange
            );
        }
    }

    /// <summary>
    /// Giới hạn giá trị thay cho MinAttribute/RangeAttribute.
    /// Không thay đổi tên SerializedField và dữ liệu Prefab.
    /// </summary>
    private void OnValidate()
    {
        attackRange = Mathf.Max(
            0f,
            attackRange
        );

        attackAngle = Mathf.Clamp(
            attackAngle,
            0f,
            360f
        );

        attackDamage = Mathf.Max(
            0f,
            attackDamage
        );

        attackCooldown = Mathf.Max(
            0f,
            attackCooldown
        );

        attackFramesPerSecond = Mathf.Max(
            0.1f,
            attackFramesPerSecond
        );

        damageFrame = Mathf.Max(
            1,
            damageFrame
        );

        firstAttacksPerCombo = Mathf.Max(
            1,
            firstAttacksPerCombo
        );

        secondAttackFramesPerSecond = Mathf.Max(
            0.1f,
            secondAttackFramesPerSecond
        );

        secondAttackImpactFrame = Mathf.Max(
            1,
            secondAttackImpactFrame
        );

        secondAttackDamage = Mathf.Max(
            0f,
            secondAttackDamage
        );

        shockwaveRadius = Mathf.Max(
            0.01f,
            shockwaveRadius
        );

        shockwaveTravelSeconds = Mathf.Max(
            0.05f,
            shockwaveTravelSeconds
        );

        shockwaveHitBand = Mathf.Max(
            0f,
            shockwaveHitBand
        );

        shockwaveVisualWidth = Mathf.Max(
            0.01f,
            shockwaveVisualWidth
        );

        dirtParticlesPerSecond = Mathf.Clamp(
            dirtParticlesPerSecond,
            0,
            300
        );

        shockwaveUpwardVelocity = Mathf.Max(
            0f,
            shockwaveUpwardVelocity
        );

        shockwaveOutwardVelocity = Mathf.Max(
            0f,
            shockwaveOutwardVelocity
        );

        shockwaveControllerGravity = Mathf.Max(
            0.1f,
            shockwaveControllerGravity
        );

        shockwaveMaxFlightSeconds = Mathf.Max(
            0.1f,
            shockwaveMaxFlightSeconds
        );

        shockwaveContactHeight = Mathf.Max(
            0.1f,
            shockwaveContactHeight
        );
    }
}
