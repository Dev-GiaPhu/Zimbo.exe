using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

/// <summary>
/// Bảng mua hàng của máy bán hàng tự động.
///
/// - [E] cạnh máy để mở; [E]/[Esc] hoặc đi xa để đóng.
/// - Mỗi dòng: icon, tên, số lượng còn, giá, nút Buy (khóa khi hết hàng / thiếu tiền).
/// - Máy hết hàng: hiện nút Dismantle để tháo lấy vật liệu.
///
/// Đặt sẵn trong Canvas của Scene (Tools/Zimbo/HUD) để chỉnh trực tiếp.
/// </summary>
[DisallowMultipleComponent]
public sealed class ZimboVendingMachineUI : MonoBehaviour
{
    public const int MaxSlots = 7;

    public static ZimboVendingMachineUI Instance { get; private set; }

    [Header("1. Liên kết (tự tạo khi dựng)")]
    [SerializeField] private CanvasGroup panel;
    [SerializeField] private TMP_Text titleText;
    [SerializeField] private TMP_Text moneyText;
    [SerializeField] private TMP_Text statusText;
    [SerializeField] private GameObject[] rows = new GameObject[MaxSlots];
    [SerializeField] private Image[] rowIcons = new Image[MaxSlots];
    [SerializeField] private TMP_Text[] rowNames = new TMP_Text[MaxSlots];
    [SerializeField] private TMP_Text[] rowStocks = new TMP_Text[MaxSlots];
    [SerializeField] private TMP_Text[] rowPrices = new TMP_Text[MaxSlots];
    [SerializeField] private Button[] rowButtons = new Button[MaxSlots];
    [SerializeField] private Button dismantleButton;
    [SerializeField] private Button closeButton;

    [Tooltip("Phiên bản bố cục đã áp dụng (tự nâng cấp bảng cũ, không đụng chỉnh sửa tay sau đó).")]
    [SerializeField, HideInInspector] private int layoutVersion;

    [Header("2. Màu")]
    [SerializeField] private Color affordColor = new Color(1f, 0.85f, 0.35f);
    [SerializeField] private Color expensiveColor = new Color(1f, 0.45f, 0.4f);
    [SerializeField] private Color soldOutColor = new Color(0.5f, 0.5f, 0.55f);
    [SerializeField] private Color successColor = new Color(0.55f, 1f, 0.55f);
    [SerializeField] private Color failColor = new Color(1f, 0.45f, 0.4f);

    private ZimboVendingMachine machine;
    private bool open;
    private bool blockPushed;
    private float alpha;
    private float statusTimer;
    private float refreshTimer;
    private int openedFrame = -1;
    private int closedFrame = -1;

    public bool IsOpen => open;

    public static bool BlocksPause => Instance && (Instance.open || Instance.closedFrame == Time.frameCount);

    private void Awake()
    {
        if (GetComponentInParent<ZimboPauseMenu>(true))
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;

        for (int i = 0; i < rowButtons.Length; i++)
        {
            int index = i;

            if (rowButtons[i])
            {
                rowButtons[i].onClick.AddListener(() => Buy(index));
                ZimboUIFit.FitButton(rowButtons[i], 144f, 56f, 10f);
            }
        }

        if (dismantleButton)
        {
            dismantleButton.onClick.AddListener(Dismantle);
            ZimboUIFit.FitButton(dismantleButton, 300f, 64f, 16f);
        }

        if (closeButton)
        {
            closeButton.onClick.AddListener(Close);
            ZimboUIFit.FitButton(closeButton, 200f, 64f, 16f);
        }

        UpgradeLayout();
        ZimboOnlineVendingStore.ResultReceived += OnResult;
        SetPanel(0f);
    }

    private void OnDestroy()
    {
        ZimboOnlineVendingStore.ResultReceived -= OnResult;

        if (blockPushed)
        {
            ZimboInputBindings.PopGameplayBlock();
            blockPushed = false;
        }

        if (Instance == this)
            Instance = null;
    }

