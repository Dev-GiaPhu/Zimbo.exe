
using UnityEngine;
using UnityEngine.AI;

/// <summary>
/// M06/2 - Chiến đấu dành riêng cho Zimbo Axe.
///
/// - Cầm rìu: First-Attack cận chiến hoặc Second-Attack ném rìu.
/// - Không rìu: sử dụng First-Attack của No-Axe.
/// - Có thể tự tìm rìu nếu bật Inspector.
/// - Dù tắt tự tìm, chạm gần rìu vẫn nhặt.
/// - Khi nhặt: Taking-Axe, lùi lại, chờ, rồi tiếp tục.
/// - Rìu đã mất không tự xuất hiện lại.
///
/// Sửa animation:
/// - Khi lùi thực sự thì Walk.
/// - Khi đứng chờ sau khi nhặt rìu thì Idle.
/// - Không dùng cờ IsMoving cũ khi Movement bị khóa.
/// - Khi bị vật cản chặn, không tiếp tục Walk tại chỗ.
///
/// Không thay đổi logic Small/Big.
/// </summary>
[DisallowMultipleComponent]
[DefaultExecutionOrder(500)]
[RequireComponent(typeof(ZimboEnemyMovement))]
[RequireComponent(typeof(ZimboEnemyVisual))]
[RequireComponent(typeof(ZimboEnemyHealth))]
[RequireComponent(typeof(CharacterController))]
[RequireComponent(typeof(NavMeshAgent))]
public class ZimboAxeCombat : MonoBehaviour
{
    private enum AxeAction
    {
        Free,
        Throwing,
        Melee,
        Retrieving,
        TakingAxe,
        Retreating,
        Waiting
    }

    [Header("1. Trạng thái rìu")]

    [Tooltip(
        "Bật: Zimbo bắt đầu khi đang cầm rìu.\n" +
        "Tắt: bắt đầu ở trạng thái No-Axe.\n" +
        "Không tự sinh rìu mới nếu chiếc rìu đã ném biến mất."
    )]
    [SerializeField] private bool startsWithAxe = true;

    [Tooltip(
        "Bật: khi rìu nằm đất, Zimbo ưu tiên tìm và nhặt lại.\n" +
        "Trong lúc chủ động nhặt sẽ không đánh Player.\n" +
        "Tắt: tiếp tục First-Attack No-Axe, nhưng vẫn nhặt " +
        "nếu vô tình đi sát chiếc rìu."
    )]
    [SerializeField] private bool autoRetrieveAxe = true;

    [Header("2. Ném rìu")]

    [Tooltip(
        "Khoảng cách tối đa để bắt đầu ném rìu, Unity Unit.\n" +
        "Zimbo phải trực tiếp nhìn thấy Player.\n" +
        "Không phải tầm bay tối đa của vật thể rìu."
    )]
    [SerializeField] private float throwRange = 7f;

    [Tooltip(
        "Khoảng cách tối thiểu để ưu tiên ném rìu.\n" +
        "Khi Player gần hơn, Zimbo ưu tiên First-Attack.\n" +
        "Đơn vị Unity Unit."
    )]
    [SerializeField] private float minimumThrowDistance = 1.5f;

    [Tooltip(
        "Thời gian nghỉ sau một lần ném rìu.\n" +
        "Đơn vị giây. Không bao gồm thời lượng animation."
    )]
    [SerializeField] private float throwCooldown = 1.2f;

    [Tooltip(
        "FPS animation Second-Attack ném rìu.\n" +
        "Asset Zimbo Axe có 9 frame theo mỗi hướng.\n" +
        "Tăng giá trị làm animation chạy nhanh hơn."
    )]
    [SerializeField] private float throwAnimationFPS = 12f;

    [Tooltip(
        "Frame thực sự thả rìu trong Second-Attack.\n" +
        "Đếm từ 1, không phải từ 0.\n" +
        "Ví dụ 5 nghĩa là rìu được tạo khi tới frame thứ 5.\n" +
        "Phải căn theo hình ảnh animation trong Unity."
    )]
    [SerializeField] private int throwReleaseFrame = 5;

    [Tooltip(
        "Sát thương của chiếc rìu đang bay khi chạm Player.\n" +
        "Không gây damage khi rìu đang rơi hoặc nằm đất."
    )]
    [SerializeField] private float throwDamage = 12f;

    [Tooltip(
        "Tốc độ bay của rìu, Unity Unit/giây.\n" +
        "Vật thể dùng SphereCast để tránh xuyên qua " +
        "collider khi FPS thấp."
    )]
    [SerializeField] private float projectileSpeed = 11f;

    [Tooltip(
        "Khoảng cách bay tối đa tính từ điểm phóng.\n" +
        "Khi đạt giới hạn, rìu bắt đầu rơi xuống đất."
    )]
    [SerializeField] private float projectileMaxDistance = 12f;

    [Tooltip(
        "Độ cao điểm phóng so với chân Zimbo.\n" +
        "Đơn vị Unity Unit. Dùng trục Y thế giới."
    )]
    [SerializeField] private float throwSpawnHeight = 0.75f;

    [Tooltip(
        "Khoảng dịch rìu về phía trước Zimbo khi tạo.\n" +
        "Giúp tránh xuất hiện giữa cơ thể Zimbo."
    )]
    [SerializeField] private float throwSpawnForward = 0.45f;

