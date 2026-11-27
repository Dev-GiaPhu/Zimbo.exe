using System;
using System.Collections.Generic;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Đồng bộ thiết kế số lượng Item từ Slot mẫu.
/// Không tạo lại UI, Canvas hoặc thay đổi Hierarchy.
/// Thực hiện trực tiếp trên Prefab trong Editor.
/// </summary>
public static class ZimboInventorySlotDesignTools
{
    private const string PrefabPath =
        "Assets/_Project/Resources/UI/ZimboInventoryUI.prefab";

    private const string BackupFolder =
        "Assets/_Project/UIBackups";

    [MenuItem("Tools/Zimbo/Inventory/Sync Slot Quantity Design")]
    private static void SyncQuantityDesign()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
            return;

        if (PrefabStageUtility.GetCurrentPrefabStage() != null)
        {
            EditorUtility.DisplayDialog(
                "Zimbo Inventory",
                "Hãy Save và thoát Prefab Mode trước khi đồng bộ.",
                "OK"
            );

            return;
        }

        GameObject prefab =
            AssetDatabase.LoadAssetAtPath<GameObject>(
                PrefabPath
            );

        if (!prefab)
        {
            Debug.LogError(
                "[Zimbo UI] Không tìm thấy Inventory Prefab."
            );

            return;
        }

        if (!EditorUtility.DisplayDialog(
            "Sync Slot Quantity Design",
            "Lấy thiết kế số lượng của BagSlot_00 " +
            "áp dụng cho toàn bộ Inventory và Hotbar.\n\n" +
            "Giữ nguyên Sprite, Icon, Grid, Tooltip, " +
            "Canvas cha và bố cục hiện tại.\n\n" +
            "Tool sẽ tạo bản sao lưu trước khi sửa.",
            "Sync Design",
            "Cancel"))
        {
            return;
        }

        GameObject root = null;

        try
        {
            root = PrefabUtility.LoadPrefabContents(
                PrefabPath
            );

            ZimboOnlineInventoryUI controller =
                root.GetComponent<ZimboOnlineInventoryUI>();

            if (!controller)
            {
                throw new InvalidOperationException(
                    "Thiếu ZimboOnlineInventoryUI."
                );
            }

            SerializedObject controllerData =
                new SerializedObject(controller);

            List<ZimboInventorySlotView> bagSlots =
                ReadSlots(controllerData, "bagSlots");

            List<ZimboInventorySlotView> hotbarSlots =
                ReadSlots(controllerData, "hotbarSlots");

            if (bagSlots.Count == 0)
            {
                throw new InvalidOperationException(
                    "Inventory không có Slot."
                );
            }

            // Lấy Slot đầu tiên theo reference Inspector.
            // Không phụ thuộc vào vị trí trong Hierarchy.
            ZimboInventorySlotView template = bagSlots[0];

            TMP_Text templateQuantity =
                GetTextReference(
                    template,
                    "quantityText"
                );

            TMP_Text templateSlotNumber =
                GetTextReference(
                    template,
                    "slotNumberText"
                );

            TMP_Text source = templateQuantity;

            // Hỗ trợ thiết kế hiện tại của người dùng:
            // SlotNumber đã được chỉnh để hiển thị x20.
            if (templateSlotNumber &&
                templateSlotNumber.gameObject.activeSelf &&
                !string.IsNullOrEmpty(templateSlotNumber.text) &&
                templateSlotNumber.text.StartsWith(
                    "x",
                    StringComparison.OrdinalIgnoreCase))
            {
                source = templateSlotNumber;
            }

            if (!source)
            {
                throw new InvalidOperationException(
                    "Slot mẫu không có Text số lượng."
                );
            }

            // Kiểm tra toàn bộ reference trước khi sửa.
            ValidateSlots(bagSlots);
            ValidateSlots(hotbarSlots);

            string backupPath = CreateBackup();

            string sourceName = source.gameObject.name;

            // Đồng bộ các ô Inventory.
            foreach (ZimboInventorySlotView slot in bagSlots)
            {
                ApplyQuantityDesign(
                    source,
                    slot,
                    false
                );
            }

            // Đồng bộ số lượng Hotbar nhưng vẫn giữ
            // số thứ tự 1, 2, 3, 4 riêng biệt.
            foreach (ZimboInventorySlotView slot in hotbarSlots)
            {
                ApplyQuantityDesign(
                    source,
                    slot,
                    true
                );
            }

            // Gán Slot đầu tiên làm mẫu khi nâng cấp túi.
            SerializedProperty templateProperty =
                controllerData.FindProperty(
                    "bagSlotTemplate"
                );

            if (templateProperty != null)
            {
                templateProperty.objectReferenceValue =
                    template;

                controllerData
                    .ApplyModifiedPropertiesWithoutUndo();
            }

            // Tính lại Layout hiện có.
            // Không thay đổi thông số Cell Size hoặc Spacing.
            RebuildExistingLayouts(root);

            PrefabUtility.SaveAsPrefabAsset(
                root,
                PrefabPath,
                out bool success
            );

            if (!success)
            {
                throw new InvalidOperationException(
                    "Không lưu được Prefab."
                );
            }

            Debug.Log(
                "[Zimbo UI] Đồng bộ thiết kế thành công." +
                "\nSlot mẫu: " + template.name +
                "\nText mẫu: " + sourceName +
                "\nInventory Slots: " + bagSlots.Count +
                "\nHotbar Slots: " + hotbarSlots.Count +
                "\nBackup: " + backupPath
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
        }

        AssetDatabase.SaveAssets();

        GameObject result =
            AssetDatabase.LoadAssetAtPath<GameObject>(
                PrefabPath
            );

        if (result)
        {
            Selection.activeObject = result;
            EditorGUIUtility.PingObject(result);
        }
    }

