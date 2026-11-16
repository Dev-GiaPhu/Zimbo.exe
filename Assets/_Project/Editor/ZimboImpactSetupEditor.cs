
#if UNITY_EDITOR

using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

public static class ZimboImpactSetupEditor
{
    private const string Folder =
        "Assets/_Project/Prefabs/Combat/Impacts/V3";

    // Tỷ lệ tổng thể của hiệu ứng.
    private const float OverallScale = 1.8f;

    private enum ImpactKind
    {
        Default,
        Zimbo,
        Ground,
        Wood,
        Metal,
        Stone
    }

    private enum TextureKind
    {
        Soft,
        Shard,
        Streak,
        Drop
    }

    [MenuItem("Tools/Zimbo/Generate Material Impacts V3")]
    private static void Generate()
    {
        if (EditorApplication.isPlaying)
            return;

        EnsureFolder(Folder);

        Texture2D softTexture = CreateTexture(TextureKind.Soft);
        Texture2D shardTexture = CreateTexture(TextureKind.Shard);
        Texture2D streakTexture = CreateTexture(TextureKind.Streak);
        Texture2D dropTexture = CreateTexture(TextureKind.Drop);

        Material soft = CreateMaterial("Soft", softTexture);
        Material shard = CreateMaterial("Shard", shardTexture);
        Material streak = CreateMaterial("Streak", streakTexture);
        Material drop = CreateMaterial("Drop", dropTexture);

        if (!soft || !shard || !streak || !drop)
            return;

        ParticleSystem defaultFX = CreatePrefab(
            ImpactKind.Default, soft, shard, streak, drop);

        ParticleSystem zimboFX = CreatePrefab(
            ImpactKind.Zimbo, soft, shard, streak, drop);

        ParticleSystem groundFX = CreatePrefab(
            ImpactKind.Ground, soft, shard, streak, drop);

        ParticleSystem woodFX = CreatePrefab(
            ImpactKind.Wood, soft, shard, streak, drop);

        ParticleSystem metalFX = CreatePrefab(
            ImpactKind.Metal, soft, shard, streak, drop);

        ParticleSystem stoneFX = CreatePrefab(
            ImpactKind.Stone, soft, shard, streak, drop);

        AssignManager(
            defaultFX, zimboFX, groundFX,
            woodFX, metalFX, stoneFX);

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();

        Debug.Log(
            "[Zimbo Impact V3] Đã tạo hiệu ứng " +
            "riêng theo vật liệu và gán vào Manager.");

        EditorUtility.DisplayDialog(
            "Zimbo Impact V3",
            "Đã tạo 6 prefab tại:\n" + Folder +
            "\n\nChỉ Metal có Fast Sparks.\n" +
            "Các vật liệu còn lại dùng hiệu ứng riêng.\n" +
            "Hãy lưu Scene trước khi Play.",
            "OK");
    }

    [MenuItem(
        "Tools/Zimbo/Generate Material Impacts V3", true)]
    private static bool CanGenerate()
    {
        return !EditorApplication.isPlayingOrWillChangePlaymode;
    }

    // =====================================
    // MATERIAL-SPECIFIC PREFABS
    // =====================================

