using System;
using System.Collections.Generic;
using System.Text;
using Unity.Collections;
using Unity.Netcode;
using UnityEngine;

/// <summary>
/// Chỉ số được thẻ nâng cấp tác động.
/// Không đổi số của giá trị đã có (lưu theo ID thẻ).
/// </summary>
public enum ZimboUpgradeStat
{
    Damage = 0,
    FireRate = 1,
    ReloadSpeed = 2,
    MoveSpeed = 3,
    MaxHealth = 4,
    HealthRegen = 5,
    MagnetRange = 6,
    SurvivalDrain = 7,
    Armor = 8,
    XpGain = 9,
    CoinGain = 10,
    DashCooldown = 11,
    DashPower = 12,
    Accuracy = 13,
    ExtraProjectiles = 14,
    MeleeRange = 15,
    WildShots = 16,
    HeavySwing = 17,
    Incendiary = 18,
    ToxicDash = 19,
    Lifesteal = 20,
    ChainShock = 21,
    Cryo = 22,
    Executioner = 23,
    Adrenaline = 24,
    LastStand = 25,
    GlassCannon = 26,
    Overclock = 27
}

/// <summary>
/// Một loại thẻ nâng cấp. Chỉnh trong Inspector của prefab Player.
/// </summary>
[Serializable]
public sealed class ZimboUpgradeCard
{
    [Tooltip("ID ổn định để lưu World. Không đổi sau khi phát hành.")]
    public string id;

    [Tooltip("Tên hiển thị trên thẻ (tiếng Anh).")]
    public string title;

    [Tooltip("Mô tả hiển thị. {0} = giá trị mỗi cấp thẻ.")]
    public string description;

    [Tooltip("Chỉ số được tăng.")]
    public ZimboUpgradeStat stat;

    [Tooltip(
        "Giá trị mỗi lần chọn.\n" +
        "Damage/FireRate/Reload/Move/MaxHP/Magnet: tỉ lệ (0.1 = +10%).\n" +
        "HealthRegen: HP mỗi giây.\n" +
        "SurvivalDrain: tỉ lệ giảm tốc độ Đói/Khát (0.1 = -10%)."
    )]
    public float valuePerStack = 0.1f;

    [Tooltip("Số lần chọn tối đa.")]
    [Min(1)]
    public int maxStacks = 5;

    [Tooltip("Trọng số xuất hiện (cao = hay gặp).")]
    [Min(1)]
    public int weight = 10;

    [Tooltip("Màu viền thẻ.")]
    public Color color = Color.white;

    public ZimboUpgradeCard(string id, string title, string description, ZimboUpgradeStat stat, float value, int maxStacks, int weight, Color color)
    {
        this.id = id;
        this.title = title;
        this.description = description;
        this.stat = stat;
        valuePerStack = value;
        this.maxStacks = maxStacks;
        this.weight = weight;
        this.color = color;
    }

    public string FormatDescription()
    {
        float shown = stat == ZimboUpgradeStat.HealthRegen ||
                      stat == ZimboUpgradeStat.ExtraProjectiles ||
                      stat == ZimboUpgradeStat.Incendiary ||
                      stat == ZimboUpgradeStat.ToxicDash
            ? valuePerStack
            : valuePerStack * 100f;

        try
        {
            return string.Format(description ?? string.Empty, shown.ToString("0.#"));
        }
        catch (FormatException)
        {
            return description;
        }
    }
}

/// <summary>
/// XP / Level / Thẻ nâng cấp của Player Online (Server quyết định).
/// - Zimbo chết rơi viên XP; viên bay về Player trong phạm vi hút
///   và chỉ cộng khi chạm (ZimboOnlineXpDirector).
/// - Lên cấp: nhận 1 lượt chọn thẻ, chọn 1 trong vài thẻ ngẫu nhiên.
/// - Có thể nhặt thẻ hiếm ngoài World (+1 lượt chọn).
/// - Chết vẫn giữ Level, XP và thẻ đã nhận.
/// World Online không dừng khi chọn thẻ.
/// </summary>
[DisallowMultipleComponent]
[RequireComponent(typeof(ZimboOnlinePlayerSurvival))]
public sealed class ZimboOnlinePlayerProgression : NetworkBehaviour
{
    public static readonly List<ZimboOnlinePlayerProgression> Active =
        new List<ZimboOnlinePlayerProgression>();

    public static ZimboOnlinePlayerProgression Local { get; private set; }

    [Header("1. XP / Level")]

    [Tooltip("XP cần để từ Level 1 lên Level 2.")]
    [Min(1f)]
    [SerializeField]
    private float xpBase = 20f;

    [Tooltip("Hệ số tăng XP cần mỗi Level (1.25 = +25% mỗi cấp).")]
    [Min(1f)]
    [SerializeField]
    private float xpGrowth = 1.35f;

