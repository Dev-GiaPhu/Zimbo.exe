using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

/// <summary>
/// Bảng chọn công trình (góc phải dưới) khi bật chế độ xây.
/// Là GameObject thật trong Canvas của Scene: chỉnh vị trí, màu, font
/// trực tiếp trong Editor. Dòng mẫu "RowTemplate" (ẩn) được nhân bản
/// cho mỗi công trình, nên sửa mẫu là sửa mọi dòng.
/// Thêm vào Scene: Tools/Zimbo/HUD/Thêm HUD còn thiếu vào Scene.
/// </summary>
public sealed class ZimboBuildPalette : MonoBehaviour
{
    /// <summary>Con trỏ chuột đang nằm trên bảng (không đặt công trình khi click vào bảng).</summary>
    public static bool PointerOver { get; private set; }

    [Tooltip("CanvasGroup để ẩn/hiện cả bảng.")]
    [SerializeField] private CanvasGroup group;
    [Tooltip("Khung nền của bảng (dùng để kiểm tra chuột có nằm trên bảng).")]
    [SerializeField] private RectTransform panel;
    [Tooltip("Nơi chứa các dòng công trình (nên có Vertical Layout Group).")]
    [SerializeField] private RectTransform list;
    [Tooltip("Dòng mẫu (ẩn). Cần con: Icon (Image), Name (TMP), Count (TMP).")]
    [SerializeField] private RectTransform rowTemplate;
    [Tooltip("Màu nền dòng bình thường.")]
    [SerializeField] private Color rowColor = new Color(1f, 1f, 1f, 0.06f);
    [Tooltip("Màu nền dòng đang chọn.")]
    [SerializeField] private Color selectedColor = new Color(1f, 0.78f, 0.35f, 0.45f);
    [Tooltip("Màu số lượng khi hết.")]
    [SerializeField] private Color emptyCountColor = new Color(1f, 0.45f, 0.4f);

    private sealed class Row
    {
        public Image background;
        public Image icon;
        public TMP_Text count;
    }

    private readonly List<Row> rows = new List<Row>();
    private float refreshTimer;
    private ZimboBuildCatalog builtFor;

    private void Awake()
    {
        if (rowTemplate)
            rowTemplate.gameObject.SetActive(false);

        if (group)
        {
            group.alpha = 0f;
            group.blocksRaycasts = false;
            group.interactable = false;
        }
    }

    private void OnDisable()
    {
        PointerOver = false;
    }

    private void Update()
    {
        if (!group || !list || !rowTemplate)
            return;

        ZimboOnlinePlayerBuilder builder = ZimboOnlinePlayerBuilder.Local;
        ZimboOnlineStructureStore store = ZimboOnlineStructureStore.Instance;
        ZimboBuildCatalog catalog = store ? store.Catalog : null;
        bool visible = builder && builder.BuildMode && catalog && catalog.Pieces.Count > 0;

        group.alpha = Mathf.MoveTowards(group.alpha, visible ? 1f : 0f, Time.unscaledDeltaTime * 8f);
        group.blocksRaycasts = visible;
        group.interactable = visible;

        Mouse mouse = Mouse.current;
        RectTransform hit = panel ? panel : list;
        PointerOver = visible && mouse != null &&
                      RectTransformUtility.RectangleContainsScreenPoint(hit, mouse.position.ReadValue(), null);

        if (!visible)
            return;

        if (builtFor != catalog || rows.Count != catalog.Pieces.Count)
            Build(catalog);

        refreshTimer -= Time.unscaledDeltaTime;

        if (refreshTimer > 0f)
            return;

        refreshTimer = 0.2f;

        for (int i = 0; i < rows.Count; i++)
        {
            int count = builder.CountFor(i);
            Row row = rows[i];

            if (row.background)
                row.background.color = i == builder.SelectedPiece ? selectedColor : rowColor;

            if (row.count)
            {
                row.count.text = "x" + count;
                row.count.color = count > 0 ? Color.white : emptyCountColor;
            }

            if (row.icon)
                row.icon.color = count > 0 ? Color.white : new Color(1f, 1f, 1f, 0.45f);
        }
    }

