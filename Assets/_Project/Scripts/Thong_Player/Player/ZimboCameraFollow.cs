using UnityEngine;

/// <summary>
/// Camera theo dõi Player cho Zimbo.exe.
///
/// - Giữ nguyên Rotation và Field Of View hiện có.
/// - Theo dõi Player trên mặt phẳng XZ.
/// - Có thể theo dõi chiều cao Y.
/// - Di chuyển mượt bằng SmoothDamp.
/// - Tự tìm Player nếu chưa gán.
/// - Tự cập nhật tức thời nếu Player dịch chuyển quá xa.
/// - Tự căn Player vào vùng màn hình không bị UI che.
///
/// Không điều khiển hướng ngắm, di chuyển hoặc
/// animation của Player.
/// </summary>
[DisallowMultipleComponent]
[DefaultExecutionOrder(10000)]
[RequireComponent(typeof(Camera))]
public class ZimboCameraFollow : MonoBehaviour
{
    [Header("1. Mục tiêu")]

    [Tooltip(
        "Transform gốc của Player cần theo dõi.\n" +
        "Kéo GameObject Player từ Hierarchy vào đây.\n" +
        "Không gán child Visual hoặc Body.\n" +
        "Nếu để trống và bật Auto Find, " +
        "script sẽ tự tìm Player."
    )]
    [SerializeField]
    private Transform player;

    [Tooltip(
        "Bật để tự tìm ZimboPlayerMovement trong Scene " +
        "khi Player chưa được gán hoặc đã bị Destroy.\n" +
        "Hữu ích khi Player được tạo lại lúc hồi sinh."
    )]
    [SerializeField]
    private bool autoFindPlayer = true;

    [Tooltip(
        "Khoảng thời gian giữa các lần tìm Player.\n" +
        "Đơn vị giây thực.\n" +
        "Chỉ tìm khi chưa có Player hợp lệ.\n" +
        "Tăng giá trị để giảm số lần tìm kiếm."
    )]
    [SerializeField]
    private float playerSearchInterval = 1f;

    [Header("2. Vị trí Camera")]

    [Tooltip(
        "Độ lệch Camera so với vị trí Player " +
        "theo hệ tọa độ World.\n" +
        "X: lệch trái/phải.\n" +
        "Y: độ cao Camera.\n" +
        "Z: lệch trước/sau.\n" +
        "Mặc định (0, 11.2, -16) phù hợp với " +
        "Main Camera hiện tại trong SampleScene.\n" +
        "Không tự thay đổi góc xoay Camera."
    )]
    [SerializeField]
    private Vector3 cameraOffset =
        new Vector3(0f, 11.2f, -16f);

    [Tooltip(
        "Bật: Camera đi theo cả chiều cao Y của Player.\n" +
        "Tắt: Camera chỉ theo XZ và giữ độ cao " +
        "World Y lúc bắt đầu Scene.\n" +
        "Nếu World có nhiều độ cao địa hình, " +
        "nên bật tính năng này."
    )]
    [SerializeField]
    private bool followPlayerHeight = true;

    [Header("3. Độ mượt")]

    [Tooltip(
        "Bật: Camera di chuyển mượt khi Player chạy.\n" +
        "Tắt: Camera bám chính xác vị trí Player " +
        "cộng với Camera Offset mỗi frame.\n" +
        "Tắt nếu muốn camera không có độ trễ."
    )]
    [SerializeField]
    private bool smoothFollow = true;

    [Tooltip(
        "Thời gian làm mượt Camera, đơn vị giây.\n" +
        "Ví dụ 0.08: Camera bám khá sát.\n" +
        "0.12: độ mượt cân bằng.\n" +
        "0.25: Camera có độ trễ rõ hơn.\n" +
        "Giá trị càng nhỏ Camera càng bám sát Player.\n" +
        "Chỉ có hiệu lực khi bật Smooth Follow."
    )]
    [SerializeField]
    private float smoothTime = 0.12f;

    [Tooltip(
        "Tốc độ tối đa Camera được phép di chuyển " +
        "khi làm mượt, đơn vị Unity Unit/giây.\n" +
        "Giá trị thấp làm Camera đuổi theo chậm hơn.\n" +
        "Ví dụ 1000 gần như không giới hạn trong " +
        "quá trình di chuyển thông thường."
    )]
    [SerializeField]
    private float maximumFollowSpeed = 1000f;

