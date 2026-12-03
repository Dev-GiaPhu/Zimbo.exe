
using System;
using System.IO;
using TMPro;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Tự thiết lập TextMeshPro hiển thị số lượng
/// trên World Item Prefab hiện có.
///
/// Không thay đổi cấu hình Auto Merge, Sprite,
/// NetworkObject, NetworkTransform hoặc Item Database.
/// </summary>
public static class ZimboWorldItemQuantitySetupTools
{
    private const string PrefabPath =
        "Assets/_Project/Prefabs/Items/ZimboWorldItem.prefab";

    private const string FontPath =
        "Assets/_Project/Fonts/pixelpro-2p SDF.asset";

    [MenuItem("Tools/Zimbo/Inventory/Setup World Item Quantity")]
    private static void Setup()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
        {
            Debug.LogWarning(
                "[Zimbo World Quantity] Thoát Play Mode trước."
            );

            return;
        }

        TMP_FontAsset font =
            AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(
                FontPath
            );

        if (!font)
        {
            Debug.LogError(
                "[Zimbo World Quantity] Không tìm thấy Font: " +
                FontPath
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
                "[Zimbo World Quantity] Không tìm thấy Prefab: " +
                PrefabPath
            );

            return;
        }

        GameObject root = null;

        try
        {
            root =
                PrefabUtility.LoadPrefabContents(
                    PrefabPath
                );

            ZimboWorldItem worldItem =
                root.GetComponent<ZimboWorldItem>();

            if (!worldItem)
            {
                Debug.LogError(
                    "[Zimbo World Quantity] Thiếu ZimboWorldItem."
                );

                return;
            }

            // Lấy đúng SpriteRenderer đã được
            // World Item sử dụng, không đoán theo tên.
            SerializedObject worldItemData =
                new SerializedObject(worldItem);

            SpriteRenderer visual =
                worldItemData.FindProperty(
                    "itemRenderer"
                ).objectReferenceValue as SpriteRenderer;

            if (!visual)
            {
                Debug.LogError(
                    "[Zimbo World Quantity] Thiếu Item Renderer."
                );

                return;
            }

            ZimboWorldItemQuantityView view =
                root.GetComponent<ZimboWorldItemQuantityView>();

            if (!view)
            {
                view =
                    root.AddComponent<
                        ZimboWorldItemQuantityView>();
            }

            SerializedObject viewData =
                new SerializedObject(view);

            SerializedProperty textProperty =
                viewData.FindProperty("quantityText");

            TextMeshPro quantity =
                textProperty.objectReferenceValue
                    as TextMeshPro;

            // Không tạo Text trùng hoặc ghi đè
            // thiết kế đã được người dùng chỉnh.
            if (!quantity)
            {
                Transform existing =
                    root.transform.Find("WorldQuantity");

                if (existing)
                {
                    quantity =
                        existing.GetComponent<TextMeshPro>();

                    if (!quantity)
                    {
                        Debug.LogError(
                            "[Zimbo World Quantity] WorldQuantity " +
                            "đã tồn tại nhưng không có TextMeshPro."
                        );

                        return;
                    }
                }
                else
                {
                    GameObject textObject =
                        new GameObject(
                            "WorldQuantity",
                            typeof(RectTransform)
                        );

                    textObject.layer = visual.gameObject.layer;

                    textObject.transform.SetParent(
                        root.transform,
                        false
                    );

                    quantity =
                        textObject.AddComponent<TextMeshPro>();

                    ConfigureNewText(
                        quantity,
                        font,
                        visual
                    );
                }
            }

            viewData.FindProperty(
                "itemRenderer"
            ).objectReferenceValue = visual;

            textProperty.objectReferenceValue = quantity;

            viewData.ApplyModifiedPropertiesWithoutUndo();

            // Sao lưu Prefab trước khi ghi thay đổi.
            // Đặt ngoài Assets để Unity không import
            // thêm một Prefab hoặc NetworkObject khác.
            string backupDirectory =
                Path.Combine(
                    "Library",
                    "ZimboBackups",
                    "WorldItemQuantity"
                );

            Directory.CreateDirectory(
                backupDirectory
            );

            string backupPath =
                Path.Combine(
                    backupDirectory,
                    "ZimboWorldItem_" +
                    DateTime.Now.ToString(
                        "yyyyMMdd_HHmmss_fff"
                    ) +
                    ".prefab"
                );

            File.Copy(
                PrefabPath,
                backupPath
            );

            PrefabUtility.SaveAsPrefabAsset(
                root,
                PrefabPath,
                out bool success
            );

            if (!success)
            {
                Debug.LogError(
                    "[Zimbo World Quantity] Không lưu được Prefab."
                );

                return;
            }

            AssetDatabase.SaveAssets();

            Debug.Log(
                "[Zimbo World Quantity] Setup thành công." +
                "\nPrefab: " + PrefabPath +
                "\nFont: " + font.name +
                "\nHiển thị: x2 trở lên." +
                "\nBackup: " + backupPath,
                prefab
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
                PrefabUtility.UnloadPrefabContents(
                    root
                );
            }
        }
    }

    private static void ConfigureNewText(
        TextMeshPro text,
        TMP_FontAsset font,
        SpriteRenderer visual)
    {
        // Dùng cùng Font với số lượng Inventory
        // để giữ thống nhất phong cách pixel hiện tại.
        text.font = font;
        text.fontSharedMaterial = font.material;

        text.fontSize = 2f;
        text.color = Color.white;

        text.alignment =
            TextAlignmentOptions.BottomRight;

        text.textWrappingMode =
            TextWrappingModes.NoWrap;

        text.overflowMode =
            TextOverflowModes.Overflow;

        text.enableAutoSizing = false;

        text.rectTransform.sizeDelta =
            new Vector2(1.2f, 0.4f);

        text.rectTransform.pivot =
            new Vector2(1f, 0f);

        text.transform.localScale = Vector3.one;

        text.transform.localRotation =
            Quaternion.identity;

        text.transform.localPosition =
            new Vector3(0.2f, 0.1f, -0.02f);

        MeshRenderer renderer =
            text.GetComponent<MeshRenderer>();

        if (renderer)
        {
            renderer.sortingLayerID =
                visual.sortingLayerID;

            renderer.sortingOrder =
                visual.sortingOrder + 1;

            renderer.shadowCastingMode =
                UnityEngine.Rendering.ShadowCastingMode.Off;

            renderer.receiveShadows = false;
        }

        // Chỉ hiển thị khi Runtime nhận Amount > 1.
        text.text = "";
        text.enabled = false;
    }
}