    private void Build(ZimboBuildCatalog catalog)
    {
        foreach (Row old in rows)
        {
            if (old.background)
                Destroy(old.background.gameObject);
        }

        rows.Clear();
        builtFor = catalog;

        for (int i = 0; i < catalog.Pieces.Count; i++)
        {
            ZimboBuildCatalog.Piece piece = catalog.Pieces[i];
            int index = i;

            RectTransform rowRect = Instantiate(rowTemplate, list);
            rowRect.name = "Piece_" + i;
            rowRect.gameObject.SetActive(true);

            Image background = rowRect.GetComponent<Image>();
            Button button = rowRect.GetComponent<Button>();

            if (button)
            {
                button.onClick.AddListener(() =>
                {
                    if (ZimboOnlinePlayerBuilder.Local)
                        ZimboOnlinePlayerBuilder.Local.SelectPiece(index);

                    refreshTimer = 0f;
                });
            }

            Transform iconT = rowRect.Find("Icon");
            Image icon = iconT ? iconT.GetComponent<Image>() : null;

            if (icon)
            {
                icon.sprite = piece.item ? piece.item.Icon : null;
                icon.enabled = icon.sprite;
            }

            Transform nameT = rowRect.Find("Name");
            TMP_Text name = nameT ? nameT.GetComponent<TMP_Text>() : null;

            if (name)
            {
                name.text = !string.IsNullOrEmpty(piece.displayName)
                    ? piece.displayName
                    : piece.item ? piece.item.DisplayName : "Piece " + (i + 1);
            }

            Transform countT = rowRect.Find("Count");

            rows.Add(new Row
            {
                background = background,
                icon = icon,
                count = countT ? countT.GetComponent<TMP_Text>() : null
            });
        }

        refreshTimer = 0f;
    }

#if UNITY_EDITOR
    /// <summary>Editor: dựng bảng mặc định trong Canvas của Scene (chỉ gọi từ công cụ HUD).</summary>
    public static ZimboBuildPalette Build(RectTransform canvas)
    {
        // Dùng font pixel chung của game (pixelpro-2p) thay vì LiberationSans mặc định.
        ZimboHudSkin skin = ZimboHudSkin.Load();
        TMP_FontAsset font = skin ? skin.damageFont : null;

        if (!font)
        {
            TextMeshProUGUI existing = canvas.GetComponentInChildren<TextMeshProUGUI>(true);
            font = existing ? existing.font : TMP_Settings.defaultFontAsset;
        }

        RectTransform root = NewRect("BuildPalette", canvas);
        root.anchorMin = Vector2.zero;
        root.anchorMax = Vector2.one;
        root.offsetMin = root.offsetMax = Vector2.zero;
        ZimboBuildPalette palette = root.gameObject.AddComponent<ZimboBuildPalette>();
        palette.group = root.gameObject.AddComponent<CanvasGroup>();

        RectTransform panel = NewRect("Panel", root);
        panel.anchorMin = panel.anchorMax = new Vector2(1f, 0f);
        panel.pivot = new Vector2(1f, 0f);
        panel.anchoredPosition = new Vector2(-24f, 150f);
        Image panelImage = panel.gameObject.AddComponent<Image>();
        panelImage.color = new Color(0.06f, 0.05f, 0.06f, 0.92f);

        // Khung giống Inventory / Crafting khi có HUD Skin; không có thì giữ nền phẳng.
        if (skin && skin.panel)
        {
            panelImage.color = new Color(1f, 1f, 1f, 0.94f);
            ZimboHudSkin.Apply(panelImage, skin.panel, skin.panelScale);
        }
        VerticalLayoutGroup panelLayout = panel.gameObject.AddComponent<VerticalLayoutGroup>();
        panelLayout.padding = skin && skin.panel ? new RectOffset(22, 22, 18, 18) : new RectOffset(12, 12, 10, 10);
        panelLayout.spacing = 6f;
        panelLayout.childControlWidth = panelLayout.childControlHeight = true;
        panelLayout.childForceExpandHeight = false;
        ContentSizeFitter fitter = panel.gameObject.AddComponent<ContentSizeFitter>();
        fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
        panel.sizeDelta = new Vector2(330f, 0f);
        palette.panel = panel;

        TMP_Text title = NewText(panel, "Title", "BUILD", 30f, new Color(1f, 0.82f, 0.45f), TextAlignmentOptions.Center, font);
        title.gameObject.AddComponent<LayoutElement>().preferredHeight = 46f;

        RectTransform list = NewRect("List", panel);
        VerticalLayoutGroup listLayout = list.gameObject.AddComponent<VerticalLayoutGroup>();
        listLayout.spacing = 6f;
        listLayout.childControlWidth = listLayout.childControlHeight = true;
        listLayout.childForceExpandHeight = false;
        palette.list = list;

        RectTransform row = NewRect("RowTemplate", list);
        row.gameObject.AddComponent<LayoutElement>().preferredHeight = 52f;
        Image rowBg = row.gameObject.AddComponent<Image>();
        rowBg.color = palette.rowColor;
        row.gameObject.AddComponent<Button>().targetGraphic = rowBg;

        RectTransform icon = NewRect("Icon", row);
        icon.anchorMin = icon.anchorMax = new Vector2(0f, 0.5f);
        icon.pivot = new Vector2(0f, 0.5f);
        icon.sizeDelta = new Vector2(42f, 42f);
        icon.anchoredPosition = new Vector2(8f, 0f);
        Image iconImage = icon.gameObject.AddComponent<Image>();
        iconImage.preserveAspect = true;
        iconImage.raycastTarget = false;

        TMP_Text name = NewText(row, "Name", "Piece", 22f, Color.white, TextAlignmentOptions.Left, font);
        name.rectTransform.anchorMin = Vector2.zero;
        name.rectTransform.anchorMax = Vector2.one;
        name.rectTransform.offsetMin = new Vector2(60f, 0f);
        name.rectTransform.offsetMax = new Vector2(-62f, 0f);
        name.enableAutoSizing = true;
        name.fontSizeMax = 22f;
        name.fontSizeMin = 14f;

        TMP_Text count = NewText(row, "Count", "x0", 22f, Color.white, TextAlignmentOptions.Right, font);
        count.rectTransform.anchorMin = new Vector2(1f, 0f);
        count.rectTransform.anchorMax = new Vector2(1f, 1f);
        count.rectTransform.pivot = new Vector2(1f, 0.5f);
        count.rectTransform.sizeDelta = new Vector2(56f, 0f);
        count.rectTransform.anchoredPosition = new Vector2(-8f, 0f);
        palette.rowTemplate = row;
        row.gameObject.SetActive(false);

        TMP_Text hint = NewText(panel, "Hint", "Click to choose", 18f, new Color(0.75f, 0.75f, 0.78f), TextAlignmentOptions.Center, font);
        hint.gameObject.AddComponent<LayoutElement>().preferredHeight = 30f;

        palette.EnsureScrollableEditor();

        return palette;
    }

