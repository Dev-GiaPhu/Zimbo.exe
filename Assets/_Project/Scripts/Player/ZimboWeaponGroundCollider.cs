
using UnityEngine;

/// <summary>
/// Collider chống xuyên tường cho nòng súng.
///
/// Gắn lên một GameObject con trực tiếp của Player.
/// Người dùng tự đặt vị trí Collider trong Prefab.
///
/// Collider xoay quanh Player theo hướng ngắm XZ.
/// Khi gặp vật cản, CharacterController đẩy Player
/// ra ngoài thay vì kéo súng vào người.
///
/// Thứ tự:
/// 900  - ZimboPlayerMovement
/// 1000 - WeaponVisualDirection
/// 1050 - Script này
/// 1100 - ZimboWeaponCombat
/// </summary>
[DefaultExecutionOrder(1050)]
[DisallowMultipleComponent]
[RequireComponent(typeof(SphereCollider))]
public sealed class ZimboWeaponGroundCollider : MonoBehaviour
{
    [Header("1. Tham chiếu")]

    [Tooltip(
        "Player chứa CharacterController và hệ thống ngắm.\n" +
        "Để trống sẽ tự tìm trên GameObject cha."
    )]
    [SerializeField]
    private ZimboPlayerMovement playerMovement;

    [Tooltip(
        "WeaponVisualDirection quản lý súng hiện tại.\n" +
        "Dùng để ngừng kiểm tra khi không cầm súng.\n" +
        "Để trống sẽ tự tìm trong Player."
    )]
    [SerializeField]
    private WeaponVisualDirection weaponVisual;

    [Tooltip(
        "SphereCollider do bạn tự đặt tại chân Player.\n" +
        "Vị trí Transform quyết định khoảng cách\n" +
        "của Collider so với Player.\n" +
        "Để trống sẽ lấy trên GameObject hiện tại."
    )]
    [SerializeField]
    private SphereCollider probeCollider;

    [Header("2. Va chạm")]

    [Tooltip(
        "Các Layer chứa vật cản đẩy Player.\n" +
        "Chọn tường, công trình, cây, xe và container.\n" +
        "Không chọn Player hoặc các Trigger trang trí.\n" +
        "Vật cản phải có Collider 3D."
    )]
    [SerializeField]
    private LayerMask obstacleLayers = ~0;

    [Tooltip(
        "Khoảng hở bổ sung giữa Collider và vật cản.\n" +
        "Đơn vị: Unity unit.\n" +
        "0 = Collider được phép sát vật cản.\n" +
        "Tăng nếu nòng súng vẫn hơi xuyên tường.\n" +
        "Giá trị thử nghiệm: 0.02."
    )]
    [SerializeField]
    private float separationPadding = 0.02f;

    [Tooltip(
        "Số lần giải quyết va chạm trong một frame.\n" +
        "Dùng khi Collider chạm nhiều bức tường.\n" +
        "Tăng nếu còn mắc ở các góc hẹp.\n" +
        "Giá trị thử nghiệm: 4.\n" +
        "Tăng quá cao có thể tốn CPU."
    )]
    [SerializeField]
    private int solveIterations = 4;

    [Header("3. Trạng thái")]

    [Tooltip(
        "Chỉ kích hoạt Collider khi Player cầm súng.\n" +
        "Không ảnh hưởng khi cầm Bat hoặc tay không.\n" +
        "Tắt nếu muốn Collider luôn hoạt động."
    )]
    [SerializeField]
    private bool onlyWhenHoldingGun = true;

    [Header("4. Debug")]

    [Tooltip(
        "Vẽ vị trí Collider và đường nối với Player\n" +
        "trong Scene View khi đang Play.\n" +
        "Xanh lá: bình thường.\n" +
        "Đỏ: phát hiện vật cản và đang đẩy Player."
    )]
    [SerializeField]
    private bool showGizmos = true;

    private CharacterController playerController;

    // Vị trí người dùng đã đặt trong Prefab.
    // Ví dụ (0, 0.18, -0.8) khi nhìn xuống.
    private Vector3 originalLocalOffset;

    // Bộ nhớ truy vấn để tránh cấp phát mỗi frame.
    private readonly RaycastHit[] castHits =
        new RaycastHit[64];

    private readonly Collider[] overlapHits =
        new Collider[96];

    private bool pushedThisFrame;
    private bool initialized;

