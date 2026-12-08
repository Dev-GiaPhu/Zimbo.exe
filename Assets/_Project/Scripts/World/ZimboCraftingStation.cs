using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Bàn chế tạo (Workbench) đặt bằng chế độ Xây.
///
/// - Đánh dấu vị trí để mở bảng chế tạo nâng cao bằng phím Tương tác (F).
/// - Server kiểm tra lại khoảng cách trước khi chế đồ cần bàn.
/// - Giữ Sprite luôn quay về Camera dù công trình bị xoay 90°.
/// </summary>
[DisallowMultipleComponent]
public sealed class ZimboCraftingStation : MonoBehaviour
{
    private static readonly List<ZimboCraftingStation> active = new List<ZimboCraftingStation>();

    [Tooltip("Tên hiện trên gợi ý tương tác và tiêu đề bảng chế tạo.")]
    [SerializeField]
    private string displayName = "Workbench";

    [Tooltip("Khoảng cách tối đa (m) từ Player tới bàn để dùng bàn.\nServer dùng giá trị này để kiểm tra.")]
    [Min(0.5f)]
    [SerializeField]
    private float useRadius = 2.6f;

    [Tooltip("Sprite con giữ hướng cố định (không xoay theo công trình).\nĐể trống sẽ tự lấy SpriteRenderer con đầu tiên.")]
    [SerializeField]
    private Transform faceCameraVisual;

    public string DisplayName => displayName;
    public float UseRadius => useRadius;

    private void Awake()
    {
        if (!faceCameraVisual)
        {
            SpriteRenderer sprite = GetComponentInChildren<SpriteRenderer>(true);

            if (sprite && sprite.transform != transform)
                faceCameraVisual = sprite.transform;
        }
    }

    private void OnEnable()
    {
        if (!active.Contains(this))
            active.Add(this);
    }

    private void OnDisable()
    {
        active.Remove(this);
    }

    private void LateUpdate()
    {
        if (faceCameraVisual)
            faceCameraVisual.rotation = Quaternion.identity;
    }

    /// <summary>Bàn gần nhất trong phạm vi dùng (cộng thêm padding).</summary>
    public static ZimboCraftingStation FindNearest(Vector3 position, float padding = 0f)
    {
        ZimboCraftingStation best = null;
        float bestDistance = float.MaxValue;

        foreach (ZimboCraftingStation station in active)
        {
            if (!station || station.name == "BuildGhost")
                continue;

            Vector3 delta = station.transform.position - position;
            delta.y = 0f;
            float distance = delta.magnitude;

            if (distance <= station.useRadius + padding && distance < bestDistance)
            {
                best = station;
                bestDistance = distance;
            }
        }

        return best;
    }

    public static bool AnyInRange(Vector3 position, float padding = 0f)
    {
        return FindNearest(position, padding);
    }
}
