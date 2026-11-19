
using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

public class ZimboTestCameraFollow : ZimboPlayModeTestBase
{
    [UnityTest]
    public IEnumerator Camera_Follows_Player_When_Teleported()
    {
        yield return SceneManager.LoadSceneAsync("SampleScene");
        yield return null;

        GameObject player = GameObject.Find("Player");
        Camera camera = Camera.main;

        Assert.IsNotNull(player, "Không tìm thấy Player.");
        Assert.IsNotNull(camera, "Không tìm thấy Camera.");

        Vector3 cameraBefore = camera.transform.position;

        player.transform.position += Vector3.right * 10f;

        yield return new WaitForSeconds(0.5f);

        float cameraMovedX =
            camera.transform.position.x - cameraBefore.x;

        Assert.That(
            cameraMovedX,
            Is.EqualTo(10f).Within(1f),
            "Camera không di chuyển theo Player đúng khoảng cách."
        );
    }
}
