using System;
using System.Collections.Generic;
using System.Globalization;
using TMPro;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

/// <summary>
/// Bảng Admin / Sáng tạo (phím F2 hoặc lệnh /admin).
///
/// Tự dựng giao diện bằng code (không cần sửa Scene / Prefab).
/// Mọi nút đều gửi lệnh chat của ZimboAdmin, nên Server vẫn là nơi
/// kiểm tra quyền và thực thi. Các tab:
/// - Me: chế độ God / Vô hạn đạn / Xây tự do / Creative, XP, cấp, thẻ, tiền, hồi máu.
/// - Players: thao tác nhanh trên từng Player (dịch chuyển, hồi, giết, cấp quyền...).
/// - Items: tìm vật phẩm, tặng hoặc lấy với số lượng chọn.
/// - World: giờ, tốc độ thời gian, thời tiết, Blood Moon, PvP, hàng tiếp tế, lưu.
/// - Zimbo: triệu hồi theo loại, giết hàng loạt, bật/tắt sinh tự nhiên.
/// - Build: bật xây tự do, lấy nhanh các công trình.
/// - Console: gõ lệnh tự do và xem phản hồi.
/// </summary>
[DisallowMultipleComponent]
public sealed class ZimboAdminPanel : MonoBehaviour
{
    public const Key ToggleKey = Key.F2;

    private static ZimboAdminPanel instance;

    private static readonly Color PanelColor = new Color(0.06f, 0.055f, 0.06f, 0.96f);
    private static readonly Color HeaderColor = new Color(0.12f, 0.1f, 0.09f, 1f);
    private static readonly Color SectionColor = new Color(0.1f, 0.1f, 0.1f, 0.9f);
    private static readonly Color ButtonColor = new Color(0.22f, 0.27f, 0.18f, 1f);
    private static readonly Color DangerColor = new Color(0.45f, 0.16f, 0.14f, 1f);
    private static readonly Color ActiveColor = new Color(0.85f, 0.65f, 0.25f, 1f);
    private static readonly Color TextColor = new Color(0.93f, 0.91f, 0.84f, 1f);
    private static readonly Color MutedColor = new Color(0.62f, 0.6f, 0.53f, 1f);
    private static readonly Color OkColor = new Color(0.6f, 0.95f, 0.55f, 1f);
    private static readonly Color ErrorColor = new Color(1f, 0.5f, 0.42f, 1f);

    private Canvas canvas;
    private GameObject root;
    private TMP_FontAsset font;
    private bool open;
    private bool blockPushed;
    private bool typingBlockPushed;
    private TMP_InputField[] inputs = new TMP_InputField[0];
    private int closedFrame = -1;

    private RectTransform tabBar;
    private RectTransform targetBar;
    private RectTransform content;
    private TMP_Text statusText;
    private TMP_Text headerInfo;

    private readonly Dictionary<string, RectTransform> pages = new Dictionary<string, RectTransform>();
    private readonly Dictionary<string, Image> tabButtons = new Dictionary<string, Image>();
    private readonly List<Action> refreshers = new List<Action>();
    private string currentTab = "Me";

    // Người nhận lệnh: "me", "all" hoặc "#id".
    private string target = "me";
    private string rosterSignature = string.Empty;

    // Items
    private TMP_InputField itemSearch;
    private TMP_InputField itemAmount;
    private RectTransform itemList;
    private int itemCategory = -1;
    private string lastItemQuery;
    private int lastItemCategory = -2;
    private ZimboItemDatabase shownDatabase;

    // Players / Zimbo
    private RectTransform playerList;
    private RectTransform zimboTypeRow;
    private TMP_InputField zimboCount;
    private string zimboSignature;

    // Console
    private TMP_InputField consoleInput;
    private TMP_Text consoleLog;
    private readonly List<string> consoleLines = new List<string>();

    private float refreshTimer;

    /// <summary>Đang mở hoặc vừa đóng bằng Esc: Pause Menu không mở.</summary>
    public static bool BlocksPause => instance && (instance.open || instance.closedFrame == Time.frameCount);

