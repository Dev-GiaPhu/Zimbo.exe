using System;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Tự động tạo Nearby Panel bên phải màn hình.
///
/// - Độc lập với InventorySlideRoot.
/// - Sử dụng danh sách một cột, mỗi Slot là ô dài.
/// - Kế thừa Sprite, Font và Scrollbar của Inventory.
/// - Tự động gán các reference cho Nearby UI.
/// - Sao lưu Prefab trước khi thay đổi.
/// - Không thay đổi bố cục Inventory và Hotbar cũ.
/// </summary>
public static class ZimboNearbyUIPrefabTools
{
    private const string PrefabPath =
        "Assets/_Project/Resources/UI/ZimboInventoryUI.prefab";

    private const string BackupFolder =
        "Assets/_Project/UIBackups";

    // Kích thước giao diện theo đơn vị RectTransform.
    private const float PanelWidth = 400f;
    private const float PanelHeight = 600f;

    // Khoảng cách Nearby với mép phải màn hình
    // khi Panel mở hoàn toàn.
    private const float RightMargin = 16f;

    private const float ScrollWidth = 340f;
    private const float ScrollHeight = 430f;

    private const float SlotWidth = 320f;
    private const float SlotHeight = 88f;

    [MenuItem("Tools/Zimbo/Inventory/Create Nearby Panel")]
    private static void CreateNearbyPanel()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
        {
            Debug.LogWarning(
                "[Zimbo Nearby] Hãy thoát Play Mode."
            );

            return;
        }

        if (PrefabStageUtility.GetCurrentPrefabStage() != null)
        {
            EditorUtility.DisplayDialog(
                "Zimbo Nearby",
                "Hãy lưu và thoát Prefab Mode trước.",
                "OK"
            );

            return;
        }

        GameObject asset =
            AssetDatabase.LoadAssetAtPath<GameObject>(
                PrefabPath
            );

        if (!asset)
        {
            Debug.LogError(
                "[Zimbo Nearby] Không tìm thấy Inventory Prefab."
            );

            return;
        }

        if (!EditorUtility.DisplayDialog(
            "Create Nearby Panel",
            "Tạo Nearby Panel tại mép phải màn hình.\n\n" +
            "Mỗi vật phẩm sử dụng một ô dài nằm ngang.\n" +
            "Nearby có animation trượt độc lập với Inventory.\n\n" +
            "Tool sẽ tạo bản sao lưu trước khi thay đổi.",
            "Create",
            "Cancel"))
        {
            return;
        }

        if (!AssetDatabase.IsValidFolder(BackupFolder))
        {
            AssetDatabase.CreateFolder(
                "Assets/_Project",
                "UIBackups"
            );
        }

        string backupPath =
            AssetDatabase.GenerateUniqueAssetPath(
                BackupFolder +
                "/ZimboInventoryUI_BeforeNearby.prefab"
            );

        // Không chỉnh Prefab nếu chưa sao lưu thành công.
        if (!AssetDatabase.CopyAsset(
            PrefabPath,
            backupPath))
        {
            Debug.LogError(
                "[Zimbo Nearby] Không tạo được bản sao lưu."
            );

            return;
        }

        GameObject root = null;
        bool saved = false;

        try
        {
            root = PrefabUtility.LoadPrefabContents(
                PrefabPath
            );

            BuildNearby(root);

            PrefabUtility.SaveAsPrefabAsset(
                root,
                PrefabPath,
                out saved
            );

            if (!saved)
            {
                throw new InvalidOperationException(
                    "Không lưu được Inventory Prefab."
                );
            }
        }
        catch (Exception exception)
        {
            Debug.LogException(exception);

            Debug.LogError(
                "[Zimbo Nearby] Tạo Panel thất bại.\n" +
                "Backup: " + backupPath
            );
        }
        finally
        {
            if (root)
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        if (!saved)
            return;

        AssetDatabase.SaveAssets();

        GameObject result =
            AssetDatabase.LoadAssetAtPath<GameObject>(
                PrefabPath
            );

        Selection.activeObject = result;

        Debug.Log(
            "[Zimbo Nearby] Tạo Nearby Panel thành công.\n" +
            "Vị trí: Mép phải màn hình.\n" +
            "Prefab: " + PrefabPath + "\n" +
            "Backup: " + backupPath,
            result
        );

        AssetDatabase.OpenAsset(result);
    }

