
#if UNITY_EDITOR

using System;
using UnityEditor;
using UnityEngine;

/// <summary>
/// ZIMBO IMPACT - DIRECT PREFAB CONFIGURATION
///
/// Công cụ này ghi cấu hình Particle vào
/// chính các file PF_ImpactV3_*.prefab.
///
/// Sau khi Apply:
/// - Prefab lưu Gravity và Collision.
/// - Prefab lưu Lifetime và Rotation.
/// - Prefab lưu bật/tắt từng lớp hiệu ứng.
/// - Prefab lưu Size Over Lifetime.
/// - Metal Sparks không có vật lý.
///
/// Quan trọng:
/// KHÔNG thay đổi Texture, Material,
/// Texture Sheet, Sorting Layer hoặc Sorting Order.
///
/// Kết hợp với ZimboImpactEffects bản Prefab First
/// để tránh runtime ghi đè các giá trị này.
/// </summary>
public class ZimboImpactPrefabBakeEditor : EditorWindow
{
    private const string Folder =
        "Assets/_Project/Prefabs/Combat/Impacts/V3";

    // ==========================================
    // 1. PROFILE EDITOR
    // ==========================================

    [Serializable]
    private class FragmentPreset
    {
        [Tooltip(
            "Bật/tắt lớp Flash tại điểm va chạm.\n" +
            "Flash không có trọng lực hay Collision."
        )]
        public bool enableFlash = true;

        [Tooltip(
            "Bật/tắt lớp mảnh vụn vật lý.\n" +
            "Bao gồm mảnh gỗ, kim loại, đá, đất và hạt Zimbo."
        )]
        public bool enableFragments = true;

        [Tooltip(
            "Bật/tắt lớp bụi mềm.\n" +
            "OFF để chỉ giữ các mảnh vụn sắc nét."
        )]
        public bool enableDust = true;

        [Tooltip(
            "Bật/tắt tia lửa của vật liệu Metal.\n" +
            "Chỉ có tác dụng nếu prefab có Metal_Fast_Sparks."
        )]
        public bool enableSparks = true;

        [Tooltip(
            "Thời gian sống NGẮN NHẤT của mỗi mảnh vụn.\n" +
            "Đơn vị giây.\n" +
            "Đặt đủ lâu để hạt rơi xuống mặt đất."
        )]
        [Range(0.2f, 6f)]
        public float minLifetime = 1.8f;

        [Tooltip(
            "Thời gian sống DÀI NHẤT của mảnh vụn.\n" +
            "Các hạt được chọn thời gian ngẫu nhiên " +
            "trong khoảng Min/Max."
        )]
        [Range(0.2f, 8f)]
        public float maxLifetime = 2.6f;

        [Tooltip(
            "Trọng lực tác động lên MẢNH VỤN.\n" +
            "0 = không rơi.\n" +
            "1 = trọng lực thông thường.\n" +
            "2 = rơi nhanh hơn.\n\n" +
            "Không áp dụng cho Sparks và Dust."
        )]
        [Range(0f, 4f)]
        public float gravity = 1f;

        [Tooltip(
            "Độ nảy khi mảnh vụn chạm mặt đất.\n" +
            "0 = không nảy.\n" +
            "0.1 = nảy nhẹ.\n" +
            "0.5 = nảy rõ."
        )]
        [Range(0f, 1f)]
        public float bounce = 0.04f;

        [Tooltip(
            "Mức giảm tốc độ sau mỗi va chạm.\n" +
            "0 = giữ vận tốc.\n" +
            "0.95 = nhanh dừng lại.\n" +
            "1 = gần như dừng ngay."
        )]
        [Range(0f, 1f)]
        public float dampen = 0.95f;

        [Tooltip(
            "Tốc độ xoay lớn nhất của mảnh vụn khi đang bay.\n" +
            "Xoay phụ thuộc vận tốc, không xoay liên tục " +
            "theo Lifetime."
        )]
        [Range(0f, 10f)]
        public float spinSpeed = 2.5f;

        [Tooltip(
            "Ngưỡng vận tốc hạt bắt đầu được xoay.\n" +
            "Dưới ngưỡng này, tốc độ xoay bằng 0."
        )]
        [Range(0f, 3f)]
        public float stopSpinBelowSpeed = 0.4f;

