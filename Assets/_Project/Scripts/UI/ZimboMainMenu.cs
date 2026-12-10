using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

/// <summary>
/// Menu chính (Scene ZimboMainMenu, scene đầu tiên của game),
/// cơ chế giống Minecraft:
///
/// - Play: danh sách World trên máy này. Chọn World cũ hoặc
///   tạo World mới (Seed ngẫu nhiên), xóa World (có xác nhận).
///   Vào World = chạy Host: máy này vừa là Server vừa có
///   Player để điều khiển. Bật "Friends Can Join: Online" để
///   bạn bè vào qua Internet bằng Join Code (Unity Relay).
/// - Multiplayer: vào World của bạn bè bằng Join Code (Relay).
/// - Settings: tên người chơi (lưu trên máy) và gán phím.
/// - Quit Game: thoát (có xác nhận).
///
/// Prefab: Assets/_Project/Prefabs/UI/PF_ZimboMainMenu.prefab
/// (tạo bằng Tools/Zimbo/Menu/Tạo Menu (Scene + Prefab)).
/// </summary>
[DisallowMultipleComponent]
public sealed class ZimboMainMenu : MonoBehaviour
{
    [Header("1. Phiên chơi")]

    [Tooltip("Số người chơi tối đa trong World của bạn (gồm bạn).")]
    [SerializeField]
    [Range(2, 16)]
    private int maxPlayers = 8;

    [Tooltip(
        "Port UDP khi World chỉ mở trong mạng LAN " +
        "(tắt Online hoặc Unity Relay lỗi)."
    )]
    [SerializeField]
    private ushort lanPort = 7777;

    [Tooltip("Chữ phiên bản ở góc dưới trái.")]
    [SerializeField]
    private string versionLabel = "Zimbo.exe v0.1";

    [Tooltip("Thời gian giữa hai lần bấm để tính là nhấp đúp (giây).")]
    [SerializeField]
    [Min(0.1f)]
    private float doubleClickTime = 0.35f;

    [Header("2. Màn hình")]

    [SerializeField] private GameObject titleScreen;
    [SerializeField] private GameObject worldsScreen;
    [SerializeField] private GameObject multiplayerScreen;
    [SerializeField] private GameObject settingsScreen;
    [SerializeField] private GameObject loadingScreen;
    [SerializeField] private ZimboKeyBindingPanel controlsPanel;
    [SerializeField] private ZimboMenuDialog dialog;

    [Header("3. Màn hình chính")]

    [SerializeField] private Button playButton;
    [SerializeField] private Button multiplayerButton;
    [SerializeField] private Button settingsButton;
    [SerializeField] private Button quitButton;
    [SerializeField] private TMP_Text titleStatusText;
    [SerializeField] private TMP_Text versionText;
    [SerializeField] private TMP_Text playerNameText;

    [Header("4. Select World")]

    [SerializeField] private RectTransform worldListContent;
    [SerializeField] private TMP_Text worldEmptyText;
    [SerializeField] private Button onlineToggleButton;
    [SerializeField] private Button playWorldButton;
    [SerializeField] private Button createWorldButton;
    [SerializeField] private Button deleteWorldButton;
    [SerializeField] private Button worldsBackButton;
    [SerializeField] private TMP_Text worldStatusText;

    [Tooltip(
        "Mẫu nút một dòng World (ẩn). Menu nhân bản mẫu này " +
        "cho từng World."
    )]
    [SerializeField]
    private Button worldItemTemplate;

    [Header("5. Multiplayer")]

    [SerializeField] private TMP_InputField joinCodeField;
    [SerializeField] private Button joinCodeButton;
    [SerializeField] private TMP_InputField addressField;
    [SerializeField] private TMP_InputField portField;
    [SerializeField] private Button directConnectButton;
    [SerializeField] private Button multiplayerBackButton;
    [SerializeField] private TMP_Text multiplayerStatusText;

    [Header("6. Settings")]

    [SerializeField] private TMP_InputField playerNameField;
    [SerializeField] private Button controlsButton;
    [SerializeField] private Button settingsBackButton;
    [SerializeField] private TMP_Text settingsStatusText;

    [Header("7. Loading")]

    [SerializeField] private TMP_Text loadingTitleText;
    [SerializeField] private TMP_Text loadingStatusText;

    [Header("8. Màu")]

