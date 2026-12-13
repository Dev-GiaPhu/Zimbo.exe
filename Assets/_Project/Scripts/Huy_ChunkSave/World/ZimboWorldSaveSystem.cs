using System;
using System.Collections.Generic;
using System.IO;
using Unity.Netcode;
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
/// Trong Scene Online, trì hoãn khởi tạo lưu trữ
/// cho đến khi xác định vai trò Server hoặc Client.
///
/// Dedicated Server quản lý dữ liệu gameplay.
/// Client không đọc, tạo, sửa hoặc xóa World Save.
///
/// Giữ khả năng tương thích với các Scene Offline
/// và các Save Participant hiện có.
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

    // Giữ khóa cũ để tương thích với World Offline.
    private const string SelectedWorldPrefKey =
        "Zimbo.ActiveWorldId.V1";

    // Server dùng khóa riêng, tránh Client hoặc
    // Scene Offline ghi đè lựa chọn World của Server.
    private const string ServerWorldPrefKey =
        "Zimbo.Server.ActiveWorldId.V1";

    [Header("1. Tự động lưu")]

    [Tooltip(
        "Bật để hệ thống tự lưu World theo chu kỳ.\n" +
        "AutoSave sử dụng dữ liệu gameplay thật.\n" +
        "Không lưu nếu World đang chuyển hoặc dữ liệu bị lỗi.\n" +
        "Trong chế độ Online chỉ Server được tự động lưu."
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
        "Không tự ghi đè dữ liệu nếu Save bị đánh dấu lỗi.\n" +
        "Client không được ghi World Save khi thoát game."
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

    // Đồng hồ được tạm dừng trước khi chọn vai trò mạng.
    // Chỉ khôi phục những đồng hồ vốn đang được bật.
    private readonly List<ZimboWorldTime> suspendedClocks =
        new List<ZimboWorldTime>();

    private ZimboWorldSaveDocument currentDocument;

    private string worldsDirectory;

    private float autoSaveTimer;

    private bool isReady;
    private bool saveBlocked;
    private bool isSwitchingWorld;

    private bool readOnlyNetworkClientMode;

    private bool onlineScene;
    private bool serverStorageAuthorized;
    private bool startupParticipantsRegistered;
    private bool serverStoragePrepared;

    public bool IsReady =>
        isReady &&
        !saveBlocked &&
        CanAccessStorage();

    public bool IsWaitingForNetworkRole =>
        onlineScene &&
        !serverStorageAuthorized &&
        !readOnlyNetworkClientMode;

    public bool IsReadOnlyNetworkClient =>
        readOnlyNetworkClientMode;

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

    // ==================================================
    // KHỞI TẠO
    // ==================================================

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

        // Phân biệt Scene Online với Scene Offline
        // trước khi bất kỳ hệ thống nào đọc World.
        //
        // Không dựa vào NetworkManager.IsServer ở Awake
        // vì NGO chưa bắt đầu phiên kết nối.
        onlineScene =
            FindFirstObjectByType<ZimboNetcodeBootstrap>(
                FindObjectsInactive.Include
            ) != null;

#if UNITY_SERVER
        onlineScene = true;
#endif

        DontDestroyOnLoad(gameObject);

        worldsDirectory = Path.Combine(
            Application.persistentDataPath,
            "Zimbo",
            "Worlds"
        );

        // Scene Online chưa biết mình là Server hay Client.
        // Tuyệt đối chưa tạo thư mục, đọc hoặc ghi file.
        if (onlineScene)
        {
            if (logSaveOperations)
            {
                Debug.Log(
                    "[Zimbo Save] Chờ xác định vai trò Online.",
                    this
                );
            }

            return;
        }

        // Giữ hành vi cũ cho Scene Offline.
        try
        {
            Directory.CreateDirectory(worldsDirectory);

            InitializeWorldStorage(
                string.Empty,
                false
            );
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
        if (onlineScene)
        {
            // Đồng hồ Offline không được chạy hoặc
            // báo lỗi thiếu World trong thời gian
            // người dùng chưa chọn Server/Client.
            if (!serverStoragePrepared)
            {
                SuspendWorldClocks();
            }

            return;
        }

        if (!IsReady)
            return;

        RegisterStartupParticipants();

        if (IsReady)
            SaveNow();
    }

    private void Update()
    {
        if (!IsReady ||
            !enableAutoSave ||
            isSwitchingWorld)
        {
            return;
        }

        if (autoSaveIntervalSeconds <= 0f)
            return;

        // Scene cũ có thể vẫn để 120 giây: luôn lưu tối đa mỗi 30 giây
        // để tắt game đột ngột (crash, tắt máy) mất ít tiến trình nhất.
        float interval = Mathf.Min(autoSaveIntervalSeconds, MaxAutoSaveInterval);

        autoSaveTimer += Time.unscaledDeltaTime;

        // Lưu sớm sau thay đổi quan trọng (xây/phá, mua bán...), gộp nhiều thay đổi liền nhau.
        if (pendingSoonSave >= 0f)
        {
            pendingSoonSave -= Time.unscaledDeltaTime;

            if (pendingSoonSave < 0f && SaveNow())
            {
                autoSaveTimer = 0f;
                return;
            }
        }

        if (autoSaveTimer >= interval)
        {
            if (SaveNow())
                autoSaveTimer = 0f;
        }
    }

    private const float MaxAutoSaveInterval = 30f;

    private float pendingSoonSave = -1f;

    /// <summary>
    /// Hẹn lưu World sau vài giây (gộp các thay đổi liên tiếp).
    /// Gọi trên Server sau thay đổi cần bền vững ngay (công trình, mua hàng...).
    /// </summary>
    public static void RequestSaveSoon(float delaySeconds = 0.75f)
    {
        ZimboWorldSaveSystem system = Instance;

        if (!system)
            return;

        if (system.pendingSoonSave < 0f || system.pendingSoonSave > delaySeconds)
            system.pendingSoonSave = Mathf.Max(0.5f, delaySeconds);
    }

    // ==================================================
    // QUYỀN TRUY CẬP SAVE
    // ==================================================

    /// <summary>
    /// Trong Scene Online, chỉ cấp quyền lưu trữ
    /// sau yêu cầu khởi động Dedicated Server.
    ///
    /// Không phụ thuộc riêng vào IsListening vì
    /// Server phải đọc Save trước khi NGO Spawn
    /// các NetworkObject đặt trong Scene.
    /// </summary>
    private bool CanAccessStorage()
    {
        if (readOnlyNetworkClientMode)
            return false;

        NetworkManager network =
            NetworkManager.Singleton;

        // Bảo vệ bổ sung nếu NetworkManager đã
        // hoạt động nhưng vai trò hiện tại là Client.
        if (network &&
            network.IsListening &&
            !network.IsServer)
        {
            return false;
        }

        return !onlineScene || serverStorageAuthorized;
    }

    /// <summary>
    /// Được gọi trước khi bắt đầu kết nối Client.
    ///
    /// Khóa toàn bộ quyền truy cập World Save trước
    /// khi NGO bắt đầu kết nối, không đợi OnNetworkSpawn.
    ///
    /// Không tái sử dụng một tiến trình từng quản lý
    /// World Server làm Client. Cần mở phiên mới.
    /// </summary>
    public bool PrepareNetworkClient()
    {
        if (!onlineScene ||
            serverStorageAuthorized ||
            currentDocument != null)
        {
            Debug.LogError(
                "[Zimbo Save] Không thể chuyển SaveSystem " +
                "đã quản lý World thành Client. " +
                "Hãy khởi động lại phiên.",
                this
            );

            return false;
        }

        readOnlyNetworkClientMode = true;
        isReady = false;

        SuspendWorldClocks();

        if (logSaveOperations)
        {
            Debug.Log(
                "[Zimbo Save] Client không truy cập World Save.",
                this
            );
        }

        return true;
    }

    /// <summary>
    /// Giữ API cũ được ZimboOnlineWorldTime gọi
    /// sau khi Client kết nối thành công.
    ///
    /// Đây là lớp bảo vệ bổ sung. Quyền lưu trữ
    /// đã được khóa trước đó tại PrepareNetworkClient.
    /// </summary>
    public void EnterReadOnlyNetworkClientMode()
    {
        NetworkManager network =
            NetworkManager.Singleton;

        if (!network ||
            !network.IsListening ||
            network.IsServer)
        {
            return;
        }

        PrepareNetworkClient();
    }

    // ==================================================
    // HỖ TRỢ MENU (SCENE ZimboMainMenu)
    // ==================================================

    /// <summary>
    /// Thư mục World mặc định, dùng được khi chưa có
    /// SaveSystem trong Scene (ví dụ Scene Menu chính).
    /// </summary>
    public static string DefaultWorldsDirectory =>
        Path.Combine(
            Application.persistentDataPath,
            "Zimbo",
            "Worlds"
        );

    /// <summary>
    /// Danh sách World cho Menu chính, đọc trực tiếp file.
    /// Chỉ đọc, không tạo thư mục và không ghi Save.
    /// Chỉ dùng trong Editor hoặc Dedicated Server Build.
    /// </summary>
    public static List<ZimboWorldInfo> ReadWorldsForMenu()
    {
        List<ZimboWorldInfo> result =
            new List<ZimboWorldInfo>();

        string directory = DefaultWorldsDirectory;

        if (!Directory.Exists(directory))
            return result;

        HashSet<string> visited = new HashSet<string>();

        foreach (string path in Directory.GetFiles(directory, "*.json"))
        {
            string filename = Path.GetFileName(path);

            if (filename.EndsWith(
                    ".tmp.json",
                    StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }

            string id = filename.EndsWith(
                ".backup.json",
                StringComparison.OrdinalIgnoreCase)
                ? filename.Substring(
                    0,
                    filename.Length - ".backup.json".Length)
                : Path.GetFileNameWithoutExtension(filename);

            if (!Guid.TryParseExact(id, "N", out _) ||
                !visited.Add(id))
            {
                continue;
            }

            string primary =
                Path.Combine(directory, id + ".json");

            // Ưu tiên bản chính, lỗi thì dùng bản backup.
            if (!TryReadFile(primary, id, out ZimboWorldSaveDocument document) &&
                !TryReadFile(GetBackupPath(primary), id, out document))
            {
                continue;
            }

            result.Add(
                new ZimboWorldInfo
                {
                    worldId = document.worldId,
                    worldName = document.worldName,
                    worldSeed = document.worldSeed,
                    lastSavedUtc = document.lastSavedUtc
                }
            );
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
    /// Xóa World từ Menu chính (đã có hộp thoại xác nhận).
    /// Không gọi khi đang có Server chạy World này.
    /// </summary>
    public static bool DeleteWorldFilesForMenu(string worldId)
    {
        if (!Guid.TryParseExact(worldId, "N", out _))
            return false;

        if (Instance &&
            Instance.currentDocument != null &&
            Instance.WorldId == worldId)
        {
            return false;
        }

        try
        {
            string path = Path.Combine(
                DefaultWorldsDirectory,
                worldId + ".json"
            );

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

    /// <summary>
    /// Chuẩn bị Server với một World MỚI do Menu tạo.
    /// Seed được tạo ngẫu nhiên, người chơi không nhập Seed.
    /// Không ảnh hưởng các World đã có.
    /// </summary>
    public bool PrepareDedicatedServerNewWorld(
        string worldName)
    {
        // Phiên này đã chuẩn bị World khác: không tạo thêm.
        if (serverStoragePrepared)
            return false;

        pendingNewWorldName =
            string.IsNullOrWhiteSpace(worldName)
                ? "New World"
                : worldName.Trim();

        try
        {
            return PrepareDedicatedServer(string.Empty);
        }
        finally
        {
            pendingNewWorldName = null;
        }
    }

    // Tên World mới do Menu yêu cầu. Null: tải World có sẵn.
    private string pendingNewWorldName;

    /// <summary>
    /// Chuẩn bị toàn bộ World Save trước StartServer.
    ///
    /// requestedWorldId rỗng:
    /// dùng lựa chọn Server đã lưu hoặc World hợp lệ
    /// theo quy trình khôi phục bên dưới.
    ///
    /// requestedWorldId có giá trị:
    /// tải chính xác World được chỉ định.
    /// Không tự thay bằng World khác nếu tải thất bại.
    ///
    /// Phương thức này chạy trong Unity Editor
    /// và Dedicated Server Build.
    /// </summary>
    public bool PrepareDedicatedServer(
        string requestedWorldId = null)
    {
        NetworkManager network =
            NetworkManager.Singleton;

        if (!onlineScene ||
            readOnlyNetworkClientMode ||
            (network &&
             (network.IsListening ||
              network.ShutdownInProgress)))
        {
            return false;
        }

        requestedWorldId =
            string.IsNullOrWhiteSpace(requestedWorldId)
                ? string.Empty
                : requestedWorldId.Trim();

        // Trường hợp thử StartServer lần nữa sau
        // lỗi cổng mạng, không tải lại World đã chuẩn bị.
        if (serverStoragePrepared)
        {
            if (!IsReady)
                return false;

            if (!string.IsNullOrEmpty(requestedWorldId) &&
                requestedWorldId != WorldId)
            {
                Debug.LogError(
                    "[Zimbo Save] World đã được chuẩn bị. " +
                    "Hãy dùng LoadWorld để chuyển World " +
                    "hoặc khởi động lại phiên Server.",
                    this
                );

                return false;
            }

            return true;
        }

        // Cho phép chọn lại World nếu lần thử trước
        // chỉ thất bại ở bước đọc file.
        //
        // Không bỏ qua lỗi nếu participant đã được
        // áp dụng một phần hoặc đang giữ dữ liệu World.
        if (saveBlocked)
        {
            if (currentDocument != null ||
                participants.Count > 0)
            {
                Debug.LogError(
                    "[Zimbo Save] World đã được áp dụng " +
                    "một phần nhưng xảy ra lỗi. " +
                    "Cần khởi động lại phiên Server.",
                    this
                );

                return false;
            }

            saveBlocked = false;
        }

        serverStorageAuthorized = true;

        SuspendWorldClocks();

        try
        {
            Directory.CreateDirectory(worldsDirectory);

            if (pendingNewWorldName != null)
            {
                // World mới từ Menu: không đọc lựa chọn cũ.
                if (!CreateNewWorld(pendingNewWorldName))
                    return false;
            }
            else
            {
                InitializeWorldStorage(
                    requestedWorldId,
                    true
                );
            }

            if (!IsReady)
                return false;

            // Tải dữ liệu của Time, Chunk, World Item,
            // Inventory và các participant hiện có
            // trước khi NetworkObject được Spawn.
            RegisterStartupParticipants();

            if (!IsReady)
                return false;

            ResumeWorldClocks();

            if (!IsReady)
                return false;

            // Xác nhận World có thể ghi hợp lệ trước
            // khi cho phép Server nhận người chơi.
            if (!SaveNow())
            {
                BlockSaving(
                    "Không thể xác nhận lưu World " +
                    "trước khi khởi động Server.",
                    null
                );

                return false;
            }

            serverStoragePrepared = true;

            Debug.Log(
                "[Zimbo Save] Server World Ready" +
                "\nWorld ID: " + WorldId +
                "\nWorld Name: " + WorldName +
                "\nWorld Seed: " + WorldSeed +
                "\nSave Directory: " + worldsDirectory +
                "\nParticipants: " + participants.Count,
                this
            );

            return true;
        }
        catch (Exception exception)
        {
            BlockSaving(
                "Không thể chuẩn bị World cho Server.",
                exception
            );

            return false;
        }
    }

    // ==================================================
    // QUẢN LÝ ĐỒNG HỒ WORLD
    // ==================================================

    private void SuspendWorldClocks()
    {
        ZimboWorldTime[] clocks =
            FindObjectsByType<ZimboWorldTime>(
                FindObjectsInactive.Include,
                FindObjectsSortMode.None
            );

        foreach (ZimboWorldTime clock in clocks)
        {
            if (!clock ||
                !clock.enabled ||
                suspendedClocks.Contains(clock))
            {
                continue;
            }

            // Lưu trạng thái trước khi tắt để không
            // tự bật một component người dùng đã tắt.
            suspendedClocks.Add(clock);

            clock.enabled = false;
        }
    }

    private void ResumeWorldClocks()
    {
        if (!IsReady || !serverStorageAuthorized)
            return;

        foreach (ZimboWorldTime clock in suspendedClocks)
        {
            if (!clock)
                continue;

            // Participant đã nhận đúng World State.
            // Đồng hồ chỉ bắt đầu chạy sau khi bật lại.
            clock.enabled = true;
        }

        suspendedClocks.Clear();
    }

    // ==================================================
    // ĐĂNG KÝ CÁC HỆ THỐNG HIỆN CÓ
    // ==================================================

    private void RegisterStartupParticipants()
    {
        if (!IsReady ||
            startupParticipantsRegistered)
        {
            return;
        }

        // Tự tìm các hệ thống có hỗ trợ Save trong Scene.
        // Component được tạo sau có thể đăng ký thủ công.
        MonoBehaviour[] behaviours =
            FindObjectsByType<MonoBehaviour>(
                FindObjectsInactive.Include,
                FindObjectsSortMode.None
            );

        foreach (MonoBehaviour behaviour in behaviours)
        {
            if (behaviour is
                IZimboWorldSaveParticipant participant)
            {
                Register(participant);

                if (!IsReady)
                    return;
            }
        }

        startupParticipantsRegistered = true;
    }

    // ==================================================
    // ĐƯỜNG DẪN SAVE
    // ==================================================

    private static int GenerateSeed()
    {
        byte[] bytes =
            Guid.NewGuid().ToByteArray();

        int value =
            BitConverter.ToInt32(bytes, 0);

        return value == 0 ? 1 : value;
    }

    private string GetWorldPath(string worldId)
    {
        if (!Guid.TryParseExact(
            worldId,
            "N",
            out _))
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
        return primary.Substring(
                   0,
                   primary.Length - 5
               ) + ".backup.json";
    }

    // ==================================================
    // LỰA CHỌN WORLD KHI KHỞI ĐỘNG
    // ==================================================

    private void InitializeWorldStorage(
        string requestedWorldId,
        bool dedicatedServer)
    {
        if (!CanAccessStorage())
            return;

        bool explicitSelection =
            !string.IsNullOrEmpty(requestedWorldId);

        string selectedId;

        if (explicitSelection)
        {
            selectedId = requestedWorldId;
        }
        else if (dedicatedServer)
        {
            selectedId =
                PlayerPrefs.GetString(
                    ServerWorldPrefKey,
                    string.Empty
                );

            // Di chuyển lựa chọn từ phiên bản cũ
            // chỉ khi chưa có khóa riêng của Server.
            if (string.IsNullOrEmpty(selectedId))
            {
                selectedId =
                    PlayerPrefs.GetString(
                        SelectedWorldPrefKey,
                        string.Empty
                    );
            }
        }
        else
        {
            selectedId =
                PlayerPrefs.GetString(
                    SelectedWorldPrefKey,
                    string.Empty
                );
        }

        if (!string.IsNullOrEmpty(selectedId))
        {
            if (TryLoadWorldDocument(
                selectedId,
                out ZimboWorldSaveDocument selected))
            {
                ActivateLoadedDocument(selected);

                return;
            }

            // Phân biệt file không tồn tại với file hỏng.
            // Không coi cả hai trường hợp là cùng một lỗi.
            bool validId =
                Guid.TryParseExact(
                    selectedId,
                    "N",
                    out _
                );

            bool primaryExists = false;
            bool backupExists = false;

            if (validId)
            {
                string path = GetWorldPath(selectedId);

                primaryExists = File.Exists(path);

                backupExists =
                    File.Exists(GetBackupPath(path));
            }

            // Nếu Server đang giữ một lựa chọn cũ
            // không còn tồn tại, chỉ tự khôi phục khi
            // có đúng một World hợp lệ trong thư mục.
            //
            // Không tự chọn giữa nhiều World.
            // Không áp dụng nếu World được chỉ định rõ
            // hoặc file của World hiện tại vẫn tồn tại.
            if (dedicatedServer &&
                !explicitSelection &&
                !primaryExists &&
                !backupExists)
            {
                List<ZimboWorldInfo> candidates =
                    GetWorlds();

                if (candidates.Count == 1 &&
                    TryLoadWorldDocument(
                        candidates[0].worldId,
                        out ZimboWorldSaveDocument recovered))
                {
                    Debug.LogWarning(
                        "[Zimbo Save] Khôi phục lựa chọn " +
                        "Server World không còn tồn tại." +
                        "\nPrevious World ID: " + selectedId +
                        "\nRecovered World ID: " +
                        recovered.worldId +
                        "\nWorld Name: " + recovered.worldName,
                        this
                    );

                    ActivateLoadedDocument(recovered);

                    return;
                }
            }

            ReportAvailableWorlds();

            BlockSaving(
                "Không thể tải World được chọn." +
                "\nSelected World ID: " + selectedId +
                "\nValid World ID: " + validId +
                "\nPrimary Exists: " + primaryExists +
                "\nBackup Exists: " + backupExists +
                "\nSave Directory: " + worldsDirectory +
                "\nKhông tạo World mới hoặc ghi đè Save.",
                null
            );

            return;
        }

        List<ZimboWorldInfo> existing =
            GetWorlds();

        if (existing.Count > 0)
        {
            // Giữ hành vi chọn World gần nhất của
            // hệ thống Offline cũ.
            //
            // Với Server, nhiều World phải được
            // lựa chọn rõ ràng trước khi khởi động.
            if (dedicatedServer &&
                existing.Count > 1)
            {
                ReportAvailableWorlds();

                BlockSaving(
                    "Có nhiều World hợp lệ. " +
                    "Cần chỉ định Server World ID.",
                    null
                );

                return;
            }

            if (TryLoadWorldDocument(
                existing[0].worldId,
                out ZimboWorldSaveDocument latest))
            {
                ActivateLoadedDocument(latest);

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
                "Kiểm tra file trước khi tiếp tục." +
                "\nSave Directory: " + worldsDirectory,
                null
            );

            return;
        }

        // Chỉ tạo World mới khi chưa có lựa chọn
        // và thư mục chưa chứa dữ liệu World.
        if (!CreateNewWorld("World 1"))
        {
            BlockSaving(
                "Không thể tạo World ban đầu.",
                null
            );
        }
    }

    /// <summary>
    /// Kích hoạt một document đã vượt qua kiểm tra.
    /// Không tự sửa dữ liệu bên trong document.
    /// </summary>
    private void ActivateLoadedDocument(
        ZimboWorldSaveDocument document)
    {
        SetDocumentInMemory(document);

        CommitWorldSelection(document.worldId);

        isReady = true;

        if (logSaveOperations)
        {
            Debug.Log(
                "[Zimbo Save] Đã tải World: " +
                document.worldName +
                "\nWorld ID: " + document.worldId,
                this
            );
        }
    }

    private void ReportAvailableWorlds()
    {
        if (!CanAccessStorage())
            return;

        List<ZimboWorldInfo> worlds =
            GetWorlds();

        if (worlds.Count == 0)
        {
            Debug.LogWarning(
                "[Zimbo Save] Không có World hợp lệ." +
                "\nDirectory: " + worldsDirectory,
                this
            );

            return;
        }

        System.Text.StringBuilder report =
            new System.Text.StringBuilder();

        report.AppendLine(
            "[Zimbo Save] Các World hợp lệ:"
        );

        foreach (ZimboWorldInfo world in worlds)
        {
            report.AppendLine(
                world.worldName +
                " | ID=" + world.worldId +
                " | Last Saved=" + world.lastSavedUtc
            );
        }

        Debug.Log(report.ToString(), this);
    }

    // ==================================================
    // ĐỌC VÀ KIỂM TRA FILE SAVE
    // ==================================================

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

            if (loaded == null)
            {
                Debug.LogWarning(
                    "[Zimbo Save] Document null: " + path
                );

                return false;
            }

            if (loaded.version != SaveVersion)
            {
                Debug.LogWarning(
                    "[Zimbo Save] Save Version không hợp lệ." +
                    "\nFile: " + path +
                    "\nVersion: " + loaded.version
                );

                return false;
            }

            if (loaded.worldId != expectedId ||
                !Guid.TryParseExact(
                    loaded.worldId,
                    "N",
                    out _))
            {
                Debug.LogWarning(
                    "[Zimbo Save] World ID không hợp lệ." +
                    "\nFile: " + path +
                    "\nExpected: " + expectedId +
                    "\nActual: " + loaded.worldId
                );

                return false;
            }

            // Seed âm là hợp lệ.
            // Chỉ Seed bằng 0 không được sử dụng.
            if (loaded.worldSeed == 0 ||
                loaded.entries == null)
            {
                Debug.LogWarning(
                    "[Zimbo Save] Seed hoặc danh sách " +
                    "Save Entry không hợp lệ." +
                    "\nFile: " + path
                );

                return false;
            }

            HashSet<string> keys =
                new HashSet<string>();

            foreach (
                ZimboWorldSaveEntry entry
                in loaded.entries)
            {
                if (entry == null ||
                    string.IsNullOrWhiteSpace(entry.key) ||
                    entry.json == null ||
                    !keys.Add(entry.key))
                {
                    Debug.LogWarning(
                        "[Zimbo Save] Save Entry " +
                        "không hợp lệ hoặc trùng SaveKey." +
                        "\nFile: " + path +
                        "\nKey: " + entry?.key
                    );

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

        if (!CanAccessStorage() ||
            !Guid.TryParseExact(
                worldId,
                "N",
                out _))
        {
            return false;
        }

        string path = GetWorldPath(worldId);

        // Ưu tiên bản chính hợp lệ.
        if (TryReadFile(
            path,
            worldId,
            out document))
        {
            return true;
        }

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
    // ==================================================
    // GHI FILE AN TOÀN
    // ==================================================

    /// <summary>
    /// Ghi file an toàn. Không bao giờ dùng primary bị lỗi
    /// làm nguồn ghi đè backup hợp lệ.
    /// </summary>
    private void WriteDocument(
        ZimboWorldSaveDocument document)
    {
        // Bảo vệ cả tại tầng ghi file, không chỉ
        // tại các API public gọi đến phương thức này.
        if (!CanAccessStorage())
        {
            throw new InvalidOperationException(
                "Tiến trình không có quyền ghi World Save."
            );
        }

        string path = GetWorldPath(document.worldId);

        string backup = GetBackupPath(path);

        string temporary = path + ".tmp";

        string json =
            JsonUtility.ToJson(document, true);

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
            FallbackReplace(
                path,
                backup,
                temporary
            );
        }
        catch (NotSupportedException)
        {
            FallbackReplace(
                path,
                backup,
                temporary
            );
        }

        if (!TryReadFile(
            path,
            document.worldId,
            out _))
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
            path + ".previous-" +
            Guid.NewGuid().ToString("N");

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

    // ==================================================
    // TRẠNG THÁI WORLD TRONG BỘ NHỚ
    // ==================================================

    private void SetDocumentInMemory(
        ZimboWorldSaveDocument document)
    {
        currentDocument = document;

        storedStates.Clear();

        foreach (
            ZimboWorldSaveEntry entry
            in document.entries)
        {
            storedStates.Add(
                entry.key,
                entry.json
            );
        }
    }

    private void CommitWorldSelection(
        string worldId)
    {
        if (!CanAccessStorage())
            return;

        // Client không được ghi lựa chọn World.
        // Server và Offline sử dụng hai khóa riêng.
        string key =
            serverStorageAuthorized
                ? ServerWorldPrefKey
                : SelectedWorldPrefKey;

        PlayerPrefs.SetString(
            key,
            worldId
        );

        PlayerPrefs.Save();
    }

    private ZimboWorldSaveDocument CaptureDocument()
    {
        Dictionary<string, string> snapshot =
            new Dictionary<string, string>(
                storedStates
            );

        foreach (var pair in participants)
        {
            if (pair.Value is UnityEngine.Object unityObject &&
                unityObject == null)
            {
                throw new InvalidOperationException(
                    "Component Save đã bị Destroy: " +
                    pair.Key
                );
            }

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
                lastSavedUtc =
                    DateTime.UtcNow.ToString("O")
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

        return document;
    }

    // ==================================================
    // LƯU WORLD
    // ==================================================

    public bool SaveNow()
    {
        if (!CanAccessStorage() ||
            !IsReady ||
            isSwitchingWorld)
        {
            return false;
        }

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
                    "[Zimbo Save] Đã lưu World: " +
                    WorldName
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

    // ==================================================
    // CHUYỂN WORLD
    // ==================================================

    /// <summary>
    /// Chuyển World có khả năng hoàn tác trong bộ nhớ
    /// nếu bất kỳ participant nào áp dụng dữ liệu lỗi.
    /// </summary>
    private bool SwitchToDocument(
        ZimboWorldSaveDocument target,
        bool newWorld)
    {
        if (!CanAccessStorage() ||
            isSwitchingWorld ||
            saveBlocked)
        {
            return false;
        }

        ZimboWorldSaveDocument previous =
            currentDocument;

        Dictionary<string, string> previousStates =
            new Dictionary<string, string>(
                storedStates
            );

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
            {
                storedStates.Add(
                    pair.Key,
                    pair.Value
                );
            }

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
                            pair.Value.ApplyWorldState(
                                original
                            );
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
                            pair.Key + ":\n" +
                            restoreException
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
                    "[Zimbo Save] Đã chuyển World: " +
                    WorldName
                );
            }

            WorldLoaded?.Invoke();
        }

        return success;
    }

    // ==================================================
    // TẠO, TẢI VÀ LIỆT KÊ WORLD
    // ==================================================

    public bool CreateNewWorld(string name)
    {
        if (!CanAccessStorage() ||
            saveBlocked ||
            isSwitchingWorld)
        {
            return false;
        }

        if (currentDocument != null &&
            !SaveNow())
        {
            return false;
        }

        string newId =
            Guid.NewGuid().ToString("N");

        ZimboWorldSaveDocument document =
            new ZimboWorldSaveDocument
            {
                version = SaveVersion,
                worldId = newId,
                worldName =
                    string.IsNullOrWhiteSpace(name)
                        ? "New World"
                        : name.Trim(),
                worldSeed = GenerateSeed(),
                createdUtc =
                    DateTime.UtcNow.ToString("O"),
                lastSavedUtc =
                    DateTime.UtcNow.ToString("O")
            };

        // SwitchToDocument cũng kiểm tra lại quyền
        // truy cập trước khi tạo hoặc ghi Save.
        return SwitchToDocument(
            document,
            true
        );
    }

    public bool LoadWorld(string worldId)
    {
        if (!CanAccessStorage() ||
            !IsReady ||
            isSwitchingWorld)
        {
            return false;
        }

        if (worldId == WorldId)
            return true;

        if (!TryLoadWorldDocument(
            worldId,
            out ZimboWorldSaveDocument target))
        {
            return false;
        }

        if (!SaveNow())
            return false;

        return SwitchToDocument(
            target,
            false
        );
    }

    public List<ZimboWorldInfo> GetWorlds()
    {
        List<ZimboWorldInfo> result =
            new List<ZimboWorldInfo>();

        // Không cho Client đọc danh sách World
        // từ hệ thống lưu trữ của máy đang chạy game.
        if (!CanAccessStorage() ||
            string.IsNullOrEmpty(worldsDirectory) ||
            !Directory.Exists(worldsDirectory))
        {
            return result;
        }

        HashSet<string> visited =
            new HashSet<string>();

        foreach (
            string path
            in Directory.GetFiles(
                worldsDirectory,
                "*.json"
            ))
        {
            string filename =
                Path.GetFileName(path);

            string id;

            if (filename.EndsWith(
                ".backup.json",
                StringComparison.OrdinalIgnoreCase))
            {
                id =
                    filename.Substring(
                        0,
                        filename.Length -
                        ".backup.json".Length
                    );
            }
            else if (
                filename.EndsWith(
                    ".json",
                    StringComparison.OrdinalIgnoreCase
                ) &&
                !filename.EndsWith(
                    ".tmp.json",
                    StringComparison.OrdinalIgnoreCase
                ))
            {
                id =
                    Path.GetFileNameWithoutExtension(
                        filename
                    );
            }
            else
            {
                continue;
            }

            if (!Guid.TryParseExact(
                id,
                "N",
                out _) ||
                !visited.Add(id))
            {
                continue;
            }

            if (!TryLoadWorldDocument(
                id,
                out ZimboWorldSaveDocument document))
            {
                continue;
            }

            result.Add(
                new ZimboWorldInfo
                {
                    worldId = document.worldId,
                    worldName = document.worldName,
                    worldSeed = document.worldSeed,
                    lastSavedUtc = document.lastSavedUtc
                }
            );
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
        if (!CanAccessStorage() ||
            !IsReady ||
            worldId == WorldId ||
            !Guid.TryParseExact(
                worldId,
                "N",
                out _))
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

    // ==================================================
    // ĐĂNG KÝ PARTICIPANT
    // ==================================================

    public bool Register(
        IZimboWorldSaveParticipant participant)
    {
        if (!CanAccessStorage() ||
            !IsReady ||
            participant == null ||
            isSwitchingWorld)
        {
            return false;
        }

        string key = participant.SaveKey;

        if (string.IsNullOrWhiteSpace(key))
            return false;

        if (participants.TryGetValue(
            key,
            out IZimboWorldSaveParticipant existing))
        {
            if (ReferenceEquals(
                existing,
                participant))
            {
                return true;
            }

            BlockSaving(
                "Trùng SaveKey: " + key,
                null
            );

            return false;
        }

        participants.Add(
            key,
            participant
        );

        try
        {
            if (storedStates.TryGetValue(
                key,
                out string json))
            {
                participant.ApplyWorldState(json);
            }
            else
            {
                participant.InitializeForNewWorld();
            }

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

    public void Unregister(
        IZimboWorldSaveParticipant participant)
    {
        if (participant == null)
            return;

        string key = participant.SaveKey;

        if (!participants.TryGetValue(
            key,
            out IZimboWorldSaveParticipant existing) ||
            !ReferenceEquals(
                existing,
                participant))
        {
            return;
        }

        if (CanAccessStorage() &&
            IsReady &&
            !isSwitchingWorld)
        {
            try
            {
                string json =
                    participant.CaptureWorldState();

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
                    "Không lưu được dữ liệu Unregister: " +
                    key,
                    exception
                );
            }
        }

        participants.Remove(key);
    }

    // ==================================================
    // BẢO VỆ SAVE KHI CÓ LỖI
    // ==================================================

    private void BlockSaving(
        string message,
        Exception exception)
    {
        saveBlocked = true;

        isReady = false;

        Debug.LogError(
            "[Zimbo Save] " + message +
            (
                exception != null
                    ? "\n" + exception
                    : "\nĐã dừng ghi để tránh mất dữ liệu."
            ),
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

    private void OnApplicationFocus(bool focused)
    {
        // Chuyển cửa sổ (Alt+Tab) cũng lưu: phòng trường hợp tắt game từ Task Manager.
        if (!focused && saveOnExit && IsReady)
            SaveNow();
    }

    private void OnDestroy()
    {
        suspendedClocks.Clear();

        if (Instance == this)
            Instance = null;
    }
}
