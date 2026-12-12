using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

/// <summary>
/// Bản build chỉ giữ biến thể shader mà có Material dùng tới. Material che khuất (dither) được tạo lúc chạy
/// từ Material URP Lit gốc, nên biến thể như _ALPHATEST_ON (cây, cỏ cắt alpha) bị lược bỏ khỏi bản build
/// → lại gần cây thì cây hiện thành khung vuông tối.
/// Công cụ này tạo sẵn một Material dither cho mỗi bộ từ khóa của Material Lit trong dự án
/// (Resources/Rendering/OccluderVariants) để Unity giữ đủ biến thể. Tự chạy trước mỗi lần build.
/// </summary>
public sealed class ZimboOccluderVariantBaker : IPreprocessBuildWithReport
{
    private const string Folder = "Assets/_Project/Resources/Rendering/OccluderVariants";
    private const string LitShaderName = "Universal Render Pipeline/Lit";

    public int callbackOrder => -100;

    public void OnPreprocessBuild(BuildReport report)
    {
        Bake();
    }

    [MenuItem("Tools/Zimbo/Rendering/Tạo biến thể shader che khuất cho bản build")]
    public static void Bake()
    {
        Shader dither = Shader.Find("Zimbo/OccluderDitherLit");
        if (!dither)
        {
            Debug.LogWarning("[Zimbo Occluder] Không tìm thấy shader Zimbo/OccluderDitherLit.");
            return;
        }

        if (!AssetDatabase.IsValidFolder(Folder))
        {
            Directory.CreateDirectory(Folder);
            AssetDatabase.Refresh();
        }

        int created = 0;

        foreach (string guid in AssetDatabase.FindAssets("t:Material", new[] { "Assets/_Project" }))
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            if (path.StartsWith(Folder))
                continue;

            Material source = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (!source || !source.shader || source.shader.name != LitShaderName)
                continue;

            string[] keywords = source.shaderKeywords;
            System.Array.Sort(keywords);
            string key = keywords.Length == 0 ? "Base" : string.Join("_", keywords).Replace("__", "_").Trim('_');
            string target = Folder + "/Occluder_" + key + ".mat";

            if (File.Exists(target))
                continue;

            Material variant = new Material(dither) { name = "Occluder_" + key };
            variant.shaderKeywords = keywords;
            variant.renderQueue = source.renderQueue;
            if (source.HasProperty("_AlphaClip"))
                variant.SetFloat("_AlphaClip", source.GetFloat("_AlphaClip"));
            if (source.HasProperty("_Surface"))
                variant.SetFloat("_Surface", source.GetFloat("_Surface"));

            AssetDatabase.CreateAsset(variant, target);
            created++;
        }

        if (created > 0)
            AssetDatabase.SaveAssets();

        Debug.Log("[Zimbo Occluder] Biến thể shader che khuất: tạo mới " + created + " Material trong " + Folder + ".");
    }
}
