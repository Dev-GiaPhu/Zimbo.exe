
#if UNITY_EDITOR
using System;
using System.IO;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Công cụ tích hợp Online vào hệ thống World Chunk hiện tại.
/// Sao lưu file gốc trước khi thực hiện thay đổi.
/// Không sửa Prefab, Scene hoặc tự commit Git.
/// </summary>
public static class ZimboOnlineWorldInstaller
{
    private const string Root = "Assets/_Project/";
    private const string Data =
        Root + "Editor/ZimboOnlineWorldInstallData/";

    [MenuItem("Tools/Zimbo/Online World/Install Chunk Integration")]
    public static void Install()
    {
        string project =
            Directory.GetParent(Application.dataPath).FullName;

        string chunkPath = Path.Combine(
            project,
            Root + "Scripts/World/ZimboWorldChunkManager.cs"
        );

        string bridgePath = Path.Combine(
            project,
            Root + "Scripts/Network/ZimboOnlinePlayerBridge.cs"
        );

        string savePath = Path.Combine(
            project,
            Root + "Scripts/World/ZimboWorldSaveSystem.cs"
        );

        string templateDir = Path.Combine(project, Data);

        if (!File.Exists(chunkPath) ||
            !File.Exists(bridgePath) ||
            !File.Exists(savePath) ||
            !File.Exists(Path.Combine(
                templateDir,
                "RegisterTestSessionRpc.txt")))
        {
            EditorUtility.DisplayDialog(
                "Zimbo Online World",
                "Thiếu mã nguồn gốc hoặc dữ liệu cài đặt. " +
                "Kiểm tra đường dẫn Assets/_Project.",
                "OK"
            );
            return;
        }

        string chunk = Normalize(
            File.ReadAllText(chunkPath)
        );

        string bridge = Normalize(
            File.ReadAllText(bridgePath)
        );

        string save = Normalize(
            File.ReadAllText(savePath)
        );

        if (chunk.Contains("HandleOnlineStreamingUpdate()") ||
            bridge.Contains(
                "ZimboOnlineWorldSpawnDirector.HoldPlayer(this)"))
        {
            EditorUtility.DisplayDialog(
                "Zimbo Online World",
                "Tích hợp có thể đã được cài đặt. " +
                "Không chạy lại để tránh ghi đè.",
                "OK"
            );
            return;
        }

        try
        {
            string patchedChunk = PatchChunkManager(chunk);

            string method = Normalize(
                File.ReadAllText(
                    Path.Combine(
                        templateDir,
                        "RegisterTestSessionRpc.txt"
                    )
                )
            ).TrimEnd();

            string patchedBridge =
                PatchPlayerBridge(bridge, method);

            string patchedSave =
                PatchWorldSaveSystem(save);

            string[] newFiles =
            {
                "Scripts/World/ZimboWorldChunkManager.Online.cs",
                "Scripts/Network/ZimboOnlineWorldSpawnDirector.cs",
                "Scripts/Network/ZimboOnlineWorldChunkReplica.cs",
                "Scripts/Network/ZimboOnlineWorldPlayerPositionStore.cs"
            };

            // Kiểm tra đủ dữ liệu trước khi sửa mã nguồn.
            foreach (string relative in newFiles)
            {
                string name =
                    Path.GetFileNameWithoutExtension(relative) +
                    ".txt";

                if (!File.Exists(Path.Combine(
                    templateDir,
                    name)))
                {
                    throw new FileNotFoundException(
                        "Thiếu mã nguồn: " + name
                    );
                }
            }

            // Tạo bản sao ngoài Assets, tránh Unity
            // biên dịch trùng các class cũ.
            string backupDir = Path.Combine(
                project,
                "ZimboOnlineWorldBackups",
                DateTime.UtcNow.ToString("yyyyMMdd-HHmmss")
            );

            Directory.CreateDirectory(backupDir);

            File.Copy(
                chunkPath,
                Path.Combine(
                    backupDir,
                    "ZimboWorldChunkManager.cs"
                ),
                true
            );

            File.Copy(
                bridgePath,
                Path.Combine(
                    backupDir,
                    "ZimboOnlinePlayerBridge.cs"
                ),
                true
            );

            File.Copy(
                savePath,
                Path.Combine(
                    backupDir,
                    "ZimboWorldSaveSystem.cs"
                ),
                true
            );

            // Không ghi đè một file runtime đã tồn tại.
            foreach (string relative in newFiles)
            {
                string target = Path.Combine(
                    project,
                    Root + relative
                );

                Directory.CreateDirectory(
                    Path.GetDirectoryName(target)
                );

                if (File.Exists(target))
                {
                    throw new IOException(
                        "File đã tồn tại, không ghi đè: " +
                        target
                    );
                }
            }

            File.WriteAllText(chunkPath, patchedChunk);
            File.WriteAllText(bridgePath, patchedBridge);
            File.WriteAllText(savePath, patchedSave);

            foreach (string relative in newFiles)
            {
                string target = Path.Combine(
                    project,
                    Root + relative
                );

                string name =
                    Path.GetFileNameWithoutExtension(relative) +
                    ".txt";

                File.WriteAllText(
                    target,
                    Normalize(
                        File.ReadAllText(
                            Path.Combine(templateDir, name)
                        )
                    )
                );
            }

            AssetDatabase.Refresh();

            Debug.Log(
                "[Zimbo Online World] Đã tích hợp World Chunk. " +
                "Backup: " + backupDir
            );

            EditorUtility.DisplayDialog(
                "Zimbo Online World",
                "Đã tạo mã nguồn Online World.\n" +
                "Backup: " + backupDir +
                "\nKiểm tra Console và thiết lập Scene.",
                "OK"
            );
        }
        catch (Exception exception)
        {
            Debug.LogError(
                "[Zimbo Online World Installer] " +
                exception
            );

            EditorUtility.DisplayDialog(
                "Zimbo Online World",
                "Cài đặt thất bại: " +
                exception.Message +
                "\nKiểm tra Console và bản sao lưu.",
                "OK"
            );
        }
    }

