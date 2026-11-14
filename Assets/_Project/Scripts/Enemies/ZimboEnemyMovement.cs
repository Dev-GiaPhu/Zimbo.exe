
using UnityEngine;
using UnityEngine.AI;

/// <summary>
/// M03/1: Zimbo di chuyển bằng CharacterController,
/// NavMeshAgent chỉ tìm đường.
/// Nhìn thấy Player -> truy đuổi; mất dấu -> đến vị trí
/// thấy cuối, tìm kiếm; thất bại -> lang thang tự do.
/// Thính giác và cảnh báo đồng loại làm ở bước M03 tiếp theo.
/// </summary>
[RequireComponent(typeof(CharacterController))]
[RequireComponent(typeof(NavMeshAgent))]
[DefaultExecutionOrder(100)]
public class ZimboEnemyMovement : MonoBehaviour
{
    public enum AwarenessMode
    {
        Wandering,
        Chasing,
        Searching
    }

    [Header("1. Mục tiêu")]

    [Tooltip(
        "Transform gốc của Player. Để trống sẽ tự tìm " +
        "ZimboPlayerMovement trong Scene."
    )]
    [SerializeField] private Transform target;

    [Header("2. Di chuyển và NavMesh")]

    [Tooltip("Tốc độ Zimbo di chuyển, đơn vị Unity/giây.")]
    [Min(0f)]
    [SerializeField] private float moveSpeed = 1.4f;

    [Tooltip(
        "Khoảng cách Zimbo dừng trước Player khi đang truy đuổi."
    )]
    [Min(0f)]
    [SerializeField] private float stoppingDistance = 0.85f;

    [Tooltip(
        "Chu kỳ cập nhật đường đi tới mục tiêu. " +
        "Mặc định 0.25 giây."
    )]
    [Min(0.05f)]
    [SerializeField] private float repathInterval = 0.25f;

    [Tooltip(
        "Khoảng cách tìm điểm gần vị trí cần tới trên NavMesh."
    )]
    [Min(0.1f)]
    [SerializeField] private float targetSampleDistance = 1f;

    [Header("3. Thị giác — hình nón phía trước")]

    [Tooltip(
        "Bán kính nhìn Player, đơn vị Unity. " +
        "Khác với khoảng cách nghe tiếng."
    )]
    [Min(0.1f)]
    [SerializeField] private float detectionRange = 16f;

    [Tooltip(
        "Góc MỞ TOÀN BỘ hình nón quan sát trước mặt Zimbo, " +
        "đơn vị độ. Ví dụ 110 nghĩa là mỗi bên 55 độ."
    )]
    [Range(1f, 179f)]
    [SerializeField] private float visionAngle = 110f;

    [Tooltip(
        "Độ cao mắt Zimbo so với chân (Y), đơn vị Unity. " +
        "Prefab Small hiện có CharacterController cao 1 đơn vị."
    )]
    [Min(0f)]
    [SerializeField] private float eyeHeight = 0.75f;

    [Tooltip(
        "Độ cao điểm nhìn trên Player so với gốc Player (Y). " +
        "Thường đặt gần giữa thân."
    )]
    [Min(0f)]
    [SerializeField] private float playerViewHeight = 0.85f;

    [Tooltip(
        "Các Layer có thể cản tia nhìn. " +
        "Mặc định Everything; nên chọn layer vật cản " +
        "và công trình, không chọn nền Grass nếu có Collider " +
        "phủ mặt đất. Collider của chính Zimbo và Player " +
        "được bỏ qua trong kiểm tra."
    )]
    [SerializeField] private LayerMask visionBlockerLayers = ~0;

    [Tooltip(
        "Khoảng thời gian giữa các lần kiểm tra nhìn thấy " +
        "Player. Mặc định 0.12 giây; không Raycast mỗi frame."
    )]
    [Min(0.02f)]
    [SerializeField] private float visionCheckInterval = 0.12f;

