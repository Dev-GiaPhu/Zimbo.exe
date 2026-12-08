#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using UnityEngine.Tilemaps;
using Object = UnityEngine.Object;
using Random = System.Random;

/// <summary>
/// "Xưởng" đồ vật kiểu Blockbench cho Zimbo.exe.
///
/// Tạo bằng code (không cần phần mềm ngoài), chạy lại bao nhiêu
/// lần cũng cho cùng kết quả:
/// 1. Ảnh atlas pixel 128x128 (ô 16x16) + vật liệu URP Lit có
///    Emission (để chớp sáng khi trúng đòn).
/// 2. Mesh khối hộp đúng kiểu Blockbench: 16 pixel = 1 đơn vị,
///    mỗi mặt lấy đúng số pixel theo kích thước mặt.
/// 3. Prefab vật chứa Loot: Wooden Crate, Ammo Box, Food Box
///    (phá được), Supply Chest, Medical Cabinet (mở được, có nắp/
///    cửa mở thật).
/// 4. Loot Table: Default, Military, Medical, Food.
/// 5. Gắn Loot cho Container.prefab (mở) và Barrel_blue_1 (phá).
/// 6. Rải đồ vật vào các Chunk prefab ở chỗ trống (nhóm
///    "LootProps", chỉ thêm khi Chunk chưa có nhóm này).
/// 7. Vật liệu hiệu ứng hạt trong Resources/VFX.
/// 8. Bake lại Navigation nếu Scene đang mở có World Navigation.
///
/// Tự chạy một lần khi thiếu sản phẩm. Menu: Tools/Zimbo/Props.
/// </summary>
[InitializeOnLoad]
public static class ZimboPropForge
{
    // ==================================================
    // ĐƯỜNG DẪN
    // ==================================================

    private const string ArtFolder = "Assets/_Project/Art/Props";
    private const string AtlasPath = ArtFolder + "/T_ZimboProps_Atlas.png";
    private const string MaterialPath = ArtFolder + "/M_ZimboProps.mat";
    private const string MeshAssetPath = ArtFolder + "/ZimboPropMeshes.asset";

    private const string PrefabFolder = "Assets/_Project/Prefabs/Props";
    private const string LootFolder = "Assets/_Project/Data/Loot";
    private const string ItemFolder = "Assets/_Project/Data/Items/Definitions";
    private const string ChunkFolder = "Assets/_Project/Prefabs/Chunks";

    private const string VfxTextureFolder = "Assets/_Project/Art/VFX";
    private const string VfxSoftTexturePath = VfxTextureFolder + "/T_ZimboVfx_Soft.png";
    private const string VfxMaterialFolder = "Assets/_Project/Resources/VFX";

    private const string ContainerPrefabPath = "Assets/_Project/Prefabs/Container.prefab";
    private const string BarrelPrefabPath = "Assets/_Project/Prefabs/Barrel_blue_1.prefab";

    private const string LootPropsGroup = "LootProps";
    private const string ResourcePropsGroup = "ResourceProps";
    private const string BuildPrefabFolder = "Assets/_Project/Prefabs/Build";
    private const string BuildCatalogPath = "Assets/_Project/Resources/ZimboBuildCatalog.asset";

    // Đổi khi thay đổi model/atlas để tự dựng lại trong Editor đang mở.
    private const int ForgeVersion = 3;
    private static readonly string SessionKey = "Zimbo.PropForge.Done.v1." + ForgeVersion;
    private const string VersionPrefKey = "Zimbo.PropForge.Version";

    private const int NavObstacleLayer = 7;
    private const int NavGroundLayer = 6;

    private const int AtlasSize = 128;
    private const int Tile = 16;
    private const float PixelsPerUnit = 16f;

    // ==================================================
    // Ô ATLAS
    // ==================================================

    private const int TPlankSide = 0;
    private const int TPlankTop = 1;
    private const int TFrame = 2;
    private const int TMetalGreen = 3;
    private const int TMetalGreenTop = 4;
    private const int TMetalDark = 5;
    private const int TAmmoSide = 6;
    private const int TBrass = 7;
    private const int TWhitePanel = 8;
    private const int TRedCross = 9;
    private const int TCardboardTop = 10;
    private const int TCardboardSide = 11;
    private const int TInterior = 12;
    private const int THandle = 13;
    private const int TBark = 14;
    private const int TLeaves = 15;
    private const int TStone = 16;
    private const int TStoneTop = 17;
    private const int TScrap = 18;
    private const int TRust = 19;
    private const int TPlankWall = 20;
    private const int TIron = 21;

    // ==================================================
    // TỰ CHẠY
    // ==================================================

    static ZimboPropForge()
    {
        if (Application.isBatchMode || SessionState.GetBool(SessionKey, false))
            return;

        EditorApplication.delayCall += AutoForge;
    }