        [Tooltip(
            "Vận tốc tại đó hạt đạt Spin Speed tối đa.\n" +
            "Giá trị phải lớn hơn Stop Spin Below Speed."
        )]
        [Range(0.5f, 10f)]
        public float fullSpinAtSpeed = 3f;

        [Tooltip(
            "Mảnh vụn giữ kích thước khi bay và nằm trên đất, " +
            "sau đó thu nhỏ khi gần hết Lifetime.\n" +
            "Không làm alpha của mảnh thành khói."
        )]
        public bool shrinkNearEnd = true;

        public FragmentPreset(
            float minLife,
            float maxLife,
            float gravityValue,
            float bounceValue,
            float dampenValue,
            float spin,
            bool dust)
        {
            minLifetime = minLife;
            maxLifetime = maxLife;
            gravity = gravityValue;
            bounce = bounceValue;
            dampen = dampenValue;
            spinSpeed = spin;
            enableDust = dust;
        }
    }

    // ==========================================
    // 2. PREFAB SELECTION
    // ==========================================

    [SerializeField]
    private bool updateDefault = true;

    [SerializeField]
    private bool updateZimbo = true;

    [SerializeField]
    private bool updateGround = true;

    [SerializeField]
    private bool updateWood = true;

    [SerializeField]
    private bool updateMetal = true;

    [SerializeField]
    private bool updateStone = true;

    // ==========================================
    // 3. MATERIAL PRESETS
    // ==========================================

    [SerializeField]
    private FragmentPreset defaultPreset =
        new FragmentPreset(
            1.5f, 2.3f,
            1f, 0.04f, 0.95f, 2f, true
        );

    [SerializeField]
    private FragmentPreset zimboPreset =
        new FragmentPreset(
            1.8f, 2.5f,
            1.2f, 0f, 0.97f, 1f, false
        );

    [SerializeField]
    private FragmentPreset groundPreset =
        new FragmentPreset(
            1.5f, 2.2f,
            1f, 0.01f, 0.97f, 1.5f, true
        );

    [SerializeField]
    private FragmentPreset woodPreset =
        new FragmentPreset(
            2f, 2.8f,
            1.1f, 0.04f, 0.94f, 2.5f, false
        );

    [SerializeField]
    private FragmentPreset metalPreset =
        new FragmentPreset(
            1.6f, 2.4f,
            1.15f, 0.12f, 0.9f, 3f, false
        );

    [SerializeField]
    private FragmentPreset stonePreset =
        new FragmentPreset(
            1.9f, 2.8f,
            1.2f, 0.04f, 0.95f, 2f, true
        );

    // ==========================================
    // 4. GLOBAL PHYSICS
    // ==========================================

    [SerializeField]
    private bool enableFragmentCollision = true;

    [SerializeField]
    private LayerMask collisionLayers = ~0;

    [SerializeField]
    private float collisionRadiusScale = 0.25f;

    [SerializeField]
    private int maxCollisionShapes = 128;

    private Vector2 scrollPosition;

    // ==========================================
    // 5. MENU
    // ==========================================

    [MenuItem(
        "Tools/Zimbo/Particles/Bake Settings Into Prefabs"
    )]
    private static void Open()
    {
        ZimboImpactPrefabBakeEditor window =
            GetWindow<ZimboImpactPrefabBakeEditor>();

        window.titleContent =
            new GUIContent("Impact Prefab Settings");

        window.minSize =
            new Vector2(500f, 620f);

        window.Show();
    }

    // ==========================================
    // 6. EDITOR WINDOW
    // ==========================================