    [Header("4. Dịch chuyển tức thời")]

    [Tooltip(
        "Bật: khi tìm thấy Player lần đầu, " +
        "Camera lập tức đặt đúng vị trí theo dõi.\n" +
        "Tránh Camera bay một quãng dài từ vị trí cũ."
    )]
    [SerializeField]
    private bool snapWhenTargetAcquired = true;

    [Tooltip(
        "Khoảng cách giữa Camera và vị trí theo dõi " +
        "để tự động chuyển sang bám tức thời.\n" +
        "Đơn vị Unity Unit.\n" +
        "Ví dụ 8: nếu Player dịch chuyển quá xa, " +
        "Camera không kéo dài quá trình đuổi theo.\n" +
        "Đặt 0 để tắt tự động Snap theo khoảng cách."
    )]
    [SerializeField]
    private float teleportSnapDistance = 8f;

    [Header("5. Căn Camera khi mở Inventory")]

    [Tooltip(
        "Bật để tự căn Player vào giữa vùng màn hình " +
        "không bị Inventory, Hotbar và Nearby che.\n" +
        "Tắt để Camera hoạt động như phiên bản cũ."
    )]
    [SerializeField]
    private bool enableInventoryFraming = true;

    [Tooltip(
        "Tự động tìm tâm vùng màn hình còn trống.\n" +
        "Nếu tắt, sử dụng Manual Inventory Viewport " +
        "để xác định vị trí hiển thị Player."
    )]
    [SerializeField]
    private bool autoCenterFreeArea = true;

    [Tooltip(
        "Vị trí Player trên Viewport khi tắt Auto Center.\n" +
        "X = 0: mép trái; X = 1: mép phải.\n" +
        "Y = 0: mép dưới; Y = 1: mép trên.\n" +
        "Ví dụ (0.65, 0.5): Player ở 65% chiều rộng " +
        "và giữa chiều cao màn hình."
    )]
    [SerializeField]
    private Vector2 manualInventoryViewport =
        new Vector2(0.65f, 0.5f);

    [Tooltip(
        "Tinh chỉnh vị trí Player sau khi tự căn.\n" +
        "X dương: Player dịch sang phải.\n" +
        "X âm: Player dịch sang trái.\n" +
        "Y dương: Player dịch lên trên.\n" +
        "Y âm: Player dịch xuống dưới.\n" +
        "Ví dụ X = 0.05 tương đương 5% chiều rộng " +
        "Viewport Camera."
    )]
    [SerializeField]
    private Vector2 inventoryViewportOffset =
        Vector2.zero;

    [Tooltip(
        "Độ cao điểm tập trung so với gốc Player.\n" +
        "Đơn vị Unity Unit theo trục World Y.\n" +
        "Ví dụ 0.8 để căn theo thân thay vì chân.\n" +
        "Tăng nếu muốn Camera tập trung cao hơn."
    )]
    [SerializeField]
    private float inventoryFocusHeight = 0.8f;

    [Tooltip(
        "Thời gian làm mượt Camera khi mở hoặc " +
        "đóng Inventory, đơn vị giây.\n" +
        "0.1: phản hồi nhanh.\n" +
        "0.22: chuyển động mềm hơn.\n" +
        "0: cập nhật tức thời."
    )]
    [SerializeField]
    [Min(0f)]
    private float inventoryFramingSmoothTime = 0.12f;

    [Tooltip(
        "Khoảng đệm hai bên vùng trống.\n" +
        "Đơn vị tỷ lệ chiều rộng Viewport.\n" +
        "0.02 tương đương 2% chiều rộng màn hình.\n" +
        "Giúp tránh đặt tâm Player quá sát mép UI."
    )]
    [SerializeField]
    [Range(0f, 0.2f)]
    private float inventoryScreenPadding = 0.02f;

