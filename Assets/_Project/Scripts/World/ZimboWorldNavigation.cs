
using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Tra cứu điều hướng tại mọi tọa độ World.
///
/// Không Instantiate Chunk.
/// Không dùng Collider hoặc NavMesh ở Chunk unload.
///
/// Chỉ dùng một thuật toán xác định Chunk từ
/// ZimboWorldChunkManager để tránh khác biệt
/// giữa địa hình thật và bản đồ mô phỏng.
///
/// Có thể dùng trên máy chủ sau khi triển khai
/// server-authoritative Multiplayer.
/// </summary>
[DisallowMultipleComponent]
[DefaultExecutionOrder(650)]
public sealed class ZimboWorldNavigation : MonoBehaviour
{
    private struct PathNode
    {
        public float g;
        public long parent;
        public bool closed;
    }

    private struct HeapItem
    {
        public long key;
        public float f;
    }

    [Header("1. Tham chiếu")]

    [Tooltip(
        "Chunk Manager chứa thuật toán Seed " +
        "và dữ liệu Chunk đã lưu."
    )]
    [SerializeField]
    private ZimboWorldChunkManager chunkManager;

    [Header("2. Navigation Database")]

    [Tooltip(
        "Danh sách dữ liệu điều hướng được xuất " +
        "từ các Chunk prefab. Có thể dùng nút Bake " +
        "trong Tools/Zimbo/World Navigation Baker."
    )]
    [SerializeField]
    private List<ZimboChunkNavigationEntry> entries =
        new List<ZimboChunkNavigationEntry>();

    [Header("3. Tìm đường")]

    [Tooltip(
        "Số ô được kiểm tra tối đa trong mỗi lần A*. " +
        "Đây là giới hạn CPU, không phải giới hạn " +
        "di chuyển của Zimbo trong World."
    )]
    [Min(64)]
    [SerializeField]
    private int maxExpandedNodes = 4096;

    [Header("4. Debug")]

    [Tooltip(
        "In cảnh báo khi thiếu dữ liệu điều hướng. " +
        "Mỗi loại lỗi chỉ được cảnh báo một lần."
    )]
    [SerializeField]
    private bool logMissingNavigation = true;

    private readonly Dictionary<string, ZimboChunkNavigationData>
        lookup =
            new Dictionary<string, ZimboChunkNavigationData>(
                StringComparer.Ordinal
            );

    private readonly HashSet<string> warnings =
        new HashSet<string>(StringComparer.Ordinal);

    private readonly Dictionary<long, PathNode> visited =
        new Dictionary<long, PathNode>(4096);

    private readonly List<HeapItem> heap =
        new List<HeapItem>(4096);

    private readonly List<long> reversed =
        new List<long>(128);

    private static readonly Vector2Int[] Directions =
    {
        new Vector2Int(1, 0),
        new Vector2Int(-1, 0),
        new Vector2Int(0, 1),
        new Vector2Int(0, -1)
    };

    public static ZimboWorldNavigation Instance
    {
        get;
        private set;
    }

    public ZimboWorldChunkManager ChunkManager =>
        chunkManager;

    public int MaxExpandedNodes =>
        maxExpandedNodes;

    public int RegisteredChunkTypes => lookup.Count;

    private void Awake()
    {
        if (Instance && Instance != this)
        {
            Debug.LogError(
                "[Zimbo Navigation] Trùng World Navigation.",
                this
            );

            enabled = false;
            return;
        }

        Instance = this;

        ResolveReferences();
        RebuildLookup();
    }

    private void OnEnable()
    {
        if (!Instance)
            Instance = this;
    }

    private void OnDestroy()
    {
        if (Instance == this)
            Instance = null;
    }

    private void ResolveReferences()
    {
        if (!chunkManager)
        {
            chunkManager =
                ZimboWorldChunkManager.Instance;
        }
    }

    public void RebuildLookup()
    {
        lookup.Clear();
        warnings.Clear();

        if (entries == null)
            return;

        foreach (ZimboChunkNavigationEntry entry in entries)
        {
            if (entry == null ||
                entry.data == null ||
                !entry.data.IsValid)
            {
                continue;
            }

            string id =
                string.IsNullOrWhiteSpace(entry.chunkId)
                    ? entry.data.ChunkId
                    : entry.chunkId.Trim();

            if (id != entry.data.ChunkId)
            {
                Debug.LogError(
                    "[Zimbo Navigation] ID catalog " +
                    "không khớp dữ liệu: " + id,
                    this
                );

                continue;
            }

            if (lookup.ContainsKey(id))
            {
                Debug.LogError(
                    "[Zimbo Navigation] Trùng Chunk ID: " +
                    id,
                    this
                );

                continue;
            }

            lookup.Add(id, entry.data);
        }
    }

