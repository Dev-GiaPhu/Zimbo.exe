using System;
using System.Collections;
using TMPro;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Menu trong World Online (Scene ZimboOnlineWorld).
///
/// - Thực hiện yêu cầu từ Menu chính: kết nối Server hoặc
///   chạy Server với World đã chọn / World mới.
/// - Màn hình Connecting (Cancel về Menu chính).
/// - Esc: Pause. Game online KHÔNG dừng World (GDD JR/JT).
///   Resume, Save World (chỉ Server), Settings, Main Menu, Quit.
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

    [Header("2. Màn hình")]

    [SerializeField] private Image dimImage;
    [SerializeField] private GameObject connectingScreen;
    [SerializeField] private GameObject pauseScreen;
    [SerializeField] private ZimboKeyBindingPanel settingsPanel;
    [SerializeField] private ZimboMenuDialog dialog;

    [Header("3. Connecting")]

    [SerializeField] private TMP_Text connectingTitleText;
    [SerializeField] private TMP_Text connectingStatusText;
    [SerializeField] private Button cancelConnectingButton;

    [Header("4. Pause")]

    [SerializeField] private TMP_Text pauseNoteText;
    [SerializeField] private TMP_Text pauseStatusText;
    [SerializeField] private Button resumeButton;
    [SerializeField] private Button saveButton;
    [SerializeField] private Button settingsButton;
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

    private NetworkManager Network =>
        bootstrap && bootstrap.Manager
            ? bootstrap.Manager
            : NetworkManager.Singleton;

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
        saveButton.onClick.AddListener(OnSaveClicked);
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

        if (bootstrap && hideDevelopmentGUI)
            bootstrap.ShowDevelopmentGUI = false;

        ShowConnecting(
            request.mode == ZimboMenuLaunchMode.JoinServer
                ? "Connecting..."
                : "Starting World...",
            request.mode == ZimboMenuLaunchMode.JoinServer
                ? "Joining " + request.address + ":" + request.port
                : "Loading the world, please wait."
        );

        // Chờ một khung hình để mọi hệ thống trong Scene
        // (SaveSystem, NetworkManager, Bootstrap) sẵn sàng.
        yield return null;

        ExecuteLaunch(request);
    }

    private void ExecuteLaunch(ZimboMenuLaunchRequest request)
    {
        launchStarted = true;

        if (!bootstrap)
        {
            ShowNotice(
                "Error",
                "ZimboNetcodeBootstrap is missing from this scene."
            );
            return;
        }

        bool started;

        switch (request.mode)
        {
            case ZimboMenuLaunchMode.JoinServer:
                started = bootstrap.StartClientFromMenu(
                    request.address,
                    request.port,
                    request.profile
                );
                break;

            case ZimboMenuLaunchMode.HostNewWorld:
                started = bootstrap.StartServerFromMenu(
                    null,
                    request.newWorldName,
                    request.port
                );
                break;

            case ZimboMenuLaunchMode.HostExistingWorld:
                started = bootstrap.StartServerFromMenu(
                    request.worldId,
                    null,
                    request.port
                );
                break;

            default:
                started = false;
                break;
        }

        if (!started)
        {
            ShowNotice(
                request.mode == ZimboMenuLaunchMode.JoinServer
                    ? "Connection Failed"
                    : "Could Not Start World",
                request.mode == ZimboMenuLaunchMode.JoinServer
                    ? "Could not connect to the server. Check the address and port."
                    : "The world could not be started. The port may already be in use."
            );
        }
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

        ShowNotice(
            sawInGame ? "Disconnected" : "Connection Failed",
            sawInGame
                ? "You were disconnected from the server."
                : "Could not connect to the server. Check the address and port."
        );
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

        saveButton.gameObject.SetActive(isServer);

        pauseNoteText.text = isServer
            ? "The world keeps running while this menu is open. " +
              "It is also saved automatically."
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

    private void ShowNotice(string title, string message)
    {
        HideAll();

        dimImage.enabled = true;
        noticeOpen = true;

        dialog.Show(
            title,
            message,
            "Main Menu",
            () => GoToMainMenu(string.Empty),
            null
        );
    }

    // ==================================================
    // NÚT
    // ==================================================

    private void OnCancelConnectingClicked()
    {
        GoToMainMenu("Connection cancelled.");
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

        dialog.ShowConfirm(
            "Main Menu",
            network && network.IsServer
                ? "The world will be saved and the server will stop. " +
                  "Other players will be disconnected."
                : "Leave this world and return to the main menu?",
            "Leave",
            () => GoToMainMenu("You left the world.")
        );
    }

    private void OnQuitClicked()
    {
        dialog.ShowConfirm(
            "Quit Game",
            "Are you sure you want to quit?",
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
    /// Dựng toàn bộ Menu Tạm dừng trên GameObject này.
    /// Gọi từ công cụ Editor để tạo prefab.
    /// </summary>
    public void Build(ZimboMenuUIBuilder ui)
    {
        RectTransform canvas = ui.SetupCanvas(
            gameObject,
            500,
            new Vector2(1920f, 1080f)
        );

        dimImage = ui.CreateFullScreenImage(canvas, "Dim", ui.Style.screenDimColor);

        // ---- Connecting ----
        RectTransform connecting = ui.CreateScreen(
            canvas, "Screen_Connecting", 820f, true, out connectingScreen);

        connectingTitleText = ui.CreateHeader(connecting, "Connecting...");
        connectingStatusText = ui.CreateText(
            connecting,
            string.Empty,
            ui.Style.bodyFontSize,
            ui.Style.mutedTextColor,
            TextAlignmentOptions.Center,
            100f
        );
        connectingStatusText.name = "Status";
        cancelConnectingButton = ui.CreateButton(connecting, "Cancel");

        // ---- Pause ----
        RectTransform pause = ui.CreateScreen(
            canvas, "Screen_Pause", 760f, true, out pauseScreen);

        ui.CreateHeader(pause, "Paused");
        pauseNoteText = ui.CreateNote(pause, string.Empty, 70f);

        resumeButton = ui.CreateButton(pause, "Resume");
        saveButton = ui.CreateButton(pause, "Save World");
        settingsButton = ui.CreateButton(pause, "Settings");
        mainMenuButton = ui.CreateButton(pause, "Main Menu");
        quitButton = ui.CreateButton(pause, "Quit Game");

        pauseStatusText = ui.CreateNote(pause, string.Empty, 40f);
        pauseStatusText.name = "Status";

        // ---- Settings + Dialog ----
        settingsPanel = ZimboKeyBindingPanel.Build(ui, canvas);
        dialog = ZimboMenuDialog.Build(ui, canvas);
        settingsPanel.SetDialog(dialog);

        connectingScreen.SetActive(false);
        pauseScreen.SetActive(false);
        dimImage.enabled = false;
    }
}
