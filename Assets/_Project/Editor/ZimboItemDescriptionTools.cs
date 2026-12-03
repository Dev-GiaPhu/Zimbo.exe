
using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Đồng bộ mô tả tiếng Anh cho các Item hiện có.
/// Nhận diện Item thông qua Sprite gốc của Asset Pack.
///
/// Không tạo Item mới.
/// Không thay đổi ID, Display Name, Category hoặc Icon.
/// Không thay đổi WeaponData.
/// </summary>
public static class ZimboItemDescriptionTools
{
    private const string IconFolder =
        "Assets/_Project/Art/" +
        "PostApocalypse_AssetPack_v1.1.2/" +
        "UI/Inventory/Objects/";

    // Mô tả tương ứng với từng Sprite trong Asset Pack.
    // Vũ khí để trống vì Tooltip tự lấy thông số
    // trực tiếp từ WeaponData.
    private static readonly Dictionary<string, string>
        Descriptions = new Dictionary<string, string>(
            StringComparer.Ordinal
        )
    {
        // WEAPONS

        { "Icon_Gun", "" },
        { "Icon_Pistol", "" },
        { "Icon_Shotgun", "" },
        { "Icon_Bat", "" },

        // MEDICAL

        {
            "Icon_Bandage",
            "Basic medical dressing."
        },
        {
            "Icon_First-Aid-Kit_Red",
            "Emergency medical supplies."
        },
        {
            "Icon_First-Aid-Kit_White",
            "Emergency medical supplies."
        },

        // FOOD

        {
            "Icon_Canned-food",
            "Preserved canned food."
        },
        {
            "Icon_Canned-soup",
            "Ready-to-eat canned soup."
        },

        // AMMO BOXES

        {
            "Icon_Bullet-box_Blue",
            "Small ammunition container."
        },
        {
            "Icon_Bullet-box_Green",
            "Small ammunition container."
        },
        {
            "Icon_Bullet-box_Red",
            "Small ammunition container."
        },

        // AMMO CRATES

        {
            "Icon_Bullet-crate_Blue",
            "Large ammunition container."
        },
        {
            "Icon_Bullet-crate_Green",
            "Large ammunition container."
        },
        {
            "Icon_Bullet-crate_Red",
            "Large ammunition container."
        },

        // MATERIALS

        {
            "Icon_Rock",
            "Basic stone material."
        },

        // BUILDING ITEMS

        {
            "Icon_Wooden-wall",
            "Basic wooden barrier."
        },
        {
            "Icon_Wooden-wall_Gate",
            "Wooden access gate."
        },
        {
            "Icon_Reinforced-wooden-wall",
            "Reinforced wooden barrier."
        },
        {
            "Icon_Reinforced-wooden-wall_Gate",
            "Reinforced wooden access gate."
        }
    };

    [MenuItem(
        "Tools/Zimbo/Inventory/Update Item Descriptions"
    )]
    private static void UpdateDescriptions()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
        {
            Debug.LogWarning(
                "[Zimbo Items] Hãy thoát Play Mode."
            );

            return;
        }

        // Tìm toàn bộ Item Definition hiện có.
        // Không phụ thuộc tên file hoặc Item ID.
        string[] guids = AssetDatabase.FindAssets(
            "t:ZimboItemDefinition",
            new[] { "Assets/_Project" }
        );

        int updated = 0;
        int unchanged = 0;
        int skipped = 0;

        Undo.IncrementCurrentGroup();

        int undoGroup = Undo.GetCurrentGroup();

        Undo.SetCurrentGroupName(
            "Update Item Descriptions"
        );

        foreach (string guid in guids)
        {
            string path =
                AssetDatabase.GUIDToAssetPath(guid);

            ZimboItemDefinition definition =
                AssetDatabase.LoadAssetAtPath<
                    ZimboItemDefinition
                >(path);

            if (!definition || !definition.Icon)
            {
                skipped++;
                continue;
            }

            // Xác định chính xác Sprite gốc.
            string iconPath =
                AssetDatabase.GetAssetPath(
                    definition.Icon
                );

            // Chỉ xử lý Sprite thuộc thư mục
            // Inventory Objects của Asset Pack.
            if (!iconPath.StartsWith(
                IconFolder,
                StringComparison.Ordinal))
            {
                skipped++;
                continue;
            }

            string iconName =
                System.IO.Path.GetFileNameWithoutExtension(
                    iconPath
                );

            if (!Descriptions.TryGetValue(
                iconName,
                out string description))
            {
                skipped++;
                continue;
            }

            // Không ghi lại Asset nếu mô tả đã đúng.
            if (definition.Description == description)
            {
                unchanged++;
                continue;
            }

            Undo.RecordObject(
                definition,
                "Update Item Description"
            );

            SerializedObject data =
                new SerializedObject(definition);

            SerializedProperty property =
                data.FindProperty("description");

            if (property == null)
            {
                skipped++;
                continue;
            }

            // Chỉ thay đổi duy nhất Description.
            property.stringValue = description;

            data.ApplyModifiedProperties();

            EditorUtility.SetDirty(definition);

            updated++;

            Debug.Log(
                "[Zimbo Items] Updated: " +
                definition.DisplayName +
                " | Description: " +
                (
                    string.IsNullOrEmpty(description)
                        ? "(Weapon Stats)"
                        : description
                ),
                definition
            );
        }

        Undo.CollapseUndoOperations(undoGroup);

        AssetDatabase.SaveAssets();

        Debug.Log(
            "[Zimbo Item Descriptions]\n" +
            "Updated: " + updated + "\n" +
            "Unchanged: " + unchanged + "\n" +
            "Skipped: " + skipped + "\n" +
            "Created: 0"
        );
    }
}
