
using System;
using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(
    fileName = "ZimboChunkNavigationData",
    menuName = "Zimbo/World/Chunk Navigation Data"
)]
public sealed class ZimboChunkNavigationData : ScriptableObject
{
    [Header("1. Định danh")]

    [Tooltip(
        "ID của loại Chunk, phải trùng với ID " +
        "trong ZimboWorldChunkManager."
    )]
    [SerializeField]
    private string chunkId;

    [Tooltip(
        "Phiên bản định dạng dữ liệu điều hướng. " +
        "Dùng để kiểm tra tương thích Save và Multiplayer."
    )]
    [SerializeField]
    private int version = 1;

    [Header("2. Lưới điều hướng")]

    [Tooltip("Số ô trên trục X của mỗi Chunk.")]
    [SerializeField]
    private int columns;

    [Tooltip("Số ô trên trục Z của mỗi Chunk.")]
    [SerializeField]
    private int rows;

    [Tooltip("Kích thước Chunk trên trục X.")]
    [SerializeField]
    private float chunkWidth;

    [Tooltip("Kích thước Chunk trên trục Z.")]
    [SerializeField]
    private float chunkDepth;

    [Tooltip(
        "Cao độ mặt đất so với gốc prefab Chunk. " +
        "Dùng để khôi phục vị trí Y của Zimbo."
    )]
    [SerializeField]
    private float groundLocalY;

    [Tooltip(
        "Bitset điều hướng. Bit 1 là ô bị chặn, " +
        "bit 0 là ô có thể đi. Được tạo bằng Baker."
    )]
    [SerializeField]
    private byte[] blockedBits = Array.Empty<byte>();

    [Tooltip(
        "Mã SHA-256 của dữ liệu điều hướng. " +
        "Dùng để kiểm tra phiên bản nội dung giữa " +
        "máy chủ và client."
    )]
    [SerializeField]
    private string contentHash;

    public string ChunkId => chunkId;
    public int Version => version;

    public int Columns => columns;
    public int Rows => rows;

    public float ChunkWidth => chunkWidth;
    public float ChunkDepth => chunkDepth;

    public float GroundLocalY => groundLocalY;

    public float StepX =>
        columns > 0 ? chunkWidth / columns : 0f;

    public float StepZ =>
        rows > 0 ? chunkDepth / rows : 0f;

    public string ContentHash => contentHash;

    public bool IsValid
    {
        get
        {
            if (string.IsNullOrWhiteSpace(chunkId) ||
                version <= 0 ||
                columns <= 0 ||
                rows <= 0 ||
                chunkWidth <= 0f ||
                chunkDepth <= 0f ||
                blockedBits == null)
            {
                return false;
            }

            int requiredBytes =
                ((columns * rows) + 7) / 8;

            return blockedBits.Length == requiredBytes;
        }
    }

    public bool IsWalkable(int x, int z)
    {
        if (!IsValid ||
            x < 0 || x >= columns ||
            z < 0 || z >= rows)
        {
            return false;
        }

        int index = z * columns + x;

        int byteIndex = index >> 3;
        int bitIndex = index & 7;

        bool blocked =
            (blockedBits[byteIndex] &
             (1 << bitIndex)) != 0;

        return !blocked;
    }

#if UNITY_EDITOR
    public void SetBakedData(
        string id,
        int newColumns,
        int newRows,
        float width,
        float depth,
        float floorHeight,
        byte[] bits,
        string hash)
    {
        chunkId = id;
        version = 1;

        columns = newColumns;
        rows = newRows;

        chunkWidth = width;
        chunkDepth = depth;

        groundLocalY = floorHeight;

        blockedBits = bits != null
            ? (byte[])bits.Clone()
            : Array.Empty<byte>();

        contentHash = hash;

        UnityEditor.EditorUtility.SetDirty(this);
    }
#endif
}

/// <summary>
/// Ánh xạ ID loại Chunk sang dữ liệu điều hướng.
/// Không chứa dữ liệu cho từng tọa độ World.
/// </summary>
[Serializable]
public sealed class ZimboChunkNavigationEntry
{
    [Tooltip(
        "ID Chunk. Phải giống ID trong Chunk Manager."
    )]
    public string chunkId;

    [Tooltip(
        "Dữ liệu điều hướng của loại Chunk này."
    )]
    public ZimboChunkNavigationData data;
}
