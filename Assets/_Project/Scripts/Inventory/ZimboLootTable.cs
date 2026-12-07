using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Bảng Loot dùng chung cho vật chứa (thùng, hộp, Container)
/// và điểm Loot đặt trên bề mặt đồ vật (bàn, kệ, mặt thùng).
///
/// Chỉ Server gọi Roll. Kết quả được quyết định bằng bộ sinh
/// số ngẫu nhiên do Server cung cấp, Client không tự tính Loot.
///
/// Mọi con số cân bằng (trọng số, số lượng, tỉ lệ rỗng)
/// đều chỉnh trong Inspector, không có giá trị cứng trong code.
/// </summary>
[CreateAssetMenu(
    fileName = "ZimboLootTable",
    menuName = "Zimbo/Loot/Loot Table"
)]
public sealed class ZimboLootTable : ScriptableObject
{
    [Serializable]
    public sealed class Entry
    {
        [Tooltip(
            "Vật phẩm có thể rơi ra.\n" +
            "Phải nằm trong Item Database mà World Item Prefab " +
            "đang dùng, nếu không Server sẽ bỏ qua dòng này."
        )]
        public ZimboItemDefinition item;

        [Tooltip(
            "Trọng số được chọn trong mỗi lượt rút.\n" +
            "Ví dụ hai dòng có trọng số 3 và 1: dòng đầu có " +
            "khả năng được chọn 75%, dòng sau 25%.\n" +
            "Đặt 0 để tạm tắt dòng này mà không cần xóa."
        )]
        [Min(0)]
        public int weight = 1;

        [Tooltip(
            "Số lượng nhỏ nhất của vật phẩm khi dòng này " +
            "được chọn.\n" +
            "Với đạn, đây là số viên đạn."
        )]
        [Min(1)]
        public int minAmount = 1;

        [Tooltip(
            "Số lượng lớn nhất của vật phẩm khi dòng này " +
            "được chọn (bao gồm cả giá trị này).\n" +
            "Nếu vượt Max Stack của vật phẩm, Server tự chia " +
            "thành nhiều Stack, không cắt mất số lượng.\n" +
            "Nếu nhỏ hơn Min Amount, Server dùng Min Amount."
        )]
        [Min(1)]
        public int maxAmount = 1;
    }

    [Header("1. Số lượt rút")]

    [Tooltip(
        "Tỉ lệ phần trăm vật chứa hoặc điểm Loot hoàn toàn rỗng.\n" +
        "0: luôn có Loot (nếu bảng có dòng hợp lệ).\n" +
        "100: luôn rỗng.\n" +
        "Được kiểm tra trước khi rút các lượt bên dưới."
    )]
    [Range(0f, 100f)]
    [SerializeField]
    private float emptyChance = 0f;

    [Tooltip(
        "Số lượt rút nhỏ nhất.\n" +
        "Mỗi lượt chọn một dòng theo trọng số và một số lượng " +
        "ngẫu nhiên trong khoảng Min–Max của dòng đó."
    )]
    [Min(0)]
    [SerializeField]
    private int minRolls = 1;

    [Tooltip(
        "Số lượt rút lớn nhất (bao gồm cả giá trị này).\n" +
        "Nếu nhỏ hơn Min Rolls, Server dùng Min Rolls."
    )]
    [Min(0)]
    [SerializeField]
    private int maxRolls = 2;

    [Tooltip(
        "Cho phép cùng một dòng được chọn nhiều lần " +
        "trong một lần mở/phá.\n" +
        "Tắt để mỗi vật phẩm chỉ xuất hiện tối đa một lần; " +
        "khi hết dòng hợp lệ, các lượt còn lại bị bỏ qua."
    )]
    [SerializeField]
    private bool allowDuplicateEntries = true;

    [Header("2. Danh sách vật phẩm")]

    [Tooltip(
        "Các vật phẩm có thể rơi ra cùng trọng số và số lượng.\n" +
        "Dòng thiếu Item, trọng số 0 hoặc Item không hợp lệ " +
        "sẽ bị bỏ qua khi rút."
    )]
    [SerializeField]
    private List<Entry> entries = new List<Entry>();

