using System;
using System.Collections.Generic;
using Unity.Collections;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Sinh tồn của Player Online (Server quyết định):
/// - Đói/Khát giảm theo thời gian, về 0 thì mất HP và đi chậm.
/// - Dùng Item: Băng gạc hồi ngay; Đồ ăn/uống có thời gian dùng.
/// - Tiền: nhặt từ Zimbo/Loot, dùng để hồi sinh tại chỗ.
/// - Chết: rơi đồ tại chỗ chết, hồi sinh ngẫu nhiên ở xa, giữ XP/Level.
/// </summary>
[DisallowMultipleComponent]
[RequireComponent(typeof(ZimboOnlinePlayerBridge))]
public sealed class ZimboOnlinePlayerSurvival : NetworkBehaviour
{
    public enum UseResult : byte
    {
        Started,
        Healed,
        Finished,
        Cancelled,
        StatFull,
        NotUsable,
        Busy
    }

    public static ZimboOnlinePlayerSurvival Local { get; private set; }

    /// <summary>
    /// Server: Player chết (dùng cho thống kê/âm thanh).
    /// </summary>
    public static event Action<ZimboOnlinePlayerSurvival> ServerPlayerDied;

    [Header("1. Đói / Khát")]

    [Tooltip("Giá trị Đói tối đa.")]
    [Min(1f)]
    [SerializeField]
    private float maxHunger = 100f;

    [Tooltip("Giá trị Khát tối đa.")]
    [Min(1f)]
    [SerializeField]
    private float maxThirst = 100f;

    [Tooltip("Đói giảm bao nhiêu mỗi phút thực.")]
    [Min(0f)]
    [SerializeField]
    private float hungerDrainPerMinute = 1.5f;

    [Tooltip("Khát giảm bao nhiêu mỗi phút thực (thường nhanh hơn Đói).")]
    [Min(0f)]
    [SerializeField]
    private float thirstDrainPerMinute = 2.2f;

    [Tooltip(
        "Sát thương mỗi giây cho MỖI chỉ số Đói/Khát đang bằng 0.\n" +
        "Cả hai bằng 0 thì sát thương gấp đôi."
    )]
    [Min(0f)]
    [SerializeField]
    private float starvationDamagePerSecond = 1f;

    [Tooltip("Hệ số tốc độ di chuyển khi Đói hoặc Khát bằng 0.")]
    [Range(0.1f, 1f)]
    [SerializeField]
    private float starvationSpeedMultiplier = 0.7f;

    [Tooltip("Đói/Khát (theo % tối đa) khi vào World lần đầu.")]
    [Range(0f, 1f)]
    [SerializeField]
    private float startStatRatio = 1f;

    [Tooltip("Đói/Khát (theo % tối đa) sau khi hồi sinh.")]
    [Range(0f, 1f)]
    [SerializeField]
    private float respawnStatRatio = 0.6f;

    [Header("2. Dùng Item")]

    [Tooltip("Hệ số tốc độ di chuyển khi đang ăn/uống.")]
    [Range(0.1f, 1f)]
    [SerializeField]
    private float usingSpeedMultiplier = 0.5f;

    [Header("3. Chết / Hồi sinh")]

    [Tooltip("Thời gian (giây) được chọn hồi sinh tại chỗ bằng tiền.")]
    [Min(0f)]
    [SerializeField]
    private float reviveWindowSeconds = 5f;

    [Tooltip("Giá hồi sinh tại chỗ (giữ đồ).")]
    [Min(0)]
    [SerializeField]
    private int reviveCost = 100;

    [Tooltip("HP (theo % tối đa) khi hồi sinh tại chỗ.")]
    [Range(0.05f, 1f)]
    [SerializeField]
    private float reviveHealthRatio = 0.5f;

    [Tooltip(
        "Tự hồi sinh (rơi đồ) sau số giây này nếu Player không chọn.\n" +
        "0 = chờ Player bấm Respawn."
    )]
    [Min(0f)]
    [SerializeField]
    private float autoRespawnSeconds = 20f;

    [Tooltip("Khoảng cách tối thiểu từ chỗ chết tới điểm hồi sinh.")]
    [Min(0f)]
    [SerializeField]
    private float respawnMinDistance = 45f;

