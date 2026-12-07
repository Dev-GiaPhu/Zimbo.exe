using System;
using System.Collections;
using System.Net;
using System.Net.Sockets;
using TMPro;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Menu trong World (Scene ZimboOnlineWorld).
///
/// - Thực hiện yêu cầu từ Menu chính: chơi World trên máy
///   này (Host), vào bằng Join Code hoặc bằng IP.
/// - Màn hình Connecting (Cancel về Menu chính).
/// - Esc: Game Menu. Game online KHÔNG dừng World (GDD JR/JT).
///   Host: Back to Game, Invite Friends, Save World, Settings,
///   Save &amp; Quit to Title, Quit Game.
///   Client: Back to Game, Settings, Disconnect, Quit Game.
/// - Mất kết nối: thông báo và nút về Menu chính.
///
/// Prefab: Assets/_Project/Resources/UI/PF_ZimboPauseMenu.prefab,
/// tự tạo trong Scene có ZimboNetcodeBootstrap (giống cách
/// dùng Resources/UI của Inventory UI), không cần sửa Scene.
/// </summary>
[DisallowMultipleComponent]
public sealed class ZimboPauseMenu : MonoBehaviour
{
    public const string ResourcesPath = "UI/PF_ZimboPauseMenu";

    [Header("1. Liên kết")]

    [Tooltip("Bỏ trống để tự tìm trong Scene.")]
    [SerializeField]
    private ZimboNetcodeBootstrap bootstrap;

    [Tooltip(
        "Ẩn bảng kết nối OnGUI kiểm thử khi vào World từ Menu chính."
    )]
    [SerializeField]
    private bool hideDevelopmentGUI = true;

    [Tooltip(
        "Thời gian mất kết nối liên tục (giây) trước khi " +
        "báo lỗi và mời về Menu chính."
    )]
    [SerializeField]
    [Min(0.1f)]
    private float disconnectNoticeDelay = 0.75f;

    [Tooltip("Màu Join Code trong hộp thoại Invite Friends.")]
    [SerializeField]
    private Color inviteCodeColor = new Color(0.89f, 0.96f, 0.48f, 1f);

    [Header("2. Màn hình")]

    [SerializeField] private Image dimImage;
    [SerializeField] private GameObject connectingScreen;
    [SerializeField] private GameObject pauseScreen;
    [SerializeField] private ZimboKeyBindingPanel settingsPanel;
    [SerializeField] private ZimboMenuDialog dialog;
    [SerializeField] private ZimboInteractionPrompt interactionPrompt;
    [SerializeField] private ZimboSurvivalHUD survivalHud;
    [SerializeField] private ZimboProgressionHUD progressionHud;
    [SerializeField] private ZimboCraftingHUD craftingHud;

    [Header("3. Connecting")]

    [SerializeField] private TMP_Text connectingTitleText;
    [SerializeField] private TMP_Text connectingStatusText;
    [SerializeField] private Button cancelConnectingButton;

    [Header("4. Game Menu")]

    [SerializeField] private TMP_Text pauseNoteText;
    [SerializeField] private TMP_Text pauseStatusText;
    [SerializeField] private Button resumeButton;
    [SerializeField] private Button inviteButton;
    [SerializeField] private Button saveButton;
    [SerializeField] private Button settingsButton;
    [SerializeField] private Button soundButton;
    [SerializeField] private Button mainMenuButton;
    [SerializeField] private Button quitButton;

    // ==================================================
    // TỰ TẠO TRONG SCENE ONLINE
    // ==================================================

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void AutoCreate()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
        SceneManager.sceneLoaded += OnSceneLoaded;