    private void OnGUI()
    {
        scrollPosition =
            EditorGUILayout.BeginScrollView(scrollPosition);

        EditorGUILayout.Space(8f);

        EditorGUILayout.LabelField(
            "IMPACT SETTINGS - PREFAB FIRST",
            EditorStyles.boldLabel
        );

        EditorGUILayout.HelpBox(
            "Mọi thay đổi sẽ được ghi TRỰC TIẾP " +
            "vào các Particle Prefab V3.\n\n" +
            "Manager không còn ghi đè khi Play.\n" +
            "Sau khi Apply, bạn có thể chỉnh tiếp " +
            "từng Particle ngay trong Prefab Mode.",
            MessageType.Info
        );

        EditorGUILayout.Space(10f);

        EditorGUILayout.LabelField(
            "1. Prefabs To Update",
            EditorStyles.boldLabel
        );

        updateDefault =
            EditorGUILayout.Toggle("Default", updateDefault);

        updateZimbo =
            EditorGUILayout.Toggle("Zimbo", updateZimbo);

        updateGround =
            EditorGUILayout.Toggle("Ground", updateGround);

        updateWood =
            EditorGUILayout.Toggle("Wood", updateWood);

        updateMetal =
            EditorGUILayout.Toggle("Metal", updateMetal);

        updateStone =
            EditorGUILayout.Toggle("Stone", updateStone);

        EditorGUILayout.Space(10f);

        EditorGUILayout.LabelField(
            "2. Collision Settings",
            EditorStyles.boldLabel
        );

        enableFragmentCollision =
            EditorGUILayout.Toggle(
                new GUIContent(
                    "Fragment World Collision",
                    "Bật Collision 3D cho mảnh vụn.\n" +
                    "Sparks, Dust và Flash luôn tắt Collision."
                ),
                enableFragmentCollision
            );

        collisionLayers = LayerMaskField(
            new GUIContent(
                "Collision Layers",
                "Chọn layer mặt đất có Collider 3D.\n" +
                "Không chọn Grass Trigger hoặc Player."
            ),
            collisionLayers
        );

        collisionRadiusScale =
            EditorGUILayout.Slider(
                new GUIContent(
                    "Collision Radius Scale",
                    "Bán kính va chạm của Particle.\n" +
                    "Giá trị gợi ý 0.25."
                ),
                collisionRadiusScale,
                0.05f,
                1f
            );

        maxCollisionShapes =
            EditorGUILayout.IntSlider(
                new GUIContent(
                    "Max Collision Shapes",
                    "Giới hạn số Collider xét khi mô phỏng.\n" +
                    "128 là giá trị gợi ý."
                ),
                maxCollisionShapes,
                8,
                256
            );

        EditorGUILayout.Space(12f);

        EditorGUILayout.LabelField(
            "3. Material Behavior Presets",
            EditorStyles.boldLabel
        );

        EditorGUILayout.HelpBox(
            "Các profile dưới đây dùng để GHI VÀO PREFAB, " +
            "không phải runtime override.\n\n" +
            "Bạn có thể Apply nhiều lần mà không " +
            "nhân dồn Size hoặc Lifetime.\n\n" +
            "Texture, Material và số hạt gốc được giữ nguyên.",
            MessageType.None
        );

        // SerializedObject giúp hiện toàn bộ Tooltip
        // của từng field trong FragmentPreset.
        SerializedObject so = new SerializedObject(this);
        so.Update();

        DrawPreset(
            so, "defaultPreset", "Default");

        DrawPreset(
            so, "zimboPreset", "Zimbo");

        DrawPreset(
            so, "groundPreset", "Ground");

        DrawPreset(
            so, "woodPreset", "Wood");

        DrawPreset(
            so, "metalPreset", "Metal");

        DrawPreset(
            so, "stonePreset", "Stone");

        so.ApplyModifiedProperties();

        EditorGUILayout.Space(12f);

        EditorGUILayout.HelpBox(
            "Tool chỉ sửa các module liên quan đến " +
            "hành vi Particle.\n\n" +
            "Không đụng đến:\n" +
            "- Texture Sheet 16 hình Wood/Metal\n" +
            "- Material Lit / Simple Lit\n" +
            "- Texture và màu gốc\n" +
            "- Sorting Layer / Order\n" +
            "- Hình dạng Particle đã tạo",
            MessageType.Info
        );

        EditorGUI.BeginDisabledGroup(
            EditorApplication.isPlayingOrWillChangePlaymode
        );

        if (GUILayout.Button(
            "APPLY DIRECTLY TO V3 PREFABS",
            GUILayout.Height(40f)
        ))
        {
            ApplyAll();
        }

        EditorGUI.EndDisabledGroup();

        EditorGUILayout.EndScrollView();
    }

    private static void DrawPreset(
        SerializedObject so,
        string propertyName,
        string title)
    {
        SerializedProperty property =
            so.FindProperty(propertyName);

        if (property == null)
            return;

        EditorGUILayout.PropertyField(
            property,
            new GUIContent(title + " Profile"),
            true
        );

        EditorGUILayout.Space(5f);
    }

