
#if UNITY_EDITOR

using System;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

/// <summary>
/// Zimbo - Varied Wood / Metal Fragments
///
/// Công cụ xử lý các mảnh vụn có hình quá dài.
///
/// Gỗ:
/// - 16 mảnh có hình đa giác khác nhau.
/// - Kích thước vừa phải.
/// - Không dùng hình tia dài.
///
/// Kim loại:
/// - 16 mảnh nhỏ, góc cạnh khác nhau.
/// - Không dùng hình dăm gỗ.
/// - Không thay đổi lớp Metal_Fast_Sparks.
///
/// Sử dụng Texture Sheet Animation:
/// - Mỗi hạt chọn ngẫu nhiên một hình.
/// - Hình được giữ cố định trong Lifetime.
/// - Không chạy animation qua các hình.
///
/// Material:
/// - URP Particles Simple Lit hoặc Lit.
/// - Alpha Clipping.
/// - Opaque, ZWrite ON.
/// - Texture sử dụng Point Filtering.
///
/// Không thay đổi Combat / Reload / Damage.
/// </summary>
public class ZimboImpactMaterialFixEditor : EditorWindow
{
    private enum LightingType
    {
        SimpleLit,
        Lit
    }

    private const string V3Folder =
        "Assets/_Project/Prefabs/Combat/Impacts/V3";

    private const string OutputFolder =
        "Assets/_Project/Prefabs/Combat/Impacts/" +
        "LitMaterials/VariedFragments";

    private const int TilesX = 4;
    private const int TilesY = 4;
    private const int TileResolution = 64;

    // Có 16 hình trong mỗi Texture Atlas.
    private const int ShapeCount = TilesX * TilesY;

    // =========================================
    // 1. EDITOR SETTINGS
    // =========================================

    [SerializeField]
    private LightingType lightingType =
        LightingType.SimpleLit;

    [SerializeField]
    private bool updateWood = true;

    [SerializeField]
    private bool updateMetal = true;

    [SerializeField]
    private float woodMinSize = 0.13f;

    [SerializeField]
    private float woodMaxSize = 0.23f;

    [SerializeField]
    private float metalMinSize = 0.075f;

    [SerializeField]
    private float metalMaxSize = 0.14f;

    [SerializeField]
    private float alphaCutoff = 0.45f;

    [SerializeField]
    private bool receiveShadows = true;

    // =========================================
    // 2. MENU
    // =========================================

    [MenuItem(
        "Tools/Zimbo/Particles/Fix Solid Impact Fragments"
    )]
    private static void Open()
    {
        ZimboImpactMaterialFixEditor window =
            GetWindow<ZimboImpactMaterialFixEditor>();

        window.titleContent =
            new GUIContent("Zimbo Fragment Shapes");

        window.minSize = new Vector2(470f, 530f);

        window.Show();
    }

    // =========================================
    // 3. EDITOR WINDOW
    // =========================================

