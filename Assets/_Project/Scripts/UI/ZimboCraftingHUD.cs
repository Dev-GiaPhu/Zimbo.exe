using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Giao diện Chế tạo (phím mặc định C) và thanh gợi ý chế độ Xây (B).
/// - Danh sách công thức: icon, tên, nguyên liệu (xanh đủ / đỏ thiếu),
///   nút Craft. World Online không dừng khi mở.
/// - Chế độ Xây: tên công trình, số lượng, phím thao tác.
/// Dựng sẵn trong prefab Menu trong World (ZimboPauseMenu.Build).
/// </summary>
[DisallowMultipleComponent]
public sealed class ZimboCraftingHUD : MonoBehaviour
{
    private const int MaxRows = 12;

    [Header("1. Liên kết (tự tạo khi dựng prefab)")]

    [SerializeField] private CanvasGroup panel;
    [SerializeField] private RectTransform[] rows = new RectTransform[MaxRows];
    [SerializeField] private Image[] icons = new Image[MaxRows];
    [SerializeField] private TMP_Text[] names = new TMP_Text[MaxRows];
    [SerializeField] private TMP_Text[] costs = new TMP_Text[MaxRows];
    [SerializeField] private Button[] craftButtons = new Button[MaxRows];
    [SerializeField] private CanvasGroup buildBar;
    [SerializeField] private TMP_Text buildText;
    [SerializeField] private TMP_Text toastText;

    [Header("2. Màu")]

    [Tooltip("Màu nguyên liệu đủ.")]
    [SerializeField]
    private Color enoughColor = new Color(0.55f, 1f, 0.55f);

    [Tooltip("Màu nguyên liệu thiếu.")]
    [SerializeField]
    private Color missingColor = new Color(1f, 0.45f, 0.4f);

    [Header("3. Trader (máy bán hàng)")]

    [Tooltip("Tiêu đề bảng. Để trống sẽ tự tìm chữ \"CRAFTING\" trong bảng.")]
    [SerializeField] private TMP_Text titleText;

    [Tooltip("Đi xa máy bán hàng hơn khoảng này thì bảng Trader tự đóng.")]
    [Min(0.5f)]
    [SerializeField] private float traderCloseDistance = 3.5f;

    private static ZimboCraftingHUD instance;

    private ZimboOnlinePlayerBuilder bound;
    private bool open;
    private bool traderMode;
    private int traderOpenedFrame = -1;
    private bool blockPushed;
    private float alpha;
    private float toastTimer;
    private float refreshTimer;
    private readonly TMP_Text[] buttonLabels = new TMP_Text[MaxRows];

    /// <summary>
    /// Gọi từ phím Interact (F) khi đứng cạnh máy bán hàng.
    /// Bấm lại khi bảng Trader đang mở thì đóng.
    /// </summary>
    public static void OpenTrader()
    {
        if (!instance || !instance.bound)
            return;

        if (instance.open && instance.traderMode)
        {
            instance.SetOpen(false);
            return;
        }

        instance.traderMode = true;
        instance.SetOpen(true);
        instance.refreshTimer = 0f;
        instance.traderOpenedFrame = Time.frameCount;
    }

    private void OnDestroy()
    {
        if (instance == this)
            instance = null;
    }

    private void Awake()
    {
        // HUD cũ còn sót trong prefab Menu: bỏ, chỉ dùng HUD đặt trong Scene (chỉnh được trong Editor).
        if (GetComponentInParent<ZimboPauseMenu>(true))
        {
            Destroy(gameObject);
            return;
        }

        instance = this;

        for (int i = 0; i < craftButtons.Length; i++)
        {
            int index = i;

            if (!craftButtons[i])
                continue;

            if (i < MaxRows)
                buttonLabels[i] = craftButtons[i].GetComponentInChildren<TMP_Text>(true);

            // Cùng một nút: chế độ Trader thì Mua, còn lại thì Chế tạo.
            craftButtons[i].onClick.AddListener(() =>
            {
                if (!bound)
                    return;

                if (traderMode)
                    bound.RequestBuy(index);
                else
                    bound.RequestCraft(index);
            });
        }

        if (!titleText && panel)
        {
            foreach (TMP_Text text in panel.GetComponentsInChildren<TMP_Text>(true))
            {
                if (text && string.Equals(text.text, "CRAFTING", System.StringComparison.OrdinalIgnoreCase))
                {
                    titleText = text;
                    break;
                }
            }
        }

        SetPanel(0f);

        if (buildBar)
            buildBar.alpha = 0f;

        if (toastText)
            toastText.alpha = 0f;
    }

