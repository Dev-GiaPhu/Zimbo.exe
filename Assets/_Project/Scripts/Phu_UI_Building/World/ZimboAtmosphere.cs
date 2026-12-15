using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

/// <summary>
/// Không khí "lung linh" theo giờ trong ngày, chỉnh hết trong Inspector:
/// 1. Hậu kỳ (Global Volume): Bloom, độ sáng, độ bão hòa, Vignette thay đổi giữa ngày và đêm.
/// 2. Đom đóm phát sáng ban đêm quanh camera (tắt khi mưa).
/// 3. Hạt bụi lấp lánh trong nắng ban ngày.
/// Thêm vào Scene: Tools/Zimbo/Lighting/Thêm hiệu ứng lung linh vào Scene.
/// Mẹo: chỉ chạy được trong Play Mode vì giờ lấy từ đồng hồ World online.
/// </summary>
public sealed class ZimboAtmosphere : MonoBehaviour
{
    [Header("Giờ → mức đêm")]
    [Tooltip("Mức 'đêm' theo giờ (trục X: 0 = 00:00, 0.5 = 12:00, 1 = 24:00; trục Y: 0 ngày, 1 đêm). Các thông số Ngày/Đêm bên dưới pha theo đường này.")]
    [SerializeField] private AnimationCurve nightByHour = new AnimationCurve(
        new Keyframe(0f, 1f), new Keyframe(0.2f, 1f), new Keyframe(0.28f, 0f),
        new Keyframe(0.75f, 0f), new Keyframe(0.82f, 1f), new Keyframe(1f, 1f));

    [Header("1. Hậu kỳ (Global Volume)")]
    [Tooltip("Global Volume của Scene. Để trống sẽ tự tìm.")]
    [SerializeField] private Volume volume;
    [Tooltip("Bật để script điều khiển hậu kỳ theo giờ. Tắt nếu muốn chỉnh tay trên Volume.")]
    [SerializeField] private bool drivePostProcessing = true;
    [Tooltip("Độ mạnh Bloom ban ngày (vầng sáng quanh vật sáng).")]
    [Min(0f)] [SerializeField] private float bloomDay = 0.6f;
    [Tooltip("Độ mạnh Bloom ban đêm. Cao hơn ban ngày để đèn, lửa, đom đóm toả sáng lung linh.")]
    [Min(0f)] [SerializeField] private float bloomNight = 2.2f;
    [Tooltip("Ngưỡng sáng để bắt đầu Bloom. Thấp hơn = nhiều thứ phát sáng hơn.")]
    [Min(0f)] [SerializeField] private float bloomThreshold = 0.85f;
    [Tooltip("Độ tán của Bloom (0..1). Cao = quầng sáng rộng, mềm.")]
    [Range(0f, 1f)] [SerializeField] private float bloomScatter = 0.72f;
    [Tooltip("Màu nhuộm vầng sáng Bloom.")]
    [SerializeField] private Color bloomTint = new Color(1f, 0.92f, 0.78f);
    [Tooltip("Độ sáng tổng (EV) ban ngày.")]
    [SerializeField] private float exposureDay = 0.15f;
    [Tooltip("Độ sáng tổng (EV) ban đêm.")]
    [SerializeField] private float exposureNight = -0.1f;
    [Tooltip("Độ bão hòa màu ban ngày (-100..100).")]
    [Range(-100f, 100f)] [SerializeField] private float saturationDay = 12f;
    [Tooltip("Độ bão hòa màu ban đêm (-100..100).")]
    [Range(-100f, 100f)] [SerializeField] private float saturationNight = -8f;
    [Tooltip("Màu lọc tổng ban đêm (xanh lạnh ánh trăng).")]
    [SerializeField] private Color nightFilter = new Color(0.82f, 0.88f, 1f);
    [Tooltip("Tối viền màn hình ban ngày.")]
    [Range(0f, 1f)] [SerializeField] private float vignetteDay = 0.18f;
    [Tooltip("Tối viền màn hình ban đêm.")]
    [Range(0f, 1f)] [SerializeField] private float vignetteNight = 0.35f;

