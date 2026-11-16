
#if UNITY_EDITOR

using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

public static class ZimboPixelAlphaMaterialCreator
{
    private const string SourcePath =
        "Assets/_Project/Art/Material/M_Pixel.mat";

    private const string TargetPath =
        "Assets/_Project/Art/Material/M_Pixel_Alpha.mat";

    private const string ShaderName =
        "Zimbo/PixelLitAlpha";

    [MenuItem(
        "Tools/Zimbo/Materials/Create M_Pixel_Alpha"
    )]
    public static void CreateMaterial()
    {
        Material existing =
            AssetDatabase.LoadAssetAtPath<Material>(
                TargetPath
            );

        if (existing)
        {
            Selection.activeObject = existing;
            EditorGUIUtility.PingObject(existing);

            Debug.Log(
                "[Zimbo Material] M_Pixel_Alpha " +
                "đã tồn tại. Không ghi đè cấu hình."
            );

            return;
        }

        Shader shader = Shader.Find(ShaderName);

        if (!shader)
        {
            Debug.LogError(
                "[Zimbo Material] Không tìm thấy Shader: " +
                ShaderName
            );

            return;
        }

        Material source =
            AssetDatabase.LoadAssetAtPath<Material>(
                SourcePath
            );

        if (!source)
        {
            Debug.LogError(
                "[Zimbo Material] Không tìm thấy " +
                "M_Pixel.mat gốc."
            );

            return;
        }

        Material material = new Material(shader)
        {
            name = "M_Pixel_Alpha"
        };

        Color baseColor = Color.white;

        if (source.HasProperty("_BaseColor"))
        {
            baseColor =
                source.GetColor("_BaseColor");
        }

        material.SetColor(
            "_BaseColor",
            baseColor
        );

        material.SetFloat("_Opacity", 1f);
        material.SetFloat("_AmbientStrength", 1f);

        material.renderQueue =
            (int)RenderQueue.Transparent;

        material.SetOverrideTag(
            "RenderType",
            "Transparent"
        );

        material.doubleSidedGI = true;

        AssetDatabase.CreateAsset(
            material,
            TargetPath
        );

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();

        Selection.activeObject = material;
        EditorGUIUtility.PingObject(material);

        Debug.Log(
            "[Zimbo Material] Đã tạo:\n" +
            TargetPath
        );
    }
}

#endif