    // ==================================================
    // TẠO NEARBY PANEL
    // ==================================================

    private static void BuildNearby(GameObject root)
    {
        ZimboOnlineInventoryUI inventoryUI =
            root.GetComponent<ZimboOnlineInventoryUI>();

        if (!inventoryUI)
        {
            throw new InvalidOperationException(
                "Thiếu ZimboOnlineInventoryUI."
            );
        }

        SerializedObject inventoryData =
            new SerializedObject(inventoryUI);

        GameObject inventoryPanel =
            ReadReference<GameObject>(
                inventoryData,
                "inventoryPanel"
            );

        RectTransform slideRoot =
            ReadReference<RectTransform>(
                inventoryData,
                "slideRoot"
            );

        RectTransform hotbarPanel =
            ReadReference<RectTransform>(
                inventoryData,
                "hotbarPanel"
            );

        if (!inventoryPanel ||
            !slideRoot ||
            !hotbarPanel)
        {
            throw new InvalidOperationException(
                "Thiếu InventoryPanel, SlideRoot hoặc Hotbar."
            );
        }

        // Xóa Nearby cũ nếu đã từng chạy Tool.
        // Không xóa hoặc thay đổi Inventory và Hotbar.
        RemoveExistingNearby(
            root.transform,
            slideRoot
        );

        // Sao chép InventoryPanel để kế thừa
        // Sprite nền, Font và thiết kế Scrollbar.
        //
        // Quan trọng:
        // Nearby là con trực tiếp của UI Root,
        // không nằm trong InventorySlideRoot.
        GameObject nearbyPanel =
            UnityEngine.Object.Instantiate(
                inventoryPanel,
                root.transform,
                false
            );

        nearbyPanel.name = "NearbyPanel";
        nearbyPanel.SetActive(true);

        RectTransform panelRect =
            nearbyPanel.GetComponent<RectTransform>();

        // Anchor và Pivot bên phải giúp Panel
        // bám đúng mép phải ở các độ phân giải khác nhau.
        SetRect(
            panelRect,
            new Vector2(1f, 0.5f),
            new Vector2(1f, 0.5f),
            new Vector2(-RightMargin, 0f),
            new Vector2(PanelWidth, PanelHeight)
        );

        Image panelImage =
            nearbyPanel.GetComponent<Image>();

        if (panelImage)
        {
            ConfigureSlicedImage(panelImage);
        }

        // CanvasGroup dùng để khóa tương tác
        // trong quá trình Nearby đóng.
        CanvasGroup canvasGroup =
            nearbyPanel.GetComponent<CanvasGroup>();

        if (!canvasGroup)
        {
            canvasGroup =
                nearbyPanel.AddComponent<CanvasGroup>();
        }

        canvasGroup.alpha = 1f;
        canvasGroup.interactable = true;
        canvasGroup.blocksRaycasts = true;
        canvasGroup.ignoreParentGroups = false;

        ConfigureTitle(nearbyPanel);

        ScrollRect scroll =
            ConfigureScrollView(nearbyPanel);

        RectTransform content =
            scroll.content;

        ConfigureContent(content);

        ZimboNearbySlotView slotTemplate =
            CreateSlotTemplate(content);

        ConfigureScrollbar(
            nearbyPanel,
            scroll
        );

        // Tooltip và DragGhost phải nằm trên Nearby
        // để không bị Panel che trong các bước sau.
        MoveOverlayToFront(
            root.transform,
            "DragGhost"
        );

        MoveOverlayToFront(
            root.transform,
            "ItemTooltip"
        );

        ConfigureController(
            root,
            inventoryUI,
            inventoryData,
            nearbyPanel,
            content,
            slotTemplate,
            hotbarPanel
        );

        // Để Panel hiện trong Prefab Mode
        // nhằm thuận tiện chỉnh thiết kế.
        // Runtime sẽ tự ẩn và trượt ra ngoài màn hình.
        nearbyPanel.SetActive(true);

        // Slot mẫu không được hiển thị trong Runtime.
        slotTemplate.gameObject.SetActive(false);

        LayoutRebuilder.ForceRebuildLayoutImmediate(
            content
        );

        scroll.verticalNormalizedPosition = 1f;
    }

