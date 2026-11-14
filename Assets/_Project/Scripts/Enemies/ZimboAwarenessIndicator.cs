
using UnityEngine;

/// <summary>
/// Hiển thị Sprite icon trạng thái phía trên đầu Zimbo.
/// - Dấu hỏi: nghe tiếng động, nhận cảnh báo, điều tra hoặc tìm kiếm.
/// - Dấu chấm than: trực tiếp nhìn thấy Player.
/// - Lang thang hoặc đã chết: không hiển thị icon.
/// - Mỗi lần chuyển trạng thái nhận biết chỉ hiện trong thời gian cấu hình,
///   sau đó tự ẩn dù AI vẫn Chasing/Searching/Investigating.
///
/// Chỉ đọc trạng thái AI, không thay đổi Movement, Health hoặc Combat.
/// SpriteRenderer của icon đặt trong một child trực tiếp của Zimbo,
/// KHÔNG đặt dưới Visual vì Visual có hiệu ứng thu nhỏ khi Zimbo chết.
/// </summary>
[DisallowMultipleComponent]
[RequireComponent(typeof(ZimboEnemyMovement))]
[DefaultExecutionOrder(400)]
public class ZimboAwarenessIndicator : MonoBehaviour
{
    private enum IconState
    {
        Hidden,
        Suspicious,
        Alerted
    }

    [Header("1. Tham chiếu")]

    [Tooltip(
        "AI Zimbo trên GameObject gốc của prefab PF_ZimboSmall.\n" +
        "Để trống sẽ tự lấy bằng GetComponent khi Awake.\n" +
        "Script chỉ đọc CurrentMode và CanSeePlayer; không đổi trạng thái hoặc hành vi AI.\n" +
        "Nếu tham chiếu sai hoặc AI bị tắt: icon được ẩn."
    )]
    [SerializeField] private ZimboEnemyMovement movement;

    [Tooltip(
        "Hệ thống HP trên cùng GameObject gốc của Zimbo.\n" +
        "Để trống sẽ tự lấy bằng GetComponent.\n" +
        "Khi IsDead = true, ẩn icon ngay, không chờ Fade Out hoặc animation chết.\n" +
        "Không sửa HP hay phát sinh sát thương."
    )]
    [SerializeField] private ZimboEnemyHealth health;

    [Tooltip(
        "Camera gameplay dùng để Sprite icon xoay mặt theo camera.\n" +
        "Để trống sẽ tìm Camera.main; camera gameplay cần gắn tag MainCamera.\n" +
        "Nếu không có camera, Sprite vẫn hiển thị nhưng giữ hướng cuối hoặc hướng prefab; bật Face Camera mới có tác dụng."
    )]
    [SerializeField] private Camera gameplayCamera;

    [Tooltip(
        "SpriteRenderer riêng trên child FX_ZimboAwareness của PF_ZimboSmall.\n" +
        "Kéo component SpriteRenderer của child vào; KHÔNG chọn SpriteRenderer thân Zimbo.\n" +
        "Để trống: script chỉ tìm child trực tiếp mang đúng tên FX_ZimboAwareness.\n" +
        "Giữ child GameObject Active; script chỉ bật/tắt thuộc tính Renderer.enabled.\n" +
        "Nên đặt child cùng cấp với Visual để không bị scale bởi animation chết."
    )]
    [SerializeField] private SpriteRenderer iconRenderer;

    [Header("2. Sprite và màu theo trạng thái")]

    [Tooltip(
        "Ảnh Sprite dùng khi Zimbo nghi ngờ: nghe tiếng động, nhận cảnh báo hoặc đang tìm Player.\n" +
        "Được gán vào SpriteRenderer khi bắt đầu hiển thị dấu hỏi.\n" +
        "Import Texture Type = Sprite (2D and UI); để trống thì biểu tượng nghi ngờ không hiện.\n" +
        "Kích thước thực tế phụ thuộc Pixels Per Unit, scale child và Size Multiplier."
    )]
    [SerializeField] private Sprite suspiciousSprite;

