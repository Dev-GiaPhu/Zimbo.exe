
using System;
using System.Collections.Generic;
using UnityEngine;
using Unity.AI.Navigation;

/// <summary>
/// Một mẫu Chunk nguyên khối đã được dựng sẵn.
/// ID phải giữ ổn định sau khi World đã lưu dữ liệu.
/// </summary>
[Serializable]
public class ZimboChunkPrefabOption
{
    [Tooltip(
        "ID duy nhất và ổn định của loại Chunk.\n" +
        "Ví dụ: chunk_grass_01.\n" +
        "Không đổi ID sau khi người chơi đã lưu World,\n" +
        "vì Save sử dụng ID này để khôi phục đúng prefab."
    )]
    public string id = "chunk_grass_01";

    [Tooltip(
        "Prefab Chunk nguyên khối được dựng thủ công.\n" +
        "Bao gồm Tilemap, địa hình, decor và collider.\n" +
        "Không kéo một GameObject từ Scene vào đây.\n" +
        "Tất cả prefab dùng chung hệ tọa độ và kích thước."
    )]
    public GameObject prefab;

    [Tooltip(
        "Trọng số lựa chọn Chunk khi tạo tọa độ mới.\n" +
        "Giá trị nguyên lớn hơn 0.\n" +
        "Ví dụ trọng số 1 và 3 tương ứng tỷ lệ 1:3\n" +
        "khi chưa áp dụng luật kề Chunk.\n" +
        "M07/1 chỉ sử dụng một mẫu Chunk để thử nghiệm."
    )]
    public int weight = 1;
}

/// <summary>
/// Lưu lựa chọn prefab tại một tọa độ Chunk.
/// Không lưu GameObject hoặc tham chiếu Unity.
/// </summary>
[Serializable]
public class ZimboChunkLayoutEntry
{
    public int x;
    public int z;
    public string prefabId;
}

/// <summary>
/// Snapshot bố cục các Chunk đã khám phá.
/// Dữ liệu vật thể riêng trong Chunk sẽ tích hợp ở M07 tiếp theo.
/// </summary>
[Serializable]
public class ZimboChunkLayoutState
{
    public int version = 1;

    public List<ZimboChunkLayoutEntry> entries =
        new List<ZimboChunkLayoutEntry>();
}

