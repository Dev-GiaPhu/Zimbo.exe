using System.Collections.Generic;
using System.Text;
using UnityEngine;

/// <summary>
/// Trạng thái của một nguồn Loot trong World.
/// Giá trị byte được ghi vào World Save và gửi qua mạng,
/// không đổi số của các giá trị đã có.
/// </summary>
public enum ZimboLootSourceState : byte
{
    // Chưa bị mở, phá hoặc sinh Loot.
    Untouched = 0,

    // Vật chứa đã được mở bằng phím tương tác.
    Opened = 1,

    // Vật chứa đã bị phá bằng vũ khí.
    Broken = 2,

    // Điểm Loot trên bề mặt đã được Server xử lý
    // (có thể sinh vật phẩm hoặc rỗng theo xác suất).
    Generated = 3
}

/// <summary>
/// Nền chung của nguồn Loot đặt trong Chunk prefab:
/// vật chứa (ZimboLootContainer) và điểm Loot trên bề mặt
/// đồ vật (ZimboLootSurfacePoint).
///
/// Không cần NetworkObject. Server và Client đều có bản sao
/// Chunk riêng; cả hai tự xác định cùng một Source Key từ
/// tọa độ Chunk + ID cục bộ, nên trạng thái do Server quyết định
/// được áp dụng đúng đối tượng trên mọi máy.
/// </summary>
public abstract class ZimboLootSourceBase : MonoBehaviour
{
    // Giới hạn để Source Key vừa FixedString128Bytes khi gửi RPC.
    public const int MaxSourceIdBytes = 80;

    [Header("0. Định danh nguồn Loot")]

    [Tooltip(
        "ID cố định của nguồn Loot trong Chunk prefab.\n" +
        "Ví dụ: crate_01, table_kitchen_02.\n" +
        "Mỗi nguồn trong cùng một Chunk prefab phải có ID khác nhau.\n\n" +
        "Để trống: tự tạo ID theo vị trí trong Hierarchy của Chunk " +
        "(thứ tự con). Cách này không cần nhập tay nhưng nếu sau này " +
        "sắp xếp lại Hierarchy của Chunk prefab, các World đã lưu " +
        "sẽ coi đây là nguồn mới (thùng đã phá có thể xuất hiện lại).\n\n" +
        "Không đổi ID sau khi World đã có Save.\n" +
        "Dùng menu Tools/Zimbo/Loot/Kiểm tra trùng Source ID " +
        "để kiểm tra Chunk prefab."
    )]
    [SerializeField]
    private string sourceId;

    [Tooltip(
        "Ghi Console khi nguồn Loot được xác định Source Key, " +
        "bị mở/phá hoặc sinh vật phẩm.\n" +
        "Tắt khi không cần theo dõi."
    )]
    [SerializeField]
    protected bool logLootSource = false;

    [Tooltip(
        "Số phút (thời gian chơi của World trên Server) trước khi " +
        "nguồn này tự tái tạo sau khi bị phá/mở/sinh Loot.\n" +
        "0 = không tái tạo (thùng Loot thường).\n" +
        "Dùng cho cây, đá, kim loại khai thác được."
    )]
    [Min(0f)]
    [SerializeField]
    private float respawnMinutes = 0f;

    public float RespawnSeconds => Mathf.Max(0f, respawnMinutes) * 60f;


    private static readonly HashSet<ZimboLootSourceBase> activeSources =
        new HashSet<ZimboLootSourceBase>();

    public static IReadOnlyCollection<ZimboLootSourceBase> ActiveSources =>
        activeSources;

    /// <summary>
    /// Khóa duy nhất trong World: "x:z:id".
    /// Null khi chưa xác định được Chunk chứa đối tượng.
    /// </summary>
    public string SourceKey { get; private set; }

    public Vector2Int ChunkCoordinate { get; private set; }

    public GameObject ChunkRoot { get; private set; }

    public bool HasSourceKey =>
        !string.IsNullOrEmpty(SourceKey) && ChunkRoot;

    /// <summary>
    /// Trạng thái đã áp dụng lần gần nhất trên máy này.
    /// Chỉ dùng cho hiển thị và lựa chọn phía Client.
    /// Server luôn kiểm tra trạng thái trong Store.
    /// </summary>
    public ZimboLootSourceState AppliedState { get; private set; }

    public string ManualSourceId => sourceId;

