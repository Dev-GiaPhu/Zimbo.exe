using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

/// <summary>
/// HUD tiến trình của Player cục bộ:
/// - Thanh XP + Level ở giữa phía trên, "+XP" nổi lên khi nhặt.
/// - "LEVEL UP!" nảy to khi lên cấp, nhắc phím chọn thẻ.
/// - Bảng chọn thẻ nâng cấp (phím mặc định U, chọn bằng chuột hoặc 1-5).
///   World Online KHÔNG dừng khi đang chọn thẻ.
/// Dựng sẵn trong prefab Menu trong World (ZimboPauseMenu.Build).
/// </summary>
[DisallowMultipleComponent]
public sealed class ZimboProgressionHUD : MonoBehaviour
{
    private const int MaxCardSlots = 5;

    [Header("1. Liên kết (tự tạo khi dựng prefab)")]

    [SerializeField] private CanvasGroup rootGroup;
    [SerializeField] private Image xpFill;
    [SerializeField] private TMP_Text levelText;
    [SerializeField] private TMP_Text xpText;
    [SerializeField] private TMP_Text xpGainText;
    [SerializeField] private RectTransform xpRoot;
    [SerializeField] private TMP_Text levelUpText;
    [SerializeField] private TMP_Text pendingText;
    [SerializeField] private CanvasGroup cardPanel;
    [SerializeField] private Button[] cardButtons = new Button[MaxCardSlots];
    [SerializeField] private Image[] cardStripes = new Image[MaxCardSlots];
    [SerializeField] private TMP_Text[] cardTitles = new TMP_Text[MaxCardSlots];
    [SerializeField] private TMP_Text[] cardDescriptions = new TMP_Text[MaxCardSlots];
    [SerializeField] private TMP_Text[] cardStacks = new TMP_Text[MaxCardSlots];
    [SerializeField] private Image[] cardIcons = new Image[MaxCardSlots];
    [SerializeField] private TMP_Text[] cardRarities = new TMP_Text[MaxCardSlots];
    [SerializeField] private Outline[] cardFrames = new Outline[MaxCardSlots];

    [Header("2. Hiệu ứng")]

    [Tooltip("Màu thanh XP.")]
    [SerializeField]
    private Color xpColor = new Color(0.35f, 1f, 0.75f, 1f);

    [Tooltip("Thời gian hiện chữ LEVEL UP (giây).")]
    [Min(0.2f)]
    [SerializeField]
    private float levelUpDuration = 2.2f;

    private ZimboOnlinePlayerProgression bound;
    private bool panelOpen;
    private bool blockPushed;
    private float levelUpTimer;
    private float gainTimer;
    private int gainAccumulated;
    private Vector2 xpGainBase;
    private float panelAlpha;
    private string lastOfferKey;
    private readonly List<int> offer = new List<int>();
    private readonly float[] flipStart = new float[MaxCardSlots];
    private readonly int[] cardRarity = new int[MaxCardSlots];

    // ==================================================
    // ĐỘ HIẾM THẺ (theo trọng số xuất hiện)
    // ==================================================

    private static readonly string[] RarityNames = { "COMMON", "UNCOMMON", "RARE" };

    private static readonly Color[] RarityColors =
    {
        new Color(0.78f, 0.78f, 0.82f, 0.9f),
        new Color(0.35f, 0.7f, 1f, 1f),
        new Color(1f, 0.78f, 0.25f, 1f)
    };

    /// <summary>0 = Common, 1 = Uncommon, 2 = Rare (trọng số thấp = hiếm).</summary>
    private static int RarityOf(ZimboUpgradeCard card)
    {
        return card.weight <= 6 ? 2 : card.weight <= 8 ? 1 : 0;
    }

