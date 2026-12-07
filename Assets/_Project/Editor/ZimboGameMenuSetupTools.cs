using System.Collections.Generic;
using System.IO;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;

/// <summary>
/// Công cụ Editor cho Menu Game.
///
/// Tools/Zimbo/Menu/Tạo Menu (Scene + Prefab):
/// - Style:  Assets/_Project/Data/UI/ZimboGameMenuStyle.asset
/// - Prefab: Assets/_Project/Prefabs/UI/PF_ZimboMainMenu.prefab
/// - Prefab: Assets/_Project/Resources/UI/PF_ZimboPauseMenu.prefab
///           (tự tạo trong Scene Online, giống Inventory UI)
/// - Scene:  Assets/_Project/Scenes/ZimboMainMenu.unity
/// - Build Settings: ZimboMainMenu là Scene đầu tiên.
///
/// Lần đầu mở dự án sau khi có script này, công cụ tự chạy
/// MỘT lần nếu Scene/Prefab Menu chưa tồn tại. Không ghi đè
/// file đã có, trừ khi chọn "Dựng lại Prefab Menu".
/// </summary>
[InitializeOnLoad]
public static class ZimboGameMenuSetupTools
{
    private const string StyleAssetPath =
        "Assets/_Project/Data/UI/ZimboGameMenuStyle.asset";

    private const string MainMenuPrefabPath =
        "Assets/_Project/Prefabs/UI/PF_ZimboMainMenu.prefab";

    private const string PauseMenuPrefabPath =
        "Assets/_Project/Resources/UI/PF_ZimboPauseMenu.prefab";

    private const string MainMenuScenePath =
        "Assets/_Project/Scenes/ZimboMainMenu.unity";

    private const string OnlineScenePath =
        "Assets/_Project/Scenes/ZimboOnlineWorld.unity";

    // Chữ trong game là tiếng Anh: dùng font pixel của dự án.
    private const string BodyFontPath =
        "Assets/_Project/Fonts/pixelpro-2p SDF.asset";

    private const string TitleFontPath =
        "Assets/_Project/Fonts/Pixelmania SDF.asset";

    private const string ButtonSpritePath =
        "Assets/_Project/Art/PostApocalypse_AssetPack_v1.1.2/" +
        "UI/Menu/Main Menu/Blank_Not-Pressed.png";

    private const string ButtonPressedSpritePath =
        "Assets/_Project/Art/PostApocalypse_AssetPack_v1.1.2/" +
        "UI/Menu/Main Menu/Blank_Pressed.png";

    private const string GameTitle = "ZIMBO.EXE";

    private const string AutoSetupSessionKey = "Zimbo.Menu.AutoSetupDone";

    // ==================================================
    // TỰ TẠO MỘT LẦN
    // ==================================================

    static ZimboGameMenuSetupTools()
    {
        if (Application.isBatchMode ||
            SessionState.GetBool(AutoSetupSessionKey, false))
        {
            return;
        }

        EditorApplication.delayCall += AutoSetupIfMissing;
    }

    private static void AutoSetupIfMissing()
    {
        SessionState.SetBool(AutoSetupSessionKey, true);

        if (EditorApplication.isPlayingOrWillChangePlaymode ||
            EditorApplication.isCompiling)
        {
            return;
        }

        bool missing =
            !File.Exists(MainMenuPrefabPath) ||
            !File.Exists(PauseMenuPrefabPath) ||
            !File.Exists(MainMenuScenePath);

        if (!missing)
            return;

        Debug.Log("[Zimbo Menu] Chưa có Scene/Prefab Menu, tự tạo...");

        SetupAll(false);
    }

    // ==================================================
    // MENU EDITOR
    // ==================================================

    [MenuItem("Tools/Zimbo/Menu/Tạo Menu (Scene + Prefab)")]
    public static void SetupAllMenu()
    {
        SetupAll(false);
    }

    [MenuItem("Tools/Zimbo/Menu/Dựng lại Prefab Menu (sau khi sửa Style)")]
    public static void RebuildPrefabsMenu()
    {
        SetupAll(true);
    }