    private static void RemoveExistingNearby(
        Transform root,
        Transform slideRoot)
    {
        // Hỗ trợ cả bố cục cũ bên trong SlideRoot
        // và bố cục mới bên phải màn hình.
        Transform oldRootPanel =
            root.Find("NearbyPanel");

        if (oldRootPanel)
        {
            UnityEngine.Object.DestroyImmediate(
                oldRootPanel.gameObject
            );
        }

        Transform oldSlidePanel =
            slideRoot.Find("NearbyPanel");

        if (oldSlidePanel)
        {
            UnityEngine.Object.DestroyImmediate(
                oldSlidePanel.gameObject
            );
        }
    }

    // ==================================================
    // TIÊU ĐỀ
    // ==================================================

    private static void ConfigureTitle(
        GameObject panel)
    {
        Transform titleTransform =
            FindChild(
                panel.transform,
                "Title"
            );

        if (!titleTransform)
        {
            throw new InvalidOperationException(
                "Không tìm thấy Title."
            );
        }

        TMP_Text title =
            titleTransform.GetComponent<TMP_Text>();

        if (!title)
        {
            throw new InvalidOperationException(
                "Title không có TextMeshPro."
            );
        }

        // Giữ Font Asset và Material của Inventory.
        title.text = "NEARBY";
        title.fontSize = 70f;
        title.enableAutoSizing = false;

        title.alignment =
            TextAlignmentOptions.Center;

        title.raycastTarget = false;

        SetRect(
            title.rectTransform,
            new Vector2(0.5f, 1f),
            new Vector2(0.5f, 1f),
            new Vector2(0f, -20f),
            new Vector2(360f, 100f)
        );
    }

    // ==================================================
    // SCROLL VIEW
    // ==================================================

    private static ScrollRect ConfigureScrollView(
        GameObject panel)
    {
        ScrollRect scroll =
            panel.GetComponentInChildren<ScrollRect>(
                true
            );

        if (!scroll || !scroll.content)
        {
            throw new InvalidOperationException(
                "Không tìm thấy ScrollRect hoặc Content."
            );
        }

        scroll.gameObject.name =
            "NearbyScrollView";

        RectTransform scrollRect =
            scroll.GetComponent<RectTransform>();

        SetRect(
            scrollRect,
            new Vector2(0.5f, 0.5f),
            new Vector2(0.5f, 0.5f),
            new Vector2(-10f, -30f),
            new Vector2(ScrollWidth, ScrollHeight)
        );

        // Sử dụng trực tiếp ScrollView làm Viewport.
        // RectMask2D che các Slot nằm ngoài vùng cuộn.
        RectMask2D mask =
            scroll.GetComponent<RectMask2D>();

        if (!mask)
        {
            mask =
                scroll.gameObject.AddComponent<RectMask2D>();
        }

        // Bảo đảm cuộn được kể cả khi con trỏ
        // đang nằm ở vùng trống giữa các Slot.
        Image scrollImage =
            scroll.GetComponent<Image>();

        if (!scrollImage)
        {
            scrollImage =
                scroll.gameObject.AddComponent<Image>();

            scrollImage.color = Color.clear;
        }

        scrollImage.raycastTarget = true;

        RectTransform content =
            scroll.content;

        content.name = "Content";

        content.SetParent(
            scrollRect,
            false
        );

        content.anchorMin =
            new Vector2(0f, 1f);

        content.anchorMax =
            new Vector2(1f, 1f);

        content.pivot =
            new Vector2(0.5f, 1f);

        content.anchoredPosition =
            Vector2.zero;

        content.sizeDelta =
            Vector2.zero;

        content.localScale =
            Vector3.one;

        content.localRotation =
            Quaternion.identity;

        scroll.content = content;
        scroll.viewport = scrollRect;

        scroll.horizontal = false;
        scroll.vertical = true;

        scroll.movementType =
            ScrollRect.MovementType.Clamped;

        scroll.inertia = true;
        scroll.decelerationRate = 0.135f;
        scroll.scrollSensitivity = 30f;

        scroll.horizontalScrollbar = null;

        return scroll;
    }

    // ==================================================
    // CONTENT
    // ==================================================

