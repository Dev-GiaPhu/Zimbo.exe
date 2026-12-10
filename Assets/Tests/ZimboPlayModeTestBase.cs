
using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

public abstract class ZimboPlayModeTestBase
{
    [UnitySetUp]
    public IEnumerator BeforeEachTest()
    {
        // Remove leftovers before loading the Menu. The Menu initializes its
        // own WorldSaveSystem and Host launch depends on that live instance.
        yield return CleanupSaveSystem();

        // MainMenu is the application's entry scene. Start every PlayMode test
        // from the same state instead of depending on the Editor's open scene.
        if (SceneManager.GetActiveScene().name != "ZimboMainMenu")
            yield return SceneManager.LoadSceneAsync("ZimboMainMenu");
    }

    [UnityTearDown]
    public IEnumerator AfterEachTest()
    {
        yield return ReturnToMenuAfterHostTest();
        yield return CleanupSaveSystem();
    }

    private static IEnumerator ReturnToMenuAfterHostTest()
    {
        System.Type sessionType = FindType("ZimboMenuSession");
        System.Type networkType = FindType("Unity.Netcode.NetworkManager");
        if (sessionType == null || networkType == null)
            yield break;

        var singleton = networkType.GetProperty("Singleton");
        object network = singleton != null ? singleton.GetValue(null) : null;
        var listening = network != null ? networkType.GetProperty("IsListening") : null;
        if (listening == null || !(bool)listening.GetValue(network))
            yield break;

        sessionType.GetMethod("ReturnToMainMenu").Invoke(null, new object[] { "Auto test cleanup" });
        float timeout = Time.realtimeSinceStartup + 8f;
        while (Time.realtimeSinceStartup < timeout &&
               SceneManager.GetActiveScene().name != "ZimboMainMenu")
            yield return null;
    }

    private static System.Type FindType(string name)
    {
        foreach (var assembly in System.AppDomain.CurrentDomain.GetAssemblies())
        {
            System.Type type = assembly.GetType(name, false);
            if (type != null)
                return type;
        }

        return null;
    }

    private static IEnumerator CleanupSaveSystem()
    {
        MonoBehaviour[] objects =
            Object.FindObjectsByType<MonoBehaviour>(
                FindObjectsInactive.Include,
                FindObjectsSortMode.None
            );

        foreach (MonoBehaviour obj in objects)
        {
            if (obj == null)
                continue;

            if (obj.GetType().Name ==
                "ZimboWorldSaveSystem")
            {
                Object.Destroy(obj.gameObject);
            }
        }

        // Chờ Unity thực sự hủy GameObject
        yield return null;
    }
}