    [Tooltip(
        "Độ cao điểm nhắm trên Transform Player.\n" +
        "Dùng khi khóa hướng phóng từ đầu Second-Attack."
    )]
    [SerializeField] private float throwTargetHeight = 0.65f;

    [Header("3. Va chạm và rìu rơi")]

    [Tooltip(
        "Bán kính kiểm tra va chạm rìu, Unity Unit.\n" +
        "Áp dụng cho SphereCast khi bay và " +
        "SphereCollider trigger của rìu."
    )]
    [SerializeField] private float projectileRadius = 0.14f;

    [Tooltip(
        "Gia tốc rơi của rìu sau khi ngừng bay.\n" +
        "Đơn vị Unity Unit/giây bình phương.\n" +
        "Không ảnh hưởng tốc độ bay trước va chạm."
    )]
    [SerializeField] private float projectileGravity = 18f;

    [Tooltip(
        "Số giây rìu tồn tại sau khi đã tiếp đất.\n" +
        "Hết thời gian, rìu tự biến mất.\n" +
        "Zimbo không tự tạo lại chiếc rìu đã mất."
    )]
    [SerializeField] private float axeLandedLifetime = 20f;

    [Tooltip(
        "FPS của Sprite rìu đang bay.\n" +
        "Dùng các frame Thrown trong ZV_ZimboAxe."
    )]
    [SerializeField] private float projectileFlyingFPS = 15f;

    [Tooltip(
        "FPS animation Landing khi rìu tiếp đất.\n" +
        "Hướng Up không có Landing Sheet trong asset gốc."
    )]
    [SerializeField] private float projectileLandingFPS = 12f;

    [Tooltip(
        "Các Layer mà rìu có thể va chạm khi đang bay.\n" +
        "Phải bao gồm Player, tường, công trình và mặt đất.\n" +
        "Code tự bỏ qua collider của các Zimbo."
    )]
    [SerializeField] private LayerMask projectileCollisionLayers = ~0;

    [Tooltip(
        "Các Layer được dùng để tìm mặt đất cho rìu rơi.\n" +
        "Nên chọn Ground/Terrain/công trình có mặt sàn.\n" +
        "Không cần đưa Player vào mask này."
    )]
    [SerializeField] private LayerMask projectileGroundLayers = ~0;

    [Header("4. First-Attack cận chiến")]

    [Tooltip(
        "Khoảng cách cận chiến khi có rìu hoặc No-Axe.\n" +
        "Kiểm tra lại tại đúng Damage Frame."
    )]
    [SerializeField] private float meleeRange = 1.1f;

    [Tooltip(
        "Góc đánh cận chiến tổng cộng, đơn vị độ.\n" +
        "Ví dụ 90 nghĩa là 45 độ mỗi phía so với " +
        "hướng đã khóa lúc bắt đầu đòn."
    )]
    [SerializeField] private float meleeAngle = 90f;

    [Tooltip(
        "Sát thương First-Attack cận chiến.\n" +
        "Áp dụng khi có rìu và khi không có rìu.\n" +
        "Không phải sát thương rìu ném."
    )]
    [SerializeField] private float meleeDamage = 5f;

    [Tooltip(
        "FPS animation First-Attack.\n" +
        "Dùng bộ Sprite thích hợp với trạng thái cầm rìu."
    )]
    [SerializeField] private float meleeAnimationFPS = 12f;

    [Tooltip(
        "Frame kiểm tra gây sát thương cận chiến.\n" +
        "Đếm từ 1. Player phải còn trong vùng đánh " +
        "tại frame này mới nhận damage."
    )]
    [SerializeField] private int meleeDamageFrame = 4;

    [Tooltip(
        "Thời gian nghỉ sau khi hoàn tất First-Attack.\n" +
        "Đơn vị giây."
    )]
    [SerializeField] private float meleeCooldown = 1.1f;

    [Header("5. Nhặt rìu")]

    [Tooltip(
        "Khoảng cách cần thiết để nhặt rìu đã nằm đất.\n" +
        "Đơn vị Unity Unit, tính theo mặt phẳng XZ.\n" +
        "Áp dụng cả nhặt chủ động và vô tình đi ngang."
    )]
    [SerializeField] private float pickupDistance = 0.65f;

    [Tooltip(
        "Độ lệch chiều cao tối đa cho phép nhặt rìu.\n" +
        "Tránh nhặt rìu ở một tầng khác chỉ vì gần trên XZ."
    )]
    [SerializeField] private float pickupHeightTolerance = 1.25f;

    [Tooltip(
        "Tốc độ Zimbo đi tới rìu khi tự tìm nhặt.\n" +
        "Đơn vị Unity Unit/giây."
    )]
    [SerializeField] private float retrieveMoveSpeed = 1.6f;

    [Tooltip(
        "Khoảng thời gian cập nhật đường đi tới rìu.\n" +
        "Đơn vị giây, dùng NavMeshAgent."
    )]
    [SerializeField] private float retrieveRepathInterval = 0.25f;

