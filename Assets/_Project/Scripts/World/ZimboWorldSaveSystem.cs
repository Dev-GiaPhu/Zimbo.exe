
using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

/// <summary>
/// Hợp đồng dữ liệu cho các hệ thống được lưu theo World.
/// SaveKey phải ổn định và duy nhất trong World.
/// </summary>
public interface IZimboWorldSaveParticipant
{
    string SaveKey { get; }
    string CaptureWorldState();
    void ApplyWorldState(string json);
    void InitializeForNewWorld();
}

[Serializable]
public class ZimboWorldSaveEntry
{
    public string key;
    public string json;
}

[Serializable]
public class ZimboWorldSaveDocument
{
    public int version = 1;
    public string worldId;
    public string worldName;
    public int worldSeed;
    public string createdUtc;
    public string lastSavedUtc;

    public List<ZimboWorldSaveEntry> entries =
        new List<ZimboWorldSaveEntry>();
}

[Serializable]
public class ZimboWorldInfo
{
    public string worldId;
    public string worldName;
    public int worldSeed;
    public string lastSavedUtc;
}

/// <summary>
/// Quản lý lưu trữ nhiều World độc lập.
///
/// Mỗi World có ID, Seed và file Save riêng.
/// Khi Save, giữ lại một bản dự phòng hợp lệ.
/// Khi đổi World, bảo vệ trạng thái World trước đó.
///
/// Không điều khiển Player, Weapon hoặc Zimbo.
/// </summary>
[DefaultExecutionOrder(-10000)]
[DisallowMultipleComponent]
public class ZimboWorldSaveSystem : MonoBehaviour
{
    public static ZimboWorldSaveSystem Instance
    {
        get;
        private set;
    }

    private const int SaveVersion = 1;

    private const string SelectedWorldPrefKey =
        "Zimbo.ActiveWorldId.V1";

    [Header("1. Tự động lưu")]

    [Tooltip(
        "Bật để hệ thống tự lưu World theo chu kỳ.\n" +
        "AutoSave sử dụng dữ liệu gameplay thật.\n" +
        "Không lưu nếu World đang chuyển hoặc dữ liệu bị lỗi."
    )]
    [SerializeField]
    private bool enableAutoSave = true;

    [Tooltip(
        "Thời gian giữa các lần AutoSave.\n" +
        "Đơn vị: giây thực.\n" +
        "Mặc định 120 giây = 2 phút.\n" +
        "Chỉ nhận giá trị lớn hơn 0.\n" +
        "Không phụ thuộc tốc độ World Time."
    )]
    [SerializeField]
    private float autoSaveIntervalSeconds = 120f;

    [Tooltip(
        "Bật để lưu khi ứng dụng thoát hoặc chuyển xuống nền.\n" +
        "Không tự ghi đè dữ liệu nếu Save bị đánh dấu lỗi."
    )]
    [SerializeField]
    private bool saveOnExit = true;

    [Header("2. Nhật ký")]

    [Tooltip(
        "Bật thông báo tạo, tải và lưu World trong Console.\n" +
        "Dùng khi kiểm thử hệ thống Save.\n" +
        "Không tạo thông báo liên tục mỗi frame."
    )]
    [SerializeField]
    private bool logSaveOperations = false;

    private readonly Dictionary<string, IZimboWorldSaveParticipant>
        participants =
        new Dictionary<string, IZimboWorldSaveParticipant>();

    private readonly Dictionary<string, string> storedStates =
        new Dictionary<string, string>();

    private ZimboWorldSaveDocument currentDocument;

    private string worldsDirectory;

    private float autoSaveTimer;
    private bool isReady;
    private bool saveBlocked;
    private bool isSwitchingWorld;

    private bool readOnlyNetworkClientMode;

    public void EnterReadOnlyNetworkClientMode()
    {
        Unity.Netcode.NetworkManager network = Unity.Netcode.NetworkManager.Singleton;
        if (!network || !network.IsListening || network.IsServer)
            return;
        readOnlyNetworkClientMode = true;
        enabled = false;
    }