    /// <summary>
    /// Lấy dữ liệu của một Chunk ở bất kỳ tọa độ.
    ///
    /// Chunk chưa từng load vẫn tra được bằng Seed.
    /// Chunk đã ghi Save dùng ID đã lưu.
    /// </summary>
    public bool TryGetGrid(
        Vector2Int coordinate,
        out ZimboChunkNavigationData data)
    {
        data = null;

        ResolveReferences();

        if (!chunkManager ||
            !chunkManager.TryResolveChunkPrefabId(
                coordinate,
                out string id))
        {
            return false;
        }

        if (!lookup.TryGetValue(id, out data) ||
            !data ||
            !data.IsValid)
        {
            WarnOnce(
                "missing:" + id,
                "Thiếu Navigation Data cho Chunk " + id
            );

            data = null;
            return false;
        }

        Vector2 size = chunkManager.NavigationChunkSize;

        if (!Mathf.Approximately(
                data.ChunkWidth,
                size.x) ||
            !Mathf.Approximately(
                data.ChunkDepth,
                size.y))
        {
            WarnOnce(
                "size:" + id,
                "Sai kích thước Navigation Data: " + id
            );

            data = null;
            return false;
        }

        return true;
    }

    public bool TryGetWorldNode(
        Vector3 world,
        out int globalX,
        out int globalZ)
    {
        globalX = 0;
        globalZ = 0;

        ResolveReferences();

        if (!chunkManager)
            return false;

        Vector2Int coordinate =
            chunkManager.WorldToChunkCoordinate(world);

        if (!TryGetGrid(
            coordinate,
            out ZimboChunkNavigationData data))
        {
            return false;
        }

        Vector3 minimum =
            chunkManager.NavigationChunkMinimumWorld(
                coordinate
            );

        int x = Mathf.FloorToInt(
            (world.x - minimum.x) / data.StepX
        );

        int z = Mathf.FloorToInt(
            (world.z - minimum.z) / data.StepZ
        );

        if (x < 0 ||
            x >= data.Columns ||
            z < 0 ||
            z >= data.Rows)
        {
            return false;
        }

        globalX =
            coordinate.x * data.Columns + x;

        globalZ =
            coordinate.y * data.Rows + z;

        return true;
    }

    public bool TryGetNodePosition(
        int globalX,
        int globalZ,
        out Vector3 position)
    {
        position = default;

        ResolveReferences();

        if (!chunkManager)
            return false;

        // Những loại Chunk phải có cùng độ phân giải.
        // Kích thước được lấy từ catalog đã Bake.
        if (!TryGetGridDimensions(
            out int columns,
            out int rows))
        {
            return false;
        }

        int cx = FloorDivide(globalX, columns);
        int cz = FloorDivide(globalZ, rows);

        Vector2Int coordinate =
            new Vector2Int(cx, cz);

        if (!TryGetGrid(
            coordinate,
            out ZimboChunkNavigationData data))
        {
            return false;
        }

        if (data.Columns != columns ||
            data.Rows != rows)
        {
            return false;
        }

        int x = globalX - cx * columns;
        int z = globalZ - cz * rows;

        Vector3 minimum =
            chunkManager.NavigationChunkMinimumWorld(
                coordinate
            );

        position = new Vector3(
            minimum.x + (x + 0.5f) * data.StepX,
            chunkManager.ChunkCoordinateToWorld(
                coordinate
            ).y + data.GroundLocalY,
            minimum.z + (z + 0.5f) * data.StepZ
        );

        return true;
    }

    public bool IsWalkable(int globalX, int globalZ)
    {
        if (!TryGetGridDimensions(
            out int columns,
            out int rows))
        {
            return false;
        }

        int cx = FloorDivide(globalX, columns);
        int cz = FloorDivide(globalZ, rows);

        Vector2Int coordinate =
            new Vector2Int(cx, cz);

        if (!TryGetGrid(
            coordinate,
            out ZimboChunkNavigationData data))
        {
            return false;
        }

        if (data.Columns != columns ||
            data.Rows != rows)
        {
            return false;
        }

        int x = globalX - cx * columns;
        int z = globalZ - cz * rows;

        return data.IsWalkable(x, z);
    }

    public bool IsWalkable(Vector3 world)
    {
        return TryGetWorldNode(
            world,
            out int x,
            out int z
        ) && IsWalkable(x, z);
    }

    private bool TryGetGridDimensions(
        out int columns,
        out int rows)
    {
        columns = 0;
        rows = 0;

        foreach (ZimboChunkNavigationData data
                 in lookup.Values)
        {
            if (!data || !data.IsValid)
                continue;

            columns = data.Columns;
            rows = data.Rows;
            return true;
        }

        return false;
    }