    [Tooltip(
        "Thời gian tối đa thử đi nhặt một chiếc rìu.\n" +
        "Nếu không tới được thì ngừng chủ động tìm.\n" +
        "Rìu vẫn có thể được nhặt tình cờ về sau."
    )]
    [SerializeField] private float retrieveTimeout = 8f;

    [Tooltip(
        "FPS animation Taking-Axe khi nhặt lại rìu.\n" +
        "Asset gốc có 3 frame cho mỗi hướng."
    )]
    [SerializeField] private float takingAxeFPS = 10f;

    [Header("6. Lùi và chờ sau khi nhặt")]

    [Tooltip(
        "Khoảng cách Zimbo cố gắng lùi ra xa Player " +
        "sau khi nhặt rìu, đơn vị Unity Unit.\n" +
        "Vị trí đích được kiểm tra trên NavMesh."
    )]
    [SerializeField] private float retreatDistance = 3f;

    [Tooltip(
        "Tốc độ lùi sau khi nhặt rìu, Unity Unit/giây."
    )]
    [SerializeField] private float retreatMoveSpeed = 1.8f;

    [Tooltip(
        "Thời gian tối đa dành cho hành động lùi.\n" +
        "Nếu không có đường đi hợp lệ, chuyển sang chờ."
    )]
    [SerializeField] private float retreatTimeout = 2.5f;

    [Tooltip(
        "Thời gian Zimbo đứng chờ sau khi lùi.\n" +
        "Hết thời gian mới tiếp tục AI và có thể ném rìu."
    )]
    [SerializeField] private float waitAfterPickup = 1f;

    [Header("7. Hiển thị No-Axe")]

    [Tooltip(
        "FPS Idle/Walk khi Zimbo không còn rìu.\n" +
        "Dùng Sprite trong nhóm No-Axe của Visual Data."
    )]
    [SerializeField] private float noAxeMovementFPS = 12f;

    [Tooltip(
        "FPS Death animation riêng của trạng thái No-Axe."
    )]
    [SerializeField] private float noAxeDeathFPS = 12f;

    [Header("8. Debug")]

    [Tooltip(
        "Bật để ghi sự kiện ném, nhặt, mất rìu " +
        "và chuyển trạng thái vào Unity Console.\n" +
        "Tắt khi kiểm tra hiệu năng."
    )]
    [SerializeField] private bool logEvents = false;

    [Tooltip(
        "Bật để hiện phạm vi ném, đánh thường " +
        "và nhặt rìu khi chọn Zimbo trong Scene."
    )]
    [SerializeField] private bool showDebugGizmos = true;

    public bool HasAxe => hasAxe;

    public bool IsAttacking =>
        state == AxeAction.Throwing ||
        state == AxeAction.Melee;

    public bool IsBusy => state != AxeAction.Free;

    public Vector3 LockedDirection => lockedDirection;
    public string LockedDirectionName => lockedDirectionName;

    public float ThrowDamage => throwDamage;
    public ZimboEnemyVisual Visual => visual;

    private ZimboEnemyMovement movement;
    private ZimboEnemyVisual visual;
    private ZimboEnemyVisualData visualData;
    private ZimboEnemyHealth health;
    private CharacterController controller;
    private NavMeshAgent agent;
    private ZimboEnemyAttack genericAttack;
    private SpriteRenderer bodyRenderer;

    private ZimboAxeProjectile projectile;

    private AxeAction state = AxeAction.Free;

    private bool initialized;
    private bool hasAxe;
    private bool movementLocked;
    private bool waitingForKnockback;
    private bool actionApplied;
    private bool deathAnimationStarted;
    private bool retrievalAbandoned;

    private Sprite[] activeFrames;
    private Sprite[] deathFrames;

    private Vector3 lockedDirection = Vector3.back;
    private Vector3 lockedAimPoint;
    private Vector3 customVelocity;
    private Vector3 retreatDestination;

    private string lockedDirectionName = "Down";
    private string currentHitKey;

    private Transform attackTarget;
    private ZimboPlayerHealth attackTargetHealth;

    private float actionStartedAt;
    private float nextAttackAt;
    private float nextRepathAt;
    private float actionDeadline;
    private float deathStartedAt;

    private int attackSequence;

    private void Awake()
    {
        movement = GetComponent<ZimboEnemyMovement>();
        visual = GetComponent<ZimboEnemyVisual>();
        health = GetComponent<ZimboEnemyHealth>();
        controller = GetComponent<CharacterController>();
        agent = GetComponent<NavMeshAgent>();
        genericAttack = GetComponent<ZimboEnemyAttack>();

        if (visual)
        {
            visualData = visual.VisualData;
            bodyRenderer = visual.MainSpriteRenderer;
        }

        if (!bodyRenderer)
        {
            bodyRenderer =
                GetComponentInChildren<SpriteRenderer>(true);
        }

        if (!movement ||
            !visual ||
            !visualData ||
            !health ||
            !controller ||
            !agent ||
            !bodyRenderer)
        {
            Debug.LogError(
                "[Zimbo Axe] Thiếu component hoặc " +
                "Visual Data trên " + name,
                this
            );

            enabled = false;
            return;
        }

        // Không cho Generic Attack và Axe Combat
        // cùng gây damage hoặc cùng điều khiển Sprite.
        if (genericAttack && genericAttack.enabled)
            genericAttack.enabled = false;

        agent.updatePosition = false;
        agent.updateRotation = false;

        hasAxe = startsWithAxe;
        initialized = true;
    }

