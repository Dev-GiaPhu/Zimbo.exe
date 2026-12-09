#if UNITY_EDITOR
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.AI;

/// <summary>
/// Dựng sẵn Trader (máy bán hàng):
/// 1. Resources/ZimboTraderCatalog.asset với bảng giá mặc định (chỉ tạo khi chưa có,
///    không ghi đè giá bạn đã chỉnh).
/// 2. Prefabs/Props/PF_Trader_VendingMachine.prefab, dựng từ Barrel_blue_1
///    (2 sprite đặt chéo nhau), bỏ Loot, thêm ZimboTraderMachine + NavMeshObstacle carve.
///
/// Menu: Tools/Zimbo/Trader/Tạo Catalog + Prefab máy bán hàng.
/// Sau đó kéo prefab vào các Chunk prefab ở chỗ trống.
/// </summary>
public static class ZimboTraderSetupTools
{
    private const string CatalogPath = "Assets/_Project/Resources/ZimboTraderCatalog.asset";
    private const string SourcePrefabPath = "Assets/_Project/Prefabs/Barrel_blue_1.prefab";
    private const string TraderPrefabPath = "Assets/_Project/Prefabs/Props/PF_Trader_VendingMachine.prefab";
    private const string VendingSpritePath = "Assets/_Project/Art/PostApocalypse_AssetPack_v1.1.2/Objects/Vending-machine_Red.png";
    private const string ItemFolder = "Assets/_Project/Data/Items/Definitions/";

    // Tên file Item (không có ITM_ và .asset), số lượng, giá.
    private static readonly (string file, int amount, int price)[] DefaultOffers =
    {
        ("ammo_box_red", 1, 15),
        ("ammo_box_green", 1, 15),
        ("ammo_box_blue", 1, 15),
        ("canned_food", 1, 10),
        ("water_bottle", 1, 8),
        ("bandage", 1, 12),
        ("first_aid_kit_red", 1, 35),
        ("wood", 10, 20),
        ("upgrade_card", 1, 150),
        ("shotgun", 1, 250),
        ("ak", 1, 450),
    };

    [MenuItem("Tools/Zimbo/Trader/Tạo Catalog + Prefab máy bán hàng")]
    public static void SetupAll()
    {
        bool catalogCreated = EnsureCatalog();
        bool prefabCreated = EnsurePrefab();

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();

        string message =
            (catalogCreated ? "Đã tạo " : "Đã có sẵn (giữ nguyên) ") + CatalogPath + "\n" +
            (prefabCreated ? "Đã tạo " : "Đã dựng lại ") + TraderPrefabPath + "\n\n" +
            "Bước tiếp: kéo prefab vào các Chunk prefab ở chỗ trống.";

        Debug.Log("[Zimbo Trader] " + message);
        EditorUtility.DisplayDialog("Zimbo Trader", message, "OK");
        Selection.activeObject = AssetDatabase.LoadAssetAtPath<GameObject>(TraderPrefabPath);
    }

    // ==================================================
    // CATALOG
    // ==================================================

    private static bool EnsureCatalog()
    {
        if (AssetDatabase.LoadAssetAtPath<ZimboTraderCatalog>(CatalogPath))
            return false;

        ZimboTraderCatalog catalog = ScriptableObject.CreateInstance<ZimboTraderCatalog>();
        AssetDatabase.CreateAsset(catalog, CatalogPath);

        SerializedObject so = new SerializedObject(catalog);
        SerializedProperty offers = so.FindProperty("offers");
        offers.ClearArray();

        foreach ((string file, int amount, int price) in DefaultOffers)
        {
            ZimboItemDefinition item =
                AssetDatabase.LoadAssetAtPath<ZimboItemDefinition>(ItemFolder + "ITM_" + file + ".asset");

            if (!item)
            {
                Debug.LogWarning("[Zimbo Trader] Không tìm thấy Item ITM_" + file + ", bỏ qua.");
                continue;
            }

            int index = offers.arraySize;
            offers.InsertArrayElementAtIndex(index);
            SerializedProperty offer = offers.GetArrayElementAtIndex(index);
            offer.FindPropertyRelative("item").objectReferenceValue = item;
            offer.FindPropertyRelative("amount").intValue = amount;
            offer.FindPropertyRelative("price").intValue = price;
        }

        so.ApplyModifiedPropertiesWithoutUndo();
        EditorUtility.SetDirty(catalog);
        return true;
    }