    [Header("4. Lang thang tự do — Q422")]

    [Tooltip(
        "Bán kính chọn điểm đi tiếp quanh VỊ TRÍ HIỆN TẠI; " +
        "không giới hạn Zimbo quanh Spawn."
    )]
    [Min(0.5f)]
    [SerializeField] private float wanderStepRadius = 6f;

    [Tooltip(
        "Khoảng cách tính là đã tới điểm lang thang/tìm kiếm, " +
        "đơn vị Unity."
    )]
    [Min(0.05f)]
    [SerializeField] private float waypointArrivalDistance = 0.6f;

    [Tooltip(
        "Thời gian nghỉ ngắn nhất giữa hai chặng lang thang, " +
        "tính bằng giây."
    )]
    [Min(0f)]
    [SerializeField] private float wanderPauseMin = 0.35f;

    [Tooltip(
        "Thời gian nghỉ dài nhất giữa hai chặng lang thang, " +
        "tính bằng giây."
    )]
    [Min(0f)]
    [SerializeField] private float wanderPauseMax = 1.1f;

    [Tooltip(
        "Số lần thử tìm điểm lang thang/tìm kiếm " +
        "có đường NavMesh hợp lệ."
    )]
    [Range(1, 30)]
    [SerializeField] private int destinationAttempts = 10;

    [Header("5. Mất dấu và tìm kiếm — Q418")]

    [Tooltip(
        "Thời gian chủ động tìm Player sau khi ĐÃ ĐẾN " +
        "vị trí nhìn thấy cuối, tính bằng giây."
    )]
    [Min(0.1f)]
    [SerializeField] private float searchDuration = 6f;

    [Tooltip(
        "Bán kính chọn điểm tìm kiếm xung quanh vị trí " +
        "nhìn thấy cuối, đơn vị Unity."
    )]
    [Min(0.5f)]
    [SerializeField] private float searchRadius = 4f;

    [Tooltip(
        "Thời gian tối đa thử đi đến vị trí cuối cùng " +
        "trước khi bỏ cuộc nếu không có đường hợp lệ."
    )]
    [Min(0.5f)]
    [SerializeField] private float maxTravelToLastSeen = 12f;

    [Header("6. Kiểm tra")]

    [Tooltip(
        "Vẽ hình nón quan sát, điểm cuối thấy Player " +
        "và điểm AI đang đi khi chọn Zimbo ở Scene View."
    )]
    [SerializeField] private bool showDebugGizmos = true;

    [Tooltip(
        "Ghi Console khi Zimbo chuyển giữa " +
        "Wandering, Chasing, Searching."
    )]
    [SerializeField] private bool logStateChanges = false;

    public Vector3 LookDirection { get; private set; } =
        Vector3.back;

    public bool IsMoving { get; private set; }

    public Transform Target => target;

    public AwarenessMode CurrentMode { get; private set; } =
        AwarenessMode.Wandering;

    public bool CanSeePlayer { get; private set; }

    public Vector3 LastSeenPosition { get; private set; }

    private CharacterController controller;
    private NavMeshAgent agent;
    private ZimboPlayerHealth targetHealth;
    private NavMeshPath pathProbe;

    // Bộ đệm cố định hạn chế cấp phát khi kiểm tra tia nhìn.
    private readonly RaycastHit[] visionHits =
        new RaycastHit[32];

    private float nextVisionCheck;
    private float nextRepathTime;
    private float nextPlayerSearchTime;
    private float pauseUntil;
    private float searchClock;
    private float travelClock;

    private bool hasWaypoint;
    private bool reachedLastSeen;
    private Vector3 waypoint;
    private bool warnedAboutNavMesh;

    private void Awake()
    {
        controller = GetComponent<CharacterController>();
        agent = GetComponent<NavMeshAgent>();
        pathProbe = new NavMeshPath();

        agent.updatePosition = false;
        agent.updateRotation = false;
        agent.updateUpAxis = false;
        agent.speed = moveSpeed;
        agent.stoppingDistance = 0f;
    }

