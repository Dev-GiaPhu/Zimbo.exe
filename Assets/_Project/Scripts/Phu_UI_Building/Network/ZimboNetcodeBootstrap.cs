using UnityEngine;
using Unity.Netcode;
using Unity.Netcode.Transports.UTP;

/// <summary>
/// Khởi động kết nối mạng cho Zimbo.exe.
///
/// Dedicated Server giữ toàn bộ quyền gameplay.
/// Client có thể tự kết nối lại khi mất mạng hoặc
/// tiếp tục Play sau khi Unity Editor bị Pause.
///
/// Ngắt kết nối thủ công không kích hoạt Auto Reconnect.
///
/// Server phải chuẩn bị World Save trước StartServer.
/// Client khóa quyền truy cập Save trước StartClient.
///
/// Cùng một quy trình được sử dụng trong Unity Editor
/// và Dedicated Server Build.
/// </summary>
[DisallowMultipleComponent]
public sealed partial class ZimboNetcodeBootstrap : MonoBehaviour
{
    [Header("1. Thành phần Netcode")]

    [Tooltip(
        "NetworkManager của NGO trong Scene.\n" +
        "Để trống sẽ tự tìm trong Scene."
    )]
    [SerializeField]
    private NetworkManager networkManager;

    [Tooltip(
        "Unity Transport trên NetworkManager.\n" +
        "Dùng để kết nối Dedicated Server."
    )]
    [SerializeField]
    private UnityTransport transport;

    [Header("2. Kết nối")]

    [Tooltip(
        "Địa chỉ Dedicated Server.\n" +
        "Dùng 127.0.0.1 khi kiểm thử trên cùng máy."
    )]
    [SerializeField]
    private string serverAddress = "127.0.0.1";

    [Tooltip(
        "Cổng UDP dùng để kết nối Dedicated Server.\n" +
        "Mặc định: 7777."
    )]
    [SerializeField]
    private ushort port = 7777;

    [Tooltip(
        "Địa chỉ Server lắng nghe.\n" +
        "0.0.0.0 cho phép nhận kết nối từ " +
        "các giao diện mạng của máy chủ."
    )]
    [SerializeField]
    private string serverListenAddress = "0.0.0.0";

    [Header("3. Khởi động")]

    [Tooltip(
        "Tự khởi động Dedicated Server khi chạy " +
        "bản build được biên dịch với UNITY_SERVER.\n" +
        "Không tự khởi động Server trong bản Client.\n" +
        "Có thể tắt để Server được khởi động thủ công.\n" +
        "World Save phải được chuẩn bị hợp lệ trước " +
        "khi bắt đầu phiên mạng."
    )]
    [SerializeField]
    private bool autoStartDedicatedServer = true;

    [Tooltip(
        "Hiển thị giao diện kết nối OnGUI " +
        "để kiểm thử Online.\n" +
        "Không dùng làm menu chính thức của game."
    )]
    [SerializeField]
    private bool showDevelopmentGUI = true;

    [Header("4. Khôi phục kết nối")]

    [Tooltip(
        "Bật tự kết nối lại khi Client mất mạng " +
        "hoặc timeout sau khi Pause.\n" +
        "Không tự thử lại khi người chơi nhấn " +
        "Ngắt kết nối / Dừng.\n" +
        "Chỉ có tác dụng trên Client."
    )]
    [SerializeField]
    private bool autoReconnect = true;

    [Tooltip(
        "Thời gian giữa các lần kết nối lại.\n" +
        "Đơn vị: giây. Mặc định: 2.\n" +
        "Sử dụng thời gian không phụ thuộc " +
        "Time.timeScale."
    )]
    [SerializeField]
    private float reconnectDelaySeconds = 2f;

    [Tooltip(
        "Số lần thử kết nối lại tối đa.\n" +
        "Mặc định: 5 lần.\n" +
        "Hết số lần sẽ dừng tự thử lại " +
        "và cho phép người chơi kết nối thủ công.\n" +
        "Không thay đổi kết nối ban đầu."
    )]
    [SerializeField]
    private int maxReconnectAttempts = 5;