    [Tooltip("Khoảng cách tối đa từ chỗ chết tới điểm hồi sinh.")]
    [Min(0f)]
    [SerializeField]
    private float respawnMaxDistance = 90f;

    [Tooltip("Bán kính rải đồ rơi quanh chỗ chết.")]
    [Min(0f)]
    [SerializeField]
    private float dropScatterRadius = 1.2f;

    [Header("4. Lưu")]

    [Tooltip("Chu kỳ (giây) ghi chỉ số vào WorldSave của Server.")]
    [Min(0.5f)]
    [SerializeField]
    private float recordInterval = 3f;

    private readonly NetworkVariable<float> syncedHunger =
        new NetworkVariable<float>(100f);

    private readonly NetworkVariable<float> syncedThirst =
        new NetworkVariable<float>(100f);

    private readonly NetworkVariable<int> syncedMoney =
        new NetworkVariable<int>(0);

    private readonly NetworkVariable<FixedString64Bytes> syncedUseItem =
        new NetworkVariable<FixedString64Bytes>();

    private readonly NetworkVariable<double> syncedUseEnd =
        new NetworkVariable<double>(0d);

    private readonly NetworkVariable<float> syncedUseDuration =
        new NetworkVariable<float>(0f);

    // Đồ tiêu hao đang cầm trên tay (Hotbar đang chọn), để mọi người thấy mô hình cầm tay.
    private readonly NetworkVariable<FixedString64Bytes> syncedHeldItem =
        new NetworkVariable<FixedString64Bytes>();

    /// <summary>Vật phẩm tiêu hao đang cầm (rỗng nếu không cầm).</summary>
    public string HeldItemId => syncedHeldItem.Value.ToString();

    private readonly NetworkVariable<double> syncedDeathTime =
        new NetworkVariable<double>(-1d);

    private ZimboOnlinePlayerBridge bridge;
    private ZimboOnlinePlayerHealth health;
    private ZimboOnlineInventory inventory;
    private ZimboPlayerMovement movement;
    private ZimboOnlinePlayerProgression progression;

    private bool statsLoaded;
    private ZimboPlayerStatsData statsData;
    private float recordTimer;
    private float starvationTimer;
    private int starvationTick;
    private bool serverWasDead;
    private Vector3 deathPosition;
    private int useSelectedSlot = -1;
    private float pendingHungerDrain;
    private float pendingThirstDrain;

    /// <summary>
    /// Client: kết quả dùng Item (HUD hiện thông báo).
    /// </summary>
    public event Action<UseResult, string> UseFeedback;

    public float Hunger => syncedHunger.Value;
    public float Thirst => syncedThirst.Value;
    public float MaxHunger => maxHunger;
    public float MaxThirst => maxThirst;
    public float Hunger01 => Mathf.Clamp01(syncedHunger.Value / maxHunger);
    public float Thirst01 => Mathf.Clamp01(syncedThirst.Value / maxThirst);
    public int Money => syncedMoney.Value;
    public int ReviveCost => reviveCost;
    public bool IsStarving => syncedHunger.Value <= 0f || syncedThirst.Value <= 0f;
    public bool IsDead => health && health.IsDead;
    public bool IsUsing => !syncedUseItem.Value.IsEmpty;
    public string UsingItemId => syncedUseItem.Value.ToString();

    /// <summary>
    /// Dữ liệu tiến trình (XP/Level/Thẻ) dùng chung với hệ Level.
    /// Chỉ hợp lệ trên Server.
    /// </summary>
    public ZimboPlayerStatsData ServerStats => statsData;

    public float UseProgress01
    {
        get
        {
            if (!IsUsing || syncedUseDuration.Value <= 0f)
                return 0f;

            double remain = syncedUseEnd.Value - NowTime();
            return Mathf.Clamp01(1f - (float)(remain / syncedUseDuration.Value));
        }
    }

    public float ReviveSecondsLeft
    {
        get
        {
            if (syncedDeathTime.Value < 0d)
                return 0f;

            return Mathf.Max(0f, (float)(syncedDeathTime.Value + reviveWindowSeconds - NowTime()));
        }
    }

    public float AutoRespawnSecondsLeft
    {
        get
        {
            if (syncedDeathTime.Value < 0d || autoRespawnSeconds <= 0f)
                return 0f;

            return Mathf.Max(0f, (float)(syncedDeathTime.Value + autoRespawnSeconds - NowTime()));
        }
    }