    private void OnGUI()
    {
        EditorGUILayout.Space(10f);

        EditorGUILayout.LabelField(
            "ZIMBO - VARIED FRAGMENT SHAPES",
            EditorStyles.boldLabel
        );

        EditorGUILayout.HelpBox(
            "Thay các hình mảnh vụn dài bằng " +
            "16 hình ngẫu nhiên cho mỗi vật liệu.\n\n" +
            "Wood: Mảnh gỗ vừa, đa giác không đều.\n" +
            "Metal: Mảnh nhỏ, góc cạnh.\n\n" +
            "Không thay đổi tia lửa hoặc các lớp bụi.",
            MessageType.Info
        );

        EditorGUILayout.Space(8f);

        // -------------------------------------
        // SHADER
        // -------------------------------------

        EditorGUILayout.LabelField(
            "1. Material",
            EditorStyles.boldLabel
        );

        lightingType =
            (LightingType)EditorGUILayout.EnumPopup(
                new GUIContent(
                    "Lighting Shader",
                    "Simple Lit: Nhẹ hơn, phù hợp game 2.5D.\n" +
                    "Lit: Hỗ trợ ánh sáng PBR chi tiết hơn.\n\n" +
                    "Cả hai đều sử dụng Shader URP " +
                    "có nhận ánh sáng."
                ),
                lightingType
            );

        alphaCutoff = EditorGUILayout.Slider(
            new GUIContent(
                "Alpha Cutoff",
                "Ngưỡng loại bỏ phần trong suốt.\n\n" +
                "0.25: Giữ nhiều mép hơn.\n" +
                "0.45: Mép sắc, giá trị gợi ý.\n" +
                "0.7: Cắt mép mạnh hơn.\n\n" +
                "Texture được tạo với alpha 0 hoặc 1 " +
                "để mảnh vụn không bị nhòe."
            ),
            alphaCutoff,
            0.05f,
            0.95f
        );

        receiveShadows = EditorGUILayout.Toggle(
            new GUIContent(
                "Receive Shadows",
                "Cho mảnh vụn nhận bóng đổ " +
                "nếu URP và ánh sáng trong Scene hỗ trợ."
            ),
            receiveShadows
        );

        EditorGUILayout.Space(10f);

        // -------------------------------------
        // WOOD
        // -------------------------------------

        EditorGUILayout.LabelField(
            "2. Wood Fragments",
            EditorStyles.boldLabel
        );

        updateWood = EditorGUILayout.Toggle(
            new GUIContent(
                "Update Wood",
                "Bật để thay hình Wood_Splinters " +
                "trong PF_ImpactV3_Wood."
            ),
            updateWood
        );

        woodMinSize = EditorGUILayout.Slider(
            new GUIContent(
                "Wood Minimum Size",
                "Kích thước nhỏ nhất của mảnh gỗ " +
                "TRƯỚC KHI nhân Overall Size.\n\n" +
                "0.13 = mảnh nhỏ.\n" +
                "Tăng nếu gỗ nhìn quá vụn."
            ),
            woodMinSize,
            0.02f,
            0.40f
        );

        woodMaxSize = EditorGUILayout.Slider(
            new GUIContent(
                "Wood Maximum Size",
                "Kích thước lớn nhất của mảnh gỗ " +
                "TRƯỚC KHI nhân Overall Size.\n\n" +
                "0.23 = mảnh gỗ vừa.\n" +
                "Giảm nếu mảnh gỗ quá lớn."
            ),
            woodMaxSize,
            0.02f,
            0.50f
        );

        EditorGUILayout.Space(10f);

        // -------------------------------------
        // METAL
        // -------------------------------------

        EditorGUILayout.LabelField(
            "3. Metal Fragments",
            EditorStyles.boldLabel
        );

        updateMetal = EditorGUILayout.Toggle(
            new GUIContent(
                "Update Metal",
                "Bật để thay hình Metal_Fragments.\n" +
                "Không thay Metal_Fast_Sparks."
            ),
            updateMetal
        );

        metalMinSize = EditorGUILayout.Slider(
            new GUIContent(
                "Metal Minimum Size",
                "Kích thước nhỏ nhất của mảnh kim loại.\n" +
                "0.075 = mảnh khá nhỏ.\n" +
                "Không ảnh hưởng tới tia lửa."
            ),
            metalMinSize,
            0.02f,
            0.30f
        );

        metalMaxSize = EditorGUILayout.Slider(
            new GUIContent(
                "Metal Maximum Size",
                "Kích thước lớn nhất của mảnh kim loại.\n" +
                "0.14 = mảnh nhỏ vừa.\n" +
                "Không ảnh hưởng tới tia lửa."
            ),
            metalMaxSize,
            0.02f,
            0.40f
        );

        EditorGUILayout.Space(12f);

        EditorGUILayout.HelpBox(
            "Các mảnh vụn sẽ:\n" +
            "- Chọn ngẫu nhiên 1 trong 16 hình.\n" +
            "- Không sử dụng Stretch Renderer.\n" +
            "- Không kéo dài theo vận tốc.\n" +
            "- Giữ màu đặc và mép sắc.\n" +
            "- Giữ Physics và Lifetime của Impact Manager.",
            MessageType.None
        );

        EditorGUI.BeginDisabledGroup(
            EditorApplication.isPlayingOrWillChangePlaymode ||
            (!updateWood && !updateMetal)
        );

        if (GUILayout.Button(
            "GENERATE VARIED WOOD / METAL FRAGMENTS",
            GUILayout.Height(40f)
        ))
        {
            ApplyFix();
        }

        EditorGUI.EndDisabledGroup();
    }

    // =========================================
    // 4. APPLY
    // =========================================