    /// <summary>
    /// Thêm icon / nhãn độ hiếm / khung màu cho thẻ nếu còn thiếu.
    /// Chỉ THÊM con mới, không đổi vị trí phần người dùng đã chỉnh.
    /// Editor (Tools/Zimbo/HUD) gọi để phần thêm hiện trong Scene.
    /// </summary>
    public bool EnsureCardExtras()
    {
        bool changed = false;

        if (cardIcons == null || cardIcons.Length != MaxCardSlots)
        {
            System.Array.Resize(ref cardIcons, MaxCardSlots);
            changed = true;
        }

        if (cardRarities == null || cardRarities.Length != MaxCardSlots)
        {
            System.Array.Resize(ref cardRarities, MaxCardSlots);
            changed = true;
        }

        if (cardFrames == null || cardFrames.Length != MaxCardSlots)
        {
            System.Array.Resize(ref cardFrames, MaxCardSlots);
            changed = true;
        }

        ZimboHudSkin skin = ZimboHudSkin.Load();

        for (int i = 0; i < cardButtons.Length && i < MaxCardSlots; i++)
        {
            Button button = cardButtons[i];

            if (!button)
                continue;

            RectTransform rect = (RectTransform)button.transform;

            if (!cardFrames[i])
            {
                Image cardImage = button.GetComponent<Image>();
                Outline outline = cardImage.GetComponent<Outline>();

                if (!outline)
                    outline = cardImage.gameObject.AddComponent<Outline>();

                cardFrames[i] = outline;
                cardFrames[i].effectDistance = new Vector2(5f, -5f);
                cardFrames[i].useGraphicAlpha = false;
                cardFrames[i].effectColor = RarityColors[0];
                changed = true;
            }

            if (!cardIcons[i])
            {
                // Huy hiệu icon nhô lên mép trên thẻ.
                GameObject badgeGo = new GameObject("IconBadge", typeof(RectTransform), typeof(Image));
                badgeGo.transform.SetParent(rect, false);
                RectTransform badge = (RectTransform)badgeGo.transform;
                badge.anchorMin = badge.anchorMax = new Vector2(0.5f, 1f);
                badge.pivot = new Vector2(0.5f, 0.5f);
                badge.sizeDelta = new Vector2(104f, 104f);
                badge.anchoredPosition = new Vector2(0f, 6f);
                Image badgeImage = badgeGo.GetComponent<Image>();
                badgeImage.raycastTarget = false;

                if (skin && skin.craftCell)
                    ZimboHudSkin.Apply(badgeImage, skin.craftCell, 4f);
                else
                    badgeImage.color = new Color(0.1f, 0.09f, 0.1f, 0.95f);

                GameObject iconGo = new GameObject("Icon", typeof(RectTransform), typeof(Image));
                iconGo.transform.SetParent(badge, false);
                RectTransform iconRect = (RectTransform)iconGo.transform;
                iconRect.anchorMin = iconRect.anchorMax = new Vector2(0.5f, 0.5f);
                iconRect.sizeDelta = new Vector2(72f, 72f);
                Image icon = iconGo.GetComponent<Image>();
                icon.preserveAspect = true;
                icon.raycastTarget = false;
                cardIcons[i] = icon;
                changed = true;
            }

            if (!cardRarities[i])
            {
                GameObject go = new GameObject("Rarity", typeof(RectTransform), typeof(TextMeshProUGUI));
                go.transform.SetParent(rect, false);
                RectTransform r = (RectTransform)go.transform;
                r.anchorMin = new Vector2(0f, 0f);
                r.anchorMax = new Vector2(1f, 0f);
                r.pivot = new Vector2(0.5f, 0f);
                r.sizeDelta = new Vector2(0f, 34f);
                r.anchoredPosition = new Vector2(0f, 70f);
                TextMeshProUGUI tmp = go.GetComponent<TextMeshProUGUI>();
                TMP_Text reference = cardStacks[i] ? cardStacks[i] : cardTitles[i];

                if (reference)
                {
                    tmp.font = reference.font;
                    tmp.fontSize = reference.fontSize * 0.8f;
                }

                tmp.alignment = TextAlignmentOptions.Center;
                tmp.characterSpacing = 6f;
                tmp.raycastTarget = false;
                tmp.text = RarityNames[0];
                cardRarities[i] = tmp;
                changed = true;
            }
        }

        return changed;
    }