    [Tooltip(
        "Màu nhân lên Sprite nghi ngờ; mặc định vàng.\n" +
        "Đặt trắng (R=G=B=A=1) nếu Sprite đã được tô màu sẵn.\n" +
        "Alpha cuối = Alpha màu này x Alpha fade hiện tại.\n" +
        "Chỉ áp dụng cho icon nghi ngờ; không thay màu Sprite khi phát hiện Player."
    )]
    [SerializeField] private Color suspiciousColor =
        new Color(1f, 0.82f, 0.16f, 1f);

    [Tooltip(
        "Ảnh Sprite dùng khi Zimbo trực tiếp nhìn thấy Player (thường là dấu !).\n" +
        "Chỉ nhận cảnh báo gián tiếp vẫn dùng Suspicious Sprite, không tự chuyển sang dấu !.\n" +
        "Import Texture Type = Sprite (2D and UI); để trống thì icon phát hiện không hiện.\n" +
        "Có thể dùng ảnh bất kỳ; không bắt buộc là ký tự văn bản."
    )]
    [SerializeField] private Sprite alertedSprite;

    [Tooltip(
        "Màu nhân lên Sprite phát hiện Player; mặc định đỏ.\n" +
        "Chọn trắng để giữ màu Sprite gốc nếu ảnh đã tô màu sẵn.\n" +
        "Alpha cuối = Alpha màu này x Alpha fade hiện tại.\n" +
        "Không ảnh hưởng màu Sprite nghi ngờ."
    )]
    [SerializeField] private Color alertedColor =
        new Color(1f, 0.22f, 0.18f, 1f);

    [Tooltip(
        "Bật: khi Zimbo chuyển sang Searching (đã mất dấu Player nhưng còn tìm kiếm), kích hoạt Suspicious Sprite một lần.\n" +
        "Tắt: Searching không tự kích hoạt dấu hỏi.\n" +
        "Dù bật, icon vẫn hết hạn sau Suspicious Display Seconds; không hiển thị suốt cả quá trình tìm kiếm.\n" +
        "Không thay thời gian Search Duration của AI."
    )]
    [SerializeField] private bool questionDuringSearching = true;

    [Tooltip(
        "Mặc định TẮT: nghe tiếng Player khi chưa nhìn thấy chỉ hiện dấu ?.\n" +
        "Bật: khi chính Zimbo phát cảnh báo AI do nghe Player, tạm hiện dấu ! theo Direct Alert Flash Seconds.\n" +
        "Zimbo chỉ nhận cảnh báo từ đồng loại không được hiện !.\n" +
        "Chỉ thay giao diện; không làm Zimbo biết vị trí Player chính xác."
    )]
    [SerializeField] private bool alertIconOnHeardPlayer = false;

    [Tooltip(
        "Thời gian hiển thị ! khi chính Zimbo phát cảnh báo do nghe Player (giây).\n" +
        "Chỉ dùng khi Alert Icon On Heard Player được bật.\n" +
        "0 = không hiện ! từ âm thanh; tăng để thông báo lâu hơn.\n" +
        "Không thay Alerted Display Seconds của lần trực tiếp nhìn thấy Player và không thay cooldown cảnh báo AI."
    )]
    [SerializeField] private float directAlertFlashSeconds = 0.8f;

    [Header("3. Vị trí, tỷ lệ và Face Camera")]

    [Tooltip(
        "Độ lệch vị trí icon so với transform gốc Zimbo, theo trục local X/Y/Z, đơn vị Unity World.\n" +
        "X: sang trái/phải; Y: lên/xuống trên đầu; Z: trước/sau so với hướng root.\n" +
        "Ví dụ (0,1.35,0) đặt icon trên đầu Small cao khoảng 1 đơn vị.\n" +
        "Icon cộng thêm độ nhấp nhô Bob vào trục Y World khi đang hiển thị."
    )]
    [SerializeField] private Vector3 overheadOffset =
        new Vector3(0f, 1.35f, 0f);