    [SerializeField] private Color worldItemColor = Color.white;
    [SerializeField] private Color worldSelectedColor = new Color(1f, 0.82f, 0.45f, 1f);
    [SerializeField] private Color worldDetailColor = new Color(0.6f, 0.58f, 0.51f, 1f);

    private readonly List<ZimboWorldInfo> worlds = new List<ZimboWorldInfo>();

    private string selectedWorldId = string.Empty;
    private string lastClickedWorldId = string.Empty;
    private float lastClickTime;
    private bool launching;

    // ==================================================
    // VÒNG ĐỜI
    // ==================================================

    private void Awake()
    {
        playButton.onClick.AddListener(() => ShowScreen(worldsScreen));
        multiplayerButton.onClick.AddListener(() => ShowScreen(multiplayerScreen));
        settingsButton.onClick.AddListener(() => ShowScreen(settingsScreen));
        quitButton.onClick.AddListener(OnQuitClicked);

        onlineToggleButton.onClick.AddListener(OnOnlineToggleClicked);
        playWorldButton.onClick.AddListener(OnPlayWorldClicked);
        createWorldButton.onClick.AddListener(OnCreateWorldClicked);
        deleteWorldButton.onClick.AddListener(OnDeleteWorldClicked);
        worldsBackButton.onClick.AddListener(() => ShowScreen(titleScreen));

        joinCodeButton.onClick.AddListener(OnJoinCodeClicked);
        multiplayerBackButton.onClick.AddListener(() => ShowScreen(titleScreen));

        playerNameField.onValueChanged.AddListener(OnPlayerNameEdited);
        controlsButton.onClick.AddListener(OpenControls);
        settingsBackButton.onClick.AddListener(OnSettingsBackClicked);

        controlsPanel.SetDialog(dialog);
        controlsPanel.BackRequested += () => ShowScreen(settingsScreen);

        joinCodeField.onValueChanged.AddListener(value =>
        {
            string upper = value.ToUpperInvariant();

            if (upper != value)
                joinCodeField.SetTextWithoutNotify(upper);
        });

        joinCodeField.onSubmit.AddListener(_ => OnJoinCodeClicked());

        worldItemTemplate.gameObject.SetActive(false);

        ZimboMenuUIBuilder.SetButtonLabel(playButton, "Offline");
        ZimboMenuUIBuilder.SetButtonLabel(multiplayerButton, "Online");

        // Âm lượng Nhạc / Hiệu ứng trong Settings (cùng giá trị với menu tạm dừng).
        if (controlsButton)
        {
            int index = controlsButton.transform.GetSiblingIndex();
            ZimboAudioSettingsUI.Create(controlsButton, ZimboAudioSettingsUI.Channel.Music, index);
            ZimboAudioSettingsUI.Create(controlsButton, ZimboAudioSettingsUI.Channel.Sound, index + 1);
        }

        // Chuyển cảnh mượt cho từng màn hình (mờ vào, trượt lên, nút xuất hiện so le).
        foreach (GameObject screen in new[] { titleScreen, worldsScreen, multiplayerScreen, settingsScreen, loadingScreen })
        {
            if (screen && !screen.GetComponent<ZimboMenuTransition>())
                screen.AddComponent<ZimboMenuTransition>();
        }

        // Chữ trên nút luôn vừa khung ở mọi độ phân giải (tự co, không bị cắt).
        foreach (Button button in new[]
                 {
                     playButton, multiplayerButton, settingsButton, quitButton, onlineToggleButton,
                     playWorldButton, createWorldButton, deleteWorldButton, worldsBackButton,
                     joinCodeButton, multiplayerBackButton, controlsButton, settingsBackButton
                 })
        {
            if (button)
                ZimboUIFit.FitLabel(button.GetComponentInChildren<TMPro.TMP_Text>(true), 12f);
        }
    }

    private void Start()
    {
        ZimboInputBindings.ClearGameplayBlocks();

        versionText.text = versionLabel;

        joinCodeField.text = ZimboPlayerSettings.LastJoinCode;
        HideDirectConnect();

        RefreshPlayerName();

        titleStatusText.text = ZimboMenuSession.MainMenuMessage;
        ZimboMenuSession.MainMenuMessage = string.Empty;

        ShowScreen(titleScreen);
    }

