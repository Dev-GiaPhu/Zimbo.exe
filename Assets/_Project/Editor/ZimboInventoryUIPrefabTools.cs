
using System;
using System.IO;
using System.Text;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Nâng cấp UI Prefab hiện có và xuất Snapshot.
/// Không tạo lại toàn bộ Inventory hoặc ghi đè
/// tài nguyên Sprite, Font của người dùng.
/// </summary>
public static class ZimboInventoryUIPrefabTools
{
    private const string PrefabPath =
        "Assets/_Project/Resources/UI/ZimboInventoryUI.prefab";

    private const string BackupFolder =
        "Assets/_Project/UIBackups";

    // ==================================================
    // NÂNG CẤP PREFAB HIỆN TẠI
    // ==================================================

    [MenuItem("Tools/Zimbo/Inventory/Upgrade Existing UI Prefab")]
    private static void UpgradeExistingPrefab()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
            return;

        GameObject asset =
            AssetDatabase.LoadAssetAtPath<GameObject>(
                PrefabPath
            );

        if (!asset)
        {
            EditorUtility.DisplayDialog(
                "Inventory UI",
                "Không tìm thấy Prefab:\n" + PrefabPath,
                "OK"
            );
            return;
        }

        // Tránh xung đột giữa Prefab Mode đang mở
        // và Prefab được chỉnh sửa bằng Editor Tool.
        var stage = PrefabStageUtility.GetCurrentPrefabStage();

        if (stage != null && stage.assetPath == PrefabPath)
        {
            EditorUtility.DisplayDialog(
                "Inventory UI",
                "Hãy Save và thoát Prefab Mode trước khi nâng cấp.",
                "OK"
            );
            return;
        }

        ZimboOnlineInventoryUI existing =
            asset.GetComponent<ZimboOnlineInventoryUI>();

        if (!existing)
        {
            Debug.LogError(
                "[Zimbo UI] Thiếu ZimboOnlineInventoryUI."
            );
            return;
        }

        SerializedObject existingData =
            new SerializedObject(existing);

        SerializedProperty upgraded =
            existingData.FindProperty("slideRoot");

        if (upgraded == null)
        {
            Debug.LogError(
                "[Zimbo UI] Hãy thay script UI bằng bản mới."
            );
            return;
        }

        if (upgraded.objectReferenceValue)
        {
            EditorUtility.DisplayDialog(
                "Inventory UI",
                "Prefab đã được nâng cấp.\n" +
                "Tool sẽ không chạy lại để tránh mất thiết kế.",
                "OK"
            );
            return;
        }

        bool accepted = EditorUtility.DisplayDialog(
            "Upgrade Inventory UI",
            "Tool sẽ sao lưu Prefab, giữ các Sprite và Slot " +
            "hiện có, chuyển túi sang Scroll View, thêm " +
            "Tooltip và bố cục Hotbar dọc.\n\n" +
            "Bạn có muốn tiếp tục?",
            "Upgrade",
            "Cancel"
        );