    private void ApplyFix()
    {
        string shaderName =
            lightingType == LightingType.SimpleLit
                ? "Universal Render Pipeline/Particles/Simple Lit"
                : "Universal Render Pipeline/Particles/Lit";

        Shader shader = Shader.Find(shaderName);

        if (!shader)
        {
            Debug.LogError(
                "[Zimbo Fragments] Không tìm thấy Shader: " +
                shaderName
            );

            return;
        }

        if (!AssetDatabase.IsValidFolder(V3Folder))
        {
            Debug.LogError(
                "[Zimbo Fragments] Không tìm thấy " +
                "folder prefab V3: " + V3Folder
            );

            return;
        }

        EnsureFolder(OutputFolder);

        int changed = 0;

        if (updateWood)
        {
            changed += GenerateAndApply(
                true,
                shader,
                Mathf.Min(woodMinSize, woodMaxSize),
                Mathf.Max(woodMinSize, woodMaxSize)
            );
        }

        if (updateMetal)
        {
            changed += GenerateAndApply(
                false,
                shader,
                Mathf.Min(metalMinSize, metalMaxSize),
                Mathf.Max(metalMinSize, metalMaxSize)
            );
        }

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();

        Debug.Log(
            "[Zimbo Fragments] Hoàn tất. " +
            "Đã cập nhật " + changed +
            " lớp Particle. " +
            "Mỗi vật liệu có " + ShapeCount +
            " hình mảnh vụn."
        );

        EditorUtility.DisplayDialog(
            "Zimbo Fragment Shapes",
            "Đã cập nhật " + changed +
            " lớp Particle.\n\n" +
            "Wood và Metal có texture riêng " +
            "với 16 hình mảnh vụn.\n\n" +
            "Không sửa Spark, Dust hoặc Physics.",
            "OK"
        );
    }

    // =========================================
    // 5. GENERATE MATERIAL AND APPLY TO PREFAB
    // =========================================

    private int GenerateAndApply(
        bool wood,
        Shader shader,
        float minSize,
        float maxSize)
    {
        string type = wood ? "Wood" : "Metal";

        Texture2D atlas = GenerateShapeAtlas(wood);

        if (!atlas)
            return 0;

        Material material =
            GetOrCreateMaterial(type, atlas, shader);

        if (!material)
            return 0;

        string prefabPath =
            V3Folder + "/PF_ImpactV3_" +
            type + ".prefab";

        GameObject prefabAsset =
            AssetDatabase.LoadAssetAtPath<GameObject>(
                prefabPath
            );

        if (!prefabAsset)
        {
            Debug.LogWarning(
                "[Zimbo Fragments] Không tìm thấy " +
                prefabPath
            );

            return 0;
        }

        GameObject root = null;

        try
        {
            root = PrefabUtility.LoadPrefabContents(
                prefabPath
            );

            ParticleSystem[] systems =
                root.GetComponentsInChildren<
                    ParticleSystem>(true);

            int changed = 0;

            foreach (ParticleSystem particle in systems)
            {
                if (!particle ||
                    particle.gameObject == root)
                {
                    continue;
                }

                string name =
                    particle.gameObject.name.ToLowerInvariant();

                // Chỉ sửa đúng lớp mảnh vụn.
                bool matches = wood
                    ? name.Contains("splinter")
                    : name.Contains("fragment");

                if (!matches)
                    continue;

                if (name.Contains("spark") ||
                    name.Contains("streak") ||
                    name.Contains("dust"))
                {
                    continue;
                }

                ConfigureFragmentParticle(
                    particle,
                    material,
                    minSize,
                    maxSize
                );

                changed++;
            }

            if (changed > 0)
            {
                PrefabUtility.SaveAsPrefabAsset(
                    root,
                    prefabPath
                );
            }
            else
            {
                Debug.LogWarning(
                    "[Zimbo Fragments] Không tìm thấy " +
                    "lớp mảnh vụn trong " + prefabPath
                );
            }

            return changed;
        }
        catch (Exception exception)
        {
            Debug.LogError(
                "[Zimbo Fragments] Lỗi chỉnh prefab " +
                prefabPath + "\n" + exception
            );

            return 0;
        }
        finally
        {
            if (root)
                PrefabUtility.UnloadPrefabContents(root);
        }
    }

    // =========================================
    // 6. PARTICLE CONFIGURATION
    // =========================================