    private static ParticleSystem CreatePrefab(
        ImpactKind kind,
        Material soft,
        Material shard,
        Material streak,
        Material drop)
    {
        string name = "PF_ImpactV3_" + kind;
        string path = Folder + "/" + name + ".prefab";

        // Tạo ở V3 để không ghi đè V1/V2.
        // V3 đã có thì giữ chỉnh sửa thủ công.
        GameObject existing =
            AssetDatabase.LoadAssetAtPath<GameObject>(path);

        if (existing)
            return existing.GetComponent<ParticleSystem>();

        GameObject root = new GameObject(name);

        try
        {
            ParticleSystem core =
                root.AddComponent<ParticleSystem>();

            Color flashColor = GetFlashColor(kind);

            Configure(
                core, soft, flashColor,
                2, 0.10f, 0.19f,
                0.15f, 0.26f,
                0.05f, 0.3f,
                0f, 0.02f,
                45f, false, 1f);

            switch (kind)
            {
                case ImpactKind.Metal:
                    // Chỉ kim loại có TIA LỬA.
                    CreateLayer(
                        root, "Metal_Fast_Sparks",
                        streak,
                        new Color(1f, 0.78f, 0.22f, 1f),
                        18,
                        0.19f, 0.38f,
                        0.045f, 0.09f,
                        3.8f, 7.5f,
                        0.15f, 0.23f,
                        78f,
                        true, 3.5f);

                    CreateLayer(
                        root, "Metal_Fragments",
                        shard,
                        new Color(0.70f, 0.72f, 0.73f, 1f),
                        5,
                        0.28f, 0.48f,
                        0.075f, 0.14f,
                        1.2f, 2.7f,
                        0.18f, 0.17f,
                        70f,
                        false, 1f);
                    break;

                case ImpactKind.Zimbo:
                    // Không có sparks hoặc dăm gỗ.
                    CreateLayer(
                        root, "Zimbo_Red_Droplets",
                        drop,
                        new Color(0.55f, 0.07f, 0.08f, 1f),
                        12,
                        0.28f, 0.53f,
                        0.09f, 0.18f,
                        0.8f, 2.0f,
                        0.18f, 0.15f,
                        75f,
                        false, 1f);

                    CreateLayer(
                        root, "Zimbo_Soft_Hit",
                        soft,
                        new Color(0.45f, 0.09f, 0.10f, 0.55f),
                        4,
                        0.16f, 0.28f,
                        0.17f, 0.30f,
                        0.2f, 0.75f,
                        0.12f, 0.15f,
                        70f,
                        false, 1f);
                    break;

                case ImpactKind.Wood:
                    // Dăm gỗ, không có tia sáng.
                    CreateLayer(
                        root, "Wood_Splinters",
                        shard,
                        new Color(0.42f, 0.24f, 0.11f, 1f),
                        15,
                        0.3f, 0.62f,
                        0.09f, 0.18f,
                        1.1f, 3.0f,
                        0.25f, 0.2f,
                        74f,
                        false, 1f);

                    CreateLayer(
                        root, "Wood_Dust",
                        soft,
                        new Color(0.45f, 0.35f, 0.22f, 0.65f),
                        9,
                        0.45f, 0.80f,
                        0.23f, 0.44f,
                        0.25f, 0.95f,
                        0.20f, 0.4f,
                        82f,
                        false, 1f);
                    break;

                case ImpactKind.Stone:
                    // Mảnh đá và bụi xám.
                    CreateLayer(
                        root, "Stone_Fragments",
                        shard,
                        new Color(0.51f, 0.53f, 0.55f, 1f),
                        17,
                        0.32f, 0.59f,
                        0.09f, 0.20f,
                        1.2f, 2.9f,
                        0.22f, 0.22f,
                        80f,
                        false, 1f);

                    CreateLayer(
                        root, "Stone_Dust",
                        soft,
                        new Color(0.50f, 0.51f, 0.50f, 0.62f),
                        13,
                        0.50f, 0.95f,
                        0.28f, 0.54f,
                        0.22f, 0.90f,
                        0.24f, 0.43f,
                        86f,
                        false, 1f);
                    break;

                case ImpactKind.Ground:
                    // Bụi đất + vài hạt đất nhỏ.
                    CreateLayer(
                        root, "Ground_Soil",
                        shard,
                        new Color(0.40f, 0.31f, 0.21f, 1f),
                        7,
                        0.32f, 0.56f,
                        0.07f, 0.15f,
                        0.65f, 1.7f,
                        0.24f, 0.17f,
                        75f,
                        false, 1f);

                    CreateLayer(
                        root, "Ground_Dust",
                        soft,
                        new Color(0.50f, 0.43f, 0.33f, 0.65f),
                        16,
                        0.55f, 1.0f,
                        0.28f, 0.58f,
                        0.20f, 0.95f,
                        0.3f, 0.4f,
                        88f,
                        false, 1f);
                    break;

                default:
                    // Mặc định cũng KHÔNG có sparks.
                    CreateLayer(
                        root, "Default_Fragments",
                        shard,
                        new Color(0.57f, 0.51f, 0.41f, 1f),
                        7,
                        0.3f, 0.5f,
                        0.08f, 0.15f,
                        0.8f, 1.8f,
                        0.19f, 0.2f,
                        75f,
                        false, 1f);

                    CreateLayer(
                        root, "Default_Dust",
                        soft,
                        new Color(0.49f, 0.47f, 0.42f, 0.55f),
                        8,
                        0.40f, 0.75f,
                        0.20f, 0.39f,
                        0.20f, 0.72f,
                        0.17f, 0.3f,
                        80f,
                        false, 1f);
                    break;
            }

            GameObject saved =
                PrefabUtility.SaveAsPrefabAsset(root, path);

            return saved
                ? saved.GetComponent<ParticleSystem>()
                : null;
        }
        finally
        {
            Object.DestroyImmediate(root);
        }
    }

