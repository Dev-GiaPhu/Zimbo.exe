using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Hàm dựng UI dùng chung cho Menu chính và Menu Tạm dừng.
///
/// Được gọi từ công cụ Editor (Tools/Zimbo/Menu) để tạo
/// prefab thật, chỉnh sửa được trong Inspector. Runtime chỉ
/// gọi khi thiếu prefab (dự phòng).
///
/// Chữ dùng chiều cao tự nhiên của TextMeshPro (tối thiểu
/// bằng giá trị truyền vào) nên chữ nhiều dòng không bị
/// chồng lên phần tử bên dưới.
/// </summary>
public sealed class ZimboMenuUIBuilder
{
    public readonly ZimboGameMenuStyle Style;

    public readonly TMP_FontAsset BodyFont;

    public readonly TMP_FontAsset TitleFont;

    public ZimboMenuUIBuilder(ZimboGameMenuStyle style)
    {
        Style = style
            ? style
            : ScriptableObject.CreateInstance<ZimboGameMenuStyle>();

        BodyFont = Style.bodyFont
            ? Style.bodyFont
            : TMP_Settings.defaultFontAsset;

        TitleFont = Style.titleFont
            ? Style.titleFont
            : BodyFont;
    }

    /// <summary>Chiều cao nút chuẩn.</summary>
    public float ButtonHeight => Style.buttonHeight;

    /// <summary>Chiều rộng nút Menu chính.</summary>
    public float MainButtonWidth => Style.mainButtonWidth;

    // ==================================================
    // CANVAS VÀ MÀN HÌNH
    // ==================================================

    /// <summary>
    /// Biến GameObject thành Canvas Overlay co giãn theo
    /// độ phân giải tham chiếu.
    /// </summary>
    public RectTransform SetupCanvas(
        GameObject root,
        int sortingOrder,
        Vector2 referenceResolution)
    {
        if (!root.GetComponent<RectTransform>())
            root.AddComponent<RectTransform>();

        Canvas canvas = GetOrAdd<Canvas>(root);
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = sortingOrder;

        CanvasScaler scaler = GetOrAdd<CanvasScaler>(root);
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = referenceResolution;
        // Expand: khung tham chiếu 1920x1080 luôn nằm trọn trong màn hình ở mọi tỉ lệ
        // (16:10, 4:3, ultrawide), nên nội dung sát mép không bị cắt.
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
        scaler.matchWidthOrHeight = 0.5f;
        scaler.referencePixelsPerUnit = 100f;

        GetOrAdd<GraphicRaycaster>(root);

        return (RectTransform)root.transform;
    }

    /// <summary>
    /// Một màn hình: GameObject phủ toàn Canvas, chứa
    /// một khung (Panel) căn giữa, tự co theo nội dung.
    /// </summary>
    public RectTransform CreateScreen(
        RectTransform canvas,
        string name,
        float width,
        bool framed,
        out GameObject screenRoot)
    {
        screenRoot = new GameObject(name, typeof(RectTransform));
        screenRoot.transform.SetParent(canvas, false);
        Stretch((RectTransform)screenRoot.transform);

        RectTransform panel = CreatePanel(
            (RectTransform)screenRoot.transform,
            "Panel",
            width
        );

        if (!framed)
            panel.GetComponent<Image>().enabled = false;

        return panel;
    }

    public RectTransform CreatePanel(
        RectTransform parent,
        string name,
        float width)
    {
        GameObject go = new GameObject(
            name,
            typeof(RectTransform),
            typeof(Image),
            typeof(VerticalLayoutGroup),
            typeof(ContentSizeFitter)
        );

        RectTransform rect = (RectTransform)go.transform;
        rect.SetParent(parent, false);
        rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.sizeDelta = new Vector2(width, 0f);

        Image image = go.GetComponent<Image>();

        if (Style.panelSprite)
        {
            ApplySliced(image, Style.panelSprite);
            image.color = Style.panelColor;
        }
        else
        {
            image.color = new Color(0.06f, 0.07f, 0.05f, 0.94f);
        }

        VerticalLayoutGroup layout = go.GetComponent<VerticalLayoutGroup>();
        layout.padding = new RectOffset(56, 56, 44, 44);
        layout.spacing = 18f;
        layout.childAlignment = TextAnchor.UpperCenter;
        layout.childControlWidth = true;
        layout.childControlHeight = true;
        layout.childForceExpandWidth = false;
        layout.childForceExpandHeight = false;

        go.GetComponent<ContentSizeFitter>().verticalFit =
            ContentSizeFitter.FitMode.PreferredSize;

        return rect;
    }