    private void OnDisable()
    {
        Close();
    }

    // ==================================================
    // MỞ / ĐÓNG
    // ==================================================

    public void Open(ZimboVendingMachine target)
    {
        if (!target)
            return;

        machine = target;
        open = true;
        ZimboPanelGroup.Opened(this, Close);
        openedFrame = Time.frameCount;
        refreshTimer = 0f;
        statusTimer = 0f;

        RefreshKeyHint();

        if (statusText)
            statusText.text = string.Empty;

        if (!blockPushed)
        {
            ZimboInputBindings.PushGameplayBlock();
            blockPushed = true;
        }

        ZimboSfx.PlayUi(ZimboSfx.Kind.Open);
    }

    public void Close()
    {
        if (!open)
            return;

        open = false;
        machine = null;
        ZimboPanelGroup.Closed(this);
        closedFrame = Time.frameCount;

        if (blockPushed)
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
        panel.blocksRaycasts = value > 0.5f;
        panel.interactable = value > 0.5f;
        panel.transform.localScale = Vector3.one * Mathf.Lerp(0.94f, 1f, value);
    }

    // ==================================================
    // CẬP NHẬT
    // ==================================================

    private void Update()
    {
        ZimboOnlinePlayerProgression local = ZimboOnlinePlayerProgression.Local;
        float dt = Time.unscaledDeltaTime;

        if (open)
        {
            ZimboOnlinePlayerHealth health = local ? local.GetComponent<ZimboOnlinePlayerHealth>() : null;
            bool gone = !machine || !local || (health && health.IsDead);

            if (!gone)
            {
                Vector3 delta = machine.transform.position - local.transform.position;
                delta.y = 0f;
                gone = delta.magnitude > ZimboVendingMachine.UseRadius + 1.5f;
            }

            Keyboard keyboard = Keyboard.current;

            if (gone ||
                (Time.frameCount != openedFrame &&
                 ((keyboard != null && keyboard.escapeKey.wasPressedThisFrame) ||
                  ZimboInputBindings.WasPressedThisFrame(ZimboInputAction.Interact))))
            {
                Close();
            }
        }

        alpha = Mathf.MoveTowards(alpha, open ? 1f : 0f, dt * 8f);
        SetPanel(alpha);

        if (statusTimer > 0f)
        {
            statusTimer -= dt;

            if (statusTimer <= 0f && statusText)
                statusText.text = string.Empty;
        }

        if (!open)
            return;

        refreshTimer -= dt;

        if (refreshTimer <= 0f)
        {
            refreshTimer = 0.15f;
            Refresh(local);
        }
    }

