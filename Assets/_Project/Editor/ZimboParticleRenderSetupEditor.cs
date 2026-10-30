
#if UNITY_EDITOR

using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

/// <summary>
/// Công cụ chỉnh Material và thứ tự render
/// cho Particle System trong dự án Zimbo.exe.
///
/// Giải quyết:
/// - Particle dùng Unlit, không nhận ánh sáng.
/// - Particle có Sorting Order quá cao.
/// - Particle không bị che đúng bởi vật thể phía trước.
///
/// Cách hoạt động:
/// 1. Tìm các Particle Prefab đã tạo.
/// 2. Sao chép Material cũ sang Material Lit mới.
/// 3. Giữ texture và màu gốc của Material.
/// 4. Thiết lập Alpha Blend và Depth Test.
/// 5. Cấu hình Sorting Layer / Sorting Order.
/// 6. Lưu thay đổi vào Prefab.
///
/// Không sửa Combat, Projectile, Reload hay Physics.
/// </summary>
public class ZimboParticleRenderSetupEditor : EditorWindow
{
    private enum LightingMode
    {
        SimpleLit,
        Lit
    }

    private const string ImpactV3Folder =
        "Assets/_Project/Prefabs/Combat/Impacts/V3";

    private const string ImpactV2Folder =
        "Assets/_Project/Prefabs/Combat/Impacts/V2";

    private const string GrassFolder =
        "Assets/_Project/Prefabs/Combat/Impacts/Grass";

    private const string MaterialFolder =
        "Assets/_Project/Prefabs/Combat/Impacts/LitMaterials";

    // ==========================================
    // 1. CÁC THÔNG SỐ CHỈNH TRONG CÔNG CỤ
    // ==========================================

    private LightingMode lightingMode =
        LightingMode.SimpleLit;

    private string sortingLayerName = "Default";

    private int sortingOrder = 0;

    private bool includeImpactV3 = true;
    private bool includeGrass = true;
    private bool includeImpactV2 = false;

    private bool receiveShadows = true;

    private bool overwriteCustomMaterials = false;

    // ==========================================
    // 2. MENU
    // ==========================================

    [MenuItem(
        "Tools/Zimbo/Particles/Configure Lit and Occlusion"
    )]
    private static void OpenWindow()
    {
        ZimboParticleRenderSetupEditor window =
            GetWindow<ZimboParticleRenderSetupEditor>();

        window.titleContent =
            new GUIContent("Zimbo Particle Rendering");

        window.minSize = new Vector2(430f, 450f);

        window.Show();
    }

    // ==========================================
    // 3. EDITOR GUI
    // ==========================================

