using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

/// <summary>
/// Mưa "thật" trong môi trường, thay cho lớp vệt mưa phủ màn hình:
/// 1. Giọt mưa rơi từ trên cao xuống mặt đất quanh vùng camera nhìn (có gió nghiêng),
///    chạm đất, mái nhà, tán cây thì vỡ ra: bắn tia nước nhỏ + vòng gợn sóng nằm trên mặt đất.
/// 2. Vũng nước đọng dần trên mặt đất khi mưa (to dần theo độ ướt), khô dần sau khi tạnh.
///    Vị trí vũng tính tất định theo ô World nên mọi máy và mọi lần chơi giống nhau.
/// 3. Mặt vũng phản chiếu cảnh thật (camera phản chiếu phẳng, độ phân giải thấp kiểu pixel),
///    có gợn sóng giọt mưa rơi ngẫu nhiên làm méo ảnh phản chiếu, phản chiếu bầu trời/mặt trăng
///    (đỏ khi Blood Moon).
/// Tự được ZimboDayNightWeather thêm vào cùng GameObject Directional Light lúc chạy.
/// Chỉ là hình ảnh phía Client, không đổi gameplay. Dedicated Server không chạy.
/// </summary>
[DisallowMultipleComponent]
public sealed class ZimboRainEnvironment : MonoBehaviour
{
    [Header("1. Giọt mưa")]
    [Tooltip("Số giọt mưa sinh ra mỗi giây khi mưa mạnh nhất (Bão). Mưa thường dùng theo tỉ lệ cường độ mưa.")]
    [Min(0f)] [SerializeField] private float dropsPerSecond = 2200f;

    [Tooltip("Tốc độ rơi theo phương thẳng đứng (m/s).")]
    [Min(1f)] [SerializeField] private float dropFallSpeed = 20f;

    [Tooltip("Gió thổi ngang (m/s) theo trục X và Z của World. Làm giọt mưa rơi nghiêng.")]
    [SerializeField] private Vector2 wind = new Vector2(1.6f, -0.6f);

    [Tooltip("Độ cao giọt mưa bắt đầu rơi, tính từ mặt đất (m).")]
    [Min(1f)] [SerializeField] private float dropSpawnHeight = 10f;

    [Tooltip("Bán kính vùng có mưa quanh điểm camera đang nhìn (m). Tăng nếu thấy mép vùng mưa.")]
    [Min(4f)] [SerializeField] private float rainRadius = 20f;

    [Tooltip("Độ rộng giọt mưa (m).")]
    [Min(0.002f)] [SerializeField] private float dropWidth = 0.025f;

    [Tooltip("Độ dài vệt giọt mưa (m). Ngắn để nhìn như giọt rơi trong không gian, không phải vệt quẹt màn hình.")]
    [Min(0.01f)] [SerializeField] private float dropLength = 0.42f;

    [Tooltip("Màu và độ trong của giọt mưa (sẽ nhân thêm màu ánh sáng môi trường, nên đêm tối hơn và đỏ khi Blood Moon).")]
    [SerializeField] private Color dropColor = new Color(0.78f, 0.86f, 1f, 0.5f);

    [Tooltip("Giọt mưa va chạm với mái nhà, tán cây, tường... và vỡ ngay tại đó. Tắt nếu cần tiết kiệm hiệu năng (khi đó giọt vỡ ở độ cao mặt đất).")]
    [SerializeField] private bool dropCollision = true;

    [Tooltip("Layer mà giọt mưa va chạm và cũng là layer dùng để dò mặt đất.")]
    [SerializeField] private LayerMask surfaceMask = Physics.DefaultRaycastLayers;

    [Header("2. Tia nước và gợn sóng khi giọt chạm đất")]
    [Tooltip("Xác suất một giọt mưa bắn tia nước nhỏ khi chạm bề mặt.")]
    [Range(0f, 1f)] [SerializeField] private float splashChance = 0.35f;

    [Tooltip("Xác suất một giọt mưa để lại vòng gợn sóng trên mặt đất.")]
    [Range(0f, 1f)] [SerializeField] private float rippleChance = 0.55f;

    [Tooltip("Đường kính lớn nhất của vòng gợn sóng (m).")]
    [Min(0.05f)] [SerializeField] private float rippleSize = 0.6f;

    [Tooltip("Thời gian một vòng gợn sóng loang ra rồi tắt (giây).")]
    [Min(0.05f)] [SerializeField] private float rippleLifetime = 0.5f;

    [Tooltip("Màu vòng gợn sóng và tia nước.")]
    [SerializeField] private Color splashColor = new Color(0.82f, 0.9f, 1f, 0.55f);

    [Header("3. Vũng nước")]
    [SerializeField] private bool puddles = true;

    [Tooltip("Kích thước một ô lưới đặt vũng (m). Mỗi ô có thể có một vũng.")]
    [Min(1f)] [SerializeField] private float puddleCellSize = 3.5f;

    [Tooltip("Tỉ lệ ô có vũng nước (0..1).")]
    [Range(0f, 1f)] [SerializeField] private float puddleChance = 0.4f;

    [Tooltip("Kích thước vũng nhỏ nhất và lớn nhất (m) khi mặt đất ướt hoàn toàn.")]
    [SerializeField] private Vector2 puddleSizeRange = new Vector2(1.1f, 3.2f);

    [Tooltip("Bán kính quanh điểm camera nhìn có hiển thị vũng (m).")]
    [Min(4f)] [SerializeField] private float puddleRadius = 24f;

    [Tooltip("Số vũng hiển thị cùng lúc tối đa.")]
    [Range(1, 256)] [SerializeField] private int maxPuddles = 96;

    [Tooltip("Chỉ đặt vũng ở chỗ mặt đất cao gần bằng mặt đất quanh camera (m). Tránh vũng nằm trên nóc container, mái nhà.")]
    [Min(0.01f)] [SerializeField] private float groundHeightTolerance = 0.35f;

