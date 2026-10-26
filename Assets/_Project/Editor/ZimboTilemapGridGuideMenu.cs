#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;
using UnityEngine.Tilemaps;

public static class ZimboTilemapGridGuideMenu
{
    [MenuItem("Tools/Zimbo/Tilemap/Add 32x32 Visual Grid to Selected Tilemap")]
    private static void AddGuide()
    {
        GameObject selected = Selection.activeGameObject;
        Tilemap target = selected == null ? null : selected.GetComponent<Tilemap>();
        if (target == null && selected != null)
            target = selected.GetComponentInChildren<Tilemap>();

        if (target == null)
        {
            EditorUtility.DisplayDialog("Zimbo Grid Guide",
                "Select the Ground Tilemap in the Hierarchy, then run this command again.",
                "OK");
            return;
        }

        ZimboTilemapGridGuide guide = target.GetComponent<ZimboTilemapGridGuide>();
        if (guide == null)
        {
            guide = Undo.AddComponent<ZimboTilemapGridGuide>(target.gameObject);
            guide.columns = 32;
            guide.rows = 32;
            EditorUtility.SetDirty(guide);
        }

        Selection.activeGameObject = target.gameObject;
        SceneView.RepaintAll();
        Debug.Log("Zimbo: visual grid guide is ready on " + target.name +
                  ". Change Columns, Rows and Start Cell in Inspector. No tiles were modified.",
                  target);
    }

    [MenuItem("Tools/Zimbo/Tilemap/Add 32x32 Visual Grid to Selected Tilemap", true)]
    private static bool ValidateAddGuide()
    {
        return Selection.activeGameObject != null;
    }
}
#endif