    private static Color GetFlashColor(ImpactKind kind)
    {
        switch (kind)
        {
            case ImpactKind.Metal:
                return new Color(1f, 0.88f, 0.49f, 0.9f);

            case ImpactKind.Zimbo:
                return new Color(0.62f, 0.10f, 0.11f, 0.65f);

            case ImpactKind.Wood:
                return new Color(0.51f, 0.33f, 0.17f, 0.75f);

            case ImpactKind.Stone:
                return new Color(0.67f, 0.68f, 0.67f, 0.75f);

            case ImpactKind.Ground:
                return new Color(0.55f, 0.46f, 0.33f, 0.65f);

            default:
                return new Color(0.75f, 0.68f, 0.51f, 0.65f);
        }
    }

    private static void CreateLayer(
        GameObject root,
        string name,
        Material material,
        Color color,
        int count,
        float minLife,
        float maxLife,
        float minSize,
        float maxSize,
        float minSpeed,
        float maxSpeed,
        float radius,
        float gravity,
        float angle,
        bool stretched,
        float stretchLength)
    {
        GameObject child = new GameObject(name);

        child.transform.SetParent(
            root.transform, false);

        ParticleSystem ps =
            child.AddComponent<ParticleSystem>();

        Configure(
            ps, material, color, count,
            minLife, maxLife,
            minSize, maxSize,
            minSpeed, maxSpeed,
            gravity, radius,
            angle, stretched, stretchLength);
    }

    // =====================================
    // PARTICLE SETTINGS
    // =====================================

    private static void Configure(
        ParticleSystem ps,
        Material material,
        Color color,
        int count,
        float minLife,
        float maxLife,
        float minSize,
        float maxSize,
        float minSpeed,
        float maxSpeed,
        float gravity,
        float radius,
        float angle,
        bool stretched,
        float stretchLength)
    {
        var main = ps.main;

        main.duration = 1f;
        main.loop = false;
        main.playOnAwake = false;
        main.stopAction = ParticleSystemStopAction.None;

        main.simulationSpace =
            ParticleSystemSimulationSpace.World;

        main.startLifetime =
            new ParticleSystem.MinMaxCurve(
                minLife, maxLife);

        main.startSpeed =
            new ParticleSystem.MinMaxCurve(
                minSpeed, maxSpeed);

        main.startSize =
            new ParticleSystem.MinMaxCurve(
                minSize * OverallScale,
                maxSize * OverallScale);

        main.startColor = color;
        main.gravityModifier = gravity;
        main.maxParticles = Mathf.Max(24, count * 2);

        var emission = ps.emission;

        emission.enabled = true;
        emission.rateOverTime = 0f;
        emission.rateOverDistance = 0f;

        emission.SetBursts(new[]
        {
            new ParticleSystem.Burst(
                0f, (short)count)
        });

        var shape = ps.shape;

        shape.enabled = true;
        shape.shapeType = ParticleSystemShapeType.Cone;
        shape.angle = angle;
        shape.radius = radius * OverallScale;

        // Particle phát theo local +Y.
        shape.rotation = new Vector3(-90f, 0f, 0f);

        var overLife = ps.colorOverLifetime;
        overLife.enabled = true;

        Gradient fade = new Gradient();

        fade.SetKeys(
            new[]
            {
                new GradientColorKey(Color.white, 0f),
                new GradientColorKey(Color.white, 1f)
            },
            new[]
            {
                new GradientAlphaKey(1f, 0f),
                new GradientAlphaKey(0.9f, 0.35f),
                new GradientAlphaKey(0f, 1f)
            });

        overLife.color =
            new ParticleSystem.MinMaxGradient(fade);

        var sizes = ps.sizeOverLifetime;
        sizes.enabled = true;

        sizes.size =
            new ParticleSystem.MinMaxCurve(
                1f,
                new AnimationCurve(
                    new Keyframe(0f, 0.75f),
                    new Keyframe(0.40f, 1f),
                    new Keyframe(1f, stretched ? 0.2f : 1.25f)
                )
            );

        ParticleSystemRenderer renderer =
            ps.GetComponent<ParticleSystemRenderer>();

        renderer.sharedMaterial = material;
        renderer.sortingOrder = 0;

        renderer.renderMode = stretched
            ? ParticleSystemRenderMode.Stretch
            : ParticleSystemRenderMode.Billboard;

        if (stretched)
        {
            renderer.lengthScale = stretchLength;
            renderer.velocityScale = 0.30f;
            renderer.cameraVelocityScale = 0f;
        }

        ps.Stop(
            true,
            ParticleSystemStopBehavior.StopEmittingAndClear);
    }