    private void Start()
    {
        FindPlayerIfNeeded();

        nextVisionCheck = Time.time +
            Random.Range(0f, visionCheckInterval);

        nextRepathTime = Time.time +
            Random.Range(0f, repathInterval);
    }

    private void Update()
    {
        IsMoving = false;
        FindPlayerIfNeeded();

        if (!agent || !agent.enabled || !agent.isOnNavMesh)
        {
            if (!warnedAboutNavMesh)
            {
                warnedAboutNavMesh = true;

                Debug.LogWarning(
                    "[Zimbo M03] Zimbo chưa đứng trên NavMesh hợp lệ. " +
                    "Kiểm tra vị trí prefab và NavMesh Surface/Bake.",
                    this
                );
            }

            controller.SimpleMove(Vector3.zero);
            return;
        }

        warnedAboutNavMesh = false;

        agent.nextPosition = transform.position;
        agent.speed = moveSpeed;
        agent.stoppingDistance = 0f;

        if (Time.time >= nextVisionCheck)
        {
            nextVisionCheck = Time.time +
                Mathf.Max(0.02f, visionCheckInterval);

            UpdatePerception();
        }

        switch (CurrentMode)
        {
            case AwarenessMode.Chasing:
                UpdateChasing();
                break;

            case AwarenessMode.Searching:
                UpdateSearching();
                break;

            default:
                UpdateWandering();
                break;
        }

        agent.nextPosition = transform.position;
    }

    // ========================================
    // NHẬN BIẾT PLAYER
    // ========================================

    private void UpdatePerception()
    {
        bool visible =
            HasValidTarget() && CheckPlayerVisible();

        CanSeePlayer = visible;

        if (visible)
        {
            // Chỉ cập nhật tọa độ chính xác khi nhìn thấy.
            LastSeenPosition = target.position;

            Vector3 towardsPlayer =
                Flat(target.position - transform.position);

            if (towardsPlayer.sqrMagnitude > 0.0001f)
            {
                LookDirection = towardsPlayer.normalized;
            }

            if (CurrentMode != AwarenessMode.Chasing)
            {
                ChangeMode(AwarenessMode.Chasing);
            }
        }
        else if (CurrentMode == AwarenessMode.Chasing)
        {
            // Mất tầm nhìn: không đọc vị trí Player mới
            // trong quá trình đi tìm.
            ChangeMode(AwarenessMode.Searching);
        }
        else if (!HasValidTarget() &&
                 CurrentMode == AwarenessMode.Searching)
        {
            ChangeMode(AwarenessMode.Wandering);
        }
    }

    private bool HasValidTarget()
    {
        if (!target)
            return false;

        if (!targetHealth)
        {
            targetHealth =
                target.GetComponent<ZimboPlayerHealth>();
        }

        return !targetHealth || !targetHealth.IsDead;
    }

    private bool CheckPlayerVisible()
    {
        Vector3 flat =
            Flat(target.position - transform.position);

        float distance = flat.magnitude;

        if (distance < 0.0001f ||
            distance > detectionRange)
        {
            return false;
        }

        Vector3 forward = Flat(LookDirection);

        if (forward.sqrMagnitude < 0.0001f)
        {
            forward = Vector3.back;
        }

        float dot = Vector3.Dot(
            forward.normalized,
            flat / distance
        );

        float minDot = Mathf.Cos(
            visionAngle * 0.5f * Mathf.Deg2Rad
        );

        if (dot < minDot)
            return false;

        Vector3 origin =
            transform.position + Vector3.up * eyeHeight;

        Vector3 aimPoint =
            target.position + Vector3.up * playerViewHeight;

        Vector3 ray = aimPoint - origin;
        float length = ray.magnitude;

        if (length < 0.001f)
            return true;

        int hitCount = Physics.RaycastNonAlloc(
            origin,
            ray / length,
            visionHits,
            length,
            visionBlockerLayers,
            QueryTriggerInteraction.Ignore
        );

        // Quá nhiều Collider: không coi là nhìn thấy,
        // tránh trường hợp ray bỏ sót vật cản.
        if (hitCount >= visionHits.Length)
            return false;

        for (int i = 0; i < hitCount; i++)
        {
            Transform hit = visionHits[i].transform;

            if (!hit)
                continue;

            // Bỏ qua collider của chính Zimbo.
            if (hit == transform || hit.IsChildOf(transform))
                continue;

            // Bỏ qua collider của Player.
            if (hit == target || hit.IsChildOf(target))
                continue;

            // Còn lại là vật cản hợp lệ.
            return false;
        }

        return true;
    }