    private void Refresh(ZimboOnlinePlayerProgression local)
    {
        ZimboOnlinePlayerSurvival survival = local ? local.GetComponent<ZimboOnlinePlayerSurvival>() : null;
        ZimboOnlineInventory inventory = local ? local.GetComponent<ZimboOnlineInventory>() : null;
        ZimboHudSkin skin = ZimboHudSkin.Load();
        int money = survival ? survival.Money : 0;

        if (moneyText)
            moneyText.text = "Coins: <color=#FFD95A>" + money.ToString("N0") + "</color>";

        ZimboVendingSlot[] slots = machine ? machine.Slots : new ZimboVendingSlot[0];

        for (int i = 0; i < rows.Length; i++)
        {
            bool used = i < slots.Length;

            if (rows[i])
                rows[i].SetActive(used);

            if (!used)
                continue;

            ZimboVendingSlot slot = slots[i];
            string name;
            Sprite icon = null;

            if (slot.IsCard)
            {
                int index = local ? local.CardIndexOf(slot.CardId) : -1;
                ZimboUpgradeCard card = index >= 0 ? local.Cards[index] : null;
                name = card != null ? "Upgrade: " + card.title + "  <size=70%><color=#B8C4D6>" + card.FormatDescription() + "</color></size>" : "Upgrade";
                icon = card != null && skin ? skin.CardIcon(card.stat) : null;
            }
            else if (inventory && inventory.Database && inventory.Database.TryGetItem(slot.itemId, out ZimboItemDefinition definition) && definition)
            {
                name = definition.DisplayName + (slot.amount > 1 ? " x" + slot.amount : string.Empty);
                icon = definition.Icon;
            }
            else
            {
                name = slot.itemId;
            }

            bool soldOut = slot.stock <= 0;
            bool afford = money >= slot.price;

            if (rowIcons[i])
            {
                rowIcons[i].sprite = icon;
                rowIcons[i].enabled = icon;
                rowIcons[i].color = soldOut ? new Color(1f, 1f, 1f, 0.35f) : Color.white;
            }

            if (rowNames[i])
            {
                rowNames[i].text = name;
                rowNames[i].alpha = soldOut ? 0.45f : 1f;
            }

            if (rowStocks[i])
                rowStocks[i].text = soldOut ? "<color=#" + ColorUtility.ToHtmlStringRGB(soldOutColor) + ">SOLD OUT</color>" : "x" + slot.stock + " left";

            if (rowPrices[i])
            {
                rowPrices[i].text = slot.price.ToString("N0");
                rowPrices[i].color = soldOut ? soldOutColor : afford ? affordColor : expensiveColor;
            }

            if (rowButtons[i])
                rowButtons[i].interactable = !soldOut && afford;
        }

        bool empty = machine && machine.IsEmpty;

        if (dismantleButton)
            dismantleButton.gameObject.SetActive(empty);

        if (titleText)
            titleText.text = empty ? "VENDING MACHINE <size=60%><color=#9AA3AD>(empty)</color></size>" : "VENDING MACHINE";
    }

    // ==================================================
    // HÀNH ĐỘNG
    // ==================================================

    private void Buy(int index)
    {
        if (!open || !machine)
            return;

        ZimboOnlineVendingStore.RequestBuy(machine, index);
        ZimboSfx.PlayUi(ZimboSfx.Kind.Click);
    }

    private void Dismantle()
    {
        if (!open || !machine || !machine.IsEmpty)
            return;

        ZimboOnlineVendingStore.RequestDismantle(machine);
    }

    private void OnResult(bool success, string message)
    {
        if (statusText)
        {
            statusText.text = message;
            statusText.color = success ? successColor : failColor;
        }

        statusTimer = 2.5f;
        ZimboSfx.PlayUi(success ? ZimboSfx.Kind.Purchase : ZimboSfx.Kind.Error);
        refreshTimer = 0f;
    }

    private const int LayoutVersion = 2;

    /// <summary>
    /// Bố cục dòng hàng v2: giá không bị cắt, nút Buy đúng skin và chữ căn giữa,
    /// số lượng còn lại dễ đọc. Chỉ chạy một lần cho bảng dựng bằng bản cũ.
    /// Trả về true nếu có thay đổi (công cụ Editor đánh dấu Scene cần lưu).
    /// </summary>
    /// <summary>Dòng gợi ý đóng bảng luôn hiện đúng phím tương tác đang gán.</summary>
    private void RefreshKeyHint()
    {
        string key = ZimboInputBindings.GetKeyLabel(
            ZimboInputBindings.GetKey(ZimboInputAction.Interact, 0));

        foreach (TMP_Text label in GetComponentsInChildren<TMP_Text>(true))
        {
            int index = label.text.IndexOf("/ [Esc] close", System.StringComparison.Ordinal);

            if (index > 0)
                label.text = "[" + key + "] " + label.text.Substring(index);
        }
    }