    [Tooltip("Nâng vũng lên khỏi mặt đất một chút để không bị nhấp nháy (m).")]
    [Min(0f)] [SerializeField] private float puddleHeightOffset = 0.02f;

    [Tooltip("Số giây mưa mạnh để mặt đất ướt hoàn toàn (vũng to nhất).")]
    [Min(1f)] [SerializeField] private float wetUpSeconds = 20f;

    [Tooltip("Số giây sau khi tạnh để vũng khô hết.")]
    [Min(1f)] [SerializeField] private float dryDownSeconds = 35f;

    [Tooltip("Số điểm ảnh trên 1 mét của mép vũng và gợn sóng, khớp với pixel art của game.")]
    [Min(2f)] [SerializeField] private float pixelsPerUnit = 16f;

    [Tooltip("Thứ tự vẽ của vũng. 2480 = sau mặt đất/vật thể (Alpha Clip 2450), trước đồ trong suốt (3000).")]
    [SerializeField] private int puddleRenderQueue = 2480;

    [Tooltip("Màu nước khi không có gì phản chiếu.")]
    [SerializeField] private Color waterColor = new Color(0.06f, 0.08f, 0.11f, 1f);

    [Tooltip("Độ đục của vũng (0..1).")]
    [Range(0f, 1f)] [SerializeField] private float puddleOpacity = 0.88f;

    [Tooltip("Mức làm tối viền đất ướt quanh vũng (0..1).")]
    [Range(0f, 1f)] [SerializeField] private float wetEdgeDarken = 0.35f;

    [Header("4. Phản chiếu mặt nước")]
    [SerializeField] private bool reflections = true;

    [Tooltip("Độ phân giải ảnh phản chiếu so với màn hình. 0.5 = một nửa (vừa nét vừa nhẹ). Tăng lên 1 nếu muốn phản chiếu nét hơn, tốn hiệu năng hơn.")]
    [Range(0.15f, 1f)] [SerializeField] private float reflectionResolution = 0.5f;

    [Tooltip("Layer được vẽ trong ảnh phản chiếu. Bỏ UI và các layer không cần để nhẹ hơn.")]
    [SerializeField] private LayerMask reflectionMask = ~(1 << 5);

    [Tooltip("Độ mạnh phản chiếu (0..1).")]
    [Range(0f, 1f)] [SerializeField] private float reflectionStrength = 0.85f;

    [Tooltip("Độ méo ảnh phản chiếu do gợn sóng.")]
    [Range(0f, 0.1f)] [SerializeField] private float rippleDistortion = 0.025f;

    [Tooltip("Màu trời phản chiếu ban ngày.")]
    [SerializeField] private Color skyDay = new Color(0.55f, 0.66f, 0.8f);
    [Tooltip("Màu trời phản chiếu ban đêm.")]
    [SerializeField] private Color skyNight = new Color(0.05f, 0.07f, 0.13f);
    [Tooltip("Màu trời phản chiếu đêm Blood Moon.")]
    [SerializeField] private Color skyBloodMoon = new Color(0.32f, 0.03f, 0.03f);
    [Tooltip("Màu mặt trăng phản chiếu trong vũng (đêm thường).")]
    [ColorUsage(false, true)] [SerializeField] private Color moonColor = new Color(1.2f, 1.25f, 1.4f);
    [Tooltip("Màu mặt trăng phản chiếu trong vũng đêm Blood Moon.")]
    [ColorUsage(false, true)] [SerializeField] private Color bloodMoonColor = new Color(2.6f, 0.35f, 0.25f);
    [Tooltip("Bán kính góc của mặt trăng (độ).")]
    [Range(0.5f, 10f)] [SerializeField] private float moonAngularSize = 3.2f;

    private const string PuddleShaderName = "Zimbo/Puddle";

    private static readonly int ReflTexId = Shader.PropertyToID("_ReflTex");
    private static readonly int HasReflId = Shader.PropertyToID("_HasRefl");
    private static readonly int WetnessId = Shader.PropertyToID("_Wetness");
    private static readonly int RainLevelId = Shader.PropertyToID("_RainLevel");
    private static readonly int PixelsPerUnitId = Shader.PropertyToID("_PixelsPerUnit");
    private static readonly int WaterColorId = Shader.PropertyToID("_WaterColor");
    private static readonly int SkyColorId = Shader.PropertyToID("_SkyColor");
    private static readonly int MoonColorId = Shader.PropertyToID("_MoonColor");
    private static readonly int MoonDirId = Shader.PropertyToID("_MoonDir");
    private static readonly int ReflStrengthId = Shader.PropertyToID("_ReflStrength");
    private static readonly int DistortId = Shader.PropertyToID("_Distort");
    private static readonly int OpacityId = Shader.PropertyToID("_Opacity");
    private static readonly int WetDarkenId = Shader.PropertyToID("_WetDarken");
    private static readonly int RippleColorId = Shader.PropertyToID("_RippleColor");
    private static readonly int LightTintId = Shader.PropertyToID("_LightTint");

    private ZimboDayNightWeather weather;
    private Transform envRoot;
    private ParticleSystem drops;
    private ParticleSystem splashes;
    private ParticleSystem ripples;
    private Material dropMaterial;
    private Material splashMaterial;
    private Material rippleMaterial;
    private static Texture2D ringTexture;

    private float wetness;
    private float groundY;
    private bool hasGround;
    private Vector3 focus;

    private Material puddleMaterial;
    private Mesh puddleMesh;
    private readonly List<MeshRenderer> puddlePool = new List<MeshRenderer>();
    private int activePuddles;
    private float nextPuddleScan;
    private bool puddleShaderMissingLogged;

    private Camera reflectionCamera;
    private RenderTexture reflectionTexture;
    private bool reflectionActive;
    private Camera mainCamera;

