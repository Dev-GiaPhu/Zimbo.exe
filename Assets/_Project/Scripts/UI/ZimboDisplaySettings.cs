using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

/// <summary>
/// Thiết lập hiển thị lưu trên máy này (PlayerPrefs):
/// chế độ khung hình (vSync hoặc giới hạn FPS) và mức đồ họa.
/// Áp dụng một lần khi game khởi động và mỗi khi người chơi đổi.
///
/// Mức đồ họa chỉnh trực tiếp URP Asset đang dùng (renderScale,
/// bóng đổ, MSAA), bật/tắt SSAO và Depth of Field / Film Grain
/// trên bản sao Volume Profile của Scene. Mức Cao giữ nguyên giá trị
/// gốc của asset.
///
/// Trong Editor, mọi giá trị gốc (vSync, URP Asset, SSAO) được
/// khôi phục khi thoát Play Mode để không ghi vào file asset.
/// </summary>
public static class ZimboDisplaySettings
{
    private const string FrameModeKey = "Zimbo.Display.FrameMode";
    private const string GraphicsKey = "Zimbo.Display.Graphics";

    public enum GraphicsLevel
    {
        Low = 0,
        Medium = 1,
        High = 2
    }

    public const int GraphicsLevelCount = 3;

    /// <summary>Thông số URP cho một mức đồ họa.</summary>
    public struct GraphicsProfile
    {
        public float renderScale;
        public float shadowDistance;
        public int shadowCascadeCount;
        public int mainLightShadowmapResolution;
        public int msaaSampleCount;
        public bool ssao;
        public bool cinematicPost;
    }

    // Giá trị gốc của URP Asset (= mức Cao), chụp lần đầu áp dụng.
    private sealed class AssetOriginal
    {
        public UniversalRenderPipelineAsset asset;
        public GraphicsProfile profile;
    }

    private static readonly List<AssetOriginal> assetOriginals = new List<AssetOriginal>();
    private static readonly Dictionary<ScriptableRendererFeature, bool> ssaoOriginals =
        new Dictionary<ScriptableRendererFeature, bool>();
    private static bool sceneHookInstalled;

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

    public static GraphicsLevel CurrentGraphicsLevel
    {
        get
        {
            int value = PlayerPrefs.GetInt(GraphicsKey, (int)GraphicsLevel.High);
            return value >= 0 && value < GraphicsLevelCount ? (GraphicsLevel)value : GraphicsLevel.High;
        }
        set
        {
            PlayerPrefs.SetInt(GraphicsKey, (int)value);
            PlayerPrefs.Save();
            ApplyGraphics();
        }
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void ApplyOnStartup()
    {
        ApplyFrameMode();
        ApplyGraphics();

        if (!sceneHookInstalled)
        {
            sceneHookInstalled = true;
            SceneManager.sceneLoaded += OnSceneLoaded;
        }
    }

    private static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        ApplyVolumeEffects(CurrentGraphicsLevel);
    }

    public static string GraphicsLevelLabel(GraphicsLevel level)
    {
        switch (level)
        {
            case GraphicsLevel.Low: return "Low";
            case GraphicsLevel.Medium: return "Medium";
            default: return "High";
        }
    }

    /// <summary>
    /// Thông số của một mức dựa trên giá trị gốc (mức Cao) của asset.
    /// Mức thấp hơn không bao giờ vượt quá giá trị gốc.
    /// </summary>
    public static GraphicsProfile ProfileFor(GraphicsLevel level, GraphicsProfile high)
    {
        GraphicsProfile result = high;

        switch (level)
        {
            case GraphicsLevel.Medium:
                result.shadowDistance = Mathf.Min(high.shadowDistance, 28f);
                result.shadowCascadeCount = Mathf.Min(high.shadowCascadeCount, 2);
                result.mainLightShadowmapResolution = Mathf.Min(high.mainLightShadowmapResolution, 1024);
                result.msaaSampleCount = 1;
                result.cinematicPost = false;
                break;

            case GraphicsLevel.Low:
                result.renderScale = Mathf.Min(high.renderScale, 0.8f);
                result.shadowDistance = Mathf.Min(high.shadowDistance, 20f);
                result.shadowCascadeCount = 1;
                result.mainLightShadowmapResolution = Mathf.Min(high.mainLightShadowmapResolution, 1024);
                result.msaaSampleCount = 1;
                result.ssao = false;
                result.cinematicPost = false;
                break;
        }

        return result;
    }

