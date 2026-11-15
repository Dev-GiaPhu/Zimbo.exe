
using UnityEngine;
using UnityEngine.AI;

/// <summary>
/// M04 - First-Attack dùng chung cho Zombie_Small
/// và Zombie_Big.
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
    [SerializeField] private bool enableAttack = true;

    [Tooltip(
        "Khoảng cách tối đa để bắt đầu và gây sát thương cận chiến.\n" +
        "Đơn vị: Unity Unit.\n" +
        "Giá trị mặc định thử nghiệm: 1.05.\n" +
        "Cần phù hợp Stopping Distance của Movement.\n" +
        "Tăng để đánh từ xa hơn; giảm để đánh gần hơn.\n" +
        "Tại Damage Frame kiểm tra lại khoảng cách này.\n" +
        "Player né ra ngoài vùng sẽ không nhận damage."
    )]
    [Min(0f)]
    [SerializeField] private float attackRange = 1.05f;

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
    [Range(0f, 360f)]
    [SerializeField] private float attackAngle = 100f;

    [Tooltip(
        "Sát thương First-Attack gây cho Player.\n" +
        "Đơn vị: HP.\n" +
        "Mặc định thử nghiệm: 10 HP.\n" +
        "Tăng để đòn mạnh hơn; giảm để đòn yếu hơn.\n" +
        "0: animation vẫn phát nhưng không gây damage.\n" +
        "Mỗi đòn chỉ được áp dụng sát thương một lần."
    )]
    [Min(0f)]
    [SerializeField] private float attackDamage = 10f;

    [Tooltip(
        "Khoảng cách thời gian tối thiểu giữa hai lần BẮT ĐẦU đánh.\n" +
        "Đơn vị: giây.\n" +
        "Mặc định: 1.2 giây.\n" +
        "Tăng để đánh thưa hơn; giảm để đánh thường xuyên hơn.\n" +
        "0: không có khoảng nghỉ do cooldown.\n" +
        "Đòn mới vẫn không bắt đầu khi animation cũ đang chạy.\n" +
        "Không làm thay đổi Attack Frames Per Second."
    )]
    [Min(0f)]
    [SerializeField] private float attackCooldown = 1.2f;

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
    [Min(0.1f)]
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
    [Min(1)]
    [SerializeField] private int damageFrame = 2;

    [Header("3. Debug")]

    [Tooltip(
        "Bật ghi log khi bắt đầu, trúng, trượt,\n" +
        "bị ngắt hoặc hoàn tất First-Attack.\n" +
        "Không thay đổi damage hoặc animation.\n" +
        "Nên TẮT khi test nhiều Zimbo đồng thời.\n" +
        "Debug.Log kèm Stack Trace liên tục có thể\n" +
        "gây khựng hình trong Unity Editor."
    )]
    [SerializeField] private bool logAttackEvents = false;

    [Tooltip(
        "Vẽ Attack Range trong Scene View.\n" +
        "Khi đang đánh, đường đỏ thể hiện hướng đã khóa.\n" +
        "Không tạo thêm Collider hay thay đổi Physics.\n" +
        "Chỉ dùng để kiểm thử phạm vi và hướng tấn công."
    )]
    [SerializeField] private bool showDebugGizmos = true;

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

        // Ghi nhớ frame đang phát để kiểm tra/debug.
        currentFrame = frame;

        // QUAN TRỌNG:
        // Luôn kiểm tra Sprite thực tế của Renderer.
        //
        // Bản cũ:
        // if (frame != currentFrame)
        //     spriteRenderer.sprite = activeFrames[frame];
        //
        // Cách cũ sai khi Visual vừa ghi đè Sprite khác,
        // vì frame không thay đổi nên Attack không ghi lại.
        //
        // Bản mới:
        // Sprite của Attack luôn được giữ đúng trong
        // toàn bộ thời lượng của frame hiện tại.
        Sprite currentAttackSprite = activeFrames[frame];

        if (currentAttackSprite &&
            spriteRenderer.sprite != currentAttackSprite)
        {
            spriteRenderer.sprite = currentAttackSprite;
        }

        // Chỉ kiểm tra đúng một lần trong mỗi đòn.
        // Frame được đánh số từ 1 ở Inspector.
        if (!damageChecked &&
            frame >= activeDamageFrame - 1)
        {
            ApplyDamageAtImpact();
        }

        // Không kết thúc trước khi đủ số giây
        // tương ứng với tổng số frame.
        if (elapsed >= duration)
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

        // Chỉ lấy Sprite từ Visual Data của đúng Zimbo.
        // Small -> ZV_ZimboSmall.
        // Big -> ZV_ZimboBig.
        activeFrames =
            visual.VisualData.GetFirstAttackFrames(
                lockedDirectionName
            );

        if (activeFrames == null ||
            activeFrames.Length == 0)
        {
            if (!missingFramesWarningShown)
            {
                missingFramesWarningShown = true;

                Debug.LogError(
                    "[Zimbo M04] Thiếu First-Attack " +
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

        // Mã riêng từng đòn để PlayerHealth
        // không tính một hit nhiều lần.
        currentHitKey =
            GetInstanceID() +
            "_FirstAttack_" +
            attackSequence;

        activeDamageFrame = Mathf.Clamp(
            damageFrame,
            1,
            activeFrames.Length
        );

        // Tạo timeline riêng cho một animation.
        // Không dùng Time.time trực tiếp để lấy frame
        // vì như vậy Attack sẽ bắt đầu giữa animation.
        attackStartTime = Time.time;

        nextAttackTime =
            Time.time + Mathf.Max(0f, attackCooldown);

        currentFrame = -1;
        damageChecked = false;

        // Đặt cờ trước khi LateUpdate của Visual chạy.
        // Visual sẽ ngừng Idle/Walk và giữ LockedDirection.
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

        // Giữ hành vi khóa Movement của M04 hiện tại.
        // Không tắt NavMeshAgent hoặc CharacterController.
        // Knockback từ Health vẫn có thể đẩy Zimbo.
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
        // Đánh dấu trước khi kiểm tra điều kiện,
        // tránh xử lý lại ở LateUpdate tiếp theo.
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

        // Q408: kiểm tra khoảng cách ngay tại Damage Frame.
        if (distance > attackRange)
        {
            LogMiss("Player đã ra ngoài Attack Range.");
            return;
        }

        // Q410: kiểm tra góc theo hướng đã khóa.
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

        // Chỉ gây sát thương cho Player.
        // Không áp dụng damage lên Zimbo khác.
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

    private void FinishAttack()
    {
        if (!IsAttacking)
            return;

        // Hoàn tất toàn bộ animation.
        // Từ frame tiếp theo Visual sẽ được phép
        // quay lại Idle hoặc Walk.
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

        // Hủy animation và cả damage đang chờ.
        ClearAttack();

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
    /// API cho Stun hoặc hiệu ứng ngắt đòn hợp lệ.
    /// Không tự tạo hệ thống Stun ở bước sửa lỗi này.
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

        // Không reset LockedDirection.
        // Đây là hướng cuối cùng của animation vừa phát.
        // Movement sẽ cập nhật lại khi được phép di chuyển.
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
        // Không giữ Movement bị vô hiệu hóa khi
        // component Attack bị tắt giữa animation.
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