    /// <summary>Độ ướt mặt đất 0..1 (vũng to dần khi mưa, khô dần khi tạnh).</summary>
    public float Wetness => wetness;

    private void Awake()
    {
        weather = GetComponent<ZimboDayNightWeather>();
    }

    private void OnEnable()
    {
        RenderPipelineManager.beginContextRendering += OnBeginContextRendering;
        RenderPipelineManager.beginCameraRendering += OnBeginCameraRendering;
        RenderPipelineManager.endCameraRendering += OnEndCameraRendering;
    }

    private void OnDisable()
    {
        RenderPipelineManager.beginContextRendering -= OnBeginContextRendering;
        RenderPipelineManager.beginCameraRendering -= OnBeginCameraRendering;
        RenderPipelineManager.endCameraRendering -= OnEndCameraRendering;
        GL.invertCulling = false;
        SetReflectionActive(false);

        for (int i = 0; i < puddlePool.Count; i++)
            if (puddlePool[i])
                puddlePool[i].enabled = false;

        activePuddles = 0;

        if (drops)
            drops.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
    }

    private void OnDestroy()
    {
        if (reflectionTexture)
        {
            reflectionTexture.Release();
            Destroy(reflectionTexture);
        }

        DestroyIfSet(dropMaterial);
        DestroyIfSet(splashMaterial);
        DestroyIfSet(rippleMaterial);
        DestroyIfSet(puddleMaterial);
        DestroyIfSet(puddleMesh);

        if (envRoot)
            Destroy(envRoot.gameObject);
    }

    /// <summary>
    /// Gốc riêng ở cấp Scene (không làm con của Directional Light đang bị xoay),
    /// để vũng nước, mưa và camera phản chiếu không bị xoay/méo theo đèn.
    /// </summary>
    private Transform Root()
    {
        if (!envRoot)
        {
            GameObject go = new GameObject("ZimboRainEnvironment (Runtime)");
            go.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
            envRoot = go.transform;
        }

        return envRoot;
    }

    private static void DestroyIfSet(Object obj)
    {
        if (obj)
            Destroy(obj);
    }

    private void LateUpdate()
    {
        if (!weather)
            weather = GetComponent<ZimboDayNightWeather>();

        mainCamera = Camera.main;

        if (!weather || !mainCamera)
            return;

        float rain = weather.RainLevel;
        float dt = Time.deltaTime;

        // Độ ướt: tăng theo cường độ mưa, khô dần khi tạnh.
        if (rain > 0.02f)
            wetness = Mathf.MoveTowards(wetness, 1f, dt * rain / wetUpSeconds);
        else
            wetness = Mathf.MoveTowards(wetness, 0f, dt / dryDownSeconds);

        UpdateFocus();
        UpdateDrops(rain);
        UpdatePuddles(rain);
    }

    // ---------------------------------------------------------------- Focus / ground

    private void UpdateFocus()
    {
        Transform cam = mainCamera.transform;
        Ray ray = new Ray(cam.position, cam.forward);

        if (Physics.Raycast(ray, out RaycastHit hit, 250f, surfaceMask, QueryTriggerInteraction.Ignore) &&
            hit.normal.y > 0.8f)
        {
            // Dò lại thẳng đứng để lấy cao độ mặt đất thật (tránh nóc vật thể).
            Vector3 top = hit.point + Vector3.up * 30f;
            if (Physics.Raycast(top, Vector3.down, out RaycastHit down, 60f, surfaceMask, QueryTriggerInteraction.Ignore))
            {
                float y = down.point.y;
                if (!hasGround || Mathf.Abs(y - groundY) < 1.5f || y < groundY)
                    groundY = hasGround ? Mathf.Lerp(groundY, y, 0.2f) : y;
                hasGround = true;
            }
        }

        // Giao tia nhìn của camera với mặt phẳng đất.
        Plane plane = new Plane(Vector3.up, new Vector3(0f, groundY, 0f));
        if (plane.Raycast(ray, out float enter) && enter < 400f)
            focus = ray.GetPoint(enter);
        else
            focus = new Vector3(cam.position.x, groundY, cam.position.z);
    }

    // ---------------------------------------------------------------- Drops / splash / ripple

    private void UpdateDrops(float rain)
    {
        if (rain <= 0.01f)
        {
            if (drops && drops.isEmitting)
                drops.Stop(true, ParticleSystemStopBehavior.StopEmitting);
            return;
        }

        if (!drops)
            CreateDropSystems();

        if (!drops)
            return;

        // Bù lượng gió: dời vùng sinh ngược chiều gió để giọt rơi xuống đúng vùng nhìn.
        float fallTime = dropSpawnHeight / dropFallSpeed;
        Vector3 windOffset = new Vector3(wind.x, 0f, wind.y) * fallTime;
        drops.transform.position = focus + Vector3.up * dropSpawnHeight - windOffset;

        Color tint = weather.LightTint;
        ParticleSystem.MainModule main = drops.main;
        main.startColor = Multiply(dropColor, tint);
        main.startLifetime = fallTime + 0.02f;

        ParticleSystem.VelocityOverLifetimeModule vel = drops.velocityOverLifetime;
        vel.x = wind.x;
        vel.y = -dropFallSpeed;
        vel.z = wind.y;

        ParticleSystem.ShapeModule shape = drops.shape;
        shape.scale = new Vector3(rainRadius * 2f, rainRadius * 2f, 0.01f);

        ParticleSystem.EmissionModule emission = drops.emission;
        emission.rateOverTime = dropsPerSecond * rain;

        if (splashes)
        {
            ParticleSystem.MainModule sm = splashes.main;
            sm.startColor = Multiply(splashColor, tint);
        }

        if (ripples)
        {
            ParticleSystem.MainModule rm = ripples.main;
            rm.startColor = Multiply(splashColor, tint);
        }

        if (!drops.isEmitting)
            drops.Play(true);
    }