    [Header("5. Hồ sơ Client kiểm thử")]

    [Tooltip(
        "Tên hồ sơ Client dành cho kiểm thử Online.\n" +
        "Ví dụ: client-1 hoặc client-2.\n" +
        "Hai Client cùng máy nên sử dụng tên khác nhau.\n" +
        "Giữ nguyên tên để khôi phục mã phiên " +
        "lưu trong PlayerPrefs.\n" +
        "Đây không phải tài khoản xác thực chính thức."
    )]
    [SerializeField]
    private string clientTestProfile = "client-1";

    [Header("6. World của Dedicated Server")]

    [Tooltip(
        "World ID mà Dedicated Server sẽ tải khi khởi động.\n" +
        "Sử dụng GUID dạng N gồm 32 ký tự, không có dấu gạch.\n" +
        "Để trống để sử dụng World đã lưu của Server.\n" +
        "Nếu World đã chọn không còn tồn tại, chỉ tự " +
        "khôi phục khi có đúng một World hợp lệ.\n" +
        "Nếu có nhiều World, cần chỉ định ID cụ thể.\n" +
        "Trong Dedicated Server Build có thể ghi đè " +
        "giá trị này bằng tham số -worldId khi khởi chạy.\n" +
        "Không áp dụng cho Client."
    )]
    [SerializeField]
    private string serverWorldId = "";

    public static string ActiveClientProfile
    {
        get;
        private set;
    } = "client-1";

    // ==================================================
    // API CHO MENU GAME
    // ==================================================

    /// <summary>
    /// Bản build hiện tại có thể chạy Server hay không
    /// (Unity Editor hoặc Dedicated Server Build).
    /// </summary>
    public static bool CanRunServerInThisBuild
    {
        get
        {
#if UNITY_EDITOR || UNITY_SERVER
            return true;
#else
            return false;
#endif
        }
    }

    public string Status => status;

    public string DefaultAddress => serverAddress;

    public ushort DefaultPort => port;

    public string DefaultProfile => clientTestProfile;

    public NetworkManager Manager => networkManager;

    /// <summary>
    /// Client đang chờ tự kết nối lại (Menu không báo
    /// mất kết nối trong lúc này).
    /// </summary>
    public bool IsReconnectPending =>
        reconnectPending && wantsClientConnection;

    /// <summary>
    /// Bật/tắt giao diện OnGUI kiểm thử.
    /// Menu Game tắt giao diện này khi đang hoạt động.
    /// </summary>
    public bool ShowDevelopmentGUI
    {
        get => showDevelopmentGUI;
        set => showDevelopmentGUI = value;
    }

    /// <summary>
    /// Kết nối Client với thông tin nhập từ Menu.
    /// </summary>
    public bool StartClientFromMenu(
        string address,
        string portText,
        string profile)
    {
        addressInput = address;
        portInput = portText;
        profileInput = profile;

        return StartClient();
    }

    /// <summary>
    /// Ngắt kết nối Client hoặc dừng Server (Server lưu
    /// World trước khi dừng). Không tự kết nối lại.
    /// </summary>
    public void StopFromMenu()
    {
        StopConnection();
    }

    private string addressInput;
    private string portInput;
    private string profileInput;

    private string worldIdInput;

    private string activeAddress;
    private ushort activePort;

    private string status = "Chưa kết nối.";

    private bool wantsClientConnection;
    private bool reconnectPending;
    private bool shutdownRequestedForReconnect;

    private int reconnectAttempts;
    private float nextReconnectTime;

    // ==================================================
    // KHỞI TẠO
    // ==================================================

    private void Awake()
    {
        if (!networkManager)
        {
            networkManager =
                FindFirstObjectByType<NetworkManager>();
        }

        if (!transport && networkManager)
        {
            transport =
                networkManager.GetComponent<UnityTransport>();
        }

        addressInput = serverAddress;
        portInput = port.ToString();
        profileInput = clientTestProfile;

        worldIdInput = serverWorldId ?? string.Empty;

        ApplyProtocolVersion();
    }