    public bool IsReady => isReady && !saveBlocked;

    public string WorldId =>
        currentDocument != null
            ? currentDocument.worldId
            : string.Empty;

    public string WorldName =>
        currentDocument != null
            ? currentDocument.worldName
            : string.Empty;

    public int WorldSeed =>
        currentDocument != null
            ? currentDocument.worldSeed
            : 0;

    public string WorldsDirectory => worldsDirectory;

    public event Action WorldLoaded;
    public event Action WorldSaved;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Debug.LogError(
                "[Zimbo Save] Có SaveSystem trùng.",
                this
            );

            Destroy(gameObject);
            return;
        }

        Instance = this;
        DontDestroyOnLoad(gameObject);

        worldsDirectory = Path.Combine(
            Application.persistentDataPath,
            "Zimbo",
            "Worlds"
        );

        try
        {
            Directory.CreateDirectory(worldsDirectory);
            InitializeWorldStorage();
        }
        catch (Exception exception)
        {
            BlockSaving(
                "Không khởi tạo được thư mục World.",
                exception
            );
        }
    }

    private void Start()
    {
        if (!IsReady)
            return;

        // Tự tìm các hệ thống có hỗ trợ Save trong Scene.
        // Component được tạo sau có thể đăng ký thủ công.
        MonoBehaviour[] behaviours =
            FindObjectsByType<MonoBehaviour>(
                FindObjectsInactive.Include,
                FindObjectsSortMode.None
            );

        foreach (MonoBehaviour behaviour in behaviours)
        {
            if (behaviour is IZimboWorldSaveParticipant participant)
            {
                Register(participant);
            }
        }

        if (IsReady)
            SaveNow();
    }

    private void Update()
    {
        if (!IsReady || !enableAutoSave || isSwitchingWorld)
            return;

        if (autoSaveIntervalSeconds <= 0f)
            return;

        autoSaveTimer += Time.unscaledDeltaTime;

        if (autoSaveTimer >= autoSaveIntervalSeconds)
        {
            if (SaveNow())
                autoSaveTimer = 0f;
        }
    }

    private static int GenerateSeed()
    {
        byte[] bytes = Guid.NewGuid().ToByteArray();
        int value = BitConverter.ToInt32(bytes, 0);

        return value == 0 ? 1 : value;
    }

    private string GetWorldPath(string worldId)
    {
        if (!Guid.TryParseExact(worldId, "N", out _))
        {
            throw new ArgumentException(
                "World ID không hợp lệ."
            );
        }

        return Path.Combine(
            worldsDirectory,
            worldId + ".json"
        );
    }

    private static string GetBackupPath(string primary)
    {
        return primary.Substring(0, primary.Length - 5) +
               ".backup.json";
    }

    private void InitializeWorldStorage()
    {
        string selectedId = PlayerPrefs.GetString(
            SelectedWorldPrefKey,
            string.Empty
        );

        if (!string.IsNullOrEmpty(selectedId))
        {
            if (TryLoadWorldDocument(selectedId, out var selected))
            {
                SetDocumentInMemory(selected);
                CommitWorldSelection(selected.worldId);
                isReady = true;
                return;
            }

            BlockSaving(
                "World đã chọn bị lỗi và không có bản " +
                "dự phòng đọc được. Không tạo World mới.",
                null
            );
            return;
        }

        List<ZimboWorldInfo> existing = GetWorlds();

        if (existing.Count > 0)
        {
            if (TryLoadWorldDocument(
                existing[0].worldId,
                out var latest))
            {
                SetDocumentInMemory(latest);
                CommitWorldSelection(latest.worldId);
                isReady = true;
                return;
            }
        }

        // Nếu có file Save nhưng không đọc được,
        // không tự khởi tạo World và ghi đè dữ liệu.
        if (Directory.GetFiles(
            worldsDirectory,
            "*.json").Length > 0)
        {
            BlockSaving(
                "Có dữ liệu World nhưng không đọc được. " +
                "Kiểm tra file trước khi tiếp tục.",
                null
            );
            return;
        }

        CreateNewWorld("World 1");
    }

    private static bool TryReadFile(
        string path,
        string expectedId,
        out ZimboWorldSaveDocument document)
    {
        document = null;

        if (!File.Exists(path))
            return false;

        try
        {
            ZimboWorldSaveDocument loaded =
                JsonUtility.FromJson<ZimboWorldSaveDocument>(
                    File.ReadAllText(path)
                );

            if (loaded == null ||
                loaded.version != SaveVersion ||
                loaded.worldId != expectedId ||
                !Guid.TryParseExact(loaded.worldId, "N", out _) ||
                loaded.worldSeed == 0 ||
                loaded.entries == null)
            {
                return false;
            }

            HashSet<string> keys = new HashSet<string>();

            foreach (ZimboWorldSaveEntry entry in loaded.entries)
            {
                if (entry == null ||
                    string.IsNullOrWhiteSpace(entry.key) ||
                    entry.json == null ||
                    !keys.Add(entry.key))
                {
                    return false;
                }
            }

            document = loaded;
            return true;
        }
        catch (Exception exception)
        {
            Debug.LogWarning(
                "[Zimbo Save] Không đọc được file: " +
                path + "\n" + exception.Message
            );

            return false;
        }
    }

    private bool TryLoadWorldDocument(
        string worldId,
        out ZimboWorldSaveDocument document)
    {
        document = null;

        if (!Guid.TryParseExact(worldId, "N", out _))
            return false;

        string path = GetWorldPath(worldId);

        // Ưu tiên bản chính hợp lệ.
        if (TryReadFile(path, worldId, out document))
            return true;

        // Chỉ dùng backup khi bản chính không hợp lệ.
        bool restored = TryReadFile(
            GetBackupPath(path),
            worldId,
            out document
        );

        if (restored)
        {
            Debug.LogWarning(
                "[Zimbo Save] Đã sử dụng bản dự phòng: " +
                worldId
            );
        }

        return restored;
    }

    /// <summary>
    /// Ghi file an toàn. Không bao giờ dùng primary bị lỗi
    /// làm nguồn ghi đè backup hợp lệ.
    /// </summary>
    private void WriteDocument(
        ZimboWorldSaveDocument document)
    {
        string path = GetWorldPath(document.worldId);
        string backup = GetBackupPath(path);
        string temporary = path + ".tmp";

        string json = JsonUtility.ToJson(document, true);

        File.WriteAllText(temporary, json);

        if (!TryReadFile(
            temporary,
            document.worldId,
            out _))
        {
            throw new IOException(
                "File Save tạm không hợp lệ."
            );
        }

        if (!File.Exists(path))
        {
            // Nếu đã có backup từ lượt trước, giữ nguyên.
            File.Move(temporary, path);

            if (!File.Exists(backup))
                File.Copy(path, backup);

            return;
        }

        bool primaryIsValid = TryReadFile(
            path,
            document.worldId,
            out _
        );

        if (!primaryIsValid)
        {
            // Bản chính hỏng: giữ nguyên backup.
            // Chuyển file hỏng sang tên riêng để điều tra.
            // Tuyệt đối không File.Replace ở trường hợp này.
            string corruptedPath =
                path + ".corrupt-" +
                DateTime.UtcNow.ToString(
                    "yyyyMMddHHmmssfff"
                ) +
                "-" + Guid.NewGuid().ToString("N");

            File.Move(path, corruptedPath);
            File.Move(temporary, path);

            if (!File.Exists(backup))
                File.Copy(path, backup);

            return;
        }

        try
        {
            // Bản chính hợp lệ: thay file nguyên tử nếu
            // hệ điều hành hỗ trợ. Primary cũ thành backup.
            File.Replace(temporary, path, backup);
        }
        catch (PlatformNotSupportedException)
        {
            FallbackReplace(path, backup, temporary);
        }
        catch (NotSupportedException)
        {
            FallbackReplace(path, backup, temporary);
        }

        if (!TryReadFile(path, document.worldId, out _))
        {
            throw new IOException(
                "File Save chính bị lỗi sau khi ghi."
            );
        }
    }

    private static void FallbackReplace(
        string path,
        string backup,
        string temporary)
    {
        // Chỉ được gọi sau khi primary đã được xác thực.
        // Lưu primary hợp lệ thành backup trước khi thay.
        File.Copy(path, backup, true);

        string rollbackPath =
            path + ".previous-" + Guid.NewGuid().ToString("N");

        File.Move(path, rollbackPath);

        try
        {
            File.Move(temporary, path);
        }
        catch
        {
            // Khôi phục primary cũ nếu thao tác thay thất bại.
            if (!File.Exists(path) &&
                File.Exists(rollbackPath))
            {
                File.Move(rollbackPath, path);
            }

            throw;
        }

        if (File.Exists(rollbackPath))
            File.Delete(rollbackPath);
    }

    private void SetDocumentInMemory(
        ZimboWorldSaveDocument document)
    {
        currentDocument = document;

        storedStates.Clear();

        foreach (ZimboWorldSaveEntry entry in document.entries)
            storedStates.Add(entry.key, entry.json);
    }

    private static void CommitWorldSelection(string worldId)
    {
        PlayerPrefs.SetString(
            SelectedWorldPrefKey,
            worldId
        );

        PlayerPrefs.Save();
    }

    private ZimboWorldSaveDocument CaptureDocument()
    {
        Dictionary<string, string> snapshot =
            new Dictionary<string, string>(storedStates);

        foreach (var pair in participants)
        {
            if (pair.Value is UnityEngine.Object unityObject &&
                unityObject == null)
            {
                throw new InvalidOperationException(
                    "Component Save đã bị Destroy: " + pair.Key
                );
            }

            string json = pair.Value.CaptureWorldState();

            if (json == null)
            {
                throw new InvalidDataException(
                    "Snapshot null: " + pair.Key
                );
            }

            snapshot[pair.Key] = json;
        }

        ZimboWorldSaveDocument document =
            new ZimboWorldSaveDocument
            {
                version = SaveVersion,
                worldId = WorldId,
                worldName = WorldName,
                worldSeed = WorldSeed,
                createdUtc = currentDocument.createdUtc,
                lastSavedUtc = DateTime.UtcNow.ToString("O")
            };

        foreach (var pair in snapshot)
        {
            document.entries.Add(new ZimboWorldSaveEntry
            {
                key = pair.Key,
                json = pair.Value
            });
        }

        return document;
    }

    public bool SaveNow()
    {
        if (readOnlyNetworkClientMode)
            return false;

        if (!IsReady || isSwitchingWorld)
            return false;

        try
        {
            ZimboWorldSaveDocument document =
                CaptureDocument();

            WriteDocument(document);
            SetDocumentInMemory(document);

            autoSaveTimer = 0f;

            if (logSaveOperations)
            {
                Debug.Log(
                    "[Zimbo Save] Đã lưu World: " + WorldName
                );
            }

            WorldSaved?.Invoke();
            return true;
        }
        catch (Exception exception)
        {
            Debug.LogError(
                "[Zimbo Save] Lưu World thất bại:\n" +
                exception
            );

            return false;
        }
    }

    /// <summary>
    /// Chuyển World có khả năng hoàn tác trong bộ nhớ
    /// nếu bất kỳ participant nào áp dụng dữ liệu lỗi.
    /// </summary>
    private bool SwitchToDocument(
        ZimboWorldSaveDocument target,
        bool newWorld)
    {
        if (isSwitchingWorld || saveBlocked)
            return false;

        ZimboWorldSaveDocument previous = currentDocument;

        Dictionary<string, string> previousStates =
            new Dictionary<string, string>(storedStates);

        bool previousReady = isReady;
        bool rollbackFailed = false;
        bool success = false;

        isSwitchingWorld = true;

        try
        {
            SetDocumentInMemory(target);
            isReady = true;

            foreach (var pair in participants)
            {
                if (storedStates.TryGetValue(
                    pair.Key,
                    out string json))
                {
                    pair.Value.ApplyWorldState(json);
                }
                else
                {
                    pair.Value.InitializeForNewWorld();
                }
            }

            // World mới cần snapshot sau khi các component
            // đã khởi tạo, không lưu trạng thái giả/rỗng.
            if (newWorld)
            {
                ZimboWorldSaveDocument initial =
                    CaptureDocument();

                WriteDocument(initial);
                SetDocumentInMemory(initial);
            }

            CommitWorldSelection(target.worldId);

            autoSaveTimer = 0f;
            success = true;
        }
        catch (Exception exception)
        {
            Debug.LogError(
                "[Zimbo Save] Chuyển World thất bại:\n" +
                exception
            );

            // Khôi phục cả dữ liệu manager và participant.
            currentDocument = previous;
            storedStates.Clear();

            foreach (var pair in previousStates)
                storedStates.Add(pair.Key, pair.Value);

            isReady = previousReady;

            if (previous != null)
            {
                foreach (var pair in participants)
                {
                    try
                    {
                        if (previousStates.TryGetValue(
                            pair.Key,
                            out string original))
                        {
                            pair.Value.ApplyWorldState(original);
                        }
                        else
                        {
                            pair.Value.InitializeForNewWorld();
                        }
                    }
                    catch (Exception restoreException)
                    {
                        rollbackFailed = true;

                        Debug.LogError(
                            "[Zimbo Save] Không thể phục hồi " +
                            pair.Key + ":\n" + restoreException
                        );
                    }
                }
            }
            else
            {
                rollbackFailed = true;
            }
        }
        finally
        {
            isSwitchingWorld = false;
        }

        if (rollbackFailed)
        {
            BlockSaving(
                "Phục hồi World sau lỗi không thành công. " +
                "Dừng ghi để bảo vệ dữ liệu.",
                null
            );
        }

        if (success)
        {
            if (logSaveOperations)
            {
                Debug.Log(
                    "[Zimbo Save] Đã chuyển World: " + WorldName
                );
            }

            WorldLoaded?.Invoke();
        }

        return success;
    }

    public bool CreateNewWorld(string name)
    {
        if (saveBlocked || isSwitchingWorld)
            return false;

        if (currentDocument != null && !SaveNow())
            return false;

        string newId = Guid.NewGuid().ToString("N");

        ZimboWorldSaveDocument document =
            new ZimboWorldSaveDocument
            {
                version = SaveVersion,
                worldId = newId,
                worldName = string.IsNullOrWhiteSpace(name)
                    ? "New World"
                    : name.Trim(),
                worldSeed = GenerateSeed(),
                createdUtc = DateTime.UtcNow.ToString("O"),
                lastSavedUtc = DateTime.UtcNow.ToString("O")
            };

        return SwitchToDocument(document, true);
    }

    public bool LoadWorld(string worldId)
    {
        if (!IsReady || isSwitchingWorld)
            return false;

        if (worldId == WorldId)
            return true;

        if (!TryLoadWorldDocument(worldId, out var target))
            return false;

        if (!SaveNow())
            return false;

        return SwitchToDocument(target, false);
    }

    public List<ZimboWorldInfo> GetWorlds()
    {
        List<ZimboWorldInfo> result =
            new List<ZimboWorldInfo>();

        if (string.IsNullOrEmpty(worldsDirectory) ||
            !Directory.Exists(worldsDirectory))
        {
            return result;
        }

        HashSet<string> visited = new HashSet<string>();

        foreach (string path in Directory.GetFiles(
            worldsDirectory,
            "*.json"))
        {
            string filename = Path.GetFileName(path);
            string id;

            if (filename.EndsWith(
                ".backup.json",
                StringComparison.OrdinalIgnoreCase))
            {
                id = filename.Substring(
                    0,
                    filename.Length - ".backup.json".Length
                );
            }
            else if (filename.EndsWith(
                ".json",
                StringComparison.OrdinalIgnoreCase) &&
                !filename.EndsWith(
                    ".tmp.json",
                    StringComparison.OrdinalIgnoreCase))
            {
                id = Path.GetFileNameWithoutExtension(filename);
            }
            else
            {
                continue;
            }

            if (!Guid.TryParseExact(id, "N", out _) ||
                !visited.Add(id))
            {
                continue;
            }

            if (!TryLoadWorldDocument(id, out var document))
                continue;

            result.Add(new ZimboWorldInfo
            {
                worldId = document.worldId,
                worldName = document.worldName,
                worldSeed = document.worldSeed,
                lastSavedUtc = document.lastSavedUtc
            });
        }

        result.Sort((a, b) =>
            string.CompareOrdinal(
                b.lastSavedUtc,
                a.lastSavedUtc
            )
        );

        return result;
    }

    public bool DeleteWorld(string worldId)
    {
        if (!IsReady ||
            worldId == WorldId ||
            !Guid.TryParseExact(worldId, "N", out _))
        {
            return false;
        }

        try
        {
            string path = GetWorldPath(worldId);
            string backup = GetBackupPath(path);

            if (File.Exists(path))
                File.Delete(path);

            if (File.Exists(backup))
                File.Delete(backup);

            return true;
        }
        catch (Exception exception)
        {
            Debug.LogError(
                "[Zimbo Save] Xóa World thất bại:\n" +
                exception
            );

            return false;
        }
    }

    public bool Register(IZimboWorldSaveParticipant participant)
    {
        if (!IsReady || participant == null || isSwitchingWorld)
            return false;

        string key = participant.SaveKey;

        if (string.IsNullOrWhiteSpace(key))
            return false;

        if (participants.TryGetValue(key, out var existing))
        {
            if (ReferenceEquals(existing, participant))
                return true;

            BlockSaving(
                "Trùng SaveKey: " + key,
                null
            );
            return false;
        }

        participants.Add(key, participant);

        try
        {
            if (storedStates.TryGetValue(key, out string json))
                participant.ApplyWorldState(json);
            else
                participant.InitializeForNewWorld();

            return true;
        }
        catch (Exception exception)
        {
            participants.Remove(key);

            BlockSaving(
                "Không áp dụng được SaveKey: " + key,
                exception
            );

            return false;
        }
    }

    public void Unregister(IZimboWorldSaveParticipant participant)
    {
        if (participant == null)
            return;

        string key = participant.SaveKey;

        if (!participants.TryGetValue(key, out var existing) ||
            !ReferenceEquals(existing, participant))
        {
            return;
        }

        if (IsReady && !isSwitchingWorld)
        {
            try
            {
                string json = participant.CaptureWorldState();

                if (json == null)
                {
                    throw new InvalidDataException(
                        "Snapshot null."
                    );
                }

                storedStates[key] = json;
            }
            catch (Exception exception)
            {
                BlockSaving(
                    "Không lưu được dữ liệu Unregister: " + key,
                    exception
                );
            }
        }

        participants.Remove(key);
    }

    private void BlockSaving(
        string message,
        Exception exception)
    {
        saveBlocked = true;
        isReady = false;

        Debug.LogError(
            "[Zimbo Save] " + message +
            (exception != null
                ? "\n" + exception
                : "\nĐã dừng ghi để tránh mất dữ liệu."),
            this
        );
    }

    private void OnApplicationPause(bool paused)
    {
        if (paused && saveOnExit)
            SaveNow();
    }

    private void OnApplicationQuit()
    {
        if (saveOnExit)
            SaveNow();
    }

    private void OnDestroy()
    {
        if (Instance == this)
            Instance = null;
    }
}
