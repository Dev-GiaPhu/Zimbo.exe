using UnityEngine;
using UnityEngine.Rendering;

/// <summary>
/// Hiệu ứng hạt dùng chung, nhẹ và không cần prefab:
/// - Debris: khối vuông nhỏ văng ra, rơi xuống và nảy trên mặt
///   đất (mảnh gỗ, kim loại, máu kiểu pixel).
/// - Dust: bụi mềm phồng lên rồi tan.
/// - Sparkle: chấm sáng bay lên (mở thùng, nhặt đồ, lên cấp).
///
/// Mỗi loại dùng MỘT ParticleSystem cho cả World (Emit theo
/// tham số), nên phát hàng trăm lần cũng không tạo rác.
/// Dedicated Server không phát hiệu ứng.
///
/// Vật liệu: Resources/VFX/M_ZimboVfx_Debris, M_ZimboVfx_Soft
/// (tạo bằng Tools/Zimbo/Props). Thiếu thì tự tạo lúc chạy.
/// </summary>
public static class ZimboVfx
{
    private const string DebrisMaterialPath = "VFX/M_ZimboVfx_Debris";
    private const string SoftMaterialPath = "VFX/M_ZimboVfx_Soft";

    private static ParticleSystem debris;
    private static ParticleSystem dust;
    private static ParticleSystem sparkle;
    private static Transform groundPlane;

    private static Mesh cubeMesh;
    private static Texture2D softTexture;

    /// <summary>Tắt toàn bộ hiệu ứng hạt (cài đặt đồ họa thấp).</summary>
    public static bool Enabled = true;

    /// <summary>Hệ số số lượng hạt (0..2).</summary>
    public static float Density = 1f;

#if UNITY_EDITOR
    // Editor-only hooks let headless tests exercise emissions and null-system
    // guards. These fields are absent from player builds.
    private static bool forceCanPlayForCoverage;
    private static bool forceParticleSystemUnavailableForCoverage;
#endif

    private static bool CanPlay
    {
        get
        {
#if UNITY_EDITOR
            if (forceCanPlayForCoverage)
                return true;
#endif
#if UNITY_SERVER
            return false;
#else
            return Enabled && Application.isPlaying && !Application.isBatchMode;
#endif
        }
    }

    // ==================================================
    // API
    // ==================================================

    /// <summary>
    /// Mảnh vỡ khối vuông văng tung tóe.
    /// groundY: độ cao mặt đất để mảnh vỡ nảy lại.
    /// </summary>
    public static void Debris(
        Vector3 position,
        Color[] palette,
        int count,
        float force = 4f,
        float size = 0.12f,
        float groundY = float.NaN,
        Vector3 pushDirection = default)
    {
        if (!CanPlay || count <= 0)
            return;

        ParticleSystem system = GetDebris();

        if (!system)
            return;

        if (float.IsNaN(groundY))
            groundY = position.y - 0.5f;

        groundPlane.position = new Vector3(0f, groundY, 0f);

        count = Mathf.Max(1, Mathf.RoundToInt(count * Density));

        Vector3 push = pushDirection;
        push.y = 0f;

        if (push.sqrMagnitude > 0.0001f)
            push = push.normalized;

        ParticleSystem.EmitParams emit = new ParticleSystem.EmitParams();

        for (int i = 0; i < count; i++)
        {
            Vector3 dir = Random.insideUnitSphere;
            dir.y = Mathf.Abs(dir.y) * 1.4f + 0.35f;
            dir = (dir.normalized + push * 0.6f).normalized;

            emit.position = position + Random.insideUnitSphere * 0.15f;
            emit.velocity = dir * force * Random.Range(0.55f, 1.2f);
            emit.startSize = size * Random.Range(0.6f, 1.4f);
            emit.rotation3D = Random.insideUnitSphere * 180f;
            emit.angularVelocity3D = Random.insideUnitSphere * 720f;
            emit.startLifetime = Random.Range(0.9f, 1.6f);
            emit.startColor = PickColor(palette, new Color(0.55f, 0.38f, 0.22f, 1f));

            system.Emit(emit, 1);
        }
    }

