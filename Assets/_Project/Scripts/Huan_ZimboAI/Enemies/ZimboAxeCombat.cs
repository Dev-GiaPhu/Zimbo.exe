
using UnityEngine;
using UnityEngine.AI;

/// <summary>
/// Chiến đấu riêng của Zimbo Axe.
///
/// - Cầm rìu: đánh cận chiến hoặc ném rìu.
/// - Mất rìu: đánh theo bộ animation No-Axe.
/// - Tự tìm và nhặt rìu nếu được phép.
/// - Sau khi nhặt: Taking-Axe, lùi và chờ.
/// - Giữ nguyên tốc độ riêng của nhặt rìu và lùi.
/// - Animation di chuyển dựa trên vận tốc thực tế.
///
/// Chunk Dormancy:
/// - Giữ trạng thái hành động khi Chunk unload.
/// - Dừng rìu độc lập để không gây damage ngầm.
/// - Tiếp tục đúng animation khi Chunk load lại.
/// - Không tạo lại rìu đã phóng.
/// - Dọn rìu khi Zimbo ngủ đông bị xóa.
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
        "Không tự sinh rìu nếu chiếc đã ném biến mất."
    )]
    [SerializeField]
    private bool startsWithAxe = true;

    [Tooltip(
        "Bật: khi rìu nằm đất, Zimbo tìm và nhặt lại.\n" +
        "Tắt: vẫn nhặt nếu vô tình đi đủ gần rìu."
    )]
    [SerializeField]
    private bool autoRetrieveAxe = true;

    [Header("2. Ném rìu")]

    [Tooltip(
        "Khoảng cách tối đa bắt đầu ném rìu.\n" +
        "Cần trực tiếp nhìn thấy Player."
    )]
    [SerializeField]
    private float throwRange = 7f;

    [Tooltip(
        "Khoảng cách tối thiểu ưu tiên ném rìu.\n" +
        "Gần hơn sẽ ưu tiên đánh cận chiến."
    )]
    [SerializeField]
    private float minimumThrowDistance = 1.5f;

    [Tooltip(
        "Thời gian hồi sau một lần ném rìu.\n" +
        "Đơn vị giây."
    )]
    [SerializeField]
    private float throwCooldown = 1.2f;

    [Tooltip(
        "FPS animation Second-Attack ném rìu.\n" +
        "Asset có 9 frame mỗi hướng."
    )]
    [SerializeField]
    private float throwAnimationFPS = 12f;

    [Tooltip(
        "Frame thả rìu trong animation ném.\n" +
        "Đếm từ 1. Ví dụ: 5 là frame thứ 5."
    )]
    [SerializeField]
    private int throwReleaseFrame = 5;

    [Tooltip(
        "Sát thương khi rìu đang bay chạm Player.\n" +
        "Không gây damage khi rơi hoặc nằm đất."
    )]
    [SerializeField]
    private float throwDamage = 12f;

    [Tooltip(
        "Tốc độ bay của rìu, Unity Unit/giây."
    )]
    [SerializeField]
    private float projectileSpeed = 11f;

    [Tooltip(
        "Khoảng cách bay tối đa trước khi rìu rơi."
    )]
    [SerializeField]
    private float projectileMaxDistance = 12f;

    [Tooltip(
        "Chiều cao phóng rìu so với chân Zimbo."
    )]
    [SerializeField]
    private float throwSpawnHeight = 0.75f;

    [Tooltip(
        "Khoảng dịch điểm phóng về trước Zimbo."
    )]
    [SerializeField]
    private float throwSpawnForward = 0.45f;

    [Tooltip(
        "Độ cao điểm ngắm trên Transform Player."
    )]
    [SerializeField]
    private float throwTargetHeight = 0.65f;

    [Header("3. Va chạm và rìu rơi")]

    [Tooltip(
        "Bán kính kiểm tra va chạm rìu."
    )]
    [SerializeField]
    private float projectileRadius = 0.14f;

    [Tooltip(
        "Gia tốc rơi của rìu sau khi ngừng bay."
    )]
    [SerializeField]
    private float projectileGravity = 18f;

    [Tooltip(
        "Thời gian rìu tồn tại sau khi tiếp đất.\n" +
        "Hết thời gian sẽ biến mất."
    )]
    [SerializeField]
    private float axeLandedLifetime = 20f;

    [Tooltip(
        "FPS Sprite rìu khi đang bay."
    )]
    [SerializeField]
    private float projectileFlyingFPS = 15f;

    [Tooltip(
        "FPS animation rìu tiếp đất."
    )]
    [SerializeField]
    private float projectileLandingFPS = 12f;

    [Tooltip(
        "Layer rìu có thể va chạm khi bay.\n" +
        "Nên bao gồm Player, công trình và mặt đất."
    )]
    [SerializeField]
    private LayerMask projectileCollisionLayers = ~0;

    [Tooltip(
        "Layer dùng để tìm mặt đất khi rìu rơi."
    )]
    [SerializeField]
    private LayerMask projectileGroundLayers = ~0;

    [Header("4. First-Attack cận chiến")]

    [Tooltip(
        "Khoảng cách gây sát thương cận chiến.\n" +
        "Kiểm tra tại đúng Damage Frame."
    )]
    [SerializeField]
    private float meleeRange = 1.1f;

    [Tooltip(
        "Góc đánh cận chiến tổng cộng, tính bằng độ."
    )]
    [SerializeField]
    private float meleeAngle = 90f;

    [Tooltip(
        "Sát thương First-Attack khi có hoặc không có rìu."
    )]
    [SerializeField]
    private float meleeDamage = 5f;

    [Tooltip(
        "FPS animation First-Attack."
    )]
    [SerializeField]
    private float meleeAnimationFPS = 12f;

    [Tooltip(
        "Frame kiểm tra sát thương cận chiến.\n" +
        "Đếm từ 1."
    )]
    [SerializeField]
    private int meleeDamageFrame = 4;

    [Tooltip(
        "Thời gian hồi sau First-Attack, tính bằng giây."
    )]
    [SerializeField]
    private float meleeCooldown = 1.1f;

    [Header("5. Nhặt rìu")]

    [Tooltip(
        "Khoảng cách cần đạt để nhặt rìu nằm đất."
    )]
    [SerializeField]
    private float pickupDistance = 0.65f;

    [Tooltip(
        "Độ lệch chiều cao tối đa cho phép nhặt rìu."
    )]
    [SerializeField]
    private float pickupHeightTolerance = 1.25f;

    [Tooltip(
        "Tốc độ đi tới rìu khi tự tìm nhặt.\n" +
        "Chỉ dùng cho hành động nhặt rìu."
    )]
    [SerializeField]
    private float retrieveMoveSpeed = 1.6f;

    [Tooltip(
        "Chu kỳ cập nhật đường NavMesh tới rìu."
    )]
    [SerializeField]
    private float retrieveRepathInterval = 0.25f;

    [Tooltip(
        "Thời gian tối đa thử đi nhặt rìu."
    )]
    [SerializeField]
    private float retrieveTimeout = 8f;

    [Tooltip(
        "FPS animation Taking-Axe khi nhặt rìu."
    )]
    [SerializeField]
    private float takingAxeFPS = 10f;

    [Header("6. Lùi và chờ sau khi nhặt")]

    [Tooltip(
        "Khoảng cách cố gắng lùi khỏi Player\n" +
        "sau khi đã nhặt lại rìu."
    )]
    [SerializeField]
    private float retreatDistance = 3f;

    [Tooltip(
        "Tốc độ lùi sau khi nhặt rìu.\n" +
        "Không phải tốc độ di chuyển thông thường."
    )]
    [SerializeField]
    private float retreatMoveSpeed = 1.8f;

    [Tooltip(
        "Thời gian tối đa thực hiện hành động lùi."
    )]
    [SerializeField]
    private float retreatTimeout = 2.5f;

    [Tooltip(
        "Thời gian đứng chờ sau khi lùi."
    )]
    [SerializeField]
    private float waitAfterPickup = 1f;

    [Header("7. Hiển thị No-Axe")]

    [Tooltip(
        "FPS Idle/Walk khi Zimbo không còn rìu."
    )]
    [SerializeField]
    private float noAxeMovementFPS = 12f;

    [Tooltip(
        "FPS Death animation khi không còn rìu."
    )]
    [SerializeField]
    private float noAxeDeathFPS = 12f;

    [Header("8. Debug")]

    [Tooltip(
        "In sự kiện ném, nhặt và thay đổi trạng thái Axe."
    )]
    [SerializeField]
    private bool logEvents = false;

    [Tooltip(
        "Vẽ phạm vi ném, đánh và nhặt rìu trong Scene."
    )]
    [SerializeField]
    private bool showDebugGizmos = true;

    public bool HasAxe => hasAxe;

    public bool IsAttacking =>
        state == AxeAction.Throwing ||
        state == AxeAction.Melee;

    public bool IsBusy => state != AxeAction.Free;

    public bool IsSuspendedForChunkDormancy =>
        suspendedForChunkDormancy;

    public Vector3 LockedDirection => lockedDirection;
    public string LockedDirectionName => lockedDirectionName;

    public float ThrowDamage => throwDamage;

    /// <summary>Server, trước khi Spawn: nhân sát thương (ADV-DF-36).</summary>
    public void ApplyDamageMultiplier(float multiplier)
    {
        multiplier = Mathf.Max(0f, multiplier);
        meleeDamage *= multiplier;
        throwDamage *= multiplier;
    }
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

    // Trạng thái runtime, không xuất Inspector.
    private bool suspendedForChunkDormancy;
    private float chunkDormancyStartedAt;
    private bool projectileWasActiveBeforeDormancy;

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

        if (genericAttack && genericAttack.enabled)
            genericAttack.enabled = false;

        agent.updatePosition = false;
        agent.updateRotation = false;

        hasAxe = startsWithAxe;
        initialized = true;
    }

    private void Update()
    {
        if (!initialized || suspendedForChunkDormancy)
            return;

        if (health.IsDead)
        {
            CancelCurrentAction();
            return;
        }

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

        ZimboAxeProjectile newProjectile =
            CreateAxeProjectile(
                spawnPoint,
                throwDirection,
                lockedDirectionName
            );

        projectile = newProjectile;
        hasAxe = false;
        retrievalAbandoned = false;

        // INT-DF-13: Client tạo bản sao chỉ để hiển thị.
        ZimboOnlineEnemyBridge bridge = GetComponent<ZimboOnlineEnemyBridge>();

        if (bridge && bridge.IsSpawned && bridge.IsServer)
            bridge.ServerBroadcastAxeThrow(spawnPoint, throwDirection, lockedDirectionName);

        LogEvent("Đã thả rìu ở frame ném.");
    }

    private ZimboAxeProjectile clientVisualAxe;

    /// <summary>Client: tạo rìu bay chỉ để hiển thị (không gây sát thương).</summary>
    public void ClientSpawnVisualAxe(Vector3 spawnPoint, Vector3 direction, string facing)
    {
        ClientRemoveVisualAxe();
        clientVisualAxe = CreateAxeProjectile(spawnPoint, direction, facing);
        clientVisualAxe.MarkVisualOnly();
    }

    /// <summary>Client: Server đã nhặt rìu, xóa bản sao hiển thị.</summary>
    public void ClientRemoveVisualAxe()
    {
        if (clientVisualAxe)
            Destroy(clientVisualAxe.gameObject);

        clientVisualAxe = null;
    }

    private ZimboAxeProjectile CreateAxeProjectile(
        Vector3 spawnPoint,
        Vector3 throwDirection,
        string facing)
    {
        GameObject axeObject = new GameObject(
            "Zimbo_Axe_Thrown"
        );

        axeObject.transform.position = spawnPoint;

        ZimboAxeProjectile newProjectile =
            axeObject.AddComponent<ZimboAxeProjectile>();

        newProjectile.Initialize(
            this,
            visualData,
            facing,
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
            0,
            currentHitKey + "_Projectile",
            logEvents
        );

        return newProjectile;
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

        Vector3 toPlayer =
            Flat(attackTarget.position - transform.position);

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

        if (Mathf.Abs(delta.y) > pickupHeightTolerance)
            return false;

        if (Flat(delta).magnitude > pickupDistance)
            return false;

        if (!projectile.TryCollect(this))
            return false;

        ZimboOnlineEnemyBridge bridge = GetComponent<ZimboOnlineEnemyBridge>();

        if (bridge && bridge.IsSpawned && bridge.IsServer)
            bridge.ServerBroadcastAxeCollected();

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

        activeFrames =
            visualData.GetTakingAxeFrames(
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

        customVelocity = Vector3.zero;

        if (agent &&
            agent.enabled &&
            agent.isOnNavMesh)
        {
            agent.isStopped = true;
            agent.ResetPath();
            agent.nextPosition = transform.position;
        }

        if (controller && controller.enabled)
            controller.SimpleMove(Vector3.zero);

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

        customVelocity =
            Flat(controller.velocity);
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
    }

    // ========================================
    // CHUNK DORMANCY
    // ========================================

    /// <summary>
    /// Đóng băng trạng thái Axe khi Chunk unload.
    ///
    /// Không thay đổi HasAxe, state, actionApplied
    /// hoặc quyền điều khiển của Movement.
    ///
    /// Projectile nằm ngoài hierarchy của Zimbo,
    /// vì vậy phải tạm dừng riêng.
    /// </summary>
    public void SuspendForChunkDormancy()
    {
        if (!initialized ||
            suspendedForChunkDormancy)
        {
            return;
        }

        suspendedForChunkDormancy = true;
        chunkDormancyStartedAt = Time.time;

        customVelocity = Vector3.zero;

        projectileWasActiveBeforeDormancy =
            projectile &&
            projectile.gameObject.activeSelf;

        if (projectileWasActiveBeforeDormancy)
        {
            projectile.gameObject.SetActive(false);
        }

        LogEvent(
            "Suspend Chunk. State=" + state +
            ", HasAxe=" + hasAxe
        );
    }

    /// <summary>
    /// Tiếp tục hành động sau khi NavMesh đã sẵn sàng.
    ///
    /// Các mốc thời gian được dời bằng đúng
    /// thời gian Zimbo bị tạm dừng.
    ///
    /// Không tạo rìu mới hoặc phát lại frame damage.
    /// </summary>
    public void ResumeFromChunkDormancy()
    {
        if (!suspendedForChunkDormancy)
            return;

        float paused = Mathf.Max(
            0f,
            Time.time - chunkDormancyStartedAt
        );

        actionStartedAt += paused;

        if (actionDeadline > 0f)
            actionDeadline += paused;

        if (nextAttackAt > 0f)
            nextAttackAt += paused;

        if (deathStartedAt > 0f)
            deathStartedAt += paused;

        // Đường NavMesh cũ không còn đáng tin
        // sau khi Chunk đã unload/load lại.
        nextRepathAt = 0f;

        customVelocity = Vector3.zero;

        // Khôi phục khóa Movement nếu Axe vẫn
        // đang xử lý một hành động riêng.
        if (movementLocked && movement)
            movement.enabled = false;

        if (agent &&
            agent.enabled &&
            agent.isOnNavMesh)
        {
            agent.nextPosition = transform.position;

            if (state == AxeAction.Retrieving ||
                state == AxeAction.Retreating)
            {
                agent.isStopped = false;
                agent.ResetPath();
            }
        }

        suspendedForChunkDormancy = false;

        if (projectile &&
            projectileWasActiveBeforeDormancy)
        {
            projectile.gameObject.SetActive(true);
        }

        projectileWasActiveBeforeDormancy = false;

        LogEvent(
            "Resume Chunk. State=" + state +
            ", HasAxe=" + hasAxe
        );
    }

    /// <summary>
    /// Xóa projectile độc lập khi chủ sở hữu
    /// đang ngủ đông bị Destroy vĩnh viễn.
    /// </summary>
    public void DisposeChunkDormancy()
    {
        if (projectile)
        {
            Destroy(projectile.gameObject);
            projectile = null;
        }

        projectileWasActiveBeforeDormancy = false;
        suspendedForChunkDormancy = false;
    }

    // ========================================
    // HIỂN THỊ ANIMATION
    // ========================================

    private void LateUpdate()
    {
        if (!initialized ||
            suspendedForChunkDormancy ||
            !bodyRenderer)
        {
            return;
        }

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
            isMoving = false;
        }
        else if (state == AxeAction.Retrieving ||
                 state == AxeAction.Retreating)
        {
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

        float elapsed =
            Time.time - actionStartedAt;

        float fps = GetCurrentAnimationFPS();

        int frame =
            Mathf.FloorToInt(elapsed * fps);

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

    private static string DirectionFromVector(
        Vector3 aim)
    {
        aim = Flat(aim);

        if (Mathf.Abs(aim.x) >= Mathf.Abs(aim.z))
        {
            return aim.x >= 0f
                ? "Right"
                : "Left";
        }

        return aim.z >= 0f
            ? "Up"
            : "Down";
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
                "[Zimbo Axe] " + name +
                ": " + message,
                this
            );
        }
    }

    private void OnDisable()
    {
        if (!initialized)
            return;

        // Dormancy đã lưu trạng thái trước khi
        // GameObject được SetActive(false).
        //
        // Không được hủy animation, projectile,
        // Movement lock hoặc trạng thái nhặt rìu.
        if (suspendedForChunkDormancy)
            return;

        // Giữ xử lý ban đầu khi component bị
        // vô hiệu hóa vì một nguyên nhân khác.
        ClearAttackState();
        waitingForKnockback = false;

        if (movementLocked &&
            movement &&
            health &&
            !health.IsDead)
        {
            ReleaseMovement();
        }
    }

    private void OnDestroy()
    {
        // Chỉ dọn projectile khi chủ sở hữu
        // bị Destroy trong lúc đang ngủ đông.
        // Không thay đổi hành vi hủy Zimbo
        // bình thường của hệ combat hiện có.
        if (suspendedForChunkDormancy)
        {
            DisposeChunkDormancy();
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

        meleeAngle =
            Mathf.Clamp(meleeAngle, 0f, 360f);

        meleeDamage =
            Mathf.Max(0f, meleeDamage);

        meleeAnimationFPS =
            Mathf.Max(0.1f, meleeAnimationFPS);

        meleeDamageFrame =
            Mathf.Max(1, meleeDamageFrame);

        meleeCooldown =
            Mathf.Max(0f, meleeCooldown);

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

        takingAxeFPS =
            Mathf.Max(0.1f, takingAxeFPS);

        retreatDistance =
            Mathf.Max(0f, retreatDistance);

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
