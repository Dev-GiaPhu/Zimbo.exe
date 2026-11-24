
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
/// </summary>
[DisallowMultipleComponent]
public sealed class ZimboNetcodeBootstrap : MonoBehaviour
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
        "Có thể tắt để Server được khởi động thủ công."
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
    [Min(0.1f)]
    [SerializeField]
    private float reconnectDelaySeconds = 2f;

    [Tooltip(
        "Số lần thử kết nối lại tối đa.\n" +
        "Mặc định: 5 lần.\n" +
        "Hết số lần sẽ dừng tự thử lại " +
        "và cho phép người chơi kết nối thủ công.\n" +
        "Không thay đổi kết nối ban đầu."
    )]
    [Min(1)]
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

    public static string ActiveClientProfile
    {
        get;
        private set;
    } = "client-1";

    private string addressInput;
    private string portInput;
    private string profileInput;

    private string activeAddress;
    private ushort activePort;

    private string status = "Chưa kết nối.";

    private bool wantsClientConnection;
    private bool reconnectPending;
    private bool shutdownRequestedForReconnect;

    private int reconnectAttempts;
    private float nextReconnectTime;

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
        StartDedicatedServer();
#endif
    }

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

    private bool StartClientInternal()
    {
        if (!ValidateComponents() ||
            networkManager.IsListening ||
            networkManager.ShutdownInProgress)
        {
            return false;
        }

        transport.SetConnectionData(
            activeAddress,
            activePort
        );

        bool success = networkManager.StartClient();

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

        string address = addressInput.Trim();
        string profile = profileInput.Trim();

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

    private static bool IsValidProfile(string profile)
    {
        if (string.IsNullOrEmpty(profile) ||
            profile.Length > 32)
        {
            return false;
        }

        for (int i = 0; i < profile.Length; i++)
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

#if UNITY_EDITOR || UNITY_SERVER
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

        transport.SetConnectionData(
            "127.0.0.1",
            selectedPort,
            serverListenAddress
        );

        bool success = networkManager.StartServer();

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
#endif

    private void StopConnection()
    {
        wantsClientConnection = false;
        reconnectPending = false;
        shutdownRequestedForReconnect = false;
        reconnectAttempts = 0;

        if (networkManager &&
            (networkManager.IsListening ||
             networkManager.ShutdownInProgress))
        {
            networkManager.Shutdown();
        }

        status = "Đã yêu cầu ngắt kết nối.";
    }

    private void OnGUI()
    {
        if (!showDevelopmentGUI ||
            Application.isBatchMode)
        {
            return;
        }

        GUILayout.BeginArea(
            new Rect(12, 12, 365, 290),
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

#if UNITY_EDITOR
        if (GUILayout.Button(
            "Chạy Server trong Editor"
        ))
        {
            StartDedicatedServer();
        }
#endif

        GUILayout.Label(status);

        GUILayout.EndArea();
    }

    private void OnValidate()
    {
        if (port == 0)
            port = 7777;

        if (string.IsNullOrWhiteSpace(
            serverAddress
        ))
        {
            serverAddress = "127.0.0.1";
        }

        if (string.IsNullOrWhiteSpace(
            serverListenAddress
        ))
        {
            serverListenAddress = "0.0.0.0";
        }

        if (string.IsNullOrWhiteSpace(
            clientTestProfile
        ))
        {
            clientTestProfile = "client-1";
        }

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
    }
}
