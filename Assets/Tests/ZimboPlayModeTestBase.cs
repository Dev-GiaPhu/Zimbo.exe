
using System.Collections;
using UnityEngine;
using UnityEngine.TestTools;

public abstract class ZimboPlayModeTestBase
{
    [UnitySetUp]
    public IEnumerator BeforeEachTest()
    {
        yield return CleanupSaveSystem();
    }

    [UnityTearDown]
    public IEnumerator AfterEachTest()
    {
        yield return CleanupSaveSystem();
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