    [Tooltip(
        "Hệ số phóng to/thu nhỏ icon so với Local Scale gốc của child FX_ZimboAwareness.\n" +
        "1 = giữ kích thước prefab; 0.5 = một nửa; 2 = gấp đôi.\n" +
        "Kích thước cuối còn nhân Pop Scale trong hiệu ứng xuất hiện.\n" +
        "Giá trị âm hoặc 0 được bảo vệ về hệ số dương nhỏ lúc chạy; nên dùng > 0."
    )]
    [SerializeField] private float sizeMultiplier = 1f;

    [Tooltip(
        "Bật: SpriteRenderer icon luôn hướng trực diện theo rotation của Gameplay Camera (billboard).\n" +
        "Tắt: giữ góc quay World gốc ghi lại lúc Awake.\n" +
        "Camera Rotation Offset Euler chỉ có tác dụng khi bật tùy chọn này.\n" +
        "Không ảnh hưởng hướng nhìn thực tế của Zimbo hoặc tầm nhìn AI."
    )]
    [SerializeField] private bool faceCamera = true;

    [Tooltip(
        "Góc bù xoay bổ sung cho Sprite sau khi Face Camera, theo trục X/Y/Z, đơn vị độ.\n" +
        "Mặc định (0,0,0); Y=180 nếu Sprite bị ngược mặt tùy material/texture.\n" +
        "Có tác dụng khi Face Camera = bật và đã tìm được camera.\n" +
        "Thử trong Play Mode bằng cách quay camera ngang và dọc."
    )]
    [SerializeField] private Vector3 cameraRotationOffsetEuler = Vector3.zero;

    [Tooltip(
        "Sorting Order của SpriteRenderer icon, mặc định 100.\n" +
        "Trong cùng Sorting Layer, số lớn hơn thường được vẽ trước sprite có số nhỏ hơn.\n" +
        "Nếu icon bị thân Zimbo che, tăng Order hoặc kiểm tra Sorting Layer/Material.\n" +
        "Thông số này không buộc icon hiển thị xuyên tường hoặc công trình 3D."
    )]
    [SerializeField] private int sortingOrder = 100;

    [Header("4. Thời gian hiển thị icon")]

    [Tooltip(
        "Thời gian giữ icon nghi ngờ ? sau khi chuyển sang Investigating hoặc Searching (giây).\n" +
        "Ví dụ 1.5: ? xuất hiện một lần và sau 1.5 giây bắt đầu Fade Out, ngay cả khi AI còn điều tra.\n" +
        "0 = không hiển thị ?. Tăng để dấu hỏi tồn tại lâu hơn.\n" +
        "Không gia hạn liên tục mỗi frame; muốn hiện lại, AI phải rời rồi vào trạng thái nghi ngờ mới.\n" +
        "Không thay Investigation Duration hay Search Duration của Enemy Movement."
    )]
    [SerializeField] private float suspiciousDisplaySeconds = 1.5f;

    [Tooltip(
        "Thời gian giữ icon phát hiện ! sau khi trực tiếp nhìn thấy Player (giây).\n" +
        "Ví dụ 1.2: ! xuất hiện một lần rồi bắt đầu Fade Out sau 1.2 giây, dù Zimbo vẫn Chasing.\n" +
        "0 = không hiện ! từ tầm nhìn; tăng để icon hiển thị lâu hơn.\n" +
        "Chỉ kích hoạt lại khi Zimbo mất dấu và phát hiện lại.\n" +
        "Không thay truy đuổi, tầm nhìn hay cơ chế cảnh báo AI."
    )]
    [SerializeField] private float alertedDisplaySeconds = 1.2f;

    [Header("5. Hiệu ứng xuất hiện / biến mất")]

    [Tooltip(
        "Thời gian chuyển alpha icon từ 0 sang 1, đơn vị giây.\n" +
        "0 = hiện ngay; tăng để xuất hiện chậm hơn.\n" +
        "Chỉ ảnh hưởng độ mờ hình ảnh; không kéo dài Suspicious/Alerted Display Seconds.\n" +
        "Nếu thời gian giữ quá ngắn so với Fade In, icon có thể chưa kịp sáng hoàn toàn."
    )]
    [SerializeField] private float fadeInSeconds = 0.1f;

