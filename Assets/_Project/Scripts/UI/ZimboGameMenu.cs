using System;
using System.Collections.Generic;
using System.Globalization;
using TMPro;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Menu Game theo GDD (CORE-08 / M26).
///
/// - Menu chính: Chơi (kết nối Server), Thế giới (Server),
///   Cài đặt, Thoát.
/// - Thế giới: danh sách World, Tiếp tục World gần nhất,
///   Mở World đã chọn, World mới (Seed ngẫu nhiên, người
///   chơi không nhập Seed), Xóa World (có xác nhận).
///   Chỉ có trong Unity Editor hoặc Dedicated Server Build.
/// - Cài đặt: gán lại phím (không trùng phím, lưu trên máy,
///   dùng chung mọi World, khôi phục mặc định có xác nhận,
///   chuột không đổi được).
/// - Esc trong game: Tạm dừng. Game online KHÔNG dừng World.
///
/// Toàn bộ giao diện được dựng bằng code khi chạy, nên không
/// cần sửa Scene. Menu tự tạo trong Scene có
/// ZimboNetcodeBootstrap. Giao diện lấy từ
/// Resources/UI/ZimboGameMenuStyle (nếu có).
/// </summary>
[DisallowMultipleComponent]
public sealed class ZimboGameMenu : MonoBehaviour
{
    [Header("1. Liên kết")]

    [Tooltip(
        "Bootstrap kết nối mạng. " +
        "Bỏ trống để tự tìm trong Scene."
    )]
    [SerializeField]
    private ZimboNetcodeBootstrap bootstrap;

    [Tooltip(
        "Giao diện Menu. Bỏ trống để tải từ " +
        "Resources/UI/ZimboGameMenuStyle."
    )]
    [SerializeField]
    private ZimboGameMenuStyle style;

    [Header("2. Hiển thị")]

    [Tooltip(
        "Ẩn bảng kết nối OnGUI kiểm thử khi Menu hoạt động."
    )]
    [SerializeField]
    private bool hideDevelopmentGUI = true;

    [Tooltip("Thứ tự vẽ Canvas Menu (trên các UI khác).")]
    [SerializeField]
    private int canvasSortingOrder = 500;

    [Tooltip("Độ phân giải tham chiếu của Canvas Scaler.")]
    [SerializeField]
    private Vector2 referenceResolution =
        new Vector2(1920f, 1080f);

    [Tooltip("Tên game hiển thị trên Menu chính.")]
    [SerializeField]
    private string gameTitle = "ZIMBO.EXE";

    // ==================================================
    // TỰ TẠO MENU
    // ==================================================