    private static void ConfigureContent(
        RectTransform content)
    {
        GridLayoutGroup grid =
            content.GetComponent<GridLayoutGroup>();

        if (!grid)
        {
            grid =
                content.gameObject
                    .AddComponent<GridLayoutGroup>();
        }

        grid.padding =
            new RectOffset(
                10, 10, 10, 10
            );

        // Mỗi hàng chỉ chứa một vật phẩm.
        // Slot có chiều rộng lớn hơn chiều cao.
        grid.cellSize =
            new Vector2(
                SlotWidth,
                SlotHeight
            );

        grid.spacing =
            new Vector2(0f, 10f);

        grid.startCorner =
            GridLayoutGroup.Corner.UpperLeft;

        grid.startAxis =
            GridLayoutGroup.Axis.Vertical;

        grid.childAlignment =
            TextAnchor.UpperCenter;

        grid.constraint =
            GridLayoutGroup.Constraint.FixedColumnCount;

        grid.constraintCount = 1;

        ContentSizeFitter fitter =
            content.GetComponent<ContentSizeFitter>();

        if (!fitter)
        {
            fitter =
                content.gameObject.AddComponent<
                    ContentSizeFitter
                >();
        }

        // Chiều rộng giữ theo ScrollView.
        // Chiều cao tăng theo số lượng vật phẩm.
        fitter.horizontalFit =
            ContentSizeFitter.FitMode.Unconstrained;

        fitter.verticalFit =
            ContentSizeFitter.FitMode.PreferredSize;
    }

    // ==================================================
    // SLOT MẪU
    // ==================================================

    private static ZimboNearbySlotView CreateSlotTemplate(
        RectTransform content)
    {
        ZimboInventorySlotView sourceSlot =
            content.GetComponentInChildren<
                ZimboInventorySlotView
            >(true);

        if (!sourceSlot)
        {
            throw new InvalidOperationException(
                "Không tìm thấy Slot mẫu trong Inventory."
            );
        }

        GameObject template =
            UnityEngine.Object.Instantiate(
                sourceSlot.gameObject,
                content,
                false
            );

        template.name =
            "NearbySlotTemplate";

        // Xóa các Slot đã sao chép từ Inventory.
        // Chỉ giữ duy nhất một Slot mẫu.
        for (int i = content.childCount - 1;
             i >= 0;
             i--)
        {
            Transform child =
                content.GetChild(i);

            if (child.gameObject == template)
                continue;

            UnityEngine.Object.DestroyImmediate(
                child.gameObject
            );
        }

        RectTransform slotRect =
            template.GetComponent<RectTransform>();

        SetRect(
            slotRect,
            new Vector2(0f, 1f),
            new Vector2(0f, 1f),
            Vector2.zero,
            new Vector2(SlotWidth, SlotHeight)
        );

        ZimboInventorySlotView oldSlot =
            template.GetComponent<
                ZimboInventorySlotView
            >();

        if (!oldSlot)
        {
            throw new InvalidOperationException(
                "Slot mẫu thiếu ZimboInventorySlotView."
            );
        }

        SerializedObject oldData =
            new SerializedObject(oldSlot);

        Image background =
            ReadReference<Image>(
                oldData,
                "slotBackground"
            );

        Image icon =
            ReadReference<Image>(
                oldData,
                "itemIcon"
            );

        TMP_Text quantity =
            ReadReference<TMP_Text>(
                oldData,
                "quantityText"
            );

        Sprite normalSprite =
            ReadReference<Sprite>(
                oldData,
                "normalSprite"
            );

        if (!background ||
            !icon ||
            !quantity)
        {
            throw new InvalidOperationException(
                "Slot thiếu Background, Icon hoặc Quantity."
            );
        }

        // Nearby dùng Component riêng,
        // không sử dụng logic Inventory Slot cũ.
        UnityEngine.Object.DestroyImmediate(
            oldSlot
        );

        RemoveChild(
            template.transform,
            "SlotNumber"
        );

        RemoveChild(
            template.transform,
            "ItemName"
        );

        RemoveChild(
            template.transform,
            "SelectionVisual"
        );

        if (normalSprite)
            background.sprite = normalSprite;

        background.raycastTarget = true;

        ConfigureSlicedImage(background);

        ConfigureItemIcon(icon);

        ConfigureQuantity(quantity);

        ZimboNearbySlotView nearbySlot =
            template.AddComponent<
                ZimboNearbySlotView
            >();

        SerializedObject slotData =
            new SerializedObject(nearbySlot);

        WriteReference(
            slotData,
            "itemIcon",
            icon
        );

        WriteReference(
            slotData,
            "quantityText",
            quantity
        );

        slotData.ApplyModifiedPropertiesWithoutUndo();

        EditorUtility.SetDirty(nearbySlot);

        return nearbySlot;
    }