    [Tooltip(
        "Thời gian giảm alpha icon về 0 sau khi hết Display Seconds hoặc rời trạng thái AI (giây).\n" +
        "0 = ẩn ngay; tăng để mờ đi chậm hơn.\n" +
        "Ví dụ Alerted Display Seconds = 1.2 và Fade Out = 0.2: tổng có thể nhìn thấy khoảng 1.4 giây.\n" +
        "Nếu Zimbo chết hoặc script bị tắt, icon ẩn ngay, bỏ qua Fade Out."
    )]
    [SerializeField] private float fadeOutSeconds = 0.22f;

    [Tooltip(
        "Hệ số phóng khi icon vừa xuất hiện hoặc đổi trạng thái, so với kích thước bình thường.\n" +
        "1 = không phóng; 1.25 = lớn hơn 25% lúc đầu rồi thu về 1.\n" +
        "Tăng để hiệu ứng nổi bật hơn; quá lớn có thể che đầu Zimbo.\n" +
        "Chỉ tạo chuyển động nếu Pop Duration > 0 và icon đang trong thời gian hiển thị."
    )]
    [SerializeField] private float popScale = 1.25f;

    [Tooltip(
        "Thời gian thu từ Pop Scale về kích thước bình thường, đơn vị giây.\n" +
        "0 = bỏ hiệu ứng phóng/thu; tăng để thu chậm hơn.\n" +
        "Không thay Display Seconds hoặc Scale gốc của child.\n" +
        "Thời gian lớn hơn Display Seconds có thể khiến icon mờ đi khi chưa thu hết."
    )]
    [SerializeField] private float popDuration = 0.15f;

    [Tooltip(
        "Biên độ nhấp nhô của icon lên/xuống theo trục Y World, đơn vị Unity.\n" +
        "0 = đứng yên; 0.04 = dao động nhẹ quanh vị trí Overhead Offset.\n" +
        "Tăng để nổi bật hơn, nhưng quá cao có thể khiến icon rời xa đầu Zimbo.\n" +
        "Biên độ tự giảm theo alpha khi icon biến mất."
    )]
    [SerializeField] private float bobAmplitude = 0.04f;

    [Tooltip(
        "Tần số nhấp nhô của icon, đơn vị chu kỳ/giây.\n" +
        "0 = không nhấp nhô; 2 = hai chu kỳ lên/xuống mỗi giây.\n" +
        "Tăng để nhấp nhanh hơn; giảm để chuyển động chậm hơn.\n" +
        "Chỉ có tác dụng khi Bob Amplitude > 0 và icon đang hiển thị."
    )]
    [SerializeField] private float bobFrequency = 2f;

    private Transform iconTransform;
    private Vector3 baseLocalScale;
    private Quaternion baseWorldRotation;

    // observedState theo dõi CHUYỂN trạng thái AI, không dùng làm cờ hiện icon liên tục.
    // Khi trạng thái không đổi, thời gian icon không được gia hạn mỗi frame.
    private IconState observedState = IconState.Hidden;
    private IconState currentState = IconState.Hidden;
    private Color currentColor = Color.white;
    private float currentAlpha;
    private float changedAt;
    private float visibleUntil;
    private float heardAlertUntil;
    private bool warnedMissingRenderer;

    private void Awake()
    {
        if (!movement)
            movement = GetComponent<ZimboEnemyMovement>();

        if (!health)
            health = GetComponent<ZimboEnemyHealth>();

        if (!gameplayCamera)
            gameplayCamera = Camera.main;

        // Không tự GetComponentInChildren<SpriteRenderer>() vì có thể
        // lấy nhầm SpriteRenderer của Visual đang chạy animation Zimbo.
        if (!iconRenderer)
        {
            Transform child = transform.Find("FX_ZimboAwareness");
            if (child)
                iconRenderer = child.GetComponent<SpriteRenderer>();
        }

        if (iconRenderer)
        {
            iconTransform = iconRenderer.transform;
            baseLocalScale = iconTransform.localScale;
            baseWorldRotation = iconTransform.rotation;
            iconRenderer.enabled = false;
        }
    }