    public Image CreateFullScreenImage(
        RectTransform parent,
        string name,
        Color color)
    {
        GameObject go = new GameObject(
            name,
            typeof(RectTransform),
            typeof(Image)
        );

        RectTransform rect = (RectTransform)go.transform;
        rect.SetParent(parent, false);
        Stretch(rect);

        Image image = go.GetComponent<Image>();
        image.color = color;
        image.raycastTarget = true;

        return image;
    }

    /// <summary>
    /// Ảnh pixel art kích thước cố định (không co giãn theo
    /// Layout). Kích thước = ảnh gốc x scale.
    /// </summary>
    public Image CreateImage(
        RectTransform parent,
        string name,
        Sprite sprite,
        float scale,
        Color color)
    {
        GameObject go = new GameObject(
            name,
            typeof(RectTransform),
            typeof(Image),
            typeof(LayoutElement)
        );

        RectTransform rect = (RectTransform)go.transform;
        rect.SetParent(parent, false);

        Image image = go.GetComponent<Image>();
        image.sprite = sprite;
        image.color = color;
        image.raycastTarget = false;
        image.preserveAspect = true;

        Vector2 size = sprite
            ? sprite.rect.size * scale
            : new Vector2(100f, 100f);

        rect.sizeDelta = size;

        LayoutElement layout = go.GetComponent<LayoutElement>();
        layout.minWidth = layout.preferredWidth = size.x;
        layout.minHeight = layout.preferredHeight = size.y;

        return image;
    }

    // ==================================================
    // CHỮ, NÚT, Ô NHẬP
    // ==================================================

    public TMP_Text CreateTitle(RectTransform parent, string text)
    {
        TMP_Text title = CreateText(
            parent,
            text,
            Style.titleFontSize,
            Style.titleColor,
            TextAlignmentOptions.Center,
            Style.titleFontSize * 1.4f
        );

        title.font = TitleFont;
        title.name = "Title";

        return title;
    }

    public TMP_Text CreateHeader(RectTransform parent, string text)
    {
        TMP_Text header = CreateText(
            parent,
            text,
            Style.headerFontSize,
            Style.titleColor,
            TextAlignmentOptions.Center,
            Style.headerFontSize * 1.4f
        );

        header.name = "Header";

        return header;
    }

    public TMP_Text CreateNote(
        RectTransform parent,
        string text,
        float height,
        bool warning = false)
    {
        TMP_Text note = CreateText(
            parent,
            text,
            Style.smallFontSize,
            warning ? Style.warningTextColor : Style.mutedTextColor,
            TextAlignmentOptions.Center,
            height
        );

        note.name = warning ? "Status" : "Note";

        return note;
    }

    /// <summary>
    /// Chữ trong Layout. height là chiều cao TỐI THIỂU: chữ
    /// dài hơn sẽ tự cao thêm thay vì tràn đè phần tử khác.
    /// </summary>
    public TMP_Text CreateText(
        RectTransform parent,
        string text,
        float size,
        Color color,
        TextAlignmentOptions alignment,
        float height,
        float width = -1f)
    {
        GameObject go = new GameObject(
            "Text",
            typeof(RectTransform),
            typeof(TextMeshProUGUI),
            typeof(LayoutElement)
        );

        go.transform.SetParent(parent, false);

        TextMeshProUGUI tmp = go.GetComponent<TextMeshProUGUI>();
        tmp.font = BodyFont;
        tmp.text = text;
        tmp.fontSize = size;
        tmp.color = color;
        tmp.alignment = alignment;
        tmp.textWrappingMode = TextWrappingModes.Normal;
        tmp.overflowMode = TextOverflowModes.Overflow;
        tmp.lineSpacing = 8f;
        tmp.raycastTarget = false;

        LayoutElement layout = go.GetComponent<LayoutElement>();
        layout.minHeight = height;

        if (width > 0f)
        {
            layout.minWidth = width;
            layout.preferredWidth = width;
        }
        else
        {
            layout.flexibleWidth = 1f;
        }

        return tmp;
    }

