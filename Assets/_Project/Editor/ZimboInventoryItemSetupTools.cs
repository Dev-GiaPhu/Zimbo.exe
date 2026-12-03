
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Chuẩn hóa sáu Item đạn từ Asset Pack.
/// Box và Crate là hai Item độc lập.
///
/// Chỉ xử lý Item trùng sử dụng cùng Sprite.
/// Giữ nguyên ID và Reference của Item được giữ lại.
/// </summary>
public static class ZimboInventoryItemSetupTools
{
    private const string IconFolder =
        "Assets/_Project/Art/" +
        "PostApocalypse_AssetPack_v1.1.2/" +
        "UI/Inventory/Objects/";

    private const string DefinitionFolder =
        "Assets/_Project/Data/Items/Definitions/";

    private const string DatabasePath =
        "Assets/_Project/Data/Items/" +
        "ZimboItemDatabase.asset";

    private sealed class AmmoPreset
    {
        public readonly string Id;
        public readonly string Name;
        public readonly string IconName;
        public readonly string Description;

        public AmmoPreset(
            string id,
            string name,
            string iconName,
            string description)
        {
            Id = id;
            Name = name;
            IconName = iconName;
            Description = description;
        }

        public string IconPath =>
            IconFolder + IconName + ".png";

        public string AssetPath =>
            DefinitionFolder +
            "ITM_" +
            Id.Replace(".", "_") +
            ".asset";
    }

    // ==================================================
    // SIX AMMO ITEMS
    // ==================================================

    private static readonly AmmoPreset[] Presets =
    {
        new AmmoPreset(
            "ammo.rifle_box",
            "Rifle Ammo Box",
            "Icon_Bullet-box_Green",
            "Small supply of rifle ammunition."
        ),

        new AmmoPreset(
            "ammo.rifle_crate",
            "Rifle Ammo Crate",
            "Icon_Bullet-crate_Green",
            "Large supply of rifle ammunition."
        ),

        new AmmoPreset(
            "ammo.pistol_box",
            "Pistol Ammo Box",
            "Icon_Bullet-box_Blue",
            "Small supply of pistol ammunition."
        ),

        new AmmoPreset(
            "ammo.pistol_crate",
            "Pistol Ammo Crate",
            "Icon_Bullet-crate_Blue",
            "Large supply of pistol ammunition."
        ),

        new AmmoPreset(
            "ammo.shotgun_box",
            "Shotgun Ammo Box",
            "Icon_Bullet-box_Red",
            "Small supply of shotgun ammunition."
        ),

        new AmmoPreset(
            "ammo.shotgun_crate",
            "Shotgun Ammo Crate",
            "Icon_Bullet-crate_Red",
            "Large supply of shotgun ammunition."
        )
    };

    // ==================================================
    // EDITOR MENU
    // ==================================================

    [MenuItem(
        "Tools/Zimbo/Inventory/Normalize Ammo Items"
    )]
    private static void NormalizeAmmoItems()
    {
        if (!CanRun())
            return;

        ZimboItemDatabase database =
            AssetDatabase.LoadAssetAtPath<
                ZimboItemDatabase
            >(DatabasePath);

        if (!database)
        {
            Debug.LogError(
                "[Zimbo Ammo] Không tìm thấy Database."
            );

            return;
        }

        List<ZimboItemDefinition> definitions =
            FindDefinitions();

        // Kiểm tra toàn bộ Sprite trước khi sửa Data.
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
        }

        if (!EditorUtility.DisplayDialog(
            "Normalize Ammo Items",
            "Giữ đủ 6 Item đạn độc lập.\n\n" +
            "Box và Crate không bị gộp với nhau.\n" +
            "Chỉ dọn Item trùng cùng Sprite và " +
            "không còn được Asset khác tham chiếu.\n\n" +
            "Không tiếp tục nếu ID của các Item trùng " +
            "đang được sử dụng trong Save Game.",
            "Normalize",
            "Cancel"))
        {
            return;
        }

        int created = 0;
        int reused = 0;
        int removed = 0;
        int conflicts = 0;

        foreach (AmmoPreset preset in Presets)
        {
            try
            {
                NormalizeItem(
                    database,
                    definitions,
                    preset,
                    ref created,
                    ref reused,
                    ref removed,
                    ref conflicts
                );
            }
            catch (Exception exception)
            {
                conflicts++;

                Debug.LogException(exception);
            }
        }

        EditorUtility.SetDirty(database);

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();

        bool valid =
            database.ValidateDatabase(true);

        int ammoCount = database.Items.Count(item =>
            item &&
            Presets.Any(preset =>
                AssetDatabase.GetAssetPath(item.Icon)
                == preset.IconPath
            )
        );

