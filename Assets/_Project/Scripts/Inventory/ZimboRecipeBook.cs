using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Danh sách công thức chế tạo cơ bản (GDD: Craft trong Inventory,
/// biết sẵn, làm ngay). Đặt trong Resources để tự tải lúc chạy.
/// Chỉnh nguyên liệu/số lượng trong Inspector.
/// </summary>
[CreateAssetMenu(
    fileName = "ZimboRecipeBook",
    menuName = "Zimbo/Crafting/Recipe Book")]
public sealed class ZimboRecipeBook : ScriptableObject
{
    public const string ResourcePath = "ZimboRecipeBook";

    [Serializable]
    public sealed class Ingredient
    {
        [Tooltip("Nguyên liệu.")]
        public ZimboItemDefinition item;

        [Tooltip("Số lượng cần.")]
        [Min(1)]
        public int amount = 1;
    }

    [Serializable]
    public sealed class Recipe
    {
        [Tooltip("Vật phẩm tạo ra.")]
        public ZimboItemDefinition result;

        [Tooltip("Số lượng tạo ra mỗi lần.")]
        [Min(1)]
        public int resultAmount = 1;

        [Tooltip("Bật: chỉ chế được khi đứng gần Bàn chế tạo (Workbench).")]
        public bool requiresStation;

        [Tooltip("Cấp Player cần đạt để mở khóa công thức (1 = có sẵn).")]
        [Min(1)]
        public int unlockLevel = 1;

        [Tooltip("Nguyên liệu tiêu hao.")]
        public List<Ingredient> ingredients = new List<Ingredient>();
    }

    [SerializeField]
    private List<Recipe> recipes = new List<Recipe>();

    public IReadOnlyList<Recipe> Recipes => recipes;

    private static ZimboRecipeBook cached;

    public static ZimboRecipeBook Load()
    {
        if (!cached)
            cached = Resources.Load<ZimboRecipeBook>(ResourcePath);

        return cached;
    }
}

