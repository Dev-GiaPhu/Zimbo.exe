using System;
using System.Collections;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using U = ZimboAutoTestUtil;

/// <summary>
/// 10 test nâng cao: trường hợp biên, dữ liệu lỗi và
/// các mốc thời gian đặc biệt theo GDD.
/// </summary>
public class ZimboAdvancedAutoTests : ZimboPlayModeTestBase
{
    private readonly List<UnityEngine.Object> createdAssets =
        new List<UnityEngine.Object>();

    private readonly List<GameObject> createdObjects =
        new List<GameObject>();

    private string savedBindings;
    private bool hadSavedBindings;

    [SetUp]
    public void SaveState()
    {
        hadSavedBindings = PlayerPrefs.HasKey(U.InputPrefKey);
        savedBindings = PlayerPrefs.GetString(U.InputPrefKey, string.Empty);
    }

    [TearDown]
    public void RestoreState()
    {
        foreach (UnityEngine.Object asset in createdAssets)
        {
            if (asset)
                UnityEngine.Object.DestroyImmediate(asset);
        }

        createdAssets.Clear();
        U.DestroyAll(createdObjects);

        if (hadSavedBindings)
            PlayerPrefs.SetString(U.InputPrefKey, savedBindings);
        else
            PlayerPrefs.DeleteKey(U.InputPrefKey);

        PlayerPrefs.Save();
        U.ReloadBindings();
    }

    private ScriptableObject Track(ScriptableObject asset)
    {
        createdAssets.Add(asset);
        return asset;
    }

    // ADV-AT01: Không cho gán trùng phím và không xóa phím chính
    [Test]
    public void ADV_AT01_GanPhimTrung_BiTuChoi()
    {
        U.Call(U.Bindings, "ResetAllToDefault");

        // A đang dùng cho đi trái.
        Assert.IsFalse(U.TryRebind("MoveUp", 0, "A"), "Cho phép gán trùng phím A.");
        Assert.AreEqual("W", U.GetBoundKey("MoveUp", 0));
        Assert.AreEqual("A", U.GetBoundKey("MoveLeft", 0));

        // Esc dành cho Pause.
        Assert.IsFalse(U.TryRebind("Reload", 0, "Escape"), "Cho phép gán Esc.");

        // Ô Chính không được để trống, ô Phụ thì được.
        Assert.IsFalse(U.TryRebind("Reload", 0, "None"), "Xóa được phím chính.");
        Assert.AreEqual("R", U.GetBoundKey("Reload", 0));
        Assert.IsTrue(U.TryRebind("MoveUp", 1, "None"), "Không xóa được phím phụ.");
        Assert.AreEqual("None", U.GetBoundKey("MoveUp", 1));
    }

    // ADV-AT02: Khôi phục mặc định
    [Test]
    public void ADV_AT02_KhoiPhucMacDinh_TraVePhimGoc()
    {
        U.Call(U.Bindings, "ResetAllToDefault");

        Assert.IsTrue(U.TryRebind("MoveUp", 0, "I"));
        Assert.IsTrue(U.TryRebind("Interact", 0, "E"));
        Assert.IsTrue(U.TryRebind("Reload", 0, "T"));

        U.Call(U.Bindings, "ResetAllToDefault");

        Assert.AreEqual("W", U.GetBoundKey("MoveUp", 0));
        Assert.AreEqual("S", U.GetBoundKey("MoveDown", 0));
        Assert.AreEqual("A", U.GetBoundKey("MoveLeft", 0));
        Assert.AreEqual("D", U.GetBoundKey("MoveRight", 0));
        Assert.AreEqual("F", U.GetBoundKey("Interact", 0));
        Assert.AreEqual("R", U.GetBoundKey("Reload", 0));
        Assert.AreEqual("Tab", U.GetBoundKey("Inventory", 0));
        Assert.AreEqual("Q", U.GetBoundKey("DropItem", 0));
    }

    // ADV-AT03: Phím đã đổi vẫn giữ khi mở lại game
    [Test]
    public void ADV_AT03_PhimDaDoi_GiuQuaLanMoGameMoi()
    {
        U.Call(U.Bindings, "ResetAllToDefault");
        Assert.IsTrue(U.TryRebind("MoveUp", 0, "I"));
        Assert.IsTrue(U.TryRebind("Hotbar1", 1, "Z"));

        // Mô phỏng thoát game: xóa dữ liệu trong bộ nhớ.
        U.ReloadBindings();

        Assert.AreEqual("I", U.GetBoundKey("MoveUp", 0));
        Assert.AreEqual("Z", U.GetBoundKey("Hotbar1", 1));
        Assert.AreEqual("A", U.GetBoundKey("MoveLeft", 0));
    }

