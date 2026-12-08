using UnityEngine;

/// <summary>
/// Mô hình khối 3D của đồ ăn / nước / thuốc đang cầm trên tay
/// (theo Hotbar đang chọn, đồng bộ qua ZimboOnlinePlayerSurvival).
/// Khi đang dùng: đưa lên miệng / áp vào người, lắc nhẹ theo tiến độ,
/// xong thì nảy nhẹ. Chỉ là hình ảnh phía Client, không có Collider.
/// Tự gắn vào Player khi spawn.
/// </summary>
[DisallowMultipleComponent]
public sealed class ZimboHeldItemVisual : MonoBehaviour
{
    private enum Shape
    {
        None,
        Can,
        Bottle,
        Bandage,
        MedKitWhite,
        MedKitRed,
        Food,
        Medical
    }

    private ZimboOnlinePlayerSurvival survival;
    private ZimboOnlineInventory inventory;
    private ZimboPlayerMovement movement;
    private ZimboOnlinePlayerHealth health;

    private Transform anchor;
    private Transform model;
    private string currentId;
    private Shape currentShape;
    private float show;
    private float usePulse;
    private bool wasUsing;
    private Vector3 smoothedSide = Vector3.right;

    private void Awake()
    {
        survival = GetComponent<ZimboOnlinePlayerSurvival>();
        inventory = GetComponent<ZimboOnlineInventory>();
        movement = GetComponent<ZimboPlayerMovement>();
        health = GetComponent<ZimboOnlinePlayerHealth>();
    }

    private void OnDestroy()
    {
        if (anchor)
            Destroy(anchor.gameObject);
    }

    private void LateUpdate()
    {
        if (!survival)
            return;

        bool dead = health && health.IsDead;
        bool usingItem = survival.IsUsing;
        string id = dead ? null : (usingItem ? survival.UsingItemId : survival.HeldItemId);

        if (string.IsNullOrEmpty(id))
            id = null;

        if (id != currentId)
        {
            currentId = id;
            Rebuild(id);
        }

        float dt = Time.deltaTime;
        show = Mathf.MoveTowards(show, model ? 1f : 0f, dt * 6f);

        if (wasUsing && !usingItem)
            usePulse = 1f;

        wasUsing = usingItem;
        usePulse = Mathf.MoveTowards(usePulse, 0f, dt * 4f);

        if (!anchor)
            return;

        bool visible = model && show > 0.01f;

        if (anchor.gameObject.activeSelf != visible)
            anchor.gameObject.SetActive(visible);

        if (!visible)
            return;

        // Cầm ở phía tay theo hướng ngắm, hơi về trước người.
        Vector3 aim = movement ? movement.AimDirectionWorldXZ : transform.forward;
        aim.y = 0f;

        if (aim.sqrMagnitude < 0.001f)
            aim = Vector3.back;

        aim.Normalize();
        Vector3 side = Vector3.Cross(Vector3.up, aim);
        smoothedSide = Vector3.Slerp(smoothedSide, side, 1f - Mathf.Exp(-12f * dt));

        float t = Time.time;
        Vector3 position = transform.position +
                           Vector3.up * (0.42f + Mathf.Sin(t * 3.1f) * 0.012f) +
                           aim * 0.3f +
                           smoothedSide * 0.24f;

        Quaternion rotation = Quaternion.LookRotation(aim, Vector3.up);

        if (usingItem)
        {
            // Đưa lên miệng và lắc nhẹ như đang ăn / uống / băng bó.
            float progress = survival.UseProgress01;
            float lift = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(progress * 4f));
            position += Vector3.up * (0.28f * lift) - aim * (0.12f * lift) - smoothedSide * (0.14f * lift);
            rotation *= Quaternion.Euler(-35f * lift + Mathf.Sin(t * 14f) * 9f * lift, 0f, Mathf.Sin(t * 9f) * 6f * lift);
        }

        anchor.SetPositionAndRotation(position, rotation);