    private static Color Multiply(Color c, Color tint)
    {
        return new Color(c.r * tint.r, c.g * tint.g, c.b * tint.b, c.a);
    }

    private void CreateDropSystems()
    {
        GameObject root = new GameObject("RainDrops");
        root.transform.SetParent(Root(), false);
        // Mặt Rectangle của Shape nằm ngang (song song mặt đất).
        root.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
        drops = root.AddComponent<ParticleSystem>();
        drops.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

        ParticleSystem.MainModule main = drops.main;
        main.loop = true;
        main.playOnAwake = false;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.startSpeed = 0f;
        main.startSize = dropWidth;
        main.startLifetime = dropSpawnHeight / dropFallSpeed;
        main.maxParticles = Mathf.Max(200, Mathf.CeilToInt(dropsPerSecond * (dropSpawnHeight / dropFallSpeed) * 1.3f));
        main.scalingMode = ParticleSystemScalingMode.Shape;

        ParticleSystem.ShapeModule shape = drops.shape;
        shape.shapeType = ParticleSystemShapeType.Rectangle;
        shape.scale = new Vector3(rainRadius * 2f, rainRadius * 2f, 0.01f);

        ParticleSystem.VelocityOverLifetimeModule vel = drops.velocityOverLifetime;
        vel.enabled = true;
        vel.space = ParticleSystemSimulationSpace.World;
        vel.x = wind.x;
        vel.y = -dropFallSpeed;
        vel.z = wind.y;

        if (dropCollision)
        {
            ParticleSystem.CollisionModule col = drops.collision;
            col.enabled = true;
            col.type = ParticleSystemCollisionType.World;
            col.mode = ParticleSystemCollisionMode.Collision3D;
            col.quality = ParticleSystemCollisionQuality.Medium;
            col.collidesWith = surfaceMask;
            col.maxCollisionShapes = 96;
            col.voxelSize = 0.5f;
            col.lifetimeLoss = 1f;
            col.bounce = 0f;
            col.dampen = 1f;
            col.enableDynamicColliders = false;
            col.radiusScale = 0.1f;
        }

        ParticleSystemRenderer renderer = root.GetComponent<ParticleSystemRenderer>();
        renderer.renderMode = ParticleSystemRenderMode.Stretch;
        renderer.lengthScale = dropLength / Mathf.Max(0.001f, dropWidth);
        renderer.velocityScale = 0f;
        dropMaterial = CreateParticleMaterial(null);
        renderer.sharedMaterial = dropMaterial;
        renderer.shadowCastingMode = ShadowCastingMode.Off;
        renderer.receiveShadows = false;

        // Hai hệ phụ để ở gốc không xoay, nên hướng bắn lên trên và vòng sóng nằm ngang đúng theo World.
        splashes = CreateSplashSystem(Root());
        ripples = CreateRippleSystem(Root());

        ParticleSystem.SubEmittersModule sub = drops.subEmitters;
        sub.enabled = true;
        sub.AddSubEmitter(ripples, ParticleSystemSubEmitterType.Death, ParticleSystemSubEmitterProperties.InheritNothing, rippleChance);
        sub.AddSubEmitter(splashes, ParticleSystemSubEmitterType.Death, ParticleSystemSubEmitterProperties.InheritNothing, splashChance);
    }

    private ParticleSystem CreateSplashSystem(Transform parent)
    {
        GameObject go = new GameObject("RainSplash");
        go.transform.SetParent(parent, false);
        ParticleSystem ps = go.AddComponent<ParticleSystem>();
        ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

        ParticleSystem.MainModule main = ps.main;
        main.loop = false;
        main.playOnAwake = false;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.startLifetime = new ParticleSystem.MinMaxCurve(0.18f, 0.32f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(1.2f, 2.6f);
        main.startSize = new ParticleSystem.MinMaxCurve(0.03f, 0.06f);
        main.gravityModifier = 0.9f;
        main.maxParticles = 1200;

        ParticleSystem.EmissionModule emission = ps.emission;
        emission.rateOverTime = 0f;
        emission.SetBursts(new[] { new ParticleSystem.Burst(0f, 2, 4) });

        ParticleSystem.ShapeModule shape = ps.shape;
        shape.shapeType = ParticleSystemShapeType.Cone;
        shape.angle = 35f;
        shape.radius = 0.02f;
        shape.alignToDirection = false;
        // Sub-emitter không kế thừa hướng: ép nón hướng lên trên theo World.
        shape.rotation = new Vector3(-90f, 0f, 0f);

        ParticleSystem.ColorOverLifetimeModule col = ps.colorOverLifetime;
        col.enabled = true;
        col.color = FadeGradient(1f, 0f);

        ParticleSystemRenderer renderer = go.GetComponent<ParticleSystemRenderer>();
        renderer.renderMode = ParticleSystemRenderMode.Billboard;
        splashMaterial = CreateParticleMaterial(SoftTexture());
        renderer.sharedMaterial = splashMaterial;
        renderer.shadowCastingMode = ShadowCastingMode.Off;
        renderer.receiveShadows = false;
        return ps;
    }

    private ParticleSystem CreateRippleSystem(Transform parent)
    {
        GameObject go = new GameObject("RainRipples");
        go.transform.SetParent(parent, false);
        ParticleSystem ps = go.AddComponent<ParticleSystem>();
        ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

        ParticleSystem.MainModule main = ps.main;
        main.loop = false;
        main.playOnAwake = false;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.startLifetime = new ParticleSystem.MinMaxCurve(rippleLifetime * 0.75f, rippleLifetime * 1.2f);
        main.startSpeed = 0f;
        main.startSize = new ParticleSystem.MinMaxCurve(rippleSize * 0.6f, rippleSize);
        main.maxParticles = 1500;

        ParticleSystem.EmissionModule emission = ps.emission;
        emission.rateOverTime = 0f;
        emission.SetBursts(new[] { new ParticleSystem.Burst(0f, 1) });

        ParticleSystem.ShapeModule shape = ps.shape;
        shape.enabled = false;

        ParticleSystem.SizeOverLifetimeModule size = ps.sizeOverLifetime;
        size.enabled = true;
        size.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(
            new Keyframe(0f, 0.08f, 0f, 3f), new Keyframe(1f, 1f, 0.4f, 0f)));

        ParticleSystem.ColorOverLifetimeModule col = ps.colorOverLifetime;
        col.enabled = true;
        col.color = FadeGradient(0.9f, 0f);

        ParticleSystemRenderer renderer = go.GetComponent<ParticleSystemRenderer>();
        // Nằm phẳng trên mặt đất, không quay theo camera.
        renderer.renderMode = ParticleSystemRenderMode.HorizontalBillboard;
        renderer.minParticleSize = 0f;
        rippleMaterial = CreateParticleMaterial(RingTexture());
        renderer.sharedMaterial = rippleMaterial;
        renderer.shadowCastingMode = ShadowCastingMode.Off;
        renderer.receiveShadows = false;
        return ps;
    }

