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

    // Ảnh Menu (logo, nút, khung, nền) vẽ riêng cho Zimbo.exe.
    private const string MenuArtFolder = "Assets/_Project/Art/Menu";

    private const string CharacterArtFolder =
        "Assets/_Project/Art/PostApocalypse_AssetPack_v1.1.2";

    // Ảnh 9-slice: viền 3 pixel.
    private static readonly string[] SlicedArt =
    {
        "Menu_Panel",
        "Menu_Button",
        "Menu_Button_Hover",
        "Menu_Button_Pressed",
        "Menu_Button_Disabled",
        "Menu_Field"
    };

    private const string GameTitle = "ZIMBO.EXE";

    // Đổi khóa khi nâng cấp giao diện để công cụ tự chạy lại
    // trong phiên Editor đang mở.
    // Gắn HudVersion để mỗi lần đổi bố cục HUD, Editor kiểm tra lại ngay (không chờ mở lại Unity).
    private static readonly string AutoSetupSessionKey = "Zimbo.Menu.AutoSetupDone.v7." + ZimboSurvivalHUD.HudVersion;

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

        ZimboGameMenuStyle style =
            AssetDatabase.LoadAssetAtPath<ZimboGameMenuStyle>(StyleAssetPath);

        bool outdated =
            !style ||
            style.styleVersion < ZimboGameMenuStyle.CurrentVersion;

        // Prefab Menu trong World cũ chưa có gợi ý phím [F].
        if (!missing && !outdated)
        {
            GameObject pausePrefab =
                AssetDatabase.LoadAssetAtPath<GameObject>(PauseMenuPrefabPath);

            // HUD giờ nằm trong Scene ZimboOnlineWorld (ZimboHudSceneTools):
            // prefab Menu cũ còn chứa HUD thì dựng lại để bỏ đi.
            outdated =
                pausePrefab &&
                (!pausePrefab.GetComponentInChildren<ZimboInteractionPrompt>(true) ||
                 pausePrefab.GetComponentInChildren<ZimboSurvivalHUD>(true) ||
                 pausePrefab.GetComponentInChildren<ZimboProgressionHUD>(true) ||
                 pausePrefab.GetComponentInChildren<ZimboCraftingHUD>(true));
        }

        if (!missing && !outdated)
            return;

        // Người dùng tự chỉnh prefab Menu trong Editor: KHÔNG tự dựng lại (sẽ mất chỉnh sửa).
        // Chỉ tự tạo khi còn thiếu; muốn dựng lại thì dùng menu Tools/Zimbo/Menu.
        if (!missing)
        {
            Debug.Log("[Zimbo Menu] Prefab Menu khác bản mặc định; giữ nguyên chỉnh sửa của bạn (Tools/Zimbo/Menu để dựng lại).");
            return;
        }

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
        ConfigureMenuArt();

        ZimboGameMenuStyle style =
            AssetDatabase.LoadAssetAtPath<ZimboGameMenuStyle>(StyleAssetPath);

        if (!style)
        {
            EnsureFolder(Path.GetDirectoryName(StyleAssetPath).Replace('\\', '/'));

            style = ScriptableObject.CreateInstance<ZimboGameMenuStyle>();
            AssetDatabase.CreateAsset(style, StyleAssetPath);
        }

        // Style cũ (phiên bản trước): đưa màu, cỡ chữ, kích
        // thước về giá trị mặc định mới, giữ Body Font.
        if (style.styleVersion < ZimboGameMenuStyle.CurrentVersion)
        {
            TMP_FontAsset keepFont = style.bodyFont;

            ZimboGameMenuStyle defaults =
                ScriptableObject.CreateInstance<ZimboGameMenuStyle>();

            EditorUtility.CopySerialized(defaults, style);
            Object.DestroyImmediate(defaults);

            style.bodyFont = keepFont;
            style.styleVersion = ZimboGameMenuStyle.CurrentVersion;
        }

        // Font pixel của dự án (LiberationSans chỉ dùng cho
        // tiếng Việt, game dùng tiếng Anh).
        if (!style.bodyFont ||
            style.bodyFont.name.StartsWith("LiberationSans"))
        {
            style.bodyFont =
                AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(BodyFontPath);
        }

        if (!style.titleFont)
            style.titleFont = style.bodyFont;

        style.buttonSprite = KeepOr(style.buttonSprite, MenuSprite("Menu_Button"));
        style.buttonHoverSprite = KeepOr(style.buttonHoverSprite, MenuSprite("Menu_Button_Hover"));
        style.buttonPressedSprite = KeepOr(style.buttonPressedSprite, MenuSprite("Menu_Button_Pressed"));
        style.buttonDisabledSprite = KeepOr(style.buttonDisabledSprite, MenuSprite("Menu_Button_Disabled"));
        style.panelSprite = KeepOr(style.panelSprite, MenuSprite("Menu_Panel"));
        style.fieldSprite = KeepOr(style.fieldSprite, MenuSprite("Menu_Field"));
        style.logoSprite = KeepOr(style.logoSprite, MenuSprite("Menu_Logo"));
        style.skySprite = KeepOr(style.skySprite, MenuSprite("Menu_Sky"));
        style.moonSprite = KeepOr(style.moonSprite, MenuSprite("Menu_Moon"));
        style.glowSprite = KeepOr(style.glowSprite, MenuSprite("Menu_Glow"));
        style.pixelSprite = KeepOr(style.pixelSprite, MenuSprite("Menu_Pixel"));

        if (!style.skylineFar)
            style.skylineFar = MenuTexture("Menu_Skyline_Far");

        if (!style.skylineNear)
            style.skylineNear = MenuTexture("Menu_Skyline_Near");

        style.playerIdleFrames = KeepFrames(style.playerIdleFrames,
            "Character/Main/Idle/Character_side_idle-Sheet6.png");

        style.zombieSmallIdleFrames = KeepFrames(style.zombieSmallIdleFrames,
            "Enemies/Zombie_Small/Zombie_Small_Side-left_Idle-Sheet6.png");

        style.zombieBigIdleFrames = KeepFrames(style.zombieBigIdleFrames,
            "Enemies/Zombie_Big/Zombie_Big_Side-left_Idle-Sheet6.png");

        style.zombieAxeIdleFrames = KeepFrames(style.zombieAxeIdleFrames,
            "Enemies/Zombie_Axe/Zombie_Axe_Side_Idle-Sheet6.png");

        // Sprite nút đã có màu riêng: không nhuộm thêm.
        if (style.buttonSprite)
            style.buttonColor = Color.white;

        EditorUtility.SetDirty(style);
        AssetDatabase.SaveAssets();

        return style;
    }

    /// <summary>
    /// Thiết lập nhập ảnh Menu: Sprite, lọc Point (giữ nét
    /// pixel), không nén, viền 9-slice cho nút/khung, ảnh
    /// thành phố lặp ngang (Repeat).
    /// </summary>
    private static void ConfigureMenuArt()
    {
        if (!AssetDatabase.IsValidFolder(MenuArtFolder))
        {
            Debug.LogWarning("[Zimbo Menu] Thiếu thư mục ảnh " + MenuArtFolder);
            return;
        }

        string[] guids = AssetDatabase.FindAssets("t:Texture2D", new[] { MenuArtFolder });

        foreach (string guid in guids)
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            string name = Path.GetFileNameWithoutExtension(path);

            TextureImporter importer = AssetImporter.GetAtPath(path) as TextureImporter;

            if (!importer)
                continue;

            bool sliced = SlicedArt.Contains(name);
            bool skyline = name.StartsWith("Menu_Skyline");
            bool soft = name == "Menu_Glow";

            Vector4 border = sliced ? new Vector4(3f, 3f, 3f, 3f) : Vector4.zero;
            FilterMode filter = soft ? FilterMode.Bilinear : FilterMode.Point;
            TextureWrapMode wrap = skyline ? TextureWrapMode.Repeat : TextureWrapMode.Clamp;

            bool upToDate =
                importer.textureType == TextureImporterType.Sprite &&
                importer.spriteImportMode == SpriteImportMode.Single &&
                importer.filterMode == filter &&
                importer.wrapMode == wrap &&
                importer.spriteBorder == border &&
                Mathf.Approximately(importer.spritePixelsPerUnit, 100f) &&
                importer.textureCompression == TextureImporterCompression.Uncompressed &&
                !importer.mipmapEnabled;

            if (upToDate)
                continue;

            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.spritePixelsPerUnit = 100f;
            importer.filterMode = filter;
            importer.wrapMode = wrap;
            importer.mipmapEnabled = false;
            importer.alphaIsTransparency = true;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.spriteBorder = border;
            importer.SaveAndReimport();
        }
    }

    private static Sprite MenuSprite(string name)
    {
        return AssetDatabase.LoadAssetAtPath<Sprite>(MenuArtFolder + "/" + name + ".png");
    }

    private static Texture2D MenuTexture(string name)
    {
        return AssetDatabase.LoadAssetAtPath<Texture2D>(MenuArtFolder + "/" + name + ".png");
    }

    private static Sprite KeepOr(Sprite current, Sprite fallback)
    {
        return current ? current : fallback;
    }

    private static Sprite[] KeepFrames(Sprite[] current, string relativePath)
    {
        if (current != null && current.Length > 0 && current[0])
            return current;

        // Sprite Sheet đã cắt sẵn (_00 ... _05), sắp theo tên.
        return AssetDatabase
            .LoadAllAssetsAtPath(CharacterArtFolder + "/" + relativePath)
            .OfType<Sprite>()
            .OrderBy(sprite => sprite.name)
            .ToArray();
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
