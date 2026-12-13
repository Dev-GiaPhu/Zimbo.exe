using UnityEngine;

/// <summary>
/// Tự đặt kích thước BoxCollider theo chiều cao mô hình (Renderer con),
/// với tiết diện cố định quanh gốc: hợp cho vật cao mảnh như cột đèn,
/// biển báo (không chặn lối đi dưới cần đèn).
/// Chạy trong Awake nên Server và Client cho cùng kết quả.
/// </summary>
[RequireComponent(typeof(BoxCollider))]
public sealed class ZimboAutoFitCollider : MonoBehaviour
{
    [Tooltip("Tiết diện ngang của Collider quanh gốc (mét, theo trục X và Z cục bộ).")]
    [SerializeField]
    private Vector2 footprint = new Vector2(0.4f, 0.4f);

    [Tooltip("Chiều cao tối thiểu nếu không đo được mô hình.")]
    [SerializeField]
    private float minimumHeight = 2.5f;

    private void Awake()
    {
        BoxCollider box = GetComponent<BoxCollider>();
        float height = minimumHeight;
        bool found = false;
        float top = 0f;
        float lowest = float.MaxValue;
        Vector2 baseCenter = Vector2.zero;

        foreach (Renderer renderer in GetComponentsInChildren<Renderer>(true))
        {
            if (!(renderer is MeshRenderer))
                continue;

            Bounds bounds = renderer.bounds;
            Vector3 max = transform.InverseTransformPoint(bounds.max);
            Vector3 min = transform.InverseTransformPoint(bounds.min);
            float localTop = Mathf.Max(max.y, min.y);
            float localBottom = Mathf.Min(max.y, min.y);

            // Phần chạm đất thấp nhất (thân cột) quyết định tâm ngang.
            if (localBottom < lowest)
            {
                lowest = localBottom;
                Vector3 c = (max + min) * 0.5f;
                baseCenter = new Vector2(c.x, c.z);
            }

            top = found ? Mathf.Max(top, localTop) : localTop;
            found = true;
        }

        if (found && top > 0.2f)
            height = top;

        box.center = new Vector3(baseCenter.x, height * 0.5f, baseCenter.y);
        box.size = new Vector3(footprint.x, height, footprint.y);
    }
}
