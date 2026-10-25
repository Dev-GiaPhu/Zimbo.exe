// Zimbo.exe - Unity Editor utility for pixel-art PNG texture import settings.
// Place under Assets/<your folder>/Editor/ . Unity 2021.3 LTS+ and Unity 6.
// Select the PostApocalypse root folder (or specific PNGs) in the Project window.
// Menu: Tools > Zimbo > Configure Selected Pixel Art PNGs
// Does not replace existing .meta files or change asset GUIDs.

#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

public static class ZimboPixelArtImporter
{
    // 16 is a starter value for this pack; change to match your game's scale.
    private const float PixelsPerUnit = 16f;

    [MenuItem("Tools/Zimbo/Configure Selected Pixel Art PNGs")]
    private static void ConfigureSelected()
    {
        List<string> paths = GetSelectedPngPaths();
        if (paths.Count == 0)
        {
            EditorUtility.DisplayDialog("Zimbo Pixel Import", 
                "Select the PostApocalypse asset folder (or PNG textures) in the Project window first.", "OK");
            return;
        }

        int changed = 0;
        int skipped = 0;
        try
        {
            for (int i = 0; i < paths.Count; i++)
            {
                string path = paths[i];
                if (EditorUtility.DisplayCancelableProgressBar(
                    "Zimbo - Pixel Art Import Settings", path, (float)i / paths.Count))
                {
                    Debug.LogWarning("[Zimbo] Canceled. Settings already saved remain applied.");
                    break;
                }

                var importer = AssetImporter.GetAtPath(path) as TextureImporter;
                if (importer == null) { skipped++; continue; }
                bool dirty = false;

                if (importer.textureType != TextureImporterType.Sprite)
                { importer.textureType = TextureImporterType.Sprite; dirty = true; }
                // Do NOT overwrite existing Single/Multiple slicing or sprite pivots.
                if (Math.Abs(importer.spritePixelsPerUnit - PixelsPerUnit) > 0.001f)
                { importer.spritePixelsPerUnit = PixelsPerUnit; dirty = true; }
                if (importer.filterMode != FilterMode.Point)
                { importer.filterMode = FilterMode.Point; dirty = true; }
                if (importer.mipmapEnabled)
                { importer.mipmapEnabled = false; dirty = true; }
                if (importer.textureCompression != TextureImporterCompression.Uncompressed)
                { importer.textureCompression = TextureImporterCompression.Uncompressed; dirty = true; }
                if (importer.npotScale != TextureImporterNPOTScale.None)
                { importer.npotScale = TextureImporterNPOTScale.None; dirty = true; }
                if (importer.wrapMode != TextureWrapMode.Clamp)
                { importer.wrapMode = TextureWrapMode.Clamp; dirty = true; }
                if (!importer.alphaIsTransparency)
                { importer.alphaIsTransparency = true; dirty = true; }

                if (dirty)
                {
                    importer.SaveAndReimport(); // Unity writes its .meta and retains GUID.
                    changed++;
                }
                else skipped++;
            }
        }
        finally
        {
            EditorUtility.ClearProgressBar();
            AssetDatabase.SaveAssets();
        }
        Debug.Log("[Zimbo] Finished import settings. Updated=" + changed + ", unchanged/skipped=" + skipped
            + ". Pixel Per Unit=" + PixelsPerUnit + ". Sheet slicing is a separate optional step.");
    }

    public static List<string> GetSelectedPngPaths()
    {
        var result = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (string guid in Selection.assetGUIDs)
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            if (string.IsNullOrEmpty(path) || !path.StartsWith("Assets/", StringComparison.OrdinalIgnoreCase))
                continue;
            if (AssetDatabase.IsValidFolder(path))
            {
                foreach (string childGuid in AssetDatabase.FindAssets("t:Texture2D", new[] {path}))
                {
                    string childPath = AssetDatabase.GUIDToAssetPath(childGuid);
                    if (childPath.EndsWith(".png", StringComparison.OrdinalIgnoreCase))
                        result.Add(childPath);
                }
            }
            else if (path.EndsWith(".png", StringComparison.OrdinalIgnoreCase))
                result.Add(path);
        }
        var sorted = new List<string>(result);
        sorted.Sort(StringComparer.OrdinalIgnoreCase);
        return sorted;
    }
}
#endif