        Debug.Log(
            "[Zimbo Ammo]\n" +
            "Created: " + created + "\n" +
            "Reused: " + reused + "\n" +
            "Removed Duplicates: " + removed + "\n" +
            "Conflicts: " + conflicts + "\n" +
            "Ammo Items: " + ammoCount + "/6\n" +
            "Total Items: " +
            database.Items.Count + "\n" +
            "Database: " +
            (valid ? "OK" : "FAILED"),
            database
        );

        Selection.activeObject = database;
    }

    // ==================================================
    // NORMALIZE EACH ITEM
    // ==================================================

    private static void NormalizeItem(
        ZimboItemDatabase database,
        List<ZimboItemDefinition> definitions,
        AmmoPreset preset,
        ref int created,
        ref int reused,
        ref int removed,
        ref int conflicts)
    {
        Sprite icon =
            AssetDatabase.LoadAssetAtPath<Sprite>(
                preset.IconPath
            );

        // QUAN TRỌNG:
        // Chỉ nhận diện bằng đúng Sprite.
        //
        // Rifle Box không được nhận diện
        // là Rifle Crate dù cùng màu xanh lá.
        List<ZimboItemDefinition> matches =
            definitions.Where(item =>
                item &&
                item.Icon == icon
            ).ToList();

        ZimboItemDefinition primary;

        if (matches.Count == 0)
        {
            // Không tạo Item mới nếu ID đã được
            // một Item khác sử dụng.
            bool idExists = definitions.Any(item =>
                item && item.ItemId == preset.Id
            );

            if (idExists)
            {
                conflicts++;

                Debug.LogWarning(
                    "[Zimbo Ammo] ID conflict: " +
                    preset.Id
                );

                return;
            }

            primary = CreateDefinition(
                preset,
                icon
            );

            definitions.Add(primary);

            created++;
        }
        else
        {
            // Không sửa nhầm một Item vũ khí.
            if (matches.Any(item =>
                item.IsWeapon || item.WeaponData))
            {
                conflicts++;

                Debug.LogWarning(
                    "[Zimbo Ammo] Sai dữ liệu: " +
                    preset.Name
                );

                return;
            }

            // Ưu tiên giữ Item đang được Scene,
            // Prefab hoặc Asset khác sử dụng.
            List<ZimboItemDefinition> referenced =
                matches.Where(HasExternalReference)
                    .ToList();

            if (referenced.Count > 1)
            {
                conflicts++;

                Debug.LogWarning(
                    "[Zimbo Ammo] Nhiều Item trùng " +
                    "đang được sử dụng: " +
                    preset.Name
                );

                return;
            }

            primary = referenced.Count == 1
                ? referenced[0]
                : matches
                    .OrderByDescending(item =>
                        database.Items.Contains(item)
                    )
                    .ThenByDescending(item =>
                        item.ItemId == preset.Id
                    )
                    .ThenBy(item =>
                        AssetDatabase.GetAssetPath(item)
                    )
                    .First();

            reused++;
        }

        // Ngăn xung đột ID với các nhóm Item khác.
        bool externalIdConflict =
            definitions.Any(item =>
                item &&
                item != primary &&
                !matches.Contains(item) &&
                item.ItemId == primary.ItemId
            );

        if (externalIdConflict ||
            string.IsNullOrWhiteSpace(primary.ItemId))
        {
            conflicts++;

            Debug.LogWarning(
                "[Zimbo Ammo] Item ID không hợp lệ: " +
                primary.name
            );

            return;
        }

        // Cập nhật tên và mô tả tiếng Anh.
        UpdateDefinition(
            primary,
            preset,
            icon
        );

        List<ZimboItemDefinition> duplicates =
            matches.Where(item =>
                item != primary
            ).ToList();

        foreach (ZimboItemDefinition duplicate
                 in duplicates)
        {
            if (HasExternalReference(duplicate))
            {
                conflicts++;

                Debug.LogWarning(
                    "[Zimbo Ammo] Item còn được sử dụng: " +
                    duplicate.name
                );

                continue;
            }

            string path =
                AssetDatabase.GetAssetPath(duplicate);

            bool wasRegistered =
                database.Items.Contains(duplicate);

            RemoveFromDatabase(
                database,
                duplicate
            );

            AssetDatabase.SaveAssets();

            // Chuyển bản trùng vào thùng rác.
            // Không xóa Sprite gốc của Asset Pack.
            if (AssetDatabase.MoveAssetToTrash(path))
            {
                definitions.Remove(duplicate);

                removed++;

                Debug.Log(
                    "[Zimbo Ammo] Removed Duplicate: " +
                    path
                );
            }
            else
            {
                // Khôi phục Reference nếu xóa thất bại.
                if (wasRegistered)
                {
                    RegisterItem(
                        database,
                        duplicate
                    );
                }

                conflicts++;
            }
        }

        // Bảo đảm Database chỉ có một Reference
        // đến Item chính được giữ lại.
        RemoveFromDatabase(
            database,
            primary
        );

        RegisterItem(
            database,
            primary
        );

        Debug.Log(
            "[Zimbo Ammo] Ready: " +
            primary.DisplayName +
            " | ID: " + primary.ItemId,
            primary
        );
    }

    // ==================================================
    // ITEM DATA
    // ==================================================

    private static ZimboItemDefinition CreateDefinition(
        AmmoPreset preset,
        Sprite icon)
    {
        if (AssetDatabase.LoadMainAssetAtPath(
            preset.AssetPath))
        {
            throw new InvalidOperationException(
                "Asset đã tồn tại: " +
                preset.AssetPath
            );
        }

        ZimboItemDefinition item =
            ScriptableObject.CreateInstance<
                ZimboItemDefinition
            >();

        SerializedObject data =
            new SerializedObject(item);

        data.FindProperty("itemId").stringValue =
            preset.Id;

        data.ApplyModifiedPropertiesWithoutUndo();

        UpdateDefinition(
            item,
            preset,
            icon
        );

        AssetDatabase.CreateAsset(
            item,
            preset.AssetPath
        );

        return item;
    }

    /// <summary>
    /// Chỉ chuẩn hóa thông tin hiển thị.
    /// Item ID cũ được giữ nguyên.
    /// </summary>
    private static void UpdateDefinition(
        ZimboItemDefinition item,
        AmmoPreset preset,
        Sprite icon)
    {
        Undo.RecordObject(
            item,
            "Normalize Ammo Definition"
        );

        SerializedObject data =
            new SerializedObject(item);

        data.FindProperty("displayName").stringValue =
            preset.Name;

        data.FindProperty("description").stringValue =
            preset.Description;

        data.FindProperty("category").intValue =
            (int)ZimboItemCategory.Material;

        data.FindProperty("icon").objectReferenceValue =
            icon;

        data.ApplyModifiedProperties();

        EditorUtility.SetDirty(item);
    }

    // ==================================================
    // FIND DEFINITIONS
    // ==================================================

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

            ZimboItemDefinition item =
                AssetDatabase.LoadAssetAtPath<
                    ZimboItemDefinition
                >(path);

            if (item && !result.Contains(item))
            {
                result.Add(item);
            }
        }

        return result;
    }

    // ==================================================
    // CHECK REFERENCES
    // ==================================================

    /// <summary>
    /// Không xóa Item đang được Scene, Prefab
    /// hoặc Asset khác tham chiếu.
    /// </summary>
    private static bool HasExternalReference(
        ZimboItemDefinition item)
    {
        string itemPath =
            AssetDatabase.GetAssetPath(item);

        string[] paths =
            AssetDatabase.GetAllAssetPaths()
                .Where(path =>
                    path.StartsWith(
                        "Assets/",
                        StringComparison.Ordinal
                    ) &&
                    path != DatabasePath &&
                    path != itemPath &&
                    !AssetDatabase.IsValidFolder(path)
                )
                .ToArray();

        return AssetDatabase.GetDependencies(
            paths,
            false
        ).Contains(itemPath);
    }

    // ==================================================
    // DATABASE
    // ==================================================

    private static void RegisterItem(
        ZimboItemDatabase database,
        ZimboItemDefinition item)
    {
        if (database.Items.Contains(item))
            return;

        SerializedObject data =
            new SerializedObject(database);

        SerializedProperty items =
            data.FindProperty("items");

        int index = items.arraySize;

        items.arraySize++;

        items.GetArrayElementAtIndex(index)
            .objectReferenceValue = item;

        data.ApplyModifiedPropertiesWithoutUndo();

        EditorUtility.SetDirty(database);
    }

    private static void RemoveFromDatabase(
        ZimboItemDatabase database,
        ZimboItemDefinition item)
    {
        SerializedObject data =
            new SerializedObject(database);

        SerializedProperty items =
            data.FindProperty("items");

        for (int i = items.arraySize - 1; i >= 0; i--)
        {
            SerializedProperty element =
                items.GetArrayElementAtIndex(i);

            if (element.objectReferenceValue != item)
                continue;

            element.objectReferenceValue = null;

            items.DeleteArrayElementAtIndex(i);
        }

        data.ApplyModifiedPropertiesWithoutUndo();

        EditorUtility.SetDirty(database);
    }

    // ==================================================
    // EDITOR VALIDATION
    // ==================================================

    private static bool CanRun()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
        {
            Debug.LogWarning(
                "[Zimbo Ammo] Hãy thoát Play Mode."
            );

            return false;
        }

        if (PrefabStageUtility.GetCurrentPrefabStage() != null)
        {
            Debug.LogWarning(
                "[Zimbo Ammo] Hãy thoát Prefab Mode."
            );

            return false;
        }

        for (int i = 0; i < SceneManager.sceneCount; i++)
        {
            if (SceneManager.GetSceneAt(i).isDirty)
            {
                Debug.LogWarning(
                    "[Zimbo Ammo] Hãy lưu Scene trước."
                );

                return false;
            }
        }

        return true;
    }
}