    public bool CanRevive =>
        IsDead && ReviveSecondsLeft > 0f && syncedMoney.Value >= reviveCost;

    private void Awake()
    {
        bridge = GetComponent<ZimboOnlinePlayerBridge>();
        health = GetComponent<ZimboOnlinePlayerHealth>();
        inventory = GetComponent<ZimboOnlineInventory>();
        movement = GetComponent<ZimboPlayerMovement>();
        progression = GetComponent<ZimboOnlinePlayerProgression>();
    }

    public override void OnNetworkSpawn()
    {
        if (IsOwner)
            Local = this;

        if (!GetComponent<ZimboHeldItemVisual>())
            gameObject.AddComponent<ZimboHeldItemVisual>();

        if (IsServer)
        {
            ZimboOnlineWorldPlayerStatsStore.EnsureInstance();
            ZimboOnlineRewardDirector.EnsureInstance();
        }
    }

    public override void OnNetworkDespawn()
    {
        if (IsServer)
            RecordStatsServer();

        if (Local == this)
            Local = null;

        if (movement)
            movement.ExternalSpeedMultiplier = 1f;
    }

    private static double NowTime()
    {
        NetworkManager network = NetworkManager.Singleton;

        return network && network.IsListening
            ? network.ServerTime.Time
            : Time.timeAsDouble;
    }

    private void Update()
    {
        if (!IsSpawned)
            return;

        if (IsServer)
            ServerTick(Time.deltaTime);

        if (IsOwner)
            OwnerInput();
    }

    // ==================================================
    // SERVER
    // ==================================================

    private void ServerTick(float dt)
    {
        if (!statsLoaded)
            TryLoadStatsServer();

        bool dead = health && health.IsDead;

        if (dead && !serverWasDead)
            OnServerDeath();

        serverWasDead = dead;

        if (dead)
        {
            if (autoRespawnSeconds > 0f &&
                syncedDeathTime.Value >= 0d &&
                NowTime() >= syncedDeathTime.Value + autoRespawnSeconds)
            {
                RespawnServer();
            }

            ApplySpeed(false);
            return;
        }

        // Gom phần giảm nhỏ, chỉ đồng bộ khi đủ 0.1 để tiết kiệm băng thông.
        // Admin God / Creative: không đói, không khát.
        float drainScale = ZimboAdmin.IsGod(OwnerClientId) ? 0f : progression ? progression.DrainMultiplier : 1f;

        // Balo nặng làm đói/khát nhanh hơn (tăng mượt theo khối lượng).
        if (inventory)
            drainScale *= inventory.WeightDrainMultiplier;
        pendingHungerDrain += hungerDrainPerMinute * drainScale * dt / 60f;
        pendingThirstDrain += thirstDrainPerMinute * drainScale * dt / 60f;

        if (pendingHungerDrain >= 0.1f)
        {
            syncedHunger.Value = Mathf.Max(0f, syncedHunger.Value - pendingHungerDrain);
            pendingHungerDrain = 0f;
        }

        if (pendingThirstDrain >= 0.1f)
        {
            syncedThirst.Value = Mathf.Max(0f, syncedThirst.Value - pendingThirstDrain);
            pendingThirstDrain = 0f;
        }

        float hunger = syncedHunger.Value;
        float thirst = syncedThirst.Value;

        int starvingStats = (hunger <= 0f ? 1 : 0) + (thirst <= 0f ? 1 : 0);

        if (starvingStats > 0 && starvationDamagePerSecond > 0f)
        {
            starvationTimer += dt;

            if (starvationTimer >= 1f)
            {
                starvationTimer -= 1f;
                starvationTick++;

                health.TakeServerDamage(
                    starvationDamagePerSecond * starvingStats,
                    "starve:" + NetworkObjectId + ":" + starvationTick
                );
            }
        }
        else
        {
            starvationTimer = 0f;
        }

        ServerUseTick();
        ServerHeldTick();
        ApplySpeed(starvingStats > 0);

        recordTimer += dt;

        if (recordTimer >= recordInterval)
        {
            recordTimer = 0f;
            RecordStatsServer();
        }
    }

