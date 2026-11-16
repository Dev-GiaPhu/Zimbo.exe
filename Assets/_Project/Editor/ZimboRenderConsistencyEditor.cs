
#if UNITY_EDITOR

using System;
using System.IO;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using UnityEngine.Tilemaps;

/// <summary>
/// Kiểm tra và đồng bộ render 2.5D cho Zimbo.exe.
///
/// Quy ước:
/// - World Renderer: Default Sorting Layer, Order 0.
/// - Sprite/Tilemap: Material URP Lit.
/// - Particle: URP Particles Simple Lit hoặc Lit.
/// - Không ép Material Particle sang shader Sprite.
/// - Không chỉnh CanvasRenderer/TMP UI.
/// - Sửa những đoạn source code tạo Order sai tại runtime.
/// - Không sửa các hệ thống damage, AI, save hoặc physics.
///
/// Chỉ chạy trong Unity Editor khi người dùng chọn menu.
/// </summary>
public static class ZimboRenderConsistencyEditor
{
    private const string Root = "Assets/_Project";

    private const string PixelMaterialPath =
        "Assets/_Project/Art/Material/M_Pixel.mat";

    private const string GeneratedFolder =
        "Assets/_Project/Art/Material/GeneratedLit";

    private const string LitShader =
        "Universal Render Pipeline/Lit";

    private const string ParticleLitShader =
        "Universal Render Pipeline/Particles/Simple Lit";

    private const string MenuRoot =
        "Tools/Zimbo/Rendering/";

    private static readonly Dictionary<string, string>
        preparedFiles =
            new Dictionary<string, string>();

    private static int checkedRenderers;
    private static int invalidOrders;
    private static int invalidMaterials;
    private static int repairedRenderers;

    [MenuItem(MenuRoot + "01 - Audit World Render")]
    private static void AuditWorld()
    {
        Run(false);
    }

    [MenuItem(MenuRoot + "02 - Apply Render Fixes")]
    private static void ApplyFixes()
    {
        bool confirmed = EditorUtility.DisplayDialog(
            "Zimbo - Render Consistency",
            "Công cụ sẽ:\n\n" +
            "- Đặt World Renderer về Sorting Order 0.\n" +
            "- Sửa Material World về URP Lit phù hợp.\n" +
            "- Sửa những đoạn C# đang ghi đè Sorting.\n" +
            "- Sửa nguồn tạo Material Unlit.\n" +
            "- Sao lưu file C# vào Temp.\n\n" +
            "Không thay đổi Canvas UI hay hệ thống gameplay.\n\n" +
            "Nên commit hoặc backup project trước khi chạy.",
            "Apply Fixes",
            "Cancel"
        );

        if (!confirmed)
            return;

        Run(true);
    }

