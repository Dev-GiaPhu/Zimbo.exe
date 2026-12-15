using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

/// <summary>
/// Bảng chế tạo kiểu Minecraft (ADV-41/42).
///
/// - Trái: danh sách công thức (icon + tên, khóa theo cấp / cần bàn).
/// - Phải: lưới 3x3 nguyên liệu (có/cần), dấu "=", ô kết quả.
/// - Click ô kết quả hoặc nút Craft để chế 1 lần; giữ Shift để chế tối đa.
/// - [C] mở chế tạo tay (công thức cơ bản). [E] cạnh Workbench mở chế tạo nâng cao.
///
/// Đặt sẵn trong Canvas của Scene (Tools/Zimbo/HUD) để chỉnh trực tiếp.
/// </summary>
[DisallowMultipleComponent]
public sealed class ZimboCraftingStationUI : MonoBehaviour
{
    public const int MaxRecipes = 40;
    public const int GridSize = 9;

    public static ZimboCraftingStationUI Instance { get; private set; }

    [Header("1. Liên kết (tự tạo khi dựng)")]
    [SerializeField] private CanvasGroup panel;
    [SerializeField] private TMP_Text titleText;
    [SerializeField] private TMP_Text hintText;

    [SerializeField] private Button[] recipeButtons = new Button[MaxRecipes];
    [SerializeField] private Image[] recipeBackgrounds = new Image[MaxRecipes];
    [SerializeField] private Image[] recipeIcons = new Image[MaxRecipes];
    [SerializeField] private TMP_Text[] recipeNames = new TMP_Text[MaxRecipes];
    [SerializeField] private TMP_Text[] recipeTags = new TMP_Text[MaxRecipes];

    [SerializeField] private Image[] gridIcons = new Image[GridSize];
    [SerializeField] private TMP_Text[] gridCounts = new TMP_Text[GridSize];

    [SerializeField] private Button resultButton;
    [SerializeField] private Image resultIcon;
    [SerializeField] private TMP_Text resultCount;
    [SerializeField] private TMP_Text resultName;
    [SerializeField] private TMP_Text resultDescription;
    [SerializeField] private TMP_Text statusText;
    [SerializeField] private Button craftButton;
    [SerializeField] private TMP_Text craftButtonLabel;

    [Header("2. Màu")]
    [SerializeField] private Color enoughColor = new Color(0.55f, 1f, 0.55f);
    [SerializeField] private Color missingColor = new Color(1f, 0.45f, 0.4f);
    [SerializeField] private Color lockedColor = new Color(0.55f, 0.55f, 0.6f);
    [SerializeField] private Color rowColor = new Color(1f, 1f, 1f, 0.05f);
    [SerializeField] private Color rowSelectedColor = new Color(1f, 0.82f, 0.45f, 0.28f);

    [Header("3. Bố cục")]
    [Tooltip("Khoảng cách thêm (m) ngoài tầm dùng bàn trước khi tự đóng bảng.")]
    [Min(0f)]
    [SerializeField] private float stationLeavePadding = 1.2f;

    private ZimboOnlinePlayerBuilder bound;
    private ZimboCraftingStation station;
    private bool open;
    private bool blockPushed;
    private float alpha;
    private float refreshTimer;
    private int selected;
    private int openedFrame = -1;
    private int closedFrame = -1;

    public bool IsOpen => open;

    /// <summary>Đúng trong frame vừa đóng bằng Esc: Pause Menu không mở theo.</summary>
    public bool ClosedThisFrame => closedFrame == Time.frameCount;

    private void Awake()
    {
        if (GetComponentInParent<ZimboPauseMenu>(true))
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;

        // Scene cũ ít dòng hơn số công thức: thêm dòng cho đủ (chạy Tools/Zimbo/HUD/Thêm HUD
        // còn thiếu vào Scene để lưu các dòng này vào Scene và chỉnh trong Editor).
        ZimboRecipeBook rowBook = ZimboRecipeBook.Load();
        if (rowBook && EnsureRecipeRows(rowBook.Recipes.Count) > 0)
            Debug.LogWarning("[Zimbo Craft] Bảng chế tạo trong Scene thiếu dòng công thức, đã thêm tạm. Chạy Tools/Zimbo/HUD/Thêm HUD còn thiếu vào Scene để lưu vào Scene.");

        for (int i = 0; i < recipeButtons.Length; i++)
        {
            int index = i;

            if (recipeButtons[i])
                recipeButtons[i].onClick.AddListener(() => Select(index));
        }

        if (resultButton)
            resultButton.onClick.AddListener(CraftSelected);

        if (craftButton)
            craftButton.onClick.AddListener(CraftSelected);


        SetPanel(0f);
    }

