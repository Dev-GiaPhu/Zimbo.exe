using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

/// <summary>
/// Hiệu ứng ngày-đêm, thời tiết và Blood Moon phía Client.
///
/// - Ánh sáng mặt trời + ánh sáng môi trường đổi theo giờ World
///   (bình minh cam, đêm xanh tối, Blood Moon đỏ máu).
/// - Thời tiết đổi mỗi 6 giờ World, tính TẤT ĐỊNH từ đồng hồ World
///   nên mọi máy giống nhau mà không cần gửi thêm dữ liệu mạng:
///   Quang đãng, Nhiều mây, Mưa, Bão (sấm chớp), Sương mù.
/// - Mưa và Blood Moon thay đổi chính môi trường qua ZimboRainEnvironment (giọt mưa chạm đất,
///   gợn sóng, vũng nước phản chiếu) và ZimboBloodMoonEnvironment (ánh trăng đỏ, sương máu),
///   hai component tự gắn vào đèn này khi Play.
/// - Chỉ thay đổi hình ảnh, không đổi gameplay.
/// Dedicated Server không chạy hiệu ứng.
/// </summary>
[DisallowMultipleComponent]
public sealed class ZimboDayNightWeather : MonoBehaviour
{
    public enum Weather
    {
        Clear,
        Cloudy,
        Rain,
        Storm,
        Fog
    }

    public static ZimboDayNightWeather Instance { get; private set; }

    private static bool applicationQuitting;

    // Enter Play Mode tắt Domain Reload: biến static giữ giá trị "đang thoát" từ lần Play trước,
    // khiến hệ thống không tự tạo lại (mất XP, công trình, lưu). Reset mỗi lần Play.
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetQuitFlag() { applicationQuitting = false; DebugWeatherOverride = -1; DebugBloodMoonOverride = -1; }

    /// <summary>Editor (World Manager): ép thời tiết để test. -1 = tự nhiên theo giờ World.</summary>
    public static int DebugWeatherOverride = -1;

    /// <summary>Editor (World Manager): ép Blood Moon để test. -1 = theo lịch World, 0 = tắt, 1 = bật.</summary>
    public static int DebugBloodMoonOverride = -1;

    [Header("1. Ánh sáng mặt trời theo giờ World")]

    [Tooltip("Gradient màu của Directional Light theo giờ World. Trục ngang 0 là 00:00, 0.25 là 06:00, 0.5 là 12:00, 0.75 là 18:00 và 1 là 24:00. Kéo các mốc màu để chỉnh bình minh, ban ngày và hoàng hôn.")]
    [SerializeField]
    private Gradient sunColor = DefaultSunGradient();

    [Tooltip("Hệ số nhân cường độ Directional Light theo giờ World. Trục X dùng cùng mốc 0..1 của Gradient; trục Y là hệ số nhân với Intensity gốc trên Light. Ví dụ 0.5 giữa trưa giữ nguyên cường độ gốc, 0.2 ban đêm chỉ còn 20%.")]
    [SerializeField]
    private AnimationCurve sunIntensity = new AnimationCurve(
        new Keyframe(0f, 0.18f), new Keyframe(0.2f, 0.2f), new Keyframe(0.27f, 0.85f),
        new Keyframe(0.5f, 1f), new Keyframe(0.77f, 0.85f), new Keyframe(0.83f, 0.22f), new Keyframe(1f, 0.18f));

    [Tooltip("Màu pha vào ánh sáng khi có Blood Moon. Màu này chỉ ảnh hưởng về đêm; tăng đỏ để đêm Blood Moon đỏ hơn.")]
    [SerializeField]
    private Color bloodMoonColor = new Color(1f, 0.28f, 0.22f);

    [Tooltip("Hệ số cường độ Directional Light trong đêm Blood Moon, nhân với Intensity gốc của Light. Tăng để đêm Blood Moon sáng hơn; 0 tắt ánh sáng mặt trời trong đoạn đó.")]
    [Range(0f, 1f)]
    [SerializeField]
    private float bloodMoonIntensity = 0.42f;

    [Tooltip("Giờ bắt đầu pha Blood Moon, tính theo hệ số cường độ đường cong nắng. Giá trị nhỏ hơn khiến màu đỏ xuất hiện sớm hơn vào buổi tối.")]
    [Range(0f, 1f)]
    [SerializeField]
    private float bloodMoonNightStart = 0.3f;

    [Tooltip("Ngưỡng cường độ đường cong nắng để Blood Moon đạt đầy đủ hiệu ứng ban đêm. Phải lớn hơn ngưỡng bắt đầu.")]
    [Range(0f, 1f)]
    [SerializeField]
    private float bloodMoonNightEnd = 0.6f;

    [Tooltip("Mức pha màu Blood Moon tối thiểu trong đêm, kể cả khi cường độ nắng không ở mức thấp nhất.")]
    [Range(0f, 1f)]
    [SerializeField]
    private float bloodMoonMinimumBlend = 0.6f;

