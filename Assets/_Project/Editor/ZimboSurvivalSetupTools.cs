using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Tự cấu hình hệ Sinh tồn (M3) một lần khi mở Project:
/// - Gắn ZimboOnlinePlayerSurvival vào prefab Player Online.
/// - Gán loại đạn cho WeaponData (AK/Pistol/Shotgun).
/// - Gán chỉ số dùng cho Băng gạc, Hộp cứu thương, Đồ hộp.
/// - Tạo Item "Water Bottle" và "Coins" (icon pixel tự vẽ),
///   đăng ký vào ZimboItemDatabase và bảng Loot.
///
/// Chỉ ghi khi dữ liệu còn thiếu, không ghi đè giá trị đã chỉnh tay.
/// Chạy lại bằng menu Tools/Zimbo/Survival/Run Setup.
/// </summary>
[InitializeOnLoad]
public static class ZimboSurvivalSetupTools
{
    private const string SessionKey = "Zimbo.Survival.AutoSetupDone.v3";
    private const string PlayerPrefabPath = "Assets/_Project/Prefabs/ZimboOnlinePlayer.prefab";
    private const string WeaponFolder = "Assets/_Project/Weapon Data";
    private const string ItemFolder = "Assets/_Project/Data/Items/Definitions";
    private const string DatabasePath = "Assets/_Project/Data/Items/ZimboItemDatabase.asset";
    private const string LootFolder = "Assets/_Project/Data/Loot";
    private const string IconFolder = "Assets/_Project/Art/Icon/Generated";

    static ZimboSurvivalSetupTools()
    {
        if (Application.isBatchMode || SessionState.GetBool(SessionKey, false))
            return;

        EditorApplication.delayCall += () =>
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode ||
                EditorApplication.isCompiling ||
                EditorApplication.isUpdating)
            {
                return;
            }