    public void CreateSpacer(RectTransform parent, float height)
    {
        GameObject go = new GameObject(
            "Spacer",
            typeof(RectTransform),
            typeof(LayoutElement)
        );

        go.transform.SetParent(parent, false);

        LayoutElement layout = go.GetComponent<LayoutElement>();
        layout.minHeight = height;
        layout.preferredHeight = height;
    }

    /// <summary>
    /// Nút pixel 9-slice: đổi sprite khi rê chuột / nhấn /
    /// khóa, chữ đổi màu và lún xuống (ZimboMenuButtonFX).
    /// width &lt;= 0: giãn theo chiều ngang của Layout.
    /// height &lt;= 0: dùng chiều cao nút chuẩn của Style.
    /// </summary>
    public Button CreateButton(
        RectTransform parent,
        string label,
        float width = 0f,
        float height = 0f)
    {
        if (height <= 0f)
            height = Style.buttonHeight;

        GameObject go = new GameObject(
            "Button_" + label.Replace(" ", string.Empty),
            typeof(RectTransform),
            typeof(Image),
            typeof(Button),
            typeof(LayoutElement)
        );

        go.transform.SetParent(parent, false);

        Image image = go.GetComponent<Image>();
        image.color = Style.buttonSprite ? Color.white : Style.buttonColor;

        Button button = go.GetComponent<Button>();
        button.targetGraphic = image;

        ApplyButtonSprite(image, button);

        LayoutElement layout = go.GetComponent<LayoutElement>();
        layout.minHeight = height;
        layout.preferredHeight = height;

        if (width > 0f)
        {
            layout.minWidth = width;
            layout.preferredWidth = width;
        }
        else
        {
            layout.flexibleWidth = 1f;
        }

        GameObject textGo = new GameObject(
            "Label",
            typeof(RectTransform),
            typeof(TextMeshProUGUI)
        );

        textGo.transform.SetParent(go.transform, false);
        Stretch((RectTransform)textGo.transform);

        TextMeshProUGUI tmp = textGo.GetComponent<TextMeshProUGUI>();
        tmp.font = BodyFont;
        tmp.text = label;
        tmp.fontSize = height < Style.buttonHeight
            ? Style.smallFontSize
            : Style.bodyFontSize;
        tmp.color = Style.textColor;
        tmp.alignment = TextAlignmentOptions.Center;
        tmp.textWrappingMode = TextWrappingModes.NoWrap;
        tmp.overflowMode = TextOverflowModes.Ellipsis;
        tmp.raycastTarget = false;
        tmp.margin = new Vector4(20f, 0f, 20f, 0f);

        go.AddComponent<ZimboMenuButtonFX>().Setup(
            tmp,
            Style.textColor,
            Style.textHoverColor,
            Style.textDisabledColor
        );

        return button;
    }

    private void ApplyButtonSprite(Image image, Button button)
    {
        Sprite sprite = Style.buttonSprite;

        if (!sprite)
            return;

        ApplySliced(image, sprite);

        button.transition = Selectable.Transition.SpriteSwap;

        Sprite hover = Style.buttonHoverSprite
            ? Style.buttonHoverSprite
            : sprite;

        SpriteState state = button.spriteState;
        state.highlightedSprite = hover;
        state.selectedSprite = hover;
        state.pressedSprite = Style.buttonPressedSprite
            ? Style.buttonPressedSprite
            : hover;
        state.disabledSprite = Style.buttonDisabledSprite
            ? Style.buttonDisabledSprite
            : sprite;
        button.spriteState = state;
    }

    /// <summary>
    /// Image 9-slice giữ viền pixel đúng buttonPixelScale lần
    /// (Canvas tham chiếu 100 pixel/đơn vị).
    /// </summary>
    public void ApplySliced(Image image, Sprite sprite)
    {
        image.sprite = sprite;
        image.preserveAspect = false;

        if (!sprite || sprite.border == Vector4.zero)
        {
            image.type = Image.Type.Simple;
            return;
        }

        image.type = Image.Type.Sliced;
        image.fillCenter = true;
        image.pixelsPerUnitMultiplier =
            100f /
            Mathf.Max(1f, sprite.pixelsPerUnit) /
            Mathf.Max(0.25f, Style.buttonPixelScale);
    }

