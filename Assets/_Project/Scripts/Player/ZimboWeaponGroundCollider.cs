using UnityEngine;

/// <summary>
/// Collider chống xuyên tường cho nòng súng.
///
/// Offline: CharacterController xử lý va chạm trực tiếp.
/// Online: chỉ Server được phép đẩy Player.
/// Client nhận vị trí thông qua đồng bộ mạng.
///
/// Thứ tự thực thi:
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
        "Vị trí Transform quyết định khoảng cách " +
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
        "Giá trị thử nghiệm: 4."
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
        "Vẽ vị trí Collider trong Scene View khi đang Play.\n" +
        "Xanh lá: bình thường.\n" +
        "Đỏ: phát hiện vật cản và đang đẩy Player."
    )]
    [SerializeField]
    private bool showGizmos = true;

    private CharacterController playerController;

    // Có Component này nghĩa là Player dùng hệ Online.
    // Chỉ Server được phép thực hiện Controller.Move.
    private ZimboOnlinePlayerBridge onlineBridge;

    // Giữ nguyên vị trí do người dùng thiết kế trong Prefab.
    private Vector3 originalLocalOffset;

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

            onlineBridge =
                playerMovement.GetComponent<ZimboOnlinePlayerBridge>();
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

        // Collider phải nằm trực tiếp dưới Player.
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

        originalLocalOffset = transform.localPosition;

        // Script chủ động giải quyết va chạm,
        // không để PhysX đẩy Player độc lập.
        probeCollider.isTrigger = true;

        // Player Online phải chờ Server Spawn hoàn chỉnh.
        if (onlineBridge)
            probeCollider.enabled = false;

        initialized = true;
    }

    /// <summary>
    /// Kiểm tra quyền thực hiện va chạm gameplay.
    ///
    /// Không bật lại CharacterController trên Client,
    /// vì việc đó sẽ xung đột với đồng bộ vị trí Online.
    /// </summary>
    private bool CanSimulateCollision()
    {
        if (!initialized ||
            !playerMovement ||
            !playerController ||
            !playerController.enabled ||
            !playerController.gameObject.activeInHierarchy)
        {
            return false;
        }

        if (onlineBridge)
        {
            return onlineBridge.IsSpawned &&
                   onlineBridge.IsServer;
        }

        // Player Offline giữ hành vi cũ.
        return true;
    }

    private void LateUpdate()
    {
        if (!initialized)
            return;

        pushedThisFrame = false;

        bool active =
            CanSimulateCollision() &&
            playerMovement.isActiveAndEnabled &&
            (!onlyWhenHoldingGun ||
             (weaponVisual &&
              weaponVisual.isActiveAndEnabled &&
              weaponVisual.gameObject.activeInHierarchy &&
              weaponVisual.SupportsMuzzlePoint &&
              !weaponVisual.IsPoseEditing));

        // Tắt Probe Collider ở Client và khi tay không.
        if (probeCollider.enabled != active)
            probeCollider.enabled = active;

        if (!active)
            return;

        Vector3 aim =
            playerMovement.AimDirectionWorldXZ;

        aim.y = 0f;

        if (aim.sqrMagnitude < 0.000001f)
            return;

        aim.Normalize();

        // Xoay Collider theo hướng ngắm thực tế.
        float yaw = Vector3.SignedAngle(
            Vector3.back,
            aim,
            Vector3.up
        );

        Quaternion rotation =
            Quaternion.AngleAxis(
                yaw,
                Vector3.up
            );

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

        // Tính bán kính thật theo Scale hiện tại.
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

        PreventPassingThroughWall(radius);

        ResolveOverlaps(radius);
    }

    /// <summary>
    /// Kiểm tra toàn bộ đoạn từ Player tới Collider.
    /// Nếu gặp vật cản, đẩy Player theo hướng ngược lại.
    /// </summary>
    private void PreventPassingThroughWall(float radius)
    {
        if (!CanSimulateCollision())
            return;

        Vector3 end =
            transform.TransformPoint(
                probeCollider.center
            );

        Vector3 start =
            playerMovement.transform.position;

        start.y = end.y;

        Vector3 displacement = end - start;

        displacement.y = 0f;

        float distance = displacement.magnitude;

        if (distance <= 0.0001f)
            return;

        Vector3 direction =
            displacement / distance;

        int count = Physics.SphereCastNonAlloc(
            start,
            radius,
            direction,
            castHits,
            distance,
            obstacleLayers,
            QueryTriggerInteraction.Ignore
        );

        float nearest =
            float.PositiveInfinity;

        if (count >= castHits.Length)
        {
            // Dùng truy vấn đầy đủ nếu buffer bị đầy.
            RaycastHit[] all = Physics.SphereCastAll(
                start,
                radius,
                direction,
                distance,
                obstacleLayers,
                QueryTriggerInteraction.Ignore
            );

            foreach (RaycastHit hit in all)
            {
                CheckCastHit(
                    hit,
                    ref nearest
                );
            }
        }
        else
        {
            for (int i = 0; i < count; i++)
            {
                CheckCastHit(
                    castHits[i],
                    ref nearest
                );
            }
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

        // Kiểm tra lại trước khi gọi Controller.Move.
        // Tránh lỗi khi Controller vừa bị tắt hoặc Despawn.
        if (!CanSimulateCollision())
            return;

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

        // Bỏ qua mặt đất và trần nằm ngang.
        if (Mathf.Abs(hit.normal.y) > 0.7f)
            return;

        if (hit.distance < nearest)
            nearest = hit.distance;
    }

    /// <summary>
    /// Xử lý các vật cản đang chồng lên SphereCollider.
    /// Chỉ giải quyết va chạm theo mặt phẳng XZ.
    /// </summary>
    private void ResolveOverlaps(float radius)
    {
        if (!CanSimulateCollision())
            return;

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
            if (!CanSimulateCollision())
                break;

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

            Vector3 strongestPush =
                Vector3.zero;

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

                // Không đẩy Player theo phương thẳng đứng.
                Vector3 horizontal =
                    Vector3.ProjectOnPlane(
                        direction,
                        Vector3.up
                    );

                if (horizontal.sqrMagnitude < 0.000001f)
                    continue;

                Vector3 push =
                    horizontal.normalized *
                    (depth + padding);

                if (push.sqrMagnitude >
                    strongestPush.sqrMagnitude)
                {
                    strongestPush = push;
                }
            }

            if (strongestPush.sqrMagnitude < 0.00000001f)
                break;

            if (!CanSimulateCollision())
                break;

            playerController.Move(
                strongestPush
            );

            pushedThisFrame = true;
        }
    }

    /// <summary>
    /// Không xử lý Collider của chính Player,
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

    private void OnDisable()
    {
        // Không để Probe Collider tiếp tục hoạt động
        // khi Script bị tắt.
        if (initialized && probeCollider)
            probeCollider.enabled = false;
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
            Gizmos.DrawLine(
                playerMovement.transform.position,
                center
            );
        }
    }
}