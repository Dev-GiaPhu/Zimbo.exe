
using UnityEngine;

[RequireComponent(typeof(CharacterController))]
[DefaultExecutionOrder(100)]
public class ZimboEnemyMovement : MonoBehaviour
{
    [Header("1. Mục tiêu")]

    [Tooltip(
        "Transform của Player cần đuổi theo.\n" +
        "Để trống: tự tìm ZimboPlayerMovement trong Scene."
    )]
    [SerializeField] private Transform target;

    [Header("2. Di chuyển")]

    [Tooltip(
        "Tốc độ di chuyển, đơn vị Unity/giây.\n" +
        "Giá trị thử nghiệm cho Zombie_Small: 1.4."
    )]
    [Min(0f)]
    [SerializeField] private float moveSpeed = 1.4f;

    [Tooltip(
        "Khoảng cách Zimbo bắt đầu phát hiện Player.\n" +
        "Giá trị 0: phát hiện Player ở mọi khoảng cách."
    )]
    [Min(0f)]
    [SerializeField] private float detectionRange = 20f;

    [Tooltip(
        "Khoảng cách tối thiểu với Player trước khi dừng.\n" +
        "Giúp Zimbo không tiếp tục đi xuyên vào Player."
    )]
    [Min(0f)]
    [SerializeField] private float stoppingDistance = 0.85f;

    [Header("3. Debug")]

    [Tooltip(
        "Vẽ vòng Detection và Stopping Distance " +
        "trong Scene View khi chọn Zimbo."
    )]
    [SerializeField] private bool showDebugGizmos = true;

    public Vector3 LookDirection { get; private set; } =
        Vector3.back;

    public bool IsMoving { get; private set; }

    public Transform Target => target;

    private CharacterController controller;

    private void Awake()
    {
        controller = GetComponent<CharacterController>();
    }

    private void Start()
    {
        FindPlayerIfNeeded();
    }

    private void Update()
    {
        if (!target)
            FindPlayerIfNeeded();

        IsMoving = false;

        if (!target)
        {
            controller.SimpleMove(Vector3.zero);
            return;
        }

        Vector3 toTarget =
            target.position - transform.position;

        // Chỉ tính khoảng cách và chuyển động trên XZ.
        toTarget.y = 0f;

        float distance = toTarget.magnitude;

        if (distance > 0.0001f)
            LookDirection = toTarget / distance;

        bool detected =
            detectionRange <= 0f ||
            distance <= detectionRange;

        bool shouldMove =
            detected &&
            distance > stoppingDistance &&
            moveSpeed > 0f;

        if (!shouldMove)
        {
            controller.SimpleMove(Vector3.zero);
            return;
        }

        Vector3 velocity =
            LookDirection * moveSpeed;

        controller.SimpleMove(velocity);

        IsMoving = controller.velocity
            .sqrMagnitude > 0.0001f;
    }

    private void FindPlayerIfNeeded()
    {
        if (target)
            return;

        ZimboPlayerMovement player =
            FindFirstObjectByType<ZimboPlayerMovement>();

        if (player)
            target = player.transform;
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
