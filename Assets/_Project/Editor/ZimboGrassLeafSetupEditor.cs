
#if UNITY_EDITOR

using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Tilemaps;

public static class ZimboGrassLeafSetupEditor
{
    private const string Folder =
        "Assets/_Project/Prefabs/Combat/Impacts/Grass";

    private const string PrefabName =
        "PF_GrassLeafPassThrough";

    private static string PrefabPath =>
        Folder + "/" + PrefabName + ".prefab";

    private static readonly Color DefaultLeafColor =
        new Color(0.29f, 0.36f, 0.19f, 1f);

    // =====================================
    // MENU 01 - GENERATE FX
    // =====================================

    [MenuItem("Tools/Zimbo/Grass/01 Generate Leaf FX")]
    private static void Generate()
    {
        ParticleSystem prefab = GetOrCreatePrefab();

        if (!prefab)
            return;

        Selection.activeObject = prefab.gameObject;

        Debug.Log(
            "[Zimbo Grass] Leaf FX ready: " +
            PrefabPath);
    }

    // =====================================
    // MENU 02 - ATTACH ON ROOT
    // =====================================

    [MenuItem(
        "Tools/Zimbo/Grass/02 Add Trigger To Selected Bushes")]
    private static void Attach()
    {
        ParticleSystem prefab = GetOrCreatePrefab();

        if (!prefab)
            return;

        int count = 0;

        foreach (GameObject go in Selection.gameObjects)
        {
            if (!IsValidBush(go))
                continue;

            // Tái sử dụng Trigger đã có.
            BoxCollider trigger = null;

            foreach (BoxCollider box
                in go.GetComponents<BoxCollider>())
            {
                if (box.isTrigger)
                {
                    trigger = box;
                    break;
                }
            }

            if (!trigger)
            {
                trigger = Undo.AddComponent<BoxCollider>(go);

                ConfigureNewTrigger(go, trigger);
            }

            ZimboGrassBulletPassThrough grass =
                go.GetComponent<
                    ZimboGrassBulletPassThrough>();

            if (!grass)
            {
                grass = Undo.AddComponent<
                    ZimboGrassBulletPassThrough>(go);
            }

            SerializedObject so = new SerializedObject(grass);

            SerializedProperty prefabField =
                so.FindProperty("leafBurstPrefab");

            if (prefabField != null)
                prefabField.objectReferenceValue = prefab;

            SerializedProperty colorField =
                so.FindProperty("leafTint");

            if (colorField != null)
            {
                colorField.colorValue =
                    SampleBushColor(go);
            }

            SerializedProperty tintField =
                so.FindProperty("applyLeafTint");

            if (tintField != null)
                tintField.boolValue = true;

            so.ApplyModifiedProperties();

            // Nếu có Trigger con từ phiên bản cũ,
            // xóa sau khi đã chuyển script lên root.
            RemoveLegacyTrigger(go);

            PrefabUtility
                .RecordPrefabInstancePropertyModifications(
                    trigger);

            PrefabUtility
                .RecordPrefabInstancePropertyModifications(
                    grass);

            EditorUtility.SetDirty(grass);
            EditorUtility.SetDirty(trigger);

            EditorSceneManager.MarkSceneDirty(go.scene);

            count++;
        }

        Debug.Log(
            "[Zimbo Grass] Đã thiết lập trực tiếp " +
            count + " bụi cỏ và khớp màu lá.");
    }

    // =====================================
    // MENU 03 - RETINT EXISTING BUSHES
    // =====================================

    [MenuItem(
        "Tools/Zimbo/Grass/03 Match Leaf Colors On Selected Bushes")]
    private static void MatchColors()
    {
        int count = 0;

        foreach (GameObject go in Selection.gameObjects)
        {
            if (!IsValidBush(go))
                continue;

            ZimboGrassBulletPassThrough grass =
                go.GetComponent<
                    ZimboGrassBulletPassThrough>();

            if (!grass)
            {
                Debug.LogWarning(
                    "[Zimbo Grass] " + go.name +
                    " chưa có ZimboGrassBulletPassThrough.",
                    go);

                continue;
            }

            Undo.RecordObject(
                grass,
                "Match Grass Leaf Color");

            SerializedObject so = new SerializedObject(grass);

            SerializedProperty tint =
                so.FindProperty("leafTint");

            SerializedProperty enabled =
                so.FindProperty("applyLeafTint");

            if (tint != null)
                tint.colorValue = SampleBushColor(go);

            if (enabled != null)
                enabled.boolValue = true;

            so.ApplyModifiedProperties();

            PrefabUtility
                .RecordPrefabInstancePropertyModifications(
                    grass);

            EditorUtility.SetDirty(grass);
            EditorSceneManager.MarkSceneDirty(go.scene);

            count++;
        }

        Debug.Log(
            "[Zimbo Grass] Đã lấy màu Sprite " +
            "cho " + count + " bụi cỏ.");
    }

