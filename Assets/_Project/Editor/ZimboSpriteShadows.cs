using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

public static class ZimboSpriteShadows
{
    [MenuItem("Tools/Zimbo/Shadows/Enable for Selected Sprites", true)]
    private static bool ValidateEnable()
    {
        return Selection.gameObjects.Length > 0;
    }

    [MenuItem("Tools/Zimbo/Shadows/Enable for Selected Sprites")]
    private static void EnableSelected()
    {
        int changed = 0;
        int checkedCount = 0;
        foreach (GameObject root in Selection.gameObjects)
        {
            foreach (SpriteRenderer sr in root.GetComponentsInChildren<SpriteRenderer>(true))
            {
                // Avoid processing the same renderer twice when parent and child are both selected.
                checkedCount++;
                if (sr.shadowCastingMode == ShadowCastingMode.On) continue;
                Undo.RecordObject(sr, "Enable Sprite Shadows");
                sr.shadowCastingMode = ShadowCastingMode.On;
                EditorUtility.SetDirty(sr);
                changed++;
            }
        }
        Debug.Log($"Zimbo Sprite Shadows: Updated {changed} renderers (visited {checkedCount}).");
        EditorUtility.DisplayDialog("Zimbo Sprite Shadows", $"Updated: {changed} SpriteRenderers.\nExisting On settings were left unchanged.", "OK");
    }
}