    [Tooltip(
        "Giới hạn độ dịch Camera do Inventory.\n" +
        "Đơn vị Unity Unit.\n" +
        "Tăng nếu Camera chưa dịch đủ để đưa Player " +
        "vào vùng trống.\n" +
        "Đặt 0 để không giới hạn."
    )]
    [SerializeField]
    [Min(0f)]
    private float maximumInventoryOffset = 15f;

    [Header("6. Debug")]

    [Tooltip(
        "Vị trí Viewport mục tiêu khi mở Inventory.\n" +
        "Được tự động cập nhật trong Play Mode.\n" +
        "Dùng để kiểm tra kết quả căn Camera."
    )]
    [SerializeField]
    private Vector2 debugTargetViewport =
        new Vector2(0.5f, 0.5f);

    [Tooltip(
        "Giá trị thực tế của cạnh trái vùng trống.\n" +
        "Được cập nhật tự động trong Play Mode."
    )]
    [SerializeField]
    private float debugFreeLeft;

    [Tooltip(
        "Giá trị thực tế của cạnh phải vùng trống.\n" +
        "Được cập nhật tự động trong Play Mode."
    )]
    [SerializeField]
    private float debugFreeRight = 1f;

    private Vector3 followVelocity;
    private float fixedCameraHeight;
    private float nextPlayerSearchTime;

    private bool targetWasAvailable;

    private Camera cachedCamera;

    // Offset căn UI được xử lý riêng,
    // không làm thay đổi Camera Offset ban đầu.
    private Vector3 appliedInventoryOffset;
    private Vector3 inventoryFramingVelocity;

    private ZimboOnlineInventoryUI cachedInventoryUI;
    private ZimboNearbyItemsUI cachedNearbyUI;

    private void Awake()
    {
        cachedCamera =
            GetComponent<Camera>();

        // Ghi lại độ cao ban đầu nếu người dùng
        // không muốn Camera bám theo độ cao Player.
        fixedCameraHeight = transform.position.y;
    }

    private void Start()
    {
        FindPlayerIfNeeded();

        if (player && snapWhenTargetAcquired)
        {
            SnapToPlayer();
            targetWasAvailable = true;
        }
    }

    private void LateUpdate()
    {
        // Loại bỏ Offset UI của frame trước.
        // Logic Camera Follow chỉ làm việc với
        // vị trí theo dõi cơ bản.
        RemoveAppliedInventoryOffset();

        FindPlayerIfNeeded();

        if (!player)
        {
            targetWasAvailable = false;
            followVelocity = Vector3.zero;
            inventoryFramingVelocity = Vector3.zero;

            return;
        }

        // Khi Player mới xuất hiện hoặc được tạo lại,
        // không kéo Camera từ vị trí rất xa.
        if (!targetWasAvailable)
        {
            targetWasAvailable = true;

            if (snapWhenTargetAcquired)
            {
                SnapToPlayer();
                return;
            }
        }

        UpdateBaseFollow();

        // Căn Camera sau khi đã cập nhật
        // vị trí theo dõi Player trong frame.
        UpdateInventoryFraming();
    }

    // ==================================================
    // CAMERA FOLLOW CƠ BẢN
    // ==================================================

    private void UpdateBaseFollow()
    {
        Vector3 desiredPosition =
            CalculateDesiredPosition();

        float distance = Vector3.Distance(
            transform.position,
            desiredPosition
        );

        // Hỗ trợ Teleport, Load World và
        // thay đổi vị trí Player đột ngột.
        if (teleportSnapDistance > 0f &&
            distance >= teleportSnapDistance)
        {
            transform.position = desiredPosition;

            followVelocity = Vector3.zero;

            return;
        }

        if (!smoothFollow || smoothTime <= 0f)
        {
            transform.position = desiredPosition;

            followVelocity = Vector3.zero;

            return;
        }

        // LateUpdate chạy sau Player Movement
        // để hạn chế rung do sai thứ tự cập nhật.
        transform.position = Vector3.SmoothDamp(
            transform.position,
            desiredPosition,
            ref followVelocity,
            Mathf.Max(0.0001f, smoothTime),
            Mathf.Max(0.01f, maximumFollowSpeed),
            Time.deltaTime
        );
    }