    /// <summary>
    /// LayerMask popup dùng tên layer Unity.
    /// Chỉ những layer được chọn mới tham gia
    /// Particle World Collision.
    /// </summary>
    private static LayerMask LayerMaskField(
        GUIContent label,
        LayerMask currentMask)
    {
        string[] names =
            UnityEditorInternal.InternalEditorUtility.layers;

        int compressedMask = 0;

        for (int i = 0; i < names.Length; i++)
        {
            int layer =
                LayerMask.NameToLayer(names[i]);

            if (layer >= 0 &&
                (currentMask.value & (1 << layer)) != 0)
            {
                compressedMask |= 1 << i;
            }
        }

        compressedMask =
            EditorGUILayout.MaskField(
                label,
                compressedMask,
                names
            );

        int expandedMask = 0;

        for (int i = 0; i < names.Length; i++)
        {
            if ((compressedMask & (1 << i)) == 0)
                continue;

            int layer =
                LayerMask.NameToLayer(names[i]);

            if (layer >= 0)
                expandedMask |= 1 << layer;
        }

        return expandedMask;
    }

    // ==========================================
    // 7. APPLY ALL
    // ==========================================

    private void ApplyAll()
    {
        int changed = 0;

        if (updateDefault)
            changed += ApplyPrefab("Default", defaultPreset);

        if (updateZimbo)
            changed += ApplyPrefab("Zimbo", zimboPreset);

        if (updateGround)
            changed += ApplyPrefab("Ground", groundPreset);

        if (updateWood)
            changed += ApplyPrefab("Wood", woodPreset);

        if (updateMetal)
            changed += ApplyPrefab("Metal", metalPreset);

        if (updateStone)
            changed += ApplyPrefab("Stone", stonePreset);

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();

        Debug.Log(
            "[Zimbo Impact] Đã áp dụng trực tiếp vào " +
            changed + " Particle Prefab."
        );

        EditorUtility.DisplayDialog(
            "Zimbo Impact Prefab",
            "Đã cập nhật " + changed +
            " prefab.\n\n" +
            "Bây giờ mở Prefab Mode và chỉnh trực tiếp " +
            "các Particle System.\n\n" +
            "Manager sẽ không ghi đè khi Play.",
            "OK"
        );
    }

    // ==========================================
    // 8. APPLY ONE PREFAB
    // ==========================================

    private int ApplyPrefab(
        string type,
        FragmentPreset preset)
    {
        string path =
            Folder + "/PF_ImpactV3_" +
            type + ".prefab";

        GameObject asset =
            AssetDatabase.LoadAssetAtPath<GameObject>(
                path
            );

        if (!asset)
        {
            Debug.LogWarning(
                "[Zimbo Impact] Không tìm thấy: " + path
            );

            return 0;
        }

        GameObject root = null;

        try
        {
            // Mở nội dung prefab để chỉnh Asset,
            // không chỉnh instance trong Scene.
            root =
                PrefabUtility.LoadPrefabContents(path);

            ParticleSystem[] systems =
                root.GetComponentsInChildren<
                    ParticleSystem>(true);

            foreach (ParticleSystem ps in systems)
            {
                if (!ps)
                    continue;

                bool isRoot =
                    ps.gameObject == root;

                string layerName =
                    ps.gameObject.name.ToLowerInvariant();

                bool isSpark =
                    layerName.Contains("spark") ||
                    layerName.Contains("streak");

                bool isDust =
                    layerName.Contains("dust") ||
                    layerName.Contains("soft");

                if (isRoot)
                {
                    ConfigureNonPhysical(
                        ps,
                        preset.enableFlash
                    );
                }
                else if (isSpark)
                {
                    // Bật Spark chỉ khi đúng Metal.
                    ConfigureSpark(
                        ps,
                        type == "Metal" &&
                        preset.enableSparks
                    );
                }
                else if (isDust)
                {
                    ConfigureNonPhysical(
                        ps,
                        preset.enableDust
                    );
                }
                else
                {
                    // Những lớp còn lại là mảnh vụn:
                    // Wood_Splinters, Metal_Fragments,
                    // Stone_Fragments, Ground_Soil,
                    // Zimbo_Red_Droplets...
                    ConfigureFragment(
                        ps,
                        preset,
                        preset.enableFragments
                    );
                }
            }

            // Lưu ngay vào chính file .prefab.
            PrefabUtility.SaveAsPrefabAsset(
                root,
                path
            );

            return 1;
        }
        catch (Exception ex)
        {
            Debug.LogError(
                "[Zimbo Impact] Lỗi sửa prefab " +
                path + "\n" + ex
            );

            return 0;
        }
        finally
        {
            if (root)
                PrefabUtility.UnloadPrefabContents(root);
        }
    }

