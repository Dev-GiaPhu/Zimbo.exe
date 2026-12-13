using UnityEditor;
using UnityEditor.Build;
using UnityEngine;

/// <summary>
/// Đặt icon ứng dụng (Player Settings > Default Icon) cho bản build.
/// - Ảnh gốc: Art/AppIcon/Zimbo_AppIcon.png (1024x1024).
/// - Tự chạy một lần khi Unity mở project, và chạy lại trước mỗi lần build bằng Tools/Zimbo/Build.
/// - Có thể chạy tay: Tools/Zimbo/Build/Apply App Icon.
/// </summary>
[InitializeOnLoad]
public static class ZimboAppIconTools
{
    public const string IconPath = "Assets/_Project/Art/AppIcon/Zimbo_AppIcon.png";

    static ZimboAppIconTools()
    {
        EditorApplication.delayCall += () =>
        {
            if (!EditorApplication.isPlayingOrWillChangePlaymode)
                Apply(false);
        };
    }

    [MenuItem("Tools/Zimbo/Build/Apply App Icon")]
    public static void ApplyFromMenu()
    {
        Apply(true);
    }

    /// <summary>Gán ảnh làm Default Icon. Trả về false nếu không tìm thấy ảnh.</summary>
    public static bool Apply(bool log)
    {
        TextureImporter importer = AssetImporter.GetAtPath(IconPath) as TextureImporter;
        if (importer == null)
        {
            if (log) Debug.LogWarning("[Zimbo Icon] Không tìm thấy ảnh icon: " + IconPath);
            return false;
        }

        // Icon cần ảnh gốc không nén, không mipmap để Unity tạo các cỡ .ico sắc nét.
        bool importerChanged = false;
        if (importer.textureType != TextureImporterType.Default) { importer.textureType = TextureImporterType.Default; importerChanged = true; }
        if (importer.mipmapEnabled) { importer.mipmapEnabled = false; importerChanged = true; }
        if (importer.textureCompression != TextureImporterCompression.Uncompressed) { importer.textureCompression = TextureImporterCompression.Uncompressed; importerChanged = true; }
        if (importer.maxTextureSize < 1024) { importer.maxTextureSize = 1024; importerChanged = true; }
        if (importer.npotScale != TextureImporterNPOTScale.None) { importer.npotScale = TextureImporterNPOTScale.None; importerChanged = true; }
        if (importerChanged)
            importer.SaveAndReimport();

        Texture2D icon = AssetDatabase.LoadAssetAtPath<Texture2D>(IconPath);
        if (icon == null)
            return false;

        Texture2D[] current = PlayerSettings.GetIcons(NamedBuildTarget.Unknown, IconKind.Any);
        if (current != null && current.Length > 0 && current[0] == icon)
        {
            if (log) Debug.Log("[Zimbo Icon] Icon đã được đặt sẵn.");
            return true;
        }

        PlayerSettings.SetIcons(NamedBuildTarget.Unknown, new[] { icon }, IconKind.Any);
        AssetDatabase.SaveAssets();
        Debug.Log("[Zimbo Icon] Đã đặt Default Icon = " + IconPath);
        return true;
    }
}