    /// <summary>
    /// Tính vị trí Camera trong World.
    /// Không thay đổi Rotation.
    /// </summary>
    private Vector3 CalculateDesiredPosition()
    {
        Vector3 desired =
            player.position + cameraOffset;

        if (!followPlayerHeight)
        {
            desired.y = fixedCameraHeight;
        }

        return desired;
    }

    // ==================================================
    // CĂN CAMERA THEO INVENTORY
    // ==================================================

    private void ResolveInventoryUI()
    {
        ZimboOnlineInventoryUI current =
            ZimboOnlineInventoryUI.LocalInstance;

        if (cachedInventoryUI != current)
        {
            cachedInventoryUI = current;

            cachedNearbyUI = null;
        }

        if (cachedInventoryUI && !cachedNearbyUI)
        {
            cachedNearbyUI =
                cachedInventoryUI.GetComponent<
                    ZimboNearbyItemsUI
                >();
        }
    }

    private void UpdateInventoryFraming()
    {
        ResolveInventoryUI();

        Vector3 desiredOffset = Vector3.zero;

        if (enableInventoryFraming &&
            cachedCamera &&
            cachedInventoryUI &&
            cachedInventoryUI.IsInventoryOpen)
        {
            desiredOffset =
                CalculateInventoryOffset();
        }
        else
        {
            debugFreeLeft = 0f;
            debugFreeRight = 1f;

            debugTargetViewport =
                new Vector2(0.5f, 0.5f);
        }

        // Offset UI không tham gia vào vận tốc
        // SmoothDamp của Camera Follow cơ bản.
        Vector3 currentOffset =
            previousInventoryOffset;

        if (inventoryFramingSmoothTime <= 0f)
        {
            currentOffset = desiredOffset;

            inventoryFramingVelocity =
                Vector3.zero;
        }
        else
        {
            currentOffset = Vector3.SmoothDamp(
                currentOffset,
                desiredOffset,
                ref inventoryFramingVelocity,
                Mathf.Max(
                    0.0001f,
                    inventoryFramingSmoothTime
                ),
                Mathf.Infinity,
                Time.unscaledDeltaTime
            );
        }

        if (desiredOffset == Vector3.zero &&
            currentOffset.sqrMagnitude < 0.000001f)
        {
            currentOffset = Vector3.zero;

            inventoryFramingVelocity =
                Vector3.zero;
        }

        appliedInventoryOffset = currentOffset;

        transform.position += appliedInventoryOffset;

        previousInventoryOffset = currentOffset;
    }

    private Vector3 previousInventoryOffset;

    /// <summary>
    /// Tính độ dịch Camera theo tọa độ Viewport.
    ///
    /// Giữ nguyên Rotation và Field Of View.
    /// Sử dụng độ sâu của Player để hỗ trợ cả
    /// Camera Perspective và Orthographic.
    /// </summary>
    private Vector3 CalculateInventoryOffset()
    {
        if (!cachedCamera || !player)
            return Vector3.zero;

        Vector3 focusPoint =
            player.position +
            Vector3.up * inventoryFocusHeight;

        Vector3 currentViewport =
            cachedCamera.WorldToViewportPoint(
                focusPoint
            );

        if (currentViewport.z <= 0f)
            return Vector3.zero;

        float left = 0f;
        float right = 1f;

        Vector2 targetViewport =
            manualInventoryViewport;

        if (autoCenterFreeArea)
        {
            if (!cachedNearbyUI ||
                !cachedNearbyUI.TryGetFramingBounds(
                    cachedCamera,
                    out left,
                    out right))
            {
                // Không đủ vùng trống hoặc thiếu UI.
                // Không tự dịch Camera đến vị trí sai.
                return Vector3.zero;
            }

            // Tâm vùng trống theo chiều ngang.
            targetViewport.x =
                (left + right) * 0.5f;

            // Mặc định giữ Player ở giữa màn hình
            // theo chiều dọc.
            targetViewport.y = 0.5f;
        }

        // Cho phép tinh chỉnh trong Inspector.
        targetViewport += inventoryViewportOffset;

        float availableWidth =
            Mathf.Max(0f, right - left);

        float padding = Mathf.Min(
            inventoryScreenPadding,
            availableWidth * 0.49f
        );

        targetViewport.x = Mathf.Clamp(
            targetViewport.x,
            left + padding,
            right - padding
        );

        targetViewport.y = Mathf.Clamp01(
            targetViewport.y
        );

        debugFreeLeft = left;
        debugFreeRight = right;
        debugTargetViewport = targetViewport;

        // Hai điểm cùng độ sâu Camera.
        // Hiệu giữa chúng là độ dịch cần thiết
        // để Player chiếu đến vị trí mong muốn.
        Vector3 currentWorld =
            cachedCamera.ViewportToWorldPoint(
                new Vector3(
                    currentViewport.x,
                    currentViewport.y,
                    currentViewport.z
                )
            );

        Vector3 targetWorld =
            cachedCamera.ViewportToWorldPoint(
                new Vector3(
                    targetViewport.x,
                    targetViewport.y,
                    currentViewport.z
                )
            );

        Vector3 offset =
            currentWorld - targetWorld;

        if (maximumInventoryOffset > 0f)
        {
            offset = Vector3.ClampMagnitude(
                offset,
                maximumInventoryOffset
            );
        }

        return offset;
    }

