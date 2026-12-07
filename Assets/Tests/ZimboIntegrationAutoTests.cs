using System;
using System.Collections;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using U = ZimboAutoTestUtil;

/// <summary>
/// 10 test tích hợp: kiểm tra các hệ thống làm việc cùng nhau
/// (Item Database, Hotbar, Loot, phím điều khiển, Menu,
/// Spawner theo ngày World, World Time và Save).
/// </summary>
public class ZimboIntegrationAutoTests : ZimboPlayModeTestBase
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
        U.Call(U.Bindings, "ClearGameplayBlocks");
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
        U.Call(U.Bindings, "ClearGameplayBlocks");
    }

    private ScriptableObject Track(ScriptableObject asset)
    {
        createdAssets.Add(asset);
        return asset;
    }

    // INT-AT01: Item Database và Item Definition
    [Test]
    public void INT_AT01_ItemDatabase_HopLe_VaTimDuocMoiVatPham()
    {
        ScriptableObject database = U.LoadItemDatabase();

        Assert.IsTrue(
            (bool)U.Call(database, "ValidateDatabase", false),
            "Item Database không hợp lệ (trùng ID, thiếu dữ liệu...)."
        );

        IEnumerable items = (IEnumerable)U.Get(database, "Items");
        int count = 0;

        foreach (object item in items)
        {
            string id = (string)U.Get(item, "ItemId");
            object[] args = { id, null };

            bool found = (bool)U.FindMethod(
                    database.GetType(), "TryGetItem", 2)
                .Invoke(database, args);

            Assert.IsTrue(found, "Không tìm thấy item theo ID: " + id);
            Assert.AreSame(item, args[1], "ID trả về sai item: " + id);
            count++;
        }

        Assert.Greater(count, 0, "Item Database đang trống.");
    }

    // INT-AT02: Vũ khí trong Database liên kết đúng WeaponData
    [Test]
    public void INT_AT02_VuKhi_CoWeaponData_VaMaxStackBang1()
    {
        ScriptableObject database = U.LoadItemDatabase();
        int weapons = 0;

        foreach (object item in (IEnumerable)U.Get(database, "Items"))
        {
            if (!(bool)U.Get(item, "IsWeapon"))
                continue;

            string id = (string)U.Get(item, "ItemId");

            UnityEngine.Object weaponData =
                U.Get(item, "WeaponData") as UnityEngine.Object;

            Assert.IsTrue(
                weaponData != null,
                "Vũ khí chưa gán WeaponData: " + id
            );

            Assert.AreEqual(
                1,
                (int)U.Get(item, "MaxStack"),
                "Vũ khí phải có MaxStack = 1: " + id
            );

            weapons++;
        }

        Assert.GreaterOrEqual(
            weapons,
            4,
            "Phải có đủ AK, Pistol, Shotgun và Bat trong Database."
        );
    }

    // INT-AT03: Quy tắc ô Hotbar với dữ liệu item thật
    [Test]
    public void INT_AT03_Hotbar_ChapNhanDungLoaiVatPham()
    {
        ScriptableObject database = U.LoadItemDatabase();
        bool checkedFirearm = false;
        bool checkedMelee = false;
        bool checkedConsumable = false;

        foreach (object item in (IEnumerable)U.Get(database, "Items"))
        {
            string category = U.Get(item, "Category").ToString();
            string id = (string)U.Get(item, "ItemId");

            bool slot1 = (bool)U.Call(item, "CanPlaceInHotbarSlot", 1);
            bool slot2 = (bool)U.Call(item, "CanPlaceInHotbarSlot", 2);
            bool slot3 = (bool)U.Call(item, "CanPlaceInHotbarSlot", 3);
            bool slot4 = (bool)U.Call(item, "CanPlaceInHotbarSlot", 4);

            switch (category)
            {
                case "Firearm":
                    Assert.IsTrue(slot1 && slot2, id + " phải vào được ô 1 và 2.");
                    Assert.IsFalse(slot3 || slot4, id + " không được vào ô 3, 4.");
                    checkedFirearm = true;
                    break;

                case "MeleeWeapon":
                    Assert.IsTrue(slot3, id + " phải vào được ô 3.");
                    Assert.IsFalse(slot1 || slot2 || slot4, id + " chỉ được vào ô 3.");
                    checkedMelee = true;
                    break;

                case "Consumable":
                    Assert.IsTrue(slot4, id + " phải vào được ô 4.");
                    Assert.IsFalse(slot1 || slot2 || slot3, id + " chỉ được vào ô 4.");
                    checkedConsumable = true;
                    break;
            }

            Assert.IsFalse(
                (bool)U.Call(item, "CanPlaceInHotbarSlot", 5),
                "Hotbar chỉ có 4 ô."
            );
        }

        Assert.IsTrue(
            checkedFirearm && checkedMelee && checkedConsumable,
            "Database thiếu súng, vũ khí cận chiến hoặc vật phẩm tiêu hao."
        );
    }

    // INT-AT04: Loot Table chia Stack theo MaxStack của Item
    [Test]
    public void INT_AT04_LootTable_ChiaStackTheoMaxStack()
    {
        ScriptableObject bandage = Track(U.CreateItem("test_bandage", "Consumable"));

        Assert.AreEqual(25, (int)U.Get(bandage, "MaxStack"));

        ScriptableObject table = Track(
            U.CreateLootTable(0f, 1, 1, true, bandage, 1, 30, 30)
        );

        List<KeyValuePair<string, int>> loot = U.RollLoot(table, 123);

        Assert.AreEqual(2, loot.Count, "30 Bandage phải chia thành 2 Stack.");
        Assert.AreEqual(25, loot[0].Value);
        Assert.AreEqual(5, loot[1].Value);
        Assert.AreEqual("test_bandage", loot[0].Key);
    }

    // INT-AT05: Loot Table rơi vũ khí, mỗi Stack chỉ 1 khẩu
    [Test]
    public void INT_AT05_LootTable_VuKhiMoiStackChiMotKhau()
    {
        ScriptableObject ak = Track(U.CreateItem("test_ak", "Firearm"));

        ScriptableObject table = Track(
            U.CreateLootTable(0f, 1, 1, true, ak, 1, 3, 3)
        );

        List<KeyValuePair<string, int>> loot = U.RollLoot(table, 7);

        Assert.AreEqual(3, loot.Count, "3 khẩu AK phải tách thành 3 vật phẩm.");

        foreach (KeyValuePair<string, int> stack in loot)
            Assert.AreEqual(1, stack.Value, "Một Stack vũ khí chỉ có 1 khẩu.");
    }

    // INT-AT06: Cùng Seed thì Loot giống nhau (không sinh lại khác đi)
    [Test]
    public void INT_AT06_LootTable_CungSeed_ChoCungKetQua()
    {
        ScriptableObject bandage = Track(U.CreateItem("test_bandage", "Consumable"));
        ScriptableObject rock = Track(U.CreateItem("test_rock", "Material"));
        ScriptableObject pistol = Track(U.CreateItem("test_pistol", "Firearm"));

        ScriptableObject table = Track(
            U.CreateLootTable(
                20f, 1, 4, true,
                bandage, 5, 1, 6,
                rock, 3, 2, 10,
                pistol, 1, 1, 1
            )
        );

        for (int seed = 0; seed < 50; seed++)
        {
            CollectionAssert.AreEqual(
                U.RollLoot(table, seed),
                U.RollLoot(table, seed),
                "Seed " + seed + " cho hai kết quả Loot khác nhau."
            );
        }
    }

    // INT-AT07: Đổi phím trong Settings được dùng cho điều khiển
    [Test]
    public void INT_AT07_DoiPhimDiLen_ApDungChoDieuKhien()
    {
        U.Call(U.Bindings, "ResetAllToDefault");

        Assert.AreEqual("W", U.GetBoundKey("MoveUp", 0));
        Assert.IsTrue(U.TryRebind("MoveUp", 0, "I"), "Không đổi được phím đi lên.");

        Assert.AreEqual("I", U.GetBoundKey("MoveUp", 0));

        object[] args = { U.Key("W"), null, 0 };

        bool wStillUsed = (bool)U.FindMethod(U.Bindings, "TryFindKeyOwner", 3)
            .Invoke(null, args);

        Assert.IsFalse(wStillUsed, "Phím W vẫn còn được gán cho một hành động.");
        Assert.AreEqual("UpArrow", U.GetBoundKey("MoveUp", 1), "Phím phụ không được thay đổi.");
    }

    // INT-AT08: Menu Tạm dừng chặn và mở lại input gameplay
    [Test]
    public void INT_AT08_MenuTamDung_ChanVaMoLaiInputGameplay()
    {
        Assert.IsFalse((bool)U.Get(U.Bindings, "GameplayInputBlocked"));

        // Pause mở, sau đó mở thêm Settings bên trong.
        U.Call(U.Bindings, "PushGameplayBlock");
        U.Call(U.Bindings, "PushGameplayBlock");

        U.Call(U.Bindings, "PopGameplayBlock");
        Assert.IsTrue(
            (bool)U.Get(U.Bindings, "GameplayInputBlocked"),
            "Đóng Settings nhưng Pause vẫn mở thì input phải còn bị chặn."
        );

        U.Call(U.Bindings, "PopGameplayBlock");
        Assert.IsFalse((bool)U.Get(U.Bindings, "GameplayInputBlocked"));

        // Pop thừa không được làm âm bộ đếm.
        U.Call(U.Bindings, "PopGameplayBlock");
        U.Call(U.Bindings, "PushGameplayBlock");
        Assert.IsTrue((bool)U.Get(U.Bindings, "GameplayInputBlocked"));

        // Đổi Scene xóa toàn bộ cờ chặn.
        U.Call(U.Bindings, "ClearGameplayBlocks");
        Assert.IsFalse((bool)U.Get(U.Bindings, "GameplayInputBlocked"));
    }

    // INT-AT09: Spawner dùng ngày World để mở khóa Zimbo Big
    [Test]
    public void INT_AT09_Spawner_ZimboBig_ChiXuatHienTuNgay10()
    {
        Component spawner = U.CreateSpawner(
            createdObjects,
            "Zimbo_Small", 0, 70f,
            "Zimbo_Big", 10, 20f,
            "Zimbo_Axe", 25, 10f
        );

        Dictionary<string, int> day9 = U.SampleEnemyTypes(spawner, 9, 300);

        Assert.AreEqual(0, U.CountOf(day9, "Zimbo_Big"), "Zimbo Big xuất hiện trước ngày 10.");
        Assert.AreEqual(0, U.CountOf(day9, "Zimbo_Axe"), "Zimbo Axe xuất hiện trước ngày 25.");
        Assert.AreEqual(300, U.CountOf(day9, "Zimbo_Small"));

        Dictionary<string, int> day10 = U.SampleEnemyTypes(spawner, 10, 300);

        Assert.Greater(U.CountOf(day10, "Zimbo_Big"), 0, "Ngày 10 chưa có Zimbo Big.");
        Assert.AreEqual(0, U.CountOf(day10, "Zimbo_Axe"));

        Dictionary<string, int> day25 = U.SampleEnemyTypes(spawner, 25, 600);

        Assert.Greater(U.CountOf(day25, "Zimbo_Axe"), 0, "Ngày 25 chưa có Zimbo Axe.");
    }

    // INT-AT10: World Time lưu rồi tải lại đúng ngày giờ và ngày Blood Moon
    [UnityTest]
    public IEnumerator INT_AT10_WorldTime_LuuVaTaiLai_GiuNguyenNgayGio()
    {
        yield return U.LoadWorldTime();

        string original = (string)U.Call(U.WorldTime, "CaptureWorldState");

        try
        {
            DateTime saved = U.CurrentWorldTime();
            int savedMoonDay = (int)U.Get(U.WorldTime, "BloodMoonDay");
            string snapshot = (string)U.Call(U.WorldTime, "CaptureWorldState");

            // Cho thời gian trôi thêm 3 ngày World.
            U.AdvanceWorldSeconds(3 * 86400d);
            Assert.AreNotEqual(saved, U.CurrentWorldTime());

            U.Call(U.WorldTime, "ApplyWorldState", snapshot);

            Assert.AreEqual(saved, U.CurrentWorldTime(), "Thời gian không trở về mốc đã lưu.");
            Assert.AreEqual(savedMoonDay, (int)U.Get(U.WorldTime, "BloodMoonDay"));
        }
        finally
        {
            U.Call(U.WorldTime, "ApplyWorldState", original);
        }
    }
}