    public RectTransform CreateRow(RectTransform parent, float height)
    {
        GameObject go = new GameObject(
            "Row",
            typeof(RectTransform),
            typeof(HorizontalLayoutGroup),
            typeof(LayoutElement)
        );

        go.transform.SetParent(parent, false);

        HorizontalLayoutGroup layout =
            go.GetComponent<HorizontalLayoutGroup>();

        layout.spacing = 18f;
        layout.childAlignment = TextAnchor.MiddleCenter;
        layout.childControlWidth = true;
        layout.childControlHeight = true;
        layout.childForceExpandWidth = false;
        layout.childForceExpandHeight = false;

        LayoutElement element = go.GetComponent<LayoutElement>();
        element.minHeight = height;
        element.preferredHeight = height;
        element.flexibleWidth = 1f;

        return (RectTransform)go.transform;
    }

    public TMP_InputField CreateLabeledInput(
        RectTransform parent,
        string label,
        string value,
        TMP_InputField.ContentType contentType,
        float labelWidth = 300f,
        float fieldWidth = 520f)
    {
        RectTransform row = CreateRow(parent, Style.buttonHeight);
        row.name = "Row_" + label.Replace(" ", string.Empty);

        CreateText(
            row,
            label,
            Style.bodyFontSize,
            Style.textColor,
            TextAlignmentOptions.MidlineLeft,
            Style.buttonHeight,
            labelWidth
        );

        return CreateInputField(row, value, contentType, fieldWidth);
    }

    public TMP_InputField CreateInputField(
        RectTransform parent,
        string value,
        TMP_InputField.ContentType contentType,
        float width,
        string placeholderText = "")
    {
        GameObject go = new GameObject(
            "Input",
            typeof(RectTransform),
            typeof(Image),
            typeof(TMP_InputField),
            typeof(LayoutElement)
        );

        go.transform.SetParent(parent, false);

        Image background = go.GetComponent<Image>();

        if (Style.fieldSprite)
        {
            ApplySliced(background, Style.fieldSprite);
            background.color = Color.white;
        }
        else
        {
            background.color = new Color(0f, 0f, 0f, 0.55f);
        }

        LayoutElement layout = go.GetComponent<LayoutElement>();

        if (width > 0f)
        {
            layout.minWidth = width;
            layout.preferredWidth = width;
        }
        else
        {
            layout.flexibleWidth = 1f;
        }

        layout.minHeight = Style.buttonHeight - 12f;
        layout.preferredHeight = Style.buttonHeight - 12f;

        // Vùng hiển thị chữ (cắt chữ tràn).
        GameObject area = new GameObject(
            "Text Area",
            typeof(RectTransform),
            typeof(RectMask2D)
        );

        RectTransform areaRect = (RectTransform)area.transform;
        areaRect.SetParent(go.transform, false);
        Stretch(areaRect);
        areaRect.offsetMin = new Vector2(24f, 8f);
        areaRect.offsetMax = new Vector2(-24f, -8f);

        TextMeshProUGUI placeholder = CreateInputText(areaRect, "Placeholder");
        placeholder.text = placeholderText ?? string.Empty;
        placeholder.color = Style.textDisabledColor;

        TextMeshProUGUI text = CreateInputText(areaRect, "Text");
        text.color = Style.textColor;

        TMP_InputField field = go.GetComponent<TMP_InputField>();
        field.textViewport = areaRect;
        field.textComponent = text;
        field.placeholder = placeholder;
        field.targetGraphic = background;
        field.fontAsset = BodyFont;
        field.pointSize = Style.bodyFontSize;
        field.contentType = contentType;
        field.lineType = TMP_InputField.LineType.SingleLine;
        field.caretColor = Style.textHoverColor;
        field.customCaretColor = true;
        field.caretWidth = 4;
        field.selectionColor = new Color(0.65f, 0.82f, 0.35f, 0.35f);
        field.text = value ?? string.Empty;

        ColorBlock colors = field.colors;
        colors.normalColor = Color.white;
        colors.highlightedColor = new Color(1f, 1f, 0.9f, 1f);
        colors.selectedColor = new Color(1f, 1f, 0.85f, 1f);
        field.colors = colors;

        return field;
    }