    private void Update()
    {
        if (!initialized)
            return;

        if (health.IsDead)
        {
            CancelCurrentAction();
            return;
        }

        // Knockback hợp lệ ngắt đòn đang phát.
        // Nếu đã thả rìu thì không hoàn trả rìu.
        if (health.IsKnockedBack)
        {
            if (!waitingForKnockback)
            {
                CancelCurrentAction();
                waitingForKnockback = true;
            }

            return;
        }

        if (waitingForKnockback)
        {
            waitingForKnockback = false;
            ReleaseMovement();
            return;
        }

        // Cả hai chế độ đều có thể nhặt tình cờ
        // nếu đi đủ gần chiếc rìu đã nằm đất.
        if (!hasAxe &&
            projectile &&
            projectile.IsLanded &&
            state != AxeAction.Throwing &&
            state != AxeAction.Melee &&
            state != AxeAction.TakingAxe)
        {
            if (TryPickupNearby())
                return;
        }

        switch (state)
        {
            case AxeAction.Throwing:
            case AxeAction.Melee:
                UpdateAttackAnimation();
                return;

            case AxeAction.Retrieving:
                UpdateRetrieval();
                return;

            case AxeAction.TakingAxe:
                UpdateTakingAxe();
                return;

            case AxeAction.Retreating:
                UpdateRetreat();
                return;

            case AxeAction.Waiting:
                UpdateWaiting();
                return;
        }

        // Chỉ bắt đầu tự tìm rìu đã tiếp đất.
        if (!hasAxe &&
            autoRetrieveAxe &&
            !retrievalAbandoned &&
            projectile &&
            projectile.IsLanded)
        {
            BeginRetrieval();
            return;
        }

        TryStartAttack();
    }

    private void TryStartAttack()
    {
        if (Time.time < nextAttackAt)
            return;

        if (!movement || !movement.enabled)
            return;

        if (!movement.CanSeePlayer ||
            movement.CurrentMode !=
                ZimboEnemyMovement.AwarenessMode.Chasing)
        {
            return;
        }

        Transform target = movement.Target;

        if (!target)
            return;

        ZimboPlayerHealth playerHealth =
            target.GetComponent<ZimboPlayerHealth>();

        if (!playerHealth)
        {
            playerHealth =
                target.GetComponentInParent<ZimboPlayerHealth>();
        }

        if (!playerHealth ||
            !playerHealth.IsInitialized ||
            playerHealth.IsDead)
        {
            return;
        }

        Vector3 displacement =
            Flat(target.position - transform.position);

        float distance = displacement.magnitude;

        // Đủ khoảng cách: ném rìu bằng Second-Attack.
        if (hasAxe &&
            distance >= minimumThrowDistance &&
            distance <= throwRange)
        {
            BeginAttack(
                AxeAction.Throwing,
                target,
                playerHealth
            );

            return;
        }

        // First-Attack của trạng thái hiện tại.
        if (distance <= meleeRange)
        {
            BeginAttack(
                AxeAction.Melee,
                target,
                playerHealth
            );
        }
    }

    private void BeginAttack(
        AxeAction newAction,
        Transform target,
        ZimboPlayerHealth playerHealth)
    {
        Vector3 toTarget =
            Flat(target.position - transform.position);

        if (toTarget.sqrMagnitude < 0.0001f)
            toTarget = movement.LookDirection;

        LockDirection(toTarget);

        Sprite[] frames;

        if (newAction == AxeAction.Throwing)
        {
            frames = visualData.GetSecondAttackFrames(
                lockedDirectionName
            );
        }
        else
        {
            frames = hasAxe
                ? visualData.GetFirstAttackFrames(
                    lockedDirectionName
                )
                : visualData.GetNoAxeFirstAttackFrames(
                    lockedDirectionName
                );
        }

        if (frames == null || frames.Length == 0)
        {
            Debug.LogWarning(
                "[Zimbo Axe] Thiếu animation " +
                newAction + " hướng " +
                lockedDirectionName +
                " trong " + visualData.name,
                this
            );

            nextAttackAt = Time.time + 0.5f;
            return;
        }

        attackTarget = target;
        attackTargetHealth = playerHealth;

        lockedAimPoint =
            target.position +
            Vector3.up * throwTargetHeight;

        activeFrames = frames;
        actionApplied = false;
        actionStartedAt = Time.time;
        state = newAction;

        attackSequence++;

        currentHitKey =
            "ZimboAxe_" +
            GetInstanceID() + "_" +
            attackSequence;

        LockMovement();

        LogEvent(
            newAction == AxeAction.Throwing
                ? "Bắt đầu ném rìu."
                : "Bắt đầu First-Attack."
        );
    }