    private void Update()
    {
        Keyboard keyboard = Keyboard.current;

        if (keyboard == null ||
            !keyboard.escapeKey.wasPressedThisFrame ||
            launching)
        {
            return;
        }

        if (controlsPanel.HandleEscape())
            return;

        if (dialog.IsOpen)
        {
            dialog.Cancel();
            return;
        }

        if (settingsScreen.activeSelf)
        {
            OnSettingsBackClicked();
            return;
        }

        if (!titleScreen.activeSelf)
            ShowScreen(titleScreen);
    }

    // ==================================================
    // CHUYỂN MÀN HÌNH
    // ==================================================

    private void ShowScreen(GameObject screen)
    {
        dialog.Close();
        controlsPanel.Close();

        titleScreen.SetActive(screen == titleScreen);
        worldsScreen.SetActive(screen == worldsScreen);
        multiplayerScreen.SetActive(screen == multiplayerScreen);
        settingsScreen.SetActive(screen == settingsScreen);
        loadingScreen.SetActive(screen == loadingScreen);

        if (screen == worldsScreen)
        {
            worldStatusText.text = string.Empty;
            RefreshOnlineToggle();
            RefreshWorldList();
        }

        if (screen == multiplayerScreen)
            multiplayerStatusText.text = string.Empty;

        if (screen == settingsScreen)
        {
            settingsStatusText.text = string.Empty;
            playerNameField.SetTextWithoutNotify(ZimboPlayerSettings.PlayerName);
        }

        if (screen == titleScreen)
            RefreshPlayerName();

        if (EventSystem.current)
            EventSystem.current.SetSelectedGameObject(null);
    }

    private void OpenControls()
    {
        if (!ApplyPlayerName())
            return;

        ShowScreen(null);
        controlsPanel.Open();
    }

    private void RefreshPlayerName()
    {
        playerNameText.text = "Player: " + ZimboPlayerSettings.PlayerName;
    }

    // ==================================================
    // SELECT WORLD
    // ==================================================

    private void RefreshWorldList()
    {
        worlds.Clear();
        worlds.AddRange(ZimboWorldSaveSystem.ReadWorldsForMenu());

        // World chơi gần nhất lên đầu.
        worlds.Sort(
            (a, b) => ParseUtc(b.lastSavedUtc)
                .CompareTo(ParseUtc(a.lastSavedUtc))
        );

        if (!worlds.Exists(w => w.worldId == selectedWorldId))
        {
            selectedWorldId = worlds.Count > 0
                ? worlds[0].worldId
                : string.Empty;
        }

        for (int i = worldListContent.childCount - 1; i >= 0; i--)
        {
            Transform child = worldListContent.GetChild(i);

            if (child != worldItemTemplate.transform &&
                child != worldEmptyText.transform)
            {
                Destroy(child.gameObject);
            }
        }

        foreach (ZimboWorldInfo info in worlds)
        {
            string id = info.worldId;

            Button item = Instantiate(worldItemTemplate, worldListContent);
            item.name = "World_" + id;
            item.gameObject.SetActive(true);
            if (item.TryGetComponent(out CanvasGroup itemGroup))
                itemGroup.alpha = 1f;


            ZimboMenuUIBuilder.SetButtonLabel(item, FormatWorldLine(info));

            item.onClick.AddListener(() => OnWorldItemClicked(id));
        }

        worldEmptyText.gameObject.SetActive(worlds.Count == 0);

        RefreshWorldSelection();
    }

    private void OnWorldItemClicked(string id)
    {
        // Nhấp đúp vào World để chơi ngay.
        bool doubleClick =
            id == lastClickedWorldId &&
            Time.unscaledTime - lastClickTime <= doubleClickTime;

        lastClickedWorldId = id;
        lastClickTime = Time.unscaledTime;

        selectedWorldId = id;
        RefreshWorldSelection();

        if (doubleClick)
            HostWorld(id, null);
    }

    private void RefreshWorldSelection()
    {
        bool hasSelection = !string.IsNullOrEmpty(selectedWorldId);

        playWorldButton.interactable = hasSelection;
        deleteWorldButton.interactable = hasSelection;

        foreach (Transform child in worldListContent)
        {
            Image image = child.GetComponent<Image>();

            if (image && child != worldItemTemplate.transform)
            {
                image.color = child.name == "World_" + selectedWorldId
                    ? worldSelectedColor
                    : worldItemColor;
            }
        }
    }