    /// <summary>Bụi mềm phồng ra (vỡ, đáp đất, lăn).</summary>
    public static void Dust(
        Vector3 position,
        Color color,
        int count = 8,
        float size = 0.6f,
        float spread = 1.2f)
    {
        if (!CanPlay || count <= 0)
            return;

        ParticleSystem system = GetDust();

        if (!system)
            return;

        count = Mathf.Max(1, Mathf.RoundToInt(count * Density));

        ParticleSystem.EmitParams emit = new ParticleSystem.EmitParams();

        for (int i = 0; i < count; i++)
        {
            Vector3 dir = Random.insideUnitSphere;
            dir.y = Mathf.Abs(dir.y) * 0.5f;

            emit.position = position + dir * 0.2f;
            emit.velocity = dir * spread * Random.Range(0.4f, 1f) + Vector3.up * 0.4f;
            emit.startSize = size * Random.Range(0.6f, 1.3f);
            emit.startLifetime = Random.Range(0.5f, 0.9f);
            emit.rotation = Random.Range(0f, 360f);

            Color c = color;
            c.a *= Random.Range(0.5f, 0.85f);
            emit.startColor = c;

            system.Emit(emit, 1);
        }
    }

    /// <summary>Chấm sáng bay lên lấp lánh.</summary>
    public static void Sparkle(
        Vector3 position,
        Color color,
        int count = 12,
        float radius = 0.5f,
        float size = 0.09f)
    {
        if (!CanPlay || count <= 0)
            return;

        ParticleSystem system = GetSparkle();

        if (!system)
            return;

        count = Mathf.Max(1, Mathf.RoundToInt(count * Density));

        ParticleSystem.EmitParams emit = new ParticleSystem.EmitParams();

        for (int i = 0; i < count; i++)
        {
            Vector2 ring = Random.insideUnitCircle * radius;

            emit.position = position + new Vector3(ring.x, Random.Range(0f, 0.3f), ring.y);
            emit.velocity = new Vector3(ring.x * 0.6f, Random.Range(1.2f, 2.6f), ring.y * 0.6f);
            emit.startSize = size * Random.Range(0.7f, 1.4f);
            emit.startLifetime = Random.Range(0.5f, 1f);
            emit.startColor = Color.Lerp(color, Color.white, Random.Range(0f, 0.5f));

            system.Emit(emit, 1);
        }
    }

    /// <summary>Cột sáng bốc thẳng lên (hiệu ứng lên cấp).</summary>
    public static void Pillar(Vector3 position, Color color, int count = 60, float height = 4f)
    {
        if (!CanPlay || count <= 0)
            return;

        ParticleSystem system = GetSparkle();

        if (!system)
            return;

        count = Mathf.Max(1, Mathf.RoundToInt(count * Density));
        ParticleSystem.EmitParams emit = new ParticleSystem.EmitParams();

        for (int i = 0; i < count; i++)
        {
            Vector2 ring = Random.insideUnitCircle * 0.35f;
            float life = Random.Range(0.6f, 1.1f);

            emit.position = position + new Vector3(ring.x, Random.Range(0f, 0.4f), ring.y);
            emit.velocity = new Vector3(ring.x * 0.3f, height / life * Random.Range(0.7f, 1.1f), ring.y * 0.3f);
            emit.startSize = Random.Range(0.08f, 0.2f);
            emit.startLifetime = life;
            emit.startColor = Color.Lerp(color, Color.white, Random.Range(0.2f, 0.7f));

            system.Emit(emit, 1);
        }
    }

    /// <summary>Vòng sóng lan ra trên mặt đất.</summary>
    public static void Shockwave(Vector3 position, Color color, float radius = 3f, int count = 48)
    {
        if (!CanPlay || count <= 0)
            return;

        ParticleSystem system = GetSparkle();

        if (!system)
            return;

        count = Mathf.Max(8, Mathf.RoundToInt(count * Density));
        ParticleSystem.EmitParams emit = new ParticleSystem.EmitParams();
        float life = 0.55f;

        for (int i = 0; i < count; i++)
        {
            float angle = i * Mathf.PI * 2f / count;
            Vector3 dir = new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle));

            emit.position = position + dir * 0.3f + Vector3.up * 0.15f;
            emit.velocity = dir * (radius / life) + Vector3.up * 0.4f;
            emit.startSize = Random.Range(0.12f, 0.22f);
            emit.startLifetime = life;
            emit.startColor = Color.Lerp(color, Color.white, 0.3f);