    [RuntimeInitializeOnLoadMethod(
        RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetRegistry()
    {
        activeSources.Clear();
    }

    protected virtual void OnEnable()
    {
        ClearSourceKey();

        activeSources.Add(this);

        // Đảm bảo có Store để xác định Key và nhận trạng thái.
        // Store tự tạo nếu Scene chưa đặt sẵn.
        ZimboOnlineLootSourceStore.EnsureInstance();
    }

    protected virtual void OnDisable()
    {
        activeSources.Remove(this);

        ClearSourceKey();
    }

    private void ClearSourceKey()
    {
        SourceKey = null;
        ChunkRoot = null;
        ChunkCoordinate = default;
    }

    /// <summary>
    /// Xác định Source Key.
    ///
    /// Server/Host: tìm trong Chunk đang tải của Chunk Manager.
    /// Client: tìm trong Chunk của Online Chunk Replica.
    ///
    /// Gọi lại được nhiều lần; trả về true khi đã có Key.
    /// </summary>
    public bool TryResolveSourceKey()
    {
        if (HasSourceKey)
            return true;

        SourceKey = null;

        if (!TryFindChunk(
            out Vector2Int coordinate,
            out GameObject chunk))
        {
            return false;
        }

        string localId =
            BuildLocalId(chunk.transform);

        if (string.IsNullOrEmpty(localId))
            return false;

        ChunkCoordinate = coordinate;
        ChunkRoot = chunk;

        SourceKey =
            coordinate.x + ":" +
            coordinate.y + ":" +
            localId;

        if (logLootSource)
        {
            Debug.Log(
                "[Zimbo Loot] Source Key=" + SourceKey +
                " | Object=" + name,
                this
            );
        }

        return true;
    }

    private bool TryFindChunk(
        out Vector2Int coordinate,
        out GameObject chunk)
    {
        coordinate = default;
        chunk = null;

        ZimboWorldChunkManager manager =
            ZimboWorldChunkManager.Instance;

        if (manager)
        {
            Vector2Int guess =
                manager.WorldToChunkCoordinate(
                    transform.position
                );

            // Kiểm tra cả 8 ô xung quanh vì đối tượng
            // có thể nằm sát biên Chunk.
            for (int dx = -1; dx <= 1; dx++)
            {
                for (int dz = -1; dz <= 1; dz++)
                {
                    Vector2Int candidate =
                        guess + new Vector2Int(dx, dz);

                    if (manager.TryGetLoadedChunk(
                            candidate,
                            out GameObject loaded) &&
                        loaded &&
                        transform.IsChildOf(loaded.transform))
                    {
                        coordinate = candidate;
                        chunk = loaded;
                        return true;
                    }
                }
            }
        }

        return ZimboOnlineWorldChunkReplica
            .TryGetClientChunkContaining(
                transform,
                out coordinate,
                out chunk
            );
    }

    /// <summary>
    /// ID cục bộ: ID nhập tay, hoặc đường dẫn thứ tự con
    /// từ gốc Chunk (ví dụ "a/3/0/2").
    /// Thứ tự con giống nhau trên Server và Client vì cùng
    /// Instantiate từ một Chunk prefab.
    /// </summary>
    private string BuildLocalId(Transform chunkRoot)
    {
        string manual =
            SanitizeId(sourceId);

        if (!string.IsNullOrEmpty(manual))
            return "m/" + manual;

        if (!chunkRoot)
            return null;

        List<int> indices = new List<int>();

        Transform current = transform;

        while (current && current != chunkRoot)
        {
            indices.Add(current.GetSiblingIndex());
            current = current.parent;
        }

        if (current != chunkRoot)
            return null;

        StringBuilder builder = new StringBuilder("a");

        for (int i = indices.Count - 1; i >= 0; i--)
        {
            builder.Append('/');
            builder.Append(indices[i]);
        }

        string result = builder.ToString();

        return Encoding.UTF8.GetByteCount(result) <= MaxSourceIdBytes
            ? result
            : null;
    }

    /// <summary>
    /// Bỏ khoảng trắng đầu/cuối và ký tự ':' dùng làm
    /// dấu phân cách Key. Trả về null nếu quá dài.
    /// </summary>
    public static string SanitizeId(string value)
    {
        if (string.IsNullOrWhiteSpace(value))
            return null;

        string trimmed =
            value.Trim().Replace(':', '_');

        return Encoding.UTF8.GetByteCount(trimmed) <= MaxSourceIdBytes
            ? trimmed
            : null;
    }

    /// <summary>
    /// ID cục bộ dùng cho công cụ Editor kiểm tra trùng lặp
    /// trong Chunk prefab (không cần Play Mode).
    /// </summary>
    public string GetEditorLocalId(Transform chunkRoot)
    {
        return BuildLocalId(chunkRoot);
    }

    /// <summary>
    /// Áp dụng trạng thái do Server quyết định.
    /// Được Store gọi trên Server, Host và Client.
    /// </summary>
    public void ApplyState(ZimboLootSourceState state)
    {
        ApplyState(state, false);
    }

    /// <summary>
    /// live = true: trạng thái vừa đổi trong lúc chơi (bị
    /// phá, được mở ngay lúc này), không phải đọc từ Save hay
    /// đồng bộ ban đầu. Dùng để phát hiệu ứng.
    /// </summary>
    public void ApplyState(ZimboLootSourceState state, bool live)
    {
        ZimboLootSourceState previous = AppliedState;

        AppliedState = state;

        // Phát hiệu ứng TRƯỚC khi ẩn vật thể (khi vỡ), để
        // hiệu ứng còn đọc được vị trí, kích thước hiển thị.
        if (live && previous != state)
            LiveStateChanged?.Invoke(this, previous, state);

        OnStateApplied(state);
    }

    /// <summary>
    /// Nguồn Loot đổi trạng thái trong lúc chơi
    /// (nguồn, trạng thái cũ, trạng thái mới).
    /// Hiệu ứng hình ảnh đăng ký sự kiện này.
    /// </summary>
    public static event System.Action<
        ZimboLootSourceBase,
        ZimboLootSourceState,
        ZimboLootSourceState> LiveStateChanged;

    protected abstract void OnStateApplied(
        ZimboLootSourceState state);
}