    /// <summary>
    /// Sao chép thiết kế từ Text mẫu sang Quantity.
    /// Không thay thế GameObject hoặc Component hiện có.
    /// </summary>
    private static void ApplyQuantityDesign(
        TMP_Text source,
        ZimboInventorySlotView slot,
        bool isHotbar)
    {
        TMP_Text quantity =
            GetTextReference(slot, "quantityText");

        TMP_Text slotNumber =
            GetTextReference(slot, "slotNumberText");

        if (source != quantity)
        {
            CopyRectTransform(
                source.rectTransform,
                quantity.rectTransform
            );

            CopyTextDesign(
                source,
                quantity
            );
        }

        // Giữ Quantity sẵn sàng nhận dữ liệu Runtime.
        quantity.gameObject.SetActive(true);
        quantity.enabled = true;
        quantity.raycastTarget = false;

        // Xóa Text xem trước để không hiện Item giả.
        quantity.text = "";

        if (!isHotbar &&
            slotNumber &&
            slotNumber != quantity)
        {
            // Slot túi không cần hiển thị số thứ tự.
            // Chỉ ẩn, không xóa GameObject.
            slotNumber.gameObject.SetActive(false);
        }

        EditorUtility.SetDirty(quantity);
        EditorUtility.SetDirty(quantity.rectTransform);
        EditorUtility.SetDirty(slot);
    }

    /// <summary>
    /// Sao chép chính xác RectTransform của Text mẫu.
    /// Không thay đổi Parent hoặc Sibling Index.
    /// </summary>
    private static void CopyRectTransform(
        RectTransform source,
        RectTransform target)
    {
        target.anchorMin = source.anchorMin;
        target.anchorMax = source.anchorMax;

        target.pivot = source.pivot;

        target.sizeDelta = source.sizeDelta;

        target.anchoredPosition3D =
            source.anchoredPosition3D;

        target.localScale = source.localScale;

        target.localRotation =
            source.localRotation;
    }