    private static void Run(bool apply)
    {
        checkedRenderers = 0;
        invalidOrders = 0;
        invalidMaterials = 0;
        repairedRenderers = 0;

        Material pixel =
            AssetDatabase.LoadAssetAtPath<Material>(
                PixelMaterialPath
            );

        Shader particleShader =
            Shader.Find(ParticleLitShader);

        Shader meshShader =
            Shader.Find(LitShader);

        if (!pixel ||
            !IsWorldLit(pixel) ||
            !particleShader ||
            !meshShader)
        {
            Debug.LogError(
                "[Zimbo Render] Thiếu M_Pixel Lit hoặc " +
                "URP Lit/Particle Simple Lit. " +
                "Không thực hiện thay đổi."
            );

            return;
        }

        if (apply)
        {
            preparedFiles.Clear();

            try
            {
                PrepareSourcePatches();
            }
            catch (Exception exception)
            {
                Debug.LogError(
                    "[Zimbo Render] Không thể chuẩn bị " +
                    "bản sửa code. Chưa thay đổi asset.\n" +
                    exception
                );

                return;
            }

            EnsureGeneratedFolder();
        }

        AuditPrefabs(apply, pixel);
        AuditActiveScene(apply, pixel);

        if (apply)
        {
            try
            {
                WriteSourcePatches();

                AssetDatabase.SaveAssets();
                AssetDatabase.Refresh();
            }
            catch (Exception exception)
            {
                Debug.LogError(
                    "[Zimbo Render] Lỗi ghi source:\n" +
                    exception +
                    "\nKiểm tra bản sao trong Temp/" +
                    "ZimboRenderBackups."
                );
            }
        }

        Debug.Log(
            "[Zimbo Render] " +
            (apply ? "APPLY" : "AUDIT") +
            "\nRenderer đã kiểm tra: " +
            checkedRenderers +
            "\nRenderer có Sorting sai: " +
            invalidOrders +
            "\nRenderer có Material không phù hợp: " +
            invalidMaterials +
            "\nRenderer đã sửa: " +
            repairedRenderers
        );

        if (apply)
        {
            EditorUtility.DisplayDialog(
                "Zimbo Render",
                "Đã hoàn tất thao tác đồng bộ.\n\n" +
                "Mở Unity Console để xem kết quả.\n" +
                "Đợi Unity biên dịch mã nguồn mới.\n" +
                "Sau đó chạy Audit lại để kiểm tra.\n\n" +
                "Lưu Scene bằng Ctrl + S.",
                "OK"
            );
        }
    }

    private static void AuditPrefabs(
        bool apply,
        Material pixel)
    {
        string[] guids = AssetDatabase.FindAssets(
            "t:Prefab",
            new[] { Root + "/Prefabs" }
        );

        foreach (string guid in guids)
        {
            string path =
                AssetDatabase.GUIDToAssetPath(guid);

            GameObject root = null;

            try
            {
                root = PrefabUtility.LoadPrefabContents(
                    path
                );

                if (!root)
                    continue;

                bool changed = InspectHierarchy(
                    root,
                    path,
                    apply,
                    pixel
                );

                if (changed && apply)
                {
                    PrefabUtility.SaveAsPrefabAsset(
                        root,
                        path
                    );
                }
            }
            catch (Exception exception)
            {
                Debug.LogError(
                    "[Zimbo Render] Lỗi kiểm tra prefab: " +
                    path + "\n" + exception
                );
            }
            finally
            {
                if (root)
                {
                    PrefabUtility.UnloadPrefabContents(
                        root
                    );
                }
            }
        }
    }

    private static void AuditActiveScene(
        bool apply,
        Material pixel)
    {
        Scene scene =
            SceneManager.GetActiveScene();

        if (!scene.IsValid() || !scene.isLoaded)
            return;

        bool changed = false;

        GameObject[] roots =
            scene.GetRootGameObjects();

        foreach (GameObject root in roots)
        {
            if (!root)
                continue;

            changed |= InspectHierarchy(
                root,
                scene.path,
                apply,
                pixel
            );
        }

        if (changed && apply)
        {
            // Không tự lưu các thay đổi Scene khác
            // mà người dùng đang thực hiện.
            EditorSceneManager.MarkSceneDirty(scene);
        }
    }

