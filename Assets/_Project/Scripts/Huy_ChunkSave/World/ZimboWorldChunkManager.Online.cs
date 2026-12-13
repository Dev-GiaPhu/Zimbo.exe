
using System;
using System.Collections.Generic;
using Unity.Netcode;
using UnityEngine;

/// <summary>
/// Streaming Online cho World Chunk Manager đang có.
///
/// Server:
/// - Tải Chunk quanh tất cả Player.
/// - Sử dụng đúng Seed và dữ liệu Save.
/// - Giữ nguyên luật kề và NavMesh của World gốc.
///
/// Client:
/// - Không tự lựa chọn Chunk từ Seed cục bộ.
/// - Giữ Chunk Manager hoạt động để cung cấp
///   catalog prefab và tọa độ cho Chunk Replica.
/// </summary>
public sealed partial class ZimboWorldChunkManager
{
    private readonly List<Vector2Int> onlineCenters =
        new List<Vector2Int>(8);

    private readonly List<Vector2Int> previousOnlineCenters =
        new List<Vector2Int>(8);

    private readonly HashSet<Vector2Int> onlineWanted =
        new HashSet<Vector2Int>();

    private bool onlineStreamingInitialized;

    /// <summary>
    /// Được gọi đầu tiên trong Update của Chunk Manager.
    /// Trả true nếu đang trong Network Session.
    /// Không có kết nối mạng thì giữ hành vi Offline.
    /// </summary>
    private bool HandleOnlineStreamingUpdate()
    {
        NetworkManager network = NetworkManager.Singleton;

        if (!network || !network.IsListening)
        {
            onlineStreamingInitialized = false;
            return false;
        }

        // Client không được tự dựng Chunk từ Save của nó.
        // Chunk Replica sẽ dựng từ prefab ID Server gửi.
        if (!network.IsServer)
            return true;

        if (!configurationValid || !ConnectSaveSystem())
            return true;

        onlineCenters.Clear();

        foreach (NetworkClient client in
                 network.ConnectedClientsList)
        {
            if (client == null ||
                !client.PlayerObject ||
                !client.PlayerObject.IsSpawned)
            {
                continue;
            }

            Vector2Int coordinate =
                WorldToChunkCoordinate(
                    client.PlayerObject.transform.position
                );

            if (!onlineCenters.Contains(coordinate))
                onlineCenters.Add(coordinate);
        }

        // Khi chưa có Player, vẫn giữ Chunk trung tâm.
        if (onlineCenters.Count == 0)
            onlineCenters.Add(Vector2Int.zero);

        onlineCenters.Sort((a, b) =>
        {
            int compareX = a.x.CompareTo(b.x);

            return compareX != 0
                ? compareX
                : a.y.CompareTo(b.y);
        });

        currentChunk = onlineCenters[0];
        hasCurrentChunk = true;

        bool changed =
            !onlineStreamingInitialized ||
            onlineCenters.Count !=
                previousOnlineCenters.Count;

        if (!changed)
        {
            for (int i = 0;
                 i < onlineCenters.Count;
                 i++)
            {
                if (onlineCenters[i] ==
                    previousOnlineCenters[i])
                {
                    continue;
                }

                changed = true;
                break;
            }
        }

        if (changed ||
            Time.unscaledTime >= nextRefreshAt)
        {
            previousOnlineCenters.Clear();
            previousOnlineCenters.AddRange(
                onlineCenters
            );

            onlineStreamingInitialized = true;

            nextRefreshAt =
                Time.unscaledTime +
                Mathf.Max(0.02f, refreshInterval);

            RefreshOnlineChunkRequests();
        }

        LoadPendingChunks();
        UpdateNavigationIfNeeded();

        return true;
    }