    [MenuItem(
        "Tools/Zimbo/Grass/02 Add Trigger To Selected Bushes",
        true)]
    private static bool CanAttach()
    {
        return CanEditSelection();
    }

    [MenuItem(
        "Tools/Zimbo/Grass/03 Match Leaf Colors On Selected Bushes",
        true)]
    private static bool CanMatch()
    {
        return CanEditSelection();
    }

    private static bool CanEditSelection()
    {
        return !EditorApplication.isPlayingOrWillChangePlaymode &&
            Selection.gameObjects.Length > 0;
    }

    // =====================================
    // BUSH VALIDATION
    // =====================================

    private static bool IsValidBush(GameObject go)
    {
        if (!go ||
            !go.scene.IsValid() ||
            EditorUtility.IsPersistent(go))
            return false;

        // Không áp dụng lên Tilemap mặt đất.
        if (go.GetComponent<Tilemap>() ||
            go.GetComponent<TilemapRenderer>())
        {
            Debug.LogWarning(
                "[Zimbo Grass] Bỏ qua Tilemap: " +
                go.name, go);

            return false;
        }

        return true;
    }

    // =====================================
    // TRIGGER ON SAME GAMEOBJECT
    // =====================================

    private static void ConfigureNewTrigger(
        GameObject go,
        BoxCollider box)
    {
        Undo.RecordObject(
            box, "Configure Grass Trigger");

        SpriteRenderer sr =
            go.GetComponent<SpriteRenderer>();

        if (sr && sr.sprite)
        {
            Bounds bounds = sr.sprite.bounds;

            box.center = new Vector3(
                bounds.center.x,
                bounds.center.y,
                0f);

            box.size = new Vector3(
                Mathf.Max(0.6f, bounds.size.x),
                Mathf.Max(0.65f, bounds.size.y),
                0.8f);
        }
        else
        {
            box.center =
                new Vector3(0f, 0.55f, 0f);

            box.size =
                new Vector3(1.2f, 1.3f, 1.2f);
        }

        box.isTrigger = true;
    }

    // =====================================
    // REMOVE GENERATED LEGACY CHILD
    // =====================================

    private static void RemoveLegacyTrigger(GameObject go)
    {
        Transform child =
            go.transform.Find("BulletGrassTrigger");

        if (!child)
            return;

        BoxCollider oldBox =
            child.GetComponent<BoxCollider>();

        ZimboGrassBulletPassThrough oldGrass =
            child.GetComponent<
                ZimboGrassBulletPassThrough>();

        if (!oldBox ||
            !oldBox.isTrigger ||
            !oldGrass ||
            child.childCount != 0)
        {
            Debug.LogWarning(
                "[Zimbo Grass] " +
                go.name +
                " có BulletGrassTrigger tùy chỉnh. " +
                "Không tự xóa, hãy kiểm tra thủ công.",
                go);

            return;
        }

        // Chỉ xóa child có đúng các component
        // do công cụ cũ tạo ra.
        Component[] components =
            child.GetComponents<Component>();

        foreach (Component component in components)
        {
            if (!(component is Transform) &&
                !(component is BoxCollider) &&
                !(component is ZimboGrassBulletPassThrough))
            {
                return;
            }
        }

        Undo.DestroyObjectImmediate(child.gameObject);
    }

    // =====================================
    // SAMPLE REAL SPRITE COLORS
    // =====================================

