using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Bổ sung thanh cuộn dọc cho Inventory hiện tại.
/// Không tạo Canvas hoặc thay đổi thiết kế Slot.
/// </summary>
public static class ZimboInventoryScrollbarTools
{
    private const string PrefabPath =
        "Assets/_Project/Resources/UI/ZimboInventoryUI.prefab";

    [MenuItem("Tools/Zimbo/Inventory/Add Vertical Scrollbar")]
    private static void AddVerticalScrollbar()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
            return;

        if (PrefabStageUtility.GetCurrentPrefabStage() != null)
        {
            Debug.LogWarning(
                "[Zimbo UI] Hãy Save và thoát Prefab Mode."
            );

            return;
        }

        GameObject prefab =
            AssetDatabase.LoadAssetAtPath<GameObject>(
                PrefabPath
            );

        if (!prefab)
        {
            Debug.LogError(
                "[Zimbo UI] Không tìm thấy Inventory Prefab."
            );

            return;
        }

        GameObject root = null;

        try
        {
            root = PrefabUtility.LoadPrefabContents(
                PrefabPath
            );

            ScrollRect scroll = null;

            foreach (ScrollRect candidate in
                root.GetComponentsInChildren<ScrollRect>(true))
            {
                if (candidate.name == "BagScrollView")
                {
                    scroll = candidate;
                    break;
                }
            }

            if (!scroll)
            {
                Debug.LogError(
                    "[Zimbo UI] Không tìm thấy BagScrollView."
                );

                return;
            }

            if (scroll.verticalScrollbar)
            {
                Debug.Log(
                    "[Zimbo UI] Đã có Vertical Scrollbar. " +
                    "Không thay đổi thiết kế hiện tại."
                );

                return;
            }

            if (!EditorUtility.DisplayDialog(
                "Inventory Scrollbar",
                "Thêm thanh cuộn bên phải BagScrollView?",
                "Add",
                "Cancel"))
                return;

            const string backupFolder =
                "Assets/_Project/UIBackups";

            if (!AssetDatabase.IsValidFolder(backupFolder))
            {
                AssetDatabase.CreateFolder(
                    "Assets/_Project",
                    "UIBackups"
                );
            }

            string backupPath =
                AssetDatabase.GenerateUniqueAssetPath(
                    backupFolder +
                    "/ZimboInventoryUI_BeforeScrollbar.prefab"
                );

            if (!AssetDatabase.CopyAsset(
                PrefabPath, backupPath))
            {
                Debug.LogError(
                    "[Zimbo UI] Không thể tạo bản sao lưu."
                );

                return;
            }

            // Thanh cuộn nằm cùng cấp với Viewport.
            // Không đặt bên trong BagGrid hoặc RectMask2D.
            RectTransform viewport = scroll.viewport
                ? scroll.viewport
                : scroll.transform as RectTransform;

            if (!viewport)
                return;

            RectTransform parent =
                viewport.parent as RectTransform;

            if (!parent)
                return;

            GameObject scrollbarObject = new GameObject(
                "VerticalScrollbar",
                typeof(RectTransform),
                typeof(CanvasRenderer),
                typeof(Image),
                typeof(Scrollbar)
            );

            RectTransform scrollbarRect =
                scrollbarObject.GetComponent<RectTransform>();

            scrollbarRect.SetParent(parent, false);

            // Bám theo cạnh phải của Viewport,
            // giữ nguyên kích thước vùng hiển thị túi.
            scrollbarRect.anchorMin = new Vector2(
                viewport.anchorMax.x,
                viewport.anchorMin.y
            );

            scrollbarRect.anchorMax = new Vector2(
                viewport.anchorMax.x,
                viewport.anchorMax.y
            );

            scrollbarRect.pivot =
                new Vector2(0f, 0.5f);

            scrollbarRect.sizeDelta =
                new Vector2(16f, viewport.sizeDelta.y);

            float rightOffset =
                viewport.offsetMax.x;

            float centerY =
                Mathf.Lerp(
                    viewport.offsetMin.y,
                    viewport.offsetMax.y,
                    0.5f
                );

            scrollbarRect.anchoredPosition =
                new Vector2(
                    rightOffset + 8f,
                    centerY
                );

            scrollbarRect.SetAsLastSibling();

            Image background =
                scrollbarObject.GetComponent<Image>();

            background.color =
                new Color(0.15f, 0.12f, 0.18f, 1f);

            background.raycastTarget = true;

            // Vùng chuyển động của tay kéo.
            GameObject slidingArea = new GameObject(
                "SlidingArea",
                typeof(RectTransform)
            );

            RectTransform slidingRect =
                slidingArea.GetComponent<RectTransform>();

            slidingRect.SetParent(scrollbarRect, false);

            slidingRect.anchorMin = Vector2.zero;
            slidingRect.anchorMax = Vector2.one;

            slidingRect.offsetMin =
                new Vector2(2f, 2f);

            slidingRect.offsetMax =
                new Vector2(-2f, -2f);

            GameObject handleObject = new GameObject(
                "Handle",
                typeof(RectTransform),
                typeof(CanvasRenderer),
                typeof(Image)
            );

            RectTransform handleRect =
                handleObject.GetComponent<RectTransform>();

            handleRect.SetParent(slidingRect, false);

            handleRect.anchorMin = Vector2.zero;
            handleRect.anchorMax = Vector2.one;

            handleRect.offsetMin = Vector2.zero;
            handleRect.offsetMax = Vector2.zero;

            Image handleImage =
                handleObject.GetComponent<Image>();

            handleImage.color =
                new Color(0.78f, 0.70f, 0.57f, 1f);

            handleImage.raycastTarget = true;

            Scrollbar scrollbar =
                scrollbarObject.GetComponent<Scrollbar>();

            scrollbar.handleRect = handleRect;
            scrollbar.targetGraphic = handleImage;

            scrollbar.direction =
                Scrollbar.Direction.BottomToTop;

            scrollbar.transition =
                Selectable.Transition.None;

            scrollbar.numberOfSteps = 0;
            scrollbar.value = 1f;

            // Kết nối với ScrollRect hiện tại.
            scroll.vertical = true;
            scroll.horizontal = false;

            scroll.verticalScrollbar = scrollbar;

            // Tự ẩn khi toàn bộ Item vừa trong Viewport.
            // Không tự thay đổi kích thước Viewport.
            scroll.verticalScrollbarVisibility =
                ScrollRect.ScrollbarVisibility.AutoHide;

            scroll.verticalScrollbarSpacing = 0f;

            PrefabUtility.SaveAsPrefabAsset(
                root,
                PrefabPath,
                out bool success
            );

            if (!success)
            {
                Debug.LogError(
                    "[Zimbo UI] Không lưu được Prefab."
                );

                return;
            }

            Debug.Log(
                "[Zimbo UI] Đã thêm Vertical Scrollbar." +
                "\nBackup: " + backupPath
            );
        }
        catch (System.Exception exception)
        {
            Debug.LogException(exception);
        }
        finally
        {
            if (root)
                PrefabUtility.UnloadPrefabContents(root);
        }

        AssetDatabase.SaveAssets();
    }
}