using System.IO;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Công cụ Editor cho Menu Game.
///
/// Tạo (hoặc cập nhật) asset
/// Assets/_Project/Resources/UI/ZimboGameMenuStyle.asset
/// với font pixel và sprite nút của Asset Pack hiện có.
/// Menu tự tải asset này khi chạy, không cần sửa Scene.
/// </summary>
public static class ZimboGameMenuSetupTools
{
    private const string StyleAssetPath =
        "Assets/_Project/Resources/UI/ZimboGameMenuStyle.asset";

    // Các font pixel trong Assets/_Project/Fonts không có
    // chữ tiếng Việt có dấu (ế, ạ, đ, ư...). Chữ của Menu
    // dùng LiberationSans (có đủ dấu); tiêu đề ZIMBO.EXE
    // chỉ có chữ in hoa nên dùng font pixel.
    private const string BodyFontPath =
        "Assets/TextMesh Pro/Resources/Fonts & Materials/" +
        "LiberationSans SDF.asset";

    private const string TitleFontPath =
        "Assets/_Project/Fonts/Pixelmania SDF.asset";

    private const string ButtonSpritePath =
        "Assets/_Project/Art/PostApocalypse_AssetPack_v1.1.2/" +
        "UI/Menu/Main Menu/Blank_Not-Pressed.png";

    private const string ButtonPressedSpritePath =
        "Assets/_Project/Art/PostApocalypse_AssetPack_v1.1.2/" +
        "UI/Menu/Main Menu/Blank_Pressed.png";

    [MenuItem("Tools/Zimbo/Menu/Tạo hoặc cập nhật Menu Style")]
    public static void CreateOrUpdateStyle()
    {
        ZimboGameMenuStyle style =
            AssetDatabase.LoadAssetAtPath<ZimboGameMenuStyle>(
                StyleAssetPath
            );

        bool created = false;

        if (!style)
        {
            string folder = Path.GetDirectoryName(StyleAssetPath)
                .Replace('\\', '/');

            EnsureFolder(folder);

            style =
                ScriptableObject.CreateInstance<ZimboGameMenuStyle>();

            AssetDatabase.CreateAsset(style, StyleAssetPath);
            created = true;
        }

        // Chỉ gán khi đang trống, không ghi đè lựa chọn
        // người dùng đã chỉnh trong Inspector.
        if (!style.bodyFont)
        {
            style.bodyFont =
                AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(
                    BodyFontPath
                );
        }

        if (!style.titleFont)
        {
            style.titleFont =
                AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(
                    TitleFontPath
                );
        }

        if (!style.buttonSprite)
            style.buttonSprite = LoadFirstSprite(ButtonSpritePath);

        if (!style.buttonPressedSprite)
        {
            style.buttonPressedSprite =
                LoadFirstSprite(ButtonPressedSpritePath);
        }

        // Sprite nút đã có màu riêng: không nhuộm thêm.
        if (style.buttonSprite &&
            style.buttonColor == ZimboGameMenuStyle.DefaultButtonColor)
        {
            style.buttonColor = Color.white;
        }

        EditorUtility.SetDirty(style);
        AssetDatabase.SaveAssets();

        Selection.activeObject = style;

        Debug.Log(
            "[Zimbo Menu] " +
            (created ? "Đã tạo " : "Đã cập nhật ") +
            StyleAssetPath +
            "\nFont: " + (style.bodyFont ? style.bodyFont.name : "trống") +
            " | Nút: " +
            (style.buttonSprite ? style.buttonSprite.name : "trống"),
            style
        );
    }

    private static Sprite LoadFirstSprite(string path)
    {
        Sprite sprite = FindSprite(path);

        if (sprite)
            return sprite;

        // Ảnh nút đang nhập dạng Multiple nhưng chưa cắt
        // Sprite nào. Chuyển sang Single, lọc Point (giữ nét
        // pixel) và đặt viền 9-slice để nút co giãn đẹp.
        TextureImporter importer =
            AssetImporter.GetAtPath(path) as TextureImporter;

        if (!importer)
            return null;

        importer.textureType = TextureImporterType.Sprite;
        importer.spriteImportMode = SpriteImportMode.Single;
        importer.filterMode = FilterMode.Point;
        importer.textureCompression =
            TextureImporterCompression.Uncompressed;
        importer.spriteBorder = new Vector4(4f, 4f, 4f, 4f);
        importer.SaveAndReimport();

        return FindSprite(path);
    }

    private static Sprite FindSprite(string path)
    {
        return AssetDatabase
            .LoadAllAssetsAtPath(path)
            .OfType<Sprite>()
            .OrderBy(sprite => sprite.name)
            .FirstOrDefault();
    }

    private static void EnsureFolder(string folder)
    {
        if (AssetDatabase.IsValidFolder(folder))
            return;

        string parent = Path.GetDirectoryName(folder)
            .Replace('\\', '/');

        EnsureFolder(parent);

        AssetDatabase.CreateFolder(
            parent,
            Path.GetFileName(folder)
        );
    }
}