    private void ApplySpeed(bool starving)
    {
        if (!movement)
            return;

        float multiplier = progression ? progression.SpeedMultiplier : 1f;

        if (starving)
            multiplier *= starvationSpeedMultiplier;

        if (IsUsing)
            multiplier *= usingSpeedMultiplier;

        // Hiệu ứng tăng tốc từ vật phẩm đặc biệt (nước tăng lực, adrenaline).
        if (boostEnd > 0d && NowTime() < boostEnd)
            multiplier *= boostMultiplier;

        movement.ExternalSpeedMultiplier = multiplier;
    }

    private void TryLoadStatsServer()
    {
        string token = bridge ? bridge.ServerSessionToken : null;

        if (string.IsNullOrWhiteSpace(token))
            return;

        ZimboOnlineWorldPlayerStatsStore store =
            ZimboOnlineWorldPlayerStatsStore.EnsureInstance();

        if (store && store.TryGetServer(token, out ZimboPlayerStatsData saved))
        {
            statsData = saved;
        }
        else
        {
            statsData = new ZimboPlayerStatsData
            {
                id = token,
                hunger = maxHunger * startStatRatio,
                thirst = maxThirst * startStatRatio
            };
        }

        statsData.id = token;

        syncedHunger.Value = statsData.hunger < 0f
            ? maxHunger * startStatRatio
            : Mathf.Clamp(statsData.hunger, 0f, maxHunger);

        syncedThirst.Value = statsData.thirst < 0f
            ? maxThirst * startStatRatio
            : Mathf.Clamp(statsData.thirst, 0f, maxThirst);

        syncedMoney.Value = Mathf.Max(0, statsData.money);
        statsLoaded = true;
        StatsLoadedServer?.Invoke(this);
    }

    /// <summary>
    /// Server: dữ liệu đã tải xong (hệ Level đọc XP/Thẻ).
    /// </summary>
    public event Action<ZimboOnlinePlayerSurvival> StatsLoadedServer;

    public bool StatsLoaded => statsLoaded;

    public void RecordStatsServer()
    {
        if (!IsServer || !statsLoaded || statsData == null)
            return;

        statsData.hunger = syncedHunger.Value;
        statsData.thirst = syncedThirst.Value;
        statsData.money = syncedMoney.Value;

        ZimboOnlineWorldPlayerStatsStore store =
            ZimboOnlineWorldPlayerStatsStore.EnsureInstance();

        if (store)
            store.RecordServer(statsData);
    }

    public void AddMoneyServer(int amount)
    {
        if (!IsServer || amount <= 0)
            return;

        // Thẻ Scrounger: thêm tiền khi nhặt.
        ZimboOnlinePlayerProgression progression = GetComponent<ZimboOnlinePlayerProgression>();

        if (progression && progression.CoinMultiplier > 1f)
            amount = Mathf.Max(amount, Mathf.RoundToInt(amount * progression.CoinMultiplier));

        syncedMoney.Value = Mathf.Min(int.MaxValue - amount, syncedMoney.Value) + amount;
        MoneyGainedRpc(amount);
    }

    public bool TrySpendMoneyServer(int amount)
    {
        if (!IsServer || amount < 0 || syncedMoney.Value < amount)
            return false;

        syncedMoney.Value -= amount;
        return true;
    }

    /// <summary>Admin: hồi sinh tại chỗ (không mất đồ) và hồi đầy HP, đói, khát.</summary>
    public void AdminRestoreServer(bool revive)
    {
        if (!IsServer || !health)
            return;

        if (health.IsDead)
        {
            if (!revive)
                return;

            health.ReviveOnServer(1f);
            syncedDeathTime.Value = -1d;
            serverWasDead = false;
        }
        else
        {
            health.HealOnServer(Mathf.Max(1f, health.MaxHealth), ZimboHealingSource.Other);
        }

        syncedHunger.Value = maxHunger;
        syncedThirst.Value = maxThirst;
        starvationTimer = 0f;
        RecordStatsServer();
    }

    public void RestoreStatsServer(float hungerAmount, float thirstAmount)
    {
        if (!IsServer)
            return;

        syncedHunger.Value = Mathf.Clamp(syncedHunger.Value + hungerAmount, 0f, maxHunger);
        syncedThirst.Value = Mathf.Clamp(syncedThirst.Value + thirstAmount, 0f, maxThirst);
    }

    // ---------- Dùng Item ----------