    private void UpdateAttackAnimation()
    {
        float fps = GetCurrentAnimationFPS();

        if (activeFrames == null ||
            activeFrames.Length == 0)
        {
            FinishAttack();
            return;
        }

        float elapsed = Time.time - actionStartedAt;

        int frame = Mathf.FloorToInt(elapsed * fps);

        if (!actionApplied)
        {
            int eventFrame = state == AxeAction.Throwing
                ? throwReleaseFrame
                : meleeDamageFrame;

            eventFrame = Mathf.Clamp(
                eventFrame,
                1,
                activeFrames.Length
            );

            if (frame >= eventFrame - 1)
            {
                actionApplied = true;

                if (state == AxeAction.Throwing)
                    ReleaseThrownAxe();
                else
                    ApplyMeleeDamage();
            }
        }

        float duration = activeFrames.Length / fps;

        if (elapsed >= duration)
            FinishAttack();
    }

    private float GetCurrentAnimationFPS()
    {
        switch (state)
        {
            case AxeAction.Throwing:
                return Mathf.Max(0.1f, throwAnimationFPS);

            case AxeAction.TakingAxe:
                return Mathf.Max(0.1f, takingAxeFPS);

            default:
                return Mathf.Max(0.1f, meleeAnimationFPS);
        }
    }

    private void ReleaseThrownAxe()
    {
        if (!hasAxe)
            return;

        Vector3 spawnPoint =
            transform.position +
            Vector3.up * throwSpawnHeight +
            lockedDirection * throwSpawnForward;

        Vector3 throwDirection =
            lockedAimPoint - spawnPoint;

        if (throwDirection.sqrMagnitude < 0.0001f)
            throwDirection = lockedDirection;

        GameObject axeObject = new GameObject(
            "Zimbo_Axe_Thrown"
        );

        axeObject.transform.position = spawnPoint;

        ZimboAxeProjectile newProjectile =
            axeObject.AddComponent<ZimboAxeProjectile>();

        int sortingOrder = 0;

        newProjectile.Initialize(
            this,
            visualData,
            lockedDirectionName,
            throwDirection,
            projectileSpeed,
            projectileMaxDistance,
            projectileRadius,
            projectileGravity,
            axeLandedLifetime,
            projectileFlyingFPS,
            projectileLandingFPS,
            projectileCollisionLayers,
            projectileGroundLayers,
            sortingOrder,
            currentHitKey + "_Projectile",
            logEvents
        );

        projectile = newProjectile;
        hasAxe = false;
        retrievalAbandoned = false;

        LogEvent("Đã thả rìu ở frame ném.");
    }

    private void ApplyMeleeDamage()
    {
        if (!attackTarget ||
            !attackTargetHealth ||
            !attackTargetHealth.IsInitialized ||
            attackTargetHealth.IsDead)
        {
            return;
        }

        Vector3 toPlayer = Flat(
            attackTarget.position - transform.position
        );

        float distance = toPlayer.magnitude;

        if (distance > meleeRange)
            return;

        if (distance > 0.0001f)
        {
            float angle = Vector3.Angle(
                lockedDirection,
                toPlayer.normalized
            );

            if (angle > meleeAngle * 0.5f)
                return;
        }

        bool applied = attackTargetHealth.TakeDamage(
            meleeDamage,
            currentHitKey + "_Melee"
        );

        if (applied)
            LogEvent("First-Attack gây sát thương.");
    }

    private void FinishAttack()
    {
        float cooldown = state == AxeAction.Throwing
            ? throwCooldown
            : meleeCooldown;

        nextAttackAt =
            Time.time + Mathf.Max(0f, cooldown);

        ClearAttackState();
        ReleaseMovement();
    }

    private void ClearAttackState()
    {
        state = AxeAction.Free;
        activeFrames = null;
        attackTarget = null;
        attackTargetHealth = null;
        currentHitKey = null;
        actionApplied = false;
    }

    private bool TryPickupNearby()
    {
        if (!projectile || !projectile.IsLanded)
            return false;

        Vector3 delta =
            projectile.PickupPosition - transform.position;

        if (Mathf.Abs(delta.y) >
            pickupHeightTolerance)
        {
            return false;
        }

        if (Flat(delta).magnitude > pickupDistance)
            return false;

        if (!projectile.TryCollect(this))
            return false;

        projectile = null;
        hasAxe = true;
        retrievalAbandoned = false;

        BeginTakingAxe();
        return true;
    }

    private void BeginRetrieval()
    {
        if (!projectile || !projectile.IsLanded)
            return;

        if (!agent ||
            !agent.enabled ||
            !agent.isOnNavMesh)
        {
            retrievalAbandoned = true;
            return;
        }

        state = AxeAction.Retrieving;
        actionDeadline =
            Time.time + Mathf.Max(0.1f, retrieveTimeout);

        nextRepathAt = 0f;

        LockMovement();
        LogEvent("Bắt đầu chủ động tìm rìu.");
    }

    private void UpdateRetrieval()
    {
        if (!projectile || !projectile.IsLanded)
        {
            EndRetrieval(false);
            return;
        }

        if (Time.time >= actionDeadline)
        {
            EndRetrieval(true);
            return;
        }

        MoveAlongNavMesh(
            projectile.PickupPosition,
            retrieveMoveSpeed,
            retrieveRepathInterval
        );
    }

    private void EndRetrieval(bool unsuccessful)
    {
        state = AxeAction.Free;
        activeFrames = null;

        if (unsuccessful)
        {
            retrievalAbandoned = true;
            LogEvent("Không thể tiếp cận rìu.");
        }

        ReleaseMovement();
    }