    /// <summary>
    /// A* bốn hướng.
    ///
    /// Không cho cắt chéo góc vật cản.
    /// Không cho đi vào Chunk thiếu Navigation Data.
    ///
    /// Bộ nhớ tìm đường được tái sử dụng giữa
    /// các Zimbo, không cấp phát một bộ A* cho
    /// từng cá thể.
    /// </summary>
    public bool FindPath(
        Vector3 from,
        Vector3 to,
        List<long> result,
        int maximumNodes = 0)
    {
        if (result == null)
            return false;

        result.Clear();

        if (!TryGetWorldNode(
            from,
            out int sx,
            out int sz))
        {
            return false;
        }

        if (!TryGetWorldNode(
            to,
            out int tx,
            out int tz))
        {
            return false;
        }

        return FindPathNodes(
            sx,
            sz,
            tx,
            tz,
            result,
            maximumNodes
        );
    }

    public bool FindPathNodes(
        int sx,
        int sz,
        int tx,
        int tz,
        List<long> result,
        int maximumNodes = 0)
    {
        if (result == null)
            return false;

        result.Clear();

        if (!IsWalkable(sx, sz) ||
            !IsWalkable(tx, tz))
        {
            return false;
        }

        long start = Pack(sx, sz);
        long goal = Pack(tx, tz);

        if (start == goal)
            return true;

        int budget = maximumNodes > 0
            ? maximumNodes
            : maxExpandedNodes;

        budget = Mathf.Max(64, budget);

        visited.Clear();
        heap.Clear();
        reversed.Clear();

        visited[start] = new PathNode
        {
            g = 0f,
            parent = start,
            closed = false
        };

        Push(new HeapItem
        {
            key = start,
            f = Manhattan(sx, sz, tx, tz)
        });

        int expanded = 0;
        bool reached = false;

        while (heap.Count > 0 &&
               expanded < budget)
        {
            HeapItem item = Pop();

            PathNode current =
                visited[item.key];

            if (current.closed)
                continue;

            if (item.key == goal)
            {
                reached = true;
                break;
            }

            current.closed = true;
            visited[item.key] = current;

            expanded++;

            int x = UnpackX(item.key);
            int z = UnpackZ(item.key);

            foreach (Vector2Int direction in Directions)
            {
                int nx = x + direction.x;
                int nz = z + direction.y;

                if (!IsWalkable(nx, nz))
                    continue;

                long key = Pack(nx, nz);

                float cost = current.g + 1f;

                if (visited.TryGetValue(
                    key,
                    out PathNode old))
                {
                    if (old.closed || old.g <= cost)
                        continue;
                }

                visited[key] = new PathNode
                {
                    g = cost,
                    parent = item.key,
                    closed = false
                };

                Push(new HeapItem
                {
                    key = key,
                    f = cost +
                        Manhattan(nx, nz, tx, tz)
                });
            }
        }

        if (!reached)
            return false;

        long cursor = goal;
        int safety = 0;

        while (cursor != start &&
               safety++ <= budget)
        {
            reversed.Add(cursor);

            cursor = visited[cursor].parent;
        }

        if (cursor != start)
            return false;

        for (int i = reversed.Count - 1;
             i >= 0;
             i--)
        {
            result.Add(reversed[i]);
        }

        return true;
    }

    private static float Manhattan(
        int x,
        int z,
        int tx,
        int tz)
    {
        return Mathf.Abs(tx - x) +
               Mathf.Abs(tz - z);
    }

    private void Push(HeapItem item)
    {
        heap.Add(item);

        int i = heap.Count - 1;

        while (i > 0)
        {
            int parent = (i - 1) / 2;

            if (heap[parent].f <= item.f)
                break;

            heap[i] = heap[parent];
            i = parent;
        }

        heap[i] = item;
    }

    private HeapItem Pop()
    {
        HeapItem first = heap[0];

        HeapItem last =
            heap[heap.Count - 1];

        heap.RemoveAt(heap.Count - 1);

        if (heap.Count == 0)
            return first;

        int index = 0;

        while (true)
        {
            int child = index * 2 + 1;

            if (child >= heap.Count)
                break;

            if (child + 1 < heap.Count &&
                heap[child + 1].f < heap[child].f)
            {
                child++;
            }

            if (last.f <= heap[child].f)
                break;

            heap[index] = heap[child];
            index = child;
        }

        heap[index] = last;

        return first;
    }

    private static int FloorDivide(int a, int b)
    {
        int q = a / b;

        if (a < 0 && a % b != 0)
            q--;

        return q;
    }

    public static long Pack(int x, int z)
    {
        return ((long)x << 32) | (uint)z;
    }

    public static int UnpackX(long value)
    {
        return (int)(value >> 32);
    }

    public static int UnpackZ(long value)
    {
        return unchecked((int)value);
    }

    private void WarnOnce(string key, string message)
    {
        if (!logMissingNavigation ||
            !warnings.Add(key))
        {
            return;
        }

        Debug.LogWarning(
            "[Zimbo Navigation] " + message,
            this
        );
    }

    private void OnValidate()
    {
        maxExpandedNodes =
            Mathf.Max(64, maxExpandedNodes);
    }
}