    // ==========================================
    // 9. FLASH / DUST
    // ==========================================

    private static void ConfigureNonPhysical(
        ParticleSystem ps,
        bool enabledLayer)
    {
        // Với Particle con, SetActive(false)
        // tắt hẳn lớp khi Preview và Play.
        if (ps.transform.parent != null)
            ps.gameObject.SetActive(enabledLayer);

        var main = ps.main;

        main.loop = false;
        main.playOnAwake = false;
        main.gravityModifier = 0f;

        var collision = ps.collision;
        collision.enabled = false;

        var rotationLife =
            ps.rotationOverLifetime;

        rotationLife.enabled = false;

        var rotationSpeed =
            ps.rotationBySpeed;

        rotationSpeed.enabled = false;

        // Giữ nguyên Material và màu của Dust.
        // Không biến bụi thành mảnh vụn đặc.
    }

    // ==========================================
    // 10. METAL SPARKS
    // ==========================================

    private static void ConfigureSpark(
        ParticleSystem ps,
        bool enabledLayer)
    {
        ps.gameObject.SetActive(enabledLayer);

        var main = ps.main;

        main.loop = false;
        main.playOnAwake = false;

        // Tia lửa không chịu trọng lực.
        main.gravityModifier = 0f;

        // Không có vật lý 3D.
        var collision = ps.collision;
        collision.enabled = false;

        // Không xoay liên tục.
        var rotationLife =
            ps.rotationOverLifetime;

        rotationLife.enabled = false;

        var rotationSpeed =
            ps.rotationBySpeed;

        rotationSpeed.enabled = false;

        // Không kéo vệt dài.
        var trails = ps.trails;
        trails.enabled = false;

        ParticleSystemRenderer renderer =
            ps.GetComponent<ParticleSystemRenderer>();

        if (renderer)
        {
            renderer.renderMode =
                ParticleSystemRenderMode.Billboard;

            renderer.velocityScale = 0f;
            renderer.cameraVelocityScale = 0f;
            renderer.lengthScale = 1f;
        }

        // GIỮ NGUYÊN texture tia ngắn được tạo
        // bởi ZimboMetalSparksRepairEditor.
        //
        // GIỮ NGUYÊN Size, Speed, Lifetime,
        // Color và Material hiện có.
    }

    // ==========================================
    // 11. PHYSICAL FRAGMENTS
    // ==========================================