    private void OnEnable()
    {
        ZimboWorldNoiseSignals.DirectAlertRaised += OnDirectAlertRaised;

        observedState = IconState.Hidden;
        currentState = IconState.Hidden;
        currentAlpha = 0f;
        visibleUntil = 0f;
        heardAlertUntil = 0f;

        if (iconRenderer)
            iconRenderer.enabled = false;
    }

    private void OnDisable()
    {
        ZimboWorldNoiseSignals.DirectAlertRaised -= OnDirectAlertRaised;
        HideNow();
    }

    private void OnDirectAlertRaised(ZimboDirectAlert alert)
    {
        // Chỉ hiện ! tạm thời nếu chính Zimbo phát cảnh báo,
        // KHÔNG phải khi nhận tin từ đồng loại; vẫn giữ vùng nghi ngờ.
        if (!alertIconOnHeardPlayer ||
            !movement ||
            alert.sender != movement ||
            movement.CanSeePlayer ||
            (health && health.IsDead))
        {
            return;
        }

        heardAlertUntil = Time.time +
            Mathf.Max(0f, directAlertFlashSeconds);
    }

    private IconState GetDesiredState()
    {
        if (!movement || !movement.isActiveAndEnabled ||
            (health && health.IsDead))
        {
            return IconState.Hidden;
        }

        // Chỉ nhìn thấy Player mới được coi là phát hiện chính xác.
        // Truyền cảnh báo gián tiếp không đủ điều kiện hiện dấu !.
        if (movement.CurrentMode ==
                ZimboEnemyMovement.AwarenessMode.Chasing &&
            movement.CanSeePlayer)
        {
            return IconState.Alerted;
        }

        // Tùy chọn hiện ! ngắn khi chính Zimbo nghe Player và báo động.
        if (alertIconOnHeardPlayer && Time.time < heardAlertUntil)
            return IconState.Alerted;

        if (movement.CurrentMode ==
                ZimboEnemyMovement.AwarenessMode.Investigating ||
            (questionDuringSearching &&
             movement.CurrentMode ==
                ZimboEnemyMovement.AwarenessMode.Searching))
        {
            return IconState.Suspicious;
        }

        return IconState.Hidden;
    }

    /// <summary>
    /// Chỉ gọi lúc AI thực sự chuyển sang trạng thái nhận biết mới.
    /// Không chạy lại nếu vẫn nhìn thấy Player trong nhiều frame liên tiếp.
    /// </summary>
    private void StartTimedIcon(IconState newState)
    {
        float duration = newState == IconState.Alerted
            ? (movement && !movement.CanSeePlayer &&
               alertIconOnHeardPlayer && Time.time < heardAlertUntil
                ? directAlertFlashSeconds
                : alertedDisplaySeconds)
            : suspiciousDisplaySeconds;

        // 0 = không hiển thị, đồng thời tránh kéo dài icon cũ.
        if (duration <= 0f)
        {
            visibleUntil = Time.time;
            return;
        }

        currentState = newState;
        iconRenderer.sprite = newState == IconState.Alerted
            ? alertedSprite
            : suspiciousSprite;

        currentColor = newState == IconState.Alerted
            ? alertedColor
            : suspiciousColor;

        changedAt = Time.time;
        visibleUntil = Time.time + duration;
    }