    private void Awake()
    {
        if (!playerMovement)
        {
            playerMovement =
                GetComponentInParent<ZimboPlayerMovement>();
        }

        if (playerMovement)
        {
            playerController =
                playerMovement.GetComponent<CharacterController>();
        }

        if (!weaponVisual && playerMovement)
        {
            weaponVisual =
                playerMovement.GetComponentInChildren
                    <WeaponVisualDirection>(true);
        }

        if (!probeCollider)
            probeCollider = GetComponent<SphereCollider>();

        if (!playerMovement ||
            !playerController ||
            !probeCollider)
        {
            Debug.LogError(
                "[Zimbo Weapon Collider] Thiếu Player, " +
                "CharacterController hoặc SphereCollider.",
                this
            );

            enabled = false;
            return;
        }

        // Collider phải nằm trực tiếp dưới Player,
        // không nằm dưới Visual hoặc Weapon.
        if (transform.parent != playerMovement.transform)
        {
            Debug.LogError(
                "[Zimbo Weapon Collider] " +
                "Hãy đặt GameObject này làm con trực tiếp " +
                "của Player.",
                this
            );

            enabled = false;
            return;
        }

        // Lưu khoảng cách và độ cao do người dùng
        // thiết lập bằng Transform trong Prefab.
        originalLocalOffset = transform.localPosition;

        // Trigger tránh việc PhysX đẩy độc lập.
        // Script chủ động xử lý bằng Controller.Move.
        probeCollider.isTrigger = true;

        initialized = true;
    }

    private void LateUpdate()
    {
        if (!initialized)
            return;

        pushedThisFrame = false;

        bool active = playerMovement.isActiveAndEnabled &&
            (!onlyWhenHoldingGun ||
             (weaponVisual &&
              weaponVisual.isActiveAndEnabled &&
              weaponVisual.gameObject.activeInHierarchy &&
              weaponVisual.SupportsMuzzlePoint &&
              !weaponVisual.IsPoseEditing));

        if (probeCollider.enabled != active)
            probeCollider.enabled = active;

        if (!active)
            return;

        Vector3 aim = playerMovement.AimDirectionWorldXZ;
        aim.y = 0f;

        if (aim.sqrMagnitude < 0.000001f)
            return;

        aim.Normalize();

        // Hướng mặc định của Player Prefab là Down,
        // tương ứng Vector3.back trên mặt phẳng XZ.
        // Xoay offset đã đặt thủ công theo hướng súng.
        float yaw = Vector3.SignedAngle(
            Vector3.back,
            aim,
            Vector3.up
        );

        Quaternion rotation =
            Quaternion.AngleAxis(yaw, Vector3.up);

        Vector3 horizontalOffset =
            new Vector3(
                originalLocalOffset.x,
                0f,
                originalLocalOffset.z
            );

        Vector3 desiredWorldPosition =
            playerMovement.transform.position +
            rotation * horizontalOffset +
            Vector3.up * originalLocalOffset.y;

        transform.position = desiredWorldPosition;
        transform.rotation = rotation;

        // Bán kính thật có tính đến Scale.
        Vector3 scale = transform.lossyScale;

        float largestScale = Mathf.Max(
            Mathf.Abs(scale.x),
            Mathf.Abs(scale.y),
            Mathf.Abs(scale.z)
        );

        float radius = Mathf.Max(
            0.001f,
            probeCollider.radius * largestScale
        );

        // Bước 1: Quét đoạn từ Player đến Collider.
        // Ngăn Collider đi xuyên hẳn qua tường
        // khi Player đổi hướng ngắm quá nhanh.
        PreventPassingThroughWall(radius);

        // Bước 2: Giải quyết Collider đang chồng
        // lên tường, đặc biệt ở góc hoặc cạnh hẹp.
        ResolveOverlaps(radius);
    }

    /// <summary>
    /// Kiểm tra toàn bộ đoạn từ Player tới Collider.
    /// Nếu đường đi bị chặn, đẩy Player lùi lại
    /// theo hướng ngược với Collider.
    /// </summary>
    private void PreventPassingThroughWall(float radius)
    {
        Vector3 end =
            transform.TransformPoint(probeCollider.center);

        Vector3 start = playerMovement.transform.position;
        start.y = end.y;

        Vector3 displacement = end - start;
        displacement.y = 0f;

        float distance = displacement.magnitude;

        if (distance <= 0.0001f)
            return;

        Vector3 direction = displacement / distance;

        int count = Physics.SphereCastNonAlloc(
            start,
            radius,
            direction,
            castHits,
            distance,
            obstacleLayers,
            QueryTriggerInteraction.Ignore
        );

        float nearest = float.PositiveInfinity;

        if (count >= castHits.Length)
        {
            // Trường hợp nhiều Collider hơn buffer,
            // dùng truy vấn đầy đủ để không bỏ sót.
            RaycastHit[] all = Physics.SphereCastAll(
                start,
                radius,
                direction,
                distance,
                obstacleLayers,
                QueryTriggerInteraction.Ignore
            );

            foreach (RaycastHit hit in all)
                CheckCastHit(hit, ref nearest);
        }
        else
        {
            for (int i = 0; i < count; i++)
                CheckCastHit(castHits[i], ref nearest);
        }

        if (float.IsPositiveInfinity(nearest))
            return;

        float pushDistance = Mathf.Max(
            0f,
            distance - nearest +
            Mathf.Max(0f, separationPadding)
        );

        if (pushDistance <= 0.00001f)
            return;

        // Đẩy toàn bộ Player bằng CharacterController.
        // Weapon và Collider là object con nên
        // sẽ dịch chuyển cùng Player.
        playerController.Move(
            -direction * pushDistance
        );

        pushedThisFrame = true;
    }

