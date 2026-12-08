using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

/// <summary>
/// Bảng chọn công trình ở góc phải dưới màn hình khi bật chế độ xây.
/// Click vào ô để chọn (thay cho lăn chuột). Hiện số lượng đang có trong túi.
/// Tự tạo khi chạy game, không cần đặt vào Scene.
/// </summary>
public sealed class ZimboBuildPalette : MonoBehaviour
{
    private const float RowHeight = 58f;
    private const float PanelWidth = 330f;

    private static ZimboBuildPalette instance;

    /// <summary>Con trỏ chuột đang nằm trên bảng (không đặt công trình khi click vào bảng).</summary>
    public static bool PointerOver { get; private set; }

    private sealed class Row
    {
        public Image background;
        public Image icon;
        public TMP_Text name;
        public TMP_Text count;
    }

    private readonly List<Row> rows = new List<Row>();
    private Canvas canvas;
    private CanvasGroup group;
    private RectTransform panel;
    private RectTransform list;
    private TMP_FontAsset font;
    private float refreshTimer;
    private int builtCount = -1;

    private static readonly Color RowColor = new Color(1f, 1f, 1f, 0.06f);
    private static readonly Color SelectedColor = new Color(1f, 0.78f, 0.35f, 0.45f);

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Bootstrap()
    {
        if (instance || Application.isBatchMode)
            return;

        GameObject host = new GameObject("Zimbo Build Palette (Auto)");
        DontDestroyOnLoad(host);
        instance = host.AddComponent<ZimboBuildPalette>();
    }

    private void Awake()
    {
        canvas = gameObject.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 37;

        CanvasScaler scaler = gameObject.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;

        gameObject.AddComponent<GraphicRaycaster>();

        group = gameObject.AddComponent<CanvasGroup>();
        group.alpha = 0f;
        group.blocksRaycasts = false;
        group.interactable = false;

        panel = NewRect("Panel", (RectTransform)transform);
        panel.anchorMin = panel.anchorMax = new Vector2(1f, 0f);
        panel.pivot = new Vector2(1f, 0f);
        panel.anchoredPosition = new Vector2(-24f, 150f);
        Image background = panel.gameObject.AddComponent<Image>();
        background.color = new Color(0.06f, 0.05f, 0.06f, 0.92f);

        TMP_Text title = NewText(panel, "BUILD", 30f, new Color(1f, 0.82f, 0.45f), TextAlignmentOptions.Center);
        RectTransform titleRect = title.rectTransform;
        titleRect.anchorMin = new Vector2(0f, 1f);
        titleRect.anchorMax = new Vector2(1f, 1f);
        titleRect.pivot = new Vector2(0.5f, 1f);
        titleRect.sizeDelta = new Vector2(0f, 46f);
        titleRect.anchoredPosition = new Vector2(0f, -10f);

        TMP_Text hint = NewText(panel, "Click to choose", 18f, new Color(0.75f, 0.75f, 0.78f), TextAlignmentOptions.Center);
        RectTransform hintRect = hint.rectTransform;
        hintRect.anchorMin = new Vector2(0f, 0f);
        hintRect.anchorMax = new Vector2(1f, 0f);
        hintRect.pivot = new Vector2(0.5f, 0f);
        hintRect.sizeDelta = new Vector2(0f, 30f);
        hintRect.anchoredPosition = new Vector2(0f, 8f);

        list = NewRect("List", panel);
        list.anchorMin = new Vector2(0f, 1f);
        list.anchorMax = new Vector2(1f, 1f);
        list.pivot = new Vector2(0.5f, 1f);
        list.anchoredPosition = new Vector2(0f, -60f);
        list.sizeDelta = new Vector2(-24f, 0f);
    }

    private void Update()
    {
        ZimboOnlinePlayerBuilder builder = ZimboOnlinePlayerBuilder.Local;
        ZimboOnlineStructureStore store = ZimboOnlineStructureStore.Instance;
        ZimboBuildCatalog catalog = store ? store.Catalog : null;
        bool visible = builder && builder.BuildMode && catalog && catalog.Pieces.Count > 0;

        group.alpha = Mathf.MoveTowards(group.alpha, visible ? 1f : 0f, Time.unscaledDeltaTime * 8f);
        group.blocksRaycasts = visible;
        group.interactable = visible;

        Mouse mouse = Mouse.current;
        PointerOver = visible && mouse != null &&
                      RectTransformUtility.RectangleContainsScreenPoint(panel, mouse.position.ReadValue(), null);

        if (!visible)
            return;

        if (builtCount != catalog.Pieces.Count)
            Build(catalog);

        refreshTimer -= Time.unscaledDeltaTime;

        if (refreshTimer > 0f)
            return;

        refreshTimer = 0.2f;

        for (int i = 0; i < rows.Count; i++)
        {
            int count = builder.CountFor(i);
            Row row = rows[i];
            row.background.color = i == builder.SelectedPiece ? SelectedColor : RowColor;
            row.count.text = "x" + count;
            row.count.color = count > 0 ? Color.white : new Color(1f, 0.45f, 0.4f);
            row.icon.color = count > 0 ? Color.white : new Color(1f, 1f, 1f, 0.45f);
        }
    }

