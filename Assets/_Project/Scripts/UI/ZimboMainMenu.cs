using System;
using System.Collections.Generic;
using System.Globalization;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

/// <summary>
/// Menu chính (Scene ZimboMainMenu, scene đầu tiên của game).
///
/// - Play: nhập IP, Port, Profile rồi vào World của Server.
/// - Worlds: danh sách World, Continue (World lưu gần nhất),
///   Open, New World (Seed ngẫu nhiên, không nhập Seed),
///   Delete (có xác nhận). Chỉ có trong Unity Editor hoặc
///   Dedicated Server Build vì game dùng Dedicated Server.
/// - Settings: gán lại phím.
/// - Quit: thoát game (có xác nhận).
///
/// Prefab: Assets/_Project/Prefabs/UI/PF_ZimboMainMenu.prefab
/// (tạo bằng Tools/Zimbo/Menu/Tạo Menu (Scene + Prefab)).
/// </summary>
[DisallowMultipleComponent]
public sealed class ZimboMainMenu : MonoBehaviour
{
    // Lưu lựa chọn kết nối lần trước trên máy này.
    private const string AddressPrefKey = "Zimbo.Menu.Address";
    private const string PortPrefKey = "Zimbo.Menu.Port";
    private const string ProfilePrefKey = "Zimbo.Menu.Profile";
    private const string ServerPortPrefKey = "Zimbo.Menu.ServerPort";

    [Header("1. Màn hình")]

    [SerializeField] private GameObject mainScreen;
    [SerializeField] private GameObject joinScreen;
    [SerializeField] private GameObject worldsScreen;
    [SerializeField] private ZimboKeyBindingPanel settingsPanel;
    [SerializeField] private ZimboMenuDialog dialog;

    [Header("2. Menu chính")]

    [SerializeField] private Button playButton;
    [SerializeField] private Button worldsButton;
    [SerializeField] private Button settingsButton;
    [SerializeField] private Button quitButton;
    [SerializeField] private TMP_Text mainStatusText;

    [Header("3. Play (kết nối Server)")]

    [SerializeField] private TMP_InputField addressField;
    [SerializeField] private TMP_InputField portField;
    [SerializeField] private TMP_InputField profileField;
    [SerializeField] private Button connectButton;
    [SerializeField] private Button joinBackButton;
    [SerializeField] private TMP_Text joinStatusText;

    [Header("4. Worlds (Server)")]

    [SerializeField] private RectTransform worldListContent;
    [SerializeField] private TMP_InputField serverPortField;
    [SerializeField] private TMP_Text worldNoteText;
    [SerializeField] private TMP_Text worldStatusText;
    [SerializeField] private Button continueButton;
    [SerializeField] private Button openWorldButton;
    [SerializeField] private Button newWorldButton;
    [SerializeField] private Button deleteWorldButton;
    [SerializeField] private Button worldsBackButton;

    [Tooltip(
        "Mẫu nút một dòng World (ẩn). Menu nhân bản mẫu này " +
        "cho từng World."
    )]
    [SerializeField]
    private Button worldItemTemplate;

    [Header("5. Màu")]

    [SerializeField] private Color worldItemColor = Color.white;
    [SerializeField] private Color worldSelectedColor =
        new Color(0.85f, 0.72f, 0.3f, 1f);

    private readonly List<ZimboWorldInfo> worlds =
        new List<ZimboWorldInfo>();

    private string selectedWorldId = string.Empty;

    // ==================================================
    // VÒNG ĐỜI
    // ==================================================