    private static void ConfigureFragmentParticle(
        ParticleSystem particle,
        Material material,
        float minSize,
        float maxSize)
    {
        // -------------------------------------
        // MAIN
        // -------------------------------------

        var main = particle.main;

        main.loop = false;
        main.playOnAwake = false;
        main.startSize3D = false;

        // Kích thước mỗi hạt được chọn ngẫu nhiên.
        // Runtime Impact Manager vẫn có thể nhân
        // với Overall Size và Size Multiplier.
        main.startSize =
            new ParticleSystem.MinMaxCurve(
                minSize,
                maxSize
            );

        // Góc bắt đầu ngẫu nhiên.
        // Không giữ tất cả mảnh ở cùng một góc.
        main.startRotation3D = false;

        main.startRotation =
            new ParticleSystem.MinMaxCurve(
                -Mathf.PI,
                Mathf.PI
            );

        // -------------------------------------
        // TEXTURE SHEET ANIMATION
        // -------------------------------------

        var sheet = particle.textureSheetAnimation;

        sheet.enabled = true;

        sheet.mode =
            ParticleSystemAnimationMode.Grid;

        sheet.animation =
            ParticleSystemAnimationType.WholeSheet;

        // Atlas 4x4 = 16 hình khác nhau.
        sheet.numTilesX = TilesX;
        sheet.numTilesY = TilesY;

        // Quan trọng:
        // Không cho sheet chạy lần lượt từ
        // hình 1 tới hình 16.
        //
        // Mỗi mảnh chỉ dùng MỘT hình
        // trong toàn bộ thời gian tồn tại.
        sheet.frameOverTime =
            new ParticleSystem.MinMaxCurve(0f);

        // Unity chọn ngẫu nhiên một frame
        // từ 0 tới gần 16.
        sheet.startFrame =
            new ParticleSystem.MinMaxCurve(
                0f,
                ShapeCount - 0.0001f
            );

        sheet.cycleCount = 1;

        // -------------------------------------
        // RENDERER
        // -------------------------------------

        ParticleSystemRenderer renderer =
            particle.GetComponent<ParticleSystemRenderer>();

        if (renderer)
        {
            renderer.sharedMaterial = material;

            // Billboard bình thường.
            // KHÔNG dùng Stretched Billboard.
            renderer.renderMode =
                ParticleSystemRenderMode.Billboard;

            renderer.lengthScale = 1f;

            // Không kéo hình dài theo vận tốc.
            renderer.velocityScale = 0f;

            renderer.cameraVelocityScale = 0f;

            // Giữ nhận ánh sáng từ URP.
            renderer.shadowCastingMode =
                ShadowCastingMode.Off;

            renderer.receiveShadows = true;
        }

        // Không tạo những vệt nối phía sau hạt.
        var trails = particle.trails;
        trails.enabled = false;

        // Vật lý và xoay khi bay được quản lý
        // bởi ZimboImpactEffects lúc Play.
        // Không sửa Collision, Gravity, Lifetime.
    }

    // =========================================
    // 7. GENERATE A 4x4 SHAPE ATLAS
    // =========================================