    /// <summary>Áp dụng mức đồ họa đã lưu cho URP Asset, SSAO và Volume.</summary>
    public static void ApplyGraphics()
    {
        GraphicsLevel level = CurrentGraphicsLevel;

        UniversalRenderPipelineAsset asset =
            GraphicsSettings.currentRenderPipeline as UniversalRenderPipelineAsset;

        if (asset)
        {
            AssetOriginal original = CaptureAsset(asset);
            GraphicsProfile target = ProfileFor(level, original.profile);
            WriteAsset(asset, target);
            ApplySsao(target.ssao);
        }

        ApplyVolumeEffects(level);
    }

    private static AssetOriginal CaptureAsset(UniversalRenderPipelineAsset asset)
    {
        foreach (AssetOriginal entry in assetOriginals)
        {
            if (entry.asset == asset)
                return entry;
        }

        AssetOriginal created = new AssetOriginal
        {
            asset = asset,
            profile = new GraphicsProfile
            {
                renderScale = asset.renderScale,
                shadowDistance = asset.shadowDistance,
                shadowCascadeCount = asset.shadowCascadeCount,
                mainLightShadowmapResolution = asset.mainLightShadowmapResolution,
                msaaSampleCount = asset.msaaSampleCount,
                ssao = true,
                cinematicPost = true
            }
        };

        assetOriginals.Add(created);
#if UNITY_EDITOR
        CaptureEditorOriginals();
#endif
        return created;
    }

    private static void WriteAsset(UniversalRenderPipelineAsset asset, GraphicsProfile profile)
    {
        asset.renderScale = profile.renderScale;
        asset.shadowDistance = profile.shadowDistance;
        asset.shadowCascadeCount = profile.shadowCascadeCount;
        asset.mainLightShadowmapResolution = profile.mainLightShadowmapResolution;
        asset.msaaSampleCount = profile.msaaSampleCount;
    }

    private static void ApplySsao(bool enabled)
    {
        foreach (ScreenSpaceAmbientOcclusion feature in
                 Resources.FindObjectsOfTypeAll<ScreenSpaceAmbientOcclusion>())
        {
            if (!feature)
                continue;

            if (!ssaoOriginals.TryGetValue(feature, out bool original))
            {
                original = feature.isActive;
                ssaoOriginals[feature] = original;
#if UNITY_EDITOR
                CaptureEditorOriginals();
#endif
            }

            feature.SetActive(enabled && original);
        }
    }

    /// <summary>
    /// Depth of Field và Film Grain chỉ bật ở mức Cao. Chỉnh trên bản
    /// sao Volume.profile (không sửa file Volume Profile). Mức Cao giữ
    /// nguyên trạng thái của file gốc.
    /// </summary>
    private static void ApplyVolumeEffects(GraphicsLevel level)
    {
        bool cinematic = level == GraphicsLevel.High;

        foreach (Volume volume in Object.FindObjectsByType<Volume>(
                     FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if (!volume || !volume.sharedProfile)
                continue;

            VolumeProfile shared = volume.sharedProfile;
            bool hasDof = shared.TryGet(out DepthOfField sharedDof);
            bool hasGrain = shared.TryGet(out FilmGrain sharedGrain);

            if (!hasDof && !hasGrain)
                continue;

            // Mức Cao mà chưa có bản sao: không cần tạo bản sao.
            if (cinematic && !volume.HasInstantiatedProfile())
                continue;

            VolumeProfile profile = volume.profile;

            if (hasDof && profile.TryGet(out DepthOfField dof))
                dof.active = cinematic && sharedDof.active;

            if (hasGrain && profile.TryGet(out FilmGrain grain))
                grain.active = cinematic && sharedGrain.active;
        }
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
        Application.quitting -= RestoreEditorOriginals;
        Application.quitting += RestoreEditorOriginals;
    }

    // Application.quitting chạy khi thoát Play Mode trong Editor.
    private static void RestoreEditorOriginals()
    {
        Application.quitting -= RestoreEditorOriginals;

        foreach (AssetOriginal entry in assetOriginals)
        {
            if (entry.asset)
                WriteAsset(entry.asset, entry.profile);
        }

        assetOriginals.Clear();

        foreach (KeyValuePair<ScriptableRendererFeature, bool> entry in ssaoOriginals)
        {
            if (entry.Key)
                entry.Key.SetActive(entry.Value);
        }

        ssaoOriginals.Clear();

        if (!editorOriginalCaptured)
            return;

        QualitySettings.vSyncCount = editorOriginalVSync;
        Application.targetFrameRate = editorOriginalTargetFrameRate;
        editorOriginalCaptured = false;
    }
#endif
}
