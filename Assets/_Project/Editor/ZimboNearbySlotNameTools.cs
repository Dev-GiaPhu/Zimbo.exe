using System;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>
/// Bổ sung tên vật phẩm vào Nearby Slot hiện tại.
/// Sử dụng Font và Material từ Inventory Title.
/// Không tạo lại Nearby Panel.
/// </summary>
public static class ZimboNearbySlotNameTools
{
    private const string PrefabPath =
        "Assets/_Project/Resources/UI/ZimboInventoryUI.prefab";

    private const string BackupFolder =
        "Assets/_Project/UIBackups";

    [MenuItem("Tools/Zimbo/Inventory/Add Nearby Item Name")]
    private static void AddNearbyItemName()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
            return;

        if (PrefabStageUtility.GetCurrentPrefabStage() != null)
        {
            EditorUtility.DisplayDialog(
                "Zimbo Nearby",
                "Hãy lưu và thoát Prefab Mode trước.",
                "OK"
            );

            return;
        }

        GameObject asset =
            AssetDatabase.LoadAssetAtPath<GameObject>(
                PrefabPath
            );

        if (!asset)
        {
            Debug.LogError(
                "[Zimbo Nearby] Không tìm thấy Inventory Prefab."
            );

            return;
        }

        if (!AssetDatabase.IsValidFolder(BackupFolder))
        {
            AssetDatabase.CreateFolder(
                "Assets/_Project",
                "UIBackups"
            );
        }

        string backupPath =
            AssetDatabase.GenerateUniqueAssetPath(
                BackupFolder +
                "/ZimboInventoryUI_BeforeNearbyName.prefab"
            );

        // Sao lưu trước khi thay đổi giao diện.
        if (!AssetDatabase.CopyAsset(
            PrefabPath,
            backupPath))
        {
            Debug.LogError(
                "[Zimbo Nearby] Không thể sao lưu Prefab."
            );

            return;
        }

        GameObject root = null;

        bool saved = false;

        try
        {
            root = PrefabUtility.LoadPrefabContents(
                PrefabPath
            );

            ConfigureNearbyName(root);

            PrefabUtility.SaveAsPrefabAsset(
                root,
                PrefabPath,
                out saved
            );

            if (!saved)
            {
                throw new InvalidOperationException(
                    "Không thể lưu Prefab."
                );
            }
        }
        catch (Exception exception)
        {
            Debug.LogException(exception);

            Debug.LogError(
                "[Zimbo Nearby] Bổ sung tên thất bại.\n" +
                "Backup: " + backupPath
            );
        }
        finally
        {
            if (root)
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        if (!saved)
            return;

        AssetDatabase.SaveAssets();

        GameObject result =
            AssetDatabase.LoadAssetAtPath<GameObject>(
                PrefabPath
            );

        Selection.activeObject = result;

        Debug.Log(
            "[Zimbo Nearby] Đã bổ sung tên vật phẩm.\n" +
            "Backup: " + backupPath,
            result
        );

        AssetDatabase.OpenAsset(result);
    }

    private static void ConfigureNearbyName(
        GameObject root)
    {
        ZimboNearbySlotView slot =
            root.GetComponentInChildren<
                ZimboNearbySlotView
            >(true);

        if (!slot)
        {
            throw new InvalidOperationException(
                "Chưa có NearbySlotTemplate. " +
                "Hãy tạo Nearby Panel trước."
            );
        }

        SerializedObject data =
            new SerializedObject(slot);

        SerializedProperty nameProperty =
            data.FindProperty("itemNameText");

        SerializedProperty quantityProperty =
            data.FindProperty("quantityText");

        if (nameProperty == null ||
            quantityProperty == null)
        {
            throw new InvalidOperationException(
                "Hãy cập nhật ZimboNearbySlotView."
            );
        }

        TMP_Text quantity =
            quantityProperty.objectReferenceValue
                as TMP_Text;

        if (!quantity)
        {
            throw new InvalidOperationException(
                "Slot thiếu Quantity Text."
            );
        }

        Transform existing =
            slot.transform.Find("ItemName");

        TextMeshProUGUI itemName = null;

        if (existing)
        {
            itemName =
                existing.GetComponent<
                    TextMeshProUGUI
                >();

            if (!itemName)
            {
                throw new InvalidOperationException(
                    "ItemName không sử dụng TextMeshProUGUI."
                );
            }
        }
        else
        {
            // Tạo TextMeshPro mới và sử dụng
            // cùng Font với Quantity hiện tại.
            GameObject nameObject =
                new GameObject(
                    "ItemName",
                    typeof(RectTransform),
                    typeof(CanvasRenderer),
                    typeof(TextMeshProUGUI)
                );

            nameObject.transform.SetParent(
                slot.transform,
                false
            );

            itemName =
                nameObject.GetComponent<
                    TextMeshProUGUI
                >();
        }

        // Tên nằm bên phải Icon và phía trên Quantity.
        RectTransform nameRect =
            itemName.rectTransform;

        nameRect.anchorMin =
            new Vector2(0f, 0f);

        nameRect.anchorMax =
            new Vector2(1f, 1f);

        nameRect.pivot =
            new Vector2(0.5f, 0.5f);

        nameRect.offsetMin =
            new Vector2(160f, 30f);

        nameRect.offsetMax =
            new Vector2(-12f, -8f);

        nameRect.localScale =
            Vector3.one;

        nameRect.localRotation =
            Quaternion.identity;

        // Giữ Font, Material và màu chữ hiện tại.
        itemName.font = quantity.font;

        itemName.fontSharedMaterial =
            quantity.fontSharedMaterial;

        itemName.color = quantity.color;

        itemName.fontSize = 28f;

        itemName.enableAutoSizing = true;

        itemName.fontSizeMin = 18f;
        itemName.fontSizeMax = 28f;

        itemName.alignment =
            TextAlignmentOptions.MidlineLeft;

        // API mới của TextMeshPro,
        // không dùng enableWordWrapping đã lỗi thời.
        itemName.textWrappingMode =
            TextWrappingModes.NoWrap;

        itemName.overflowMode =
            TextOverflowModes.Ellipsis;

        itemName.raycastTarget = false;

        itemName.text = "";

        itemName.enabled = true;

        itemName.gameObject.SetActive(true);

        // Tự động gán reference vào Slot View.
        nameProperty.objectReferenceValue =
            itemName;

        data.ApplyModifiedPropertiesWithoutUndo();

        EditorUtility.SetDirty(slot);
        EditorUtility.SetDirty(itemName);
    }
}