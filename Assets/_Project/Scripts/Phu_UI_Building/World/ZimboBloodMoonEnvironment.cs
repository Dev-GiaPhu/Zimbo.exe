using UnityEngine;
using UnityEngine.Rendering;

/// <summary>
/// Blood Moon thay đổi chính môi trường, không chỉ lớp màu màn hình:
/// 1. Ánh trăng máu: thêm một Directional Light đỏ chiếu xiên từ phía trăng, đổ ánh đỏ
///    lên mặt đất, cây, nhà, nhân vật (bóng đổ đỏ thật trong Scene).
/// 2. Sương máu: các mảng sương đỏ thấp trôi chậm sát mặt đất quanh vùng camera.
/// 3. Tro tàn đỏ phát sáng lơ lửng rơi chậm trong không khí (Bloom bắt sáng).
/// (Ánh sáng môi trường/ambient và sương mù đỏ do ZimboDayNightWeather điều khiển;
///  mặt trăng đỏ phản chiếu trong vũng nước do ZimboRainEnvironment vẽ.)
/// Tự được ZimboDayNightWeather thêm vào cùng GameObject Directional Light lúc chạy.
/// </summary>
[DisallowMultipleComponent]
public sealed class ZimboBloodMoonEnvironment : MonoBehaviour
{
    [Header("1. Ánh trăng máu (Directional Light phụ)")]
    [SerializeField] private bool moonLight = true;

    [Tooltip("Màu ánh trăng máu.")]
    [SerializeField] private Color moonLightColor = new Color(1f, 0.12f, 0.08f);

    [Tooltip("Cường độ ánh trăng máu khi Blood Moon đầy đủ.")]
    [Min(0f)] [SerializeField] private float moonLightIntensity = 1.4f;

    [Tooltip("Góc chiếu của trăng: X = độ cao (độ), Y = hướng (độ, theo trục Y World).")]
    [SerializeField] private Vector2 moonLightAngles = new Vector2(38f, 215f);

    [Tooltip("Ánh trăng máu có đổ bóng không. Bật đẹp hơn nhưng tốn hiệu năng (thêm 1 đèn có bóng).")]
    [SerializeField] private bool moonLightShadows = false;

    [Header("2. Sương máu sát mặt đất")]
    [SerializeField] private bool bloodMist = true;
    [Range(0, 200)] [SerializeField] private int mistCount = 45;
    [SerializeField] private Color mistColor = new Color(0.55f, 0.04f, 0.05f, 0.16f);
    [Tooltip("Kích thước mỗi mảng sương (m).")]
    [SerializeField] private Vector2 mistSize = new Vector2(3f, 7f);
    [Tooltip("Bán kính vùng có sương quanh điểm camera nhìn (m).")]
    [Range(4f, 50f)] [SerializeField] private float mistRadius = 20f;

    [Header("3. Tro tàn đỏ phát sáng")]
    [SerializeField] private bool embers = true;
    [Range(0, 400)] [SerializeField] private int emberCount = 120;
    [ColorUsage(false, true)] [SerializeField] private Color emberColor = new Color(2.4f, 0.35f, 0.15f, 1f);
    [Range(0.01f, 0.3f)] [SerializeField] private float emberSize = 0.06f;
    [Range(4f, 50f)] [SerializeField] private float emberRadius = 16f;

    private ZimboDayNightWeather weather;
    private Transform envRoot;
    private Light redMoon;
    private ParticleSystem mist;
    private ParticleSystem ash;
    private Material mistMaterial;
    private Material ashMaterial;

    private void Awake()
    {
        weather = GetComponent<ZimboDayNightWeather>();
    }

    private void OnDisable()
    {
        if (redMoon)
            redMoon.enabled = false;
        StopSystem(mist);
        StopSystem(ash);
    }

    private void OnDestroy()
    {
        if (mistMaterial) Destroy(mistMaterial);
        if (ashMaterial) Destroy(ashMaterial);
        if (envRoot) Destroy(envRoot.gameObject);
    }

    private Transform Root()
    {
        if (!envRoot)
        {
            GameObject go = new GameObject("ZimboBloodMoonEnvironment (Runtime)");
            envRoot = go.transform;
        }

        return envRoot;
    }

    private void LateUpdate()
    {
        if (!weather)
            weather = GetComponent<ZimboDayNightWeather>();

        Camera view = Camera.main;
        if (!weather || !view)
            return;

        float blood = weather.BloodLevel * Mathf.Max(weather.NightLevel, 0.35f);
        bool rainy = weather.RainLevel > 0.3f;

        UpdateMoonLight(blood);

        Vector3 focus = GroundFocus(view);
        UpdateSystem(ref mist, "BloodMist", bloodMist, mistCount * blood, focus, true);
        UpdateSystem(ref ash, "BloodEmbers", embers && !rainy, emberCount * blood, focus, false);
    }

    private void UpdateMoonLight(float blood)
    {
        bool on = moonLight && blood > 0.01f;

        if (!on)
        {
            if (redMoon)
                redMoon.enabled = false;
            return;
        }

        if (!redMoon)
        {
            GameObject go = new GameObject("BloodMoonLight");
            go.transform.SetParent(Root(), false);
            redMoon = go.AddComponent<Light>();
            redMoon.type = LightType.Directional;
            redMoon.renderMode = LightRenderMode.ForcePixel;
        }

        redMoon.transform.rotation = Quaternion.Euler(moonLightAngles.x, moonLightAngles.y, 0f);
        redMoon.color = moonLightColor;
        redMoon.intensity = moonLightIntensity * blood;
        redMoon.shadows = moonLightShadows ? LightShadows.Soft : LightShadows.None;
        redMoon.enabled = true;
    }

