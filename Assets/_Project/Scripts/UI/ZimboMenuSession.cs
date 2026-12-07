using System.Collections;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Kiểu phiên chơi Menu chính yêu cầu.
/// </summary>
public enum ZimboMenuLaunchMode
{
    None,

    /// <summary>
    /// Chơi World trên máy này (Host: Server + Player), giống
    /// Singleplayer của Minecraft, bạn bè vào được nếu mở.
    /// </summary>
    HostWorld,

    /// <summary>Vào World của bạn bè bằng Join Code (Internet).</summary>
    JoinCode,

    /// <summary>Vào bằng IP và Port (LAN, Dedicated Server).</summary>
    JoinDirect
}

/// <summary>
/// Yêu cầu từ Menu chính gửi sang Scene Online.
/// </summary>
public sealed class ZimboMenuLaunchRequest
{
    public ZimboMenuLaunchMode mode;

    public string profile;

    // HostWorld: worldId của World có sẵn, hoặc newWorldName
    // (khác null) để tạo World mới.
    public string worldId;
    public string newWorldName;
    public bool allowOnline;
    public int maxPlayers = 8;
    public ushort lanPort = 7777;

    // JoinCode.
    public string joinCode;

    // JoinDirect.
    public string address;
    public string port;
}

/// <summary>
/// Chuyển cảnh giữa Menu chính và World Online.
///
/// Menu chính (Scene ZimboMainMenu) chỉ ghi yêu cầu rồi tải
/// Scene Online. ZimboPauseMenu trong Scene Online đọc yêu cầu
/// và gọi ZimboNetcodeBootstrap để kết nối hoặc chạy Server.
///
/// Về Menu chính: dừng mạng (Server lưu World trước), hủy các
/// đối tượng DontDestroyOnLoad của phiên (NetworkManager,
/// SaveSystem) để lần sau vào World bắt đầu sạch, rồi tải lại
/// Scene Menu.
/// </summary>
public static class ZimboMenuSession
{
    // Tên Scene trong Build Settings.
    public const string MainMenuScene = "ZimboMainMenu";
    public const string OnlineWorldScene = "ZimboOnlineWorld";

    private static ZimboMenuLaunchRequest pending;

    /// <summary>Thông báo hiển thị khi quay về Menu chính.</summary>
    public static string MainMenuMessage { get; set; } = string.Empty;

    public static bool IsReturningToMenu { get; private set; }

    public static bool CanLoadMainMenu =>
        Application.CanStreamedLevelBeLoaded(MainMenuScene);

    public static void Launch(ZimboMenuLaunchRequest request)
    {
        pending = request;
        SceneManager.LoadScene(OnlineWorldScene);
    }

    /// <summary>
    /// Lấy yêu cầu đang chờ (chỉ lấy được một lần).
    /// </summary>
    public static ZimboMenuLaunchRequest ConsumePending()
    {
        ZimboMenuLaunchRequest request = pending;
        pending = null;
        return request;
    }

    public static void ReturnToMainMenu(string message)
    {
        if (IsReturningToMenu)
            return;

        IsReturningToMenu = true;
        MainMenuMessage = message ?? string.Empty;

        GameObject runner = new GameObject("Zimbo Return To Menu");
        Object.DontDestroyOnLoad(runner);

        runner.AddComponent<ReturnRunner>();
    }

    private sealed class ReturnRunner : MonoBehaviour
    {
        // Thời gian tối đa chờ NetworkManager dừng hẳn.
        private const float ShutdownTimeout = 5f;

        private IEnumerator Start()
        {
            ZimboNetcodeBootstrap bootstrap =
                FindFirstObjectByType<ZimboNetcodeBootstrap>();

            // Server lưu World rồi mới Shutdown.
            if (bootstrap)
                bootstrap.StopFromMenu();
            else if (NetworkManager.Singleton)
                NetworkManager.Singleton.Shutdown();

            float until = Time.unscaledTime + ShutdownTimeout;

            while (NetworkManager.Singleton &&
                   (NetworkManager.Singleton.IsListening ||
                    NetworkManager.Singleton.ShutdownInProgress) &&
                   Time.unscaledTime < until)
            {
                yield return null;
            }

            DestroyPersistent(
                NetworkManager.Singleton
                    ? NetworkManager.Singleton.gameObject
                    : null
            );

            DestroyPersistent(
                ZimboWorldSaveSystem.Instance
                    ? ZimboWorldSaveSystem.Instance.gameObject
                    : null
            );

            // Đợi Destroy hoàn tất trước khi tải Scene mới.
            yield return null;

            ZimboInputBindings.ClearGameplayBlocks();

            IsReturningToMenu = false;

            if (CanLoadMainMenu)
            {
                SceneManager.LoadScene(MainMenuScene);
            }
            else
            {
                Debug.LogError(
                    "[Zimbo Menu] Scene " + MainMenuScene +
                    " chưa có trong Build Settings. " +
                    "Chạy Tools/Zimbo/Menu/Tạo Menu (Scene + Prefab)."
                );
            }

            Destroy(gameObject);
        }

        private static void DestroyPersistent(GameObject target)
        {
            // Chỉ hủy đối tượng đã chuyển sang DontDestroyOnLoad;
            // đối tượng thuộc Scene sẽ tự hủy khi đổi Scene.
            if (target &&
                target.scene.name == "DontDestroyOnLoad")
            {
                Destroy(target);
            }
        }
    }
}
