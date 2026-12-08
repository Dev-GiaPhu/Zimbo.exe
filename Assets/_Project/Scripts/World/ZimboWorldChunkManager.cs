
using System;
using System.Collections.Generic;
using UnityEngine;
using Unity.AI.Navigation;

/// <summary>
/// Một loại Chunk dựng sẵn. ID là khóa ổn định trong World Save.
/// </summary>
[Serializable]
public class ZimboChunkPrefabOption
{
    [Tooltip("ID duy nhất của loại Chunk. Ví dụ: chunk_grass_01.\n" +
             "Không đổi ID sau khi đã lưu World.")]
    public string id = "chunk_grass_01";

    [Tooltip("Prefab Chunk nguyên khối có Tilemap, decor và Collider.\n" +
             "Không kéo GameObject trong Scene vào đây.")]
    public GameObject prefab;

    [Tooltip("Trọng số sinh Chunk mới. Giá trị tối thiểu 1.\n" +
             "Nếu các Weight bằng nhau, các loại có cơ hội ngang nhau.\n" +
             "Luật kề có thể loại những ứng viên không hợp lệ.")]
    public int weight = 1;
}

/// <summary>
/// Một cặp Chunk không được chung cạnh theo X hoặc Z.
/// Quy tắc đối xứng: A-B cũng là B-A.
/// </summary>
[Serializable]
public class ZimboChunkAdjacencyBlock
{
    [Tooltip("ID loại Chunk đầu tiên trong cặp không được đứng cạnh nhau.")]
    public string firstChunkId;

    [Tooltip("ID loại Chunk thứ hai trong cặp không được đứng cạnh nhau.")]
    public string secondChunkId;
}

[Serializable]
public class ZimboChunkLayoutEntry
{
    public int x;
    public int z;
    public string prefabId;
}

/// <summary>
/// Snapshot ID prefab đã khám phá. Giữ phiên bản 1 cho Save cũ.
/// </summary>
[Serializable]
public class ZimboChunkLayoutState
{
    public int version = 1;

    public List<ZimboChunkLayoutEntry> entries =
        new List<ZimboChunkLayoutEntry>();
}