    private static bool InspectHierarchy(
        GameObject root,
        string source,
        bool apply,
        Material pixel)
    {
        bool changed = false;

        Renderer[] renderers =
            root.GetComponentsInChildren<Renderer>(
                true
            );

        foreach (Renderer renderer in renderers)
        {
            if (!renderer)
                continue;

            if (!ShouldInspectRenderer(renderer))
                continue;

            checkedRenderers++;

            bool wrongSorting =
                renderer.sortingLayerID != 0 ||
                renderer.sortingOrder != 0;

            Material[] materials =
                renderer.sharedMaterials;

            bool wrongMaterial =
                HasInvalidMaterials(materials);

            if (wrongSorting)
                invalidOrders++;

            if (wrongMaterial)
                invalidMaterials++;

            if (!wrongSorting && !wrongMaterial)
                continue;

            if (!apply)
            {
                Debug.LogWarning(
                    "[Zimbo Render Audit] " +
                    source + " / " +
                    GetHierarchyPath(renderer.transform) +
                    " | Sorting: " +
                    renderer.sortingOrder +
                    " | Material: " +
                    GetMaterialDescription(materials),
                    renderer
                );

                continue;
            }

            Undo.RecordObject(
                renderer,
                "Zimbo Render Consistency"
            );

            renderer.sortingLayerID = 0;
            renderer.sortingOrder = 0;

            if (wrongMaterial)
            {
                Material[] updated =
                    new Material[materials.Length];

                for (int i = 0; i < materials.Length; i++)
                {
                    Material original = materials[i];

                    if (IsWorldLit(original))
                    {
                        updated[i] = original;
                    }
                    else if (
                        renderer is SpriteRenderer ||
                        renderer is TilemapRenderer)
                    {
                        updated[i] = pixel;
                    }
                    else
                    {
                        updated[i] = GetOrCreateLitMaterial(
                            original,
                            renderer is ParticleSystemRenderer
                        );
                    }
                }

                renderer.sharedMaterials = updated;
            }

            EditorUtility.SetDirty(renderer);

            changed = true;
            repairedRenderers++;
        }

        return changed;
    }

    /// <summary>
    /// Chỉ kiểm tra những Renderer thuộc World.
    /// UI TextMeshPro cần shader riêng để hiển thị SDF.
    /// </summary>
    private static bool ShouldInspectRenderer(
        Renderer renderer)
    {
        if (renderer.GetComponent<TMPro.TMP_Text>())
            return false;

        return renderer is SpriteRenderer ||
               renderer is TilemapRenderer ||
               renderer is ParticleSystemRenderer ||
               renderer is MeshRenderer ||
               renderer is LineRenderer ||
               renderer is TrailRenderer;
    }

    private static bool HasInvalidMaterials(
        Material[] materials)
    {
        if (materials == null ||
            materials.Length == 0)
        {
            return true;
        }

        foreach (Material material in materials)
        {
            if (!IsWorldLit(material))
                return true;
        }

        return false;
    }

    /// <summary>
    /// Chấp nhận các shader URP nhận ánh sáng 3D.
    /// Không coi Sprite-Lit-Default 2D là thay thế
    /// tương đương cho URP 3D Lit.
    /// </summary>
    private static bool IsWorldLit(Material material)
    {
        if (!material || !material.shader)
            return false;

        string name = material.shader.name;

        return name == LitShader ||
               name == "Universal Render Pipeline/Simple Lit" ||
               name == ParticleLitShader ||
               name == "Universal Render Pipeline/Particles/Lit" ||
               name == "Zimbo/PlayerHitWhiteFlashLit";
    }

    private static string GetMaterialDescription(
        Material[] materials)
    {
        if (materials == null || materials.Length == 0)
            return "Missing Material";

        List<string> names = new List<string>();

        foreach (Material material in materials)
        {
            names.Add(
                material && material.shader
                    ? material.name + " (" +
                      material.shader.name + ")"
                    : "Missing"
            );
        }

        return string.Join(", ", names);
    }

    private static string GetHierarchyPath(
        Transform target)
    {
        string result = target.name;

        while (target.parent)
        {
            target = target.parent;
            result = target.name + "/" + result;
        }

        return result;
    }

    private static void EnsureGeneratedFolder()
    {
        if (AssetDatabase.IsValidFolder(GeneratedFolder))
            return;

        AssetDatabase.CreateFolder(
            Root + "/Art/Material",
            "GeneratedLit"
        );
    }

