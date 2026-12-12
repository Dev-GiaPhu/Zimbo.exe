using UnityEditor;
using UnityEditor.SceneManagement;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Đặt các HUD (Sinh tồn, Tiến trình, Chế tạo) thành GameObject thật
/// trong Canvas của Scene ZimboOnlineWorld, cạnh thanh HP và đồng hồ,
/// để chỉnh trực tiếp trong Scene/Inspector.
///
/// - Tự chạy MỘT lần: chỉ thêm HUD còn thiếu, không bao giờ ghi đè
///   HUD đã có trong Scene (giữ nguyên chỉnh sửa tay).
/// - Muốn dựng lại từ đầu: Tools/Zimbo/HUD/Dựng lại HUD trong Scene.
/// </summary>
[InitializeOnLoad]
public static class ZimboHudSceneTools
{
    private const string ScenePath = "Assets/_Project/Scenes/ZimboOnlineWorld.unity";
    private const string StyleAssetPath = "Assets/_Project/Data/UI/ZimboGameMenuStyle.asset";
    private const string SessionKey = "Zimbo.HUD.SceneSetup.v12";

    static ZimboHudSceneTools()
    {
        if (Application.isBatchMode || SessionState.GetBool(SessionKey, false))
            return;

        EditorApplication.delayCall += AutoSetup;
    }