    public static bool IsOpen => instance && instance.open;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        instance = null;
    }

    public static void Toggle()
    {
        ZimboAdmin.EnsureInstance();

        if (!instance)
            return;

        instance.SetOpen(!instance.open);
    }

    private void Awake()
    {
        if (instance && instance != this)
        {
            Destroy(this);
            return;
        }

        instance = this;
        ZimboAdmin.ReplyReceived += OnReply;
        ZimboAdmin.StateChanged += OnStateChanged;
    }

    private void OnDestroy()
    {
        ZimboAdmin.ReplyReceived -= OnReply;
        ZimboAdmin.StateChanged -= OnStateChanged;

        ReleaseBlocks();

        if (instance == this)
            instance = null;
    }

    // ==================================================
    // MỞ / ĐÓNG
    // ==================================================

    private void Update()
    {
        Keyboard keyboard = Keyboard.current;

        if (!open)
        {
            if (keyboard != null &&
                keyboard[ToggleKey].wasPressedThisFrame &&
                !(ZimboChatUI.Instance && ZimboChatUI.Instance.IsTyping) &&
                InWorld())
            {
                if (ZimboAdmin.LocalIsAdmin)
                    SetOpen(true);
                else
                    ZimboOnlineChat.ShowLocal("Admin panel: only the host or players given /op can open it.");
            }

            return;
        }

        if (!InWorld() || !ZimboAdmin.LocalIsAdmin)
        {
            SetOpen(false);
            return;
        }

        if (keyboard != null)
        {
            if (keyboard.escapeKey.wasPressedThisFrame)
            {
                SetOpen(false);
                return;
            }

            if (keyboard[ToggleKey].wasPressedThisFrame && !AnyInputFocused())
            {
                SetOpen(false);
                return;
            }

            if (consoleInput && consoleInput.isFocused &&
                (keyboard.enterKey.wasPressedThisFrame || keyboard.numpadEnterKey.wasPressedThisFrame))
            {
                SubmitConsole();
            }
        }

        SyncTypingBlock();
        refreshTimer -= Time.unscaledDeltaTime;

        if (refreshTimer <= 0f)
        {
            refreshTimer = 0.25f;
            Refresh();
        }
    }

    private static bool InWorld()
    {
        NetworkManager network = NetworkManager.Singleton;
        return network && network.IsListening && network.IsClient && network.LocalClient != null && network.LocalClient.PlayerObject;
    }

    private bool AnyInputFocused()
    {
        foreach (TMP_InputField field in inputs)
        {
            if (field && field.isFocused)
                return true;
        }

        return false;
    }

    /// <summary>Đang gõ vào ô nhập của bảng: khóa di chuyển để phím WASD không làm nhân vật chạy.</summary>
    private void SyncTypingBlock()
    {
        bool typing = open && AnyInputFocused();

        if (typing && !typingBlockPushed)
        {
            ZimboInputBindings.PushGameplayBlock();
            typingBlockPushed = true;
        }
        else if (!typing && typingBlockPushed)
        {
            ZimboInputBindings.PopGameplayBlock();
            typingBlockPushed = false;
        }
    }

    private void ReleaseBlocks()
    {
        if (blockPushed)
        {
            ZimboInputBindings.PopUiBlock();
            blockPushed = false;
        }

        if (typingBlockPushed)
        {
            ZimboInputBindings.PopGameplayBlock();
            typingBlockPushed = false;
        }
    }

    private void SetOpen(bool value)
    {
        if (value && !root)
            Build();

        if (open == value)
            return;

        open = value;

        if (root)
            root.SetActive(value);

        if (value)
        {
            EnsureEventSystem();

            // Bảng mở vẫn đi lại được; chỉ khóa di chuyển khi đang gõ vào ô nhập.
            if (!blockPushed)
            {
                ZimboInputBindings.PushUiBlock();
                blockPushed = true;
            }

            ZimboPanelGroup.Opened(this, () => SetOpen(false));
            rosterSignature = null;
            lastItemCategory = -2;
            zimboSignature = null;
            Refresh();
            ShowTab(currentTab);
        }
        else
        {
            closedFrame = Time.frameCount;

            ReleaseBlocks();

            ZimboPanelGroup.Closed(this);

            if (EventSystem.current)
                EventSystem.current.SetSelectedGameObject(null);
        }
    }

    private static void EnsureEventSystem()
    {
        if (EventSystem.current || FindFirstObjectByType<EventSystem>())
            return;

        GameObject go = new GameObject("EventSystem (Admin)");
        go.AddComponent<EventSystem>();
        go.AddComponent<InputSystemUIInputModule>();
        DontDestroyOnLoad(go);
    }

    private void OnStateChanged()
    {
        if (open)
            refreshTimer = 0f;
    }

    private void OnReply(string text, bool ok)
    {
        foreach (string line in text.Split('\n'))
            consoleLines.Add((ok ? "<color=#A6F28C>" : "<color=#FF8A70>") + Escape(line) + "</color>");

        if (consoleLines.Count > 80)
            consoleLines.RemoveRange(0, consoleLines.Count - 80);

        if (consoleLog)
            consoleLog.text = string.Join("\n", consoleLines);

        if (statusText)
        {
            string first = text.Split('\n')[0];
            statusText.text = first;
            statusText.color = ok ? OkColor : ErrorColor;
        }
    }

    private static string Escape(string text)
    {
        return (text ?? string.Empty).Replace("<", "‹").Replace(">", "›");
    }

    private void Run(string command)
    {
        consoleLines.Add("<color=#9C9A8E>> /" + Escape(command) + "</color>");
        ZimboAdmin.SendCommand(command);
    }

    private string TargetLabel()
    {
        if (target == "me")
            return "Me";

        if (target == "all")
            return "Everyone";

        return ulong.TryParse(target.Substring(1), out ulong id) ? ZimboOnlineChat.NameOf(id) : target;
    }

    // ==================================================
    // DỰNG GIAO DIỆN
    // ==================================================

    private void Build()
    {
        // Font pixel chung của game (pixelpro-2p); thiếu Skin mới lấy font có sẵn / mặc định.
        ZimboHudSkin hudSkin = ZimboHudSkin.Load();
        font = hudSkin ? hudSkin.damageFont : null;

        if (!font)
        {
            TextMeshProUGUI existing = FindFirstObjectByType<TextMeshProUGUI>(FindObjectsInactive.Include);
            font = existing && existing.font ? existing.font : TMP_Settings.defaultFontAsset;
        }

        GameObject canvasObject = new GameObject("Zimbo Admin Canvas", typeof(RectTransform));
        canvasObject.transform.SetParent(transform, false);
        canvas = canvasObject.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 900;
        CanvasScaler scaler = canvasObject.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;
        canvasObject.AddComponent<GraphicRaycaster>();
        root = canvasObject;

        // Nền tối phía sau, bấm ra ngoài không làm gì (chặn bắn nhầm).
        RectTransform dim = NewRect("Dim", canvasObject.transform);
        Stretch(dim);
        dim.gameObject.AddComponent<Image>().color = new Color(0f, 0f, 0f, 0.35f);

        RectTransform panel = NewRect("Panel", canvasObject.transform);
        panel.anchorMin = panel.anchorMax = new Vector2(0.5f, 0.5f);
        panel.sizeDelta = new Vector2(1240f, 780f);
        panel.gameObject.AddComponent<Image>().color = PanelColor;
        Outline outline = panel.gameObject.AddComponent<Outline>();
        outline.effectColor = new Color(0.85f, 0.65f, 0.25f, 0.6f);
        outline.effectDistance = new Vector2(3f, -3f);

        VerticalLayoutGroup panelLayout = panel.gameObject.AddComponent<VerticalLayoutGroup>();
        panelLayout.padding = new RectOffset(16, 16, 12, 12);
        panelLayout.spacing = 10f;
        panelLayout.childControlWidth = panelLayout.childControlHeight = true;
        panelLayout.childForceExpandWidth = true;
        panelLayout.childForceExpandHeight = false;

        // Tiêu đề
        RectTransform header = Row(panel, 44f);
        header.gameObject.AddComponent<Image>().color = HeaderColor;
        HorizontalLayoutGroup headerLayout = header.GetComponent<HorizontalLayoutGroup>();
        headerLayout.padding = new RectOffset(12, 8, 4, 4);
        Text(header, "ADMIN / CREATIVE", 26, ActiveColor, 360f);
        headerInfo = Text(header, string.Empty, 18, MutedColor, -1f);
        headerInfo.alignment = TextAlignmentOptions.MidlineRight;
        Button(header, "X  [F2]", () => SetOpen(false), DangerColor, 120f);

        // Tab
        tabBar = Row(panel, 40f);

        foreach (string tab in new[] { "Me", "Players", "Items", "World", "Zimbo", "Build", "Console" })
        {
            string name = tab;
            Button button = Button(tabBar, tab, () => ShowTab(name), ButtonColor, 150f);
            tabButtons[tab] = button.GetComponent<Image>();
        }

        // Người nhận
        targetBar = Row(panel, 38f);

        // Nội dung
        content = NewRect("Content", panel);
        LayoutElement contentLayout = content.gameObject.AddComponent<LayoutElement>();
        contentLayout.flexibleHeight = 1f;
        contentLayout.minHeight = 400f;

        BuildMePage();
        BuildPlayersPage();
        BuildItemsPage();
        BuildWorldPage();
        BuildZimboPage();
        BuildBuildPage();
        BuildConsolePage();

        // Thanh trạng thái
        RectTransform status = Row(panel, 34f);
        status.gameObject.AddComponent<Image>().color = SectionColor;
        status.GetComponent<HorizontalLayoutGroup>().padding = new RectOffset(10, 10, 2, 2);
        statusText = Text(status, "Ready. Commands also work in chat: type /help", 18, MutedColor, -1f);

        inputs = root.GetComponentsInChildren<TMP_InputField>(true);
        root.SetActive(false);
    }

    private RectTransform Page(string name)
    {
        RectTransform page = NewRect(name, content);
        Stretch(page);
        VerticalLayoutGroup layout = page.gameObject.AddComponent<VerticalLayoutGroup>();
        layout.spacing = 8f;
        layout.childControlWidth = layout.childControlHeight = true;
        layout.childForceExpandWidth = true;
        layout.childForceExpandHeight = false;
        pages[name] = page;
        page.gameObject.SetActive(false);
        return page;
    }

    private void ShowTab(string name)
    {
        currentTab = name;

        foreach (KeyValuePair<string, RectTransform> page in pages)
            page.Value.gameObject.SetActive(page.Key == name);

        foreach (KeyValuePair<string, Image> tab in tabButtons)
            tab.Value.color = tab.Key == name ? ActiveColor : ButtonColor;

        // Tab không dùng người nhận: ẩn thanh chọn.
        if (targetBar)
            targetBar.gameObject.SetActive(name != "World" && name != "Console" && name != "Players");

        refreshTimer = 0f;
    }

    // ---------- Me ----------

    private void BuildMePage()
    {
        RectTransform page = Page("Me");

        Section(page, "Modes (applied to the selected target)");
        RectTransform modes = Row(page, 46f);
        ModeButton(modes, "God", "god", ZimboAdminFlags.God);
        ModeButton(modes, "Infinite ammo", "ammo", ZimboAdminFlags.InfiniteAmmo);
        ModeButton(modes, "Free build", "freebuild", ZimboAdminFlags.FreeBuild);
        ModeButton(modes, "Creative (all)", "creative", ZimboAdminFlags.Creative);
        ModeButton(modes, "Zimbo ignore me", "notarget", ZimboAdminFlags.NoTarget);
        Text(page, "God: no damage, no hunger/thirst.  Free build: place anywhere without items (B).  Zimbo ignore: Zimbo do not chase or attack.  Highlighted = active on you.", 16, MutedColor, -1f);

        Section(page, "Health");
        RectTransform health = Row(page, 46f);
        Button(health, "Heal + feed", () => Run("heal " + target), ButtonColor, 200f);
        Button(health, "Feed", () => Run("feed " + target), ButtonColor, 140f);
        Button(health, "Revive", () => Run("revive " + target), ButtonColor, 140f);
        Button(health, "Kill", () => Run("kill " + target), DangerColor, 140f);

        Section(page, "Progression");
        RectTransform xp = Row(page, 46f);
        Text(xp, "XP", 20, TextColor, 110f);
        foreach (int amount in new[] { 100, 500, 1000, 5000 })
        {
            int value = amount;
            Button(xp, "+" + amount, () => Run("xp " + value + " " + target), ButtonColor, 120f);
        }

        RectTransform level = Row(page, 46f);
        Text(level, "Level", 20, TextColor, 110f);
        TMP_InputField levelInput = Input(level, "10", 120f, TMP_InputField.ContentType.IntegerNumber);
        Button(level, "Set level", () => Run("level " + Num(levelInput, 1) + " " + target), ButtonColor, 160f);
        Text(level, "Upgrade cards", 20, TextColor, 190f);
        TMP_InputField cardInput = Input(level, "1", 100f, TMP_InputField.ContentType.IntegerNumber);
        Button(level, "Give card picks", () => Run("cards " + Num(cardInput, 1) + " " + target), ButtonColor, 220f);

        RectTransform money = Row(page, 46f);
        Text(money, "Money", 20, TextColor, 110f);
        foreach (int amount in new[] { 100, 1000, 10000 })
        {
            int value = amount;
            Button(money, "+$" + amount, () => Run("money " + value + " " + target), ButtonColor, 140f);
        }
    }

    private void ModeButton(RectTransform row, string label, string command, ZimboAdminFlags flag)
    {
        Button button = Button(row, label, () => Run(command + " " + target), ButtonColor, 230f);
        Image image = button.GetComponent<Image>();
        refreshers.Add(() => image.color = (ZimboAdmin.LocalFlags & flag) == flag ? ActiveColor : ButtonColor);
    }

    // ---------- Players ----------

    private void BuildPlayersPage()
    {
        RectTransform page = Page("Players");
        RectTransform top = Row(page, 44f);
        Button(top, "Bring everyone to me", () => Run("bring all"), ButtonColor, 260f);
        Button(top, "Heal everyone", () => Run("heal all"), ButtonColor, 200f);
        Button(top, "List admins", () => Run("admins"), ButtonColor, 180f);
        Text(top, "Toggle buttons switch the mode on/off for that player.", 16, MutedColor, -1f);
        playerList = ScrollList(page);
    }

    private void RebuildPlayers()
    {
        Clear(playerList);
        NetworkManager network = NetworkManager.Singleton;

        if (!network)
            return;

        List<ulong> ids = new List<ulong>(ZimboOnlineChat.Roster.Keys);
        ids.Sort();

        foreach (ulong id in ids)
        {
            string token = id == network.LocalClientId ? "me" : "#" + id;
            RectTransform row = Row(playerList, 44f);
            row.gameObject.AddComponent<Image>().color = SectionColor;
            row.GetComponent<HorizontalLayoutGroup>().padding = new RectOffset(8, 8, 3, 3);
            TMP_Text name = Text(row, "#" + id + "  " + Escape(ZimboOnlineChat.NameOf(id)) + (token == "me" ? "  (you)" : string.Empty), 20, ZimboChatUI.NameColor(id), 150f);
            name.overflowMode = TextOverflowModes.Ellipsis;

            if (token != "me")
            {
                Button(row, "Go to", () => Run("tp " + token), ButtonColor, 80f);
                Button(row, "Bring", () => Run("bring " + token), ButtonColor, 80f);
            }

            Button(row, "Heal", () => Run("heal " + token), ButtonColor, 70f);
            Button(row, "God", () => Run("god " + token), ButtonColor, 70f);
            Button(row, "Ammo", () => Run("ammo " + token), ButtonColor, 80f);
            Button(row, "Build", () => Run("freebuild " + token), ButtonColor, 80f);
            Button(row, "Ignore", () => Run("notarget " + token), ButtonColor, 80f);
            Button(row, "+Card", () => Run("cards 1 " + token), ButtonColor, 80f);
            Button(row, "+Lvl", () => Run("xp 1000 " + token), ButtonColor, 60f);

            if (token != "me")
            {
                Button(row, "Op", () => Run("op " + token), ButtonColor, 60f);
                Button(row, "Deop", () => Run("deop " + token), ButtonColor, 70f);
            }

            Button(row, "Kill", () => Run("kill " + token), DangerColor, 70f);
            Button(row, "Items", () =>
            {
                target = token;
                rosterSignature = null;
                ShowTab("Items");
            }, ButtonColor, 70f);
        }
    }

    // ---------- Items ----------

    private void BuildItemsPage()
    {
        RectTransform page = Page("Items");

        RectTransform search = Row(page, 44f);
        Text(search, "Search", 20, TextColor, 90f);
        itemSearch = Input(search, "name or id...", 300f, TMP_InputField.ContentType.Standard);
        Text(search, "Amount", 20, TextColor, 100f);
        itemAmount = Input(search, "1", 100f, TMP_InputField.ContentType.IntegerNumber);
        itemAmount.text = "1";

        foreach (int amount in new[] { 1, 10, 25, 100 })
        {
            int value = amount;
            Button(search, amount.ToString(CultureInfo.InvariantCulture), () => itemAmount.text = value.ToString(CultureInfo.InvariantCulture), ButtonColor, 70f);
        }

        Button(search, "Clear inventory", () => Run("clearinv " + target), DangerColor, 200f);

        RectTransform categories = Row(page, 40f);
        CategoryButton(categories, "All", -1);
        CategoryButton(categories, "Firearms", (int)ZimboItemCategory.Firearm);
        CategoryButton(categories, "Melee", (int)ZimboItemCategory.MeleeWeapon);
        CategoryButton(categories, "Tools", (int)ZimboItemCategory.Tool);
        CategoryButton(categories, "Consumables", (int)ZimboItemCategory.Consumable);
        CategoryButton(categories, "Materials", (int)ZimboItemCategory.Material);

        itemList = ScrollList(page);
    }

    private void CategoryButton(RectTransform row, string label, int category)
    {
        Button button = Button(row, label, () => itemCategory = category, ButtonColor, 165f);
        Image image = button.GetComponent<Image>();
        refreshers.Add(() => image.color = itemCategory == category ? ActiveColor : ButtonColor);
    }

    private static ZimboItemDatabase LocalDatabase()
    {
        NetworkManager network = NetworkManager.Singleton;
        NetworkObject player = network && network.LocalClient != null ? network.LocalClient.PlayerObject : null;
        ZimboOnlineInventory inventory = player ? player.GetComponent<ZimboOnlineInventory>() : null;
        return inventory ? inventory.Database : null;
    }

    private void RefreshItems()
    {
        ZimboItemDatabase database = LocalDatabase();
        string query = itemSearch ? itemSearch.text.Trim().ToLowerInvariant() : string.Empty;

        if (database == shownDatabase && query == lastItemQuery && itemCategory == lastItemCategory)
            return;

        shownDatabase = database;
        lastItemQuery = query;
        lastItemCategory = itemCategory;
        Clear(itemList);

        if (!database)
        {
            Text(itemList, "Item database is not ready.", 18, MutedColor, -1f);
            return;
        }

        int shown = 0;

        foreach (ZimboItemDefinition item in database.Items)
        {
            if (!item)
                continue;

            if (itemCategory >= 0 && (int)item.Category != itemCategory)
                continue;

            if (query.Length > 0 &&
                item.ItemId.ToLowerInvariant().IndexOf(query, StringComparison.Ordinal) < 0 &&
                (item.DisplayName ?? string.Empty).ToLowerInvariant().IndexOf(query, StringComparison.Ordinal) < 0)
            {
                continue;
            }

            string id = item.ItemId;
            RectTransform row = Row(itemList, 48f);
            row.gameObject.AddComponent<Image>().color = SectionColor;
            row.GetComponent<HorizontalLayoutGroup>().padding = new RectOffset(8, 8, 3, 3);

            RectTransform iconRect = NewRect("Icon", row);
            LayoutElement iconLayout = iconRect.gameObject.AddComponent<LayoutElement>();
            iconLayout.preferredWidth = iconLayout.minWidth = 42f;
            Image icon = iconRect.gameObject.AddComponent<Image>();
            icon.sprite = item.Icon;
            icon.preserveAspect = true;
            icon.color = item.Icon ? Color.white : new Color(1f, 1f, 1f, 0.1f);

            TMP_Text label = Text(row, Escape(item.DisplayName), 20, TextColor, 320f);
            label.overflowMode = TextOverflowModes.Ellipsis;
            TMP_Text idText = Text(row, id + "  (" + item.Category + ", max " + item.MaxStack + ")", 16, MutedColor, -1f);
            idText.overflowMode = TextOverflowModes.Ellipsis;

            Button(row, "Give", () => Run("give " + id + " " + Num(itemAmount, 1) + " " + target), ButtonColor, 100f);
            Button(row, "Stack", () => Run("give " + id + " " + item.MaxStack + " " + target), ButtonColor, 100f);
            Button(row, "Take", () => Run("take " + id + " " + Num(itemAmount, 1) + " " + target), DangerColor, 90f);
            Button(row, "Take all", () => Run("take " + id + " all " + target), DangerColor, 120f);
            shown++;
        }

        if (shown == 0)
            Text(itemList, "No item matches.", 18, MutedColor, -1f);
    }

    // ---------- World ----------

    private void BuildWorldPage()
    {
        RectTransform page = Page("World");

        Section(page, "Time of day (time only moves forward)");
        TMP_Text clock = Text(page, "--", 22, ActiveColor, -1f);
        refreshers.Add(() =>
        {
            ZimboOnlineWorldTime time = ZimboOnlineWorldTime.Instance;
            string speed = ZimboAdmin.TimeScale <= 0f ? "frozen" : "x" + ZimboAdmin.TimeScale.ToString("0.##", CultureInfo.InvariantCulture);
            clock.text = time && time.IsReady
                ? time.FormattedTime + "   " + (time.IsBloodMoonNight ? "BLOOD MOON" : time.IsDaytime ? "Day" : "Night") + "   speed " + speed
                : "World time is not ready";
        });

        RectTransform jumps = Row(page, 44f);
        foreach (string mode in new[] { "dawn", "day", "noon", "dusk", "night", "midnight" })
        {
            string value = mode;
            Button(jumps, char.ToUpperInvariant(mode[0]) + mode.Substring(1), () => Run("time " + value), ButtonColor, 130f);
        }

        Button(jumps, "+1 h", () => Run("time add 1"), ButtonColor, 90f);
        Button(jumps, "+6 h", () => Run("time add 6"), ButtonColor, 90f);

        RectTransform setRow = Row(page, 44f);
        Text(setRow, "Set hour", 20, TextColor, 110f);
        TMP_InputField hour = Input(setRow, "08:00", 120f, TMP_InputField.ContentType.Standard);
        Button(setRow, "Go", () => Run("time set " + hour.text.Trim()), ButtonColor, 80f);
        Text(setRow, "Speed", 20, TextColor, 90f);

        foreach (float speed in new[] { 0f, 1f, 2f, 5f, 10f, 30f })
        {
            float value = speed;
            Button button = Button(setRow, value <= 0f ? "Freeze" : "x" + value, () => Run(value <= 0f ? "time freeze" : "time speed " + value.ToString(CultureInfo.InvariantCulture)), ButtonColor, 100f);
            Image image = button.GetComponent<Image>();
            refreshers.Add(() => image.color = Mathf.Approximately(ZimboAdmin.TimeScale, value) ? ActiveColor : ButtonColor);
        }

        Section(page, "Weather (for everyone)");
        RectTransform weather = Row(page, 44f);
        WeatherButton(weather, "Auto", "auto", -1);
        WeatherButton(weather, "Clear", "clear", (int)ZimboDayNightWeather.Weather.Clear);
        WeatherButton(weather, "Cloudy", "cloudy", (int)ZimboDayNightWeather.Weather.Cloudy);
        WeatherButton(weather, "Rain", "rain", (int)ZimboDayNightWeather.Weather.Rain);
        WeatherButton(weather, "Storm", "storm", (int)ZimboDayNightWeather.Weather.Storm);
        WeatherButton(weather, "Fog", "fog", (int)ZimboDayNightWeather.Weather.Fog);

        Section(page, "Events and server");
        RectTransform events = Row(page, 44f);
        Button(events, "Start Blood Moon", () => Run("bloodmoon start"), DangerColor, 220f);
        Button(events, "End Blood Moon", () => Run("bloodmoon end"), ButtonColor, 200f);
        Button(events, "Supply drop", () => Run("supplydrop"), ButtonColor, 170f);
        Button(events, "PvP ON", () => Run("pvp on"), ButtonColor, 120f);
        Button(events, "PvP OFF", () => Run("pvp off"), ButtonColor, 120f);
        Button(events, "Save world", () => Run("save"), ButtonColor, 160f);

        RectTransform announce = Row(page, 44f);
        Text(announce, "Announce", 20, TextColor, 120f);
        TMP_InputField message = Input(announce, "message to everyone...", -1f, TMP_InputField.ContentType.Standard);
        Button(announce, "Send", () =>
        {
            if (message.text.Trim().Length > 0)
                Run("announce \"" + message.text.Replace("\"", "'") + "\"");

            message.text = string.Empty;
        }, ButtonColor, 100f);
    }

    private void WeatherButton(RectTransform row, string label, string command, int value)
    {
        Button button = Button(row, label, () => Run("weather " + command), ButtonColor, 150f);
        Image image = button.GetComponent<Image>();
        refreshers.Add(() => image.color = ZimboAdmin.WeatherOverride == value ? ActiveColor : ButtonColor);
    }

    // ---------- Zimbo ----------

    private void BuildZimboPage()
    {
        RectTransform page = Page("Zimbo");

        Section(page, "Summon near the selected target");
        RectTransform countRow = Row(page, 44f);
        Text(countRow, "Count", 20, TextColor, 90f);
        zimboCount = Input(countRow, "5", 100f, TMP_InputField.ContentType.IntegerNumber);
        zimboCount.text = "5";

        foreach (int amount in new[] { 1, 5, 10, 25 })
        {
            int value = amount;
            Button(countRow, amount.ToString(CultureInfo.InvariantCulture), () => zimboCount.text = value.ToString(CultureInfo.InvariantCulture), ButtonColor, 70f);
        }

        zimboTypeRow = Row(page, 46f);

        Section(page, "Control");
        RectTransform control = Row(page, 46f);
        Button(control, "Kill all Zimbo", () => Run("killzimbo"), DangerColor, 220f);
        Button(control, "Kill within 25 m", () => Run("killzimbo 25"), DangerColor, 220f);
        Button spawnOn = Button(control, "Natural spawning ON", () => Run("spawning on"), ButtonColor, 250f);
        Button spawnOff = Button(control, "Natural spawning OFF", () => Run("spawning off"), ButtonColor, 250f);
        Image onImage = spawnOn.GetComponent<Image>();
        Image offImage = spawnOff.GetComponent<Image>();
        refreshers.Add(() =>
        {
            onImage.color = !ZimboAdmin.SpawningPaused ? ActiveColor : ButtonColor;
            offImage.color = ZimboAdmin.SpawningPaused ? ActiveColor : ButtonColor;
        });

        Text(page, "Blood Moon buffs apply to Zimbo summoned during a Blood Moon night.", 16, MutedColor, -1f);
    }

    private void RefreshZimboTypes()
    {
        List<string> types = new List<string>();
        ZimboOnlineWorldEnemySpawner spawner = FindFirstObjectByType<ZimboOnlineWorldEnemySpawner>();

        if (spawner)
            spawner.CopyEnemyTypeIds(types);

        string signature = string.Join("|", types);

        if (signature == zimboSignature)
            return;

        zimboSignature = signature;
        Clear(zimboTypeRow);
        Button(zimboTypeRow, "Random", () => Run("spawn random " + Num(zimboCount, 1) + " " + target), DangerColor, 160f);

        foreach (string type in types)
        {
            string value = type;
            Button(zimboTypeRow, Pretty(type), () => Run("spawn " + value + " " + Num(zimboCount, 1) + " " + target), DangerColor, 190f);
        }
    }

    private static string Pretty(string id)
    {
        string text = id.Replace('_', ' ').Replace('.', ' ');
        return text.Length > 0 ? char.ToUpperInvariant(text[0]) + text.Substring(1) : text;
    }

    // ---------- Build ----------

    private void BuildBuildPage()
    {
        RectTransform page = Page("Build");
        Section(page, "Free build: place anywhere, no items used (press B to open build mode)");

        RectTransform modes = Row(page, 46f);
        ModeButton(modes, "Free build", "freebuild", ZimboAdminFlags.FreeBuild);
        ModeButton(modes, "Creative (all)", "creative", ZimboAdminFlags.Creative);

        Section(page, "Give build pieces to the selected target");
        RectTransform list = ScrollList(page);
        ZimboBuildCatalog catalog = ZimboBuildCatalog.Load();

        if (!catalog)
        {
            Text(list, "Build catalog not found.", 18, MutedColor, -1f);
            return;
        }

        foreach (ZimboBuildCatalog.Piece piece in catalog.Pieces)
        {
            if (piece == null || !piece.item)
                continue;

            string id = piece.item.ItemId;
            RectTransform row = Row(list, 48f);
            row.gameObject.AddComponent<Image>().color = SectionColor;
            row.GetComponent<HorizontalLayoutGroup>().padding = new RectOffset(8, 8, 3, 3);

            RectTransform iconRect = NewRect("Icon", row);
            LayoutElement iconLayout = iconRect.gameObject.AddComponent<LayoutElement>();
            iconLayout.preferredWidth = iconLayout.minWidth = 42f;
            Image icon = iconRect.gameObject.AddComponent<Image>();
            icon.sprite = piece.item.Icon;
            icon.preserveAspect = true;
            icon.color = piece.item.Icon ? Color.white : new Color(1f, 1f, 1f, 0.1f);

            Text(row, Escape(string.IsNullOrEmpty(piece.displayName) ? piece.item.DisplayName : piece.displayName), 20, TextColor, 360f);
            Text(row, "HP " + piece.maxHealth.ToString("0", CultureInfo.InvariantCulture) + (piece.defense != ZimboDefenseKind.None ? "  " + piece.defense : string.Empty), 16, MutedColor, -1f);
            Button(row, "+1", () => Run("give " + id + " 1 " + target), ButtonColor, 80f);
            Button(row, "+10", () => Run("give " + id + " 10 " + target), ButtonColor, 80f);
            Button(row, "+50", () => Run("give " + id + " 50 " + target), ButtonColor, 80f);
        }
    }

    // ---------- Console ----------

    private void BuildConsolePage()
    {
        RectTransform page = Page("Console");
        RectTransform row = Row(page, 44f);
        Text(row, "/", 24, ActiveColor, 24f);
        consoleInput = Input(row, "give rifle 1 me   |   time noon   |   spawn 10   |   help", -1f, TMP_InputField.ContentType.Standard);
        Button(row, "Run", SubmitConsole, ButtonColor, 100f);
        Button(row, "Help", () => Run("help"), ButtonColor, 100f);

        RectTransform list = ScrollList(page);
        consoleLog = Text(list, string.Empty, 18, TextColor, -1f);
        consoleLog.richText = true;
        consoleLog.textWrappingMode = TextWrappingModes.Normal;
        consoleLog.alignment = TextAlignmentOptions.TopLeft;
    }

    private void SubmitConsole()
    {
        if (!consoleInput)
            return;

        string text = consoleInput.text.Trim();

        if (text.Length == 0)
            return;

        if (text[0] == '/')
            text = text.Substring(1);

        Run(text);
        consoleInput.text = string.Empty;
        consoleInput.ActivateInputField();
    }

    // ---------- Người nhận ----------

    private void RefreshTargets()
    {
        NetworkManager network = NetworkManager.Singleton;

        if (!network)
            return;

        List<ulong> ids = new List<ulong>(ZimboOnlineChat.Roster.Keys);
        ids.Sort();
        string signature = target + ":" + network.LocalClientId + ":";

        foreach (ulong id in ids)
            signature += id + "=" + ZimboOnlineChat.NameOf(id) + ";";

        if (signature == rosterSignature)
            return;

        rosterSignature = signature;

        // Người nhận cũ đã rời World: quay về bản thân.
        if (target.StartsWith("#") && ulong.TryParse(target.Substring(1), out ulong targetId) && !ids.Contains(targetId))
            target = "me";

        Clear(targetBar);
        Text(targetBar, "Target:", 20, MutedColor, 100f);
        TargetButton("Me", "me");
        TargetButton("Everyone", "all");

        foreach (ulong id in ids)
        {
            if (id != network.LocalClientId)
                TargetButton(ZimboOnlineChat.NameOf(id), "#" + id);
        }

        if (playerList)
            RebuildPlayers();
    }

    private void TargetButton(string label, string token)
    {
        Button button = Button(targetBar, Escape(label), () =>
        {
            target = token;
            rosterSignature = null;
        }, target == token ? ActiveColor : ButtonColor, 170f);

        button.GetComponentInChildren<TMP_Text>().overflowMode = TextOverflowModes.Ellipsis;
    }

    private void Refresh()
    {
        if (!root || !open)
            return;

        RefreshTargets();

        if (currentTab == "Items")
            RefreshItems();

        if (currentTab == "Zimbo")
            RefreshZimboTypes();

        foreach (Action refresher in refreshers)
            refresher();

        if (headerInfo)
        {
            NetworkManager network = NetworkManager.Singleton;
            string role = network && network.IsHost ? "Host" : "Admin";
            headerInfo.text = role + "  |  target: " + Escape(TargetLabel()) + "  |  chat: /help";
        }
    }

    // ==================================================
    // HÀM DỰNG UI
    // ==================================================

    private static int Num(TMP_InputField field, int fallback)
    {
        return field && int.TryParse(field.text.Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out int value) && value > 0
            ? value
            : fallback;
    }

    private static RectTransform NewRect(string name, Transform parent)
    {
        GameObject go = new GameObject(name, typeof(RectTransform));
        go.layer = 5; // UI
        RectTransform rect = (RectTransform)go.transform;
        rect.SetParent(parent, false);
        return rect;
    }

    private static void Stretch(RectTransform rect)
    {
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = rect.offsetMax = Vector2.zero;
    }

    private static void Clear(RectTransform parent)
    {
        if (!parent)
            return;

        for (int i = parent.childCount - 1; i >= 0; i--)
            Destroy(parent.GetChild(i).gameObject);

        parent.DetachChildren();
    }

    private static RectTransform Row(Transform parent, float height)
    {
        RectTransform row = NewRect("Row", parent);
        HorizontalLayoutGroup layout = row.gameObject.AddComponent<HorizontalLayoutGroup>();
        layout.spacing = 6f;
        layout.childAlignment = TextAnchor.MiddleLeft;
        layout.childControlWidth = layout.childControlHeight = true;
        layout.childForceExpandWidth = false;
        layout.childForceExpandHeight = true;
        LayoutElement element = row.gameObject.AddComponent<LayoutElement>();
        element.minHeight = element.preferredHeight = height;
        return row;
    }

    private void Section(Transform parent, string title)
    {
        TMP_Text text = Text(parent, title.ToUpperInvariant(), 18, ActiveColor, -1f);
        text.GetComponent<LayoutElement>().minHeight = 26f;
    }

    private TMP_Text Text(Transform parent, string value, float size, Color color, float width)
    {
        RectTransform rect = NewRect("Text", parent);
        TextMeshProUGUI text = rect.gameObject.AddComponent<TextMeshProUGUI>();
        text.font = font;
        text.text = value;
        text.fontSize = size;
        text.color = color;
        text.alignment = TextAlignmentOptions.MidlineLeft;
        text.textWrappingMode = TextWrappingModes.NoWrap;
        text.raycastTarget = false;

        LayoutElement element = rect.gameObject.AddComponent<LayoutElement>();

        if (width > 0f)
            element.preferredWidth = element.minWidth = width;
        else
            element.flexibleWidth = 1f;

        element.minHeight = size + 8f;
        return text;
    }

    private Button Button(Transform parent, string label, Action onClick, Color color, float width)
    {
        RectTransform rect = NewRect("Button", parent);
        Image image = rect.gameObject.AddComponent<Image>();
        image.color = color;

        Button button = rect.gameObject.AddComponent<Button>();
        ColorBlock colors = button.colors;
        colors.normalColor = Color.white;
        colors.highlightedColor = new Color(1.25f, 1.25f, 1.15f, 1f);
        colors.pressedColor = new Color(0.75f, 0.75f, 0.7f, 1f);
        colors.selectedColor = Color.white;
        colors.colorMultiplier = 1.3f;
        button.colors = colors;
        button.onClick.AddListener(() =>
        {
            ZimboSfx.PlayUi(ZimboSfx.Kind.Click);
            onClick?.Invoke();

            // Bỏ chọn để phím Space/Enter không bấm lại nút.
            if (EventSystem.current)
                EventSystem.current.SetSelectedGameObject(null);
        });

        LayoutElement element = rect.gameObject.AddComponent<LayoutElement>();
        element.preferredWidth = element.minWidth = width;

        TMP_Text text = Text(rect, label, 19, TextColor, -1f);
        text.alignment = TextAlignmentOptions.Center;
        Stretch((RectTransform)text.transform);
        Destroy(text.GetComponent<LayoutElement>());

        return button;
    }

    private TMP_InputField Input(Transform parent, string placeholder, float width, TMP_InputField.ContentType type)
    {
        RectTransform rect = NewRect("Input", parent);
        rect.gameObject.SetActive(false);
        Image background = rect.gameObject.AddComponent<Image>();
        background.color = new Color(0.02f, 0.02f, 0.02f, 0.9f);

        RectTransform area = NewRect("Text Area", rect);
        Stretch(area);
        area.offsetMin = new Vector2(8f, 2f);
        area.offsetMax = new Vector2(-8f, -2f);
        area.gameObject.AddComponent<RectMask2D>();

        RectTransform placeholderRect = NewRect("Placeholder", area);
        Stretch(placeholderRect);
        TextMeshProUGUI placeholderText = placeholderRect.gameObject.AddComponent<TextMeshProUGUI>();
        placeholderText.font = font;
        placeholderText.text = placeholder;
        placeholderText.fontSize = 18f;
        placeholderText.color = new Color(MutedColor.r, MutedColor.g, MutedColor.b, 0.6f);
        placeholderText.alignment = TextAlignmentOptions.MidlineLeft;
        placeholderText.textWrappingMode = TextWrappingModes.NoWrap;

        RectTransform textRect = NewRect("Text", area);
        Stretch(textRect);
        TextMeshProUGUI text = textRect.gameObject.AddComponent<TextMeshProUGUI>();
        text.font = font;
        text.fontSize = 20f;
        text.color = TextColor;
        text.alignment = TextAlignmentOptions.MidlineLeft;
        text.textWrappingMode = TextWrappingModes.NoWrap;
        text.richText = false;

        TMP_InputField field = rect.gameObject.AddComponent<TMP_InputField>();
        field.textViewport = area;
        field.textComponent = text;
        field.placeholder = placeholderText;
        field.fontAsset = font;
        field.pointSize = 20f;
        field.contentType = type;
        field.lineType = TMP_InputField.LineType.SingleLine;
        field.characterLimit = ZimboAdmin.MaxCommandLength;
        field.richText = false;

        LayoutElement element = rect.gameObject.AddComponent<LayoutElement>();

        if (width > 0f)
            element.preferredWidth = element.minWidth = width;
        else
            element.flexibleWidth = 1f;

        rect.gameObject.SetActive(true);
        return field;
    }

    private static RectTransform ScrollList(Transform parent)
    {
        RectTransform scrollRect = NewRect("Scroll", parent);
        scrollRect.gameObject.AddComponent<Image>().color = new Color(0f, 0f, 0f, 0.25f);
        LayoutElement element = scrollRect.gameObject.AddComponent<LayoutElement>();
        element.flexibleHeight = 1f;
        element.minHeight = 160f;

        RectTransform viewport = NewRect("Viewport", scrollRect);
        Stretch(viewport);
        viewport.gameObject.AddComponent<RectMask2D>();
        Image viewportImage = viewport.gameObject.AddComponent<Image>();
        viewportImage.color = new Color(0f, 0f, 0f, 0.01f);

        RectTransform list = NewRect("List", viewport);
        list.anchorMin = new Vector2(0f, 1f);
        list.anchorMax = new Vector2(1f, 1f);
        list.pivot = new Vector2(0.5f, 1f);
        list.offsetMin = list.offsetMax = Vector2.zero;

        VerticalLayoutGroup layout = list.gameObject.AddComponent<VerticalLayoutGroup>();
        layout.padding = new RectOffset(6, 6, 6, 6);
        layout.spacing = 4f;
        layout.childControlWidth = layout.childControlHeight = true;
        layout.childForceExpandWidth = true;
        layout.childForceExpandHeight = false;
        ContentSizeFitter fitter = list.gameObject.AddComponent<ContentSizeFitter>();
        fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

        ScrollRect scroll = scrollRect.gameObject.AddComponent<ScrollRect>();
        scroll.viewport = viewport;
        scroll.content = list;
        scroll.horizontal = false;
        scroll.vertical = true;
        scroll.movementType = ScrollRect.MovementType.Clamped;
        scroll.scrollSensitivity = 40f;

        return list;
    }
}
