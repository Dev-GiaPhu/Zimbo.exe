
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;

/// <summary>
/// Hợp đồng lưu dữ liệu của một hệ thống thuộc World.
/// SaveKey phải duy nhất và ổn định giữa các lần chạy game.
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
/// Quản lý danh sách World, Seed, lưu/tải dữ liệu
/// và trạng thái của các gameplay system.
///
/// Mỗi World có một file JSON độc lập.
/// Các hệ thống có thể đăng ký bằng SaveKey.
///
/// Script không tạo World GameObject, không Spawn Player
/// và không thay đổi gameplay các component cũ.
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

    [Header("1. AutoSave")]

    [Tooltip(
        "Bật để tự lưu trạng thái World sau mỗi khoảng thời gian.\n" +
        "Chỉ lưu nếu World đã được khởi tạo hợp lệ.\n" +
        "Không thay đổi tốc độ thời gian World."
    )]
    [SerializeField]
    private bool enableAutoSave = true;

    [Tooltip(
        "Khoảng thời gian giữa hai AutoSave, tính bằng giây thực.\n" +
        "Ví dụ: 120 = 2 phút.\n" +
        "Giá trị phải lớn hơn 0.\n" +
        "Dùng thời gian thực, không bị tăng tốc theo World Time."
    )]
    [SerializeField]
    private float autoSaveIntervalSeconds = 120f;

    [Tooltip(
        "Bật để lưu khi ứng dụng thoát hoặc chuyển xuống nền.\n" +
        "Không thay thế cho thao tác Manual Save.\n" +
        "Không tự tạo World mới khi Save cũ bị lỗi."
    )]
    [SerializeField]
    private bool saveOnExit = true;

    [Header("2. Debug")]

    [Tooltip(
        "Bật để ghi log khi tạo, chọn, tải và lưu World.\n" +
        "Không ghi log mỗi frame.\n" +
        "Tắt khi không cần kiểm tra hệ thống."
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
                "[Zimbo Save] Phát hiện SaveSystem trùng.",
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
                "Không khởi tạo được dữ liệu World.",
                exception
            );
        }
    }

    private void Start()
    {
        if (!IsReady)
            return;

        // Đăng ký mọi component có khả năng lưu.
        // Hệ thống xuất hiện sau có thể tự Register.
        MonoBehaviour[] behaviours =
            FindObjectsByType<MonoBehaviour>(
                FindObjectsInactive.Include,
                FindObjectsSortMode.None
            );

        foreach (MonoBehaviour behaviour in behaviours)
        {
            if (behaviour is IZimboWorldSaveParticipant participant)
                Register(participant);
        }

        if (IsReady)
            SaveNow();
    }

    private void Update()
    {
        if (!IsReady || !enableAutoSave)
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

    private string GetWorldPath(string worldId)
    {
        // Chỉ GUID hợp lệ được tạo thành đường dẫn.
        // Ngăn đường dẫn tùy ý hoặc trùng tên file.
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

    private static int GenerateSeed()
    {
        // Không thay đổi UnityEngine.Random.state,
        // tránh ảnh hưởng các thuật toán gameplay khác.
        byte[] bytes = Guid.NewGuid().ToByteArray();
        int value = BitConverter.ToInt32(bytes, 0);

        return value == 0 ? 1 : value;
    }

    private void InitializeWorldStorage()
    {
        string selectedWorldId =
            PlayerPrefs.GetString(
                SelectedWorldPrefKey,
                string.Empty
            );

        if (!string.IsNullOrEmpty(selectedWorldId))
        {
            if (TryLoadWorldDocument(
                selectedWorldId,
                out ZimboWorldSaveDocument selected))
            {
                ActivateDocument(selected);
                return;
            }

            // Có Save nhưng bị lỗi: không tự tạo World mới.
            BlockSaving(
                "Không thể tải World đã chọn. " +
                "Hãy kiểm tra Save và bản dự phòng.",
                null
            );

            return;
        }

        string[] existingFiles =
            Directory.GetFiles(
                worldsDirectory,
                "*.json",
                SearchOption.TopDirectoryOnly
            )
            .Where(path =>
                !path.EndsWith(
                    ".backup.json",
                    StringComparison.OrdinalIgnoreCase
                ) &&
                !path.EndsWith(
                    ".tmp.json",
                    StringComparison.OrdinalIgnoreCase
                )
            )
            .ToArray();

        if (existingFiles.Length > 0)
        {
            // Không tự chọn một World bất kỳ.
            // Nếu không có lựa chọn lưu, ưu tiên World
            // hợp lệ được lưu gần đây nhất.
            ZimboWorldSaveDocument latest = null;

            foreach (string file in existingFiles)
            {
                string id =
                    Path.GetFileNameWithoutExtension(file);

                if (!TryLoadWorldDocument(id, out var candidate))
                    continue;

                if (latest == null ||
                    string.CompareOrdinal(
                        candidate.lastSavedUtc,
                        latest.lastSavedUtc
                    ) > 0)
                {
                    latest = candidate;
                }
            }

            if (latest != null)
            {
                ActivateDocument(latest);
                return;
            }

            BlockSaving(
                "Có dữ liệu World cũ nhưng không đọc được. " +
                "Không tự tạo World mới để tránh mất dữ liệu.",
                null
            );

            return;
        }

        // Chỉ lần đầu, khi chưa từng có World, mới
        // tạo một World khởi đầu tự động.
        CreateNewWorld("World 1");
    }

    private static void ValidateDocument(
        ZimboWorldSaveDocument document,
        string expectedId)
    {
        if (document == null ||
            document.version != SaveVersion ||
            document.entries == null ||
            document.worldSeed == 0 ||
            document.worldId != expectedId ||
            !Guid.TryParseExact(document.worldId, "N", out _))
        {
            throw new InvalidDataException(
                "Header Save không hợp lệ."
            );
        }

        HashSet<string> usedKeys = new HashSet<string>();

        foreach (ZimboWorldSaveEntry entry in document.entries)
        {
            if (entry == null ||
                string.IsNullOrWhiteSpace(entry.key) ||
                entry.json == null ||
                !usedKeys.Add(entry.key))
            {
                throw new InvalidDataException(
                    "Dữ liệu Save có SaveKey trùng hoặc bị lỗi."
                );
            }
        }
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
            string json = File.ReadAllText(path);

            ZimboWorldSaveDocument result =
                JsonUtility.FromJson<ZimboWorldSaveDocument>(json);

            ValidateDocument(result, expectedId);

            document = result;
            return true;
        }
        catch (Exception exception)
        {
            Debug.LogWarning(
                "[Zimbo Save] Không đọc được " +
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

        string path;

        try
        {
            path = GetWorldPath(worldId);
        }
        catch
        {
            return false;
        }

        if (TryReadFile(path, worldId, out document))
            return true;

        return TryReadFile(
            GetBackupPath(path),
            worldId,
            out document
        );
    }

    private static string GetBackupPath(string path)
    {
        return path.Substring(0, path.Length - 5) +
               ".backup.json";
    }

    private static void WriteDocument(
        string path,
        ZimboWorldSaveDocument document)
    {
        string backupPath = GetBackupPath(path);
        string temporaryPath =
            path.Substring(0, path.Length - 5) +
            ".tmp.json";

        string json = JsonUtility.ToJson(document, true);

        // Đầu tiên ghi ra file tạm.
        // Không đụng đến file Save đang hoạt động
        // nếu chuyển đổi JSON thất bại.
        File.WriteAllText(temporaryPath, json);

        if (!TryReadFile(
            temporaryPath,
            document.worldId,
            out _))
        {
            throw new IOException(
                "File Save tạm không vượt qua xác thực."
            );
        }

        if (File.Exists(path))
        {
            try
            {
                // Hệ điều hành hỗ trợ thay file nguyên tử:
                // Save cũ được chuyển thành backup.
                File.Replace(
                    temporaryPath,
                    path,
                    backupPath
                );

                return;
            }
            catch (PlatformNotSupportedException)
            {
                // Sử dụng cơ chế dự phòng bên dưới.
            }

            // Chỉ cập nhật backup khi file chính hợp lệ.
            if (TryReadFile(
                path,
                document.worldId,
                out _))
            {
                File.Copy(path, backupPath, true);
            }
            else if (!File.Exists(backupPath))
            {
                throw new IOException(
                    "Save chính bị lỗi và không có backup."
                );
            }

            // Backup còn tồn tại trước khi thay file chính.
            File.Delete(path);
            File.Move(temporaryPath, path);
        }
        else
        {
            File.Move(temporaryPath, path);
            File.Copy(path, backupPath, true);
        }
    }

    private void ActivateDocument(ZimboWorldSaveDocument document)
    {
        currentDocument = document;

        storedStates.Clear();

        foreach (ZimboWorldSaveEntry entry in document.entries)
            storedStates.Add(entry.key, entry.json);

        isReady = true;
        saveBlocked = false;
        autoSaveTimer = 0f;

        PlayerPrefs.SetString(
            SelectedWorldPrefKey,
            document.worldId
        );
        PlayerPrefs.Save();

        if (logSaveOperations)
        {
            Debug.Log(
                "[Zimbo Save] World: " +
                document.worldName +
                " | ID: " + document.worldId +
                " | Seed: " + document.worldSeed
            );
        }
    }

    /// <summary>
    /// Tạo một World hoàn toàn độc lập.
    /// Có thể gọi từ menu tạo World trong tương lai.
    /// Không được gọi khi đang có World active
    /// mà chưa lưu được trạng thái cũ.
    /// </summary>
    public bool CreateNewWorld(string name)
    {
        if (isSwitchingWorld)
            return false;

        if (saveBlocked)
            return false;

        if (currentDocument != null && !SaveNow())
            return false;

        isSwitchingWorld = true;

        try
        {
            string id = Guid.NewGuid().ToString("N");

            ZimboWorldSaveDocument document =
                new ZimboWorldSaveDocument
                {
                    version = SaveVersion,
                    worldId = id,
                    worldName =
                        string.IsNullOrWhiteSpace(name)
                            ? "New World"
                            : name.Trim(),
                    worldSeed = GenerateSeed(),
                    createdUtc = DateTime.UtcNow.ToString("O"),
                    lastSavedUtc = DateTime.UtcNow.ToString("O")
                };

            // Tạo file trước rồi mới chuyển World đang chạy.
            string path = GetWorldPath(id);
            WriteDocument(path, document);

            ActivateDocument(document);

            foreach (var pair in participants)
                pair.Value.InitializeForNewWorld();

            isSwitchingWorld = false;

            if (!SaveNow())
                return false;

            WorldLoaded?.Invoke();
            return true;
        }
        catch (Exception exception)
        {
            BlockSaving(
                "Tạo World mới thất bại.",
                exception
            );

            return false;
        }
        finally
        {
            isSwitchingWorld = false;
        }
    }

    /// <summary>
    /// Tải World bằng ID. Chỉ chuyển khi dữ liệu nguồn
    /// đọc được và Save của World hiện tại thành công.
    /// </summary>
    public bool LoadWorld(string worldId)
    {
        if (!IsReady || isSwitchingWorld)
            return false;

        if (worldId == WorldId)
            return true;

        if (!TryLoadWorldDocument(worldId, out var document))
            return false;

        if (!SaveNow())
            return false;

        isSwitchingWorld = true;

        try
        {
            ActivateDocument(document);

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

            WorldLoaded?.Invoke();
            return true;
        }
        catch (Exception exception)
        {
            BlockSaving(
                "Không áp dụng được World vừa tải.",
                exception
            );

            return false;
        }
        finally
        {
            isSwitchingWorld = false;
        }
    }

    public List<ZimboWorldInfo> GetWorlds()
    {
        List<ZimboWorldInfo> result =
            new List<ZimboWorldInfo>();

        if (!Directory.Exists(worldsDirectory))
            return result;

        string[] paths =
            Directory.GetFiles(
                worldsDirectory,
                "*.json"
            );

        foreach (string path in paths)
        {
            if (path.EndsWith(
                ".backup.json",
                StringComparison.OrdinalIgnoreCase
            ) ||
                path.EndsWith(
                ".tmp.json",
                StringComparison.OrdinalIgnoreCase
            ))
            {
                continue;
            }

            string id =
                Path.GetFileNameWithoutExtension(path);

            if (TryLoadWorldDocument(id, out var document))
            {
                result.Add(new ZimboWorldInfo
                {
                    worldId = document.worldId,
                    worldName = document.worldName,
                    worldSeed = document.worldSeed,
                    lastSavedUtc = document.lastSavedUtc
                });
            }
        }

        result.Sort((a, b) =>
            string.CompareOrdinal(
                b.lastSavedUtc,
                a.lastSavedUtc
            )
        );

        return result;
    }

    /// <summary>
    /// Xóa một World không đang hoạt động.
    /// Không xóa World active để tránh làm các component
    /// tiếp tục chơi trên trạng thái đã bị xóa.
    /// World Reset về sau phải chuyển World trước khi xóa.
    /// </summary>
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
                "[Zimbo Save] Không thể xóa World: " +
                exception
            );

            return false;
        }
    }

    public bool Register(IZimboWorldSaveParticipant participant)
    {
        if (!IsReady || participant == null)
            return false;

        string key = participant.SaveKey;

        if (string.IsNullOrWhiteSpace(key))
            return false;

        if (participants.TryGetValue(key, out var existing))
            return ReferenceEquals(existing, participant);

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
                "Lỗi khôi phục dữ liệu: " + key,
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
                    throw new InvalidDataException(
                        "Snapshot trả về null."
                    );

                storedStates[key] = json;
            }
            catch (Exception exception)
            {
                BlockSaving(
                    "Không lưu được dữ liệu Unregister.",
                    exception
                );

                return;
            }
        }

        participants.Remove(key);
    }

    public bool SaveNow()
    {
        if (!IsReady || isSwitchingWorld)
            return false;

        try
        {
            Dictionary<string, string> snapshot =
                new Dictionary<string, string>(storedStates);

            foreach (var pair in participants)
            {
                string json =
                    pair.Value.CaptureWorldState();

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
                document.entries.Add(
                    new ZimboWorldSaveEntry
                    {
                        key = pair.Key,
                        json = pair.Value
                    }
                );
            }

            WriteDocument(
                GetWorldPath(WorldId),
                document
            );

            currentDocument = document;

            storedStates.Clear();

            foreach (var pair in snapshot)
                storedStates.Add(pair.Key, pair.Value);

            if (logSaveOperations)
                Debug.Log("[Zimbo Save] Save thành công.");

            WorldSaved?.Invoke();
            return true;
        }
        catch (Exception exception)
        {
            Debug.LogError(
                "[Zimbo Save] Save thất bại:\n" +
                exception
            );

            return false;
        }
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
                : "\nKhông ghi đè Save cũ."),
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