    private static void AutoForge()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode ||
            EditorApplication.isCompiling ||
            EditorApplication.isUpdating)
        {
            // Thử lại ở lần cập nhật sau.
            EditorApplication.delayCall += AutoForge;
            return;
        }

        SessionState.SetBool(SessionKey, true);

        bool outdated =
            EditorPrefs.GetInt(VersionPrefKey + "." + Application.dataPath.GetHashCode(), 0) < ForgeVersion;

        if (!outdated && !NeedsForge())
            return;

        Debug.Log("[Zimbo Props] Tạo đồ vật kiểu Blockbench, Loot Table và rải vào Chunk...");
        ForgeAll(true);
    }

    private static bool NeedsForge()
    {
        foreach (PropSpec spec in GetSpecs())
        {
            if (!File.Exists(GetPrefabPath(spec)))
                return true;
        }

        return
            !File.Exists(LootFolder + "/LT_Default.asset") ||
            !File.Exists(VfxMaterialFolder + "/M_ZimboVfx_Debris.mat");
    }

    [MenuItem("Tools/Zimbo/Props/Tạo lại toàn bộ (model, Loot, rải Chunk)")]
    private static void ForgeAllMenu()
    {
        ForgeAll(true);
    }

    [MenuItem("Tools/Zimbo/Props/Chỉ dựng lại model và prefab")]
    private static void ForgeModelsMenu()
    {
        ForgeAll(false);
    }

    [MenuItem("Tools/Zimbo/Props/Rải lại đồ vật trong mọi Chunk")]
    private static void RescatterMenu()
    {
        if (!EditorUtility.DisplayDialog(
                "Zimbo Props",
                "Xóa nhóm LootProps trong mọi Chunk prefab rồi rải lại?\n\n" +
                "World đã lưu có thể thấy thùng đã phá xuất hiện lại.",
                "Rải lại",
                "Hủy"))
        {
            return;
        }

        Dictionary<string, GameObject> prefabs = LoadPropPrefabs();
        ScatterIntoChunks(prefabs, true);
        TryRebakeNavigation();
    }

    /// <summary>Dùng cho -executeMethod (batch mode).</summary>
    public static void ForgeAllBatch()
    {
        ForgeAll(true);
    }

    private static void ForgeAll(bool includeWorld)
    {
        try
        {
            EnsureFolder(ArtFolder);
            EnsureFolder(PrefabFolder);
            EnsureFolder(LootFolder);
            EnsureFolder(VfxTextureFolder);
            EnsureFolder(VfxMaterialFolder);

            // Item nguyên liệu (gỗ, phế liệu, vải...) phải có trước Loot Table.
            ZimboSurvivalSetupTools.RunSetup();

            Texture2D atlas = CreateAtlas();
            Material material = CreatePropMaterial(atlas);

            Dictionary<string, ZimboLootTable> tables = CreateLootTables();
            Dictionary<string, GameObject> prefabs = CreatePropPrefabs(material, tables);

            CreateVfxMaterials();
            CreateBuildPieces(material);

            if (includeWorld)
            {
                SetupExistingPrefabs(tables);
                ScatterIntoChunks(prefabs, false);
                ScatterResources(prefabs);
            }

            AssetDatabase.SaveAssets();

            EditorPrefs.SetInt(VersionPrefKey + "." + Application.dataPath.GetHashCode(), ForgeVersion);

            if (includeWorld)
                TryRebakeNavigation();

            Debug.Log("[Zimbo Props] Hoàn tất: " + prefabs.Count + " prefab đồ vật trong " + PrefabFolder);
        }
        catch (Exception exception)
        {
            Debug.LogException(exception);
        }
    }

    private static void TryRebakeNavigation()
    {
        if (ZimboWorldNavigationBaker.BakeWithOpenScene())
        {
            Debug.Log(
                "[Zimbo Props] Đã Bake lại Navigation với Scene đang mở. " +
                "Lưu Scene (Ctrl+S) để giữ dữ liệu.");
        }
        else
        {
            Debug.LogWarning(
                "[Zimbo Props] Scene đang mở không có Chunk Manager + World Navigation. " +
                "Mở Scene World rồi chạy Tools/Zimbo/World Navigation Baker > Bake " +
                "để Zombie đi vòng qua các thùng mới.");
        }
    }

    // ==================================================
    // ATLAS PIXEL
    // ==================================================

    private static Texture2D CreateAtlas()
    {
        Texture2D texture = new Texture2D(AtlasSize, AtlasSize, TextureFormat.RGBA32, false);
        Color[] pixels = new Color[AtlasSize * AtlasSize];

        for (int i = 0; i < pixels.Length; i++)
            pixels[i] = new Color(1f, 0f, 1f, 1f);

        Random random = new Random(1337);

        Color wood = Hex(0x9C6B3A);
        Color woodDark = Hex(0x6B4423);
        Color woodLight = Hex(0xB98950);
        Color olive = Hex(0x55663A);
        Color oliveDark = Hex(0x3A4728);
        Color oliveLight = Hex(0x6E8049);
        Color steel = Hex(0x2E3329);
        Color brass = Hex(0xD9A441);
        Color white = Hex(0xDCE2DD);
        Color red = Hex(0xC23B32);
        Color cardboard = Hex(0xB88B5A);
        Color tape = Hex(0xD9C08A);

        // 0. Ván gỗ mặt bên: 4 tấm ngang, đinh ở hai đầu.
        PaintTile(pixels, TPlankSide, random, (x, y, r) =>
        {
            int plank = y / 4;
            Color baseColor = plank % 2 == 0 ? wood : Color.Lerp(wood, woodLight, 0.35f);

            if (y % 4 == 0)
                return woodDark;

            Color c = Noise(baseColor, r, 0.06f);

            // Vân gỗ ngang.
            if (r.NextDouble() < 0.08)
                c = Color.Lerp(c, woodDark, 0.4f);

            if ((x == 1 || x == 14) && y % 4 == 2)
                return Hex(0x3B3B3B);

            return c;
        });

        // 1. Ván gỗ mặt trên: 4 tấm dọc.
        PaintTile(pixels, TPlankTop, random, (x, y, r) =>
        {
            int plank = x / 4;
            Color baseColor = plank % 2 == 0 ? Color.Lerp(wood, woodLight, 0.2f) : wood;

            if (x % 4 == 0)
                return woodDark;

            Color c = Noise(baseColor, r, 0.06f);

            if (r.NextDouble() < 0.08)
                c = Color.Lerp(c, woodDark, 0.4f);

            return c;
        });

        // 2. Khung gỗ sẫm.
        PaintTile(pixels, TFrame, random, (x, y, r) =>
        {
            Color c = Noise(woodDark, r, 0.07f);

            if (x == 0 || y == 15)
                c = Color.Lerp(c, woodLight, 0.35f);

            if (x == 15 || y == 0)
                c = Color.Lerp(c, Color.black, 0.25f);

            return c;
        });

        // 3. Kim loại xanh quân đội: viền, đinh tán, đường nối.
        PaintTile(pixels, TMetalGreen, random, (x, y, r) =>
        {
            Color c = Noise(olive, r, 0.04f);

            if (x == 0 || y == 0 || x == 15 || y == 15)
                c = oliveDark;
            else if (y == 8)
                c = Color.Lerp(olive, oliveDark, 0.6f);
            else if (y == 9)
                c = Color.Lerp(olive, oliveLight, 0.5f);

            if ((x == 2 || x == 13) && (y == 2 || y == 13))
                c = oliveLight;

            return c;
        });

        // 4. Nắp kim loại xanh có ngôi sao sơn trắng.
        bool[,] star = BuildStar();

        PaintTile(pixels, TMetalGreenTop, random, (x, y, r) =>
        {
            Color c = Noise(olive, r, 0.04f);

            if (x == 0 || y == 0 || x == 15 || y == 15)
                return oliveDark;

            if (star[x, y])
                return Noise(Hex(0xC9CDB8), r, 0.03f);

            return c;
        });

        // 5. Kim loại sẫm.
        PaintTile(pixels, TMetalDark, random, (x, y, r) =>
        {
            Color c = Noise(steel, r, 0.05f);

            if (y == 15 || x == 0)
                c = Color.Lerp(c, Color.white, 0.12f);

            return c;
        });

        // 6. Hộp đạn: dải vàng, chữ giả.
        PaintTile(pixels, TAmmoSide, random, (x, y, r) =>
        {
            if (x == 0 || y == 0 || x == 15 || y == 15)
                return oliveDark;

            if (y >= 6 && y <= 8)
                return Noise(Hex(0xE0B33A), r, 0.04f);

            // "Chữ" sơn đen dưới dải vàng.
            if (y == 3 && x >= 3 && x <= 12 && x % 3 != 2)
                return Hex(0x1E2416);

            if (y == 11 && x >= 5 && x <= 10 && x % 2 == 0)
                return Hex(0x1E2416);

            return Noise(olive, r, 0.04f);
        });

        // 7. Đồng thau.
        PaintTile(pixels, TBrass, random, (x, y, r) =>
        {
            Color c = Noise(brass, r, 0.05f);

            if (y >= 12 || x <= 2)
                c = Color.Lerp(c, Color.white, 0.25f);

            if (y <= 2)
                c = Color.Lerp(c, Color.black, 0.25f);

            return c;
        });

        // 8. Tấm trắng (tủ y tế).
        PaintTile(pixels, TWhitePanel, random, (x, y, r) =>
        {
            if (x == 0 || y == 0 || x == 15 || y == 15)
                return Hex(0xA9B0AB);

            return Noise(white, r, 0.025f);
        });

        // 9. Chữ thập đỏ.
        PaintTile(pixels, TRedCross, random, (x, y, r) =>
        {
            if (x == 0 || y == 0 || x == 15 || y == 15)
                return Hex(0xA9B0AB);

            bool vertical = x >= 6 && x <= 9 && y >= 3 && y <= 12;
            bool horizontal = y >= 6 && y <= 9 && x >= 3 && x <= 12;

            if (vertical || horizontal)
                return Noise(red, r, 0.04f);

            return Noise(white, r, 0.025f);
        });

        // 10. Thùng giấy mặt trên: băng dính giữa.
        PaintTile(pixels, TCardboardTop, random, (x, y, r) =>
        {
            if (x >= 6 && x <= 9)
                return Noise(tape, r, 0.03f);

            if (x == 7 || x == 8)
                return cardboard;

            return Noise(cardboard, r, 0.05f);
        });

        // 11. Thùng giấy mặt bên: nhãn đồ hộp.
        PaintTile(pixels, TCardboardSide, random, (x, y, r) =>
        {
            if (y == 15 || y == 0)
                return Color.Lerp(cardboard, Color.black, 0.2f);

            bool label = x >= 3 && x <= 12 && y >= 4 && y <= 11;

            if (label)
            {
                if (x == 3 || x == 12 || y == 4 || y == 11)
                    return Hex(0x8C2B22);

                // Hình lon đồ hộp.
                bool can = x >= 6 && x <= 9 && y >= 5 && y <= 10;

                if (can)
                    return y == 5 || y == 10 ? Hex(0x9A9A9A) : Hex(0xE7E2CF);

                return Noise(red, r, 0.04f);
            }

            return Noise(cardboard, r, 0.05f);
        });

        // 12. Bên trong tối.
        PaintTile(pixels, TInterior, random, (x, y, r) =>
            Noise(Hex(0x161310), r, 0.04f));

        // 13. Tay cầm đen.
        PaintTile(pixels, THandle, random, (x, y, r) =>
        {
            Color c = Noise(Hex(0x202020), r, 0.04f);

            if (y >= 12)
                c = Color.Lerp(c, Color.white, 0.15f);

            return c;
        });

        // 14. Vỏ cây: sọc dọc nâu sẫm.
        PaintTile(pixels, TBark, random, (x, y, r) =>
        {
            Color c = Noise(Hex(0x5E3B22), r, 0.07f);

            if (x % 4 == 1 || (x % 4 == 2 && r.NextDouble() < 0.4))
                c = Color.Lerp(c, Hex(0x3A2414), 0.6f);

            return c;
        });

        // 15. Lá cây: xanh nhiều sắc, đốm sáng.
        PaintTile(pixels, TLeaves, random, (x, y, r) =>
        {
            double roll = r.NextDouble();
            Color c = Noise(Hex(0x3F7A2E), r, 0.08f);

            if (roll < 0.18)
                c = Hex(0x5FA03E);
            else if (roll < 0.32)
                c = Hex(0x2C5A20);

            return c;
        });

        // 16. Đá mặt bên: xám có vết nứt.
        PaintTile(pixels, TStone, random, (x, y, r) =>
        {
            Color c = Noise(Hex(0x7A7A74), r, 0.08f);

            if ((x + y * 3) % 13 == 0 || (x * 5 - y) % 17 == 0)
                c = Hex(0x55554F);

            return c;
        });

        // 17. Đá mặt trên: sáng hơn, rêu lấm tấm.
        PaintTile(pixels, TStoneTop, random, (x, y, r) =>
        {
            Color c = Noise(Hex(0x8E8E86), r, 0.07f);

            if (r.NextDouble() < 0.07)
                c = Hex(0x5E7A3A);

            return c;
        });

        // 18. Kim loại phế liệu: thép xám có đinh tán.
        PaintTile(pixels, TScrap, random, (x, y, r) =>
        {
            Color c = Noise(Hex(0x8C969A), r, 0.06f);

            if (y == 0 || y == 15 || x == 0 || x == 15)
                c = Hex(0x5A6266);

            if ((x == 2 || x == 13) && (y == 2 || y == 13))
                c = Hex(0xD9D9C8);

            return c;
        });

        // 19. Gỉ sét.
        PaintTile(pixels, TRust, random, (x, y, r) =>
        {
            Color c = Noise(Hex(0x9A5A2E), r, 0.1f);

            if (r.NextDouble() < 0.2)
                c = Hex(0x6E3A1A);

            return c;
        });

        // 20. Vách ván đứng (tường xây).
        PaintTile(pixels, TPlankWall, random, (x, y, r) =>
        {
            Color baseColor = (x / 4) % 2 == 0 ? wood : Color.Lerp(wood, woodLight, 0.3f);

            if (x % 4 == 0)
                return woodDark;

            Color c = Noise(baseColor, r, 0.06f);

            if ((y == 2 || y == 13) && x % 4 == 2)
                return Hex(0x3B3B3B);

            return c;
        });

        // 21. Thép gia cố tối.
        PaintTile(pixels, TIron, random, (x, y, r) =>
        {
            Color c = Noise(Hex(0x3E4448), r, 0.05f);

            if (y % 8 == 0)
                c = Hex(0x2A2E30);

            if (x % 8 == 3 && y % 8 == 4)
                c = Hex(0xB8B8A8);

            return c;
        });

        texture.SetPixels(pixels);
        texture.Apply();

        File.WriteAllBytes(AtlasPath, texture.EncodeToPNG());
        Object.DestroyImmediate(texture);

        AssetDatabase.ImportAsset(AtlasPath, ImportAssetOptions.ForceSynchronousImport);

        TextureImporter importer = (TextureImporter)AssetImporter.GetAtPath(AtlasPath);
        importer.textureType = TextureImporterType.Default;
        importer.filterMode = FilterMode.Point;
        importer.mipmapEnabled = false;
        importer.textureCompression = TextureImporterCompression.Uncompressed;
        importer.wrapMode = TextureWrapMode.Clamp;
        importer.sRGBTexture = true;
        importer.alphaIsTransparency = false;
        importer.SaveAndReimport();

        return AssetDatabase.LoadAssetAtPath<Texture2D>(AtlasPath);
    }

    private static void PaintTile(
        Color[] pixels,
        int tile,
        Random random,
        Func<int, int, Random, Color> paint)
    {
        int column = tile % (AtlasSize / Tile);
        int row = tile / (AtlasSize / Tile);

        for (int y = 0; y < Tile; y++)
        {
            for (int x = 0; x < Tile; x++)
            {
                // y = 0 là hàng dưới cùng của ô (theo UV).
                int px = column * Tile + x;
                int py = AtlasSize - (row + 1) * Tile + y;

                Color c = paint(x, y, random);
                c.a = 1f;
                pixels[py * AtlasSize + px] = c;
            }
        }
    }

    private static bool[,] BuildStar()
    {
        string[] rows =
        {
            "................",
            "................",
            "................",
            ".......##.......",
            ".......##.......",
            "......####......",
            "..############..",
            "....########....",
            ".....######.....",
            ".....##..##.....",
            "....##....##....",
            "................",
            "................",
            "................",
            "................",
            "................"
        };

        bool[,] mask = new bool[Tile, Tile];

        for (int r = 0; r < Tile; r++)
        {
            for (int x = 0; x < Tile; x++)
                mask[x, Tile - 1 - r] = rows[r][x] == '#';
        }

        return mask;
    }

    private static Color Noise(Color color, Random random, float amount)
    {
        float n = ((float)random.NextDouble() * 2f - 1f) * amount;
        return new Color(
            Mathf.Clamp01(color.r + n),
            Mathf.Clamp01(color.g + n),
            Mathf.Clamp01(color.b + n),
            1f);
    }

    private static Color Hex(int rgb)
    {
        return new Color(
            ((rgb >> 16) & 0xFF) / 255f,
            ((rgb >> 8) & 0xFF) / 255f,
            (rgb & 0xFF) / 255f,
            1f);
    }

    // ==================================================
    // VẬT LIỆU
    // ==================================================

    private static Material CreatePropMaterial(Texture2D atlas)
    {
        Material material = AssetDatabase.LoadAssetAtPath<Material>(MaterialPath);

        Shader shader =
            Shader.Find("Universal Render Pipeline/Lit") ??
            Shader.Find("Standard");

        if (!material)
        {
            material = new Material(shader) { name = "M_ZimboProps" };
            AssetDatabase.CreateAsset(material, MaterialPath);
        }
        else if (material.shader != shader)
        {
            material.shader = shader;
        }

        material.SetTexture("_BaseMap", atlas);
        material.SetTexture("_MainTex", atlas);
        material.SetColor("_BaseColor", Color.white);
        material.SetFloat("_Smoothness", 0.08f);
        material.SetFloat("_Metallic", 0f);
        material.SetFloat("_SpecularHighlights", 0f);
        material.EnableKeyword("_SPECULARHIGHLIGHTS_OFF");

        // Emission bật sẵn (màu đen) để ZimboHitFlash chớp sáng
        // qua MaterialPropertyBlock.
        material.EnableKeyword("_EMISSION");
        material.SetColor("_EmissionColor", Color.black);
        material.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None;

        material.enableInstancing = true;

        EditorUtility.SetDirty(material);

        return material;
    }

    private static void CreateVfxMaterials()
    {
        Texture2D soft = ZimboVfx.GetSoftTexture();

        File.WriteAllBytes(VfxSoftTexturePath, soft.EncodeToPNG());
        AssetDatabase.ImportAsset(VfxSoftTexturePath, ImportAssetOptions.ForceSynchronousImport);

        TextureImporter importer = (TextureImporter)AssetImporter.GetAtPath(VfxSoftTexturePath);
        importer.textureType = TextureImporterType.Default;
        importer.alphaSource = TextureImporterAlphaSource.FromInput;
        importer.alphaIsTransparency = true;
        importer.mipmapEnabled = false;
        importer.wrapMode = TextureWrapMode.Clamp;
        importer.filterMode = FilterMode.Bilinear;
        importer.SaveAndReimport();

        Texture2D softAsset = AssetDatabase.LoadAssetAtPath<Texture2D>(VfxSoftTexturePath);

        SaveVfxMaterial(ZimboVfx.CreateParticleMaterial(false, null), "M_ZimboVfx_Debris");
        SaveVfxMaterial(ZimboVfx.CreateParticleMaterial(true, softAsset), "M_ZimboVfx_Soft");
    }

    private static void SaveVfxMaterial(Material created, string name)
    {
        string path = VfxMaterialFolder + "/" + name + ".mat";
        Material existing = AssetDatabase.LoadAssetAtPath<Material>(path);

        if (existing)
        {
            existing.shader = created.shader;
            existing.CopyPropertiesFromMaterial(created);
            existing.shaderKeywords = created.shaderKeywords;
            existing.renderQueue = created.renderQueue;
            Object.DestroyImmediate(created);
            EditorUtility.SetDirty(existing);
            return;
        }

        created.name = name;
        AssetDatabase.CreateAsset(created, path);
    }

    // ==================================================
    // MÔ TẢ MODEL KHỐI (BLOCKBENCH)
    // ==================================================

    /// <summary>Một khối hộp, toạ độ theo pixel (16 = 1 đơn vị).</summary>
    private sealed class Cube
    {
        public Vector3 From;
        public Vector3 To;

        // Ô atlas cho từng mặt: +X, -X, +Y, -Y, +Z, -Z.
        public int[] Faces;

        public Vector3 RotationAxis;
        public float RotationAngle;
        public Vector3 RotationOrigin;

        public Cube(Vector3 from, Vector3 to, int all)
            : this(from, to, all, all, all)
        {
        }

        public Cube(Vector3 from, Vector3 to, int sides, int top, int bottom)
        {
            From = Vector3.Min(from, to);
            To = Vector3.Max(from, to);
            Faces = new[] { sides, sides, top, bottom, sides, sides };
        }

        public Cube Front(int tile)
        {
            Faces[5] = tile;
            return this;
        }

        public Cube Rotate(Vector3 axis, float angle, Vector3 origin)
        {
            RotationAxis = axis;
            RotationAngle = angle;
            RotationOrigin = origin;
            return this;
        }

        public Cube Clone()
        {
            Cube copy = new Cube(From, To, 0)
            {
                Faces = (int[])Faces.Clone(),
                RotationAxis = RotationAxis,
                RotationAngle = RotationAngle,
                RotationOrigin = RotationOrigin
            };

            return copy;
        }
    }

    private sealed class PropSpec
    {
        public string Id;
        public string DisplayName;
        public ZimboLootContainer.AccessMode Access;
        public string Table;
        public float Health;
        public ZimboImpactSurfaceType Surface;
        public Color[] Debris;
        public int DebrisCount;
        public float Shake;

        // Tỉ lệ xuất hiện khi rải vào Chunk.
        public int ScatterWeight;

        // Tài nguyên khai thác: tự mọc lại sau số phút này (0 = không).
        public float RespawnMinutes;

        public List<Cube> Body = new List<Cube>();

        // Chỉ vật chứa mở được: nắp/cửa đóng và mở.
        public List<Cube> Closed = new List<Cube>();
        public List<Cube> Opened = new List<Cube>();
    }

    private static List<PropSpec> cachedSpecs;

    private static List<PropSpec> GetSpecs()
    {
        if (cachedSpecs != null)
            return cachedSpecs;

        cachedSpecs = new List<PropSpec>
        {
            BuildWoodenCrate(),
            BuildAmmoBox(),
            BuildFoodBox(),
            BuildSupplyChest(),
            BuildMedicalCabinet(),
            BuildRock(),
            BuildScrapPile()
        };

        return cachedSpecs;
    }

    private static PropSpec BuildWoodenCrate()
    {
        PropSpec spec = new PropSpec
        {
            Id = "WoodenCrate",
            DisplayName = "Wooden Crate",
            Access = ZimboLootContainer.AccessMode.Break,
            Table = "Default",
            Health = 25f,
            Surface = ZimboImpactSurfaceType.Wood,
            Debris = new[] { Hex(0x9C6B3A), Hex(0x6B4423), Hex(0xB98950) },
            DebrisCount = 18,
            Shake = 0.3f,
            ScatterWeight = 40
        };

        List<Cube> c = spec.Body;

        // Thân thùng.
        c.Add(new Cube(V(-6.5f, 0.5f, -6.5f), V(6.5f, 13.5f, 6.5f), TPlankSide, TPlankTop, TFrame));

        // 4 trụ góc.
        foreach (float x in new[] { -7f, 5f })
        {
            foreach (float z in new[] { -7f, 5f })
                c.Add(new Cube(V(x, 0f, z), V(x + 2f, 14f, z + 2f), TFrame));
        }

        // Viền trên và dưới.
        foreach (float y in new[] { 0f, 12f })
        {
            c.Add(new Cube(V(-5f, y, -7f), V(5f, y + 2f, -5f), TFrame));
            c.Add(new Cube(V(-5f, y, 5f), V(5f, y + 2f, 7f), TFrame));
            c.Add(new Cube(V(-7f, y, -5f), V(-5f, y + 2f, 5f), TFrame));
            c.Add(new Cube(V(5f, y, -5f), V(7f, y + 2f, 5f), TFrame));
        }

        // Thanh chéo trước và sau.
        c.Add(new Cube(V(-6.5f, 6f, -7f), V(6.5f, 8f, -6.6f), TFrame)
            .Rotate(Vector3.forward, 45f, V(0f, 7f, -6.8f)));

        c.Add(new Cube(V(-6.5f, 6f, 6.6f), V(6.5f, 8f, 7f), TFrame)
            .Rotate(Vector3.forward, -45f, V(0f, 7f, 6.8f)));

        // Thanh chéo hai bên.
        c.Add(new Cube(V(-7f, 6f, -6.5f), V(-6.6f, 8f, 6.5f), TFrame)
            .Rotate(Vector3.right, 45f, V(-6.8f, 7f, 0f)));

        c.Add(new Cube(V(6.6f, 6f, -6.5f), V(7f, 8f, 6.5f), TFrame)
            .Rotate(Vector3.right, -45f, V(6.8f, 7f, 0f)));

        return spec;
    }

    private static PropSpec BuildAmmoBox()
    {
        PropSpec spec = new PropSpec
        {
            Id = "AmmoBox",
            DisplayName = "Ammo Box",
            Access = ZimboLootContainer.AccessMode.Break,
            Table = "Military",
            Health = 15f,
            Surface = ZimboImpactSurfaceType.Metal,
            Debris = new[] { Hex(0x55663A), Hex(0x3A4728), Hex(0xE0B33A) },
            DebrisCount = 14,
            Shake = 0.25f,
            ScatterWeight = 14
        };

        List<Cube> c = spec.Body;

        c.Add(new Cube(V(-7f, 0f, -4f), V(7f, 7f, 4f), TAmmoSide, TMetalGreen, TMetalDark));
        c.Add(new Cube(V(-7.4f, 7f, -4.4f), V(7.4f, 8.6f, 4.4f), TMetalDark));

        // Chốt đồng hai bên nắp.
        c.Add(new Cube(V(-5f, 4.5f, -4.6f), V(-3.5f, 7.6f, -4f), TBrass));
        c.Add(new Cube(V(3.5f, 4.5f, -4.6f), V(5f, 7.6f, -4f), TBrass));

        // Tay cầm.
        c.Add(new Cube(V(-2.5f, 8.6f, -0.6f), V(2.5f, 9.6f, 0.6f), THandle));
        c.Add(new Cube(V(-2.5f, 8.6f, -0.6f), V(-1.5f, 9.6f, 0.6f), THandle));

        // Chân đế.
        c.Add(new Cube(V(-7.2f, 0f, -4.2f), V(7.2f, 0.8f, 4.2f), TMetalDark));

        return spec;
    }

    private static PropSpec BuildFoodBox()
    {
        PropSpec spec = new PropSpec
        {
            Id = "FoodBox",
            DisplayName = "Food Box",
            Access = ZimboLootContainer.AccessMode.Break,
            Table = "Food",
            Health = 10f,
            Surface = ZimboImpactSurfaceType.Wood,
            Debris = new[] { Hex(0xB88B5A), Hex(0xD9C08A), Hex(0xC23B32) },
            DebrisCount = 12,
            Shake = 0.18f,
            ScatterWeight = 22
        };

        List<Cube> c = spec.Body;

        c.Add(new Cube(V(-5.5f, 0f, -4.5f), V(5.5f, 8f, 4.5f), TCardboardSide, TCardboardTop, TCardboardTop));

        // Nắp giấy hơi vểnh.
        c.Add(new Cube(V(-5.5f, 8f, -4.5f), V(5.5f, 8.4f, -0.2f), TCardboardTop)
            .Rotate(Vector3.right, -8f, V(0f, 8f, -0.2f)));

        c.Add(new Cube(V(-5.5f, 8f, 0.2f), V(5.5f, 8.4f, 4.5f), TCardboardTop)
            .Rotate(Vector3.right, 6f, V(0f, 8f, 0.2f)));

        return spec;
    }

    private static PropSpec BuildSupplyChest()
    {
        PropSpec spec = new PropSpec
        {
            Id = "SupplyChest",
            DisplayName = "Supply Chest",
            Access = ZimboLootContainer.AccessMode.Open,
            Table = "Military",
            Health = 60f,
            Surface = ZimboImpactSurfaceType.Metal,
            Debris = new[] { Hex(0x55663A), Hex(0x3A4728), Hex(0xD9A441) },
            DebrisCount = 20,
            Shake = 0.3f,
            ScatterWeight = 10
        };

        // Thân: mặt trên là lòng hòm tối (thấy khi mở nắp).
        spec.Body.Add(new Cube(V(-8f, 0f, -5f), V(8f, 8f, 5f), TMetalGreen, TInterior, TMetalDark));

        // Đai đáy, đai dọc, khóa.
        spec.Body.Add(new Cube(V(-8.3f, 0f, -5.3f), V(8.3f, 1.5f, 5.3f), TMetalDark));
        spec.Body.Add(new Cube(V(-6f, 0f, -5.4f), V(-4.5f, 8f, -5f), TMetalDark));
        spec.Body.Add(new Cube(V(4.5f, 0f, -5.4f), V(6f, 8f, -5f), TMetalDark));
        spec.Body.Add(new Cube(V(-1f, 5f, -5.6f), V(1f, 7.6f, -5f), TBrass));

        // Tay cầm hai bên.
        spec.Body.Add(new Cube(V(-8.8f, 4f, -1.5f), V(-8f, 5f, 1.5f), THandle));
        spec.Body.Add(new Cube(V(8f, 4f, -1.5f), V(8.8f, 5f, 1.5f), THandle));

        // Nắp.
        List<Cube> lid = new List<Cube>
        {
            new Cube(V(-8.3f, 8f, -5.3f), V(8.3f, 11f, 5.3f), TMetalGreen, TMetalGreenTop, TInterior),
            new Cube(V(-6f, 8f, -5.6f), V(-4.5f, 11.3f, 5.6f), TMetalDark),
            new Cube(V(4.5f, 8f, -5.6f), V(6f, 11.3f, 5.6f), TMetalDark),
            new Cube(V(-1f, 7.6f, -5.7f), V(1f, 9.5f, -5.3f), TBrass)
        };

        spec.Closed.AddRange(lid);

        // Nắp mở: xoay quanh bản lề phía sau.
        Vector3 hinge = V(0f, 8f, 5.3f);

        foreach (Cube cube in lid)
            spec.Opened.Add(cube.Clone().Rotate(Vector3.right, 105f, hinge));

        return spec;
    }

    private static PropSpec BuildMedicalCabinet()
    {
        PropSpec spec = new PropSpec
        {
            Id = "MedicalCabinet",
            DisplayName = "Medical Cabinet",
            Access = ZimboLootContainer.AccessMode.Open,
            Table = "Medical",
            Health = 40f,
            Surface = ZimboImpactSurfaceType.Metal,
            Debris = new[] { Hex(0xDCE2DD), Hex(0xC23B32), Hex(0xA9B0AB) },
            DebrisCount = 16,
            Shake = 0.25f,
            ScatterWeight = 14
        };

        // Thân: mặt trước tối (lòng tủ, thấy khi mở cửa).
        spec.Body.Add(new Cube(V(-6f, 1f, -4f), V(6f, 17f, 4f), TWhitePanel).Front(TInterior));

        // Kệ bên trong (nhô nhẹ ra mặt trước để thấy khi mở cửa).
        spec.Body.Add(new Cube(V(-5.5f, 6f, -4.2f), V(5.5f, 6.6f, -3.6f), TWhitePanel));
        spec.Body.Add(new Cube(V(-5.5f, 11f, -4.2f), V(5.5f, 11.6f, -3.6f), TWhitePanel));

        // Chân tủ.
        foreach (float x in new[] { -6f, 4.5f })
        {
            foreach (float z in new[] { -4f, 2.5f })
                spec.Body.Add(new Cube(V(x, 0f, z), V(x + 1.5f, 1f, z + 1.5f), TMetalDark));
        }

        // Mái hắt.
        spec.Body.Add(new Cube(V(-6.5f, 17f, -4.5f), V(6.5f, 18f, 4.5f), TWhitePanel));

        List<Cube> door = new List<Cube>
        {
            new Cube(V(-5.8f, 1.5f, -4.6f), V(5.8f, 16.5f, -4f), TWhitePanel).Front(TRedCross),
            new Cube(V(3.6f, 8f, -5.2f), V(4.6f, 10.5f, -4.6f), TMetalDark)
        };

        spec.Closed.AddRange(door);

        // Cửa mở: xoay quanh bản lề bên trái.
        Vector3 hinge = V(-5.8f, 0f, -4.3f);

        foreach (Cube cube in door)
            spec.Opened.Add(cube.Clone().Rotate(Vector3.up, 100f, hinge));

        return spec;
    }

    private static Vector3 V(float x, float y, float z)
    {
        return new Vector3(x, y, z);
    }

    // ==================================================
    // DỰNG MESH
    // ==================================================

    private static readonly Vector3[] FaceNormals =
    {
        Vector3.right, Vector3.left, Vector3.up, Vector3.down, Vector3.forward, Vector3.back
    };

    private static Mesh BuildMesh(string name, List<Cube> cubes, Mesh target)
    {
        List<Vector3> vertices = new List<Vector3>();
        List<Vector3> normals = new List<Vector3>();
        List<Vector2> uvs = new List<Vector2>();
        List<int> triangles = new List<int>();

        foreach (Cube cube in cubes)
        {
            Quaternion rotation = Mathf.Approximately(cube.RotationAngle, 0f)
                ? Quaternion.identity
                : Quaternion.AngleAxis(cube.RotationAngle, cube.RotationAxis);

            Vector3 m = cube.From;
            Vector3 s = cube.To - cube.From;

            for (int face = 0; face < 6; face++)
            {
                GetFace(face, m, s, out Vector3 origin, out Vector3 u, out Vector3 v, out float width, out float height);

                int start = vertices.Count;

                Vector3[] corners =
                {
                    origin,
                    origin + v,
                    origin + u + v,
                    origin + u
                };

                foreach (Vector3 corner in corners)
                {
                    Vector3 p = rotation * (corner - cube.RotationOrigin) + cube.RotationOrigin;
                    vertices.Add(p / PixelsPerUnit);
                    normals.Add(rotation * FaceNormals[face]);
                }

                AddFaceUv(uvs, cube.Faces[face], width, height);

                triangles.Add(start);
                triangles.Add(start + 1);
                triangles.Add(start + 2);
                triangles.Add(start);
                triangles.Add(start + 2);
                triangles.Add(start + 3);
            }
        }

        Mesh mesh = target ? target : new Mesh();
        mesh.Clear();
        mesh.name = name;
        mesh.SetVertices(vertices);
        mesh.SetNormals(normals);
        mesh.SetUVs(0, uvs);
        mesh.SetTriangles(triangles, 0);
        mesh.RecalculateBounds();
        mesh.RecalculateTangents();

        return mesh;
    }

    /// <summary>
    /// Mặt hộp: gốc + hai trục u (sang phải), v (lên trên) khi
    /// nhìn từ ngoài vào. Unity: tam giác (a,b,c) hướng về
    /// cross(b-a, c-a), nên chọn u, v sao cho cross(v, u) = pháp tuyến.
    /// </summary>
    private static void GetFace(
        int face,
        Vector3 m,
        Vector3 s,
        out Vector3 origin,
        out Vector3 u,
        out Vector3 v,
        out float width,
        out float height)
    {
        Vector3 max = m + s;

        switch (face)
        {
            case 0: // +X
                origin = new Vector3(max.x, m.y, m.z);
                u = new Vector3(0f, 0f, s.z);
                v = new Vector3(0f, s.y, 0f);
                width = s.z;
                height = s.y;
                break;

            case 1: // -X
                origin = new Vector3(m.x, m.y, max.z);
                u = new Vector3(0f, 0f, -s.z);
                v = new Vector3(0f, s.y, 0f);
                width = s.z;
                height = s.y;
                break;

            case 2: // +Y
                origin = new Vector3(m.x, max.y, m.z);
                u = new Vector3(s.x, 0f, 0f);
                v = new Vector3(0f, 0f, s.z);
                width = s.x;
                height = s.z;
                break;

            case 3: // -Y
                origin = new Vector3(m.x, m.y, max.z);
                u = new Vector3(s.x, 0f, 0f);
                v = new Vector3(0f, 0f, -s.z);
                width = s.x;
                height = s.z;
                break;

            case 4: // +Z
                origin = new Vector3(max.x, m.y, max.z);
                u = new Vector3(-s.x, 0f, 0f);
                v = new Vector3(0f, s.y, 0f);
                width = s.x;
                height = s.y;
                break;

            default: // -Z
                origin = new Vector3(m.x, m.y, m.z);
                u = new Vector3(s.x, 0f, 0f);
                v = new Vector3(0f, s.y, 0f);
                width = s.x;
                height = s.y;
                break;
        }
    }

    /// <summary>
    /// UV kiểu Blockbench: mặt nhỏ hơn 16 pixel lấy đúng số pixel
    /// tương ứng (mật độ điểm ảnh đều), mặt lớn hơn kéo cả ô.
    /// </summary>
    private static void AddFaceUv(List<Vector2> uvs, int tile, float width, float height)
    {
        int columns = AtlasSize / Tile;
        int column = tile % columns;
        int row = tile / columns;

        float texel = 1f / AtlasSize;
        float inset = texel * 0.02f;

        float u0 = column * Tile * texel + inset;
        float v0 = 1f - (row + 1) * Tile * texel + inset;

        float w = Mathf.Clamp(width, 1f, Tile) * texel - inset * 2f;
        float h = Mathf.Clamp(height, 1f, Tile) * texel - inset * 2f;

        uvs.Add(new Vector2(u0, v0));
        uvs.Add(new Vector2(u0, v0 + h));
        uvs.Add(new Vector2(u0 + w, v0 + h));
        uvs.Add(new Vector2(u0 + w, v0));
    }

    // ==================================================
    // PREFAB
    // ==================================================

    private static string GetPrefabPath(PropSpec spec)
    {
        return PrefabFolder + "/PF_Prop_" + spec.Id + ".prefab";
    }

    private static Dictionary<string, GameObject> CreatePropPrefabs(
        Material material,
        Dictionary<string, ZimboLootTable> tables)
    {
        Dictionary<string, Mesh> existingMeshes = new Dictionary<string, Mesh>();

        bool meshAssetExists = File.Exists(MeshAssetPath);

        if (meshAssetExists)
        {
            foreach (Object asset in AssetDatabase.LoadAllAssetsAtPath(MeshAssetPath))
            {
                if (asset is Mesh mesh)
                    existingMeshes[mesh.name] = mesh;
            }
        }

        // Asset chứa: một Mesh gốc (rỗng) + các Mesh con.
        if (!meshAssetExists)
        {
            Mesh rootMesh = new Mesh { name = "ZimboPropMeshes" };
            AssetDatabase.CreateAsset(rootMesh, MeshAssetPath);
            existingMeshes[rootMesh.name] = rootMesh;
        }

        Dictionary<string, GameObject> result = new Dictionary<string, GameObject>();

        // Dựng prefab trong Scene xem trước: không làm bẩn Scene đang mở.
        Scene preview = EditorSceneManager.NewPreviewScene();

        try
        {
            foreach (PropSpec spec in GetSpecs())
            {
                Mesh body = GetOrBuildMesh(spec.Id + "_Body", spec.Body, existingMeshes);
                Mesh closed = spec.Closed.Count > 0 ? GetOrBuildMesh(spec.Id + "_Closed", spec.Closed, existingMeshes) : null;
                Mesh opened = spec.Opened.Count > 0 ? GetOrBuildMesh(spec.Id + "_Opened", spec.Opened, existingMeshes) : null;

                tables.TryGetValue(spec.Table, out ZimboLootTable table);

                GameObject prefab = BuildPrefab(spec, material, body, closed, opened, table, preview);
                result[spec.Id] = prefab;
            }
        }
        finally
        {
            EditorSceneManager.ClosePreviewScene(preview);
        }

        AssetDatabase.SaveAssets();

        return result;
    }

    private static Mesh GetOrBuildMesh(string name, List<Cube> cubes, Dictionary<string, Mesh> existing)
    {
        if (existing.TryGetValue(name, out Mesh mesh) && mesh)
        {
            BuildMesh(name, cubes, mesh);
            EditorUtility.SetDirty(mesh);
            return mesh;
        }

        mesh = BuildMesh(name, cubes, null);
        AssetDatabase.AddObjectToAsset(mesh, MeshAssetPath);
        existing[name] = mesh;

        return mesh;
    }

    private static GameObject BuildPrefab(
        PropSpec spec,
        Material material,
        Mesh body,
        Mesh closed,
        Mesh opened,
        ZimboLootTable table,
        Scene preview)
    {
        string path = GetPrefabPath(spec);

        // Prefab đã có: chỉ cập nhật Collider (Mesh đã cập nhật tại
        // chỗ). Không tạo lại để giữ nguyên File ID, tránh làm mất
        // vị trí của các bản đặt trong Chunk và chỉnh sửa tay.
        if (File.Exists(path))
            return UpdateExistingPrefab(path, body, closed);

        GameObject root = new GameObject("PF_Prop_" + spec.Id);
        SceneManager.MoveGameObjectToScene(root, preview);

        try
        {
            root.layer = NavObstacleLayer;

            GameObject model = CreateMeshChild(root.transform, "Model", body, material);
            GameObject closedGo = closed ? CreateMeshChild(root.transform, "Closed", closed, material) : null;
            GameObject openedGo = opened ? CreateMeshChild(root.transform, "Opened", opened, material) : null;

            if (openedGo)
                openedGo.SetActive(false);

            // Collider bao thân + phần đóng.
            Bounds bounds = body.bounds;

            if (closed)
                bounds.Encapsulate(closed.bounds);

            BoxCollider collider = root.AddComponent<BoxCollider>();
            collider.center = bounds.center;
            collider.size = bounds.size;

            ZimboImpactSurface surface = root.AddComponent<ZimboImpactSurface>();
            SerializedObject surfaceSo = new SerializedObject(surface);
            SetEnum(surfaceSo, "surfaceType", (int)spec.Surface);
            surfaceSo.ApplyModifiedPropertiesWithoutUndo();

            // Điểm văng Loot: trước mặt, sát đất, ngoài Collider.
            Transform launch = null;

            if (spec.Access != ZimboLootContainer.AccessMode.Break)
            {
                launch = new GameObject("LootLaunchPoint").transform;
                launch.SetParent(root.transform, false);
                launch.localPosition = new Vector3(0f, 0.05f, bounds.min.z - 0.45f);
                launch.gameObject.layer = NavObstacleLayer;
            }

            ZimboLootContainer container = root.AddComponent<ZimboLootContainer>();
            SerializedObject so = new SerializedObject(container);

            SetObject(so, "lootTable", table);
            SetEnum(so, "accessMode", (int)spec.Access);
            SetFloat(so, "maxHealth", spec.Health);
            SetFloat(so, "interactionPadding", Mathf.Max(bounds.extents.x, bounds.extents.z) * 0.5f + 0.2f);
            SetObject(so, "lootLaunchPoint", launch);
            SetFloat(so, "fallbackRingRadius", Mathf.Max(bounds.extents.x, bounds.extents.z) + 0.5f);

            SetObjects(so, "hideWhenOpened", closedGo ? new Object[] { closedGo } : new Object[0]);
            SetObjects(so, "showWhenOpened", openedGo ? new Object[] { openedGo } : new Object[0]);

            SetString(so, "displayName", spec.DisplayName);
            SetColors(so, "debrisColors", spec.Debris);
            SetInt(so, "debrisCount", spec.DebrisCount);
            SetFloat(so, "breakShake", spec.Shake);

            if (spec.RespawnMinutes > 0f)
                SetFloat(so, "respawnMinutes", spec.RespawnMinutes);

            so.ApplyModifiedPropertiesWithoutUndo();

            GameObject saved = PrefabUtility.SaveAsPrefabAsset(root, GetPrefabPath(spec));

            return saved;
        }
        finally
        {
            Object.DestroyImmediate(root);
        }
    }

    private static GameObject UpdateExistingPrefab(string path, Mesh body, Mesh closed)
    {
        GameObject contents = PrefabUtility.LoadPrefabContents(path);

        try
        {
            BoxCollider collider = contents.GetComponent<BoxCollider>();

            if (collider)
            {
                Bounds bounds = body.bounds;

                if (closed)
                    bounds.Encapsulate(closed.bounds);

                collider.center = bounds.center;
                collider.size = bounds.size;
            }

            return PrefabUtility.SaveAsPrefabAsset(contents, path);
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(contents);
        }
    }

    private static GameObject CreateMeshChild(Transform parent, string name, Mesh mesh, Material material)
    {
        GameObject go = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer));
        go.layer = NavObstacleLayer;
        go.transform.SetParent(parent, false);

        go.GetComponent<MeshFilter>().sharedMesh = mesh;

        MeshRenderer renderer = go.GetComponent<MeshRenderer>();
        renderer.sharedMaterial = material;
        renderer.shadowCastingMode = ShadowCastingMode.On;
        renderer.receiveShadows = true;

        return go;
    }

    private static Dictionary<string, GameObject> LoadPropPrefabs()
    {
        Dictionary<string, GameObject> result = new Dictionary<string, GameObject>();

        foreach (PropSpec spec in GetSpecs())
        {
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(GetPrefabPath(spec));

            if (prefab)
                result[spec.Id] = prefab;
        }

        return result;
    }

    // ==================================================
    // LOOT TABLE
    // ==================================================

    private struct LootRow
    {
        public string Item;
        public int Weight;
        public int Min;
        public int Max;

        public LootRow(string item, int weight, int min, int max)
        {
            Item = item;
            Weight = weight;
            Min = min;
            Max = max;
        }
    }

    private static Dictionary<string, ZimboLootTable> CreateLootTables()
    {
        Dictionary<string, ZimboLootTable> tables = new Dictionary<string, ZimboLootTable>();

        tables["Default"] = CreateTable("LT_Default", 12f, 1, 2, true, new[]
        {
            new LootRow("ITM_canned_food", 5, 1, 2),
            new LootRow("ITM_canned_soup", 4, 1, 1),
            new LootRow("ITM_bandage", 4, 1, 2),
            new LootRow("ITM_ammo_box_red", 3, 4, 10),
            new LootRow("ITM_ammo_box_green", 3, 4, 10),
            new LootRow("ITM_ammo_box_blue", 3, 4, 10),
            new LootRow("ITM_rock", 3, 1, 3),
            new LootRow("ITM_bat", 1, 1, 1),
            new LootRow("ITM_pistol", 1, 1, 1)
        });

        tables["Military"] = CreateTable("LT_Military", 0f, 2, 3, true, new[]
        {
            new LootRow("ITM_ammo_box_red", 5, 6, 10),
            new LootRow("ITM_ammo_box_green", 5, 6, 10),
            new LootRow("ITM_ammo_box_blue", 5, 6, 10),
            new LootRow("ITM_ammo_crate_red", 2, 10, 25),
            new LootRow("ITM_ammo_crate_green", 2, 10, 25),
            new LootRow("ITM_ammo_crate_blue", 2, 10, 25),
            new LootRow("ITM_bandage", 2, 1, 2),
            new LootRow("ITM_pistol", 2, 1, 1),
            new LootRow("ITM_shotgun", 1, 1, 1),
            new LootRow("ITM_ak", 1, 1, 1)
        });

        tables["Medical"] = CreateTable("LT_Medical", 5f, 1, 3, true, new[]
        {
            new LootRow("ITM_bandage", 6, 1, 3),
            new LootRow("ITM_first_aid_kit_white", 3, 1, 1),
            new LootRow("ITM_first_aid_kit_red", 2, 1, 1)
        });

        tables["Food"] = CreateTable("LT_Food", 8f, 1, 3, true, new[]
        {
            new LootRow("ITM_canned_food", 5, 1, 2),
            new LootRow("ITM_canned_soup", 4, 1, 2)
        });

        // Tài nguyên khai thác (M5): luôn rơi đồ, không có lượt rỗng.
        tables["Tree"] = CreateTable("LT_Tree", 0f, 1, 1, true, new[]
        {
            new LootRow("ITM_wood", 1, 3, 5)
        });

        tables["Rock"] = CreateTable("LT_Rock", 0f, 1, 2, true, new[]
        {
            new LootRow("ITM_rock", 4, 2, 4),
            new LootRow("ITM_scrap_metal", 1, 1, 1)
        });

        tables["Scrap"] = CreateTable("LT_Scrap", 0f, 1, 2, true, new[]
        {
            new LootRow("ITM_scrap_metal", 4, 2, 3),
            new LootRow("ITM_cloth", 2, 1, 2)
        });

        return tables;
    }

    // ==================================================
    // TÀI NGUYÊN KHAI THÁC (CÂY, ĐÁ, PHẾ LIỆU)
    // ==================================================

    private static PropSpec BuildTree()
    {
        PropSpec spec = new PropSpec
        {
            Id = "ResourceTree",
            DisplayName = "Tree",
            Access = ZimboLootContainer.AccessMode.Break,
            Table = "Tree",
            Health = 45f,
            Surface = ZimboImpactSurfaceType.Wood,
            Debris = new[] { Hex(0x5E3B22), Hex(0x3F7A2E), Hex(0x5FA03E) },
            DebrisCount = 26,
            Shake = 0.35f,
            ScatterWeight = 0,
            RespawnMinutes = 10f
        };

        List<Cube> c = spec.Body;

        // Thân và rễ.
        c.Add(new Cube(V(-2.5f, 0f, -2.5f), V(2.5f, 30f, 2.5f), TBark, TBark, TBark));
        c.Add(new Cube(V(-4f, 0f, -1.5f), V(4f, 3f, 1.5f), TBark));
        c.Add(new Cube(V(-1.5f, 0f, -4f), V(1.5f, 3f, 4f), TBark));

        // Cành.
        c.Add(new Cube(V(2f, 18f, -1f), V(8f, 20f, 1f), TBark).Rotate(Vector3.forward, 25f, V(2f, 19f, 0f)));

        // Tán lá nhiều tầng kiểu khối.
        c.Add(new Cube(V(-10f, 22f, -10f), V(10f, 32f, 10f), TLeaves));
        c.Add(new Cube(V(-7f, 32f, -7f), V(7f, 39f, 7f), TLeaves));
        c.Add(new Cube(V(-3.5f, 39f, -3.5f), V(3.5f, 43f, 3.5f), TLeaves));
        c.Add(new Cube(V(6f, 18f, -5f), V(12f, 25f, 3f), TLeaves));
        c.Add(new Cube(V(-12f, 25f, 2f), V(-6f, 30f, 8f), TLeaves));

        return spec;
    }

    private static PropSpec BuildRock()
    {
        PropSpec spec = new PropSpec
        {
            Id = "ResourceRock",
            DisplayName = "Rock",
            Access = ZimboLootContainer.AccessMode.Break,
            Table = "Rock",
            Health = 60f,
            Surface = ZimboImpactSurfaceType.Stone,
            Debris = new[] { Hex(0x7A7A74), Hex(0x55554F), Hex(0x8E8E86) },
            DebrisCount = 22,
            Shake = 0.4f,
            ScatterWeight = 0,
            RespawnMinutes = 12f
        };

        List<Cube> c = spec.Body;

        c.Add(new Cube(V(-8f, 0f, -6f), V(6f, 9f, 6f), TStone, TStoneTop, TStone));
        c.Add(new Cube(V(-5f, 9f, -4f), V(3f, 13f, 3f), TStone, TStoneTop, TStone));
        c.Add(new Cube(V(4f, 0f, -3f), V(10f, 6f, 4f), TStone, TStoneTop, TStone).Rotate(Vector3.up, 20f, V(7f, 0f, 0f)));
        c.Add(new Cube(V(-11f, 0f, 1f), V(-6f, 4f, 6f), TStone, TStoneTop, TStone));

        return spec;
    }

    private static PropSpec BuildScrapPile()
    {
        PropSpec spec = new PropSpec
        {
            Id = "ResourceScrap",
            DisplayName = "Scrap Pile",
            Access = ZimboLootContainer.AccessMode.Break,
            Table = "Scrap",
            Health = 40f,
            Surface = ZimboImpactSurfaceType.Metal,
            Debris = new[] { Hex(0x8C969A), Hex(0x9A5A2E), Hex(0x5A6266) },
            DebrisCount = 20,
            Shake = 0.35f,
            ScatterWeight = 0,
            RespawnMinutes = 15f
        };

        List<Cube> c = spec.Body;

        c.Add(new Cube(V(-8f, 0f, -6f), V(8f, 4f, 6f), TRust, TScrap, TRust));
        c.Add(new Cube(V(-7f, 4f, -5f), V(5f, 5f, 5f), TScrap).Rotate(Vector3.forward, 18f, V(-1f, 4.5f, 0f)));
        c.Add(new Cube(V(-2f, 4f, -4f), V(7f, 5f, 3f), TRust).Rotate(Vector3.right, -22f, V(2.5f, 4.5f, 0f)));
        c.Add(new Cube(V(-4f, 5f, -1f), V(-1f, 13f, 2f), TScrap).Rotate(Vector3.forward, -15f, V(-2.5f, 5f, 0.5f)));
        c.Add(new Cube(V(3f, 4f, 1f), V(9f, 8f, 5f), TRust, TScrap, TRust));

        return spec;
    }

    private static void ScatterResources(Dictionary<string, GameObject> prefabs)
    {
        if (!Directory.Exists(ChunkFolder))
            return;

        // Cây: dùng prefab cây sẵn có của dự án (đã gắn Loot), không tạo cây khối.
        string[] ids = { "ResourceRock", "ResourceRock", "ResourceScrap" };

        foreach (string path in Directory.GetFiles(ChunkFolder, "*.prefab"))
        {
            string assetPath = path.Replace('\\', '/');
            GameObject contents = PrefabUtility.LoadPrefabContents(assetPath);

            try
            {
                if (contents.transform.Find(ResourcePropsGroup))
                    continue;

                Transform group = new GameObject(ResourcePropsGroup).transform;
                group.SetParent(contents.transform, false);
                group.SetAsLastSibling();

                List<Rect> blocked = CollectObstacles(contents.transform);
                string chunkName = Path.GetFileNameWithoutExtension(assetPath);
                Random random = new Random(StableHash(chunkName) ^ 0x5EED);

                bool connector = chunkName.IndexOf("Connect", StringComparison.OrdinalIgnoreCase) >= 0;
                int count = connector ? random.Next(1, 3) : random.Next(3, 6);
                int placed = 0;

                for (int attempt = 0; attempt < 400 && placed < count; attempt++)
                {
                    string id = ids[random.Next(0, ids.Length)];

                    if (!prefabs.TryGetValue(id, out GameObject prefab) || !prefab)
                        continue;

                    Bounds bounds = GetPrefabBounds(prefab);
                    float radius = Mathf.Min(Mathf.Max(bounds.extents.x, bounds.extents.z), 0.9f) + 0.3f;

                    float x = Lerp(-6.3f, 6.3f, random);
                    float z = Lerp(-6.3f, 6.3f, random);

                    if (Mathf.Abs(x) < 1.8f && Mathf.Abs(z) < 1.8f)
                        continue;

                    Rect footprint = new Rect(x - radius, z - radius, radius * 2f, radius * 2f);

                    if (Overlaps(footprint, blocked))
                        continue;

                    GameObject instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab, group);
                    instance.transform.localPosition = new Vector3(x, 0f, z);
                    instance.transform.localRotation = Quaternion.Euler(0f, random.Next(0, 4) * 90f + Lerp(-20f, 20f, random), 0f);
                    instance.transform.localScale = Vector3.one * Lerp(0.85f, 1.15f, random);
                    instance.name = id + "_" + placed;

                    float gap = radius + 1f;
                    blocked.Add(new Rect(x - gap, z - gap, gap * 2f, gap * 2f));
                    placed++;
                }

                PrefabUtility.SaveAsPrefabAsset(contents, assetPath);
                Debug.Log("[Zimbo Props] " + chunkName + ": đặt " + placed + " tài nguyên khai thác.");
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(contents);
            }
        }
    }

    // ==================================================
    // CÔNG TRÌNH XÂY ĐƯỢC (TƯỜNG, CỔNG)
    // ==================================================

    private sealed class BuildSpec
    {
        public string Id;
        public string DisplayName;
        public string ItemAsset;
        public float Health;
        public bool Gate;
        public List<Cube> Body = new List<Cube>();
        public List<Cube> Closed = new List<Cube>();
        public List<Cube> Opened = new List<Cube>();
    }

    private static List<BuildSpec> GetBuildSpecs()
    {
        List<BuildSpec> specs = new List<BuildSpec>
        {
            BuildWall("WoodenWall", "Wooden Wall", "ITM_building_wooden_wall", 150f, false, false),
            BuildWall("WoodenGate", "Wooden Gate", "ITM_building_wooden_gate", 120f, true, false),
            BuildWall("ReinforcedWall", "Reinforced Wall", "ITM_building_reinforced_wooden_wall", 400f, false, true),
            BuildWall("ReinforcedGate", "Reinforced Gate", "ITM_building_reinforced_wooden_gate", 320f, true, true)
        };

        return specs;
    }

    private static BuildSpec BuildWall(string id, string name, string item, float health, bool gate, bool reinforced)
    {
        BuildSpec spec = new BuildSpec { Id = id, DisplayName = name, ItemAsset = item, Health = health, Gate = gate };

        // Hai cột hai đầu (luôn đứng yên).
        foreach (float x in new[] { -16f, 12f })
            spec.Body.Add(new Cube(V(x, 0f, -3.5f), V(x + 4f, 30f, 3.5f), TFrame));

        List<Cube> panel = gate ? spec.Closed : spec.Body;

        // Vách ván.
        panel.Add(new Cube(V(-12f, 1f, -2f), V(12f, 27f, 2f), TPlankWall, TPlankTop, TFrame));

        // Thanh ngang.
        panel.Add(new Cube(V(-12f, 5f, -2.6f), V(12f, 7f, 2.6f), TFrame));
        panel.Add(new Cube(V(-12f, 20f, -2.6f), V(12f, 22f, 2.6f), TFrame));

        if (gate)
        {
            // Thanh chéo + tay nắm.
            panel.Add(new Cube(V(-11f, 12f, -2.8f), V(11f, 14f, -2.2f), TFrame).Rotate(Vector3.forward, 40f, V(0f, 13f, -2.5f)));
            panel.Add(new Cube(V(8f, 12f, -3.6f), V(10f, 15f, -2.4f), THandle));
        }
        else
        {
            // Mép trên răng cưa.
            for (float x = -12f; x < 12f; x += 6f)
                panel.Add(new Cube(V(x, 27f, -1.5f), V(x + 3f, 29f, 1.5f), TPlankTop));
        }

        if (reinforced)
        {
            panel.Add(new Cube(V(-12f, 9f, -3f), V(12f, 11f, 3f), TIron));
            panel.Add(new Cube(V(-12f, 16f, -3f), V(12f, 18f, 3f), TIron));
            panel.Add(new Cube(V(-6f, 2f, -2.9f), V(6f, 8f, -2.1f), TScrap));
            panel.Add(new Cube(V(-4f, 22f, 2.1f), V(7f, 26f, 2.9f), TRust));
        }

        if (gate)
        {
            // Cánh cổng mở: xoay 90° quanh bản lề cột trái.
            foreach (Cube cube in spec.Closed)
            {
                Cube open = cube.Clone();
                open.RotationAxis = Vector3.up;
                open.RotationAngle = cube.RotationAngle == 0f ? -90f : cube.RotationAngle;
                open.RotationOrigin = V(-12f, 0f, 0f);

                // Khối đã xoay sẵn (thanh chéo) giữ nguyên, chỉ xoay khối thẳng.
                if (cube.RotationAngle == 0f)
                    spec.Opened.Add(open);
            }
        }

        return spec;
    }

    private static void CreateBuildPieces(Material material)
    {
        EnsureFolder(BuildPrefabFolder);

        Dictionary<string, Mesh> meshes = new Dictionary<string, Mesh>();

        foreach (Object asset in AssetDatabase.LoadAllAssetsAtPath(MeshAssetPath))
        {
            if (asset is Mesh mesh)
                meshes[mesh.name] = mesh;
        }

        List<(BuildSpec spec, GameObject prefab)> built = new List<(BuildSpec, GameObject)>();

        foreach (BuildSpec spec in GetBuildSpecs())
        {
            Mesh body = GetOrBuildMesh("Build_" + spec.Id + "_Body", spec.Body, meshes);
            Mesh closed = spec.Closed.Count > 0 ? GetOrBuildMesh("Build_" + spec.Id + "_Closed", spec.Closed, meshes) : null;
            Mesh opened = spec.Opened.Count > 0 ? GetOrBuildMesh("Build_" + spec.Id + "_Opened", spec.Opened, meshes) : null;

            string path = BuildPrefabFolder + "/PF_Build_" + spec.Id + ".prefab";
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);

            if (!prefab)
            {
                GameObject root = new GameObject("PF_Build_" + spec.Id);

                try
                {
                    root.layer = NavObstacleLayer;
                    CreateMeshChild(root.transform, "Model", body, material);

                    if (closed)
                        CreateMeshChild(root.transform, "Closed", closed, material);

                    if (opened)
                        CreateMeshChild(root.transform, "Opened", opened, material).SetActive(false);

                    Bounds bounds = body.bounds;

                    if (closed)
                        bounds.Encapsulate(closed.bounds);

                    BoxCollider collider = root.AddComponent<BoxCollider>();
                    collider.center = bounds.center;
                    collider.size = bounds.size;

                    NavMeshObstacle obstacle = root.AddComponent<NavMeshObstacle>();
                    obstacle.shape = NavMeshObstacleShape.Box;
                    obstacle.center = bounds.center;
                    obstacle.size = bounds.size + new Vector3(0.1f, 0f, 0.1f);
                    obstacle.carving = true;
                    obstacle.carveOnlyStationary = true;

                    ZimboImpactSurface surface = root.AddComponent<ZimboImpactSurface>();
                    SerializedObject surfaceSo = new SerializedObject(surface);
                    SetEnum(surfaceSo, "surfaceType", (int)ZimboImpactSurfaceType.Wood);
                    surfaceSo.ApplyModifiedPropertiesWithoutUndo();

                    prefab = PrefabUtility.SaveAsPrefabAsset(root, path);
                }
                finally
                {
                    Object.DestroyImmediate(root);
                }
            }

            built.Add((spec, prefab));
        }

        if (File.Exists(BuildCatalogPath))
            return;

        EnsureFolder("Assets/_Project/Resources");

        ZimboBuildCatalog catalog = ScriptableObject.CreateInstance<ZimboBuildCatalog>();
        AssetDatabase.CreateAsset(catalog, BuildCatalogPath);

        SerializedObject so = new SerializedObject(catalog);
        SerializedProperty pieces = so.FindProperty("pieces");

        foreach ((BuildSpec spec, GameObject prefab) in built)
        {
            ZimboItemDefinition item = AssetDatabase.LoadAssetAtPath<ZimboItemDefinition>(ItemFolder + "/" + spec.ItemAsset + ".asset");

            if (!item || !prefab)
                continue;

            pieces.arraySize++;
            SerializedProperty piece = pieces.GetArrayElementAtIndex(pieces.arraySize - 1);
            piece.FindPropertyRelative("displayName").stringValue = spec.DisplayName;
            piece.FindPropertyRelative("item").objectReferenceValue = item;
            piece.FindPropertyRelative("prefab").objectReferenceValue = prefab;
            piece.FindPropertyRelative("maxHealth").floatValue = spec.Health;
            piece.FindPropertyRelative("isGate").boolValue = spec.Gate;
            piece.FindPropertyRelative("footprint").vector2Value = new Vector2(2f, 0.45f);
        }

        so.ApplyModifiedPropertiesWithoutUndo();
        EditorUtility.SetDirty(catalog);
    }

    /// <summary>
    /// Tạo Loot Table nếu chưa có. Bảng đã có thì giữ nguyên
    /// (người chơi có thể đã cân bằng lại trong Inspector).
    /// </summary>
    private static ZimboLootTable CreateTable(
        string name,
        float emptyChance,
        int minRolls,
        int maxRolls,
        bool allowDuplicates,
        LootRow[] rows)
    {
        string path = LootFolder + "/" + name + ".asset";

        ZimboLootTable existing = AssetDatabase.LoadAssetAtPath<ZimboLootTable>(path);

        if (existing)
            return existing;

        ZimboLootTable table = ScriptableObject.CreateInstance<ZimboLootTable>();
        AssetDatabase.CreateAsset(table, path);

        SerializedObject so = new SerializedObject(table);

        SetFloat(so, "emptyChance", emptyChance);
        SetInt(so, "minRolls", minRolls);
        SetInt(so, "maxRolls", maxRolls);

        SerializedProperty duplicates = so.FindProperty("allowDuplicateEntries");

        if (duplicates != null)
            duplicates.boolValue = allowDuplicates;

        SerializedProperty entries = so.FindProperty("entries");
        entries.ClearArray();

        int index = 0;

        foreach (LootRow row in rows)
        {
            ZimboItemDefinition item =
                AssetDatabase.LoadAssetAtPath<ZimboItemDefinition>(ItemFolder + "/" + row.Item + ".asset");

            if (!item)
            {
                Debug.LogWarning("[Zimbo Props] Không tìm thấy vật phẩm " + row.Item + " cho " + name);
                continue;
            }

            entries.InsertArrayElementAtIndex(index);

            SerializedProperty entry = entries.GetArrayElementAtIndex(index);
            entry.FindPropertyRelative("item").objectReferenceValue = item;
            entry.FindPropertyRelative("weight").intValue = row.Weight;
            entry.FindPropertyRelative("minAmount").intValue = row.Min;
            entry.FindPropertyRelative("maxAmount").intValue = Mathf.Max(row.Min, row.Max);

            index++;
        }

        so.ApplyModifiedPropertiesWithoutUndo();
        EditorUtility.SetDirty(table);

        return table;
    }

    // ==================================================
    // PREFAB CÓ SẴN: CONTAINER VÀ THÙNG PHUY
    // ==================================================

    private static void SetupExistingPrefabs(Dictionary<string, ZimboLootTable> tables)
    {
        SetupExisting(
            ContainerPrefabPath,
            tables["Military"],
            ZimboLootContainer.AccessMode.Open,
            "Shipping Container",
            80f,
            new[] { Hex(0x8A3B2E), Hex(0x5E2A22), Hex(0x6B6B6B) },
            true);

        SetupExisting(
            BarrelPrefabPath,
            tables["Default"],
            ZimboLootContainer.AccessMode.Break,
            "Barrel",
            20f,
            new[] { Hex(0x2F5AA8), Hex(0x1E3C75), Hex(0x8C8C8C) },
            false);

        SetupTrees(tables["Tree"]);
    }

    // Gắn khai thác gỗ cho mọi prefab cây có sẵn (Prefabs/Tree_*.prefab, giữ nguyên hình).
    private static void SetupTrees(ZimboLootTable table)
    {
        if (!table || !Directory.Exists("Assets/_Project/Prefabs"))
            return;

        foreach (string file in Directory.GetFiles("Assets/_Project/Prefabs", "Tree*.prefab"))
        {
            string path = file.Replace('\\', '/');
            bool trunk = Path.GetFileName(path).IndexOf("trunk", StringComparison.OrdinalIgnoreCase) >= 0;

            SetupExisting(
                path,
                table,
                ZimboLootContainer.AccessMode.Break,
                trunk ? "Tree Stump" : "Tree",
                trunk ? 25f : 45f,
                new[] { Hex(0x5E3B22), Hex(0x3F7A2E), Hex(0x5FA03E) },
                false,
                10f);
        }
    }

    private static void SetupExisting(
        string path,
        ZimboLootTable table,
        ZimboLootContainer.AccessMode access,
        string displayName,
        float health,
        Color[] debris,
        bool large,
        float respawnMinutes = 0f)
    {
        if (!File.Exists(path))
            return;

        GameObject contents = PrefabUtility.LoadPrefabContents(path);

        try
        {
            ZimboLootContainer container = contents.GetComponent<ZimboLootContainer>();

            // Đã gắn từ trước (có thể đã chỉnh tay): giữ nguyên.
            if (container)
                return;

            container = contents.AddComponent<ZimboLootContainer>();

            Bounds bounds = GetLocalBounds(contents);
            float extent = Mathf.Max(bounds.extents.x, bounds.extents.z);

            SerializedObject so = new SerializedObject(container);

            SetObject(so, "lootTable", table);
            SetEnum(so, "accessMode", (int)access);
            SetFloat(so, "maxHealth", health);
            SetFloat(so, "interactionPadding", large ? Mathf.Max(0.5f, extent - 1f) : 0.4f);
            SetFloat(so, "fallbackRingRadius", extent + 0.6f);
            SetString(so, "displayName", displayName);
            SetColors(so, "debrisColors", debris);
            SetInt(so, "debrisCount", large ? 28 : 16);
            SetFloat(so, "breakShake", large ? 0.45f : 0.3f);

            if (respawnMinutes > 0f)
                SetFloat(so, "respawnMinutes", respawnMinutes);

            so.ApplyModifiedPropertiesWithoutUndo();

            PrefabUtility.SaveAsPrefabAsset(contents, path);

            Debug.Log("[Zimbo Props] Gắn Loot (" + access + ") cho " + path);
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(contents);
        }
    }

    // ==================================================
    // RẢI VÀO CHUNK
    // ==================================================

    private static void ScatterIntoChunks(Dictionary<string, GameObject> prefabs, bool replace)
    {
        if (prefabs.Count == 0 || !Directory.Exists(ChunkFolder))
            return;

        List<PropSpec> specs = GetSpecs();

        int totalWeight = 0;

        foreach (PropSpec spec in specs)
            totalWeight += prefabs.ContainsKey(spec.Id) ? spec.ScatterWeight : 0;

        foreach (string path in Directory.GetFiles(ChunkFolder, "*.prefab"))
        {
            string assetPath = path.Replace('\\', '/');
            GameObject contents = PrefabUtility.LoadPrefabContents(assetPath);

            try
            {
                Transform group = contents.transform.Find(LootPropsGroup);

                if (group && !replace)
                    continue;

                if (group)
                    Object.DestroyImmediate(group.gameObject);

                group = new GameObject(LootPropsGroup).transform;
                group.SetParent(contents.transform, false);
                group.SetAsLastSibling();

                List<Rect> blocked = CollectObstacles(contents.transform);

                string chunkName = Path.GetFileNameWithoutExtension(assetPath);
                Random random = new Random(StableHash(chunkName));

                bool connector = chunkName.IndexOf("Connect", StringComparison.OrdinalIgnoreCase) >= 0;

                int count = connector ? random.Next(1, 3) : random.Next(2, 5);
                int placed = 0;

                for (int attempt = 0; attempt < 400 && placed < count; attempt++)
                {
                    PropSpec spec = PickSpec(specs, prefabs, totalWeight, random);

                    if (spec == null)
                        break;

                    GameObject prefab = prefabs[spec.Id];
                    Bounds bounds = GetPrefabBounds(prefab);
                    float radius = Mathf.Max(bounds.extents.x, bounds.extents.z) + 0.35f;

                    float x = Lerp(-6.2f, 6.2f, random);
                    float z = Lerp(-6.2f, 6.2f, random);

                    // Để trống giữa Chunk (điểm xuất hiện).
                    if (Mathf.Abs(x) < 1.6f && Mathf.Abs(z) < 1.6f)
                        continue;

                    Rect footprint = new Rect(x - radius, z - radius, radius * 2f, radius * 2f);

                    if (Overlaps(footprint, blocked))
                        continue;

                    GameObject instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab, group);

                    float yaw = random.Next(0, 4) * 90f + Lerp(-10f, 10f, random);

                    instance.transform.localPosition = new Vector3(x, 0f, z);
                    instance.transform.localRotation = Quaternion.Euler(0f, yaw, 0f);
                    instance.name = spec.Id + "_" + placed;

                    // Giữ khoảng cách đi lại giữa các đồ vật.
                    float gap = radius + 0.9f;
                    blocked.Add(new Rect(x - gap, z - gap, gap * 2f, gap * 2f));

                    placed++;
                }

                PrefabUtility.SaveAsPrefabAsset(contents, assetPath);

                Debug.Log("[Zimbo Props] " + chunkName + ": đặt " + placed + " đồ vật Loot.");
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(contents);
            }
        }
    }

    private static PropSpec PickSpec(
        List<PropSpec> specs,
        Dictionary<string, GameObject> prefabs,
        int totalWeight,
        Random random)
    {
        if (totalWeight <= 0)
            return null;

        int roll = random.Next(0, totalWeight);

        foreach (PropSpec spec in specs)
        {
            if (!prefabs.ContainsKey(spec.Id))
                continue;

            roll -= spec.ScatterWeight;

            if (roll < 0)
                return spec;
        }

        return null;
    }

    /// <summary>
    /// Vùng bị chiếm trên mặt XZ (toạ độ cục bộ của Chunk):
    /// Collider không phải mặt đất và Renderer của đồ vật
    /// (cây, bụi, thùng phuy, Container...).
    /// </summary>
    private static List<Rect> CollectObstacles(Transform chunk)
    {
        List<Rect> result = new List<Rect>();
        Matrix4x4 toChunk = chunk.worldToLocalMatrix;

        foreach (Collider collider in chunk.GetComponentsInChildren<Collider>(true))
        {
            if (!collider || collider.isTrigger || collider.gameObject.layer == NavGroundLayer)
                continue;

            if (TryGetColliderLocalBounds(collider, out Bounds local))
                result.Add(ToChunkRect(toChunk * collider.transform.localToWorldMatrix, local, 0.25f));
        }

        foreach (Renderer renderer in chunk.GetComponentsInChildren<Renderer>(true))
        {
            if (!renderer ||
                renderer is TilemapRenderer ||
                renderer is ParticleSystemRenderer ||
                renderer.gameObject.layer == NavGroundLayer)
            {
                continue;
            }

            Bounds local = renderer.localBounds;

            if (local.size == Vector3.zero)
                continue;

            Rect rect = ToChunkRect(toChunk * renderer.transform.localToWorldMatrix, local, 0.1f);

            // Bỏ qua thứ phủ gần hết Chunk (mặt đất, nước...).
            if (rect.width > 12f && rect.height > 12f)
                continue;

            result.Add(rect);
        }

        return result;
    }

    private static bool TryGetColliderLocalBounds(Collider collider, out Bounds bounds)
    {
        switch (collider)
        {
            case BoxCollider box:
                bounds = new Bounds(box.center, box.size);
                return true;

            case SphereCollider sphere:
                bounds = new Bounds(sphere.center, Vector3.one * sphere.radius * 2f);
                return true;

            case CapsuleCollider capsule:
                bounds = new Bounds(capsule.center, new Vector3(capsule.radius * 2f, capsule.height, capsule.radius * 2f));
                return true;

            case MeshCollider meshCollider when meshCollider.sharedMesh:
                bounds = meshCollider.sharedMesh.bounds;
                return true;
        }

        bounds = default;
        return false;
    }

    private static Rect ToChunkRect(Matrix4x4 matrix, Bounds local, float padding)
    {
        Vector3 min = local.min;
        Vector3 max = local.max;

        float minX = float.MaxValue;
        float minZ = float.MaxValue;
        float maxX = float.MinValue;
        float maxZ = float.MinValue;

        for (int i = 0; i < 8; i++)
        {
            Vector3 corner = new Vector3(
                (i & 1) == 0 ? min.x : max.x,
                (i & 2) == 0 ? min.y : max.y,
                (i & 4) == 0 ? min.z : max.z);

            Vector3 p = matrix.MultiplyPoint3x4(corner);

            minX = Mathf.Min(minX, p.x);
            minZ = Mathf.Min(minZ, p.z);
            maxX = Mathf.Max(maxX, p.x);
            maxZ = Mathf.Max(maxZ, p.z);
        }

        return Rect.MinMaxRect(minX - padding, minZ - padding, maxX + padding, maxZ + padding);
    }

    private static bool Overlaps(Rect rect, List<Rect> blocked)
    {
        foreach (Rect other in blocked)
        {
            if (rect.Overlaps(other))
                return true;
        }

        return false;
    }

    private static Bounds GetPrefabBounds(GameObject prefab)
    {
        BoxCollider box = prefab.GetComponent<BoxCollider>();

        return box ? new Bounds(box.center, box.size) : new Bounds(Vector3.zero, Vector3.one);
    }

    private static Bounds GetLocalBounds(GameObject root)
    {
        Matrix4x4 toRoot = root.transform.worldToLocalMatrix;
        bool found = false;
        Rect rect = default;

        foreach (Collider collider in root.GetComponentsInChildren<Collider>(true))
        {
            if (!TryGetColliderLocalBounds(collider, out Bounds local))
                continue;

            Rect r = ToChunkRect(toRoot * collider.transform.localToWorldMatrix, local, 0f);
            rect = found ? Union(rect, r) : r;
            found = true;
        }

        if (!found)
        {
            foreach (Renderer renderer in root.GetComponentsInChildren<Renderer>(true))
            {
                Rect r = ToChunkRect(toRoot * renderer.transform.localToWorldMatrix, renderer.localBounds, 0f);
                rect = found ? Union(rect, r) : r;
                found = true;
            }
        }

        if (!found)
            return new Bounds(Vector3.zero, Vector3.one);

        return new Bounds(
            new Vector3(rect.center.x, 0.5f, rect.center.y),
            new Vector3(rect.width, 1f, rect.height));
    }

    private static Rect Union(Rect a, Rect b)
    {
        return Rect.MinMaxRect(
            Mathf.Min(a.xMin, b.xMin),
            Mathf.Min(a.yMin, b.yMin),
            Mathf.Max(a.xMax, b.xMax),
            Mathf.Max(a.yMax, b.yMax));
    }

    private static float Lerp(float a, float b, Random random)
    {
        return a + (b - a) * (float)random.NextDouble();
    }

    private static int StableHash(string text)
    {
        unchecked
        {
            int hash = 23;

            foreach (char c in text)
                hash = hash * 31 + c;

            return hash & 0x7FFFFFFF;
        }
    }

    // ==================================================
    // TIỆN ÍCH SERIALIZED
    // ==================================================

    private static void SetObject(SerializedObject so, string name, Object value)
    {
        SerializedProperty p = so.FindProperty(name);

        if (p != null)
            p.objectReferenceValue = value;
    }

    private static void SetObjects(SerializedObject so, string name, Object[] values)
    {
        SerializedProperty p = so.FindProperty(name);

        if (p == null || !p.isArray)
            return;

        p.arraySize = values.Length;

        for (int i = 0; i < values.Length; i++)
            p.GetArrayElementAtIndex(i).objectReferenceValue = values[i];
    }

    private static void SetColors(SerializedObject so, string name, Color[] values)
    {
        SerializedProperty p = so.FindProperty(name);

        if (p == null || !p.isArray)
            return;

        p.arraySize = values.Length;

        for (int i = 0; i < values.Length; i++)
            p.GetArrayElementAtIndex(i).colorValue = values[i];
    }

    private static void SetFloat(SerializedObject so, string name, float value)
    {
        SerializedProperty p = so.FindProperty(name);

        if (p != null)
            p.floatValue = value;
    }

    private static void SetInt(SerializedObject so, string name, int value)
    {
        SerializedProperty p = so.FindProperty(name);

        if (p != null)
            p.intValue = value;
    }

    private static void SetEnum(SerializedObject so, string name, int value)
    {
        SerializedProperty p = so.FindProperty(name);

        if (p != null)
            p.enumValueIndex = value;
    }

    private static void SetString(SerializedObject so, string name, string value)
    {
        SerializedProperty p = so.FindProperty(name);

        if (p != null)
            p.stringValue = value;
    }

    private static void EnsureFolder(string path)
    {
        if (AssetDatabase.IsValidFolder(path))
            return;

        string parent = Path.GetDirectoryName(path)?.Replace('\\', '/');
        string leaf = Path.GetFileName(path);

        if (!string.IsNullOrEmpty(parent) && !AssetDatabase.IsValidFolder(parent))
            EnsureFolder(parent);

        AssetDatabase.CreateFolder(parent, leaf);
    }
}
#endif
