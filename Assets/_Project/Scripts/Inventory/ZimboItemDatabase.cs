using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Database tập trung chứa toàn bộ định nghĩa Item.
/// Các hệ thống Inventory, Loot, Pickup và Crafting
/// sẽ tra cứu Item thông qua ID thay vì tạo dữ liệu riêng.
/// </summary>
[CreateAssetMenu(
    fileName = "ZimboItemDatabase",
    menuName = "Zimbo/Inventory/Item Database"
)]
public sealed class ZimboItemDatabase : ScriptableObject
{
    [Header("1. Danh sách vật phẩm")]

    [Tooltip(
        "Toàn bộ Item Definition được phép sử dụng trong game.\\n" +
        "Mỗi vật phẩm phải có ID duy nhất.\\n" +
        "Không thêm hai Definition có cùng Item ID."
    )]
    [SerializeField]
    private List<ZimboItemDefinition> items =
        new List<ZimboItemDefinition>();

    private readonly Dictionary<string, ZimboItemDefinition> lookup =
        new Dictionary<string, ZimboItemDefinition>(
            StringComparer.Ordinal
        );

    private bool lookupBuilt;

    public IReadOnlyList<ZimboItemDefinition> Items => items;

    public bool IsValid { get; private set; }

    private void OnEnable()
    {
        RebuildLookup(false);
    }

    private void OnValidate()
    {
        RebuildLookup(false);
    }

    /// <summary>
    /// Tìm Definition bằng ID ổn định.
    /// Không phụ thuộc tên hiển thị hoặc thứ tự trong List.
    /// </summary>
    public bool TryGetItem(
        string itemId,
        out ZimboItemDefinition definition)
    {
        if (!lookupBuilt)
            RebuildLookup(false);

        definition = null;

        if (string.IsNullOrWhiteSpace(itemId))
            return false;

        return lookup.TryGetValue(
            itemId,
            out definition
        );
    }

    /// <summary>
    /// Kiểm tra toàn bộ Database.
    /// Phát hiện Definition null, ID trống,
    /// ID trùng và dữ liệu vũ khí không hợp lệ.
    /// </summary>
    public bool ValidateDatabase(bool logErrors = true)
    {
        return RebuildLookup(logErrors);
    }

    private bool RebuildLookup(bool logErrors)
    {
        lookup.Clear();
        lookupBuilt = true;

        bool valid = true;

        if (items == null)
        {
            IsValid = false;
            return false;
        }

        foreach (ZimboItemDefinition item in items)
        {
            if (!item)
            {
                valid = false;

                if (logErrors)
                {
                    Debug.LogError(
                        "[Zimbo Item Database] " +
                        "Có Definition bị trống.",
                        this
                    );
                }

                continue;
            }

            if (!item.ValidateDefinition(out string error))
            {
                valid = false;

                if (logErrors)
                {
                    Debug.LogError(
                        "[Zimbo Item Database] " +
                        item.name + ": " + error,
                        item
                    );
                }

                continue;
            }

            if (lookup.ContainsKey(item.ItemId))
            {
                valid = false;

                if (logErrors)
                {
                    Debug.LogError(
                        "[Zimbo Item Database] " +
                        "Trùng Item ID: " + item.ItemId,
                        item
                    );
                }

                continue;
            }

            lookup.Add(item.ItemId, item);
        }

        IsValid = valid;
        return valid;
    }
}