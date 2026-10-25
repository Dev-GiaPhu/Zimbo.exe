// Zimbo.exe — Sprite pivot bulk tool. Unity 2022.3+/Unity 6, requires "2D Sprite" package.
// Keep original sprite rect names, geometry and GUIDs. Do not slice images here.
#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.U2D.Sprites;
using UnityEngine;

public static class ZimboPivotBatch
{
    private const string ConfigDir = "Assets/_Project/Editor/PivotConfig/";
    private const string PathsFile = ConfigDir + "pivot_files.tsv";
    private const string GroupsFile = ConfigDir + "group_rules.tsv";

    private struct PivotRule
    {
        public Vector2 Pivot;
        public bool Confident;
        public string Label;
    }

    private static bool TryLoad(out Dictionary<string,string> groupsForFiles,
                                out Dictionary<string,PivotRule> rules)
    {
        groupsForFiles = new Dictionary<string,string>(StringComparer.OrdinalIgnoreCase);
        rules = new Dictionary<string,PivotRule>(StringComparer.OrdinalIgnoreCase);
        if (!File.Exists(PathsFile) || !File.Exists(GroupsFile))
        {
            EditorUtility.DisplayDialog("Zimbo pivot", "Missing PivotConfig TSV files. Copy the PivotConfig folder alongside ZimboPivotBatch.cs, into Assets/_Project/Editor/.", "OK");
            return false;
        }
        foreach (string raw in File.ReadAllLines(PathsFile))
        {
            if (string.IsNullOrWhiteSpace(raw) || raw.StartsWith("#") || raw.StartsWith("relative_path")) continue;
            string[] items = raw.Split('\t');
            if (items.Length >= 2) groupsForFiles[items[0].Replace('\\','/')] = items[1];
        }
        foreach (string raw in File.ReadAllLines(GroupsFile))
        {
            if (string.IsNullOrWhiteSpace(raw) || raw.StartsWith("#") || raw.StartsWith("group\t")) continue;
            string[] items = raw.Split('\t');
            if (items.Length < 5) continue;
            if (!float.TryParse(items[1],System.Globalization.NumberStyles.Float,System.Globalization.CultureInfo.InvariantCulture,out float x)) continue;
            if (!float.TryParse(items[2],System.Globalization.NumberStyles.Float,System.Globalization.CultureInfo.InvariantCulture,out float y)) continue;
            if (x < 0 || x > 1 || y < 0 || y > 1) continue;
            rules[items[0]] = new PivotRule { Pivot = new Vector2(x,y), Confident = items[3] == "AUTO", Label = items[4] };
        }
        return true;
    }

    private static bool TryGetSelectedRoot(out string root)
    {
        root = AssetDatabase.GetAssetPath(Selection.activeObject);
        if (!string.IsNullOrEmpty(root) && AssetDatabase.IsValidFolder(root)) return true;
        EditorUtility.DisplayDialog("Zimbo pivot", "Select the PostApocalypse asset root FOLDER in Unity Project window first (parent of Character, Enemies, Objects, Tiles, UI).", "OK");
        return false;
    }

    [MenuItem("Tools/Zimbo/Pivot/1 - Preview changes (no edit)")]
    public static void Preview() => Run(false, false);

    [MenuItem("Tools/Zimbo/Pivot/2 - Apply GREEN groups only")]
    public static void ApplyGreen() => Run(true, false);

    [MenuItem("Tools/Zimbo/Pivot/3 - Apply ALL groups (after review)")]
    public static void ApplyAll() => Run(true, true);