    private void RefreshOnlineToggle()
    {
        ZimboMenuUIBuilder.SetButtonLabel(
            onlineToggleButton,
            ZimboPlayerSettings.AllowOnline
                ? "World Mode: Online"
                : "World Mode: Offline"
        );
    }

    private void OnOnlineToggleClicked()
    {
        ZimboPlayerSettings.AllowOnline = !ZimboPlayerSettings.AllowOnline;
        RefreshOnlineToggle();

        worldStatusText.text = ZimboPlayerSettings.AllowOnline
            ? "Friends anywhere can join with your invite code."
            : "Only you can join this world.";
    }

    private void OnPlayWorldClicked()
    {
        if (!string.IsNullOrEmpty(selectedWorldId))
            HostWorld(selectedWorldId, null);
    }

    private void OnCreateWorldClicked()
    {
        string defaultName = "New World";

        int index = 2;

        while (worlds.Exists(w => w.worldName == defaultName))
            defaultName = "New World " + index++;

        dialog.ShowTextInput(
            "Create New World",
            "World name. The map seed is random.",
            defaultName,
            "Create",
            name =>
            {
                string worldName = string.IsNullOrWhiteSpace(name)
                    ? defaultName
                    : name.Trim();

                if (worldName.Length > 32)
                    worldName = worldName.Substring(0, 32);

                HostWorld(null, worldName);
            }
        );
    }

    private void OnDeleteWorldClicked()
    {
        ZimboWorldInfo info = worlds.Find(w => w.worldId == selectedWorldId);

        if (info == null)
            return;

        dialog.ShowConfirm(
            "Delete World",
            "\"" + DisplayName(info) + "\" will be lost forever!\n" +
            "This cannot be undone.",
            "Delete",
            () =>
            {
                bool deleted =
                    ZimboWorldSaveSystem.DeleteWorldFilesForMenu(info.worldId);

                selectedWorldId = string.Empty;
                RefreshWorldList();

                worldStatusText.text = deleted
                    ? "Deleted \"" + DisplayName(info) + "\"."
                    : "Could not delete the world.";
            }
        );
    }

    private void HostWorld(string worldId, string newWorldName)
    {
        bool online = ZimboPlayerSettings.AllowOnline;

        Launch(
            new ZimboMenuLaunchRequest
            {
                mode = ZimboMenuLaunchMode.HostWorld,
                profile = ZimboPlayerSettings.Profile,
                worldId = worldId,
                newWorldName = newWorldName,
                allowOnline = online,
                maxPlayers = maxPlayers,
                lanPort = lanPort
            },
            newWorldName != null ? "Creating World..." : "Loading World...",
            online ? "Opening the world to your friends." : string.Empty,
            worldStatusText
        );
    }

    // ==================================================
    // MULTIPLAYER
    // ==================================================

    private void OnJoinCodeClicked()
    {
        string code = joinCodeField.text.Trim().ToUpperInvariant();

        if (code.Length < 6)
        {
            multiplayerStatusText.text = "Enter the join code your friend gave you.";
            return;
        }

        ZimboPlayerSettings.LastJoinCode = code;

        Launch(
            new ZimboMenuLaunchRequest
            {
                mode = ZimboMenuLaunchMode.JoinCode,
                profile = ZimboPlayerSettings.Profile,
                joinCode = code
            },
            "Joining World...",
            "Code " + code,
            multiplayerStatusText
        );
    }

    /// <summary>
    /// Đã có chơi Online bằng Join Code (Relay): bỏ mục kết nối trực tiếp
    /// bằng địa chỉ IP / localhost. Ẩn lúc chạy để không phải sửa Scene Menu.
    /// </summary>
    private void HideDirectConnect()
    {
        Transform row = addressField ? addressField.transform.parent : directConnectButton ? directConnectButton.transform.parent : null;

        if (!row || !row.parent)
            return;

        Transform list = row.parent;
        int index = row.GetSiblingIndex();
        row.gameObject.SetActive(false);

        // Nhãn "Direct Connect" và khoảng trống ngay phía trên.
        for (int i = index - 1; i >= 0 && i >= index - 2; i--)
        {
            Transform above = list.GetChild(i);
            TMP_Text label = above.GetComponent<TMP_Text>();

            if ((label && label.text.Contains("Direct")) || above.name.StartsWith("Spacer"))
                above.gameObject.SetActive(false);
        }
    }