    private static Texture2D GenerateShapeAtlas(bool wood)
    {
        string name = wood
            ? "T_Wood_VariedFragments"
            : "T_Metal_VariedFragments";

        string path =
            OutputFolder + "/" + name + ".asset";

        int width = TilesX * TileResolution;
        int height = TilesY * TileResolution;

        Texture2D texture =
            AssetDatabase.LoadAssetAtPath<Texture2D>(
                path
            );

        if (!texture)
        {
            texture = new Texture2D(
                width,
                height,
                TextureFormat.RGBA32,
                false
            );

            texture.name = name;

            AssetDatabase.CreateAsset(texture, path);
        }

        if (texture.width != width ||
            texture.height != height)
        {
            Debug.LogError(
                "[Zimbo Fragments] Atlas có kích thước " +
                "không đúng: " + path
            );

            return null;
        }

        texture.filterMode = FilterMode.Point;
        texture.wrapMode = TextureWrapMode.Clamp;
        texture.anisoLevel = 0;

        Color32[] pixels = new Color32[width * height];

        // Seed cố định để Apply nhiều lần
        // vẫn tạo cùng bộ hình.
        System.Random random = new System.Random(
            wood ? 13491 : 25783
        );

        for (int index = 0; index < ShapeCount; index++)
        {
            int tileX = index % TilesX;
            int tileY = index / TilesX;

            // Mỗi ô có Polygon riêng.
            Vector2[] polygon =
                GenerateRandomPolygon(
                    random,
                    wood,
                    index
                );

            // Độ sáng khác nhau nhẹ giữa
            // các mảnh, không thay đổi màu vật liệu.
            float tileBrightness = RandomRange(
                random,
                0.78f,
                1f
            );

            for (int y = 0; y < TileResolution; y++)
            {
                for (int x = 0; x < TileResolution; x++)
                {
                    float u =
                        (x + 0.5f) / TileResolution;

                    float v =
                        (y + 0.5f) / TileResolution;

                    bool inside = PointInsidePolygon(
                        new Vector2(u, v),
                        polygon
                    );

                    int atlasX =
                        tileX * TileResolution + x;

                    int atlasY =
                        tileY * TileResolution + y;

                    int pixelIndex =
                        atlasY * width + atlasX;

                    if (!inside)
                    {
                        // Nền hoàn toàn trong suốt.
                        pixels[pixelIndex] =
                            new Color32(0, 0, 0, 0);

                        continue;
                    }

                    // Tạo họa tiết rất nhẹ bên trong.
                    // Đây là texture của mảnh vụn,
                    // KHÔNG phải hình tia hay streak.
                    float noise = Mathf.PerlinNoise(
                        u * (wood ? 5f : 9f) +
                        index * 0.31f,
                        v * (wood ? 3f : 8f) +
                        index * 0.23f
                    );

                    float brightness = Mathf.Lerp(
                        tileBrightness * 0.78f,
                        tileBrightness,
                        noise
                    );

                    byte value = (byte)Mathf.RoundToInt(
                        Mathf.Clamp01(brightness) * 255f
                    );

                    // Alpha = 255:
                    // phần trong hình hoàn toàn đặc.
                    pixels[pixelIndex] =
                        new Color32(
                            value,
                            value,
                            value,
                            255
                        );
                }
            }
        }

        texture.SetPixels32(pixels);
        texture.Apply(false, false);

        EditorUtility.SetDirty(texture);

        return texture;
    }

    // =========================================
    // 8. GENERATE DIFFERENT POLYGONS
    // =========================================

    private static Vector2[] GenerateRandomPolygon(
        System.Random random,
        bool wood,
        int index)
    {
        // Wood: đa giác 4-6 cạnh, vừa phải.
        // Metal: đa giác 3-6 cạnh, sắc hơn.
        int corners = wood
            ? 4 + (index % 3)
            : 3 + (index % 4);

        Vector2[] vertices =
            new Vector2[corners];

        // Dùng cùng một tâm để tránh hình
        // bị lệch khỏi ô Texture Sheet.
        Vector2 center =
            new Vector2(0.5f, 0.5f);

        float startingAngle = RandomRange(
            random,
            -Mathf.PI,
            Mathf.PI
        );

        // Không cho tỉ lệ quá dài.
        // Đây là phần sửa hình "thanh dài".
        float aspect = wood
            ? RandomRange(random, 0.88f, 1.16f)
            : RandomRange(random, 0.82f, 1.20f);

        for (int i = 0; i < corners; i++)
        {
            float angle =
                startingAngle +
                Mathf.PI * 2f * i / corners;

            // Góc hơi không đều để tạo
            // hình vỡ ngẫu nhiên.
            angle += RandomRange(
                random,
                -0.14f,
                0.14f
            );

            float radius = RandomRange(
                random,
                0.28f,
                0.41f
            );

            float x =
                Mathf.Cos(angle) * radius * aspect;

            float y =
                Mathf.Sin(angle) * radius / aspect;

            vertices[i] = center +
                new Vector2(x, y);
        }

        return vertices;
    }

    // =========================================
    // 9. POLYGON MASK
    // =========================================

    private static bool PointInsidePolygon(
        Vector2 point,
        Vector2[] polygon)
    {
        bool inside = false;

        int previous = polygon.Length - 1;

        for (int current = 0;
             current < polygon.Length;
             current++)
        {
            Vector2 a = polygon[current];
            Vector2 b = polygon[previous];

            // Ray casting để xác định một Pixel
            // nằm bên trong đa giác hay không.
            if ((a.y > point.y) != (b.y > point.y))
            {
                float intersectX =
                    (b.x - a.x) *
                    (point.y - a.y) /
                    (b.y - a.y) +
                    a.x;

                if (point.x < intersectX)
                    inside = !inside;
            }

            previous = current;
        }

        return inside;
    }