            SessionState.SetBool(SessionKey, true);
            RunSetup();
        };
    }

    [MenuItem("Tools/Zimbo/Survival/Run Setup")]
    public static void RunSetup()
    {
        int changes = 0;

        changes += SetupPlayerPrefab();
        changes += SetupWeapons();
        changes += SetupConsumables();

        ZimboItemDefinition water = EnsureItem(
            "ITM_water_bottle", "consumable.water_bottle", "Water Bottle",
            ZimboItemCategory.Consumable, "Clean drinking water.",
            DrawBottle, ref changes);

        ZimboItemDefinition coins = EnsureItem(
            "ITM_coins", "currency.coins", "Coins",
            ZimboItemCategory.Material, "Money. Picked up straight into your wallet.",
            DrawCoins, ref changes);

        if (water)
        {
            changes += SetFloatsIfZero(water, new Dictionary<string, float>
            {
                { "thirstRestore", 45f },
                { "foodHealAmount", 5f }
            });
        }

        if (coins)
            changes += SetBool(coins, "isCurrency", true);

        ZimboItemDefinition card = EnsureItem(
            "ITM_upgrade_card", "special.upgrade_card", "Upgrade Card",
            ZimboItemCategory.Material, "A rare card. Grants one extra upgrade choice.",
            DrawCard, ref changes);

        if (card)
            changes += SetBool(card, "isUpgradeCard", true);

        // Nguyên liệu khai thác (M5).
        ZimboItemDefinition wood = EnsureItem(
            "ITM_wood", "material.wood", "Wood",
            ZimboItemCategory.Material, "Chopped from trees. Used for building.",
            DrawWood, ref changes);

        ZimboItemDefinition scrap = EnsureItem(
            "ITM_scrap_metal", "material.scrap_metal", "Scrap Metal",
            ZimboItemCategory.Material, "Salvaged metal. Used for ammo and reinforcing.",
            DrawScrap, ref changes);

        ZimboItemDefinition cloth = EnsureItem(
            "ITM_cloth", "material.cloth", "Cloth",
            ZimboItemCategory.Material, "Old fabric. Used for bandages.",
            DrawCloth, ref changes);

        changes += RegisterInDatabase(water, coins, card, wood, scrap, cloth);
        changes += AddLoot("LT_Default", cloth, 3, 1, 2);
        changes += AddLoot("LT_Medical", cloth, 4, 1, 3);
        changes += AddLoot("LT_Military", scrap, 3, 1, 3);
        changes += EnsureRecipeBook(wood, scrap, cloth);
        changes += AddLoot("LT_Military", card, 1, 1, 1);
        changes += AddLoot("LT_Default", card, 1, 1, 1);
        changes += AddLoot("LT_Food", water, 5, 1, 2);
        changes += AddLoot("LT_Default", water, 3, 1, 1);
        changes += AddLoot("LT_Default", coins, 3, 5, 25);
        changes += AddLoot("LT_Military", coins, 2, 10, 40);

        if (changes > 0)
        {
            AssetDatabase.SaveAssets();
            Debug.Log("[Zimbo Survival] Đã cấu hình " + changes + " mục cho hệ Sinh tồn.");
        }
    }

    // ==================================================

    private static int SetupPlayerPrefab()
    {
        if (!AssetDatabase.LoadAssetAtPath<GameObject>(PlayerPrefabPath))
            return 0;

        GameObject root = PrefabUtility.LoadPrefabContents(PlayerPrefabPath);
        int changes = 0;

        try
        {
            bool dirty = false;

            if (!root.GetComponent<ZimboOnlinePlayerSurvival>())
            {
                root.AddComponent<ZimboOnlinePlayerSurvival>();
                dirty = true;
            }

            if (!root.GetComponent<ZimboOnlinePlayerBuilder>())
            {
                root.AddComponent<ZimboOnlinePlayerBuilder>();
                dirty = true;
            }

            if (!root.GetComponent<ZimboOnlinePlayerProgression>())
            {
                root.AddComponent<ZimboOnlinePlayerProgression>();
                dirty = true;
            }

            if (dirty)
            {
                changes++;
                PrefabUtility.SaveAsPrefabAsset(root, PlayerPrefabPath);
            }
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }

        return changes;
    }

    private static int SetupWeapons()
    {
        int changes = 0;
        changes += SetAmmo("WD_AK", ZimboAmmoType.Rifle);
        changes += SetAmmo("WD_Pistol", ZimboAmmoType.Pistol);
        changes += SetAmmo("WD_Shotgun", ZimboAmmoType.Shotgun);
        return changes;
    }

    private static int SetAmmo(string assetName, ZimboAmmoType type)
    {
        WeaponData weapon = AssetDatabase.LoadAssetAtPath<WeaponData>(WeaponFolder + "/" + assetName + ".asset");

        if (!weapon)
            return 0;

        SerializedObject so = new SerializedObject(weapon);
        SerializedProperty property = so.FindProperty("ammoType");

        if (property == null || property.enumValueIndex != 0)
            return 0;

        property.intValue = (int)type;
        so.ApplyModifiedPropertiesWithoutUndo();
        EditorUtility.SetDirty(weapon);
        return 1;
    }

    private static int SetupConsumables()
    {
        int changes = 0;

        changes += SetItemFloats("ITM_bandage", new Dictionary<string, float> { { "healAmount", 25f } });
        changes += SetItemFloats("ITM_first_aid_kit_white", new Dictionary<string, float> { { "healAmount", 50f } });
        changes += SetItemFloats("ITM_first_aid_kit_red", new Dictionary<string, float> { { "healAmount", 100f } });

        changes += SetItemFloats("ITM_canned_food", new Dictionary<string, float>
        {
            { "hungerRestore", 40f },
            { "foodHealAmount", 10f }
        });

        changes += SetItemFloats("ITM_canned_soup", new Dictionary<string, float>
        {
            { "hungerRestore", 25f },
            { "thirstRestore", 20f },
            { "foodHealAmount", 10f }
        });

        return changes;
    }

    private static int SetItemFloats(string assetName, Dictionary<string, float> values)
    {
        ZimboItemDefinition item = AssetDatabase.LoadAssetAtPath<ZimboItemDefinition>(ItemFolder + "/" + assetName + ".asset");
        return item ? SetFloatsIfZero(item, values) : 0;
    }

    /// <summary>
    /// Chỉ ghi khi TẤT CẢ trường đang bằng 0 (chưa chỉnh tay).
    /// </summary>
    private static int SetFloatsIfZero(Object target, Dictionary<string, float> values)
    {
        SerializedObject so = new SerializedObject(target);

        foreach (KeyValuePair<string, float> pair in values)
        {
            SerializedProperty property = so.FindProperty(pair.Key);

            if (property == null || !Mathf.Approximately(property.floatValue, 0f))
                return 0;
        }

        foreach (KeyValuePair<string, float> pair in values)
            so.FindProperty(pair.Key).floatValue = pair.Value;

        so.ApplyModifiedPropertiesWithoutUndo();
        EditorUtility.SetDirty(target);
        return 1;
    }

    private static int SetBool(Object target, string field, bool value)
    {
        SerializedObject so = new SerializedObject(target);
        SerializedProperty property = so.FindProperty(field);

        if (property == null || property.boolValue == value)
            return 0;

        property.boolValue = value;
        so.ApplyModifiedPropertiesWithoutUndo();
        EditorUtility.SetDirty(target);
        return 1;
    }

    // ==================================================
    // ITEM MỚI
    // ==================================================

    private delegate void IconPainter(Color32[] pixels, int size);

    private static ZimboItemDefinition EnsureItem(
        string assetName,
        string itemId,
        string displayName,
        ZimboItemCategory category,
        string description,
        IconPainter painter,
        ref int changes)
    {
        string path = ItemFolder + "/" + assetName + ".asset";
        ZimboItemDefinition item = AssetDatabase.LoadAssetAtPath<ZimboItemDefinition>(path);

        if (item)
            return item;

        Sprite icon = CreateIcon(assetName.Replace("ITM_", "ICON_"), painter);

        item = ScriptableObject.CreateInstance<ZimboItemDefinition>();
        AssetDatabase.CreateAsset(item, path);

        SerializedObject so = new SerializedObject(item);
        so.FindProperty("itemId").stringValue = itemId;
        so.FindProperty("displayName").stringValue = displayName;
        so.FindProperty("category").intValue = (int)category;
        so.FindProperty("description").stringValue = description;
        so.FindProperty("icon").objectReferenceValue = icon;
        so.ApplyModifiedPropertiesWithoutUndo();
        EditorUtility.SetDirty(item);

        changes++;
        return item;
    }

    private static Sprite CreateIcon(string name, IconPainter painter)
    {
        const int size = 16;

        if (!AssetDatabase.IsValidFolder(IconFolder))
            AssetDatabase.CreateFolder("Assets/_Project/Art/Icon", "Generated");

        string path = IconFolder + "/" + name + ".png";

        if (!File.Exists(path))
        {
            Color32[] pixels = new Color32[size * size];
            painter(pixels, size);

            Texture2D texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
            texture.SetPixels32(pixels);
            texture.Apply();
            File.WriteAllBytes(path, texture.EncodeToPNG());
            Object.DestroyImmediate(texture);
            AssetDatabase.ImportAsset(path);
        }

        TextureImporter importer = (TextureImporter)AssetImporter.GetAtPath(path);

        if (importer &&
            (importer.textureType != TextureImporterType.Sprite ||
             importer.filterMode != FilterMode.Point))
        {
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.spritePixelsPerUnit = 16f;
            importer.filterMode = FilterMode.Point;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.mipmapEnabled = false;
            importer.alphaIsTransparency = true;
            importer.SaveAndReimport();
        }

        return AssetDatabase.LoadAssetAtPath<Sprite>(path);
    }

    private static void Put(Color32[] p, int size, int x, int y, Color32 c)
    {
        if (x >= 0 && y >= 0 && x < size && y < size)
            p[y * size + x] = c;
    }

    // Chai nước pixel: viền tối, thân xanh, nắp trắng, vệt sáng.
    private static void DrawBottle(Color32[] p, int size)
    {
        Color32 outline = new Color32(20, 30, 45, 255);
        Color32 body = new Color32(70, 160, 230, 255);
        Color32 deep = new Color32(40, 110, 190, 255);
        Color32 shine = new Color32(200, 240, 255, 255);
        Color32 cap = new Color32(235, 235, 235, 255);
        Color32 label = new Color32(240, 120, 70, 255);

        for (int y = 1; y <= 11; y++)
        {
            for (int x = 4; x <= 11; x++)
            {
                bool edge = x == 4 || x == 11 || y == 1 || y == 11;
                Put(p, size, x, y, edge ? outline : (x >= 9 ? deep : body));
            }
        }

        for (int y = 12; y <= 13; y++)
            for (int x = 6; x <= 9; x++)
                Put(p, size, x, y, x == 6 || x == 9 ? outline : body);

        for (int x = 5; x <= 10; x++)
        {
            Put(p, size, x, 14, cap);
            Put(p, size, x, 15, outline);
        }

        Put(p, size, 5, 14, outline);
        Put(p, size, 10, 14, outline);

        for (int x = 5; x <= 10; x++)
        {
            Put(p, size, x, 5, label);
            Put(p, size, x, 6, label);
        }

        for (int y = 7; y <= 10; y++)
            Put(p, size, 6, y, shine);
    }

    // Khúc gỗ pixel: hai khúc nằm chồng, vân tròn ở đầu.
    private static void DrawWood(Color32[] p, int size)
    {
        Color32 outline = new Color32(45, 25, 10, 255);
        Color32 bark = new Color32(120, 75, 40, 255);
        Color32 barkDark = new Color32(90, 55, 28, 255);
        Color32 ring = new Color32(220, 180, 120, 255);
        Color32 ringDark = new Color32(170, 120, 70, 255);

        foreach (int baseY in new[] { 2, 8 })
        {
            int offset = baseY == 2 ? 0 : 2;

            for (int y = baseY; y <= baseY + 5; y++)
            {
                for (int x = 1 + offset; x <= 13 + offset - 2; x++)
                {
                    bool edge = y == baseY || y == baseY + 5 || x == 1 + offset;
                    Put(p, size, x, y, edge ? outline : ((x + y) % 3 == 0 ? barkDark : bark));
                }

                int endX = 13 + offset - 1;
                Put(p, size, endX, y, y == baseY || y == baseY + 5 ? outline : ring);
                Put(p, size, endX + 1, y, outline);
            }

            Put(p, size, 13 + offset - 1, baseY + 2, ringDark);
            Put(p, size, 13 + offset - 1, baseY + 3, ringDark);
        }
    }

    // Phế liệu kim loại: tấm thép gỉ cong, đinh ốc.
    private static void DrawScrap(Color32[] p, int size)
    {
        Color32 outline = new Color32(25, 28, 30, 255);
        Color32 steel = new Color32(140, 150, 155, 255);
        Color32 steelDark = new Color32(95, 105, 110, 255);
        Color32 rust = new Color32(170, 90, 45, 255);
        Color32 bolt = new Color32(220, 220, 200, 255);

        for (int y = 3; y <= 12; y++)
        {
            int shift = y / 3;

            for (int x = 2 + shift; x <= 12 + shift / 2; x++)
            {
                bool edge = y == 3 || y == 12 || x == 2 + shift || x == 12 + shift / 2;
                Color32 c = edge ? outline : (y > 8 ? steelDark : steel);

                if (!edge && (x * 7 + y * 3) % 11 == 0)
                    c = rust;

                Put(p, size, x, y, c);
            }
        }

        Put(p, size, 5, 10, bolt);
        Put(p, size, 10, 10, bolt);
        Put(p, size, 6, 5, bolt);
        Put(p, size, 11, 5, bolt);
    }

    // Cuộn vải pixel.
    private static void DrawCloth(Color32[] p, int size)
    {
        Color32 outline = new Color32(40, 35, 45, 255);
        Color32 cloth = new Color32(200, 190, 170, 255);
        Color32 fold = new Color32(160, 150, 135, 255);
        Color32 stripe = new Color32(80, 120, 170, 255);

        for (int y = 3; y <= 12; y++)
        {
            for (int x = 2; x <= 13; x++)
            {
                bool edge = y == 3 || y == 12 || x == 2 || x == 13;
                Color32 c = edge ? outline : (x % 4 == 0 ? fold : cloth);

                if (!edge && (y == 6 || y == 9))
                    c = stripe;

                Put(p, size, x, y, c);
            }
        }
    }

    // ==================================================
    // CÔNG THỨC CHẾ TẠO
    // ==================================================

    private const string RecipeBookPath = "Assets/_Project/Resources/ZimboRecipeBook.asset";

    private static ZimboItemDefinition Item(string assetName)
    {
        return AssetDatabase.LoadAssetAtPath<ZimboItemDefinition>(ItemFolder + "/" + assetName + ".asset");
    }

    /// <summary>
    /// Tạo sổ công thức nếu chưa có. Đã có thì giữ nguyên (đã cân bằng tay).
    /// </summary>
    private static int EnsureRecipeBook(ZimboItemDefinition wood, ZimboItemDefinition scrap, ZimboItemDefinition cloth)
    {
        if (File.Exists(RecipeBookPath) || !wood || !scrap || !cloth)
            return 0;

        if (!AssetDatabase.IsValidFolder("Assets/_Project/Resources"))
            AssetDatabase.CreateFolder("Assets/_Project", "Resources");

        ZimboItemDefinition rock = Item("ITM_rock");

        ZimboRecipeBook book = ScriptableObject.CreateInstance<ZimboRecipeBook>();
        AssetDatabase.CreateAsset(book, RecipeBookPath);

        SerializedObject so = new SerializedObject(book);
        SerializedProperty list = so.FindProperty("recipes");

        void Add(ZimboItemDefinition result, int amount, params (ZimboItemDefinition item, int amount)[] ingredients)
        {
            if (!result)
                return;

            list.arraySize++;
            SerializedProperty recipe = list.GetArrayElementAtIndex(list.arraySize - 1);
            recipe.FindPropertyRelative("result").objectReferenceValue = result;
            recipe.FindPropertyRelative("resultAmount").intValue = amount;

            SerializedProperty parts = recipe.FindPropertyRelative("ingredients");
            parts.arraySize = 0;

            foreach ((ZimboItemDefinition item, int count) in ingredients)
            {
                if (!item)
                    continue;

                parts.arraySize++;
                SerializedProperty part = parts.GetArrayElementAtIndex(parts.arraySize - 1);
                part.FindPropertyRelative("item").objectReferenceValue = item;
                part.FindPropertyRelative("amount").intValue = count;
            }
        }

        Add(Item("ITM_bandage"), 1, (cloth, 2));
        Add(Item("ITM_first_aid_kit_white"), 1, (Item("ITM_bandage"), 2), (cloth, 1));
        Add(Item("ITM_building_wooden_wall"), 1, (wood, 4));
        Add(Item("ITM_building_wooden_gate"), 1, (wood, 3), (scrap, 1));
        Add(Item("ITM_building_reinforced_wooden_wall"), 1, (Item("ITM_building_wooden_wall"), 1), (scrap, 3), (rock, 2));
        Add(Item("ITM_building_reinforced_wooden_gate"), 1, (Item("ITM_building_wooden_gate"), 1), (scrap, 3));
        Add(Item("ITM_bat"), 1, (wood, 3));
        Add(Item("ITM_ammo_box_blue"), 10, (scrap, 2), (rock, 1));
        Add(Item("ITM_ammo_box_green"), 10, (scrap, 3), (rock, 1));
        Add(Item("ITM_ammo_box_red"), 6, (scrap, 3), (cloth, 1));

        so.ApplyModifiedPropertiesWithoutUndo();
        EditorUtility.SetDirty(book);
        return 1;
    }

    // Thẻ nâng cấp pixel: khung tím, ngôi sao vàng ở giữa.
    private static void DrawCard(Color32[] p, int size)
    {
        Color32 outline = new Color32(30, 15, 45, 255);
        Color32 body = new Color32(130, 70, 210, 255);
        Color32 light = new Color32(180, 120, 255, 255);
        Color32 star = new Color32(255, 220, 70, 255);

        for (int y = 1; y <= 14; y++)
        {
            for (int x = 3; x <= 12; x++)
            {
                bool edge = x == 3 || x == 12 || y == 1 || y == 14;
                Put(p, size, x, y, edge ? outline : (x == 4 || y == 13 ? light : body));
            }
        }

        int[,] starPixels =
        {
            { 7, 11 }, { 8, 11 },
            { 7, 10 }, { 8, 10 },
            { 5, 9 }, { 6, 9 }, { 7, 9 }, { 8, 9 }, { 9, 9 }, { 10, 9 },
            { 6, 8 }, { 7, 8 }, { 8, 8 }, { 9, 8 },
            { 6, 7 }, { 7, 7 }, { 8, 7 }, { 9, 7 },
            { 5, 6 }, { 6, 6 }, { 9, 6 }, { 10, 6 }
        };

        for (int i = 0; i < starPixels.GetLength(0); i++)
            Put(p, size, starPixels[i, 0], starPixels[i, 1], star);
    }

    // Chồng xu vàng pixel.
    private static void DrawCoins(Color32[] p, int size)
    {
        Color32 outline = new Color32(70, 40, 10, 255);
        Color32 gold = new Color32(250, 200, 50, 255);
        Color32 dark = new Color32(200, 140, 30, 255);
        Color32 shine = new Color32(255, 250, 200, 255);

        int[] stackY = { 2, 4, 6 };

        foreach (int baseY in stackY)
        {
            for (int x = 3; x <= 12; x++)
            {
                Put(p, size, x, baseY, outline);
                Put(p, size, x, baseY + 1, x == 3 || x == 12 ? outline : dark);
            }
        }

        // Đồng xu đứng phía trên.
        for (int y = 8; y <= 15; y++)
        {
            for (int x = 4; x <= 11; x++)
            {
                float dx = x - 7.5f;
                float dy = y - 11.5f;
                float d = dx * dx + dy * dy;

                if (d > 17f)
                    continue;

                Put(p, size, x, y, d > 11f ? outline : (dx > 1f ? dark : gold));
            }
        }

        Put(p, size, 6, 13, shine);
        Put(p, size, 6, 12, shine);
        Put(p, size, 7, 11, outline);
        Put(p, size, 8, 11, outline);
    }

    // ==================================================
    // DATABASE / LOOT
    // ==================================================

    private static int RegisterInDatabase(params ZimboItemDefinition[] items)
    {
        Object database = AssetDatabase.LoadAssetAtPath<Object>(DatabasePath);

        if (!database)
            return 0;

        SerializedObject so = new SerializedObject(database);
        SerializedProperty list = so.FindProperty("items");

        if (list == null)
            return 0;

        int changes = 0;

        foreach (ZimboItemDefinition item in items)
        {
            if (!item || Contains(list, item))
                continue;

            list.arraySize++;
            list.GetArrayElementAtIndex(list.arraySize - 1).objectReferenceValue = item;
            changes++;
        }

        if (changes > 0)
        {
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(database);
        }

        return changes;
    }

    private static bool Contains(SerializedProperty list, Object item)
    {
        for (int i = 0; i < list.arraySize; i++)
        {
            if (list.GetArrayElementAtIndex(i).objectReferenceValue == item)
                return true;
        }

        return false;
    }

    private static int AddLoot(string table, ZimboItemDefinition item, int weight, int min, int max)
    {
        if (!item)
            return 0;

        Object asset = AssetDatabase.LoadAssetAtPath<Object>(LootFolder + "/" + table + ".asset");

        if (!asset)
            return 0;

        SerializedObject so = new SerializedObject(asset);
        SerializedProperty entries = so.FindProperty("entries");

        if (entries == null)
            return 0;

        for (int i = 0; i < entries.arraySize; i++)
        {
            if (entries.GetArrayElementAtIndex(i).FindPropertyRelative("item").objectReferenceValue == item)
                return 0;
        }

        entries.arraySize++;
        SerializedProperty entry = entries.GetArrayElementAtIndex(entries.arraySize - 1);
        entry.FindPropertyRelative("item").objectReferenceValue = item;
        entry.FindPropertyRelative("weight").intValue = weight;
        entry.FindPropertyRelative("minAmount").intValue = min;
        entry.FindPropertyRelative("maxAmount").intValue = max;
        so.ApplyModifiedPropertiesWithoutUndo();
        EditorUtility.SetDirty(asset);
        return 1;
    }
}
