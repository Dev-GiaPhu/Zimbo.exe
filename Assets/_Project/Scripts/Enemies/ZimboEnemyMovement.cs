
using UnityEngine;
using UnityEngine.AI;

[RequireComponent(typeof(CharacterController))]
[RequireComponent(typeof(NavMeshAgent))]
[DefaultExecutionOrder(100)]
public class ZimboEnemyMovement : MonoBehaviour
{
    [Header("1. Mục tiêu")]

    [Tooltip(
        "Player mà Zimbo sẽ đuổi theo.\n" +
        "Để trống: tự tìm Player trong Scene."
    )]
    [SerializeField] private Transform target;

    [Header("2. Di chuyển")]

    [Tooltip(
        "Tốc độ di chuyển của Zimbo, " +
        "đơn vị Unity/giây."
    )]
    [Min(0f)]
    [SerializeField] private float moveSpeed = 1.4f;

    [Tooltip(
        "Khoảng cách phát hiện Player.\n" +
        "Đặt 0 để phát hiện ở mọi khoảng cách."
    )]
    [Min(0f)]
    [SerializeField] private float detectionRange = 20f;

    [Tooltip(
        "Khoảng cách Zimbo dừng lại trước Player."
    )]
    [Min(0f)]
    [SerializeField] private float stoppingDistance = 0.85f;

    [Header("3. NavMesh")]

    [Tooltip(
        "Thời gian giữa các lần cập nhật đường đi.\n" +
        "Giá trị 0.25 giúp hạn chế tính lại " +
        "đường đi liên tục khi có nhiều Zimbo."
    )]
    [Min(0.05f)]
    [SerializeField] private float repathInterval = 0.25f;

    [Tooltip(
        "Khoảng cách tìm điểm NavMesh gần Player.\n" +
        "Hữu ích khi Player đứng hơi lệch " +
        "khỏi bề mặt đã Bake."
    )]
    [Min(0.1f)]
    [SerializeField] private float targetSampleDistance = 1f;

    [Header("4. Debug")]

    [Tooltip(
        "Hiển thị phạm vi phát hiện và " +
        "khoảng cách dừng trong Scene View."
    )]
    [SerializeField] private bool showDebugGizmos = true;

    public Vector3 LookDirection { get; private set; } =
        Vector3.back;

    public bool IsMoving { get; private set; }

    public Transform Target => target;

    private CharacterController controller;
    private NavMeshAgent agent;

    private float nextRepathTime;
    private float nextPlayerSearchTime;

    private bool warnedAboutNavMesh;

    private void Awake()
    {
        controller = GetComponent<CharacterController>();
        agent = GetComponent<NavMeshAgent>();

        // CharacterController là thành phần duy nhất
        // điều khiển vị trí thực tế của Zimbo.
        agent.updatePosition = false;
        agent.updateRotation = false;
        agent.updateUpAxis = false;

        agent.speed = moveSpeed;
        agent.stoppingDistance = stoppingDistance;
    }

    private void Start()
    {
        FindPlayerIfNeeded();

        // Rải thời điểm tính đường khi có nhiều Zimbo.
        nextRepathTime = Time.time +
            Random.Range(
                0f,
                Mathf.Max(0.05f, repathInterval)
            );
    }

    private void Update()
    {
        IsMoving = false;

        FindPlayerIfNeeded();

        if (!agent || !agent.enabled ||
            !agent.isOnNavMesh)
        {
            if (!warnedAboutNavMesh)
            {
                Debug.LogWarning(
                    "[Zimbo AI] Zimbo chưa nằm trên NavMesh. " +
                    "Hãy đặt Zimbo lên vùng Grass " +
                    "đã được Bake.",
                    this
                );

                warnedAboutNavMesh = true;
            }

            controller.SimpleMove(Vector3.zero);
            return;
        }

        warnedAboutNavMesh = false;

        agent.speed = moveSpeed;
        agent.stoppingDistance = stoppingDistance;

        // Đồng bộ vị trí mô phỏng với vị trí vật lý.
        agent.nextPosition = transform.position;

        if (!target)
        {
            StopMoving();
            return;
        }

        Vector3 toTarget =
            target.position - transform.position;

        toTarget.y = 0f;

        float distance = toTarget.magnitude;

        // Khi đứng yên, Zimbo vẫn có thể nhìn Player.
        if (distance > 0.0001f)
        {
            LookDirection = toTarget / distance;
        }

        bool detected =
            detectionRange <= 0f ||
            distance <= detectionRange;

        if (!detected ||
            distance <= stoppingDistance ||
            moveSpeed <= 0f)
        {
            StopMoving();
            return;
        }

        agent.isStopped = false;

        // Không gọi SetDestination mỗi frame.
        if (Time.time >= nextRepathTime ||
            (!agent.hasPath && !agent.pathPending))
        {
            nextRepathTime = Time.time +
                Mathf.Max(0.05f, repathInterval);

            UpdateDestination();
        }

        if (agent.pathPending ||
            !agent.hasPath ||
            agent.pathStatus == NavMeshPathStatus.PathInvalid)
        {
            controller.SimpleMove(Vector3.zero);
            agent.nextPosition = transform.position;
            return;
        }

        // desiredVelocity bao gồm hướng đi theo
        // NavMesh và điều chỉnh né các Agent khác.
        Vector3 velocity = agent.desiredVelocity;
        velocity.y = 0f;

        velocity = Vector3.ClampMagnitude(
            velocity,
            moveSpeed
        );

        if (velocity.sqrMagnitude > 0.0001f)
        {
            LookDirection = velocity.normalized;
        }

        // Dùng CharacterController cho va chạm thật.
        controller.SimpleMove(velocity);

        // Cập nhật lại vị trí Agent sau khi di chuyển.
        agent.nextPosition = transform.position;

        IsMoving =
            controller.velocity.sqrMagnitude > 0.0001f;
    }

    private void UpdateDestination()
    {
        if (!target || !agent.isOnNavMesh)
            return;

        // Chỉ dùng điểm nằm trên NavMesh.
        if (NavMesh.SamplePosition(
            target.position,
            out NavMeshHit hit,
            targetSampleDistance,
            agent.areaMask
        ))
        {
            agent.SetDestination(hit.position);
        }
        else
        {
            // Không tạo đường đi tới vị trí không hợp lệ.
            agent.ResetPath();
        }
    }

    private void StopMoving()
    {
        if (agent && agent.enabled && agent.isOnNavMesh)
        {
            agent.isStopped = true;
            agent.ResetPath();
        }

        controller.SimpleMove(Vector3.zero);

        if (agent && agent.enabled && agent.isOnNavMesh)
        {
            agent.nextPosition = transform.position;
        }

        IsMoving = false;
    }

    private void FindPlayerIfNeeded()
    {
        if (target)
            return;

        // Không tìm Player liên tục mỗi frame.
        if (Time.time < nextPlayerSearchTime)
            return;

        nextPlayerSearchTime = Time.time + 1f;

        ZimboPlayerMovement player =
            FindFirstObjectByType<ZimboPlayerMovement>();

        if (player)
        {
            target = player.transform;
        }
    }

    private void OnDrawGizmosSelected()
    {
        if (!showDebugGizmos)
            return;

        Gizmos.color = Color.yellow;

        if (detectionRange > 0f)
        {
            Gizmos.DrawWireSphere(
                transform.position,
                detectionRange
            );
        }

        Gizmos.color = Color.cyan;

        Gizmos.DrawWireSphere(
            transform.position,
            stoppingDistance
        );
    }
}
