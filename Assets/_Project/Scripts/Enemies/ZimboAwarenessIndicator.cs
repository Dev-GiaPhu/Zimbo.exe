
using UnityEngine;

/// <summary>
/// Hiển thị icon trạng thái trên đầu Zimbo.
///
/// ?: Nghe tiếng động, nhận cảnh báo hoặc tìm kiếm.
/// !: Trực tiếp phát hiện Player.
///
/// Mỗi icon có thời gian hiển thị và cooldown riêng.
/// Chuyển trạng thái liên tục trong cooldown không phát lại icon.
/// Không thay đổi AI, Collider, HP hay Visual Data.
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
        "Script chỉ đọc CurrentMode và CanSeePlayer.\n" +
        "Không thay đổi hành vi AI."
    )]
    [SerializeField] private ZimboEnemyMovement movement;

    [Tooltip(
        "Hệ thống HP của Zimbo trên cùng GameObject.\n" +
        "Để trống sẽ tự lấy bằng GetComponent.\n" +
        "Khi Zimbo chết, icon ẩn ngay.\n" +
        "Không ảnh hưởng sát thương hoặc Knockback."
    )]
    [SerializeField] private ZimboEnemyHealth health;

    [Tooltip(
        "Camera gameplay dùng cho icon Face Camera.\n" +
        "Để trống sẽ tự tìm Camera.main.\n" +
        "Camera gameplay cần có tag MainCamera."
    )]
    [SerializeField] private Camera gameplayCamera;

    [Tooltip(
        "SpriteRenderer riêng trên child FX_ZimboAwareness.\n" +
        "Không chọn SpriteRenderer của thân Zimbo.\n" +
        "Để trống sẽ tìm child trực tiếp có tên FX_ZimboAwareness.\n" +
        "Nên để child cùng cấp với Visual.\n" +
        "Giữ GameObject Active, chỉ bật/tắt Renderer.enabled."
    )]
    [SerializeField] private SpriteRenderer iconRenderer;

    [Header("2. Sprite và màu theo trạng thái")]

    [Tooltip(
        "Sprite biểu tượng nghi ngờ, thường là dấu ?.\n" +
        "Sử dụng khi nghe tiếng động, nhận cảnh báo hoặc tìm kiếm.\n" +
        "Để trống sẽ không hiển thị biểu tượng này.\n" +
        "Kích thước phụ thuộc Pixels Per Unit và Size Multiplier."
    )]
    [SerializeField] private Sprite suspiciousSprite;

    [Tooltip(
        "Màu nhân lên Sprite nghi ngờ.\n" +
        "Mặc định: vàng.\n" +
        "Đặt trắng để giữ màu gốc của Sprite.\n" +
        "Alpha được nhân với hiệu ứng Fade."
    )]
    [SerializeField] private Color suspiciousColor =
        new Color(1f, 0.82f, 0.16f, 1f);

    [Tooltip(
        "Sprite biểu tượng phát hiện, thường là dấu !.\n" +
        "Mặc định chỉ hiện khi trực tiếp nhìn thấy Player.\n" +
        "Chỉ nhận cảnh báo gián tiếp không làm hiện dấu !.\n" +
        "Để trống sẽ không hiển thị biểu tượng này."
    )]
    [SerializeField] private Sprite alertedSprite;

    [Tooltip(
        "Màu nhân lên Sprite phát hiện Player.\n" +
        "Mặc định: đỏ.\n" +
        "Đặt trắng để giữ màu Sprite gốc.\n" +
        "Alpha được nhân với hiệu ứng Fade."
    )]
    [SerializeField] private Color alertedColor =
        new Color(1f, 0.22f, 0.18f, 1f);

    [Tooltip(
        "Bật: chuyển sang Searching có thể kích hoạt dấu ?.\n" +
        "Tắt: Searching không tự kích hoạt dấu ?.\n" +
        "Icon vẫn tuân thủ thời gian hiển thị và cooldown.\n" +
        "Không thay Search Duration của AI."
    )]
    [SerializeField] private bool questionDuringSearching = true;

    [Tooltip(
        "Bật: Zimbo trực tiếp nghe Player và phát cảnh báo\n" +
        "có thể tạm hiển thị dấu !.\n" +
        "Tắt: nghe Player chỉ hiện dấu ?.\n" +
        "Zimbo nhận cảnh báo từ đồng loại không tự hiện !.\n" +
        "Không làm AI biết chính xác vị trí Player."
    )]
    [SerializeField] private bool alertIconOnHeardPlayer = false;

    [Tooltip(
        "Thời gian hiển thị ! khi chính Zimbo báo động do nghe Player.\n" +
        "Đơn vị: giây. Mặc định: 0.8.\n" +
        "Chỉ có tác dụng khi Alert Icon On Heard Player bật.\n" +
        "0: không hiện ! từ nguồn âm thanh.\n" +
        "Tăng để biểu tượng tồn tại lâu hơn.\n" +
        "Vẫn phải tuân thủ Alerted Retrigger Cooldown."
    )]
    [SerializeField] private float directAlertFlashSeconds = 0.8f;

    [Header("3. Vị trí, tỷ lệ và Face Camera")]

    [Tooltip(
        "Vị trí icon so với Transform gốc Zimbo.\n" +
        "Đơn vị: Unity World.\n" +
        "X: trái/phải; Y: lên/xuống; Z: trước/sau.\n" +
        "Ví dụ (0,1.35,0) đặt icon trên đầu Zombie_Small.\n" +
        "Bob Amplitude bổ sung chuyển động lên xuống."
    )]
    [SerializeField] private Vector3 overheadOffset =
        new Vector3(0f, 1.35f, 0f);

    [Tooltip(
        "Hệ số kích thước icon so với scale gốc.\n" +
        "1: giữ nguyên; 0.5: nhỏ một nửa; 2: gấp đôi.\n" +
        "Kích thước cuối còn phụ thuộc Pop Scale.\n" +
        "Giá trị không dương được bảo vệ khi chạy."
    )]
    [SerializeField] private float sizeMultiplier = 1f;

    [Tooltip(
        "Bật để icon luôn xoay mặt theo Camera gameplay.\n" +
        "Tắt để giữ World Rotation ban đầu.\n" +
        "Không thay đổi hướng nhìn hoặc tầm nhìn AI."
    )]
    [SerializeField] private bool faceCamera = true;

    [Tooltip(
        "Góc xoay bù của icon sau khi Face Camera.\n" +
        "Đơn vị: độ trên trục X, Y, Z.\n" +
        "Ví dụ Y = 180 nếu Sprite quay ngược mặt.\n" +
        "Chỉ hoạt động khi Face Camera bật."
    )]
    [SerializeField] private Vector3 cameraRotationOffsetEuler =
        Vector3.zero;

    [Header("4. Thời gian hiển thị icon")]

    [Tooltip(
        "Thời gian hiển thị dấu ? mỗi lần được phép kích hoạt.\n" +
        "Đơn vị: giây. Mặc định: 1.5.\n" +
        "Hết thời gian sẽ Fade Out dù AI vẫn đang điều tra.\n" +
        "Tăng: icon tồn tại lâu hơn; 0: không hiện ?.\n" +
        "Không phải thời gian cooldown chống hiện lại."
    )]
    [SerializeField] private float suspiciousDisplaySeconds = 1.5f;

    [Tooltip(
        "Thời gian hiển thị dấu ! mỗi lần được phép kích hoạt.\n" +
        "Đơn vị: giây. Mặc định: 1.2.\n" +
        "Hết thời gian sẽ Fade Out dù AI còn thấy Player.\n" +
        "Tăng: icon tồn tại lâu hơn; 0: không hiện !.\n" +
        "Không phải thời gian cooldown chống hiện lại."
    )]
    [SerializeField] private float alertedDisplaySeconds = 1.2f;

    [Header("4A. Chống lặp icon khi trạng thái thay đổi nhanh")]

    [Tooltip(
        "Khoảng thời gian không cho hiện lại dấu ? kể từ lần\n" +
        "dấu ? được kích hoạt thành công gần nhất.\n" +
        "Đơn vị: giây. Giá trị thử: 3.\n" +
        "Ví dụ: vừa hiện ? rồi đổi trạng thái liên tục\n" +
        "thì trong 3 giây tiếp theo không kích hoạt lại ?.\n" +
        "0: tắt cooldown dấu ?.\n" +
        "Không ảnh hưởng cooldown dấu ! hoặc hoạt động AI."
    )]
    [SerializeField] private float suspiciousRetriggerCooldown = 3f;

    [Tooltip(
        "Khoảng thời gian không cho hiện lại dấu ! kể từ lần\n" +
        "dấu ! được kích hoạt thành công gần nhất.\n" +
        "Đơn vị: giây. Giá trị thử: 5.\n" +
        "Ví dụ: thấy Player, mất dấu, thấy lại sau 1 giây\n" +
        "thì không hiện lại ! nếu vẫn trong cooldown.\n" +
        "0: tắt cooldown dấu !.\n" +
        "Không làm chậm tầm nhìn, truy đuổi hay cảnh báo AI."
    )]
    [SerializeField] private float alertedRetriggerCooldown = 5f;

    [Tooltip(
        "Khoảng thời gian không cho dấu ? thay thế dấu !\n" +
        "ngay sau khi Zimbo vừa phát hiện Player.\n" +
        "Đơn vị: giây. Giá trị thử: 2.5.\n" +
        "Giúp tránh nhấp nháy ! rồi ? khi Player chỉ khuất\n" +
        "tầm nhìn trong một khoảng rất ngắn.\n" +
        "0: cho phép chuyển sang ? ngay nếu đủ điều kiện.\n" +
        "Không thay đổi trạng thái Searching của AI."
    )]
    [SerializeField] private float suppressQuestionAfterAlertSeconds = 2.5f;

    [Header("5. Hiệu ứng xuất hiện / biến mất")]

    [Tooltip(
        "Thời gian tăng alpha từ 0 lên 1.\n" +
        "Đơn vị: giây. Mặc định: 0.1.\n" +
        "0: hiện ngay.\n" +
        "Tăng để Fade In chậm hơn.\n" +
        "Không kéo dài thời gian giữ icon."
    )]
    [SerializeField] private float fadeInSeconds = 0.1f;

    [Tooltip(
        "Thời gian giảm alpha từ 1 về 0.\n" +
        "Đơn vị: giây. Mặc định: 0.22.\n" +
        "0: ẩn ngay.\n" +
        "Tăng để Fade Out chậm hơn.\n" +
        "Zimbo chết sẽ ẩn icon ngay, không Fade Out."
    )]
    [SerializeField] private float fadeOutSeconds = 0.22f;

    [Tooltip(
        "Tỷ lệ kích thước ban đầu khi icon xuất hiện.\n" +
        "1: không phóng; 1.25: lớn hơn 25%.\n" +
        "Pop Duration quyết định tốc độ trở về kích thước chuẩn.\n" +
        "Không thay đổi scale của Zimbo."
    )]
    [SerializeField] private float popScale = 1.25f;

    [Tooltip(
        "Thời gian thu từ Pop Scale về kích thước bình thường.\n" +
        "Đơn vị: giây. Mặc định: 0.15.\n" +
        "0: bỏ hiệu ứng Pop.\n" +
        "Tăng để hiệu ứng thu nhỏ chậm hơn."
    )]
    [SerializeField] private float popDuration = 0.15f;

    [Tooltip(
        "Biên độ icon nhấp nhô trên trục Y World.\n" +
        "Đơn vị: Unity Unit. Mặc định: 0.04.\n" +
        "0: đứng yên.\n" +
        "Tăng để icon nhấp nhô rõ hơn.\n" +
        "Biên độ giảm dần khi icon Fade Out."
    )]
    [SerializeField] private float bobAmplitude = 0.04f;

    [Tooltip(
        "Tần số nhấp nhô icon.\n" +
        "Đơn vị: chu kỳ/giây. Mặc định: 2.\n" +
        "0: không nhấp nhô.\n" +
        "Tăng để icon dao động nhanh hơn.\n" +
        "Chỉ có tác dụng khi Bob Amplitude > 0."
    )]
    [SerializeField] private float bobFrequency = 2f;

    private Transform iconTransform;
    private Vector3 baseLocalScale;
    private Quaternion baseWorldRotation;

    private IconState observedState = IconState.Hidden;
    private IconState currentState = IconState.Hidden;
    private Color currentColor = Color.white;

    private float currentAlpha;
    private float changedAt;
    private float visibleUntil;
    private float heardAlertUntil;

    // Cooldown độc lập của mỗi biểu tượng.
    // Không đặt lại khi HideNow vì Movement có thể
    // tạm bị tắt khi đang phát animation tấn công.
    private float nextSuspiciousAllowedAt = float.NegativeInfinity;
    private float nextAlertedAllowedAt = float.NegativeInfinity;
    private float lastAlertStartedAt = float.NegativeInfinity;

    private bool warnedMissingRenderer;

    // INT-DF-12: Client không chạy AI, đọc trạng thái icon do Server đồng bộ.
    private ZimboOnlineEnemyBridge netBridge;

    private bool UseNetworkState =>
        netBridge && netBridge.IsSpawned && !netBridge.IsServer;

    /// <summary>Server đọc trạng thái icon hiện tại để đồng bộ (0 ẩn, 1 ?, 2 !).</summary>
    public byte ServerAwarenessState => (byte)GetDesiredState();

    private void Awake()
    {
        netBridge = GetComponentInParent<ZimboOnlineEnemyBridge>();

        if (!movement)
            movement = GetComponent<ZimboEnemyMovement>();

        if (!health)
            health = GetComponent<ZimboEnemyHealth>();

        if (!gameplayCamera)
            gameplayCamera = Camera.main;

        // Chỉ tìm SpriteRenderer của icon,
        // không lấy nhầm renderer trên Visual.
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

        // Khi object được kích hoạt lại từ trạng thái tắt
        // hoàn toàn, bắt đầu một phiên hiển thị mới.
        nextSuspiciousAllowedAt = float.NegativeInfinity;
        nextAlertedAllowedAt = float.NegativeInfinity;
        lastAlertStartedAt = float.NegativeInfinity;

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
        // Chỉ xử lý thông báo do chính Zimbo trực tiếp phát.
        // Không coi cảnh báo nhận từ đồng loại là phát hiện !.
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
        if (UseNetworkState)
        {
            return netBridge.IsDeadSynced
                ? IconState.Hidden
                : (IconState)netBridge.SyncedAwareness;
        }

        if (!movement || !movement.isActiveAndEnabled ||
            (health && health.IsDead))
        {
            return IconState.Hidden;
        }

        if (movement.CurrentMode ==
                ZimboEnemyMovement.AwarenessMode.Chasing &&
            movement.CanSeePlayer)
        {
            return IconState.Alerted;
        }

        if (alertIconOnHeardPlayer &&
            Time.time < heardAlertUntil)
        {
            return IconState.Alerted;
        }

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
    /// Kiểm tra cooldown TRƯỚC khi phát hiệu ứng mới.
    /// Chỉ lần phát thành công mới đặt cooldown tiếp theo.
    /// </summary>
    private void StartTimedIcon(IconState newState)
    {
        float now = Time.time;

        bool isAlerted = newState == IconState.Alerted;

        float duration = isAlerted
            ? (movement && !movement.CanSeePlayer &&
               alertIconOnHeardPlayer &&
               now < heardAlertUntil
                ? directAlertFlashSeconds
                : alertedDisplaySeconds)
            : suspiciousDisplaySeconds;

        if (duration <= 0f)
        {
            visibleUntil = now;
            return;
        }

        Sprite sprite = isAlerted
            ? alertedSprite
            : suspiciousSprite;

        if (!sprite)
        {
            visibleUntil = now;
            return;
        }

        if (isAlerted)
        {
            if (now < nextAlertedAllowedAt)
            {
                visibleUntil = now;
                return;
            }

            nextAlertedAllowedAt =
                now + Mathf.Max(0f, alertedRetriggerCooldown);

            lastAlertStartedAt = now;
        }
        else
        {
            // Không biến mất tầm nhìn vài frame thành
            // một lần hiện dấu hỏi mới ngay sau dấu !.
            if (now < nextSuspiciousAllowedAt ||
                now < lastAlertStartedAt +
                    Mathf.Max(0f, suppressQuestionAfterAlertSeconds))
            {
                visibleUntil = now;
                return;
            }

            nextSuspiciousAllowedAt =
                now + Mathf.Max(0f, suspiciousRetriggerCooldown);
        }

        currentState = newState;
        iconRenderer.sprite = sprite;

        currentColor = isAlerted
            ? alertedColor
            : suspiciousColor;

        changedAt = now;
        visibleUntil = now + duration;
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
                    "cho FX_ZimboAwareness.",
                    this
                );
            }

            return;
        }

        if ((UseNetworkState
                ? netBridge.IsDeadSynced
                : (health && health.IsDead)) ||
            (!UseNetworkState &&
             (!movement || !movement.isActiveAndEnabled)))
        {
            HideNow();
            return;
        }

        IconState observedNow = GetDesiredState();

        // Chỉ phát thử khi trạng thái thực sự đổi.
        // Nếu bị cooldown từ chối thì không phát lại
        // mỗi frame cho đến khi một chuyển trạng thái mới xảy ra.
        if (observedNow != observedState)
        {
            observedState = observedNow;

            if (observedNow == IconState.Hidden)
            {
                visibleUntil = Time.time;
            }
            else
            {
                StartTimedIcon(observedNow);
            }
        }

        bool inDisplayPeriod = Time.time < visibleUntil;
        float alphaGoal = inDisplayPeriod ? 1f : 0f;

        float fadeTime = alphaGoal > currentAlpha
            ? Mathf.Max(0f, fadeInSeconds)
            : Mathf.Max(0f, fadeOutSeconds);

        currentAlpha = fadeTime <= 0f
            ? alphaGoal
            : Mathf.MoveTowards(
                currentAlpha,
                alphaGoal,
                Time.deltaTime / fadeTime
            );

        if (currentAlpha <= 0.001f && !inDisplayPeriod)
        {
            iconRenderer.enabled = false;
            return;
        }

        if (!iconRenderer.sprite)
        {
            iconRenderer.enabled = false;
            return;
        }

        iconRenderer.enabled = true;
        iconRenderer.sortingOrder = 0;

        iconRenderer.color = new Color(
            currentColor.r,
            currentColor.g,
            currentColor.b,
            currentColor.a * currentAlpha
        );

        // Zimbo ngoài màn hình: bỏ cập nhật vị trí/xoay icon (chỉ hình
        // ảnh). Dựa vào Sprite thân Zimbo vì icon tự đặt vị trí, nếu dựa
        // vào chính icon thì icon đứng yên ngoài màn hình sẽ không bao
        // giờ hiện lại.
        if (BodyOffscreen())
            return;

        float pop = 1f;

        if (inDisplayPeriod && popDuration > 0f)
        {
            float t = Mathf.Clamp01(
                (Time.time - changedAt) /
                Mathf.Max(0.0001f, popDuration)
            );

            t = t * t * (3f - 2f * t);

            pop = Mathf.Lerp(
                Mathf.Max(0.01f, popScale),
                1f,
                t
            );
        }

        float bob = Mathf.Sin(
            Time.time *
            Mathf.Max(0f, bobFrequency) *
            Mathf.PI * 2f
        ) * Mathf.Max(0f, bobAmplitude) * currentAlpha;

        iconTransform.position =
            transform.TransformPoint(overheadOffset) +
            Vector3.up * bob;

        iconTransform.localScale =
            baseLocalScale *
            Mathf.Max(0.001f, sizeMultiplier) *
            pop;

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

    private SpriteRenderer bodyRenderer;
    private bool bodyRendererSearched;

    // Đọc SystemInfo lúc dùng (main thread), không trong static initializer.
    private static int graphicsDeviceState = -1;

    private static bool HasGraphicsDevice
    {
        get
        {
            if (graphicsDeviceState < 0)
            {
                graphicsDeviceState =
                    SystemInfo.graphicsDeviceType !=
                    UnityEngine.Rendering.GraphicsDeviceType.Null ? 1 : 0;
            }

            return graphicsDeviceState == 1;
        }
    }

    private bool BodyOffscreen()
    {
        if (!HasGraphicsDevice || !Application.isPlaying)
            return false;

        if (!bodyRendererSearched)
        {
            bodyRendererSearched = true;
            ZimboEnemyVisual visual = GetComponentInParent<ZimboEnemyVisual>();
            if (!visual)
                visual = GetComponentInChildren<ZimboEnemyVisual>(true);
            bodyRenderer = visual ? visual.MainSpriteRenderer : null;
        }

        return bodyRenderer &&
               bodyRenderer.enabled &&
               bodyRenderer.gameObject.activeInHierarchy &&
               !bodyRenderer.isVisible;
    }

    /// <summary>
    /// Ẩn icon ngay khi Zimbo chết hoặc Movement ngừng hoạt động.
    /// Không xóa cooldown để tránh spam khi AI được bật lại.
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
        suspiciousDisplaySeconds =
            Mathf.Max(0f, suspiciousDisplaySeconds);

        alertedDisplaySeconds =
            Mathf.Max(0f, alertedDisplaySeconds);

        directAlertFlashSeconds =
            Mathf.Max(0f, directAlertFlashSeconds);

        suspiciousRetriggerCooldown =
            Mathf.Max(0f, suspiciousRetriggerCooldown);

        alertedRetriggerCooldown =
            Mathf.Max(0f, alertedRetriggerCooldown);

        suppressQuestionAfterAlertSeconds =
            Mathf.Max(0f, suppressQuestionAfterAlertSeconds);
    }
}