    /// <summary>
    /// Tạo Material Lit riêng cho Mesh/Particle
    /// nếu không thể sử dụng M_Pixel.
    /// Material gốc không bị ghi đè.
    /// </summary>
    private static Material GetOrCreateLitMaterial(
        Material original,
        bool particle)
    {
        string shaderName = particle
            ? ParticleLitShader
            : LitShader;

        Shader shader = Shader.Find(shaderName);

        if (!shader)
            return original;

        string assetPath = original
            ? AssetDatabase.GetAssetPath(original)
            : string.Empty;

        string sourceGuid =
            string.IsNullOrEmpty(assetPath)
                ? "Default"
                : AssetDatabase.AssetPathToGUID(assetPath);

        string kind = particle ? "Particle" : "Mesh";

        string destination =
            GeneratedFolder +
            "/M_Zimbo_" + kind +
            "_" + sourceGuid + "_Lit.mat";

        Material existing =
            AssetDatabase.LoadAssetAtPath<Material>(
                destination
            );

        if (existing)
            return existing;

        Material result = new Material(shader);

        result.name = Path.GetFileNameWithoutExtension(
            destination
        );

        Texture originalTexture = null;
        Color originalColor = Color.white;
        bool transparent = particle;

        if (original)
        {
            if (original.HasProperty("_BaseMap"))
                originalTexture =
                    original.GetTexture("_BaseMap");

            if (!originalTexture &&
                original.HasProperty("_MainTex"))
            {
                originalTexture =
                    original.GetTexture("_MainTex");
            }

            if (original.HasProperty("_BaseColor"))
            {
                originalColor =
                    original.GetColor("_BaseColor");
            }
            else if (original.HasProperty("_Color"))
            {
                originalColor =
                    original.GetColor("_Color");
            }

            transparent =
                original.renderQueue >= 3000 ||
                (original.HasProperty("_Surface") &&
                 original.GetFloat("_Surface") > 0.5f);
        }

        if (result.HasProperty("_BaseMap"))
        {
            result.SetTexture(
                "_BaseMap",
                originalTexture
            );
        }

        if (result.HasProperty("_MainTex"))
        {
            result.SetTexture(
                "_MainTex",
                originalTexture
            );
        }

        if (result.HasProperty("_BaseColor"))
            result.SetColor("_BaseColor", originalColor);

        if (result.HasProperty("_Color"))
            result.SetColor("_Color", originalColor);

        if (result.HasProperty("_Cull"))
            result.SetFloat("_Cull", 0f);

        if (result.HasProperty("_Surface"))
        {
            result.SetFloat(
                "_Surface",
                transparent ? 1f : 0f
            );
        }

        if (result.HasProperty("_ZWrite"))
        {
            result.SetFloat(
                "_ZWrite",
                transparent ? 0f : 1f
            );
        }

        if (result.HasProperty("_ZTest"))
        {
            result.SetFloat(
                "_ZTest",
                (float)CompareFunction.LessEqual
            );
        }

        if (transparent)
        {
            if (result.HasProperty("_Blend"))
                result.SetFloat("_Blend", 0f);

            if (result.HasProperty("_SrcBlend"))
            {
                result.SetInt(
                    "_SrcBlend",
                    (int)BlendMode.SrcAlpha
                );
            }

            if (result.HasProperty("_DstBlend"))
            {
                result.SetInt(
                    "_DstBlend",
                    (int)BlendMode.OneMinusSrcAlpha
                );
            }

            result.EnableKeyword(
                "_SURFACE_TYPE_TRANSPARENT"
            );

            result.SetOverrideTag(
                "RenderType",
                "Transparent"
            );

            result.renderQueue =
                (int)RenderQueue.Transparent;
        }
        else
        {
            result.renderQueue =
                (int)RenderQueue.Geometry;
        }

        AssetDatabase.CreateAsset(
            result,
            destination
        );

        return result;
    }

    // ================================================
    // KIỂM TRA VÀ SỬA SOURCE CODE
    // ================================================