    [Tooltip("Level tối đa.")]
    [Min(2)]
    [SerializeField]
    private int maxLevel = 99;

    [Header("2. Hút XP")]

    [Tooltip("Bán kính hút viên XP mặc định (đơn vị World).")]
    [Min(0.5f)]
    [SerializeField]
    private float baseMagnetRadius = 3.5f;

    [Header("3. Thẻ nâng cấp")]

    [Tooltip("Số thẻ ngẫu nhiên đưa ra mỗi lần chọn.")]
    [Range(1, 5)]
    [SerializeField]
    private int cardsOffered = 3;

    [Tooltip("Danh sách thẻ nâng cấp. ID phải duy nhất.")]
    [SerializeField]
    private List<ZimboUpgradeCard> cards = new List<ZimboUpgradeCard>
    {
        new ZimboUpgradeCard("dmg", "Hollow Points", "+{0}% damage", ZimboUpgradeStat.Damage, 0.12f, 8, 10, new Color(1f, 0.4f, 0.3f)),
        new ZimboUpgradeCard("rate", "Trigger Discipline", "+{0}% fire rate", ZimboUpgradeStat.FireRate, 0.1f, 6, 9, new Color(1f, 0.75f, 0.3f)),
        new ZimboUpgradeCard("reload", "Speed Loader", "+{0}% reload speed", ZimboUpgradeStat.ReloadSpeed, 0.15f, 5, 8, new Color(0.95f, 0.9f, 0.4f)),
        new ZimboUpgradeCard("move", "Light Feet", "+{0}% move speed", ZimboUpgradeStat.MoveSpeed, 0.07f, 5, 9, new Color(0.45f, 0.9f, 1f)),
        new ZimboUpgradeCard("hp", "Thick Skin", "+{0}% max HP", ZimboUpgradeStat.MaxHealth, 0.15f, 6, 10, new Color(0.4f, 1f, 0.45f)),
        new ZimboUpgradeCard("regen", "Second Wind", "Regenerate {0} HP/s", ZimboUpgradeStat.HealthRegen, 0.3f, 5, 6, new Color(0.55f, 1f, 0.7f)),
        new ZimboUpgradeCard("magnet", "Scavenger", "+{0}% XP pickup range", ZimboUpgradeStat.MagnetRange, 0.3f, 4, 7, new Color(0.7f, 0.55f, 1f)),
        new ZimboUpgradeCard("drain", "Iron Stomach", "-{0}% hunger & thirst drain", ZimboUpgradeStat.SurvivalDrain, 0.12f, 4, 6, new Color(1f, 0.6f, 0.85f))
    };

