
using System;
using System.Collections.Generic;
using Unity.Collections;
using Unity.Netcode;
using UnityEngine;

/// <summary>
/// Đồng bộ địa hình Chunk từ Dedicated Server tới Client.
///
/// Server:
/// - Xác định ID Chunk từ WorldSave và Seed.
/// - Gửi Chunk gần từng Player.
/// - Chỉ ghi nhận Chunk đã tải khi Client xác nhận.
/// - Gửi lại Chunk chưa được xác nhận.
/// - Xóa dữ liệu Client sau disconnect.
///
/// Client:
/// - Không tự sinh Chunk từ Seed địa phương.
/// - Dựng đúng Prefab ID mà Server cung cấp.
/// - Xác nhận khi đã Instantiate Chunk.
/// - Xác nhận khi đã Unload Chunk.
/// </summary>
[DisallowMultipleComponent]
[RequireComponent(typeof(NetworkObject))]
[DefaultExecutionOrder(800)]
public sealed class ZimboOnlineWorldChunkReplica : NetworkBehaviour
{
    [Header("1. World thật")]

    [Tooltip(
        "Chunk Manager chứa catalog các Prefab Chunk.\n" +
        "Server và Client phải có cùng danh sách Chunk ID.\n" +
        "Để trống sẽ tự tìm."
    )]
    [SerializeField]
    private ZimboWorldChunkManager chunkManager;

    [Tooltip(
        "World Save trên Dedicated Server.\n" +
        "Dùng xác định World hiện tại và nhận sự kiện " +
        "World được tải hoặc thay đổi.\n" +
        "Để trống sẽ tự tìm."
    )]
    [SerializeField]
    private ZimboWorldSaveSystem worldSave;

    [Header("2. Streaming theo Client")]

    [Tooltip(
        "Bán kính Chunk được gửi tới từng Client.\n" +
        "Ví dụ 1: vùng 3 × 3 Chunk quanh Player.\n" +
        "Nên bằng Load Radius của Server."
    )]
    [Min(0)]
    [SerializeField]
    private int visibleChunkRadius = 2;

    [Tooltip(
        "Chu kỳ Server kiểm tra Chunk cần gửi.\n" +
        "Đơn vị giây thực, không phụ thuộc TimeScale.\n" +
        "Mặc định: 0.2 giây."
    )]
    [Min(0.05f)]
    [SerializeField]
    private float syncInterval = 0.2f;

    [Tooltip(
        "Số RPC thêm Chunk tối đa gửi cho mỗi Client " +
        "trong một lần kiểm tra.\n" +
        "Mặc định: 12.\n" +
        "Giảm để hạn chế lượng dữ liệu gửi đồng thời."
    )]
    [Min(1)]
    [SerializeField]
    private int maxChunkMessagesPerClientPerUpdate = 12;

    [Header("3. Client")]

    [Tooltip(
        "Transform chứa những Chunk được Server đồng bộ.\n" +
        "Để trống sẽ tự tạo Online Client World Chunks.\n" +
        "Không cần NetworkObject trên từng Chunk tĩnh."
    )]
    [SerializeField]
    private Transform clientChunkRoot;

    [Header("4. Debug")]

    [Tooltip(
        "Ghi Console khi Client thêm, xóa Chunk, " +
        "thiếu Prefab ID hoặc chưa gửi Ready.\n" +
        "Bật khi kiểm thử Client không xuất hiện địa hình."
    )]
    [SerializeField]
    private bool logChunks = false;

    // Server chỉ lưu các Chunk mà Client đã xác nhận tải xong.
    private readonly Dictionary<
        ulong,
        Dictionary<Vector2Int, string>> sentByClient =
        new Dictionary<
            ulong,
            Dictionary<Vector2Int, string>>();

    // Client giữ GameObject và prefab ID tương ứng.
    private readonly Dictionary<Vector2Int, GameObject>
        clientChunks =
        new Dictionary<Vector2Int, GameObject>();

    private readonly Dictionary<Vector2Int, string>
        clientChunkIds =
        new Dictionary<Vector2Int, string>();

    private readonly HashSet<Vector2Int> wanted =
        new HashSet<Vector2Int>();

    private readonly List<Vector2Int> removeBuffer =
        new List<Vector2Int>();

    private readonly List<ulong> clientRemoveBuffer =
        new List<ulong>();

    private readonly HashSet<ulong> activeClientIds =
        new HashSet<ulong>();