    private static ParticleSystem.MinMaxGradient FadeGradient(float from, float to)
    {
        Gradient g = new Gradient();
        g.SetKeys(
            new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
            new[] { new GradientAlphaKey(from, 0f), new GradientAlphaKey(to, 1f) });
        return new ParticleSystem.MinMaxGradient(g);
    }

    private static Texture2D softTexture;

    /// <summary>
    /// Vật liệu hạt URP Particles/Unlit trong suốt dùng màu đỉnh (vertex color).
    /// Tự tạo riêng cho thời tiết để không phụ thuộc ZimboVfx (file đó đang được sửa ở việc khác).
    /// Dùng chung cho ZimboBloodMoonEnvironment.
    /// </summary>
    internal static Material CreateParticleMaterial(Texture2D texture)
    {
        Shader shader =
            Shader.Find("Universal Render Pipeline/Particles/Unlit") ??
            Shader.Find("Sprites/Default");

        Material material = new Material(shader) { name = "M_ZimboWeather_Particle (Runtime)" };
        material.SetFloat("_Surface", 1f);
        material.SetFloat("_Blend", 0f);
        material.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
        material.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
        material.SetFloat("_ZWrite", 0f);
        material.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
        material.renderQueue = (int)RenderQueue.Transparent;
        material.SetColor("_BaseColor", Color.white);

        if (texture)
        {
            if (material.HasProperty("_BaseMap"))
                material.SetTexture("_BaseMap", texture);
            if (material.HasProperty("_MainTex"))
                material.SetTexture("_MainTex", texture);
        }

        return material;
    }

    /// <summary>Chấm tròn mềm 32x32 cho tia nước, sương, tro tàn.</summary>
    internal static Texture2D SoftTexture()
    {
        if (softTexture)
            return softTexture;

        const int size = 32;
        softTexture = new Texture2D(size, size, TextureFormat.RGBA32, false)
        {
            name = "ZimboWeatherSoftDot",
            wrapMode = TextureWrapMode.Clamp,
            filterMode = FilterMode.Bilinear
        };

        for (int y = 0; y < size; y++)
        for (int x = 0; x < size; x++)
        {
            float dx = (x + 0.5f) / size * 2f - 1f;
            float dy = (y + 0.5f) / size * 2f - 1f;
            float a = Mathf.Clamp01(1f - Mathf.Sqrt(dx * dx + dy * dy));
            softTexture.SetPixel(x, y, new Color(1f, 1f, 1f, a * a));
        }

        softTexture.Apply();
        return softTexture;
    }

    /// <summary>Vòng tròn pixel 32x32 cho gợn sóng.</summary>
    private static Texture2D RingTexture()
    {
        if (ringTexture)
            return ringTexture;

        const int size = 32;
        ringTexture = new Texture2D(size, size, TextureFormat.RGBA32, false)
        {
            name = "ZimboRainRing",
            wrapMode = TextureWrapMode.Clamp,
            filterMode = FilterMode.Point
        };

        for (int y = 0; y < size; y++)
        for (int x = 0; x < size; x++)
        {
            float dx = (x + 0.5f) / size * 2f - 1f;
            float dy = (y + 0.5f) / size * 2f - 1f;
            float d = Mathf.Sqrt(dx * dx + dy * dy);
            float a = d > 0.78f && d < 0.95f ? 1f : (d > 0.62f && d <= 0.78f ? 0.35f : 0f);
            ringTexture.SetPixel(x, y, new Color(1f, 1f, 1f, a));
        }

        ringTexture.Apply();
        return ringTexture;
    }

    // ---------------------------------------------------------------- Puddles

    private void UpdatePuddles(float rain)
    {
        bool show = puddles && wetness > 0.01f && hasGround;

        if (!show)
        {
            HideAllPuddles();
            SetReflectionActive(false);
            return;
        }

        if (!EnsurePuddleMaterial())
        {
            SetReflectionActive(false);
            return;
        }

        if (Time.unscaledTime >= nextPuddleScan)
        {
            nextPuddleScan = Time.unscaledTime + 0.25f;
            ScanPuddles();
        }

        bool wantReflection = reflections && activePuddles > 0;
        SetReflectionActive(wantReflection);
        UpdatePuddleMaterial(rain);
    }

    private bool EnsurePuddleMaterial()
    {
        if (puddleMaterial)
            return true;

        Shader shader = Shader.Find(PuddleShaderName);
        if (!shader)
        {
            if (!puddleShaderMissingLogged)
            {
                puddleShaderMissingLogged = true;
                Debug.LogWarning("[Zimbo Rain] Không tìm thấy shader '" + PuddleShaderName +
                                 "'. Kiểm tra file Assets/_Project/Resources/Shaders/ZimboPuddle.shader.");
            }
            return false;
        }

        puddleMaterial = new Material(shader) { name = "M_ZimboPuddle (Runtime)", renderQueue = puddleRenderQueue };
        puddleMesh = BuildQuad();
        return true;
    }