    [Header("2. Đom đóm ban đêm")]
    [SerializeField] private bool fireflies = true;
    [Tooltip("Số đom đóm tối đa quanh camera.")]
    [Range(0, 400)] [SerializeField] private int fireflyCount = 90;
    [Tooltip("Màu phát sáng (độ sáng > 1 để Bloom bắt).")]
    [ColorUsage(false, true)] [SerializeField] private Color fireflyColor = new Color(1.6f, 2.2f, 0.6f);
    [Tooltip("Kích thước mỗi đom đóm (m).")]
    [Range(0.02f, 0.5f)] [SerializeField] private float fireflySize = 0.09f;
    [Tooltip("Bán kính vùng có đom đóm quanh tâm màn hình (m).")]
    [Range(3f, 40f)] [SerializeField] private float fireflyRadius = 16f;

    [Header("3. Bụi lấp lánh ban ngày")]
    [SerializeField] private bool sunMotes = true;
    [Range(0, 400)] [SerializeField] private int moteCount = 60;
    [ColorUsage(false, true)] [SerializeField] private Color moteColor = new Color(1.3f, 1.2f, 0.95f, 0.5f);
    [Range(0.01f, 0.3f)] [SerializeField] private float moteSize = 0.05f;
    [Range(3f, 40f)] [SerializeField] private float moteRadius = 14f;

    private VolumeProfile runtimeProfile;
    private Bloom bloom;
    private ColorAdjustments color;
    private Vignette vignette;
    private ParticleSystem fireflySystem;
    private ParticleSystem moteSystem;
    private static Texture2D dotTexture;

    private void OnEnable()
    {
        if (!volume)
            volume = FindAnyObjectByType<Volume>();

        // profile (không phải sharedProfile) tạo bản sao lúc chạy: không sửa file Volume Profile.
        if (Application.isPlaying && volume)
        {
            runtimeProfile = volume.profile;
            runtimeProfile.TryGet(out bloom);
            runtimeProfile.TryGet(out color);
            runtimeProfile.TryGet(out vignette);
        }
    }