    // Thẻ bổ sung (thêm bằng code để không phải sửa prefab Player).
    // Tự gắn vào cuối danh sách nếu chưa có ID → thứ tự giống nhau trên mọi máy.
    private static readonly ZimboUpgradeCard[] ExtraCards =
    {
        new ZimboUpgradeCard("armor", "Kevlar Vest", "-{0}% damage taken", ZimboUpgradeStat.Armor, 0.07f, 5, 8, new Color(0.6f, 0.7f, 0.85f)),
        new ZimboUpgradeCard("xpgain", "Quick Learner", "+{0}% XP gained", ZimboUpgradeStat.XpGain, 0.12f, 5, 9, new Color(0.45f, 0.95f, 0.85f)),
        new ZimboUpgradeCard("coins", "Scrounger", "+{0}% coins picked up", ZimboUpgradeStat.CoinGain, 0.2f, 5, 9, new Color(1f, 0.85f, 0.3f)),
        new ZimboUpgradeCard("juggernaut", "Juggernaut", "+{0}% max HP", ZimboUpgradeStat.MaxHealth, 0.25f, 2, 4, new Color(0.25f, 0.9f, 0.35f)),
        new ZimboUpgradeCard("deadeye", "Deadeye", "+{0}% damage", ZimboUpgradeStat.Damage, 0.2f, 2, 4, new Color(1f, 0.25f, 0.2f)),
        new ZimboUpgradeCard("dash_cooldown", "Quick Step", "-{0}% dash cooldown", ZimboUpgradeStat.DashCooldown, 0.12f, 4, 7, new Color(0.3f, 0.95f, 1f)),
        new ZimboUpgradeCard("dash_power", "Burst Step", "+{0}% dash speed", ZimboUpgradeStat.DashPower, 0.15f, 4, 7, new Color(0.5f, 0.85f, 1f)),
        new ZimboUpgradeCard("steady_aim", "Marksman", "+{0}% damage", ZimboUpgradeStat.Damage, 0.08f, 5, 6, new Color(1f, 0.55f, 0.35f)),
        new ZimboUpgradeCard("combat_drills", "Combat Drills", "+{0}% fire rate", ZimboUpgradeStat.FireRate, 0.08f, 5, 6, new Color(1f, 0.78f, 0.38f)),
        new ZimboUpgradeCard("quick_hands", "Quick Hands", "+{0}% reload speed", ZimboUpgradeStat.ReloadSpeed, 0.1f, 5, 6, new Color(0.95f, 0.88f, 0.48f)),
        new ZimboUpgradeCard("parkour_training", "Parkour Training", "+{0}% move speed", ZimboUpgradeStat.MoveSpeed, 0.05f, 5, 5, new Color(0.45f, 0.9f, 1f)),
        new ZimboUpgradeCard("field_medic", "Field Medic", "Regenerate {0} HP/s", ZimboUpgradeStat.HealthRegen, 0.2f, 5, 5, new Color(0.45f, 1f, 0.65f)),
        new ZimboUpgradeCard("precision", "Steady Aim", "-{0}% bullet spread", ZimboUpgradeStat.Accuracy, 0.15f, 5, 7, new Color(0.55f, 0.85f, 1f)),
        new ZimboUpgradeCard("extra_rounds", "Extra Rounds", "+{0} projectile per shot (-15% damage each bullet)", ZimboUpgradeStat.ExtraProjectiles, 1f, 2, 4, new Color(1f, 0.72f, 0.3f)),
        new ZimboUpgradeCard("bat_reach", "Long Reach", "+{0}% bat attack range", ZimboUpgradeStat.MeleeRange, 0.12f, 5, 6, new Color(0.7f, 0.95f, 0.65f)),
        new ZimboUpgradeCard("wild_shots", "Wild Shots", "+{0}% gun damage, wider bullet spread", ZimboUpgradeStat.WildShots, 0.15f, 3, 6, new Color(1f, 0.45f, 0.55f)),
        new ZimboUpgradeCard("heavy_swing", "Heavy Swing", "+{0}% bat damage, -8% move speed", ZimboUpgradeStat.HeavySwing, 0.25f, 3, 6, new Color(0.85f, 0.6f, 0.4f)),
        new ZimboUpgradeCard("incendiary", "Incendiary Rounds", "Bullets set Zimbo on fire: {0} damage/s for 3s", ZimboUpgradeStat.Incendiary, 5f, 3, 5, new Color(1f, 0.5f, 0.15f)),
        new ZimboUpgradeCard("toxic_dash", "Toxic Trail", "Dashing leaves a poison cloud: {0} damage/s", ZimboUpgradeStat.ToxicDash, 8f, 3, 5, new Color(0.5f, 0.95f, 0.3f)),
        new ZimboUpgradeCard("blood_pact", "Blood Pact", "Heal {0}% of damage dealt", ZimboUpgradeStat.Lifesteal, 0.03f, 3, 5, new Color(0.85f, 0.15f, 0.25f)),
        new ZimboUpgradeCard("static_charge", "Static Charge", "{0}% chance hits arc to 2 nearby Zimbo", ZimboUpgradeStat.ChainShock, 0.12f, 3, 5, new Color(0.55f, 0.9f, 1f)),
        new ZimboUpgradeCard("cryo_rounds", "Cryo Rounds", "Bullets slow Zimbo by {0}% for 2s", ZimboUpgradeStat.Cryo, 0.15f, 3, 6, new Color(0.6f, 0.85f, 1f)),
        new ZimboUpgradeCard("executioner", "Executioner", "+{0}% damage to Zimbo below 35% HP", ZimboUpgradeStat.Executioner, 0.3f, 3, 6, new Color(0.75f, 0.2f, 0.2f)),
        new ZimboUpgradeCard("adrenaline", "Adrenaline Rush", "Kills give +{0}% move speed for 3s", ZimboUpgradeStat.Adrenaline, 0.12f, 3, 7, new Color(1f, 0.6f, 0.2f)),
        new ZimboUpgradeCard("last_stand", "Last Stand", "+{0}% damage while below 35% HP", ZimboUpgradeStat.LastStand, 0.2f, 3, 6, new Color(1f, 0.3f, 0.3f)),
        new ZimboUpgradeCard("glass_cannon", "Glass Cannon", "+{0}% damage, -10% max HP", ZimboUpgradeStat.GlassCannon, 0.2f, 2, 4, new Color(0.8f, 0.95f, 1f)),
        new ZimboUpgradeCard("overclock", "Overclock", "+{0}% fire rate, -10% reload speed", ZimboUpgradeStat.Overclock, 0.15f, 3, 6, new Color(1f, 0.8f, 0.2f))
    };

    // Mỗi bậc Glass Cannon giảm bấy nhiêu máu tối đa.
    private const float GlassCannonHealthPerStack = 0.1f;

    // Mỗi bậc Overclock giảm bấy nhiêu tốc độ nạp đạn.
    private const float OverclockReloadPerStack = 0.1f;

    // Thời gian tăng tốc của Adrenaline Rush sau mỗi lần hạ Zimbo.
    private const float AdrenalineDuration = 3f;

