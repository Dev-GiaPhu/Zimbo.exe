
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

    private Vector3 followVelocity;
    private float fixedCameraHeight;
    private float nextPlayerSearchTime;

    private bool targetWasAvailable;

    private void Awake()
    {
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
        FindPlayerIfNeeded();

        if (!player)
        {
            targetWasAvailable = false;
            followVelocity = Vector3.zero;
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
            SnapToPlayer();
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

    /// <summary>
    /// Đưa Camera đến đúng vị trí ngay lập tức.
    /// Reset vận tốc SmoothDamp để không bị trượt.
    /// </summary>
    public void SnapToPlayer()
    {
        if (!player)
            return;

        transform.position = CalculateDesiredPosition();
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
            FindFirstObjectByType<ZimboPlayerMovement>();

        if (found)
        {
            player = found.transform;
        }
    }

    private void OnValidate()
    {
        playerSearchInterval =
            Mathf.Max(0.1f, playerSearchInterval);

        smoothTime = Mathf.Max(0f, smoothTime);

        maximumFollowSpeed =
            Mathf.Max(0.01f, maximumFollowSpeed);

        teleportSnapDistance =
            Mathf.Max(0f, teleportSnapDistance);
    }
}