    [Tooltip("Tốc độ chuyển vào hoặc ra khỏi hiệu ứng Blood Moon mỗi giây thực. Số lớn chuyển nhanh hơn.")]
    [Min(0f)]
    [SerializeField]
    private float bloodMoonTransitionSpeed = 0.5f;

    [Tooltip("Màu ánh sáng môi trường (ambient: mặt đất, mặt tối của vật, nhân vật) trong đêm Blood Moon. Đây là ánh sáng thật của Scene chứ không phải lớp màu phủ màn hình.")]
    [SerializeField]
    private Color bloodMoonAmbient = new Color(0.95f, 0.22f, 0.2f);

    [Tooltip("Mức ambient bị nhuộm theo màu Blood Moon (0..1). 0 giữ ambient thường; 1 toàn bộ ambient chuyển sang màu đỏ ở trên.")]
    [Range(0f, 1f)]
    [SerializeField]
    private float bloodMoonAmbientStrength = 0.85f;

    [Tooltip("Độ sáng ambient tối thiểu trong đêm Blood Moon, theo hệ số nhân. Cao hơn đêm thường để thấy rõ cảnh bị nhuộm đỏ.")]
    [Range(0f, 2f)]
    [SerializeField]
    private float bloodMoonAmbientBrightness = 0.75f;

    [Tooltip("Màu sương mù đỏ mỏng phủ không gian trong đêm Blood Moon (vật ở xa chìm dần vào màu đỏ sẫm).")]
    [SerializeField]
    private Color bloodMoonFogColor = new Color(0.32f, 0.03f, 0.04f);

    [Tooltip("Mật độ sương mù đỏ (Exponential) khi Blood Moon đầy đủ. 0 tắt sương đỏ; số lớn làm cảnh xa đỏ đặc hơn.")]
    [Min(0f)]
    [SerializeField]
    private float bloodMoonFogDensity = 0.018f;

    [Header("2. Mây và ánh sáng môi trường")]

    [Tooltip("Mức tối đa mây làm giảm cường độ nắng. 0 không giảm; 1 có thể giảm toàn bộ cường độ khi trời nhiều mây.")]
    [Range(0f, 1f)]
    [SerializeField]
    private float cloudSunDimming = 0.35f;

    [Tooltip("Màu xám xanh phủ lên nắng khi nhiều mây hoặc mưa. Dùng màu trung tính để thay đổi nhẹ, hoặc màu lạnh để trời âm u xanh hơn.")]
    [SerializeField]
    private Color cloudTint = new Color(0.7f, 0.74f, 0.8f);

    [Tooltip("Mức pha màu mây vào màu Directional Light. 0 giữ nguyên màu nắng; 1 áp dụng toàn bộ màu Mây.")]
    [Range(0f, 1f)]
    [SerializeField]
    private float cloudTintStrength = 0.4f;

    [Tooltip("Độ sáng ambient thấp nhất ban đêm, theo hệ số nhân. Tăng giá trị này để cảnh đêm không quá tối; ambient được lấy từ Lighting Settings rồi nhân với hệ số này.")]
    [Range(0f, 1f)]
    [SerializeField]
    private float ambientMinimum = 0.35f;

    [Tooltip("Độ sáng ambient cao nhất ban ngày, theo hệ số nhân với màu ambient trong Lighting Settings.")]
    [Range(0f, 2f)]
    [SerializeField]
    private float ambientMaximum = 1f;

    [Tooltip("Mức màu nắng nhuộm lên ánh sáng môi trường. 0 giữ màu ambient của Lighting Settings; 1 khiến ambient bám sát màu Directional Light.")]
    [Range(0f, 1f)]
    [SerializeField]
    private float ambientSunColorInfluence = 0.55f;

    [Header("3. Quy luật thời tiết")]

    [Tooltip("Tỉ lệ chọn thời tiết theo thứ tự: [0] Quang đãng, [1] Nhiều mây, [2] Mưa, [3] Bão, [4] Sương mù. Đây là trọng số tương đối, không phải phần trăm; ví dụ 55/20/14/5/6 là tổng 100. Đặt tất cả bằng 0 để luôn dùng Quang đãng.")]
    [SerializeField]
    private int[] weatherWeights = { 55, 20, 14, 5, 6 };

    [Tooltip("Số giờ trong đồng hồ World giữa các lần chọn thời tiết. Cùng một khoảng thời gian và seed sẽ cho cùng kết quả trên các máy mạng.")]
    [Range(1, 24)]
    [SerializeField]
    private int hoursPerWeather = 6;

    [Tooltip("Thời gian thực để mưa, mây và sương chuyển dần đến mức mới. Số nhỏ đổi nhanh; số lớn chuyển mượt và chậm hơn.")]
    [Min(0.5f)]
    [SerializeField]
    private float transitionSeconds = 8f;

    [Tooltip("Mức hạt mưa khi thời tiết là Mưa, theo tỉ lệ 0..1 của số hạt tối đa.")]
    [Range(0f, 1f)]
    [SerializeField]
    private float rainWeatherIntensity = 0.55f;

    [Tooltip("Mức hạt mưa khi thời tiết là Bão, theo tỉ lệ 0..1 của số hạt tối đa.")]
    [Range(0f, 1f)]
    [SerializeField]
    private float stormRainIntensity = 1f;

