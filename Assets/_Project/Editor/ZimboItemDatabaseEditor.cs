
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Khởi tạo và mở rộng Item Database.
///
/// Sử dụng WeaponData và Sprite có sẵn trong dự án.
/// Không ghi đè các Definition đã tồn tại.
/// Giữ nguyên Item ID để tương thích World Save.
/// </summary>
public static class ZimboItemDatabaseEditor
{
    private const string WeaponDataFolder =
        "Assets/_Project/Weapon Data";

    private const string IconFolder =
        "Assets/_Project/Art/PostApocalypse_AssetPack_v1.1.2/UI/Inventory/Objects";

    private const string RootFolder =
        "Assets/_Project/Data/Items";

    private const string DefinitionFolder =
        RootFolder + "/Definitions";

    private const string DatabasePath =
        RootFolder + "/ZimboItemDatabase.asset";

    /// <summary>
    /// Dữ liệu dùng để tạo Definition cho vật phẩm
    /// không phụ thuộc WeaponData.
    /// </summary>
    private sealed class ItemTemplate
    {
        public readonly string Id;
        public readonly string Name;
        public readonly string AssetName;
        public readonly string IconName;
        public readonly string Description;
        public readonly ZimboItemCategory Category;

        public ItemTemplate(
            string id,
            string name,
            string assetName,
            string iconName,
            string description,
            ZimboItemCategory category)
        {
            Id = id;
            Name = name;
            AssetName = assetName;
            IconName = iconName;
            Description = description;
            Category = category;
        }
    }

    // Sử dụng đúng tên Sprite có trong Asset Pack.
    // Không thay đổi luật MaxStack của Item Definition.
    private static readonly ItemTemplate[] AdditionalItems =
    {
        new ItemTemplate(
            "consumable.bandage",
            "Bandage",
            "bandage",
            "Icon_Bandage",
            "Băng gạc dùng để hỗ trợ hồi phục.",
            ZimboItemCategory.Consumable
        ),

        new ItemTemplate(
            "consumable.canned_food",
            "Canned Food",
            "canned_food",
            "Icon_Canned-food",
            "Thực phẩm đóng hộp.",
            ZimboItemCategory.Consumable
        ),

        new ItemTemplate(
            "consumable.canned_soup",
            "Canned Soup",
            "canned_soup",
            "Icon_Canned-soup",
            "Súp đóng hộp.",
            ZimboItemCategory.Consumable
        ),

        new ItemTemplate(
            "consumable.first_aid_kit_red",
            "First Aid Kit Red",
            "first_aid_kit_red",
            "Icon_First-Aid-Kit_Red",
            "Bộ dụng cụ sơ cứu màu đỏ.",
            ZimboItemCategory.Consumable
        ),

        new ItemTemplate(
            "consumable.first_aid_kit_white",
            "First Aid Kit White",
            "first_aid_kit_white",
            "Icon_First-Aid-Kit_White",
            "Bộ dụng cụ sơ cứu màu trắng.",
            ZimboItemCategory.Consumable
        ),

        new ItemTemplate(
            "material.rock",
            "Rock",
            "rock",
            "Icon_Rock",
            "Đá, nguyên liệu có thể thu thập.",
            ZimboItemCategory.Material
        ),

        new ItemTemplate(
            "ammo.bullet_box_blue",
            "Bullet Box Blue",
            "bullet_box_blue",
            "Icon_Bullet-box_Blue",
            "Hộp đạn màu xanh dương.",
            ZimboItemCategory.Material
        ),

        new ItemTemplate(
            "ammo.bullet_box_green",
            "Bullet Box Green",
            "bullet_box_green",
            "Icon_Bullet-box_Green",
            "Hộp đạn màu xanh lá.",
            ZimboItemCategory.Material
        ),

        new ItemTemplate(
            "ammo.bullet_box_red",
            "Bullet Box Red",
            "bullet_box_red",
            "Icon_Bullet-box_Red",
            "Hộp đạn màu đỏ.",
            ZimboItemCategory.Material
        ),

        new ItemTemplate(
            "ammo.bullet_crate_blue",
            "Bullet Crate Blue",
            "bullet_crate_blue",
            "Icon_Bullet-crate_Blue",
            "Thùng đạn màu xanh dương.",
            ZimboItemCategory.Material
        ),

        new ItemTemplate(
            "ammo.bullet_crate_green",
            "Bullet Crate Green",
            "bullet_crate_green",
            "Icon_Bullet-crate_Green",
            "Thùng đạn màu xanh lá.",
            ZimboItemCategory.Material
        ),

        new ItemTemplate(
            "ammo.bullet_crate_red",
            "Bullet Crate Red",
            "bullet_crate_red",
            "Icon_Bullet-crate_Red",
            "Thùng đạn màu đỏ.",
            ZimboItemCategory.Material
        )
    };