    private void ConfigureFragment(
        ParticleSystem ps,
        FragmentPreset preset,
        bool enabledLayer)
    {
        ps.gameObject.SetActive(enabledLayer);

        var main = ps.main;

        main.loop = false;
        main.playOnAwake = false;

        // Để mảnh không bị kéo theo
        // transform của đối tượng sinh ra.
        main.simulationSpace =
            ParticleSystemSimulationSpace.World;

        // Thời gian sống được lưu THẲNG
        // vào file prefab, không nhân runtime.
        float minLife =
            Mathf.Max(0.1f, preset.minLifetime);

        float maxLife =
            Mathf.Max(minLife, preset.maxLifetime);

        main.startLifetime =
            new ParticleSystem.MinMaxCurve(
                minLife,
                maxLife
            );

        // Trọng lực được lưu trong Prefab.
        main.gravityModifier =
            preset.gravity;

        // ----------------------------------
        // RANDOM INITIAL ROTATION
        // ----------------------------------

        main.startRotation3D = false;

        main.startRotation =
            new ParticleSystem.MinMaxCurve(
                -Mathf.PI,
                Mathf.PI
            );

        // ----------------------------------
        // STOP SPINNING WHEN SLOW
        // ----------------------------------

        // Không dùng Rotation Over Lifetime
        // vì hạt sẽ xoay ngay cả khi đã nằm yên.
        var rotationLife =
            ps.rotationOverLifetime;

        rotationLife.enabled = false;

        var rotationSpeed =
            ps.rotationBySpeed;

        rotationSpeed.enabled =
            preset.spinSpeed > 0f;

        if (rotationSpeed.enabled)
        {
            rotationSpeed.separateAxes = false;

            float fullSpeed = Mathf.Max(
                preset.fullSpinAtSpeed,
                preset.stopSpinBelowSpeed + 0.1f
            );

            float stopRatio =
                Mathf.Clamp01(
                    preset.stopSpinBelowSpeed /
                    fullSpeed
                );

            AnimationCurve curve =
                new AnimationCurve(
                    new Keyframe(0f, 0f),
                    new Keyframe(stopRatio, 0f),
                    new Keyframe(1f, preset.spinSpeed)
                );

            rotationSpeed.range =
                new Vector2(0f, fullSpeed);

            rotationSpeed.z =
                new ParticleSystem.MinMaxCurve(
                    1f,
                    curve
                );
        }

        // ----------------------------------
        // COLLISION 3D
        // ----------------------------------

        var collision = ps.collision;

        collision.enabled =
            enableFragmentCollision;

        if (enableFragmentCollision)
        {
            collision.type =
                ParticleSystemCollisionType.World;

            collision.mode =
                ParticleSystemCollisionMode.Collision3D;

            collision.quality =
                ParticleSystemCollisionQuality.High;

            collision.collidesWith =
                collisionLayers;

            collision.maxCollisionShapes =
                maxCollisionShapes;

            collision.enableDynamicColliders = false;
            collision.sendCollisionMessages = false;

            collision.bounce =
                new ParticleSystem.MinMaxCurve(
                    preset.bounce
                );

            collision.dampen =
                new ParticleSystem.MinMaxCurve(
                    preset.dampen
                );

            collision.lifetimeLoss = 0f;
            collision.minKillSpeed = 0f;

            collision.radiusScale =
                collisionRadiusScale;
        }

        // ----------------------------------
        // SOLID FRAGMENTS
        // ----------------------------------

        // Mảnh vụn giữ alpha 100%.
        // Chỉ thu nhỏ khi gần hết thời gian sống.
        var colorOverLife =
            ps.colorOverLifetime;

        colorOverLife.enabled = true;

        Gradient solid = new Gradient();

        solid.SetKeys(
            new[]
            {
                new GradientColorKey(
                    Color.white, 0f),

                new GradientColorKey(
                    Color.white, 1f)
            },
            new[]
            {
                new GradientAlphaKey(1f, 0f),
                new GradientAlphaKey(1f, 1f)
            }
        );

        colorOverLife.color =
            new ParticleSystem.MinMaxGradient(solid);

        // ----------------------------------
        // SIZE OVER LIFETIME
        // ----------------------------------

        var sizeOverLife =
            ps.sizeOverLifetime;

        sizeOverLife.enabled =
            preset.shrinkNearEnd;

        if (preset.shrinkNearEnd)
        {
            sizeOverLife.size =
                new ParticleSystem.MinMaxCurve(
                    1f,
                    new AnimationCurve(
                        new Keyframe(0f, 0.9f),
                        new Keyframe(0.2f, 1f),
                        new Keyframe(0.75f, 1f),
                        new Keyframe(0.92f, 0.3f),
                        new Keyframe(1f, 0f)
                    )
                );
        }

        // ----------------------------------
        // PARTICLE RENDERER
        // ----------------------------------

        ParticleSystemRenderer renderer =
            ps.GetComponent<ParticleSystemRenderer>();

        if (renderer)
        {
            renderer.renderMode =
                ParticleSystemRenderMode.Billboard;

            // Không kéo hình đa giác thành thanh dài.
            renderer.velocityScale = 0f;
            renderer.cameraVelocityScale = 0f;
            renderer.lengthScale = 1f;
        }

        var trails = ps.trails;
        trails.enabled = false;

        // QUAN TRỌNG:
        //
        // Không thay Texture Sheet.
        // Không thay Sprite Atlas.
        // Không thay Material.
        // Không thay Start Size.
        // Không thay Start Speed.
        //
        // Những thông số đó sẽ được chỉnh
        // trực tiếp trên Particle Prefab.
    }
}

#endif