    private TextMeshProUGUI CreateInputText(
        RectTransform parent,
        string name)
    {
        GameObject go = new GameObject(
            name,
            typeof(RectTransform),
            typeof(TextMeshProUGUI)
        );

        RectTransform rect = (RectTransform)go.transform;
        rect.SetParent(parent, false);
        Stretch(rect);

        TextMeshProUGUI tmp = go.GetComponent<TextMeshProUGUI>();
        tmp.font = BodyFont;
        tmp.fontSize = Style.bodyFontSize;
        tmp.alignment = TextAlignmentOptions.MidlineLeft;
        tmp.textWrappingMode = TextWrappingModes.NoWrap;
        tmp.raycastTarget = false;

        return tmp;
    }

    /// <summary>
    /// Danh sách cuộn dọc. Trả về Content để thêm phần tử.
    /// </summary>
    public RectTransform CreateScrollList(
        RectTransform parent,
        float height)
    {
        GameObject go = new GameObject(
            "ScrollList",
            typeof(RectTransform),
            typeof(Image),
            typeof(ScrollRect),
            typeof(LayoutElement)
        );

        go.transform.SetParent(parent, false);

        Image background = go.GetComponent<Image>();

        if (Style.fieldSprite)
        {
            ApplySliced(background, Style.fieldSprite);
            background.color = Color.white;
        }
        else
        {
            background.color = new Color(0f, 0f, 0f, 0.35f);
        }

        LayoutElement layout = go.GetComponent<LayoutElement>();
        layout.minHeight = height;
        layout.preferredHeight = height;
        layout.flexibleWidth = 1f;

        GameObject viewport = new GameObject(
            "Viewport",
            typeof(RectTransform),
            typeof(RectMask2D)
        );

        RectTransform viewportRect = (RectTransform)viewport.transform;
        viewportRect.SetParent(go.transform, false);
        Stretch(viewportRect);
        viewportRect.offsetMin = new Vector2(18f, 18f);
        viewportRect.offsetMax = new Vector2(-18f, -18f);

        GameObject content = new GameObject(
            "Content",
            typeof(RectTransform),
            typeof(VerticalLayoutGroup),
            typeof(ContentSizeFitter)
        );

        RectTransform contentRect = (RectTransform)content.transform;
        contentRect.SetParent(viewportRect, false);
        contentRect.anchorMin = new Vector2(0f, 1f);
        contentRect.anchorMax = new Vector2(1f, 1f);
        contentRect.pivot = new Vector2(0.5f, 1f);
        contentRect.offsetMin = Vector2.zero;
        contentRect.offsetMax = Vector2.zero;

        VerticalLayoutGroup contentLayout =
            content.GetComponent<VerticalLayoutGroup>();

        contentLayout.spacing = 10f;
        contentLayout.childAlignment = TextAnchor.UpperCenter;
        contentLayout.childControlWidth = true;
        contentLayout.childControlHeight = true;
        contentLayout.childForceExpandWidth = true;
        contentLayout.childForceExpandHeight = false;

        content.GetComponent<ContentSizeFitter>().verticalFit =
            ContentSizeFitter.FitMode.PreferredSize;

        ScrollRect scroll = go.GetComponent<ScrollRect>();
        scroll.viewport = viewportRect;
        scroll.content = contentRect;
        scroll.horizontal = false;
        scroll.vertical = true;
        scroll.movementType = ScrollRect.MovementType.Clamped;
        scroll.scrollSensitivity = 40f;

        return contentRect;
    }

    // ==================================================
    // TIỆN ÍCH
    // ==================================================

    public static void Stretch(RectTransform rect)
    {
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
        rect.pivot = new Vector2(0.5f, 0.5f);
    }

    public static void SetButtonLabel(Button button, string label)
    {
        if (!button)
            return;

        TMP_Text text = button.GetComponentInChildren<TMP_Text>(true);

        if (text)
            text.text = label;
    }

    /// <summary>
    /// Đặt RectTransform theo điểm neo (anchor) và độ lệch
    /// tính bằng pixel UI tham chiếu.
    /// </summary>
    public static void Place(
        RectTransform rect,
        Vector2 anchor,
        Vector2 pivot,
        Vector2 position,
        Vector2 size)
    {
        rect.anchorMin = rect.anchorMax = anchor;
        rect.pivot = pivot;
        rect.anchoredPosition = position;
        rect.sizeDelta = size;
    }

    private static T GetOrAdd<T>(GameObject go) where T : Component
    {
        T component = go.GetComponent<T>();
        return component ? component : go.AddComponent<T>();
    }
}