    // ==================================================
    // PREFAB
    // ==================================================

    private static bool EnsurePrefab()
    {
        Sprite sprite = EnsureVendingSprite();

        if (!sprite)
        {
            Debug.LogError("[Zimbo Trader] Không tải được sprite " + VendingSpritePath);
            return false;
        }

        bool created = false;

        if (!AssetDatabase.LoadAssetAtPath<GameObject>(TraderPrefabPath))
        {
            Directory.CreateDirectory(Path.GetDirectoryName(TraderPrefabPath));

            if (!AssetDatabase.CopyAsset(SourcePrefabPath, TraderPrefabPath))
            {
                Debug.LogError("[Zimbo Trader] Không copy được " + SourcePrefabPath);
                return false;
            }

            created = true;
        }

        GameObject root = PrefabUtility.LoadPrefabContents(TraderPrefabPath);

        try
        {
            root.name = "PF_Trader_VendingMachine";

            // Bỏ mọi thành phần Loot (máy bán hàng không mở/phá ra đồ).
            foreach (ZimboLootSourceBase loot in root.GetComponentsInChildren<ZimboLootSourceBase>(true))
                Object.DestroyImmediate(loot, true);

            // Đổi hình: mọi SpriteRenderer (2 tấm đặt chéo) dùng sprite máy bán hàng.
            foreach (SpriteRenderer renderer in root.GetComponentsInChildren<SpriteRenderer>(true))
            {
                renderer.sprite = sprite;

                if (renderer.drawMode != SpriteDrawMode.Simple)
                    renderer.size = sprite.bounds.size;

                renderer.gameObject.name = "Vending-machine";
            }

            Vector3 size = sprite.bounds.size; // 14x23 px, 16 px/unit
            float width = size.x;
            float height = size.y;
            float depth = Mathf.Max(0.5f, width * 0.7f);

            // Collider hộp vừa thân máy (thay Capsule của thùng).
            foreach (Collider collider in root.GetComponents<Collider>())
                Object.DestroyImmediate(collider, true);

            BoxCollider box = root.AddComponent<BoxCollider>();
            box.center = new Vector3(0f, height * 0.5f, 0f);
            box.size = new Vector3(width, height, depth);

            // Zimbo đi vòng máy.
            NavMeshObstacle obstacle = root.GetComponent<NavMeshObstacle>();
            if (!obstacle)
                obstacle = root.AddComponent<NavMeshObstacle>();

            obstacle.shape = NavMeshObstacleShape.Box;
            obstacle.center = box.center;
            obstacle.size = box.size;
            obstacle.carving = true;

            if (!root.GetComponent<ZimboTraderMachine>())
                root.AddComponent<ZimboTraderMachine>();

            PrefabUtility.SaveAsPrefabAsset(root, TraderPrefabPath);
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }

        return created;
    }

    /// <summary>
    /// Đặt pivot sprite ở đáy giữa (giống Barrel) để máy đứng trên mặt đất.
    /// Sprite này chưa được dùng ở đâu khác trong project.
    /// </summary>
    private static Sprite EnsureVendingSprite()
    {
        TextureImporter importer = AssetImporter.GetAtPath(VendingSpritePath) as TextureImporter;

        if (importer)
        {
            TextureImporterSettings settings = new TextureImporterSettings();
            importer.ReadTextureSettings(settings);

            if (settings.spriteAlignment != (int)SpriteAlignment.BottomCenter)
            {
                settings.spriteAlignment = (int)SpriteAlignment.BottomCenter;
                importer.SetTextureSettings(settings);
                importer.SaveAndReimport();
            }
        }

        return AssetDatabase.LoadAssetAtPath<Sprite>(VendingSpritePath);
    }
}
#endif