    private static Color SampleBushColor(GameObject go)
    {
        SpriteRenderer sr =
            go.GetComponent<SpriteRenderer>();

        if (!sr)
            sr = go.GetComponentInChildren<SpriteRenderer>();

        if (!sr || !sr.sprite)
            return DefaultLeafColor;

        Color color = DefaultLeafColor;

        if (TryReadSpriteColor(sr.sprite, out Color sampled))
        {
            color = new Color(
                sampled.r * sr.color.r,
                sampled.g * sr.color.g,
                sampled.b * sr.color.b,
                1f);
        }
        else
        {
            color = new Color(
                DefaultLeafColor.r * sr.color.r,
                DefaultLeafColor.g * sr.color.g,
                DefaultLeafColor.b * sr.color.b,
                1f);
        }

        // Giữ tông xanh tự nhiên.
        // Chặn trường hợp ảnh nguồn có màu neon.
        Color.RGBToHSV(
            color,
            out float h,
            out float s,
            out float v);

        s = Mathf.Clamp(s, 0.18f, 0.58f);
        v = Mathf.Clamp(v, 0.15f, 0.52f);

        Color result = Color.HSVToRGB(h, s, v);
        result.a = 1f;

        return result;
    }

    private static bool TryReadSpriteColor(
        Sprite sprite,
        out Color result)
    {
        result = DefaultLeafColor;

        if (!sprite || !sprite.texture)
            return false;

        Texture2D source = sprite.texture;
        Rect rect;

        try
        {
            rect = sprite.textureRect;
        }
        catch
        {
            return false;
        }

        const int Resolution = 96;

        RenderTexture rt = RenderTexture.GetTemporary(
            Resolution,
            Resolution,
            0,
            RenderTextureFormat.ARGB32,
            RenderTextureReadWrite.Default);

        RenderTexture previous = RenderTexture.active;
        Texture2D copy = null;

        try
        {
            Vector2 scale = new Vector2(
                rect.width / source.width,
                rect.height / source.height);

            Vector2 offset = new Vector2(
                rect.x / source.width,
                rect.y / source.height);

            // Lấy vùng sprite trên atlas bằng GPU.
            // Không cần đổi Texture Importer sang Read/Write.
            Graphics.Blit(
                source, rt, scale, offset);

            RenderTexture.active = rt;

            copy = new Texture2D(
                Resolution,
                Resolution,
                TextureFormat.RGBA32,
                false);

            copy.ReadPixels(
                new Rect(0, 0, Resolution, Resolution),
                0, 0);

            copy.Apply();

            Color[] pixels = copy.GetPixels();

            Color sum = Color.black;
            float total = 0f;

            foreach (Color pixel in pixels)
            {
                if (pixel.a < 0.3f)
                    continue;

                // Lọc những pixel thiên xanh lá.
                // Bỏ qua đất, đá, vùng gần đen.
                if (pixel.g < pixel.r * 0.86f ||
                    pixel.g < pixel.b * 0.90f ||
                    pixel.g < 0.07f)
                {
                    continue;
                }

                float weight = pixel.a;

                sum.r += pixel.r * weight;
                sum.g += pixel.g * weight;
                sum.b += pixel.b * weight;

                total += weight;
            }

            if (total <= 0f)
                return false;

            result = new Color(
                sum.r / total,
                sum.g / total,
                sum.b / total,
                1f);

            return true;
        }
        finally
        {
            RenderTexture.active = previous;

            if (copy)
                Object.DestroyImmediate(copy);

            RenderTexture.ReleaseTemporary(rt);
        }
    }

    // =====================================
    // CREATE / REUSE PARTICLE PREFAB
    // =====================================

    private static ParticleSystem GetOrCreatePrefab()
    {
        EnsureFolder(Folder);

        GameObject existing =
            AssetDatabase.LoadAssetAtPath<GameObject>(
                PrefabPath);

        if (existing)
            return existing.GetComponent<ParticleSystem>();

        Texture2D leaf =
            CreateTexture("T_GrassLeaf", true);

        Texture2D dust =
            CreateTexture("T_GrassDust", false);

        Material leafMat =
            CreateMaterial("M_GrassLeaf", leaf);

        Material dustMat =
            CreateMaterial("M_GrassDust", dust);

        if (!leafMat || !dustMat)
            return null;

        GameObject root = new GameObject(PrefabName);

        try
        {
            ParticleSystem leaves =
                root.AddComponent<ParticleSystem>();

            ConfigureLeaves(leaves, leafMat);

            GameObject child =
                new GameObject("Soft_Grass_Dust");

            child.transform.SetParent(
                root.transform, false);

            ParticleSystem dustFX =
                child.AddComponent<ParticleSystem>();

            ConfigureDust(dustFX, dustMat);

            GameObject saved =
                PrefabUtility.SaveAsPrefabAsset(
                    root, PrefabPath);

            AssetDatabase.SaveAssets();

            return saved
                ? saved.GetComponent<ParticleSystem>()
                : null;
        }
        finally
        {
            Object.DestroyImmediate(root);
        }
    }