    private void OnDisable()
    {
        Bind(null);
        SetOpen(false);
    }

    private void Bind(ZimboOnlinePlayerBuilder builder)
    {
        if (bound == builder)
            return;

        if (bound)
            bound.Feedback -= OnFeedback;

        bound = builder;

        if (bound)
            bound.Feedback += OnFeedback;
    }

    private void Update()
    {
        Bind(ZimboOnlinePlayerBuilder.Local);
        float dt = Time.unscaledDeltaTime;

        if (!bound)
        {
            SetOpen(false);
            SetPanel(0f);
            return;
        }

        if (ZimboInputBindings.WasPressedThisFrame(ZimboInputAction.Crafting) &&
            (open || !ZimboInputBindings.GameplayInputBlocked))
        {
            // Đang mở Trader mà bấm C: chuyển sang bảng Chế tạo thay vì đóng.
            if (open && traderMode)
                traderMode = false;
            else
            {
                traderMode = false;
                SetOpen(!open);
            }

            refreshTimer = 0f;
        }

        ZimboOnlinePlayerHealth health = bound.GetComponent<ZimboOnlinePlayerHealth>();

        if (open && health && health.IsDead)
            SetOpen(false);

        // Đóng bảng Trader: đi xa máy, hoặc bấm lại F
        // (khi bảng mở, gameplay bị khóa nên ZimboOnlineItemPickup không nhận F).
        if (open && traderMode &&
            (!ZimboTraderMachine.FindNearest(bound.transform.position, traderCloseDistance) ||
             (Time.frameCount != traderOpenedFrame &&
              ZimboInputBindings.WasPressedThisFrame(ZimboInputAction.Interact))))
        {
            SetOpen(false);
        }

        if (titleText)
            titleText.text = traderMode ? "TRADER" : "CRAFTING";

        alpha = Mathf.MoveTowards(alpha, open ? 1f : 0f, dt * 8f);
        SetPanel(alpha);

        if (open)
        {
            refreshTimer -= dt;

            if (refreshTimer <= 0f)
            {
                refreshTimer = 0.25f;
                Refresh();
            }
        }

        UpdateBuildBar(dt);

        if (toastText)
        {
            toastTimer = Mathf.Max(0f, toastTimer - dt);
            toastText.alpha = Mathf.Clamp01(toastTimer * 3f);
        }
    }

