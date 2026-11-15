
using UnityEngine;
using UnityEngine.AI;

/// <summary>
/// M04/1 - Zombie_Small First-Attack.
///
/// Sprite Animation được đọc trực tiếp từ
/// ZimboEnemyVisual.VisualData (ZV_ZimboSmall).
///
/// Không chứa Sprite[] hoặc nguồn Sprite Sheet riêng.
///
/// Gameplay:
/// - Chỉ đánh khi trực tiếp phát hiện Player.
/// - Dừng di chuyển trong animation.
/// - Khóa hướng đánh khi bắt đầu.
/// - Kiểm tra phạm vi/góc tại Damage Frame.
/// - Damage thường không ngắt animation.
/// - Knockback hợp lệ hủy đòn.
/// - Không gây damage cho Zimbo khác.
///
/// Zombie_Small Second-Attack không dùng trong V1.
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
        "Bật hoặc tắt khả năng First-Attack của Zombie_Small.\n" +
        "Bật: Zimbo đánh khi trực tiếp nhìn thấy Player và đủ gần.\n" +
        "Tắt: Zimbo vẫn sử dụng Movement và Awareness bình thường.\n" +
        "Không ảnh hưởng Sprite Animation được lưu trong Visual Data."
    )]
    [SerializeField] private bool enableAttack = true;

    [Tooltip(
        "Khoảng cách tối đa để bắt đầu và xác nhận đòn đánh.\n" +
        "Đơn vị: Unity Unit.\n" +
        "Giá trị thử: 1.05.\n" +
        "Prefab hiện tại có Stopping Distance = 0.85.\n" +
        "Attack Range cần phù hợp khoảng cách dừng của Movement.\n" +
        "Tăng để đánh từ xa hơn, giảm để cần tiếp cận gần hơn.\n" +
        "Tại Damage Frame sẽ kiểm tra khoảng cách lần nữa."
    )]
    [Min(0f)]
    [SerializeField] private float attackRange = 1.05f;

    [Tooltip(
        "Góc mở toàn phần của vùng đánh.\n" +
        "Đơn vị: độ.\n" +
        "90 = 45 độ mỗi bên hướng đánh.\n" +
        "180 = nửa vòng tròn phía trước.\n" +
        "360 = mọi hướng.\n" +
        "Giá trị thử: 100 độ.\n" +
        "Hướng đánh được khóa khi bắt đầu animation.\n" +
        "Player né khỏi góc đánh trước Damage Frame sẽ không mất HP."
    )]
    [Range(0f, 360f)]
    [SerializeField] private float attackAngle = 100f;

    [Tooltip(
        "Sát thương gây cho Player khi First-Attack trúng.\n" +
        "Đơn vị: HP.\n" +
        "Giá trị thử: 10 HP.\n" +
        "Tăng để Zimbo gây sát thương mạnh hơn.\n" +
        "Giảm để Zimbo gây sát thương yếu hơn.\n" +
        "Đặt 0 để phát animation mà không gây damage.\n" +
        "Mỗi đòn chỉ được áp dụng damage tối đa một lần."
    )]
    [Min(0f)]
    [SerializeField] private float attackDamage = 10f;

    [Tooltip(
        "Khoảng cách tối thiểu giữa hai lần bắt đầu tấn công.\n" +
        "Đơn vị: giây.\n" +
        "Giá trị thử: 1.2 giây.\n" +
        "Tăng để Zimbo đánh thưa hơn.\n" +
        "Giảm để Zimbo đánh liên tục hơn.\n" +
        "Đặt 0 vẫn phải chờ animation trước hoàn tất."
    )]
    [Min(0f)]
    [SerializeField] private float attackCooldown = 1.2f;

    [Header("2. Animation Timing")]

    [Tooltip(
        "Tốc độ phát First-Attack lấy từ Visual Data.\n" +
        "Đơn vị: frame/giây.\n" +
        "Giá trị thử: 12 FPS.\n" +
        "Tăng để animation đánh diễn ra nhanh hơn.\n" +
        "Giảm để animation đánh diễn ra chậm hơn.\n" +
        "Không thay đổi Sprite hay FPS của Idle/Walk/Death.\n" +
        "Thời lượng animation = tổng số frame / FPS."
    )]
    [Min(0.1f)]
    [SerializeField]
    private float attackFramesPerSecond = 12f;

    [Tooltip(
        "Frame thực hiện kiểm tra damage trong First-Attack.\n" +
        "Đếm từ 1, không phải 0.\n" +
        "Frame 1: Sprite đầu tiên.\n" +
        "Frame 2: Sprite thứ hai.\n" +
        "Giá trị thử: 2.\n" +
        "Cần chỉnh đúng frame Zimbo thực sự chạm Player.\n" +
        "Nếu Player đã né ra khỏi vùng hợp lệ thì đòn trượt.\n" +
        "Nếu nhập lớn hơn số frame, dùng frame cuối.\n" +
        "Sprite được lấy từ ZV_ZimboSmall, không gán ở đây."
    )]
    [Min(1)]
    [SerializeField] private int damageFrame = 2;

    [Header("3. Debug")]

    [Tooltip(
        "Bật ghi Console khi Zimbo bắt đầu, trúng, trượt,\n" +
        "bị ngắt hoặc hoàn tất First-Attack.\n" +
        "Không làm thay đổi damage hay animation.\n" +
        "Nên tắt khi kết thúc kiểm thử."
    )]
    [SerializeField] private bool logAttackEvents = false;

    [Tooltip(
        "Vẽ Attack Range khi chọn Zimbo trong Scene View.\n" +
        "Khi đang đánh, đường đỏ chỉ hướng đã khóa.\n" +
        "Chỉ phục vụ debug, không tạo collider mới."
    )]
    [SerializeField] private bool showDebugGizmos = true;

    public bool IsAttacking { get; private set; }

    private ZimboEnemyMovement movement;
    private ZimboEnemyVisual visual;
    private ZimboEnemyHealth health;

    private CharacterController controller;
    private NavMeshAgent agent;
    private SpriteRenderer spriteRenderer;

    private ZimboPlayerHealth targetHealth;
    private Transform attackTarget;

    // Chỉ giữ tham chiếu runtime tới frame trong Visual Data.
    // Không Serialize và không sao chép sang Inspector Attack.
    private Sprite[] activeFrames;

    private Vector3 lockedDirection;
    private string lockedDirectionName;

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
                "[Zimbo M04] Thiếu component hoặc Visual Data trên " +
                name +
                ". Kiểm tra ZimboEnemyVisual và ZV_ZimboSmall.",
                this
            );

            enabled = false;
        }
    }

    private void Update()
    {
        // Death ưu tiên hơn tất cả animation tấn công.
        if (health.IsDead)
        {
            ClearAttack();
            waitingForKnockback = false;
            return;
        }

        // Sau khi Knockback ngắt đòn, chỉ mở lại Movement
        // khi trạng thái đẩy lùi đã kết thúc.
        if (waitingForKnockback)
        {
            if (health.IsKnockedBack)
                return;

            waitingForKnockback = false;
            RestoreMovement();
            return;
        }

        // Q411–Q412: Knockback hợp lệ hủy đòn.
        // Damage thường không được hủy First-Attack.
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

        if (IsAttacking)
            return;

        if (Time.time < nextAttackTime)
            return;

        if (!movement || !movement.enabled)
            return;

        // Phải trực tiếp nhìn thấy Player.
        // Cảnh báo từ Zimbo khác hoặc tiếng động
        // không tự động cho phép gây damage.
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

        Vector3 toPlayer =
            Flat(candidate.position - transform.position);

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
            attackFramesPerSecond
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

        // ZimboEnemyVisual đã xử lý Camera Face.
        // Attack chỉ cập nhật Sprite, không xoay Visual.
        if (frame != currentFrame)
        {
            currentFrame = frame;

            Sprite sprite = activeFrames[frame];

            if (sprite)
                spriteRenderer.sprite = sprite;
        }

        // Q408: chỉ kiểm tra một lần ở mốc damage.
        if (!damageChecked &&
            frame >= activeDamageFrame - 1)
        {
            ApplyDamageAtImpact();
        }

        if (elapsed >= duration)
            FinishAttack();
    }

    private void BeginAttack(
        Transform target,
        ZimboPlayerHealth playerHealth)
    {
        if (!movement || !movement.enabled)
            return;

        // Chốt hướng đánh từ Movement.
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

        // Nguồn Sprite duy nhất:
        // ZimboEnemyVisual -> ZimboEnemyVisualData.
        activeFrames = visual.VisualData.GetFirstAttackFrames(
            lockedDirectionName
        );

        if (activeFrames == null ||
            activeFrames.Length == 0)
        {
            if (!missingFramesWarningShown)
            {
                missingFramesWarningShown = true;

                Debug.LogError(
                    "[Zimbo M04] Thiếu First-Attack hướng " +
                    lockedDirectionName +
                    " trong Visual Data: " +
                    visual.VisualData.name +
                    ". Hãy mở ZV_ZimboSmall và Auto Find.",
                    this
                );
            }

            return;
        }

        attackTarget = target;
        targetHealth = playerHealth;

        attackSequence++;

        // Mỗi lần bắt đầu là một hit key riêng.
        // Không dùng mã cố định gây khóa damage về sau.
        currentHitKey =
            GetInstanceID() +
            "_FirstAttack_" +
            attackSequence;

        activeDamageFrame = Mathf.Clamp(
            damageFrame,
            1,
            activeFrames.Length
        );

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
            controller.SimpleMove(Vector3.zero);

        // Tạm khóa Movement trong lúc phát animation.
        // Giữ nguyên LookDirection đã chốt.
        // Không thay đổi Collider của Zimbo/Player.
        movement.enabled = false;

        if (logAttackEvents)
        {
            Debug.Log(
                "[Zimbo M04] " + name +
                " bắt đầu First-Attack. Direction: " +
                lockedDirectionName +
                " | Damage Frame: " + activeDamageFrame +
                " | Visual Data: " + visual.VisualData.name,
                this
            );
        }
    }

    private void ApplyDamageAtImpact()
    {
        // Đánh dấu trước mọi nhánh return.
        // Một animation không thể gây damage hai lần.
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

        // Kiểm tra lại khoảng cách tại đúng Damage Frame.
        if (distance > attackRange)
        {
            LogMiss("Player đã ra ngoài Attack Range.");
            return;
        }

        // Kiểm tra góc theo hướng đã khóa.
        // Không xoay theo Player giữa animation.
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

        // API HP hiện tại của Player.
        // Không gây damage cho Zimbo khác.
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
                    : "[Zimbo M04] Player Health từ chối hit.",
                this
            );
        }
    }

    private void FinishAttack()
    {
        if (!IsAttacking)
            return;

        ClearAttack();
        RestoreMovement();

        if (logAttackEvents)
        {
            Debug.Log(
                "[Zimbo M04] " + name +
                " hoàn tất First-Attack.",
                this
            );
        }
    }

    private void CancelAttackForKnockback()
    {
        if (!IsAttacking)
            return;

        // Hủy cả animation và damage đang chờ.
        ClearAttack();

        // Đợi hết Knockback mới khôi phục AI.
        waitingForKnockback = true;

        if (logAttackEvents)
        {
            Debug.Log(
                "[Zimbo M04] " + name +
                " bị Knockback ngắt First-Attack.",
                this
            );
        }
    }

    /// <summary>
    /// API dành cho Stun hoặc hiệu ứng gián đoạn hợp lệ.
    /// Chưa tự tạo hệ thống Stun tại M04/1.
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

    private void ClearAttack()
    {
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
        // Cùng quy tắc chọn hướng của ZimboEnemyVisual.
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
        // Không để AI bị khóa nếu component Attack
        // bị tắt giữa animation khi Zimbo còn sống.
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

    private void OnValidate()
    {
        attackRange = Mathf.Max(0f, attackRange);

        attackAngle = Mathf.Clamp(
            attackAngle,
            0f,
            360f
        );

        attackDamage = Mathf.Max(0f, attackDamage);

        attackCooldown = Mathf.Max(
            0f,
            attackCooldown
        );

        attackFramesPerSecond = Mathf.Max(
            0.1f,
            attackFramesPerSecond
        );

        damageFrame = Mathf.Max(1, damageFrame);
    }
}
