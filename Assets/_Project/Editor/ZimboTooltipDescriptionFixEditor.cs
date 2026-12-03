
using System;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Tách Description của Item thường khỏi bốn Text
/// thông số vũ khí trong Inventory Tooltip.
/// </summary>
public static class ZimboTooltipDescriptionFixEditor
{
    private const string PrefabPath =
        "Assets/_Project/Resources/UI/" +
        "ZimboInventoryUI.prefab";

    private const string BackupFolder =
        "Assets/_Project/UIBackups";

    [MenuItem(
        "Tools/Zimbo/Inventory/Fix Tooltip Description"
    )]
    private static void FixTooltipDescription()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
        {
            Debug.LogWarning(
                "[Zimbo Tooltip] Hãy thoát Play Mode."
            );

            return;
        }

        if (PrefabStageUtility.GetCurrentPrefabStage() != null)
        {
            Debug.LogWarning(
                "[Zimbo Tooltip] Hãy lưu và thoát Prefab Mode."
            );

            return;
        }

        if (!AssetDatabase.LoadAssetAtPath<GameObject>(
            PrefabPath))
        {
            Debug.LogError(
                "[Zimbo Tooltip] Không tìm thấy Prefab."
            );

            return;
        }

        GameObject root = null;

        try
        {
            root = PrefabUtility.LoadPrefabContents(
                PrefabPath
            );

            ZimboOnlineInventoryUI inventoryUI =
                root.GetComponentInChildren<
                    ZimboOnlineInventoryUI
                >(true);

            if (!inventoryUI)
            {
                throw new InvalidOperationException(
                    "Không tìm thấy Inventory UI."
                );
            }

            SerializedObject inventoryData =
                new SerializedObject(inventoryUI);

            RectTransform tooltipPanel =
                inventoryData
                    .FindProperty("tooltipPanel")
                    .objectReferenceValue
                    as RectTransform;

            if (!tooltipPanel)
            {
                throw new InvalidOperationException(
                    "Không tìm thấy ItemTooltip."
                );
            }

            ZimboItemTooltipStats stats =
                tooltipPanel.GetComponent<
                    ZimboItemTooltipStats
                >();

            if (!stats)
            {
                throw new InvalidOperationException(
                    "Hãy chạy Setup Tooltip Stats trước."
                );
            }

            SerializedObject statsData =
                new SerializedObject(stats);

            TMP_Text ammoText =
                statsData
                    .FindProperty("ammoTypeText")
                    .objectReferenceValue
                    as TMP_Text;

            if (!ammoText)
            {
                throw new InvalidOperationException(
                    "Thiếu reference AmmoType."
                );
            }

            RectTransform weaponRow =
                ammoText.transform.parent
                    as RectTransform;

            if (!weaponRow ||
                weaponRow == tooltipPanel ||
                weaponRow.name != "DescriptionRow")
            {
                throw new InvalidOperationException(
                    "DescriptionRow không hợp lệ."
                );
            }

            CreateBackup();

            // Tìm Description riêng nếu Tool
            // đã được chạy trước đó.
            Transform existingDescription =
                weaponRow.parent.Find("Description");

            TMP_Text description;

            if (existingDescription)
            {
                description =
                    existingDescription.GetComponent<
                        TMP_Text
                    >();

                if (!description)
                {
                    throw new InvalidOperationException(
                        "Description thiếu TMP_Text."
                    );
                }
            }
            else
            {
                description = CreateDescription(
                    ammoText,
                    weaponRow
                );
            }

            // Gán hai vùng hiển thị độc lập.
            statsData
                .FindProperty("descriptionText")
                .objectReferenceValue = description;

            statsData
                .FindProperty("descriptionRow")
                .objectReferenceValue = weaponRow;

            statsData.ApplyModifiedPropertiesWithoutUndo();

            // Reference mô tả cũ của Inventory UI
            // phải trỏ về Description mới,
            // không tiếp tục trỏ về AmmoType.
            inventoryData
                .FindProperty("tooltipDescription")
                .objectReferenceValue = description;

            inventoryData
                .ApplyModifiedPropertiesWithoutUndo();

            EditorUtility.SetDirty(stats);
            EditorUtility.SetDirty(inventoryUI);

            PrefabUtility.SaveAsPrefabAsset(
                root,
                PrefabPath,
                out bool saved
            );

            if (!saved)
            {
                throw new InvalidOperationException(
                    "Không thể lưu Inventory Prefab."
                );
            }

            Debug.Log(
                "[Zimbo Tooltip] Description Fix OK. " +
                "Item thường và vũ khí đã có " +
                "vùng mô tả riêng."
            );
        }
        catch (Exception exception)
        {
            Debug.LogException(exception);
        }
        finally
        {
            if (root)
            {
                PrefabUtility.UnloadPrefabContents(root);
            }

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
        }
    }

    /// <summary>
    /// Tạo Text mô tả riêng bằng cách kế thừa
    /// Font, Material và màu chữ của AmmoType.
    /// </summary>
    private static TMP_Text CreateDescription(
        TMP_Text source,
        RectTransform weaponRow)
    {
        GameObject clone =
            UnityEngine.Object.Instantiate(
                source.gameObject,
                weaponRow.parent,
                false
            );

        clone.name = "Description";

        clone.transform.SetSiblingIndex(
            weaponRow.GetSiblingIndex()
        );

        TMP_Text text =
            clone.GetComponent<TMP_Text>();

        RectTransform rect =
            text.rectTransform;

        // Description dùng cùng vùng không gian
        // với DescriptionRow nhưng nằm bên ngoài Row.
        rect.anchorMin = weaponRow.anchorMin;
        rect.anchorMax = weaponRow.anchorMax;
        rect.pivot = weaponRow.pivot;
        rect.sizeDelta = weaponRow.sizeDelta;

        rect.anchoredPosition3D =
            weaponRow.anchoredPosition3D;

        rect.localRotation =
            weaponRow.localRotation;

        rect.localScale =
            weaponRow.localScale;

        // Description không còn nằm trong
        // HorizontalLayoutGroup của vũ khí.
        LayoutElement element =
            clone.GetComponent<LayoutElement>();

        if (element)
        {
            UnityEngine.Object.DestroyImmediate(
                element
            );
        }

        text.text =
            "Item Description";

        text.alignment =
            TextAlignmentOptions.TopLeft;

        text.textWrappingMode =
            TextWrappingModes.Normal;

        text.enableAutoSizing = true;
        text.fontSize = 18f;
        text.fontSizeMin = 12f;
        text.fontSizeMax = 18f;

        text.overflowMode =
            TextOverflowModes.Ellipsis;

        text.raycastTarget = false;

        // Hai phần mô tả sẽ được bật/tắt
        // tự động khi Render Item.
        clone.SetActive(false);

        return text;
    }

    /// <summary>
    /// Sao lưu Prefab trước khi thay đổi.
    /// </summary>
    private static void CreateBackup()
    {
        if (!AssetDatabase.IsValidFolder(
            BackupFolder))
        {
            AssetDatabase.CreateFolder(
                "Assets/_Project",
                "UIBackups"
            );
        }

        string backupPath =
            AssetDatabase.GenerateUniqueAssetPath(
                BackupFolder +
                "/ZimboInventoryUI_" +
                "BeforeDescriptionFix.prefab"
            );

        if (!AssetDatabase.CopyAsset(
            PrefabPath,
            backupPath))
        {
            throw new InvalidOperationException(
                "Không thể sao lưu Inventory Prefab."
            );
        }
    }
}