    private void Refresh()
    {
        if (traderMode)
        {
            RefreshTrader();
            return;
        }

        ZimboRecipeBook book = ZimboRecipeBook.Load();
        ZimboOnlineInventory inventory = bound.GetComponent<ZimboOnlineInventory>();
        int count = book ? Mathf.Min(book.Recipes.Count, MaxRows) : 0;

        for (int i = 0; i < MaxRows; i++)
        {
            if (!rows[i])
                continue;

            bool active = i < count;
            rows[i].gameObject.SetActive(active);

            if (!active)
                continue;

            ZimboRecipeBook.Recipe recipe = book.Recipes[i];

            if (!recipe.result)
            {
                rows[i].gameObject.SetActive(false);
                continue;
            }

            if (icons[i])
            {
                icons[i].sprite = recipe.result.Icon;
                icons[i].enabled = recipe.result.Icon;
            }

            if (names[i])
                names[i].text = recipe.result.DisplayName + (recipe.resultAmount > 1 ? " <size=75%>x" + recipe.resultAmount + "</size>" : string.Empty);

            StringBuilder builder = new StringBuilder();

            foreach (ZimboRecipeBook.Ingredient ingredient in recipe.ingredients)
            {
                if (ingredient == null || !ingredient.item)
                    continue;

                int have = inventory ? inventory.CountItem(ingredient.item.ItemId) : 0;
                Color color = have >= ingredient.amount ? enoughColor : missingColor;

                if (builder.Length > 0)
                    builder.Append("   ");

                builder.Append("<color=#").Append(ColorUtility.ToHtmlStringRGB(color)).Append('>')
                    .Append(ingredient.item.DisplayName).Append(' ')
                    .Append(have).Append('/').Append(ingredient.amount).Append("</color>");
            }

            if (costs[i])
                costs[i].text = builder.ToString();

            if (craftButtons[i])
                craftButtons[i].interactable = bound.CanCraft(recipe);

            if (buttonLabels[i])
                buttonLabels[i].text = "Craft";
        }
    }

    /// <summary>
    /// Bảng Trader: dùng lại các hàng của bảng Chế tạo.
    /// Màu/nút chỉ để hiển thị, Server mới quyết định mua được hay không.
    /// </summary>
    private void RefreshTrader()
    {
        ZimboTraderCatalog catalog = ZimboTraderCatalog.Load();
        ZimboOnlinePlayerSurvival survival = bound.GetComponent<ZimboOnlinePlayerSurvival>();
        int money = survival ? survival.Money : 0;
        int count = catalog ? Mathf.Min(catalog.Offers.Count, MaxRows) : 0;

        for (int i = 0; i < MaxRows; i++)
        {
            if (!rows[i])
                continue;

            ZimboTraderCatalog.Offer offer = i < count ? catalog.Offers[i] : null;
            bool active = offer != null && offer.item;
            rows[i].gameObject.SetActive(active);

            if (!active)
                continue;

            if (icons[i])
            {
                icons[i].sprite = offer.item.Icon;
                icons[i].enabled = offer.item.Icon;
            }

            if (names[i])
                names[i].text = offer.item.DisplayName + (offer.amount > 1 ? " <size=75%>x" + offer.amount + "</size>" : string.Empty);

            bool affordable = money >= offer.price;
            Color color = affordable ? enoughColor : missingColor;

            if (costs[i])
                costs[i].text = "<color=#" + ColorUtility.ToHtmlStringRGB(color) + ">$" + offer.price +
                                "</color>   <size=80%>(you have $" + money + ")</size>";

            if (craftButtons[i])
                craftButtons[i].interactable = affordable;

            if (buttonLabels[i])
                buttonLabels[i].text = "Buy";
        }
    }

    private void UpdateBuildBar(float dt)
    {
        if (!buildBar)
            return;

        bool active = bound.BuildMode;
        buildBar.alpha = Mathf.MoveTowards(buildBar.alpha, active ? 1f : 0f, dt * 8f);

        if (!active || !buildText)
            return;

        ZimboOnlineStructureStore store = ZimboOnlineStructureStore.Instance;
        ZimboBuildCatalog.Piece piece = store ? store.GetPiece(bound.SelectedPiece) : null;
        string name = piece != null ? piece.displayName : "-";
        int count = bound.CountFor(bound.SelectedPiece);
        string rotate = ZimboInputBindings.GetKeyLabel(ZimboInputBindings.GetKey(ZimboInputAction.Reload, 0));
        string exit = ZimboInputBindings.GetKeyLabel(ZimboInputBindings.GetKey(ZimboInputAction.BuildMode, 0));

        buildText.text =
            "<color=#E3F57A>BUILD</color>   " + name + "  <color=#" + (count > 0 ? "8CFF8C" : "FF7066") + ">x" + count + "</color>" +
            "\n<size=70%>[LMB] Place   [Scroll] Change   [" + rotate + "] Rotate   [RMB] Remove   [" + exit + "] Exit</size>";
    }