/// <summary>
/// M07/1 - Quản lý thế giới Chunk của Zimbo.exe.
///
/// - Tọa độ Chunk độc lập với tọa độ Transform của Manager.
/// - Chọn prefab xác định theo World Seed và tọa độ.
/// - Lưu ID prefab của những Chunk đã khám phá.
/// - Streaming theo vị trí Player.
/// - Hỗ trợ NavMeshSurface đã có trong Scene.
/// - Không tạo địa hình hoặc decor bằng thuật toán.
/// - Không can thiệp Health, Combat hay Inventory.
///
/// Chỉ đặt một Manager trong Scene.
/// </summary>
[DisallowMultipleComponent]
[DefaultExecutionOrder(600)]
public sealed class ZimboWorldChunkManager :
    MonoBehaviour,
    IZimboWorldSaveParticipant
{
    public static ZimboWorldChunkManager Instance
    {
        get;
        private set;
    }

    [Header("1. Tham chiếu")]

    [Tooltip(
        "Transform gốc của Player.\n" +
        "Dùng vị trí XZ để xác định Chunk cần tải.\n" +
        "Nếu bỏ trống, script tự tìm ZimboPlayerMovement\n" +
        "đang hoạt động trong Scene."
    )]
    [SerializeField] private Transform player;

    [Tooltip(
        "NavMeshSurface đang có trên ZimboNavigation.\n" +
        "Dùng để tạo lại đường đi sau khi tải/dỡ Chunk.\n" +
        "Không tự tạo NavMeshSurface thứ hai."
    )]
    [SerializeField] private NavMeshSurface navigationSurface;

    [Tooltip(
        "Transform chứa các Chunk được tạo trong Play Mode.\n" +
        "Nếu bỏ trống, Manager tự tạo child Runtime Chunks.\n" +
        "Không dùng làm prefab nguồn."
    )]
    [SerializeField] private Transform runtimeChunkRoot;

    [Header("2. Thư viện Chunk")]

    [Tooltip(
        "Danh sách Chunk prefab nguyên khối.\n" +
        "Mỗi loại cần ID duy nhất và prefab hợp lệ.\n" +
        "M07/1: chỉ gán Chunk.prefab hiện tại.\n" +
        "Luật kề các loại Chunk sẽ có công cụ riêng\n" +
        "trước khi triển khai nhiều mẫu khác nhau."
    )]
    [SerializeField]
    private ZimboChunkPrefabOption[] chunkPrefabs =
    {
        new ZimboChunkPrefabOption()
    };

    [Header("3. Lưới tọa độ World")]

    [Tooltip(
        "Vị trí World của gốc prefab Chunk (0,0).\n" +
        "Không phụ thuộc vị trí GameObject Manager.\n" +
        "Với Chunk hiện tại, để (0,0,0).\n" +
        "Không thay đổi tùy tiện sau khi đã có World Save."
    )]
    [SerializeField] private Vector3 worldOrigin =
        Vector3.zero;

    [Tooltip(
        "Kích thước Chunk trên mặt phẳng XZ, Unity Unit.\n" +
        "X là chiều rộng, Y của Vector2 là chiều sâu Z.\n" +
        "Chunk hiện tại có 16 x 16 ô, mỗi ô 1 Unit.\n" +
        "Giá trị phải lớn hơn 0."
    )]
    [SerializeField] private Vector2 chunkSize =
        new Vector2(16f, 16f);

    [Tooltip(
        "Góc nhỏ nhất của nội dung Chunk so với prefab root.\n" +
        "X là trục World X; Y của Vector2 là trục World Z.\n" +
        "Tilemap hiện tại sử dụng các ô -8 đến 7,\n" +
        "vì vậy mặc định là (-8,-8).\n" +
        "Không phải vị trí đặt Manager."
    )]
    [SerializeField] private Vector2 chunkLocalMinimum =
        new Vector2(-8f, -8f);

    [Header("4. Streaming")]

    [Tooltip(
        "Số Chunk tải thêm theo mỗi phía quanh Player.\n" +
        "0 = chỉ Chunk Player đang đứng.\n" +
        "1 = vùng 3x3 Chunk; 2 = vùng 5x5 Chunk.\n" +
        "Tăng giá trị sẽ tăng số GameObject và bộ nhớ."
    )]
    [SerializeField] private int loadRadius = 1;

    [Tooltip(
        "Bán kính giữ Chunk đã tải trước khi dỡ.\n" +
        "Đơn vị: số ô Chunk tính theo trục X/Z.\n" +
        "Nên lớn hơn Load Radius để tránh tải/dỡ liên tục.\n" +
        "Không được nhỏ hơn Load Radius."
    )]
    [SerializeField] private int unloadRadius = 2;

    [Tooltip(
        "Số Chunk tối đa được Instantiate trong một frame.\n" +
        "Giá trị nhỏ giúp giảm giật khi tải nhiều Tilemap.\n" +
        "1 nghĩa là tối đa một Chunk mỗi frame."
    )]
    [SerializeField] private int maxLoadsPerFrame = 1;

    [Tooltip(
        "Khoảng thời gian quét lại vùng Chunk, giây thực.\n" +
        "Khi Player chuyển sang ô Chunk khác, quét ngay.\n" +
        "Giảm giá trị làm việc kiểm tra xảy ra thường xuyên hơn."
    )]
    [SerializeField] private float refreshInterval = 0.25f;

    [Tooltip(
        "Khoảng thời gian tối thiểu giữa hai lần\n" +
        "tìm lại Player khi chưa có tham chiếu.\n" +
        "Đơn vị giây thực."
    )]
    [SerializeField] private float findPlayerInterval = 1f;

    [Header("5. NavMesh Runtime")]

    [Tooltip(
        "Bật: cập nhật NavMeshSurface sau khi Chunk thay đổi.\n" +
        "Lần đầu BuildNavMesh, các lần sau UpdateNavMesh.\n" +
        "Tắt: hệ Chunk không động đến NavMesh,\n" +
        "nhưng Zimbo có thể không tìm đường ở Chunk mới."
    )]
    [SerializeField] private bool updateNavMesh = true;

    [Tooltip(
        "Thời gian chờ sau thay đổi Chunk trước khi xây NavMesh.\n" +
        "Đơn vị giây thực.\n" +
        "Giúp gom nhiều Chunk được tải liên tiếp vào một lượt.\n" +
        "Rebuild ban đầu có thể tốn CPU."
    )]
    [SerializeField] private float navMeshUpdateDelay = 0.35f;

    [Header("6. Debug")]

    [Tooltip(
        "Bật để ghi thông tin tải/dỡ Chunk và ID prefab\n" +
        "vào Unity Console.\n" +
        "Nên tắt sau khi kiểm thử."
    )]
    [SerializeField] private bool logChunkEvents = false;

    [Tooltip(
        "Bật để vẽ lưới Chunk trong Scene View\n" +
        "khi chọn GameObject Manager.\n" +
        "Màu cyan: ô nằm trong phạm vi tải.\n" +
        "Màu vàng: Chunk đã được tạo."
    )]
    [SerializeField] private bool showChunkGizmos = true;

    [Tooltip(
        "Số ô mỗi phía được vẽ trong Scene View.\n" +
        "Chỉ ảnh hưởng Gizmos, không thay đổi Streaming.\n" +
        "Nên giữ nhỏ để tránh quá nhiều đường vẽ."
    )]
    [SerializeField] private int gizmoRadius = 3;

    private readonly Dictionary<string, ZimboChunkPrefabOption>
        prefabLookup =
            new Dictionary<string, ZimboChunkPrefabOption>();

    private readonly List<ZimboChunkPrefabOption>
        validPrefabs =
            new List<ZimboChunkPrefabOption>();

    private readonly Dictionary<Vector2Int, string>
        discoveredChunks =
            new Dictionary<Vector2Int, string>();

    private readonly Dictionary<Vector2Int, GameObject>
        loadedChunks =
            new Dictionary<Vector2Int, GameObject>();

    private readonly List<Vector2Int> pendingLoads =
        new List<Vector2Int>();

    private readonly List<Vector2Int> unloadBuffer =
        new List<Vector2Int>();

    private readonly HashSet<Vector2Int> failedCoordinates =
        new HashSet<Vector2Int>();

    private ZimboWorldSaveSystem saveSystem;

    private Vector2Int currentChunk;
    private bool hasCurrentChunk;
    private bool configurationValid;
    private bool saveRegistered;

    private bool navMeshDirty;
    private bool runtimeNavMeshCreated;
    private AsyncOperation navMeshOperation;

    private float nextRefreshAt;
    private float nextFindPlayerAt;
    private float nextNavMeshUpdateAt;

    public string SaveKey => "core.world-chunks";

    public int LoadedChunkCount => loadedChunks.Count;
    public int DiscoveredChunkCount => discoveredChunks.Count;
    public Vector2Int CurrentChunk => currentChunk;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Debug.LogError(
                "[Zimbo World] Có hai Chunk Manager trong Scene.",
                this
            );

            enabled = false;
            return;
        }

        Instance = this;

        configurationValid = BuildPrefabLookup();

        if (!configurationValid)
        {
            Debug.LogError(
                "[Zimbo World] Thư viện Chunk không hợp lệ. " +
                "Kiểm tra danh sách prefab và ID.",
                this
            );

            enabled = false;
        }
    }

    private void OnEnable()
    {
        if (Instance == null)
            Instance = this;

        if (Instance != this)
            return;

        ConnectSaveSystem();
    }

    private void Start()
    {
        if (!configurationValid)
            return;

        if (!runtimeChunkRoot)
        {
            GameObject container = new GameObject(
                "Runtime Chunks"
            );

            runtimeChunkRoot = container.transform;
            runtimeChunkRoot.SetParent(transform, false);
        }

        ConnectSaveSystem();
        FindPlayerIfNeeded();
    }

    private void Update()
    {
        if (!configurationValid)
            return;

        if (!ConnectSaveSystem())
            return;

        FindPlayerIfNeeded();

        if (!player)
            return;

        Vector2Int playerCoordinate =
            WorldToChunkCoordinate(player.position);

        bool playerChangedChunk =
            !hasCurrentChunk ||
            currentChunk != playerCoordinate;

        if (playerChangedChunk ||
            Time.unscaledTime >= nextRefreshAt)
        {
            currentChunk = playerCoordinate;
            hasCurrentChunk = true;

            nextRefreshAt =
                Time.unscaledTime +
                Mathf.Max(0.02f, refreshInterval);

            RefreshChunkRequests();
        }

        LoadPendingChunks();
        UpdateNavigationIfNeeded();
    }

    /// <summary>
    /// Tự kết nối M01 mà không tạo một SaveSystem khác.
    /// Register sẽ tự Apply dữ liệu World đang được chọn.
    /// </summary>
    private bool ConnectSaveSystem()
    {
        ZimboWorldSaveSystem current =
            ZimboWorldSaveSystem.Instance;

        if (!current || !current.IsReady)
            return false;

        if (saveSystem != current)
        {
            if (saveSystem)
            {
                saveSystem.WorldLoaded -= OnWorldLoaded;

                if (saveRegistered)
                    saveSystem.Unregister(this);
            }

            saveSystem = current;
            saveRegistered = false;
            saveSystem.WorldLoaded += OnWorldLoaded;
        }

        if (!saveRegistered)
            saveRegistered = saveSystem.Register(this);

        return saveRegistered;
    }

    private void FindPlayerIfNeeded()
    {
        if (player)
            return;

        if (Time.unscaledTime < nextFindPlayerAt)
            return;

        nextFindPlayerAt =
            Time.unscaledTime +
            Mathf.Max(0.1f, findPlayerInterval);

        ZimboPlayerMovement found =
            FindFirstObjectByType<ZimboPlayerMovement>();

        if (found)
            player = found.transform;
    }

    /// <summary>
    /// Dùng góc dưới của nội dung Chunk, không dùng
    /// transform.position của Chunk Manager.
    /// Mathf.FloorToInt xử lý chính xác tọa độ âm gần gốc.
    /// </summary>
    public Vector2Int WorldToChunkCoordinate(
        Vector3 worldPosition)
    {
        float firstMinimumX =
            worldOrigin.x + chunkLocalMinimum.x;

        float firstMinimumZ =
            worldOrigin.z + chunkLocalMinimum.y;

        int x = Mathf.FloorToInt(
            (worldPosition.x - firstMinimumX) /
            Mathf.Max(0.01f, chunkSize.x)
        );

        int z = Mathf.FloorToInt(
            (worldPosition.z - firstMinimumZ) /
            Mathf.Max(0.01f, chunkSize.y)
        );

        return new Vector2Int(x, z);
    }

    /// <summary>
    /// Trả về World Position của root prefab Chunk.
    /// Không phải tọa độ góc dưới Tilemap.
    /// </summary>
    public Vector3 ChunkCoordinateToWorld(
        Vector2Int coordinate)
    {
        return worldOrigin + new Vector3(
            coordinate.x * chunkSize.x,
            0f,
            coordinate.y * chunkSize.y
        );
    }

    /// <summary>
    /// ID ổn định để hệ object/HouseCell dùng về sau.
    /// Bao gồm World ID và tọa độ, không dùng InstanceID.
    /// </summary>
    public string GetStableChunkId(Vector2Int coordinate)
    {
        string worldId = saveSystem
            ? saveSystem.WorldId
            : string.Empty;

        return worldId + ":chunk:" +
            coordinate.x + ":" + coordinate.y;
    }

    public bool TryGetLoadedChunk(
        Vector2Int coordinate,
        out GameObject chunk)
    {
        return loadedChunks.TryGetValue(
            coordinate,
            out chunk
        ) && chunk;
    }

    /// <summary>
    /// Kiểm tra định nghĩa prefab một lần khi Awake.
    /// ID trùng sẽ làm Save không thể khôi phục an toàn.
    /// </summary>
    private bool BuildPrefabLookup()
    {
        prefabLookup.Clear();
        validPrefabs.Clear();

        if (chunkPrefabs == null ||
            chunkPrefabs.Length == 0)
        {
            return false;
        }

        foreach (ZimboChunkPrefabOption option in chunkPrefabs)
        {
            if (option == null ||
                option.prefab == null ||
                string.IsNullOrWhiteSpace(option.id) ||
                option.weight <= 0)
            {
                return false;
            }

            string id = option.id.Trim();

            if (prefabLookup.ContainsKey(id))
            {
                Debug.LogError(
                    "[Zimbo World] ID Chunk bị trùng: " + id,
                    this
                );

                return false;
            }

            prefabLookup.Add(id, option);
            validPrefabs.Add(option);
        }

        return validPrefabs.Count > 0;
    }

    /// <summary>
    /// Làm mới danh sách cần tải và dỡ.
    /// Tải các ô gần Player trước để tránh khoảng trống.
    /// </summary>
    private void RefreshChunkRequests()
    {
        pendingLoads.Clear();

        for (int x = -loadRadius; x <= loadRadius; x++)
        {
            for (int z = -loadRadius; z <= loadRadius; z++)
            {
                Vector2Int coordinate =
                    currentChunk + new Vector2Int(x, z);

                if (loadedChunks.ContainsKey(coordinate) ||
                    failedCoordinates.Contains(coordinate))
                {
                    continue;
                }

                pendingLoads.Add(coordinate);
            }
        }

        pendingLoads.Sort(CompareDistanceToPlayer);

        UnloadDistantChunks();
    }

    private int CompareDistanceToPlayer(
        Vector2Int a,
        Vector2Int b)
    {
        long ax = (long)a.x - currentChunk.x;
        long az = (long)a.y - currentChunk.y;

        long bx = (long)b.x - currentChunk.x;
        long bz = (long)b.y - currentChunk.y;

        long distanceA = ax * ax + az * az;
        long distanceB = bx * bx + bz * bz;

        int result = distanceA.CompareTo(distanceB);

        if (result != 0)
            return result;

        result = a.x.CompareTo(b.x);

        return result != 0
            ? result
            : a.y.CompareTo(b.y);
    }

    private void LoadPendingChunks()
    {
        int budget = Mathf.Max(1, maxLoadsPerFrame);

        while (budget > 0 && pendingLoads.Count > 0)
        {
            Vector2Int coordinate = pendingLoads[0];
            pendingLoads.RemoveAt(0);

            LoadChunk(coordinate);
            budget--;
        }
    }

    /// <summary>
    /// Nếu tọa độ đã khám phá, dùng prefab ID đã lưu.
    /// Nếu chưa, chọn theo World Seed và ghi nhận ID.
    /// </summary>
    private void LoadChunk(Vector2Int coordinate)
    {
        if (loadedChunks.ContainsKey(coordinate))
            return;

        bool previouslyDiscovered =
            discoveredChunks.TryGetValue(
                coordinate,
                out string prefabId
            );

        if (!previouslyDiscovered)
            prefabId = SelectPrefabId(coordinate);

        if (string.IsNullOrEmpty(prefabId) ||
            !prefabLookup.TryGetValue(
                prefabId,
                out ZimboChunkPrefabOption option))
        {
            Debug.LogError(
                "[Zimbo World] Không tìm được Chunk prefab " +
                "cho tọa độ " + coordinate +
                ". ID trong Save: " + prefabId +
                ". Không tự thay bằng prefab khác.",
                this
            );

            failedCoordinates.Add(coordinate);
            return;
        }

        Vector3 position =
            ChunkCoordinateToWorld(coordinate);

        GameObject instance;

        try
        {
            instance = Instantiate(
                option.prefab,
                position,
                option.prefab.transform.rotation,
                runtimeChunkRoot
            );
        }
        catch (Exception exception)
        {
            Debug.LogError(
                "[Zimbo World] Lỗi tạo Chunk " +
                coordinate + ":\n" + exception,
                this
            );

            failedCoordinates.Add(coordinate);
            return;
        }

        if (!instance)
        {
            failedCoordinates.Add(coordinate);
            return;
        }

        instance.name =
            "Chunk [" + coordinate.x + "," +
            coordinate.y + "] - " + prefabId;

        loadedChunks.Add(coordinate, instance);

        if (!previouslyDiscovered)
            discoveredChunks.Add(coordinate, prefabId);

        MarkNavigationDirty();

        if (logChunkEvents)
        {
            Debug.Log(
                "[Zimbo World] Load " +
                coordinate + " -> " + prefabId,
                this
            );
        }
    }

    /// <summary>
    /// Hash số nguyên ổn định theo Seed và tọa độ.
    /// Không dùng UnityEngine.Random toàn cục.
    /// Không dùng string.GetHashCode vì không bảo đảm
    /// ổn định giữa các môi trường thực thi.
    /// </summary>
    private string SelectPrefabId(Vector2Int coordinate)
    {
        if (validPrefabs.Count == 1)
            return validPrefabs[0].id.Trim();

        uint hash = HashCoordinate(
            saveSystem.WorldSeed,
            coordinate
        );

        ulong totalWeight = 0;

        foreach (ZimboChunkPrefabOption option in validPrefabs)
            totalWeight += (ulong)option.weight;

        if (totalWeight == 0)
            return null;

        ulong ticket = hash % totalWeight;

        foreach (ZimboChunkPrefabOption option in validPrefabs)
        {
            ulong weight = (ulong)option.weight;

            if (ticket < weight)
                return option.id.Trim();

            ticket -= weight;
        }

        return validPrefabs[validPrefabs.Count - 1]
            .id.Trim();
    }

    private static uint HashCoordinate(
        int seed,
        Vector2Int coordinate)
    {
        unchecked
        {
            uint hash = (uint)seed ^ 0x9E3779B9u;

            hash ^= (uint)coordinate.x * 0x85EBCA6Bu;
            hash = MixHash(hash);

            hash ^= (uint)coordinate.y * 0xC2B2AE35u;

            return MixHash(hash);
        }
    }

    private static uint MixHash(uint value)
    {
        unchecked
        {
            value ^= value >> 16;
            value *= 0x7FEB352Du;
            value ^= value >> 15;
            value *= 0x846CA68Bu;
            value ^= value >> 16;

            return value;
        }
    }

    private void UnloadDistantChunks()
    {
        unloadBuffer.Clear();

        foreach (KeyValuePair<Vector2Int, GameObject> pair
                 in loadedChunks)
        {
            long dx = Math.Abs(
                (long)pair.Key.x - currentChunk.x
            );

            long dz = Math.Abs(
                (long)pair.Key.y - currentChunk.y
            );

            if (!pair.Value ||
                dx > unloadRadius ||
                dz > unloadRadius)
            {
                unloadBuffer.Add(pair.Key);
            }
        }

        foreach (Vector2Int coordinate in unloadBuffer)
        {
            GameObject instance = loadedChunks[coordinate];
            loadedChunks.Remove(coordinate);

            if (instance)
            {
                // Tắt ngay Collider/Renderer.
                // Destroy thực tế kết thúc vào cuối frame.
                instance.SetActive(false);
                Destroy(instance);
            }

            MarkNavigationDirty();

            if (logChunkEvents)
            {
                Debug.Log(
                    "[Zimbo World] Unload " + coordinate,
                    this
                );
            }
        }

        unloadBuffer.Clear();
    }

    private void MarkNavigationDirty()
    {
        navMeshDirty = true;

        nextNavMeshUpdateAt =
            Time.unscaledTime +
            Mathf.Max(0f, navMeshUpdateDelay);
    }

    /// <summary>
    /// Tái sử dụng NavMeshSurface của Scene.
    /// Gom những lần Instantiate/Destroy trước khi rebuild.
    /// Các lần sau dùng UpdateNavMesh bất đồng bộ.
    /// </summary>
    private void UpdateNavigationIfNeeded()
    {
        if (!updateNavMesh || !navigationSurface)
            return;

        if (navMeshOperation != null &&
            !navMeshOperation.isDone)
        {
            return;
        }

        if (!navMeshDirty ||
            pendingLoads.Count > 0 ||
            Time.unscaledTime < nextNavMeshUpdateAt)
        {
            return;
        }

        if (!navigationSurface.isActiveAndEnabled)
            return;

        navMeshDirty = false;

        try
        {
            if (!runtimeNavMeshCreated)
            {
                navigationSurface.BuildNavMesh();

                runtimeNavMeshCreated =
                    navigationSurface.navMeshData != null;
            }
            else if (navigationSurface.navMeshData)
            {
                navMeshOperation =
                    navigationSurface.UpdateNavMesh(
                        navigationSurface.navMeshData
                    );
            }
            else
            {
                navigationSurface.BuildNavMesh();

                runtimeNavMeshCreated =
                    navigationSurface.navMeshData != null;
            }
        }
        catch (Exception exception)
        {
            Debug.LogError(
                "[Zimbo World] Không cập nhật được NavMesh:\n" +
                exception,
                this
            );

            MarkNavigationDirty();
        }
    }

    /// <summary>
    /// Xóa GameObject đang tải, không xóa lịch sử
    /// đã khám phá trừ khi đổi World hoặc khởi tạo mới.
    /// </summary>
    private void ClearRuntimeChunks()
    {
        foreach (GameObject instance in loadedChunks.Values)
        {
            if (!instance)
                continue;

            instance.SetActive(false);
            Destroy(instance);
        }

        loadedChunks.Clear();
        pendingLoads.Clear();
        unloadBuffer.Clear();
        failedCoordinates.Clear();

        hasCurrentChunk = false;
        MarkNavigationDirty();
    }

    private void OnWorldLoaded()
    {
        // SaveSystem đã gọi ApplyWorldState hoặc
        // InitializeForNewWorld trước sự kiện này.
        ClearRuntimeChunks();
        nextRefreshAt = 0f;

        if (logChunkEvents)
        {
            Debug.Log(
                "[Zimbo World] Đổi World: " +
                saveSystem.WorldId +
                ", Seed: " + saveSystem.WorldSeed,
                this
            );
        }
    }

    /// <summary>
    /// M01 sẽ tự gọi hàm này khi AutoSave/Manual Save.
    /// Lưu lịch sử bố cục, kể cả Chunk đã Unload.
    /// </summary>
    public string CaptureWorldState()
    {
        ZimboChunkLayoutState state =
            new ZimboChunkLayoutState();

        foreach (KeyValuePair<Vector2Int, string> pair
                 in discoveredChunks)
        {
            state.entries.Add(new ZimboChunkLayoutEntry
            {
                x = pair.Key.x,
                z = pair.Key.y,
                prefabId = pair.Value
            });
        }

        state.entries.Sort((a, b) =>
        {
            int result = a.x.CompareTo(b.x);

            return result != 0
                ? result
                : a.z.CompareTo(b.z);
        });

        return JsonUtility.ToJson(state);
    }

    /// <summary>
    /// Không tự sửa dữ liệu lưu bị thiếu ID hoặc trùng tọa độ.
    /// Exception được SaveSystem M01 bắt để bảo vệ World.
    /// </summary>
    public void ApplyWorldState(string json)
    {
        if (string.IsNullOrWhiteSpace(json))
        {
            throw new InvalidOperationException(
                "Snapshot bố cục Chunk bị rỗng."
            );
        }

        ZimboChunkLayoutState state =
            JsonUtility.FromJson<ZimboChunkLayoutState>(json);

        if (state == null ||
            state.version != 1 ||
            state.entries == null)
        {
            throw new InvalidOperationException(
                "Phiên bản hoặc dữ liệu Chunk Save không hợp lệ."
            );
        }

        Dictionary<Vector2Int, string> restored =
            new Dictionary<Vector2Int, string>();

        foreach (ZimboChunkLayoutEntry entry in state.entries)
        {
            if (entry == null ||
                string.IsNullOrWhiteSpace(entry.prefabId))
            {
                throw new InvalidOperationException(
                    "Chunk Save có mục thiếu dữ liệu."
                );
            }

            Vector2Int coordinate =
                new Vector2Int(entry.x, entry.z);

            if (restored.ContainsKey(coordinate))
            {
                throw new InvalidOperationException(
                    "Chunk Save bị trùng tọa độ: " +
                    coordinate
                );
            }

            restored.Add(
                coordinate,
                entry.prefabId.Trim()
            );
        }

        // Chỉ thay dữ liệu đang dùng sau khi toàn bộ
        // snapshot đã vượt qua kiểm tra cơ bản.
        ClearRuntimeChunks();
        discoveredChunks.Clear();

        foreach (KeyValuePair<Vector2Int, string> pair
                 in restored)
        {
            discoveredChunks.Add(pair.Key, pair.Value);
        }
    }

    public void InitializeForNewWorld()
    {
        ClearRuntimeChunks();
        discoveredChunks.Clear();
    }

    private void OnDisable()
    {
        if (saveSystem)
        {
            saveSystem.WorldLoaded -= OnWorldLoaded;

            if (saveRegistered)
                saveSystem.Unregister(this);
        }

        saveRegistered = false;
        saveSystem = null;

        ClearRuntimeChunks();

        if (Instance == this)
            Instance = null;
    }

    private void OnValidate()
    {
        chunkSize.x = Mathf.Max(0.01f, chunkSize.x);
        chunkSize.y = Mathf.Max(0.01f, chunkSize.y);

        loadRadius = Mathf.Max(0, loadRadius);

        unloadRadius =
            Mathf.Max(loadRadius, unloadRadius);

        maxLoadsPerFrame =
            Mathf.Max(1, maxLoadsPerFrame);

        refreshInterval =
            Mathf.Max(0.02f, refreshInterval);

        findPlayerInterval =
            Mathf.Max(0.1f, findPlayerInterval);

        navMeshUpdateDelay =
            Mathf.Max(0f, navMeshUpdateDelay);

        gizmoRadius = Mathf.Clamp(gizmoRadius, 0, 15);

        if (chunkPrefabs == null)
            return;

        foreach (ZimboChunkPrefabOption option in chunkPrefabs)
        {
            if (option != null)
                option.weight = Mathf.Max(1, option.weight);
        }
    }

    private void OnDrawGizmosSelected()
    {
        if (!showChunkGizmos)
            return;

        Vector2Int center =
            player
                ? WorldToChunkCoordinate(player.position)
                : hasCurrentChunk
                    ? currentChunk
                    : Vector2Int.zero;

        int radius = Mathf.Clamp(gizmoRadius, 0, 15);

        for (int x = -radius; x <= radius; x++)
        {
            for (int z = -radius; z <= radius; z++)
            {
                Vector2Int coordinate =
                    center + new Vector2Int(x, z);

                bool loaded =
                    loadedChunks.ContainsKey(coordinate);

                bool withinLoadRadius =
                    Mathf.Abs(x) <= loadRadius &&
                    Mathf.Abs(z) <= loadRadius;

                Gizmos.color = loaded
                    ? Color.yellow
                    : withinLoadRadius
                        ? Color.cyan
                        : Color.gray;

                Vector3 centerPoint =
                    ChunkCoordinateToWorld(coordinate) +
                    new Vector3(
                        chunkLocalMinimum.x +
                            chunkSize.x * 0.5f,
                        0.04f,
                        chunkLocalMinimum.y +
                            chunkSize.y * 0.5f
                    );

                Gizmos.DrawWireCube(
                    centerPoint,
                    new Vector3(
                        Mathf.Max(0.01f, chunkSize.x),
                        0.02f,
                        Mathf.Max(0.01f, chunkSize.y)
                    )
                );
            }
        }
    }
}