        TryCreateInScene();
    }

    private static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        TryCreateInScene();
    }

    private static void TryCreateInScene()
    {
#if UNITY_SERVER
        // Dedicated Server Build không có màn hình.
        return;
#else
        if (Application.isBatchMode ||
            FindFirstObjectByType<ZimboPauseMenu>() ||
            !FindFirstObjectByType<ZimboNetcodeBootstrap>())
        {
            return;
        }

        GameObject prefab = Resources.Load<GameObject>(ResourcesPath);

        if (prefab)
        {
            Instantiate(prefab).name = "PF_ZimboPauseMenu";
            return;
        }

        // Dự phòng khi chưa tạo prefab: dựng UI lúc chạy.
        Debug.LogWarning(
            "[Zimbo Menu] Thiếu Resources/" + ResourcesPath +
            ". Chạy Tools/Zimbo/Menu/Tạo Menu (Scene + Prefab)."
        );

        GameObject host = new GameObject("ZimboPauseMenu (Runtime)");
        ZimboPauseMenu menu = host.AddComponent<ZimboPauseMenu>();
        menu.Build(new ZimboMenuUIBuilder(null));
        menu.Initialize();
#endif
    }

    // ==================================================
    // TRẠNG THÁI
    // ==================================================

    private enum NetState
    {
        Offline,
        Connecting,
        InGame
    }

    private bool initialized;
    private bool launchedFromMenu;
    private bool launchStarted;
    private bool sawInGame;
    private bool noticeOpen;
    private bool blockingGameplay;
    private float offlineTime;

    private ZimboMenuLaunchMode launchMode;

    // Thông báo hiện một lần khi đã vào World (ví dụ Relay
    // lỗi nên World chỉ mở trong LAN).
    private string pendingInfoTitle;
    private string pendingInfoMessage;

    private NetworkManager Network =>
        bootstrap && bootstrap.Manager
            ? bootstrap.Manager
            : NetworkManager.Singleton;

    private bool IsJoining =>
        launchMode == ZimboMenuLaunchMode.JoinCode ||
        launchMode == ZimboMenuLaunchMode.JoinDirect;

    // ==================================================
    // VÒNG ĐỜI
    // ==================================================

    private void Awake()
    {
        Initialize();
    }

    private void Initialize()
    {
        if (initialized || !pauseScreen)
            return;

        initialized = true;

        if (!bootstrap)
            bootstrap = FindFirstObjectByType<ZimboNetcodeBootstrap>();

        cancelConnectingButton.onClick.AddListener(OnCancelConnectingClicked);
        resumeButton.onClick.AddListener(() => ShowPause(false));
        inviteButton.onClick.AddListener(OnInviteClicked);
        saveButton.onClick.AddListener(OnSaveClicked);
        settingsButton.onClick.AddListener(OpenSettings);

        if (soundButton)
        {
            soundButton.onClick.AddListener(OnSoundClicked);
            RefreshSoundLabel();
        }
        mainMenuButton.onClick.AddListener(OnMainMenuClicked);
        quitButton.onClick.AddListener(OnQuitClicked);

        settingsPanel.SetDialog(dialog);
        settingsPanel.BackRequested += () =>
        {
            settingsPanel.Close();
            ShowPause(true);
        };

        HideAll();
    }

    private IEnumerator Start()
    {
        ZimboMenuLaunchRequest request = ZimboMenuSession.ConsumePending();

        launchedFromMenu = request != null;

        if (!launchedFromMenu)
            yield break;

        launchMode = request.mode;

        if (bootstrap && hideDevelopmentGUI)
            bootstrap.ShowDevelopmentGUI = false;

        switch (request.mode)
        {
            case ZimboMenuLaunchMode.HostWorld:
                ShowConnecting(
                    request.newWorldName != null ? "Creating World..." : "Loading World...",
                    request.allowOnline
                        ? "Opening the world to your friends."
                        : "Please wait."
                );
                break;

            case ZimboMenuLaunchMode.JoinCode:
                ShowConnecting("Joining World...", "Code " + request.joinCode);
                break;

            default:
                ShowConnecting("Connecting...", request.address + ":" + request.port);
                break;
        }

        // Chờ một khung hình để mọi hệ thống trong Scene
        // (SaveSystem, NetworkManager, Bootstrap) sẵn sàng.
        yield return null;

        ExecuteLaunch(request);
    }

    private async void ExecuteLaunch(ZimboMenuLaunchRequest request)
    {
        if (!bootstrap)
        {
            launchStarted = true;
            ShowNotice("Error", "ZimboNetcodeBootstrap is missing from this scene.");
            return;
        }

        bool started;
        string error = string.Empty;

        switch (request.mode)
        {
            case ZimboMenuLaunchMode.HostWorld:
            {
                ZimboNetcodeBootstrap.HostStartResult result =
                    await bootstrap.StartHostFromMenuAsync(
                        request.worldId,
                        request.newWorldName,
                        request.profile,
                        request.allowOnline,
                        request.maxPlayers,
                        request.lanPort
                    );

                started = result.success;
                error = result.error;

                if (started && result.fellBackToLan)
                {
                    pendingInfoTitle = "Online Play Unavailable";
                    pendingInfoMessage =
                        result.relayError + "\n\n" +
                        "Your world is open on your local network only. " +
                        "Friends on the same network can use Direct Connect.";
                }

                break;
            }

            case ZimboMenuLaunchMode.JoinCode:
                started = await bootstrap.JoinWithCodeFromMenuAsync(
                    request.joinCode,
                    request.profile
                );
                error = bootstrap ? bootstrap.LastMenuError : string.Empty;
                break;

            case ZimboMenuLaunchMode.JoinDirect:
                started = bootstrap.StartClientFromMenu(
                    request.address,
                    request.port,
                    request.profile
                );
                error = "Could not connect. Check the address and port.";
                break;

            default:
                started = false;
                break;
        }

        // Menu có thể đã bị hủy trong lúc chờ (đổi Scene).
        if (!this)
            return;

        launchStarted = true;

        if (started || noticeOpen || ZimboMenuSession.IsReturningToMenu)
            return;

        ShowNotice(
            request.mode == ZimboMenuLaunchMode.HostWorld
                ? "Could Not Open World"
                : "Connection Failed",
            string.IsNullOrEmpty(error)
                ? "Something went wrong. Please try again."
                : error
        );
    }

    private void OnDestroy()
    {
        SetGameplayBlocked(false);
    }

    private void Update()
    {
        if (!initialized)
            return;

        NetState net = GetNetState();

        FollowNetwork(net);
        HandleEscape(net);

        SetGameplayBlocked(
            connectingScreen.activeSelf ||
            pauseScreen.activeSelf ||
            settingsPanel.IsOpen ||
            dialog.IsOpen
        );
    }

    // ==================================================
    // MẠNG
    // ==================================================

    private NetState GetNetState()
    {
        NetworkManager network = Network;

        if (!network)
            return NetState.Offline;

        if (network.IsListening &&
            !network.ShutdownInProgress &&
            (network.IsServer || network.IsConnectedClient))
        {
            return NetState.InGame;
        }

        if (network.IsListening || network.ShutdownInProgress)
            return NetState.Connecting;

        return NetState.Offline;
    }

    private void FollowNetwork(NetState net)
    {
        if (net == NetState.InGame)
        {
            sawInGame = true;
            offlineTime = 0f;

            if (connectingScreen.activeSelf)
                HideAll();

            ShowPendingInfo();
            return;
        }

        // Chỉ quản lý kết nối khi vào World từ Menu chính.
        // Mở thẳng Scene Online trong Editor vẫn dùng OnGUI cũ.
        if (!launchedFromMenu ||
            !launchStarted ||
            noticeOpen ||
            ZimboMenuSession.IsReturningToMenu)
        {
            return;
        }

        bool reconnecting = bootstrap && bootstrap.IsReconnectPending;

        if (net == NetState.Connecting || reconnecting)
        {
            offlineTime = 0f;

            if (!connectingScreen.activeSelf && sawInGame)
            {
                ShowConnecting(
                    "Reconnecting...",
                    "Lost connection. Trying to reconnect."
                );
            }

            return;
        }

        offlineTime += Time.unscaledDeltaTime;

        if (offlineTime < disconnectNoticeDelay)
            return;

        if (!IsJoining)
        {
            ShowNotice(
                "World Closed",
                "The world stopped unexpectedly. It was saved automatically."
            );
            return;
        }

        ShowNotice(
            sawInGame ? "Disconnected" : "Connection Failed",
            sawInGame
                ? "You were disconnected from the world."
                : "Could not reach the world. The host may have closed it, " +
                  "or the code / address is wrong."
        );
    }

    private void ShowPendingInfo()
    {
        if (string.IsNullOrEmpty(pendingInfoMessage) ||
            dialog.IsOpen ||
            pauseScreen.activeSelf)
        {
            return;
        }

        string title = pendingInfoTitle;
        string message = pendingInfoMessage;

        pendingInfoTitle = null;
        pendingInfoMessage = null;

        dimImage.enabled = true;

        dialog.Show(title, message, "OK", () => dimImage.enabled = false, null);
    }

    // ==================================================
    // ESC
    // ==================================================

    private void HandleEscape(NetState net)
    {
        Keyboard keyboard = Keyboard.current;

        if (keyboard == null || !keyboard.escapeKey.wasPressedThisFrame)
            return;

        if (settingsPanel.HandleEscape())
            return;

        if (dialog.IsOpen)
        {
            // Thông báo lỗi chỉ đóng bằng nút.
            if (!noticeOpen)
                dialog.Cancel();

            return;
        }

        if (pauseScreen.activeSelf)
        {
            ShowPause(false);
            return;
        }

        if (connectingScreen.activeSelf)
            return;

        if (net == NetState.InGame && CanOpenPause())
            ShowPause(true);
    }

    private static bool CanOpenPause()
    {
        // Esc của Inventory dùng để hủy kéo; không mở Pause
        // khi Inventory đang mở hoặc đang kéo vật phẩm.
        ZimboOnlineInventoryUI inventoryUI =
            ZimboOnlineInventoryUI.LocalInstance;

        return !inventoryUI ||
               (!inventoryUI.IsInventoryOpen && !inventoryUI.IsDragging);
    }

    // ==================================================
    // MÀN HÌNH
    // ==================================================

    private void HideAll()
    {
        connectingScreen.SetActive(false);
        pauseScreen.SetActive(false);
        settingsPanel.Close();
        dialog.Close();
        noticeOpen = false;

        dimImage.enabled = false;
    }

    private void ShowConnecting(string title, string status)
    {
        HideAll();

        connectingTitleText.text = title;
        connectingStatusText.text = status;
        connectingScreen.SetActive(true);

        dimImage.enabled = true;
    }

    private void ShowPause(bool show)
    {
        HideAll();

        if (!show)
            return;

        NetworkManager network = Network;
        bool isServer = network && network.IsServer;
        bool isHost = network && network.IsHost;

        inviteButton.gameObject.SetActive(isHost);
        saveButton.gameObject.SetActive(isServer);

        ZimboMenuUIBuilder.SetButtonLabel(
            mainMenuButton,
            isServer ? "Save & Quit to Title" : "Disconnect"
        );

        int others = network && isServer
            ? Mathf.Max(0, network.ConnectedClientsIds.Count - (isHost ? 1 : 0))
            : 0;

        pauseNoteText.text = isServer
            ? (others > 0
                ? others + (others == 1 ? " friend" : " friends") +
                  " in your world. The world keeps running."
                : "The world keeps running and is saved automatically.")
            : "The online world keeps running while this menu is open.";

        pauseStatusText.text = string.Empty;

        pauseScreen.SetActive(true);
        dimImage.enabled = true;

        if (EventSystem.current)
            EventSystem.current.SetSelectedGameObject(null);
    }

    // Bấm để đổi âm lượng hiệu ứng: 0 → 25 → 50 → 80 → 100%.
    private void OnSoundClicked()
    {
        float[] steps = { 0f, 0.25f, 0.5f, 0.8f, 1f };
        float current = ZimboSfx.Volume;
        int index = 0;

        for (int i = 0; i < steps.Length; i++)
        {
            if (Mathf.Abs(steps[i] - current) < 0.05f)
                index = i;
        }

        ZimboSfx.Volume = steps[(index + 1) % steps.Length];
        RefreshSoundLabel();
        ZimboSfx.PlayUi(ZimboSfx.Kind.Coin);
    }

    private void RefreshSoundLabel()
    {
        if (soundButton)
            ZimboMenuUIBuilder.SetButtonLabel(soundButton, ZimboSfx.Volume <= 0.001f ? "Sound: Off" : "Sound: " + Mathf.RoundToInt(ZimboSfx.Volume * 100f) + "%");
    }

    private void OpenSettings()
    {
        pauseScreen.SetActive(false);
        settingsPanel.Open();
        dimImage.enabled = true;
    }

    private void ShowNotice(string title, string message)
    {
        HideAll();

        dimImage.enabled = true;
        noticeOpen = true;

        dialog.Show(
            title,
            message,
            "Back to Title",
            () => GoToMainMenu(string.Empty),
            null
        );
    }

    // ==================================================
    // NÚT
    // ==================================================

    private void OnCancelConnectingClicked()
    {
        GoToMainMenu(string.Empty);
    }

    private void OnInviteClicked()
    {
        if (!bootstrap)
            return;

        string code = bootstrap.JoinCode;
        string hex = ColorUtility.ToHtmlStringRGB(inviteCodeColor);

        if (bootstrap.UsesRelay && !string.IsNullOrEmpty(code))
        {
            dialog.Show(
                "Invite Friends",
                "Share this code with your friends:\n\n" +
                "<size=72><color=#" + hex + ">" + code + "</color></size>\n\n" +
                "They choose Multiplayer > Join with Code.",
                "Copy Code",
                () => CopyToClipboard(code, "Join code copied."),
                "Close",
                () => ShowPause(true)
            );

            return;
        }

        string address = GetLocalAddress() + ":" + bootstrap.LanPort;

        dialog.Show(
            "Invite Friends",
            "Online invites are off for this world.\n" +
            "Friends on the same network can use Direct Connect:\n\n" +
            "<size=54><color=#" + hex + ">" + address + "</color></size>",
            "Copy Address",
            () => CopyToClipboard(address, "Address copied."),
            "Close",
            () => ShowPause(true)
        );
    }

    private void CopyToClipboard(string value, string message)
    {
        GUIUtility.systemCopyBuffer = value;

        ShowPause(true);
        pauseStatusText.text = message;
    }

    private void OnSaveClicked()
    {
        ZimboWorldSaveSystem saveSystem = ZimboWorldSaveSystem.Instance;

        bool saved = saveSystem && saveSystem.SaveNow();

        pauseStatusText.text = saved
            ? "World saved at " + DateTime.Now.ToString("HH:mm:ss") + "."
            : "Could not save the world.";
    }

    private void OnMainMenuClicked()
    {
        NetworkManager network = Network;
        bool isServer = network && network.IsServer;

        int others = network && isServer
            ? Mathf.Max(0, network.ConnectedClientsIds.Count - (network.IsHost ? 1 : 0))
            : 0;

        if (isServer && others > 0)
        {
            dialog.ShowConfirm(
                "Save & Quit",
                "The world will be saved and closed.\n" +
                "Your friends will be disconnected.",
                "Save & Quit",
                () => GoToMainMenu(string.Empty)
            );

            return;
        }

        // Giống Minecraft: một mình thì lưu và thoát ngay.
        GoToMainMenu(string.Empty);
    }

    private void OnQuitClicked()
    {
        dialog.ShowConfirm(
            "Quit Game",
            Network && Network.IsServer
                ? "The world will be saved before quitting."
                : "Are you sure you want to quit?",
            "Quit",
            () =>
            {
                // Server lưu World trước khi dừng.
                if (bootstrap)
                    bootstrap.StopFromMenu();

                ZimboMainMenu.QuitGame();
            }
        );
    }

    private void GoToMainMenu(string message)
    {
        if (!ZimboMenuSession.CanLoadMainMenu)
        {
            ShowNotice(
                "Main Menu Missing",
                "Scene " + ZimboMenuSession.MainMenuScene +
                " is not in Build Settings."
            );
            return;
        }

        HideAll();
        ZimboMenuSession.ReturnToMainMenu(message);
    }

    private static string GetLocalAddress()
    {
        try
        {
            foreach (IPAddress address in Dns.GetHostEntry(Dns.GetHostName()).AddressList)
            {
                if (address.AddressFamily == AddressFamily.InterNetwork &&
                    !IPAddress.IsLoopback(address))
                {
                    return address.ToString();
                }
            }
        }
        catch (Exception exception)
        {
            Debug.LogWarning("[Zimbo Menu] Không đọc được IP LAN: " + exception.Message);
        }

        return "127.0.0.1";
    }

    // ==================================================
    // CHẶN GAMEPLAY
    // ==================================================

    private void SetGameplayBlocked(bool value)
    {
        if (blockingGameplay == value)
            return;

        blockingGameplay = value;

        if (value)
            ZimboInputBindings.PushGameplayBlock();
        else
            ZimboInputBindings.PopGameplayBlock();
    }

    // ==================================================
    // DỰNG PREFAB
    // ==================================================

    /// <summary>
    /// Dựng toàn bộ Menu trong World trên GameObject này.
    /// Gọi từ công cụ Editor để tạo prefab.
    /// </summary>
    public void Build(ZimboMenuUIBuilder ui)
    {
        ZimboGameMenuStyle style = ui.Style;

        RectTransform canvas = ui.SetupCanvas(
            gameObject,
            500,
            new Vector2(1920f, 1080f)
        );

        dimImage = ui.CreateFullScreenImage(canvas, "Dim", style.screenDimColor);

        // ---- Connecting ----
        RectTransform connecting = ui.CreateScreen(
            canvas, "Screen_Connecting", 900f, true, out connectingScreen);

        connectingTitleText = ui.CreateHeader(connecting, "Connecting...");
        connectingStatusText = ui.CreateText(
            connecting,
            string.Empty,
            style.bodyFontSize,
            style.mutedTextColor,
            TextAlignmentOptions.Center,
            style.bodyFontSize * 1.4f
        );
        connectingStatusText.name = "Status";
        cancelConnectingButton = ui.CreateButton(connecting, "Cancel", 360f);

        // ---- Game Menu ----
        RectTransform pause = ui.CreateScreen(
            canvas, "Screen_GameMenu", 760f, true, out pauseScreen);

        ui.CreateHeader(pause, "Game Menu");

        float width = style.mainButtonWidth + 80f;

        resumeButton = ui.CreateButton(pause, "Back to Game", width);
        inviteButton = ui.CreateButton(pause, "Invite Friends", width);
        saveButton = ui.CreateButton(pause, "Save World", width);
        settingsButton = ui.CreateButton(pause, "Controls", width);
        soundButton = ui.CreateButton(pause, "Sound: 80%", width);
        mainMenuButton = ui.CreateButton(pause, "Save & Quit to Title", width);
        quitButton = ui.CreateButton(pause, "Quit Game", width);

        pauseNoteText = ui.CreateNote(pause, string.Empty, style.smallFontSize * 1.4f);
        pauseStatusText = ui.CreateNote(pause, string.Empty, style.smallFontSize * 1.4f, true);
        pauseStatusText.name = "Status";

        // ---- Settings + Dialog ----
        settingsPanel = ZimboKeyBindingPanel.Build(ui, canvas);
        dialog = ZimboMenuDialog.Build(ui, canvas);
        settingsPanel.SetDialog(dialog);

        // ---- Gợi ý phím tương tác ([F] Open ...) ----
        // Đặt đầu danh sách để luôn nằm dưới các màn hình Menu.
        interactionPrompt = ZimboInteractionPrompt.Build(ui, canvas);
        interactionPrompt.transform.SetAsFirstSibling();

        // ---- HUD sinh tồn (Đói/Khát/Tiền/Đạn/Màn hình chết) ----
        survivalHud = ZimboSurvivalHUD.Build(ui, canvas);
        survivalHud.transform.SetSiblingIndex(1);
        progressionHud = ZimboProgressionHUD.Build(ui, canvas);
        progressionHud.transform.SetSiblingIndex(2);
        craftingHud = ZimboCraftingHUD.Build(ui, canvas);
        craftingHud.transform.SetSiblingIndex(3);

        inviteCodeColor = style.textHoverColor;

        connectingScreen.SetActive(false);
        pauseScreen.SetActive(false);
        dimImage.enabled = false;
    }
}