    // ---------- Giới hạn cân bằng (tổng mọi thẻ cộng lại) ----------
    private const float MaxDamageBonus = 2f;        // tối đa x3 sát thương
    private const float MaxFireRateBonus = 0.9f;    // tối đa x1.9 tốc độ bắn
    private const float MaxReloadBonus = 0.8f;      // tối đa x1.8 tốc độ nạp
    private const float MinSpeedMultiplier = 0.5f;
    private const float MaxSpeedMultiplier = 1.5f;  // trước Adrenaline
    private const float MaxRegenPerSecond = 2f;
    private const float MaxLifesteal = 0.1f;
    private const float MaxChainChance = 0.35f;

    // Mỗi bậc Wild Shots cộng thêm bấy nhiêu độ tản đạn.
    private const float WildShotsSpreadPerStack = 6f;

    // Mỗi bậc Heavy Swing giảm bấy nhiêu tốc độ chạy.
    private const float HeavySwingSlowPerStack = 0.08f;

    private readonly NetworkVariable<int> syncedLevel = new NetworkVariable<int>(1);
    private readonly NetworkVariable<int> syncedXp = new NetworkVariable<int>(0);
    private readonly NetworkVariable<int> syncedPending = new NetworkVariable<int>(0);
    private readonly NetworkVariable<float> syncedMagnet = new NetworkVariable<float>(3.5f);
    private readonly NetworkVariable<FixedString32Bytes> syncedOffer = new NetworkVariable<FixedString32Bytes>();
    private readonly NetworkVariable<FixedString128Bytes> syncedCounts = new NetworkVariable<FixedString128Bytes>();

    private ZimboOnlinePlayerSurvival survival;
    private ZimboOnlinePlayerHealth health;
    private ZimboPlayerHealth localHealth;
    private ZimboOnlineWeaponCombat combat;

    private int[] counts;
    private bool loaded;
    private float regenPerSecond;
    private float regenBuffer;
    private int lastShownLevel = -1;
    // Level nạp từ Save ngay sau khi vào World không được tính là lên cấp.
    private float spawnTime;

    /// <summary>Client: vừa lên cấp (HUD + hiệu ứng).</summary>
    public event Action<int> LeveledUp;

    /// <summary>Client chủ: vừa nhận XP.</summary>
    public event Action<int> XpGained;

    public IReadOnlyList<ZimboUpgradeCard> Cards => cards;
    public int Level => syncedLevel.Value;
    public int Xp => syncedXp.Value;
    public int XpToNext => XpForLevel(syncedLevel.Value);
    public float Xp01 => Level >= maxLevel ? 1f : Mathf.Clamp01((float)Xp / Mathf.Max(1, XpToNext));
    public int PendingCards => syncedPending.Value;
    public float MagnetRadius => syncedMagnet.Value;

    /// <summary>Hệ số tốc độ chạy từ thẻ (Server).</summary>
    public float SpeedMultiplier { get; private set; } = 1f;

    /// <summary>Hệ số tốc độ giảm Đói/Khát từ thẻ (Server).</summary>
    public float DrainMultiplier { get; private set; } = 1f;

    /// <summary>Hệ số XP nhận được (Server).</summary>
    public float XpMultiplier { get; private set; } = 1f;

    /// <summary>Hệ số tiền nhặt được (Server).</summary>
    public float CoinMultiplier { get; private set; } = 1f;
    public float DashCooldownMultiplier { get; private set; } = 1f;
    public float DashPowerMultiplier { get; private set; } = 1f;
    public float MeleeRangeMultiplier { get; private set; } = 1f;

    /// <summary>Tăng tốc tạm thời sau khi hạ Zimbo (0 = chưa có thẻ). Server.</summary>
    public float AdrenalineSpeedBonus { get; private set; }

    private float baseSpeedMultiplier = 1f;
    private float adrenalineUntil;

    /// <summary>Server: vừa hạ một Zimbo (thẻ Adrenaline Rush).</summary>
    public void TriggerAdrenalineServer()
    {
        if (!IsServer || AdrenalineSpeedBonus <= 0f)
            return;

        adrenalineUntil = Time.time + AdrenalineDuration;
        SpeedMultiplier = baseSpeedMultiplier * (1f + AdrenalineSpeedBonus);
    }

    /// <summary>Sát thương/giây của khói độc khi lướt (0 = chưa có thẻ). Server.</summary>
    public float ToxicDashDamagePerSecond { get; private set; }

    /// <summary>Server: thả một đám khói độc tại vị trí (gọi khi đang lướt).</summary>
    public void SpawnToxicCloudServer(Vector3 position)
    {
        if (!IsServer || !IsSpawned || ToxicDashDamagePerSecond <= 0f)
            return;

        ZimboToxicCloud.Spawn(position, ToxicDashDamagePerSecond, true);
        ToxicCloudVisualRpc(position);
    }

    [Rpc(SendTo.NotServer)]
    private void ToxicCloudVisualRpc(Vector3 position)
    {
        ZimboToxicCloud.Spawn(position, 0f, false);
    }

