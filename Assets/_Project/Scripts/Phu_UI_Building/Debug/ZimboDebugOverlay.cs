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

            bool f3Pressed = keyboard != null &&
                keyboard.f3Key.wasPressedThisFrame;

            if (ShouldToggle(f3Pressed, Time.frameCount, toggledFrame))
            {
                toggledFrame = Time.frameCount;
                visible = !visible;
            }

            return visible;
        }
    }

    private static bool ShouldToggle(
        bool f3Pressed,
        int currentFrame,
        int lastToggledFrame)
    {
        return f3Pressed && currentFrame != lastToggledFrame;
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        visible = false;
        toggledFrame = -1;
    }
}