    private void OnFeedback(bool success, string message)
    {
        ZimboSfx.PlayUi(success
            ? (traderMode ? ZimboSfx.Kind.Coin : ZimboSfx.Kind.Craft)
            : ZimboSfx.Kind.Error);

        if (!toastText)
            return;

        toastText.text = message;
        toastText.color = success ? new Color(1f, 0.88f, 0.45f) : missingColor;
        toastTimer = 1.6f;
        refreshTimer = 0f;
    }

    private void SetOpen(bool value)
    {
        if (open == value)
            return;

        open = value;

        if (!open)
            traderMode = false;

        if (open && !blockPushed)
        {
            ZimboInputBindings.PushGameplayBlock();
            blockPushed = true;
        }
        else if (!open && blockPushed)
        {
            ZimboInputBindings.PopGameplayBlock();
            blockPushed = false;
        }
    }

    private void SetPanel(float value)
    {
        if (!panel)
            return;

        panel.alpha = value;
        panel.interactable = value > 0.5f;
        panel.blocksRaycasts = value > 0.5f;
        panel.transform.localScale = Vector3.one * Mathf.Lerp(0.94f, 1f, value);
    }

    // ==================================================
    // DỰNG GIAO DIỆN (Editor)
    // ==================================================

    public static ZimboCraftingHUD Build(ZimboMenuUIBuilder ui, RectTransform canvas)
    {
        ZimboGameMenuStyle style = ui.Style;

        GameObject layer = new GameObject("CraftingHUD", typeof(RectTransform), typeof(Canvas), typeof(GraphicRaycaster));
        layer.transform.SetParent(canvas, false);
        RectTransform layerRect = (RectTransform)layer.transform;
        ZimboMenuUIBuilder.Stretch(layerRect);

        Canvas layerCanvas = layer.GetComponent<Canvas>();
        layerCanvas.overrideSorting = true;
        layerCanvas.sortingOrder = 36;

        ZimboCraftingHUD hud = layer.AddComponent<ZimboCraftingHUD>();
        ZimboHudSkin skin = ZimboHudSkin.Load();

        // ---- Bảng chế tạo ----
        GameObject panelGo = new GameObject("CraftPanel", typeof(RectTransform), typeof(CanvasGroup), typeof(Image));
        panelGo.transform.SetParent(layerRect, false);
        RectTransform panelRect = (RectTransform)panelGo.transform;
        panelRect.anchorMin = panelRect.anchorMax = new Vector2(0.5f, 0.5f);
        panelRect.sizeDelta = new Vector2(980f, 860f);
        Image panelImage = panelGo.GetComponent<Image>();
        panelImage.color = new Color(0.06f, 0.05f, 0.06f, 0.95f);
        ui.ApplySliced(panelImage, style.panelSprite);

        if (skin && skin.panel)
        {
            panelImage.color = Color.white;
            ZimboHudSkin.Apply(panelImage, skin.panel, skin.panelScale);
        }
        hud.panel = panelGo.GetComponent<CanvasGroup>();

        TMP_Text title = Label(ui, panelRect, "CRAFTING", style.headerFontSize, style.titleColor, TextAlignmentOptions.Center);
        title.font = ui.TitleFont;
        RectTransform titleRect = title.rectTransform;
        titleRect.anchorMin = new Vector2(0f, 1f);
        titleRect.anchorMax = new Vector2(1f, 1f);
        titleRect.pivot = new Vector2(0.5f, 1f);
        titleRect.sizeDelta = new Vector2(0f, 90f);
        titleRect.anchoredPosition = new Vector2(0f, -16f);

        float rowHeight = 60f;

        for (int i = 0; i < MaxRows; i++)
        {
            GameObject row = new GameObject("Recipe_" + i, typeof(RectTransform), typeof(Image));
            row.transform.SetParent(panelRect, false);
            RectTransform rowRect = (RectTransform)row.transform;
            rowRect.anchorMin = new Vector2(0f, 1f);
            rowRect.anchorMax = new Vector2(1f, 1f);
            rowRect.pivot = new Vector2(0.5f, 1f);
            rowRect.sizeDelta = new Vector2(-48f, rowHeight - 6f);
            rowRect.anchoredPosition = new Vector2(0f, -112f - i * rowHeight);
            Image rowImage = row.GetComponent<Image>();
            rowImage.color = i % 2 == 0 ? new Color(1f, 1f, 1f, 0.05f) : new Color(1f, 1f, 1f, 0.02f);
            rowImage.raycastTarget = false;

            GameObject iconGo = new GameObject("Icon", typeof(RectTransform), typeof(Image));
            iconGo.transform.SetParent(rowRect, false);
            RectTransform iconRect = (RectTransform)iconGo.transform;
            iconRect.anchorMin = iconRect.anchorMax = new Vector2(0f, 0.5f);
            iconRect.pivot = new Vector2(0f, 0.5f);
            iconRect.sizeDelta = new Vector2(46f, 46f);
            iconRect.anchoredPosition = new Vector2(8f, 0f);
            Image icon = iconGo.GetComponent<Image>();
            icon.preserveAspect = true;
            icon.raycastTarget = false;

            // Khung ô công thức của pack phía sau icon.
            if (skin && skin.craftCell)
            {
                GameObject cellGo = new GameObject("Cell", typeof(RectTransform), typeof(Image));
                cellGo.transform.SetParent(rowRect, false);
                cellGo.transform.SetSiblingIndex(iconGo.transform.GetSiblingIndex());
                RectTransform cellRect = (RectTransform)cellGo.transform;
                cellRect.anchorMin = cellRect.anchorMax = new Vector2(0f, 0.5f);
                cellRect.pivot = new Vector2(0f, 0.5f);
                cellRect.sizeDelta = new Vector2(54f, 54f);
                cellRect.anchoredPosition = new Vector2(4f, 0f);
                Image cell = cellGo.GetComponent<Image>();
                cell.raycastTarget = false;
                ZimboHudSkin.Apply(cell, skin.craftCell, 2.5f);
                iconRect.sizeDelta = new Vector2(38f, 38f);
            }

            TMP_Text name = Label(ui, rowRect, "Item", style.smallFontSize * 0.85f, style.textColor, TextAlignmentOptions.Left);
            RectTransform nameRect = name.rectTransform;
            nameRect.anchorMin = new Vector2(0f, 0.5f);
            nameRect.anchorMax = new Vector2(0f, 1f);
            nameRect.pivot = new Vector2(0f, 0.5f);
            nameRect.sizeDelta = new Vector2(560f, 0f);
            nameRect.anchoredPosition = new Vector2(66f, 0f);

            TMP_Text cost = Label(ui, rowRect, "-", style.smallFontSize * 0.6f, style.mutedTextColor, TextAlignmentOptions.Left);
            RectTransform costRect = cost.rectTransform;
            costRect.anchorMin = new Vector2(0f, 0f);
            costRect.anchorMax = new Vector2(0f, 0.5f);
            costRect.pivot = new Vector2(0f, 0.5f);
            costRect.sizeDelta = new Vector2(700f, 0f);
            costRect.anchoredPosition = new Vector2(66f, 0f);

            Button button = ui.CreateButton(rowRect, "Craft", 170f, rowHeight - 14f);
            ApplyButtonSkin(skin, button);
            RectTransform buttonRect = (RectTransform)button.transform;
            buttonRect.anchorMin = buttonRect.anchorMax = new Vector2(1f, 0.5f);
            buttonRect.pivot = new Vector2(1f, 0.5f);
            buttonRect.anchoredPosition = new Vector2(-8f, 0f);

            hud.rows[i] = rowRect;
            hud.icons[i] = icon;
            hud.names[i] = name;
            hud.costs[i] = cost;
            hud.craftButtons[i] = button;
        }

        hud.panel.alpha = 0f;
        hud.panel.blocksRaycasts = false;
        hud.panel.interactable = false;

        // ---- Thanh chế độ Xây ----
        GameObject barGo = new GameObject("BuildBar", typeof(RectTransform), typeof(CanvasGroup), typeof(Image));
        barGo.transform.SetParent(layerRect, false);
        RectTransform barRect = (RectTransform)barGo.transform;
        barRect.anchorMin = barRect.anchorMax = new Vector2(0.5f, 0f);
        barRect.pivot = new Vector2(0.5f, 0f);
        barRect.sizeDelta = new Vector2(820f, 100f);
        barRect.anchoredPosition = new Vector2(0f, 190f);
        Image barImage = barGo.GetComponent<Image>();
        barImage.color = new Color(0.05f, 0.04f, 0.05f, 0.85f);
        barImage.raycastTarget = false;
        ui.ApplySliced(barImage, style.panelSprite);

        if (skin && skin.panel)
        {
            barImage.color = new Color(1f, 1f, 1f, 0.94f);
            ZimboHudSkin.Apply(barImage, skin.panel, skin.panelScale);
        }
        hud.buildBar = barGo.GetComponent<CanvasGroup>();
        hud.buildBar.blocksRaycasts = false;
        hud.buildBar.alpha = 0f;

        hud.buildText = Label(ui, barRect, "BUILD", style.smallFontSize, Color.white, TextAlignmentOptions.Center);
        ZimboMenuUIBuilder.Stretch(hud.buildText.rectTransform);

        // ---- Thông báo ----
        hud.toastText = Label(ui, layerRect, string.Empty, style.bodyFontSize * 0.75f, Color.white, TextAlignmentOptions.Center);
        RectTransform toastRect = hud.toastText.rectTransform;
        toastRect.anchorMin = toastRect.anchorMax = new Vector2(0.5f, 0f);
        toastRect.sizeDelta = new Vector2(900f, 50f);
        toastRect.anchoredPosition = new Vector2(0f, 340f);

        return hud;
    }