    private static Mesh BuildQuad()
    {
        Mesh mesh = new Mesh { name = "ZimboPuddleQuad" };
        mesh.vertices = new[]
        {
            new Vector3(-0.5f, 0f, -0.5f), new Vector3(0.5f, 0f, -0.5f),
            new Vector3(-0.5f, 0f, 0.5f), new Vector3(0.5f, 0f, 0.5f)
        };
        mesh.uv = new[] { new Vector2(0, 0), new Vector2(1, 0), new Vector2(0, 1), new Vector2(1, 1) };
        mesh.normals = new[] { Vector3.up, Vector3.up, Vector3.up, Vector3.up };
        mesh.triangles = new[] { 0, 2, 1, 1, 2, 3 };
        mesh.RecalculateBounds();
        return mesh;
    }

    /// <summary>Kết quả dò mặt đất của một ô lưới vũng nước (tính một lần rồi giữ cố định).</summary>
    private struct PuddleCell
    {
        public bool Valid;
        public Vector3 Position;
        public Vector3 Scale;
    }

    private readonly Dictionary<long, PuddleCell> puddleCells = new Dictionary<long, PuddleCell>();
    private readonly List<KeyValuePair<float, PuddleCell>> visiblePuddles = new List<KeyValuePair<float, PuddleCell>>();

    /// <summary>
    /// Chọn các vũng quanh điểm camera nhìn.
    /// Chống nhấp nháy:
    /// - Mỗi ô chỉ dò mặt đất MỘT lần rồi lưu lại, nên vị trí/kích thước vũng không đổi giữa các lần quét
    ///   (trước đây dò lại mỗi 0.25 s theo cao độ mặt đất đang thay đổi, vũng bị bật/tắt liên tục).
    /// - Khi vượt số vũng tối đa, ưu tiên vũng gần nhất (trước đây cắt theo thứ tự duyệt ô,
    ///   camera dịch một chút là tập vũng ở mép đổi theo, gây chớp).
    /// </summary>
    private void ScanPuddles()
    {
        float cell = puddleCellSize;
        int minX = Mathf.FloorToInt((focus.x - puddleRadius) / cell);
        int maxX = Mathf.FloorToInt((focus.x + puddleRadius) / cell);
        int minZ = Mathf.FloorToInt((focus.z - puddleRadius) / cell);
        int maxZ = Mathf.FloorToInt((focus.z + puddleRadius) / cell);
        float r2 = puddleRadius * puddleRadius;

        // Giới hạn bộ nhớ đệm khi đi rất xa.
        if (puddleCells.Count > 6000)
            puddleCells.Clear();

        visiblePuddles.Clear();

        for (int cz = minZ; cz <= maxZ; cz++)
        for (int cx = minX; cx <= maxX; cx++)
        {
            long key = ((long)cx << 32) ^ (uint)cz;

            if (!puddleCells.TryGetValue(key, out PuddleCell info))
            {
                if (!TryBuildCell(cx, cz, out info))
                    continue; // Chunk chưa tải xong: không lưu, lần quét sau thử lại.
                puddleCells[key] = info;
            }

            if (!info.Valid)
                continue;

            float dx = info.Position.x - focus.x;
            float dz = info.Position.z - focus.z;
            float d2 = dx * dx + dz * dz;
            if (d2 > r2)
                continue;

            visiblePuddles.Add(new KeyValuePair<float, PuddleCell>(d2, info));
        }

        if (visiblePuddles.Count > maxPuddles)
            visiblePuddles.Sort((a, b) => a.Key.CompareTo(b.Key));

        int used = Mathf.Min(maxPuddles, visiblePuddles.Count);

        for (int i = 0; i < used; i++)
        {
            MeshRenderer puddle = GetPuddle(i);
            Transform t = puddle.transform;
            t.position = visiblePuddles[i].Value.Position;
            t.localScale = visiblePuddles[i].Value.Scale;
            puddle.enabled = true;
        }

        for (int i = used; i < puddlePool.Count; i++)
            if (puddlePool[i])
                puddlePool[i].enabled = false;

        activePuddles = used;
    }

    /// <summary>
    /// Dò mặt đất cho một ô. Trả về false nếu chưa có gì để dò (chunk chưa tải).
    /// Ô hợp lệ khi điểm giữa vũng nằm trên mặt phẳng ngang và gần bằng điểm thấp nhất
    /// của 5 tia dò quanh đó (tức là mặt đất, không phải nóc container/mái nhà).
    /// </summary>
    private bool TryBuildCell(int cx, int cz, out PuddleCell info)
    {
        info = new PuddleCell();
        uint h = Hash((uint)cx, (uint)cz);
        if (ToUnit(h) > puddleChance)
            return true; // Ô không có vũng: lưu luôn là không hợp lệ.

        float cell = puddleCellSize;
        float jx = ToUnit(Hash(h, 11u));
        float jz = ToUnit(Hash(h, 23u));
        float size = Mathf.Lerp(puddleSizeRange.x, puddleSizeRange.y, ToUnit(Hash(h, 37u)));
        float aspect = Mathf.Lerp(0.65f, 1.35f, ToUnit(Hash(h, 51u)));
        float x = (cx + 0.15f + jx * 0.7f) * cell;
        float z = (cz + 0.15f + jz * 0.7f) * cell;
        float top = groundY + 40f;

        if (!Physics.Raycast(new Vector3(x, top, z), Vector3.down, out RaycastHit hit, 80f,
                surfaceMask, QueryTriggerInteraction.Ignore))
            return false;

        float lowest = hit.point.y;
        float r = size * 0.5f;
        Vector3[] offsets = { new Vector3(r, 0f, 0f), new Vector3(-r, 0f, 0f), new Vector3(0f, 0f, r), new Vector3(0f, 0f, -r) };

        foreach (Vector3 o in offsets)
        {
            if (Physics.Raycast(new Vector3(x + o.x, top, z + o.z), Vector3.down, out RaycastHit h2, 80f,
                    surfaceMask, QueryTriggerInteraction.Ignore) && h2.normal.y > 0.9f)
                lowest = Mathf.Min(lowest, h2.point.y);
        }

        info.Valid = hit.normal.y > 0.9f && hit.point.y - lowest < groundHeightTolerance;
        info.Position = new Vector3(x, hit.point.y + puddleHeightOffset, z);
        info.Scale = new Vector3(size * aspect, 1f, size / aspect);
        return true;
    }