    private static string PatchChunkManager(string source)
    {
        source = ReplaceUnique(
            source,
            "public sealed class ZimboWorldChunkManager :",
            "public sealed partial class ZimboWorldChunkManager :"
        );

        source = ReplaceUnique(
            source,
            "    private void Update()\n    {\n",
            "    private void Update()\n    {\n" +
            "        if (HandleOnlineStreamingUpdate())\n" +
            "            return;\n\n"
        );

        return source;
    }

    private static string PatchWorldSaveSystem(string source)
    {
        source = ReplaceUnique(
            source,
            "    public bool IsReady => isReady && !saveBlocked;",
            "    private bool readOnlyNetworkClientMode;\n\n" +
            "    public void EnterReadOnlyNetworkClientMode()\n" +
            "    {\n" +
            "        Unity.Netcode.NetworkManager network = " +
            "Unity.Netcode.NetworkManager.Singleton;\n" +
            "        if (!network || !network.IsListening || " +
            "network.IsServer)\n" +
            "            return;\n" +
            "        readOnlyNetworkClientMode = true;\n" +
            "        enabled = false;\n" +
            "    }\n\n" +
            "    public bool IsReady => isReady && !saveBlocked;"
        );

        source = ReplaceUnique(
            source,
            "    public bool SaveNow()\n    {\n",
            "    public bool SaveNow()\n    {\n" +
            "        if (readOnlyNetworkClientMode)\n" +
            "            return false;\n\n"
        );

        return source;
    }

