using UnityEngine;
using UnityEngine.Rendering;

/// <summary>
/// Hiệu ứng ngày-đêm, thời tiết và Blood Moon phía Client.
///
/// - Ánh sáng mặt trời + ánh sáng môi trường đổi theo giờ World
///   (bình minh cam, đêm xanh tối, Blood Moon đỏ máu).
/// - Thời tiết đổi mỗi 6 giờ World, tính TẤT ĐỊNH từ đồng hồ World
///   nên mọi máy giống nhau mà không cần gửi thêm dữ liệu mạng:
///   Quang đãng, Nhiều mây, Mưa, Bão (sấm chớp), Sương mù.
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
    private static void ResetQuitFlag() { applicationQuitting = false; DebugWeatherOverride = -1; }

    /// <summary>Editor (World Manager): ép thời tiết để test. -1 = tự nhiên theo giờ World.</summary>
    public static int DebugWeatherOverride = -1;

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

    [Header("6. Hạt mưa")]

    [Tooltip("Số hạt mưa tối đa cho hệ thống hạt. Mưa dùng khoảng 55%, Bão dùng 100%; tăng số này sẽ tốn hiệu năng hơn.")]
    [Min(0)]
    [SerializeField]
    private int maxRainParticles = 1400;

    [Tooltip("Thời gian tồn tại của mỗi hạt mưa, tính bằng giây. Tăng để các vệt mưa kéo dài hơn.")]
    [Min(0.01f)]
    [SerializeField]
    private float rainParticleLifetime = 0.7f;

    [Tooltip("Tốc độ rơi của hạt mưa theo đơn vị Unity mỗi giây.")]
    [Min(0f)]
    [SerializeField]
    private float rainParticleSpeed = 22f;

    [Tooltip("Độ rộng của vệt mưa theo trục X/Z.")]
    [Min(0.001f)]
    [SerializeField]
    private float rainParticleWidth = 0.03f;

    [Tooltip("Chiều dài của vệt mưa theo trục Y.")]
    [Min(0.001f)]
    [SerializeField]
    private float rainParticleLength = 0.55f;

    [Tooltip("Màu và độ trong của hạt mưa.")]
    [SerializeField]
    private Color rainParticleColor = new Color(0.75f, 0.85f, 1f, 0.45f);

    [Tooltip("Kích thước thể tích phát mưa quanh camera theo X, Y, Z. Tăng X/Z để mưa phủ rộng hơn; Y là độ dày vùng phát.")]
    [SerializeField]
    private Vector3 rainAreaSize = new Vector3(40f, 30f, 0.5f);

    [Tooltip("Khoảng cách phía trước Camera đặt tâm vùng mưa. Tăng nếu thấy ranh giới mưa trong tầm nhìn.")]
    [Min(0f)]
    [SerializeField]
    private float rainCameraForwardOffset = 12f;

    [Tooltip("Độ cao vùng mưa so với tâm nhìn của Camera.")]
    [SerializeField]
    private float rainCameraHeightOffset = 9f;

    [Tooltip("Hướng xoay vùng phát hạt mưa; mặc định xoay 90 độ để hộp phát nằm ngang.")]
    [SerializeField]
    private Vector3 rainAreaRotation = new Vector3(90f, 0f, 0f);

    [Tooltip("Độ kéo dài vệt hạt theo hướng vận tốc. 0 là không kéo; số lớn tạo vệt mưa dài hơn.")]
    [Min(0f)]
    [SerializeField]
    private float rainStretchLength = 1.2f;

    [Tooltip("Tỉ lệ vận tốc dùng để kéo vệt mưa theo chuyển động của hạt.")]
    [Min(0f)]
    [SerializeField]
    private float rainVelocityStretch = 0.04f;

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

    private float rainLevel;
    private float cloudLevel;
    private float fogLevel;
    private float bloodLevel;
    private float lightningFlash;
    private float nextLightning;
    private ParticleSystem rain;

    public Weather CurrentWeather { get; private set; }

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
        bloodLevel = Mathf.MoveTowards(
            bloodLevel,
            clock.IsBloodMoonNight ? 1f : 0f,
            dt * bloodMoonTransitionSpeed);

        UpdateLightning(dt);
        ApplyLight(hour01);
        UpdateRain();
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
        float blood = bloodLevel * Mathf.Max(night, bloodMoonMinimumBlend);
        color = Color.Lerp(color, bloodMoonColor, blood);
        intensity = Mathf.Lerp(intensity, bloodMoonIntensity, blood * night);

        // Mây làm ánh sáng xám lại.
        color = Color.Lerp(color, cloudTint, cloudLevel * cloudTintStrength);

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
        Color ambientTint = Color.Lerp(Color.white, color, ambientSunColorInfluence) * ambient;
        RenderSettings.ambientLight = baseAmbient * ambientTint;
        RenderSettings.ambientSkyColor = baseAmbientSky * ambientTint;
        RenderSettings.ambientEquatorColor = baseAmbientEquator * ambientTint;
        RenderSettings.ambientGroundColor = baseAmbientGround * ambientTint;

        if (fogLevel > 0.01f)
        {
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Exponential;
            RenderSettings.fogDensity = fogDensity * fogLevel;
            RenderSettings.fogColor = Color.Lerp(
                fogBaseColor,
                color * fogSunColorMultiplier,
                fogSunColorInfluence) * ambient;
        }
        else
        {
            RenderSettings.fog = baseFog;
            RenderSettings.fogColor = baseFogColor;
            RenderSettings.fogMode = baseFogMode;
            RenderSettings.fogDensity = baseFogDensity;
        }
    }

    private void UpdateRain()
    {
        Camera camera = Camera.main;

        if (rainLevel <= 0.01f || !camera)
        {
            if (rain && rain.isPlaying)
                rain.Stop(true, ParticleSystemStopBehavior.StopEmitting);

            return;
        }

        if (!rain)
            rain = CreateRain();

        if (!rain)
            return;

        // Mưa bám theo vùng camera đang nhìn (mặt đất trước camera).
        Vector3 focus = camera.transform.position + camera.transform.forward * rainCameraForwardOffset;
        rain.transform.position = new Vector3(focus.x, focus.y + rainCameraHeightOffset, focus.z);

        ParticleSystem.EmissionModule emission = rain.emission;
        emission.rateOverTime = maxRainParticles * rainLevel;

        if (!rain.isPlaying)
            rain.Play();
    }

    private ParticleSystem CreateRain()
    {
        GameObject go = new GameObject("Rain");
        go.transform.SetParent(transform, false);

        ParticleSystem system = go.AddComponent<ParticleSystem>();
        system.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

        ParticleSystem.MainModule main = system.main;
        main.loop = true;
        main.playOnAwake = false;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.startLifetime = rainParticleLifetime;
        main.startSpeed = rainParticleSpeed;
        main.startSize3D = true;
        main.startSizeX = rainParticleWidth;
        main.startSizeY = rainParticleLength;
        main.startSizeZ = rainParticleWidth;
        main.startColor = rainParticleColor;
        main.maxParticles = Mathf.Max(100, maxRainParticles * 2);

        ParticleSystem.ShapeModule shape = system.shape;
        shape.shapeType = ParticleSystemShapeType.Box;
        shape.scale = rainAreaSize;
        shape.rotation = rainAreaRotation;

        ParticleSystemRenderer renderer = go.GetComponent<ParticleSystemRenderer>();
        renderer.renderMode = ParticleSystemRenderMode.Stretch;
        renderer.velocityScale = rainVelocityStretch;
        renderer.lengthScale = rainStretchLength;
        renderer.sharedMaterial = ZimboVfx.CreateParticleMaterial(true, null);
        renderer.shadowCastingMode = ShadowCastingMode.Off;
        renderer.receiveShadows = false;

        system.Play();
        return system;
    }
}
