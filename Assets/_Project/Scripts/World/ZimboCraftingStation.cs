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

    [Tooltip("Vật liệu URP Lit gốc để dựng mô hình 3D khối hộp (kiểu Blockbench).\nĐể trống thì giữ Sprite cũ.")]
    [SerializeField]
    private Material cubeMaterial;


    public string DisplayName => displayName;
    public float UseRadius => useRadius;

    public static IReadOnlyList<ZimboCraftingStation> Active => active;

    private void Awake()
    {
        if (cubeMaterial && BuildBlockModel())
        {
            // Đã có mô hình 3D: tắt Sprite cũ.
            foreach (SpriteRenderer sprite in GetComponentsInChildren<SpriteRenderer>(true))
                sprite.enabled = false;

            faceCameraVisual = null;
            return;
        }

        if (!faceCameraVisual)
        {
            SpriteRenderer sprite = GetComponentInChildren<SpriteRenderer>(true);

            if (sprite && sprite.transform != transform)
                faceCameraVisual = sprite.transform;
        }
    }

    // ==================================================
    // MÔ HÌNH 3D KHỐI HỘP
    // ==================================================

    private static readonly Color WoodLight = new Color(0.66f, 0.46f, 0.26f);
    private static readonly Color WoodMid = new Color(0.52f, 0.35f, 0.19f);
    private static readonly Color WoodDark = new Color(0.36f, 0.24f, 0.13f);
    private static readonly Color Iron = new Color(0.42f, 0.44f, 0.47f);
    private static readonly Color Steel = new Color(0.72f, 0.74f, 0.76f);
    private static readonly Color Rust = new Color(0.55f, 0.28f, 0.14f);
    private static readonly Color Red = new Color(0.62f, 0.16f, 0.12f);

    private bool BuildBlockModel()
    {
        if (!ZimboBlockModel.CubeMesh)
            return false;

        Transform root = ZimboBlockModel.CreateRoot(transform);

        // Mặt bàn: 3 tấm ván + nẹp hai đầu.
        Box(root, new Vector3(0f, 0.95f, -0.26f), new Vector3(1.8f, 0.1f, 0.27f), WoodLight);
        Box(root, new Vector3(0f, 0.955f, 0f), new Vector3(1.8f, 0.1f, 0.26f), WoodMid);
        Box(root, new Vector3(0f, 0.95f, 0.26f), new Vector3(1.8f, 0.1f, 0.27f), WoodLight);
        Box(root, new Vector3(-0.86f, 0.96f, 0f), new Vector3(0.1f, 0.11f, 0.82f), WoodDark);
        Box(root, new Vector3(0.86f, 0.96f, 0f), new Vector3(0.1f, 0.11f, 0.82f), WoodDark);

        // Bốn chân + thanh giằng + kệ dưới.
        foreach (float x in new[] { -0.78f, 0.78f })
        {
            foreach (float z in new[] { -0.3f, 0.3f })
                Box(root, new Vector3(x, 0.45f, z), new Vector3(0.12f, 0.9f, 0.12f), WoodDark);

            Box(root, new Vector3(x, 0.22f, 0f), new Vector3(0.08f, 0.08f, 0.6f), WoodMid);
        }

        Box(root, new Vector3(0f, 0.26f, 0f), new Vector3(1.5f, 0.05f, 0.56f), WoodMid);
        Box(root, new Vector3(-0.35f, 0.33f, 0.05f), new Vector3(0.6f, 0.08f, 0.18f), WoodLight);
        Box(root, new Vector3(-0.3f, 0.41f, 0.02f), new Vector3(0.55f, 0.08f, 0.16f), WoodMid);
        Box(root, new Vector3(0.45f, 0.38f, -0.05f), new Vector3(0.3f, 0.18f, 0.26f), Rust);
        Box(root, new Vector3(0.45f, 0.48f, -0.05f), new Vector3(0.32f, 0.03f, 0.28f), Iron);

        // Bảng treo dụng cụ phía sau.
        Box(root, new Vector3(-0.72f, 1.3f, -0.36f), new Vector3(0.08f, 0.62f, 0.08f), WoodDark);
        Box(root, new Vector3(0.72f, 1.3f, -0.36f), new Vector3(0.08f, 0.62f, 0.08f), WoodDark);
        Box(root, new Vector3(0f, 1.32f, -0.37f), new Vector3(1.4f, 0.46f, 0.04f), WoodMid);
        Box(root, new Vector3(0f, 1.6f, -0.36f), new Vector3(1.56f, 0.06f, 0.1f), WoodDark);
        // Cờ lê + búa treo.
        Box(root, new Vector3(-0.45f, 1.3f, -0.33f), new Vector3(0.05f, 0.3f, 0.03f), Steel);
        Box(root, new Vector3(-0.45f, 1.45f, -0.33f), new Vector3(0.12f, 0.06f, 0.03f), Steel);
        Box(root, new Vector3(-0.15f, 1.28f, -0.33f), new Vector3(0.05f, 0.32f, 0.03f), WoodLight);
        Box(root, new Vector3(-0.15f, 1.43f, -0.33f), new Vector3(0.18f, 0.07f, 0.05f), Iron);
        // Cưa treo.
        Box(root, new Vector3(0.3f, 1.3f, -0.335f), new Vector3(0.42f, 0.12f, 0.02f), Steel);
        Box(root, new Vector3(0.56f, 1.32f, -0.33f), new Vector3(0.12f, 0.14f, 0.04f), Red);

        // Ê-tô sắt bên phải mặt bàn.
        Box(root, new Vector3(0.68f, 1.06f, 0.22f), new Vector3(0.2f, 0.12f, 0.18f), Iron);
        Box(root, new Vector3(0.68f, 1.1f, 0.36f), new Vector3(0.18f, 0.1f, 0.06f), Iron);
        Box(root, new Vector3(0.68f, 1.1f, 0.44f), new Vector3(0.03f, 0.03f, 0.16f), Steel);

        // Đồ trên bàn: tấm ván đang làm, búa, đinh.
        Box(root, new Vector3(-0.25f, 1.03f, 0.08f), new Vector3(0.7f, 0.05f, 0.22f), WoodLight).localRotation = Quaternion.Euler(0f, 8f, 0f);
        Box(root, new Vector3(0.22f, 1.025f, -0.12f), new Vector3(0.28f, 0.04f, 0.04f), WoodDark).localRotation = Quaternion.Euler(0f, -25f, 0f);
        Box(root, new Vector3(0.1f, 1.04f, -0.07f), new Vector3(0.06f, 0.07f, 0.12f), Iron).localRotation = Quaternion.Euler(0f, -25f, 0f);
        Box(root, new Vector3(0.36f, 1.03f, 0.2f), new Vector3(0.1f, 0.06f, 0.1f), Rust);

        return true;
    }

    private Transform Box(Transform parent, Vector3 center, Vector3 size, Color color)
    {
        return ZimboBlockModel.Box(parent, center, size, color, cubeMaterial);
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