    private void OnGUI()
    {
        EditorGUILayout.Space(8f);

        EditorGUILayout.LabelField(
            "ZIMBO PARTICLE RENDERING",
            EditorStyles.boldLabel
        );

        EditorGUILayout.HelpBox(
            "Chuyển Particle từ Unlit sang Lit và " +
            "sửa Sorting Order quá cao.\n\n" +
            "Công cụ giữ lại texture, Particle Physics, " +
            "màu, tốc độ và số lượng hạt.",
            MessageType.Info
        );

        EditorGUILayout.Space(8f);

        // ----------------------------------
        // MATERIAL / LIGHTING
        // ----------------------------------

        EditorGUILayout.LabelField(
            "1. Material / Lighting",
            EditorStyles.boldLabel
        );

        lightingMode = (LightingMode)
            EditorGUILayout.EnumPopup(
                new GUIContent(
                    "Particle Shader",
                    "SimpleLit: Nhận ánh sáng URP, " +
                    "nhẹ hơn và phù hợp game 2.5D.\n\n" +
                    "Lit: Mô hình ánh sáng PBR, " +
                    "chi tiết hơn nhưng tốn hiệu năng.\n\n" +
                    "Cả hai đều không phải Unlit."
                ),
                lightingMode
            );

        receiveShadows =
            EditorGUILayout.Toggle(
                new GUIContent(
                    "Receive Shadows",
                    "Cho Particle nhận bóng đổ từ " +
                    "nguồn sáng và vật thể, nếu shader " +
                    "và cấu hình URP hỗ trợ.\n\n" +
                    "Không tự tạo Light mới."
                ),
                receiveShadows
            );

        overwriteCustomMaterials =
            EditorGUILayout.Toggle(
                new GUIContent(
                    "Convert Custom Materials",
                    "OFF: Chỉ chuyển các Material " +
                    "URP Particles/Unlit trước đây.\n\n" +
                    "ON: Chuyển cả Material khác, " +
                    "trừ Material đã có đúng shader đích.\n\n" +
                    "Nên để OFF để không thay đổi " +
                    "Material tùy chỉnh của game."
                ),
                overwriteCustomMaterials
            );

        EditorGUILayout.Space(10f);

        // ----------------------------------
        // SORTING / OCCLUSION
        // ----------------------------------

        EditorGUILayout.LabelField(
            "2. Sorting / Occlusion",
            EditorStyles.boldLabel
        );

        SortingLayer[] layers =
            SortingLayer.layers;

        if (layers.Length > 0)
        {
            string[] layerNames =
                new string[layers.Length];

            int selectedIndex = 0;

            for (int i = 0; i < layers.Length; i++)
            {
                layerNames[i] = layers[i].name;

                if (layers[i].name == sortingLayerName)
                    selectedIndex = i;
            }

            selectedIndex = EditorGUILayout.Popup(
                new GUIContent(
                    "Sorting Layer",
                    "Sorting Layer dùng cho tất cả " +
                    "Particle Renderer được chỉnh.\n\n" +
                    "Nên dùng layer giống các Sprite " +
                    "trong thế giới game.\n\n" +
                    "Nếu Sprite nằm ở một Sorting Layer " +
                    "cao hơn, nó có thể được vẽ phía trước " +
                    "Particle bất kể khoảng cách."
                ),
                selectedIndex,
                layerNames
            );

            sortingLayerName =
                layerNames[selectedIndex];
        }

        sortingOrder = EditorGUILayout.IntField(
            new GUIContent(
                "Sorting Order",
                "Thứ tự hiển thị của Particle.\n\n" +
                "100: Giá trị cũ quá cao, dễ đè Sprite.\n" +
                "0: Giá trị đề xuất để thử Depth Test.\n" +
                "-1: Ưu tiên vẽ sau Sprite Order 0.\n\n" +
                "Không dùng giá trị quá cao để " +
                "ép Particle luôn xuất hiện phía trước."
            ),
            sortingOrder
        );

        EditorGUILayout.HelpBox(
            "Depth Test = Less Equal (LEqual).\n" +
            "Depth Write = OFF.\n\n" +
            "Particle ở sau vật thể Opaque hoặc " +
            "Alpha Clipped có ghi Depth sẽ bị che.\n\n" +
            "Sprite Transparent không ghi Depth " +
            "cần được sắp xếp thêm bằng Sorting Layer.",
            MessageType.None
        );

        EditorGUILayout.Space(10f);

        // ----------------------------------
        // PREFAB SCOPE
        // ----------------------------------

        EditorGUILayout.LabelField(
            "3. Prefabs To Update",
            EditorStyles.boldLabel
        );

        includeImpactV3 = EditorGUILayout.Toggle(
            new GUIContent(
                "Bullet Impact V3",
                "Sửa các prefab PF_ImpactV3_*.\n" +
                "Gồm Zimbo, Ground, Wood, Metal, Stone."
            ),
            includeImpactV3
        );

        includeGrass = EditorGUILayout.Toggle(
            new GUIContent(
                "Grass Leaf FX",
                "Sửa PF_GrassLeafPassThrough.\n" +
                "Bao gồm Particle lá và bụi cỏ."
            ),
            includeGrass
        );

        includeImpactV2 = EditorGUILayout.Toggle(
            new GUIContent(
                "Legacy Impact V2",
                "Bật nếu bạn vẫn còn sử dụng " +
                "các prefab Impact V2.\n\n" +
                "Mặc định OFF để không đụng bản cũ."
            ),
            includeImpactV2
        );

        EditorGUILayout.Space(12f);

        EditorGUI.BeginDisabledGroup(
            EditorApplication.isPlayingOrWillChangePlaymode
        );

        if (GUILayout.Button(
            "APPLY LIT MATERIAL + OCCLUSION",
            GUILayout.Height(36f)))
        {
            ApplyToAllPrefabs();
        }

        EditorGUI.EndDisabledGroup();

        EditorGUILayout.Space(6f);

        EditorGUILayout.HelpBox(
            "Material Lit mới được lưu riêng.\n" +
            "Material Unlit gốc không bị ghi đè.\n\n" +
            "Sau khi áp dụng, hãy kiểm tra hiệu ứng " +
            "trong Game View và lưu Project.",
            MessageType.Info
        );
    }

    // ==========================================
    // 4. APPLY TO ALL PREFABS
    // ==========================================