    private void BeginTakingAxe()
    {
        LockMovement();

        state = AxeAction.TakingAxe;
        actionStartedAt = Time.time;

        Vector3 aim = movement.Target
            ? movement.Target.position - transform.position
            : lockedDirection;

        LockDirection(aim);

        activeFrames = visualData.GetTakingAxeFrames(
            lockedDirectionName
        );

        LogEvent("Đã nhặt rìu, phát Taking-Axe.");

        if (activeFrames == null ||
            activeFrames.Length == 0)
        {
            BeginRetreat();
        }
    }

    private void UpdateTakingAxe()
    {
        if (activeFrames == null ||
            activeFrames.Length == 0)
        {
            BeginRetreat();
            return;
        }

        float duration =
            activeFrames.Length /
            Mathf.Max(0.1f, takingAxeFPS);

        if (Time.time - actionStartedAt >= duration)
            BeginRetreat();
    }

    private void BeginRetreat()
    {
        activeFrames = null;

        Vector3 away = -lockedDirection;

        Transform target = movement.Target;

        if (target)
        {
            away = Flat(
                transform.position - target.position
            );
        }

        if (away.sqrMagnitude < 0.0001f)
            away = -lockedDirection;

        away.Normalize();

        Vector3 desired =
            transform.position +
            away * retreatDistance;

        if (agent &&
            agent.enabled &&
            agent.isOnNavMesh &&
            NavMesh.SamplePosition(
                desired,
                out NavMeshHit hit,
                Mathf.Max(1f, retreatDistance),
                agent.areaMask))
        {
            retreatDestination = hit.position;

            state = AxeAction.Retreating;
            actionDeadline =
                Time.time + Mathf.Max(0.1f, retreatTimeout);

            nextRepathAt = 0f;

            LogEvent("Đang lùi sau khi nhặt rìu.");
        }
        else
        {
            BeginWaiting();
        }
    }

    private void UpdateRetreat()
    {
        if (Time.time >= actionDeadline ||
            Flat(retreatDestination - transform.position)
                .magnitude <= 0.4f)
        {
            BeginWaiting();
            return;
        }

        MoveAlongNavMesh(
            retreatDestination,
            retreatMoveSpeed,
            retrieveRepathInterval
        );
    }

    private void BeginWaiting()
    {
        state = AxeAction.Waiting;

        actionDeadline =
            Time.time + Mathf.Max(0f, waitAfterPickup);

        // FIX: Đã đến vị trí lùi hoặc hết thời gian lùi.
        // Reset vận tốc điều khiển riêng ngay lập tức.
        customVelocity = Vector3.zero;

        if (agent &&
            agent.enabled &&
            agent.isOnNavMesh)
        {
            agent.isStopped = true;
            agent.ResetPath();
            agent.nextPosition = transform.position;
        }

        // FIX: Đồng bộ CharacterController về trạng thái
        // đứng yên, thay vì chỉ dừng NavMeshAgent.
        if (controller && controller.enabled)
        {
            controller.SimpleMove(Vector3.zero);
        }

        LogEvent("Đứng chờ trước khi tiếp tục.");
    }

    private void UpdateWaiting()
    {
        if (Time.time < actionDeadline)
            return;

        state = AxeAction.Free;

        nextAttackAt = Mathf.Max(
            nextAttackAt,
            Time.time
        );

        ReleaseMovement();
        LogEvent("Hoàn tất nhặt rìu và lùi/chờ.");
    }

    /// <summary>
    /// Di chuyển riêng khi tìm rìu hoặc lùi.
    /// Vẫn dùng NavMeshAgent để tìm đường,
    /// CharacterController để thực hiện di chuyển.
    ///
    /// Animation dựa trên vận tốc đã thực hiện,
    /// không dựa vào vận tốc NavMesh đang mong muốn.
    /// </summary>
    private void MoveAlongNavMesh(
        Vector3 destination,
        float speed,
        float repathSeconds)
    {
        if (!agent ||
            !controller ||
            !agent.enabled ||
            !controller.enabled ||
            !agent.isOnNavMesh)
        {
            customVelocity = Vector3.zero;
            return;
        }

        agent.nextPosition = transform.position;
        agent.speed = Mathf.Max(0.1f, speed);

        if (Time.time >= nextRepathAt)
        {
            nextRepathAt =
                Time.time + Mathf.Max(0.05f, repathSeconds);

            if (NavMesh.SamplePosition(
                destination,
                out NavMeshHit hit,
                1.5f,
                agent.areaMask))
            {
                agent.isStopped = false;
                agent.SetDestination(hit.position);
            }
            else
            {
                agent.isStopped = true;
                customVelocity = Vector3.zero;
                controller.SimpleMove(Vector3.zero);
                return;
            }
        }

        if (agent.pathPending ||
            !agent.hasPath ||
            agent.pathStatus != NavMeshPathStatus.PathComplete)
        {
            customVelocity = Vector3.zero;
            controller.SimpleMove(Vector3.zero);
            return;
        }

        Vector3 requestedVelocity =
            Flat(agent.desiredVelocity);

        requestedVelocity = Vector3.ClampMagnitude(
            requestedVelocity,
            Mathf.Max(0.1f, speed)
        );

        controller.SimpleMove(requestedVelocity);
        agent.nextPosition = transform.position;

        // FIX: Vận tốc di chuyển thực tế.
        // Khi CharacterController bị chặn,
        // animation không tiếp tục Walk tại chỗ.
        customVelocity = Flat(controller.velocity);
    }