    private void OnDisable()
    {
        PointerOver = false;
    }

    private void Build(ZimboBuildCatalog catalog)
    {
        foreach (Transform child in list)
            Destroy(child.gameObject);

        rows.Clear();
        builtCount = catalog.Pieces.Count;

        for (int i = 0; i < catalog.Pieces.Count; i++)
        {
            ZimboBuildCatalog.Piece piece = catalog.Pieces[i];
            int index = i;

            RectTransform rowRect = NewRect("Piece_" + i, list);
            rowRect.anchorMin = new Vector2(0f, 1f);
            rowRect.anchorMax = new Vector2(1f, 1f);
            rowRect.pivot = new Vector2(0.5f, 1f);
            rowRect.sizeDelta = new Vector2(0f, RowHeight - 6f);
            rowRect.anchoredPosition = new Vector2(0f, -i * RowHeight);

            Image background = rowRect.gameObject.AddComponent<Image>();
            background.color = RowColor;
            Button button = rowRect.gameObject.AddComponent<Button>();
            button.targetGraphic = background;
            button.onClick.AddListener(() =>
            {
                if (ZimboOnlinePlayerBuilder.Local)
                    ZimboOnlinePlayerBuilder.Local.SelectPiece(index);

                refreshTimer = 0f;
            });

            RectTransform iconRect = NewRect("Icon", rowRect);
            iconRect.anchorMin = iconRect.anchorMax = new Vector2(0f, 0.5f);
            iconRect.pivot = new Vector2(0f, 0.5f);
            iconRect.sizeDelta = new Vector2(42f, 42f);
            iconRect.anchoredPosition = new Vector2(8f, 0f);
            Image icon = iconRect.gameObject.AddComponent<Image>();
            icon.preserveAspect = true;
            icon.raycastTarget = false;
            icon.sprite = piece.item ? piece.item.Icon : null;
            icon.enabled = icon.sprite;

            string label = !string.IsNullOrEmpty(piece.displayName)
                ? piece.displayName
                : piece.item ? piece.item.DisplayName : "Piece " + (i + 1);

            TMP_Text name = NewText(rowRect, label, 22f, Color.white, TextAlignmentOptions.Left);
            RectTransform nameRect = name.rectTransform;
            nameRect.anchorMin = new Vector2(0f, 0f);
            nameRect.anchorMax = new Vector2(1f, 1f);
            nameRect.offsetMin = new Vector2(60f, 0f);
            nameRect.offsetMax = new Vector2(-62f, 0f);
            name.enableAutoSizing = true;
            name.fontSizeMax = 22f;
            name.fontSizeMin = 14f;

            TMP_Text count = NewText(rowRect, "x0", 22f, Color.white, TextAlignmentOptions.Right);
            RectTransform countRect = count.rectTransform;
            countRect.anchorMin = new Vector2(1f, 0f);
            countRect.anchorMax = new Vector2(1f, 1f);
            countRect.pivot = new Vector2(1f, 0.5f);
            countRect.sizeDelta = new Vector2(56f, 0f);
            countRect.anchoredPosition = new Vector2(-8f, 0f);

            rows.Add(new Row { background = background, icon = icon, name = name, count = count });
        }

        panel.sizeDelta = new Vector2(PanelWidth, 60f + catalog.Pieces.Count * RowHeight + 40f);
        refreshTimer = 0f;
    }

    private static RectTransform NewRect(string name, RectTransform parent)
    {
        GameObject go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        return (RectTransform)go.transform;
    }

    private TMP_Text NewText(RectTransform parent, string text, float size, Color color, TextAlignmentOptions alignment)
    {
        if (!font)
        {
            TextMeshProUGUI existing = FindAnyObjectByType<TextMeshProUGUI>();
            font = existing ? existing.font : TMP_Settings.defaultFontAsset;
        }

        GameObject go = new GameObject("Text", typeof(RectTransform), typeof(TextMeshProUGUI));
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
}
