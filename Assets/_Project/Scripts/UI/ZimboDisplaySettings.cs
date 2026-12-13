using UnityEngine;

/// <summary>
/// Thiết lập hiển thị lưu trên máy này (PlayerPrefs):
/// chế độ khung hình (vSync hoặc giới hạn FPS).
/// Áp dụng một lần khi game khởi động và mỗi khi người chơi đổi.
///
/// Trong Editor, giá trị vSync gốc của Quality Settings được
/// khôi phục khi thoát Play Mode để không ghi vào ProjectSettings.
/// </summary>
public static class ZimboDisplaySettings
{
    private const string FrameModeKey = "Zimbo.Display.FrameMode";

    /// <summary>Các chế độ khung hình, theo thứ tự nút bấm xoay vòng.</summary>
    public enum FrameMode
    {
        VSync = 0,
        Fps30 = 1,
        Fps60 = 2,
        Fps120 = 3,
        Fps144 = 4,
        Unlimited = 5
    }

    public const int FrameModeCount = 6;

#if UNITY_EDITOR
    private static bool editorOriginalCaptured;
    private static int editorOriginalVSync;
    private static int editorOriginalTargetFrameRate;
#endif

    public static FrameMode CurrentFrameMode
    {
        get
        {
            int value = PlayerPrefs.GetInt(FrameModeKey, (int)FrameMode.VSync);
            return value >= 0 && value < FrameModeCount ? (FrameMode)value : FrameMode.VSync;
        }
        set
        {
            PlayerPrefs.SetInt(FrameModeKey, (int)value);
            PlayerPrefs.Save();
            ApplyFrameMode();
        }
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void ApplyOnStartup()
    {
        ApplyFrameMode();
    }

    /// <summary>vSync và Application.targetFrameRate theo chế độ đã lưu.</summary>
    public static void ApplyFrameMode()
    {
#if UNITY_EDITOR
        CaptureEditorOriginals();
#endif
        GetFrameSettings(CurrentFrameMode, out int vSync, out int targetFps);
        QualitySettings.vSyncCount = vSync;
        Application.targetFrameRate = targetFps;
    }

    /// <summary>vSyncCount và targetFrameRate (-1 = không giới hạn) cho một chế độ.</summary>
    public static void GetFrameSettings(FrameMode mode, out int vSyncCount, out int targetFrameRate)
    {
        switch (mode)
        {
            case FrameMode.Fps30: vSyncCount = 0; targetFrameRate = 30; break;
            case FrameMode.Fps60: vSyncCount = 0; targetFrameRate = 60; break;
            case FrameMode.Fps120: vSyncCount = 0; targetFrameRate = 120; break;
            case FrameMode.Fps144: vSyncCount = 0; targetFrameRate = 144; break;
            case FrameMode.Unlimited: vSyncCount = 0; targetFrameRate = -1; break;
            default: vSyncCount = 1; targetFrameRate = -1; break;
        }
    }

    public static string FrameModeLabel(FrameMode mode)
    {
        switch (mode)
        {
            case FrameMode.Fps30: return "30 FPS";
            case FrameMode.Fps60: return "60 FPS";
            case FrameMode.Fps120: return "120 FPS";
            case FrameMode.Fps144: return "144 FPS";
            case FrameMode.Unlimited: return "Unlimited";
            default: return "VSync";
        }
    }

#if UNITY_EDITOR
    private static void CaptureEditorOriginals()
    {
        if (editorOriginalCaptured)
            return;

        editorOriginalCaptured = true;
        editorOriginalVSync = QualitySettings.vSyncCount;
        editorOriginalTargetFrameRate = Application.targetFrameRate;
        Application.quitting += RestoreEditorOriginals;
    }

    // Application.quitting chạy khi thoát Play Mode trong Editor.
    private static void RestoreEditorOriginals()
    {
        Application.quitting -= RestoreEditorOriginals;

        if (!editorOriginalCaptured)
            return;

        QualitySettings.vSyncCount = editorOriginalVSync;
        Application.targetFrameRate = editorOriginalTargetFrameRate;
        editorOriginalCaptured = false;
    }
#endif
}