    [Tooltip("Mức mây khi trời Nhiều mây, từ 0 không có mây đến 1 mây dày.")]
    [Range(0f, 1f)]
    [SerializeField]
    private float cloudyWeatherIntensity = 0.5f;

    [Tooltip("Mức mây đi kèm Mưa hoặc Bão, từ 0 đến 1.")]
    [Range(0f, 1f)]
    [SerializeField]
    private float rainyWeatherCloudIntensity = 0.8f;

    [Tooltip("Mức mây đi kèm Sương mù, từ 0 đến 1.")]
    [Range(0f, 1f)]
    [SerializeField]
    private float fogWeatherCloudIntensity = 0.4f;

    [Tooltip("Mức sương mù đi kèm Mưa, từ 0 đến 1.")]
    [Range(0f, 1f)]
    [SerializeField]
    private float rainWeatherFogIntensity = 0.2f;

    [Tooltip("Mức sương mù đi kèm Bão, từ 0 đến 1.")]
    [Range(0f, 1f)]
    [SerializeField]
    private float stormWeatherFogIntensity = 0.35f;

    [Tooltip("Mức sương mù tối đa khi kiểu thời tiết là Sương mù, từ 0 đến 1.")]
    [Range(0f, 1f)]
    [SerializeField]
    private float fogWeatherIntensity = 1f;

    [Header("4. Sương mù")]

    [Tooltip("Mật độ sương mù tối đa khi thời tiết là Sương mù. Dùng Fog Mode Exponential; số lớn làm giảm tầm nhìn nhanh hơn.")]
    [Min(0f)]
    [SerializeField]
    private float fogDensity = 0.045f;

    [Tooltip("Màu nền của sương mù trước khi pha với màu ánh sáng theo giờ.")]
    [SerializeField]
    private Color fogBaseColor = new Color(0.55f, 0.58f, 0.62f);

    [Tooltip("Mức màu Directional Light pha vào màu sương. 0 chỉ dùng Màu sương; 1 dùng hoàn toàn màu ánh sáng hiện tại.")]
    [Range(0f, 1f)]
    [SerializeField]
    private float fogSunColorInfluence = 0.4f;

    [Tooltip("Hệ số làm tối màu Directional Light trước khi pha vào sương. Giá trị thấp giữ sương tối; giá trị cao khiến sương sáng hơn.")]
    [Range(0f, 2f)]
    [SerializeField]
    private float fogSunColorMultiplier = 0.5f;

    [Header("5. Sấm chớp")]

    [Tooltip("Mức mưa tối thiểu (0..1) để có thể tạo sấm chớp. Đặt 1 để chỉ Bão mới có chớp.")]
    [Range(0f, 1f)]
    [SerializeField]
    private float lightningRainThreshold = 0.85f;

    [Tooltip("Màu ánh sáng của tia chớp.")]
    [SerializeField]
    private Color lightningColor = new Color(0.85f, 0.9f, 1f);

    [Tooltip("Tốc độ tắt dần của ánh chớp mỗi giây thực. Số lớn làm chớp ngắn hơn.")]
    [Min(0f)]
    [SerializeField]
    private float lightningFadeSpeed = 6f;

    [Tooltip("Khoảng nghỉ ngắn nhất giữa hai lần chớp, tính bằng giây thực.")]
    [Min(0f)]
    [SerializeField]
    private float lightningIntervalMinimum = 5f;

    [Tooltip("Khoảng nghỉ dài nhất giữa hai lần chớp, tính bằng giây thực.")]
    [Min(0f)]
    [SerializeField]
    private float lightningIntervalMaximum = 16f;

    [Tooltip("Mức cộng thêm vào cường độ Light khi chớp. 0 chỉ đổi màu, số lớn tạo chớp sáng mạnh hơn.")]
    [Min(0f)]
    [SerializeField]
    private float lightningIntensityBoost = 2.5f;

    [Tooltip("Cường độ rung camera mỗi lần sét đánh.")]
    [Min(0f)]
    [SerializeField]
    private float lightningCameraShake = 0.12f;

    [Tooltip("Âm lượng tiếng sấm mỗi lần chớp, từ 0 đến 1.")]
    [Range(0f, 1f)]
    [SerializeField]
    private float thunderVolume = 0.8f;

    [Header("6. Bóng mây và nắng (ánh sáng thật)")]

    [Tooltip("Bật bóng mây trôi trên mặt đất. Dùng Light Cookie của chính Directional Light này (ánh sáng thật của Scene, không phải lớp phủ màn hình): chỗ có mây thì nắng/trăng bị che tối, chỗ hở thì sáng.")]
    [SerializeField]
    private bool cloudShadows = true;

    [Tooltip("Độ che phủ của mây khi trời Quang đãng (0..1). Vẫn để vài đám mây nhỏ trôi qua cho tự nhiên; 0 = trời quang hoàn toàn không có bóng mây.")]
    [Range(0f, 1f)]
    [SerializeField]
    private float clearSkyCloudCoverage = 0.12f;