    // =====================================
    // LEAF PARTICLES
    // =====================================

    private static void ConfigureLeaves(
        ParticleSystem ps,
        Material material)
    {
        var main = ps.main;

        main.duration = 1.3f;
        main.loop = false;
        main.playOnAwake = false;
        main.stopAction = ParticleSystemStopAction.None;

        main.simulationSpace =
            ParticleSystemSimulationSpace.World;

        main.maxParticles = 40;

        main.startLifetime =
            new ParticleSystem.MinMaxCurve(0.7f, 1.2f);

        main.startSpeed =
            new ParticleSystem.MinMaxCurve(1.8f, 3.6f);

        main.startSize =
            new ParticleSystem.MinMaxCurve(0.2f, 0.38f);

        // Màu dự phòng trước khi nhận Leaf Tint.
        main.startColor = DefaultLeafColor;

        main.startRotation =
            new ParticleSystem.MinMaxCurve(
                -Mathf.PI, Mathf.PI);

        main.gravityModifier = 0.45f;

        var emission = ps.emission;
        emission.enabled = true;
        emission.rateOverTime = 0f;

        emission.SetBursts(new[]
        {
            new ParticleSystem.Burst(0f, 14)
        });

        var shape = ps.shape;
        shape.enabled = true;
        shape.shapeType = ParticleSystemShapeType.Cone;
        shape.angle = 56f;
        shape.radius = 0.17f;
        shape.rotation = new Vector3(-90f, 0f, 0f);

        var overLife = ps.colorOverLifetime;
        overLife.enabled = true;

        overLife.color =
            new ParticleSystem.MinMaxGradient(
                CreateFadeGradient());

        var sizes = ps.sizeOverLifetime;
        sizes.enabled = true;

        sizes.size = new ParticleSystem.MinMaxCurve(
            1f,
            new AnimationCurve(
                new Keyframe(0f, 0.75f),
                new Keyframe(0.4f, 1f),
                new Keyframe(1f, 0.35f)));

        var rotation = ps.rotationOverLifetime;
        rotation.enabled = true;

        rotation.z =
            new ParticleSystem.MinMaxCurve(
                -1.8f, 1.8f);

        ParticleSystemRenderer renderer =
            ps.GetComponent<ParticleSystemRenderer>();

        renderer.renderMode =
            ParticleSystemRenderMode.Billboard;

        renderer.sharedMaterial = material;
        renderer.sortingOrder = 0;

        ps.Stop(
            true,
            ParticleSystemStopBehavior.StopEmittingAndClear);
    }

    // =====================================
    // DUST PARTICLES
    // =====================================