    [MenuItem(
        "Tools/Zimbo/Inventory/Create Item Database From WeaponData"
    )]
    private static void CreateDatabase()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
        {
            Debug.LogWarning(
                "[Zimbo Item Database] " +
                "Hãy thoát Play Mode trước khi tạo Database."
            );

            return;
        }

        if (!AssetDatabase.IsValidFolder(WeaponDataFolder))
        {
            Debug.LogError(
                "[Zimbo Item Database] Không tìm thấy Weapon Data."
            );

            return;
        }

        EnsureFolder("Assets/_Project/Data");
        EnsureFolder(RootFolder);
        EnsureFolder(DefinitionFolder);

        ZimboItemDatabase database =
            AssetDatabase.LoadAssetAtPath<ZimboItemDatabase>(
                DatabasePath
            );

        if (!database)
        {
            database =
                ScriptableObject.CreateInstance<
                    ZimboItemDatabase>();

            AssetDatabase.CreateAsset(
                database,
                DatabasePath
            );
        }

        // Giữ cả các Definition đã được gán trong
        // Database, kể cả khi nằm ngoài thư mục chuẩn.
        List<ZimboItemDefinition> allDefinitions =
            CollectDefinitions(database);

        Dictionary<string, ZimboItemDefinition> lookup =
            new Dictionary<string, ZimboItemDefinition>(
                StringComparer.Ordinal
            );

        // Phát hiện ID trùng trước khi tạo thêm asset.
        foreach (ZimboItemDefinition definition
                 in allDefinitions)
        {
            if (string.IsNullOrWhiteSpace(
                definition.ItemId))
            {
                Debug.LogError(
                    "[Zimbo Item Database] Definition " +
                    "có Item ID trống.",
                    definition
                );

                return;
            }

            if (lookup.TryGetValue(
                definition.ItemId,
                out ZimboItemDefinition existing) &&
                existing != definition)
            {
                Debug.LogError(
                    "[Zimbo Item Database] Trùng ID: " +
                    definition.ItemId,
                    definition
                );

                return;
            }

            lookup[definition.ItemId] =
                definition;
        }

        int createdWeapons = 0;
        int createdItems = 0;
        int missingIcons = 0;

        string[] weaponGuids =
            AssetDatabase.FindAssets(
                "t:WeaponData",
                new[] { WeaponDataFolder }
            );