    private void LockMovement()
    {
        if (!movementLocked &&
            movement &&
            movement.enabled)
        {
            movementLocked = true;
            movement.enabled = false;
        }

        if (agent &&
            agent.enabled &&
            agent.isOnNavMesh)
        {
            agent.isStopped = true;
            agent.ResetPath();
            agent.nextPosition = transform.position;
        }

        customVelocity = Vector3.zero;

        if (controller && controller.enabled)
            controller.SimpleMove(Vector3.zero);
    }

    private void ReleaseMovement()
    {
        if (health && health.IsDead)
            return;

        if (agent &&
            agent.enabled &&
            agent.isOnNavMesh)
        {
            agent.nextPosition = transform.position;
            agent.isStopped = false;
            agent.ResetPath();
        }

        if (movementLocked && movement)
            movement.enabled = true;

        movementLocked = false;
        customVelocity = Vector3.zero;
    }

    private void CancelCurrentAction()
    {
        if (state == AxeAction.Free)
            return;

        LogEvent("Hành động bị ngắt.");

        ClearAttackState();

        if (agent &&
            agent.enabled &&
            agent.isOnNavMesh)
        {
            agent.isStopped = true;
            agent.ResetPath();
        }

        // Khi Knockback đang chạy, không lập tức
        // mở AI để tránh tranh quyền di chuyển.
        // Update sẽ mở lại sau khi Knockback kết thúc.
    }

    /// <summary>
    /// Chạy sau ZimboEnemyVisual LateUpdate.
    /// Chỉ ghi đè Sprite của riêng Zimbo Axe.
    /// </summary>
    private void LateUpdate()
    {
        if (!initialized || !bodyRenderer)
            return;

        if (visual.IsPlayingDeath)
        {
            DrawDeathSprite();
            return;
        }

        deathAnimationStarted = false;

        if (state == AxeAction.Throwing ||
            state == AxeAction.Melee ||
            state == AxeAction.TakingAxe)
        {
            DrawActionSprite();
            return;
        }

        // FIX: Khi có rìu, trạng thái Waiting cũng
        // phải được ZimboAxeCombat điều khiển Sprite.
        //
        // Trước đây chỉ Retreating được xử lý,
        // khiến Waiting giữ Walk của Movement cũ.
        if (hasAxe &&
            state != AxeAction.Retreating &&
            state != AxeAction.Waiting)
        {
            return;
        }

        Vector3 aim = GetVisualAim();
        string direction = DirectionFromVector(aim);

        bool isMoving;

        if (state == AxeAction.Waiting)
        {
            // FIX: Trong lúc chờ trước khi ném tiếp,
            // Zimbo đã dừng nên bắt buộc phát Idle.
            //
            // Không đọc movement.IsMoving vì
            // Movement đang bị tạm khóa.
            isMoving = false;
        }
        else if (state == AxeAction.Retrieving ||
                 state == AxeAction.Retreating)
        {
            // Vận tốc thực tế do CharacterController
            // thực hiện ở MoveAlongNavMesh.
            isMoving =
                customVelocity.sqrMagnitude > 0.0001f;
        }
        else
        {
            isMoving = movement.IsMoving;
        }

        Sprite[] frames = hasAxe
            ? visualData.GetFrames(direction, isMoving)
            : visualData.GetNoAxeFrames(direction, isMoving);

        DrawLoopingFrames(
            frames,
            Time.time,
            noAxeMovementFPS
        );
    }

    private void DrawActionSprite()
    {
        if (activeFrames == null ||
            activeFrames.Length == 0)
        {
            return;
        }

        float elapsed = Time.time - actionStartedAt;
        float fps = GetCurrentAnimationFPS();

        int frame = Mathf.FloorToInt(elapsed * fps);

        frame = Mathf.Clamp(
            frame,
            0,
            activeFrames.Length - 1
        );

        DrawSprite(activeFrames[frame]);
    }

    private void DrawDeathSprite()
    {
        if (hasAxe)
            return;

        if (!deathAnimationStarted)
        {
            deathAnimationStarted = true;
            deathStartedAt = Time.time;

            deathFrames =
                visualData.GetNoAxeDeathFrames(
                    visual.DeathSide,
                    false
                );
        }

        if (deathFrames == null ||
            deathFrames.Length == 0)
        {
            return;
        }

        int frame = Mathf.FloorToInt(
            (Time.time - deathStartedAt) *
            Mathf.Max(0.1f, noAxeDeathFPS)
        );

        frame = Mathf.Clamp(
            frame,
            0,
            deathFrames.Length - 1
        );

        DrawSprite(deathFrames[frame]);
    }

    private void DrawLoopingFrames(
        Sprite[] frames,
        float time,
        float fps)
    {
        if (frames == null || frames.Length == 0)
            return;

        int frame = Mathf.FloorToInt(
            time * Mathf.Max(0.1f, fps)
        );

        frame %= frames.Length;

        DrawSprite(frames[frame]);
    }