    private static void ConfigureDust(
        ParticleSystem ps,
        Material material)
    {
        var main = ps.main;

        main.duration = 1f;
        main.loop = false;
        main.playOnAwake = false;
        main.stopAction = ParticleSystemStopAction.None;

        main.simulationSpace =
            ParticleSystemSimulationSpace.World;

        main.maxParticles = 20;

        main.startLifetime =
            new ParticleSystem.MinMaxCurve(0.35f, 0.75f);

        main.startSpeed =
            new ParticleSystem.MinMaxCurve(0.35f, 0.9f);

        main.startSize =
            new ParticleSystem.MinMaxCurve(0.3f, 0.65f);

        main.startColor =
            new Color(0.28f, 0.35f, 0.22f, 0.25f);

        var emission = ps.emission;
        emission.enabled = true;
        emission.rateOverTime = 0f;

        emission.SetBursts(new[]
        {
            new ParticleSystem.Burst(0f, 6)
        });

        var shape = ps.shape;
        shape.enabled = true;
        shape.shapeType = ParticleSystemShapeType.Cone;
        shape.angle = 72f;
        shape.radius = 0.12f;
        shape.rotation = new Vector3(-90f, 0f, 0f);

        var overLife = ps.colorOverLifetime;
        overLife.enabled = true;

        overLife.color =
            new ParticleSystem.MinMaxGradient(
                CreateFadeGradient());

        var sizes = ps.sizeOverLifetime;
        sizes.enabled = true;

        sizes.size =
            new ParticleSystem.MinMaxCurve(
                1f,
                new AnimationCurve(
                    new Keyframe(0f, 0.55f),
                    new Keyframe(0.5f, 1.1f),
                    new Keyframe(1f, 1.5f)));

        ParticleSystemRenderer renderer =
            ps.GetComponent<ParticleSystemRenderer>();

        renderer.renderMode =
            ParticleSystemRenderMode.Billboard;

        renderer.sharedMaterial = material;
        renderer.sortingOrder = 0;

        ps.Stop(
            true,
            ParticleSystemStopBehavior.StopEmittingAndClear);
    }

    private static Gradient CreateFadeGradient()
    {
        Gradient gradient = new Gradient();

        gradient.SetKeys(
            new[]
            {
                new GradientColorKey(Color.white, 0f),
                new GradientColorKey(Color.white, 1f)
            },
            new[]
            {
                new GradientAlphaKey(1f, 0f),
                new GradientAlphaKey(0.85f, 0.5f),
                new GradientAlphaKey(0f, 1f)
            });

        return gradient;
    }

    // =====================================
    // PROCEDURAL TEXTURES
    // =====================================

    private static Texture2D CreateTexture(
        string name,
        bool leafShape)
    {
        string path = Folder + "/" + name + ".asset";

        Texture2D existing =
            AssetDatabase.LoadAssetAtPath<Texture2D>(path);

        if (existing)
            return existing;

        const int Size = 128;

        Texture2D texture = new Texture2D(
            Size, Size, TextureFormat.RGBA32, true);

        texture.name = name;
        texture.wrapMode = TextureWrapMode.Clamp;
        texture.filterMode = FilterMode.Bilinear;

        Color[] pixels = new Color[Size * Size];

        for (int y = 0; y < Size; y++)
        {
            for (int x = 0; x < Size; x++)
            {
                float u = (x + 0.5f) / Size;
                float v = (y + 0.5f) / Size;

                float alpha;

                if (leafShape)
                {
                    float vertical = v * 2f - 1f;
                    float horizontal = u * 2f - 1f;

                    float bend =
                        0.19f * Mathf.Sin(v * Mathf.PI);

                    float width =
                        Mathf.Pow(
                            Mathf.Clamp01(
                                1f - Mathf.Abs(vertical)),
                            0.72f) * 0.68f;

                    alpha = Mathf.Clamp01(
                        (width -
                         Mathf.Abs(horizontal - bend)) *
                        18f);
                }
                else
                {
                    float dx = u * 2f - 1f;
                    float dy = v * 2f - 1f;

                    float radius =
                        Mathf.Sqrt(dx * dx + dy * dy);

                    alpha = Mathf.Pow(
                        Mathf.Clamp01(1f - radius),
                        2.3f);
                }

                pixels[y * Size + x] =
                    new Color(1f, 1f, 1f, alpha);
            }
        }

        texture.SetPixels(pixels);
        texture.Apply(true, false);

        AssetDatabase.CreateAsset(texture, path);

        return texture;
    }

    // =====================================
    // URP MATERIAL
    // =====================================

    private static Material CreateMaterial(
        string name,
        Texture2D texture)
    {
        string path = Folder + "/" + name + ".mat";

        Material existing =
            AssetDatabase.LoadAssetAtPath<Material>(path);

        if (existing)
            return existing;

        Shader shader = Shader.Find(
            "Universal Render Pipeline/Particles/Simple Lit");

        if (!shader)
        {
            Debug.LogError(
                "[Zimbo Grass] Thiếu URP Particles/Unlit.");
            return null;
        }

        Material material = new Material(shader);
        material.name = name;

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
    // FOLDERS
    // =====================================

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