    [RuntimeInitializeOnLoadMethod(
        RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void AutoCreate()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
        SceneManager.sceneLoaded += OnSceneLoaded;

        TryCreateInScene();
    }

    private static void OnSceneLoaded(
        Scene scene,
        LoadSceneMode mode)
    {
        TryCreateInScene();
    }

    private static void TryCreateInScene()
    {
#if UNITY_SERVER
        // Dedicated Server Build không có màn hình.
        return;
#else
        if (Application.isBatchMode)
            return;

        if (FindFirstObjectByType<ZimboGameMenu>())
            return;

        if (!FindFirstObjectByType<ZimboNetcodeBootstrap>())
            return;

        new GameObject("ZimboGameMenu")
            .AddComponent<ZimboGameMenu>();
#endif
    }

    // ==================================================
    // TRẠNG THÁI
    // ==================================================

    private enum Screen
    {
        None,
        Main,
        Connect,
        Connecting,
        Worlds,
        Pause,
        Settings
    }

    private enum NetState
    {
        Offline,
        Connecting,
        InGame
    }

    private Screen screen = Screen.Main;

    private Screen settingsReturnScreen = Screen.Main;

    private bool blockingGameplay;

    private bool wasInGame;

    private string mainMessage = string.Empty;

    // Gán lại phím.
    private bool listening;
    private ZimboInputAction listenAction;
    private int listenSlot;

    // World đang chọn trong danh sách.
    private string selectedWorldId = string.Empty;

    private readonly List<ZimboWorldInfo> worlds =
        new List<ZimboWorldInfo>();

    // ==================================================
    // UI
    // ==================================================

    private TMP_FontAsset bodyFont;
    private TMP_FontAsset titleFont;

    private RectTransform canvasRoot;
    private Image dimImage;

    private readonly Dictionary<Screen, GameObject> screens =
        new Dictionary<Screen, GameObject>();

    private TMP_Text mainStatusText;

    private TMP_InputField addressField;
    private TMP_InputField portField;
    private TMP_InputField profileField;
    private TMP_Text connectStatusText;

    private TMP_Text connectingStatusText;

    private RectTransform worldListContent;
    private TMP_InputField serverPortField;
    private TMP_Text worldNoteText;
    private TMP_Text worldStatusText;
    private Button continueButton;
    private Button openWorldButton;
    private Button newWorldButton;
    private Button deleteWorldButton;
    private Button restartWorldButton;

    private Button pauseSaveButton;
    private TMP_Text pauseNoteText;
    private TMP_Text pauseStatusText;

    private TMP_Text settingsStatusText;

    private readonly Dictionary<ZimboInputAction, Button[]>
        bindingButtons =
            new Dictionary<ZimboInputAction, Button[]>();

    // Hộp thoại (xác nhận, nhập tên, chờ phím).
    private GameObject modalRoot;
    private TMP_Text modalTitleText;
    private TMP_Text modalMessageText;
    private TMP_InputField modalInput;
    private Button modalYesButton;
    private Button modalNoButton;
    private Button modalExtraButton;
    private Action modalYes;
    private Action modalNo;
    private Action modalExtra;

    private bool ModalOpen =>
        modalRoot && modalRoot.activeSelf;

    // ==================================================
    // VÒNG ĐỜI
    // ==================================================

    private void Awake()
    {
        if (!bootstrap)
        {
            bootstrap =
                FindFirstObjectByType<ZimboNetcodeBootstrap>();
        }

        if (!style)
        {
            style = Resources.Load<ZimboGameMenuStyle>(
                ZimboGameMenuStyle.ResourcesPath
            );
        }

        if (!style)
        {
            // Không có asset: dùng giá trị mặc định.
            style =
                ScriptableObject.CreateInstance<ZimboGameMenuStyle>();
        }

        bodyFont = style.bodyFont
            ? style.bodyFont
            : TMP_Settings.defaultFontAsset;

        titleFont = style.titleFont
            ? style.titleFont
            : bodyFont;

        EnsureEventSystem();
        BuildUI();

        ZimboInputBindings.BindingsChanged +=
            RefreshBindingButtons;
    }

    private void Start()
    {
        if (bootstrap && hideDevelopmentGUI)
            bootstrap.ShowDevelopmentGUI = false;

        // Nếu vào Scene khi đã có phiên mạng (ví dụ
        // Server tự khởi động), không che màn hình.
        ShowScreen(
            GetNetState() == NetState.InGame
                ? Screen.None
                : Screen.Main
        );
    }

    private void OnDestroy()
    {
        ZimboInputBindings.BindingsChanged -=
            RefreshBindingButtons;

        SetGameplayBlocked(false);

        if (bootstrap && hideDevelopmentGUI)
            bootstrap.ShowDevelopmentGUI = true;
    }

    private void Update()
    {
        NetState net = GetNetState();

        FollowNetworkState(net);

        if (listening)
        {
            UpdateRebindListening();
        }
        else
        {
            HandleEscape(net);
        }

        UpdateLiveTexts(net);

        SetGameplayBlocked(
            screen != Screen.None ||
            ModalOpen ||
            listening
        );
    }

    // ==================================================
    // MẠNG
    // ==================================================

    private NetworkManager Network =>
        bootstrap && bootstrap.Manager
            ? bootstrap.Manager
            : NetworkManager.Singleton;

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

    private void FollowNetworkState(NetState net)
    {
        if (net == NetState.InGame)
        {
            wasInGame = true;

            // Đã vào World: đóng các màn hình trước game.
            if (screen == Screen.Main ||
                screen == Screen.Connect ||
                screen == Screen.Connecting ||
                screen == Screen.Worlds)
            {
                CloseModal();
                ShowScreen(Screen.None);
            }

            return;
        }

        if (net == NetState.Connecting)
        {
            if (screen == Screen.Main ||
                screen == Screen.Connect ||
                screen == Screen.Worlds ||
                screen == Screen.None ||
                screen == Screen.Pause)
            {
                CloseModal();
                ShowScreen(Screen.Connecting);
            }

            return;
        }

        // Offline.
        if (screen == Screen.None ||
            screen == Screen.Pause ||
            screen == Screen.Connecting ||
            (screen == Screen.Settings &&
             settingsReturnScreen == Screen.Pause))
        {
            if (wasInGame)
                mainMessage = "Đã rời World.";

            wasInGame = false;

            StopListening();
            CloseModal();
            ShowScreen(Screen.Main);
        }
    }

    // ==================================================
    // PHÍM ESC
    // ==================================================

    private void HandleEscape(NetState net)
    {
        Keyboard keyboard = Keyboard.current;

        if (keyboard == null ||
            !keyboard.escapeKey.wasPressedThisFrame)
        {
            return;
        }

        if (ModalOpen)
        {
            Action no = modalNo;
            CloseModal();
            no?.Invoke();
            return;
        }

        switch (screen)
        {
            case Screen.Settings:
                ShowScreen(settingsReturnScreen);
                break;

            case Screen.Connect:
            case Screen.Worlds:
                ShowScreen(Screen.Main);
                break;

            case Screen.Pause:
                ShowScreen(Screen.None);
                break;

            case Screen.None:
                if (net == NetState.InGame &&
                    CanOpenPause())
                {
                    ShowScreen(Screen.Pause);
                }

                break;
        }
    }

    private static bool CanOpenPause()
    {
        // Esc của Inventory dùng để hủy kéo; không mở
        // Tạm dừng khi Inventory đang mở hoặc đang kéo.
        ZimboOnlineInventoryUI inventoryUI =
            ZimboOnlineInventoryUI.LocalInstance;

        return !inventoryUI ||
               (!inventoryUI.IsInventoryOpen &&
                !inventoryUI.IsDragging);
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
    // CHUYỂN MÀN HÌNH
    // ==================================================

    private void ShowScreen(Screen next)
    {
        if (next != Screen.Settings)
            StopListening();

        screen = next;

        foreach (KeyValuePair<Screen, GameObject> pair in screens)
            pair.Value.SetActive(pair.Key == next);

        dimImage.enabled = next != Screen.None;

        // Menu trước game che hẳn World phía sau.
        Color dim = style.screenDimColor;

        if (next == Screen.Main ||
            next == Screen.Connect ||
            next == Screen.Worlds ||
            next == Screen.Connecting ||
            (next == Screen.Settings &&
             settingsReturnScreen != Screen.Pause))
        {
            dim.a = Mathf.Max(dim.a, 0.95f);
        }

        dimImage.color = dim;

        switch (next)
        {
            case Screen.Main:
                mainStatusText.text = mainMessage;
                break;

            case Screen.Connect:
                connectStatusText.text = string.Empty;
                break;

            case Screen.Worlds:
                RefreshWorldList();
                worldStatusText.text = string.Empty;
                break;

            case Screen.Pause:
                RefreshPause();
                break;

            case Screen.Settings:
                settingsStatusText.text = string.Empty;
                RefreshBindingButtons();
                break;
        }

        EventSystem.current?.SetSelectedGameObject(null);
    }

    private void UpdateLiveTexts(NetState net)
    {
        if (screen == Screen.Connecting && bootstrap)
            connectingStatusText.text = bootstrap.Status;
    }

    // ==================================================
    // HÀNH ĐỘNG: MENU CHÍNH / KẾT NỐI
    // ==================================================

    private void OnPlayClicked()
    {
        mainMessage = string.Empty;
        ShowScreen(Screen.Connect);
    }

    private void OnWorldsClicked()
    {
        mainMessage = string.Empty;
        ShowScreen(Screen.Worlds);
    }

    private void OnSettingsClicked(Screen returnTo)
    {
        settingsReturnScreen = returnTo;
        ShowScreen(Screen.Settings);
    }

    private void OnConnectClicked()
    {
        if (!bootstrap)
        {
            connectStatusText.text =
                "Thiếu ZimboNetcodeBootstrap trong Scene.";
            return;
        }

        bool started = bootstrap.StartClientFromMenu(
            addressField.text.Trim(),
            portField.text.Trim(),
            profileField.text.Trim()
        );

        if (started)
        {
            ShowScreen(Screen.Connecting);
        }
        else
        {
            connectStatusText.text = bootstrap.Status;
        }
    }

    private void OnCancelConnectingClicked()
    {
        if (bootstrap)
            bootstrap.StopFromMenu();

        wasInGame = false;
        mainMessage = "Đã hủy kết nối.";
        ShowScreen(Screen.Main);
    }

    private void OnQuitClicked()
    {
        ShowConfirm(
            "Thoát game",
            "Bạn có chắc muốn thoát game?",
            "Thoát",
            QuitGame
        );
    }

    private void QuitGame()
    {
        // Server lưu World trước khi dừng.
        if (bootstrap)
            bootstrap.StopFromMenu();

#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }

    // ==================================================
    // HÀNH ĐỘNG: THẾ GIỚI (SERVER)
    // ==================================================

    private void RefreshWorldList()
    {
        worlds.Clear();

        ZimboWorldSaveSystem saveSystem =
            ZimboWorldSaveSystem.Instance;

        string preparedId = saveSystem
            ? saveSystem.PreparedServerWorldId
            : string.Empty;

        bool readOnly =
            saveSystem && saveSystem.IsReadOnlyNetworkClient;

        bool canUse =
            ZimboNetcodeBootstrap.CanRunServerInThisBuild &&
            saveSystem &&
            !readOnly &&
            (saveSystem.CanUseServerWorldMenu ||
             !string.IsNullOrEmpty(preparedId));

        if (canUse && string.IsNullOrEmpty(preparedId))
            worlds.AddRange(saveSystem.GetWorldsForServerMenu());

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

        // Vẽ lại danh sách.
        for (int i = worldListContent.childCount - 1; i >= 0; i--)
            Destroy(worldListContent.GetChild(i).gameObject);

        foreach (ZimboWorldInfo info in worlds)
        {
            string id = info.worldId;

            Button button = CreateButton(
                worldListContent,
                FormatWorldLine(info),
                () =>
                {
                    selectedWorldId = id;
                    RefreshWorldSelection();
                },
                0f,
                64f
            );

            button.name = "World_" + id;

            TMP_Text label =
                button.GetComponentInChildren<TMP_Text>();

            label.alignment = TextAlignmentOptions.MidlineLeft;
            label.margin = new Vector4(24f, 0f, 24f, 0f);
        }

        bool hasPrepared = !string.IsNullOrEmpty(preparedId);

        if (!ZimboNetcodeBootstrap.CanRunServerInThisBuild)
        {
            worldNoteText.text =
                "Bản build này chỉ là Client. Hãy dùng " +
                "Dedicated Server để tạo hoặc mở World.";
        }
        else if (readOnly)
        {
            worldNoteText.text =
                "Máy này đã vào chế độ Client. " +
                "Khởi động lại game để chạy Server.";
        }
        else if (hasPrepared)
        {
            worldNoteText.text =
                "Phiên này đã mở World \"" +
                saveSystem.WorldName +
                "\". Chỉ chạy lại được World này; " +
                "khởi động lại game để chọn World khác.";
        }
        else if (!canUse)
        {
            worldNoteText.text =
                "Không đọc được danh sách World lúc này.";
        }
        else if (worlds.Count == 0)
        {
            worldNoteText.text =
                "Chưa có World nào. Hãy tạo World mới.";
        }
        else
        {
            worldNoteText.text =
                "Mỗi World độc lập, có Seed ngẫu nhiên " +
                "và được tự động lưu.";
        }

        bool listMode = canUse && !hasPrepared;

        continueButton.gameObject.SetActive(listMode);
        openWorldButton.gameObject.SetActive(listMode);
        newWorldButton.gameObject.SetActive(listMode);
        deleteWorldButton.gameObject.SetActive(listMode);
        restartWorldButton.gameObject.SetActive(
            canUse && hasPrepared
        );

        continueButton.interactable = worlds.Count > 0;

        RefreshWorldSelection();
    }

    private void RefreshWorldSelection()
    {
        bool hasSelection =
            !string.IsNullOrEmpty(selectedWorldId);

        openWorldButton.interactable = hasSelection;
        deleteWorldButton.interactable = hasSelection;

        for (int i = 0; i < worldListContent.childCount; i++)
        {
            Transform child = worldListContent.GetChild(i);

            bool selected =
                child.name == "World_" + selectedWorldId;

            Image image = child.GetComponent<Image>();

            if (image)
            {
                image.color = selected
                    ? style.selectedColor
                    : style.buttonColor;
            }
        }
    }

    private void OnContinueWorldClicked()
    {
        if (worlds.Count == 0)
            return;

        // Danh sách đã sắp xếp: phần tử đầu lưu gần nhất.
        StartServer(worlds[0].worldId, null);
    }

    private void OnOpenWorldClicked()
    {
        if (string.IsNullOrEmpty(selectedWorldId))
            return;

        StartServer(selectedWorldId, null);
    }

    private void OnRestartWorldClicked()
    {
        ZimboWorldSaveSystem saveSystem =
            ZimboWorldSaveSystem.Instance;

        if (!saveSystem)
            return;

        StartServer(saveSystem.PreparedServerWorldId, null);
    }

    private void OnNewWorldClicked()
    {
        ShowTextInput(
            "World mới",
            "Đặt tên cho World mới. Seed được tạo ngẫu nhiên.",
            "World " + (worlds.Count + 1),
            "Tạo",
            name =>
            {
                StartServer(
                    null,
                    string.IsNullOrWhiteSpace(name)
                        ? "World " + (worlds.Count + 1)
                        : name.Trim()
                );
            }
        );
    }

    private void OnDeleteWorldClicked()
    {
        ZimboWorldInfo info =
            worlds.Find(w => w.worldId == selectedWorldId);

        if (info == null)
            return;

        ShowConfirm(
            "Xóa World",
            "Xóa vĩnh viễn World \"" + info.worldName +
            "\"?\nKhông thể khôi phục sau khi xóa.",
            "Xóa",
            () =>
            {
                ZimboWorldSaveSystem saveSystem =
                    ZimboWorldSaveSystem.Instance;

                bool deleted =
                    saveSystem &&
                    saveSystem.DeleteWorldFromServerMenu(
                        info.worldId
                    );

                selectedWorldId = string.Empty;

                RefreshWorldList();

                worldStatusText.text = deleted
                    ? "Đã xóa World \"" + info.worldName + "\"."
                    : "Không xóa được World.";
            }
        );
    }

    private void StartServer(
        string worldId,
        string newWorldName)
    {
        if (!bootstrap)
        {
            worldStatusText.text =
                "Thiếu ZimboNetcodeBootstrap trong Scene.";
            return;
        }

        bool started = bootstrap.StartServerFromMenu(
            worldId,
            newWorldName,
            serverPortField.text.Trim()
        );

        if (!started)
        {
            worldStatusText.text = bootstrap.Status;

            // Trạng thái World có thể đã thay đổi.
            RefreshWorldList();
        }
    }

    // ==================================================
    // HÀNH ĐỘNG: TẠM DỪNG
    // ==================================================

    private void RefreshPause()
    {
        NetworkManager network = Network;

        bool isServer = network && network.IsServer;

        pauseSaveButton.gameObject.SetActive(isServer);

        pauseNoteText.text = isServer
            ? "World vẫn chạy khi mở Menu. " +
              "World được tự động lưu."
            : "World online vẫn tiếp tục khi mở Menu. " +
              "Server tự động lưu World.";

        pauseStatusText.text = string.Empty;
    }

    private void OnSaveWorldClicked()
    {
        ZimboWorldSaveSystem saveSystem =
            ZimboWorldSaveSystem.Instance;

        bool saved = saveSystem && saveSystem.SaveNow();

        pauseStatusText.color = saved
            ? style.mutedTextColor
            : style.warningTextColor;

        pauseStatusText.text = saved
            ? "Đã lưu World lúc " +
              DateTime.Now.ToString("HH:mm:ss")
            : "Không lưu được World.";
    }

    private void OnBackToMainClicked()
    {
        NetworkManager network = Network;

        string message = network && network.IsServer
            ? "World sẽ được lưu rồi dừng Server. " +
              "Người chơi khác sẽ bị ngắt kết nối."
            : "Ngắt kết nối khỏi Server?";

        ShowConfirm(
            "Về Menu chính",
            message,
            "Đồng ý",
            () =>
            {
                if (bootstrap)
                    bootstrap.StopFromMenu();

                wasInGame = false;
                mainMessage = "Đã rời World.";
                ShowScreen(Screen.Main);
            }
        );
    }

    // ==================================================
    // HÀNH ĐỘNG: CÀI ĐẶT PHÍM
    // ==================================================

    private void RefreshBindingButtons()
    {
        foreach (
            KeyValuePair<ZimboInputAction, Button[]> pair
            in bindingButtons)
        {
            for (int slot = 0; slot < pair.Value.Length; slot++)
            {
                Button button = pair.Value[slot];

                Key key =
                    ZimboInputBindings.GetKey(pair.Key, slot);

                bool active =
                    listening &&
                    listenAction == pair.Key &&
                    listenSlot == slot;

                SetButtonLabel(
                    button,
                    active
                        ? "..."
                        : key == Key.None
                            ? "-"
                            : ZimboInputBindings.GetKeyLabel(key)
                );

                Image image = button.GetComponent<Image>();

                if (image)
                {
                    image.color = active
                        ? style.selectedColor
                        : style.buttonColor;
                }
            }
        }
    }

    private void BeginListening(
        ZimboInputAction action,
        int slot)
    {
        listening = true;
        listenAction = action;
        listenSlot = slot;

        settingsStatusText.text = string.Empty;

        ShowModal(
            "Gán phím",
            "Nhấn phím mới cho \"" +
            ZimboInputBindings.GetActionLabel(action) + "\" (" +
            (slot == 0 ? "phím chính" : "phím phụ") + ").\n" +
            "Esc: hủy.",
            null,
            null,
            "Hủy",
            StopListening,
            slot > 0 ? "Bỏ phím phụ" : null,
            slot > 0 ? (Action)ClearListeningSlot : null
        );

        RefreshBindingButtons();
    }

    private void StopListening()
    {
        if (!listening)
            return;

        listening = false;

        CloseModal();

        RefreshBindingButtons();
    }

    private void ClearListeningSlot()
    {
        ZimboInputBindings.TryRebind(
            listenAction,
            listenSlot,
            Key.None,
            out _,
            out _
        );

        StopListening();
    }

    private void UpdateRebindListening()
    {
        Keyboard keyboard = Keyboard.current;

        if (keyboard == null)
            return;

        if (keyboard.escapeKey.wasPressedThisFrame)
        {
            StopListening();
            return;
        }

        foreach (KeyControl control in keyboard.allKeys)
        {
            if (control == null ||
                !control.wasPressedThisFrame)
            {
                continue;
            }

            Key key = control.keyCode;

            if (!ZimboInputBindings.IsValidKey(key))
                continue;

            if (ZimboInputBindings.TryRebind(
                listenAction,
                listenSlot,
                key,
                out ZimboInputAction owner,
                out int ownerSlot))
            {
                StopListening();

                settingsStatusText.color = style.mutedTextColor;
                settingsStatusText.text =
                    "Đã gán " +
                    ZimboInputBindings.GetKeyLabel(key) +
                    " cho \"" +
                    ZimboInputBindings.GetActionLabel(listenAction) +
                    "\".";
            }
            else if (ownerSlot >= 0)
            {
                // Q324: không cho trùng phím, cảnh báo và
                // yêu cầu chọn phím khác (vẫn đang chờ phím).
                modalMessageText.color = style.warningTextColor;
                modalMessageText.text =
                    "Phím " +
                    ZimboInputBindings.GetKeyLabel(key) +
                    " đang dùng cho \"" +
                    ZimboInputBindings.GetActionLabel(owner) +
                    "\".\nHãy chọn phím khác (Esc: hủy).";
            }

            return;
        }
    }

    private void OnResetBindingsClicked()
    {
        // Q328: xác nhận trước khi khôi phục toàn bộ phím.
        ShowConfirm(
            "Khôi phục mặc định",
            "Đặt lại toàn bộ phím về mặc định?",
            "Khôi phục",
            () =>
            {
                ZimboInputBindings.ResetAllToDefault();

                settingsStatusText.color = style.mutedTextColor;
                settingsStatusText.text =
                    "Đã khôi phục phím mặc định.";
            }
        );
    }

    // ==================================================
    // HỘP THOẠI
    // ==================================================

    private void ShowConfirm(
        string title,
        string message,
        string yesLabel,
        Action onYes)
    {
        ShowModal(
            title,
            message,
            yesLabel,
            onYes,
            "Hủy",
            null,
            null,
            null
        );
    }

    private void ShowTextInput(
        string title,
        string message,
        string defaultValue,
        string yesLabel,
        Action<string> onYes)
    {
        ShowModal(
            title,
            message,
            yesLabel,
            () => onYes?.Invoke(modalInput.text),
            "Hủy",
            null,
            null,
            null
        );

        modalInput.gameObject.SetActive(true);
        modalInput.text = defaultValue;
        modalInput.ActivateInputField();
        modalInput.Select();
    }

    private void ShowModal(
        string title,
        string message,
        string yesLabel,
        Action onYes,
        string noLabel,
        Action onNo,
        string extraLabel,
        Action onExtra)
    {
        modalTitleText.text = title;
        modalMessageText.text = message;
        modalMessageText.color = style.textColor;

        modalYes = onYes;
        modalNo = onNo;
        modalExtra = onExtra;

        modalYesButton.gameObject.SetActive(yesLabel != null);
        modalNoButton.gameObject.SetActive(noLabel != null);
        modalExtraButton.gameObject.SetActive(extraLabel != null);

        if (yesLabel != null)
            SetButtonLabel(modalYesButton, yesLabel);

        if (noLabel != null)
            SetButtonLabel(modalNoButton, noLabel);

        if (extraLabel != null)
            SetButtonLabel(modalExtraButton, extraLabel);

        modalInput.gameObject.SetActive(false);

        modalRoot.SetActive(true);
        modalRoot.transform.SetAsLastSibling();

        EventSystem.current?.SetSelectedGameObject(null);
    }

    private void CloseModal()
    {
        if (modalRoot)
            modalRoot.SetActive(false);

        modalYes = null;
        modalNo = null;
        modalExtra = null;
    }

    private void OnModalYes()
    {
        Action action = modalYes;
        CloseModal();
        action?.Invoke();
    }

    private void OnModalNo()
    {
        Action action = modalNo;
        CloseModal();
        action?.Invoke();
    }

    private void OnModalExtra()
    {
        Action action = modalExtra;
        CloseModal();
        action?.Invoke();
    }

    // ==================================================
    // DỰNG GIAO DIỆN
    // ==================================================

    private void EnsureEventSystem()
    {
        if (EventSystem.current ||
            FindFirstObjectByType<EventSystem>())
        {
            return;
        }

        // Scene chưa có EventSystem: tạo một cái đi theo Menu
        // (dùng Input System, cùng cấu hình dự án).
        GameObject eventSystem = new GameObject(
            "EventSystem",
            typeof(EventSystem),
            typeof(InputSystemUIInputModule)
        );

        eventSystem.transform.SetParent(transform, false);
    }

    private void BuildUI()
    {
        Canvas canvas = gameObject.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = canvasSortingOrder;

        CanvasScaler scaler =
            gameObject.AddComponent<CanvasScaler>();

        scaler.uiScaleMode =
            CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = referenceResolution;
        scaler.matchWidthOrHeight = 0.5f;

        gameObject.AddComponent<GraphicRaycaster>();

        canvasRoot = (RectTransform)transform;

        // Nền tối phủ toàn màn hình; chặn click xuống game.
        dimImage = CreateFullScreenImage(
            canvasRoot,
            "Dim",
            style.screenDimColor
        );

        BuildMainScreen();
        BuildConnectScreen();
        BuildConnectingScreen();
        BuildWorldsScreen();
        BuildPauseScreen();
        BuildSettingsScreen();
        BuildModal();
    }

    private void BuildMainScreen()
    {
        RectTransform panel =
            CreateScreenPanel(Screen.Main, 760f, 0f, false);

        TMP_Text title = CreateText(
            panel,
            gameTitle,
            style.titleFontSize,
            style.titleColor,
            TextAlignmentOptions.Center,
            150f
        );

        title.font = titleFont;

        CreateText(
            panel,
            "Sinh tồn cùng nhau trong thế giới zombie",
            style.smallFontSize,
            style.mutedTextColor,
            TextAlignmentOptions.Center,
            40f
        );

        CreateSpacer(panel, 24f);

        CreateButton(panel, "Chơi", OnPlayClicked);

        if (ZimboNetcodeBootstrap.CanRunServerInThisBuild)
        {
            CreateButton(
                panel,
                "Thế giới (Server)",
                OnWorldsClicked
            );
        }

        CreateButton(
            panel,
            "Cài đặt",
            () => OnSettingsClicked(Screen.Main)
        );

        CreateButton(panel, "Thoát", OnQuitClicked);

        CreateSpacer(panel, 12f);

        mainStatusText = CreateText(
            panel,
            string.Empty,
            style.smallFontSize,
            style.mutedTextColor,
            TextAlignmentOptions.Center,
            40f
        );
    }

    private void BuildConnectScreen()
    {
        RectTransform panel =
            CreateScreenPanel(Screen.Connect, 900f, 0f, true);

        CreateHeader(panel, "Chơi Online");

        CreateText(
            panel,
            "Nhập địa chỉ Server để vào World.",
            style.smallFontSize,
            style.mutedTextColor,
            TextAlignmentOptions.Center,
            40f
        );

        addressField = CreateLabeledInput(
            panel,
            "Địa chỉ IP",
            bootstrap ? bootstrap.DefaultAddress : "127.0.0.1",
            TMP_InputField.ContentType.Standard
        );

        portField = CreateLabeledInput(
            panel,
            "Cổng (Port)",
            bootstrap ? bootstrap.DefaultPort.ToString() : "7777",
            TMP_InputField.ContentType.IntegerNumber
        );

        profileField = CreateLabeledInput(
            panel,
            "Hồ sơ người chơi",
            bootstrap ? bootstrap.DefaultProfile : "client-1",
            TMP_InputField.ContentType.Alphanumeric
        );

        CreateSpacer(panel, 8f);

        CreateButton(panel, "Kết nối", OnConnectClicked);
        CreateButton(
            panel,
            "Quay lại",
            () => ShowScreen(Screen.Main)
        );

        connectStatusText = CreateText(
            panel,
            string.Empty,
            style.smallFontSize,
            style.warningTextColor,
            TextAlignmentOptions.Center,
            60f
        );
    }

    private void BuildConnectingScreen()
    {
        RectTransform panel =
            CreateScreenPanel(Screen.Connecting, 820f, 0f, true);

        CreateHeader(panel, "Đang kết nối...");

        connectingStatusText = CreateText(
            panel,
            string.Empty,
            style.bodyFontSize,
            style.mutedTextColor,
            TextAlignmentOptions.Center,
            120f
        );

        CreateButton(panel, "Hủy", OnCancelConnectingClicked);
    }

    private void BuildWorldsScreen()
    {
        RectTransform panel =
            CreateScreenPanel(Screen.Worlds, 1100f, 0f, true);

        CreateHeader(panel, "Thế giới (Server)");

        worldNoteText = CreateText(
            panel,
            string.Empty,
            style.smallFontSize,
            style.mutedTextColor,
            TextAlignmentOptions.Center,
            70f
        );

        worldListContent = CreateScrollList(panel, 380f);

        serverPortField = CreateLabeledInput(
            panel,
            "Cổng Server (Port)",
            bootstrap ? bootstrap.DefaultPort.ToString() : "7777",
            TMP_InputField.ContentType.IntegerNumber
        );

        RectTransform row1 = CreateRow(panel, 96f);

        continueButton = CreateButton(
            row1,
            "Tiếp tục",
            OnContinueWorldClicked,
            320f
        );

        openWorldButton = CreateButton(
            row1,
            "Mở World",
            OnOpenWorldClicked,
            320f
        );

        newWorldButton = CreateButton(
            row1,
            "World mới",
            OnNewWorldClicked,
            320f
        );

        RectTransform row2 = CreateRow(panel, 96f);

        restartWorldButton = CreateButton(
            row2,
            "Chạy lại World",
            OnRestartWorldClicked,
            320f
        );

        deleteWorldButton = CreateButton(
            row2,
            "Xóa World",
            OnDeleteWorldClicked,
            320f
        );

        CreateButton(
            row2,
            "Quay lại",
            () => ShowScreen(Screen.Main),
            320f
        );

        worldStatusText = CreateText(
            panel,
            string.Empty,
            style.smallFontSize,
            style.warningTextColor,
            TextAlignmentOptions.Center,
            50f
        );
    }

    private void BuildPauseScreen()
    {
        RectTransform panel =
            CreateScreenPanel(Screen.Pause, 760f, 0f, true);

        CreateHeader(panel, "Tạm dừng");

        pauseNoteText = CreateText(
            panel,
            string.Empty,
            style.smallFontSize,
            style.mutedTextColor,
            TextAlignmentOptions.Center,
            70f
        );

        CreateButton(
            panel,
            "Tiếp tục",
            () => ShowScreen(Screen.None)
        );

        pauseSaveButton = CreateButton(
            panel,
            "Lưu World",
            OnSaveWorldClicked
        );

        CreateButton(
            panel,
            "Cài đặt",
            () => OnSettingsClicked(Screen.Pause)
        );

        CreateButton(
            panel,
            "Về Menu chính",
            OnBackToMainClicked
        );

        CreateButton(panel, "Thoát game", OnQuitClicked);

        pauseStatusText = CreateText(
            panel,
            string.Empty,
            style.smallFontSize,
            style.mutedTextColor,
            TextAlignmentOptions.Center,
            40f
        );
    }

    private void BuildSettingsScreen()
    {
        RectTransform panel =
            CreateScreenPanel(Screen.Settings, 1100f, 0f, true);

        CreateHeader(panel, "Cài đặt phím");

        CreateText(
            panel,
            "Nhấn vào ô phím rồi bấm phím mới. Chuột không " +
            "đổi được. Phím lưu trên máy này, dùng cho mọi World.",
            style.smallFontSize,
            style.mutedTextColor,
            TextAlignmentOptions.Center,
            70f
        );

        RectTransform header = CreateRow(panel, 40f);

        CreateText(
            header,
            "Hành động",
            style.smallFontSize,
            style.mutedTextColor,
            TextAlignmentOptions.MidlineLeft,
            40f,
            420f
        );

        CreateText(
            header,
            "Phím chính",
            style.smallFontSize,
            style.mutedTextColor,
            TextAlignmentOptions.Center,
            40f,
            250f
        );

        CreateText(
            header,
            "Phím phụ",
            style.smallFontSize,
            style.mutedTextColor,
            TextAlignmentOptions.Center,
            40f,
            250f
        );

        RectTransform list = CreateScrollList(panel, 480f);

        foreach (ZimboInputAction action in
                 ZimboInputBindings.AllActions)
        {
            RectTransform row = CreateRow(list, 60f);

            CreateText(
                row,
                ZimboInputBindings.GetActionLabel(action),
                style.bodyFontSize,
                style.textColor,
                TextAlignmentOptions.MidlineLeft,
                60f,
                420f
            );

            Button[] buttons = new Button[ZimboInputBindings.SlotCount];

            for (int slot = 0; slot < buttons.Length; slot++)
            {
                ZimboInputAction capturedAction = action;
                int capturedSlot = slot;

                buttons[slot] = CreateButton(
                    row,
                    "-",
                    () => BeginListening(
                        capturedAction,
                        capturedSlot
                    ),
                    250f,
                    56f
                );
            }

            bindingButtons[action] = buttons;
        }

        RectTransform buttonsRow = CreateRow(panel, 96f);

        CreateButton(
            buttonsRow,
            "Khôi phục mặc định",
            OnResetBindingsClicked,
            440f
        );

        CreateButton(
            buttonsRow,
            "Quay lại",
            () => ShowScreen(settingsReturnScreen),
            320f
        );

        settingsStatusText = CreateText(
            panel,
            string.Empty,
            style.smallFontSize,
            style.mutedTextColor,
            TextAlignmentOptions.Center,
            44f
        );
    }

    private void BuildModal()
    {
        GameObject root = new GameObject(
            "Modal",
            typeof(RectTransform)
        );

        root.transform.SetParent(canvasRoot, false);
        Stretch((RectTransform)root.transform);

        // Lớp chặn click phía sau hộp thoại.
        CreateFullScreenImage(
            (RectTransform)root.transform,
            "ModalDim",
            new Color(0f, 0f, 0f, 0.55f)
        );

        RectTransform panel = CreatePanel(
            (RectTransform)root.transform,
            "ModalPanel",
            820f
        );

        modalTitleText = CreateHeader(panel, string.Empty);

        modalMessageText = CreateText(
            panel,
            string.Empty,
            style.bodyFontSize,
            style.textColor,
            TextAlignmentOptions.Center,
            130f
        );

        modalInput = CreateInputField(
            panel,
            string.Empty,
            TMP_InputField.ContentType.Standard,
            640f
        );

        modalInput.characterLimit = 32;

        RectTransform row = CreateRow(panel, 96f);

        modalYesButton = CreateButton(row, "Đồng ý", OnModalYes, 240f);
        modalExtraButton =
            CreateButton(row, "Khác", OnModalExtra, 240f);
        modalNoButton = CreateButton(row, "Hủy", OnModalNo, 240f);

        modalRoot = root;
        modalRoot.SetActive(false);
    }

    // ==================================================
    // HÀM DỰNG UI DÙNG CHUNG
    // ==================================================

    private RectTransform CreateScreenPanel(
        Screen key,
        float width,
        float unused,
        bool framed)
    {
        GameObject root = new GameObject(
            "Screen_" + key,
            typeof(RectTransform)
        );

        root.transform.SetParent(canvasRoot, false);
        Stretch((RectTransform)root.transform);

        screens[key] = root;

        RectTransform panel = CreatePanel(
            (RectTransform)root.transform,
            "Panel",
            width
        );

        if (!framed)
        {
            panel.GetComponent<Image>().color = Color.clear;

            Outline outline = panel.GetComponent<Outline>();

            if (outline)
                outline.enabled = false;
        }

        root.SetActive(false);

        return panel;
    }

    private RectTransform CreatePanel(
        RectTransform parent,
        string name,
        float width)
    {
        GameObject go = new GameObject(
            name,
            typeof(RectTransform),
            typeof(Image),
            typeof(VerticalLayoutGroup),
            typeof(ContentSizeFitter),
            typeof(Outline)
        );

        RectTransform rect = (RectTransform)go.transform;
        rect.SetParent(parent, false);
        rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.sizeDelta = new Vector2(width, 0f);

        Image image = go.GetComponent<Image>();
        image.color = style.panelColor;

        Outline outline = go.GetComponent<Outline>();
        outline.effectColor = style.panelBorderColor;
        outline.effectDistance = new Vector2(4f, -4f);

        VerticalLayoutGroup layout =
            go.GetComponent<VerticalLayoutGroup>();

        layout.padding = new RectOffset(48, 48, 40, 40);
        layout.spacing = 16f;
        layout.childAlignment = TextAnchor.UpperCenter;
        layout.childControlWidth = true;
        layout.childControlHeight = true;
        layout.childForceExpandWidth = false;
        layout.childForceExpandHeight = false;

        ContentSizeFitter fitter =
            go.GetComponent<ContentSizeFitter>();

        fitter.verticalFit =
            ContentSizeFitter.FitMode.PreferredSize;

        return rect;
    }

    private TMP_Text CreateHeader(
        RectTransform parent,
        string text)
    {
        return CreateText(
            parent,
            text,
            style.headerFontSize,
            style.titleColor,
            TextAlignmentOptions.Center,
            70f
        );
    }

    private TMP_Text CreateText(
        RectTransform parent,
        string text,
        float size,
        Color color,
        TextAlignmentOptions alignment,
        float height,
        float width = -1f)
    {
        GameObject go = new GameObject(
            "Text",
            typeof(RectTransform),
            typeof(TextMeshProUGUI),
            typeof(LayoutElement)
        );

        go.transform.SetParent(parent, false);

        TextMeshProUGUI tmp = go.GetComponent<TextMeshProUGUI>();
        tmp.font = bodyFont;
        tmp.text = text;
        tmp.fontSize = size;
        tmp.color = color;
        tmp.alignment = alignment;
        tmp.textWrappingMode = TextWrappingModes.Normal;
        tmp.raycastTarget = false;

        LayoutElement layout = go.GetComponent<LayoutElement>();
        layout.minHeight = height;
        layout.preferredHeight = height;

        if (width > 0f)
        {
            layout.minWidth = width;
            layout.preferredWidth = width;
        }
        else
        {
            // Rộng bằng khung cha.
            layout.flexibleWidth = 1f;
        }

        return tmp;
    }

    private void CreateSpacer(RectTransform parent, float height)
    {
        GameObject go = new GameObject(
            "Spacer",
            typeof(RectTransform),
            typeof(LayoutElement)
        );

        go.transform.SetParent(parent, false);

        LayoutElement layout = go.GetComponent<LayoutElement>();
        layout.minHeight = height;
        layout.preferredHeight = height;
    }

    private Button CreateButton(
        RectTransform parent,
        string label,
        UnityEngine.Events.UnityAction onClick,
        float width = 440f,
        float height = 96f)
    {
        GameObject go = new GameObject(
            "Button",
            typeof(RectTransform),
            typeof(Image),
            typeof(Button),
            typeof(LayoutElement)
        );

        go.transform.SetParent(parent, false);

        Image image = go.GetComponent<Image>();
        image.color = style.buttonColor;

        Button button = go.GetComponent<Button>();
        button.targetGraphic = image;

        if (style.buttonSprite)
        {
            image.sprite = style.buttonSprite;
            image.preserveAspect = false;

            // Sprite có viền: 9-slice để nút rộng/hẹp
            // vẫn giữ nét viền pixel.
            if (style.buttonSprite.border != Vector4.zero)
            {
                image.type = Image.Type.Sliced;
                // 1 pixel sprite = buttonPixelScale đơn vị UI
                // (Canvas tham chiếu 100 pixel/đơn vị).
                image.pixelsPerUnitMultiplier =
                    100f /
                    Mathf.Max(1f, style.buttonSprite.pixelsPerUnit) /
                    Mathf.Max(0.25f, style.buttonPixelScale);
            }
            else
            {
                image.type = Image.Type.Simple;
            }

            if (style.buttonPressedSprite)
            {
                // Sprite Swap: đổi hình khi nhấn.
                button.transition = Selectable.Transition.SpriteSwap;

                SpriteState state = button.spriteState;
                state.pressedSprite = style.buttonPressedSprite;
                state.highlightedSprite = style.buttonSprite;
                state.selectedSprite = style.buttonSprite;
                button.spriteState = state;
            }
        }

        if (onClick != null)
            button.onClick.AddListener(onClick);

        LayoutElement layout = go.GetComponent<LayoutElement>();
        layout.minHeight = height;
        layout.preferredHeight = height;

        if (width > 0f)
        {
            layout.minWidth = width;
            layout.preferredWidth = width;
        }
        else
        {
            layout.flexibleWidth = 1f;
        }

        GameObject textGo = new GameObject(
            "Label",
            typeof(RectTransform),
            typeof(TextMeshProUGUI)
        );

        textGo.transform.SetParent(go.transform, false);
        Stretch((RectTransform)textGo.transform);

        TextMeshProUGUI tmp = textGo.GetComponent<TextMeshProUGUI>();
        tmp.font = bodyFont;
        tmp.text = label;
        tmp.fontSize = style.bodyFontSize;
        tmp.color = style.textColor;
        tmp.alignment = TextAlignmentOptions.Center;
        tmp.textWrappingMode = TextWrappingModes.NoWrap;
        tmp.overflowMode = TextOverflowModes.Ellipsis;
        tmp.raycastTarget = false;
        tmp.margin = new Vector4(12f, 0f, 12f, 0f);

        return button;
    }

    private static void SetButtonLabel(Button button, string label)
    {
        TMP_Text text = button.GetComponentInChildren<TMP_Text>(true);

        if (text)
            text.text = label;
    }

    private RectTransform CreateRow(
        RectTransform parent,
        float height)
    {
        GameObject go = new GameObject(
            "Row",
            typeof(RectTransform),
            typeof(HorizontalLayoutGroup),
            typeof(LayoutElement)
        );

        go.transform.SetParent(parent, false);

        HorizontalLayoutGroup layout =
            go.GetComponent<HorizontalLayoutGroup>();

        layout.spacing = 16f;
        layout.childAlignment = TextAnchor.MiddleCenter;
        layout.childControlWidth = true;
        layout.childControlHeight = true;
        layout.childForceExpandWidth = false;
        layout.childForceExpandHeight = false;

        LayoutElement element = go.GetComponent<LayoutElement>();
        element.minHeight = height;
        element.preferredHeight = height;
        element.flexibleWidth = 1f;

        return (RectTransform)go.transform;
    }

    private TMP_InputField CreateLabeledInput(
        RectTransform parent,
        string label,
        string value,
        TMP_InputField.ContentType contentType)
    {
        RectTransform row = CreateRow(parent, 64f);

        CreateText(
            row,
            label,
            style.bodyFontSize,
            style.textColor,
            TextAlignmentOptions.MidlineLeft,
            64f,
            300f
        );

        TMP_InputField field =
            CreateInputField(row, value, contentType, 460f);

        return field;
    }

    private TMP_InputField CreateInputField(
        RectTransform parent,
        string value,
        TMP_InputField.ContentType contentType,
        float width)
    {
        GameObject go = new GameObject(
            "Input",
            typeof(RectTransform),
            typeof(Image),
            typeof(TMP_InputField),
            typeof(LayoutElement)
        );

        go.transform.SetParent(parent, false);

        Image background = go.GetComponent<Image>();
        background.color = new Color(0f, 0f, 0f, 0.55f);

        LayoutElement layout = go.GetComponent<LayoutElement>();
        layout.minWidth = width;
        layout.preferredWidth = width;
        layout.minHeight = 60f;
        layout.preferredHeight = 60f;

        // Vùng hiển thị chữ (cắt chữ tràn).
        GameObject area = new GameObject(
            "Text Area",
            typeof(RectTransform),
            typeof(RectMask2D)
        );

        RectTransform areaRect = (RectTransform)area.transform;
        areaRect.SetParent(go.transform, false);
        Stretch(areaRect);
        areaRect.offsetMin = new Vector2(16f, 6f);
        areaRect.offsetMax = new Vector2(-16f, -6f);

        TextMeshProUGUI placeholder =
            CreateInputText(areaRect, "Placeholder");

        placeholder.text = string.Empty;
        placeholder.color = style.mutedTextColor;

        TextMeshProUGUI text = CreateInputText(areaRect, "Text");
        text.color = style.textColor;

        TMP_InputField field = go.GetComponent<TMP_InputField>();
        field.textViewport = areaRect;
        field.textComponent = text;
        field.placeholder = placeholder;
        field.targetGraphic = background;
        field.fontAsset = bodyFont;
        field.pointSize = style.bodyFontSize;
        field.contentType = contentType;
        field.lineType = TMP_InputField.LineType.SingleLine;
        field.caretColor = style.textColor;
        field.customCaretColor = true;
        field.text = value ?? string.Empty;

        return field;
    }

    private TextMeshProUGUI CreateInputText(
        RectTransform parent,
        string name)
    {
        GameObject go = new GameObject(
            name,
            typeof(RectTransform),
            typeof(TextMeshProUGUI)
        );

        RectTransform rect = (RectTransform)go.transform;
        rect.SetParent(parent, false);
        Stretch(rect);

        TextMeshProUGUI tmp = go.GetComponent<TextMeshProUGUI>();
        tmp.font = bodyFont;
        tmp.fontSize = style.bodyFontSize;
        tmp.alignment = TextAlignmentOptions.MidlineLeft;
        tmp.textWrappingMode = TextWrappingModes.NoWrap;
        tmp.raycastTarget = false;

        return tmp;
    }

    private RectTransform CreateScrollList(
        RectTransform parent,
        float height)
    {
        GameObject go = new GameObject(
            "ScrollList",
            typeof(RectTransform),
            typeof(Image),
            typeof(ScrollRect),
            typeof(LayoutElement)
        );

        go.transform.SetParent(parent, false);

        go.GetComponent<Image>().color =
            new Color(0f, 0f, 0f, 0.35f);

        LayoutElement layout = go.GetComponent<LayoutElement>();
        layout.minHeight = height;
        layout.preferredHeight = height;
        layout.flexibleWidth = 1f;

        GameObject viewport = new GameObject(
            "Viewport",
            typeof(RectTransform),
            typeof(RectMask2D)
        );

        RectTransform viewportRect =
            (RectTransform)viewport.transform;

        viewportRect.SetParent(go.transform, false);
        Stretch(viewportRect);
        viewportRect.offsetMin = new Vector2(12f, 12f);
        viewportRect.offsetMax = new Vector2(-12f, -12f);

        GameObject content = new GameObject(
            "Content",
            typeof(RectTransform),
            typeof(VerticalLayoutGroup),
            typeof(ContentSizeFitter)
        );

        RectTransform contentRect =
            (RectTransform)content.transform;

        contentRect.SetParent(viewportRect, false);
        contentRect.anchorMin = new Vector2(0f, 1f);
        contentRect.anchorMax = new Vector2(1f, 1f);
        contentRect.pivot = new Vector2(0.5f, 1f);
        contentRect.offsetMin = Vector2.zero;
        contentRect.offsetMax = Vector2.zero;

        VerticalLayoutGroup contentLayout =
            content.GetComponent<VerticalLayoutGroup>();

        contentLayout.spacing = 8f;
        contentLayout.childAlignment = TextAnchor.UpperCenter;
        contentLayout.childControlWidth = true;
        contentLayout.childControlHeight = true;
        contentLayout.childForceExpandWidth = true;
        contentLayout.childForceExpandHeight = false;

        content.GetComponent<ContentSizeFitter>().verticalFit =
            ContentSizeFitter.FitMode.PreferredSize;

        ScrollRect scroll = go.GetComponent<ScrollRect>();
        scroll.viewport = viewportRect;
        scroll.content = contentRect;
        scroll.horizontal = false;
        scroll.vertical = true;
        scroll.movementType = ScrollRect.MovementType.Clamped;
        scroll.scrollSensitivity = 40f;

        return contentRect;
    }

    private static Image CreateFullScreenImage(
        RectTransform parent,
        string name,
        Color color)
    {
        GameObject go = new GameObject(
            name,
            typeof(RectTransform),
            typeof(Image)
        );

        RectTransform rect = (RectTransform)go.transform;
        rect.SetParent(parent, false);
        Stretch(rect);

        Image image = go.GetComponent<Image>();
        image.color = color;
        image.raycastTarget = true;

        return image;
    }

    private static void Stretch(RectTransform rect)
    {
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
        rect.pivot = new Vector2(0.5f, 0.5f);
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
            ? "chưa rõ"
            : saved.ToLocalTime().ToString(
                "dd/MM/yyyy HH:mm",
                CultureInfo.InvariantCulture
            );

        string name = string.IsNullOrWhiteSpace(info.worldName)
            ? "World"
            : info.worldName;

        return name + "   ·   Lưu lần cuối: " + savedText;
    }
}