    private void LateUpdate()
    {
        ZimboOnlineWorldTime clock = ZimboOnlineWorldTime.Instance;
        float night = 0f;

        if (clock && clock.IsReady)
            night = Mathf.Clamp01(nightByHour.Evaluate((clock.Hour + clock.Minute / 60f) / 24f));

        ZimboDayNightWeather weather = ZimboDayNightWeather.Instance;
        bool wet = weather && (weather.CurrentWeather == ZimboDayNightWeather.Weather.Rain ||
                               weather.CurrentWeather == ZimboDayNightWeather.Weather.Storm);

        float blood = weather ? weather.BloodLevel : 0f;

        if (drivePostProcessing)
            ApplyPost(night, blood);

        Camera view = Camera.main;
        if (!view)
            return;

        Vector3 focus = view.transform.position + view.transform.forward * 12f;
        focus.y = view.transform.position.y - 8f;
        if (Physics.Raycast(view.transform.position + view.transform.forward * 12f, Vector3.down, out RaycastHit hit, 60f,
                Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
            focus = hit.point;

        UpdateSystem(ref fireflySystem, "Fireflies", fireflies && !wet, fireflyCount * night, fireflyColor, fireflySize,
            fireflyRadius, focus, true);
        UpdateSystem(ref moteSystem, "SunMotes", sunMotes && !wet, moteCount * (1f - night), moteColor, moteSize,
            moteRadius, focus, false);
    }

    private void ApplyPost(float night, float blood)
    {
        if (bloom)
        {
            bloom.active = true;
            bloom.intensity.Override(Mathf.Lerp(bloomDay, bloomNight, night));
            bloom.threshold.Override(bloomThreshold);
            bloom.scatter.Override(bloomScatter);
            bloom.tint.Override(bloomTint);
        }

        if (color)
        {
            color.active = true;
            color.postExposure.Override(Mathf.Lerp(exposureDay, exposureNight, night));
            color.saturation.Override(Mathf.Lerp(saturationDay, saturationNight, night));
            // Đêm Blood Moon: KHÔNG nhuộm màu bằng hậu kỳ. Màu lọc xanh ban đêm được trả về trung tính
            // để màu đỏ đến hoàn toàn từ ánh sáng thật trong Scene (đèn trăng đỏ, ambient, sương).
            Color filter = Color.Lerp(nightFilter, Color.white, blood);
            color.colorFilter.Override(Color.Lerp(Color.white, filter, night));
        }

        if (vignette)
        {
            vignette.active = true;
            vignette.intensity.Override(Mathf.Lerp(vignetteDay, vignetteNight, night));
        }
    }

    private void UpdateSystem(ref ParticleSystem system, string name, bool enabled, float count, Color tint,
        float size, float radius, Vector3 focus, bool blink)
    {
        int target = enabled ? Mathf.RoundToInt(count) : 0;

        if (!system)
        {
            if (target <= 0)
                return;
            system = CreateSystem(name, blink);
        }

        system.transform.position = focus + Vector3.up * (blink ? 1.2f : 2.5f);

        ParticleSystem.MainModule main = system.main;
        main.maxParticles = Mathf.Max(1, target);
        main.startSize = new ParticleSystem.MinMaxCurve(size * 0.6f, size * 1.3f);
        main.startColor = new Color(1f, 1f, 1f, Mathf.Clamp01(tint.a));

        ParticleSystem.ShapeModule shape = system.shape;
        shape.scale = new Vector3(radius * 2f, blink ? 2.4f : 5f, radius * 2f);

        ParticleSystem.EmissionModule emission = system.emission;
        emission.rateOverTime = target / Mathf.Max(0.5f, main.startLifetime.constantMax) * 1.2f;

        ParticleSystemRenderer renderer = system.GetComponent<ParticleSystemRenderer>();
        if (renderer && renderer.sharedMaterial)
            renderer.sharedMaterial.SetColor("_BaseColor", new Color(tint.r, tint.g, tint.b, 1f));

        if (target > 0 && !system.isPlaying)
            system.Play();
        else if (target <= 0 && system.isPlaying)
            system.Stop(true, ParticleSystemStopBehavior.StopEmitting);
    }

    private ParticleSystem CreateSystem(string name, bool blink)
    {
        GameObject go = new GameObject(name);
        go.transform.SetParent(transform, false);
        ParticleSystem system = go.AddComponent<ParticleSystem>();
        system.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

        ParticleSystem.MainModule main = system.main;
        main.loop = true;
        main.playOnAwake = false;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.startLifetime = blink ? new ParticleSystem.MinMaxCurve(4f, 7f) : new ParticleSystem.MinMaxCurve(6f, 10f);
        main.startSpeed = 0f;

        ParticleSystem.ShapeModule shape = system.shape;
        shape.shapeType = ParticleSystemShapeType.Box;

        // Bay lượn chậm, ngẫu nhiên.
        ParticleSystem.NoiseModule noise = system.noise;
        noise.enabled = true;
        noise.strength = blink ? 0.9f : 0.25f;
        noise.frequency = 0.35f;
        noise.scrollSpeed = 0.2f;

        // Nhấp nháy (đom đóm) hoặc hiện/mờ êm (bụi nắng).
        ParticleSystem.ColorOverLifetimeModule col = system.colorOverLifetime;
        col.enabled = true;
        Gradient gradient = new Gradient();
        gradient.SetKeys(
            new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
            blink
                ? new[]
                {
                    new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.15f), new GradientAlphaKey(0.15f, 0.3f),
                    new GradientAlphaKey(1f, 0.45f), new GradientAlphaKey(0.2f, 0.65f), new GradientAlphaKey(1f, 0.8f),
                    new GradientAlphaKey(0f, 1f)
                }
                : new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.3f), new GradientAlphaKey(1f, 0.7f), new GradientAlphaKey(0f, 1f) });
        col.color = gradient;

        ParticleSystemRenderer renderer = go.GetComponent<ParticleSystemRenderer>();
        renderer.renderMode = ParticleSystemRenderMode.Billboard;
        renderer.sharedMaterial = ZimboVfx.CreateParticleMaterial(true, DotTexture());
        renderer.shadowCastingMode = ShadowCastingMode.Off;
        renderer.receiveShadows = false;
        return system;
    }

    private static Texture2D DotTexture()
    {
        if (dotTexture)
            return dotTexture;

        const int size = 32;
        dotTexture = new Texture2D(size, size, TextureFormat.RGBA32, false) { name = "ZimboGlowDot", wrapMode = TextureWrapMode.Clamp };

        for (int y = 0; y < size; y++)
        for (int x = 0; x < size; x++)
        {
            float dx = (x + 0.5f) / size * 2f - 1f;
            float dy = (y + 0.5f) / size * 2f - 1f;
            float a = Mathf.Clamp01(1f - Mathf.Sqrt(dx * dx + dy * dy));
            dotTexture.SetPixel(x, y, new Color(1f, 1f, 1f, a * a));
        }

        dotTexture.Apply();
        return dotTexture;
    }
}