        foreach (string guid in weaponGuids)
        {
            string weaponPath =
                AssetDatabase.GUIDToAssetPath(guid);

            WeaponData weapon =
                AssetDatabase.LoadAssetAtPath<WeaponData>(
                    weaponPath
                );

            if (!weapon)
                continue;

            string sourceName =
                Path.GetFileNameWithoutExtension(
                    weaponPath
                );

            string slug =
                BuildSlug(
                    sourceName.Replace("WD_", "")
                );

            string itemId =
                "weapon." + slug;

            // Không tạo lại Definition vũ khí cũ.
            if (lookup.ContainsKey(itemId))
                continue;

            ZimboItemCategory category =
                weapon.weaponType == WeaponType.Melee
                    ? ZimboItemCategory.MeleeWeapon
                    : ZimboItemCategory.Firearm;

            Sprite icon =
                FindIcon(GetIconName(weapon));

            if (!icon)
            {
                missingIcons++;

                Debug.LogWarning(
                    "[Zimbo Item Database] Thiếu Icon: " +
                    weapon.weaponName,
                    weapon
                );

                continue;
            }

            ZimboItemDefinition definition =
                CreateDefinition(
                    itemId,
                    weapon.weaponName,
                    slug,
                    icon,
                    "",
                    category,
                    weapon
                );

            if (!definition)
                continue;

            allDefinitions.Add(definition);
            lookup.Add(itemId, definition);

            createdWeapons++;
        }

        // Bổ sung các vật phẩm không phải vũ khí.
        foreach (ItemTemplate template
                 in AdditionalItems)
        {
            if (lookup.ContainsKey(template.Id))
                continue;

            Sprite icon =
                FindIcon(template.IconName);

            if (!icon)
            {
                missingIcons++;

                Debug.LogWarning(
                    "[Zimbo Item Database] Thiếu Icon: " +
                    template.IconName
                );

                continue;
            }

            ZimboItemDefinition definition =
                CreateDefinition(
                    template.Id,
                    template.Name,
                    template.AssetName,
                    icon,
                    template.Description,
                    template.Category,
                    null
                );

            if (!definition)
                continue;

            allDefinitions.Add(definition);

            lookup.Add(
                template.Id,
                definition
            );

            createdItems++;
        }

        allDefinitions = allDefinitions
            .OrderBy(
                item => item.ItemId,
                StringComparer.Ordinal
            )
            .ToList();

        SerializedObject databaseSerialized =
            new SerializedObject(database);

        SerializedProperty list =
            databaseSerialized.FindProperty("items");

        list.ClearArray();

        for (int i = 0;
             i < allDefinitions.Count;
             i++)
        {
            list.InsertArrayElementAtIndex(i);

            list.GetArrayElementAtIndex(i)
                .objectReferenceValue =
                    allDefinitions[i];
        }

        databaseSerialized
            .ApplyModifiedPropertiesWithoutUndo();

        EditorUtility.SetDirty(database);

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();

        bool valid =
            database.ValidateDatabase(true);

        Selection.activeObject = database;

        EditorGUIUtility.PingObject(database);

