using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Vật chứa Loot đặt trong Chunk prefab: thùng gỗ, hộp,
/// tủ, Container...
///
/// - Phá được: nhận sát thương từ đạn và vũ khí cận chiến
///   (Server). Hết HP thì vỡ và vật phẩm văng ra.
/// - Mở được: Player đứng gần nhấn phím tương tác (cùng phím
///   nhặt đồ, khi không có vật phẩm nào trong phạm vi nhặt).
///
/// Vật phẩm văng ra bằng đúng cơ chế văng đồ hiện có của
/// ZimboWorldItem. Server quyết định Loot, lưu trạng thái theo
/// World/Chunk; mở/phá rồi thì không sinh lại khi Chunk
/// unload/reload hoặc tải lại World.
///
/// Không cần NetworkObject. Không tự phá mọi vật trang trí:
/// chỉ đối tượng có Component này mới là vật chứa.
/// </summary>
[DisallowMultipleComponent]
public sealed class ZimboLootContainer : ZimboLootSourceBase
{
    public enum AccessMode
    {
        // Chỉ phá bằng vũ khí.
        Break = 0,

        // Chỉ mở bằng phím tương tác.
        Open = 1,

        // Mở hoặc phá đều được.
        OpenOrBreak = 2
    }

    [Header("1. Loot")]

    [Tooltip(
        "Bảng Loot quyết định vật phẩm bên trong.\n" +
        "Tạo bằng chuột phải Project > Create > Zimbo > Loot > Loot Table, " +
        "hoặc menu Tools/Zimbo/Loot.\n" +
        "Để trống: vật chứa vẫn mở/phá được nhưng luôn rỗng."
    )]
    [SerializeField]
    private ZimboLootTable lootTable;

    [Tooltip(
        "Cách Player lấy Loot từ vật chứa.\n" +
        "Break: chỉ phá bằng súng/cận chiến.\n" +
        "Open: chỉ mở bằng phím tương tác.\n" +
        "Open Or Break: cả hai đều được."
    )]
    [SerializeField]
    private AccessMode accessMode = AccessMode.Break;

    [Header("2. Phá vật chứa")]

    [Tooltip(
        "Máu của vật chứa khi phá bằng vũ khí.\n" +
        "Ví dụ 30: súng lục 10 damage cần 3 phát.\n" +
        "HP chỉ giữ trong phiên chạy: Chunk unload thì vật chứa " +
        "chưa vỡ trở lại đầy máu. Trạng thái đã vỡ luôn được lưu.\n" +
        "Chỉ dùng khi Access Mode cho phép phá."
    )]
    [Min(0.01f)]
    [SerializeField]
    private float maxHealth = 30f;

    [SerializeField]
    [Tooltip("Nhân Max Health theo kích thước vật (Container lớn bền hơn thùng nhỏ, tối đa x10).")]
    private bool scaleHealthBySize = true;

    [Header("3. Mở vật chứa")]

    [Tooltip(
        "Khoảng cách cộng thêm vào bán kính nhặt của Player " +
        "khi mở vật chứa, đơn vị mét Unity.\n" +
        "Khoảng cách tính trên mặt phẳng XZ từ Player tới gốc " +
        "của vật chứa. Tăng cho vật chứa lớn (ví dụ Container)."
    )]
    [Min(0f)]
    [SerializeField]
    private float interactionPadding = 0.5f;

    [Header("4. Vị trí văng vật phẩm")]

    [Tooltip(
        "Điểm bắt đầu văng vật phẩm (chỉ dùng vị trí).\n" +
        "Để trống: dùng gốc của vật chứa.\n" +
        "Với vật chứa mở được (vẫn còn Collider sau khi mở), " +
        "nên đặt một Transform con phía trước cửa/nắp, " +
        "nằm ngoài Collider, sát mặt đất.\n" +
        "Hiệu ứng văng bắt đầu cao hơn điểm này theo " +
        "Drop Launch Height của World Item Prefab."
    )]
    [SerializeField]
    private Transform lootLaunchPoint;

    [Tooltip(
        "Nếu điểm văng bị vật cản chiếm chỗ, Server thử thêm " +
        "8 điểm trên vòng tròn quanh vật chứa với bán kính này " +
        "(mét Unity).\n" +
        "Nếu vẫn thất bại, vật phẩm văng ra từ chỗ Player gây " +
        "tác động; cuối cùng đặt đứng yên tại chân Player để " +
        "không bao giờ mất vật phẩm."
    )]
    [Min(0f)]
    [SerializeField]
    private float fallbackRingRadius = 0.9f;