        if (!accepted)
            return;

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
                "/ZimboInventoryUI_Backup.prefab"
            );

        if (!AssetDatabase.CopyAsset(
            PrefabPath,
            backupPath))
        {
            Debug.LogError(
                "[Zimbo UI] Không tạo được bản sao lưu. " +
                "Đã hủy nâng cấp."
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

            UpgradeContents(root);

            PrefabUtility.SaveAsPrefabAsset(
                root,
                PrefabPath,
                out saved
            );

            if (!saved)
            {
                throw new InvalidOperationException(
                    "Không lưu được Prefab nâng cấp."
                );
            }
        }
        catch (Exception exception)
        {
            Debug.LogException(exception);

            Debug.LogError(
                "[Zimbo UI] Nâng cấp thất bại.\n" +
                "Bản sao lưu: " + backupPath
            );
        }
        finally
        {
            if (root)
                PrefabUtility.UnloadPrefabContents(root);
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
            "[Zimbo UI] Nâng cấp thành công.\n" +
            "Prefab: " + PrefabPath + "\n" +
            "Backup: " + backupPath,
            result
        );

        AssetDatabase.OpenAsset(result);
    }

    private static void UpgradeContents(GameObject root)
    {
        ZimboOnlineInventoryUI controller =
            root.GetComponent<ZimboOnlineInventoryUI>();

        if (!controller)
            throw new InvalidOperationException(
                "Thiếu Inventory UI Controller."
            );

        SerializedObject data =
            new SerializedObject(controller);

        GameObject panelObject =
            GetReference<GameObject>(data, "inventoryPanel");

        RectTransform panel = panelObject
            ? panelObject.GetComponent<RectTransform>()
            : null;

        if (!panel)
            throw new InvalidOperationException(
                "Thiếu InventoryPanel."
            );

        ZimboInventorySlotView[] bagSlots =
            ReadSlots(data, "bagSlots");

        ZimboInventorySlotView[] hotbarSlots =
            ReadSlots(data, "hotbarSlots");

        if (hotbarSlots.Length != 4)
            throw new InvalidOperationException(
                "Hotbar phải có đúng 4 Slot."
            );

        // Xác định Grid bằng reference Slot thực tế,
        // không phụ thuộc hoàn toàn vào tên GameObject.
        RectTransform bagGrid =
            GetCommonParent(bagSlots);

        RectTransform hotbarGrid =
            GetCommonParent(hotbarSlots);

        if (!bagGrid.GetComponent<GridLayoutGroup>())
            throw new InvalidOperationException(
                "BagGrid hiện tại không có GridLayoutGroup."
            );

        if (bagGrid.parent != panel)
            throw new InvalidOperationException(
                "BagGrid không còn là con trực tiếp của " +
                "InventoryPanel. Cần kiểm tra Snapshot."
            );

        RectTransform hotbarPanel =
            hotbarGrid.parent as RectTransform;

        if (!hotbarPanel ||
            hotbarPanel == root.transform ||
            hotbarPanel == panel)
        {
            throw new InvalidOperationException(
                "Không xác định được HotbarPanel."
            );
        }

        if (panel.parent != root.transform ||
            hotbarPanel.parent != root.transform)
        {
            throw new InvalidOperationException(
                "Cấu trúc Panel đã thay đổi. " +
                "Cần xuất Snapshot để nâng cấp an toàn."
            );
        }

        Vector2 panelSize = panel.rect.size;

        if (panelSize.x <= 0 || panelSize.y <= 0)
            throw new InvalidOperationException(
                "Kích thước InventoryPanel không hợp lệ."
            );

        // Giữ nguyên Grid, Slot và các thiết lập thiết kế.
        CreateScrollView(bagGrid);

        foreach (ZimboInventorySlotView slot in bagSlots)
            UpgradeSlot(slot);

        foreach (ZimboInventorySlotView slot in hotbarSlots)
            UpgradeSlot(slot);

        ConvertHotbarToVertical(
            hotbarPanel,
            hotbarGrid,
            hotbarSlots
        );

        RectTransform slideRoot = CreateSlideRoot(
            root.transform,
            panel,
            hotbarPanel,
            panelSize
        );

        // Dùng Sprite nền và Font hiện có làm mẫu Tooltip.
        Image background = panel.GetComponent<Image>();

        if (!background)
        {
            Transform found = panel.Find("Background");

            if (found)
                background = found.GetComponent<Image>();
        }

        TMP_Text title = null;

        Transform titleTransform = panel.Find("Title");

        if (titleTransform)
            title = titleTransform.GetComponent<TMP_Text>();

        if (!title)
            title = panel.GetComponentInChildren<TMP_Text>(true);

        TMP_FontAsset font = title
            ? title.font
            : TMP_Settings.defaultFontAsset;

        RectTransform tooltip = CreateTooltip(
            root.transform,
            background,
            font,
            out Image tooltipIcon,
            out TMP_Text tooltipName,
            out TMP_Text tooltipDescription,
            out TMP_Text tooltipQuantity
        );

        // Giữ DragGhost hiện tại, chỉ bảo đảm
        // nó không chặn Raycast của các Slot.
        RectTransform dragGhost =
            GetReference<RectTransform>(
                data, "dragGhost"
            );

        if (dragGhost)
            MakeNonBlocking(dragGhost.gameObject);

        SetReference(data, "slideRoot", slideRoot);
        SetReference(data, "hotbarPanel", hotbarPanel);
        SetReference(data, "bagContent", bagGrid);
        SetReference(data, "bagSlotTemplate", bagSlots[0]);

        SetReference(data, "tooltipPanel", tooltip);
        SetReference(data, "tooltipIcon", tooltipIcon);
        SetReference(data, "tooltipName", tooltipName);

        SetReference(
            data,
            "tooltipDescription",
            tooltipDescription
        );

        SetReference(
            data,
            "tooltipQuantity",
            tooltipQuantity
        );

        data.ApplyModifiedPropertiesWithoutUndo();

        // Hiện Inventory trong Editor để chỉnh sửa.
        // Runtime Controller sẽ tự đóng khi bắt đầu.
        panel.gameObject.SetActive(true);

        tooltip.gameObject.SetActive(false);

        if (dragGhost)
            dragGhost.gameObject.SetActive(false);
    }

    // ==================================================
    // SCROLL VIEW
    // ==================================================

    private static void CreateScrollView(RectTransform grid)
    {
        Transform originalParent = grid.parent;
        int sibling = grid.GetSiblingIndex();

        float originalHeight = grid.rect.height;

        RectTransform viewport = NewRect(
            originalParent,
            "BagScrollView"
        );

        // Giữ vùng hiển thị của Grid người dùng đã chỉnh.
        viewport.anchorMin = grid.anchorMin;
        viewport.anchorMax = grid.anchorMax;
        viewport.pivot = grid.pivot;
        viewport.sizeDelta = grid.sizeDelta;
        viewport.anchoredPosition = grid.anchoredPosition;
        viewport.localScale = grid.localScale;
        viewport.localRotation = grid.localRotation;

        viewport.SetSiblingIndex(sibling);

        Image raycastArea =
            viewport.gameObject.AddComponent<Image>();

        raycastArea.color = Color.clear;
        raycastArea.raycastTarget = true;

        viewport.gameObject.AddComponent<RectMask2D>();

        // Tái sử dụng BagGrid cũ làm Scroll Content.
        grid.SetParent(viewport, false);

        grid.anchorMin = new Vector2(0f, 1f);
        grid.anchorMax = new Vector2(1f, 1f);
        grid.pivot = new Vector2(0f, 1f);
        grid.anchoredPosition = Vector2.zero;

        grid.sizeDelta = new Vector2(
            0f,
            Mathf.Max(0f, originalHeight)
        );

        grid.localScale = Vector3.one;
        grid.localRotation = Quaternion.identity;

        ContentSizeFitter fitter =
            grid.GetComponent<ContentSizeFitter>();

        if (!fitter)
            fitter = grid.gameObject
                .AddComponent<ContentSizeFitter>();

        fitter.horizontalFit =
            ContentSizeFitter.FitMode.Unconstrained;

        fitter.verticalFit =
            ContentSizeFitter.FitMode.PreferredSize;

        ScrollRect scroll =
            viewport.gameObject.AddComponent<ScrollRect>();

        scroll.viewport = viewport;
        scroll.content = grid;

        scroll.horizontal = false;
        scroll.vertical = true;

        scroll.movementType =
            ScrollRect.MovementType.Clamped;

        scroll.inertia = true;
        scroll.scrollSensitivity = 35f;

        LayoutRebuilder.ForceRebuildLayoutImmediate(grid);
    }

    // ==================================================
    // SLOT VÀ SPRITE
    // ==================================================

    private static void UpgradeSlot(
        ZimboInventorySlotView slot)
    {
        SerializedObject data =
            new SerializedObject(slot);

        Image background = GetReference<Image>(
            data,
            "slotBackground"
        );

        if (!background)
            background = slot.GetComponent<Image>();

        if (!background)
            throw new InvalidOperationException(
                "Slot thiếu Image nền: " + slot.name
            );

        background.raycastTarget = true;

        SetReference(
            data, "slotBackground", background
        );

        Sprite normal = GetReference<Sprite>(
            data,
            "normalSprite"
        );

        if (!normal)
            normal = background.sprite;

        SetReference(data, "normalSprite", normal);

        // Không lấy Sprite overlay cũ làm Sprite nền.
        // Người dùng sẽ gán Sprite selected riêng.
        Sprite selected = GetReference<Sprite>(
            data, "selectedSprite"
        );

        if (!selected)
            SetReference(data, "selectedSprite", normal);

        Image icon = GetReference<Image>(
            data, "itemIcon"
        );

        if (icon)
            icon.raycastTarget = false;

        TMP_Text quantity = GetReference<TMP_Text>(
            data, "quantityText"
        );

        if (quantity)
        {
            RectTransform rect = quantity.rectTransform;

            // Chuyển số lượng xuống góc dưới bên phải,
            // giữ nguyên Font, màu và cỡ chữ hiện tại.
            rect.anchorMin = new Vector2(1f, 0f);
            rect.anchorMax = new Vector2(1f, 0f);
            rect.pivot = new Vector2(1f, 0f);

            rect.anchoredPosition =
                new Vector2(-4f, 4f);

            rect.sizeDelta = new Vector2(
                Mathf.Max(36f, rect.sizeDelta.x),
                Mathf.Max(18f, rect.sizeDelta.y)
            );

            quantity.alignment =
                TextAlignmentOptions.BottomRight;

            quantity.raycastTarget = false;
            quantity.text = "";
        }

        TMP_Text number = GetReference<TMP_Text>(
            data,
            "slotNumberText"
        );

        if (number)
            number.raycastTarget = false;

        // Xóa reference đến cấu trúc Selection cũ.
        GameObject oldSelection = GetReference<GameObject>(
            data, "selectionVisual"
        );

        TMP_Text oldName = GetReference<TMP_Text>(
            data, "itemNameText"
        );

        SetReference(data, "selectionVisual", null);
        SetReference(data, "itemNameText", null);

        data.ApplyModifiedPropertiesWithoutUndo();

        // Chỉ xóa GameObject mặc định của Tool cũ.
        // Các cấu trúc đã được tùy chỉnh khác tên
        // chỉ bị ẩn để tránh xóa nhầm.
        if (oldSelection &&
            oldSelection != slot.gameObject &&
            oldSelection.transform.IsChildOf(slot.transform))
        {
            if (oldSelection.name == "Selection")
                UnityEngine.Object.DestroyImmediate(
                    oldSelection
                );
            else
                oldSelection.SetActive(false);
        }

        if (oldName)
        {
            if (oldName.gameObject != slot.gameObject &&
                oldName.transform.IsChildOf(slot.transform) &&
                oldName.gameObject.name == "ItemName")
            {
                UnityEngine.Object.DestroyImmediate(
                    oldName.gameObject
                );
            }
            else
            {
                oldName.text = "";
                oldName.enabled = false;
            }
        }
    }

    // ==================================================
    // HOTBAR DỌC
    // ==================================================

    private static void ConvertHotbarToVertical(
        RectTransform panel,
        RectTransform grid,
        ZimboInventorySlotView[] slots)
    {
        // Chỉ tắt nền Hotbar, giữ các Sprite của Slot.
        Image background = panel.GetComponent<Image>();

        if (background)
        {
            background.enabled = false;
            background.raycastTarget = false;
        }

        Transform backgroundChild = panel.Find("Background");

        if (backgroundChild)
        {
            Image image = backgroundChild.GetComponent<Image>();

            if (image)
            {
                image.enabled = false;
                image.raycastTarget = false;
            }
        }

        float spacing = 8f;

        HorizontalLayoutGroup horizontal =
            grid.GetComponent<HorizontalLayoutGroup>();

        if (horizontal)
        {
            spacing = horizontal.spacing;
            UnityEngine.Object.DestroyImmediate(horizontal);
        }

        GridLayoutGroup oldGrid =
            grid.GetComponent<GridLayoutGroup>();

        if (oldGrid)
        {
            spacing = oldGrid.spacing.y;
            UnityEngine.Object.DestroyImmediate(oldGrid);
        }

        VerticalLayoutGroup vertical =
            grid.GetComponent<VerticalLayoutGroup>();

        // Nếu người dùng đã chuyển sang VerticalLayoutGroup,
        // giữ nguyên các thiết lập hiện có.
        if (!vertical)
        {
            vertical = grid.gameObject
                .AddComponent<VerticalLayoutGroup>();

            vertical.spacing = spacing;

            vertical.childAlignment =
                TextAnchor.UpperCenter;

            vertical.childControlWidth = false;
            vertical.childControlHeight = false;

            vertical.childForceExpandWidth = false;
            vertical.childForceExpandHeight = false;
        }

        float width = 0f;
        float height = 0f;

        foreach (ZimboInventorySlotView slot in slots)
        {
            RectTransform rect =
                slot.GetComponent<RectTransform>();

            width = Mathf.Max(width, rect.rect.width);
            height += rect.rect.height;
        }

        width += vertical.padding.horizontal;

        height +=
            vertical.padding.vertical +
            vertical.spacing * (slots.Length - 1);

        Vector2 size = new Vector2(
            Mathf.Max(1f, width),
            Mathf.Max(1f, height)
        );

        grid.anchorMin = new Vector2(0.5f, 0.5f);
        grid.anchorMax = new Vector2(0.5f, 0.5f);
        grid.pivot = new Vector2(0.5f, 0.5f);
        grid.anchoredPosition = Vector2.zero;
        grid.sizeDelta = size;

        panel.sizeDelta = size;

        LayoutRebuilder.ForceRebuildLayoutImmediate(grid);
    }

    // ==================================================
    // BỐ CỤC TRƯỢT
    // ==================================================

    private static RectTransform CreateSlideRoot(
        Transform parent,
        RectTransform panel,
        RectTransform hotbar,
        Vector2 panelSize)
    {
        RectTransform slide = NewRect(
            parent,
            "InventorySlideRoot"
        );

        // Anchor trái, giữa chiều cao Canvas.
        slide.anchorMin = new Vector2(0f, 0.5f);
        slide.anchorMax = new Vector2(0f, 0.5f);
        slide.pivot = new Vector2(0f, 0.5f);

        // Đây là vị trí khi Inventory mở.
        slide.anchoredPosition = new Vector2(16f, 0f);

        const float initialGap = 16f;

        float panelWidth =
            panelSize.x * Mathf.Abs(panel.localScale.x);

        Vector2 hotbarSize = hotbar.rect.size;

        slide.sizeDelta = new Vector2(
            panelWidth + initialGap + hotbarSize.x,
            Mathf.Max(panelSize.y, hotbarSize.y)
        );

        panel.SetParent(slide, false);

        SetRect(
            panel,
            new Vector2(0f, 0.5f),
            new Vector2(0f, 0.5f),
            panelSize,
            Vector2.zero
        );

        hotbar.SetParent(slide, false);

        SetRect(
            hotbar,
            new Vector2(0f, 0.5f),
            new Vector2(0f, 0.5f),
            hotbarSize,
            new Vector2(panelWidth + initialGap, 0f)
        );

        return slide;
    }

    // ==================================================
    // TOOLTIP
    // ==================================================

    private static RectTransform CreateTooltip(
        Transform parent,
        Image sourceBackground,
        TMP_FontAsset font,
        out Image icon,
        out TMP_Text itemName,
        out TMP_Text description,
        out TMP_Text quantity)
    {
        RectTransform panel = NewRect(
            parent,
            "ItemTooltip"
        );

        SetRect(
            panel,
            new Vector2(0.5f, 0.5f),
            new Vector2(0f, 1f),
            new Vector2(340f, 180f),
            Vector2.zero
        );

        Image background =
            panel.gameObject.AddComponent<Image>();

        if (sourceBackground)
        {
            background.sprite = sourceBackground.sprite;
            background.type = sourceBackground.type;
            background.color = sourceBackground.color;
            background.pixelsPerUnitMultiplier =
                sourceBackground.pixelsPerUnitMultiplier;
        }
        else
        {
            background.color =
                new Color(0.12f, 0.12f, 0.12f, 0.98f);
        }

        MakeNonBlocking(panel.gameObject);

        // Icon bên phải phía trên.
        RectTransform iconRect = NewRect(
            panel,
            "ItemIcon"
        );

        SetRect(
            iconRect,
            Vector2.one,
            Vector2.one,
            new Vector2(58f, 58f),
            new Vector2(-16f, -14f)
        );

        icon = iconRect.gameObject.AddComponent<Image>();
        icon.preserveAspect = true;
        icon.raycastTarget = false;

        // Tên vật phẩm nằm bên trái Icon.
        itemName = NewText(
            panel,
            "ItemName",
            font,
            "Item Name",
            24f,
            TextAlignmentOptions.TopLeft
        );

        SetRect(
            itemName.rectTransform,
            new Vector2(0f, 1f),
            new Vector2(0f, 1f),
            new Vector2(244f, 58f),
            new Vector2(16f, -14f)
        );

        itemName.enableAutoSizing = true;
        itemName.fontSizeMin = 14f;
        itemName.fontSizeMax = 24f;

        // Mô tả nằm dưới Icon và trên số lượng.
        description = NewText(
            panel,
            "Description",
            font,
            "Item Description",
            18f,
            TextAlignmentOptions.TopLeft
        );

        RectTransform descriptionRect =
            description.rectTransform;

        descriptionRect.anchorMin = Vector2.zero;
        descriptionRect.anchorMax = Vector2.one;
        descriptionRect.offsetMin =
            new Vector2(16f, 36f);

        descriptionRect.offsetMax =
            new Vector2(-16f, -78f);

        description.enableWordWrapping = true;
        description.enableAutoSizing = true;
        description.fontSizeMin = 12f;
        description.fontSizeMax = 18f;
        description.overflowMode =
            TextOverflowModes.Ellipsis;

        // Số lượng nằm ở góc dưới bên phải.
        quantity = NewText(
            panel,
            "Quantity",
            font,
            "x12",
            16f,
            TextAlignmentOptions.BottomRight
        );

        SetRect(
            quantity.rectTransform,
            new Vector2(1f, 0f),
            new Vector2(1f, 0f),
            new Vector2(110f, 26f),
            new Vector2(-16f, 10f)
        );

        return panel;
    }

    private static void MakeNonBlocking(GameObject obj)
    {
        CanvasGroup group = obj.GetComponent<CanvasGroup>();

        if (!group)
            group = obj.AddComponent<CanvasGroup>();

        group.blocksRaycasts = false;
        group.interactable = false;

        foreach (Graphic graphic in
            obj.GetComponentsInChildren<Graphic>(true))
        {
            graphic.raycastTarget = false;
        }
    }

    // ==================================================
    // XUẤT SNAPSHOT
    // ==================================================

    [MenuItem("Tools/Zimbo/Inventory/Export UI Snapshot")]
    private static void ExportSnapshot()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
            return;

        GameObject prefab =
            AssetDatabase.LoadAssetAtPath<GameObject>(
                PrefabPath
            );

        if (!prefab)
        {
            Debug.LogError(
                "[Zimbo UI Snapshot] Không tìm thấy Prefab."
            );
            return;
        }

        var stage = PrefabStageUtility.GetCurrentPrefabStage();

        if (stage != null &&
            stage.assetPath == PrefabPath &&
            stage.scene.isDirty)
        {
            EditorUtility.DisplayDialog(
                "Export UI Snapshot",
                "Hãy Save Prefab trước khi xuất Snapshot.",
                "OK"
            );
            return;
        }

        string projectFolder =
            Directory.GetParent(Application.dataPath).FullName;

        string filename =
            "Zimbo_Inventory_UI_" +
            DateTime.Now.ToString("yyyyMMdd_HHmmss");

        string output = EditorUtility.SaveFilePanel(
            "Export Inventory UI Snapshot",
            projectFolder,
            filename,
            "txt"
        );

        if (string.IsNullOrEmpty(output))
            return;

        try
        {
            StringBuilder report = new StringBuilder();

            report.AppendLine(
                "ZIMBO INVENTORY UI SNAPSHOT"
            );

            report.AppendLine(
                "Schema: ZIMBO_UI_SNAPSHOT_V1"
            );

            report.AppendLine(
                "Unity: " + Application.unityVersion
            );

            report.AppendLine(
                "Exported UTC: " +
                DateTime.UtcNow.ToString("O")
            );

            report.AppendLine(
                "Prefab: " + PrefabPath
            );

            report.AppendLine(
                "Prefab GUID: " +
                AssetDatabase.AssetPathToGUID(PrefabPath)
            );

            report.AppendLine();
            report.AppendLine(
                "========== HIERARCHY =========="
            );

            AppendHierarchy(
                report,
                prefab.transform,
                0
            );

            report.AppendLine();
            report.AppendLine(
                "========== ASSET DEPENDENCIES =========="
            );

            foreach (string dependency in
                AssetDatabase.GetDependencies(
                    PrefabPath, true
                ))
            {
                report.AppendLine(
                    dependency +
                    " | GUID=" +
                    AssetDatabase.AssetPathToGUID(dependency)
                );
            }

            AppendFile(
                report,
                PrefabPath,
                "PREFAB YAML"
            );

            AppendFile(
                report,
                PrefabPath + ".meta",
                "PREFAB META"
            );

            // Xuất luôn các script đang sử dụng trên máy,
            // kể cả khi chưa commit lên GitHub.
            string[] sources =
            {
                "Assets/_Project/Scripts/Phu_UI_Building/Inventory/" +
                    "ZimboOnlineInventory.cs",

                "Assets/_Project/Scripts/Phu_UI_Building/Inventory/" +
                    "ZimboOnlineInventoryUI.cs",

                "Assets/_Project/Scripts/Phu_UI_Building/Inventory/" +
                    "ZimboInventorySlotView.cs",

                "Assets/_Project/Scripts/Phu_UI_Building/Inventory/" +
                    "ZimboItemDefinition.cs",

                "Assets/_Project/Scripts/Phu_UI_Building/Inventory/" +
                    "ZimboItemDatabase.cs",

                "Assets/_Project/Editor/" +
                    "ZimboInventoryUIEditor.cs",

                "Assets/_Project/Editor/" +
                    "ZimboInventoryUIPrefabTools.cs"
            };

            foreach (string source in sources)
                AppendFile(report, source, "SOURCE CODE");

            File.WriteAllText(
                output,
                report.ToString(),
                new UTF8Encoding(false)
            );

            Debug.Log(
                "[Zimbo UI Snapshot] Export thành công.\n" +
                "File: " + output
            );

            EditorUtility.RevealInFinder(output);
        }
        catch (Exception exception)
        {
            Debug.LogException(exception);
        }
    }

    private static void AppendHierarchy(
        StringBuilder report,
        Transform transform,
        int depth)
    {
        string indent = new string(' ', depth * 2);

        report.AppendLine(
            indent + transform.name +
            " | Active=" +
            transform.gameObject.activeSelf
        );

        RectTransform rect = transform as RectTransform;

        if (rect)
        {
            report.AppendLine(
                indent + "  AnchorMin=" +
                rect.anchorMin.ToString("F4")
            );

            report.AppendLine(
                indent + "  AnchorMax=" +
                rect.anchorMax.ToString("F4")
            );

            report.AppendLine(
                indent + "  Pivot=" +
                rect.pivot.ToString("F4")
            );

            report.AppendLine(
                indent + "  AnchoredPosition=" +
                rect.anchoredPosition3D.ToString("F4")
            );

            report.AppendLine(
                indent + "  SizeDelta=" +
                rect.sizeDelta.ToString("F4")
            );

            report.AppendLine(
                indent + "  RectSize=" +
                rect.rect.size.ToString("F4")
            );

            report.AppendLine(
                indent + "  Scale=" +
                rect.localScale.ToString("F4")
            );

            report.AppendLine(
                indent + "  Rotation=" +
                rect.localEulerAngles.ToString("F4")
            );
        }

        foreach (Component component in
            transform.GetComponents<Component>())
        {
            if (!component)
            {
                report.AppendLine(
                    indent + "  [Missing Script]"
                );
                continue;
            }

            report.AppendLine(
                indent + "  [" +
                component.GetType().FullName + "]"
            );

            if (component is Image image)
            {
                report.AppendLine(
                    indent + "    Sprite: " +
                    DescribeAsset(image.sprite)
                );

                report.AppendLine(
                    indent + "    Color: " + image.color
                );

                report.AppendLine(
                    indent + "    Type: " + image.type
                );
            }

            if (component is TMP_Text tmp)
            {
                report.AppendLine(
                    indent + "    Font: " +
                    DescribeAsset(tmp.font)
                );

                report.AppendLine(
                    indent + "    FontSize: " +
                    tmp.fontSize
                );

                report.AppendLine(
                    indent + "    Alignment: " +
                    tmp.alignment
                );

                report.AppendLine(
                    indent + "    Text: " + tmp.text
                );
            }

            // Xuất cấu hình component để đọc cả Layout,
            // CanvasScaler, ScrollRect, màu và thiết lập khác.
            report.AppendLine(
                EditorJsonUtility.ToJson(
                    component,
                    true
                )
            );

            // Xuất asset path và GUID của các reference
            // thay vì chỉ Instance ID tạm thời.
            SerializedObject serialized =
                new SerializedObject(component);

            SerializedProperty property =
                serialized.GetIterator();

            while (property.NextVisible(true))
            {
                if (property.propertyType !=
                    SerializedPropertyType.ObjectReference)
                    continue;

                if (!property.objectReferenceValue)
                    continue;

                report.AppendLine(
                    indent + "    REF " +
                    property.propertyPath + " = " +
                    DescribeAsset(
                        property.objectReferenceValue
                    )
                );
            }
        }

        for (int i = 0; i < transform.childCount; i++)
        {
            AppendHierarchy(
                report,
                transform.GetChild(i),
                depth + 1
            );
        }
    }

    private static string DescribeAsset(
        UnityEngine.Object asset)
    {
        if (!asset)
            return "None";

        string path = AssetDatabase.GetAssetPath(asset);

        string result =
            asset.name +
            " | Type=" + asset.GetType().Name +
            " | Path=" + path;

        if (AssetDatabase.TryGetGUIDAndLocalFileIdentifier(
            asset,
            out string guid,
            out long localId))
        {
            result +=
                " | GUID=" + guid +
                " | LocalID=" + localId;
        }

        if (asset is Sprite sprite)
        {
            result +=
                " | Rect=" + sprite.rect +
                " | Pivot=" + sprite.pivot +
                " | Border=" + sprite.border +
                " | PixelsPerUnit=" + sprite.pixelsPerUnit;
        }

        return result;
    }

    private static void AppendFile(
        StringBuilder report,
        string assetPath,
        string section)
    {
        string projectFolder =
            Directory.GetParent(Application.dataPath).FullName;

        string absolutePath = Path.Combine(
            projectFolder,
            assetPath
        );

        report.AppendLine();
        report.AppendLine(
            "========== " + section + " =========="
        );

        report.AppendLine("PATH: " + assetPath);

        if (File.Exists(absolutePath))
        {
            report.AppendLine(
                File.ReadAllText(absolutePath)
            );
        }
        else
        {
            report.AppendLine("[FILE NOT FOUND]");
        }
    }

    // ==================================================
    // HÀM HỖ TRỢ
    // ==================================================

    private static RectTransform NewRect(
        Transform parent,
        string objectName)
    {
        GameObject obj = new GameObject(
            objectName,
            typeof(RectTransform)
        );

        obj.transform.SetParent(parent, false);

        RectTransform rect =
            obj.GetComponent<RectTransform>();

        rect.localScale = Vector3.one;
        rect.localRotation = Quaternion.identity;

        return rect;
    }

    private static void SetRect(
        RectTransform rect,
        Vector2 anchor,
        Vector2 pivot,
        Vector2 size,
        Vector2 position)
    {
        rect.anchorMin = anchor;
        rect.anchorMax = anchor;
        rect.pivot = pivot;
        rect.sizeDelta = size;
        rect.anchoredPosition = position;
    }

    private static TMP_Text NewText(
        Transform parent,
        string objectName,
        TMP_FontAsset font,
        string content,
        float fontSize,
        TextAlignmentOptions alignment)
    {
        RectTransform rect = NewRect(
            parent, objectName
        );

        TextMeshProUGUI text =
            rect.gameObject.AddComponent<TextMeshProUGUI>();

        if (font)
            text.font = font;

        text.text = content;
        text.fontSize = fontSize;
        text.color = Color.white;
        text.alignment = alignment;
        text.raycastTarget = false;

        return text;
    }

    private static RectTransform GetCommonParent(
        ZimboInventorySlotView[] slots)
    {
        if (slots == null || slots.Length == 0)
            throw new InvalidOperationException(
                "Danh sách Slot đang trống."
            );

        RectTransform parent =
            slots[0].transform.parent as RectTransform;

        if (!parent)
            throw new InvalidOperationException(
                "Không tìm thấy Grid của Slot."
            );

        foreach (ZimboInventorySlotView slot in slots)
        {
            if (slot.transform.parent != parent)
                throw new InvalidOperationException(
                    "Các Slot không nằm cùng một Grid."
                );
        }

        return parent;
    }

    private static SerializedProperty GetProperty(
        SerializedObject data,
        string field)
    {
        SerializedProperty property =
            data.FindProperty(field);

        if (property == null)
            throw new InvalidOperationException(
                "Không tìm thấy field: " + field
            );

        return property;
    }

    private static T GetReference<T>(
        SerializedObject data,
        string field)
        where T : UnityEngine.Object
    {
        return GetProperty(data, field)
            .objectReferenceValue as T;
    }

    private static void SetReference(
        SerializedObject data,
        string field,
        UnityEngine.Object value)
    {
        GetProperty(data, field)
            .objectReferenceValue = value;
    }

    private static ZimboInventorySlotView[] ReadSlots(
        SerializedObject data,
        string field)
    {
        SerializedProperty property =
            GetProperty(data, field);

        ZimboInventorySlotView[] slots =
            new ZimboInventorySlotView[property.arraySize];

        for (int i = 0; i < slots.Length; i++)
        {
            slots[i] = property
                .GetArrayElementAtIndex(i)
                .objectReferenceValue
                    as ZimboInventorySlotView;

            if (!slots[i])
                throw new InvalidOperationException(
                    field + "[" + i + "] đang trống."
                );
        }

        return slots;
    }
}