        Debug.Log(
            "[Zimbo Item Database] Hoàn tất.\n" +
            "Vũ khí mới: " + createdWeapons + "\n" +
            "Vật phẩm khác mới: " + createdItems + "\n" +
            "Tổng Definition: " +
            allDefinitions.Count + "\n" +
            "Icon thiếu: " + missingIcons + "\n" +
            "Database hợp lệ: " + valid + "\n" +
            "Đường dẫn: " + DatabasePath,
            database
        );
    }

    /// <summary>
    /// Thu thập các Definition hiện có mà không
    /// tạo bản ghi trùng khi cùng một asset đã
    /// được gán trong Database.
    /// </summary>
    private static List<ZimboItemDefinition>
        CollectDefinitions(
            ZimboItemDatabase database)
    {
        HashSet<ZimboItemDefinition> result =
            new HashSet<ZimboItemDefinition>();

        if (database && database.Items != null)
        {
            foreach (ZimboItemDefinition item
                     in database.Items)
            {
                if (item)
                    result.Add(item);
            }
        }

        string[] guids =
            AssetDatabase.FindAssets(
                "t:ZimboItemDefinition",
                new[] { DefinitionFolder }
            );

        foreach (string guid in guids)
        {
            ZimboItemDefinition item =
                AssetDatabase.LoadAssetAtPath<
                    ZimboItemDefinition>(
                        AssetDatabase.GUIDToAssetPath(
                            guid
                        )
                    );

            if (item)
                result.Add(item);
        }

        return result.ToList();
    }

    /// <summary>
    /// Tạo Definition mới, không thay thế asset
    /// đang tồn tại cùng đường dẫn.
    /// </summary>
    private static ZimboItemDefinition CreateDefinition(
        string itemId,
        string displayName,
        string assetName,
        Sprite icon,
        string description,
        ZimboItemCategory category,
        WeaponData weapon)
    {
        string path =
            DefinitionFolder +
            "/ITM_" + assetName + ".asset";

        if (AssetDatabase.LoadMainAssetAtPath(path))
        {
            Debug.LogError(
                "[Zimbo Item Database] Asset đã tồn tại: " +
                path +
                ". Không ghi đè dữ liệu cũ."
            );

            return null;
        }

        ZimboItemDefinition definition =
            ScriptableObject.CreateInstance<
                ZimboItemDefinition>();

        SerializedObject serialized =
            new SerializedObject(definition);

        serialized.FindProperty("itemId")
            .stringValue = itemId;

        serialized.FindProperty("displayName")
            .stringValue = displayName;

        serialized.FindProperty("category")
            .enumValueIndex = (int)category;

        serialized.FindProperty("icon")
            .objectReferenceValue = icon;

        serialized.FindProperty("description")
            .stringValue = description;

        serialized.FindProperty("weaponData")
            .objectReferenceValue = weapon;

        serialized.ApplyModifiedPropertiesWithoutUndo();

        if (!definition.ValidateDefinition(
            out string error))
        {
            Debug.LogError(
                "[Zimbo Item Database] " +
                itemId + ": " + error
            );

            UnityEngine.Object.DestroyImmediate(
                definition
            );

            return null;
        }

        AssetDatabase.CreateAsset(
            definition,
            path
        );

        return definition;
    }

    private static string GetIconName(
        WeaponData weapon)
    {
        switch (weapon.weaponType)
        {
            case WeaponType.Pistol:
                return "Icon_Pistol";

            case WeaponType.Shotgun:
                return "Icon_Shotgun";

            case WeaponType.Melee:
                return "Icon_Bat";

            default:
                return "Icon_Gun";
        }
    }

    private static Sprite FindIcon(
        string iconName)
    {
        // Ưu tiên đường dẫn chính xác của Sprite.
        Sprite direct =
            AssetDatabase.LoadAssetAtPath<Sprite>(
                IconFolder +
                "/" + iconName + ".png"
            );

        if (direct)
            return direct;

        string[] guids =
            AssetDatabase.FindAssets(
                iconName + " t:Sprite",
                new[] { IconFolder }
            );

        foreach (string guid in guids)
        {
            string path =
                AssetDatabase.GUIDToAssetPath(guid);

            foreach (UnityEngine.Object asset
                     in AssetDatabase.LoadAllAssetsAtPath(
                         path))
            {
                if (asset is Sprite sprite &&
                    sprite.name == iconName)
                {
                    return sprite;
                }
            }
        }

        return null;
    }

    private static string BuildSlug(
        string value)
    {
        char[] characters =
            value.ToLowerInvariant()
                .Where(char.IsLetterOrDigit)
                .ToArray();

        return new string(characters);
    }

    private static void EnsureFolder(
        string path)
    {
        if (AssetDatabase.IsValidFolder(path))
            return;

        string parent =
            Path.GetDirectoryName(path)
                ?.Replace("\\", "/");

        string folderName =
            Path.GetFileName(path);

        if (string.IsNullOrEmpty(parent))
            return;

        if (!AssetDatabase.IsValidFolder(parent))
            EnsureFolder(parent);

        if (!AssetDatabase.IsValidFolder(path))
        {
            AssetDatabase.CreateFolder(
                parent,
                folderName
            );
        }
    }
}
