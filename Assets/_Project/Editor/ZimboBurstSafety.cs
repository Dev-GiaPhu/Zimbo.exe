using Unity.Burst;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Trên Unity Editor (đã gặp trên Windows lẫn macOS), Burst không biên dịch được function pointer
/// của Unity Transport ("Burst failed to compile the function pointer"),
/// nên mọi NetworkDriver (Relay lẫn LAN) đều lỗi và không mở được World.
///
/// Tắt Burst khi chạy trong Editor: code chạy bằng C# thường
/// (chậm hơn chút, không ảnh hưởng gameplay). Bản Build không bị ảnh hưởng.
/// Bật lại bằng Tools/Zimbo/Burst nếu máy đã hết lỗi.
/// </summary>
[InitializeOnLoad]
public static class ZimboBurstSafety
{
    private const string AllowKey = "Zimbo.Burst.AllowInEditor";

    static ZimboBurstSafety()
    {
        if (EditorPrefs.GetBool(AllowKey, false))
        {
            return;
        }

        if (BurstCompiler.Options.EnableBurstCompilation)
        {
            BurstCompiler.Options.EnableBurstCompilation = false;
            Debug.Log("[Zimbo] Đã tắt Burst trong Editor để Unity Transport mở được World.");
        }
    }

    [MenuItem("Tools/Zimbo/Burst/Bật lại Burst trong Editor")]
    private static void AllowBurst()
    {
        EditorPrefs.SetBool(AllowKey, true);
        BurstCompiler.Options.EnableBurstCompilation = true;
    }

    [MenuItem("Tools/Zimbo/Burst/Tắt Burst trong Editor (mặc định)")]
    private static void DisableBurst()
    {
        EditorPrefs.SetBool(AllowKey, false);
        BurstCompiler.Options.EnableBurstCompilation = false;
    }
}