    public IReadOnlyList<Entry> Entries => entries;

    public float EmptyChance => emptyChance;

    /// <summary>
    /// Rút Loot vào danh sách kết quả.
    ///
    /// Cùng Item ID được cộng dồn rồi chia theo Max Stack,
    /// để World Item không bao giờ vượt sức chứa một ô.
    /// Kết quả rỗng là hợp lệ (vật chứa rỗng).
    /// </summary>
    public void Roll(
        System.Random random,
        List<ZimboItemStack> results)
    {
        if (results == null)
            return;

        results.Clear();

        if (random == null ||
            entries == null ||
            entries.Count == 0)
        {
            return;
        }

        // Rút trên [0, 100). emptyChance = 100 luôn rỗng.
        if (random.NextDouble() * 100.0 < emptyChance)
            return;

        List<Entry> candidates = new List<Entry>();

        foreach (Entry entry in entries)
        {
            if (IsUsable(entry))
                candidates.Add(entry);
        }

        if (candidates.Count == 0)
            return;

        int low = Mathf.Max(0, minRolls);
        int high = Mathf.Max(low, maxRolls);

        // Next(min, max) không bao gồm max, nên cộng 1.
        int rolls = random.Next(low, high + 1);

        // Thứ tự xuất hiện được giữ ổn định để kết quả
        // với cùng seed luôn giống nhau.
        List<string> order = new List<string>();

        Dictionary<string, int> totals =
            new Dictionary<string, int>(
                StringComparer.Ordinal
            );

        Dictionary<string, ZimboItemDefinition> definitions =
            new Dictionary<string, ZimboItemDefinition>(
                StringComparer.Ordinal
            );

        for (int i = 0; i < rolls; i++)
        {
            if (candidates.Count == 0)
                break;

            int index = PickWeighted(random, candidates);

            if (index < 0)
                break;

            Entry picked = candidates[index];

            int min = Mathf.Max(1, picked.minAmount);
            int max = Mathf.Max(min, picked.maxAmount);
            int amount = random.Next(min, max + 1);

            string id = picked.item.ItemId;

            if (!totals.ContainsKey(id))
            {
                totals.Add(id, 0);
                definitions.Add(id, picked.item);
                order.Add(id);
            }

            // Chặn tràn số khi Inspector nhập giá trị rất lớn.
            long sum = (long)totals[id] + amount;
            totals[id] = (int)Math.Min(sum, int.MaxValue);

            if (!allowDuplicateEntries)
                candidates.RemoveAt(index);
        }

        foreach (string id in order)
        {
            int remaining = totals[id];
            int maxStack = Mathf.Max(1, definitions[id].MaxStack);

            while (remaining > 0)
            {
                int amount = Mathf.Min(remaining, maxStack);
                results.Add(new ZimboItemStack(id, amount));
                remaining -= amount;
            }
        }
    }

    private static bool IsUsable(Entry entry)
    {
        return entry != null &&
               entry.item &&
               entry.weight > 0 &&
               !string.IsNullOrWhiteSpace(entry.item.ItemId);
    }

    private static int PickWeighted(
        System.Random random,
        List<Entry> candidates)
    {
        long total = 0;

        foreach (Entry entry in candidates)
            total += entry.weight;

        if (total <= 0)
            return -1;

        double roll = random.NextDouble() * total;
        long cumulative = 0;

        for (int i = 0; i < candidates.Count; i++)
        {
            cumulative += candidates[i].weight;

            if (roll < cumulative)
                return i;
        }

        return candidates.Count - 1;
    }

    private void OnValidate()
    {
        emptyChance = Mathf.Clamp(emptyChance, 0f, 100f);
        minRolls = Mathf.Max(0, minRolls);
        maxRolls = Mathf.Max(minRolls, maxRolls);

        if (entries == null)
            return;

        foreach (Entry entry in entries)
        {
            if (entry == null)
                continue;

            entry.weight = Mathf.Max(0, entry.weight);
            entry.minAmount = Mathf.Max(1, entry.minAmount);
            entry.maxAmount = Mathf.Max(entry.minAmount, entry.maxAmount);
        }
    }
}
