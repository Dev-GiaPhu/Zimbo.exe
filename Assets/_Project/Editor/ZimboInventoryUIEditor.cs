
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Công cụ tạo khung Inventory và Hotbar trong Unity Editor.
/// Tự gán toàn bộ Reference và lưu thành Prefab.
/// Không ghi đè Prefab đã tồn tại.
/// </summary>
public sealed class ZimboInventoryUIEditor : EditorWindow
{
    private const string PrefabPath =
        "Assets/_Project/Resources/UI/ZimboInventoryUI.prefab";

    private int bagCapacity = 24;
    private int columnCount = 6;

    private Vector2 referenceResolution =
        new Vector2(1920, 1080);

    private Vector2 slotSize =
        new Vector2(88, 88);

    private Vector2 slotSpacing =
        new Vector2(8, 8);

    private Vector2 hotbarSlotSize =
        new Vector2(88, 88);

    private Sprite panelSprite;
    private Sprite slotSprite;
    private Sprite hotbarSprite;
    private Sprite selectionSprite;

    private TMP_FontAsset fontAsset;

    private Color panelColor =
        new Color(0.08f, 0.08f, 0.08f, 0.95f);

    private Color slotColor =
        new Color(0.22f, 0.22f, 0.22f, 1f);

    private Color selectionColor =
        new Color(1f, 0.8f, 0.35f, 0.4f);

    private Vector2 scrollPosition;

    [MenuItem("Tools/Zimbo/Inventory/Create UI Prefab")]
    private static void OpenWindow()
    {
        ZimboInventoryUIEditor window =
            GetWindow<ZimboInventoryUIEditor>();

        window.titleContent =
            new GUIContent("Inventory UI Builder");

        window.minSize = new Vector2(420, 540);
        window.Show();
    }