    /// <summary>
    /// Chỉ thay đúng các đoạn có trong main đã kiểm tra.
    /// Nếu source khác mẫu, từ chối thay thay vì ghi đè
    /// toàn bộ file có thể đã được người dùng chỉnh sửa.
    /// </summary>
    private static void PrepareSourcePatches()
    {
        const string enemy =
            Root + "/Scripts/Enemies/";

        const string player =
            Root + "/Scripts/Player/";

        const string editor =
            Root + "/Editor/";

        // AXE: không cộng Sorting Order.
        Patch(
            enemy + "ZimboAxeCombat.cs",
            "int sortingOrder = bodyRenderer.sortingOrder +\n" +
            "            projectileSortingOffset;",
            "int sortingOrder = 0;"
        );

        Patch(
            enemy + "ZimboAxeCombat.cs",
            "[SerializeField] private int projectileSortingOffset = 1;",
            "[HideInInspector]\n" +
            "    [SerializeField] private int projectileSortingOffset = 0;"
        );

        Patch(
            enemy + "ZimboAxeProjectile.cs",
            "spriteRenderer.sortingLayerID =\n" +
            "                ownerRenderer.sortingLayerID;",
            "spriteRenderer.sharedMaterial =\n" +
            "                ownerRenderer.sharedMaterial;"
        );

        Patch(
            enemy + "ZimboAxeProjectile.cs",
            "spriteRenderer.sortingOrder = sortingOrder;",
            "spriteRenderer.sortingLayerID = 0;\n" +
            "        spriteRenderer.sortingOrder = 0;"
        );

        // Đạn Player: không đặt phía trước World bằng Order.
        Patch(
            player + "ZimboWeaponCombat.cs",
            "int sortingLayer = renderer\n" +
            "            ? renderer.sortingLayerID\n" +
            "            : 0;",
            "int sortingLayer = 0;"
        );

        Patch(
            player + "ZimboWeaponCombat.cs",
            "int sortingOrder = renderer\n" +
            "            ? renderer.sortingOrder + 5\n" +
            "            : 100;",
            "int sortingOrder = 0;"
        );

        Patch(
            player + "ZimboWeaponCombat.cs",
            "sortingOrder + 1\n        );",
            "sortingOrder\n        );"
        );

        Patch(
            player + "ZimboProjectile.cs",
            "spriteRenderer.sortingLayerID =\n" +
            "            sortingLayer;\n\n" +
            "        spriteRenderer.sortingOrder =\n" +
            "            sortingOrder;",
            "spriteRenderer.sortingLayerID = 0;\n" +
            "        spriteRenderer.sortingOrder = 0;"
        );

        // Muzzle Flash.
        Patch(
            player + "ZimboMuzzleFlash.cs",
            "renderer.sortingLayerID = sortingLayer;",
            "renderer.sortingLayerID = 0;"
        );

        Patch(
            player + "ZimboMuzzleFlash.cs",
            "renderer.sortingOrder =\n" +
            "                    sortingOrder + relativeOrder;",
            "renderer.sortingOrder = 0;"
        );

        Patch(
            player + "ZimboMuzzleFlash.cs",
            "main.sortingLayerID = sortingLayer;",
            "main.sortingLayerID = 0;"
        );

        Patch(
            player + "ZimboMuzzleFlash.cs",
            "main.sortingOrder = sortingOrder;",
            "main.sortingOrder = 0;"
        );

        // Vũ khí Player.
        Patch(
            player + "WeaponVisualDirection.cs",
            "weaponRenderer.sortingLayerID =\n" +
            "            bodyRenderer.sortingLayerID;",
            "weaponRenderer.sortingLayerID = 0;"
        );

        Patch(
            player + "WeaponVisualDirection.cs",
            "weaponRenderer.sortingOrder =\n" +
            "            bodyRenderer.sortingOrder +\n" +
            "            (direction == \"Up\" ? -1 : 1);",
            "weaponRenderer.sortingOrder = 0;"
        );

        // Icon dấu hỏi/chấm than.
        Patch(
            enemy + "ZimboAwarenessIndicator.cs",
            "private int sortingOrder = 100;",
            "private int sortingOrder = 0;"
        );

        Patch(
            enemy + "ZimboAwarenessIndicator.cs",
            "iconRenderer.sortingOrder = sortingOrder;",
            "iconRenderer.sortingOrder = 0;"
        );

        // Overlay nháy trắng sử dụng Lit shader riêng.
        Patch(
            player + "ZimboPlayerDamageFeedback.cs",
            "\"Zimbo/PlayerHitWhiteFlash\"",
            "\"Zimbo/PlayerHitWhiteFlashLit\""
        );

        Patch(
            player + "ZimboPlayerDamageFeedback.cs",
            "overlay.sortingLayerID = source.sortingLayerID;",
            "overlay.sortingLayerID = 0;"
        );

        Patch(
            player + "ZimboPlayerDamageFeedback.cs",
            "overlay.sortingOrder = source.sortingOrder + 1;",
            "overlay.sortingOrder = 0;"
        );

        // Overlay lệch rất nhỏ về phía Camera
        // để tránh trùng hoàn toàn depth của sprite gốc.
        Patch(
            player + "ZimboPlayerDamageFeedback.cs",
            "overlayTransform.localPosition = Vector3.zero;\n" +
            "        overlayTransform.localRotation",
            "overlayTransform.localPosition = Vector3.zero;\n" +
            "        Camera overlayCamera = Camera.main;\n" +
            "        if (overlayCamera)\n" +
            "            overlayTransform.position -=\n" +
            "                overlayCamera.transform.forward * 0.01f;\n" +
            "        overlayTransform.localRotation"
        );

        // Sóng Zimbo Big: thay shader Unlit bằng Lit.
        Patch(
            enemy + "ZimboGroundShockwave.cs",
            "Shader.Find(\"Sprites/Default\")",
            "Shader.Find(\"" + ParticleLitShader + "\")"
        );

        Patch(
            enemy + "ZimboGroundShockwave.cs",
            "\"Universal Render Pipeline/Unlit\"",
            "\"Universal Render Pipeline/Simple Lit\""
        );

        Patch(
            enemy + "ZimboGroundShockwave.cs",
            "runtimeMaterial.name =\n" +
            "            \"Zimbo_Big_Shockwave_Runtime\";",
            "runtimeMaterial.name =\n" +
            "            \"Zimbo_Big_Shockwave_Runtime\";\n\n" +
            "        runtimeMaterial.SetFloat(\"_Surface\", 1f);\n" +
            "        runtimeMaterial.SetFloat(\"_ZWrite\", 0f);\n" +
            "        runtimeMaterial.SetInt(\"_SrcBlend\", 5);\n" +
            "        runtimeMaterial.SetInt(\"_DstBlend\", 10);\n" +
            "        runtimeMaterial.SetOverrideTag(\n" +
            "            \"RenderType\", \"Transparent\");\n" +
            "        runtimeMaterial.EnableKeyword(\n" +
            "            \"_SURFACE_TYPE_TRANSPARENT\");\n" +
            "        runtimeMaterial.renderQueue = 3000;"
        );

        // Editor tạo Zimbo mới.
        Patch(
            editor + "ZimboEnemySetupEditor.cs",
            "renderer.sortingOrder = 10;",
            "renderer.sortingLayerID = 0;\n" +
            "            renderer.sortingOrder = 0;\n" +
            "            renderer.sharedMaterial =\n" +
            "                AssetDatabase.LoadAssetAtPath<Material>(\n" +
            "                    \"Assets/_Project/Art/Material/M_Pixel.mat\"\n" +
            "                );"
        );

        // Editor tạo Impact và Grass không được
        // tiếp tục tạo Material Unlit/Order cao.
        Patch(
            editor + "ZimboImpactSetupEditor.cs",
            "renderer.sortingOrder = 90;",
            "renderer.sortingOrder = 0;"
        );

        Patch(
            editor + "ZimboImpactSetupEditor.cs",
            "\"Universal Render Pipeline/Particles/Unlit\"",
            "\"" + ParticleLitShader + "\""
        );

        Patch(
            editor + "ZimboGrassLeafSetupEditor.cs",
            "renderer.sortingOrder = 100;",
            "renderer.sortingOrder = 0;"
        );

        Patch(
            editor + "ZimboGrassLeafSetupEditor.cs",
            "renderer.sortingOrder = 90;",
            "renderer.sortingOrder = 0;"
        );

        Patch(
            editor + "ZimboGrassLeafSetupEditor.cs",
            "\"Universal Render Pipeline/Particles/Unlit\"",
            "\"" + ParticleLitShader + "\""
        );

        Patch(
            editor + "ZimboParticleRenderSetupEditor.cs",
            "sortingOrder + oldRelativeOrder;",
            "0;"
        );

        // Editor preview hiệu ứng súng.
        Patch(
            editor + "WeaponVisualDirectionEditor.cs",
            "int order = weaponRenderer\n" +
            "            ? weaponRenderer.sortingOrder + 6\n" +
            "            : 106;",
            "int order = 0;"
        );
    }