    public int CardIndexOf(string cardId)
    {
        return cards.FindIndex(c => c != null && c.id == cardId);
    }

    public bool IsCardMaxed(int index)
    {
        return index >= 0 && index < cards.Count && GetCount(index) >= cards[index].maxStacks;
    }

    /// <summary>Server: cộng một bậc thẻ (mua từ máy bán hàng). False nếu đã tối đa.</summary>
    public bool TryGrantCardServer(int index)
    {
        if (!IsServer || !loaded || counts == null || index < 0 || index >= cards.Count)
            return false;

        if (counts[index] >= cards[index].maxStacks)
            return false;

        counts[index]++;
        ApplyEffectsServer();
        WriteStatsServer();
        return true;
    }

    private void Awake()
    {
        survival = GetComponent<ZimboOnlinePlayerSurvival>();
        health = GetComponent<ZimboOnlinePlayerHealth>();
        localHealth = GetComponent<ZimboPlayerHealth>();
        combat = GetComponent<ZimboOnlineWeaponCombat>();

        foreach (ZimboUpgradeCard extra in ExtraCards)
        {
            if (cards.FindIndex(c => c != null && c.id == extra.id) < 0)
                cards.Add(new ZimboUpgradeCard(extra.id, extra.title, extra.description, extra.stat, extra.valuePerStack, extra.maxStacks, extra.weight, extra.color));
        }

        counts = new int[cards.Count];
    }

    public override void OnNetworkSpawn()
    {
        if (!Active.Contains(this))
            Active.Add(this);

        if (IsOwner)
            Local = this;

        ZimboOnlineXpDirector.EnsureInstance();
        syncedLevel.OnValueChanged += OnLevelChanged;
        lastShownLevel = syncedLevel.Value;
        spawnTime = Time.unscaledTime;

        if (IsServer)
            syncedMagnet.Value = baseMagnetRadius;

        // INT-DF-11: Player vào sau nhận các viên XP đang có trên World.
        if (IsServer && !IsOwner)
        {
            ZimboOnlineXpDirector director = ZimboOnlineXpDirector.Instance;

            if (director)
                director.ServerSendSnapshot(this);
        }
    }

    public override void OnNetworkDespawn()
    {
        Active.Remove(this);
        syncedLevel.OnValueChanged -= OnLevelChanged;

        if (Local == this)
            Local = null;
    }

    private void OnLevelChanged(int previous, int current)
    {
        if (current > previous && lastShownLevel >= 0 && Time.unscaledTime - spawnTime > 3f)
        {
            LeveledUp?.Invoke(current);
            ZimboVfx.Sparkle(transform.position + Vector3.up * 0.8f, new Color(0.5f, 1f, 0.9f), 40, 1.2f, 0.14f);
            // Cột sáng + vòng sóng khi lên cấp (mọi máy đều thấy).
            ZimboVfx.Pillar(transform.position, new Color(1f, 0.85f, 0.35f), 70, 4.5f);
            ZimboVfx.Shockwave(transform.position, new Color(0.5f, 1f, 0.9f), 3.2f, 56);
            ZimboCameraShake.Add(0.25f, transform.position);
        }

        lastShownLevel = current;
    }

    public int XpForLevel(int level)
    {
        // Thêm hệ số tăng tuyến tính để cấp cao cần nhiều XP hơn hẳn.
        int steps = Mathf.Max(0, level - 1);
        return Mathf.Max(1, Mathf.RoundToInt(xpBase * Mathf.Pow(xpGrowth, steps) * (1f + 0.2f * steps)));
    }

    public int GetCount(int cardIndex)
    {
        string raw = syncedCounts.Value.ToString();

        if (string.IsNullOrEmpty(raw))
            return 0;

        string[] parts = raw.Split(',');
        return cardIndex >= 0 && cardIndex < parts.Length && int.TryParse(parts[cardIndex], out int value) ? value : 0;
    }

    /// <summary>Client: chỉ số thẻ đang được đưa ra (rỗng nếu không có).</summary>
    public List<int> GetOffer()
    {
        List<int> result = new List<int>();
        string raw = syncedOffer.Value.ToString();

        if (string.IsNullOrEmpty(raw))
            return result;

        foreach (string part in raw.Split(','))
        {
            if (int.TryParse(part, out int index) && index >= 0 && index < cards.Count)
                result.Add(index);
        }

        return result;
    }

    // ==================================================
    // SERVER
    // ==================================================

