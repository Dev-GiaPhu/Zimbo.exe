using UnityEngine;
using UnityEngine.Rendering;

/// <summary>
/// Hiệu ứng hạt dùng chung, nhẹ và không cần prefab:
/// - Debris: khối vuông nhỏ văng ra, rơi xuống và nảy trên mặt
///   đất (mảnh gỗ, kim loại, máu kiểu pixel), kèm chút bụi.
/// - Dust: bụi mềm phồng lên, xoáy nhẹ rồi tan.
/// - Sparkle: ngôi sao 4 cánh lấp lánh bay lên (mở thùng, nhặt đồ, lên cấp).
/// - Glow: quầng sáng cộng màu (chớp sáng, vệt sáng).
/// - Sparks: tia lửa kéo dài theo hướng bay.
///
/// Mỗi loại dùng MỘT ParticleSystem cho cả World (Emit theo
/// tham số), nên phát hàng trăm lần cũng không tạo rác.
/// Dedicated Server không phát hiệu ứng.
///
/// Vật liệu: Resources/VFX/M_ZimboVfx_Debris, M_ZimboVfx_Soft
/// (tạo bằng Tools/Zimbo/Props). Thiếu thì tự tạo lúc chạy.
/// Vật liệu Glow/Star (cộng màu) luôn tự tạo lúc chạy.
/// </summary>
public static class ZimboVfx
{
    private const string DebrisMaterialPath = "VFX/M_ZimboVfx_Debris";
    private const string SoftMaterialPath = "VFX/M_ZimboVfx_Soft";

    private static ParticleSystem debris;
    private static ParticleSystem dust;
    private static ParticleSystem sparkle;
    private static ParticleSystem glow;
    private static ParticleSystem sparks;
    private static Transform groundPlane;

    private static Mesh cubeMesh;
    private static Texture2D softTexture;
    private static Texture2D starTexture;
    private static Material glowMaterial;
    private static Material starMaterial;

    /// <summary>Tắt toàn bộ hiệu ứng hạt (cài đặt đồ họa thấp).</summary>
    public static bool Enabled = true;

    /// <summary>Hệ số số lượng hạt (0..2).</summary>
    public static float Density = 1f;

    /// <summary>Màu vàng chuẩn của tiền (đồng xu, tia lấp lánh).</summary>
    public static readonly Color CoinGold = new Color(1f, 0.82f, 0.25f, 1f);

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

    private static bool SystemsUnavailable
    {
        get
        {
#if UNITY_EDITOR
            return forceParticleSystemUnavailableForCoverage;
#else
            return false;
#endif
        }
    }

    private static int Scaled(int count, int min = 1)
    {
        return Mathf.Max(min, Mathf.RoundToInt(count * Density));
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

        count = Scaled(count);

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

            // Phân bố kích thước lệch về mảnh nhỏ, thỉnh thoảng có mảnh to.
            // Mảnh to bay chậm hơn, mảnh nhỏ văng xa hơn.
            float sizeRoll = Random.value;
            float sizeScale = Mathf.Lerp(0.5f, 1.6f, sizeRoll * sizeRoll);

            emit.position = position + Random.insideUnitSphere * 0.15f;
            emit.velocity = dir * force * Random.Range(0.55f, 1.2f) / Mathf.Sqrt(sizeScale);
            emit.startSize = size * sizeScale;
            emit.rotation3D = Random.insideUnitSphere * 180f;
            emit.angularVelocity3D = Random.insideUnitSphere * 720f;
            emit.startLifetime = Random.Range(0.9f, 1.6f);
            emit.startColor = PickColor(palette, new Color(0.55f, 0.38f, 0.22f, 1f));

            system.Emit(emit, 1);
        }

        // Vụ vỡ lớn có thêm chút bụi cùng tông màu.
        if (count >= 4)
        {
            Color dustColor = PickColor(palette, new Color(0.55f, 0.5f, 0.45f, 1f));
            dustColor = Color.Lerp(dustColor, new Color(0.6f, 0.57f, 0.52f), 0.6f);
            dustColor.a = 0.55f;
            Dust(position, dustColor, Mathf.Clamp(count / 4, 1, 6), size * 4f, force * 0.25f);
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

        count = Scaled(count);

        ParticleSystem.EmitParams emit = new ParticleSystem.EmitParams();

        for (int i = 0; i < count; i++)
        {
            Vector3 dir = Random.insideUnitSphere;
            dir.y = Mathf.Abs(dir.y) * 0.5f;

            emit.position = position + dir * 0.2f;
            emit.velocity = dir * spread * Random.Range(0.6f, 1.3f) + Vector3.up * Random.Range(0.3f, 0.7f);
            emit.startSize = size * Random.Range(0.6f, 1.3f);
            emit.startLifetime = Random.Range(0.6f, 1.1f);
            emit.rotation = Random.Range(0f, 360f);
            emit.angularVelocity = Random.Range(-90f, 90f);

            Color c = color;
            float shade = Random.Range(0.85f, 1.1f);
            c.r *= shade;
            c.g *= shade;
            c.b *= shade;
            c.a *= Random.Range(0.5f, 0.85f);
            emit.startColor = c;

            system.Emit(emit, 1);
        }
    }