            system.Emit(emit, 1);
        }
    }

    private static Color PickColor(Color[] palette, Color fallback)
    {
        Color c = palette != null && palette.Length > 0
            ? palette[Random.Range(0, palette.Length)]
            : fallback;

        // Lệch sáng tối nhẹ để mảnh vỡ không đều màu.
        float shade = Random.Range(0.8f, 1.1f);
        c.r *= shade;
        c.g *= shade;
        c.b *= shade;
        c.a = 1f;

        return c;
    }

    // ==================================================
    // TẠO HỆ THỐNG HẠT
    // ==================================================

    private static Transform Root()
    {
        GameObject root = GameObject.Find("Zimbo VFX");

        if (!root)
        {
            root = new GameObject("Zimbo VFX");
            Object.DontDestroyOnLoad(root);
        }

        return root.transform;
    }

    private static ParticleSystem GetDebris()
    {
        if (debris)
            return debris;

#if UNITY_EDITOR
        if (forceParticleSystemUnavailableForCoverage)
            return null;
#endif

        debris = CreateSystem("Debris", LoadMaterial(DebrisMaterialPath, false), 600);

        ParticleSystem.MainModule main = debris.main;
        main.gravityModifier = 2.2f;
        main.startRotation3D = true;

        ParticleSystemRenderer renderer = debris.GetComponent<ParticleSystemRenderer>();
        renderer.renderMode = ParticleSystemRenderMode.Mesh;
        renderer.mesh = GetCubeMesh();
        renderer.alignment = ParticleSystemRenderSpace.Local;
        renderer.shadowCastingMode = ShadowCastingMode.Off;

        // Mặt đất ảo: mảnh vỡ nảy và nằm lại một chút.
        groundPlane = new GameObject("Ground Plane").transform;
        groundPlane.SetParent(debris.transform, false);

        ParticleSystem.CollisionModule collision = debris.collision;
        collision.enabled = true;
        collision.type = ParticleSystemCollisionType.Planes;
        collision.SetPlane(0, groundPlane);
        collision.bounce = 0.35f;
        collision.dampen = 0.45f;
        collision.lifetimeLoss = 0f;
        collision.radiusScale = 0.5f;

        // Thu nhỏ dần ở cuối đời để biến mất gọn.
        ParticleSystem.SizeOverLifetimeModule size = debris.sizeOverLifetime;
        size.enabled = true;
        size.size = new ParticleSystem.MinMaxCurve(
            1f,
            new AnimationCurve(
                new Keyframe(0f, 1f),
                new Keyframe(0.75f, 1f),
                new Keyframe(1f, 0f)
            )
        );

        return debris;
    }

    private static ParticleSystem GetDust()
    {
        if (dust)
            return dust;

#if UNITY_EDITOR
        if (forceParticleSystemUnavailableForCoverage)
            return null;
#endif

        dust = CreateSystem("Dust", LoadMaterial(SoftMaterialPath, true), 400);

        ParticleSystem.MainModule main = dust.main;
        main.gravityModifier = -0.05f;

        ParticleSystem.SizeOverLifetimeModule size = dust.sizeOverLifetime;
        size.enabled = true;
        size.size = new ParticleSystem.MinMaxCurve(
            1f,
            new AnimationCurve(new Keyframe(0f, 0.5f), new Keyframe(1f, 1.6f))
        );

        ParticleSystem.ColorOverLifetimeModule color = dust.colorOverLifetime;
        color.enabled = true;

        Gradient fade = new Gradient();
        fade.SetKeys(
            new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
            new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(0f, 1f) }
        );
        color.color = fade;

        ParticleSystem.VelocityOverLifetimeModule drag = dust.velocityOverLifetime;
        drag.enabled = false;

        ParticleSystem.LimitVelocityOverLifetimeModule limit = dust.limitVelocityOverLifetime;
        limit.enabled = true;
        limit.drag = 3f;

        return dust;
    }

    private static ParticleSystem GetSparkle()
    {
        if (sparkle)
            return sparkle;

#if UNITY_EDITOR
        if (forceParticleSystemUnavailableForCoverage)
            return null;
#endif

        sparkle = CreateSystem("Sparkle", LoadMaterial(SoftMaterialPath, true), 400);

        ParticleSystem.MainModule main = sparkle.main;
        main.gravityModifier = 0.25f;

        ParticleSystem.SizeOverLifetimeModule size = sparkle.sizeOverLifetime;
        size.enabled = true;
        size.size = new ParticleSystem.MinMaxCurve(
            1f,
            new AnimationCurve(new Keyframe(0f, 1f), new Keyframe(1f, 0f))
        );

        return sparkle;
    }

    /// <summary>
    /// Tạo một ParticleSystem mềm (billboard) để script tự điều khiển
    /// từng hạt bằng SetParticles (ví dụ: viên XP bay về Player).
    /// Trả về null trên Dedicated Server.
    /// </summary>
    public static ParticleSystem CreateSoftSystem(string name, int maxParticles)
    {
        if (!CanPlay)
            return null;

        ParticleSystem system = CreateSystem(name, LoadMaterial(SoftMaterialPath, true), maxParticles);
        ParticleSystem.MainModule main = system.main;
        main.startLifetime = 9999f;
        return system;
    }

    private static ParticleSystem CreateSystem(string name, Material material, int maxParticles)
    {
        GameObject go = new GameObject("VFX " + name);
        go.transform.SetParent(Root(), false);

        ParticleSystem system = go.AddComponent<ParticleSystem>();
        system.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

        ParticleSystem.MainModule main = system.main;
        main.loop = false;
        main.playOnAwake = false;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.maxParticles = maxParticles;
        main.startSpeed = 0f;
        main.scalingMode = ParticleSystemScalingMode.Hierarchy;

        ParticleSystem.EmissionModule emission = system.emission;
        emission.enabled = false;

        ParticleSystem.ShapeModule shape = system.shape;
        shape.enabled = false;

        ParticleSystemRenderer renderer = go.GetComponent<ParticleSystemRenderer>();
        renderer.sharedMaterial = material;
        renderer.renderMode = ParticleSystemRenderMode.Billboard;
        renderer.shadowCastingMode = ShadowCastingMode.Off;
        renderer.receiveShadows = false;

        system.Play();

        return system;
    }

    private static Mesh GetCubeMesh()
    {
        if (!cubeMesh)
            cubeMesh = Resources.GetBuiltinResource<Mesh>("Cube.fbx");

        return cubeMesh;
    }

    private static Material LoadMaterial(string path, bool soft)
    {
        Material material = Resources.Load<Material>(path);

        if (material)
            return material;

        // Dự phòng khi chưa tạo vật liệu bằng công cụ Editor.
        return CreateParticleMaterial(soft, GetSoftTexture());
    }

    /// <summary>
    /// Vật liệu hạt URP Unlit dùng màu đỉnh (vertex color).
    /// soft = true: trong suốt, dùng ảnh tròn mềm.
    /// Công cụ Editor cũng gọi hàm này để tạo asset.
    /// </summary>
    public static Material CreateParticleMaterial(bool soft, Texture2D texture)
    {
        Shader shader =
            Shader.Find("Universal Render Pipeline/Particles/Unlit") ??
            Shader.Find("Sprites/Default");

        Material material = new Material(shader)
        {
            name = soft ? "M_ZimboVfx_Soft" : "M_ZimboVfx_Debris"
        };

        if (soft)
        {
            material.SetFloat("_Surface", 1f);
            material.SetFloat("_Blend", 0f);
            material.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
            material.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
            material.SetFloat("_ZWrite", 0f);
            material.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            material.renderQueue = (int)RenderQueue.Transparent;

            if (texture)
                material.SetTexture("_BaseMap", texture);
        }
        else
        {
            material.SetFloat("_Surface", 0f);
            material.SetFloat("_ZWrite", 1f);
            material.renderQueue = (int)RenderQueue.Geometry;
        }

        material.SetColor("_BaseColor", Color.white);

        return material;
    }

    /// <summary>Ảnh tròn mềm 32x32 cho bụi và chấm sáng.</summary>
    public static Texture2D GetSoftTexture()
    {
        if (softTexture)
            return softTexture;

        const int size = 32;

        softTexture = new Texture2D(size, size, TextureFormat.RGBA32, false)
        {
            name = "Zimbo Soft Particle",
            wrapMode = TextureWrapMode.Clamp,
            filterMode = FilterMode.Bilinear
        };

        Color[] pixels = new Color[size * size];

        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float dx = (x + 0.5f) / size - 0.5f;
                float dy = (y + 0.5f) / size - 0.5f;
                float d = Mathf.Sqrt(dx * dx + dy * dy) * 2f;
                float a = Mathf.Clamp01(1f - d);

                pixels[y * size + x] = new Color(1f, 1f, 1f, a * a);
            }
        }

        softTexture.SetPixels(pixels);
        softTexture.Apply();

        return softTexture;
    }
}