    public bool UpgradeLayout()
    {
        if (layoutVersion >= LayoutVersion)
            return false;

        ZimboHudSkin skin = ZimboHudSkin.Load();

        for (int i = 0; i < rows.Length; i++)
        {
            if (!rows[i])
                continue;

            if (rowIcons[i])
                PlaceLeft(rowIcons[i].rectTransform, 16f, 52f, 52f);

            if (rowNames[i])
            {
                PlaceLeft(rowNames[i].rectTransform, 84f, 400f, 60f);
                rowNames[i].overflowMode = TextOverflowModes.Ellipsis;
            }

            if (rowStocks[i])
            {
                PlaceLeft(rowStocks[i].rectTransform, 494f, 120f, 60f);
                rowStocks[i].color = new Color(0.86f, 0.89f, 0.93f);
                rowStocks[i].fontStyle = FontStyles.Bold;
                rowStocks[i].outlineWidth = 0.2f;
                rowStocks[i].outlineColor = new Color32(0, 0, 0, 200);
            }

            if (rowPrices[i])
            {
                PlaceLeft(rowPrices[i].rectTransform, 624f, 190f, 60f);
                rowPrices[i].enableAutoSizing = true;
                rowPrices[i].fontSizeMax = rowPrices[i].fontSize;
                rowPrices[i].fontSizeMin = rowPrices[i].fontSize * 0.6f;
                rowPrices[i].overflowMode = TextOverflowModes.Overflow;
            }

            if (rowButtons[i])
            {
                PlaceLeft((RectTransform)rowButtons[i].transform, 824f, 144f, 56f);
                ApplyButtonSkin(skin, rowButtons[i]);
                ZimboUIFit.FitButton(rowButtons[i], 144f, 56f, 10f);
            }
        }

        ApplyButtonSkin(skin, dismantleButton);
        ApplyButtonSkin(skin, closeButton);
        layoutVersion = LayoutVersion;
        return true;
    }

    private static void PlaceLeft(RectTransform rect, float left, float width, float height)
    {
        rect.anchorMin = rect.anchorMax = new Vector2(0f, 0.5f);
        rect.pivot = new Vector2(0f, 0.5f);
        rect.sizeDelta = new Vector2(width, height);
        rect.anchoredPosition = new Vector2(left, 0f);
    }

    // ==================================================
    // DỰNG GIAO DIỆN (Editor)
    // ==================================================

