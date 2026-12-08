using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Công tắc chung cho mọi giao diện debug (OnGUI).
/// Mặc định ẨN khi chơi; bấm F3 để bật/tắt khi cần kiểm tra.
/// </summary>
public static class ZimboDebugOverlay
{
    private static bool visible;
    private static int toggledFrame = -1;

    public static bool Visible
    {
        get
        {
            Keyboard keyboard = Keyboard.current;

            if (keyboard != null &&
                keyboard.f3Key.wasPressedThisFrame &&
                toggledFrame != Time.frameCount)
            {
                toggledFrame = Time.frameCount;
                visible = !visible;
            }

            return visible;
        }
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        visible = false;
        toggledFrame = -1;
    }
}
