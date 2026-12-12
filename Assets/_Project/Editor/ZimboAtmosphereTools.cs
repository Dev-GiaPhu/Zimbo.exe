using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>Thêm đối tượng ZimboAtmosphere (ánh sáng lung linh) vào Scene đang mở.</summary>
public static class ZimboAtmosphereTools
{
    [MenuItem("Tools/Zimbo/Lighting/Thêm hiệu ứng lung linh vào Scene")]
    private static void AddToScene()
    {
        ZimboAtmosphere existing = Object.FindAnyObjectByType<ZimboAtmosphere>(FindObjectsInactive.Include);

        if (existing)
        {
            Selection.activeObject = existing.gameObject;
            EditorGUIUtility.PingObject(existing.gameObject);
            Debug.Log("[Zimbo Atmosphere] Scene đã có ZimboAtmosphere, đã chọn sẵn để chỉnh.");
            return;
        }

        GameObject go = new GameObject("ZimboAtmosphere");
        Undo.RegisterCreatedObjectUndo(go, "Add Zimbo Atmosphere");
        go.AddComponent<ZimboAtmosphere>();
        Selection.activeObject = go;
        EditorSceneManager.MarkSceneDirty(go.scene);
        Debug.Log("[Zimbo Atmosphere] Đã thêm ZimboAtmosphere. Nhớ Ctrl+S để lưu Scene.");
    }
}