/// <summary>
/// M07 - Quản lý World Chunk vô hạn.
///
/// - Lưu/tải bố cục theo Seed và tọa độ.
/// - Streaming Chunk và cập nhật NavMesh runtime.
/// - Quy tắc kề 4 hướng, không dựa vào thứ tự khám phá.
/// - Khi mọi cặp được phép và Weight bằng nhau, phân bố
///   các loại Chunk xen kẽ theo nhóm 2x2 để tránh cụm
///   toàn một loại; không ưu tiên Chunk chuyển tiếp.
/// - Với luật cấm, dùng 2 nhóm ô xen kẽ và Chunk chuyển tiếp
///   bảo đảm luôn có ít nhất một ứng viên hợp lệ.
/// - Không thay đổi bố cục đã ghi trong World Save.
/// </summary>
[DisallowMultipleComponent]
[DefaultExecutionOrder(600)]
public sealed partial class ZimboWorldChunkManager :
    MonoBehaviour, IZimboWorldSaveParticipant
{
    public static ZimboWorldChunkManager Instance
    {
        get;
        private set;
    }

    [Header("1. Tham chiếu")]

    [Tooltip(
        "Transform Player dùng để xác định vùng Chunk.\n" +
        "Nếu trống, tự tìm ZimboPlayerMovement đang hoạt động."
    )]
    [SerializeField] private Transform player;

    [Tooltip(
        "NavMeshSurface trên ZimboNavigation.\n" +
        "Cập nhật đường đi sau khi load/unload Chunk."
    )]
    [SerializeField] private NavMeshSurface navigationSurface;

    [Tooltip(
        "Transform cha của các Chunk runtime.\n" +
        "Nếu trống, tự tạo child Runtime Chunks."
    )]
    [SerializeField] private Transform runtimeChunkRoot;

    [Header("2. Thư viện Chunk")]

    [Tooltip(
        "Danh sách tất cả Chunk prefab nguyên khối.\n" +
        "Mỗi loại có ID riêng, Prefab và Weight >= 1.\n" +
        "Không đổi ID sau khi World đã lưu dữ liệu."
    )]
    [SerializeField]
    private ZimboChunkPrefabOption[] chunkPrefabs =
    {
        new ZimboChunkPrefabOption()
    };

    [Header("2A. Quy tắc kề Chunk")]

    [Tooltip(
        "Bật kiểm tra loại Chunk nào được đứng cạnh nhau.\n" +
        "Tắt: tất cả cặp đều được phép.\n" +
        "World đã lưu giữ nguyên bố cục cũ."
    )]
    [SerializeField]
    private bool enableAdjacencyRules = false;

    [Tooltip(
        "ID Chunk chuyển tiếp tương thích với MỌI loại Chunk.\n" +
        "Ví dụ chunk_grass_01. Chỉ dùng để bảo đảm\n" +
        "luôn chọn được ứng viên khi có cặp bị cấm.\n" +
        "KHÔNG tăng xác suất xuất hiện của Chunk này."
    )]
    [SerializeField]
    private string universalConnectorChunkId =
        "chunk_grass_01";

    [SerializeField, HideInInspector]
    private List<ZimboChunkAdjacencyBlock> blockedNeighborPairs =
        new List<ZimboChunkAdjacencyBlock>();

    [Header("3. Lưới tọa độ World")]

    [Tooltip(
        "Gốc World của Chunk tọa độ (0,0).\n" +
        "Không phụ thuộc vị trí của Manager.\n" +
        "Không thay đổi nếu World đã được lưu."
    )]
    [SerializeField]
    private Vector3 worldOrigin = Vector3.zero;

    [Tooltip(
        "Kích thước Chunk trên XZ, đơn vị Unity.\n" +
        "X là chiều rộng, Y của Vector2 là chiều sâu Z.\n" +
        "Mặc định 16x16."
    )]
    [SerializeField]
    private Vector2 chunkSize =
        new Vector2(16f, 16f);

    [Tooltip(
        "Góc nhỏ nhất của Tilemap so với Chunk root.\n" +
        "X ứng với World X, Y ứng với World Z.\n" +
        "Với ô -8 đến 7, đặt (-8,-8)."
    )]
    [SerializeField]
    private Vector2 chunkLocalMinimum =
        new Vector2(-8f, -8f);

    [Header("4. Streaming")]

    [Tooltip(
        "Số Chunk mỗi phía cần tải quanh Player.\n" +
        "0: 1 Chunk; 1: 3x3; 2: 5x5."
    )]
    [SerializeField]
    private int loadRadius = 2;

    [Tooltip(
        "Bán kính giữ Chunk trước khi unload.\n" +
        "Không nhỏ hơn Load Radius. Nên lớn hơn để tránh giật."
    )]
    [SerializeField]
    private int unloadRadius = 3;

    [Tooltip(
        "Số Chunk tối đa Instantiate trong một frame.\n" +
        "Mặc định 1 để hạn chế giật khi tải Tilemap."
    )]
    [SerializeField]
    private int maxLoadsPerFrame = 1;

    [Tooltip(
        "Khoảng thời gian quét lại vùng Chunk, giây thực.\n" +
        "Khi Player đổi Chunk sẽ quét ngay."
    )]
    [SerializeField]
    private float refreshInterval = 0.25f;

    [Tooltip(
        "Thời gian tối thiểu giữa các lần tìm Player,\n" +
        "nếu chưa có tham chiếu. Đơn vị giây thực."
    )]
    [SerializeField]
    private float findPlayerInterval = 1f;

    [Header("5. NavMesh Runtime")]

    [Tooltip(
        "Bật cập nhật NavMesh khi Chunk thay đổi.\n" +
        "Build lần đầu, các lần sau cập nhật bất đồng bộ.\n" +
        "Tắt có thể khiến Zimbo không tìm được đường."
    )]
    [SerializeField]
    private bool updateNavMesh = true;

    [Tooltip(
        "Thời gian gom các thay đổi Chunk trước khi\n" +
        "cập nhật NavMesh, đơn vị giây thực."
    )]
    [SerializeField]
    private float navMeshUpdateDelay = 0.35f;

    [Header("6. Debug")]

    [Tooltip(
        "In tọa độ, ID và nguồn dữ liệu mỗi lần Load Chunk.\n" +
        "[Save] là ID cũ; [New] là ID vừa chọn.\n" +
        "Tắt sau khi kiểm thử."
    )]
    [SerializeField]
    private bool logChunkEvents = false;

    [Tooltip(
        "Vẽ lưới Chunk trong Scene View khi chọn Manager.\n" +
        "Vàng: đang tải; Cyan: vùng load; Xám: còn lại."
    )]
    [SerializeField]
    private bool showChunkGizmos = true;

    [Tooltip(
        "Số ô Chunk mỗi phía để vẽ Gizmos.\n" +
        "Không ảnh hưởng Streaming."
    )]
    [SerializeField]
    private int gizmoRadius = 3;

    private readonly Dictionary<string, ZimboChunkPrefabOption>
        prefabLookup =
            new Dictionary<string, ZimboChunkPrefabOption>();

    private readonly List<ZimboChunkPrefabOption>
        validPrefabs =
            new List<ZimboChunkPrefabOption>();

    private readonly HashSet<string>
        blockedPairLookup =
            new HashSet<string>(StringComparer.Ordinal);

    private readonly List<ZimboChunkPrefabOption>
        adjacencyCandidates =
            new List<ZimboChunkPrefabOption>();

    private readonly Dictionary<Vector2Int, string>
        discoveredChunks =
            new Dictionary<Vector2Int, string>();

    private readonly Dictionary<Vector2Int, GameObject>
        loadedChunks =
            new Dictionary<Vector2Int, GameObject>();

    private readonly List<Vector2Int>
        pendingLoads =
            new List<Vector2Int>();

    private readonly List<Vector2Int>
        unloadBuffer =
            new List<Vector2Int>();

    private readonly HashSet<Vector2Int>
        failedCoordinates =
            new HashSet<Vector2Int>();

    private static readonly Vector2Int[] CardinalDirections =
    {
        new Vector2Int(1, 0),
        new Vector2Int(-1, 0),
        new Vector2Int(0, 1),
        new Vector2Int(0, -1)
    };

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

    // Chỉ áp dụng cân bằng theo nhóm 2x2 khi mọi Weight
    // bằng nhau và không có cặp Chunk bị cấm.
    private bool useBalancedDistribution;

    public string SaveKey => "core.world-chunks";

    public int LoadedChunkCount => loadedChunks.Count;
    public int DiscoveredChunkCount => discoveredChunks.Count;

    public Vector2Int CurrentChunk => currentChunk;

    public bool AdjacencyRulesEnabled =>
        enableAdjacencyRules;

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
                "[Zimbo World] Cấu hình Chunk không hợp lệ. " +
                "Kiểm tra ID, prefab và luật kề.",
                this
            );

            enabled = false;
        }
    }

    private void OnEnable()
    {
        if (Instance == null)
            Instance = this;

        if (Instance == this)
            ConnectSaveSystem();
    }

    private void Start()
    {
        if (!configurationValid)
            return;

        if (!runtimeChunkRoot)
        {
            GameObject container =
                new GameObject("Runtime Chunks");

            runtimeChunkRoot = container.transform;
            runtimeChunkRoot.SetParent(transform, false);
        }

        ConnectSaveSystem();
        FindPlayerIfNeeded();
    }

    private void Update()
    {
        if (HandleOnlineStreamingUpdate())
            return;

        if (!configurationValid || !ConnectSaveSystem())
            return;

        FindPlayerIfNeeded();

        if (!player)
            return;

        Vector2Int coordinate =
            WorldToChunkCoordinate(player.position);

        bool changed =
            !hasCurrentChunk ||
            currentChunk != coordinate;

        if (changed ||
            Time.unscaledTime >= nextRefreshAt)
        {
            currentChunk = coordinate;
            hasCurrentChunk = true;

            nextRefreshAt =
                Time.unscaledTime +
                Mathf.Max(0.02f, refreshInterval);

            RefreshChunkRequests();
        }

        LoadPendingChunks();
        UpdateNavigationIfNeeded();
    }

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
        if (player ||
            Time.unscaledTime < nextFindPlayerAt)
        {
            return;
        }

        nextFindPlayerAt =
            Time.unscaledTime +
            Mathf.Max(0.1f, findPlayerInterval);

        ZimboPlayerMovement found =
            FindFirstObjectByType<ZimboPlayerMovement>();

        if (found)
            player = found.transform;
    }

    public Vector2Int WorldToChunkCoordinate(
        Vector3 position)
    {
        float minimumX =
            worldOrigin.x + chunkLocalMinimum.x;

        float minimumZ =
            worldOrigin.z + chunkLocalMinimum.y;

        return new Vector2Int(
            Mathf.FloorToInt(
                (position.x - minimumX) /
                Mathf.Max(0.01f, chunkSize.x)
            ),
            Mathf.FloorToInt(
                (position.z - minimumZ) /
                Mathf.Max(0.01f, chunkSize.y)
            )
        );
    }

    public Vector3 ChunkCoordinateToWorld(
        Vector2Int coordinate)
    {
        return worldOrigin + new Vector3(
            coordinate.x * chunkSize.x,
            0f,
            coordinate.y * chunkSize.y
        );
    }

    public string GetStableChunkId(
        Vector2Int coordinate)
    {
        string worldId = saveSystem
            ? saveSystem.WorldId
            : string.Empty;

        return worldId + ":chunk:" +
            coordinate.x + ":" +
            coordinate.y;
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

    
    // ========================================
    // CORE-01 - WORLD NAVIGATION API
    // ========================================

    /// <summary>
    /// Kích thước Chunk chuẩn trong World.
    /// Không lấy từ Collider.bounds.
    /// </summary>
    public Vector2 NavigationChunkSize =>
        chunkSize;

    /// <summary>
    /// Góc nhỏ nhất của Chunk trên mặt phẳng XZ.
    /// </summary>
    public Vector2 NavigationChunkLocalMinimum =>
        chunkLocalMinimum;

    /// <summary>
    /// Tọa độ World của góc nhỏ nhất một Chunk.
    /// </summary>
    public Vector3 NavigationChunkMinimumWorld(
        Vector2Int coordinate)
    {
        Vector3 origin =
            ChunkCoordinateToWorld(coordinate);

        return new Vector3(
            origin.x + chunkLocalMinimum.x,
            origin.y,
            origin.z + chunkLocalMinimum.y
        );
    }

    /// <summary>
    /// Xác định loại Chunk ở bất kỳ tọa độ.
    ///
    /// - Đã có trong Save: ưu tiên ID đã lưu.
    /// - Chưa khám phá: dùng Seed và cùng thuật
    ///   toán SelectPrefabId của Chunk Manager.
    /// - Không Instantiate GameObject.
    /// - Không đánh dấu Chunk là đã khám phá.
    ///
    /// Dùng chung cho gameplay và World Navigation.
    /// </summary>
    public bool TryResolveChunkPrefabId(
        Vector2Int coordinate,
        out string prefabId)
    {
        prefabId = null;

        if (!configurationValid ||
            !saveSystem ||
            !saveSystem.IsReady)
        {
            return false;
        }

        if (discoveredChunks.TryGetValue(
            coordinate,
            out string savedId))
        {
            prefabId = savedId;
        }
        else
        {
            prefabId = SelectPrefabId(coordinate);
        }

        if (string.IsNullOrWhiteSpace(prefabId))
        {
            prefabId = null;
            return false;
        }

        prefabId = prefabId.Trim();

        // Không cho dùng dữ liệu điều hướng
        // của một loại Chunk không tồn tại.
        return prefabLookup.ContainsKey(prefabId);
    }

    // ========================================
    // END CORE-01 WORLD NAVIGATION API
    // ========================================


    public bool CanNeighbor(
        string firstId,
        string secondId)
    {
        if (!enableAdjacencyRules)
            return true;

        if (string.IsNullOrWhiteSpace(firstId) ||
            string.IsNullOrWhiteSpace(secondId))
        {
            return false;
        }

        return !blockedPairLookup.Contains(
            MakePairKey(
                firstId.Trim(),
                secondId.Trim()
            )
        );
    }

    private bool BuildPrefabLookup()
    {
        prefabLookup.Clear();
        validPrefabs.Clear();
        blockedPairLookup.Clear();
        adjacencyCandidates.Clear();

        useBalancedDistribution = false;

        if (chunkPrefabs == null ||
            chunkPrefabs.Length == 0)
        {
            return false;
        }

        int firstWeight = -1;
        bool equalWeights = true;

        foreach (ZimboChunkPrefabOption option in chunkPrefabs)
        {
            if (option == null ||
                !option.prefab ||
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

            if (firstWeight < 0)
            {
                firstWeight = option.weight;
            }
            else if (option.weight != firstWeight)
            {
                equalWeights = false;
            }

            prefabLookup.Add(id, option);
            validPrefabs.Add(option);
        }

        if (enableAdjacencyRules &&
            !ValidateAdjacencyRules())
        {
            return false;
        }

        // Một nhóm 2x2 có bốn vị trí.
        // Khi có 2-4 loại, Weight ngang nhau và
        // không cấm cặp nào, dùng phân bố cân bằng.
        useBalancedDistribution =
            equalWeights &&
            validPrefabs.Count >= 2 &&
            validPrefabs.Count <= 4 &&
            blockedPairLookup.Count == 0;

        return true;
    }

    private bool ValidateAdjacencyRules()
    {
        if (string.IsNullOrWhiteSpace(
            universalConnectorChunkId))
        {
            Debug.LogError(
                "[Zimbo World] Thiếu ID Chunk chuyển tiếp.",
                this
            );

            return false;
        }

        universalConnectorChunkId =
            universalConnectorChunkId.Trim();

        if (!prefabLookup.ContainsKey(
            universalConnectorChunkId))
        {
            Debug.LogError(
                "[Zimbo World] Chunk chuyển tiếp không tồn tại: " +
                universalConnectorChunkId,
                this
            );

            return false;
        }

        if (blockedNeighborPairs == null)
            return true;

        foreach (ZimboChunkAdjacencyBlock rule
                 in blockedNeighborPairs)
        {
            if (rule == null ||
                string.IsNullOrWhiteSpace(rule.firstChunkId) ||
                string.IsNullOrWhiteSpace(rule.secondChunkId))
            {
                Debug.LogError(
                    "[Zimbo World] Có luật kề thiếu ID.",
                    this
                );

                return false;
            }

            string a = rule.firstChunkId.Trim();
            string b = rule.secondChunkId.Trim();

            if (!prefabLookup.ContainsKey(a) ||
                !prefabLookup.ContainsKey(b))
            {
                Debug.LogError(
                    "[Zimbo World] Luật kề tham chiếu " +
                    "Chunk không tồn tại: " +
                    a + " / " + b,
                    this
                );

                return false;
            }

            if (a == universalConnectorChunkId ||
                b == universalConnectorChunkId)
            {
                Debug.LogError(
                    "[Zimbo World] Không thể cấm " +
                    "Chunk chuyển tiếp đứng cạnh loại khác: " +
                    a + " / " + b,
                    this
                );

                return false;
            }

            blockedPairLookup.Add(
                MakePairKey(a, b)
            );
        }

        return true;
    }

    private static string MakePairKey(
        string first,
        string second)
    {
        if (string.CompareOrdinal(first, second) > 0)
        {
            string temp = first;
            first = second;
            second = temp;
        }

        return first.Length + ":" + first +
            "|" + second.Length + ":" + second;
    }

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

        int result =
            (ax * ax + az * az).CompareTo(
                bx * bx + bz * bz
            );

        if (result != 0)
            return result;

        result = a.x.CompareTo(b.x);

        return result != 0
            ? result
            : a.y.CompareTo(b.y);
    }

    private void LoadPendingChunks()
    {
        int budget = Mathf.Max(
            1,
            maxLoadsPerFrame
        );

        while (budget > 0 && pendingLoads.Count > 0)
        {
            Vector2Int coordinate = pendingLoads[0];
            pendingLoads.RemoveAt(0);

            LoadChunk(coordinate);

            budget--;
        }
    }

    private void LoadChunk(
        Vector2Int coordinate)
    {
        if (loadedChunks.ContainsKey(coordinate))
            return;

        bool fromSave =
            discoveredChunks.TryGetValue(
                coordinate,
                out string prefabId
            );

        if (!fromSave)
            prefabId = SelectPrefabId(coordinate);

        if (string.IsNullOrEmpty(prefabId) ||
            !prefabLookup.TryGetValue(
                prefabId,
                out ZimboChunkPrefabOption option))
        {
            Debug.LogError(
                "[Zimbo World] Không tìm được Chunk tại " +
                coordinate +
                ". ID Save: " + prefabId +
                ". Không tự thay bằng prefab khác.",
                this
            );

            failedCoordinates.Add(coordinate);
            return;
        }

        GameObject instance;

        try
        {
            instance = Instantiate(
                option.prefab,
                ChunkCoordinateToWorld(coordinate),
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

        if (!fromSave)
        {
            discoveredChunks.Add(
                coordinate,
                prefabId
            );
        }
        else if (enableAdjacencyRules)
        {
            WarnAboutLegacyNeighbors(
                coordinate,
                prefabId
            );
        }

        MarkNavigationDirty();

        if (logChunkEvents)
        {
            Debug.Log(
                "[Zimbo World] Load " +
                coordinate + " -> " + prefabId +
                (fromSave
                    ? " [Save]"
                    : useBalancedDistribution
                        ? " [New/Balanced]"
                        : " [New/Weighted]"),
                this
            );
        }
    }

    /// <summary>
    /// Không sửa các Chunk đã lưu chỉ vì thay luật kề.
    /// Nếu Save cũ có cặp không hợp lệ, chỉ cảnh báo.
    /// </summary>
    private void WarnAboutLegacyNeighbors(
        Vector2Int coordinate,
        string prefabId)
    {
        foreach (Vector2Int offset in CardinalDirections)
        {
            Vector2Int neighbor =
                coordinate + offset;

            if (!discoveredChunks.TryGetValue(
                neighbor,
                out string neighborId))
            {
                continue;
            }

            if (CanNeighbor(prefabId, neighborId))
                continue;

            bool logThisSide =
                coordinate.x < neighbor.x ||
                (
                    coordinate.x == neighbor.x &&
                    coordinate.y < neighbor.y
                );

            if (!logThisSide)
                continue;

            Debug.LogWarning(
                "[Zimbo World] World Save có hai " +
                "Chunk không phù hợp luật kề mới: " +
                coordinate + "=" + prefabId +
                " và " +
                neighbor + "=" + neighborId +
                ". Giữ nguyên dữ liệu cũ.",
                this
            );
        }
    }

    /// <summary>
    /// Chọn Chunk ở một tọa độ chưa khám phá.
    /// Kết quả dựa trên World Seed và tọa độ.
    /// </summary>
    private string SelectPrefabId(
        Vector2Int coordinate)
    {
        if (validPrefabs.Count == 1)
            return validPrefabs[0].id.Trim();

        if (useBalancedDistribution)
            return SelectBalancedPrefab(coordinate);

        if (!enableAdjacencyRules ||
            blockedPairLookup.Count == 0)
        {
            return SelectWeightedPrefab(
                coordinate,
                validPrefabs
            );
        }

        // Chia lưới thành hai nhóm chẵn/lẻ.
        // Mọi hàng xóm chung cạnh thuộc nhóm đối diện.
        bool primary =
            ((coordinate.x ^ coordinate.y) & 1) == 0;

        adjacencyCandidates.Clear();

        if (primary)
        {
            // Khi đã có Chunk thuộc Save cũ,
            // kiểm tra để không tạo cặp bị cấm.
            foreach (ZimboChunkPrefabOption candidate
                     in validPrefabs)
            {
                if (CompatibleWithDiscoveredNeighbors(
                    coordinate,
                    candidate.id.Trim()))
                {
                    adjacencyCandidates.Add(candidate);
                }
            }
        }
        else
        {
            // Hàng xóm thuộc nhóm chẵn.
            // Có thể tính trước từ Seed mà không
            // cần Instantiate các Chunk đó.
            foreach (ZimboChunkPrefabOption candidate
                     in validPrefabs)
            {
                bool allowed = true;
                string candidateId = candidate.id.Trim();

                foreach (Vector2Int offset
                         in CardinalDirections)
                {
                    Vector2Int neighbor =
                        coordinate + offset;

                    string neighborId =
                        GetPrimaryNeighborId(neighbor);

                    if (!CanNeighbor(
                        candidateId,
                        neighborId))
                    {
                        allowed = false;
                        break;
                    }
                }

                if (allowed)
                    adjacencyCandidates.Add(candidate);
            }
        }

        if (adjacencyCandidates.Count > 0)
        {
            return SelectWeightedPrefab(
                coordinate,
                adjacencyCandidates
            );
        }

        // Phương án dự phòng khi dữ liệu Save cũ
        // hoặc luật kề khiến không có ứng viên khác.
        Debug.LogWarning(
            "[Zimbo World] Không có ứng viên " +
            "phù hợp tại " + coordinate +
            ". Dùng Chunk chuyển tiếp " +
            universalConnectorChunkId + ".",
            this
        );

        return universalConnectorChunkId;
    }

    private bool CompatibleWithDiscoveredNeighbors(
        Vector2Int coordinate,
        string candidateId)
    {
        foreach (Vector2Int offset in CardinalDirections)
        {
            if (!discoveredChunks.TryGetValue(
                coordinate + offset,
                out string neighborId))
            {
                continue;
            }

            if (!CanNeighbor(
                candidateId,
                neighborId))
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>
    /// Lấy ID hàng xóm nhóm chẵn.
    /// Ưu tiên ID đã khám phá.
    /// Nếu chưa có thì tính từ Seed.
    /// </summary>
    private string GetPrimaryNeighborId(
        Vector2Int coordinate)
    {
        if (discoveredChunks.TryGetValue(
            coordinate,
            out string prefabId))
        {
            return prefabId;
        }

        return SelectWeightedPrefab(
            coordinate,
            validPrefabs
        );
    }

    /// <summary>
    /// Phân bố cân bằng theo nhóm 2x2.
    ///
    /// Áp dụng khi các Weight bằng nhau và
    /// tất cả các cặp Chunk đều được phép.
    ///
    /// Với 4 loại:
    /// - Mỗi nhóm 2x2 có đủ 4 loại Chunk.
    /// - Thứ tự được xáo theo World Seed.
    /// - Không ưu tiên Chunk chuyển tiếp.
    ///
    /// Không phụ thuộc thứ tự Player khám phá.
    /// </summary>
    private string SelectBalancedPrefab(
        Vector2Int coordinate)
    {
        int count = validPrefabs.Count;

        int blockX =
            FloorDivideByTwo(coordinate.x);

        int blockZ =
            FloorDivideByTwo(coordinate.y);

        uint state = HashCoordinate(
            saveSystem.WorldSeed,
            new Vector2Int(blockX, blockZ)
        );

        // Tạo thứ tự mới cho từng nhóm 2x2.
        int[] order = new int[count];

        for (int i = 0; i < count; i++)
            order[i] = i;

        // Xáo thứ tự Fisher-Yates
        // bằng hash xác định từ World Seed.
        for (int i = count - 1; i > 0; i--)
        {
            state = MixHash(
                state + 0x9E3779B9u
            );

            int j =
                (int)(state % (uint)(i + 1));

            int temporary = order[i];
            order[i] = order[j];
            order[j] = temporary;
        }

        int localX = coordinate.x & 1;
        int localZ = coordinate.y & 1;

        int index =
            (localZ * 2 + localX) % count;

        return validPrefabs[
            order[index]
        ].id.Trim();
    }

    /// <summary>
    /// Chia lấy sàn cho 2.
    /// Hỗ trợ tọa độ Chunk âm.
    /// </summary>
    private static int FloorDivideByTwo(
        int value)
    {
        int result = value / 2;

        if (value < 0 && (value & 1) != 0)
            result--;

        return result;
    }

    /// <summary>
    /// Chọn Chunk theo trọng số.
    /// Hash phụ thuộc World Seed và tọa độ.
    /// Không dùng UnityEngine.Random toàn cục.
    /// </summary>
    private string SelectWeightedPrefab(
        Vector2Int coordinate,
        IList<ZimboChunkPrefabOption> candidates)
    {
        if (candidates == null ||
            candidates.Count == 0)
        {
            return null;
        }

        if (candidates.Count == 1)
            return candidates[0].id.Trim();

        uint hash = HashCoordinate(
            saveSystem.WorldSeed,
            coordinate
        );

        ulong totalWeight = 0;

        foreach (ZimboChunkPrefabOption option
                 in candidates)
        {
            totalWeight += (ulong)option.weight;
        }

        if (totalWeight == 0)
            return null;

        ulong ticket = hash % totalWeight;

        foreach (ZimboChunkPrefabOption option
                 in candidates)
        {
            ulong weight = (ulong)option.weight;

            if (ticket < weight)
                return option.id.Trim();

            ticket -= weight;
        }

        return candidates[
            candidates.Count - 1
        ].id.Trim();
    }

    /// <summary>
    /// Hash ổn định theo Seed và tọa độ.
    /// Không dùng string.GetHashCode.
    /// </summary>
    private static uint HashCoordinate(
        int seed,
        Vector2Int coordinate)
    {
        unchecked
        {
            uint hash =
                (uint)seed ^ 0x9E3779B9u;

            hash ^=
                (uint)coordinate.x * 0x85EBCA6Bu;

            hash = MixHash(hash);

            hash ^=
                (uint)coordinate.y * 0xC2B2AE35u;

            return MixHash(hash);
        }
    }

    private static uint MixHash(
        uint value)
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

        foreach (
            KeyValuePair<Vector2Int, GameObject> pair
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

        foreach (Vector2Int coordinate
                 in unloadBuffer)
        {
            GameObject instance =
                loadedChunks[coordinate];

            loadedChunks.Remove(coordinate);

            if (instance)
            {
                instance.SetActive(false);
                Destroy(instance);
            }

            MarkNavigationDirty();

            if (logChunkEvents)
            {
                Debug.Log(
                    "[Zimbo World] Unload " +
                    coordinate,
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
    /// Giữ nguyên hệ thống NavMesh runtime hiện có.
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
            Time.unscaledTime < nextNavMeshUpdateAt ||
            !navigationSurface.isActiveAndEnabled)
        {
            return;
        }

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
                "[Zimbo World] Không cập nhật được " +
                "NavMesh:\n" + exception,
                this
            );

            MarkNavigationDirty();
        }
    }

    /// <summary>
    /// Dọn Chunk runtime khi đổi World.
    /// Không tự xóa lịch sử Chunk đã khám phá.
    /// </summary>
    private void ClearRuntimeChunks()
    {
        foreach (GameObject instance
                 in loadedChunks.Values)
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
        ClearRuntimeChunks();
        nextRefreshAt = 0f;

        if (logChunkEvents)
        {
            Debug.Log(
                "[Zimbo World] Đổi World: " +
                saveSystem.WorldId +
                ", Seed: " +
                saveSystem.WorldSeed,
                this
            );
        }
    }

    /// <summary>
    /// Lưu danh sách tất cả Chunk đã khám phá.
    /// Giữ phiên bản Save 1.
    /// </summary>
    public string CaptureWorldState()
    {
        ZimboChunkLayoutState state =
            new ZimboChunkLayoutState();

        foreach (
            KeyValuePair<Vector2Int, string> pair
            in discoveredChunks)
        {
            state.entries.Add(
                new ZimboChunkLayoutEntry
                {
                    x = pair.Key.x,
                    z = pair.Key.y,
                    prefabId = pair.Value
                }
            );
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
    /// Khôi phục bố cục Chunk từ World Save.
    /// Không tự phân bố lại Chunk đã lưu.
    /// </summary>
    public void ApplyWorldState(
        string json)
    {
        if (string.IsNullOrWhiteSpace(json))
        {
            throw new InvalidOperationException(
                "Snapshot bố cục Chunk bị rỗng."
            );
        }

        ZimboChunkLayoutState state =
            JsonUtility.FromJson<ZimboChunkLayoutState>(
                json
            );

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

        foreach (ZimboChunkLayoutEntry entry
                 in state.entries)
        {
            if (entry == null ||
                string.IsNullOrWhiteSpace(entry.prefabId))
            {
                throw new InvalidOperationException(
                    "Chunk Save có mục thiếu dữ liệu."
                );
            }

            Vector2Int coordinate =
                new Vector2Int(
                    entry.x,
                    entry.z
                );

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

        // Chỉ thay đổi dữ liệu sau khi kiểm tra
        // toàn bộ snapshot thành công.
        ClearRuntimeChunks();

        discoveredChunks.Clear();

        foreach (
            KeyValuePair<Vector2Int, string> pair
            in restored)
        {
            discoveredChunks.Add(
                pair.Key,
                pair.Value
            );
        }
    }

    /// <summary>
    /// Khởi tạo dữ liệu bố cục cho World mới.
    /// </summary>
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
        chunkSize.x =
            Mathf.Max(0.01f, chunkSize.x);

        chunkSize.y =
            Mathf.Max(0.01f, chunkSize.y);

        loadRadius =
            Mathf.Max(0, loadRadius);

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

        gizmoRadius =
            Mathf.Clamp(gizmoRadius, 0, 15);

        if (chunkPrefabs == null)
            return;

        foreach (ZimboChunkPrefabOption option
                 in chunkPrefabs)
        {
            if (option != null)
            {
                option.weight =
                    Mathf.Max(1, option.weight);
            }
        }
    }

    private void OnDrawGizmosSelected()
    {
        if (!showChunkGizmos)
            return;

        Vector2Int center =
            player
                ? WorldToChunkCoordinate(
                    player.position
                )
                : hasCurrentChunk
                    ? currentChunk
                    : Vector2Int.zero;

        int radius = Mathf.Clamp(
            gizmoRadius,
            0,
            15
        );

        for (int x = -radius; x <= radius; x++)
        {
            for (int z = -radius; z <= radius; z++)
            {
                Vector2Int coordinate =
                    center + new Vector2Int(x, z);

                bool loaded =
                    loadedChunks.ContainsKey(
                        coordinate
                    );

                bool withinLoad =
                    Mathf.Abs(x) <= loadRadius &&
                    Mathf.Abs(z) <= loadRadius;

                Gizmos.color = loaded
                    ? Color.yellow
                    : withinLoad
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
                        Mathf.Max(
                            0.01f,
                            chunkSize.x
                        ),
                        0.02f,
                        Mathf.Max(
                            0.01f,
                            chunkSize.y
                        )
                    )
                );
            }
        }
    }
}