    /// <summary>
    /// Khôi phục vị trí Camera Follow cơ bản
    /// trước khi tính toán frame tiếp theo.
    /// </summary>
    private void RemoveAppliedInventoryOffset()
    {
        transform.position -=
            appliedInventoryOffset;

        appliedInventoryOffset =
            Vector3.zero;
    }

    private void ResetInventoryFraming()
    {
        RemoveAppliedInventoryOffset();

        previousInventoryOffset = Vector3.zero;
        inventoryFramingVelocity = Vector3.zero;
    }

    // ==================================================
    // QUẢN LÝ PLAYER TARGET
    // ==================================================

    /// <summary>
    /// Đưa Camera đến đúng vị trí ngay lập tức.
    /// Reset vận tốc SmoothDamp để không bị trượt.
    /// </summary>
    public void SnapToPlayer()
    {
        if (!player)
            return;

        ResetInventoryFraming();

        transform.position =
            CalculateDesiredPosition();

        followVelocity = Vector3.zero;
    }

    /// <summary>
    /// Có thể gọi khi Player được thay thế
    /// bởi cơ chế hồi sinh hoặc Load World.
    /// </summary>
    public void SetTarget(
        Transform newPlayer,
        bool snapImmediately = true)
    {
        ResetInventoryFraming();

        player = newPlayer;

        targetWasAvailable = player != null;

        followVelocity = Vector3.zero;

        if (player && snapImmediately)
        {
            SnapToPlayer();
        }
    }

    /// <summary>
    /// Chỉ tìm khi thiếu Player.
    /// Không sử dụng Find mỗi frame.
    /// </summary>
    private void FindPlayerIfNeeded()
    {
        if (player || !autoFindPlayer)
            return;

        if (Time.unscaledTime < nextPlayerSearchTime)
            return;

        nextPlayerSearchTime =
            Time.unscaledTime +
            Mathf.Max(0.1f, playerSearchInterval);

        ZimboPlayerMovement found =
            FindFirstObjectByType<
                ZimboPlayerMovement
            >();

        if (found)
        {
            player = found.transform;
        }
    }

    private void OnDisable()
    {
        ResetInventoryFraming();
    }

    private void OnValidate()
    {
        playerSearchInterval =
            Mathf.Max(0.1f, playerSearchInterval);

        smoothTime =
            Mathf.Max(0f, smoothTime);

        maximumFollowSpeed =
            Mathf.Max(0.01f, maximumFollowSpeed);

        teleportSnapDistance =
            Mathf.Max(0f, teleportSnapDistance);

        inventoryFramingSmoothTime =
            Mathf.Max(
                0f,
                inventoryFramingSmoothTime
            );

        maximumInventoryOffset =
            Mathf.Max(0f, maximumInventoryOffset);

        inventoryScreenPadding =
            Mathf.Clamp(
                inventoryScreenPadding,
                0f,
                0.2f
            );

        manualInventoryViewport.x =
            Mathf.Clamp01(
                manualInventoryViewport.x
            );

        manualInventoryViewport.y =
            Mathf.Clamp01(
                manualInventoryViewport.y
            );
    }
}