    private static float RandomRange(
        System.Random random,
        float min,
        float max)
    {
        return min +
            (float)random.NextDouble() *
            (max - min);
    }

    // =========================================
    // 10. LIT ALPHA-CLIPPED MATERIAL
    // =========================================

    private Material GetOrCreateMaterial(
        string type,
        Texture2D texture,
        Shader shader)
    {
        string name =
            "M_" + type +
            "_VariedFragments_" + lightingType;

        string path =
            OutputFolder + "/" + name + ".mat";

        Material material =
            AssetDatabase.LoadAssetAtPath<Material>(
                path
            );

        if (!material)
        {
            material = new Material(shader);
            material.name = name;

            AssetDatabase.CreateAsset(
                material,
                path
            );
        }
        else
        {
            material.shader = shader;
        }

        // -------------------------------------
        // TEXTURE
        // -------------------------------------

        if (material.HasProperty("_BaseMap"))
        {
            material.SetTexture(
                "_BaseMap",
                texture
            );
        }

        if (material.HasProperty("_MainTex"))
        {
            material.SetTexture(
                "_MainTex",
                texture
            );
        }

        // Dùng màu do Particle System cung cấp.
        // Texture dạng grayscale nên vẫn giữ
        // được màu gỗ / kim loại của prefab.
        if (material.HasProperty("_BaseColor"))
            material.SetColor("_BaseColor", Color.white);

        if (material.HasProperty("_Color"))
            material.SetColor("_Color", Color.white);

        // -------------------------------------
        // OPAQUE + ALPHA CLIPPING
        // -------------------------------------

        if (material.HasProperty("_Surface"))
            material.SetFloat("_Surface", 0f);

        if (material.HasProperty("_AlphaClip"))
            material.SetFloat("_AlphaClip", 1f);

        if (material.HasProperty("_Cutoff"))
            material.SetFloat("_Cutoff", alphaCutoff);

        // Viết chiều sâu để mảnh có thể
        // che khuất đúng theo Depth Buffer.
        if (material.HasProperty("_ZWrite"))
            material.SetFloat("_ZWrite", 1f);

        if (material.HasProperty("_ZTest"))
        {
            material.SetFloat(
                "_ZTest",
                (float)CompareFunction.LessEqual
            );
        }

        // Hiển thị cả hai mặt.
        if (material.HasProperty("_Cull"))
            material.SetFloat("_Cull", 0f);

        if (material.HasProperty("_SrcBlend"))
        {
            material.SetInt(
                "_SrcBlend",
                (int)BlendMode.One
            );
        }

        if (material.HasProperty("_DstBlend"))
        {
            material.SetInt(
                "_DstBlend",
                (int)BlendMode.Zero
            );
        }

        if (material.HasProperty("_ColorMode"))
            material.SetFloat("_ColorMode", 0f);

        if (material.HasProperty("_Smoothness"))
        {
            material.SetFloat(
                "_Smoothness",
                lightingType == LightingType.Lit &&
                type == "Metal"
                    ? 0.35f
                    : 0.08f
            );
        }

        if (material.HasProperty("_ReceiveShadows"))
        {
            material.SetFloat(
                "_ReceiveShadows",
                receiveShadows ? 1f : 0f
            );
        }

        material.DisableKeyword(
            "_SURFACE_TYPE_TRANSPARENT"
        );

        material.EnableKeyword("_ALPHATEST_ON");

        material.SetOverrideTag(
            "RenderType",
            "TransparentCutout"
        );

        material.renderQueue =
            (int)RenderQueue.AlphaTest;

        EditorUtility.SetDirty(material);

        return material;
    }

    // =========================================
    // 11. CREATE OUTPUT FOLDER
    // =========================================

    private static void EnsureFolder(string path)
    {
        string[] parts = path.Split('/');

        string current = "Assets";

        for (int i = 1; i < parts.Length; i++)
        {
            string next =
                current + "/" + parts[i];

            if (!AssetDatabase.IsValidFolder(next))
            {
                AssetDatabase.CreateFolder(
                    current,
                    parts[i]
                );
            }

            current = next;
        }
    }
}

#endif