    // ADV-AT04: Dữ liệu phím lưu bị trùng thì dùng mặc định
    [Test]
    public void ADV_AT04_DuLieuPhimBiTrung_TuVeMacDinh()
    {
        // Game chỉ ghi Warning khi đọc dữ liệu lỗi.
        LogAssert.ignoreFailingMessages = true;

        PlayerPrefs.SetString(
            U.InputPrefKey,
            "{\"version\":1,\"entries\":[" +
            "{\"action\":\"MoveUp\",\"primary\":\"A\",\"secondary\":\"UpArrow\"}]}"
        );
        PlayerPrefs.Save();

        U.ReloadBindings();

        Assert.AreEqual("W", U.GetBoundKey("MoveUp", 0), "Không quay về mặc định khi dữ liệu bị trùng.");
        Assert.AreEqual("A", U.GetBoundKey("MoveLeft", 0));

        // Dữ liệu hỏng hoàn toàn cũng không làm lỗi game.
        PlayerPrefs.SetString(U.InputPrefKey, "{không phải json");
        PlayerPrefs.Save();
        U.ReloadBindings();

        Assert.AreEqual("W", U.GetBoundKey("MoveUp", 0));
    }

    // ADV-AT05: Empty Chance và bảng Loot không hợp lệ
    [Test]
    public void ADV_AT05_LootTable_EmptyChanceVaDongKhongHopLe()
    {
        ScriptableObject rock = Track(U.CreateItem("test_rock", "Material"));

        ScriptableObject alwaysEmpty = Track(
            U.CreateLootTable(100f, 1, 3, true, rock, 1, 1, 5)
        );

        ScriptableObject zeroWeight = Track(
            U.CreateLootTable(0f, 1, 3, true, rock, 0, 1, 5)
        );

        ScriptableObject noItem = Track(
            U.CreateLootTable(0f, 1, 3, true, null, 5, 1, 5)
        );

        for (int seed = 0; seed < 100; seed++)
        {
            Assert.IsEmpty(U.RollLoot(alwaysEmpty, seed), "Empty Chance 100 vẫn có Loot.");
            Assert.IsEmpty(U.RollLoot(zeroWeight, seed), "Dòng trọng số 0 vẫn được rút.");
            Assert.IsEmpty(U.RollLoot(noItem, seed), "Dòng thiếu Item vẫn được rút.");
        }
    }

    // ADV-AT06: Tắt Allow Duplicate thì mỗi vật phẩm chỉ xuất hiện một lần
    [Test]
    public void ADV_AT06_LootTable_KhongTrungDong()
    {
        ScriptableObject bandage = Track(U.CreateItem("test_bandage", "Consumable"));
        ScriptableObject rock = Track(U.CreateItem("test_rock", "Material"));

        ScriptableObject table = Track(
            U.CreateLootTable(
                0f, 5, 5, false,
                bandage, 1, 2, 4,
                rock, 1, 3, 3
            )
        );

        for (int seed = 0; seed < 100; seed++)
        {
            List<KeyValuePair<string, int>> loot = U.RollLoot(table, seed);

            Assert.AreEqual(2, loot.Count, "Seed " + seed + ": có vật phẩm bị rút lặp.");
            Assert.AreNotEqual(loot[0].Key, loot[1].Key);

            foreach (KeyValuePair<string, int> stack in loot)
            {
                if (stack.Key == "test_bandage")
                    Assert.That(stack.Value, Is.InRange(2, 4));
                else
                    Assert.AreEqual(3, stack.Value);
            }
        }
    }

    // ADV-AT07: Spawner bỏ qua loại Zimbo có trọng số không hợp lệ
    [Test]
    public void ADV_AT07_Spawner_TrongSoKhongHopLe_KhongDuocChon()
    {
        Component spawner = U.CreateSpawner(
            createdObjects,
            "Zimbo_Small", 0, 50f,
            "Zimbo_Zero", 0, 0f,
            "Zimbo_NaN", 0, float.NaN,
            "Zimbo_Inf", 0, float.PositiveInfinity,
            "Zimbo_Negative", 0, -5f
        );

        Dictionary<string, int> counts = U.SampleEnemyTypes(spawner, 1, 300);

        Assert.AreEqual(300, U.CountOf(counts, "Zimbo_Small"), "Loại có trọng số lỗi vẫn được chọn.");

        Component empty = U.CreateSpawner(
            createdObjects,
            "Zimbo_Big", 10, 20f
        );

        Assert.AreEqual(
            50,
            U.CountOf(U.SampleEnemyTypes(empty, 1, 50), "null"),
            "Không có loại hợp lệ thì Spawner không được chọn Zimbo."
        );
    }