    // Nút Craft dùng nút trống của pack (Blank), chữ tối cho dễ đọc trên nền sáng.
    private static void ApplyButtonSkin(ZimboHudSkin skin, Button button)
    {
        if (!skin || !skin.button || !button)
            return;

        Image image = button.targetGraphic as Image;

        if (!image)
            return;

        image.color = Color.white;
        ZimboHudSkin.Apply(image, skin.button, 3f);
        button.transition = Selectable.Transition.SpriteSwap;

        SpriteState state = button.spriteState;
        state.highlightedSprite = skin.button;
        state.selectedSprite = skin.button;
        state.pressedSprite = skin.buttonPressed ? skin.buttonPressed : skin.button;
        state.disabledSprite = skin.buttonPressed ? skin.buttonPressed : skin.button;
        button.spriteState = state;

        ZimboMenuButtonFX fx = button.GetComponent<ZimboMenuButtonFX>();
        TMP_Text label = button.GetComponentInChildren<TMP_Text>(true);

        if (fx && label)
            fx.Setup(label, new Color(0.17f, 0.11f, 0.2f), new Color(0.55f, 0.12f, 0.1f), new Color(0.35f, 0.32f, 0.36f, 0.7f));
    }

    private static TMP_Text Label(ZimboMenuUIBuilder ui, RectTransform parent, string text, float size, Color color, TextAlignmentOptions alignment)
    {
        GameObject go = new GameObject("Text", typeof(RectTransform), typeof(TextMeshProUGUI));
        go.transform.SetParent(parent, false);
        TextMeshProUGUI tmp = go.GetComponent<TextMeshProUGUI>();
        tmp.font = ui.BodyFont;
        tmp.text = text;
        tmp.fontSize = size;
        tmp.color = color;
        tmp.alignment = alignment;
        tmp.raycastTarget = false;
        tmp.richText = true;
        tmp.textWrappingMode = TextWrappingModes.NoWrap;
        return tmp;
    }
}
