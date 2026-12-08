using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Danh sách công trình xây được (tường, cổng...).
/// Mỗi loại gắn với một Item trong túi: đặt công trình tiêu hao 1 Item.
/// Đặt trong Resources để tự tải lúc chạy.
/// </summary>
[CreateAssetMenu(
    fileName = "ZimboBuildCatalog",
    menuName = "Zimbo/Crafting/Build Catalog")]
public sealed class ZimboBuildCatalog : ScriptableObject
{
    public const string ResourcePath = "ZimboBuildCatalog";

    [Serializable]
    public sealed class Piece
    {
        [Tooltip("Tên hiển thị.")]
        public string displayName;

        [Tooltip("Item tiêu hao khi đặt (hoàn lại khi tháo).")]
        public ZimboItemDefinition item;

        [Tooltip("Prefab công trình (khối Blockbench, có Collider).")]
        public GameObject prefab;

        [Tooltip("HP của công trình (Zimbo cào phá).")]
        [Min(1f)]
        public float maxHealth = 150f;

        [Tooltip("Cổng: tự mở khi Player đứng gần, Zimbo không qua được.")]
        public bool isGate;

        [Tooltip("Kích thước chiếm chỗ (X rộng, Z dày) để kiểm tra va chạm.")]
        public Vector2 footprint = new Vector2(2f, 0.4f);

        [Tooltip("Công trình phòng thủ (bẫy / súng tự động). Khác None: mô hình dựng bằng code, Prefab để trống được.")]
        public ZimboDefenseKind defense;

        public bool HasVisual => prefab || defense != ZimboDefenseKind.None;

        public bool IsTrap => defense == ZimboDefenseKind.SpikeTrap || defense == ZimboDefenseKind.BearTrap;
    }

    [SerializeField]
    private List<Piece> pieces = new List<Piece>();

    public IReadOnlyList<Piece> Pieces => pieces;

    private static ZimboBuildCatalog cached;

    public static ZimboBuildCatalog Load()
    {
        if (!cached)
            cached = Resources.Load<ZimboBuildCatalog>(ResourcePath);

        return cached;
    }
}
