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
    [Tooltip("Màu nền che kín màn hình khi đang Loading/kết nối (đục để không lộ HUD phía sau).")]
    [SerializeField] private Color connectingBackdropColor = new Color(0.035f, 0.04f, 0.03f, 1f);
    [SerializeField] private GameObject connectingScreen;
    [SerializeField] private GameObject pauseScreen;
    [SerializeField] private ZimboKeyBindingPanel settingsPanel;
    [SerializeField] private ZimboMenuDialog dialog;
    [SerializeField] private ZimboInteractionPrompt interactionPrompt;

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
    [SerializeField] private Button friendlyFireButton;
    [SerializeField] private Button settingsButton;
    [SerializeField] private Button soundButton;
    [SerializeField] private Button mainMenuButton;
    [SerializeField] private Button quitButton;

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
        if (friendlyFireButton)
            friendlyFireButton.onClick.AddListener(OnFriendlyFireClicked);
        settingsButton.onClick.AddListener(OpenSettings);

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
        AnimateConnecting();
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
                : "Could not join the world. The host may have closed it, " +
                  "the code / address is wrong, or the host is on a " +
                  "different game version (you have v" + Application.version +
                  "; everyone must use the same version)."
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

        // Bảng chế tạo đóng bằng Esc: không mở Pause cùng frame.
        ZimboCraftingStationUI crafting = ZimboCraftingStationUI.Instance;

        if (crafting && (crafting.IsOpen || crafting.ClosedThisFrame))
            return false;

        // Esc đang dùng để hủy gõ chat / đóng máy bán hàng.
        if (ZimboChatUI.BlocksPause || ZimboVendingMachineUI.BlocksPause || ZimboFlagNameDialog.BlocksPause ||
            ZimboAdminPanel.BlocksPause)
            return false;

        return !inventoryUI ||
               (!inventoryUI.IsInventoryOpen && !inventoryUI.IsDragging);
    }

    // ==================================================
    // MÀN HÌNH
    // ==================================================

    private Color dimNormalColor;
    private bool dimNormalCached;
    private string connectingBaseTitle;
    private string connectingBaseStatus;

    private void SetDimOpaque(bool opaque)
    {
        if (!dimImage)
            return;

        if (!dimNormalCached)
        {
            dimNormalColor = dimImage.color;
            dimNormalCached = true;
        }

        dimImage.color = opaque ? connectingBackdropColor : dimNormalColor;
    }

    // Hiệu ứng Loading: dấu chấm chạy ở tiêu đề + thanh pixel chạy qua lại dưới dòng trạng thái.
    private void AnimateConnecting()
    {
        if (!connectingScreen || !connectingScreen.activeSelf || connectingBaseTitle == null)
            return;

        float t = Time.unscaledTime;
        string title = connectingBaseTitle.TrimEnd('.');
        connectingTitleText.text = title + new string('.', 1 + (int)(t * 3f) % 3).PadRight(3);

        const int width = 14;
        const int block = 4;
        float ping = Mathf.PingPong(t * 9f, width - block);
        int start = Mathf.RoundToInt(ping);
        var bar = new System.Text.StringBuilder(width + 2);
        bar.Append('[');
        for (int i = 0; i < width; i++)
            bar.Append(i >= start && i < start + block ? '#' : ' ');
        bar.Append(']');

        connectingStatusText.text = string.IsNullOrEmpty(connectingBaseStatus)
            ? bar.ToString()
            : connectingBaseStatus + "\n" + bar;
    }

    private void HideAll()
    {
        SetDimOpaque(false);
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

        connectingBaseTitle = title ?? string.Empty;
        connectingBaseStatus = status ?? string.Empty;
        connectingTitleText.text = title;
        connectingStatusText.text = status;
        connectingScreen.SetActive(true);

        dimImage.enabled = true;
        SetDimOpaque(true);
        AnimateConnecting();
    }

    private void ShowPause(bool show)
    {
        HideAll();

        if (!show)
            return;

        NetworkManager network = Network;
        bool isServer = network && network.IsServer;
        bool isHost = network && network.IsHost;

        // Menu tạm dừng: đóng mọi bảng đang mở để không chồng lên nhau.
        ZimboPanelGroup.CloseCurrent();

        // Mở menu tạm dừng là lúc dễ thoát game nhất: lưu luôn.
        if (isServer && ZimboWorldSaveSystem.Instance && ZimboWorldSaveSystem.Instance.IsReady)
            ZimboWorldSaveSystem.Instance.SaveNow();

        inviteButton.gameObject.SetActive(isHost);
        saveButton.gameObject.SetActive(isServer);
        if (friendlyFireButton)
        {
            friendlyFireButton.gameObject.SetActive(isHost);
            RefreshFriendlyFireLabel();
        }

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

    private void OpenSettings()
    {
        pauseScreen.SetActive(false);
        settingsPanel.Open();
        dimImage.enabled = true;
    }

    private void OnFriendlyFireClicked()
    {
        NetworkManager network = Network;
        if (!network || !network.IsHost)
            return;

        bool next = !ZimboOnlinePlayerBuilder.FriendlyFireEnabled;
        if (!ZimboOnlinePlayerBuilder.SetHostFriendlyFire(next))
        {
            pauseStatusText.text = "Could not update the room setting.";
            return;
        }

        RefreshFriendlyFireLabel();
        pauseStatusText.text = next
            ? "Players can damage each other."
            : "Player damage is disabled between teammates.";
        ZimboSfx.PlayUi(ZimboSfx.Kind.Coin);
    }

    private void RefreshFriendlyFireLabel()
    {
        if (friendlyFireButton)
            ZimboMenuUIBuilder.SetButtonLabel(
                friendlyFireButton,
                "Friendly Fire: " + (ZimboOnlinePlayerBuilder.FriendlyFireEnabled ? "ON" : "OFF")
            );
    }

    private void ShowNotice(string title, string message)
    {
        HideAll();

        // Che đen toàn màn hình: khi Host thoát, chunk đã bị gỡ
        // nhưng công trình vẫn còn hiện, nhìn như bị lỗi.
        dimImage.enabled = true;
        SetDimOpaque(true);
        dimImage.color = Color.black;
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
        friendlyFireButton = ui.CreateButton(pause, "Friendly Fire: OFF", width);
        settingsButton = ui.CreateButton(pause, "Controls", width);
        Button musicButton = ui.CreateButton(pause, "Music: 80%", width);
        Button effectsButton = ui.CreateButton(pause, "Sound Effects: 80%", width);
        ZimboAudioSettingsUI.Author(musicButton, ZimboAudioSettingsUI.Channel.Music);
        ZimboAudioSettingsUI.Author(effectsButton, ZimboAudioSettingsUI.Channel.Sound);
        mainMenuButton = ui.CreateButton(pause, "Save & Quit to Title", width);
        quitButton = ui.CreateButton(pause, "Quit Game", width);

        pauseNoteText = ui.CreateNote(pause, string.Empty, style.smallFontSize * 1.4f);
        pauseStatusText = ui.CreateNote(pause, string.Empty, style.smallFontSize * 1.4f, true);
        pauseStatusText.name = "Status";

        // ---- Settings + Dialog ----
        settingsPanel = ZimboKeyBindingPanel.Build(ui, canvas);
        dialog = ZimboMenuDialog.Build(ui, canvas);
        settingsPanel.SetDialog(dialog);

        // ---- Gợi ý phím tương tác ([E] Open ...) ----
        // Đặt đầu danh sách để luôn nằm dưới các màn hình Menu.
        interactionPrompt = ZimboInteractionPrompt.Build(ui, canvas);
        interactionPrompt.transform.SetAsFirstSibling();

        inviteCodeColor = style.textHoverColor;

        connectingScreen.SetActive(false);
        pauseScreen.SetActive(false);
        dimImage.enabled = false;
    }
}