    private void ApplyToAllPrefabs()
    {
        Shader targetShader = FindTargetShader();

        if (!targetShader)
        {
            EditorUtility.DisplayDialog(
                "Zimbo Particle",
                "Không tìm thấy URP Particle Lit Shader.\n" +
                "Hãy kiểm tra URP Package.",
                "OK"
            );

            return;
        }

        EnsureFolder(MaterialFolder);

        List<string> folders = new List<string>();

        if (includeImpactV3)
            folders.Add(ImpactV3Folder);

        if (includeGrass)
            folders.Add(GrassFolder);

        if (includeImpactV2)
            folders.Add(ImpactV2Folder);

        int updatedPrefabs = 0;
        int updatedRenderers = 0;

        HashSet<string> visitedPaths =
            new HashSet<string>();

        foreach (string folder in folders)
        {
            if (!AssetDatabase.IsValidFolder(folder))
                continue;

            string[] guids = AssetDatabase.FindAssets(
                "t:Prefab",
                new[] { folder }
            );

            foreach (string guid in guids)
            {
                string path =
                    AssetDatabase.GUIDToAssetPath(guid);

                if (string.IsNullOrEmpty(path))
                    continue;

                if (!visitedPaths.Add(path))
                    continue;

                int changed = UpdatePrefab(
                    path,
                    targetShader
                );

                if (changed > 0)
                {
                    updatedPrefabs++;
                    updatedRenderers += changed;
                }
            }
        }

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();

        Debug.Log(
            "[Zimbo Particle Rendering] " +
            "Updated Prefabs: " + updatedPrefabs +
            " | Updated Renderers: " + updatedRenderers +
            " | Shader: " + targetShader.name +
            " | Sorting Layer: " + sortingLayerName +
            " | Order: " + sortingOrder
        );

        EditorUtility.DisplayDialog(
            "Zimbo Particle Rendering",
            "Đã xử lý " + updatedPrefabs +
            " prefab và " + updatedRenderers +
            " Particle Renderer.\n\n" +
            "Shader: " + targetShader.name +
            "\nSorting Order: " + sortingOrder +
            "\n\nHãy kiểm tra trong Game View.",
            "OK"
        );
    }

    // ==========================================
    // 5. UPDATE PREFAB CONTENTS
    // ==========================================