    /// <summary>
    /// Nhân bản dòng công thức cuối cho tới khi đủ số dòng cần. Trả về số dòng đã thêm.
    /// Editor gọi hàm này qua công cụ HUD để lưu dòng mới vào Scene.
    /// </summary>
    public int EnsureRecipeRows(int needed)
    {
        int last = recipeButtons.Length - 1;
        while (last >= 0 && !recipeButtons[last])
            last--;

        if (last < 0 || needed <= last + 1)
            return 0;

        int added = 0;
        int start = last + 1;
        System.Array.Resize(ref recipeButtons, Mathf.Max(recipeButtons.Length, needed));
        System.Array.Resize(ref recipeBackgrounds, recipeButtons.Length);
        System.Array.Resize(ref recipeIcons, recipeButtons.Length);
        System.Array.Resize(ref recipeNames, recipeButtons.Length);
        System.Array.Resize(ref recipeTags, recipeButtons.Length);

        Button source = recipeButtons[last];

        for (int i = start; i < needed; i++)
        {
            GameObject row = Instantiate(source.gameObject, source.transform.parent);
            row.name = "Recipe_" + i;
#if UNITY_EDITOR
            if (!Application.isPlaying)
                UnityEditor.Undo.RegisterCreatedObjectUndo(row, "Add recipe row");
#endif
            Button button = row.GetComponent<Button>();
            button.onClick.RemoveAllListeners();
            recipeButtons[i] = button;
            recipeBackgrounds[i] = row.GetComponent<Image>();
            Transform icon = row.transform.Find("Icon");
            recipeIcons[i] = icon ? icon.GetComponent<Image>() : null;
            TMP_Text[] texts = row.GetComponentsInChildren<TMP_Text>(true);
            recipeNames[i] = texts.Length > 0 ? texts[0] : null;
            recipeTags[i] = texts.Length > 1 ? texts[1] : null;
            added++;
        }

        return added;
    }

    /// <summary>
    /// Bảng đã dựng sẵn trong Scene (bản cũ): nâng cỡ chữ nhỏ cho dễ đọc và
    /// đẩy tiêu đề xuống khỏi viền khung. Chạy nhiều lần vẫn cho cùng kết quả.
    /// </summary>
    private void ApplyReadableLayout()
    {
        RectTransform panelRect = panel ? (RectTransform)panel.transform : null;

        if (panelRect && panelRect.sizeDelta.y < 840f)
        {
            float grow = 840f - panelRect.sizeDelta.y;
            panelRect.sizeDelta = new Vector2(panelRect.sizeDelta.x, 840f);

            // Giữ danh sách / vùng chế tạo cách tiêu đề như cũ.
            RectTransform list = recipeButtons.Length > 0 && recipeButtons[0] && recipeButtons[0].transform.parent
                ? recipeButtons[0].transform.parent.parent as RectTransform
                : null;
            RectTransform craftArea = resultName ? resultName.transform.parent as RectTransform : null;

            if (list)
                list.anchoredPosition += new Vector2(0f, -grow * 0.17f);

            if (craftArea)
                craftArea.anchoredPosition += new Vector2(0f, -grow * 0.17f);
        }

        if (titleText)
        {
            RectTransform title = titleText.rectTransform;

            if (title.anchoredPosition.y > -82f)
                title.anchoredPosition = new Vector2(title.anchoredPosition.x, -82f);
        }

        if (hintText)
        {
            Grow(hintText, 19f);
            RectTransform hint = hintText.rectTransform;

            if (hint.anchoredPosition.y < 46f)
                hint.anchoredPosition = new Vector2(hint.anchoredPosition.x, 46f);
        }

        foreach (TMP_Text text in recipeNames)
        {
            if (!text)
                continue;

            Grow(text, 25f);
            text.enableAutoSizing = true;
            text.fontSizeMax = text.fontSize;
            text.fontSizeMin = 18f;
        }

        foreach (TMP_Text text in recipeTags)
            Grow(text, 19f);

        foreach (TMP_Text text in gridCounts)
            Grow(text, 19f);

        Grow(resultCount, 22f);
        Grow(resultName, 28f);
        Grow(resultDescription, 20f);
        Grow(statusText, 21f);
    }