    private void Update()
    {
        if (!IsServer || !IsSpawned)
            return;

        if (!loaded)
        {
            if (survival && survival.StatsLoaded && survival.ServerStats != null)
                LoadServer(survival.ServerStats);

            return;
        }

        if (adrenalineUntil > 0f && Time.time >= adrenalineUntil)
        {
            adrenalineUntil = 0f;
            SpeedMultiplier = baseSpeedMultiplier;
        }

        if (regenPerSecond > 0f && health && !health.IsDead && health.CurrentHealth < health.MaxHealth)
        {
            regenBuffer += regenPerSecond * Time.deltaTime;

            if (regenBuffer >= 1f)
            {
                float amount = Mathf.Floor(regenBuffer);
                regenBuffer -= amount;
                health.HealOnServer(amount, ZimboHealingSource.Other);
            }
        }
    }

    private void LoadServer(ZimboPlayerStatsData data)
    {
        loaded = true;
        counts = new int[cards.Count];

        if (!string.IsNullOrEmpty(data.cards))
        {
            foreach (string pair in data.cards.Split(';'))
            {
                string[] kv = pair.Split(':');

                if (kv.Length != 2 || !int.TryParse(kv[1], out int count))
                    continue;

                int index = cards.FindIndex(c => c != null && c.id == kv[0]);

                if (index >= 0)
                    counts[index] = Mathf.Clamp(count, 0, cards[index].maxStacks);
            }
        }

        syncedLevel.Value = Mathf.Clamp(data.level, 1, maxLevel);
        syncedXp.Value = Mathf.Max(0, data.xp);
        syncedPending.Value = Mathf.Max(0, data.pendingCards);
        ApplyEffectsServer();

        if (syncedPending.Value > 0)
            RollOfferServer();
    }

    private void WriteStatsServer()
    {
        ZimboPlayerStatsData data = survival ? survival.ServerStats : null;

        if (data == null)
            return;

        data.level = syncedLevel.Value;
        data.xp = syncedXp.Value;
        data.pendingCards = syncedPending.Value;

        StringBuilder builder = new StringBuilder();

        for (int i = 0; i < counts.Length; i++)
        {
            if (counts[i] <= 0)
                continue;

            if (builder.Length > 0)
                builder.Append(';');

            builder.Append(cards[i].id).Append(':').Append(counts[i]);
        }

        data.cards = builder.ToString();
    }

    public void AddXpServer(int amount)
    {
        if (!IsServer || !loaded || amount <= 0)
            return;

        // Thẻ Quick Learner.
        amount = Mathf.Max(1, Mathf.RoundToInt(amount * XpMultiplier));
        int xp = syncedXp.Value + amount;
        int level = syncedLevel.Value;
        int gained = 0;

        while (level < maxLevel && xp >= XpForLevel(level))
        {
            xp -= XpForLevel(level);
            level++;
            gained++;
        }

        if (level >= maxLevel)
            xp = 0;

        syncedXp.Value = xp;

        if (gained > 0)
        {
            syncedLevel.Value = level;
            syncedPending.Value += gained;

            if (syncedOffer.Value.IsEmpty)
                RollOfferServer();
        }

        WriteStatsServer();
        XpGainedRpc(amount);
    }

    /// <summary>Admin: tặng số lượt chọn thẻ nâng cấp.</summary>
    public bool AdminAddPendingCardsServer(int count)
    {
        if (!IsServer || !loaded || count <= 0)
            return false;

        syncedPending.Value = Mathf.Clamp(syncedPending.Value + count, 0, 999);

        if (syncedOffer.Value.IsEmpty)
            RollOfferServer();

        WriteStatsServer();
        CardFoundRpc();
        return true;
    }

    /// <summary>Admin: đặt cấp độ. Lên cấp được cộng lượt chọn thẻ tương ứng.</summary>
    public bool AdminSetLevelServer(int level)
    {
        if (!IsServer || !loaded)
            return false;

        level = Mathf.Clamp(level, 1, maxLevel);
        int gained = level - syncedLevel.Value;

        syncedLevel.Value = level;
        syncedXp.Value = 0;

        if (gained > 0)
        {
            syncedPending.Value += gained;

            if (syncedOffer.Value.IsEmpty)
                RollOfferServer();
        }

        WriteStatsServer();
        return true;
    }

    public int MaxLevel => maxLevel;

    /// <summary>Server: nhặt thẻ hiếm ngoài World.</summary>
    public void AddPendingCardServer()
    {
        if (!IsServer || !loaded)
            return;

        syncedPending.Value++;

        if (syncedOffer.Value.IsEmpty)
            RollOfferServer();

        WriteStatsServer();
        CardFoundRpc();
    }

    // ---------- Viên XP (ZimboOnlineXpDirector mượn RPC của Player) ----------

    public void BroadcastOrbSpawn(int id, Vector3 position, int amount)
    {
        if (IsServer && IsSpawned)
            OrbSpawnRpc(id, position, amount);
    }

    public void BroadcastOrbCollect(int id)
    {
        if (IsServer && IsSpawned)
            OrbCollectRpc(id, NetworkObjectId);
    }

