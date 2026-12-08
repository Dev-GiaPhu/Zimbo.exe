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
    private static void ResetQuitFlag() { applicationQuitting = false; }

    [Header("1. Ánh sáng theo giờ")]

    [Tooltip("Màu nắng (trục ngang: 0 = 00:00, 1 = 24:00).")]
    [SerializeField]
    private Gradient sunColor = DefaultSunGradient();

    [Tooltip("Cường độ nắng nhân với cường độ gốc theo giờ (0..1 = 0h..24h).")]
    [SerializeField]
    private AnimationCurve sunIntensity = new AnimationCurve(
        new Keyframe(0f, 0.18f), new Keyframe(0.2f, 0.2f), new Keyframe(0.27f, 0.85f),
        new Keyframe(0.5f, 1f), new Keyframe(0.77f, 0.85f), new Keyframe(0.83f, 0.22f), new Keyframe(1f, 0.18f));

    [Tooltip("Màu ánh sáng ban đêm Blood Moon.")]
    [SerializeField]
    private Color bloodMoonColor = new Color(1f, 0.28f, 0.22f);

    [Tooltip("Cường độ nắng (nhân) trong đêm Blood Moon.")]
    [Range(0f, 1f)]
    [SerializeField]
    private float bloodMoonIntensity = 0.42f;

    [Header("2. Thời tiết")]

    [Tooltip("Trọng số: Quang đãng, Nhiều mây, Mưa, Bão, Sương mù.")]
    [SerializeField]
    private int[] weatherWeights = { 55, 20, 14, 5, 6 };

    [Tooltip("Số giờ World mỗi đợt thời tiết.")]
    [Range(1, 24)]
    [SerializeField]
    private int hoursPerWeather = 6;

    [Tooltip("Thời gian chuyển thời tiết (giây thực).")]
    [Min(0.5f)]
    [SerializeField]
    private float transitionSeconds = 8f;

    [Tooltip("Số hạt mưa tối đa (Bão dùng 100%).")]
    [Min(0)]
    [SerializeField]
    private int maxRainParticles = 1400;

    [Tooltip("Mật độ sương mù tối đa (Exponential).")]
    [Min(0f)]
    [SerializeField]
    private float fogDensity = 0.045f;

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

        if (!Application.isPlaying || applicationQuitting || Application.isBatchMode)
            return null;

        return new GameObject("Zimbo Day Night Weather (Auto)").AddComponent<ZimboDayNightWeather>();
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

        sun = RenderSettings.sun;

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

        float targetRain = CurrentWeather == Weather.Storm ? 1f : CurrentWeather == Weather.Rain ? 0.55f : 0f;
        float targetCloud = CurrentWeather == Weather.Clear ? 0f : CurrentWeather == Weather.Fog ? 0.4f : CurrentWeather == Weather.Cloudy ? 0.5f : 0.8f;
        float targetFog = CurrentWeather == Weather.Fog ? 1f : CurrentWeather == Weather.Storm ? 0.35f : CurrentWeather == Weather.Rain ? 0.2f : 0f;
        float step = dt / Mathf.Max(0.5f, transitionSeconds);

        rainLevel = Mathf.MoveTowards(rainLevel, targetRain, step);
        cloudLevel = Mathf.MoveTowards(cloudLevel, targetCloud, step);
        fogLevel = Mathf.MoveTowards(fogLevel, targetFog, step);
        bloodLevel = Mathf.MoveTowards(bloodLevel, clock.IsBloodMoonNight ? 1f : 0f, step * 0.5f);

        UpdateLightning(dt);
        ApplyLight(hour01);
        UpdateRain();
    }

    private Weather PickWeather(double worldSeconds, int seed)
    {
        long segment = (long)(worldSeconds / (Mathf.Max(1, hoursPerWeather) * 3600d));
        int hash = (int)(segment * 73856093L) ^ (seed * 19349663) ^ 0x2F6E2B1;
        hash = (hash ^ (hash >> 13)) * 1274126177;
        hash ^= hash >> 16;

        int total = 0;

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
        lightningFlash = Mathf.MoveTowards(lightningFlash, 0f, dt * 6f);

        if (rainLevel < 0.85f)
            return;

        if (Time.time >= nextLightning)
        {
            nextLightning = Time.time + Random.Range(5f, 16f);
            lightningFlash = 1f;
            ZimboSfx.PlayUi(ZimboSfx.Kind.Thunder, 0.8f);
            ZimboCameraShake.Add(0.12f);
        }
    }

    private void ApplyLight(float hour01)
    {
        float dim = 1f - cloudLevel * 0.35f;
        Color color = sunColor.Evaluate(hour01);
        float intensity = sunIntensity.Evaluate(hour01) * dim;

        // Blood Moon chỉ phủ màu đỏ vào ban đêm.
        float night = 1f - Mathf.InverseLerp(0.3f, 0.6f, sunIntensity.Evaluate(hour01));
        float blood = bloodLevel * Mathf.Max(night, 0.6f);
        color = Color.Lerp(color, bloodMoonColor, blood);
        intensity = Mathf.Lerp(intensity, bloodMoonIntensity, blood * night);

        // Mây làm ánh sáng xám lại.
        color = Color.Lerp(color, new Color(0.7f, 0.74f, 0.8f), cloudLevel * 0.4f);

        if (lightningFlash > 0f)
        {
            color = Color.Lerp(color, new Color(0.85f, 0.9f, 1f), lightningFlash);
            intensity += lightningFlash * 2.5f;
        }

        if (sun)
        {
            sun.color = baseSunColor * color;
            sun.intensity = baseSunIntensity * intensity;
        }

        float ambient = Mathf.Lerp(0.35f, 1f, Mathf.Clamp01(intensity));
        Color ambientTint = Color.Lerp(Color.white, color, 0.55f) * ambient;
        RenderSettings.ambientLight = baseAmbient * ambientTint;
        RenderSettings.ambientSkyColor = baseAmbientSky * ambientTint;
        RenderSettings.ambientEquatorColor = baseAmbientEquator * ambientTint;
        RenderSettings.ambientGroundColor = baseAmbientGround * ambientTint;

        if (fogLevel > 0.01f)
        {
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Exponential;
            RenderSettings.fogDensity = fogDensity * fogLevel;
            RenderSettings.fogColor = Color.Lerp(new Color(0.55f, 0.58f, 0.62f), color * 0.5f, 0.4f) * ambient;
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
        Vector3 focus = camera.transform.position + camera.transform.forward * 12f;
        rain.transform.position = new Vector3(focus.x, focus.y + 9f, focus.z);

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
        main.startLifetime = 0.7f;
        main.startSpeed = 22f;
        main.startSize3D = true;
        main.startSizeX = 0.03f;
        main.startSizeY = 0.55f;
        main.startSizeZ = 0.03f;
        main.startColor = new Color(0.75f, 0.85f, 1f, 0.45f);
        main.maxParticles = Mathf.Max(100, maxRainParticles * 2);

        ParticleSystem.ShapeModule shape = system.shape;
        shape.shapeType = ParticleSystemShapeType.Box;
        shape.scale = new Vector3(40f, 30f, 0.5f);
        shape.rotation = new Vector3(90f, 0f, 0f);

        ParticleSystemRenderer renderer = go.GetComponent<ParticleSystemRenderer>();
        renderer.renderMode = ParticleSystemRenderMode.Stretch;
        renderer.velocityScale = 0.04f;
        renderer.lengthScale = 1.2f;
        renderer.sharedMaterial = ZimboVfx.CreateParticleMaterial(true, null);
        renderer.shadowCastingMode = ShadowCastingMode.Off;
        renderer.receiveShadows = false;

        system.Play();
        return system;
    }
}