    // ==================================================
    // PHIÊN BẢN GIAO THỨC MẠNG
    // ==================================================

    /// <summary>
    /// Phiên bản giao thức mạng lấy từ Player Settings > Version
    /// (Semantic Versioning): MAJOR * 100 + MINOR.
    /// Bản vá (PATCH) cùng MAJOR.MINOR vẫn chơi chung được;
    /// khác MAJOR hoặc MINOR thì NGO từ chối kết nối vì
    /// ProtocolVersion nằm trong mã băm NetworkConfig.
    /// Bản 1.0.x dùng giá trị mặc định 0 nên cũng bị chặn.
    /// </summary>
    public static ushort NetworkProtocolVersion
    {
        get
        {
            string[] parts = (Application.version ?? string.Empty).Split('.');

            int major = parts.Length > 0 && int.TryParse(parts[0], out int m) ? m : 0;
            int minor = parts.Length > 1 && int.TryParse(parts[1], out int n) ? n : 0;

            return (ushort)Mathf.Clamp(major * 100 + minor, 0, ushort.MaxValue);
        }
    }

    private void ApplyProtocolVersion()
    {
        if (!networkManager || networkManager.NetworkConfig == null)
            return;

        // Chỉ đổi khi chưa kết nối: mã băm cấu hình được NGO
        // tính và lưu lại ở lần kết nối đầu tiên.
        if (networkManager.IsListening)
            return;

        networkManager.NetworkConfig.ProtocolVersion = NetworkProtocolVersion;
    }

    private void OnEnable()
    {
        if (!networkManager)
        {
            networkManager =
                FindFirstObjectByType<NetworkManager>();
        }

        if (networkManager)
        {
            networkManager.OnClientConnectedCallback +=
                OnClientConnected;

            networkManager.OnClientDisconnectCallback +=
                OnClientDisconnected;
        }
    }

    private void OnDisable()
    {
        if (!networkManager)
            return;

        networkManager.OnClientConnectedCallback -=
            OnClientConnected;

        networkManager.OnClientDisconnectCallback -=
            OnClientDisconnected;
    }

    private void Start()
    {
        // Đọc cấu hình trong mọi Build Target.
        // Điều này giữ trường Auto Start Dedicated Server
        // có ý nghĩa và loại bỏ warning CS0414.
        if (!autoStartDedicatedServer)
            return;

#if UNITY_SERVER
        // Chỉ Dedicated Server Build mới tự khởi động.
        // Client Build không chạy phần code này.

        if (!TryReadServerWorldArgument())
            return;

        StartDedicatedServer();
#endif
    }

    // ==================================================
    // TỰ KHÔI PHỤC KẾT NỐI CLIENT
    // ==================================================

    private void Update()
    {
        if (!reconnectPending ||
            !wantsClientConnection ||
            !autoReconnect ||
            !networkManager ||
            networkManager.IsServer)
        {
            return;
        }

        // Hoàn tất Shutdown phiên cũ trước
        // khi bắt đầu một kết nối mới.
        if (networkManager.IsListening ||
            networkManager.ShutdownInProgress)
        {
            if (networkManager.IsConnectedClient)
            {
                reconnectPending = false;
                reconnectAttempts = 0;
                return;
            }

            if (networkManager.IsListening &&
                !networkManager.ShutdownInProgress &&
                !shutdownRequestedForReconnect)
            {
                shutdownRequestedForReconnect = true;

                networkManager.Shutdown();
            }

            return;
        }

        shutdownRequestedForReconnect = false;

        if (Time.unscaledTime < nextReconnectTime)
            return;

        if (reconnectAttempts >= maxReconnectAttempts)
        {
            reconnectPending = false;

            wantsClientConnection = false;

            status =
                "Kết nối lại thất bại. " +
                "Có thể kết nối thủ công.";

            Debug.LogWarning(
                "[Zimbo Netcode] " + status,
                this
            );

            return;
        }

        reconnectAttempts++;

        bool started = StartClientInternal();

        if (started)
        {
            reconnectPending = false;

            status =
                "Đang thử kết nối lại (" +
                reconnectAttempts + "/" +
                maxReconnectAttempts + ").";
        }
        else
        {
            nextReconnectTime =
                Time.unscaledTime +
                reconnectDelaySeconds;
        }
    }