    private void Awake()
    {
        playButton.onClick.AddListener(() => ShowScreen(joinScreen));
        worldsButton.onClick.AddListener(() => ShowScreen(worldsScreen));
        settingsButton.onClick.AddListener(OpenSettings);
        quitButton.onClick.AddListener(OnQuitClicked);

        connectButton.onClick.AddListener(OnConnectClicked);
        joinBackButton.onClick.AddListener(() => ShowScreen(mainScreen));

        continueButton.onClick.AddListener(OnContinueClicked);
        openWorldButton.onClick.AddListener(OnOpenWorldClicked);
        newWorldButton.onClick.AddListener(OnNewWorldClicked);
        deleteWorldButton.onClick.AddListener(OnDeleteWorldClicked);
        worldsBackButton.onClick.AddListener(() => ShowScreen(mainScreen));

        settingsPanel.SetDialog(dialog);
        settingsPanel.BackRequested += () => ShowScreen(mainScreen);

        // Bản build Client không chạy được Server.
        worldsButton.gameObject.SetActive(
            ZimboNetcodeBootstrap.CanRunServerInThisBuild
        );

        addressField.text = PlayerPrefs.GetString(AddressPrefKey, "127.0.0.1");
        portField.text = PlayerPrefs.GetString(PortPrefKey, "7777");
        profileField.text = PlayerPrefs.GetString(ProfilePrefKey, "client-1");
        serverPortField.text = PlayerPrefs.GetString(ServerPortPrefKey, "7777");

        worldItemTemplate.gameObject.SetActive(false);
    }

    private void Start()
    {
        ZimboInputBindings.ClearGameplayBlocks();

        mainStatusText.text = ZimboMenuSession.MainMenuMessage;
        ZimboMenuSession.MainMenuMessage = string.Empty;

        ShowScreen(mainScreen);
    }

    private void Update()
    {
        Keyboard keyboard = Keyboard.current;

        if (keyboard == null ||
            !keyboard.escapeKey.wasPressedThisFrame)
        {
            return;
        }

        if (settingsPanel.HandleEscape())
            return;

        if (dialog.IsOpen)
        {
            dialog.Cancel();
            return;
        }

        if (!mainScreen.activeSelf)
            ShowScreen(mainScreen);
    }

    // ==================================================
    // CHUYỂN MÀN HÌNH
    // ==================================================

    private void ShowScreen(GameObject screen)
    {
        dialog.Close();
        settingsPanel.Close();

        mainScreen.SetActive(screen == mainScreen);
        joinScreen.SetActive(screen == joinScreen);
        worldsScreen.SetActive(screen == worldsScreen);

        if (screen == joinScreen)
            joinStatusText.text = string.Empty;

        if (screen == worldsScreen)
        {
            worldStatusText.text = string.Empty;
            RefreshWorldList();
        }

        if (EventSystem.current)
            EventSystem.current.SetSelectedGameObject(null);
    }

    private void OpenSettings()
    {
        ShowScreen(null);
        settingsPanel.Open();
    }

    // ==================================================
    // PLAY
    // ==================================================

    private void OnConnectClicked()
    {
        string address = addressField.text.Trim();
        string port = portField.text.Trim();
        string profile = profileField.text.Trim();

        if (string.IsNullOrEmpty(address))
        {
            joinStatusText.text = "Please enter the server address.";
            return;
        }

        if (!ushort.TryParse(port, out ushort portValue) || portValue == 0)
        {
            joinStatusText.text = "Port must be a number from 1 to 65535.";
            return;
        }

        if (string.IsNullOrEmpty(profile))
        {
            joinStatusText.text = "Please enter a player profile name.";
            return;
        }

        PlayerPrefs.SetString(AddressPrefKey, address);
        PlayerPrefs.SetString(PortPrefKey, port);
        PlayerPrefs.SetString(ProfilePrefKey, profile);
        PlayerPrefs.Save();

        LoadWorldScene(
            new ZimboMenuLaunchRequest
            {
                mode = ZimboMenuLaunchMode.JoinServer,
                address = address,
                port = port,
                profile = profile
            },
            joinStatusText
        );
    }

    // ==================================================
    // WORLDS (SERVER)
    // ==================================================

    private void RefreshWorldList()
    {
        worlds.Clear();

        bool canHost = ZimboNetcodeBootstrap.CanRunServerInThisBuild;

        if (canHost)
            worlds.AddRange(ZimboWorldSaveSystem.ReadWorldsForMenu());

        // World lưu gần nhất lên đầu.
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

            if (child != worldItemTemplate.transform)
                Destroy(child.gameObject);
        }