    private static void Grow(TMP_Text text, float minimum)
    {
        if (text && text.fontSize < minimum)
            text.fontSize = minimum;
    }

    private void OnDestroy()
    {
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

    public void Open(ZimboCraftingStation atStation)
    {
        station = atStation;
        SetOpen(true);
        openedFrame = Time.frameCount;
        refreshTimer = 0f;
        ZimboSfx.PlayUi(ZimboSfx.Kind.Open);
    }

    public void OpenHand()
    {
        Open(null);
    }

    public void Close()
    {
        if (!open)
            return;

        SetOpen(false);
        station = null;
        closedFrame = Time.frameCount;
    }

    private void SetOpen(bool value)
    {
        bool changed = open != value;
        open = value;

        if (changed)
        {
            if (value)
                ZimboPanelGroup.Opened(this, Close);
            else
                ZimboPanelGroup.Closed(this);
        }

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
        panel.blocksRaycasts = value > 0.5f;
        panel.interactable = value > 0.5f;
        panel.transform.localScale = Vector3.one * Mathf.Lerp(0.94f, 1f, value);
    }

    // ==================================================
    // CẬP NHẬT
    // ==================================================

    private void Update()
    {
        bound = ZimboOnlinePlayerBuilder.Local;
        float dt = Time.unscaledDeltaTime;

        if (!bound)
        {
            Close();
            alpha = 0f;
            SetPanel(0f);
            return;
        }

        HandleKeys();

        ZimboOnlinePlayerHealth health = bound.GetComponent<ZimboOnlinePlayerHealth>();

        if (open && health && health.IsDead)
            Close();

        // Rời xa bàn thì đóng (giống Minecraft).
        if (open && station)
        {
            Vector3 delta = station.transform.position - bound.transform.position;
            delta.y = 0f;

            if (delta.magnitude > station.UseRadius + stationLeavePadding)
                Close();
        }
        else if (open && station == null && !ReferenceEquals(station, null))
        {
            // Bàn bị phá khi đang mở.
            Close();
        }

        alpha = Mathf.MoveTowards(alpha, open ? 1f : 0f, dt * 8f);
        SetPanel(alpha);

        if (!open)
            return;

        refreshTimer -= dt;

        if (refreshTimer <= 0f)
        {
            refreshTimer = 0.2f;
            Refresh();
        }
    }

    private void HandleKeys()
    {
        Keyboard keyboard = Keyboard.current;

        if (open)
        {
            if (Time.frameCount == openedFrame)
                return;

            if ((keyboard != null && keyboard.escapeKey.wasPressedThisFrame) ||
                ZimboInputBindings.WasPressedThisFrame(ZimboInputAction.Crafting) ||
                ZimboInputBindings.WasPressedThisFrame(ZimboInputAction.Interact) ||
                ZimboInputBindings.WasPressedThisFrame(ZimboInputAction.Inventory))
            {
                Close();
            }

            return;
        }

        if (!ZimboInputBindings.GameplayInputBlocked &&
            ZimboInputBindings.WasPressedThisFrame(ZimboInputAction.Crafting))
        {
            // Đứng gần bàn thì [C] cũng mở chế độ bàn.
            Open(ZimboCraftingStation.FindNearest(bound.transform.position));
        }
    }

    private static bool ShiftHeld()
    {
        Keyboard keyboard = Keyboard.current;
        return keyboard != null && (keyboard.leftShiftKey.isPressed || keyboard.rightShiftKey.isPressed);
    }

    // ==================================================
    // CHẾ TẠO
    // ==================================================

    private void Select(int index)
    {
        if (selected != index)
            ZimboSfx.PlayUi(ZimboSfx.Kind.Click);

        selected = index;
        Refresh();
    }

    private void CraftSelected()
    {
        ZimboRecipeBook book = ZimboRecipeBook.Load();

        if (!bound || !book || selected < 0 || selected >= book.Recipes.Count)
            return;

        ZimboRecipeBook.Recipe recipe = book.Recipes[selected];

        if (!bound.CanCraft(recipe, out string reason))
        {
            ZimboSfx.PlayUi(ZimboSfx.Kind.Error);

            if (statusText)
            {
                statusText.text = reason;
                statusText.color = missingColor;
            }

            return;
        }

        int times = ShiftHeld() ? bound.MaxCraftable(recipe) : 1;
        bound.RequestCraft(selected, times);

        if (resultIcon)
            resultIcon.rectTransform.localScale = Vector3.one * 1.25f;

        refreshTimer = 0.15f;
    }

    private void LateUpdate()
    {
        // Ô kết quả "nảy" lại sau khi chế.
        if (resultIcon)
        {
            resultIcon.rectTransform.localScale = Vector3.Lerp(
                resultIcon.rectTransform.localScale, Vector3.one, 1f - Mathf.Exp(-14f * Time.unscaledDeltaTime));
        }
    }

    private void Refresh()
    {
        ZimboRecipeBook book = ZimboRecipeBook.Load();
        ZimboOnlineInventory inventory = bound ? bound.GetComponent<ZimboOnlineInventory>() : null;
        int count = book ? Mathf.Min(book.Recipes.Count, recipeButtons.Length) : 0;
        bool atStation = station;

        if (titleText)
            titleText.text = atStation ? station.DisplayName.ToUpperInvariant() : "CRAFTING";

        if (hintText)
        {
            hintText.text = atStation
                ? "[Shift + Click] craft all"
                : "[Shift + Click] craft all   <color=#E3F57A>Workbench recipes need a Workbench nearby</color>";
        }

        selected = Mathf.Clamp(selected, 0, Mathf.Max(0, count - 1));

        for (int i = 0; i < recipeButtons.Length; i++)
        {
            Button button = i < recipeButtons.Length ? recipeButtons[i] : null;

            if (!button)
                continue;

            ZimboRecipeBook.Recipe recipe = i < count ? book.Recipes[i] : null;
            bool visible = recipe != null && recipe.result;
            button.gameObject.SetActive(visible);

            if (!visible)
                continue;

            bool unlocked = bound.IsUnlocked(recipe);
            bool craftable = bound.CanCraft(recipe);

            if (recipeIcons[i])
            {
                recipeIcons[i].sprite = recipe.result.Icon;
                recipeIcons[i].enabled = recipe.result.Icon;
                recipeIcons[i].color = unlocked ? Color.white : new Color(0f, 0f, 0f, 0.75f);
            }

            if (recipeNames[i])
            {
                recipeNames[i].text = unlocked ? recipe.result.DisplayName : "???";
                recipeNames[i].color = !unlocked ? lockedColor : craftable ? Color.white : new Color(1f, 1f, 1f, 0.6f);
            }

            if (recipeTags[i])
            {
                recipeTags[i].text = !unlocked
                    ? "LV " + recipe.unlockLevel
                    : recipe.requiresStation ? "BENCH" : string.Empty;
                recipeTags[i].color = !unlocked ? lockedColor
                    : recipe.requiresStation && !atStation ? missingColor
                    : new Color(1f, 0.82f, 0.45f);
            }

            if (recipeBackgrounds[i])
                recipeBackgrounds[i].color = i == selected ? rowSelectedColor : rowColor;
        }

        RefreshDetails(count > 0 ? book.Recipes[selected] : null, inventory);
    }

    private void RefreshDetails(ZimboRecipeBook.Recipe recipe, ZimboOnlineInventory inventory)
    {
        bool valid = recipe != null && recipe.result;
        bool unlocked = valid && bound.IsUnlocked(recipe);

        for (int i = 0; i < GridSize; i++)
        {
            ZimboRecipeBook.Ingredient ingredient =
                valid && unlocked && i < recipe.ingredients.Count ? recipe.ingredients[i] : null;
            bool has = ingredient != null && ingredient.item;

            if (gridIcons[i])
            {
                gridIcons[i].sprite = has ? ingredient.item.Icon : null;
                gridIcons[i].enabled = has && ingredient.item.Icon;
            }

            if (gridCounts[i])
            {
                if (has)
                {
                    int have = inventory ? inventory.CountItem(ingredient.item.ItemId) : 0;
                    gridCounts[i].text = have + "/" + ingredient.amount;
                    gridCounts[i].color = have >= ingredient.amount ? enoughColor : missingColor;
                }
                else
                {
                    gridCounts[i].text = string.Empty;
                }
            }
        }

        if (resultIcon)
        {
            resultIcon.sprite = valid ? recipe.result.Icon : null;
            resultIcon.enabled = valid && recipe.result.Icon;
            resultIcon.color = unlocked ? Color.white : new Color(0f, 0f, 0f, 0.75f);
        }

        if (resultCount)
            resultCount.text = valid && recipe.resultAmount > 1 ? "x" + recipe.resultAmount : string.Empty;

        if (resultName)
            resultName.text = !valid ? "-" : unlocked ? recipe.result.DisplayName : "Locked recipe";

        if (resultDescription)
        {
            resultDescription.text = !valid ? string.Empty
                : unlocked ? recipe.result.Description
                : "Reach level " + recipe.unlockLevel + " to unlock.";
        }

        string reason = null;
        bool craftable = valid && bound.CanCraft(recipe, out reason);
        int max = craftable ? bound.MaxCraftable(recipe) : 0;

        if (statusText)
        {
            statusText.text = craftable
                ? "Ready  <size=80%>(can craft x" + max + ")</size>"
                : reason ?? string.Empty;
            statusText.color = craftable ? enoughColor : missingColor;
        }

        if (craftButton)
            craftButton.interactable = craftable;

        if (resultButton)
            resultButton.interactable = craftable;

        if (craftButtonLabel)
            craftButtonLabel.text = ShiftHeld() && max > 1 ? "Craft x" + max : "Craft";
    }

    // ==================================================
    // DỰNG GIAO DIỆN (Editor: Tools/Zimbo/HUD)
    // ==================================================

    public static ZimboCraftingStationUI Build(ZimboMenuUIBuilder ui, RectTransform canvas)
    {
        ZimboGameMenuStyle style = ui.Style;
        ZimboHudSkin skin = ZimboHudSkin.Load();

        GameObject layer = new GameObject("CraftingStationUI", typeof(RectTransform), typeof(Canvas), typeof(GraphicRaycaster));
        layer.transform.SetParent(canvas, false);
        RectTransform layerRect = (RectTransform)layer.transform;
        ZimboMenuUIBuilder.Stretch(layerRect);

        Canvas layerCanvas = layer.GetComponent<Canvas>();
        layerCanvas.overrideSorting = true;
        layerCanvas.sortingOrder = 38;

        ZimboCraftingStationUI view = layer.AddComponent<ZimboCraftingStationUI>();

        // ---- Khung chính ----
        RectTransform panelRect = NewRect("Panel", layerRect, new Vector2(0.5f, 0.5f), new Vector2(1240f, 840f), Vector2.zero);
        Image panelImage = panelRect.gameObject.AddComponent<Image>();
        panelImage.color = new Color(0.06f, 0.05f, 0.06f, 0.96f);
        ui.ApplySliced(panelImage, style.panelSprite);

        if (skin && skin.panel)
        {
            panelImage.color = Color.white;
            ZimboHudSkin.Apply(panelImage, skin.panel, skin.panelScale);
        }

        view.panel = panelRect.gameObject.AddComponent<CanvasGroup>();

        view.titleText = Label(ui, panelRect, "CRAFTING", style.headerFontSize * 0.9f, style.titleColor, TextAlignmentOptions.Center);
        view.titleText.font = ui.TitleFont;
        // Tiêu đề cách mép trên đủ xa, không dính viền khung.
        Place(view.titleText.rectTransform, new Vector2(0.5f, 1f), new Vector2(1100f, 80f), new Vector2(0f, -82f));

        view.hintText = Label(ui, panelRect, "[Shift + Click] craft all", style.smallFontSize * 0.7f, style.mutedTextColor, TextAlignmentOptions.Center);
        Place(view.hintText.rectTransform, new Vector2(0.5f, 0f), new Vector2(1100f, 40f), new Vector2(0f, 46f));

        // ---- Danh sách công thức (trái) ----
        RectTransform listFrame = NewRect("RecipeList", panelRect, new Vector2(0f, 0.5f), new Vector2(470f, 600f), new Vector2(270f, -20f));
        Image listImage = listFrame.gameObject.AddComponent<Image>();
        listImage.color = new Color(0f, 0f, 0f, 0.35f);

        ScrollRect scroll = listFrame.gameObject.AddComponent<ScrollRect>();
        listFrame.gameObject.AddComponent<RectMask2D>();
        scroll.horizontal = false;
        scroll.movementType = ScrollRect.MovementType.Clamped;
        scroll.scrollSensitivity = 30f;

        RectTransform content = NewRect("Content", listFrame, new Vector2(0.5f, 1f), new Vector2(0f, 0f), Vector2.zero);
        content.anchorMin = new Vector2(0f, 1f);
        content.anchorMax = new Vector2(1f, 1f);
        content.pivot = new Vector2(0.5f, 1f);
        VerticalLayoutGroup layout = content.gameObject.AddComponent<VerticalLayoutGroup>();
        layout.spacing = 6f;
        layout.padding = new RectOffset(8, 8, 8, 8);
        layout.childControlHeight = false;
        layout.childControlWidth = true;
        layout.childForceExpandHeight = false;
        ContentSizeFitter fitter = content.gameObject.AddComponent<ContentSizeFitter>();
        fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
        scroll.content = content;
        scroll.viewport = listFrame;

        for (int i = 0; i < MaxRecipes; i++)
        {
            RectTransform row = NewRect("Recipe_" + i, content, new Vector2(0.5f, 1f), new Vector2(0f, 64f), Vector2.zero);
            Image rowImage = row.gameObject.AddComponent<Image>();
            rowImage.color = view.rowColor;
            Button rowButton = row.gameObject.AddComponent<Button>();
            rowButton.targetGraphic = rowImage;
            ColorBlock colors = rowButton.colors;
            colors.highlightedColor = new Color(1.3f, 1.3f, 1.3f, 1f);
            rowButton.colors = colors;

            Image cell = NewImage("Cell", row, new Vector2(0f, 0.5f), new Vector2(56f, 56f), new Vector2(34f, 0f));

            if (skin && skin.craftCell)
                ZimboHudSkin.Apply(cell, skin.craftCell, ZimboHudSkin.ThumbCellScale);
            else
                cell.color = new Color(1f, 1f, 1f, 0.08f);

            Image icon = NewImage("Icon", row, new Vector2(0f, 0.5f), new Vector2(40f, 40f), new Vector2(34f, 0f));
            icon.preserveAspect = true;

            TMP_Text name = Label(ui, row, "Item", style.smallFontSize * 0.92f, Color.white, TextAlignmentOptions.Left);
            name.enableAutoSizing = true;
            name.fontSizeMax = style.smallFontSize * 0.92f;
            name.fontSizeMin = style.smallFontSize * 0.7f;
            Place(name.rectTransform, new Vector2(0f, 0.5f), new Vector2(280f, 50f), new Vector2(214f, 0f));

            TMP_Text tag = Label(ui, row, string.Empty, style.smallFontSize * 0.7f, new Color(1f, 0.82f, 0.45f), TextAlignmentOptions.Right);
            Place(tag.rectTransform, new Vector2(1f, 0.5f), new Vector2(100f, 40f), new Vector2(-60f, 0f));

            view.recipeButtons[i] = rowButton;
            view.recipeBackgrounds[i] = rowImage;
            view.recipeIcons[i] = icon;
            view.recipeNames[i] = name;
            view.recipeTags[i] = tag;
        }

        // ---- Lưới chế tạo 3x3 (phải) ----
        RectTransform craftArea = NewRect("CraftArea", panelRect, new Vector2(1f, 0.5f), new Vector2(680f, 600f), new Vector2(-380f, -20f));
        float cellSize = 104f;
        Vector2 gridOrigin = new Vector2(-230f, 150f);

        for (int i = 0; i < GridSize; i++)
        {
            int x = i % 3;
            int y = i / 3;
            Vector2 position = gridOrigin + new Vector2(x * cellSize, -y * cellSize);

            Image cell = NewImage("GridCell_" + i, craftArea, new Vector2(0.5f, 0.5f), new Vector2(cellSize - 6f, cellSize - 6f), position);

            if (skin && skin.craftCell)
                ZimboHudSkin.Apply(cell, skin.craftCell, skin.panelScale);
            else
                cell.color = new Color(1f, 1f, 1f, 0.08f);

            Image icon = NewImage("Icon", (RectTransform)cell.transform, new Vector2(0.5f, 0.5f), new Vector2(64f, 64f), new Vector2(0f, 6f));
            icon.preserveAspect = true;

            TMP_Text amount = Label(ui, (RectTransform)cell.transform, string.Empty, style.smallFontSize * 0.72f, Color.white, TextAlignmentOptions.BottomRight);
            Place(amount.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(cellSize - 18f, cellSize - 14f), Vector2.zero);
            amount.outlineWidth = 0.25f;

            view.gridIcons[i] = icon;
            view.gridCounts[i] = amount;
        }

        // Dấu "=" của pack giữa lưới và ô kết quả.
        Image equal = NewImage("Equals", craftArea, new Vector2(0.5f, 0.5f), new Vector2(60f, 40f), new Vector2(110f, 46f));

        if (skin && skin.craftEqual)
        {
            equal.sprite = skin.craftEqual;
            equal.preserveAspect = true;
        }
        else
        {
            equal.color = new Color(1f, 1f, 1f, 0.6f);
        }

        Image resultCell = NewImage("ResultCell", craftArea, new Vector2(0.5f, 0.5f), new Vector2(140f, 140f), new Vector2(240f, 46f));

        if (skin && skin.craftCell)
            ZimboHudSkin.Apply(resultCell, skin.craftCell, skin.panelScale);
        else
            resultCell.color = new Color(1f, 1f, 1f, 0.1f);

        view.resultButton = resultCell.gameObject.AddComponent<Button>();
        view.resultButton.targetGraphic = resultCell;

        view.resultIcon = NewImage("Icon", (RectTransform)resultCell.transform, new Vector2(0.5f, 0.5f), new Vector2(92f, 92f), new Vector2(0f, 6f));
        view.resultIcon.preserveAspect = true;

        view.resultCount = Label(ui, (RectTransform)resultCell.transform, string.Empty, style.smallFontSize * 0.8f, Color.white, TextAlignmentOptions.BottomRight);
        Place(view.resultCount.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(120f, 124f), Vector2.zero);
        view.resultCount.outlineWidth = 0.25f;

        // ---- Thông tin + nút ----
        view.resultName = Label(ui, craftArea, "-", style.smallFontSize * 1.05f, style.titleColor, TextAlignmentOptions.Left);
        Place(view.resultName.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(620f, 44f), new Vector2(0f, -170f));

        view.resultDescription = Label(ui, craftArea, string.Empty, style.smallFontSize * 0.74f, style.mutedTextColor, TextAlignmentOptions.TopLeft);
        view.resultDescription.textWrappingMode = TextWrappingModes.Normal;
        Place(view.resultDescription.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(620f, 64f), new Vector2(0f, -224f));

        view.statusText = Label(ui, craftArea, string.Empty, style.smallFontSize * 0.78f, view.enoughColor, TextAlignmentOptions.Left);
        Place(view.statusText.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(380f, 44f), new Vector2(-140f, -280f));

        view.craftButton = ui.CreateButton(craftArea, "Craft", 240f, 64f);
        ApplyButtonSkin(skin, view.craftButton);
        RectTransform craftRect = (RectTransform)view.craftButton.transform;
        craftRect.anchorMin = craftRect.anchorMax = new Vector2(0.5f, 0.5f);
        craftRect.pivot = new Vector2(0.5f, 0.5f);
        craftRect.sizeDelta = new Vector2(240f, 64f);
        craftRect.anchoredPosition = new Vector2(200f, -280f);
        view.craftButtonLabel = view.craftButton.GetComponentInChildren<TMP_Text>(true);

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

    private static Image NewImage(string name, RectTransform parent, Vector2 anchor, Vector2 size, Vector2 position)
    {
        RectTransform rect = NewRect(name, parent, anchor, size, position);
        Image image = rect.gameObject.AddComponent<Image>();
        image.raycastTarget = false;
        return image;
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
        ZimboHudSkin.Apply(image, skin.button, ZimboHudSkin.ButtonScale);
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