    private static Vector3 GroundFocus(Camera view)
    {
        Transform t = view.transform;
        Vector3 focus = t.position + t.forward * 12f;
        focus.y = t.position.y - 8f;

        if (Physics.Raycast(new Ray(t.position, t.forward), out RaycastHit hit, 250f,
                Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
            focus = hit.point;

        return focus;
    }

    private void UpdateSystem(ref ParticleSystem system, string name, bool enabled, float count, Vector3 focus, bool isMist)
    {
        int target = enabled ? Mathf.RoundToInt(count) : 0;

        if (!system)
        {
            if (target <= 0)
                return;
            system = isMist ? CreateMist(name) : CreateEmbers(name);
        }

        system.transform.position = focus + Vector3.up * (isMist ? 0.6f : 3f);

        ParticleSystem.MainModule main = system.main;
        main.maxParticles = Mathf.Max(1, target);

        ParticleSystem.ShapeModule shape = system.shape;
        float radius = isMist ? mistRadius : emberRadius;
        shape.scale = new Vector3(radius * 2f, isMist ? 0.6f : 6f, radius * 2f);

        ParticleSystem.EmissionModule emission = system.emission;
        emission.rateOverTime = target / Mathf.Max(0.5f, main.startLifetime.constantMax) * 1.2f;

        if (target > 0 && !system.isPlaying)
            system.Play();
        else if (target <= 0 && system.isPlaying)
            system.Stop(true, ParticleSystemStopBehavior.StopEmitting);
    }

    private static void StopSystem(ParticleSystem system)
    {
        if (system && system.isPlaying)
            system.Stop(true, ParticleSystemStopBehavior.StopEmitting);
    }

    private ParticleSystem CreateMist(string name)
    {
        ParticleSystem ps = CreateBase(name);
        ParticleSystem.MainModule main = ps.main;
        main.startLifetime = new ParticleSystem.MinMaxCurve(8f, 14f);
        main.startSize = new ParticleSystem.MinMaxCurve(mistSize.x, mistSize.y);
        main.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
        main.startColor = new Color(1f, 1f, 1f, 1f);

        ParticleSystem.NoiseModule noise = ps.noise;
        noise.enabled = true;
        noise.strength = 0.25f;
        noise.frequency = 0.15f;
        noise.scrollSpeed = 0.05f;

        ParticleSystem.ColorOverLifetimeModule col = ps.colorOverLifetime;
        col.enabled = true;
        col.color = Fade(mistColor, 0f, 1f, 1f, 0f);

        ParticleSystemRenderer renderer = ps.GetComponent<ParticleSystemRenderer>();
        // Nằm ngang sát đất như một lớp sương, không dựng đứng như tấm che màn hình.
        renderer.renderMode = ParticleSystemRenderMode.HorizontalBillboard;
        mistMaterial = ZimboRainEnvironment.CreateParticleMaterial(ZimboRainEnvironment.SoftTexture());
        renderer.sharedMaterial = mistMaterial;
        return ps;
    }

    private ParticleSystem CreateEmbers(string name)
    {
        ParticleSystem ps = CreateBase(name);
        ParticleSystem.MainModule main = ps.main;
        main.startLifetime = new ParticleSystem.MinMaxCurve(5f, 9f);
        main.startSize = new ParticleSystem.MinMaxCurve(emberSize * 0.6f, emberSize * 1.4f);
        main.startColor = new Color(1f, 1f, 1f, 1f);
        main.gravityModifier = 0.015f;

        ParticleSystem.NoiseModule noise = ps.noise;
        noise.enabled = true;
        noise.strength = 0.6f;
        noise.frequency = 0.3f;
        noise.scrollSpeed = 0.15f;

        ParticleSystem.ColorOverLifetimeModule col = ps.colorOverLifetime;
        col.enabled = true;
        col.color = Fade(Color.white, 0f, 1f, 0.6f, 0f);

        ParticleSystemRenderer renderer = ps.GetComponent<ParticleSystemRenderer>();
        renderer.renderMode = ParticleSystemRenderMode.Billboard;
        ashMaterial = ZimboRainEnvironment.CreateParticleMaterial(ZimboRainEnvironment.SoftTexture());
        ashMaterial.SetColor("_BaseColor", emberColor);
        renderer.sharedMaterial = ashMaterial;
        return ps;
    }

    private ParticleSystem CreateBase(string name)
    {
        GameObject go = new GameObject(name);
        go.transform.SetParent(Root(), false);
        ParticleSystem ps = go.AddComponent<ParticleSystem>();
        ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

        ParticleSystem.MainModule main = ps.main;
        main.loop = true;
        main.playOnAwake = false;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.startSpeed = 0f;

        ParticleSystem.ShapeModule shape = ps.shape;
        shape.shapeType = ParticleSystemShapeType.Box;

        ParticleSystemRenderer renderer = go.GetComponent<ParticleSystemRenderer>();
        renderer.shadowCastingMode = ShadowCastingMode.Off;
        renderer.receiveShadows = false;
        return ps;
    }

    private static ParticleSystem.MinMaxGradient Fade(Color color, float a0, float a1, float a2, float a3)
    {
        Gradient g = new Gradient();
        g.SetKeys(
            new[] { new GradientColorKey(color, 0f), new GradientColorKey(color, 1f) },
            new[]
            {
                new GradientAlphaKey(a0 * color.a, 0f), new GradientAlphaKey(a1 * color.a, 0.25f),
                new GradientAlphaKey(a2 * color.a, 0.75f), new GradientAlphaKey(a3 * color.a, 1f)
            });
        return new ParticleSystem.MinMaxGradient(g);
    }
}
