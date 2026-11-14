using UnityEngine;
using UnityEngine.AI;

/// <summary>
/// M03/2: Giữ nguyên điều hướng/tầm nhìn/tìm kiếm của M03/1.
/// Bổ sung nghe tiếng động, điều tra vùng nghi ngờ rộng,
/// phản ứng khi bị tấn công, cảnh báo trực tiếp và tiếng kêu.
/// NavMeshAgent tìm đường, CharacterController thực sự di chuyển.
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
        Searching,
        Investigating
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

    [Header("6. Thính giác và vùng điều tra — Q419/Q430-Q433")]

    [Tooltip(
        "Bật nhận tín hiệu tiếng động gameplay (súng, Bat, bước chân, nguồn khác).\n" +
        "Mỗi nguồn phát có bán kính riêng; tường không cản tiếng theo Q431.\n" +
        "Tắt chỉ vô hiệu hóa thính giác; tầm nhìn/cảnh báo đồng loại vẫn chạy."
    )]
    [SerializeField] private bool enableHearing = true;

    [Tooltip(
        "Bán kính NGHI NGỜ khi nghe tiếng động, không phải bán kính nghe.\n" +
        "Đơn vị World; ví dụ 4 nghĩa là Zimbo chỉ suy đoán một vùng rộng,\n" +
        "không biết tọa độ chính xác của nguồn hoặc Player.\n" +
        "Tăng làm vị trí điều tra kém chính xác hơn; phải > 0."
    )]
    [Min(0.1f)]
    [SerializeField] private float soundSuspicionRadius = 4f;

    [Tooltip(
        "Số giây Zimbo dò tìm quanh vùng nghi ngờ SAU KHI tới vùng.\n" +
        "Kết thúc mà không nhìn thấy Player sẽ trở lại hành vi trước đó.\n" +
        "Tăng giúp tìm lâu hơn nhưng có thể khiến AI bận điều tra lâu."
    )]
    [Min(0.1f)]
    [SerializeField] private float investigationDuration = 6f;

    [Tooltip(
        "Bán kính đi đến các điểm kiểm tra quanh TÂM NGHI NGỜ, đơn vị World.\n" +
        "Khác với Sound Suspicion Radius (độ thiếu chính xác của âm).\n" +
        "Tăng giúp tìm rộng hơn nhưng tốn thêm đường đi NavMesh."
    )]
    [Min(0.5f)]
    [SerializeField] private float investigationStepRadius = 4f;

    [Tooltip(
        "Thời gian tối đa cố đi tới tâm vùng nghi ngờ, đơn vị giây.\n" +
        "Hết giờ sẽ quay về hành vi trước đó khi đường bị chặn/không hợp lệ."
    )]
    [Min(0.5f)]
    [SerializeField] private float maxInvestigationTravel = 12f;

    [Tooltip(
        "Khoảng thời gian tối thiểu giữa các tín hiệu mới được phép đổi tâm điều tra (tiếng động hoặc cảnh báo đồng loại), tính bằng giây.\n" +
        "Giúp tiếng súng liên tục hoặc nhiều Zimbo cùng phát cảnh báo không liên tục đặt lại đường đi.\n" +
        "Không cản việc nhìn thấy Player; 0 = nhận mọi tín hiệu."
    )]
    [Min(0f)]
    [SerializeField] private float investigationRetargetInterval = 0.8f;

    [Header("7. Cảnh báo trực tiếp — Q420/Q435-Q437")]

    [Tooltip(
        "Cho phép cá thể này GỬI cảnh báo khi trực tiếp phát hiện Player bằng tầm nhìn hoặc nghe tín hiệu do Player phát ra.\n" +
        "Cá thể chỉ NHẬN cảnh báo không được truyền tiếp theo Q435. Tắt mục này không ngăn nhận cảnh báo.\n" +
        "Không ảnh hưởng việc truy đuổi khi cá thể tự nhìn thấy Player."
    )]
    [SerializeField] private bool enableDirectAlerts = true;

    [Tooltip(
        "Phạm vi truyền cảnh báo tính từ Zimbo trực tiếp phát hiện Player, đơn vị World.\n" +
        "Các Zimbo trong phạm vi nhận vùng nghi ngờ rộng; không có relay.\n" +
        "0 = không truyền tới cá thể khác. Không bị vật cản làm giảm."
    )]
    [Min(0f)]
    [SerializeField] private float allyAlertRadius = 11f;

    [Tooltip(
        "Độ rộng vùng nghi ngờ Zimbo NHẬN cảnh báo dùng để điều tra.\n" +
        "Đơn vị World, không phải bán kính truyền cảnh báo.\n" +
        "Tăng làm thông tin cảnh báo kém chính xác hơn theo Q436."
    )]
    [Min(0.1f)]
    [SerializeField] private float allySuspicionRadius = 5f;

    [Tooltip(
        "Khoảng nghỉ tối thiểu giữa các lần Zimbo gửi cảnh báo cho đồng loại, đơn vị giây.\n" +
        "Tránh spam khi Zimbo liên tục phát hiện lại Player.\n" +
        "Chỉ ảnh hưởng chia sẻ cảnh báo AI; tiếng kêu có thiết lập bật/tắt và thời gian chờ riêng. Không trì hoãn việc truy đuổi Player."
    )]
    [Min(0f)]
    [SerializeField] private float directAlertCooldown = 4f;

    [Tooltip(
        "Bật/tắt tiếng kêu Player nghe được khi Zimbo trực tiếp phát hiện Player bằng tầm nhìn hoặc tiếng động do Player phát ra.\n" +
        "Độc lập với Enable Direct Alerts: tắt chia sẻ cảnh báo AI không làm tắt tiếng kêu.\n" +
        "Chưa gán AudioClip thì không có âm thanh thực tế."
    )]
    [SerializeField] private bool enableWarningCry = true;

    [Tooltip(
        "Khoảng nghỉ tối thiểu giữa hai lần phát tiếng kêu cảnh báo, tính bằng giây.\n" +
        "Áp dụng giữa hai lần phát tiếng kêu khi Zimbo trực tiếp phát hiện lại Player.\n" +
        "Tăng để giảm tiếng kêu lặp; đặt 0 để không giới hạn bởi thời gian chờ."
    )]
    [Min(0f)]
    [SerializeField] private float warningCryCooldown = 4f;

    [Tooltip(
        "Clip tiếng kêu cảnh báo 3D mà Player nghe được khi Zimbo trực tiếp phát hiện Player.\n" +
        "Nếu chưa gán clip, hệ thống AI vẫn hoạt động nhưng không phát tiếng.\n" +
        "Khi gán AudioSource, nên đặt Spatial Blend = 1 để âm thanh phát từ vị trí Zimbo."
    )]
    [SerializeField] private AudioClip warningCryClip;

    [Tooltip(
        "AudioSource trên Zimbo dùng phát tiếng kêu khi trực tiếp phát hiện Player (nên đặt Spatial Blend = 1).\n" +
        "Có thể để trống: script tìm AudioSource trên gốc Zimbo,\n" +
        "nếu vẫn không có sẽ dùng PlayClipAtPoint ở vị trí hiện tại."
    )]
    [SerializeField] private AudioSource warningCrySource;

    [Tooltip(
        "Hệ số âm lượng phát tiếng kêu, khoảng 0..1.\n" +
        "0 = im lặng, 1 = âm lượng clip gốc. Không thay bán kính cảnh báo AI."
    )]
    [Range(0f, 1f)]
    [SerializeField] private float warningCryVolume = 0.8f;

    [Header("8. Phản ứng khi nhận sát thương — Q427")]

    [Tooltip(
        "Khi Zimbo mất HP mà chưa nhìn thấy Player, đi điều tra vùng nghi ngờ.\n" +
        "Các callsite melee/projectile của Player đã đối chiếu hiện gây damage từ Player.\n" +
        "Bật để khi chưa nhìn thấy Player, Zimbo điều tra một vùng nghi ngờ quanh vị trí Player lúc nhận đòn.\n" +
        "Nếu bổ sung nguồn sát thương từ môi trường hoặc AI khác, cần phân biệt nguồn trước khi tiếp tục dùng mặc định này."
    )]
    [SerializeField] private bool investigateWhenDamaged = true;

    [Tooltip(
        "Độ rộng vùng nghi ngờ quanh nơi Player gây đòn khi Zimbo bị đánh\n" +
        "mà chưa nhìn thấy Player, đơn vị World.\n" +
        "Không dùng tọa độ chính xác làm đích; chỉ lấy mẫu một vùng rộng."
    )]
    [Min(0.1f)]
    [SerializeField] private float damageSuspicionRadius = 6f;

    [Header("9. Kiểm tra")]

    [Tooltip(
        "Vẽ hình nón quan sát, vị trí nhìn thấy cuối, điểm AI đang đi và vùng điều tra khi chọn Zimbo ở Scene View.\n" +
        "Chỉ phục vụ debug trong Editor, không ảnh hưởng logic hoặc hiệu năng gameplay đáng kể."
    )]
    [SerializeField] private bool showDebugGizmos = true;

    [Tooltip(
        "Ghi Console khi Zimbo chuyển giữa Wandering, Chasing, Searching và Investigating.\n" +
        "Chỉ bật khi debug vì nhiều Zimbo có thể tạo nhiều log trong Console."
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

    // Vùng điều tra được lấy mẫu một lần khi nghe tin, không bám theo Player.
    private Vector3 investigationCenter;
    private bool reachedInvestigation;
    private float investigationClock;
    private float investigationTravelClock;
    private float nextInvestigationRetargetTime;
    private bool investigationIsPlayerRelated;
    private float nextDirectAlertTime;
    private float nextWarningCryTime;
    private AwarenessMode resumeMode = AwarenessMode.Wandering;
    private ZimboEnemyHealth ownHealth;

    private void OnEnable()
    {
        ZimboWorldNoiseSignals.NoiseEmitted += OnWorldNoise;
        ZimboWorldNoiseSignals.DirectAlertRaised += OnDirectAlert;

        // Theo dõi HP hiện có mà không sửa logic damage đã hoàn thành.
        ownHealth = GetComponent<ZimboEnemyHealth>();
        if (ownHealth)
            ownHealth.HealthChanged += OnOwnHealthChanged;
    }

    private void OnDisable()
    {
        // Gỡ tất cả static events: không giữ tham chiếu khi Zimbo chết/unload.
        ZimboWorldNoiseSignals.NoiseEmitted -= OnWorldNoise;
        ZimboWorldNoiseSignals.DirectAlertRaised -= OnDirectAlert;
        if (ownHealth)
            ownHealth.HealthChanged -= OnOwnHealthChanged;
    }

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

        if (!warningCrySource)
            warningCrySource = GetComponent<AudioSource>();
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

            case AwarenessMode.Investigating:
                UpdateInvestigating();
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
                // Nhánh này xử lý phát hiện bằng tầm nhìn.
                // Phát hiện Player qua tiếng động được xử lý riêng trong OnWorldNoise.
                RaiseDirectAlert(LastSeenPosition);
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

    /// <summary>
    /// Làm mới kiểm tra tầm nhìn ngay khi có sự kiện tiếng động/cảnh báo/damage.
    /// Tránh dùng cờ CanSeePlayer cũ trong tối đa một chu kỳ visionCheckInterval.
    /// Nếu đã mất tầm nhìn, chuyển sang Searching để tín hiệu mới có thể điều tra
    /// rồi quay lại đúng trạng thái tìm kiếm trước đó.
    /// </summary>
    private bool IsPlayerStillVisibleNow()
    {
        CanSeePlayer = HasValidTarget() && CheckPlayerVisible();

        if (!CanSeePlayer && CurrentMode == AwarenessMode.Chasing)
            ChangeMode(AwarenessMode.Searching);

        return CanSeePlayer;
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
    // ĐIỀU TRA TIẾNG ĐỘNG, BỊ TẤN CÔNG, CẢNH BÁO
    // ========================================

    private void OnWorldNoise(ZimboNoiseSignal noise)
    {
        if (!enableHearing || !isActiveAndEnabled ||
            (ownHealth && ownHealth.IsDead) ||
            noise.radius <= 0f ||
            Flat(noise.position - transform.position).sqrMagnitude >
                noise.radius * noise.radius)
            return;

        // Nhận diện nguồn Player trước để phân biệt tiếng của Player với tiếng khác.
        // Transform nguồn chỉ dùng nhận diện chủ thể, không dùng làm tọa độ điều tra.
        bool playerNoise = TryAssignPlayerFromNoise(noise.source);

        // CanSeePlayer là kết quả lần kiểm tra định kỳ trước đó.
        // Khi có tiếng mới, kiểm tra lại ngay để không bỏ qua tiếng phát ra
        // đúng lúc Player vừa khuất khỏi tầm nhìn.
        if (CurrentMode == AwarenessMode.Chasing && CanSeePlayer &&
            IsPlayerStillVisibleNow())
        {
            return;
        }

        // Theo Q433, khi vẫn đang truy dấu Player (Chasing/Searching),
        // tiếng từ nguồn KHÁC không được kéo Zimbo rời mục tiêu.
        // Tiếng do Player phát ra vẫn là manh mối hợp lệ và được điều tra.
        if (IsStillTrackingPlayer() && !playerNoise)
            return;

        if (Time.time < nextInvestigationRetargetTime)
            return;

        nextInvestigationRetargetTime = Time.time +
            Mathf.Max(0f, investigationRetargetInterval);

        BeginInvestigation(
            noise.position,
            soundSuspicionRadius,
            playerNoise
        );

        // Nếu tín hiệu thực sự phát ra từ Player (súng, Bat, bước chân),
        // Zimbo đã trực tiếp nhận biết Player bằng thính giác theo Q419.
        // Nó chỉ dùng vị trí tiếng động làm vùng nghi ngờ, không đuổi theo
        // Transform Player hoặc đọc tọa độ Player để tìm đường.
        if (playerNoise)
        {
            RaiseDirectAlert(noise.position);
        }
    }

    /// <summary>
    /// Q433: khi còn truy dấu Player, tiếng từ nguồn khác không được làm đổi mục tiêu.
    /// Trạng thái Investigating vẫn được coi là đang truy dấu nếu nó sẽ quay lại Searching.
    /// </summary>
    private bool IsStillTrackingPlayer()
    {
        if (CurrentMode == AwarenessMode.Chasing ||
            CurrentMode == AwarenessMode.Searching)
        {
            return true;
        }

        return CurrentMode == AwarenessMode.Investigating &&
               (resumeMode == AwarenessMode.Searching ||
                investigationIsPlayerRelated);
    }

    /// <summary>
    /// Xác nhận tiếng động do Player phát ra và gán lại Target để lần kiểm tra
    /// tầm nhìn kế tiếp có thể tiếp tục phát hiện Player. Transform chỉ dùng
    /// nhận diện chủ thể; vị trí điều tra vẫn lấy từ noise.position đã phát ra.
    /// </summary>
    private bool TryAssignPlayerFromNoise(Transform noiseSource)
    {
        if (!noiseSource)
            return false;

        ZimboPlayerMovement player =
            noiseSource.GetComponentInParent<ZimboPlayerMovement>();

        if (!player || !player.isActiveAndEnabled)
            return false;

        target = player.transform;
        targetHealth = target.GetComponent<ZimboPlayerHealth>();

        return !targetHealth || !targetHealth.IsDead;
    }

    private void OnDirectAlert(ZimboDirectAlert signal)
    {
        if (!isActiveAndEnabled || signal.sender == this ||
            (ownHealth && ownHealth.IsDead) ||
            signal.radius <= 0f ||
            Flat(signal.senderPosition - transform.position).sqrMagnitude >
                signal.radius * signal.radius)
            return;

        // Người nhận chỉ có vùng nghi ngờ và KHÔNG truyền tiếp.
        // Nếu vẫn nhìn thấy Player ngay tại thời điểm nhận thì tiếp tục truy đuổi.
        if (CurrentMode == AwarenessMode.Chasing && CanSeePlayer &&
            IsPlayerStillVisibleNow())
        {
            return;
        }

        // Dùng chung khoảng nghỉ với tín hiệu âm thanh để nhiều Zimbo
        // phát cảnh báo cùng lúc không liên tục đặt lại tâm điều tra.
        if (Time.time < nextInvestigationRetargetTime)
            return;

        nextInvestigationRetargetTime = Time.time +
            Mathf.Max(0f, investigationRetargetInterval);

        BeginInvestigation(
            signal.reportedPosition,
            allySuspicionRadius,
            true
        );
    }

    private void OnOwnHealthChanged(float currentHp, float maximumHp)
    {
        // Các callsite melee/projectile của Player đã đối chiếu hiện gây damage từ Player.
        // Nếu bổ sung nguồn damage môi trường/AI về sau, cần truyền nguồn sát thương
        // riêng thay vì tiếp tục mặc định mọi lần mất HP đều do Player.
        if (!investigateWhenDamaged || currentHp <= 0f)
            return;

        // Chỉ bỏ qua phản ứng nếu Player vẫn thật sự nằm trong tầm nhìn lúc nhận damage.
        if (CurrentMode == AwarenessMode.Chasing && CanSeePlayer &&
            IsPlayerStillVisibleNow())
        {
            return;
        }

        FindPlayerIfNeeded();
        if (!HasValidTarget())
            return;

        // Chỉ sử dụng vị trí ở THỜI ĐIỂM bị đánh để lấy vùng nhiễu.
        // Không lưu tọa độ thật và không truy đuổi vị trí Player từ đây.
        BeginInvestigation(
            target.position,
            damageSuspicionRadius,
            true
        );
    }

    private void RaiseDirectAlert(Vector3 reportedPlayerPosition)
    {
        if (!HasValidTarget())
            return;

        // Chia sẻ cảnh báo AI và phát tiếng kêu là hai chức năng độc lập.
        // Tắt một chức năng không được vô hiệu hóa chức năng còn lại.
        if (enableDirectAlerts &&
            allyAlertRadius > 0f &&
            Time.time >= nextDirectAlertTime)
        {
            nextDirectAlertTime = Time.time +
                Mathf.Max(0f, directAlertCooldown);

            // Chỉ Zimbo trực tiếp phát hiện Player bằng cảm biến hợp lệ mới gọi hàm này.
            // Người nhận chỉ nhận một vùng nghi ngờ và không relay tiếp.
            ZimboWorldNoiseSignals.EmitDirectAlert(
                this,
                transform.position,
                reportedPlayerPosition,
                allyAlertRadius
            );
        }

        if (enableWarningCry &&
            warningCryClip &&
            warningCryVolume > 0f &&
            Time.time >= nextWarningCryTime)
        {
            nextWarningCryTime = Time.time +
                Mathf.Max(0f, warningCryCooldown);

            // AudioSource gán trong Inspector được ưu tiên để giữ cấu hình âm thanh.
            // Nếu không gán, PlayClipAtPoint tạo âm thanh 3D tạm tại vị trí Zimbo.
            if (warningCrySource)
            {
                warningCrySource.PlayOneShot(
                    warningCryClip,
                    warningCryVolume
                );
            }
            else
            {
                AudioSource.PlayClipAtPoint(
                    warningCryClip,
                    transform.position,
                    warningCryVolume
                );
            }
        }
    }

    private void BeginInvestigation(
        Vector3 source,
        float uncertaintyRadius,
        bool playerRelated)
    {
        // Ghi nhận loại mục tiêu điều tra để Q433 có thể bỏ qua tiếng khác
        // trong khi Zimbo vẫn đang theo dấu Player qua âm thanh/cảnh báo/damage.
        investigationIsPlayerRelated = playerRelated;

        // Trạng thái trước khi điều tra được lưu để quay về khi thất bại.
        // Không coi tín hiệu gián tiếp là Chasing và không relay.
        if (CurrentMode != AwarenessMode.Investigating)
        {
            if (CurrentMode == AwarenessMode.Searching ||
                (CurrentMode == AwarenessMode.Chasing && !CanSeePlayer))
            {
                // Nếu đang mất dấu Player, sau điều tra phải tiếp tục luồng tìm kiếm,
                // không được bỏ cuộc và chuyển nhầm sang lang thang.
                resumeMode = AwarenessMode.Searching;
            }
            else
            {
                resumeMode = AwarenessMode.Wandering;
            }
            ChangeMode(AwarenessMode.Investigating);
        }
        else
        {
            hasWaypoint = false;
            if (agent && agent.enabled && agent.isOnNavMesh)
                agent.ResetPath();
        }

        Vector2 offset = Random.insideUnitCircle *
            Mathf.Max(0.1f, uncertaintyRadius);

        // Tâm tìm kiếm là điểm dự đoán lệch ngẫu nhiên từ vị trí phát tín hiệu.
        // Sau khi chọn xong, không cập nhật lại tâm theo tọa độ Player.
        Vector3 candidateCenter = source +
            new Vector3(offset.x, 0f, offset.y);

        // Chốt tâm vào một điểm NavMesh có đường đi hoàn chỉnh nếu tìm được.
        // Nếu không snap, tâm có thể nằm ngoài NavMesh: Agent đi tới điểm đã
        // SamplePosition nhưng phép kiểm tra khoảng cách vẫn so với tâm cũ,
        // khiến Zimbo tưởng chưa tới và hết giờ điều tra dù đã đến gần nhất.
        if (agent && agent.enabled && agent.isOnNavMesh &&
            NavMesh.SamplePosition(
                candidateCenter,
                out NavMeshHit centerHit,
                targetSampleDistance,
                agent.areaMask
            ) &&
            agent.CalculatePath(centerHit.position, pathProbe) &&
            pathProbe.status == NavMeshPathStatus.PathComplete)
        {
            investigationCenter = centerHit.position;
        }
        else
        {
            investigationCenter = candidateCenter;
        }

        reachedInvestigation = false;
        investigationClock = 0f;
        investigationTravelClock = 0f;
        pauseUntil = 0f;
        nextRepathTime = 0f;
    }

    private void UpdateInvestigating()
    {
        if (!reachedInvestigation)
        {
            investigationTravelClock += Time.deltaTime;

            if (investigationTravelClock >= maxInvestigationTravel)
            {
                EndInvestigation();
                return;
            }

            if (Flat(investigationCenter - transform.position).magnitude <=
                waypointArrivalDistance)
            {
                reachedInvestigation = true;
                hasWaypoint = false;
                StopMoving();
                return;
            }

            MoveTo(investigationCenter, waypointArrivalDistance);
            return;
        }

        investigationClock += Time.deltaTime;
        if (investigationClock >= investigationDuration)
        {
            EndInvestigation();
            return;
        }

        if (hasWaypoint && HasReached(waypoint))
        {
            hasWaypoint = false;
            pauseUntil = Time.time + Random.Range(0.2f, 0.65f);
        }

        if (Time.time < pauseUntil)
        {
            StopMoving();
            return;
        }

        if (!hasWaypoint)
        {
            if (!TryFindReachablePoint(
                investigationCenter, investigationStepRadius, out waypoint))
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

    private void EndInvestigation()
    {
        ChangeMode(resumeMode);
        investigationIsPlayerRelated = false;
        StopMoving();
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

            if (CurrentMode == AwarenessMode.Investigating)
            {
                Gizmos.color = Color.blue;
                Gizmos.DrawWireSphere(
                    investigationCenter, investigationStepRadius);
                Gizmos.DrawLine(transform.position, investigationCenter);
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

        soundSuspicionRadius = Mathf.Max(0.1f, soundSuspicionRadius);
        investigationDuration = Mathf.Max(0.1f, investigationDuration);
        investigationStepRadius = Mathf.Max(0.5f, investigationStepRadius);
        maxInvestigationTravel = Mathf.Max(0.5f, maxInvestigationTravel);
        investigationRetargetInterval = Mathf.Max(0f, investigationRetargetInterval);
        allyAlertRadius = Mathf.Max(0f, allyAlertRadius);
        allySuspicionRadius = Mathf.Max(0.1f, allySuspicionRadius);
        directAlertCooldown = Mathf.Max(0f, directAlertCooldown);
        warningCryCooldown = Mathf.Max(0f, warningCryCooldown);
        warningCryVolume = Mathf.Clamp01(warningCryVolume);
        damageSuspicionRadius = Mathf.Max(0.1f, damageSuspicionRadius);
    }
}