    [Tooltip("Độ che phủ khi mây dày nhất (mức mây = 1). Mức mây của từng kiểu thời tiết chỉnh ở mục 3 (Nhiều mây 0.5, Mưa/Bão 0.8...).")]
    [Range(0f, 1f)]
    [SerializeField]
    private float overcastCloudCoverage = 0.92f;

    [Tooltip("Độ tối của bóng mây (0..1). 0 = không thấy bóng; 0.6 = chỗ có mây chỉ còn 40% nắng.")]
    [Range(0f, 1f)]
    [SerializeField]
    private float cloudShadowStrength = 0.6f;

    [Tooltip("Độ mềm mép bóng mây (0..0.5). Nhỏ = mép rõ; lớn = mép nhoè.")]
    [Range(0.01f, 0.5f)]
    [SerializeField]
    private float cloudShadowSoftness = 0.12f;

    [Tooltip("Kích thước một ô texture bóng mây trên mặt đất (m). Lớn = đám mây to hơn.")]
    [Min(5f)]
    [SerializeField]
    private float cloudShadowWorldSize = 70f;

    [Tooltip("Tốc độ trôi của bóng mây (m/s) theo trục X/Z của World.")]
    [SerializeField]
    private Vector2 cloudShadowSpeed = new Vector2(1.4f, 0.6f);

    [Tooltip("Hệ số nhân cường độ nắng khi trời quang (không mây) vào ban ngày. >1 làm trời nắng sáng, rực và tương phản hơn; mây sẽ kéo dần về 1.")]
    [Range(1f, 2f)]
    [SerializeField]
    private float clearSkySunBoost = 1.25f;

    [Tooltip("Màu nắng pha thêm khi trời quang ban ngày (nắng hơi ấm, chân thật hơn).")]
    [SerializeField]
    private Color clearSkySunTint = new Color(1f, 0.95f, 0.85f);

    [Tooltip("Mức pha màu nắng quang (0..1).")]
    [Range(0f, 1f)]
    [SerializeField]
    private float clearSkySunTintStrength = 0.3f;

    [Tooltip("Hệ số nhân ánh sáng môi trường (ambient) khi trời quang ban ngày. >1 làm mặt tối của vật sáng hơn (trời quang có nhiều ánh sáng phản xạ từ bầu trời).")]
    [Range(1f, 2f)]
    [SerializeField]
    private float clearSkyAmbientBoost = 1.12f;

    [Tooltip("Hệ số ambient khi trời u ám (mây dày). <1 làm cảnh xám, phẳng hơn như ngày âm u thật.")]
    [Range(0.3f, 1f)]
    [SerializeField]
    private float overcastAmbient = 0.85f;

    [Header("7. Môi trường mưa / Blood Moon")]

    [Tooltip("Bật mưa thật trong môi trường: giọt mưa rơi chạm đất, tia nước, gợn sóng, vũng nước có phản chiếu. Thông số chi tiết nằm ở component ZimboRainEnvironment (tự thêm vào đèn này khi Play; có thể Add Component sẵn để chỉnh trước).")]
    [SerializeField]
    private bool rainEnvironment = true;

    [Tooltip("Bật Blood Moon thay đổi môi trường: ánh trăng đỏ chiếu xiên, sương máu sát đất, tro tàn đỏ. Thông số chi tiết ở component ZimboBloodMoonEnvironment (tự thêm khi Play).")]
    [SerializeField]
    private bool bloodMoonEnvironment = true;

    [Tooltip("Directional Light mà chu kỳ ngày đêm điều khiển. Component này nên nằm cùng GameObject với Light để chỉnh tất cả thông số ngay trong Inspector của đèn.")]
    [SerializeField]
    private Light sun;
    private Color baseSunColor;
    private float baseSunIntensity;
    private Color baseAmbient;
    private Color baseAmbientSky;
    private Color baseAmbientEquator;
    private Color baseAmbientGround;
    private bool baseFog;
    private Color baseFogColor;
    private FogMode baseFogMode;
    private float baseFogDensity;
    private bool captured;
    private Texture baseSunCookie;
    private Vector2 baseCookieSize;
    private Vector2 baseCookieOffset;
    private UniversalAdditionalLightData sunData;
    private Texture2D cloudCookie;
    private float[] cloudNoise;
    private float cookieCoverage = -1f;
    private Vector2 cookieScroll;
    private const int CloudCookieSize = 128;

    private float rainLevel;
    private float cloudLevel;
    private float fogLevel;
    private float bloodLevel;
    private float lightningFlash;
    private float nextLightning;
    private float nightLevel;
    private Color lightTint = Color.white;
    private ZimboRainEnvironment rainEnv;
    private ZimboBloodMoonEnvironment bloodEnv;

    public Weather CurrentWeather { get; private set; }

    /// <summary>Cường độ mưa hiện tại 0..1 (đã chuyển mượt). Dùng cho ZimboRainEnvironment.</summary>
    public float RainLevel => rainLevel;

    /// <summary>Độ phủ mây hiện tại 0..1.</summary>
    public float CloudLevel => cloudLevel;

    /// <summary>Mức Blood Moon hiện tại 0..1 (đã chuyển mượt).</summary>
    public float BloodLevel => bloodLevel;