    [MenuItem("Tools/Zimbo/Menu/Mở Scene Menu chính")]
    public static void OpenMainMenuScene()
    {
        if (!File.Exists(MainMenuScenePath))
            SetupAll(false);

        if (EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            EditorSceneManager.OpenScene(MainMenuScenePath);
    }

    /// <summary>Dùng cho -executeMethod (batch mode).</summary>
    public static void SetupAllBatch()
    {
        SetupAll(true);
    }

    // ==================================================
    // TẠO TẤT CẢ
    // ==================================================

    public static void SetupAll(bool rebuildPrefabs)
    {
        ZimboGameMenuStyle style = CreateOrUpdateStyle();
        ZimboMenuUIBuilder ui = new ZimboMenuUIBuilder(style);

        // Scene tạm (Additive) chứa đối tượng dựng prefab:
        // không làm bẩn Scene người dùng đang mở.
        Scene temp = EditorSceneManager.NewScene(
            NewSceneSetup.EmptyScene,
            NewSceneMode.Additive
        );

        try
        {
            if (rebuildPrefabs || !File.Exists(MainMenuPrefabPath))
            {
                GameObject go = CreateInScene(temp, "PF_ZimboMainMenu");
                go.AddComponent<ZimboMainMenu>().Build(ui, GameTitle);
                SavePrefab(go, MainMenuPrefabPath);
            }

            if (rebuildPrefabs || !File.Exists(PauseMenuPrefabPath))
            {
                GameObject go = CreateInScene(temp, "PF_ZimboPauseMenu");
                go.AddComponent<ZimboPauseMenu>().Build(ui);
                SavePrefab(go, PauseMenuPrefabPath);
            }
        }
        finally
        {
            EditorSceneManager.CloseScene(temp, true);
        }

        if (!File.Exists(MainMenuScenePath))
            CreateMainMenuScene();

        UpdateBuildSettings();

        AssetDatabase.SaveAssets();

        Debug.Log(
            "[Zimbo Menu] Xong.\n" +
            "Scene: " + MainMenuScenePath + "\n" +
            "Prefab: " + MainMenuPrefabPath + "\n" +
            "Prefab: " + PauseMenuPrefabPath + "\n" +
            "Build Settings: ZimboMainMenu là Scene đầu tiên."
        );
    }

    private static GameObject CreateInScene(Scene scene, string name)
    {
        GameObject go = new GameObject(name);
        SceneManager.MoveGameObjectToScene(go, scene);
        return go;
    }

    private static void SavePrefab(GameObject go, string path)
    {
        EnsureFolder(Path.GetDirectoryName(path).Replace('\\', '/'));
        PrefabUtility.SaveAsPrefabAsset(go, path);
        Object.DestroyImmediate(go);
    }

    // ==================================================
    // SCENE MENU CHÍNH
    // ==================================================

    private static void CreateMainMenuScene()
    {
        Scene scene = EditorSceneManager.NewScene(
            NewSceneSetup.EmptyScene,
            NewSceneMode.Additive
        );

        try
        {
            GameObject cameraGo = CreateInScene(scene, "Main Camera");
            cameraGo.tag = "MainCamera";

            Camera camera = cameraGo.AddComponent<Camera>();
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = Color.black;
            camera.orthographic = true;

            GameObject eventSystem = CreateInScene(scene, "EventSystem");
            eventSystem.AddComponent<EventSystem>();
            eventSystem.AddComponent<InputSystemUIInputModule>();

            GameObject prefab =
                AssetDatabase.LoadAssetAtPath<GameObject>(MainMenuPrefabPath);

            GameObject instance =
                (GameObject)PrefabUtility.InstantiatePrefab(prefab, scene);

            instance.name = "PF_ZimboMainMenu";

            EnsureFolder(Path.GetDirectoryName(MainMenuScenePath).Replace('\\', '/'));
            EditorSceneManager.SaveScene(scene, MainMenuScenePath);
        }
        finally
        {
            EditorSceneManager.CloseScene(scene, true);
        }
    }

    private static void UpdateBuildSettings()
    {
        List<EditorBuildSettingsScene> scenes =
            EditorBuildSettings.scenes.ToList();

        scenes.RemoveAll(s => s.path == MainMenuScenePath);
        scenes.Insert(0, new EditorBuildSettingsScene(MainMenuScenePath, true));

        // Scene Online phải có trong Build để Menu tải được.
        if (!scenes.Any(s => s.path == OnlineScenePath) &&
            File.Exists(OnlineScenePath))
        {
            scenes.Add(new EditorBuildSettingsScene(OnlineScenePath, true));
        }

        EditorBuildSettings.scenes = scenes.ToArray();
    }

    // ==================================================
    // STYLE
    // ==================================================

    [MenuItem("Tools/Zimbo/Menu/Chọn Menu Style")]
    public static void SelectStyle()
    {
        Selection.activeObject = CreateOrUpdateStyle();
    }

    public static ZimboGameMenuStyle CreateOrUpdateStyle()
    {
        ZimboGameMenuStyle style =
            AssetDatabase.LoadAssetAtPath<ZimboGameMenuStyle>(StyleAssetPath);

        if (!style)
        {
            EnsureFolder(Path.GetDirectoryName(StyleAssetPath).Replace('\\', '/'));

            style = ScriptableObject.CreateInstance<ZimboGameMenuStyle>();
            AssetDatabase.CreateAsset(style, StyleAssetPath);
        }

        TMP_FontAsset pixelBody =
            AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(BodyFontPath);

        // Bản trước dùng LiberationSans (cho tiếng Việt). Game
        // dùng tiếng Anh nên chuyển sang font pixel của dự án.
        if (!style.bodyFont ||
            style.bodyFont.name.StartsWith("LiberationSans"))
        {
            style.bodyFont = pixelBody;
        }

        if (!style.titleFont)
        {
            style.titleFont =
                AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(TitleFontPath);
        }

        if (!style.buttonSprite)
            style.buttonSprite = LoadFirstSprite(ButtonSpritePath);

        if (!style.buttonPressedSprite)
            style.buttonPressedSprite = LoadFirstSprite(ButtonPressedSpritePath);

        // Sprite nút đã có màu riêng: không nhuộm thêm.
        if (style.buttonSprite &&
            style.buttonColor == ZimboGameMenuStyle.DefaultButtonColor)
        {
            style.buttonColor = Color.white;
        }

        EditorUtility.SetDirty(style);
        AssetDatabase.SaveAssets();

        return style;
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
        importer.textureCompression = TextureImporterCompression.Uncompressed;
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

        string parent = Path.GetDirectoryName(folder).Replace('\\', '/');

        EnsureFolder(parent);

        AssetDatabase.CreateFolder(parent, Path.GetFileName(folder));
    }
}