    /// <summary>Clamp the authored palette to a fixed viewport and scroll its existing rows.</summary>
    public bool EnsureScrollableEditor()
    {
        if (!panel || !list || list.GetComponentInParent<ScrollRect>(true))
            return false;

        int listIndex = list.GetSiblingIndex();
        ContentSizeFitter panelFitter = panel.GetComponent<ContentSizeFitter>();
        if (panelFitter)
            DestroyImmediate(panelFitter);
        panel.sizeDelta = new Vector2(330f, 620f);

        RectTransform viewport = NewRect("Viewport", panel);
        viewport.SetSiblingIndex(listIndex);
        Image viewportImage = viewport.gameObject.AddComponent<Image>();
        viewportImage.color = new Color(0f, 0f, 0f, 0.12f);
        Mask mask = viewport.gameObject.AddComponent<Mask>();
        mask.showMaskGraphic = false;
        viewport.gameObject.AddComponent<LayoutElement>().preferredHeight = 510f;

        list.SetParent(viewport, false);
        list.name = "Content";
        list.anchorMin = new Vector2(0f, 1f);
        list.anchorMax = new Vector2(1f, 1f);
        list.pivot = new Vector2(0.5f, 1f);
        list.anchoredPosition = Vector2.zero;
        list.sizeDelta = Vector2.zero;
        VerticalLayoutGroup listLayout = list.GetComponent<VerticalLayoutGroup>();
        if (listLayout)
            listLayout.padding = new RectOffset(8, 24, 4, 4);
        ContentSizeFitter contentFitter = list.GetComponent<ContentSizeFitter>();
        if (!contentFitter)
            contentFitter = list.gameObject.AddComponent<ContentSizeFitter>();
        contentFitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

        ScrollRect scroll = viewport.gameObject.AddComponent<ScrollRect>();
        scroll.viewport = viewport;
        scroll.content = list;
        scroll.horizontal = false;
        scroll.vertical = true;
        scroll.movementType = ScrollRect.MovementType.Clamped;
        scroll.scrollSensitivity = 34f;

        GameObject scrollbarGo = new GameObject("Scrollbar Vertical", typeof(RectTransform), typeof(Image), typeof(Scrollbar));
        scrollbarGo.transform.SetParent(viewport, false);
        RectTransform scrollbarRect = (RectTransform)scrollbarGo.transform;
        scrollbarRect.anchorMin = new Vector2(1f, 0f);
        scrollbarRect.anchorMax = Vector2.one;
        scrollbarRect.pivot = Vector2.one;
        scrollbarRect.sizeDelta = new Vector2(12f, 0f);
        scrollbarRect.anchoredPosition = new Vector2(-3f, 0f);
        Image scrollbarImage = scrollbarGo.GetComponent<Image>();
        scrollbarImage.color = new Color(1f, 1f, 1f, 0.14f);
        RectTransform handleRect = NewRect("Handle", scrollbarRect);
        ZimboMenuUIBuilder.Stretch(handleRect);
        Image handleImage = handleRect.gameObject.AddComponent<Image>();
        handleImage.color = new Color(1f, 0.82f, 0.45f, 0.8f);
        Scrollbar scrollbar = scrollbarGo.GetComponent<Scrollbar>();
        scrollbar.handleRect = handleRect;
        scrollbar.targetGraphic = handleImage;
        scrollbar.direction = Scrollbar.Direction.BottomToTop;
        scroll.verticalScrollbar = scrollbar;
        scroll.verticalScrollbarVisibility = ScrollRect.ScrollbarVisibility.AutoHide;

        UnityEditor.EditorUtility.SetDirty(this);
        return true;
    }

    private static RectTransform NewRect(string name, RectTransform parent)
    {
        GameObject go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        return (RectTransform)go.transform;
    }

    private static TMP_Text NewText(RectTransform parent, string objectName, string text, float size, Color color, TextAlignmentOptions alignment, TMP_FontAsset font)
    {
        GameObject go = new GameObject(objectName, typeof(RectTransform), typeof(TextMeshProUGUI));
        go.transform.SetParent(parent, false);
        TextMeshProUGUI tmp = go.GetComponent<TextMeshProUGUI>();

        if (font)
            tmp.font = font;

        tmp.text = text;
        tmp.fontSize = size;
        tmp.color = color;
        tmp.alignment = alignment;
        tmp.raycastTarget = false;
        tmp.textWrappingMode = TextWrappingModes.NoWrap;
        tmp.outlineWidth = 0.15f;
        tmp.outlineColor = new Color32(0, 0, 0, 200);
        return tmp;
    }
#endif
}