    private static void ConfigureItemIcon(
        Image icon)
    {
        // Icon nằm phía trái ô dài.
        // Preserve Aspect giữ đúng tỷ lệ Sprite.
        SetRect(
            icon.rectTransform,
            new Vector2(0f, 0.5f),
            new Vector2(0f, 0.5f),
            new Vector2(12f, 0f),
            new Vector2(140f, 72f)
        );

        icon.type = Image.Type.Simple;
        icon.preserveAspect = true;

        // Slot nền nhận click thay vì Icon.
        icon.raycastTarget = false;

        icon.sprite = null;
        icon.enabled = false;
        icon.color = Color.white;

        icon.gameObject.SetActive(true);
    }

    private static void ConfigureQuantity(
        TMP_Text quantity)
    {
        // Số lượng nằm ở góc dưới bên phải.
        SetRect(
            quantity.rectTransform,
            new Vector2(1f, 0f),
            new Vector2(1f, 0f),
            new Vector2(-12f, 8f),
            new Vector2(100f, 30f)
        );

        quantity.text = "";
        quantity.fontSize = 25f;
        quantity.enableAutoSizing = false;

        quantity.alignment =
            TextAlignmentOptions.MidlineRight;

        quantity.raycastTarget = false;
        quantity.enabled = true;

        quantity.gameObject.SetActive(true);
    }

    // ==================================================
    // SCROLLBAR
    // ==================================================

    private static void ConfigureScrollbar(
        GameObject panel,
        ScrollRect scroll)
    {
        Scrollbar scrollbar =
            scroll.verticalScrollbar;

        if (!scrollbar)
        {
            scrollbar =
                panel.GetComponentInChildren<Scrollbar>(
                    true
                );
        }

        if (!scrollbar)
        {
            throw new InvalidOperationException(
                "Không tìm thấy Vertical Scrollbar."
            );
        }

        scrollbar.name =
            "NearbyScrollbar";

        RectTransform scrollbarRect =
            scrollbar.GetComponent<RectTransform>();

        // Đặt Scrollbar bên ngoài RectMask2D
        // để không bị cắt khỏi vùng hiển thị.
        scrollbarRect.SetParent(
            panel.transform,
            false
        );

        SetRect(
            scrollbarRect,
            new Vector2(1f, 0.5f),
            new Vector2(1f, 0.5f),
            new Vector2(-12f, -30f),
            new Vector2(15f, ScrollHeight)
        );

        scrollbar.direction =
            Scrollbar.Direction.BottomToTop;

        scrollbar.gameObject.SetActive(true);

        scroll.verticalScrollbar =
            scrollbar;

        scroll.verticalScrollbarVisibility =
            ScrollRect.ScrollbarVisibility.AutoHide;
    }

    // ==================================================
    // GÁN REFERENCE TỰ ĐỘNG
    // ==================================================

