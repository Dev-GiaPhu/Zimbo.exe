
using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

public class ZimboTestCameraFollow : ZimboPlayModeTestBase
{
    [UnityTest]
    public IEnumerator Camera_Follows_Player_When_Teleported()
    {
        yield return ZimboAutoTestUtil.LoadWorldTime();

        GameObject player = ZimboAutoTestUtil.LocalPlayerGameObject();
        Camera camera = Camera.main;

        Assert.IsNotNull(player, "Không tìm thấy Player.");
        Assert.IsNotNull(camera, "Không tìm thấy Camera.");

        Component follow = camera.GetComponent("ZimboCameraFollow");
        Assert.IsNotNull(follow, "Camera thiếu ZimboCameraFollow.");

        // Player thật có NetworkTransform; dịch chuyển trực tiếp sẽ bị server
        // đồng bộ kéo ngược. Dùng target độc lập để test đúng camera follow.
        GameObject target = new GameObject("Camera Follow Test Target");
        target.transform.position = player.transform.position;
        ZimboAutoTestUtil.Call(follow, "SetTarget", target.transform, false);
        yield return null;
        Vector3 cameraBefore = camera.transform.position;

        target.transform.position += Vector3.right * 10f;
        yield return new WaitForSeconds(0.25f);

        float cameraMovedX =
            camera.transform.position.x - cameraBefore.x;

        ZimboAutoTestUtil.Call(follow, "SetTarget", player.transform, true);
        Object.Destroy(target);

        Assert.That(
            cameraMovedX,
            Is.EqualTo(10f).Within(1f),
            "Camera không di chuyển theo Player đúng khoảng cách."
        );
    }
}