    [Rpc(SendTo.NotServer)]
    private void OrbSpawnRpc(int id, Vector3 position, int amount)
    {
        ZimboOnlineXpDirector director = ZimboOnlineXpDirector.EnsureInstance();

        if (director)
            director.ClientSpawn(id, position, amount);
    }

    public void SendOrbSnapshot(int id, Vector3 position, int amount, float age)
    {
        if (IsServer && IsSpawned)
            OrbSnapshotRpc(id, position, amount, age);
    }

    [Rpc(SendTo.Owner)]
    private void OrbSnapshotRpc(int id, Vector3 position, int amount, float age)
    {
        ZimboOnlineXpDirector director = ZimboOnlineXpDirector.EnsureInstance();

        if (director)
            director.ClientSpawnSnapshot(id, position, amount, age);
    }

    [Rpc(SendTo.NotServer)]
    private void OrbCollectRpc(int id, ulong collector)
    {
        ZimboOnlineXpDirector director = ZimboOnlineXpDirector.EnsureInstance();

        if (director)
            director.ClientCollect(id, collector);
    }

    [Rpc(SendTo.Owner)]
    private void XpGainedRpc(int amount)
    {
        XpGained?.Invoke(amount);
    }

    [Rpc(SendTo.Owner)]
    private void CardFoundRpc()
    {
        CardFound?.Invoke();
    }

    /// <summary>Client chủ: vừa nhặt thẻ hiếm.</summary>
    public event Action CardFound;

    private void RollOfferServer()
    {
        List<int> pool = new List<int>();
        List<int> weights = new List<int>();

        for (int i = 0; i < cards.Count; i++)
        {
            if (cards[i] != null && counts[i] < cards[i].maxStacks)
            {
                pool.Add(i);
                weights.Add(Mathf.Max(1, cards[i].weight));
            }
        }

        StringBuilder builder = new StringBuilder();

        for (int pick = 0; pick < cardsOffered && pool.Count > 0; pick++)
        {
            int total = 0;

            foreach (int w in weights)
                total += w;

            int roll = UnityEngine.Random.Range(0, total);
            int chosen = 0;

            for (int i = 0; i < weights.Count; i++)
            {
                roll -= weights[i];

                if (roll < 0)
                {
                    chosen = i;
                    break;
                }
            }

            if (builder.Length > 0)
                builder.Append(',');

            builder.Append(pool[chosen]);
            pool.RemoveAt(chosen);
            weights.RemoveAt(chosen);
        }

        syncedOffer.Value = new FixedString32Bytes(builder.ToString());
    }

    /// <summary>Client chủ: chọn thẻ thứ slot trong lượt đưa ra.</summary>
    public void RequestChoose(int slot)
    {
        if (IsOwner && PendingCards > 0)
            ChooseCardRpc(slot);
    }

    [Rpc(SendTo.Server)]
    private void ChooseCardRpc(int slot, RpcParams rpcParams = default)
    {
        if (rpcParams.Receive.SenderClientId != OwnerClientId ||
            !loaded ||
            syncedPending.Value <= 0)
        {
            return;
        }

        List<int> offer = GetOffer();

        if (slot < 0 || slot >= offer.Count)
            return;

        int index = offer[slot];
        counts[index] = Mathf.Min(counts[index] + 1, cards[index].maxStacks);
        syncedPending.Value--;
        ApplyEffectsServer();

        if (syncedPending.Value > 0)
            RollOfferServer();
        else
            syncedOffer.Value = default;

        WriteStatsServer();
    }

