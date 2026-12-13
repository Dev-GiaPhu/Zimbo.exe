using UnityEngine;

/// <summary>
/// Đánh dấu object do ZimboObjectPool tạo ra (khóa prefab, trạng thái
/// đang nằm trong pool). Được thêm tự động lúc chạy.
/// </summary>
[DisallowMultipleComponent]
public sealed class ZimboPooledObject : MonoBehaviour
{
    internal long key;
    internal int generation;
    internal bool inPool;

    public bool InPool => inPool;
}
