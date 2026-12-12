using System.Collections.Generic;
using Unity.Netcode;
using UnityEngine;

/// <summary>
/// Chọn MỘT mục tiêu tương tác cho phím [E] (nhặt đồ, mở thùng,
/// bàn chế tạo, cổng, máy bán hàng) theo cùng một luật chấm điểm:
/// - Khoảng cách tới mép vật (so với tầm dùng của vật đó).
/// - Hướng nhìn / ngắm của nhân vật (ưu tiên vật đang nhìn vào).
/// - Con trỏ chuột trỏ gần vật thì ưu tiên mạnh.
/// - Bị tường che khuất thì bị trừ điểm nặng (chỉ chọn khi không còn gì khác).
/// Prompt và phím bấm dùng chung kết quả nên luôn khớp nhau.
/// Chỉ chạy phía Client; Server vẫn kiểm tra lại mọi yêu cầu.
/// </summary>
public static class ZimboInteractionTargeting
{
    public enum Kind
    {
        None,
        Item,
        Container,
        Station,
        Gate,
        Vending,
        Turret,
        Bed,
        Trap
    }

    public struct Target
    {
        public Kind kind;
        public Object obj;
        public Vector3 point;
        public int gateId;

        public bool IsValid => kind != Kind.None &&
                               (kind == Kind.Gate || kind == Kind.Turret ||
                                kind == Kind.Bed || kind == Kind.Trap || obj);
    }

    // Trọng số chấm điểm (điểm càng thấp càng được chọn).
    private const float FacingWeight = 0.55f;
    private const float CursorWeight = 0.7f;
    private const float CursorRadius = 1.4f;
    private const float BlockedPenalty = 2.5f;
    private const float EyeHeight = 1.0f;
    private const float TargetHeight = 0.5f;

    private static readonly List<int> gateBuffer = new List<int>();
    private static readonly RaycastHit[] hits = new RaycastHit[12];

    private static int cachedFrame = -1;
    private static ZimboOnlineItemPickup cachedOwner;
    private static Target cached;

    /// <summary>Mục tiêu tốt nhất của người chơi này trong frame hiện tại (có cache theo frame).</summary>
    public static Target Resolve(ZimboOnlineItemPickup pickup)
    {
        if (cachedFrame == Time.frameCount && ReferenceEquals(cachedOwner, pickup))
            return cached;

        cachedFrame = Time.frameCount;
        cachedOwner = pickup;
        cached = Compute(pickup);
        return cached;
    }

    private static Target Compute(ZimboOnlineItemPickup pickup)
    {
        Target best = default;

        if (!pickup)
            return best;

        Transform player = pickup.transform;
        Vector3 origin = player.position;
        float bestScore = float.MaxValue;

        ZimboPlayerMovement movement = pickup.GetComponent<ZimboPlayerMovement>();
        Vector3 facing = movement ? movement.AimDirectionWorldXZ : player.forward;
        facing.y = 0f;
        facing = facing.sqrMagnitude > 0.0001f ? facing.normalized : Vector3.forward;

        bool hasCursor = movement && movement.AimPointWorld != Vector3.zero;
        Vector3 cursor = hasCursor ? movement.AimPointWorld : origin;

        // ---- Vật phẩm rơi ----
        float pickupRadius = Mathf.Max(0.1f, pickup.PickupRadius);
        IReadOnlyList<ZimboWorldItem> items = pickup.NearbyItems;

        for (int i = 0; i < items.Count; i++)
        {
            ZimboWorldItem item = items[i];

            if (!item || !item.IsAvailable)
                continue;

            Vector3 point = item.transform.position;
            Consider(ref best, ref bestScore, Kind.Item, item, point, -1, pickupRadius,
                origin, facing, hasCursor, cursor, player, item.transform);
        }

        // ---- Thùng loot ----
        foreach (ZimboLootSourceBase source in ZimboLootSourceBase.ActiveSources)
        {
            if (!(source is ZimboLootContainer container) ||
                !container ||
                !container.isActiveAndEnabled ||
                !container.CanBeOpened ||
                !container.HasSourceKey ||
                container.AppliedState != ZimboLootSourceState.Untouched)
            {
                continue;
            }

            float range = pickupRadius + container.InteractionPadding;
            Vector3 point = container.ClosestPointXZ(origin);

            Consider(ref best, ref bestScore, Kind.Container, container, point, -1, range,
                origin, facing, hasCursor, cursor, player, container.transform);
        }

        // ---- Bàn chế tạo ----
        foreach (ZimboCraftingStation station in ZimboCraftingStation.Active)
        {
            if (!station || station.name == "BuildGhost")
                continue;

            Consider(ref best, ref bestScore, Kind.Station, station, station.transform.position, -1,
                station.UseRadius, origin, facing, hasCursor, cursor, player, station.transform);
        }

        // ---- Cổng ----
        ZimboOnlineStructureStore structures = ZimboOnlineStructureStore.Instance;

        if (structures)
        {
            structures.CollectGatesNear(origin, gateBuffer);

            foreach (int gate in gateBuffer)
            {
                GameObject instance = structures.StructureInstance(gate);

                // Cổng chỉ vào danh sách khi đã đứng trong vùng mở; tầm = 2m cho chấm điểm.
                Consider(ref best, ref bestScore, Kind.Gate, structures, structures.StructurePosition(gate), gate,
                    2f, origin, facing, hasCursor, cursor, player, instance ? instance.transform : null, true);
            }
        }

        // ---- Súng tự động (nạp đạn) ----
        if (structures)
        {
            structures.CollectTurretsNear(origin, 2.6f, gateBuffer);

            foreach (int turret in gateBuffer)
            {
                GameObject instance = structures.StructureInstance(turret);

                Consider(ref best, ref bestScore, Kind.Turret, structures, structures.StructurePosition(turret), turret,
                    2.2f, origin, facing, hasCursor, cursor, player, instance ? instance.transform : null);
            }

            structures.CollectSprungTrapsNear(origin, 2.4f, gateBuffer);

            foreach (int trap in gateBuffer)
            {
                GameObject instance = structures.StructureInstance(trap);

                Consider(ref best, ref bestScore, Kind.Trap, structures, structures.StructurePosition(trap), trap,
                    2.2f, origin, facing, hasCursor, cursor, player, instance ? instance.transform : null);
            }

            structures.CollectBedsNear(origin, 2.8f, gateBuffer);

            foreach (int bed in gateBuffer)
            {
                GameObject instance = structures.StructureInstance(bed);

                Consider(ref best, ref bestScore, Kind.Bed, structures, structures.StructurePosition(bed), bed,
                    2.8f, origin, facing, hasCursor, cursor, player, instance ? instance.transform : null);
            }
        }

        // ---- Máy bán hàng ----
        foreach (ZimboVendingMachine machine in ZimboVendingMachine.Active)
        {
            if (!machine)
                continue;

            Consider(ref best, ref bestScore, Kind.Vending, machine, machine.transform.position, -1,
                ZimboVendingMachine.UseRadius, origin, facing, hasCursor, cursor, player, machine.transform);
        }

        return best;
    }