    private void LateUpdate()
    {
        if (!iconRenderer)
        {
            if (!warnedMissingRenderer)
            {
                warnedMissingRenderer = true;
                Debug.LogWarning(
                    "[Zimbo Awareness] Chưa gắn SpriteRenderer " +
                    "cho FX_ZimboAwareness.", this);
            }
            return;
        }

        // Khi chết hoặc tắt Movement, ẩn ngay, không để icon trên xác.
        if ((health && health.IsDead) ||
            !movement || !movement.isActiveAndEnabled)
        {
            HideNow();
            return;
        }

        // Phân biệt trạng thái AI và thời gian HIỂN THỊ thông báo.
        // AI có thể thấy Player liên tục trong nhiều giây nhưng dấu !
        // chỉ được kích hoạt một lần khi bước vào trạng thái thấy Player.
        IconState observedNow = GetDesiredState();

        if (observedNow != observedState)
        {
            observedState = observedNow;

            if (observedNow == IconState.Hidden)
            {
                // AI đã ngừng nghi ngờ/phát hiện: không giữ icon tới hết hạn.
                visibleUntil = Time.time;
            }
            else
            {
                StartTimedIcon(observedNow);
            }
        }

        // Sau thời điểm kết thúc, bắt đầu fade-out dù AI vẫn giữ nguyên
        // trạng thái Chasing hoặc Investigating. Không gia hạn mỗi frame.
        bool inDisplayPeriod = Time.time < visibleUntil;
        float alphaGoal = inDisplayPeriod ? 1f : 0f;
        float fadeTime = alphaGoal > currentAlpha
            ? Mathf.Max(0f, fadeInSeconds)
            : Mathf.Max(0f, fadeOutSeconds);

        currentAlpha = fadeTime <= 0f
            ? alphaGoal
            : Mathf.MoveTowards(currentAlpha, alphaGoal,
                Time.deltaTime / fadeTime);

        if (currentAlpha <= 0.001f && !inDisplayPeriod)
        {
            iconRenderer.enabled = false;
            return;
        }

        // Thiếu Sprite: ẩn renderer để không hiện ảnh cũ từ prefab.
        if (!iconRenderer.sprite)
        {
            iconRenderer.enabled = false;
            return;
        }

        iconRenderer.enabled = true;
        iconRenderer.sortingOrder = sortingOrder;

        // Nhân màu với alpha chuyển trạng thái, không sửa material dùng chung.
        iconRenderer.color = new Color(
            currentColor.r,
            currentColor.g,
            currentColor.b,
            currentColor.a * currentAlpha
        );

        float pop = 1f;
        if (inDisplayPeriod && popDuration > 0f)
        {
            float t = Mathf.Clamp01(
                (Time.time - changedAt) / Mathf.Max(0.0001f, popDuration));
            t = t * t * (3f - 2f * t);
            pop = Mathf.Lerp(Mathf.Max(0.01f, popScale), 1f, t);
        }

        float bob = Mathf.Sin(
            Time.time * Mathf.Max(0f, bobFrequency) * Mathf.PI * 2f)
            * Mathf.Max(0f, bobAmplitude) * currentAlpha;

        // Bám gốc Zimbo; không phụ thuộc animation Visual xoay/thu nhỏ.
        iconTransform.position =
            transform.TransformPoint(overheadOffset) + Vector3.up * bob;

        iconTransform.localScale =
            baseLocalScale * Mathf.Max(0.001f, sizeMultiplier) * pop;

        // Billboard: xoay theo Camera, có góc bù nếu Sprite ngược mặt.
        if (faceCamera)
        {
            if (!gameplayCamera)
                gameplayCamera = Camera.main;

            if (gameplayCamera)
            {
                iconTransform.rotation =
                    gameplayCamera.transform.rotation *
                    Quaternion.Euler(cameraRotationOffsetEuler);
            }
        }
        else
        {
            iconTransform.rotation = baseWorldRotation;
        }
    }

    /// <summary>
    /// Ẩn và đặt lại trạng thái khi Zimbo chết hoặc bị vô hiệu hóa.
    /// Không hủy renderer để đối tượng có thể dùng lại khi respawn.
    /// </summary>
    private void HideNow()
    {
        observedState = IconState.Hidden;
        currentState = IconState.Hidden;
        currentAlpha = 0f;
        visibleUntil = 0f;
        heardAlertUntil = 0f;

        if (iconRenderer)
            iconRenderer.enabled = false;
    }

    private void OnValidate()
    {
        // Không tự sửa các trường cũ đã được người dùng cân chỉnh.
        // Chỉ đảm bảo thời gian mới không âm.
        suspiciousDisplaySeconds = Mathf.Max(0f, suspiciousDisplaySeconds);
        alertedDisplaySeconds = Mathf.Max(0f, alertedDisplaySeconds);
    }
}