    private void OnClientConnected(ulong clientId)
    {
        if (!networkManager ||
            networkManager.IsServer)
        {
            return;
        }

        if (clientId != networkManager.LocalClientId)
            return;

        reconnectPending = false;

        shutdownRequestedForReconnect = false;

        reconnectAttempts = 0;

        wantsClientConnection = true;

        status =
            "Đã kết nối Server. Client ID: " +
            clientId;

        Debug.Log(
            "[Zimbo Netcode] " + status,
            this
        );
    }

    private void OnClientDisconnected(ulong clientId)
    {
        if (!networkManager ||
            networkManager.IsServer)
        {
            return;
        }

        if (!wantsClientConnection)
        {
            status = "Đã ngắt kết nối.";

            return;
        }

        status =
            "Mất kết nối tới Server.";

        Debug.LogWarning(
            "[Zimbo Netcode] " + status,
            this
        );

        if (!autoReconnect)
        {
            wantsClientConnection = false;

            return;
        }

        // Không StartClient trực tiếp trong callback.
        // Đợi NGO hoàn tất Shutdown của phiên cũ.
        reconnectPending = true;

        shutdownRequestedForReconnect = false;

        nextReconnectTime =
            Time.unscaledTime +
            reconnectDelaySeconds;
    }

    // ==================================================
    // KIỂM TRA CẤU HÌNH NETWORK
    // ==================================================

    private bool ValidateComponents()
    {
        if (!networkManager)
        {
            status = "Thiếu NetworkManager.";

            Debug.LogError(
                "[Zimbo Netcode] " + status,
                this
            );

            return false;
        }

        if (!transport)
        {
            status = "Thiếu Unity Transport.";

            Debug.LogError(
                "[Zimbo Netcode] " + status,
                this
            );

            return false;
        }

        if (networkManager.NetworkConfig == null ||
            networkManager.NetworkConfig.NetworkTransport != transport)
        {
            status =
                "Chưa gán Unity Transport vào NetworkManager.";

            Debug.LogError(
                "[Zimbo Netcode] " + status,
                this
            );

            return false;
        }

        ApplyProtocolVersion();

        return true;
    }

    private bool TryGetPort(out ushort result)
    {
        if (!ushort.TryParse(
            portInput,
            out result
        ) || result == 0)
        {
            status = "Port không hợp lệ.";

            return false;
        }

        return true;
    }

    // ==================================================
    // KHỞI ĐỘNG CLIENT
    // ==================================================

    private bool StartClientInternal()
    {
        if (!ValidateComponents() ||
            networkManager.IsListening ||
            networkManager.ShutdownInProgress)
        {
            return false;
        }

        ZimboWorldSaveSystem saveSystem =
            ZimboWorldSaveSystem.Instance;

        // Kiểm tra cả khi Auto Reconnect.
        //
        // Một Client có thể không cần SaveSystem
        // trong Scene. Nếu có, SaveSystem phải
        // ở trạng thái không được truy cập lưu trữ.
        if (saveSystem &&
            !saveSystem.IsReadOnlyNetworkClient)
        {
            status =
                "Client chưa khóa quyền truy cập World Save.";

            Debug.LogError(
                "[Zimbo Netcode] " + status,
                this
            );

            return false;
        }

        transport.SetConnectionData(
            activeAddress,
            activePort
        );

        bool success =
            networkManager.StartClient();

        if (!success)
        {
            Debug.LogWarning(
                "[Zimbo Netcode] Không thể StartClient.",
                this
            );
        }

        return success;
    }

