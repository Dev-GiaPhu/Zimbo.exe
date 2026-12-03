
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Thiết lập giới hạn số viên đạn trong từng Stack.
///
/// Không tạo Item mới.
/// Không xóa Item.
/// Không thay đổi Item ID.
/// Không tính số lượng hộp hoặc thùng.
///
/// Box và Crate là hai Item riêng biệt.
/// </summary>
public static class ZimboAmmoCapacityTools
{
    private const string IconFolder =
        "Assets/_Project/Art/" +
        "PostApocalypse_AssetPack_v1.1.2/" +
        "UI/Inventory/Objects/";

    private const string DatabasePath =
        "Assets/_Project/Data/Items/" +
        "ZimboItemDatabase.asset";

    private sealed class AmmoPreset
    {
        public readonly string DisplayName;
        public readonly string IconName;
        public readonly ZimboAmmoType AmmoType;
        public readonly int StackLimit;

        public AmmoPreset(
            string displayName,
            string iconName,
            ZimboAmmoType ammoType,
            int stackLimit)
        {
            DisplayName = displayName;
            IconName = iconName;
            AmmoType = ammoType;
            StackLimit = stackLimit;
        }

        public string IconPath =>
            IconFolder + IconName + ".png";
    }

    // ==================================================
    // AMMO PRESETS
    // ==================================================

    private static readonly AmmoPreset[] Presets =
    {
        // RIFLE AMMO

        new AmmoPreset(
            "Rifle Ammo Box",
            "Icon_Bullet-box_Green",
            ZimboAmmoType.Rifle,
            10
        ),

        new AmmoPreset(
            "Rifle Ammo Crate",
            "Icon_Bullet-crate_Green",
            ZimboAmmoType.Rifle,
            25
        ),

        // PISTOL AMMO

        new AmmoPreset(
            "Pistol Ammo Box",
            "Icon_Bullet-box_Blue",
            ZimboAmmoType.Pistol,
            10
        ),

        new AmmoPreset(
            "Pistol Ammo Crate",
            "Icon_Bullet-crate_Blue",
            ZimboAmmoType.Pistol,
            25
        ),

        // SHOTGUN AMMO

        new AmmoPreset(
            "Shotgun Ammo Box",
            "Icon_Bullet-box_Red",
            ZimboAmmoType.Shotgun,
            10
        ),

        new AmmoPreset(
            "Shotgun Ammo Crate",
            "Icon_Bullet-crate_Red",
            ZimboAmmoType.Shotgun,
            25
        )
    };

    // ==================================================
    // EDITOR MENU
    // ==================================================

    [MenuItem(
        "Tools/Zimbo/Inventory/Setup Ammo Stack"
    )]
    private static void SetupAmmoStack()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
        {
            Debug.LogWarning(
                "[Zimbo Ammo] Hãy thoát Play Mode."
            );

            return;
        }

        ZimboItemDatabase database =
            AssetDatabase.LoadAssetAtPath<
                ZimboItemDatabase
            >(DatabasePath);

        if (!database)
        {
            Debug.LogError(
                "[Zimbo Ammo] Không tìm thấy Item Database."
            );

            return;
        }

        List<ZimboItemDefinition> definitions =
            FindDefinitions();

        var targets =
            new Dictionary<
                AmmoPreset,
                ZimboItemDefinition
            >();

        // Kiểm tra đầy đủ sáu Item trước khi sửa.
        foreach (AmmoPreset preset in Presets)
        {
            Sprite icon =
                AssetDatabase.LoadAssetAtPath<Sprite>(
                    preset.IconPath
                );

            if (!icon)
            {
                Debug.LogError(
                    "[Zimbo Ammo] Thiếu Sprite: " +
                    preset.IconPath
                );

                return;
            }

            List<ZimboItemDefinition> matches =
                definitions.Where(item =>
                    item &&
                    item.Icon == icon
                ).ToList();

            // Không tự tạo thêm Item nếu thiếu.
            if (matches.Count == 0)
            {
                Debug.LogError(
                    "[Zimbo Ammo] Thiếu Item: " +
                    preset.DisplayName
                );

                return;
            }

            // Không tự chọn một Item nếu có nhiều bản trùng.
            if (matches.Count > 1)
            {
                Debug.LogError(
                    "[Zimbo Ammo] Item bị trùng: " +
                    preset.DisplayName + "\n" +
                    string.Join(
                        "\n",
                        matches.Select(item =>
                            AssetDatabase.GetAssetPath(item)
                        )
                    )
                );

                return;
            }

            ZimboItemDefinition definition =
                matches[0];

            if (definition.IsWeapon ||
                definition.WeaponData)
            {
                Debug.LogError(
                    "[Zimbo Ammo] Sai dữ liệu Item: " +
                    definition.name,
                    definition
                );

                return;
            }

            if (!database.Items.Contains(definition))
            {
                Debug.LogError(
                    "[Zimbo Ammo] Item chưa được " +
                    "đăng ký trong Database: " +
                    definition.name,
                    definition
                );

                return;
            }

            if (string.IsNullOrWhiteSpace(
                definition.ItemId))
            {
                Debug.LogError(
                    "[Zimbo Ammo] Item ID đang trống: " +
                    definition.name,
                    definition
                );

                return;
            }

            targets.Add(
                preset,
                definition
            );
        }