        foreach (ZimboWorldInfo info in worlds)
        {
            string id = info.worldId;

            Button item = Instantiate(worldItemTemplate, worldListContent);
            item.name = "World_" + id;
            item.gameObject.SetActive(true);

            ZimboMenuUIBuilder.SetButtonLabel(item, FormatWorldLine(info));

            item.onClick.AddListener(() =>
            {
                selectedWorldId = id;
                RefreshWorldSelection();
            });
        }

        if (!canHost)
        {
            worldNoteText.text =
                "This build can only join servers. Use the dedicated " +
                "server build to create or open worlds.";
        }
        else if (worlds.Count == 0)
        {
            worldNoteText.text = "No worlds yet. Create a new world to start.";
        }
        else
        {
            worldNoteText.text =
                "Each world is separate, has a random seed and is saved " +
                "automatically.";
        }

        continueButton.interactable = canHost && worlds.Count > 0;
        newWorldButton.interactable = canHost;

        RefreshWorldSelection();
    }

    private void RefreshWorldSelection()
    {
        bool hasSelection = !string.IsNullOrEmpty(selectedWorldId);

        openWorldButton.interactable = hasSelection;
        deleteWorldButton.interactable = hasSelection;

        foreach (Transform child in worldListContent)
        {
            Image image = child.GetComponent<Image>();

            if (image)
            {
                image.color = child.name == "World_" + selectedWorldId
                    ? worldSelectedColor
                    : worldItemColor;
            }
        }
    }

    private void OnContinueClicked()
    {
        if (worlds.Count > 0)
            HostWorld(worlds[0].worldId, null);
    }

    private void OnOpenWorldClicked()
    {
        if (!string.IsNullOrEmpty(selectedWorldId))
            HostWorld(selectedWorldId, null);
    }

    private void OnNewWorldClicked()
    {
        string defaultName = "World " + (worlds.Count + 1);

        dialog.ShowTextInput(
            "New World",
            "Name your new world. The seed is generated randomly.",
            defaultName,
            "Create",
            name => HostWorld(
                null,
                string.IsNullOrWhiteSpace(name) ? defaultName : name.Trim()
            )
        );
    }

    private void OnDeleteWorldClicked()
    {
        ZimboWorldInfo info = worlds.Find(w => w.worldId == selectedWorldId);

        if (info == null)
            return;

        dialog.ShowConfirm(
            "Delete World",
            "Delete \"" + info.worldName + "\" forever?\n" +
            "This cannot be undone.",
            "Delete",
            () =>
            {
                bool deleted =
                    ZimboWorldSaveSystem.DeleteWorldFilesForMenu(info.worldId);

                selectedWorldId = string.Empty;
                RefreshWorldList();

                worldStatusText.text = deleted
                    ? "Deleted \"" + info.worldName + "\"."
                    : "Could not delete the world.";
            }
        );
    }

    private void HostWorld(string worldId, string newWorldName)
    {
        string port = serverPortField.text.Trim();

        if (!ushort.TryParse(port, out ushort portValue) || portValue == 0)
        {
            worldStatusText.text = "Port must be a number from 1 to 65535.";
            return;
        }

        PlayerPrefs.SetString(ServerPortPrefKey, port);
        PlayerPrefs.Save();

        LoadWorldScene(
            new ZimboMenuLaunchRequest
            {
                mode = newWorldName != null
                    ? ZimboMenuLaunchMode.HostNewWorld
                    : ZimboMenuLaunchMode.HostExistingWorld,
                port = port,
                worldId = worldId,
                newWorldName = newWorldName
            },
            worldStatusText
        );
    }

    private static void LoadWorldScene(
        ZimboMenuLaunchRequest request,
        TMP_Text statusText)
    {
        if (!Application.CanStreamedLevelBeLoaded(
                ZimboMenuSession.OnlineWorldScene))
        {
            statusText.text =
                "Scene " + ZimboMenuSession.OnlineWorldScene +
                " is missing from Build Settings.";
            return;
        }

        statusText.text = "Loading...";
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

    private static string FormatWorldLine(ZimboWorldInfo info)
    {
        DateTime saved = ParseUtc(info.lastSavedUtc);

        string savedText = saved == DateTime.MinValue
            ? "unknown"
            : saved.ToLocalTime().ToString(
                "yyyy-MM-dd HH:mm",
                CultureInfo.InvariantCulture
            );

        string name = string.IsNullOrWhiteSpace(info.worldName)
            ? "World"
            : info.worldName;

        return name + "   -   Last saved: " + savedText;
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
        RectTransform canvas = ui.SetupCanvas(
            gameObject,
            100,
            new Vector2(1920f, 1080f)
        );

        ui.CreateFullScreenImage(canvas, "Background", ui.Style.menuBackgroundColor);

        // ---- Main ----
        RectTransform main = ui.CreateScreen(
            canvas, "Screen_Main", 760f, false, out mainScreen);

        ui.CreateTitle(main, gameTitle);
        ui.CreateNote(main, "Survive together in a world of Zimbos", 40f);
        ui.CreateSpacer(main, 24f);

        playButton = ui.CreateButton(main, "Play");
        worldsButton = ui.CreateButton(main, "Worlds");
        settingsButton = ui.CreateButton(main, "Settings");
        quitButton = ui.CreateButton(main, "Quit");

        ui.CreateSpacer(main, 12f);
        mainStatusText = ui.CreateNote(main, string.Empty, 40f);

        // ---- Play ----
        RectTransform join = ui.CreateScreen(
            canvas, "Screen_Play", 900f, true, out joinScreen);

        ui.CreateHeader(join, "Play Online");
        ui.CreateNote(join, "Enter the server address to join its world.", 40f);

        addressField = ui.CreateLabeledInput(join, "Address", "127.0.0.1",
            TMP_InputField.ContentType.Standard);
        portField = ui.CreateLabeledInput(join, "Port", "7777",
            TMP_InputField.ContentType.IntegerNumber);
        profileField = ui.CreateLabeledInput(join, "Profile", "client-1",
            TMP_InputField.ContentType.Alphanumeric);

        ui.CreateSpacer(join, 8f);

        connectButton = ui.CreateButton(join, "Connect");
        joinBackButton = ui.CreateButton(join, "Back");
        joinStatusText = ui.CreateNote(join, string.Empty, 60f, true);

        // ---- Worlds ----
        RectTransform worldsPanel = ui.CreateScreen(
            canvas, "Screen_Worlds", 1100f, true, out worldsScreen);

        ui.CreateHeader(worldsPanel, "Worlds");
        worldNoteText = ui.CreateNote(worldsPanel, string.Empty, 70f);

        worldListContent = ui.CreateScrollList(worldsPanel, 380f);

        worldItemTemplate = ui.CreateButton(worldListContent, "World", 0f, 64f);
        worldItemTemplate.name = "WorldItemTemplate";

        TMP_Text itemLabel =
            worldItemTemplate.GetComponentInChildren<TMP_Text>(true);

        itemLabel.alignment = TextAlignmentOptions.MidlineLeft;
        itemLabel.margin = new Vector4(24f, 0f, 24f, 0f);

        serverPortField = ui.CreateLabeledInput(worldsPanel, "Server Port",
            "7777", TMP_InputField.ContentType.IntegerNumber);

        RectTransform row1 = ui.CreateRow(worldsPanel, 96f);
        continueButton = ui.CreateButton(row1, "Continue", 320f);
        openWorldButton = ui.CreateButton(row1, "Open", 320f);
        newWorldButton = ui.CreateButton(row1, "New World", 320f);

        RectTransform row2 = ui.CreateRow(worldsPanel, 96f);
        deleteWorldButton = ui.CreateButton(row2, "Delete", 320f);
        worldsBackButton = ui.CreateButton(row2, "Back", 320f);

        worldStatusText = ui.CreateNote(worldsPanel, string.Empty, 50f, true);

        worldItemColor = ui.Style.buttonColor;
        worldSelectedColor = ui.Style.selectedColor;

        // ---- Settings + Dialog ----
        settingsPanel = ZimboKeyBindingPanel.Build(ui, canvas);
        dialog = ZimboMenuDialog.Build(ui, canvas);
        settingsPanel.SetDialog(dialog);

        joinScreen.SetActive(false);
        worldsScreen.SetActive(false);
    }
}
