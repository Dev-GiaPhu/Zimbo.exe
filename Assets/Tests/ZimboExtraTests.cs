
using System;
using System.Collections;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

public class ZimboExtraTests : ZimboPlayModeTestBase
{
    // TEST 2: Player nhận sát thương và giảm HP
    [UnityTest]
    public IEnumerator Player_TakesDamage_HPDecreases()
    {
        yield return SceneManager.LoadSceneAsync("SampleScene");
        yield return null;

        GameObject player = GameObject.Find("Player");

        Assert.IsNotNull(player, "Không tìm thấy Player.");

        Component health = player.GetComponent("ZimboPlayerHealth");

        Assert.IsNotNull(health, "Player chưa có hệ thống HP.");

        Type type = health.GetType();

        PropertyInfo hpProperty =
            type.GetProperty("CurrentHealth");

        MethodInfo takeDamage =
            type.GetMethod("TakeDamage");

        MethodInfo heal = type.GetMethod("Heal");

        Assert.IsNotNull(hpProperty);
        Assert.IsNotNull(takeDamage);
        Assert.IsNotNull(heal);

        float hpBefore = (float)hpProperty.GetValue(health);

        Assert.Greater(hpBefore, 0f,
            "Player phải còn sống trước khi test.");

        float damage = Mathf.Min(5f, hpBefore / 2f);

        bool damageApplied = false;

        try
        {
            // ACT: Gây sát thương cho Player
            damageApplied = (bool)takeDamage.Invoke(
                health,
                new object[] { damage, Guid.NewGuid().ToString() }
            );

            yield return null;

            float hpAfter =
                (float)hpProperty.GetValue(health);

            // ASSERT: HP phải giảm đúng lượng sát thương
            Assert.IsTrue(damageApplied,
                "Player không nhận sát thương.");

            Assert.That(
                hpAfter,
                Is.EqualTo(hpBefore - damage).Within(0.01f),
                "HP không giảm đúng giá trị."
            );
        }
        finally
        {
            // Khôi phục HP sau khi test
            if (damageApplied && health != null)
            {
                Type healingType =
                    type.Assembly.GetType("ZimboHealingSource");

                if (healingType != null)
                {
                    object bandage =
                        Enum.Parse(healingType, "Bandage");

                    heal.Invoke(
                        health,
                        new object[] { damage, bandage }
                    );
                }
            }
        }
    }

    // TEST 3: Thời gian World tăng khi game chạy
    [UnityTest]
    public IEnumerator WorldTime_AdvancesDuringGameplay()
    {
        yield return SceneManager.LoadSceneAsync("SampleScene");
        yield return null;

        Component worldTime = null;

        // Tìm hệ thống thời gian trong Scene
        foreach (MonoBehaviour component in
            UnityEngine.Object.FindObjectsByType<MonoBehaviour>(
                FindObjectsInactive.Include,
                FindObjectsSortMode.None))
        {
            if (component != null &&
                component.GetType().Name == "ZimboWorldTime")
            {
                worldTime = component;
                break;
            }
        }

        Assert.IsNotNull(worldTime,
            "Không tìm thấy hệ thống World Time.");

        Type type = worldTime.GetType();

        PropertyInfo initialized =
            type.GetProperty("IsInitialized");

        PropertyInfo totalSeconds =
            type.GetProperty("TotalWorldSeconds");

        Assert.IsTrue(
            (bool)initialized.GetValue(worldTime),
            "World Time chưa được khởi tạo."
        );

        Assert.Greater(Time.timeScale, 0f,
            "Game đang tạm dừng thời gian.");

        double timeBefore =
            (double)totalSeconds.GetValue(worldTime);

        // ACT: Chờ game chạy
        yield return new WaitForSeconds(0.5f);

        double timeAfter =
            (double)totalSeconds.GetValue(worldTime);

        // ASSERT: Thời gian phải tăng
        Assert.Greater(
            timeAfter,
            timeBefore,
            "Thời gian World không tăng khi game chạy."
        );
    }
}