    private MeshRenderer GetPuddle(int index)
    {
        while (puddlePool.Count <= index)
        {
            GameObject go = new GameObject("Puddle");
            go.transform.SetParent(Root(), false);
            go.AddComponent<MeshFilter>().sharedMesh = puddleMesh;
            MeshRenderer mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = puddleMaterial;
            mr.shadowCastingMode = ShadowCastingMode.Off;
            mr.receiveShadows = false;
            mr.lightProbeUsage = LightProbeUsage.Off;
            mr.reflectionProbeUsage = ReflectionProbeUsage.Off;
            mr.enabled = false;
            puddlePool.Add(mr);
        }

        return puddlePool[index];
    }

    private void HideAllPuddles()
    {
        if (activePuddles == 0)
            return;

        for (int i = 0; i < puddlePool.Count; i++)
            if (puddlePool[i])
                puddlePool[i].enabled = false;

        activePuddles = 0;
    }

    private void UpdatePuddleMaterial(float rain)
    {
        float night = weather.NightLevel;
        float blood = weather.BloodLevel;
        float cloud = weather.CloudLevel;
        Color tint = weather.LightTint;

        Color sky = Color.Lerp(skyDay, skyNight, night);
        sky = Color.Lerp(sky, skyBloodMoon, blood);
        sky = Color.Lerp(sky, sky * 0.55f, cloud * 0.6f);

        Color moon = Color.Lerp(moonColor, bloodMoonColor, blood);
        float moonVisible = Mathf.Clamp01(night * 1.4f - 0.2f) * (1f - cloud * 0.75f);
        moon.a = moonVisible;

        // Đặt mặt trăng ở hướng mà các vũng hơi phía trên giữa màn hình sẽ "nhìn thấy".
        Vector3 r0 = Vector3.Reflect(mainCamera.transform.forward, Vector3.up);
        Vector3 flat = new Vector3(r0.x, 0f, r0.z);
        if (flat.sqrMagnitude < 1e-4f)
            flat = Vector3.forward;
        flat.Normalize();
        float elevation = Mathf.Asin(Mathf.Clamp(r0.y, -1f, 1f)) * Mathf.Rad2Deg - 7f;
        elevation = Mathf.Clamp(elevation, 10f, 85f) * Mathf.Deg2Rad;
        Vector3 moonDir = flat * Mathf.Cos(elevation) + Vector3.up * Mathf.Sin(elevation);

        Material m = puddleMaterial;
        m.renderQueue = puddleRenderQueue;
        m.SetFloat(WetnessId, wetness);
        m.SetFloat(RainLevelId, rain);
        m.SetFloat(PixelsPerUnitId, pixelsPerUnit);
        m.SetColor(WaterColorId, Multiply(waterColor, tint));
        m.SetColor(SkyColorId, sky);
        m.SetColor(MoonColorId, moon);
        m.SetVector(MoonDirId, new Vector4(moonDir.x, moonDir.y, moonDir.z, Mathf.Cos(moonAngularSize * Mathf.Deg2Rad)));
        m.SetFloat(ReflStrengthId, reflectionStrength);
        m.SetFloat(DistortId, rippleDistortion);
        m.SetFloat(OpacityId, puddleOpacity);
        m.SetFloat(WetDarkenId, wetEdgeDarken);
        m.SetColor(RippleColorId, Multiply(splashColor, tint));
        m.SetColor(LightTintId, tint);
        m.SetFloat(HasReflId, reflectionActive && reflectionTexture ? 1f : 0f);
        if (reflectionTexture)
            m.SetTexture(ReflTexId, reflectionTexture);

        if (reflectionCamera)
            reflectionCamera.backgroundColor = new Color(sky.r, sky.g, sky.b, 0f);
    }

    private static uint Hash(uint x, uint y)
    {
        uint h = x * 374761393u + y * 668265263u + 0x9E3779B9u;
        h = (h ^ (h >> 13)) * 1274126177u;
        return h ^ (h >> 16);
    }

    private static float ToUnit(uint h) => (h & 0xFFFFFF) / 16777215f;

    // ---------------------------------------------------------------- Planar reflection

    private void SetReflectionActive(bool active)
    {
        if (active && !reflectionCamera)
            CreateReflectionCamera();

        reflectionActive = active && reflectionCamera;

        if (reflectionCamera && reflectionCamera.enabled != reflectionActive)
            reflectionCamera.enabled = reflectionActive;
    }

    private void CreateReflectionCamera()
    {
        GameObject go = new GameObject("PuddleReflectionCamera");
        go.transform.SetParent(Root(), false);
        reflectionCamera = go.AddComponent<Camera>();
        reflectionCamera.enabled = false;
        reflectionCamera.clearFlags = CameraClearFlags.SolidColor;
        reflectionCamera.backgroundColor = new Color(0f, 0f, 0f, 0f);
        reflectionCamera.allowHDR = false;
        reflectionCamera.allowMSAA = false;
        reflectionCamera.useOcclusionCulling = false;

        if (!go.TryGetComponent(out UniversalAdditionalCameraData data))
            data = go.AddComponent<UniversalAdditionalCameraData>();
        data.renderType = CameraRenderType.Base;
        data.renderPostProcessing = false;
        data.renderShadows = false;
        data.requiresColorOption = CameraOverrideOption.Off;
        data.requiresDepthOption = CameraOverrideOption.Off;
        data.antialiasing = AntialiasingMode.None;
    }

