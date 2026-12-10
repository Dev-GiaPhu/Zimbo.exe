using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

/// <summary>Một ô hàng trong máy bán hàng.</summary>
[System.Serializable]
public struct ZimboVendingSlot
{
    /// <summary>ID vật phẩm, hoặc "card:&lt;id thẻ&gt;" cho thẻ nâng cấp.</summary>
    public string itemId;
    public int amount;
    public int price;
    public int stock;

    public const string CardPrefix = "card:";

    public bool IsCard => itemId != null && itemId.StartsWith(CardPrefix);
    public string CardId => IsCard ? itemId.Substring(CardPrefix.Length) : null;
}

/// <summary>
/// Máy bán hàng tự động trong World (phần hiển thị, có ở mọi máy).
///
/// - ZimboOnlineVendingStore (Server) tạo/xóa và đồng bộ hàng.
/// - Mô hình 3D khối hộp kiểu Blockbench, màn hình kính phát sáng, đèn tắt khi hết hàng.
/// - Collider + NavMeshObstacle để Player và Zimbo không đi xuyên.
/// </summary>
[DisallowMultipleComponent]
public sealed class ZimboVendingMachine : MonoBehaviour
{
    private static readonly List<ZimboVendingMachine> active = new List<ZimboVendingMachine>();

    public const float UseRadius = 2.4f;

    public int Id { get; private set; }
    public ZimboVendingSlot[] Slots { get; private set; } = new ZimboVendingSlot[0];

    public bool IsEmpty
    {
        get
        {
            foreach (ZimboVendingSlot slot in Slots)
            {
                if (slot.stock > 0)
                    return false;
            }

            return true;
        }
    }

    public static IReadOnlyList<ZimboVendingMachine> Active => active;

    private Renderer[] litParts = new Renderer[0];
    private Material litMaterial;
    private Material darkMaterial;
    private float hitFeedbackTimer;
    private Vector3 restLocalPosition;
    private Quaternion restLocalRotation;

    // ==================================================
    // TẠO
    // ==================================================