    [Rpc(SendTo.Server)]
    private void RequestUseRpc(RpcParams rpcParams = default)
    {
        if (rpcParams.Receive.SenderClientId != OwnerClientId)
            return;

        UseResult result = TryStartUseServer(out string itemId);
        UseResultRpc(result, itemId ?? string.Empty);
    }

    /// <summary>
    /// Dùng nhanh một vật phẩm ở bất kỳ ô nào (nhấp đúp trong túi đồ).
    /// Server tự kiểm tra Player còn vật phẩm đó.
    /// </summary>
    public void RequestQuickUse(string itemId)
    {
        if (!IsOwner || IsDead || IsUsing || string.IsNullOrEmpty(itemId) ||
            System.Text.Encoding.UTF8.GetByteCount(itemId) > 60)
        {
            return;
        }

        QuickUseRpc(new FixedString64Bytes(itemId));
    }

    [Rpc(SendTo.Server)]
    private void QuickUseRpc(FixedString64Bytes itemId, RpcParams rpcParams = default)
    {
        if (rpcParams.Receive.SenderClientId != OwnerClientId)
            return;

        string id = itemId.ToString();
        UseResult result = TryStartUseItemServer(id, QuickUseSlot);
        UseResultRpc(result, id);
    }

    // Ô "dùng nhanh từ túi": không hủy khi đổi ô Hotbar.
    private const int QuickUseSlot = -2;

    private UseResult TryStartUseServer(out string itemId)
    {
        itemId = null;

        if (!health || health.IsDead || !inventory || !inventory.Database)
            return UseResult.NotUsable;

        if (IsUsing)
            return UseResult.Busy;

        int selected = inventory.SelectedHotbar;

        if (selected < 0)
            return UseResult.NotUsable;

        ZimboItemStack stack = inventory.GetSlot(true, selected);

        if (stack.IsEmpty)
            return UseResult.NotUsable;

        itemId = stack.ItemId.ToString();
        return TryStartUseItemServer(itemId, selected);
    }

    private UseResult TryStartUseItemServer(string itemId, int slot)
    {
        if (!health || health.IsDead || !inventory || !inventory.Database)
            return UseResult.NotUsable;

        if (IsUsing)
            return UseResult.Busy;

        if (string.IsNullOrEmpty(itemId) || inventory.CountItem(itemId) <= 0)
            return UseResult.NotUsable;

        if (!inventory.Database.TryGetItem(itemId, out ZimboItemDefinition item) || !item)
            return UseResult.NotUsable;

        if (item.IsHealing)
        {
            if (health.CurrentHealth >= health.MaxHealth - 0.01f)
                return UseResult.StatFull;

            if (!inventory.TryRemoveItemServer(itemId, 1))
                return UseResult.NotUsable;

            health.HealOnServer(item.HealAmount, ZimboHealingSource.Bandage);
            ApplyItemBoostServer(item);
            return UseResult.Healed;
        }

        if (item.IsFoodOrDrink)
        {
            bool hungerUseful = item.HungerRestore > 0f && syncedHunger.Value < maxHunger - 0.01f;
            bool thirstUseful = item.ThirstRestore > 0f && syncedThirst.Value < maxThirst - 0.01f;

            if (!hungerUseful && !thirstUseful)
                return UseResult.StatFull;

            float duration = Mathf.Max(0.05f, item.UseTime);
            syncedUseItem.Value = new FixedString64Bytes(itemId);
            syncedUseDuration.Value = duration;
            syncedUseEnd.Value = NowTime() + duration;
            useSelectedSlot = slot;
            return UseResult.Started;
        }

        return UseResult.NotUsable;
    }

    private double boostEnd;
    private float boostMultiplier = 1f;

    private void ApplyItemBoostServer(ZimboItemDefinition item)
    {
        if (!item || !item.HasBoost)
            return;

        boostEnd = NowTime() + item.BoostSeconds;
        boostMultiplier = 1f + item.SpeedBoost;
    }

    private void ServerHeldTick()
    {
        FixedString64Bytes held = default;

        if (inventory && inventory.Database && inventory.SelectedHotbar >= 0)
        {
            ZimboItemStack stack = inventory.GetSlot(true, inventory.SelectedHotbar);

            if (!stack.IsEmpty &&
                inventory.Database.TryGetItem(stack.ItemId.ToString(), out ZimboItemDefinition item) &&
                item &&
                (item.IsHealing || item.IsFoodOrDrink))
            {
                held = stack.ItemId;
            }
        }

        if (!syncedHeldItem.Value.Equals(held))
            syncedHeldItem.Value = held;
    }