    // ========================================
    // CHUYỂN TRẠNG THÁI
    // ========================================

    private void ChangeMode(AwarenessMode next)
    {
        if (CurrentMode == next)
            return;

        CurrentMode = next;

        hasWaypoint = false;
        reachedLastSeen = false;
        searchClock = 0f;
        travelClock = 0f;
        pauseUntil = 0f;
        nextRepathTime = 0f;

        if (agent && agent.enabled && agent.isOnNavMesh)
        {
            agent.isStopped = true;

            if (agent.hasPath)
                agent.ResetPath();
        }

        if (logStateChanges)
        {
            Debug.Log(
                "[Zimbo M03] " + name + " -> " + next,
                this
            );
        }
    }

    // ========================================
    // TRUY ĐUỔI PLAYER
    // ========================================

    private void UpdateChasing()
    {
        if (!HasValidTarget())
        {
            CanSeePlayer = false;

            ChangeMode(AwarenessMode.Wandering);
            StopMoving();
            return;
        }

        // Chỉ sử dụng vị trí được nhìn thấy gần nhất.
        Vector3 toLastSeen =
            Flat(LastSeenPosition - transform.position);

        if (toLastSeen.magnitude <= stoppingDistance)
        {
            StopMoving();
            return;
        }

        MoveTo(LastSeenPosition, stoppingDistance);
    }

    // ========================================
    // TÌM KIẾM KHI MẤT DẤU
    // ========================================

    private void UpdateSearching()
    {
        if (!reachedLastSeen)
        {
            travelClock += Time.deltaTime;

            if (travelClock >= maxTravelToLastSeen)
            {
                ChangeMode(AwarenessMode.Wandering);
                StopMoving();
                return;
            }

            if (Flat(LastSeenPosition - transform.position)
                .magnitude <= waypointArrivalDistance)
            {
                reachedLastSeen = true;
                hasWaypoint = false;
                searchClock = 0f;

                StopMoving();
                return;
            }

            MoveTo(
                LastSeenPosition,
                waypointArrivalDistance
            );

            return;
        }

        searchClock += Time.deltaTime;

        if (searchClock >= searchDuration)
        {
            ChangeMode(AwarenessMode.Wandering);
            StopMoving();
            return;
        }

        if (hasWaypoint && HasReached(waypoint))
        {
            hasWaypoint = false;

            pauseUntil = Time.time +
                Random.Range(0.2f, 0.65f);
        }

        if (Time.time < pauseUntil)
        {
            StopMoving();
            return;
        }

        if (!hasWaypoint)
        {
            if (!TryFindReachablePoint(
                LastSeenPosition,
                searchRadius,
                out waypoint))
            {
                pauseUntil = Time.time + 0.5f;
                StopMoving();
                return;
            }

            hasWaypoint = true;
            nextRepathTime = 0f;
        }

        MoveTo(waypoint, waypointArrivalDistance);
    }

    // ========================================
    // LANG THANG TỰ DO
    // ========================================