        float pop = 1f + usePulse * 0.35f;
        anchor.localScale = Vector3.one * Mathf.SmoothStep(0f, 1f, show) * pop;
    }

    private void Rebuild(string id)
    {
        if (model)
        {
            Destroy(model.gameObject);
            model = null;
        }

        currentShape = ResolveShape(id);

        if (currentShape == Shape.None)
            return;

        if (!anchor)
        {
            // Không làm con của Player để không xoay / lật theo sprite.
            anchor = new GameObject("HeldItem3D").transform;
            anchor.gameObject.layer = gameObject.layer;
        }

        model = ZimboBlockModel.CreateRoot(anchor, "Model");
        Build(model, currentShape);

        // Đồ cầm tay nhỏ: không đổ bóng để tránh bóng lốm đốm trên người.
        foreach (MeshRenderer renderer in model.GetComponentsInChildren<MeshRenderer>())
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
    }

    private Shape ResolveShape(string id)
    {
        if (string.IsNullOrEmpty(id))
            return Shape.None;

        string key = id.ToLowerInvariant();

        if (key.Contains("water") || key.Contains("bottle") || key.Contains("drink") || key.Contains("juice") || key.Contains("soda"))
            return Shape.Bottle;

        if (key.Contains("can") || key.Contains("soup") || key.Contains("beans"))
            return Shape.Can;

        if (key.Contains("bandage") || key.Contains("splint"))
            return Shape.Bandage;

        if (key.Contains("first_aid") || key.Contains("medkit"))
            return key.Contains("red") ? Shape.MedKitRed : Shape.MedKitWhite;

        ZimboItemDefinition item = null;

        if (inventory && inventory.Database)
            inventory.Database.TryGetItem(id, out item);

        if (item && item.IsHealing)
            return Shape.Medical;

        return Shape.Food;
    }

    private static void Build(Transform root, Shape shape)
    {
        Material baseMaterial = null;

        switch (shape)
        {
            case Shape.Can:
                ZimboBlockModel.Box(root, new Vector3(0f, 0.09f, 0f), new Vector3(0.13f, 0.18f, 0.13f), new Color(0.72f, 0.74f, 0.77f), baseMaterial);
                ZimboBlockModel.Box(root, new Vector3(0f, 0.09f, 0f), new Vector3(0.14f, 0.1f, 0.14f), new Color(0.78f, 0.3f, 0.2f), baseMaterial);
                ZimboBlockModel.Box(root, new Vector3(0f, 0.185f, 0f), new Vector3(0.11f, 0.01f, 0.11f), new Color(0.55f, 0.57f, 0.6f), baseMaterial);
                break;

            case Shape.Bottle:
                ZimboBlockModel.Box(root, new Vector3(0f, 0.11f, 0f), new Vector3(0.09f, 0.22f, 0.09f), new Color(0.45f, 0.72f, 0.95f), baseMaterial);
                ZimboBlockModel.Box(root, new Vector3(0f, 0.1f, 0f), new Vector3(0.095f, 0.07f, 0.095f), new Color(0.92f, 0.95f, 1f), baseMaterial);
                ZimboBlockModel.Box(root, new Vector3(0f, 0.245f, 0f), new Vector3(0.05f, 0.05f, 0.05f), new Color(0.2f, 0.45f, 0.9f), baseMaterial);
                break;

            case Shape.Bandage:
                ZimboBlockModel.Box(root, new Vector3(0f, 0.05f, 0f), new Vector3(0.14f, 0.1f, 0.14f), new Color(0.95f, 0.93f, 0.86f), baseMaterial);
                ZimboBlockModel.Box(root, new Vector3(0f, 0.05f, 0f), new Vector3(0.06f, 0.105f, 0.145f), new Color(0.86f, 0.82f, 0.72f), baseMaterial);
                break;

            case Shape.MedKitWhite:
            case Shape.MedKitRed:
            {
                bool red = shape == Shape.MedKitRed;
                Color body = red ? new Color(0.8f, 0.17f, 0.15f) : new Color(0.93f, 0.93f, 0.9f);
                Color cross = red ? new Color(0.97f, 0.97f, 0.95f) : new Color(0.82f, 0.15f, 0.13f);
                ZimboBlockModel.Box(root, new Vector3(0f, 0.08f, 0f), new Vector3(0.22f, 0.16f, 0.09f), body, baseMaterial);
                ZimboBlockModel.Box(root, new Vector3(0f, 0.08f, -0.047f), new Vector3(0.12f, 0.035f, 0.01f), cross, baseMaterial);
                ZimboBlockModel.Box(root, new Vector3(0f, 0.08f, -0.047f), new Vector3(0.035f, 0.12f, 0.01f), cross, baseMaterial);
                ZimboBlockModel.Box(root, new Vector3(0f, 0.175f, 0f), new Vector3(0.08f, 0.03f, 0.03f), new Color(0.3f, 0.3f, 0.32f), baseMaterial);
                break;
            }

            case Shape.Medical:
                ZimboBlockModel.Box(root, new Vector3(0f, 0.06f, 0f), new Vector3(0.12f, 0.12f, 0.08f), new Color(0.93f, 0.93f, 0.9f), baseMaterial);
                ZimboBlockModel.Box(root, new Vector3(0f, 0.06f, -0.042f), new Vector3(0.025f, 0.08f, 0.01f), new Color(0.82f, 0.15f, 0.13f), baseMaterial);
                ZimboBlockModel.Box(root, new Vector3(0f, 0.06f, -0.042f), new Vector3(0.08f, 0.025f, 0.01f), new Color(0.82f, 0.15f, 0.13f), baseMaterial);
                break;

            default:
                ZimboBlockModel.Box(root, new Vector3(0f, 0.06f, 0f), new Vector3(0.16f, 0.12f, 0.1f), new Color(0.76f, 0.56f, 0.3f), baseMaterial);
                ZimboBlockModel.Box(root, new Vector3(0f, 0.125f, 0f), new Vector3(0.17f, 0.012f, 0.11f), new Color(0.55f, 0.36f, 0.18f), baseMaterial);
                break;
        }
    }
}
