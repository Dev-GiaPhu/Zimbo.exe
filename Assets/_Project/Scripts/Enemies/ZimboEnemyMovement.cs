
using System.Collections.Generic;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.AI;

/// <summary>
/// M03 - AI di chuyển, quan sát, nghe tiếng động và bám đàn.
///
/// Giữ nguyên:
/// - Điều hướng NavMesh.
/// - Di chuyển và va chạm bằng CharacterController.
/// - Lang thang, truy đuổi, tìm kiếm và điều tra.
/// - Nghe tiếng động, cảnh báo trực tiếp, tiếng kêu.
/// - Phản ứng khi nhận sát thương.
/// - GDD Q418-Q437.
///
/// Bổ sung:
/// - Tùy chọn bỏ qua Collider Zimbo khác khi Raycast tầm nhìn.
/// - Bám theo đồng loại đang trực tiếp nhìn thấy Player.
/// - Không truyền tiếp cảnh báo AI.
/// - Không cấp vị trí chính xác của Player cho Zimbo chỉ bám đàn.
/// - Có thời gian duy trì bám đàn khi tầm nhìn gián đoạn.
/// - Phát hiện Player 360 độ trong một bán kính gần tùy chỉnh.
/// - Hỗ trợ nhiều Player Online do Server quản lý.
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

    // Danh sách những Zimbo đang hoạt động.
    // Chỉ dùng tìm đồng loại gần đó, không phát cảnh báo.
    // Xóa thành viên trong OnDisable để tránh giữ object đã unload.
    private static readonly List<ZimboEnemyMovement> activeEnemies =
        new List<ZimboEnemyMovement>();

    [Header("1. Mục tiêu")]

    [Tooltip(
        "Transform gốc của Player. Để trống sẽ tự tìm " +
        "ZimboPlayerMovement trong Scene."
    )]
    [SerializeField] private Transform target;

    // Chỉ dùng để nhận biết Enemy đang chạy trong Network Session.
    private NetworkObject networkObject;

    // Bộ đệm tái sử dụng để đọc Player Online, tránh cấp phát mỗi lần quét.
    private readonly List<ZimboOnlinePlayerRegistry.PlayerEntry> onlinePlayerBuffer =
        new List<ZimboOnlinePlayerRegistry.PlayerEntry>(8);

    [Header("2. Di chuyển và NavMesh")]

    [Tooltip("Tốc độ Zimbo di chuyển, đơn vị Unity/giây.")]
    [Min(0f)]
    [SerializeField] private float moveSpeed = 2.1f;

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

    [Header("3A. Phát hiện gần 360 độ")]

    [Tooltip(
        "Bật khả năng phát hiện Player trong bán kính gần 360 độ.\n" +
        "Bật: Player đứng trước, sau hoặc hai bên đều có thể bị phát hiện.\n" +
        "Không cần nằm trong góc Vision Angle.\n" +
        "Vẫn kiểm tra vật cản bằng Raycast.\n" +
        "Không thay đổi tầm nhìn hình nón ở khoảng cách xa.\n" +
        "Không thay đổi cơ chế nghe tiếng và cảnh báo đồng loại."
    )]
    [SerializeField] private bool enableNear360Detection = true;

    [Tooltip(
        "Bán kính phát hiện Player 360 độ quanh Zimbo.\n" +
        "Đơn vị: Unity Unit.\n" +
        "Giá trị thử nghiệm: 2.\n" +
        "Player trong bán kính này được phát hiện ở mọi hướng.\n" +
        "Player nằm ngoài bán kính sử dụng hình nón bình thường.\n" +
        "Tường và vật cản vẫn chặn phát hiện.\n" +
        "0: tắt hiệu lực của vùng phát hiện gần.\n" +
        "Bán kính này độc lập với Detection Range."
    )]
    [SerializeField] private float near360DetectionRadius = 2f;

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

    [Header("3b. LOD theo khoảng cách (hiệu suất)")]

    [Tooltip(
        "Zimbo ở xa mọi Player kiểm tra tầm nhìn và tìm đường " +
        "thưa hơn. Đang truy đuổi hoặc vừa nghe tiếng động / " +
        "cảnh báo thì luôn ở mức gần (phản ứng ngay)."
    )]
    [SerializeField] private bool enableDistanceLod = true;

    [Tooltip(
        "Khoảng cách tới Player gần nhất để coi là xa. Luôn được " +
        "nâng lên ít nhất Detection Range + 6m."
    )]
    [Min(1f)]
    [SerializeField] private float lodNearDistance = 25f;

    [Tooltip("Hệ số nhân Vision Check Interval khi ở xa.")]
    [Min(1f)]
    [SerializeField] private float lodFarVisionMultiplier = 3f;

    [Tooltip("Hệ số nhân Repath Interval khi ở xa.")]
    [Min(1f)]
    [SerializeField] private float lodFarRepathMultiplier = 4f;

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

    [Header("9. Hành vi bám đàn")]

    [Tooltip(
        "Bật khả năng bám theo đồng loại khi Zimbo mất tầm nhìn Player.\n" +
        "Chỉ sử dụng khi bản thân đã thấy hoặc đã nhận tín hiệu liên quan Player.\n" +
        "Chỉ chọn đồng loại đang trực tiếp thấy Player, không chọn\n" +
        "một Zimbo chỉ đang nhận cảnh báo gián tiếp.\n" +
        "Không truyền cảnh báo dây chuyền và không lấy tọa độ Player\n" +
        "từ đồng loại để làm điểm đuổi chính xác.\n" +
        "Tắt để giữ hành vi Searching/Investigating độc lập như trước."
    )]
    [SerializeField] private bool enablePackFollowing = true;

    [Tooltip(
        "Bỏ qua Collider Zimbo khác khi Raycast kiểm tra tầm nhìn Player.\n" +
        "Bật: thân đồng loại không che khuất Player trong phép nhìn.\n" +
        "Tắt: Zimbo khác có thể che tầm nhìn như vật cản.\n" +
        "Chỉ ảnh hưởng Physics Raycast của AI.\n" +
        "KHÔNG tắt Collider, không thay Layer và không cho\n" +
        "Zimbo hoặc Player xuyên qua nhau khi di chuyển."
    )]
    [SerializeField] private bool ignoreAlliedBodiesForVision = true;

    [Tooltip(
        "Bán kính nhận biết một đồng loại đang trực tiếp nhìn thấy Player.\n" +
        "Đơn vị: Unity World. Giá trị thử: 10.\n" +
        "Tăng để đàn giữ liên kết ở khoảng cách xa hơn.\n" +
        "Giảm để đàn chỉ bám nhau khi đứng gần.\n" +
        "Không phải phạm vi truyền cảnh báo AI.\n" +
        "Việc quét đồng loại dùng danh sách Zimbo đang hoạt động."
    )]
    [Min(0f)]
    [SerializeField] private float packFollowRadius = 10f;

    [Tooltip(
        "Khoảng cách Zimbo cố giữ với đồng loại đang dẫn đàn.\n" +
        "Đơn vị: Unity World. Giá trị thử: 0.7.\n" +
        "Tăng để các thành viên đi giãn ra hơn.\n" +
        "Giảm để bám sát đồng loại hơn.\n" +
        "Collider và CharacterController vẫn ngăn chồng lấn thực tế.\n" +
        "Khoảng cách dừng thực tế lấy giá trị lớn hơn giữa\n" +
        "Pack Follow Spacing và Stopping Distance."
    )]
    [Min(0f)]
    [SerializeField] private float packFollowSpacing = 0.7f;

    [Tooltip(
        "Số giây tối đa tiếp tục bám đồng loại đã chọn sau khi\n" +
        "không còn xác nhận được nó đang nhìn thấy Player.\n" +
        "Giá trị thử: 2 giây.\n" +
        "Giúp không tách đàn khi Leader tạm mất dấu hoặc\n" +
        "Movement bị khóa trong animation tấn công.\n" +
        "Hết thời gian sẽ trở về Searching hoặc Investigating.\n" +
        "0: bỏ qua thời gian duy trì này."
    )]
    [Min(0f)]
    [SerializeField] private float packFollowGraceSeconds = 2f;

    [Tooltip(
        "Thời gian ghi nhớ Zimbo đã có thông tin liên quan Player.\n" +
        "Đơn vị: giây. Giá trị thử: 12.\n" +
        "Nhận tín hiệu mới hoặc tiếp tục bám đồng loại đang thấy Player\n" +
        "sẽ làm mới thời gian ghi nhớ.\n" +
        "Tăng để các cá thể dễ tái nhập đàn sau khi tách ra.\n" +
        "Giảm để cá thể bỏ theo đàn sớm hơn sau khi hết dấu vết.\n" +
        "Không giúp chúng tự biết tọa độ Player."
    )]
    [Min(0f)]
    [SerializeField] private float packAwarenessMemorySeconds = 12f;

    [Header("10. Kiểm tra")]

    [Tooltip(
        "Vẽ hình nón quan sát, vị trí nhìn thấy cuối, điểm AI đang đi\n" +
        "và vùng điều tra khi chọn Zimbo trong Scene View.\n" +
        "Khi đang bám đàn, vẽ thêm đường tới đồng loại dẫn đàn.\n" +
        "Chỉ phục vụ debug, không thay đổi gameplay."
    )]
    [SerializeField] private bool showDebugGizmos = true;

    [Tooltip(
        "Ghi Console khi Zimbo chuyển giữa Wandering, Chasing,\n" +
        "Searching và Investigating.\n" +
        "Khi bật cũng ghi thay đổi bám đàn nếu cần kiểm thử.\n" +
        "Nên tắt khi có nhiều Zimbo để tránh quá nhiều log."
    )]
    [SerializeField] private bool logStateChanges = false;

    public Vector3 LookDirection { get; private set; } =
        Vector3.back;

    public bool IsMoving { get; private set; }

    public Transform Target => target;

    /// <summary>Server, trước khi Spawn: nhân tốc độ di chuyển (ADV-DF-36).</summary>
    public void ApplySpeedMultiplier(float multiplier)
    {
        moveSpeed = Mathf.Max(0f, moveSpeed * Mathf.Max(0.1f, multiplier));
    }

    public AwarenessMode CurrentMode { get; private set; } =
        AwarenessMode.Wandering;

    public bool CanSeePlayer { get; private set; }

    public Vector3 LastSeenPosition { get; private set; }

    /// <summary>
    /// True khi Zimbo không trực tiếp nhìn thấy Player nhưng
    /// vẫn đang truy đuổi nhờ quan sát đồng loại dẫn đàn.
    /// Không đồng nghĩa CanSeePlayer = true.
    /// </summary>
    public bool IsFollowingPack { get; private set; }

    private CharacterController controller;
    private NavMeshAgent agent;
    private ZimboPlayerHealth targetHealth;
    private NavMeshPath pathProbe;

    // Giữ bộ đệm Raycast hiện tại để tránh cấp phát mỗi frame.
    private readonly RaycastHit[] visionHits =
        new RaycastHit[32];

    private float nextVisionCheck;
    private float nextRepathTime;
    private float nextPlayerSearchTime;

    // LOD khoảng cách: cập nhật thưa (0.5 giây), tạm tắt sau tiếng động.
    private const float LodRefreshInterval = 0.5f;
    private const float LodAlertSeconds = 4f;
    private bool lodFar;
    private float nextLodRefresh;
    private float lodAlertUntil;
    private float pauseUntil;
    private float searchClock;
    private float travelClock;

    private bool hasWaypoint;
    private bool reachedLastSeen;
    private Vector3 waypoint;
    private bool warnedAboutNavMesh;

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

    // Thông tin dùng cho hành vi bám đàn.
    // lastPlayerCueTime chỉ ghi thời gian biết về Player.
    // Không lưu vị trí Player từ cảnh báo của đồng loại.
    private float lastPlayerCueTime = float.NegativeInfinity;
    private float lastConfirmedPackTime = float.NegativeInfinity;

    private bool hasPersonallySeenPlayer;

    private ZimboEnemyMovement packLeader;
    private Vector3 lastPackLeaderPosition;

    private void OnEnable()
    {
        ZimboWorldNoiseSignals.NoiseEmitted += OnWorldNoise;
        ZimboWorldNoiseSignals.DirectAlertRaised += OnDirectAlert;

        ownHealth = GetComponent<ZimboEnemyHealth>();

        if (ownHealth)
            ownHealth.HealthChanged += OnOwnHealthChanged;

        // Không đăng ký hai lần khi component được tắt/bật.
        if (!activeEnemies.Contains(this))
            activeEnemies.Add(this);
    }

    private void OnDisable()
    {
        ZimboWorldNoiseSignals.NoiseEmitted -= OnWorldNoise;
        ZimboWorldNoiseSignals.DirectAlertRaised -= OnDirectAlert;

        if (ownHealth)
            ownHealth.HealthChanged -= OnOwnHealthChanged;

        activeEnemies.Remove(this);

        // Không reset LastSeenPosition và trạng thái AI.
        // M04 có thể tạm tắt Movement trong animation Attack.
        // Khi được bật lại, AI tiếp tục từ trạng thái hiện có.
    }

    private void Awake()
    {
        controller = GetComponent<CharacterController>();
        agent = GetComponent<NavMeshAgent>();
        networkObject = GetComponent<NetworkObject>();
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

        RefreshDistanceLod();

        if (Time.time >= nextVisionCheck)
        {
            nextVisionCheck = Time.time +
                EffectiveVisionInterval;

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
        bool wasVisible = CanSeePlayer;

        bool visible =
            HasValidTarget() && CheckPlayerVisible();

        CanSeePlayer = visible;

        if (visible)
        {
            hasPersonallySeenPlayer = true;
            lastPlayerCueTime = Time.time;

            // Khi đã tự nhìn thấy Player thì không cần Leader.
            IsFollowingPack = false;

            // Chỉ cập nhật tọa độ chính xác khi trực tiếp nhìn thấy.
            LastSeenPosition = target.position;

            Vector3 towardsPlayer =
                Flat(target.position - transform.position);

            if (towardsPlayer.sqrMagnitude > 0.0001f)
            {
                LookDirection = towardsPlayer.normalized;
            }

            if (CurrentMode != AwarenessMode.Chasing)
                ChangeMode(AwarenessMode.Chasing);

            // Cá thể đã bám đàn nhưng nay tự nhìn thấy Player
            // được coi là phát hiện trực tiếp.
            // Không báo lại chỉ vì vẫn nhìn liên tục.
            if (!wasVisible)
                RaiseDirectAlert(LastSeenPosition);

            return;
        }

        // Khi bản thân bị che tầm nhìn, kiểm tra xem
        // có đồng loại đang trực tiếp nhìn thấy Player không.
        if (HasValidTarget() && TryFindPackLeader())
        {
            bool wasFollowing = IsFollowingPack;

            IsFollowingPack = true;
            lastPlayerCueTime = Time.time;

            if (CurrentMode != AwarenessMode.Chasing)
                ChangeMode(AwarenessMode.Chasing);

            if (!wasFollowing && logStateChanges)
            {
                Debug.Log(
                    "[Zimbo Pack] " + name +
                    " bắt đầu bám đàn.",
                    this
                );
            }

            return;
        }

        if (CurrentMode == AwarenessMode.Chasing)
        {
            // Chỉ mất dấu bản thân và không có đồng loại hỗ trợ
            // mới chuyển về luồng tìm kiếm riêng.
            LeavePackAndResumeSearching();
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

        if (IsOnlineServerAI())
        {
            if (!ZimboOnlinePlayerRegistry.TryGetServerPlayer(
                target,
                out ZimboOnlinePlayerRegistry.PlayerEntry onlinePlayer) ||
                !onlinePlayer.IsValid)
            {
                return false;
            }

            targetHealth = onlinePlayer.LegacyHealth;
            return true;
        }

        if (!targetHealth)
            targetHealth = target.GetComponent<ZimboPlayerHealth>();

        return !targetHealth || !targetHealth.IsDead;
    }

    /// <summary>
    /// Làm mới kiểm tra tầm nhìn ngay khi có sự kiện.
    /// Không làm Zimbo tách đàn nếu mất dấu nhưng vẫn
    /// còn đồng loại trực tiếp nhìn thấy Player.
    /// </summary>
    private bool IsPlayerStillVisibleNow()
    {
        CanSeePlayer = HasValidTarget() && CheckPlayerVisible();

        if (CanSeePlayer)
        {
            hasPersonallySeenPlayer = true;
            lastPlayerCueTime = Time.time;
            LastSeenPosition = target.position;
            IsFollowingPack = false;
            return true;
        }

        if (CurrentMode == AwarenessMode.Chasing)
        {
            if (HasValidTarget() && TryFindPackLeader())
            {
                IsFollowingPack = true;
                lastPlayerCueTime = Time.time;
            }
            else
            {
                LeavePackAndResumeSearching();
            }
        }

        return false;
    }

    /// <summary>
    /// Kiểm tra hai vùng quan sát:
    /// 1. Cự ly gần: 360 độ, bỏ qua Vision Angle.
    /// 2. Cự ly xa: hình nón phía trước như trước.
    ///
    /// Cả hai vùng đều dùng chung Raycast kiểm tra vật cản.
    /// </summary>
    private bool CheckPlayerVisible()
    {
        return CheckPlayerVisible(target);
    }

    private bool CheckPlayerVisible(Transform playerTarget)
    {
        if (!playerTarget)
            return false;

        Vector3 flat =
            Flat(playerTarget.position - transform.position);

        float distance = flat.magnitude;

        bool insideNearRadius =
            enableNear360Detection &&
            near360DetectionRadius > 0f &&
            distance <= near360DetectionRadius;

        if (distance < 0.0001f ||
            (!insideNearRadius && distance > detectionRange))
        {
            return false;
        }

        if (!insideNearRadius)
        {
            Vector3 forward = Flat(LookDirection);

            if (forward.sqrMagnitude < 0.0001f)
                forward = Vector3.back;

            float dot = Vector3.Dot(
                forward.normalized,
                flat / distance
            );

            float minDot = Mathf.Cos(
                visionAngle * 0.5f * Mathf.Deg2Rad
            );

            if (dot < minDot)
                return false;
        }

        Vector3 origin =
            transform.position + Vector3.up * eyeHeight;

        Vector3 aimPoint =
            playerTarget.position + Vector3.up * playerViewHeight;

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

        if (hitCount >= visionHits.Length)
            return false;

        for (int i = 0; i < hitCount; i++)
        {
            Transform hit = visionHits[i].transform;

            if (!hit)
                continue;

            if (hit == transform || hit.IsChildOf(transform))
                continue;

            if (hit == playerTarget ||
                hit.IsChildOf(playerTarget))
            {
                continue;
            }

            if (ignoreAlliedBodiesForVision)
            {
                ZimboEnemyMovement ally =
                    hit.GetComponentInParent<ZimboEnemyMovement>();

                if (ally && ally != this)
                    continue;
            }

            return false;
        }

        return true;
    }

    // ========================================
    // HÀNH VI BÁM ĐÀN
    // ========================================

    /// <summary>
    /// Chỉ bám đàn khi Zimbo đã trực tiếp nhận thông tin
    /// liên quan Player và còn trong khoảng thời gian ghi nhớ.
    ///
    /// Ứng viên dẫn đàn bắt buộc:
    /// - Đang hoạt động và còn sống.
    /// - Cùng Target Player.
    /// - Đang trực tiếp nhìn thấy Player.
    /// - Nằm trong Pack Follow Radius.
    ///
    /// Không chọn Zimbo chỉ nhận cảnh báo gián tiếp làm Leader.
    /// Không truy cập LastSeenPosition của Leader.
    /// </summary>
    private bool TryFindPackLeader()
    {
        if (!enablePackFollowing ||
            packFollowRadius <= 0f ||
            !HasValidTarget())
        {
            packLeader = null;
            return false;
        }

        // Zimbo chưa từng có tín hiệu Player không tự biết
        // mục tiêu chỉ nhờ đồng loại đứng gần.
        if (Time.time - lastPlayerCueTime >
            Mathf.Max(0f, packAwarenessMemorySeconds))
        {
            packLeader = null;
            return false;
        }

        float radiusSqr =
            packFollowRadius * packFollowRadius;

        ZimboEnemyMovement best = null;
        float bestDistanceSqr = float.MaxValue;

        // Quét trong chu kỳ Vision Check, không quét mỗi frame.
        // Không cấp phát mảng Physics Collider mới.
        for (int i = 0; i < activeEnemies.Count; i++)
        {
            ZimboEnemyMovement candidate = activeEnemies[i];

            if (!candidate ||
                candidate == this ||
                !candidate.isActiveAndEnabled ||
                !candidate.CanSeePlayer ||
                candidate.CurrentMode != AwarenessMode.Chasing ||
                candidate.target != target ||
                (candidate.ownHealth &&
                 candidate.ownHealth.IsDead))
            {
                continue;
            }

            float distanceSqr =
                Flat(candidate.transform.position -
                     transform.position).sqrMagnitude;

            if (distanceSqr > radiusSqr)
                continue;

            if (distanceSqr >= bestDistanceSqr)
                continue;

            best = candidate;
            bestDistanceSqr = distanceSqr;
        }

        if (best)
        {
            packLeader = best;
            lastConfirmedPackTime = Time.time;

            // Chỉ lưu vị trí đồng loại, không lưu
            // tọa độ Player mà đồng loại đang nhìn thấy.
            lastPackLeaderPosition =
                best.transform.position;

            return true;
        }

        // Trong một khoảng ngắn, tiếp tục theo Leader cũ
        // dù Leader tạm bị mất tầm nhìn hoặc đang Attack.
        if (HasUsablePackLeader())
            return true;

        packLeader = null;
        return false;
    }

    /// <summary>
    /// Kiểm tra Leader đã được xác nhận trước đó.
    /// Giữ liên kết tối đa Pack Follow Grace Seconds.
    /// </summary>
    private bool HasUsablePackLeader()
    {
        if (!packLeader ||
            !packLeader.gameObject.activeInHierarchy ||
            (packLeader.ownHealth &&
             packLeader.ownHealth.IsDead) ||
            packLeader.target != target)
        {
            return false;
        }

        if (Time.time - lastConfirmedPackTime >
            Mathf.Max(0f, packFollowGraceSeconds))
        {
            return false;
        }

        float maximumDistance =
            packFollowRadius * 1.5f;

        float distanceSqr = Flat(
            packLeader.transform.position -
            transform.position
        ).sqrMagnitude;

        return distanceSqr <=
            maximumDistance * maximumDistance;
    }

    /// <summary>
    /// Trả vị trí hiện tại của đồng loại đang dẫn đàn.
    /// Không dùng Target.position hoặc LastSeenPosition
    /// của đồng loại để điều hướng cá thể nhận tin.
    /// </summary>
    private bool TryGetPackDestination(out Vector3 destination)
    {
        destination = lastPackLeaderPosition;

        if (!IsFollowingPack ||
            !enablePackFollowing ||
            !HasUsablePackLeader())
        {
            return false;
        }

        destination = packLeader.transform.position;
        lastPackLeaderPosition = destination;
        return true;
    }

    /// <summary>
    /// Khi không còn ai dẫn đàn:
    /// - Cá thể từng thấy Player quay lại Searching.
    /// - Cá thể chỉ nhận tin điều tra vùng quanh Leader cuối.
    /// Không tìm Player ở vị trí (0,0,0) khi chưa từng thấy.
    /// </summary>
    private void LeavePackAndResumeSearching()
    {
        bool wasFollowing = IsFollowingPack;
        IsFollowingPack = false;
        packLeader = null;

        if (!HasValidTarget())
        {
            ChangeMode(AwarenessMode.Wandering);
            return;
        }

        if (wasFollowing && !hasPersonallySeenPlayer)
        {
            // Chuyển tạm về Wandering trước để BeginInvestigation
            // thiết lập trạng thái trở về là Wandering.
            // Không dùng LastSeenPosition chưa được ghi nhận.
            ChangeMode(AwarenessMode.Wandering);

            BeginInvestigation(
                lastPackLeaderPosition,
                allySuspicionRadius,
                true
            );

            return;
        }

        ChangeMode(AwarenessMode.Searching);
    }

    // ========================================
    // CHUYỂN TRẠNG THÁI
    // ========================================

    private void ChangeMode(AwarenessMode next)
    {
        if (CurrentMode == next)
            return;

        CurrentMode = next;

        // Rời Chasing nghĩa là không còn thực hiện
        // di chuyển bám đàn trong trạng thái đó.
        if (next != AwarenessMode.Chasing)
            IsFollowingPack = false;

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
            IsFollowingPack = false;

            ChangeMode(AwarenessMode.Wandering);
            StopMoving();
            return;
        }

        if (IsFollowingPack)
        {
            if (TryGetPackDestination(out Vector3 destination))
            {
                // Bám theo đồng loại chứ không đuổi tới
                // tọa độ Player mà bản thân chưa nhìn thấy.
                MoveTo(
                    destination,
                    Mathf.Max(stoppingDistance, packFollowSpacing)
                );

                return;
            }

            LeavePackAndResumeSearching();
            StopMoving();
            return;
        }

        // Tự nhìn thấy Player: giữ điều hướng trực tiếp như cũ.
        // LastSeenPosition chỉ được ghi khi thực sự nhìn thấy.
        Vector3 toLastSeen =
            Flat(LastSeenPosition - transform.position);

        // Khoảng cách thẳng không đủ khi Player khuất sau tường: Zimbo
        // phải tiếp tục đi về phía cửa/điểm cuối cùng thấy Player.
        if (CanSeePlayer && toLastSeen.magnitude <= stoppingDistance)
        {
            StopMoving();
            return;
        }

        MoveTo(LastSeenPosition, CanSeePlayer ? stoppingDistance : waypointArrivalDistance);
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
        {
            return;
        }

        // Nghe thấy tiếng động: bỏ LOD xa để phản ứng ngay.
        WakeFromDistanceLod();

        // Khi đang trực tiếp nhìn thấy một Player, tiếp tục ưu tiên
        // mục tiêu đó. Tiếng động của Player khác không làm AI đổi
        // mục tiêu ngay trong lúc đang truy đuổi và còn tầm nhìn.
        if (CurrentMode == AwarenessMode.Chasing &&
            CanSeePlayer &&
            IsPlayerStillVisibleNow())
        {
            return;
        }

        // Transform nguồn chỉ dùng để nhận diện Player phát ra tiếng.
        bool playerNoise = TryAssignPlayerFromNoise(noise.source);

        if (playerNoise)
            lastPlayerCueTime = Time.time;

        // Đang bám đàn thì không rời đàn vì một tiếng động
        // mới, kể cả tín hiệu phát ra từ Player.
        if (IsFollowingPack && HasUsablePackLeader())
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

        if (playerNoise)
        {
            // Chỉ cá thể trực tiếp nghe tín hiệu Player
            // mới được gửi cảnh báo, không có relay.
            RaiseDirectAlert(noise.position);
        }
    }

    /// <summary>
    /// Q433: khi còn truy dấu Player, bỏ qua tiếng động từ nguồn khác.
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
    /// Xác nhận nguồn tiếng động thực sự do Player tạo ra.
    /// </summary>
    private bool TryAssignPlayerFromNoise(Transform noiseSource)
    {
        if (!noiseSource)
            return false;

        ZimboPlayerMovement player =
            noiseSource.GetComponentInParent<ZimboPlayerMovement>();

        if (!player || !player.gameObject.activeInHierarchy)
            return false;

        if (IsOnlineServerAI())
        {
            if (!ZimboOnlinePlayerRegistry.TryGetServerPlayer(
                player.transform,
                out ZimboOnlinePlayerRegistry.PlayerEntry onlinePlayer) ||
                !onlinePlayer.IsValid)
            {
                return false;
            }

            AssignOnlineTarget(onlinePlayer);
            return true;
        }

        if (!player.isActiveAndEnabled)
            return false;

        target = player.transform;
        targetHealth = target.GetComponent<ZimboPlayerHealth>();
        return !targetHealth || !targetHealth.IsDead;
    }

    private void OnDirectAlert(ZimboDirectAlert signal)
    {
        if (!isActiveAndEnabled ||
            signal.sender == this ||
            (ownHealth && ownHealth.IsDead) ||
            signal.radius <= 0f ||
            Flat(signal.senderPosition - transform.position).sqrMagnitude >
                signal.radius * signal.radius)
        {
            return;
        }

        // Nhận cảnh báo đồng loại: bỏ LOD xa để phản ứng ngay.
        WakeFromDistanceLod();

        // Được biết có tín hiệu Player, không được biết
        // tọa độ chính xác thông qua sự kiện này.
        lastPlayerCueTime = Time.time;

        if (CurrentMode == AwarenessMode.Chasing &&
            CanSeePlayer &&
            IsPlayerStillVisibleNow())
        {
            return;
        }

        // Trong Online, chia sẻ danh tính Player mà cá thể gửi
        // cảnh báo đang trực tiếp nhìn thấy. Receiver vẫn chỉ dùng
        // reportedPosition + bán kính nghi ngờ để điều tra, không
        // dùng tọa độ chính xác này làm đích truy đuổi.
        if (IsOnlineServerAI() &&
            signal.sender &&
            signal.sender.CanSeePlayer &&
            signal.sender.Target &&
            ZimboOnlinePlayerRegistry.TryGetServerPlayer(
                signal.sender.Target,
                out ZimboOnlinePlayerRegistry.PlayerEntry alertedPlayer) &&
            alertedPlayer.IsValid)
        {
            AssignOnlineTarget(alertedPlayer);
            lastPlayerCueTime = Time.time;
        }

        // Đã có người dẫn đàn còn hiệu lực thì tiếp tục bám đàn.
        // Không chuyển ngược về một điểm điều tra ngẫu nhiên
        // mỗi khi nghe thêm cảnh báo từ đồng loại.
        if (IsFollowingPack && HasUsablePackLeader())
            return;

        if (Time.time < nextInvestigationRetargetTime)
            return;

        nextInvestigationRetargetTime = Time.time +
            Mathf.Max(0f, investigationRetargetInterval);

        // Vùng nghi ngờ rộng, không dùng vị trí báo cáo
        // làm đích truy đuổi chính xác.
        BeginInvestigation(
            signal.reportedPosition,
            allySuspicionRadius,
            true
        );
    }

    private void OnOwnHealthChanged(
        float currentHp,
        float maximumHp)
    {
        // Phản ứng damage giữ nguyên quy tắc Q427.
        if (!investigateWhenDamaged || currentHp <= 0f)
            return;

        WakeFromDistanceLod();

        if (CurrentMode == AwarenessMode.Chasing &&
            CanSeePlayer &&
            IsPlayerStillVisibleNow())
        {
            return;
        }

        FindPlayerIfNeeded();

        if (!HasValidTarget())
            return;

        lastPlayerCueTime = Time.time;

        if (IsFollowingPack && HasUsablePackLeader())
            return;

        // Chỉ dùng vị trí Player ở thời điểm nhận damage
        // để tạo vùng điều tra không chính xác.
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

        if (enableDirectAlerts &&
            allyAlertRadius > 0f &&
            Time.time >= nextDirectAlertTime)
        {
            nextDirectAlertTime = Time.time +
                Mathf.Max(0f, directAlertCooldown);

            // Chỉ cá thể trực tiếp phát hiện gửi cảnh báo.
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
        investigationIsPlayerRelated = playerRelated;

        if (CurrentMode != AwarenessMode.Investigating)
        {
            if (CurrentMode == AwarenessMode.Searching ||
                (CurrentMode == AwarenessMode.Chasing && !CanSeePlayer))
            {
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

        Vector3 candidateCenter = source +
            new Vector3(offset.x, 0f, offset.y);

        // Chỉ nhận điểm NavMesh có đường đi hoàn chỉnh.
        // Không cho AI xuyên vật cản để đến vùng điều tra.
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
                investigationCenter,
                investigationStepRadius,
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
                EffectiveRepathInterval;

            // Player trong nhà / chỗ không có NavMesh: tìm điểm đi được gần nhất
            // (cửa, sát tường) thay vì đứng im. Đường thiếu (Partial) vẫn đi tới sát nhất.
            if (NavMesh.SamplePosition(
                    position,
                    out NavMeshHit hit,
                    targetSampleDistance,
                    agent.areaMask) ||
                NavMesh.SamplePosition(
                    position,
                    out hit,
                    Mathf.Max(targetSampleDistance * 4f, 8f),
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

        // Partial path vẫn dẫn Zimbo tới điểm NavMesh gần nhất với mục tiêu.
        // Trước đây nhánh này dừng nó ngay khi tường/cửa làm đường đi không
        // hoàn chỉnh, nên nó đứng yên thay vì áp sát và tìm đường/đập công trình.
        if (agent.pathPending || !agent.hasPath)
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

    private bool IsOnlineServerAI()
    {
        if (!networkObject)
            networkObject = GetComponent<NetworkObject>();

        NetworkManager manager = NetworkManager.Singleton;

        return networkObject &&
               networkObject.IsSpawned &&
               manager != null &&
               manager.IsListening &&
               manager.IsServer;
    }

    private void FindPlayerIfNeeded()
    {
        if (IsOnlineServerAI())
        {
            if (Time.time < nextPlayerSearchTime)
                return;

            nextPlayerSearchTime =
                Time.time + Mathf.Max(0.05f, visionCheckInterval) *
                (lodFar ? lodFarVisionMultiplier : 1f);

            RefreshOnlinePlayerTarget();
            return;
        }

        // Offline giữ nguyên hành vi cũ: chỉ tìm khi target trống.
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
            targetHealth = target.GetComponent<ZimboPlayerHealth>();
        }
    }

    private void RefreshOnlinePlayerTarget()
    {
        ZimboOnlinePlayerRegistry.CopyServerPlayersTo(onlinePlayerBuffer);

        ZimboOnlinePlayerRegistry.PlayerEntry currentPlayer = default;
        bool hasCurrentPlayer = false;

        for (int i = 0; i < onlinePlayerBuffer.Count; i++)
        {
            ZimboOnlinePlayerRegistry.PlayerEntry candidate = onlinePlayerBuffer[i];
            if (!candidate.IsRegistered || candidate.Transform != target)
                continue;

            currentPlayer = candidate;
            hasCurrentPlayer = true;
            break;
        }

        bool currentTargetValid = hasCurrentPlayer && currentPlayer.IsValid;

        if (currentTargetValid)
        {
            targetHealth = currentPlayer.LegacyHealth;
            if (CheckPlayerVisible())
                return;

            CanSeePlayer = false;
        }

        ZimboOnlinePlayerRegistry.PlayerEntry nearestAlive = default;
        ZimboOnlinePlayerRegistry.PlayerEntry nearestVisible = default;
        float nearestAliveDistanceSqr = float.MaxValue;
        float nearestVisibleDistanceSqr = float.MaxValue;

        for (int i = 0; i < onlinePlayerBuffer.Count; i++)
        {
            ZimboOnlinePlayerRegistry.PlayerEntry candidate = onlinePlayerBuffer[i];
            if (!candidate.IsValid)
                continue;

            Transform candidateTransform = candidate.Transform;
            if (!candidateTransform)
                continue;

            float distanceSqr =
                Flat(candidateTransform.position - transform.position).sqrMagnitude;

            if (distanceSqr < nearestAliveDistanceSqr)
            {
                nearestAliveDistanceSqr = distanceSqr;
                nearestAlive = candidate;
            }

            if (currentTargetValid && candidateTransform == target)
                continue;

            if (!CheckPlayerVisible(candidateTransform))
                continue;

            if (distanceSqr >= nearestVisibleDistanceSqr)
                continue;

            nearestVisibleDistanceSqr = distanceSqr;
            nearestVisible = candidate;
        }

        if (nearestVisible.IsValid)
        {
            AssignOnlineTarget(nearestVisible);
            return;
        }

        if (currentTargetValid)
        {
            AssignOnlineTarget(currentPlayer);
            return;
        }

        if (nearestAlive.IsValid)
        {
            AssignOnlineTarget(nearestAlive);
            return;
        }

        ClearOnlineTarget();
    }

    private void AssignOnlineTarget(
        ZimboOnlinePlayerRegistry.PlayerEntry player)
    {
        if (!player.IsValid || !player.Transform)
            return;

        Transform nextTarget = player.Transform;
        bool changed = target != nextTarget;

        target = nextTarget;
        targetHealth = player.LegacyHealth;

        if (changed)
            ResetTargetMemoryForNewPlayer();
    }

    private void ClearOnlineTarget()
    {
        bool hasStateToClear =
            target ||
            targetHealth ||
            CanSeePlayer ||
            IsFollowingPack ||
            hasPersonallySeenPlayer ||
            investigationIsPlayerRelated ||
            CurrentMode != AwarenessMode.Wandering;

        if (!hasStateToClear)
            return;

        target = null;
        targetHealth = null;
        ResetTargetMemoryForNewPlayer();
    }

    private void ResetTargetMemoryForNewPlayer()
    {
        CanSeePlayer = false;
        IsFollowingPack = false;
        packLeader = null;
        hasPersonallySeenPlayer = false;
        LastSeenPosition = Vector3.zero;
        lastPlayerCueTime = float.NegativeInfinity;
        lastConfirmedPackTime = float.NegativeInfinity;

        if (CurrentMode == AwarenessMode.Chasing ||
            CurrentMode == AwarenessMode.Searching ||
            (CurrentMode == AwarenessMode.Investigating &&
             investigationIsPlayerRelated))
        {
            ChangeMode(AwarenessMode.Wandering);
            StopMoving();
        }

        investigationIsPlayerRelated = false;
        nextVisionCheck = 0f;
    }

    // ========================================
    // LOD THEO KHOẢNG CÁCH
    // ========================================

    /// <summary>True khi Zimbo đang ở mức LOD xa (kiểm tra thưa hơn).</summary>
    public bool IsDistanceLodFar => lodFar;

    /// <summary>Khoảng cách giữa hai lần kiểm tra tầm nhìn theo LOD hiện tại.</summary>
    public float EffectiveVisionInterval =>
        Mathf.Max(0.02f, visionCheckInterval) *
        (lodFar ? Mathf.Max(1f, lodFarVisionMultiplier) : 1f);

    /// <summary>Khoảng cách giữa hai lần tìm đường theo LOD hiện tại.</summary>
    public float EffectiveRepathInterval =>
        Mathf.Max(0.05f, repathInterval) *
        (lodFar ? Mathf.Max(1f, lodFarRepathMultiplier) : 1f);

    private void RefreshDistanceLod()
    {
        // Đang truy đuổi hoặc vừa nhận tiếng động / cảnh báo:
        // luôn ở mức gần.
        if (!enableDistanceLod ||
            CurrentMode == AwarenessMode.Chasing ||
            Time.time < lodAlertUntil)
        {
            lodFar = false;
            return;
        }

        if (Time.time < nextLodRefresh)
            return;

        nextLodRefresh = Time.time + LodRefreshInterval;

        float near = Mathf.Max(lodNearDistance, detectionRange + 6f);
        bool far = NearestPlayerDistanceSqr() > near * near;

        // Từ xa về gần: kiểm tra lại ngay theo nhịp gần.
        if (lodFar && !far)
        {
            nextVisionCheck = Mathf.Min(nextVisionCheck, Time.time);
            nextRepathTime = Mathf.Min(nextRepathTime, Time.time);
        }

        lodFar = far;
    }

    /// <summary>
    /// Gọi khi nghe tiếng động, nhận cảnh báo hoặc bị đánh: về mức gần
    /// và cho phép kiểm tra tầm nhìn / tìm đường / chọn mục tiêu ngay.
    /// </summary>
    private void WakeFromDistanceLod()
    {
        lodAlertUntil = Time.time + LodAlertSeconds;
        lodFar = false;
        nextLodRefresh = 0f;
        nextVisionCheck = Mathf.Min(nextVisionCheck, Time.time);
        nextRepathTime = Mathf.Min(nextRepathTime, Time.time);
        nextPlayerSearchTime = Mathf.Min(nextPlayerSearchTime, Time.time);
    }

    private float NearestPlayerDistanceSqr()
    {
        float best = float.MaxValue;
        Vector3 position = transform.position;

        if (IsOnlineServerAI())
        {
            ZimboOnlinePlayerRegistry.CopyServerPlayersTo(onlinePlayerBuffer);

            for (int i = 0; i < onlinePlayerBuffer.Count; i++)
            {
                ZimboOnlinePlayerRegistry.PlayerEntry entry = onlinePlayerBuffer[i];
                Transform player = entry.IsValid ? entry.Transform : null;

                if (!player)
                    continue;

                best = Mathf.Min(best, Flat(player.position - position).sqrMagnitude);
            }

            return best;
        }

        if (target)
            best = Flat(target.position - position).sqrMagnitude;

        return best;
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

        // Hiển thị vùng phát hiện gần 360 độ.
        // Vòng này độc lập với hình nón phía trước.
        if (enableNear360Detection &&
            near360DetectionRadius > 0f)
        {
            Gizmos.color = Color.cyan;

            Gizmos.DrawWireSphere(
                transform.position,
                near360DetectionRadius
            );

            Gizmos.color =
                CanSeePlayer ? Color.green : Color.yellow;
        }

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
                    investigationCenter,
                    investigationStepRadius
                );

                Gizmos.DrawLine(
                    transform.position,
                    investigationCenter
                );
            }

            // Xem đồng loại nào đang được dùng làm Leader.
            if (IsFollowingPack && packLeader)
            {
                Gizmos.color = Color.green;

                Gizmos.DrawLine(
                    transform.position,
                    packLeader.transform.position
                );

                Gizmos.DrawWireSphere(
                    packLeader.transform.position,
                    0.25f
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
        near360DetectionRadius = Mathf.Max(
            0f, near360DetectionRadius);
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

        soundSuspicionRadius =
            Mathf.Max(0.1f, soundSuspicionRadius);

        investigationDuration =
            Mathf.Max(0.1f, investigationDuration);

        investigationStepRadius =
            Mathf.Max(0.5f, investigationStepRadius);

        maxInvestigationTravel =
            Mathf.Max(0.5f, maxInvestigationTravel);

        investigationRetargetInterval =
            Mathf.Max(0f, investigationRetargetInterval);

        allyAlertRadius =
            Mathf.Max(0f, allyAlertRadius);

        allySuspicionRadius =
            Mathf.Max(0.1f, allySuspicionRadius);

        directAlertCooldown =
            Mathf.Max(0f, directAlertCooldown);

        warningCryCooldown =
            Mathf.Max(0f, warningCryCooldown);

        warningCryVolume =
            Mathf.Clamp01(warningCryVolume);

        damageSuspicionRadius =
            Mathf.Max(0.1f, damageSuspicionRadius);

        packFollowRadius =
            Mathf.Max(0f, packFollowRadius);

        packFollowSpacing =
            Mathf.Max(0f, packFollowSpacing);

        packFollowGraceSeconds =
            Mathf.Max(0f, packFollowGraceSeconds);

        packAwarenessMemorySeconds =
            Mathf.Max(0f, packAwarenessMemorySeconds);
    }
}
