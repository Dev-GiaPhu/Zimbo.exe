
using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

public class ZimboGameplayTests : ZimboPlayModeTestBase
{
    [UnityTest]
    public IEnumerator World_BatDau_PhaiTaiDuocChunk()
    {
        // Đi từ Main Menu, khởi tạo Host offline rồi chờ World sẵn sàng.
        yield return ZimboAutoTestUtil.LoadWorldTime();

        float timeout = Time.realtimeSinceStartup + 8f;
        int loadedChunkCount = 0;

        while (Time.realtimeSinceStartup < timeout)
        {
            var components =
                Object.FindObjectsByType<MonoBehaviour>(
                    FindObjectsSortMode.None
                );

            foreach (var component in components)
            {
                if (component == null ||
                    component.GetType().Name != "ZimboWorldChunkManager")
                    continue;

                var property = component.GetType()
                    .GetProperty("LoadedChunkCount");

                Assert.IsNotNull(property);

                loadedChunkCount =
                    (int)property.GetValue(component);

                break;
            }

            if (loadedChunkCount > 0)
                break;

            yield return null;
        }

        Assert.Greater(
            loadedChunkCount,
            0,
            "Không có chunk bản đồ nào được tải."
        );
    }
}