    private void ServerUseTick()
    {
        if (!IsUsing)
            return;

        string itemId = syncedUseItem.Value.ToString();

        bool slotChanged =
            !inventory ||
            (useSelectedSlot != QuickUseSlot && inventory.SelectedHotbar != useSelectedSlot) ||
            inventory.CountItem(itemId) <= 0;

        if (slotChanged)
        {
            CancelUseServer(true);
            return;
        }

        if (NowTime() < syncedUseEnd.Value)
            return;

        ClearUseServer();

        if (!inventory.Database.TryGetItem(itemId, out ZimboItemDefinition item) ||
            !item ||
            !inventory.TryRemoveItemServer(itemId, 1))
        {
            UseResultRpc(UseResult.Cancelled, itemId);
            return;
        }

        RestoreStatsServer(item.HungerRestore, item.ThirstRestore);

        if (item.FoodHealAmount > 0f)
            health.HealOnServer(item.FoodHealAmount, ZimboHealingSource.FoodOrDrink);

        ApplyItemBoostServer(item);

        UseResultRpc(UseResult.Finished, itemId);
    }

    /// <summary>
    /// Hủy ăn/uống (đổi Slot, tấn công, chết...).
    /// </summary>
    public void CancelUseServer(bool notify)
    {
        if (!IsServer || !IsUsing)
            return;

        string itemId = syncedUseItem.Value.ToString();
        ClearUseServer();

        if (notify)
            UseResultRpc(UseResult.Cancelled, itemId);
    }

    private void ClearUseServer()
    {
        syncedUseItem.Value = default;
        syncedUseEnd.Value = 0d;
        syncedUseDuration.Value = 0f;
        useSelectedSlot = -1;
    }

    [Rpc(SendTo.Owner)]
    private void UseResultRpc(UseResult result, FixedString64Bytes itemId)
    {
        UseFeedback?.Invoke(result, itemId.ToString());
    }

    [Rpc(SendTo.Owner)]
    private void MoneyGainedRpc(int amount)
    {
        MoneyGained?.Invoke(amount);
    }

    /// <summary>
    /// Client chủ: vừa nhận tiền (HUD hiệu ứng +$).
    /// </summary>
    public event Action<int> MoneyGained;

    // ---------- Chết / Hồi sinh ----------

    private void OnServerDeath()
    {
        deathPosition = transform.position;
        syncedDeathTime.Value = NowTime();
        CancelUseServer(false);
        boostEnd = 0d;
        starvationTimer = 0f;
        RecordStatsServer();

        try
        {
            ServerPlayerDied?.Invoke(this);
        }
        catch (Exception exception)
        {
            Debug.LogException(exception, this);
        }
    }

    [Rpc(SendTo.Server)]
    private void RequestReviveRpc(RpcParams rpcParams = default)
    {
        if (rpcParams.Receive.SenderClientId != OwnerClientId ||
            !health ||
            !health.IsDead ||
            syncedDeathTime.Value < 0d ||
            NowTime() > syncedDeathTime.Value + reviveWindowSeconds + 0.25d ||
            !TrySpendMoneyServer(reviveCost))
        {
            return;
        }

        health.ReviveOnServer(reviveHealthRatio);
        syncedDeathTime.Value = -1d;
        serverWasDead = false;
        RecordStatsServer();
    }

    [Rpc(SendTo.Server)]
    private void RequestRespawnRpc(RpcParams rpcParams = default)
    {
        if (rpcParams.Receive.SenderClientId != OwnerClientId)
            return;

        RespawnServer();
    }

    private void RespawnServer()
    {
        if (!IsServer || !health || !health.IsDead)
            return;

        DropAllItemsServer(deathPosition);

        health.ReviveOnServer(1f);
        syncedHunger.Value = maxHunger * respawnStatRatio;
        syncedThirst.Value = maxThirst * respawnStatRatio;
        syncedDeathTime.Value = -1d;
        serverWasDead = false;

        float minDistance = Mathf.Min(respawnMinDistance, respawnMaxDistance);
        float distance = UnityEngine.Random.Range(minDistance, Mathf.Max(minDistance, respawnMaxDistance));
        Vector2 direction = UnityEngine.Random.insideUnitCircle.normalized;

        if (direction.sqrMagnitude < 0.01f)
            direction = Vector2.right;

        Vector3 target = deathPosition + new Vector3(direction.x, 0f, direction.y) * distance;

        if (bridge)
            bridge.RespawnAtServer(target);

        RecordStatsServer();
    }

