
#if UNITY_EDITOR

using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

/// <summary>
/// Cập nhật Material Bat Wave cho Color Over Lifetime.
///
/// Chỉ sửa M_BatArcWave.mat.
/// Giữ Shader Lit/Simple Lit đang sử dụng.
/// Không sửa Mesh, Prefab hoặc Combat.
///
/// Chạy một lần sau khi nâng cấp hai script Bat Wave.
/// </summary>
public static class ZimboBatWaveMaterialUpgradeEditor
{
    private const string MaterialPath =
        "Assets/_Project/Prefabs/Combat/Bat/" +
        "M_BatArcWave.mat";

    [MenuItem(
        "Tools/Zimbo/Particles/Enable Bat Wave Gradient"
    )]
    private static void Upgrade()
    {
        Material material =
            AssetDatabase.LoadAssetAtPath<Material>(
                MaterialPath
            );

        if (!material)
        {
            EditorUtility.DisplayDialog(
                "Bat Wave Gradient",
                "Không tìm thấy M_BatArcWave.mat.\n\n" +
                "Hãy tạo prefab Bat Wave bằng tool " +
                "Generate Bat Pixel Arc Wave trước.",
                "OK"
            );

            return;
        }

        if (!material.HasProperty("_Surface"))
        {
            Debug.LogWarning(
                "[Bat Wave] Material hiện tại không có " +
                "property _Surface. Hãy dùng " +
                "URP/Simple Lit hoặc URP/Lit.",
                material
            );

            return;
        }

        Undo.RecordObject(
            material,
            "Enable Bat Wave Transparent Gradient"
        );

        // Transparent Surface:
        // cần thiết để Alpha Gradient có tác dụng.
        material.SetFloat("_Surface", 1f);

        // Alpha Blend tiêu chuẩn.
        if (material.HasProperty("_Blend"))
            material.SetFloat("_Blend", 0f);

        if (material.HasProperty("_AlphaClip"))
            material.SetFloat("_AlphaClip", 0f);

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

        // Transparent không ghi Depth,
        // nhưng vẫn đọc Depth của vật thể phía trước.
        if (material.HasProperty("_ZWrite"))
            material.SetFloat("_ZWrite", 0f);

        if (material.HasProperty("_ZTest"))
        {
            material.SetInt(
                "_ZTest",
                (int)CompareFunction.LessEqual
            );
        }

        if (material.HasProperty("_Cull"))
            material.SetFloat("_Cull", 0f);

        material.EnableKeyword(
            "_SURFACE_TYPE_TRANSPARENT"
        );

        material.DisableKeyword("_ALPHATEST_ON");

        material.SetOverrideTag(
            "RenderType",
            "Transparent"
        );

        material.renderQueue =
            (int)RenderQueue.Transparent;

        EditorUtility.SetDirty(material);

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();

        Selection.activeObject = material;

        Debug.Log(
            "[Bat Wave] Material đã chuyển sang " +
            "Transparent Alpha Blend. " +
            "Color Over Lifetime có thể fade.",
            material
        );

        EditorUtility.DisplayDialog(
            "Bat Wave Gradient",
            "Đã cập nhật M_BatArcWave.mat.\n\n" +
            "Bây giờ chọn PF_BatArcWave để chỉnh " +
            "Color Over Lifetime trong Inspector.\n\n" +
            "Mesh và Gameplay không bị thay đổi.",
            "OK"
        );
    }
}

#endif