    private readonly HashSet<ulong> readyClientIds =
        new HashSet<ulong>();

    private readonly NetworkVariable<FixedString64Bytes>
        serverWorldId =
        new NetworkVariable<FixedString64Bytes>(
            default,
            NetworkVariableReadPermission.Everyone,
            NetworkVariableWritePermission.Server
        );

    // Các Replica đang chạy ở phía Client.
    // Hệ Loot dùng danh sách này để xác định Chunk chứa
    // một đối tượng mà không phụ thuộc tên GameObject.
    private static readonly List<ZimboOnlineWorldChunkReplica>
        activeClientReplicas =
        new List<ZimboOnlineWorldChunkReplica>();

    [RuntimeInitializeOnLoadMethod(
        RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetClientReplicaRegistry()
    {
        activeClientReplicas.Clear();
    }

    /// <summary>
    /// Tìm Chunk phía Client đang chứa Transform.
    /// Chỉ đọc dữ liệu, không tạo hoặc xóa Chunk.
    /// </summary>
    public static bool TryGetClientChunkContaining(
        Transform target,
        out Vector2Int coordinate,
        out GameObject chunk)
    {
        coordinate = default;
        chunk = null;

        if (!target)
            return false;

        foreach (ZimboOnlineWorldChunkReplica replica in
            activeClientReplicas)
        {
            if (!replica)
                continue;

            foreach (var pair in replica.clientChunks)
            {
                if (pair.Value &&
                    target.IsChildOf(pair.Value.transform))
                {
                    coordinate = pair.Key;
                    chunk = pair.Value;
                    return true;
                }
            }
        }

        return false;
    }

    private float nextSyncAt;
    private float nextClientReadyAt;
    private float nextDiagnosticAt;

    private bool hasReceivedAnyChunk;
    private string currentServerWorldId;

    private void Awake()
    {
        if (!chunkManager)
        {
            chunkManager =
                FindFirstObjectByType<ZimboWorldChunkManager>();
        }

        if (!worldSave)
            worldSave = ZimboWorldSaveSystem.Instance;
    }

    public override void OnNetworkSpawn()
    {
        if (!chunkManager)
        {
            chunkManager =
                FindFirstObjectByType<ZimboWorldChunkManager>();
        }

        if (!worldSave)
            worldSave = ZimboWorldSaveSystem.Instance;

        serverWorldId.OnValueChanged += OnWorldIdChanged;

        if (IsServer)
        {
            if (worldSave)
            {
                worldSave.WorldLoaded += OnServerWorldLoaded;

                currentServerWorldId =
                    worldSave.WorldId;

                serverWorldId.Value =
                    new FixedString64Bytes(
                        currentServerWorldId ??
                        string.Empty
                    );
            }

            nextSyncAt = 0f;
            nextDiagnosticAt = 0f;
        }
        else
        {
            // Giữ Chunk Manager được Enable.
            // Method đã sửa chỉ dọn Chunk cục bộ,
            // không xóa Instance.
            if (chunkManager)
                chunkManager.DisableOfflineStreamingOnClient();

            if (worldSave)
                worldSave.EnterReadOnlyNetworkClientMode();

            ZimboOnlineWorldPlayerPositionStore store =
                ZimboOnlineWorldPlayerPositionStore.Instance;

            if (store)
                store.enabled = false;

            CreateClientRootIfNeeded();
            ClearClientChunks();

            if (!activeClientReplicas.Contains(this))
                activeClientReplicas.Add(this);

            hasReceivedAnyChunk = false;

            nextClientReadyAt =
                Time.unscaledTime + 2f;

            AnnounceClientReadyRpc();
        }
    }

    /// <summary>
    /// Thông báo Replica đã Spawn trên Client.
    /// Gửi lại được khi chưa nhận Chunk đầu tiên.
    ///
    /// Server chỉ reset cache ở lần báo Ready đầu,
    /// tránh gửi trùng toàn bộ Chunk khi Client retry.
    /// </summary>
    [Rpc(
        SendTo.Server,
        InvokePermission = RpcInvokePermission.Everyone
    )]
    private void AnnounceClientReadyRpc(
        RpcParams rpcParams = default)
    {
        if (!IsServer || !IsSpawned)
            return;

        ulong sender =
            rpcParams.Receive.SenderClientId;

        if (sender == NetworkManager.ServerClientId)
            return;

        if (readyClientIds.Add(sender))
            sentByClient.Remove(sender);

        nextSyncAt = 0f;
    }

    private void OnWorldIdChanged(
        FixedString64Bytes previous,
        FixedString64Bytes current)
    {
        if (!IsServer)
        {
            ClearClientChunks();

            hasReceivedAnyChunk = false;
            nextClientReadyAt =
                Time.unscaledTime + 2f;
        }
    }

    private void OnServerWorldLoaded()
    {
        if (!IsServer || !IsSpawned)
            return;

        sentByClient.Clear();

        currentServerWorldId =
            worldSave
                ? worldSave.WorldId
                : string.Empty;

        serverWorldId.Value =
            new FixedString64Bytes(
                currentServerWorldId ??
                string.Empty
            );

        ClearWorldChunksRpc();

        nextSyncAt = 0f;
    }

    private void Update()
    {
        // Client chưa nhận được Chunk đầu tiên:
        // gửi lại Ready thay vì im lặng vô thời hạn.
        if (IsSpawned &&
            IsClient &&
            !IsServer &&
            !hasReceivedAnyChunk &&
            Time.unscaledTime >= nextClientReadyAt)
        {
            nextClientReadyAt =
                Time.unscaledTime + 2f;

            AnnounceClientReadyRpc();

            if (logChunks)
            {
                Debug.LogWarning(
                    "[Zimbo Online Chunk] Client chưa nhận Chunk. " +
                    "Đã gửi lại Ready. Kiểm tra WorldSync, " +
                    "NetworkObject và Save trên Server.",
                    this
                );
            }
        }

        if (!IsSpawned ||
            !IsServer ||
            !chunkManager ||
            !worldSave ||
            !worldSave.IsReady ||
            Time.unscaledTime < nextSyncAt)
        {
            return;
        }

        nextSyncAt =
            Time.unscaledTime + syncInterval;

        if (currentServerWorldId != worldSave.WorldId)
            OnServerWorldLoaded();

        NetworkManager network = NetworkManager.Singleton;

        if (!network)
            return;

        activeClientIds.Clear();

        foreach (
            NetworkClient client
            in network.ConnectedClientsList)
        {
            if (client == null ||
                !client.PlayerObject ||
                !client.PlayerObject.IsSpawned ||
                client.ClientId ==
                    NetworkManager.ServerClientId)
            {
                continue;
            }

            ulong clientId = client.ClientId;

            activeClientIds.Add(clientId);

            if (!readyClientIds.Contains(clientId))
            {
                if (logChunks &&
                    Time.unscaledTime >= nextDiagnosticAt)
                {
                    Debug.LogWarning(
                        "[Zimbo Online Chunk] Client " +
                        clientId +
                        " chưa báo Ready. Kiểm tra " +
                        "NetworkObject của ZimboOnlineWorldSync.",
                        this
                    );
                }

                continue;
            }

            if (!sentByClient.TryGetValue(
                clientId,
                out Dictionary<Vector2Int, string> sent))
            {
                sent =
                    new Dictionary<Vector2Int, string>();

                sentByClient.Add(clientId, sent);
            }

            Vector2Int center =
                chunkManager.WorldToChunkCoordinate(
                    client.PlayerObject.transform.position
                );

            wanted.Clear();

            int budget =
                maxChunkMessagesPerClientPerUpdate;

            for (int dx = -visibleChunkRadius;
                 dx <= visibleChunkRadius;
                 dx++)
            {
                for (int dz = -visibleChunkRadius;
                     dz <= visibleChunkRadius;
                     dz++)
                {
                    Vector2Int coordinate =
                        center + new Vector2Int(dx, dz);

                    wanted.Add(coordinate);

                    // Server chưa tải Chunk thật thì
                    // không thể gửi ID của Chunk đó.
                    if (!chunkManager.TryGetLoadedChunk(
                        coordinate,
                        out GameObject _))
                    {
                        continue;
                    }

                    if (!chunkManager.TryResolveChunkPrefabId(
                        coordinate,
                        out string prefabId))
                    {
                        continue;
                    }

                    if (sent.TryGetValue(
                        coordinate,
                        out string existingId) &&
                        existingId == prefabId)
                    {
                        continue;
                    }

                    if (budget <= 0)
                        continue;

                    // Giữ ID trong giới hạn FixedString64Bytes.
                    if (
                        System.Text.Encoding.UTF8.GetByteCount(
                            prefabId
                        ) > 60)
                    {
                        Debug.LogError(
                            "[Zimbo Online Chunk] Chunk ID quá dài: " +
                            prefabId,
                            this
                        );
                        continue;
                    }

                    SetChunkRpc(
                        coordinate.x,
                        coordinate.y,
                        new FixedString64Bytes(prefabId),
                        RpcTarget.Single(
                            clientId,
                            RpcTargetUse.Temp
                        )
                    );

                    // Không ghi sent[coordinate] tại đây.
                    // Chỉ ghi khi Client ACK thật sự.
                    budget--;
                }
            }

            removeBuffer.Clear();

            foreach (
                Vector2Int coordinate
                in sent.Keys)
            {
                if (!wanted.Contains(coordinate))
                    removeBuffer.Add(coordinate);
            }

            for (int i = 0;
                 i < removeBuffer.Count;
                 i++)
            {
                Vector2Int coordinate =
                    removeBuffer[i];

                RemoveChunkRpc(
                    coordinate.x,
                    coordinate.y,
                    RpcTarget.Single(
                        clientId,
                        RpcTargetUse.Temp
                    )
                );

                // Đợi ACK xóa từ Client để không
                // đánh dấu xong quá sớm.
            }
        }

        nextDiagnosticAt =
            Time.unscaledTime + 5f;

        // Dọn lịch sử khi Client disconnect.
        clientRemoveBuffer.Clear();

        foreach (ulong id in sentByClient.Keys)
        {
            if (!activeClientIds.Contains(id))
                clientRemoveBuffer.Add(id);
        }

        for (int i = 0;
             i < clientRemoveBuffer.Count;
             i++)
        {
            sentByClient.Remove(
                clientRemoveBuffer[i]
            );
        }

        clientRemoveBuffer.Clear();

        foreach (ulong id in readyClientIds)
        {
            if (!activeClientIds.Contains(id))
                clientRemoveBuffer.Add(id);
        }

        for (int i = 0;
             i < clientRemoveBuffer.Count;
             i++)
        {
            readyClientIds.Remove(
                clientRemoveBuffer[i]
            );
        }
    }

    /// <summary>
    /// Client nhận ID và dựng đúng Chunk.
    /// Nếu Server gửi lại ID đã tải, chỉ ACK,
    /// không Instantiate trùng GameObject.
    /// </summary>
    [Rpc(SendTo.SpecifiedInParams)]
    private void SetChunkRpc(
        int x,
        int z,
        FixedString64Bytes prefabId,
        RpcParams rpcParams = default)
    {
        if (IsServer || !IsSpawned)
            return;

        if (!chunkManager)
        {
            Debug.LogError(
                "[Zimbo Online Chunk] Client thiếu Chunk Manager.",
                this
            );

            return;
        }

        string id = prefabId.ToString();

        if (!chunkManager.TryGetChunkPrefabById(
            id,
            out GameObject prefab))
        {
            Debug.LogError(
                "[Zimbo Online Chunk] Không tìm được Prefab ID: " +
                id +
                ". Kiểm tra catalog của Client.",
                this
            );

            return;
        }

        Vector2Int coordinate =
            new Vector2Int(x, z);

        if (clientChunks.TryGetValue(
            coordinate,
            out GameObject old))
        {
            if (old &&
                clientChunkIds.TryGetValue(
                    coordinate,
                    out string installedId) &&
                installedId == id)
            {
                hasReceivedAnyChunk = true;

                AckChunkReadyRpc(
                    x,
                    z,
                    prefabId
                );

                return;
            }

            if (old)
                Destroy(old);

            clientChunks.Remove(coordinate);
            clientChunkIds.Remove(coordinate);
        }

        CreateClientRootIfNeeded();

        GameObject instance = Instantiate(
            prefab,
            chunkManager.ChunkCoordinateToWorld(
                coordinate
            ),
            prefab.transform.rotation,
            clientChunkRoot
        );

        if (!instance)
            return;

        instance.name =
            "Online Chunk [" +
            x + "," + z + "] " + id;

        clientChunks.Add(
            coordinate,
            instance
        );

        clientChunkIds[coordinate] = id;

        hasReceivedAnyChunk = true;

        // Phải tạo thành công mới báo Server.
        AckChunkReadyRpc(
            x,
            z,
            prefabId
        );

        if (logChunks)
        {
            Debug.Log(
                "[Zimbo Online Chunk] Load " +
                coordinate +
                " | " + id,
                this
            );
        }
    }

    /// <summary>
    /// Client xóa địa hình rồi xác nhận với Server.
    /// </summary>
    [Rpc(SendTo.SpecifiedInParams)]
    private void RemoveChunkRpc(
        int x,
        int z,
        RpcParams rpcParams = default)
    {
        if (IsServer)
            return;

        RemoveClientChunk(
            new Vector2Int(x, z)
        );

        AckChunkRemovedRpc(x, z);
    }

    [Rpc(SendTo.NotServer)]
    private void ClearWorldChunksRpc()
    {
        if (!IsServer)
            ClearClientChunks();
    }

    private void CreateClientRootIfNeeded()
    {
        if (clientChunkRoot)
            return;

        GameObject root =
            new GameObject(
                "Online Client World Chunks"
            );

        clientChunkRoot = root.transform;
    }

    private void RemoveClientChunk(
        Vector2Int coordinate)
    {
        if (!clientChunks.TryGetValue(
            coordinate,
            out GameObject chunk))
        {
            clientChunkIds.Remove(coordinate);
            return;
        }

        clientChunks.Remove(coordinate);
        clientChunkIds.Remove(coordinate);

        if (chunk)
            Destroy(chunk);
    }

    private void ClearClientChunks()
    {
        foreach (
            GameObject chunk
            in clientChunks.Values)
        {
            if (chunk)
                Destroy(chunk);
        }

        clientChunks.Clear();
        clientChunkIds.Clear();
    }

    /// <summary>
    /// Server ghi nhận Chunk chỉ sau khi Client
    /// xác nhận đã dựng đúng Prefab ID.
    /// </summary>
    [Rpc(
        SendTo.Server,
        InvokePermission = RpcInvokePermission.Everyone
    )]
    private void AckChunkReadyRpc(
        int x,
        int z,
        FixedString64Bytes id,
        RpcParams rpcParams = default)
    {
        if (!IsServer || !IsSpawned)
            return;

        ulong clientId =
            rpcParams.Receive.SenderClientId;

        if (!readyClientIds.Contains(clientId))
            return;

        if (!sentByClient.TryGetValue(
            clientId,
            out Dictionary<Vector2Int, string> sent))
        {
            sent =
                new Dictionary<Vector2Int, string>();

            sentByClient.Add(clientId, sent);
        }

        Vector2Int coordinate =
            new Vector2Int(x, z);

        if (chunkManager.TryGetLoadedChunk(
            coordinate,
            out GameObject _) &&
            chunkManager.TryResolveChunkPrefabId(
                coordinate,
                out string realId) &&
            realId == id.ToString())
        {
            sent[coordinate] = realId;
        }
    }

    /// <summary>
    /// Server xóa lịch sử đã gửi khi Client
    /// xác nhận Chunk không còn trong Scene.
    /// </summary>
    [Rpc(
        SendTo.Server,
        InvokePermission = RpcInvokePermission.Everyone
    )]
    private void AckChunkRemovedRpc(
        int x,
        int z,
        RpcParams rpcParams = default)
    {
        if (!IsServer || !IsSpawned)
            return;

        ulong clientId =
            rpcParams.Receive.SenderClientId;

        if (sentByClient.TryGetValue(
            clientId,
            out Dictionary<Vector2Int, string> sent))
        {
            sent.Remove(
                new Vector2Int(x, z)
            );
        }
    }

    public override void OnNetworkDespawn()
    {
        serverWorldId.OnValueChanged -=
            OnWorldIdChanged;

        if (IsServer && worldSave)
        {
            worldSave.WorldLoaded -=
                OnServerWorldLoaded;
        }

        sentByClient.Clear();
        readyClientIds.Clear();

        activeClientReplicas.Remove(this);

        ClearClientChunks();
    }

    private void OnDestroy()
    {
        if (clientChunkRoot &&
            clientChunkRoot.name ==
                "Online Client World Chunks")
        {
            Destroy(
                clientChunkRoot.gameObject
            );
        }
    }

    private void OnValidate()
    {
        visibleChunkRadius =
            Mathf.Max(0, visibleChunkRadius);

        syncInterval =
            Mathf.Max(0.05f, syncInterval);

        maxChunkMessagesPerClientPerUpdate =
            Mathf.Max(
                1,
                maxChunkMessagesPerClientPerUpdate
            );
    }
}