    private static void AutoSetup()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode ||
            EditorApplication.isCompiling ||
            EditorApplication.isUpdating)
        {
            EditorApplication.delayCall += AutoSetup;
            return;
        }

        SessionState.SetBool(SessionKey, true);
        PlaceInScene(false);
    }

    [MenuItem("Tools/Zimbo/HUD/Thêm HUD còn thiếu vào Scene")]
    private static void AddMissingMenu()
    {
        PlaceInScene(false);
    }

    [MenuItem("Tools/Zimbo/HUD/Dựng lại HUD trong Scene (xóa bản cũ)")]
    private static void RebuildMenu()
    {
        if (EditorUtility.DisplayDialog(
                "Zimbo HUD",
                "Xóa SurvivalHUD / ProgressionHUD / CraftingHUD trong Scene ZimboOnlineWorld và dựng lại theo mặc định?\nChỉnh sửa tay trên các HUD này sẽ mất.",
                "Dựng lại",
                "Hủy"))
        {
            PlaceInScene(true);
        }
    }

    private static void PlaceInScene(bool rebuild)
    {
        if (!System.IO.File.Exists(ScenePath))
            return;

        Scene scene = SceneManager.GetSceneByPath(ScenePath);
        bool wasLoaded = scene.IsValid() && scene.isLoaded;
        bool wasDirty = wasLoaded && scene.isDirty;

        if (!wasLoaded)
            scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Additive);

        try
        {
            RectTransform canvas = FindHudCanvas(scene);

            if (!canvas)
            {
                Debug.LogWarning("[Zimbo HUD] Không tìm thấy Canvas trong " + ScenePath);
                return;
            }

            bool changed = false;

            if (rebuild)
            {
                changed |= Remove<ZimboSurvivalHUD>(canvas);
                changed |= Remove<ZimboProgressionHUD>(canvas);
                changed |= Remove<ZimboCraftingHUD>(canvas);
                changed |= Remove<ZimboCraftingStationUI>(canvas);
                changed |= Remove<ZimboChatUI>(canvas);
                changed |= Remove<ZimboPlayerIndicatorHUD>(canvas);
                changed |= Remove<ZimboDamageFlash>(canvas);
                changed |= Remove<ZimboVendingMachineUI>(canvas);
                changed |= Remove<ZimboBuildPalette>(canvas);
                changed |= Remove<ZimboHudCallouts>(canvas);
                changed |= Remove<ZimboFlagIndicators>(canvas);
                changed |= Remove<ZimboFlagNameDialog>(canvas);
            }

            ZimboGameMenuStyle style = AssetDatabase.LoadAssetAtPath<ZimboGameMenuStyle>(StyleAssetPath);
            ZimboMenuUIBuilder ui = new ZimboMenuUIBuilder(style);

            if (!SceneHas<ZimboSurvivalHUD>(scene))
            {
                Register(ZimboSurvivalHUD.Build(ui, canvas).gameObject);
                changed = true;
            }

            if (!SceneHas<ZimboProgressionHUD>(scene))
            {
                Register(ZimboProgressionHUD.Build(ui, canvas).gameObject);
                changed = true;
            }

            if (!SceneHas<ZimboCraftingHUD>(scene))
            {
                Register(ZimboCraftingHUD.Build(ui, canvas).gameObject);
                changed = true;
            }

            if (!SceneHas<ZimboCraftingStationUI>(scene))
            {
                Register(ZimboCraftingStationUI.Build(ui, canvas).gameObject);
                changed = true;
            }

            // Bảng chế tạo cũ thiếu dòng khi có thêm công thức (ví dụ giường bị cắt): thêm dòng vào Scene.
            ZimboRecipeBook recipeBook = ZimboRecipeBook.Load();
            if (recipeBook)
            {
                foreach (ZimboCraftingStationUI station in Object.FindObjectsByType<ZimboCraftingStationUI>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                {
                    if (station.gameObject.scene != scene)
                        continue;

                    Undo.RecordObject(station, "Add recipe rows");
                    if (station.EnsureRecipeRows(recipeBook.Recipes.Count) > 0)
                    {
                        EditorUtility.SetDirty(station);
                        changed = true;
                    }
                }
            }

            if (!SceneHas<ZimboDamageFlash>(scene))
            {
                Register(ZimboDamageFlash.Build(canvas).gameObject);
                changed = true;
            }

            if (!SceneHas<ZimboPlayerIndicatorHUD>(scene))
            {
                Register(ZimboPlayerIndicatorHUD.Build(ui, canvas).gameObject);
                changed = true;
            }

            if (!SceneHas<ZimboChatUI>(scene))
            {
                Register(ZimboChatUI.Build(ui, canvas).gameObject);
                changed = true;
            }

            if (!SceneHas<ZimboFlagIndicators>(scene))
            {
                Register(ZimboFlagIndicators.Build(ui, canvas).gameObject);
                changed = true;
            }

            if (!SceneHas<ZimboFlagNameDialog>(scene))
            {
                Register(ZimboFlagNameDialog.Build(ui, canvas).gameObject);
                changed = true;
            }

            if (!SceneHas<ZimboHudCallouts>(scene))
            {
                Register(ZimboHudCallouts.Build(ui, canvas).gameObject);
                changed = true;
            }

            if (!SceneHas<ZimboBuildPalette>(scene))
            {
                Register(ZimboBuildPalette.Build(canvas).gameObject);
                changed = true;
            }

            if (!SceneHas<ZimboVendingMachineUI>(scene))
            {
                Register(ZimboVendingMachineUI.Build(ui, canvas).gameObject);
                changed = true;
            }

            if (!SceneHas<ZimboSleepTransition>(scene))
            {
                Register(ZimboSleepTransition.Build(canvas).gameObject);
                changed = true;
            }

            // Thẻ nâng cấp: thêm icon / độ hiếm vào HUD đã có (không đổi vị trí người dùng chỉnh).
            foreach (GameObject root in scene.GetRootGameObjects())
            {
                // Máy bán hàng: nâng bố cục hàng (giá bị cắt, nút Buy lệch) một lần theo phiên bản.
                foreach (ZimboVendingMachineUI vending in root.GetComponentsInChildren<ZimboVendingMachineUI>(true))
                {
                    if (vending.UpgradeLayout())
                    {
                        EditorUtility.SetDirty(vending);
                        changed = true;
                    }
                }

                foreach (ZimboSurvivalHUD survival in root.GetComponentsInChildren<ZimboSurvivalHUD>(true))
                {
                    bool survivalChanged = survival.RemoveDuplicateCoordinatesInSceneEditor();
                    survivalChanged |= survival.EnsureDeathButtonsLayoutInSceneEditor();
                    if (survivalChanged)
                    {
                        EditorUtility.SetDirty(survival);
                        changed = true;
                    }
                }

                foreach (ZimboBuildPalette palette in root.GetComponentsInChildren<ZimboBuildPalette>(true))
                {
                    if (palette.EnsureScrollableEditor())
                    {
                        EditorUtility.SetDirty(palette);
                        changed = true;
                    }
                }

                foreach (ZimboProgressionHUD progression in root.GetComponentsInChildren<ZimboProgressionHUD>(true))
                {
                    if (progression.EnsureCardExtras())
                    {
                        EditorUtility.SetDirty(progression);
                        changed = true;
                    }
                }

                foreach (ZimboSleepTransition sleepTransition in root.GetComponentsInChildren<ZimboSleepTransition>(true))
                {
                    if (sleepTransition.RepairSceneLayout())
                    {
                        EditorUtility.SetDirty(sleepTransition);
                        changed = true;
                    }
                }
            }

            foreach (GameObject root in scene.GetRootGameObjects())
            {
                foreach (ZimboOnlineWorldTimeHUD timeHUD in root.GetComponentsInChildren<ZimboOnlineWorldTimeHUD>(true))
                {
                    TMP_Text sceneCoordinates = timeHUD.transform.Find("WorldCoordinates")
                        ? timeHUD.transform.Find("WorldCoordinates").GetComponent<TMP_Text>()
                        : null;

                    if (!sceneCoordinates)
                    {
                        ZimboGameMenuStyle coordinateStyle = AssetDatabase.LoadAssetAtPath<ZimboGameMenuStyle>(StyleAssetPath);
                        ZimboMenuUIBuilder coordinateBuilder = new ZimboMenuUIBuilder(coordinateStyle);
                        sceneCoordinates = coordinateBuilder.CreateText(
                            timeHUD.GetComponent<RectTransform>(),
                            "X --   Z --",
                            coordinateStyle.smallFontSize * 0.72f,
                            new Color(0.82f, 0.66f, 0.2f, 1f),
                            TextAlignmentOptions.Right,
                            28f,
                            200f);
                        sceneCoordinates.name = "WorldCoordinates";
                        EditorUtility.SetDirty(sceneCoordinates);
                        changed = true;
                    }

                    if (timeHUD.BindCoordinateTextInSceneEditor(sceneCoordinates))
                    {
                        EditorUtility.SetDirty(timeHUD);
                        changed = true;
                    }
                }
            }

            if (!changed)
                return;

            EditorSceneManager.MarkSceneDirty(scene);

            // Scene đang mở và có thay đổi chưa lưu của người dùng: chỉ đánh dấu, không tự lưu.
            if (!wasDirty)
                EditorSceneManager.SaveScene(scene);

            Debug.Log("[Zimbo HUD] Đã đặt HUD vào Canvas của " + ScenePath + " (chỉnh trực tiếp trong Scene).");
        }
        finally
        {
            if (!wasLoaded)
                EditorSceneManager.CloseScene(scene, true);
        }
    }

    // Canvas chứa thanh HP sẵn có; không có thì lấy Canvas gốc (Screen Space) đầu tiên.
    private static RectTransform FindHudCanvas(Scene scene)
    {
        Canvas fallback = null;

        foreach (GameObject root in scene.GetRootGameObjects())
        {
            foreach (Canvas canvas in root.GetComponentsInChildren<Canvas>(true))
            {
                if (!canvas.isRootCanvas || canvas.renderMode == RenderMode.WorldSpace)
                    continue;

                if (canvas.transform.Find("PlayerHeathBar"))
                    return (RectTransform)canvas.transform;

                if (!fallback)
                    fallback = canvas;
            }
        }

        return fallback ? (RectTransform)fallback.transform : null;
    }

    // Tìm trong cả Scene (người dùng có thể đã kéo HUD ra khỏi Canvas).
    private static bool SceneHas<T>(Scene scene) where T : Component
    {
        foreach (GameObject root in scene.GetRootGameObjects())
        {
            if (root.GetComponentInChildren<T>(true))
                return true;
        }

        return false;
    }

    private static bool Remove<T>(RectTransform canvas) where T : Component
    {
        T existing = canvas.GetComponentInChildren<T>(true);

        if (!existing)
            return false;

        Object.DestroyImmediate(existing.gameObject);
        return true;
    }

    private static void Register(GameObject go)
    {
        go.transform.SetAsLastSibling();
        Undo.RegisterCreatedObjectUndo(go, "Zimbo HUD");
    }
}