    private void Awake()
    {
        // HUD cũ còn sót trong prefab Menu: bỏ, chỉ dùng HUD đặt trong Scene (chỉnh được trong Editor).
        if (GetComponentInParent<ZimboPauseMenu>(true))
        {
            Destroy(gameObject);
            return;
        }

        for (int i = 0; i < cardButtons.Length; i++)
        {
            int slot = i;

            if (cardButtons[i])
                cardButtons[i].onClick.AddListener(() => Choose(slot));
        }

        if (levelUpText)
            levelUpText.alpha = 0f;

        if (xpGainText)
        {
            xpGainText.alpha = 0f;
            xpGainBase = xpGainText.rectTransform.anchoredPosition;
        }

        // Scene cũ chưa có icon/khung độ hiếm: tạo khi chạy (dùng Tools/Zimbo/HUD để thấy trong Editor).
        EnsureCardExtras();

        SetPanel(0f);
    }

    private void OnDisable()
    {
        Bind(null);
        SetOpen(false);
    }

    private void Bind(ZimboOnlinePlayerProgression progression)
    {
        if (bound == progression)
            return;

        if (bound)
        {
            bound.LeveledUp -= OnLeveledUp;
            bound.XpGained -= OnXpGained;
            bound.CardFound -= OnCardFound;
        }

        bound = progression;

        if (bound)
        {
            bound.LeveledUp += OnLeveledUp;
            bound.XpGained += OnXpGained;
            bound.CardFound += OnCardFound;
        }
    }

    private void Update()
    {
        Bind(ZimboOnlinePlayerProgression.Local);

        float dt = Time.unscaledDeltaTime;

        if (rootGroup)
            rootGroup.alpha = Mathf.MoveTowards(rootGroup.alpha, bound ? 1f : 0f, dt * 4f);

        if (!bound)
        {
            SetOpen(false);
            return;
        }

        UpdateXp(dt);
        UpdateLevelUp(dt);
        UpdatePanel(dt);
    }

    // Cache chuỗi HUD: chỉ gán text khi giá trị đổi.
    private int shownLevel = int.MinValue;
    private int shownXp = int.MinValue;
    private int shownXpToNext = int.MinValue;
    private int shownPending = int.MinValue;
    private int shownPendingKey = int.MinValue;

    private void UpdateXp(float dt)
    {
        if (xpFill)
        {
            float target = bound.Xp01;

            // Lên cấp: thanh chạy về 0 ngay rồi đầy dần.
            if (target < xpFill.fillAmount - 0.5f)
                xpFill.fillAmount = 0f;

            xpFill.fillAmount = Mathf.MoveTowards(xpFill.fillAmount, target, dt * 1.5f);
        }

        int level = bound.Level;

        if (levelText && level != shownLevel)
        {
            shownLevel = level;
            levelText.text = "LV " + level;
        }

        int xp = bound.Xp;
        int xpToNext = bound.XpToNext;

        if (xpText && (xp != shownXp || xpToNext != shownXpToNext))
        {
            shownXp = xp;
            shownXpToNext = xpToNext;
            xpText.text = xp + " / " + xpToNext;
        }

        gainTimer = Mathf.Max(0f, gainTimer - dt);

        if (gainTimer <= 0f)
            gainAccumulated = 0;

        if (xpGainText)
        {
            float t = gainTimer / 1.2f;
            xpGainText.alpha = Mathf.Clamp01(t * 2.5f);
            xpGainText.rectTransform.anchoredPosition = xpGainBase + new Vector2(0f, -40f - (1f - t) * 18f);
        }

        if (xpRoot)
        {
            float pop = Mathf.Clamp01((gainTimer - 1.0f) * 5f);
            xpRoot.localScale = Vector3.one * (1f + pop * 0.06f);
        }
    }

    private void OnXpGained(int amount)
    {
        gainAccumulated += amount;
        ZimboSfx.PlayUi(ZimboSfx.Kind.Xp);
        gainTimer = 1.2f;

        if (xpGainText)
            xpGainText.text = "+" + gainAccumulated + " XP";
    }

    private void OnLeveledUp(int level)
    {
        levelUpTimer = levelUpDuration;
        ZimboSfx.PlayUi(ZimboSfx.Kind.LevelUp);

        if (levelUpText)
            levelUpText.text = "LEVEL UP!  <size=60%>LV " + level + "</size>";
    }