    public bool StartClient()
    {
        if (!ValidateComponents())
            return false;

        if (networkManager.IsListening ||
            networkManager.ShutdownInProgress)
        {
            status =
                "NetworkManager đang hoạt động hoặc Shutdown.";

            return false;
        }

        if (!TryGetPort(out ushort selectedPort))
            return false;

        string address =
            (addressInput ?? string.Empty).Trim();

        string profile =
            (profileInput ?? string.Empty).Trim();

        if (string.IsNullOrWhiteSpace(address))
        {
            status = "Chưa nhập IP Server.";

            return false;
        }

        if (!IsValidProfile(profile))
        {
            status =
                "Hồ sơ chỉ dùng chữ, số, " +
                "dấu - hoặc _, tối đa 32 ký tự.";

            return false;
        }

        // Khóa quyền Save ngay trước StartClient.
        // Không đợi kết nối thành công hoặc
        // ZimboOnlineWorldTime.OnNetworkSpawn.
        //
        // Client nhận World State từ Server,
        // không sử dụng World Save trên máy Client.
        ZimboWorldSaveSystem saveSystem =
            ZimboWorldSaveSystem.Instance;

        if (saveSystem &&
            !saveSystem.PrepareNetworkClient())
        {
            status =
                "Không thể chuyển sang chế độ Client. " +
                "Hãy khởi động lại phiên.";

            Debug.LogError(
                "[Zimbo Netcode] " + status,
                this
            );

            return false;
        }

        activeAddress = address;

        activePort = selectedPort;

        ActiveClientProfile = profile;

        reconnectAttempts = 0;

        reconnectPending = false;

        shutdownRequestedForReconnect = false;

        wantsClientConnection = true;

        bool success = StartClientInternal();

        if (!success)
        {
            wantsClientConnection = false;

            status = "Không thể bắt đầu Client.";

            return false;
        }

        status =
            "Đang kết nối đến " +
            activeAddress + ":" +
            activePort;

        Debug.Log(
            "[Zimbo Netcode] " + status,
            this
        );

        return true;
    }

    private static bool IsValidProfile(
        string profile)
    {
        if (string.IsNullOrEmpty(profile) ||
            profile.Length > 32)
        {
            return false;
        }

        for (int i = 0;
             i < profile.Length;
             i++)
        {
            char c = profile[i];

            if (!char.IsLetterOrDigit(c) &&
                c != '-' &&
                c != '_')
            {
                return false;
            }
        }

        return true;
    }

    // ==================================================
    // THAM SỐ DEDICATED SERVER BUILD
    // ==================================================

#if UNITY_SERVER