    /// <summary>
    /// Sao chép thiết kế TextMeshPro.
    /// Không sao chép nội dung số lượng hoặc
    /// reference đến GameObject khác.
    /// </summary>
    private static void CopyTextDesign(
        TMP_Text source,
        TMP_Text target)
    {
        target.font = source.font;

        target.fontSharedMaterial =
            source.fontSharedMaterial;

        target.color = source.color;

        target.fontSize = source.fontSize;

        target.fontStyle = source.fontStyle;
        target.fontWeight = source.fontWeight;

        target.enableAutoSizing =
            source.enableAutoSizing;

        target.fontSizeMin = source.fontSizeMin;
        target.fontSizeMax = source.fontSizeMax;

        target.alignment = source.alignment;

        target.characterSpacing =
            source.characterSpacing;

        target.wordSpacing = source.wordSpacing;

        target.lineSpacing = source.lineSpacing;

        target.paragraphSpacing =
            source.paragraphSpacing;

        target.margin = source.margin;

        target.overflowMode = source.overflowMode;

        target.textWrappingMode =
            source.textWrappingMode;

        target.richText = source.richText;

        target.enableVertexGradient =
            source.enableVertexGradient;

        target.colorGradient = source.colorGradient;

        target.colorGradientPreset =
            source.colorGradientPreset;

        target.raycastTarget = false;
    }

    /// <summary>
    /// Đọc danh sách Slot theo reference Inspector.
    /// Không tìm Slot dựa trên tên GameObject.
    /// </summary>
    private static List<ZimboInventorySlotView> ReadSlots(
        SerializedObject data,
        string fieldName)
    {
        SerializedProperty property =
            data.FindProperty(fieldName);

        if (property == null || !property.isArray)
        {
            throw new InvalidOperationException(
                "Không tìm thấy danh sách " + fieldName
            );
        }

        List<ZimboInventorySlotView> result =
            new List<ZimboInventorySlotView>();

        for (int i = 0; i < property.arraySize; i++)
        {
            ZimboInventorySlotView slot =
                property.GetArrayElementAtIndex(i)
                    .objectReferenceValue
                        as ZimboInventorySlotView;

            if (!slot)
            {
                throw new InvalidOperationException(
                    fieldName + "[" + i + "] đang trống."
                );
            }

            result.Add(slot);
        }

        return result;
    }

    private static TMP_Text GetTextReference(
        ZimboInventorySlotView slot,
        string fieldName)
    {
        SerializedObject data =
            new SerializedObject(slot);

        SerializedProperty property =
            data.FindProperty(fieldName);

        if (property == null)
            return null;

        return property.objectReferenceValue as TMP_Text;
    }

    /// <summary>
    /// Kiểm tra reference Quantity của từng Slot.
    /// Không tự tạo lại Text nếu reference bị thiếu.
    /// </summary>
    private static void ValidateSlots(
        List<ZimboInventorySlotView> slots)
    {
        foreach (ZimboInventorySlotView slot in slots)
        {
            TMP_Text quantity =
                GetTextReference(
                    slot,
                    "quantityText"
                );

            if (!quantity)
            {
                throw new InvalidOperationException(
                    "Thiếu Quantity Text tại " + slot.name
                );
            }

            if (!quantity.transform.IsChildOf(
                slot.transform))
            {
                throw new InvalidOperationException(
                    "Quantity không thuộc Slot: " + slot.name
                );
            }

            TMP_Text number =
                GetTextReference(
                    slot,
                    "slotNumberText"
                );

            if (number && number == quantity)
            {
                throw new InvalidOperationException(
                    "Quantity và SlotNumber đang dùng chung " +
                    "Component tại " + slot.name
                );
            }
        }
    }

    /// <summary>
    /// Cập nhật Layout đã có mà không thay đổi thiết kế.
    /// </summary>
    private static void RebuildExistingLayouts(
        GameObject root)
    {
        Canvas.ForceUpdateCanvases();

        LayoutGroup[] layouts =
            root.GetComponentsInChildren<LayoutGroup>(
                true
            );

        foreach (LayoutGroup layout in layouts)
        {
            if (layout.transform is RectTransform rect)
            {
                LayoutRebuilder
                    .ForceRebuildLayoutImmediate(rect);
            }
        }
    }

    /// <summary>
    /// Sao lưu Prefab trước khi chỉnh sửa.
    /// Bản sao lưu nằm ngoài thư mục Resources.
    /// </summary>
    private static string CreateBackup()
    {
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
                "/ZimboInventoryUI_BeforeQuantitySync.prefab"
            );

        if (!AssetDatabase.CopyAsset(
            PrefabPath,
            backupPath))
        {
            throw new InvalidOperationException(
                "Không tạo được bản sao lưu. Đã hủy đồng bộ."
            );
        }

        return backupPath;
    }
}