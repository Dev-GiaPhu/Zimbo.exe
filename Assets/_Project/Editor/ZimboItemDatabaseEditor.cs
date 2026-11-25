using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Công cụ khởi tạo Item Database từ WeaponData hiện có.
/// Không thay đổi WeaponData, Prefab hoặc hệ thống Combat.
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

    [MenuItem(
        "Tools/Zimbo/Inventory/Create Item Database From WeaponData"
    )]
    private static void CreateDatabase()
    {
        if (!AssetDatabase.IsValidFolder(WeaponDataFolder))
        {
            Debug.LogError(
                "[Zimbo Item Database] Không tìm thấy thư mục Weapon Data."
            );
            return;
        }

        EnsureFolder("Assets/_Project/Data");
        EnsureFolder(RootFolder);
        EnsureFolder(DefinitionFolder);

        string[] weaponGuids =
            AssetDatabase.FindAssets(
                "t:WeaponData",
                new[] { WeaponDataFolder }
            );

        if (weaponGuids.Length == 0)
        {
            Debug.LogError(
                "[Zimbo Item Database] Không tìm thấy WeaponData."
            );
            return;
        }

        int created = 0;
        int missingIcons = 0;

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
                Path.GetFileNameWithoutExtension(weaponPath);

            string slug =
                BuildSlug(sourceName.Replace("WD_", ""));

            string itemId = "weapon." + slug;

            string definitionPath =
                DefinitionFolder +
                "/ITM_" + slug + ".asset";

            ZimboItemDefinition definition =
                AssetDatabase.LoadAssetAtPath<ZimboItemDefinition>(
                    definitionPath
                );

            // Không ghi đè Definition đã tồn tại.
            if (!definition)
            {
                definition =
                    ScriptableObject.CreateInstance<ZimboItemDefinition>();

                ZimboItemCategory category =
                    weapon.weaponType == WeaponType.Melee
                        ? ZimboItemCategory.MeleeWeapon
                        : ZimboItemCategory.Firearm;

                string iconName = GetIconName(weapon);

                Sprite icon = FindIcon(iconName);

                if (!icon)
                {
                    missingIcons++;

                    Debug.LogWarning(
                        "[Zimbo Item Database] Không tìm thấy Icon: " +
                        iconName + " cho " + weapon.weaponName
                    );
                }

                SerializedObject serialized =
                    new SerializedObject(definition);

                serialized.FindProperty("itemId").stringValue =
                    itemId;

                serialized.FindProperty("displayName").stringValue =
                    weapon.weaponName;

                serialized.FindProperty("category").enumValueIndex =
                    (int)category;

                serialized.FindProperty("icon").objectReferenceValue =
                    icon;

                serialized.FindProperty("weaponData").objectReferenceValue =
                    weapon;

                serialized.ApplyModifiedPropertiesWithoutUndo();

                AssetDatabase.CreateAsset(
                    definition,
                    definitionPath
                );

                created++;
            }
        }

        ZimboItemDatabase database =
            AssetDatabase.LoadAssetAtPath<ZimboItemDatabase>(
                DatabasePath
            );

        if (!database)
        {
            database =
                ScriptableObject.CreateInstance<ZimboItemDatabase>();

            AssetDatabase.CreateAsset(
                database,
                DatabasePath
            );
        }

        // Thu thập cả Definition vũ khí lẫn các Item
        // khác được bổ sung thủ công trong tương lai.
        string[] definitionGuids =
            AssetDatabase.FindAssets(
                "t:ZimboItemDefinition",
                new[] { DefinitionFolder }
            );

        List<ZimboItemDefinition> allDefinitions =
            new List<ZimboItemDefinition>();

        foreach (string definitionGuid in definitionGuids)
        {
            string path =
                AssetDatabase.GUIDToAssetPath(definitionGuid);

            ZimboItemDefinition definition =
                AssetDatabase.LoadAssetAtPath<ZimboItemDefinition>(
                    path
                );

            if (definition)
                allDefinitions.Add(definition);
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

        for (int i = 0; i < allDefinitions.Count; i++)
        {
            list.InsertArrayElementAtIndex(i);

            list.GetArrayElementAtIndex(i)
                .objectReferenceValue = allDefinitions[i];
        }

        databaseSerialized.ApplyModifiedPropertiesWithoutUndo();

        EditorUtility.SetDirty(database);

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();

        bool valid = database.ValidateDatabase(true);

        Selection.activeObject = database;
        EditorGUIUtility.PingObject(database);

        Debug.Log(
            "[Zimbo Item Database] Hoàn tất.\\n" +
            "Definition mới: " + created + "\\n" +
            "Tổng Definition: " + allDefinitions.Count + "\\n" +
            "Icon thiếu: " + missingIcons + "\\n" +
            "Database hợp lệ: " + valid + "\\n" +
            "Đường dẫn: " + DatabasePath
        );
    }

    private static string GetIconName(WeaponData weapon)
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

    private static Sprite FindIcon(string iconName)
    {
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
                     in AssetDatabase.LoadAllAssetsAtPath(path))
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

    private static string BuildSlug(string value)
    {
        char[] characters =
            value.ToLowerInvariant()
                .Where(char.IsLetterOrDigit)
                .ToArray();

        return new string(characters);
    }

    private static void EnsureFolder(string path)
    {
        if (AssetDatabase.IsValidFolder(path))
            return;

        string parent =
            Path.GetDirectoryName(path)?.Replace("\\", "/");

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