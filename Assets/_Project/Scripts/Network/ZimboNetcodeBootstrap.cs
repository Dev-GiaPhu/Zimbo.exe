
using UnityEngine;
using Unity.Netcode;
using Unity.Netcode.Transports.UTP;

/// <summary>
/// Khởi động kết nối mạng cho Zimbo.exe.
///
/// - Dedicated Server là nguồn thẩm quyền.
/// - Client kết nối bằng IP và Port.
/// - Không sử dụng Host làm kiến trúc gameplay.
/// - Giao diện OnGUI chỉ phục vụ thử nghiệm.
/// - Dedicated Server build có thể tự khởi động.
/// </summary>
[DisallowMultipleComponent]
public sealed class ZimboNetcodeBootstrap : MonoBehaviour
{
    [Header("1. Thành phần Netcode")]

    [SerializeField]
    [Tooltip(
        "NetworkManager của NGO trong Scene. " +
        "Để trống để tự tìm."
    )]
    private NetworkManager networkManager;

    [SerializeField]
    [Tooltip(
        "Unity Transport của NetworkManager. " +
        "Dùng để giao tiếp qua mạng."
    )]
    private UnityTransport transport;

    [Header("2. Kết nối")]

    [SerializeField]
    [Tooltip(
        "Địa chỉ IP Dedicated Server. " +
        "Dùng 127.0.0.1 khi kiểm thử trên cùng máy."
    )]
    private string serverAddress = "127.0.0.1";

    [SerializeField]
    [Tooltip(
        "Cổng UDP dùng cho kết nối Netcode."
    )]
    private ushort port = 7777;

    [SerializeField]
    [Tooltip(
        "Địa chỉ mạng mà Dedicated Server lắng nghe. " +
        "0.0.0.0 cho phép nhận kết nối qua các " +
        "giao diện mạng của máy chủ."
    )]
    private string serverListenAddress = "0.0.0.0";

    [Header("3. Khởi động")]

    [SerializeField]
    [Tooltip(
        "Tự khởi động Server khi chạy bản build " +
        "Dedicated Server. Không tự khởi động " +
        "Server trong bản Client."
    )]
    private bool autoStartDedicatedServer = true;

    [SerializeField]
    [Tooltip(
        "Hiển thị giao diện kết nối đơn giản " +
        "để kiểm thử. Không dùng làm menu Online " +
        "chính thức của game."
    )]
    private bool showDevelopmentGUI = true;

    private string addressInput;
    private string portInput;
    private string status = "Chưa kết nối.";

    private void Awake()
    {
        if (!networkManager)
            networkManager = FindFirstObjectByType<NetworkManager>();

        if (!transport && networkManager)
            transport = networkManager.GetComponent<UnityTransport>();

        addressInput = serverAddress;
        portInput = port.ToString();
    }

    private void Start()
    {
#if UNITY_SERVER
        if (autoStartDedicatedServer)
        {
            StartDedicatedServer();
        }
#endif
    }

    private bool ValidateComponents()
    {
        if (!networkManager)
        {
            status = "Thiếu NetworkManager.";
            Debug.LogError("[Zimbo Netcode] " + status, this);
            return false;
        }

        if (!transport)
        {
            status = "Thiếu Unity Transport.";
            Debug.LogError("[Zimbo Netcode] " + status, this);
            return false;
        }

        if (networkManager.NetworkConfig == null ||
            networkManager.NetworkConfig.NetworkTransport != transport)
        {
            status = "Chưa gán Unity Transport vào NetworkManager.";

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
        if (!ushort.TryParse(portInput, out result) ||
            result == 0)
        {
            status = "Port không hợp lệ.";
            return false;
        }

        return true;
    }

    public bool StartClient()
    {
        if (!ValidateComponents() ||
            networkManager.IsListening)
        {
            return false;
        }

        if (!TryGetPort(out ushort selectedPort))
            return false;

        string address = addressInput.Trim();

        if (string.IsNullOrWhiteSpace(address))
        {
            status = "Chưa nhập IP Server.";
            return false;
        }

        transport.SetConnectionData(
            address,
            selectedPort
        );

        bool success = networkManager.StartClient();

        status = success
            ? "Đang kết nối đến " + address + ":" + selectedPort
            : "Không thể bắt đầu Client.";

        Debug.Log("[Zimbo Netcode] " + status, this);

        return success;
    }

#if UNITY_EDITOR || UNITY_SERVER
    public bool StartDedicatedServer()
    {
        if (!ValidateComponents() ||
            networkManager.IsListening)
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
            ? "Dedicated Server chạy tại UDP " + selectedPort
            : "Không thể bắt đầu Dedicated Server.";

        Debug.Log("[Zimbo Netcode] " + status, this);

        return success;
    }
#endif

    private void OnGUI()
    {
        if (!showDevelopmentGUI || Application.isBatchMode)
            return;

        GUILayout.BeginArea(
            new Rect(12, 12, 340, 205),
            GUI.skin.box
        );

        GUILayout.Label("Zimbo.exe - NGO Connection");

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
                GUILayout.Label("Vai trò: Dedicated Server");
            }
            else if (networkManager.IsClient)
            {
                GUILayout.Label("Vai trò: Client");
            }

            GUILayout.Label(status);

            if (GUILayout.Button("Ngắt kết nối / Dừng"))
            {
                networkManager.Shutdown();
                status = "Đã yêu cầu ngắt kết nối.";
            }

            GUILayout.EndArea();
            return;
        }

        GUILayout.Label("Server IP:");
        addressInput = GUILayout.TextField(addressInput);

        GUILayout.Label("UDP Port:");
        portInput = GUILayout.TextField(portInput);

        if (GUILayout.Button("Kết nối Client"))
        {
            StartClient();
        }

#if UNITY_EDITOR
        if (GUILayout.Button("Chạy Server trong Editor"))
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

        if (string.IsNullOrWhiteSpace(serverAddress))
            serverAddress = "127.0.0.1";

        if (string.IsNullOrWhiteSpace(serverListenAddress))
            serverListenAddress = "0.0.0.0";
    }
}