    [Header("5. Hiển thị theo trạng thái")]

    [Tooltip(
        "Các đối tượng bị ẩn khi vật chứa VỠ.\n" +
        "Để trống: tự tắt mọi Renderer và Collider của vật chứa " +
        "(bao gồm các con), để vật chứa biến mất và không còn " +
        "cản đường hoặc chặn đạn."
    )]
    [SerializeField]
    private GameObject[] hideWhenBroken;

    [Tooltip(
        "Các đối tượng được hiện khi vật chứa VỠ, ví dụ mảnh vỡ.\n" +
        "Nên tắt sẵn trong prefab. Có thể để trống."
    )]
    [SerializeField]
    private GameObject[] showWhenBroken;

    [Tooltip(
        "Các đối tượng bị ẩn khi vật chứa được MỞ, " +
        "ví dụ nắp đóng. Có thể để trống."
    )]
    [SerializeField]
    private GameObject[] hideWhenOpened;

    [Tooltip(
        "Các đối tượng được hiện khi vật chứa được MỞ, " +
        "ví dụ nắp mở. Nên tắt sẵn trong prefab. Có thể để trống."
    )]
    [SerializeField]
    private GameObject[] showWhenOpened;

    [Header("5. Hiển thị và hiệu ứng")]

    [Tooltip(
        "Tên hiện trong gợi ý phím, ví dụ \"[E] Open Supply Crate\".\n" +
        "Chữ tiếng Anh. Để trống: \"Container\"."
    )]
    [SerializeField]
    private string displayName = "Container";

    [Tooltip(
        "Màu các mảnh vỡ văng ra khi vật chứa bị phá.\n" +
        "Để trống: dùng màu gỗ mặc định."
    )]
    [SerializeField]
    private Color[] debrisColors = new Color[0];

    [Tooltip("Số mảnh vỡ văng ra khi bị phá.")]
    [SerializeField]
    [Range(0, 64)]
    private int debrisCount = 16;

    [Tooltip("Độ mạnh rung màn hình khi vật chứa vỡ (0 = tắt).")]
    [SerializeField]
    [Range(0f, 1f)]
    private float breakShake = 0.35f;

    public string DisplayName =>
        string.IsNullOrWhiteSpace(displayName) ? "Container" : displayName;

    public Color[] DebrisColors => debrisColors;

    public int DebrisCount => debrisCount;

    public float BreakShake => breakShake;

    /// <summary>% HP còn lại (0..1). Chỉ chính xác trên Server.</summary>
    public float HealthFraction =>
        Mathf.Clamp01(CurrentHealth / Mathf.Max(0.01f, EffectiveMaxHealth));

    private static readonly List<ZimboLootContainer> activeContainers =
        new List<ZimboLootContainer>();

    // HP chỉ có ý nghĩa trên Server.
    private float currentHealth;
    private bool healthInitialized;

    // Lưu trạng thái bật/tắt ban đầu để khôi phục khi đổi World.
    private readonly List<Renderer> autoRenderers =
        new List<Renderer>();

    private readonly List<Collider> autoColliders =
        new List<Collider>();

    private readonly List<bool> autoRendererStates =
        new List<bool>();

    private readonly List<bool> autoColliderStates =
        new List<bool>();

    private bool autoComponentsCaptured;

    public ZimboLootTable LootTable => lootTable;

    public AccessMode Access => accessMode;

    public bool CanBeOpened =>
        accessMode == AccessMode.Open ||
        accessMode == AccessMode.OpenOrBreak;

    // Mọi vật chứa đều phá được (kể cả loại chỉ mở bằng phím):
    // thế giới sinh tồn, cái gì cũng đập được.
    public bool CanBeBroken => true;

    public float InteractionPadding => interactionPadding;

    public float FallbackRingRadius => fallbackRingRadius;

    public float CurrentHealth =>
        healthInitialized ? currentHealth : EffectiveMaxHealth;

    private float sizeHealthScale = -1f;