    /// <summary>Mức "đêm" 0 (giữa trưa) .. 1 (đêm hẳn), tính từ đường cong nắng.</summary>
    public float NightLevel => nightLevel;

    /// <summary>
    /// Màu ánh sáng chung của môi trường lúc này (màu nắng/trăng sau Blood Moon, mây, chớp, nhân độ sáng),
    /// để hạt mưa, gợn sóng, nước vũng... bị chiếu sáng giống Scene (đêm tối, Blood Moon đỏ).
    /// </summary>
    public Color LightTint => lightTint;

    public static ZimboDayNightWeather EnsureInstance()
    {
#if UNITY_SERVER
        return null;
#else
        if (Instance)
            return Instance;

        if (!Application.isPlaying || applicationQuitting)
            return null;

        // The weather controller is authored on the scene's Directional Light.
        // Never create a hidden runtime GameObject: a missing setup simply disables visuals.
        Instance = FindFirstObjectByType<ZimboDayNightWeather>(FindObjectsInactive.Include);
        return Instance;
#endif
    }

    private static Gradient DefaultSunGradient()
    {
        Gradient gradient = new Gradient();
        gradient.SetKeys(
            new[]
            {
                new GradientColorKey(new Color(0.35f, 0.42f, 0.75f), 0f),
                new GradientColorKey(new Color(0.4f, 0.45f, 0.8f), 0.2f),
                new GradientColorKey(new Color(1f, 0.62f, 0.38f), 0.25f),
                new GradientColorKey(new Color(1f, 0.97f, 0.9f), 0.35f),
                new GradientColorKey(new Color(1f, 0.97f, 0.9f), 0.7f),
                new GradientColorKey(new Color(1f, 0.55f, 0.32f), 0.8f),
                new GradientColorKey(new Color(0.35f, 0.42f, 0.75f), 0.86f)
            },
            new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(1f, 1f) });
        return gradient;
    }

    private void Awake()
    {
        if (Instance && Instance != this)
        {
            Destroy(this);
            return;
        }

        Instance = this;
        if (!sun)
            sun = GetComponent<Light>();

        if (sun && sun.type != LightType.Directional)
            sun = null;

        if (!sun)
        {
            foreach (Light candidate in GetComponents<Light>())
            {
                if (candidate && candidate.type == LightType.Directional)
                {
                    sun = candidate;
                    break;
                }
            }
        }
    }

    private void OnApplicationQuit()
    {
        applicationQuitting = true;
    }

    private void OnDestroy()
    {
        if (Instance != this)
            return;

        Instance = null;
        Restore();

        if (cloudCookie)
            Destroy(cloudCookie);
    }

    private void Capture()
    {
        if (captured)
            return;

        if (!sun)
            sun = GetComponent<Light>();

        if (!sun)
            sun = RenderSettings.sun;

        if (sun && sun.type != LightType.Directional)
            sun = null;

        if (!sun)
        {
            foreach (Light light in FindObjectsByType<Light>(FindObjectsSortMode.None))
            {
                if (light.type == LightType.Directional)
                {
                    sun = light;
                    break;
                }
            }
        }

        if (sun)
        {
            baseSunColor = sun.color;
            baseSunIntensity = sun.intensity;
            baseSunCookie = sun.cookie;
            if (sun.TryGetComponent(out sunData))
            {
                baseCookieSize = sunData.lightCookieSize;
                baseCookieOffset = sunData.lightCookieOffset;
            }
        }

        baseAmbient = RenderSettings.ambientLight;
        baseAmbientSky = RenderSettings.ambientSkyColor;
        baseAmbientEquator = RenderSettings.ambientEquatorColor;
        baseAmbientGround = RenderSettings.ambientGroundColor;
        baseFog = RenderSettings.fog;
        baseFogColor = RenderSettings.fogColor;
        baseFogMode = RenderSettings.fogMode;
        baseFogDensity = RenderSettings.fogDensity;
        captured = true;
    }

    private void Restore()
    {
        if (!captured)
            return;

        if (sun)
        {
            sun.color = baseSunColor;
            sun.intensity = baseSunIntensity;
            sun.cookie = baseSunCookie;
            if (sunData)
            {
                sunData.lightCookieSize = baseCookieSize;
                sunData.lightCookieOffset = baseCookieOffset;
            }
        }

        RenderSettings.ambientLight = baseAmbient;
        RenderSettings.ambientSkyColor = baseAmbientSky;
        RenderSettings.ambientEquatorColor = baseAmbientEquator;
        RenderSettings.ambientGroundColor = baseAmbientGround;
        RenderSettings.fog = baseFog;
        RenderSettings.fogColor = baseFogColor;
        RenderSettings.fogMode = baseFogMode;
        RenderSettings.fogDensity = baseFogDensity;
    }

    private void Update()
    {
        ZimboOnlineWorldTime clock = ZimboOnlineWorldTime.Instance;

        if (!clock || !clock.IsReady)
            return;

        Capture();

        float dt = Time.deltaTime;
        float hour01 = (clock.Hour + clock.Minute / 60f) / 24f;

        CurrentWeather = PickWeather(clock.TotalWorldSeconds, clock.BloodMoonDay);

        float targetRain = CurrentWeather == Weather.Storm
            ? stormRainIntensity
            : CurrentWeather == Weather.Rain ? rainWeatherIntensity : 0f;
        float targetCloud = CurrentWeather == Weather.Clear
            ? 0f
            : CurrentWeather == Weather.Fog ? fogWeatherCloudIntensity
            : CurrentWeather == Weather.Cloudy ? cloudyWeatherIntensity
            : rainyWeatherCloudIntensity;
        float targetFog = CurrentWeather == Weather.Fog
            ? fogWeatherIntensity
            : CurrentWeather == Weather.Storm ? stormWeatherFogIntensity
            : CurrentWeather == Weather.Rain ? rainWeatherFogIntensity : 0f;
        float step = dt / Mathf.Max(0.5f, transitionSeconds);

        rainLevel = Mathf.MoveTowards(rainLevel, targetRain, step);
        cloudLevel = Mathf.MoveTowards(cloudLevel, targetCloud, step);
        fogLevel = Mathf.MoveTowards(fogLevel, targetFog, step);
        bool bloodMoonNight = DebugBloodMoonOverride >= 0
            ? DebugBloodMoonOverride == 1
            : clock.IsBloodMoonNight;
        bloodLevel = Mathf.MoveTowards(
            bloodLevel,
            bloodMoonNight ? 1f : 0f,
            dt * bloodMoonTransitionSpeed);

        UpdateLightning(dt);
        ApplyLight(hour01);
        UpdateCloudShadows(dt);
        UpdateEnvironmentComponents();
    }

    /// <summary>Thời tiết có mưa (Mưa hoặc Bão) tại thời điểm World này không.</summary>
    public bool IsWetAt(double worldSeconds, int seed)
    {
        Weather weather = PickWeather(worldSeconds, seed);
        return weather == Weather.Rain || weather == Weather.Storm;
    }

    /// <summary>Số giây World tới khi hết mưa (0 nếu đang không mưa). Giới hạn bởi maxSeconds.</summary>
    public double SecondsUntilDry(double worldSeconds, int seed, double maxSeconds = 3d * 86400d)
    {
        double segment = Mathf.Max(1, hoursPerWeather) * 3600d;
        double t = worldSeconds;

        while (t - worldSeconds < maxSeconds)
        {
            if (!IsWetAt(t, seed))
                return t - worldSeconds;

            t = (System.Math.Floor(t / segment) + 1d) * segment + 1d;
        }

        return 0d;
    }

    private Weather PickWeather(double worldSeconds, int seed)
    {
        if (DebugWeatherOverride >= 0 && DebugWeatherOverride <= 4)
            return (Weather)DebugWeatherOverride;

        long segment = (long)(worldSeconds / (Mathf.Max(1, hoursPerWeather) * 3600d));
        int hash = (int)(segment * 73856093L) ^ (seed * 19349663) ^ 0x2F6E2B1;
        hash = (hash ^ (hash >> 13)) * 1274126177;
        hash ^= hash >> 16;

        int total = 0;

        if (weatherWeights == null || weatherWeights.Length == 0)
            return Weather.Clear;

        foreach (int w in weatherWeights)
            total += Mathf.Max(0, w);

        if (total <= 0)
            return Weather.Clear;

        int roll = Mathf.Abs(hash % total);

        for (int i = 0; i < weatherWeights.Length && i < 5; i++)
        {
            roll -= Mathf.Max(0, weatherWeights[i]);

            if (roll < 0)
                return (Weather)i;
        }

        return Weather.Clear;
    }

    private void UpdateLightning(float dt)
    {
        lightningFlash = Mathf.MoveTowards(lightningFlash, 0f, dt * lightningFadeSpeed);

        if (rainLevel < lightningRainThreshold)
            return;

        if (Time.time >= nextLightning)
        {
            float minInterval = Mathf.Max(0f, lightningIntervalMinimum);
            float maxInterval = Mathf.Max(minInterval, lightningIntervalMaximum);
            nextLightning = Time.time + Random.Range(minInterval, maxInterval);
            lightningFlash = 1f;
            ZimboSfx.PlayUi(ZimboSfx.Kind.Thunder, thunderVolume);
            ZimboCameraShake.Add(lightningCameraShake);
        }
    }

    private void ApplyLight(float hour01)
    {
        float dim = 1f - cloudLevel * cloudSunDimming;
        Color color = sunColor.Evaluate(hour01);
        float intensity = sunIntensity.Evaluate(hour01) * dim;

        // Blood Moon chỉ phủ màu đỏ vào ban đêm.
        float end = Mathf.Max(bloodMoonNightStart, bloodMoonNightEnd);
        float night = 1f - Mathf.InverseLerp(
            bloodMoonNightStart,
            end,
            sunIntensity.Evaluate(hour01));
        nightLevel = Mathf.Clamp01(night);
        float blood = bloodLevel * Mathf.Max(night, bloodMoonMinimumBlend);
        color = Color.Lerp(color, bloodMoonColor, blood);
        intensity = Mathf.Lerp(intensity, bloodMoonIntensity, blood * night);

        // Mây làm ánh sáng xám lại.
        color = Color.Lerp(color, cloudTint, cloudLevel * cloudTintStrength);

        // Trời quang ban ngày: nắng mạnh hơn, hơi ấm; mây kéo dần về bình thường.
        // day = 1 giữa trưa, 0 ban đêm; clear = 1 khi không mây.
        float day = 1f - nightLevel;
        float clear = Mathf.Clamp01(1f - cloudLevel * 2f) * (1f - blood);
        intensity *= Mathf.Lerp(1f, clearSkySunBoost, clear * day);
        color = Color.Lerp(color, clearSkySunTint, clear * day * clearSkySunTintStrength);

        if (lightningFlash > 0f)
        {
            color = Color.Lerp(color, lightningColor, lightningFlash);
            intensity += lightningFlash * lightningIntensityBoost;
        }

        if (sun)
        {
            sun.color = baseSunColor * color;
            sun.intensity = baseSunIntensity * intensity;
        }

        float ambient = Mathf.Lerp(ambientMinimum, ambientMaximum, Mathf.Clamp01(intensity));
        // Quang: ambient sáng hơn (bầu trời phản xạ). U ám: ambient xám, phẳng hơn.
        ambient *= Mathf.Lerp(1f, clearSkyAmbientBoost, clear * day);
        ambient *= Mathf.Lerp(1f, overcastAmbient, Mathf.Clamp01(cloudLevel));
        Color ambientTint = Color.Lerp(Color.white, color, ambientSunColorInfluence) * ambient;

        // Blood Moon nhuộm chính ánh sáng môi trường của Scene (ambient) sang đỏ,
        // để mặt đất, cây, nhà, mặt tối của vật đều đỏ lên thật chứ không chỉ màn hình.
        if (blood > 0.001f)
        {
            Color bloodAmbient = bloodMoonAmbient * Mathf.Max(ambient, bloodMoonAmbientBrightness);
            ambientTint = Color.Lerp(ambientTint, bloodAmbient, blood * bloodMoonAmbientStrength);
        }

        // Màu ánh sáng chung cho hạt mưa / vũng nước (không vượt quá 1 để không phát sáng).
        float tintBrightness = Mathf.Clamp(intensity, 0.3f, 1f);
        lightTint = new Color(
            Mathf.Clamp01(color.r * tintBrightness + ambientTint.r * 0.25f),
            Mathf.Clamp01(color.g * tintBrightness + ambientTint.g * 0.25f),
            Mathf.Clamp01(color.b * tintBrightness + ambientTint.b * 0.25f),
            1f);
        RenderSettings.ambientLight = baseAmbient * ambientTint;
        RenderSettings.ambientSkyColor = baseAmbientSky * ambientTint;
        RenderSettings.ambientEquatorColor = baseAmbientEquator * ambientTint;
        RenderSettings.ambientGroundColor = baseAmbientGround * ambientTint;

        float bloodFog = bloodMoonFogDensity * blood;

        if (fogLevel > 0.01f || bloodFog > 0.0005f)
        {
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Exponential;
            RenderSettings.fogDensity = Mathf.Max(fogDensity * fogLevel, bloodFog);
            Color fogColor = Color.Lerp(
                fogBaseColor,
                color * fogSunColorMultiplier,
                fogSunColorInfluence) * ambient;
            // Sương đỏ sẫm trong đêm Blood Moon (cảnh xa chìm vào màu máu).
            RenderSettings.fogColor = Color.Lerp(fogColor, bloodMoonFogColor, blood);
        }
        else
        {
            RenderSettings.fog = baseFog;
            RenderSettings.fogColor = baseFogColor;
            RenderSettings.fogMode = baseFogMode;
            RenderSettings.fogDensity = baseFogDensity;
        }
    }

    /// <summary>
    /// Bóng mây trôi trên mặt đất bằng Light Cookie của Directional Light (ánh sáng thật):
    /// texture nhiễu lặp 128x128 sinh bằng code, ngưỡng mây theo mức mây hiện tại
    /// (quang: vài đám nhỏ, nhiều mây: một nửa, mưa: gần như phủ kín), trôi theo gió bằng lightCookieOffset.
    /// Shader URP Lit (vật liệu mặt đất, cây, nhà) tự nhận Cookie, không cần sửa vật liệu.
    /// </summary>
    private void UpdateCloudShadows(float dt)
    {
        if (!sun)
            return;

        if (!cloudShadows)
        {
            if (cloudCookie && sun.cookie == cloudCookie)
                sun.cookie = baseSunCookie;
            return;
        }

        if (!sunData && !sun.TryGetComponent(out sunData))
            sunData = sun.gameObject.AddComponent<UniversalAdditionalLightData>();

        float coverage = Mathf.Lerp(clearSkyCloudCoverage, overcastCloudCoverage, Mathf.Clamp01(cloudLevel));
        EnsureCloudCookie(coverage);

        if (sun.cookie != cloudCookie)
            sun.cookie = cloudCookie;

        cookieScroll += cloudShadowSpeed * dt;
        cookieScroll.x = Mathf.Repeat(cookieScroll.x, cloudShadowWorldSize);
        cookieScroll.y = Mathf.Repeat(cookieScroll.y, cloudShadowWorldSize);
        sunData.lightCookieSize = new Vector2(cloudShadowWorldSize, cloudShadowWorldSize);
        sunData.lightCookieOffset = cookieScroll;
    }

    /// <summary>
    /// Tạo/cập nhật texture bóng mây. Nhiễu gốc chỉ tính một lần; khi độ che phủ đổi đáng kể
    /// thì chỉ áp lại ngưỡng (128x128 điểm, rất nhẹ).
    /// Giá trị texture = mức sáng: 1 = nắng đầy đủ, (1 - cloudShadowStrength) = dưới mây.
    /// </summary>
    private void EnsureCloudCookie(float coverage)
    {
        const int n = CloudCookieSize;

        if (!cloudCookie)
        {
            cloudCookie = new Texture2D(n, n, TextureFormat.RGBA32, false, true)
            {
                name = "ZimboCloudShadowCookie",
                wrapMode = TextureWrapMode.Repeat,
                filterMode = FilterMode.Bilinear
            };
            cookieCoverage = -1f;
        }

        if (cloudNoise == null)
            cloudNoise = BuildTileableNoise(n);

        if (Mathf.Abs(coverage - cookieCoverage) < 0.01f)
            return;

        cookieCoverage = coverage;
        float threshold = Mathf.Lerp(0.78f, 0.22f, coverage);
        float soft = cloudShadowSoftness;
        Color32[] pixels = new Color32[n * n];

        for (int i = 0; i < pixels.Length; i++)
        {
            float mask = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(threshold - soft, threshold + soft, cloudNoise[i]));
            byte v = (byte)Mathf.RoundToInt((1f - mask * cloudShadowStrength) * 255f);
            pixels[i] = new Color32(v, v, v, v);
        }

        cloudCookie.SetPixels32(pixels);
        cloudCookie.Apply(false);
    }

    /// <summary>Nhiễu fBm lặp liền mạch (chu kỳ đúng bằng kích thước texture), giá trị 0..1.</summary>
    private static float[] BuildTileableNoise(int n)
    {
        float[] result = new float[n * n];
        System.Random random = new System.Random(1337);
        int[] periods = { 4, 8, 16, 32 };
        float[] weights = { 0.5f, 0.27f, 0.15f, 0.08f };

        for (int o = 0; o < periods.Length; o++)
        {
            int p = periods[o];
            float[] grid = new float[p * p];
            for (int i = 0; i < grid.Length; i++)
                grid[i] = (float)random.NextDouble();

            for (int y = 0; y < n; y++)
            for (int x = 0; x < n; x++)
            {
                float fx = (float)x / n * p;
                float fy = (float)y / n * p;
                int x0 = Mathf.FloorToInt(fx) % p;
                int y0 = Mathf.FloorToInt(fy) % p;
                int x1 = (x0 + 1) % p;
                int y1 = (y0 + 1) % p;
                float tx = fx - Mathf.Floor(fx);
                float ty = fy - Mathf.Floor(fy);
                tx = tx * tx * (3f - 2f * tx);
                ty = ty * ty * (3f - 2f * ty);
                float a = Mathf.Lerp(grid[y0 * p + x0], grid[y0 * p + x1], tx);
                float b = Mathf.Lerp(grid[y1 * p + x0], grid[y1 * p + x1], tx);
                result[y * n + x] += Mathf.Lerp(a, b, ty) * weights[o];
            }
        }

        return result;
    }

    /// <summary>
    /// Gắn (một lần) hai component môi trường lên cùng GameObject đèn:
    /// ZimboRainEnvironment (mưa thật, vũng nước, phản chiếu) và ZimboBloodMoonEnvironment
    /// (ánh trăng đỏ, sương máu, tro tàn). Hai component tự đọc RainLevel/BloodLevel/NightLevel/LightTint.
    /// Thay cho hệ hạt mưa cũ (vệt mưa dài bám camera, nhìn như phủ lên màn hình).
    /// </summary>
    private void UpdateEnvironmentComponents()
    {
#if UNITY_SERVER
        return;
#else
        if (Application.isBatchMode)
            return;

        if (!rainEnv)
            rainEnv = GetComponent<ZimboRainEnvironment>();
        if (rainEnvironment && !rainEnv)
            rainEnv = gameObject.AddComponent<ZimboRainEnvironment>();
        if (rainEnv && rainEnv.enabled != rainEnvironment)
            rainEnv.enabled = rainEnvironment;

        if (!bloodEnv)
            bloodEnv = GetComponent<ZimboBloodMoonEnvironment>();
        if (bloodMoonEnvironment && !bloodEnv)
            bloodEnv = gameObject.AddComponent<ZimboBloodMoonEnvironment>();
        if (bloodEnv && bloodEnv.enabled != bloodMoonEnvironment)
            bloodEnv.enabled = bloodMoonEnvironment;
#endif
    }
}