    private void OnGUI()
    {
        scrollPosition =
            EditorGUILayout.BeginScrollView(scrollPosition);

        EditorGUILayout.LabelField(
            "ZIMBO INVENTORY UI",
            EditorStyles.boldLabel
        );

        EditorGUILayout.HelpBox(
            "Tạo Inventory UI Prefab trong Editor. " +
            "Bạn có thể chỉnh sửa toàn bộ RectTransform, " +
            "Sprite, Font và bố cục sau khi tạo.",
            MessageType.Info
        );

        EditorGUILayout.Space(10);

        EditorGUILayout.LabelField(
            "1. Cấu hình Canvas",
            EditorStyles.boldLabel
        );

        referenceResolution =
            EditorGUILayout.Vector2Field(
                new GUIContent(
                    "Reference Resolution",
                    "Độ phân giải tham chiếu của Canvas Scaler."
                ),
                referenceResolution
            );

        EditorGUILayout.Space(10);

        EditorGUILayout.LabelField(
            "2. Inventory",
            EditorStyles.boldLabel
        );

        bagCapacity = EditorGUILayout.IntField(
            new GUIContent(
                "Bag Capacity",
                "Số Slot được tạo trong túi. " +
                "Phải khớp Bag Capacity của Inventory runtime."
            ),
            bagCapacity
        );

        columnCount = EditorGUILayout.IntField(
            new GUIContent(
                "Columns",
                "Số cột trong Grid Layout Group."
            ),
            columnCount
        );

        slotSize = EditorGUILayout.Vector2Field(
            new GUIContent(
                "Slot Size",
                "Kích thước mặc định của mỗi ô túi."
            ),
            slotSize
        );

        slotSpacing = EditorGUILayout.Vector2Field(
            new GUIContent(
                "Slot Spacing",
                "Khoảng cách giữa các ô."
            ),
            slotSpacing
        );

        EditorGUILayout.Space(10);

        EditorGUILayout.LabelField(
            "3. Hotbar",
            EditorStyles.boldLabel
        );

        hotbarSlotSize = EditorGUILayout.Vector2Field(
            new GUIContent(
                "Hotbar Slot Size",
                "Kích thước của bốn ô Hotbar."
            ),
            hotbarSlotSize
        );

        EditorGUILayout.Space(10);

        EditorGUILayout.LabelField(
            "4. Sprite giao diện",
            EditorStyles.boldLabel
        );

        panelSprite = DrawSpriteField(
            "Inventory Background",
            "Sprite nền của Inventory Panel.",
            panelSprite
        );

        slotSprite = DrawSpriteField(
            "Slot Background",
            "Sprite nền của mỗi Slot.",
            slotSprite
        );

        hotbarSprite = DrawSpriteField(
            "Hotbar Background",
            "Sprite nền của Hotbar Panel.",
            hotbarSprite
        );

        selectionSprite = DrawSpriteField(
            "Selection Sprite",
            "Sprite đánh dấu ô đang được chọn.",
            selectionSprite
        );

        EditorGUILayout.Space(10);

        EditorGUILayout.LabelField(
            "5. Màu sắc",
            EditorStyles.boldLabel
        );

        panelColor = EditorGUILayout.ColorField(
            "Panel Color", panelColor
        );

        slotColor = EditorGUILayout.ColorField(
            "Slot Color", slotColor
        );

        selectionColor = EditorGUILayout.ColorField(
            "Selection Color", selectionColor
        );

        EditorGUILayout.Space(10);

        EditorGUILayout.LabelField(
            "6. TextMeshPro",
            EditorStyles.boldLabel
        );

        fontAsset = (TMP_FontAsset)
            EditorGUILayout.ObjectField(
                new GUIContent(
                    "Font Asset",
                    "Font TMP dùng cho toàn bộ UI. " +
                    "Để trống sẽ dùng Font mặc định của TMP."
                ),
                fontAsset,
                typeof(TMP_FontAsset),
                false
            );

        EditorGUILayout.Space(15);

        EditorGUILayout.HelpBox(
            "Prefab sẽ được lưu tại:\n" + PrefabPath,
            MessageType.None
        );

        GameObject existing =
            AssetDatabase.LoadAssetAtPath<GameObject>(
                PrefabPath
            );

        if (existing)
        {
            EditorGUILayout.HelpBox(
                "Prefab đã tồn tại. Tool sẽ không ghi đè " +
                "những chỉnh sửa UI của bạn.",
                MessageType.Warning
            );

            if (GUILayout.Button(
                "Open Existing Prefab",
                GUILayout.Height(35)))
            {
                AssetDatabase.OpenAsset(existing);
            }

            if (GUILayout.Button("Select Prefab"))
            {
                Selection.activeObject = existing;
                EditorGUIUtility.PingObject(existing);
            }
        }
        else
        {
            using (new EditorGUI.DisabledScope(
                EditorApplication.isPlayingOrWillChangePlaymode))
            {
                if (GUILayout.Button(
                    "CREATE INVENTORY UI PREFAB",
                    GUILayout.Height(45)))
                {
                    CreatePrefab();
                }
            }
        }

        EditorGUILayout.EndScrollView();
    }

    private static Sprite DrawSpriteField(
        string label,
        string tooltip,
        Sprite current)
    {
        return (Sprite)EditorGUILayout.ObjectField(
            new GUIContent(label, tooltip),
            current,
            typeof(Sprite),
            false
        );
    }

    /// <summary>
    /// Tạo toàn bộ UI và lưu thành Prefab.
    /// Không giữ GameObject tạm trong Scene.
    /// </summary>
    private void CreatePrefab()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
            return;

        if (AssetDatabase.LoadAssetAtPath<GameObject>(
            PrefabPath))
        {
            Debug.LogWarning(
                "[Zimbo Inventory UI] Prefab đã tồn tại."
            );

            return;
        }