    private void UpdateWandering()
    {
        if (hasWaypoint && HasReached(waypoint))
        {
            hasWaypoint = false;

            pauseUntil = Time.time +
                Random.Range(
                    wanderPauseMin,
                    wanderPauseMax
                );
        }

        if (Time.time < pauseUntil)
        {
            StopMoving();
            return;
        }

        if (!hasWaypoint)
        {
            // Mỗi điểm mới lấy quanh vị trí hiện tại,
            // không cố định quanh điểm Spawn.
            if (!TryFindReachablePoint(
                transform.position,
                wanderStepRadius,
                out waypoint))
            {
                pauseUntil = Time.time + 0.65f;
                StopMoving();
                return;
            }

            hasWaypoint = true;
            nextRepathTime = 0f;
        }

        MoveTo(waypoint, waypointArrivalDistance);
    }

    // ========================================
    // CHỌN ĐIỂM NAVMESH
    // ========================================

    private bool TryFindReachablePoint(
        Vector3 center,
        float radius,
        out Vector3 result)
    {
        result = transform.position;

        for (int i = 0; i < destinationAttempts; i++)
        {
            Vector2 offset =
                Random.insideUnitCircle * radius;

            Vector3 sample = center +
                new Vector3(offset.x, 0f, offset.y);

            if (!NavMesh.SamplePosition(
                sample,
                out NavMeshHit hit,
                targetSampleDistance,
                agent.areaMask))
            {
                continue;
            }

            if (Flat(hit.position - transform.position)
                .sqrMagnitude < 0.5f)
            {
                continue;
            }

            if (!agent.CalculatePath(
                hit.position,
                pathProbe) ||
                pathProbe.status != NavMeshPathStatus.PathComplete)
            {
                continue;
            }

            result = hit.position;
            return true;
        }

        return false;
    }

    // ========================================
    // DI CHUYỂN
    // ========================================

    private void MoveTo(
        Vector3 position,
        float arriveDistance)
    {
        if (moveSpeed <= 0f ||
            Flat(position - transform.position)
                .magnitude <= arriveDistance)
        {
            StopMoving();
            return;
        }

        if (Time.time >= nextRepathTime)
        {
            nextRepathTime = Time.time +
                Mathf.Max(0.05f, repathInterval);

            if (NavMesh.SamplePosition(
                position,
                out NavMeshHit hit,
                targetSampleDistance,
                agent.areaMask))
            {
                agent.isStopped = false;
                agent.SetDestination(hit.position);
            }
            else
            {
                StopMoving();
                return;
            }
        }

        if (agent.pathPending ||
            !agent.hasPath ||
            agent.pathStatus != NavMeshPathStatus.PathComplete)
        {
            controller.SimpleMove(Vector3.zero);
            return;
        }

        Vector3 velocity =
            Flat(agent.desiredVelocity);

        velocity = Vector3.ClampMagnitude(
            velocity,
            moveSpeed
        );

        if (velocity.sqrMagnitude > 0.0001f)
        {
            // Khi thấy Player: nhìn về Player.
            // Khi lang thang/tìm kiếm: nhìn theo đường đi.
            if (CurrentMode != AwarenessMode.Chasing ||
                !CanSeePlayer)
            {
                LookDirection = velocity.normalized;
            }
        }

        controller.SimpleMove(velocity);

        IsMoving =
            Flat(controller.velocity).sqrMagnitude > 0.0001f;
    }

    private bool HasReached(Vector3 point)
    {
        return Flat(point - transform.position)
            .magnitude <= waypointArrivalDistance;
    }

    private void StopMoving()
    {
        if (agent && agent.enabled && agent.isOnNavMesh)
        {
            agent.isStopped = true;

            if (agent.hasPath)
                agent.ResetPath();
        }

        controller.SimpleMove(Vector3.zero);
        IsMoving = false;
    }

    // ========================================
    // TÌM PLAYER
    // ========================================