    /// <summary>
    /// Áp dụng thay đổi trên bản sao trong bộ nhớ.
    /// Chưa ghi file ra đĩa tại bước này.
    /// </summary>
    private static void Patch(
        string assetPath,
        string oldText,
        string newText)
    {
        string text;

        if (!preparedFiles.TryGetValue(
            assetPath,
            out text))
        {
            string fullPath = Path.Combine(
                Directory.GetParent(Application.dataPath)
                    .FullName,
                assetPath
            );

            if (!File.Exists(fullPath))
            {
                throw new FileNotFoundException(
                    assetPath
                );
            }

            text = File.ReadAllText(fullPath)
                .Replace("\r\n", "\n");
        }

        int first = text.IndexOf(
            oldText,
            StringComparison.Ordinal
        );

        if (first >= 0)
        {
            int second = text.IndexOf(
                oldText,
                first + oldText.Length,
                StringComparison.Ordinal
            );

            if (second >= 0)
            {
                throw new InvalidOperationException(
                    "Đoạn code xuất hiện nhiều lần: " +
                    assetPath + "\n" + oldText
                );
            }

            text = text.Substring(0, first) +
                   newText +
                   text.Substring(first + oldText.Length);
        }
        else if (!text.Contains(newText))
        {
            throw new InvalidOperationException(
                "Code không giống phiên bản đã kiểm tra.\n" +
                "File: " + assetPath +
                "\nĐoạn cần tìm: " + oldText +
                "\nKhông tự ghi đè để tránh mất code mới."
            );
        }

        preparedFiles[assetPath] = text;
    }