    // ==================================================
    // SETTINGS
    // ==================================================

    private void OnPlayerNameEdited(string value)
    {
        // Chỉ giữ ký tự hợp lệ ngay khi gõ (khoảng trắng thành _).
        string clean = ZimboPlayerSettings.Sanitize(value);

        if (clean != value)
            playerNameField.SetTextWithoutNotify(clean);

        settingsStatusText.text = string.Empty;
    }

    private void OnSettingsBackClicked()
    {
        if (ApplyPlayerName())
            ShowScreen(titleScreen);
    }

    private bool ApplyPlayerName()
    {
        string error = ZimboPlayerSettings.TrySetPlayerName(playerNameField.text);

        if (string.IsNullOrEmpty(error))
        {
            RefreshPlayerName();
            return true;
        }

        settingsStatusText.text = error;
        return false;
    }

    // ==================================================
    // VÀO WORLD
    // ==================================================

    private void Launch(
        ZimboMenuLaunchRequest request,
        string loadingTitle,
        string loadingStatus,
        TMP_Text errorText)
    {
        if (launching)
            return;

        if (!Application.CanStreamedLevelBeLoaded(ZimboMenuSession.OnlineWorldScene))
        {
            errorText.text =
                "Scene " + ZimboMenuSession.OnlineWorldScene +
                " is missing from Build Settings.";
            return;
        }

        launching = true;

        ShowScreen(loadingScreen);
        loadingTitleText.text = loadingTitle;
        loadingStatusText.text = loadingStatus;

        StartCoroutine(LaunchNextFrame(request));
    }

    private static IEnumerator LaunchNextFrame(ZimboMenuLaunchRequest request)
    {
        // Vẽ màn hình Loading trước khi tải Scene World.
        yield return null;
        yield return new WaitForEndOfFrame();

        ZimboMenuSession.Launch(request);
    }

    // ==================================================
    // QUIT
    // ==================================================

    private void OnQuitClicked()
    {
        dialog.ShowConfirm(
            "Quit Game",
            "Are you sure you want to quit?",
            "Quit",
            QuitGame
        );
    }