    private void FindPlayerIfNeeded()
    {
        if (target)
            return;

        if (Time.time < nextPlayerSearchTime)
            return;

        nextPlayerSearchTime = Time.time + 1f;

        ZimboPlayerMovement player =
            FindFirstObjectByType<ZimboPlayerMovement>();

        if (player)
        {
            target = player.transform;

            targetHealth =
                target.GetComponent<ZimboPlayerHealth>();
        }
    }

    private static Vector3 Flat(Vector3 value)
    {
        value.y = 0f;
        return value;
    }

    // ========================================
    // GIZMOS
    // ========================================

    private void OnDrawGizmosSelected()
    {
        if (!showDebugGizmos)
            return;

        Vector3 eye =
            transform.position + Vector3.up * eyeHeight;

        Vector3 facing = Flat(
            Application.isPlaying
                ? LookDirection
                : Vector3.back
        );

        if (facing.sqrMagnitude < 0.0001f)
            facing = Vector3.back;

        facing.Normalize();

        Gizmos.color =
            CanSeePlayer ? Color.green : Color.yellow;

        Gizmos.DrawWireSphere(
            transform.position,
            detectionRange
        );

        const int steps = 14;

        Vector3 left = Quaternion.AngleAxis(
            -visionAngle * 0.5f,
            Vector3.up
        ) * facing;

        Vector3 right = Quaternion.AngleAxis(
            visionAngle * 0.5f,
            Vector3.up
        ) * facing;

        Gizmos.DrawRay(
            eye,
            left * detectionRange
        );

        Gizmos.DrawRay(
            eye,
            right * detectionRange
        );

        Vector3 previous = left;

        for (int i = 1; i <= steps; i++)
        {
            float degrees = Mathf.Lerp(
                -visionAngle * 0.5f,
                visionAngle * 0.5f,
                i / (float)steps
            );

            Vector3 direction = Quaternion.AngleAxis(
                degrees,
                Vector3.up
            ) * facing;

            Gizmos.DrawLine(
                eye + previous * detectionRange,
                eye + direction * detectionRange
            );

            previous = direction;
        }

        if (Application.isPlaying)
        {
            Gizmos.color = Color.cyan;

            if (CurrentMode == AwarenessMode.Searching)
            {
                Gizmos.DrawWireSphere(
                    LastSeenPosition,
                    0.35f
                );
            }

            if (hasWaypoint)
            {
                Gizmos.DrawLine(
                    transform.position,
                    waypoint
                );
            }
        }

        Gizmos.color = Color.magenta;

        Gizmos.DrawWireSphere(
            transform.position,
            stoppingDistance
        );
    }

    // ========================================
    // VALIDATE
    // ========================================

    private void OnValidate()
    {
        moveSpeed = Mathf.Max(0f, moveSpeed);
        detectionRange = Mathf.Max(0.1f, detectionRange);
        stoppingDistance = Mathf.Max(0f, stoppingDistance);
        repathInterval = Mathf.Max(0.05f, repathInterval);
        targetSampleDistance =
            Mathf.Max(0.1f, targetSampleDistance);

        visionCheckInterval =
            Mathf.Max(0.02f, visionCheckInterval);

        eyeHeight = Mathf.Max(0f, eyeHeight);
        playerViewHeight = Mathf.Max(0f, playerViewHeight);

        waypointArrivalDistance =
            Mathf.Max(0.05f, waypointArrivalDistance);

        wanderStepRadius =
            Mathf.Max(0.5f, wanderStepRadius);

        wanderPauseMin =
            Mathf.Max(0f, wanderPauseMin);

        wanderPauseMax =
            Mathf.Max(wanderPauseMin, wanderPauseMax);

        searchDuration = Mathf.Max(0.1f, searchDuration);
        searchRadius = Mathf.Max(0.5f, searchRadius);

        maxTravelToLastSeen =
            Mathf.Max(0.5f, maxTravelToLastSeen);

        destinationAttempts =
            Mathf.Clamp(destinationAttempts, 1, 30);
    }
}