    /// <summary>
    /// Ghi source đã kiểm tra với backup trong Temp.
    /// Backup nằm ngoài Assets nên không bị Unity import.
    /// </summary>
    private static void WriteSourcePatches()
    {
        string projectRoot =
            Directory.GetParent(Application.dataPath)
                .FullName;

        string backupRoot = Path.Combine(
            projectRoot,
            "Temp",
            "ZimboRenderBackups"
        );

        foreach (KeyValuePair<string, string> pair
                 in preparedFiles)
        {
            string fullPath = Path.Combine(
                projectRoot,
                pair.Key
            );

            string original =
                File.ReadAllText(fullPath);

            if (original.Replace("\r\n", "\n") == pair.Value)
                continue;

            string backupPath = Path.Combine(
                backupRoot,
                pair.Key
            ) + ".bak";

            string backupFolder =
                Path.GetDirectoryName(backupPath);

            if (!Directory.Exists(backupFolder))
                Directory.CreateDirectory(backupFolder);

            if (!File.Exists(backupPath))
            {
                File.WriteAllText(
                    backupPath,
                    original
                );
            }

            File.WriteAllText(
                fullPath,
                pair.Value
            );

            Debug.Log(
                "[Zimbo Render] Đã sửa source: " +
                pair.Key
            );
        }
    }
}

#endif