    private void DropAllItemsServer(Vector3 position)
    {
        if (!inventory)
            return;

        ZimboOnlineWorldItemStore itemStore = ZimboOnlineWorldItemStore.Instance;
        ZimboWorldItem prefab = itemStore ? itemStore.WorldItemPrefab : null;

        if (!prefab)
            return;

        Dictionary<string, int> totals = new Dictionary<string, int>(StringComparer.Ordinal);

        CollectStacks(false, inventory.BagCount, totals);
        CollectStacks(true, inventory.HotbarCount, totals);

        foreach (KeyValuePair<string, int> pair in totals)
        {
            // Gậy bat là công cụ khai thác và tự vệ duy nhất: luôn giữ lại 1 cây.
            int amount = pair.Key == KeepOnDeathItemId ? pair.Value - 1 : pair.Value;

            if (amount <= 0 || !inventory.TryRemoveItemServer(pair.Key, amount))
                continue;

            Vector2 offset = UnityEngine.Random.insideUnitCircle * dropScatterRadius;
            Vector3 spot = position + new Vector3(offset.x, 0.35f, offset.y);

            ZimboWorldItem.SpawnServer(prefab, pair.Key, amount, spot, true);
        }

        EnsureKeepItemServer();
    }

    private const string KeepOnDeathItemId = "weapon.bat";

    /// <summary>Hồi sinh mà không có bat (save cũ đã rơi mất): cấp lại một cây, ưu tiên ô Hotbar 3.</summary>
    private void EnsureKeepItemServer()
    {
        if (!inventory || inventory.CountItem(KeepOnDeathItemId) > 0)
            return;

        if (inventory.TryAddItemToSlotServer(KeepOnDeathItemId, 1, true, 2) <= 0)
            inventory.TryAddItemServer(KeepOnDeathItemId, 1);
    }

    private void CollectStacks(bool hotbar, int count, Dictionary<string, int> totals)
    {
        for (int i = 0; i < count; i++)
        {
            ZimboItemStack stack = inventory.GetSlot(hotbar, i);

            if (stack.IsEmpty)
                continue;

            string id = stack.ItemId.ToString();
            totals.TryGetValue(id, out int current);
            totals[id] = current + stack.Amount;
        }
    }

    // ==================================================
    // CLIENT CHỦ
    // ==================================================

    private void OwnerInput()
    {
        if (IsDead)
            return;

        Mouse mouse = Mouse.current;

        if (mouse == null ||
            !mouse.leftButton.wasPressedThisFrame ||
            ZimboInputBindings.GameplayInputBlocked ||
            ZimboOnlinePlayerBuilder.LocalBuildModeActive)
        {
            return;
        }

        ZimboOnlineInventoryUI ui = ZimboOnlineInventoryUI.LocalInstance;

        if (ui && ui.BlocksCombatInput())
            return;

        if (!SelectedItemIsUsable())
            return;

        RequestUseRpc();
    }

    private bool SelectedItemIsUsable()
    {
        if (!inventory || !inventory.Database || IsUsing)
            return false;

        int selected = inventory.SelectedHotbar;

        if (selected < 0)
            return false;

        ZimboItemStack stack = inventory.GetSlot(true, selected);

        return !stack.IsEmpty &&
               inventory.Database.TryGetItem(stack.ItemId.ToString(), out ZimboItemDefinition item) &&
               item &&
               (item.IsHealing || item.IsFoodOrDrink);
    }

    /// <summary>
    /// HUD gọi: hồi sinh tại chỗ bằng tiền.
    /// </summary>
    public void RequestRevive()
    {
        if (IsOwner && CanRevive)
            RequestReviveRpc();
    }

    /// <summary>
    /// HUD gọi: hồi sinh ở nơi xa (rơi đồ).
    /// </summary>
    public void RequestRespawn()
    {
        if (IsOwner && IsDead)
            RequestRespawnRpc();
    }
}