    /// <summary>
    /// HP thực tế = Max Health x hệ số kích thước (vật càng to càng bền,
    /// ví dụ Container nhiều máu hơn thùng gỗ). Tắt bằng Scale Health By Size.
    /// </summary>
    public float EffectiveMaxHealth
    {
        get
        {
            if (!scaleHealthBySize)
                return maxHealth;

            if (sizeHealthScale < 0f)
            {
                Bounds b = default;
                bool has = false;

                foreach (Renderer r in GetComponentsInChildren<Renderer>())
                {
                    if (!has) { b = r.bounds; has = true; }
                    else b.Encapsulate(r.bounds);
                }

                float side = has ? Mathf.Pow(Mathf.Max(0.001f, b.size.x * b.size.y * b.size.z), 1f / 3f) : 1f;
                sizeHealthScale = Mathf.Clamp(Mathf.Pow(side, 1.5f), 1f, 10f);
            }

            return maxHealth * sizeHealthScale;
        }
    }

    [RuntimeInitializeOnLoadMethod(
        RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetContainerRegistry()
    {
        activeContainers.Clear();
    }

    protected override void OnEnable()
    {
        base.OnEnable();

        if (!activeContainers.Contains(this))
            activeContainers.Add(this);

        healthInitialized = false;
    }

    protected override void OnDisable()
    {
        activeContainers.Remove(this);

        base.OnDisable();
    }

    /// <summary>
    /// Vị trí văng ưu tiên.
    /// </summary>
    public Vector3 LaunchPosition =>
        lootLaunchPoint
            ? lootLaunchPoint.position
            : transform.position;

    /// <summary>
    /// Điểm văng Loot ở phía người chơi đang đứng: sát mép thùng,
    /// lùi ra ngoài thân một chút, ngang mặt đất của thùng.
    /// Có Loot Launch Point thì luôn dùng điểm đó (người thiết kế đặt tay).
    /// </summary>
    public Vector3 OpeningPosition(Vector3 actorPosition)
    {
        if (lootLaunchPoint)
            return lootLaunchPoint.position;

        Vector3 pivot = transform.position;
        Vector3 edge = ClosestPointXZ(actorPosition);
        Vector3 outward = actorPosition - edge;
        outward.y = 0f;

        if (outward.sqrMagnitude < 0.0001f)
        {
            outward = actorPosition - pivot;
            outward.y = 0f;
        }

        if (outward.sqrMagnitude < 0.0001f)
            outward = transform.forward;

        outward.y = 0f;
        Vector3 position = edge + outward.normalized * 0.4f;

        // Độ cao lấy theo chân người chơi (luôn đứng trên mặt đất),
        // tránh trường hợp gốc thùng nằm dưới nền làm đồ rơi xuyên đất.
        position.y = float.IsNaN(actorPosition.y) || float.IsInfinity(actorPosition.y)
            ? pivot.y
            : Mathf.Max(pivot.y, actorPosition.y);
        return position;
    }

    /// <summary>Bán kính vòng dự phòng: luôn nằm ngoài thân thùng, kể cả thùng lớn.</summary>
    public float RingRadiusOutsideBody()
    {
        if (interactColliders == null)
            interactColliders = GetComponentsInChildren<Collider>(true);

        float extent = 0f;

        foreach (Collider collider in interactColliders)
        {
            if (!collider || !collider.enabled || collider.isTrigger)
                continue;

            Bounds bounds = collider.bounds;
            Vector3 offset = bounds.center - transform.position;
            offset.y = 0f;
            extent = Mathf.Max(extent, offset.magnitude + Mathf.Max(bounds.extents.x, bounds.extents.z));
        }

        return Mathf.Max(fallbackRingRadius, extent + 0.35f);
    }

    /// <summary>
    /// Đặt lại HP đầy, dùng khi Key vừa được xác định
    /// hoặc World thay đổi. Chỉ Store trên Server gọi.
    /// </summary>
    public void ResetHealthServer()
    {
        currentHealth = Mathf.Max(0.01f, EffectiveMaxHealth);
        healthInitialized = true;
    }

    /// <summary>
    /// Trừ HP trên Server. Trả về true nếu HP về 0.
    /// Không tự giải phóng Loot; Store làm việc đó để
    /// bảo đảm lưu trạng thái và đồng bộ Client.
    /// </summary>
    public bool ConsumeHealthServer(float damage)
    {
        if (!healthInitialized)
            ResetHealthServer();

        if (damage <= 0f ||
            float.IsNaN(damage) ||
            float.IsInfinity(damage))
        {
            return false;
        }

        currentHealth -= damage;

        if (logLootSource)
        {
            Debug.Log(
                "[Zimbo Loot] Container nhận damage" +
                " | Key=" + SourceKey +
                " | Damage=" + damage +
                " | HP=" + Mathf.Max(0f, currentHealth),
                this
            );
        }

        return currentHealth <= 0f;
    }

    /// <summary>
    /// API cho đạn và vũ khí cận chiến phía Server.
    /// Bỏ qua an toàn khi đang chơi Offline hoặc là Client.
    /// </summary>
    public void ApplyDamageServer(
        float damage,
        Vector3 sourcePosition)
    {
        ZimboOnlineLootSourceStore store =
            ZimboOnlineLootSourceStore.Instance;

        if (!store)
            return;

        store.DamageContainerServer(
            this,
            damage,
            sourcePosition
        );
    }

    /// <summary>
    /// Tìm vật chứa mở được gần nhất phía Client
    /// (chỉ dùng để chọn mục tiêu gửi yêu cầu;
    /// Server kiểm tra lại toàn bộ điều kiện).
    /// </summary>
    public static ZimboLootContainer FindNearestOpenable(
        Vector3 position,
        float radius)
    {
        ZimboLootContainer best = null;
        float bestDistance = float.MaxValue;

        foreach (ZimboLootContainer container in activeContainers)
        {
            if (!container ||
                !container.isActiveAndEnabled ||
                !container.CanBeOpened ||
                !container.HasSourceKey ||
                container.AppliedState !=
                    ZimboLootSourceState.Untouched)
            {
                continue;
            }

            float distance =
                container.GetSqrDistanceXZ(position);

            float limit =
                Mathf.Max(0f, radius) +
                container.interactionPadding;

            if (distance > limit * limit ||
                distance >= bestDistance)
            {
                continue;
            }

            best = container;
            bestDistance = distance;
        }

        return best;
    }

    /// <summary>
    /// Khoảng cách (bình phương, mặt phẳng XZ) tới mép Collider
    /// gần nhất thay vì tới tâm: đứng ở mặt nào của thùng cũng mở được.
    /// Client và Server dùng chung hàm này nên kết quả khớp nhau.
    /// </summary>
    public float GetSqrDistanceXZ(Vector3 position)
    {
        Vector3 delta = ClosestPointXZ(position) - position;
        delta.y = 0f;
        return delta.sqrMagnitude;
    }

    private Collider[] interactColliders;

    /// <summary>Độ cao mặt trên của vật chứa (để đặt gợi ý phím ngay trên nắp).</summary>
    public float TopHeight()
    {
        if (interactColliders == null)
            interactColliders = GetComponentsInChildren<Collider>(true);

        float top = float.MinValue;

        foreach (Collider collider in interactColliders)
        {
            if (collider && collider.enabled && collider.gameObject.activeInHierarchy && !collider.isTrigger)
                top = Mathf.Max(top, collider.bounds.max.y);
        }

        return top > float.MinValue ? top : transform.position.y + 1f;
    }

    /// <summary>Điểm gần nhất trên thân vật chứa (theo Collider đang bật).</summary>
    public Vector3 ClosestPointXZ(Vector3 position)
    {
        Vector3 pivot = transform.position;
        Vector3 flat = pivot - position;
        flat.y = 0f;

        // Ở xa: tâm là đủ chính xác, khỏi tốn truy vấn vật lý.
        if (flat.sqrMagnitude > 64f)
            return pivot;

        if (interactColliders == null)
            interactColliders = GetComponentsInChildren<Collider>(true);

        Vector3 best = pivot;
        float bestSqr = flat.sqrMagnitude;

        foreach (Collider collider in interactColliders)
        {
            if (!collider ||
                !collider.enabled ||
                !collider.gameObject.activeInHierarchy ||
                collider.isTrigger)
            {
                continue;
            }

            Vector3 query = position;
            query.y = collider.bounds.center.y;

            Vector3 point =
                collider is MeshCollider mesh && !mesh.convex
                    ? collider.ClosestPointOnBounds(query)
                    : collider.ClosestPoint(query);

            Vector3 d = point - position;
            d.y = 0f;

            if (d.sqrMagnitude < bestSqr)
            {
                bestSqr = d.sqrMagnitude;
                best = point;
            }
        }

        return best;
    }

    // ==================================================
    // HIỂN THỊ THEO TRẠNG THÁI
    // ==================================================

    protected override void OnStateApplied(
        ZimboLootSourceState state)
    {
        bool broken =
            state == ZimboLootSourceState.Broken;

        bool opened =
            state == ZimboLootSourceState.Opened;

        // Vỡ
        if (HasAny(hideWhenBroken))
        {
            SetActive(hideWhenBroken, !broken);
        }
        else
        {
            SetAutoComponentsVisible(!broken);
        }

        SetActive(showWhenBroken, broken);

        // Mở. Khi đã vỡ thì không cần hiển thị nắp mở.
        SetActive(hideWhenOpened, !opened && !broken);
        SetActive(showWhenOpened, opened);

        if (state == ZimboLootSourceState.Untouched)
            healthInitialized = false;
    }

    private static bool HasAny(GameObject[] objects)
    {
        if (objects == null)
            return false;

        foreach (GameObject target in objects)
        {
            if (target)
                return true;
        }

        return false;
    }

    private static void SetActive(
        GameObject[] objects,
        bool active)
    {
        if (objects == null)
            return;

        foreach (GameObject target in objects)
        {
            if (target && target.activeSelf != active)
                target.SetActive(active);
        }
    }

    private void CaptureAutoComponents()
    {
        if (autoComponentsCaptured)
            return;

        autoComponentsCaptured = true;

        GetComponentsInChildren(true, autoRenderers);
        GetComponentsInChildren(true, autoColliders);

        // Không đụng vào đối tượng mảnh vỡ/nắp mở,
        // chúng được điều khiển bằng danh sách riêng.
        RemoveOwnedByLists(autoRenderers);
        RemoveOwnedByLists(autoColliders);

        autoRendererStates.Clear();
        foreach (Renderer target in autoRenderers)
            autoRendererStates.Add(target && target.enabled);

        autoColliderStates.Clear();
        foreach (Collider target in autoColliders)
            autoColliderStates.Add(target && target.enabled);
    }

    private void RemoveOwnedByLists<T>(List<T> components)
        where T : Component
    {
        components.RemoveAll(component =>
            !component ||
            IsUnder(component.transform, showWhenBroken) ||
            IsUnder(component.transform, showWhenOpened) ||
            IsUnder(component.transform, hideWhenOpened));
    }

    private static bool IsUnder(
        Transform target,
        GameObject[] roots)
    {
        if (roots == null)
            return false;

        foreach (GameObject root in roots)
        {
            if (root && target.IsChildOf(root.transform))
                return true;
        }

        return false;
    }

    private void SetAutoComponentsVisible(bool visible)
    {
        CaptureAutoComponents();

        for (int i = 0; i < autoRenderers.Count; i++)
        {
            Renderer target = autoRenderers[i];

            if (target)
                target.enabled = visible && autoRendererStates[i];
        }

        for (int i = 0; i < autoColliders.Count; i++)
        {
            Collider target = autoColliders[i];

            if (target)
                target.enabled = visible && autoColliderStates[i];
        }

        // Đèn gắn trên vật (cột đèn đường) tắt theo khi vật bị phá.
        if (autoLights == null)
            autoLights = GetComponentsInChildren<Light>(true);

        foreach (Light light in autoLights)
        {
            if (light)
                light.enabled = visible;
        }
    }

    private Light[] autoLights;

    private void OnValidate()
    {
        maxHealth = Mathf.Max(0.01f, maxHealth);
        interactionPadding = Mathf.Max(0f, interactionPadding);
        fallbackRingRadius = Mathf.Max(0f, fallbackRingRadius);
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = new Color(1f, 0.75f, 0.1f, 0.9f);
        Gizmos.DrawWireSphere(LaunchPosition, 0.15f);

        if (fallbackRingRadius > 0f)
        {
            Gizmos.color = new Color(1f, 0.75f, 0.1f, 0.35f);

            for (int i = 0; i < 8; i++)
            {
                float angle = i * Mathf.PI * 0.25f;

                Vector3 point =
                    transform.position +
                    new Vector3(
                        Mathf.Cos(angle),
                        0f,
                        Mathf.Sin(angle)
                    ) * fallbackRingRadius;

                Gizmos.DrawWireSphere(point, 0.08f);
            }
        }
    }
}