    // =====================================
    // PROCEDURAL TEXTURES
    // =====================================

    private static Texture2D CreateTexture(TextureKind kind)
    {
        string path =
            Folder + "/T_ImpactV3_" + kind + ".asset";

        Texture2D existing =
            AssetDatabase.LoadAssetAtPath<Texture2D>(path);

        if (existing)
            return existing;

        const int width = 128;
        const int height = 128;

        Texture2D texture = new Texture2D(
            width, height, TextureFormat.RGBA32, true);

        texture.name = "T_ImpactV3_" + kind;
        texture.wrapMode = TextureWrapMode.Clamp;
        texture.filterMode = FilterMode.Bilinear;

        Color[] pixels = new Color[width * height];

        for (int y = 0; y < height; y++)
        {
            for (int x = 0; x < width; x++)
            {
                float u = (x + 0.5f) / width;
                float v = (y + 0.5f) / height;

                float px = u * 2f - 1f;
                float py = v * 2f - 1f;
                float alpha = 0f;

                switch (kind)
                {
                    case TextureKind.Soft:
                    {
                        float r = Mathf.Sqrt(
                            px * px + py * py);

                        alpha = Mathf.Pow(
                            Mathf.Clamp01(1f - r), 1.8f);
                        break;
                    }

                    case TextureKind.Streak:
                    {
                        float taper = Mathf.Pow(
                            Mathf.Clamp01(
                                Mathf.Sin(Mathf.PI * u)),
                            0.7f);

                        float widthAtPoint = 0.11f * taper;

                        alpha = Mathf.Clamp01(
                            (widthAtPoint - Mathf.Abs(py)) * 40f
                        ) * taper;

                        break;
                    }

                    case TextureKind.Shard:
                    {
                        float taper = 1f -
                            0.45f * Mathf.Abs(px);

                        float widthAtPoint = 0.30f * taper;

                        alpha = Mathf.Clamp01(
                            (widthAtPoint - Mathf.Abs(py)) * 12f
                        );

                        alpha *= Mathf.Clamp01(
                            (1f - Mathf.Abs(px)) * 12f);

                        break;
                    }

                    case TextureKind.Drop:
                    {
                        float shapedX =
                            px / Mathf.Lerp(
                                0.42f, 0.28f, v);

                        float shapedY = py / 0.72f;

                        float r = Mathf.Sqrt(
                            shapedX * shapedX +
                            shapedY * shapedY);

                        alpha = Mathf.Clamp01(
                            (1f - r) * 12f);
                        break;
                    }
                }

                pixels[y * width + x] =
                    new Color(1f, 1f, 1f, alpha);
            }
        }

        texture.SetPixels(pixels);
        texture.Apply(true, false);

        AssetDatabase.CreateAsset(texture, path);

        return texture;
    }