        if (bagCapacity <= 0 ||
            columnCount <= 0 ||
            slotSize.x <= 0 ||
            slotSize.y <= 0 ||
            hotbarSlotSize.x <= 0 ||
            hotbarSlotSize.y <= 0 ||
            slotSpacing.x < 0 ||
            slotSpacing.y < 0 ||
            referenceResolution.x <= 0 ||
            referenceResolution.y <= 0)
        {
            EditorUtility.DisplayDialog(
                "Inventory UI",
                "Thông số kích thước hoặc số ô không hợp lệ.",
                "OK"
            );

            return;
        }

        EnsureFolder("Assets/_Project", "Resources");

        EnsureFolder(
            "Assets/_Project/Resources",
            "UI"
        );

        GameObject root = null;

        try
        {
            root = CreateCanvas();

            ZimboOnlineInventoryUI controller =
                root.AddComponent<ZimboOnlineInventoryUI>();

            RectTransform inventoryPanel =
                CreateInventoryPanel(root.transform);

            TMP_Text statusText;

            ZimboInventorySlotView[] bagSlots =
                CreateBagSlots(
                    inventoryPanel,
                    out statusText
                );

            ZimboInventorySlotView[] hotbarSlots =
                CreateHotbar(root.transform);

            Image dragIcon;
            TMP_Text dragAmount;

            RectTransform dragGhost =
                CreateDragGhost(
                    root.transform,
                    out dragIcon,
                    out dragAmount
                );

            AssignControllerReferences(
                controller,
                inventoryPanel.gameObject,
                bagSlots,
                hotbarSlots,
                statusText,
                dragGhost,
                dragIcon,
                dragAmount
            );

            // Giữ Inventory hiện trong Prefab Mode
            // để thuận tiện chỉnh sửa giao diện.
            inventoryPanel.gameObject.SetActive(true);

            // DragGhost chỉ được bật khi kéo Item.
            dragGhost.gameObject.SetActive(false);

            GameObject prefab =
                PrefabUtility.SaveAsPrefabAsset(
                    root,
                    PrefabPath
                );

            if (!prefab)
            {
                Debug.LogError(
                    "[Zimbo Inventory UI] Không lưu được Prefab."
                );

                return;
            }

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            Selection.activeObject = prefab;
            EditorGUIUtility.PingObject(prefab);

            Debug.Log(
                "[Zimbo Inventory UI] Tạo Prefab thành công.\n" +
                "Bag Slots: " + bagSlots.Length + "\n" +
                "Hotbar Slots: " + hotbarSlots.Length + "\n" +
                "Path: " + PrefabPath,
                prefab
            );

            AssetDatabase.OpenAsset(prefab);
        }
        catch (System.Exception exception)
        {
            Debug.LogException(exception);
        }
        finally
        {
            // Dọn GameObject tạm, không để UI trùng trong Scene.
            if (root)
                DestroyImmediate(root);
        }
    }

    private GameObject CreateCanvas()
    {
        GameObject root = new GameObject(
            "ZimboInventoryUI",
            typeof(RectTransform),
            typeof(Canvas),
            typeof(CanvasScaler),
            typeof(GraphicRaycaster)
        );

        Canvas canvas = root.GetComponent<Canvas>();

        canvas.renderMode =
            RenderMode.ScreenSpaceOverlay;

        canvas.sortingOrder = 150;

        CanvasScaler scaler =
            root.GetComponent<CanvasScaler>();

        scaler.uiScaleMode =
            CanvasScaler.ScaleMode.ScaleWithScreenSize;

        scaler.referenceResolution =
            referenceResolution;

        scaler.screenMatchMode =
            CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;

        scaler.matchWidthOrHeight = 0.5f;

        return root;
    }

    private RectTransform CreateInventoryPanel(
        Transform parent)
    {
        int columns =
            Mathf.Min(columnCount, bagCapacity);

        int rows = Mathf.CeilToInt(
            (float)bagCapacity / columns
        );

        float width =
            columns * slotSize.x +
            (columns - 1) * slotSpacing.x;

        float height =
            rows * slotSize.y +
            (rows - 1) * slotSpacing.y;

        RectTransform panel = CreateRect(
            parent,
            "InventoryPanel",
            new Vector2(width + 48, height + 125),
            Vector2.zero,
            new Vector2(0.5f, 0.5f)
        );

        CreateImage(
            panel.gameObject,
            panelSprite,
            panelColor,
            true
        );

        CreateText(
            panel,
            "Title",
            "INVENTORY",
            28,
            new Vector2(width, 42),
            new Vector2(0, -27),
            new Vector2(0.5f, 1f)
        );

        return panel;
    }

    private ZimboInventorySlotView[] CreateBagSlots(
        RectTransform panel,
        out TMP_Text statusText)
    {
        int columns =
            Mathf.Min(columnCount, bagCapacity);

        int rows = Mathf.CeilToInt(
            (float)bagCapacity / columns
        );

        Vector2 gridSize = new Vector2(
            columns * slotSize.x +
            (columns - 1) * slotSpacing.x,

            rows * slotSize.y +
            (rows - 1) * slotSpacing.y
        );

        RectTransform grid = CreateRect(
            panel,
            "BagGrid",
            gridSize,
            Vector2.zero,
            new Vector2(0.5f, 0.5f)
        );

        GridLayoutGroup layout =
            grid.gameObject.AddComponent<GridLayoutGroup>();

        layout.cellSize = slotSize;
        layout.spacing = slotSpacing;

        layout.constraint =
            GridLayoutGroup.Constraint.FixedColumnCount;

        layout.constraintCount = columns;
        layout.startCorner =
            GridLayoutGroup.Corner.UpperLeft;

        layout.startAxis =
            GridLayoutGroup.Axis.Horizontal;

        layout.childAlignment =
            TextAnchor.UpperLeft;

        ZimboInventorySlotView[] slots =
            new ZimboInventorySlotView[bagCapacity];

        for (int i = 0; i < slots.Length; i++)
        {
            slots[i] = CreateSlot(
                grid,
                "BagSlot_" + i.ToString("00"),
                slotSize,
                false,
                i
            );
        }

        statusText = CreateText(
            panel,
            "StatusText",
            "Inventory",
            16,
            new Vector2(gridSize.x, 32),
            new Vector2(0, 27),
            new Vector2(0.5f, 0f)
        );

        return slots;
    }

    private ZimboInventorySlotView[] CreateHotbar(
        Transform parent)
    {
        float width =
            hotbarSlotSize.x * 4 +
            slotSpacing.x * 3;

        RectTransform panel = CreateRect(
            parent,
            "HotbarPanel",
            new Vector2(
                width + 24,
                hotbarSlotSize.y + 24
            ),
            new Vector2(
                0,
                hotbarSlotSize.y * 0.5f + 28
            ),
            new Vector2(0.5f, 0f)
        );

        CreateImage(
            panel.gameObject,
            hotbarSprite,
            panelColor,
            true
        );

        RectTransform grid = CreateRect(
            panel,
            "HotbarGrid",
            new Vector2(width, hotbarSlotSize.y),
            Vector2.zero,
            new Vector2(0.5f, 0.5f)
        );

        HorizontalLayoutGroup layout =
            grid.gameObject
                .AddComponent<HorizontalLayoutGroup>();

        layout.spacing = slotSpacing.x;
        layout.childAlignment = TextAnchor.MiddleCenter;

        layout.childControlWidth = false;
        layout.childControlHeight = false;

        layout.childForceExpandWidth = false;
        layout.childForceExpandHeight = false;

        ZimboInventorySlotView[] slots =
            new ZimboInventorySlotView[4];

        for (int i = 0; i < slots.Length; i++)
        {
            slots[i] = CreateSlot(
                grid,
                "HotbarSlot_" + (i + 1).ToString("00"),
                hotbarSlotSize,
                true,
                i
            );
        }

        return slots;
    }

    /// <summary>
    /// Tạo một Slot và tự gán Reference.
    /// Tất cả thành phần đều chỉnh được trong Editor.
    /// </summary>
    private ZimboInventorySlotView CreateSlot(
        Transform parent,
        string objectName,
        Vector2 size,
        bool isHotbar,
        int index)
    {
        RectTransform slot = CreateRect(
            parent,
            objectName,
            size,
            Vector2.zero,
            new Vector2(0.5f, 0.5f)
        );

        CreateImage(
            slot.gameObject,
            slotSprite,
            slotColor,
            true
        );

        RectTransform selection = CreateRect(
            slot,
            "Selection",
            Vector2.zero,
            Vector2.zero,
            new Vector2(0.5f, 0.5f)
        );

        StretchToParent(selection);

        CreateImage(
            selection.gameObject,
            selectionSprite,
            selectionColor,
            false
        );

        selection.gameObject.SetActive(false);

        RectTransform iconRect = CreateRect(
            slot,
            "ItemIcon",
            size * 0.65f,
            new Vector2(0, size.y * 0.05f),
            new Vector2(0.5f, 0.5f)
        );

        Image icon = CreateImage(
            iconRect.gameObject,
            null,
            Color.white,
            false
        );

        icon.preserveAspect = true;
        icon.enabled = false;

        TMP_Text quantity = CreateText(
            slot,
            "Quantity",
            "",
            15,
            new Vector2(size.x * 0.5f, 22),
            new Vector2(
                -size.x * 0.25f - 3,
                13
            ),
            new Vector2(1f, 0f)
        );

        quantity.alignment =
            TextAlignmentOptions.BottomRight;

        TMP_Text itemName = CreateText(
            slot,
            "ItemName",
            "",
            12,
            new Vector2(size.x - 6, 20),
            new Vector2(0, 13),
            new Vector2(0.5f, 0f)
        );

        // Mặc định chỉ hiện icon và số lượng,
        // vẫn giữ ItemName để người dùng tùy chỉnh.
        itemName.gameObject.SetActive(false);

        TMP_Text slotNumber = CreateText(
            slot,
            "SlotNumber",
            isHotbar ? (index + 1).ToString() : "",
            15,
            new Vector2(26, 24),
            new Vector2(16, -14),
            new Vector2(0f, 1f)
        );

        slotNumber.alignment =
            TextAlignmentOptions.TopLeft;

        slotNumber.gameObject.SetActive(isHotbar);

        ZimboInventorySlotView view =
            slot.gameObject
                .AddComponent<ZimboInventorySlotView>();

        SerializedObject serialized =
            new SerializedObject(view);

        serialized.FindProperty("itemIcon")
            .objectReferenceValue = icon;

        serialized.FindProperty("selectionVisual")
            .objectReferenceValue = selection.gameObject;

        serialized.FindProperty("quantityText")
            .objectReferenceValue = quantity;

        serialized.FindProperty("itemNameText")
            .objectReferenceValue = itemName;

        serialized.FindProperty("slotNumberText")
            .objectReferenceValue = slotNumber;

        serialized.ApplyModifiedPropertiesWithoutUndo();

        return view;
    }

    private RectTransform CreateDragGhost(
        Transform parent,
        out Image dragIcon,
        out TMP_Text dragAmount)
    {
        RectTransform ghost = CreateRect(
            parent,
            "DragGhost",
            slotSize,
            Vector2.zero,
            new Vector2(0.5f, 0.5f)
        );

        CanvasGroup group =
            ghost.gameObject.AddComponent<CanvasGroup>();

        group.blocksRaycasts = false;
        group.interactable = false;
        group.alpha = 0.85f;

        RectTransform iconRect = CreateRect(
            ghost,
            "ItemIcon",
            slotSize * 0.8f,
            Vector2.zero,
            new Vector2(0.5f, 0.5f)
        );

        dragIcon = CreateImage(
            iconRect.gameObject,
            null,
            Color.white,
            false
        );

        dragIcon.preserveAspect = true;

        dragAmount = CreateText(
            ghost,
            "Quantity",
            "",
            16,
            new Vector2(35, 25),
            new Vector2(-20, 14),
            new Vector2(1f, 0f)
        );

        dragAmount.alignment =
            TextAlignmentOptions.BottomRight;

        return ghost;
    }

    /// <summary>
    /// Gán Reference đúng tên field trong
    /// ZimboOnlineInventoryUI.cs.
    /// </summary>
    private static void AssignControllerReferences(
        ZimboOnlineInventoryUI controller,
        GameObject panel,
        ZimboInventorySlotView[] bagSlots,
        ZimboInventorySlotView[] hotbarSlots,
        TMP_Text statusText,
        RectTransform dragGhost,
        Image dragIcon,
        TMP_Text dragAmount)
    {
        SerializedObject serialized =
            new SerializedObject(controller);

        serialized.FindProperty("inventoryPanel")
            .objectReferenceValue = panel;

        AssignSlotArray(
            serialized.FindProperty("bagSlots"),
            bagSlots
        );

        AssignSlotArray(
            serialized.FindProperty("hotbarSlots"),
            hotbarSlots
        );

        serialized.FindProperty("statusText")
            .objectReferenceValue = statusText;

        serialized.FindProperty("dragGhost")
            .objectReferenceValue = dragGhost;

        serialized.FindProperty("dragIcon")
            .objectReferenceValue = dragIcon;

        serialized.FindProperty("dragAmount")
            .objectReferenceValue = dragAmount;

        serialized.ApplyModifiedPropertiesWithoutUndo();
    }

    private static void AssignSlotArray(
        SerializedProperty property,
        ZimboInventorySlotView[] slots)
    {
        property.arraySize = slots.Length;

        for (int i = 0; i < slots.Length; i++)
        {
            property.GetArrayElementAtIndex(i)
                .objectReferenceValue = slots[i];
        }
    }

    private static RectTransform CreateRect(
        Transform parent,
        string objectName,
        Vector2 size,
        Vector2 position,
        Vector2 anchor)
    {
        GameObject obj = new GameObject(
            objectName,
            typeof(RectTransform)
        );

        obj.transform.SetParent(parent, false);

        RectTransform rect =
            obj.GetComponent<RectTransform>();

        rect.anchorMin = anchor;
        rect.anchorMax = anchor;
        rect.pivot = new Vector2(0.5f, 0.5f);

        rect.sizeDelta = size;
        rect.anchoredPosition = position;
        rect.localScale = Vector3.one;

        return rect;
    }

    private static void StretchToParent(
        RectTransform rect)
    {
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;

        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
    }

    private static Image CreateImage(
        GameObject obj,
        Sprite sprite,
        Color color,
        bool raycastTarget)
    {
        Image image = obj.AddComponent<Image>();

        image.sprite = sprite;
        image.color = color;
        image.raycastTarget = raycastTarget;

        if (sprite && sprite.border != Vector4.zero)
            image.type = Image.Type.Sliced;

        return image;
    }

    private TMP_Text CreateText(
        Transform parent,
        string objectName,
        string content,
        float size,
        Vector2 dimensions,
        Vector2 position,
        Vector2 anchor)
    {
        RectTransform rect = CreateRect(
            parent,
            objectName,
            dimensions,
            position,
            anchor
        );

        TextMeshProUGUI text =
            rect.gameObject.AddComponent<TextMeshProUGUI>();

        if (fontAsset)
            text.font = fontAsset;

        text.text = content;
        text.fontSize = size;
        text.color = Color.white;

        text.alignment =
            TextAlignmentOptions.Center;

        text.raycastTarget = false;

        return text;
    }

    private static void EnsureFolder(
        string parent,
        string folderName)
    {
        string path = parent + "/" + folderName;

        if (!AssetDatabase.IsValidFolder(path))
        {
            AssetDatabase.CreateFolder(
                parent,
                folderName
            );
        }
    }
}
