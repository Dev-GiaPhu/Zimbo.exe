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

    /// <summary>
    /// Build Windows 64-bit từ dòng lệnh (CI / kiểm tra), không chạy các bước
    /// setup và không sửa asset:
    /// Unity.exe -batchmode -quit -projectPath ... -executeMethod
    /// ZimboBuildTools.BuildWindowsBatch -zimboBuildOutput D:/out/Zimbo.exe
    /// Thoát với mã 0 nếu thành công, 1 nếu thất bại.
    /// </summary>
    public static void BuildWindowsBatch()
    {
        string output = Path.Combine(OutputFolder, "Zimbo.exe");
        string[] args = System.Environment.GetCommandLineArgs();

        for (int i = 0; i < args.Length - 1; i++)
        {
            if (args[i] == "-zimboBuildOutput")
                output = args[i + 1];
        }

        string[] scenes = EditorBuildSettings.scenes
            .Where(scene => scene.enabled && !string.IsNullOrEmpty(scene.path))
            .Select(scene => scene.path)
            .ToArray();

        string folder = Path.GetDirectoryName(output);
        if (!string.IsNullOrEmpty(folder))
            Directory.CreateDirectory(folder);

        BuildReport report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
        {
            scenes = scenes,
            locationPathName = output,
            target = BuildTarget.StandaloneWindows64,
            targetGroup = BuildTargetGroup.Standalone,
            options = BuildOptions.None
        });

        BuildSummary summary = report.summary;
        Debug.Log("[Zimbo Build] " + summary.result + ": " + summary.outputPath +
                  " (" + (summary.totalSize / (1024 * 1024)) + " MB, " +
                  summary.totalTime.TotalSeconds.ToString("0") + "s, errors " + summary.totalErrors + ")");

        if (Application.isBatchMode)
            EditorApplication.Exit(summary.result == BuildResult.Succeeded ? 0 : 1);
    }
}