    private static Material CreateMaterial(
        string name,
        Texture2D texture)
    {
        string path =
            Folder + "/M_ImpactV3_" + name + ".mat";

        Material existing =
            AssetDatabase.LoadAssetAtPath<Material>(path);

        if (existing)
            return existing;

        Shader shader = Shader.Find(
            "Universal Render Pipeline/Particles/Simple Lit");

        if (!shader)
        {
            Debug.LogError(
                "[Zimbo Impact V3] Thiếu URP Particles/Unlit.");
            return null;
        }

        Material material = new Material(shader);
        material.name = "M_ImpactV3_" + name;

        if (material.HasProperty("_BaseMap"))
            material.SetTexture("_BaseMap", texture);

        if (material.HasProperty("_MainTex"))
            material.SetTexture("_MainTex", texture);

        if (material.HasProperty("_BaseColor"))
            material.SetColor("_BaseColor", Color.white);

        if (material.HasProperty("_Surface"))
            material.SetFloat("_Surface", 1f);

        if (material.HasProperty("_Blend"))
            material.SetFloat("_Blend", 0f);

        if (material.HasProperty("_SrcBlend"))
        {
            material.SetInt(
                "_SrcBlend", (int)BlendMode.SrcAlpha);
        }

        if (material.HasProperty("_DstBlend"))
        {
            material.SetInt(
                "_DstBlend",
                (int)BlendMode.OneMinusSrcAlpha);
        }

        if (material.HasProperty("_ZWrite"))
            material.SetInt("_ZWrite", 0);

        material.EnableKeyword(
            "_SURFACE_TYPE_TRANSPARENT");

        material.SetOverrideTag(
            "RenderType", "Transparent");

        material.renderQueue =
            (int)RenderQueue.Transparent;

        AssetDatabase.CreateAsset(material, path);

        return material;
    }

    // =====================================
    // ASSIGN SCENE MANAGER
    // =====================================

    private static void AssignManager(
        ParticleSystem defaultFX,
        ParticleSystem zimboFX,
        ParticleSystem groundFX,
        ParticleSystem woodFX,
        ParticleSystem metalFX,
        ParticleSystem stoneFX)
    {
        ZimboImpactEffects manager =
            Object.FindFirstObjectByType<ZimboImpactEffects>(
                FindObjectsInactive.Include);

        if (!manager)
        {
            GameObject go =
                new GameObject("ZimboImpactManager");

            Undo.RegisterCreatedObjectUndo(
                go, "Create ZimboImpactManager");

            manager =
                Undo.AddComponent<ZimboImpactEffects>(go);
        }

        Undo.RecordObject(
            manager, "Assign Impact V3 Prefabs");

        SerializedObject so = new SerializedObject(manager);

        SetPrefab(so, "defaultImpactPrefab", defaultFX);
        SetPrefab(so, "zimboImpactPrefab", zimboFX);
        SetPrefab(so, "groundImpactPrefab", groundFX);
        SetPrefab(so, "woodImpactPrefab", woodFX);
        SetPrefab(so, "metalImpactPrefab", metalFX);
        SetPrefab(so, "stoneImpactPrefab", stoneFX);

        SerializedProperty axis =
            so.FindProperty("prefabEmissionAxis");

        if (axis != null)
            axis.vector3Value = Vector3.up;

        so.ApplyModifiedProperties();

        EditorUtility.SetDirty(manager);

        if (manager.gameObject.scene.IsValid())
        {
            EditorSceneManager.MarkSceneDirty(
                manager.gameObject.scene);
        }

        Selection.activeGameObject = manager.gameObject;
    }

    private static void SetPrefab(
        SerializedObject so,
        string propertyName,
        ParticleSystem prefab)
    {
        SerializedProperty field =
            so.FindProperty(propertyName);

        if (field != null)
            field.objectReferenceValue = prefab;
        else
            Debug.LogWarning(
                "[Impact V3] Field không tồn tại: " +
                propertyName);
    }

    private static void EnsureFolder(string path)
    {
        string[] parts = path.Split('/');

        string current = "Assets";

        for (int i = 1; i < parts.Length; i++)
        {
            string next = current + "/" + parts[i];

            if (!AssetDatabase.IsValidFolder(next))
                AssetDatabase.CreateFolder(current, parts[i]);

            current = next;
        }
    }
}

#endif