    /// <summary>
    /// Cho phép chọn World khi khởi chạy Server Build,
    /// không cần Unity Editor hoặc giao diện OnGUI.
    ///
    /// Cú pháp:
    /// -worldId 32_ky_tu_world_id
    ///
    /// Nếu tham số không hợp lệ, dừng khởi động.
    /// Không âm thầm chuyển sang World khác.
    /// </summary>
    private bool TryReadServerWorldArgument()
    {
        string[] arguments =
            System.Environment.GetCommandLineArgs();

        bool argumentFound = false;

        for (int i = 1;
             i < arguments.Length;
             i++)
        {
            if (!string.Equals(
                arguments[i],
                "-worldId",
                System.StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }

            if (argumentFound ||
                i + 1 >= arguments.Length ||
                !System.Guid.TryParseExact(
                    arguments[i + 1],
                    "N",
                    out _))
            {
                status =
                    "Tham số -worldId không hợp lệ hoặc bị trùng.";

                Debug.LogError(
                    "[Zimbo Netcode] " + status,
                    this
                );

                return false;
            }

            worldIdInput = arguments[i + 1];

            argumentFound = true;

            i++;
        }

        return true;
    }

#endif

    // ==================================================
    // KHỞI ĐỘNG DEDICATED SERVER
    // ==================================================


    /// <summary>
    /// Chuẩn bị World Save trước khi NGO khởi động.
    ///
    /// NGO Spawn Scene NetworkObject trong StartServer.
    /// Vì vậy, tất cả dữ liệu Time, Chunk, Inventory
    /// và World Item Store phải sẵn sàng trước lời gọi này.
    /// </summary>
    private bool ValidateWorldSaveForServer()
    {
        ZimboWorldSaveSystem saveSystem =
            ZimboWorldSaveSystem.Instance;

        if (!saveSystem ||
            !saveSystem.isActiveAndEnabled)
        {
            status =
                "Không thể chạy Server: " +
                "World Save System không hoạt động.";

            Debug.LogError(
                "[Zimbo Netcode] " + status,
                this
            );

            return false;
        }

        string requestedWorldId =
            string.IsNullOrWhiteSpace(worldIdInput)
                ? string.Empty
                : worldIdInput.Trim();

        if (!string.IsNullOrEmpty(requestedWorldId) &&
            !System.Guid.TryParseExact(
                requestedWorldId,
                "N",
                out _))
        {
            status =
                "Server World ID không hợp lệ.";

            Debug.LogError(
                "[Zimbo Netcode] " + status,
                this
            );

            return false;
        }

        // Đây là lúc Server mới được cấp quyền
        // đọc, tạo và ghi dữ liệu World.
        if (!saveSystem.PrepareDedicatedServer(
            requestedWorldId))
        {
            status =
                "Không thể chuẩn bị World cho Server.";

            Debug.LogError(
                "[Zimbo Netcode] " + status +
                "\nRequested World ID: " +
                requestedWorldId +
                "\nCurrent World ID: " +
                saveSystem.WorldId +
                "\nSave Directory: " +
                saveSystem.WorldsDirectory +
                "\nKhông gọi NetworkManager.StartServer.",
                this
            );

            return false;
        }

        if (!saveSystem.IsReady ||
            !System.Guid.TryParseExact(
                saveSystem.WorldId,
                "N",
                out _) ||
            saveSystem.WorldSeed == 0)
        {
            status =
                "Không thể chạy Server: " +
                "World Save chưa sẵn sàng.";

            Debug.LogError(
                "[Zimbo Netcode] " + status,
                this
            );

            return false;
        }

        return true;
    }

    public bool StartDedicatedServer()
    {
        if (!ValidateComponents() ||
            networkManager.IsListening ||
            networkManager.ShutdownInProgress)
        {
            return false;
        }

        if (!TryGetPort(out ushort selectedPort))
            return false;

        // Không bắt đầu phiên mạng nếu World
        // chưa đọc và áp dụng dữ liệu thành công.
        if (!ValidateWorldSaveForServer())
            return false;

        wantsClientConnection = false;
        reconnectPending = false;
        shutdownRequestedForReconnect = false;
        reconnectAttempts = 0;

        transport.SetConnectionData(
            "127.0.0.1",
            selectedPort,
            serverListenAddress
        );

        bool success =
            networkManager.StartServer();

        status = success
            ? "Dedicated Server chạy tại UDP " +
              selectedPort
            : "Không thể bắt đầu Dedicated Server.";

        Debug.Log(
            "[Zimbo Netcode] " + status,
            this
        );

        return success;
    }


    // ==================================================
    // DỪNG KẾT NỐI
    // ==================================================

    private void StopConnection()
    {
        wantsClientConnection = false;

        reconnectPending = false;

        shutdownRequestedForReconnect = false;

        reconnectAttempts = 0;

        if (networkManager &&
            networkManager.IsListening &&
            networkManager.IsServer &&
            !networkManager.ShutdownInProgress)
        {
            ZimboWorldSaveSystem saveSystem =
                ZimboWorldSaveSystem.Instance;

            // Lưu trạng thái khi các NetworkObject
            // còn tồn tại, trước khi Server Shutdown.
            //
            // Client không đi vào nhánh này.
            if (saveSystem &&
                saveSystem.IsReady &&
                !saveSystem.SaveNow())
            {
                Debug.LogError(
                    "[Zimbo Netcode] Không thể lưu World " +
                    "trước khi dừng Server.",
                    this
                );
            }
        }

        if (networkManager &&
            (networkManager.IsListening ||
             networkManager.ShutdownInProgress))
        {
            networkManager.Shutdown();
        }

        status = "Đã yêu cầu ngắt kết nối.";
    }

    // ==================================================
    // GIAO DIỆN KIỂM THỬ NETWORK HIỆN CÓ
    // ==================================================

    private void OnGUI()
    {
        if (!ZimboDebugOverlay.Visible)
            return;

        if (!showDevelopmentGUI ||
            Application.isBatchMode)
        {
            return;
        }

        GUILayout.BeginArea(
            new Rect(12, 12, 365, 380),
            GUI.skin.box
        );

        GUILayout.Label(
            "Zimbo.exe - NGO Connection"
        );

        if (!networkManager)
        {
            GUILayout.Label("Thiếu NetworkManager.");

            GUILayout.EndArea();

            return;
        }

        if (networkManager.IsListening)
        {
            if (networkManager.IsServer)
            {
                GUILayout.Label(
                    "Vai trò: Dedicated Server"
                );

                ZimboWorldSaveSystem saveSystem =
                    ZimboWorldSaveSystem.Instance;

                if (saveSystem)
                {
                    GUILayout.Label(
                        "World: " + saveSystem.WorldName
                    );

                    GUILayout.Label(
                        "ID: " + saveSystem.WorldId
                    );
                }
            }
            else if (networkManager.IsClient)
            {
                GUILayout.Label("Vai trò: Client");
            }

            GUILayout.Label(status);

            if (!networkManager.IsServer)
            {
                GUILayout.Label(
                    "Hồ sơ: " +
                    ActiveClientProfile
                );
            }

            if (GUILayout.Button(
                "Ngắt kết nối / Dừng"
            ))
            {
                StopConnection();
            }

            GUILayout.EndArea();

            return;
        }

        if (reconnectPending &&
            wantsClientConnection)
        {
            GUILayout.Label(status);

            GUILayout.Label(
                "Đang tự khôi phục kết nối..."
            );

            if (GUILayout.Button("Dừng thử lại"))
                StopConnection();

            GUILayout.EndArea();

            return;
        }

        GUILayout.Label("Server IP:");

        addressInput =
            GUILayout.TextField(addressInput);

        GUILayout.Label("UDP Port:");

        portInput =
            GUILayout.TextField(portInput);

        GUILayout.Label("Hồ sơ Client:");

        profileInput =
            GUILayout.TextField(
                profileInput,
                32
            );

        if (GUILayout.Button("Kết nối Client"))
            StartClient();

#if UNITY_EDITOR || UNITY_SERVER

        // Chỉ bản có khả năng chạy Server mới
        // được cấu hình World ID để mở Save.
        //
        // Đây là phần bổ sung vào giao diện kiểm thử
        // hiện có, không phải hệ thống chọn World
        // chính thức cho người chơi Client.
        GUILayout.Space(8);

        GUILayout.Label("Server World ID:");

        worldIdInput =
            GUILayout.TextField(
                worldIdInput,
                32
            );

        GUILayout.Label(
            "Để trống: sử dụng World đã lưu."
        );

#if UNITY_EDITOR

        if (GUILayout.Button(
            "Chạy Server trong Editor"
        ))
        {
            StartDedicatedServer();
        }

#elif UNITY_SERVER

        if (GUILayout.Button(
            "Chạy Dedicated Server"
        ))
        {
            StartDedicatedServer();
        }

#endif

#endif

        GUILayout.Label(status);

        GUILayout.EndArea();
    }

    private void OnValidate()
    {
        if (port == 0)
            port = 7777;

        if (string.IsNullOrWhiteSpace(
            serverAddress))
        {
            serverAddress = "127.0.0.1";
        }

        if (string.IsNullOrWhiteSpace(
            serverListenAddress))
        {
            serverListenAddress = "0.0.0.0";
        }

        if (string.IsNullOrWhiteSpace(
            clientTestProfile))
        {
            clientTestProfile = "client-1";
        }

        // Chỉ bảo vệ giá trị có thể gây lỗi thời gian
        // hoặc vòng lặp thử kết nối tại Runtime.
        reconnectDelaySeconds =
            Mathf.Max(
                0.1f,
                reconnectDelaySeconds
            );

        maxReconnectAttempts =
            Mathf.Max(
                1,
                maxReconnectAttempts
            );

        if (serverWorldId == null)
            serverWorldId = string.Empty;
    }
}