    private static void Run(bool apply, bool allowReview)
    {
        if (!TryGetSelectedRoot(out string root) || !TryLoad(out var byFile,out var rules)) return;
        if (apply && !EditorUtility.DisplayDialog("Zimbo pivot — backup first",
            allowReview ? "Apply pivots from all groups, including the groups marked REVIEW? Backup / commit your project first. Existing sprite names and IDs are preserved, but pivot changes can affect placement in scenes."
                        : "Apply pivots only to green (AUTO) groups? Backup / commit your project first. Sprite names and IDs are preserved, but placement in scenes can shift.",
            "Apply pivots", "Cancel")) return;

        string prefix = root.EndsWith("/") ? root : root + "/";
        int matched=0, processed=0, skippedReview=0, skippedUnsliced=0, skippedNonSprite=0, errors=0, unchanged=0;
        List<string> problems = new List<string>();
        string[] guids = AssetDatabase.FindAssets("t:Texture2D", new[]{root});
        for (int i=0; i<guids.Length; i++)
        {
            string fullPath = AssetDatabase.GUIDToAssetPath(guids[i]);
            if (!fullPath.StartsWith(prefix, StringComparison.Ordinal)) continue;
            string rel = fullPath.Substring(prefix.Length).Replace('\\','/');
            if (!byFile.TryGetValue(rel, out string group) || !rules.TryGetValue(group,out PivotRule rule)) continue;
            matched++;
            if (!rule.Confident && !allowReview) { skippedReview++; continue; }
            var imp = AssetImporter.GetAtPath(fullPath) as TextureImporter;
            if (imp == null || imp.textureType != TextureImporterType.Sprite) { skippedNonSprite++; continue; }
            try
            {
                bool isSheet = System.Text.RegularExpressions.Regex.IsMatch(rel,@"[-_]Sheet\d+\.png$",System.Text.RegularExpressions.RegexOptions.IgnoreCase);
                if (imp.spriteImportMode == SpriteImportMode.Multiple)
                {
                    var factory = new SpriteDataProviderFactories();
                    factory.Init();
                    var provider = factory.GetSpriteEditorDataProviderFromObject(imp);
                    if (provider == null) { errors++; problems.Add(rel + " -> no sprite data provider"); continue; }
                    provider.InitSpriteEditorDataProvider();
                    var rects = provider.GetSpriteRects();
                    if (rects == null || (isSheet && rects.Length < 2))
                    {
                        skippedUnsliced++; problems.Add(rel + " -> sheet not yet sliced, run slicer first"); continue;
                    }
                    bool changed = false;
                    foreach (var rect in rects)
                    {
                        if (Vector2.Distance(rect.pivot,rule.Pivot) > 0.0001f || rect.alignment != SpriteAlignment.Custom)
                        {
                            changed = true;
                            rect.pivot = rule.Pivot;
                            rect.alignment = SpriteAlignment.Custom;
                        }
                    }
                    if (!changed) { unchanged++; continue; }
                    if (apply) { provider.SetSpriteRects(rects); provider.Apply(); imp.SaveAndReimport(); }
                    processed++;
                }
                else if (imp.spriteImportMode == SpriteImportMode.Single)
                {
                    if (isSheet) { skippedUnsliced++; problems.Add(rel + " -> Sprite Single: run slicer first"); continue; }
                    // Unity 2022 / Unity 6: spriteAlignment belongs to
                    // TextureImporterSettings, not TextureImporter.
                    var settings = new TextureImporterSettings();
                    imp.ReadTextureSettings(settings);
                    bool changed = Vector2.Distance(settings.spritePivot, rule.Pivot) > 0.0001f
                                   || settings.spriteAlignment != (int)SpriteAlignment.Custom;
                    if (!changed) { unchanged++; continue; }
                    if (apply)
                    {
                        settings.spriteAlignment = (int)SpriteAlignment.Custom;
                        settings.spritePivot = rule.Pivot;
                        imp.SetTextureSettings(settings);
                        imp.SaveAndReimport();
                    }
                    processed++;
                }
                else { skippedNonSprite++; }
            }
            catch (Exception ex) { errors++; problems.Add(rel + " -> " + ex.Message); }
        }
        string mode = apply ? "Applied" : "Preview only (NOT SAVED)";
        string summary = $"Mode: {mode}\nSelected folder: {root}\nMatched assets: {matched}\n{(apply ? "Modified" : "Would modify")}: {processed}\nAlready matching: {unchanged}\nReview groups skipped: {skippedReview}\nUnsliced sheets skipped: {skippedUnsliced}\nNot Sprite skipped: {skippedNonSprite}\nErrors: {errors}";
        Debug.Log("[Zimbo Pivot] " + summary.Replace("\n"," | "));
        foreach(string s in problems.Take(100)) Debug.LogWarning("[Zimbo Pivot] " + s);
        EditorUtility.DisplayDialog("Zimbo Pivot — Report",summary+"\n\nSee Console for detailed warnings.","OK");
    }
}
#endif