    private void OnCardFound()
    {
        levelUpTimer = levelUpDuration;

        if (levelUpText)
            levelUpText.text = "RARE CARD FOUND!";
    }

    private void UpdateLevelUp(float dt)
    {
        levelUpTimer = Mathf.Max(0f, levelUpTimer - dt);

        if (levelUpText)
        {
            float elapsed = levelUpDuration - levelUpTimer;
            float pop = elapsed < 0.25f ? Mathf.Lerp(2.2f, 1f, elapsed / 0.25f) : 1f + Mathf.Sin(elapsed * 6f) * 0.03f;
            // Gán màu trước rồi mới đặt alpha (gán color sẽ ghi đè alpha).
            Color flash = Color.Lerp(Color.white, new Color(1f, 0.85f, 0.3f), 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 10f));
            flash.a = levelUpTimer > 0f ? Mathf.Clamp01(levelUpTimer * 2f) : 0f;
            levelUpText.color = flash;
            levelUpText.rectTransform.localScale = Vector3.one * pop;

            bool show = flash.a > 0.001f;

            if (levelUpText.gameObject.activeSelf != show)
                levelUpText.gameObject.SetActive(show);
        }

        if (pendingText)
        {
            int pending = bound.PendingCards;
            pendingText.gameObject.SetActive(pending > 0 && !panelOpen);

            if (pending > 0)
            {
                var keyCode = ZimboInputBindings.GetKey(ZimboInputAction.Upgrades, 0);

                if (pending != shownPending || (int)keyCode != shownPendingKey)
                {
                    shownPending = pending;
                    shownPendingKey = (int)keyCode;
                    string key = ZimboInputBindings.GetKeyLabel(keyCode);
                    pendingText.text = "[" + key + "]  Choose upgrade" + (pending > 1 ? "  x" + pending : string.Empty);
                }
                pendingText.alpha = 0.65f + 0.35f * Mathf.Sin(Time.unscaledTime * 5f);
            }
        }
    }

    private void UpdatePanel(float dt)
    {
        bool canOpen = bound.PendingCards > 0;

        if (!canOpen && panelOpen)
            SetOpen(false);

        bool togglePressed = ZimboInputBindings.WasPressedThisFrame(ZimboInputAction.Upgrades);

        if (togglePressed && (panelOpen || (canOpen && !ZimboInputBindings.GameplayInputBlocked)))
            SetOpen(!panelOpen);

        panelAlpha = Mathf.MoveTowards(panelAlpha, panelOpen ? 1f : 0f, dt * 7f);
        SetPanel(panelAlpha);

        if (!panelOpen)
            return;

        List<int> current = bound.GetOffer();
        string key = string.Join(",", current) + "|" + bound.PendingCards;

        if (key != lastOfferKey)
        {
            lastOfferKey = key;
            offer.Clear();
            offer.AddRange(current);
            FillCards();
        }

        Keyboard keyboard = Keyboard.current;

        if (keyboard != null)
        {
            for (int i = 0; i < offer.Count && i < 5; i++)
            {
                Key digit = Key.Digit1 + i;

                if (keyboard[digit].wasPressedThisFrame)
                    Choose(i);
            }
        }

        // Thẻ lật vào lần lượt, rồi nhấp nhô nhẹ; thẻ hiếm có khung sáng nhịp.
        float now = Time.unscaledTime;

        for (int i = 0; i < cardButtons.Length; i++)
        {
            if (!cardButtons[i] || !cardButtons[i].gameObject.activeSelf)
                continue;

            float wave = Mathf.Sin(now * 2.5f + i * 0.9f) * 4f;
            RectTransform rect = (RectTransform)cardButtons[i].transform;
            rect.anchoredPosition = new Vector2(rect.anchoredPosition.x, wave);

            float t = Mathf.Clamp01((now - flipStart[i]) / 0.32f);
            float flip = EaseOutBack(t);
            rect.localScale = new Vector3(Mathf.Max(0f, flip), 1f, 1f);

            if (i < cardFrames.Length && cardFrames[i])
            {
                int rarity = cardRarity[i];
                Color frame = RarityColors[rarity];

                if (rarity == 2)
                    frame.a = 0.55f + 0.45f * Mathf.Sin(now * 6f);

                cardFrames[i].effectColor = frame;
            }

            if (i < cardIcons.Length && cardIcons[i] && cardRarity[i] == 2)
            {
                float pulse = 1f + 0.06f * Mathf.Sin(now * 5f + i);
                cardIcons[i].rectTransform.localScale = Vector3.one * pulse;
            }
        }
    }

    private static float EaseOutBack(float t)
    {
        const float c1 = 1.70158f;
        const float c3 = c1 + 1f;
        return 1f + c3 * Mathf.Pow(t - 1f, 3f) + c1 * Mathf.Pow(t - 1f, 2f);
    }

    private void FillCards()
    {
        ZimboHudSkin skin = ZimboHudSkin.Load();
        float flipNow = Time.unscaledTime;
        bool anyRare = false;

        IReadOnlyList<ZimboUpgradeCard> cards = bound.Cards;
        int shown = offer.Count;
        float spacing = 340f;
        float start = -(shown - 1) * spacing * 0.5f;

        for (int i = 0; i < cardButtons.Length; i++)
        {
            if (!cardButtons[i])
                continue;

            bool active = i < shown;
            cardButtons[i].gameObject.SetActive(active);

            if (!active)
                continue;

            ZimboUpgradeCard card = cards[offer[i]];
            RectTransform rect = (RectTransform)cardButtons[i].transform;
            rect.anchoredPosition = new Vector2(start + i * spacing, 0f);

            if (cardStripes[i])
                cardStripes[i].color = card.color;

            if (cardTitles[i])
            {
                cardTitles[i].text = card.title;
                cardTitles[i].color = card.color;
            }

            if (cardDescriptions[i])
                cardDescriptions[i].text = card.FormatDescription();

            if (cardStacks[i])
                cardStacks[i].text = "[" + (i + 1) + "]   " + bound.GetCount(offer[i]) + " / " + card.maxStacks;

            int rarity = RarityOf(card);
            cardRarity[i] = rarity;
            anyRare |= rarity == 2;
            flipStart[i] = flipNow + i * 0.09f;
            rect.localScale = new Vector3(0f, 1f, 1f);

            if (i < cardIcons.Length && cardIcons[i])
            {
                Sprite sprite = skin ? skin.CardIcon(card.stat) : null;
                cardIcons[i].sprite = sprite;
                cardIcons[i].enabled = sprite;
                cardIcons[i].rectTransform.localScale = Vector3.one;
            }

            if (i < cardRarities.Length && cardRarities[i])
            {
                cardRarities[i].text = RarityNames[rarity];
                cardRarities[i].color = RarityColors[rarity];
            }
        }

        ZimboSfx.PlayUi(anyRare ? ZimboSfx.Kind.LevelUp : ZimboSfx.Kind.Open);
    }

    private void Choose(int slot)
    {
        if (!panelOpen || !bound || slot < 0 || slot >= offer.Count)
            return;

        bound.RequestChoose(slot);
        ZimboUpgradeCard chosen = bound.Cards[offer[slot]];
        ZimboVfx.Sparkle(bound.transform.position + Vector3.up, chosen.color, 30, 1f, 0.12f);
        ZimboVfx.Shockwave(bound.transform.position, chosen.color, 2.2f, 36);
        ZimboSfx.PlayUi(ZimboSfx.Kind.Craft);
        lastOfferKey = null;

        // Còn lượt thì giữ bảng mở để chọn tiếp.
        if (bound.PendingCards <= 1)
            SetOpen(false);
    }

    private void SetOpen(bool open)
    {
        if (panelOpen == open)
            return;

        panelOpen = open;
        lastOfferKey = null;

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

    private void SetPanel(float alpha)
    {
        if (!cardPanel)
            return;

        cardPanel.alpha = alpha;
        cardPanel.interactable = alpha > 0.5f;
        cardPanel.blocksRaycasts = alpha > 0.5f;
        cardPanel.transform.localScale = Vector3.one * Mathf.Lerp(0.92f, 1f, alpha);
    }

    // ==================================================
    // DỰNG GIAO DIỆN (Editor)
    // ==================================================

    public static ZimboProgressionHUD Build(ZimboMenuUIBuilder ui, RectTransform canvas)
    {
        ZimboGameMenuStyle style = ui.Style;

        GameObject layer = new GameObject("ProgressionHUD", typeof(RectTransform), typeof(Canvas), typeof(GraphicRaycaster), typeof(CanvasGroup));
        layer.transform.SetParent(canvas, false);
        RectTransform layerRect = (RectTransform)layer.transform;
        ZimboMenuUIBuilder.Stretch(layerRect);

        Canvas layerCanvas = layer.GetComponent<Canvas>();
        layerCanvas.overrideSorting = true;
        layerCanvas.sortingOrder = 35;

        ZimboProgressionHUD hud = layer.AddComponent<ZimboProgressionHUD>();
        hud.rootGroup = layer.GetComponent<CanvasGroup>();
        hud.rootGroup.alpha = 1f; // Hiện trong Editor để chỉnh; khi chơi tự ẩn tới khi có Player.

        // ---- Thanh XP ----
        GameObject xpGo = new GameObject("XP", typeof(RectTransform));
        xpGo.transform.SetParent(layerRect, false);
        hud.xpRoot = (RectTransform)xpGo.transform;
        hud.xpRoot.anchorMin = hud.xpRoot.anchorMax = new Vector2(0.5f, 1f);
        hud.xpRoot.pivot = new Vector2(0.5f, 1f);
        ZimboHudSkin skin = ZimboHudSkin.Load();

        if (skin && skin.xpBar)
        {
            // Khung XP của pack-style (ngôi sao bên trái), cùng tỷ lệ pixel với thanh HP.
            float height = skin.xpBar.rect.height * skin.pixelScale;
            hud.xpRoot.sizeDelta = new Vector2(620f, height);
            hud.xpRoot.anchoredPosition = new Vector2(0f, -18f);

            RectTransform bar = ZimboHudSkin.BuildBar(skin, hud.xpRoot, "XP", skin.xpBar, skin.xpFill, Vector2.zero, 620f, out hud.xpFill);
            ZimboMenuUIBuilder.Stretch(bar);
            hud.xpFill.fillAmount = 0f;
            hud.xpColor = Color.white;
        }
        else
        {
            hud.xpRoot.sizeDelta = new Vector2(640f, 34f);
            hud.xpRoot.anchoredPosition = new Vector2(0f, -26f);

            Image back = NewImage("Back", hud.xpRoot, null, new Color(0.05f, 0.04f, 0.05f, 0.85f));
            ui.ApplySliced(back, style.panelSprite);
            ZimboMenuUIBuilder.Stretch(back.rectTransform);

            Image track = NewImage("Track", hud.xpRoot, style.pixelSprite, new Color(0f, 0f, 0f, 0.6f));
            ZimboMenuUIBuilder.Stretch(track.rectTransform);
            track.rectTransform.offsetMin = new Vector2(8f, 8f);
            track.rectTransform.offsetMax = new Vector2(-8f, -8f);

            hud.xpFill = NewImage("Fill", track.rectTransform, style.pixelSprite, hud.xpColor);
            ZimboMenuUIBuilder.Stretch(hud.xpFill.rectTransform);
            hud.xpFill.type = Image.Type.Filled;
            hud.xpFill.fillMethod = Image.FillMethod.Horizontal;
            hud.xpFill.fillAmount = 0f;
        }

        // Cấp độ: bên trái khung, chữ nhỏ gọn.
        hud.levelText = Label(ui, hud.xpRoot, "LV 1", style.bodyFontSize * 0.7f, new Color(1f, 0.9f, 0.45f), TextAlignmentOptions.Right);
        RectTransform levelRect = hud.levelText.rectTransform;
        levelRect.anchorMin = levelRect.anchorMax = new Vector2(0f, 0.5f);
        levelRect.pivot = new Vector2(1f, 0.5f);
        levelRect.sizeDelta = new Vector2(150f, 50f);
        levelRect.anchoredPosition = new Vector2(-10f, 0f);

        // Số XP: bên phải khung (không đè lên ruột thanh mảnh).
        hud.xpText = Label(ui, hud.xpRoot, "0 / 20", style.smallFontSize * 0.6f, new Color(1f, 1f, 1f, 0.85f), TextAlignmentOptions.Left);
        RectTransform xpTextRect = hud.xpText.rectTransform;
        xpTextRect.anchorMin = xpTextRect.anchorMax = new Vector2(1f, 0.5f);
        xpTextRect.pivot = new Vector2(0f, 0.5f);
        xpTextRect.sizeDelta = new Vector2(200f, 40f);
        xpTextRect.anchoredPosition = new Vector2(10f, 0f);

        hud.xpGainText = Label(ui, hud.xpRoot, "+0 XP", style.smallFontSize * 0.85f, new Color(0.55f, 1f, 0.8f), TextAlignmentOptions.Center);
        RectTransform gainRect = hud.xpGainText.rectTransform;
        gainRect.anchorMin = gainRect.anchorMax = new Vector2(0.5f, 0f);
        gainRect.sizeDelta = new Vector2(300f, 40f);

        hud.pendingText = Label(ui, layerRect, "[U]  Choose upgrade", style.smallFontSize * 0.9f, new Color(1f, 0.9f, 0.4f), TextAlignmentOptions.Center);
        RectTransform pendingRect = hud.pendingText.rectTransform;
        pendingRect.anchorMin = pendingRect.anchorMax = new Vector2(0.5f, 1f);
        pendingRect.sizeDelta = new Vector2(700f, 40f);
        pendingRect.anchoredPosition = new Vector2(0f, -136f);
        hud.pendingText.gameObject.SetActive(false);

        hud.levelUpText = Label(ui, layerRect, "LEVEL UP!", style.titleFontSize, Color.white, TextAlignmentOptions.Center);
        hud.levelUpText.font = ui.TitleFont;
        RectTransform upRect = hud.levelUpText.rectTransform;
        upRect.anchorMin = upRect.anchorMax = new Vector2(0.5f, 0.5f);
        upRect.sizeDelta = new Vector2(1200f, 140f);
        upRect.anchoredPosition = new Vector2(0f, 230f);

        // ---- Bảng chọn thẻ ----
        GameObject panelGo = new GameObject("CardPanel", typeof(RectTransform), typeof(CanvasGroup), typeof(Image));
        panelGo.transform.SetParent(layerRect, false);
        RectTransform panelRect = (RectTransform)panelGo.transform;
        ZimboMenuUIBuilder.Stretch(panelRect);
        panelGo.GetComponent<Image>().color = new Color(0.02f, 0.01f, 0.03f, 0.6f);
        hud.cardPanel = panelGo.GetComponent<CanvasGroup>();

        TMP_Text title = Label(ui, panelRect, "CHOOSE AN UPGRADE", style.headerFontSize, style.titleColor, TextAlignmentOptions.Center);
        title.font = ui.TitleFont;
        RectTransform titleRect = title.rectTransform;
        titleRect.anchorMin = titleRect.anchorMax = new Vector2(0.5f, 0.5f);
        titleRect.sizeDelta = new Vector2(1200f, 90f);
        titleRect.anchoredPosition = new Vector2(0f, 260f);

        GameObject row = new GameObject("Cards", typeof(RectTransform));
        row.transform.SetParent(panelRect, false);
        RectTransform rowRect = (RectTransform)row.transform;
        rowRect.anchorMin = rowRect.anchorMax = new Vector2(0.5f, 0.5f);
        rowRect.sizeDelta = new Vector2(10f, 10f);
        rowRect.anchoredPosition = new Vector2(0f, -10f);

        for (int i = 0; i < MaxCardSlots; i++)
            BuildCard(ui, hud, rowRect, i);

        hud.EnsureCardExtras();

        hud.cardPanel.alpha = 0f;
        hud.cardPanel.blocksRaycasts = false;
        hud.cardPanel.interactable = false;

        return hud;
    }

    private static void BuildCard(ZimboMenuUIBuilder ui, ZimboProgressionHUD hud, RectTransform parent, int index)
    {
        ZimboGameMenuStyle style = ui.Style;

        GameObject go = new GameObject("Card_" + (index + 1), typeof(RectTransform), typeof(Image), typeof(Button));
        go.transform.SetParent(parent, false);
        RectTransform rect = (RectTransform)go.transform;
        rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.sizeDelta = new Vector2(300f, 400f);

        Image image = go.GetComponent<Image>();
        ZimboHudSkin skin = ZimboHudSkin.Load();

        if (skin && skin.panel)
        {
            image.color = Color.white;
            ZimboHudSkin.Apply(image, skin.panel, skin.panelScale);
        }
        else
        {
            image.color = new Color(0.1f, 0.09f, 0.1f, 0.96f);
            ui.ApplySliced(image, style.panelSprite);
        }

        Button button = go.GetComponent<Button>();
        ColorBlock colors = button.colors;
        colors.highlightedColor = new Color(1.25f, 1.25f, 1.25f, 1f);
        colors.pressedColor = new Color(0.8f, 0.8f, 0.8f, 1f);
        button.colors = colors;

        Image stripe = NewImage("Stripe", rect, style.pixelSprite, Color.white);
        RectTransform stripeRect = stripe.rectTransform;
        stripeRect.anchorMin = new Vector2(0f, 1f);
        stripeRect.anchorMax = new Vector2(1f, 1f);
        stripeRect.pivot = new Vector2(0.5f, 1f);
        stripeRect.sizeDelta = new Vector2(-24f, 14f);
        stripeRect.anchoredPosition = new Vector2(0f, -14f);

        TMP_Text cardTitle = Label(ui, rect, "Card", style.bodyFontSize * 0.85f, Color.white, TextAlignmentOptions.Center);
        cardTitle.textWrappingMode = TextWrappingModes.Normal;
        RectTransform titleRect = cardTitle.rectTransform;
        titleRect.anchorMin = new Vector2(0f, 1f);
        titleRect.anchorMax = new Vector2(1f, 1f);
        titleRect.pivot = new Vector2(0.5f, 1f);
        titleRect.sizeDelta = new Vector2(-30f, 110f);
        titleRect.anchoredPosition = new Vector2(0f, -40f);

        TMP_Text description = Label(ui, rect, "Description", style.smallFontSize * 0.9f, style.textColor, TextAlignmentOptions.Center);
        description.textWrappingMode = TextWrappingModes.Normal;
        RectTransform descRect = description.rectTransform;
        descRect.anchorMin = new Vector2(0f, 0.25f);
        descRect.anchorMax = new Vector2(1f, 0.65f);
        descRect.offsetMin = new Vector2(20f, 0f);
        descRect.offsetMax = new Vector2(-20f, 0f);

        TMP_Text stacks = Label(ui, rect, "0 / 5", style.smallFontSize * 0.75f, style.mutedTextColor, TextAlignmentOptions.Center);
        RectTransform stackRect = stacks.rectTransform;
        stackRect.anchorMin = new Vector2(0f, 0f);
        stackRect.anchorMax = new Vector2(1f, 0f);
        stackRect.pivot = new Vector2(0.5f, 0f);
        stackRect.sizeDelta = new Vector2(0f, 50f);
        stackRect.anchoredPosition = new Vector2(0f, 18f);

        hud.cardButtons[index] = button;
        hud.cardStripes[index] = stripe;
        hud.cardTitles[index] = cardTitle;
        hud.cardDescriptions[index] = description;
        hud.cardStacks[index] = stacks;
    }

    private static Image NewImage(string name, RectTransform parent, Sprite sprite, Color color)
    {
        GameObject go = new GameObject(name, typeof(RectTransform), typeof(Image));
        go.transform.SetParent(parent, false);
        Image image = go.GetComponent<Image>();
        image.sprite = sprite;
        image.color = color;
        image.raycastTarget = false;
        return image;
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