    private void RefreshOnlineChunkRequests()
    {
        pendingLoads.Clear();
        onlineWanted.Clear();

        // Load Radius được áp dụng quanh MỖI Player.
        for (int i = 0;
             i < onlineCenters.Count;
             i++)
        {
            Vector2Int center = onlineCenters[i];

            for (int dx = -loadRadius;
                 dx <= loadRadius;
                 dx++)
            {
                for (int dz = -loadRadius;
                     dz <= loadRadius;
                     dz++)
                {
                    Vector2Int coordinate =
                        center + new Vector2Int(dx, dz);

                    if (!onlineWanted.Add(coordinate) ||
                        loadedChunks.ContainsKey(coordinate) ||
                        failedCoordinates.Contains(coordinate))
                    {
                        continue;
                    }

                    pendingLoads.Add(coordinate);
                }
            }
        }

        pendingLoads.Sort(
            CompareDistanceToOnlinePlayers
        );

        unloadBuffer.Clear();

        foreach (
            KeyValuePair<Vector2Int, GameObject> pair
            in loadedChunks)
        {
            bool keep = pair.Value;

            if (keep)
            {
                keep = false;

                // Chỉ unload nếu Chunk nằm ngoài
                // Unload Radius của TẤT CẢ Player.
                for (int i = 0;
                     i < onlineCenters.Count;
                     i++)
                {
                    long dx = Math.Abs(
                        (long)pair.Key.x -
                        onlineCenters[i].x
                    );

                    long dz = Math.Abs(
                        (long)pair.Key.y -
                        onlineCenters[i].y
                    );

                    if (dx <= unloadRadius &&
                        dz <= unloadRadius)
                    {
                        keep = true;
                        break;
                    }
                }
            }

            if (!keep)
                unloadBuffer.Add(pair.Key);
        }

        for (int i = 0;
             i < unloadBuffer.Count;
             i++)
        {
            Vector2Int coordinate =
                unloadBuffer[i];

            GameObject chunk =
                loadedChunks[coordinate];

            loadedChunks.Remove(coordinate);

            if (chunk)
            {
                chunk.SetActive(false);
                Destroy(chunk);
            }

            MarkNavigationDirty();
        }

        unloadBuffer.Clear();
    }

    private int CompareDistanceToOnlinePlayers(
        Vector2Int a,
        Vector2Int b)
    {
        long first = MinimumDistanceSquared(a);
        long second = MinimumDistanceSquared(b);

        int compare = first.CompareTo(second);

        if (compare != 0)
            return compare;

        compare = a.x.CompareTo(b.x);

        return compare != 0
            ? compare
            : a.y.CompareTo(b.y);
    }

    private long MinimumDistanceSquared(
        Vector2Int coordinate)
    {
        long best = long.MaxValue;

        for (int i = 0;
             i < onlineCenters.Count;
             i++)
        {
            long dx =
                (long)coordinate.x -
                onlineCenters[i].x;

            long dz =
                (long)coordinate.y -
                onlineCenters[i].y;

            long distance =
                dx * dx + dz * dz;

            if (distance < best)
                best = distance;
        }

        return best;
    }

    /// <summary>
    /// Tìm Chunk Prefab bằng ID do Server gửi.
    /// Catalog phải giống nhau trên Client và Server.
    /// </summary>
    public bool TryGetChunkPrefabById(
        string id,
        out GameObject chunkPrefab)
    {
        chunkPrefab = null;

        if (string.IsNullOrWhiteSpace(id))
            return false;

        if (!prefabLookup.TryGetValue(
            id.Trim(),
            out ZimboChunkPrefabOption option))
        {
            return false;
        }

        chunkPrefab = option.prefab;
        return chunkPrefab;
    }

    /// <summary>
    /// Đưa Chunk Manager trên Client vào chế độ Replica.
    ///
    /// Không Disable MonoBehaviour:
    /// nếu tắt, OnDisable của class gốc sẽ xóa Instance,
    /// dẫn đến mất tham chiếu cần thiết cho World Navigation.
    ///
    /// Update đã được hook ở HandleOnlineStreamingUpdate,
    /// vì vậy Client không tự sinh Chunk dù component còn bật.
    /// </summary>
    public void DisableOfflineStreamingOnClient()
    {
        NetworkManager network = NetworkManager.Singleton;

        if (!network ||
            !network.IsListening ||
            network.IsServer)
        {
            return;
        }

        if (!enabled)
            enabled = true;

        // Xóa địa hình cục bộ được dựng trước kết nối.
        // Không xóa catalog hoặc dữ liệu Seed trên Server.
        ClearRuntimeChunks();
    }
}
