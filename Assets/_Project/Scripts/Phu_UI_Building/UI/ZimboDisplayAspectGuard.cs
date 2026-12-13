using UnityEngine;

/// <summary>
/// Giữ độ phân giải toàn màn hình cùng tỉ lệ với màn hình thật.
///
/// Lỗi gặp phải: game lưu/khởi chạy ở độ phân giải 16:9 (ví dụ 1920x1080)
/// nhưng màn hình là 16:10 hoặc 4:3. Khi đó hình ảnh bị phóng cho đầy màn hình
/// và cắt mất hai mép, nên chữ ở góc (phiên bản, tên Player, HUD) bị mất.
///
/// Cách xử lý: khi đang toàn màn hình mà tỉ lệ khung hình khác tỉ lệ màn hình,
/// đặt lại độ phân giải về độ phân giải gốc của màn hình. Chế độ cửa sổ
/// không bị động tới.
/// </summary>
public sealed class ZimboDisplayAspectGuard : MonoBehaviour
{
    private const float AspectTolerance = 0.01f;
    private const float CheckInterval = 1f;
    private const int MaxAttemptsPerDisplay = 2;

    private float nextCheckTime;
    private int attempts;
    private int lastDisplayWidth;
    private int lastDisplayHeight;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Install()
    {
        if (Application.isEditor || Application.isMobilePlatform || Application.isBatchMode)
            return;

        if (FindAnyObjectByType<ZimboDisplayAspectGuard>())
            return;

        GameObject go = new GameObject("Zimbo Display Aspect Guard");
        go.hideFlags = HideFlags.HideInHierarchy;
        DontDestroyOnLoad(go);
        go.AddComponent<ZimboDisplayAspectGuard>();
    }

    private void Start()
    {
        Check();
    }

    private void Update()
    {
        if (Time.unscaledTime < nextCheckTime)
            return;

        nextCheckTime = Time.unscaledTime + CheckInterval;
        Check();
    }

    private void Check()
    {
        FullScreenMode mode = Screen.fullScreenMode;

        if (mode == FullScreenMode.Windowed)
            return;

        GetDisplaySize(out int displayWidth, out int displayHeight);

        if (displayWidth <= 0 || displayHeight <= 0 || Screen.width <= 0 || Screen.height <= 0)
            return;

        // Đổi màn hình (hoặc độ phân giải màn hình) thì cho phép thử lại.
        if (displayWidth != lastDisplayWidth || displayHeight != lastDisplayHeight)
        {
            lastDisplayWidth = displayWidth;
            lastDisplayHeight = displayHeight;
            attempts = 0;
        }

        float screenAspect = (float)Screen.width / Screen.height;
        float displayAspect = (float)displayWidth / displayHeight;

        if (Mathf.Abs(screenAspect - displayAspect) <= AspectTolerance * displayAspect)
            return;

        if (attempts >= MaxAttemptsPerDisplay)
            return;

        attempts++;

        Debug.Log(
            "[ZimboDisplayAspectGuard] Độ phân giải " + Screen.width + "x" + Screen.height +
            " khác tỉ lệ màn hình " + displayWidth + "x" + displayHeight +
            ", đặt lại về độ phân giải gốc của màn hình.");

        Screen.SetResolution(displayWidth, displayHeight, mode);
    }

    private static void GetDisplaySize(out int width, out int height)
    {
        DisplayInfo info = Screen.mainWindowDisplayInfo;
        width = info.width;
        height = info.height;

        if (width > 0 && height > 0)
            return;

        Resolution current = Screen.currentResolution;
        width = current.width;
        height = current.height;
    }
}