    private void CheckCastHit(
        RaycastHit hit,
        ref float nearest)
    {
        Collider obstacle = hit.collider;

        if (!IsValidObstacle(obstacle))
            return;

        // Bỏ qua mặt đất hoặc trần nằm ngang.
        // Hệ thống này chỉ xử lý chướng ngại
        // theo mặt phẳng XZ.
        if (Mathf.Abs(hit.normal.y) > 0.7f)
            return;

        if (hit.distance < nearest)
            nearest = hit.distance;
    }

    /// <summary>
    /// Dùng hình dạng SphereCollider thật để
    /// tính hướng và khoảng cách đẩy Player.
    /// </summary>
    private void ResolveOverlaps(float radius)
    {
        int iterations = Mathf.Clamp(
            solveIterations,
            1,
            12
        );

        float padding =
            Mathf.Max(0f, separationPadding);

        for (int iteration = 0;
             iteration < iterations;
             iteration++)
        {
            Vector3 center =
                transform.TransformPoint(
                    probeCollider.center
                );

            int count = Physics.OverlapSphereNonAlloc(
                center,
                radius + padding,
                overlapHits,
                obstacleLayers,
                QueryTriggerInteraction.Ignore
            );

            Collider[] obstacles = overlapHits;

            if (count >= overlapHits.Length)
            {
                obstacles = Physics.OverlapSphere(
                    center,
                    radius + padding,
                    obstacleLayers,
                    QueryTriggerInteraction.Ignore
                );

                count = obstacles.Length;
            }

            Vector3 strongestPush = Vector3.zero;

            for (int i = 0; i < count; i++)
            {
                Collider obstacle = obstacles[i];

                if (!IsValidObstacle(obstacle))
                    continue;

                bool penetrating =
                    Physics.ComputePenetration(
                        probeCollider,
                        transform.position,
                        transform.rotation,
                        obstacle,
                        obstacle.transform.position,
                        obstacle.transform.rotation,
                        out Vector3 direction,
                        out float depth
                    );

                if (!penetrating || depth <= 0f)
                    continue;

                // Loại bỏ hướng dọc, chỉ đẩy
                // Player trên mặt phẳng XZ.
                Vector3 horizontal =
                    Vector3.ProjectOnPlane(
                        direction,
                        Vector3.up
                    );

                if (horizontal.sqrMagnitude < 0.000001f)
                    continue;

                Vector3 push =
                    horizontal.normalized * (depth + padding);

                if (push.sqrMagnitude >
                    strongestPush.sqrMagnitude)
                {
                    strongestPush = push;
                }
            }

            if (strongestPush.sqrMagnitude < 0.00000001f)
                break;

            // CharacterController thực hiện dịch chuyển.
            // Không dùng transform.position += vì
            // dễ bỏ qua va chạm của Player.
            playerController.Move(strongestPush);

            pushedThisFrame = true;
        }
    }

    /// <summary>
    /// Không tính Collider thuộc Player,
    /// Collider bị tắt hoặc Collider Trigger.
    /// </summary>
    private bool IsValidObstacle(Collider obstacle)
    {
        if (!obstacle ||
            !obstacle.enabled ||
            obstacle.isTrigger)
        {
            return false;
        }

        if (obstacle.transform.IsChildOf(
            playerMovement.transform))
        {
            return false;
        }

        return true;
    }

    private void OnDrawGizmosSelected()
    {
        if (!showGizmos)
            return;

        SphereCollider sphere = probeCollider;

        if (!sphere)
            sphere = GetComponent<SphereCollider>();

        if (!sphere)
            return;

        Vector3 center =
            transform.TransformPoint(sphere.center);

        Vector3 scale = transform.lossyScale;

        float radius =
            sphere.radius * Mathf.Max(
                Mathf.Abs(scale.x),
                Mathf.Abs(scale.y),
                Mathf.Abs(scale.z)
            );

        Gizmos.color = pushedThisFrame
            ? Color.red
            : Color.green;

        Gizmos.DrawWireSphere(
            center,
            radius
        );

        if (playerMovement)
        {
            Vector3 start =
                playerMovement.transform.position;

            start.y = center.y;

            Gizmos.DrawLine(start, center);
        }
    }
}
