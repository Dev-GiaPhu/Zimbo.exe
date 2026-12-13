using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

/// <summary>
/// Build bản PC (Windows 64-bit) một chạm.
/// - Chạy lại các bước setup (Survival, Prop Forge) trước khi build.
/// - Dùng danh sách Scene trong Build Settings.
/// - Xuất ra thư mục Builds/Windows/Zimbo.exe (ngoài Assets, không commit).
/// </summary>
public static class ZimboBuildTools
{
    private const string OutputFolder = "Builds/Windows";

    /// <summary>Phiên bản game (Semantic Versioning MAJOR.MINOR.PATCH). Đổi ở đây khi ra bản mới.</summary>
    public const string GameVersion = "1.0.0";

    [MenuItem("Tools/Zimbo/Build/Windows (Release)")]
    public static void BuildWindowsRelease()
    {
        Build(false);
    }

    [MenuItem("Tools/Zimbo/Build/Windows (Development)")]
    public static void BuildWindowsDevelopment()
    {
        Build(true);
    }

    private static void Build(bool development)
    {
        string[] scenes = EditorBuildSettings.scenes
            .Where(scene => scene.enabled && !string.IsNullOrEmpty(scene.path))
            .Select(scene => scene.path)
            .ToArray();

        if (scenes.Length == 0)
        {
            EditorUtility.DisplayDialog("Zimbo Build", "Build Settings chưa có Scene nào được bật.", "OK");
            return;
        }

        if (!UnityEditor.SceneManagement.EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            return;

        PlayerSettings.bundleVersion = GameVersion;
        ZimboAppIconTools.Apply(true);
        ZimboSurvivalSetupTools.RunSetup();
        AssetDatabase.SaveAssets();

        Directory.CreateDirectory(OutputFolder);

        BuildPlayerOptions options = new BuildPlayerOptions
        {
            scenes = scenes,
            locationPathName = Path.Combine(OutputFolder, "Zimbo.exe"),
            target = BuildTarget.StandaloneWindows64,
            targetGroup = BuildTargetGroup.Standalone,
            options = development ? BuildOptions.Development : BuildOptions.None
        };

        BuildReport report = BuildPipeline.BuildPlayer(options);
        BuildSummary summary = report.summary;

        if (summary.result == BuildResult.Succeeded)
        {
            Debug.Log("[Zimbo Build] OK: " + summary.outputPath + " (" + (summary.totalSize / (1024 * 1024)) + " MB, " + summary.totalTime.TotalSeconds.ToString("0") + "s)");
            EditorUtility.RevealInFinder(summary.outputPath);
        }
        else
        {
            Debug.LogError("[Zimbo Build] Thất bại: " + summary.result + " | lỗi: " + summary.totalErrors);
        }
    }
}