    private void DrawSprite(Sprite sprite)
    {
        if (sprite && bodyRenderer.sprite != sprite)
            bodyRenderer.sprite = sprite;
    }

    private Vector3 GetVisualAim()
    {
        if (state == AxeAction.Retrieving ||
            state == AxeAction.Retreating)
        {
            if (customVelocity.sqrMagnitude > 0.0001f)
                return customVelocity;
        }

        if (state == AxeAction.Waiting)
            return lockedDirection;

        return movement.LookDirection;
    }

    private void LockDirection(Vector3 aim)
    {
        aim = Flat(aim);

        if (aim.sqrMagnitude < 0.0001f)
            aim = Vector3.back;

        lockedDirection = aim.normalized;

        lockedDirectionName =
            DirectionFromVector(lockedDirection);
    }

    private static string DirectionFromVector(Vector3 aim)
    {
        aim = Flat(aim);

        if (Mathf.Abs(aim.x) >= Mathf.Abs(aim.z))
        {
            return aim.x >= 0f ? "Right" : "Left";
        }

        return aim.z >= 0f ? "Up" : "Down";
    }

    private static Vector3 Flat(Vector3 value)
    {
        value.y = 0f;
        return value;
    }

    private void LogEvent(string message)
    {
        if (logEvents)
        {
            Debug.Log(
                "[Zimbo Axe] " + name + ": " + message,
                this
            );
        }
    }

    private void OnDisable()
    {
        if (!initialized)
            return;

        ClearAttackState();
        waitingForKnockback = false;

        // Không để Movement bị tắt vĩnh viễn
        // nếu component Axe Combat bị vô hiệu hóa.
        if (movementLocked &&
            movement &&
            health &&
            !health.IsDead)
        {
            ReleaseMovement();
        }
    }

    private void OnValidate()
    {
        throwRange = Mathf.Max(0f, throwRange);

        minimumThrowDistance =
            Mathf.Max(0f, minimumThrowDistance);

        throwCooldown =
            Mathf.Max(0f, throwCooldown);

        throwAnimationFPS =
            Mathf.Max(0.1f, throwAnimationFPS);

        throwReleaseFrame =
            Mathf.Max(1, throwReleaseFrame);

        throwDamage = Mathf.Max(0f, throwDamage);

        projectileSpeed =
            Mathf.Max(0.1f, projectileSpeed);

        projectileMaxDistance =
            Mathf.Max(0.1f, projectileMaxDistance);

        throwSpawnHeight =
            Mathf.Max(0f, throwSpawnHeight);

        throwSpawnForward =
            Mathf.Max(0f, throwSpawnForward);

        throwTargetHeight =
            Mathf.Max(0f, throwTargetHeight);

        projectileRadius =
            Mathf.Max(0.01f, projectileRadius);

        projectileGravity =
            Mathf.Max(0.1f, projectileGravity);

        axeLandedLifetime =
            Mathf.Max(0.1f, axeLandedLifetime);

        projectileFlyingFPS =
            Mathf.Max(0.1f, projectileFlyingFPS);

        projectileLandingFPS =
            Mathf.Max(0.1f, projectileLandingFPS);

        meleeRange = Mathf.Max(0f, meleeRange);
        meleeAngle = Mathf.Clamp(meleeAngle, 0f, 360f);
        meleeDamage = Mathf.Max(0f, meleeDamage);

        meleeAnimationFPS =
            Mathf.Max(0.1f, meleeAnimationFPS);

        meleeDamageFrame =
            Mathf.Max(1, meleeDamageFrame);

        meleeCooldown = Mathf.Max(0f, meleeCooldown);

        pickupDistance =
            Mathf.Max(0.01f, pickupDistance);

        pickupHeightTolerance =
            Mathf.Max(0f, pickupHeightTolerance);

        retrieveMoveSpeed =
            Mathf.Max(0.1f, retrieveMoveSpeed);

        retrieveRepathInterval =
            Mathf.Max(0.05f, retrieveRepathInterval);

        retrieveTimeout =
            Mathf.Max(0.1f, retrieveTimeout);

        takingAxeFPS = Mathf.Max(0.1f, takingAxeFPS);
        retreatDistance = Mathf.Max(0f, retreatDistance);

        retreatMoveSpeed =
            Mathf.Max(0.1f, retreatMoveSpeed);

        retreatTimeout =
            Mathf.Max(0.1f, retreatTimeout);

        waitAfterPickup =
            Mathf.Max(0f, waitAfterPickup);

        noAxeMovementFPS =
            Mathf.Max(0.1f, noAxeMovementFPS);

        noAxeDeathFPS =
            Mathf.Max(0.1f, noAxeDeathFPS);
    }

    private void OnDrawGizmosSelected()
    {
        if (!showDebugGizmos)
            return;

        Gizmos.color = Color.yellow;

        Gizmos.DrawWireSphere(
            transform.position,
            Mathf.Max(0f, meleeRange)
        );

        Gizmos.color = Color.red;

        Gizmos.DrawWireSphere(
            transform.position,
            Mathf.Max(0f, throwRange)
        );

        Gizmos.color = Color.cyan;

        Gizmos.DrawWireSphere(
            transform.position,
            Mathf.Max(0f, pickupDistance)
        );
    }
}