    private void ApplyEffectsServer()
    {
        float damage = 0f, rate = 0f, reload = 0f, move = 0f, hp = 0f, regen = 0f, magnet = 0f, drain = 0f;
        float armor = 0f, xpGain = 0f, coinGain = 0f, dashCooldown = 0f, dashPower = 0f;
        float accuracy = 0f, extraProjectiles = 0f, meleeRange = 0f;
        float wildDamage = 0f, heavyDamage = 0f, burn = 0f, toxic = 0f;
        int wildStacks = 0, heavyStacks = 0;
        float lifesteal = 0f, chain = 0f, cryo = 0f, execute = 0f, adrenaline = 0f, lastStand = 0f;
        int glassStacks = 0, overclockStacks = 0;
        StringBuilder builder = new StringBuilder();

        for (int i = 0; i < cards.Count; i++)
        {
            if (i > 0)
                builder.Append(',');

            builder.Append(counts[i]);

            float value = cards[i].valuePerStack * counts[i];

            switch (cards[i].stat)
            {
                case ZimboUpgradeStat.Damage: damage += value; break;
                case ZimboUpgradeStat.FireRate: rate += value; break;
                case ZimboUpgradeStat.ReloadSpeed: reload += value; break;
                case ZimboUpgradeStat.MoveSpeed: move += value; break;
                case ZimboUpgradeStat.MaxHealth: hp += value; break;
                case ZimboUpgradeStat.HealthRegen: regen += value; break;
                case ZimboUpgradeStat.MagnetRange: magnet += value; break;
                case ZimboUpgradeStat.SurvivalDrain: drain += value; break;
                case ZimboUpgradeStat.Armor: armor += value; break;
                case ZimboUpgradeStat.XpGain: xpGain += value; break;
                case ZimboUpgradeStat.CoinGain: coinGain += value; break;
                case ZimboUpgradeStat.DashCooldown: dashCooldown += value; break;
                case ZimboUpgradeStat.DashPower: dashPower += value; break;
                case ZimboUpgradeStat.Accuracy: accuracy += value; break;
                case ZimboUpgradeStat.ExtraProjectiles: extraProjectiles += value; break;
                case ZimboUpgradeStat.MeleeRange: meleeRange += value; break;
                case ZimboUpgradeStat.WildShots: wildDamage += value; wildStacks += counts[i]; break;
                case ZimboUpgradeStat.HeavySwing: heavyDamage += value; heavyStacks += counts[i]; break;
                case ZimboUpgradeStat.Incendiary: burn += value; break;
                case ZimboUpgradeStat.ToxicDash: toxic += value; break;
                case ZimboUpgradeStat.Lifesteal: lifesteal += value; break;
                case ZimboUpgradeStat.ChainShock: chain += value; break;
                case ZimboUpgradeStat.Cryo: cryo += value; break;
                case ZimboUpgradeStat.Executioner: execute += value; break;
                case ZimboUpgradeStat.Adrenaline: adrenaline += value; break;
                case ZimboUpgradeStat.LastStand: lastStand += value; break;
                case ZimboUpgradeStat.GlassCannon: damage += value; glassStacks += counts[i]; break;
                case ZimboUpgradeStat.Overclock: rate += value; overclockStacks += counts[i]; break;
            }
        }

        FixedString128Bytes encoded = default;

        if (builder.Length <= 120)
            encoded = new FixedString128Bytes(builder.ToString());

        syncedCounts.Value = encoded;

        reload -= overclockStacks * OverclockReloadPerStack;
        hp -= glassStacks * GlassCannonHealthPerStack;

        if (combat)
        {
            combat.DamageMultiplier = 1f + Mathf.Min(damage, MaxDamageBonus);
            combat.FireRateMultiplier = 1f + Mathf.Min(rate, MaxFireRateBonus);
            combat.ReloadSpeedMultiplier = Mathf.Max(0.5f, 1f + Mathf.Min(reload, MaxReloadBonus));
            combat.SpreadMultiplier = Mathf.Clamp(1f - accuracy, 0.2f, 1f);
            combat.ExtraProjectiles = Mathf.Clamp(Mathf.RoundToInt(extraProjectiles), 0, 6);
            combat.ProjectileDamageMultiplier = 1f + wildDamage;
            combat.ExtraSpreadDegrees = wildStacks * WildShotsSpreadPerStack;
            combat.MeleeDamageMultiplier = 1f + heavyDamage;
            combat.BurnDamagePerSecond = burn;
            combat.LifestealFraction = Mathf.Min(lifesteal, MaxLifesteal);
            combat.ChainChance = Mathf.Min(chain, MaxChainChance);
            combat.ChillAmount = cryo;
            combat.ExecuteBonus = execute;
            combat.LowHealthDamageBonus = lastStand;
        }

        ToxicDashDamagePerSecond = toxic;
        AdrenalineSpeedBonus = adrenaline;
        baseSpeedMultiplier = Mathf.Clamp(
            1f + move - heavyStacks * HeavySwingSlowPerStack,
            MinSpeedMultiplier,
            MaxSpeedMultiplier);
        SpeedMultiplier = adrenalineUntil > Time.time
            ? baseSpeedMultiplier * (1f + AdrenalineSpeedBonus)
            : baseSpeedMultiplier;
        DrainMultiplier = Mathf.Clamp(1f - drain, 0.2f, 1f);
        regenPerSecond = Mathf.Min(regen, MaxRegenPerSecond);
        syncedMagnet.Value = baseMagnetRadius * (1f + magnet);
        XpMultiplier = 1f + xpGain;
        CoinMultiplier = 1f + coinGain;
        DashCooldownMultiplier = Mathf.Clamp(1f - dashCooldown, 0.35f, 1f);
        DashPowerMultiplier = 1f + dashPower;
        MeleeRangeMultiplier = Mathf.Clamp(1f + meleeRange, 1f, 2.5f);

        // Giáp: giảm sát thương nhận vào, tối đa 50%.
        if (localHealth)
            localHealth.DamageTakenMultiplier = Mathf.Clamp(1f - armor, 0.5f, 1f);

        if (health && localHealth)
        {
            float targetMax = localHealth.BaseMaxHealth * Mathf.Max(0.5f, 1f + hp);

            if (!Mathf.Approximately(targetMax, health.MaxHealth))
                health.SetMaxHealthOnServer(targetMax, true);
        }
    }
}