    private static void Consider(
        ref Target best,
        ref float bestScore,
        Kind kind,
        Object obj,
        Vector3 point,
        int gateId,
        float range,
        Vector3 origin,
        Vector3 facing,
        bool hasCursor,
        Vector3 cursor,
        Transform player,
        Transform targetRoot,
        bool alreadyInRange = false)
    {
        Vector3 delta = point - origin;
        delta.y = 0f;
        float distance = delta.magnitude;

        if (!alreadyInRange && distance > range)
            return;

        float score = Mathf.Clamp01(distance / Mathf.Max(0.1f, range));

        // Hướng nhìn: vật sát chân coi như đang nhìn vào.
        float look = distance < 0.35f ? 1f : Vector3.Dot(facing, delta / distance);
        score -= FacingWeight * look;

        if (hasCursor)
        {
            Vector3 c = cursor - point;
            c.y = 0f;
            float cd = c.magnitude;

            if (cd < CursorRadius)
                score -= CursorWeight * (1f - cd / CursorRadius);
        }

        if (score >= bestScore)
            return;

        if (distance > 0.6f && IsBlocked(origin, point, player, targetRoot))
            score += BlockedPenalty;

        if (score >= bestScore)
            return;

        bestScore = score;
        best = new Target { kind = kind, obj = obj, point = point, gateId = gateId };
    }

    /// <summary>
    /// Có vật cản tĩnh (tường, nhà, công trình) giữa người chơi và mục tiêu không.
    /// Bỏ qua Collider của chính mục tiêu, của người chơi, Trigger và vật có NetworkObject
    /// (Zimbo, người chơi khác, vật phẩm rơi) để không chặn oan.
    /// </summary>
    private static bool IsBlocked(Vector3 origin, Vector3 point, Transform player, Transform targetRoot)
    {
        Vector3 from = origin + Vector3.up * EyeHeight;
        Vector3 to = new Vector3(point.x, origin.y + TargetHeight, point.z);
        Vector3 dir = to - from;
        float length = dir.magnitude;

        if (length < 0.01f)
            return false;

        int count = Physics.RaycastNonAlloc(from, dir / length, hits, length,
            Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);

        for (int i = 0; i < count; i++)
        {
            Collider hit = hits[i].collider;

            if (!hit)
                continue;

            Transform t = hit.transform;

            if (t.IsChildOf(player) ||
                (targetRoot && t.IsChildOf(targetRoot)))
            {
                continue;
            }

            // Vật động có mạng (Zimbo, người chơi, đồ rơi) không chặn;
            // công trình người chơi xây (nằm dưới Structure Store) thì có chặn.
            NetworkObject networkObject = hit.GetComponentInParent<NetworkObject>();

            if (networkObject && !networkObject.GetComponent<ZimboOnlineStructureStore>())
                continue;

            return true;
        }

        return false;
    }
}