        if (!database.ValidateDatabase(true))
        {
            Debug.LogError(
                "[Zimbo Ammo] Database không hợp lệ."
            );

            return;
        }

        Undo.IncrementCurrentGroup();

        int undoGroup = Undo.GetCurrentGroup();

        Undo.SetCurrentGroupName(
            "Setup Ammo Stack"
        );

        int updated = 0;
        int unchanged = 0;

        foreach (var pair in targets)
        {
            AmmoPreset preset = pair.Key;

            ZimboItemDefinition definition =
                pair.Value;

            if (UpdateDefinition(
                definition,
                preset))
            {
                updated++;
            }
            else
            {
                unchanged++;
            }

            Debug.Log(
                "[Zimbo Ammo] " +
                definition.DisplayName +
                " | Type: " +
                definition.AmmoType +
                " | Max Stack: " +
                definition.MaxStack +
                " rounds",
                definition
            );
        }

        Undo.CollapseUndoOperations(undoGroup);

        AssetDatabase.SaveAssets();

        bool valid =
            database.ValidateDatabase(true);

        Debug.Log(
            "[Zimbo Ammo Stack]\n" +
            "Ammo Items: " + targets.Count + "/6\n" +
            "Updated: " + updated + "\n" +
            "Unchanged: " + unchanged + "\n" +
            "Created: 0\n" +
            "Removed: 0\n" +
            "Database: " +
            (valid ? "OK" : "FAILED"),
            database
        );

        Selection.activeObject = database;
    }

    // ==================================================
    // UPDATE ITEM DATA
    // ==================================================

    /// <summary>
    /// Cập nhật tên và loại đạn theo Sprite gốc.
    ///
    /// Chỉ gán giới hạn Stack mặc định trong lần
    /// thiết lập đầu tiên.
    ///
    /// Không ghi đè giới hạn Stack người dùng
    /// đã chỉnh trong Inspector.
    /// </summary>
    private static bool UpdateDefinition(
        ZimboItemDefinition definition,
        AmmoPreset preset)
    {
        SerializedObject data =
            new SerializedObject(definition);

        SerializedProperty nameProperty =
            data.FindProperty("displayName");

        SerializedProperty categoryProperty =
            data.FindProperty("category");

        SerializedProperty descriptionProperty =
            data.FindProperty("description");

        SerializedProperty ammoTypeProperty =
            data.FindProperty("ammoType");

        SerializedProperty stackLimitProperty =
            data.FindProperty("ammoStackLimit");

        bool firstSetup =
            ammoTypeProperty.intValue ==
            (int)ZimboAmmoType.None;

        int stackLimit = firstSetup
            ? preset.StackLimit
            : Mathf.Clamp(
                stackLimitProperty.intValue,
                1,
                ZimboItemDefinition.DefaultMaxStack
            );

        bool changed =
            nameProperty.stringValue !=
                preset.DisplayName ||

            categoryProperty.intValue !=
                (int)ZimboItemCategory.Material ||

            ammoTypeProperty.intValue !=
                (int)preset.AmmoType ||

            stackLimitProperty.intValue !=
                stackLimit ||

            !string.IsNullOrEmpty(
                descriptionProperty.stringValue
            );

        if (!changed)
            return false;

        Undo.RecordObject(
            definition,
            "Setup Ammo Stack"
        );

        nameProperty.stringValue =
            preset.DisplayName;

        categoryProperty.intValue =
            (int)ZimboItemCategory.Material;

        ammoTypeProperty.intValue =
            (int)preset.AmmoType;

        stackLimitProperty.intValue =
            stackLimit;

        // Description tự sinh từ MaxStack.
        // Không lưu số viên đạn lặp lại ở đây.
        descriptionProperty.stringValue = "";

        data.ApplyModifiedProperties();

        EditorUtility.SetDirty(definition);

        return true;
    }

    // ==================================================
    // FIND EXISTING DEFINITIONS
    // ==================================================

    /// <summary>
    /// Tìm toàn bộ Item Definition đã tồn tại.
    /// Không phụ thuộc tên file hoặc Item ID.
    /// </summary>
    private static List<ZimboItemDefinition>
        FindDefinitions()
    {
        var result =
            new List<ZimboItemDefinition>();

        string[] guids =
            AssetDatabase.FindAssets(
                "t:ZimboItemDefinition",
                new[] { "Assets" }
            );

        foreach (string guid in guids)
        {
            string path =
                AssetDatabase.GUIDToAssetPath(guid);

            ZimboItemDefinition definition =
                AssetDatabase.LoadAssetAtPath<
                    ZimboItemDefinition
                >(path);

            if (definition &&
                !result.Contains(definition))
            {
                result.Add(definition);
            }
        }

        return result;
    }
}