    public static void QuitGame()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }

    // ==================================================
    // ĐỊNH DẠNG
    // ==================================================

    private static DateTime ParseUtc(string value)
    {
        return DateTime.TryParse(
            value,
            CultureInfo.InvariantCulture,
            DateTimeStyles.RoundtripKind,
            out DateTime result)
            ? result.ToUniversalTime()
            : DateTime.MinValue;
    }

    private static string DisplayName(ZimboWorldInfo info)
    {
        return string.IsNullOrWhiteSpace(info.worldName)
            ? "World"
            : info.worldName;
    }

    private string FormatWorldLine(ZimboWorldInfo info)
    {
        DateTime saved = ParseUtc(info.lastSavedUtc);

        string savedText = saved == DateTime.MinValue
            ? "never"
            : saved.ToLocalTime().ToString(
                "yyyy-MM-dd  HH:mm",
                CultureInfo.InvariantCulture
            );

        // Đổi dấu < > trong tên: tránh bị hiểu là thẻ Rich Text.
        string name = DisplayName(info).Replace("<", "(").Replace(">", ")");

        return name + "\n<size=27><color=#" +
               ColorUtility.ToHtmlStringRGB(worldDetailColor) +
               ">Last played: " + savedText + "</color></size>";
    }

    // ==================================================
    // DỰNG PREFAB
    // ==================================================

    /// <summary>
    /// Dựng toàn bộ Menu chính trên GameObject này.
    /// Gọi từ công cụ Editor để tạo prefab.
    /// </summary>
    public void Build(ZimboMenuUIBuilder ui, string gameTitle)
    {
        ZimboGameMenuStyle style = ui.Style;
        float px = Mathf.Max(1f, style.buttonPixelScale);

        RectTransform canvas = ui.SetupCanvas(
            gameObject,
            100,
            new Vector2(1920f, 1080f)
        );

        ZimboMenuBackground.Build(ui, canvas);

        BuildTitleScreen(ui, canvas, gameTitle, px);
        BuildWorldsScreen(ui, canvas);
        BuildMultiplayerScreen(ui, canvas);
        BuildSettingsScreen(ui, canvas);
        BuildLoadingScreen(ui, canvas);

        controlsPanel = ZimboKeyBindingPanel.Build(ui, canvas);
        dialog = ZimboMenuDialog.Build(ui, canvas);
        controlsPanel.SetDialog(dialog);

        worldItemColor = Color.white;
        worldSelectedColor = style.selectedColor;
        worldDetailColor = style.mutedTextColor;

        worldsScreen.SetActive(false);
        multiplayerScreen.SetActive(false);
        settingsScreen.SetActive(false);
        loadingScreen.SetActive(false);
    }

    private void BuildTitleScreen(
        ZimboMenuUIBuilder ui,
        RectTransform canvas,
        string gameTitle,
        float px)
    {
        ZimboGameMenuStyle style = ui.Style;

        RectTransform column = ui.CreateScreen(
            canvas, "Screen_Title", style.mainButtonWidth + 160f, false, out titleScreen);

        // Đặt cột lệch lên trên một chút: chừa chỗ cho nhân vật.
        column.anchoredPosition = new Vector2(0f, 40f);

        if (style.logoSprite)
        {
            ui.CreateImage(column, "Logo", style.logoSprite, px * 2f, Color.white);
        }
        else
        {
            ui.CreateTitle(column, gameTitle);
        }

        TMP_Text tagline = ui.CreateText(
            column,
            "SURVIVE THE BLOOD MOON",
            style.smallFontSize,
            style.taglineColor,
            TextAlignmentOptions.Center,
            style.smallFontSize * 1.4f
        );

        tagline.name = "Tagline";
        tagline.characterSpacing = 6f;

        ui.CreateSpacer(column, 48f);

        playButton = ui.CreateButton(column, "Offline", style.mainButtonWidth);
        multiplayerButton = ui.CreateButton(column, "Online", style.mainButtonWidth);
        settingsButton = ui.CreateButton(column, "Settings", style.mainButtonWidth);
        quitButton = ui.CreateButton(column, "Quit Game", style.mainButtonWidth);

        titleStatusText = ui.CreateNote(column, string.Empty, style.smallFontSize * 1.4f, true);

        RectTransform screen = (RectTransform)titleScreen.transform;

        versionText = CreateCornerText(ui, screen, "Version",
            new Vector2(0f, 0f), TextAlignmentOptions.BottomLeft);

        playerNameText = CreateCornerText(ui, screen, "PlayerName",
            new Vector2(1f, 0f), TextAlignmentOptions.BottomRight);
    }

    private static TMP_Text CreateCornerText(
        ZimboMenuUIBuilder ui,
        RectTransform parent,
        string name,
        Vector2 anchor,
        TextAlignmentOptions alignment)
    {
        GameObject go = new GameObject(name, typeof(RectTransform), typeof(TextMeshProUGUI));
        RectTransform rect = (RectTransform)go.transform;
        rect.SetParent(parent, false);

        ZimboMenuUIBuilder.Place(
            rect,
            anchor,
            anchor,
            new Vector2(anchor.x < 0.5f ? 28f : -28f, 20f),
            new Vector2(800f, 60f)
        );

        TextMeshProUGUI tmp = go.GetComponent<TextMeshProUGUI>();
        tmp.font = ui.BodyFont;
        tmp.fontSize = ui.Style.smallFontSize;
        tmp.color = ui.Style.mutedTextColor;
        tmp.alignment = alignment;
        tmp.textWrappingMode = TextWrappingModes.NoWrap;
        tmp.raycastTarget = false;
        tmp.text = string.Empty;

        return tmp;
    }

    private void BuildWorldsScreen(ZimboMenuUIBuilder ui, RectTransform canvas)
    {
        ZimboGameMenuStyle style = ui.Style;

        RectTransform panel = ui.CreateScreen(
            canvas, "Screen_SelectWorld", 1200f, true, out worldsScreen);

        ui.CreateHeader(panel, "Select World");

        worldListContent = ui.CreateScrollList(panel, 360f);

        worldItemTemplate = ui.CreateButton(worldListContent, "World", 0f, 108f);
        worldItemTemplate.name = "WorldItemTemplate";

        TMP_Text itemLabel = worldItemTemplate.GetComponentInChildren<TMP_Text>(true);
        itemLabel.fontSize = style.bodyFontSize;
        itemLabel.alignment = TextAlignmentOptions.MidlineLeft;
        itemLabel.margin = new Vector4(36f, 0f, 36f, 0f);
        itemLabel.lineSpacing = 12f;

        worldEmptyText = ui.CreateText(
            worldListContent,
            "No worlds yet.\nCreate a new world to start surviving!",
            style.bodyFontSize,
            style.mutedTextColor,
            TextAlignmentOptions.Center,
            300f
        );

        worldEmptyText.name = "EmptyText";

        onlineToggleButton = ui.CreateButton(panel, "Friends Can Join: Online", 680f);

        RectTransform row1 = ui.CreateRow(panel, style.buttonHeight);
        playWorldButton = ui.CreateButton(row1, "Play Selected World", 530f);
        createWorldButton = ui.CreateButton(row1, "Create New World", 530f);

        RectTransform row2 = ui.CreateRow(panel, style.buttonHeight);
        deleteWorldButton = ui.CreateButton(row2, "Delete", 300f);
        worldsBackButton = ui.CreateButton(row2, "Back", 300f);

        worldStatusText = ui.CreateNote(panel, string.Empty, style.smallFontSize * 1.4f, true);
    }

    private void BuildMultiplayerScreen(ZimboMenuUIBuilder ui, RectTransform canvas)
    {
        ZimboGameMenuStyle style = ui.Style;

        RectTransform panel = ui.CreateScreen(
            canvas, "Screen_Multiplayer", 1200f, true, out multiplayerScreen);

        ui.CreateHeader(panel, "Multiplayer");

        CreateSectionLabel(ui, panel, "Join with Code");

        RectTransform codeRow = ui.CreateRow(panel, style.buttonHeight);
        joinCodeField = ui.CreateInputField(codeRow, string.Empty,
            TMP_InputField.ContentType.Alphanumeric, 0f, "Enter code...");
        joinCodeField.characterLimit = 12;
        joinCodeButton = ui.CreateButton(codeRow, "Join", 300f);

        ui.CreateNote(panel,
            "Ask the host for the code in their Invite Friends menu.",
            style.smallFontSize * 1.4f);

        ui.CreateSpacer(panel, 12f);

        multiplayerStatusText = ui.CreateNote(panel, string.Empty, style.smallFontSize * 1.4f, true);

        multiplayerBackButton = ui.CreateButton(panel, "Back", 360f);
    }

    private void BuildSettingsScreen(ZimboMenuUIBuilder ui, RectTransform canvas)
    {
        ZimboGameMenuStyle style = ui.Style;

        RectTransform panel = ui.CreateScreen(
            canvas, "Screen_Settings", 1000f, true, out settingsScreen);

        ui.CreateHeader(panel, "Settings");

        playerNameField = ui.CreateLabeledInput(panel, "Player Name", string.Empty,
            TMP_InputField.ContentType.Standard, 300f, 560f);
        playerNameField.characterLimit = ZimboPlayerSettings.MaxNameLength;

        ui.CreateNote(panel,
            "Other players see this name. Letters, numbers, - and _ only.",
            style.smallFontSize * 1.4f);

        ui.CreateSpacer(panel, 8f);

        controlsButton = ui.CreateButton(panel, "Controls...", 560f);
        settingsBackButton = ui.CreateButton(panel, "Done", 560f);

        settingsStatusText = ui.CreateNote(panel, string.Empty, style.smallFontSize * 1.4f, true);
    }

    private void BuildLoadingScreen(ZimboMenuUIBuilder ui, RectTransform canvas)
    {
        ZimboGameMenuStyle style = ui.Style;

        RectTransform panel = ui.CreateScreen(
            canvas, "Screen_Loading", 900f, true, out loadingScreen);

        loadingTitleText = ui.CreateHeader(panel, "Loading World...");

        loadingStatusText = ui.CreateText(
            panel,
            string.Empty,
            style.bodyFontSize,
            style.mutedTextColor,
            TextAlignmentOptions.Center,
            style.bodyFontSize * 1.4f
        );

        loadingStatusText.name = "Status";
    }

    private static void CreateSectionLabel(
        ZimboMenuUIBuilder ui,
        RectTransform parent,
        string text)
    {
        TMP_Text label = ui.CreateText(
            parent,
            text,
            ui.Style.bodyFontSize,
            ui.Style.taglineColor,
            TextAlignmentOptions.MidlineLeft,
            ui.Style.bodyFontSize * 1.4f
        );

        label.name = "Section";
    }
}
