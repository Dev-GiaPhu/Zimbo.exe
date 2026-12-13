using System.Collections.Generic;
using Unity.Netcode;
using UnityEngine;

/// <summary>
/// Sự kiện thế giới "Thả hàng tiếp tế": định kỳ Server thả một gói
/// đồ quân dụng hiếm (đạn, MRE, thuốc, adrenaline...) cách một người
/// chơi ngẫu nhiên 14–22 m và báo trên khung chat kèm hướng.
/// - Chỉ Server quyết định và sinh World Item (đã đồng bộ, đã lưu).
/// - Vật phẩm văng ra từ điểm rơi bằng hiệu ứng thả có sẵn.
/// Tự khởi tạo, không cần đặt vào Scene.
/// </summary>
public sealed class ZimboSupplyDropEvent : MonoBehaviour
{
    private const float FirstDelay = 360f;
    private const float MinInterval = 720f;
    private const float MaxInterval = 1020f;

    private static readonly (string id, int min, int max, int weight)[] Pool =
    {
        ("ammo.box_blue", 8, 14, 10),
        ("ammo.box_green", 8, 14, 10),
        ("ammo.box_red", 4, 8, 8),
        ("consumable.mre_ration", 1, 2, 8),
        ("consumable.energy_drink", 1, 2, 7),
        ("consumable.first_aid_kit_red", 1, 1, 5),
        ("material.gunpowder", 3, 6, 6),
        ("consumable.adrenaline", 1, 1, 2),
    };

    private readonly List<ZimboOnlinePlayerRegistry.PlayerEntry> players =
        new List<ZimboOnlinePlayerRegistry.PlayerEntry>();

    private float nextDropAt = -1f;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Bootstrap()
    {
        if (FindFirstObjectByType<ZimboSupplyDropEvent>())
            return;

        GameObject host = new GameObject("Zimbo Supply Drop Event (Auto)");
        DontDestroyOnLoad(host);
        host.AddComponent<ZimboSupplyDropEvent>();
    }

    private void Update()
    {
        NetworkManager network = NetworkManager.Singleton;

        if (!network || !network.IsListening || !network.IsServer || network.ShutdownInProgress)
        {
            nextDropAt = -1f;
            return;
        }

        if (nextDropAt < 0f)
        {
            nextDropAt = Time.unscaledTime + FirstDelay;
            return;
        }

        if (Time.unscaledTime < nextDropAt)
            return;

        nextDropAt = Time.unscaledTime + Random.Range(MinInterval, MaxInterval);
        TryDrop();
    }

    /// <summary>Admin: thả hàng tiếp tế ngay lập tức (Server).</summary>
    public static bool AdminDropNow()
    {
        NetworkManager network = NetworkManager.Singleton;
        ZimboSupplyDropEvent drop = FindFirstObjectByType<ZimboSupplyDropEvent>();

        if (!drop || !network || !network.IsServer)
            return false;

        drop.TryDrop();
        return true;
    }

    private void TryDrop()
    {
        ZimboOnlineWorldItemStore store = ZimboOnlineWorldItemStore.Instance;
        ZimboWorldItem prefab = store ? store.WorldItemPrefab : null;

        if (!prefab)
            return;

        ZimboOnlinePlayerRegistry.CopyServerPlayersTo(players);
        players.RemoveAll(p => !p.IsValid || !p.Transform || (p.OnlineHealth && p.OnlineHealth.IsDead));

        if (players.Count == 0)
            return;

        ZimboOnlinePlayerRegistry.PlayerEntry target = players[Random.Range(0, players.Count)];
        Vector3 origin = target.Transform.position;

        if (!TryFindDropPoint(origin, out Vector3 point))
            return;

        int stacks = Random.Range(3, 6);
        int spawned = 0;

        for (int i = 0; i < stacks; i++)
        {
            var entry = PickEntry();
            int amount = Random.Range(entry.min, entry.max + 1);

            Vector3 offset = new Vector3(Random.Range(-0.6f, 0.6f), 0f, Random.Range(-0.6f, 0.6f));

            if (ZimboWorldItem.SpawnServer(prefab, entry.id, amount, point + offset, true))
                spawned++;
        }

        if (spawned == 0)
            return;

        string who = target.NetworkObject ? ZimboOnlineChat.NameOf(target.NetworkObject.OwnerClientId) : "a survivor";
        Vector3 delta = point - origin;
        int meters = Mathf.RoundToInt(new Vector2(delta.x, delta.z).magnitude);

        ZimboOnlineChat.PostEventServer(
            "Supply drop landed ~" + meters + "m " + Compass(delta) + " of " + who + "!");
    }

    private static (string id, int min, int max, int weight) PickEntry()
    {
        int total = 0;

        foreach (var entry in Pool)
            total += entry.weight;

        int roll = Random.Range(0, total);

        foreach (var entry in Pool)
        {
            if (roll < entry.weight)
                return entry;

            roll -= entry.weight;
        }

        return Pool[0];
    }

    private static bool TryFindDropPoint(Vector3 origin, out Vector3 point)
    {
        for (int attempt = 0; attempt < 16; attempt++)
        {
            float angle = Random.Range(0f, Mathf.PI * 2f);
            float distance = Random.Range(14f, 22f);
            Vector3 probe = origin + new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle)) * distance;

            if (!Physics.Raycast(probe + Vector3.up * 30f, Vector3.down, out RaycastHit hit, 60f,
                    Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
            {
                continue;
            }

            // Chỉ rơi xuống mặt gần phẳng, gần độ cao người chơi (không lên mái nhà).
            if (hit.normal.y < 0.8f || Mathf.Abs(hit.point.y - origin.y) > 1.5f)
                continue;

            point = hit.point;
            return true;
        }

        point = default;
        return false;
    }

    private static string Compass(Vector3 delta)
    {
        string[] names = { "north", "north-east", "east", "south-east", "south", "south-west", "west", "north-west" };
        float angle = Mathf.Atan2(delta.x, delta.z) * Mathf.Rad2Deg;

        if (angle < 0f)
            angle += 360f;

        return names[Mathf.RoundToInt(angle / 45f) % 8];
    }
}