    private void EnsureReflectionTexture(Camera main)
    {
        int w = Mathf.Max(16, Mathf.RoundToInt(main.pixelWidth * reflectionResolution));
        int h = Mathf.Max(16, Mathf.RoundToInt(main.pixelHeight * reflectionResolution));

        if (reflectionTexture && reflectionTexture.width == w && reflectionTexture.height == h)
            return;

        if (reflectionTexture)
        {
            reflectionCamera.targetTexture = null;
            reflectionTexture.Release();
            Destroy(reflectionTexture);
        }

        reflectionTexture = new RenderTexture(w, h, 24, RenderTextureFormat.ARGB32)
        {
            name = "ZimboPuddleReflection",
            // Bilinear: ảnh nửa độ phân giải lọc Point bị "rung" từng điểm ảnh khi camera di chuyển (nhấp nháy).
            filterMode = FilterMode.Bilinear,
            wrapMode = TextureWrapMode.Clamp,
            useMipMap = false
        };
        reflectionTexture.Create();
        reflectionCamera.targetTexture = reflectionTexture;
    }

    private void OnBeginContextRendering(ScriptableRenderContext context, List<Camera> cameras)
    {
        if (!reflectionActive || !reflectionCamera)
            return;

        Camera main = Camera.main;
        if (!main)
            return;

        EnsureReflectionTexture(main);

        float planeY = groundY + puddleHeightOffset;

        reflectionCamera.cullingMask = reflectionMask;
        reflectionCamera.orthographic = main.orthographic;
        reflectionCamera.orthographicSize = main.orthographicSize;
        reflectionCamera.fieldOfView = main.fieldOfView;
        reflectionCamera.nearClipPlane = main.nearClipPlane;
        reflectionCamera.farClipPlane = main.farClipPlane;
        reflectionCamera.aspect = main.aspect;
        reflectionCamera.depth = main.depth - 5f;

        Transform mt = main.transform;
        Vector3 pos = mt.position;
        Vector3 reflectedPos = new Vector3(pos.x, 2f * planeY - pos.y, pos.z);
        Vector3 fwd = Vector3.Reflect(mt.forward, Vector3.up);
        Vector3 up = Vector3.Reflect(mt.up, Vector3.up);
        reflectionCamera.transform.SetPositionAndRotation(reflectedPos, Quaternion.LookRotation(fwd, up));

        Matrix4x4 reflection = ReflectionMatrix(new Vector4(0f, 1f, 0f, -planeY));
        reflectionCamera.worldToCameraMatrix = main.worldToCameraMatrix * reflection;

        // Cắt bỏ mọi thứ nằm dưới mặt nước bằng ma trận chiếu xiên.
        Vector4 clipPlane = CameraSpacePlane(reflectionCamera, new Vector3(0f, planeY, 0f), Vector3.up, 0.03f);
        reflectionCamera.projectionMatrix = main.projectionMatrix;
        reflectionCamera.projectionMatrix = reflectionCamera.CalculateObliqueMatrix(clipPlane);
    }

    private void OnBeginCameraRendering(ScriptableRenderContext context, Camera cam)
    {
        // Ảnh gương lật thứ tự đỉnh, phải đảo culling khi vẽ camera phản chiếu.
        if (cam != reflectionCamera)
            return;

        GL.invertCulling = true;

        // Không vẽ chính các vũng nước vào ảnh phản chiếu (tránh vừa đọc vừa ghi cùng một texture).
        for (int i = 0; i < activePuddles && i < puddlePool.Count; i++)
            if (puddlePool[i])
                puddlePool[i].forceRenderingOff = true;
    }

    private void OnEndCameraRendering(ScriptableRenderContext context, Camera cam)
    {
        if (cam != reflectionCamera)
            return;

        GL.invertCulling = false;

        for (int i = 0; i < puddlePool.Count; i++)
            if (puddlePool[i])
                puddlePool[i].forceRenderingOff = false;
    }

    private static Vector4 CameraSpacePlane(Camera cam, Vector3 pos, Vector3 normal, float offset)
    {
        Matrix4x4 m = cam.worldToCameraMatrix;
        Vector3 cpos = m.MultiplyPoint(pos + normal * offset);
        Vector3 cnormal = m.MultiplyVector(normal).normalized;
        return new Vector4(cnormal.x, cnormal.y, cnormal.z, -Vector3.Dot(cpos, cnormal));
    }

    private static Matrix4x4 ReflectionMatrix(Vector4 plane)
    {
        Matrix4x4 r = Matrix4x4.identity;
        r.m00 = 1f - 2f * plane.x * plane.x;
        r.m01 = -2f * plane.x * plane.y;
        r.m02 = -2f * plane.x * plane.z;
        r.m03 = -2f * plane.w * plane.x;

        r.m10 = -2f * plane.y * plane.x;
        r.m11 = 1f - 2f * plane.y * plane.y;
        r.m12 = -2f * plane.y * plane.z;
        r.m13 = -2f * plane.w * plane.y;

        r.m20 = -2f * plane.z * plane.x;
        r.m21 = -2f * plane.z * plane.y;
        r.m22 = 1f - 2f * plane.z * plane.z;
        r.m23 = -2f * plane.w * plane.z;

        r.m30 = 0f;
        r.m31 = 0f;
        r.m32 = 0f;
        r.m33 = 1f;
        return r;
    }
}