    public static ZimboVendingMachine Create(int id, Vector3 position, int rotation, int style, Material baseMaterial, Transform parent)
    {
        GameObject go = new GameObject("VendingMachine_" + id);
        go.layer = 7;
        go.transform.SetParent(parent, false);
        go.transform.SetPositionAndRotation(position, Quaternion.Euler(0f, (rotation & 3) * 90f, 0f));

        BoxCollider box = go.AddComponent<BoxCollider>();
        box.center = new Vector3(0f, 1.05f, 0f);
        box.size = new Vector3(1.2f, 2.1f, 0.9f);

        NavMeshObstacle obstacle = go.AddComponent<NavMeshObstacle>();
        obstacle.shape = NavMeshObstacleShape.Box;
        obstacle.center = box.center;
        obstacle.size = box.size + new Vector3(0.1f, 0f, 0.1f);
        obstacle.carving = true;
        obstacle.carveOnlyStationary = true;

        ZimboVendingMachine machine = go.AddComponent<ZimboVendingMachine>();
        machine.Id = id;
        machine.restLocalPosition = go.transform.localPosition;
        machine.restLocalRotation = go.transform.localRotation;
        machine.BuildModel(style, baseMaterial);
        return machine;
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

    private void Update()
    {
        if (hitFeedbackTimer <= 0f)
            return;

        hitFeedbackTimer -= Time.deltaTime;
        float fade = Mathf.Clamp01(hitFeedbackTimer / 0.2f);
        float shake = Mathf.Sin((0.2f - hitFeedbackTimer) * 80f) * 0.035f * fade;
        transform.localPosition = restLocalPosition + new Vector3(shake, 0f, 0f);
        transform.localRotation = restLocalRotation * Quaternion.Euler(0f, 0f, shake * 55f);

        if (hitFeedbackTimer <= 0f)
        {
            transform.localPosition = restLocalPosition;
            transform.localRotation = restLocalRotation;
        }
    }

    public void PlayHitFeedback()
    {
        hitFeedbackTimer = 0.2f;
        ZimboVfx.Debris(transform.position + Vector3.up, new[] { new Color(1f, 0.32f, 0.2f), Metal }, 5);
        ZimboCameraShake.Add(0.045f, transform.position);
        ZimboSfx.Play(ZimboSfx.Kind.Hit, transform.position, 0.55f);
    }

    public void SetSlots(ZimboVendingSlot[] slots)
    {
        Slots = slots ?? new ZimboVendingSlot[0];
        RefreshLights();
    }

    /// <summary>Máy gần nhất trong tầm dùng.</summary>
    public static ZimboVendingMachine FindNearest(Vector3 position, float padding = 0f)
    {
        ZimboVendingMachine best = null;
        float bestDistance = float.MaxValue;

        foreach (ZimboVendingMachine machine in active)
        {
            if (!machine)
                continue;

            Vector3 delta = machine.transform.position - position;
            delta.y = 0f;
            float distance = delta.magnitude;

            if (distance <= UseRadius + padding && distance < bestDistance)
            {
                best = machine;
                bestDistance = distance;
            }
        }

        return best;
    }

    // ==================================================
    // MÔ HÌNH
    // ==================================================

    private static readonly Color[] BodyColors = { new Color(0.72f, 0.16f, 0.14f), new Color(0.16f, 0.36f, 0.68f), new Color(0.2f, 0.52f, 0.3f) };
    private static readonly Color[] TrimColors = { new Color(0.48f, 0.09f, 0.08f), new Color(0.09f, 0.21f, 0.45f), new Color(0.11f, 0.33f, 0.18f) };
    private static readonly Color Metal = new Color(0.55f, 0.57f, 0.6f);
    private static readonly Color DarkMetal = new Color(0.22f, 0.23f, 0.25f);
    private static readonly Color Glass = new Color(0.55f, 0.85f, 0.95f);
    private static readonly Color GlassOff = new Color(0.12f, 0.16f, 0.18f);
    private static readonly Color Rust = new Color(0.5f, 0.27f, 0.13f);
    private static readonly Color[] Products =
    {
        new Color(0.95f, 0.8f, 0.25f), new Color(0.3f, 0.75f, 0.95f), new Color(0.95f, 0.45f, 0.3f), new Color(0.5f, 0.9f, 0.4f)
    };

    private void BuildModel(int style, Material baseMaterial)
    {
        int s = Mathf.Abs(style) % BodyColors.Length;
        Color body = BodyColors[s];
        Color trim = TrimColors[s];
        Transform root = ZimboBlockModel.CreateRoot(transform);

        // Thân + chân + nóc.
        ZimboBlockModel.Box(root, new Vector3(0f, 1.05f, -0.05f), new Vector3(1.2f, 1.9f, 0.8f), body, baseMaterial);
        ZimboBlockModel.Box(root, new Vector3(0f, 0.05f, -0.05f), new Vector3(1.24f, 0.1f, 0.84f), DarkMetal, baseMaterial);
        ZimboBlockModel.Box(root, new Vector3(0f, 2.04f, -0.05f), new Vector3(1.26f, 0.1f, 0.86f), trim, baseMaterial);

        // Mặt trước: khung kính trưng bày + kệ hàng.
        ZimboBlockModel.Box(root, new Vector3(-0.14f, 1.3f, 0.36f), new Vector3(0.82f, 1.2f, 0.04f), DarkMetal, baseMaterial);
        Transform glass = ZimboBlockModel.Box(root, new Vector3(-0.14f, 1.3f, 0.385f), new Vector3(0.74f, 1.12f, 0.02f), Glass, baseMaterial, true);

        for (int row = 0; row < 4; row++)
        {
            float y = 0.86f + row * 0.27f;
            ZimboBlockModel.Box(root, new Vector3(-0.14f, y - 0.07f, 0.33f), new Vector3(0.74f, 0.02f, 0.06f), Metal, baseMaterial);

            for (int col = 0; col < 4; col++)
            {
                Color product = Products[(row + col + s) % Products.Length];
                ZimboBlockModel.Box(root, new Vector3(-0.42f + col * 0.185f, y + 0.02f, 0.32f), new Vector3(0.11f, 0.15f, 0.08f), product, baseMaterial);
            }
        }

        // Bảng điều khiển bên phải: phím bấm, khe tiền, màn hình nhỏ.
        ZimboBlockModel.Box(root, new Vector3(0.43f, 1.3f, 0.36f), new Vector3(0.26f, 1.2f, 0.04f), trim, baseMaterial);
        Transform display = ZimboBlockModel.Box(root, new Vector3(0.43f, 1.72f, 0.385f), new Vector3(0.18f, 0.1f, 0.02f), new Color(0.4f, 1f, 0.5f), baseMaterial, true);

        for (int k = 0; k < 6; k++)
        {
            float x = 0.38f + (k % 2) * 0.1f;
            float y = 1.5f - (k / 2) * 0.1f;
            ZimboBlockModel.Box(root, new Vector3(x, y, 0.385f), new Vector3(0.06f, 0.06f, 0.02f), Metal, baseMaterial);
        }

        ZimboBlockModel.Box(root, new Vector3(0.43f, 1.08f, 0.385f), new Vector3(0.05f, 0.14f, 0.02f), DarkMetal, baseMaterial);

        // Khay lấy hàng + vết gỉ.
        ZimboBlockModel.Box(root, new Vector3(-0.14f, 0.42f, 0.36f), new Vector3(0.74f, 0.22f, 0.04f), DarkMetal, baseMaterial);
        ZimboBlockModel.Box(root, new Vector3(-0.14f, 0.45f, 0.385f), new Vector3(0.6f, 0.12f, 0.02f), new Color(0.08f, 0.08f, 0.09f), baseMaterial);
        ZimboBlockModel.Box(root, new Vector3(-0.5f, 0.25f, 0.37f), new Vector3(0.14f, 0.1f, 0.03f), Rust, baseMaterial);
        ZimboBlockModel.Box(root, new Vector3(0.61f, 0.7f, 0.1f), new Vector3(0.02f, 0.3f, 0.2f), Rust, baseMaterial);

        litParts = new[] { glass.GetComponent<Renderer>(), display.GetComponent<Renderer>() };
        litMaterial = glass.GetComponent<Renderer>().sharedMaterial;
        darkMaterial = ZimboBlockModel.MaterialFor(baseMaterial, GlassOff);
    }

    private void RefreshLights()
    {
        bool lit = !IsEmpty;

        // Hết hàng: màn hình tắt, máy trông "chết" (gợi ý có thể tháo).
        if (litParts.Length > 0 && litParts[0])
            litParts[0].sharedMaterial = lit ? litMaterial : darkMaterial;

        if (litParts.Length > 1 && litParts[1])
            litParts[1].enabled = lit;
    }
}