    private static string PatchPlayerBridge(
        string source,
        string newMethod)
    {
        source = ReplaceUnique(
            source,
            "        public bool HasPosition;\n" +
            "        public ZimboOnlinePlayerBridge ActivePlayer;",
            "        public bool HasPosition;\n" +
            "        public string WorldId;\n" +
            "        public ZimboOnlinePlayerBridge ActivePlayer;"
        );

        source = ReplaceUnique(
            source,
            "            authoritativeAim.Value =\n" +
            "                Vector3.back;\n" +
            "        }\n        else",
            "            authoritativeAim.Value =\n" +
            "                Vector3.back;\n\n" +
            "            ZimboOnlineWorldSpawnDirector." +
            "HoldPlayer(this);\n" +
            "        }\n        else"
        );

        string methodStart =
            "    [Rpc(SendTo.Server)]\n" +
            "    private void RegisterTestSessionRpc(";

        string methodEnd =
            "    /// <summary>\n" +
            "    /// Chỉ Server khôi phục vị trí đã được lưu.";

        int a = source.IndexOf(
            methodStart,
            StringComparison.Ordinal
        );

        int b = source.IndexOf(
            methodEnd,
            a >= 0 ? a : 0,
            StringComparison.Ordinal
        );

        if (a < 0 || b < a)
        {
            throw new InvalidOperationException(
                "Không tìm thấy method " +
                "RegisterTestSessionRpc hiện tại."
            );
        }

        source =
            source.Substring(0, a) +
            newMethod + "\n\n" +
            source.Substring(b);

        source = ReplaceUnique(
            source,
            "        // Chỉ lưu vị trí do Server xử lý.\n" +
            "        if (!string.IsNullOrEmpty(serverSessionToken) &&",
            "        // Không ghi vị trí khi Chunk chưa sẵn sàng.\n" +
            "        if (!ZimboOnlineWorldSpawnDirector." +
            "IsWaiting(this) &&\n" +
            "            !string.IsNullOrEmpty(serverSessionToken) &&"
        );

        source = ReplaceUnique(
            source,
            "            state.LastPosition = transform.position;\n" +
            "            state.HasPosition = true;\n" +
            "        }\n    }\n\n" +
            "    /// <summary>\n" +
            "    /// Chỉ Owner được gửi input tới Server.",
            "            state.LastPosition = transform.position;\n" +
            "            state.HasPosition = true;\n" +
            "            state.WorldId = ZimboWorldSaveSystem.Instance\n" +
            "                ? ZimboWorldSaveSystem.Instance.WorldId " +
            ": string.Empty;\n" +
            "            if (ZimboOnlineWorldPlayerPositionStore.Instance)\n" +
            "                ZimboOnlineWorldPlayerPositionStore.Instance." +
            "RecordServerPosition(\n" +
            "                    serverSessionToken, transform.position);\n" +
            "        }\n    }\n\n" +
            "    /// <summary>\n" +
            "    /// Chỉ Owner được gửi input tới Server."
        );

        source = ReplaceUnique(
            source,
            "            state.LastPosition = transform.position;\n" +
            "            state.HasPosition = true;\n" +
            "            state.ActivePlayer = null;",
            "            if (!ZimboOnlineWorldSpawnDirector." +
            "IsWaiting(this))\n" +
            "            {\n" +
            "                state.LastPosition = transform.position;\n" +
            "                state.HasPosition = true;\n" +
            "                if (ZimboOnlineWorldPlayerPositionStore.Instance)\n" +
            "                    ZimboOnlineWorldPlayerPositionStore.Instance." +
            "RecordServerPosition(\n" +
            "                        serverSessionToken, transform.position);\n" +
            "            }\n" +
            "            state.ActivePlayer = null;\n" +
            "            if (ZimboOnlineWorldPlayerPositionStore.Instance)\n" +
            "                ZimboOnlineWorldPlayerPositionStore.Instance." +
            "SaveDisconnect();"
        );

        source = ReplaceUnique(
            source,
            "        serverSessionToken = null;\n\n" +
            "        serverMove = Vector3.zero;",
            "        ZimboOnlineWorldSpawnDirector." +
            "ForgetPlayer(this);\n" +
            "        serverSessionToken = null;\n\n" +
            "        serverMove = Vector3.zero;"
        );

        return source;
    }

    private static string ReplaceUnique(
        string source,
        string original,
        string replacement)
    {
        int a = source.IndexOf(
            original,
            StringComparison.Ordinal
        );

        if (a < 0 ||
            source.IndexOf(
                original,
                a + 1,
                StringComparison.Ordinal
            ) >= 0)
        {
            throw new InvalidOperationException(
                "Source gốc không khớp hoặc mẫu xuất hiện " +
                "nhiều lần:\n" + original
            );
        }

        return
            source.Substring(0, a) +
            replacement +
            source.Substring(a + original.Length);
    }

    private static string Normalize(string text)
    {
        return text
            .Replace("\r\n", "\n")
            .Replace('\r', '\n');
    }
}
#endif