    private int UpdatePrefab(
        string prefabPath,
        Shader targetShader)
    {
        GameObject root = null;

        try
        {
            root = PrefabUtility.LoadPrefabContents(
                prefabPath
            );

            if (!root)
                return 0;

            ParticleSystemRenderer[] renderers =
                root.GetComponentsInChildren<
                    ParticleSystemRenderer>(true);

            if (renderers.Length == 0)
                return 0;

            // Giữ chênh lệch thứ tự nhỏ giữa
            // các lớp bên trong cùng một prefab.
            // Ví dụ lá ở trước bụi.
            int originalRootOrder =
                renderers[0].sortingOrder;

            int modified = 0;

            foreach (ParticleSystemRenderer renderer
                in renderers)
            {
                if (!renderer)
                    continue;

                int oldRelativeOrder =
                    renderer.sortingOrder -
                    originalRootOrder;

                oldRelativeOrder =
                    Mathf.Clamp(
                        oldRelativeOrder,
                        -2,
                        2
                    );

                renderer.sortingLayerName =
                    sortingLayerName;

                renderer.sortingOrder =
                    sortingOrder + oldRelativeOrder;

                // Particle không tạo shadow map mới.
                renderer.shadowCastingMode =
                    ShadowCastingMode.Off;

                // Có thể nhận bóng đổ nếu URP
                // và Material hỗ trợ.
                renderer.receiveShadows =
                    receiveShadows;

                Material[] materials =
                    renderer.sharedMaterials;

                bool materialsChanged = false;

                for (int i = 0; i < materials.Length; i++)
                {
                    Material original = materials[i];

                    if (!original)
                        continue;

                    if (original.shader == targetShader)
                        continue;

                    bool isOldParticleUnlit =
                        original.shader &&
                        original.shader.name ==
                        "Universal Render Pipeline/Particles/Unlit";

                    if (!overwriteCustomMaterials &&
                        !isOldParticleUnlit)
                    {
                        continue;
                    }

                    Material newMaterial =
                        GetOrCreateLitMaterial(
                            original,
                            targetShader
                        );

                    if (!newMaterial)
                        continue;

                    materials[i] = newMaterial;
                    materialsChanged = true;
                }

                if (materialsChanged)
                {
                    renderer.sharedMaterials =
                        materials;
                }

                modified++;
            }

            PrefabUtility.SaveAsPrefabAsset(
                root,
                prefabPath
            );

            return modified;
        }
        catch (Exception ex)
        {
            Debug.LogError(
                "[Zimbo Particle Rendering] " +
                prefabPath + "\n" + ex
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
    // 6. GET OR CREATE LIT MATERIAL
    // ==========================================

    private Material GetOrCreateLitMaterial(
        Material source,
        Shader shader)
    {
        string sourcePath =
            AssetDatabase.GetAssetPath(source);

        if (string.IsNullOrEmpty(sourcePath))
        {
            Debug.LogWarning(
                "[Zimbo Particle] Material không " +
                "phải asset trong Project: " +
                source.name
            );

            return null;
        }

        string guid =
            AssetDatabase.AssetPathToGUID(sourcePath);

        if (string.IsNullOrEmpty(guid))
            return null;

        string safeName =
            MakeSafeFileName(source.name);

        string path =
            MaterialFolder + "/" +
            safeName + "_" +
            guid.Substring(0, 8) + "_" +
            lightingMode + ".mat";

        Material existing =
            AssetDatabase.LoadAssetAtPath<Material>(path);

        if (existing)
            return existing;

        // Tạo Material mới, không sửa source.
        Material material = new Material(shader);

        material.name =
            safeName + "_" + lightingMode;

        // Giữ texture Alpha từ Material cũ.
        Texture sourceTexture = null;

        if (source.HasProperty("_BaseMap"))
        {
            sourceTexture =
                source.GetTexture("_BaseMap");
        }

        if (!sourceTexture &&
            source.HasProperty("_MainTex"))
        {
            sourceTexture =
                source.GetTexture("_MainTex");
        }

        if (sourceTexture)
        {
            if (material.HasProperty("_BaseMap"))
            {
                material.SetTexture(
                    "_BaseMap",
                    sourceTexture
                );
            }

            if (material.HasProperty("_MainTex"))
            {
                material.SetTexture(
                    "_MainTex",
                    sourceTexture
                );
            }
        }

        Color baseColor = Color.white;

        if (source.HasProperty("_BaseColor"))
        {
            baseColor =
                source.GetColor("_BaseColor");
        }

        if (material.HasProperty("_BaseColor"))
        {
            material.SetColor(
                "_BaseColor",
                baseColor
            );
        }

        // ----------------------------------
        // TRANSPARENT ALPHA BLENDING
        // ----------------------------------

        if (material.HasProperty("_Surface"))
            material.SetFloat("_Surface", 1f);

        if (material.HasProperty("_Blend"))
            material.SetFloat("_Blend", 0f);

        if (material.HasProperty("_Cull"))
            material.SetFloat("_Cull", 0f);

        if (material.HasProperty("_ZWrite"))
            material.SetFloat("_ZWrite", 0f);

        // ZTest LEqual:
        // Particle ở xa Camera hơn Depth đã ghi
        // sẽ không đè lên vật thể phía trước.
        if (material.HasProperty("_ZTest"))
        {
            material.SetFloat(
                "_ZTest",
                (float)CompareFunction.LessEqual
            );
        }

        if (material.HasProperty("_SrcBlend"))
        {
            material.SetInt(
                "_SrcBlend",
                (int)BlendMode.SrcAlpha
            );
        }

        if (material.HasProperty("_DstBlend"))
        {
            material.SetInt(
                "_DstBlend",
                (int)BlendMode.OneMinusSrcAlpha
            );
        }

        if (material.HasProperty("_SrcBlendAlpha"))
        {
            material.SetInt(
                "_SrcBlendAlpha",
                (int)BlendMode.One
            );
        }

        if (material.HasProperty("_DstBlendAlpha"))
        {
            material.SetInt(
                "_DstBlendAlpha",
                (int)BlendMode.OneMinusSrcAlpha
            );
        }

        // Dùng màu hạt từ Particle System.
        if (material.HasProperty("_ColorMode"))
            material.SetFloat("_ColorMode", 0f);

        if (material.HasProperty("_Smoothness"))
            material.SetFloat("_Smoothness", 0.1f);

        material.EnableKeyword(
            "_SURFACE_TYPE_TRANSPARENT"
        );

        material.DisableKeyword("_ALPHATEST_ON");
        material.DisableKeyword("_ALPHAPREMULTIPLY_ON");

        material.SetOverrideTag(
            "RenderType",
            "Transparent"
        );

        material.renderQueue =
            (int)RenderQueue.Transparent;

        AssetDatabase.CreateAsset(
            material,
            path
        );

        return material;
    }

    // ==========================================
    // 7. SHADER SELECTION
    // ==========================================

    private Shader FindTargetShader()
    {
        string shaderName =
            lightingMode == LightingMode.Lit
                ? "Universal Render Pipeline/Particles/Lit"
                : "Universal Render Pipeline/Particles/Simple Lit";

        return Shader.Find(shaderName);
    }

    // ==========================================
    // 8. HELPERS
    // ==========================================

    private static string MakeSafeFileName(
        string name)
    {
        foreach (char invalid in
            Path.GetInvalidFileNameChars())
        {
            name = name.Replace(invalid, '_');
        }

        return name.Replace('/', '_')
                   .Replace('\\', '_');
    }

    private static void EnsureFolder(
        string path)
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
