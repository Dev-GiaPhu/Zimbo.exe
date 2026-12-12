using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

[InitializeOnLoad]
public static class ZimboOnlineSceneAuthoring
{
    private const string ScenePath = "Assets/_Project/Scenes/ZimboOnlineWorld.unity";
    private const string PauseMenuPath = "Assets/_Project/Resources/UI/PF_ZimboPauseMenu.prefab";

    static ZimboOnlineSceneAuthoring()
    {
        EditorApplication.delayCall += EnsurePauseMenuInScene;
        EditorApplication.playModeStateChanged += OnPlayModeStateChanged;
    }

    private static void OnPlayModeStateChanged(PlayModeStateChange state)
    {
        if (state == PlayModeStateChange.EnteredEditMode)
            EditorApplication.delayCall += EnsurePauseMenuInScene;
    }

    [MenuItem("Tools/Zimbo/UI/Đưa Pause Menu vào Scene Online")]
    private static void EnsurePauseMenuInScene()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode ||
            EditorApplication.isCompiling || !File.Exists(ScenePath))
            return;

        Scene scene = SceneManager.GetSceneByPath(ScenePath);
        bool openedHere = !scene.IsValid() || !scene.isLoaded;
        if (openedHere)
            scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Additive);

        if (!scene.IsValid() || !scene.isLoaded)
            return;

        bool hadUnsavedChanges = scene.isDirty;

        foreach (GameObject root in scene.GetRootGameObjects())
        {
            if (root.GetComponentInChildren<ZimboPauseMenu>(true))
            {
                if (openedHere)
                    EditorSceneManager.CloseScene(scene, true);
                return;
            }
        }

        GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PauseMenuPath);
        if (!prefab)
        {
            Debug.LogError("[Zimbo UI] Không tìm thấy Pause Menu prefab: " + PauseMenuPath);
            if (openedHere)
                EditorSceneManager.CloseScene(scene, true);
            return;
        }

        GameObject instance = PrefabUtility.InstantiatePrefab(prefab, scene) as GameObject;
        if (instance)
        {
            instance.name = "PF_ZimboPauseMenu";
            EditorSceneManager.MarkSceneDirty(scene);
            if (!hadUnsavedChanges && !EditorSceneManager.SaveScene(scene))
                Debug.LogError("[Zimbo UI] Không lưu được Scene Online sau khi thêm Pause Menu.");
            else if (!hadUnsavedChanges)
                Debug.Log("[Zimbo UI] Pause Menu đã được thêm vào Scene Online, có thể chỉnh trong Hierarchy.");
            else
                Debug.LogWarning("[Zimbo UI] Pause Menu đã có trong Hierarchy. Hãy lưu Scene Online để giữ thay đổi cùng các chỉnh sửa đang dang dở.");
        }

        if (openedHere)
            EditorSceneManager.CloseScene(scene, true);
    }
}