    // ADV-AT08: Lịch World qua cuối tháng 2 năm thường và năm nhuận
    [UnityTest]
    public IEnumerator ADV_AT08_LichWorld_Thang2NamThuongVaNamNhuan()
    {
        yield return U.LoadWorldTime();

        string original = (string)U.Call(U.WorldTime, "CaptureWorldState");

        try
        {
            U.ApplyWorldTime(new DateTime(2050, 2, 28, 23, 59, 0));
            U.AdvanceWorldSeconds(120d);

            DateTime after2050 = U.CurrentWorldTime();
            Assert.AreEqual(new DateTime(2050, 3, 1), after2050.Date, "2050 không nhuận, phải sang 01/03.");

            U.ApplyWorldTime(new DateTime(2052, 2, 28, 23, 59, 0));
            U.AdvanceWorldSeconds(120d);

            Assert.AreEqual(new DateTime(2052, 2, 29), U.CurrentWorldTime().Date, "2052 là năm nhuận, phải có 29/02.");

            U.AdvanceWorldSeconds(86400d);
            Assert.AreEqual(new DateTime(2052, 3, 1), U.CurrentWorldTime().Date);
        }
        finally
        {
            U.Call(U.WorldTime, "ApplyWorldState", original);
        }
    }

    // ADV-AT09: Blood Moon chỉ diễn ra trong đêm của ngày được chọn
    [UnityTest]
    public IEnumerator ADV_AT09_BloodMoon_ChiTrongDemDuocChon()
    {
        yield return U.LoadWorldTime();

        string original = (string)U.Call(U.WorldTime, "CaptureWorldState");

        try
        {
            int dayStart = (int)U.Get(U.WorldTime, "dayStartHour");
            int nightStart = (int)U.Get(U.WorldTime, "nightStartHour");

            for (int month = 1; month <= 12; month++)
            {
                int moonDay = U.MoonDay(2050, month);

                Assert.That(moonDay, Is.InRange(14, 16), "Tháng " + month + ": ngày Blood Moon ngoài 14–16.");

                DateTime moon = new DateTime(2050, month, moonDay);
                string label = "Tháng " + month + ", ngày " + moonDay + ": ";

                U.ApplyWorldTime(moon.AddHours(nightStart).AddMinutes(30));
                Assert.IsTrue((bool)U.Get(U.WorldTime, "IsBloodMoonNight"), label + "tối không có Blood Moon.");

                U.ApplyWorldTime(moon.AddHours((dayStart + nightStart) / 2));
                Assert.IsFalse((bool)U.Get(U.WorldTime, "IsBloodMoonNight"), label + "ban ngày vẫn là Blood Moon.");

                if (dayStart > 0)
                {
                    U.ApplyWorldTime(moon.AddDays(1).AddMinutes(30));
                    Assert.IsTrue((bool)U.Get(U.WorldTime, "IsBloodMoonNight"), label + "sau nửa đêm Blood Moon kết thúc sớm.");
                }

                U.ApplyWorldTime(moon.AddDays(1).AddHours(dayStart).AddMinutes(30));
                Assert.IsFalse((bool)U.Get(U.WorldTime, "IsBloodMoonNight"), label + "trời sáng vẫn là Blood Moon.");

                U.ApplyWorldTime(moon.AddDays(-1).AddHours(nightStart).AddMinutes(30));
                Assert.IsFalse((bool)U.Get(U.WorldTime, "IsBloodMoonNight"), label + "đêm trước đó cũng là Blood Moon.");
            }
        }
        finally
        {
            U.Call(U.WorldTime, "ApplyWorldState", original);
        }
    }

    // ADV-AT10: Từ chối dữ liệu World Time bị sửa
    [UnityTest]
    public IEnumerator ADV_AT10_WorldTime_TuChoiDuLieuBiSua()
    {
        yield return U.LoadWorldTime();

        string original = (string)U.Call(U.WorldTime, "CaptureWorldState");

        try
        {
            DateTime before = U.CurrentWorldTime();
            DateTime target = new DateTime(2050, 5, 10, 8, 0, 0);
            int realMoon = U.MoonDay(2050, 5);
            int fakeMoon = realMoon == 14 ? 15 : 14;

            Assert.Throws<InvalidOperationException>(
                () => U.Call(U.WorldTime, "ApplyWorldState", U.BuildWorldTimeState(target, fakeMoon)),
                "Chấp nhận ngày Blood Moon không khớp Seed."
            );

            Assert.Throws<InvalidOperationException>(
                () => U.Call(U.WorldTime, "ApplyWorldState", U.BuildWorldTimeState(new DateTime(2049, 12, 31, 12, 0, 0), 15)),
                "Chấp nhận thời gian trước 01/01/2050."
            );

            Assert.Throws<InvalidOperationException>(
                () => U.Call(U.WorldTime, "ApplyWorldState", U.BuildWorldTimeState(target, 20)),
                "Chấp nhận ngày Blood Moon ngoài 14–16."
            );

            // Dữ liệu bị từ chối không được làm thay đổi đồng hồ.
            Assert.That(
                (U.CurrentWorldTime() - before).TotalHours,
                Is.InRange(0d, 1d),
                "Đồng hồ World bị thay đổi sau khi từ chối dữ liệu."
            );
        }
        finally
        {
            U.Call(U.WorldTime, "ApplyWorldState", original);
        }
    }
}