    /// <summary>Ngôi sao lấp lánh bay lên, kèm vài chấm sáng nhỏ.</summary>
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

        count = Scaled(count);

        ParticleSystem.EmitParams emit = new ParticleSystem.EmitParams();

        for (int i = 0; i < count; i++)
        {
            Vector2 ring = Random.insideUnitCircle * radius;

            emit.position = position + new Vector3(ring.x, Random.Range(0f, 0.3f), ring.y);
            emit.velocity = new Vector3(ring.x * 1.2f, Random.Range(1.2f, 2.8f), ring.y * 1.2f);
            // Ảnh sao có cánh dài, cần to hơn chấm tròn cũ để đọc rõ.
            emit.startSize = size * Random.Range(1.6f, 2.8f);
            emit.startLifetime = Random.Range(0.55f, 1.05f);
            emit.rotation = Random.Range(-15f, 15f);
            emit.angularVelocity = Random.Range(-120f, 120f);
            emit.startColor = Color.Lerp(color, Color.white, Random.Range(0.1f, 0.55f));

            system.Emit(emit, 1);
        }

        // Chấm sáng tròn nhỏ để khối lấp lánh dày hơn.
        Glow(position + Vector3.up * 0.15f, color, Mathf.Max(1, count / 2), radius, size * 1.4f, 1.6f, 0.5f);
    }

    /// <summary>Cột sáng xoắn bốc thẳng lên (hiệu ứng lên cấp).</summary>
    public static void Pillar(Vector3 position, Color color, int count = 60, float height = 4f)
    {
        if (!CanPlay || count <= 0)
            return;

        ParticleSystem system = GetSparkle();

        if (!system)
            return;

        count = Scaled(count);
        ParticleSystem.EmitParams emit = new ParticleSystem.EmitParams();

        for (int i = 0; i < count; i++)
        {
            // Rải theo góc vàng để vòng xoắn đều, không lặp.
            float angle = i * 2.399963f;
            float r = Random.Range(0.25f, 0.45f);
            Vector3 radial = new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle));
            Vector3 tangent = new Vector3(-radial.z, 0f, radial.x);
            float life = Random.Range(0.6f, 1.1f);

            emit.position = position + radial * r + Vector3.up * Random.Range(0f, 0.4f);
            emit.velocity = tangent * Random.Range(0.8f, 1.6f) + radial * 0.15f +
                Vector3.up * (height / life * Random.Range(0.7f, 1.1f));
            emit.startSize = Random.Range(0.14f, 0.32f);
            emit.startLifetime = life;
            emit.rotation = Random.Range(-20f, 20f);
            emit.angularVelocity = Random.Range(-180f, 180f);
            emit.startColor = Color.Lerp(color, Color.white, Random.Range(0.2f, 0.7f));

            system.Emit(emit, 1);
        }

        // Quầng sáng ở chân cột, tia lửa vọt lên và chấm sáng bay theo.
        Flash(position + Vector3.up * 0.3f, color, 2.4f, 0.35f);
        Sparks(position + Vector3.up * 0.2f, color, Mathf.Max(4, count / 6), height * 1.6f, Vector3.up, 0.45f);
        Glow(position + Vector3.up * 0.2f, color, Mathf.Max(4, count / 3), 0.5f, 0.22f, height * 0.6f, 0.9f);
    }

    /// <summary>Vòng sóng lan ra trên mặt đất (hai lớp + chớp sáng ở tâm).</summary>
    public static void Shockwave(Vector3 position, Color color, float radius = 3f, int count = 48)
    {
        if (!CanPlay || count <= 0)
            return;

        ParticleSystem system = GetSparkle();

        if (!system)
            return;

        count = Scaled(count, 8);
        ParticleSystem.EmitParams emit = new ParticleSystem.EmitParams();
        float life = 0.55f;
        float offset = Random.Range(0f, Mathf.PI * 2f);

        for (int i = 0; i < count; i++)
        {
            float angle = offset + i * Mathf.PI * 2f / count;
            Vector3 dir = new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle));

            emit.position = position + dir * 0.3f + Vector3.up * 0.15f;
            emit.velocity = dir * (radius / life) + Vector3.up * 0.4f;
            emit.startSize = Random.Range(0.16f, 0.3f);
            emit.startLifetime = life;
            emit.rotation = angle * Mathf.Rad2Deg;
            emit.angularVelocity = 0f;
            emit.startColor = Color.Lerp(color, Color.white, 0.3f);

            system.Emit(emit, 1);
        }

        // Lớp trong: quầng mềm lan chậm hơn tạo cảm giác "sóng dày".
        ParticleSystem soft = GetGlow();

        if (soft)
        {
            int inner = Mathf.Max(8, count / 2);
            float innerLife = 0.7f;

            for (int i = 0; i < inner; i++)
            {
                float angle = offset + (i + 0.5f) * Mathf.PI * 2f / inner;
                Vector3 dir = new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle));
                Color c = color;
                c.a = 0.55f;

                emit.position = position + dir * 0.2f + Vector3.up * 0.1f;
                emit.velocity = dir * (radius * 0.7f / innerLife);
                emit.startSize = Random.Range(0.5f, 0.8f);
                emit.startLifetime = innerLife;
                emit.rotation = 0f;
                emit.angularVelocity = 0f;
                emit.startColor = c;

                soft.Emit(emit, 1);
            }
        }

        Flash(position + Vector3.up * 0.3f, color, radius * 0.9f, 0.25f);
    }

    /// <summary>Chớp sáng tròn ngắn (trúng, nhặt, nổ nhỏ).</summary>
    public static void Flash(Vector3 position, Color color, float size = 1.5f, float life = 0.22f)
    {
        if (!CanPlay || size <= 0f)
            return;

        ParticleSystem system = GetGlow();

        if (!system)
            return;

        ParticleSystem.EmitParams emit = new ParticleSystem.EmitParams
        {
            position = position,
            velocity = Vector3.zero,
            startSize = size,
            startLifetime = Mathf.Max(0.05f, life),
            startColor = Color.Lerp(color, Color.white, 0.35f)
        };

        system.Emit(emit, 1);

        // Lõi trắng nhỏ hơn cho cảm giác "nóng".
        emit.startSize = size * 0.45f;
        emit.startLifetime = Mathf.Max(0.05f, life * 0.7f);
        emit.startColor = new Color(1f, 1f, 1f, 0.9f);
        system.Emit(emit, 1);
    }

    /// <summary>
    /// Chấm sáng tròn cộng màu bay lên/tỏa ra.
    /// rise: vận tốc bay lên; life: thời gian sống trung bình.
    /// </summary>
    public static void Glow(
        Vector3 position,
        Color color,
        int count = 6,
        float radius = 0.3f,
        float size = 0.15f,
        float rise = 1f,
        float life = 0.6f)
    {
        if (!CanPlay || count <= 0)
            return;

        ParticleSystem system = GetGlow();

        if (!system)
            return;

        count = Scaled(count);
        ParticleSystem.EmitParams emit = new ParticleSystem.EmitParams();

        for (int i = 0; i < count; i++)
        {
            Vector3 offset = Random.insideUnitSphere * radius;

            emit.position = position + offset;
            emit.velocity = offset * 1.5f + Vector3.up * rise * Random.Range(0.6f, 1.2f);
            emit.startSize = size * Random.Range(0.6f, 1.3f);
            emit.startLifetime = life * Random.Range(0.7f, 1.3f);
            emit.startColor = Color.Lerp(color, Color.white, Random.Range(0f, 0.4f));

            system.Emit(emit, 1);
        }
    }

    /// <summary>Một chấm sáng đơn (vệt đuôi, hạt dẫn đường).</summary>
    public static void GlowDot(Vector3 position, Color color, float size, float life, Vector3 velocity = default)
    {
        if (!CanPlay || size <= 0f)
            return;

        ParticleSystem system = GetGlow();

        if (!system)
            return;

        ParticleSystem.EmitParams emit = new ParticleSystem.EmitParams
        {
            position = position,
            velocity = velocity,
            startSize = size,
            startLifetime = Mathf.Max(0.05f, life),
            startColor = color
        };

        system.Emit(emit, 1);
    }

    /// <summary>
    /// Tia lửa kéo dài theo hướng bay.
    /// direction = zero: tỏa đều (thiên lên trên); spread 0..1: độ loe quanh hướng.
    /// </summary>
    public static void Sparks(
        Vector3 position,
        Color color,
        int count = 10,
        float speed = 6f,
        Vector3 direction = default,
        float spread = 1f)
    {
        if (!CanPlay || count <= 0)
            return;

        ParticleSystem system = GetSparks();

        if (!system)
            return;

        count = Scaled(count);
        bool directed = direction.sqrMagnitude > 0.0001f;
        Vector3 axis = directed ? direction.normalized : Vector3.up;
        ParticleSystem.EmitParams emit = new ParticleSystem.EmitParams();

        for (int i = 0; i < count; i++)
        {
            Vector3 dir;

            if (directed)
            {
                dir = axis + Random.insideUnitSphere * Mathf.Clamp01(spread);
            }
            else
            {
                dir = Random.onUnitSphere;
                dir.y = Mathf.Abs(dir.y) * 0.8f + 0.1f;
            }

            if (dir.sqrMagnitude < 0.0001f)
                dir = axis;

            emit.position = position;
            emit.velocity = dir.normalized * speed * Random.Range(0.5f, 1.15f);
            emit.startSize = Random.Range(0.05f, 0.09f);
            emit.startLifetime = Random.Range(0.25f, 0.5f);
            emit.startColor = Color.Lerp(color, Color.white, Random.Range(0.3f, 0.75f));

            system.Emit(emit, 1);
        }
    }

    /// <summary>Combo lên cấp: cột sáng xoắn + sóng + sao lấp lánh.</summary>
    public static void LevelUp(Vector3 position, Color color)
    {
        if (!CanPlay)
            return;

        Pillar(position, color, 70, 4.5f);
        Shockwave(position, color, 2.6f, 40);
        Sparkle(position + Vector3.up * 1.2f, color, 18, 0.9f, 0.1f);
    }

    /// <summary>Combo tiền: chớp vàng + tia lửa + sao lấp lánh.</summary>
    public static void CoinBurst(Vector3 position, int count = 10)
    {
        if (!CanPlay || count <= 0)
            return;

        Flash(position, CoinGold, 1.1f, 0.2f);
        Sparks(position, CoinGold, Mathf.Max(3, count / 2), 4.5f);
        Sparkle(position, CoinGold, count, 0.35f, 0.08f);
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

            if (Application.isPlaying)
                Object.DontDestroyOnLoad(root);
        }

        return root.transform;
    }

    private static ParticleSystem GetDebris()
    {
        if (debris)
            return debris;

        if (SystemsUnavailable)
            return null;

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
        collision.bounce = new ParticleSystem.MinMaxCurve(0.2f, 0.45f);
        collision.dampen = new ParticleSystem.MinMaxCurve(0.35f, 0.6f);
        collision.lifetimeLoss = 0f;
        collision.radiusScale = 0.5f;

        // Chậm dần sau khi nảy để mảnh vỡ nằm yên thay vì trượt.
        ParticleSystem.LimitVelocityOverLifetimeModule limit = debris.limitVelocityOverLifetime;
        limit.enabled = true;
        limit.drag = 0.6f;
        limit.multiplyDragByParticleSize = false;
        limit.multiplyDragByParticleVelocity = true;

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

        if (SystemsUnavailable)
            return null;

        dust = CreateSystem("Dust", LoadMaterial(SoftMaterialPath, true), 400);

        ParticleSystem.MainModule main = dust.main;
        main.gravityModifier = -0.05f;

        // Phồng nhanh rồi chậm lại (ease-out), không phình đều.
        ParticleSystem.SizeOverLifetimeModule size = dust.sizeOverLifetime;
        size.enabled = true;
        size.size = new ParticleSystem.MinMaxCurve(
            1f,
            new AnimationCurve(
                new Keyframe(0f, 0.35f, 0f, 4f),
                new Keyframe(0.35f, 1.15f),
                new Keyframe(1f, 1.7f)
            )
        );

        // Hiện lên nhanh, sẫm dần và tan.
        ParticleSystem.ColorOverLifetimeModule color = dust.colorOverLifetime;
        color.enabled = true;

        Gradient fade = new Gradient();
        fade.SetKeys(
            new[]
            {
                new GradientColorKey(Color.white, 0f),
                new GradientColorKey(new Color(0.8f, 0.78f, 0.75f), 1f)
            },
            new[]
            {
                new GradientAlphaKey(0f, 0f),
                new GradientAlphaKey(1f, 0.12f),
                new GradientAlphaKey(0.6f, 0.55f),
                new GradientAlphaKey(0f, 1f)
            }
        );
        color.color = fade;

        ParticleSystem.VelocityOverLifetimeModule drag = dust.velocityOverLifetime;
        drag.enabled = false;

        ParticleSystem.LimitVelocityOverLifetimeModule limit = dust.limitVelocityOverLifetime;
        limit.enabled = true;
        limit.drag = 3f;

        // Xoáy nhẹ như khói thật.
        ParticleSystem.NoiseModule noise = dust.noise;
        noise.enabled = true;
        noise.strength = 0.35f;
        noise.frequency = 0.8f;
        noise.scrollSpeed = 0.4f;
        noise.quality = ParticleSystemNoiseQuality.Low;

        return dust;
    }

    private static ParticleSystem GetSparkle()
    {
        if (sparkle)
            return sparkle;

        if (SystemsUnavailable)
            return null;

        sparkle = CreateSystem("Sparkle", GetStarMaterial(), 600);

        ParticleSystem.MainModule main = sparkle.main;
        main.gravityModifier = 0.25f;

        // Bật lên to rồi co nhỏ, kèm nhấp nháy (twinkle).
        ParticleSystem.SizeOverLifetimeModule size = sparkle.sizeOverLifetime;
        size.enabled = true;
        size.size = new ParticleSystem.MinMaxCurve(
            1f,
            new AnimationCurve(
                new Keyframe(0f, 0.2f),
                new Keyframe(0.12f, 1.15f),
                new Keyframe(0.3f, 0.75f),
                new Keyframe(0.45f, 1f),
                new Keyframe(0.65f, 0.6f),
                new Keyframe(1f, 0f)
            )
        );

        ParticleSystem.ColorOverLifetimeModule color = sparkle.colorOverLifetime;
        color.enabled = true;

        Gradient fade = new Gradient();
        fade.SetKeys(
            new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
            new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(1f, 0.6f), new GradientAlphaKey(0f, 1f) }
        );
        color.color = fade;

        // Bay chậm dần cho cảm giác lơ lửng.
        ParticleSystem.LimitVelocityOverLifetimeModule limit = sparkle.limitVelocityOverLifetime;
        limit.enabled = true;
        limit.drag = 1.5f;

        ParticleSystem.NoiseModule noise = sparkle.noise;
        noise.enabled = true;
        noise.strength = 0.6f;
        noise.frequency = 1.2f;
        noise.scrollSpeed = 0.8f;
        noise.quality = ParticleSystemNoiseQuality.Low;

        return sparkle;
    }

    private static ParticleSystem GetGlow()
    {
        if (glow)
            return glow;

        if (SystemsUnavailable)
            return null;

        glow = CreateSystem("Glow", GetGlowMaterial(), 800);

        ParticleSystem.SizeOverLifetimeModule size = glow.sizeOverLifetime;
        size.enabled = true;
        size.size = new ParticleSystem.MinMaxCurve(
            1f,
            new AnimationCurve(new Keyframe(0f, 0.6f), new Keyframe(0.15f, 1f), new Keyframe(1f, 0.1f))
        );

        ParticleSystem.ColorOverLifetimeModule color = glow.colorOverLifetime;
        color.enabled = true;

        Gradient fade = new Gradient();
        fade.SetKeys(
            new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
            new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(0.7f, 0.4f), new GradientAlphaKey(0f, 1f) }
        );
        color.color = fade;

        ParticleSystem.LimitVelocityOverLifetimeModule limit = glow.limitVelocityOverLifetime;
        limit.enabled = true;
        limit.drag = 2f;

        return glow;
    }

    private static ParticleSystem GetSparks()
    {
        if (sparks)
            return sparks;

        if (SystemsUnavailable)
            return null;

        sparks = CreateSystem("Sparks", GetGlowMaterial(), 400);

        ParticleSystem.MainModule main = sparks.main;
        main.gravityModifier = 1.4f;

        ParticleSystemRenderer renderer = sparks.GetComponent<ParticleSystemRenderer>();
        renderer.renderMode = ParticleSystemRenderMode.Stretch;
        renderer.velocityScale = 0.06f;
        renderer.lengthScale = 2f;

        ParticleSystem.SizeOverLifetimeModule size = sparks.sizeOverLifetime;
        size.enabled = true;
        size.size = new ParticleSystem.MinMaxCurve(
            1f,
            new AnimationCurve(new Keyframe(0f, 1f), new Keyframe(1f, 0f))
        );

        ParticleSystem.LimitVelocityOverLifetimeModule limit = sparks.limitVelocityOverLifetime;
        limit.enabled = true;
        limit.drag = 2.5f;

        return sparks;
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

    /// <summary>
    /// Như CreateSoftSystem nhưng dùng vật liệu cộng màu (phát sáng).
    /// Trả về null trên Dedicated Server.
    /// </summary>
    public static ParticleSystem CreateGlowSystem(string name, int maxParticles)
    {
        if (!CanPlay)
            return null;

        ParticleSystem system = CreateSystem(name, GetGlowMaterial(), maxParticles);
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

    private static Material GetGlowMaterial()
    {
        if (!glowMaterial)
            glowMaterial = CreateGlowMaterial(GetSoftTexture());

        return glowMaterial;
    }

    private static Material GetStarMaterial()
    {
        if (!starMaterial)
        {
            starMaterial = CreateGlowMaterial(GetStarTexture());
            starMaterial.name = "M_ZimboVfx_Star";
        }

        return starMaterial;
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

    /// <summary>
    /// Vật liệu hạt cộng màu (Additive): sáng rực trên nền tối,
    /// dùng cho chớp sáng, sao lấp lánh, tia lửa và viên XP.
    /// </summary>
    public static Material CreateGlowMaterial(Texture2D texture)
    {
        Shader shader =
            Shader.Find("Universal Render Pipeline/Particles/Unlit") ??
            Shader.Find("Sprites/Default");

        Material material = new Material(shader)
        {
            name = "M_ZimboVfx_Glow"
        };

        material.SetFloat("_Surface", 1f);
        material.SetFloat("_Blend", 2f); // URP: 2 = Additive
        material.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
        material.SetFloat("_DstBlend", (float)BlendMode.One);
        material.SetFloat("_SrcBlendAlpha", (float)BlendMode.One);
        material.SetFloat("_DstBlendAlpha", (float)BlendMode.One);
        material.SetFloat("_ZWrite", 0f);
        material.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
        material.renderQueue = (int)RenderQueue.Transparent + 10;

        if (texture)
            material.SetTexture("_BaseMap", texture);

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

    /// <summary>
    /// Ảnh ngôi sao 4 cánh 64x64 (lõi tròn sáng + 4 tia mảnh + quầng mờ)
    /// cho hiệu ứng lấp lánh.
    /// </summary>
    public static Texture2D GetStarTexture()
    {
        if (starTexture)
            return starTexture;

        const int size = 64;

        starTexture = new Texture2D(size, size, TextureFormat.RGBA32, false)
        {
            name = "Zimbo Star Particle",
            wrapMode = TextureWrapMode.Clamp,
            filterMode = FilterMode.Bilinear
        };

        Color[] pixels = new Color[size * size];

        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                pixels[y * size + x] = new Color(1f, 1f, 1f, StarAlpha(x, y, size));
            }
        }

        starTexture.SetPixels(pixels);
        starTexture.Apply();

        return starTexture;
    }

    private static float StarAlpha(int x, int y, int size)
    {
        float dx = ((x + 0.5f) / size - 0.5f) * 2f;
        float dy = ((y + 0.5f) / size - 0.5f) * 2f;
        float ax = Mathf.Abs(dx);
        float ay = Mathf.Abs(dy);
        float d = Mathf.Sqrt(dx * dx + dy * dy);

        // Lõi tròn sáng.
        float core = Mathf.Clamp01(1f - d * 2.2f);
        core *= core;

        // Quầng mờ quanh lõi.
        float halo = Mathf.Clamp01(1f - d);
        halo = halo * halo * 0.3f;

        // 4 tia: mảnh dần ra ngoài.
        float rayH = Mathf.Clamp01(1f - ay / Mathf.Max(0.001f, 0.16f * (1f - ax))) * (1f - ax);
        float rayV = Mathf.Clamp01(1f - ax / Mathf.Max(0.001f, 0.16f * (1f - ay))) * (1f - ay);
        float rays = Mathf.Max(rayH, rayV);
        rays = Mathf.Clamp01(rays * rays * 1.4f);

        return Mathf.Clamp01(Mathf.Max(core, Mathf.Max(rays, halo)));
    }
}