    public static ZimboVendingMachineUI Build(ZimboMenuUIBuilder ui, RectTransform canvas)
    {
        ZimboGameMenuStyle style = ui.Style;
        ZimboHudSkin skin = ZimboHudSkin.Load();

        GameObject layer = new GameObject("VendingMachineUI", typeof(RectTransform), typeof(Canvas), typeof(GraphicRaycaster));
        layer.transform.SetParent(canvas, false);
        RectTransform layerRect = (RectTransform)layer.transform;
        ZimboMenuUIBuilder.Stretch(layerRect);

        Canvas layerCanvas = layer.GetComponent<Canvas>();
        layerCanvas.overrideSorting = true;
        layerCanvas.sortingOrder = 38;

        ZimboVendingMachineUI view = layer.AddComponent<ZimboVendingMachineUI>();

        RectTransform panelRect = NewRect("Panel", layerRect, new Vector2(0.5f, 0.5f), new Vector2(1100f, 820f), Vector2.zero);
        Image panelImage = panelRect.gameObject.AddComponent<Image>();
        panelImage.color = new Color(0.06f, 0.05f, 0.06f, 0.96f);
        ui.ApplySliced(panelImage, style.panelSprite);

        if (skin && skin.panel)
        {
            panelImage.color = Color.white;
            ZimboHudSkin.Apply(panelImage, skin.panel, skin.panelScale);
        }

        view.panel = panelRect.gameObject.AddComponent<CanvasGroup>();

        view.titleText = Label(ui, panelRect, "VENDING MACHINE", style.headerFontSize, style.titleColor, TextAlignmentOptions.Center);
        view.titleText.font = ui.TitleFont;
        Place(view.titleText.rectTransform, new Vector2(0.5f, 1f), new Vector2(1000f, 80f), new Vector2(0f, -56f));

        view.moneyText = Label(ui, panelRect, "Coins: 0", style.smallFontSize * 0.7f, Color.white, TextAlignmentOptions.Right);
        Place(view.moneyText.rectTransform, new Vector2(0.5f, 1f), new Vector2(960f, 44f), new Vector2(0f, -116f));

        for (int i = 0; i < MaxSlots; i++)
        {
            float y = 230f - i * 76f;
            RectTransform row = NewRect("Row" + i, panelRect, new Vector2(0.5f, 0.5f), new Vector2(980f, 68f), new Vector2(0f, y));
            Image back = row.gameObject.AddComponent<Image>();
            back.color = new Color(1f, 1f, 1f, i % 2 == 0 ? 0.06f : 0.03f);
            back.raycastTarget = false;
            view.rows[i] = row.gameObject;

            RectTransform iconRect = NewRect("Icon", row, new Vector2(0f, 0.5f), new Vector2(52f, 52f), Vector2.zero);
            view.rowIcons[i] = iconRect.gameObject.AddComponent<Image>();
            view.rowIcons[i].preserveAspect = true;
            view.rowIcons[i].raycastTarget = false;

            view.rowNames[i] = Label(ui, row, "Item", style.smallFontSize * 0.62f, Color.white, TextAlignmentOptions.Left);
            view.rowStocks[i] = Label(ui, row, "x1 left", style.smallFontSize * 0.5f, Color.white, TextAlignmentOptions.Center);
            view.rowPrices[i] = Label(ui, row, "0", style.smallFontSize * 0.62f, view.affordColor, TextAlignmentOptions.Right);
            view.rowButtons[i] = ui.CreateButton(row, "Buy", 144f, 56f);
        }

        view.statusText = Label(ui, panelRect, string.Empty, style.smallFontSize * 0.62f, view.successColor, TextAlignmentOptions.Center);
        Place(view.statusText.rectTransform, new Vector2(0.5f, 0f), new Vector2(980f, 44f), new Vector2(0f, 150f));

        view.dismantleButton = ui.CreateButton(panelRect, "Dismantle", 300f, 64f);
        ApplyButtonSkin(skin, view.dismantleButton);
        Place((RectTransform)view.dismantleButton.transform, new Vector2(0.5f, 0f), new Vector2(300f, 64f), new Vector2(-170f, 80f));

        view.closeButton = ui.CreateButton(panelRect, "Close", 200f, 64f);
        ApplyButtonSkin(skin, view.closeButton);
        Place((RectTransform)view.closeButton.transform, new Vector2(0.5f, 0f), new Vector2(200f, 64f), new Vector2(170f, 80f));

        TMP_Text hint = Label(ui, panelRect, "[E] / [Esc] close   -   Empty machines can be dismantled for parts", style.smallFontSize * 0.45f, style.mutedTextColor, TextAlignmentOptions.Center);
        Place(hint.rectTransform, new Vector2(0.5f, 0f), new Vector2(1000f, 32f), new Vector2(0f, 30f));

        view.UpgradeLayout();
        view.panel.alpha = 0f;
        view.panel.blocksRaycasts = false;
        view.panel.interactable = false;
        return view;
    }

    private static RectTransform NewRect(string name, RectTransform parent, Vector2 anchor, Vector2 size, Vector2 position)
    {
        GameObject go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        RectTransform rect = (RectTransform)go.transform;
        Place(rect, anchor, size, position);
        return rect;
    }

    private static void Place(RectTransform rect, Vector2 anchor, Vector2 size, Vector2 position)
    {
        rect.anchorMin = rect.anchorMax = anchor;
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.sizeDelta = size;
        rect.anchoredPosition = position;
    }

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