    private static void ConfigureController(
        GameObject root,
        ZimboOnlineInventoryUI inventoryUI,
        SerializedObject inventoryData,
        GameObject nearbyPanel,
        RectTransform content,
        ZimboNearbySlotView slotTemplate,
        RectTransform hotbarPanel)
    {
        ZimboNearbyItemsUI nearbyUI =
            root.GetComponent<
                ZimboNearbyItemsUI
            >();

        if (!nearbyUI)
        {
            nearbyUI =
                root.AddComponent<
                    ZimboNearbyItemsUI
                >();
        }

        SerializedObject nearbyData =
            new SerializedObject(nearbyUI);

        WriteReference(
            nearbyData,
            "inventoryUI",
            inventoryUI
        );

        WriteReference(
            nearbyData,
            "nearbyPanel",
            nearbyPanel
        );

        WriteReference(
            nearbyData,
            "nearbyContent",
            content
        );

        WriteReference(
            nearbyData,
            "slotTemplate",
            slotTemplate
        );

        // Camera sử dụng cạnh phải Hotbar
        // để xác định vùng trống bên trái Nearby.
        WriteReference(
            nearbyData,
            "hotbarPanel",
            hotbarPanel
        );

        // Sao chép thời gian animation của Inventory.
        // Hai Panel mặc định trượt cùng thời lượng.
        SerializedProperty inventoryDuration =
            inventoryData.FindProperty(
                "slideDuration"
            );

        SerializedProperty nearbyDuration =
            nearbyData.FindProperty(
                "slideDuration"
            );

        if (inventoryDuration == null ||
            nearbyDuration == null)
        {
            throw new InvalidOperationException(
                "Thiếu trường Slide Duration. " +
                "Hãy sử dụng script Nearby mới nhất."
            );
        }

        nearbyDuration.floatValue =
            Mathf.Max(
                0f,
                inventoryDuration.floatValue
            );

        SerializedProperty closedOffset =
            nearbyData.FindProperty(
                "closedExtraOffset"
            );

        if (closedOffset == null)
        {
            throw new InvalidOperationException(
                "Thiếu trường Closed Extra Offset."
            );
        }

        closedOffset.floatValue = 16f;

        nearbyData.ApplyModifiedPropertiesWithoutUndo();

        EditorUtility.SetDirty(nearbyUI);
    }

    // ==================================================
    // TIỆN ÍCH
    // ==================================================

    private static void ConfigureSlicedImage(
        Image image)
    {
        if (!image || !image.sprite)
            return;

        // Không chỉnh Sprite Import Settings
        // vì Inventory có thể dùng chung Sprite.
        if (image.sprite.border.sqrMagnitude > 0f)
        {
            image.type = Image.Type.Sliced;
            image.fillCenter = true;
        }
        else
        {
            image.type = Image.Type.Simple;

            Debug.LogWarning(
                "[Zimbo Nearby] Sprite " +
                image.sprite.name +
                " chưa có Border nên có thể bị giãn.",
                image
            );
        }

        image.preserveAspect = false;
    }

    private static void SetRect(
        RectTransform rect,
        Vector2 anchor,
        Vector2 pivot,
        Vector2 position,
        Vector2 size)
    {
        if (!rect)
        {
            throw new InvalidOperationException(
                "GameObject thiếu RectTransform."
            );
        }

        rect.anchorMin = anchor;
        rect.anchorMax = anchor;

        rect.pivot = pivot;

        rect.anchoredPosition = position;
        rect.sizeDelta = size;

        rect.localScale = Vector3.one;
        rect.localRotation = Quaternion.identity;
    }

    private static Transform FindChild(
        Transform parent,
        string childName)
    {
        if (!parent)
            return null;

        foreach (Transform child in parent)
        {
            if (child.name == childName)
                return child;

            Transform result =
                FindChild(
                    child,
                    childName
                );

            if (result)
                return result;
        }

        return null;
    }

    private static void RemoveChild(
        Transform parent,
        string childName)
    {
        Transform child =
            FindChild(
                parent,
                childName
            );

        if (child)
        {
            UnityEngine.Object.DestroyImmediate(
                child.gameObject
            );
        }
    }

    private static void MoveOverlayToFront(
        Transform parent,
        string childName)
    {
        Transform child =
            parent.Find(childName);

        if (child)
            child.SetAsLastSibling();
    }

    private static T ReadReference<T>(
        SerializedObject data,
        string propertyName)
        where T : UnityEngine.Object
    {
        SerializedProperty property =
            data.FindProperty(propertyName);

        if (property == null)
        {
            throw new InvalidOperationException(
                "Không tìm thấy field: " +
                propertyName
            );
        }

        return property.objectReferenceValue as T;
    }

    private static void WriteReference(
        SerializedObject data,
        string propertyName,
        UnityEngine.Object value)
    {
        SerializedProperty property =
            data.FindProperty(propertyName);

        if (property == null)
        {
            throw new InvalidOperationException(
                "Không tìm thấy field: " +
                propertyName +
                ". Hãy kiểm tra phiên bản script."
            );
        }

        property.objectReferenceValue = value;
    }
}