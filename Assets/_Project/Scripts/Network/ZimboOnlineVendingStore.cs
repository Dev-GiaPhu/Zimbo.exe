using System;
using System.Collections.Generic;
using Unity.Collections;
using Unity.Netcode;
using UnityEngine;

/// <summary>
/// Máy bán hàng tự động (Server quyết định, đồng bộ bằng Named Message).
///
/// - Server thỉnh thoảng đặt máy mới quanh Player (tỉ lệ vừa phải, có giới hạn).
/// - Mỗi máy có hàng ngẫu nhiên, số lượng giới hạn: đồ ăn, nước, đạn, vật tư,
///   đôi khi có thẻ nâng cấp (giá cao).
/// - Mua: Server kiểm tra khoảng cách, tiền, chỗ trong túi, hàng còn; hết hàng thì không bán nữa.
/// - Chỉ tháo được máy ĐÃ HẾT HÀNG: rơi vật liệu chế tạo, không bao giờ rơi hàng còn lại.
/// - Lưu cùng World (vị trí, kiểu, hàng còn lại).
/// Tự tạo khi vào World.
/// </summary>
[DisallowMultipleComponent]
public sealed class ZimboOnlineVendingStore : MonoBehaviour, IZimboWorldSaveParticipant
{
    private const string RequestMessage = "Zimbo.Vend.Request";
    private const string FullMessage = "Zimbo.Vend.Full";
    private const string UpsertMessage = "Zimbo.Vend.Upsert";
    private const string RemoveMessage = "Zimbo.Vend.Remove";
    private const string HitMessage = "Zimbo.Vend.Hit";
    private const string BuyMessage = "Zimbo.Vend.Buy";
    private const string DismantleMessage = "Zimbo.Vend.Dismantle";
    private const string ResultMessage = "Zimbo.Vend.Result";

    public const int UpgradePrice = 1000;

    [Serializable]
    private sealed class SavedMachine
    {
        public int id;
        public Vector3 position;
        public int rotation;
        public int style;
        public List<ZimboVendingSlot> slots = new List<ZimboVendingSlot>();
    }

    [Serializable]
    private sealed class VendingDocument
    {
        public int version = 1;
        public int nextId = 1;
        public float spawnTimer;
        public List<SavedMachine> machines = new List<SavedMachine>();
    }

    private sealed class Live
    {
        public SavedMachine data;
        public ZimboVendingMachine view;
    }

    private struct Offer
    {
        public string itemId;
        public int amount;
        public int price;
        public int minStock;
        public int maxStock;
        public int weight;
        public int group;
    }

    // Nhóm hàng: 0 đồ ăn, 1 nước, 2 đạn, 3 y tế/vật tư, 4 vật liệu.
    private static readonly Offer[] Offers =
    {
        // amount = số lượng trong 1 lần mua. Đạn: 1 vật phẩm = 1 viên, nên bán nguyên 1 stack
        // (hộp 10 viên, thùng 25 viên; mua thùng rẻ hơn mỗi viên).
        new Offer { itemId = "consumable.canned_food", amount = 1, price = 60, minStock = 2, maxStock = 4, weight = 10, group = 0 },
        new Offer { itemId = "consumable.canned_soup", amount = 1, price = 75, minStock = 2, maxStock = 3, weight = 8, group = 0 },
        new Offer { itemId = "consumable.mre_ration", amount = 1, price = 140, minStock = 1, maxStock = 2, weight = 5, group = 0 },
        new Offer { itemId = "consumable.water_bottle", amount = 1, price = 45, minStock = 2, maxStock = 5, weight = 12, group = 1 },
        new Offer { itemId = "consumable.energy_drink", amount = 1, price = 90, minStock = 1, maxStock = 3, weight = 5, group = 1 },
        new Offer { itemId = "ammo.box_blue", amount = 10, price = 100, minStock = 2, maxStock = 4, weight = 8, group = 2 },
        new Offer { itemId = "ammo.box_green", amount = 10, price = 130, minStock = 2, maxStock = 4, weight = 7, group = 2 },
        new Offer { itemId = "ammo.box_red", amount = 10, price = 150, minStock = 2, maxStock = 3, weight = 6, group = 2 },
        new Offer { itemId = "ammo.crate_blue", amount = 25, price = 220, minStock = 1, maxStock = 2, weight = 3, group = 2 },
        new Offer { itemId = "ammo.crate_green", amount = 25, price = 290, minStock = 1, maxStock = 2, weight = 3, group = 2 },
        new Offer { itemId = "ammo.crate_red", amount = 25, price = 330, minStock = 1, maxStock = 1, weight = 2, group = 2 },
        new Offer { itemId = "consumable.bandage", amount = 2, price = 80, minStock = 2, maxStock = 4, weight = 8, group = 3 },
        new Offer { itemId = "consumable.painkillers", amount = 1, price = 110, minStock = 1, maxStock = 3, weight = 5, group = 3 },
        new Offer { itemId = "consumable.first_aid_kit_white", amount = 1, price = 260, minStock = 1, maxStock = 2, weight = 4, group = 3 },
        new Offer { itemId = "consumable.first_aid_kit_red", amount = 1, price = 420, minStock = 1, maxStock = 1, weight = 2, group = 3 },
        new Offer { itemId = "material.wood", amount = 10, price = 60, minStock = 2, maxStock = 4, weight = 5, group = 4 },
        new Offer { itemId = "material.scrap_metal", amount = 5, price = 90, minStock = 1, maxStock = 3, weight = 5, group = 4 },
        new Offer { itemId = "material.cloth", amount = 5, price = 50, minStock = 1, maxStock = 3, weight = 4, group = 4 },
        new Offer { itemId = "material.nails", amount = 10, price = 70, minStock = 1, maxStock = 3, weight = 4, group = 4 },
        new Offer { itemId = "material.duct_tape", amount = 2, price = 80, minStock = 1, maxStock = 2, weight = 3, group = 4 },
        new Offer { itemId = "material.gunpowder", amount = 5, price = 120, minStock = 1, maxStock = 2, weight = 3, group = 4 }
    };

    public static ZimboOnlineVendingStore Instance { get; private set; }

    /// <summary>Client: kết quả mua/tháo (thành công, thông báo).</summary>
    public static event Action<bool, string> ResultReceived;

    [Header("1. Xuất hiện")]

    [Tooltip("Mỗi bao nhiêu giây Server thử đặt một máy mới.")]
    [Min(10f)]
    [SerializeField] private float spawnInterval = 150f;

    [Tooltip("Tổng số máy tối đa trong World.")]
    [Range(1, 40)]
    [SerializeField] private int maxMachines = 10;

    [Tooltip("Khoảng cách (m) từ Player tới chỗ đặt máy mới (gần nhất / xa nhất).")]
    [SerializeField] private Vector2 spawnDistance = new Vector2(28f, 50f);

    [Tooltip("Hai máy cách nhau tối thiểu (m).")]
    [Min(5f)]
    [SerializeField] private float minSpacing = 60f;

    [Tooltip("Tỉ lệ máy có bán thẻ nâng cấp (0-1).")]
    [Range(0f, 1f)]
    [SerializeField] private float upgradeChance = 0.4f;

    [Header("2. Tháo máy rỗng")]

    [Tooltip("Vật liệu rơi khi tháo máy rỗng (ID, số lượng).")]
    [SerializeField] private string[] dismantleItems = { "material.scrap_metal", "material.cloth", "material.wood" };
    [SerializeField] private int[] dismantleAmounts = { 6, 2, 3 };

    [Header("3. Phá máy")]

    [Tooltip("Máu của máy bán hàng khi bị đập / bắn (chỉ giữ trong phiên chạy).")]
    [Min(1f)]
    [SerializeField] private float machineHealth = 160f;

    private readonly Dictionary<int, Live> machines = new Dictionary<int, Live>();
    private readonly Dictionary<int, float> machineDamage = new Dictionary<int, float>();
    private readonly List<ulong> sendTargets = new List<ulong>();
    private readonly System.Random random = new System.Random();

    private ZimboWorldSaveSystem saveSystem;
    private bool registered;
    private int nextId = 1;
    private float spawnTimer;
    private Material baseMaterial;

    private CustomMessagingManager hookedMessaging;
    private bool clientHasState;
    private float nextRequestTime;

    public string SaveKey => "network.online-vending";

    public static ZimboOnlineVendingStore EnsureInstance()
    {
        if (Instance)
            return Instance;

        if (!Application.isPlaying)
            return null;

        return new GameObject("Zimbo Vending Store (Auto)").AddComponent<ZimboOnlineVendingStore>();
    }

    private void Awake()
    {
        if (Instance && Instance != this)
        {
            enabled = false;
            return;
        }

        Instance = this;
        spawnTimer = spawnInterval * 0.5f;
    }

    private void OnDestroy()
    {
        Unhook();

        if (Instance == this)
            Instance = null;
    }

    private static bool IsServer
    {
        get
        {
            NetworkManager network = NetworkManager.Singleton;
            return network && network.IsListening && network.IsServer;
        }
    }

    // ==================================================
    // API CLIENT
    // ==================================================

    public static void RequestBuy(ZimboVendingMachine machine, int slot)
    {
        if (machine)
            SendToServer(BuyMessage, machine.Id, slot);
    }

    public static void RequestDismantle(ZimboVendingMachine machine)
    {
        if (machine)
            SendToServer(DismantleMessage, machine.Id, 0);
    }

    private static void SendToServer(string message, int id, int slot)
    {
        NetworkManager network = NetworkManager.Singleton;

        if (!network || !network.IsListening || network.CustomMessagingManager == null || !Instance)
            return;

        if (network.IsServer)
        {
            if (message == BuyMessage)
                Instance.HandleBuy(network.LocalClientId, id, slot);
            else
                Instance.HandleDismantle(network.LocalClientId, id);

            return;
        }

        using (FastBufferWriter writer = new FastBufferWriter(16, Allocator.Temp))
        {
            writer.WriteValueSafe(id);
            writer.WriteValueSafe(slot);
            network.CustomMessagingManager.SendNamedMessage(message, NetworkManager.ServerClientId, writer, NetworkDelivery.ReliableSequenced);
        }
    }

    // ==================================================
    // CẬP NHẬT
    // ==================================================

    private void Update()
    {
        NetworkManager network = NetworkManager.Singleton;

        if (!network || !network.IsListening || network.ShutdownInProgress || network.CustomMessagingManager == null)
        {
            if (hookedMessaging != null)
                Unhook();

            return;
        }

        if (!ReferenceEquals(hookedMessaging, network.CustomMessagingManager))
            Hook(network);

        if (!network.IsServer)
        {
            // Client: hỏi toàn bộ máy sau khi đã đăng ký Handler.
            if (network.IsConnectedClient && !clientHasState && Time.unscaledTime >= nextRequestTime)
            {
                nextRequestTime = Time.unscaledTime + 2f;

                using (FastBufferWriter writer = new FastBufferWriter(4, Allocator.Temp))
                    network.CustomMessagingManager.SendNamedMessage(RequestMessage, NetworkManager.ServerClientId, writer, NetworkDelivery.ReliableSequenced);
            }

            return;
        }

        TryRegister();

        if (!registered || ZimboOnlinePlayerProgression.Active.Count == 0)
            return;

        spawnTimer -= Time.deltaTime;

        if (spawnTimer <= 0f)
        {
            // Thử lại sớm nếu chưa tìm được chỗ, đều đặn nếu đã đặt.
            spawnTimer = TrySpawnServer() ? spawnInterval : spawnInterval * 0.25f;
        }
    }

    private void TryRegister()
    {
        if (registered)
            return;

        if (!saveSystem)
            saveSystem = ZimboWorldSaveSystem.Instance;

        if (saveSystem && saveSystem.IsReady)
            registered = saveSystem.Register(this);
    }

    private void Hook(NetworkManager network)
    {
        Unhook();
        hookedMessaging = network.CustomMessagingManager;
        clientHasState = false;
        nextRequestTime = 0f;

        if (network.IsServer)
        {
            hookedMessaging.RegisterNamedMessageHandler(RequestMessage, OnRequest);
            hookedMessaging.RegisterNamedMessageHandler(BuyMessage, OnBuy);
            hookedMessaging.RegisterNamedMessageHandler(DismantleMessage, OnDismantle);
        }
        else
        {
            hookedMessaging.RegisterNamedMessageHandler(FullMessage, OnFull);
            hookedMessaging.RegisterNamedMessageHandler(UpsertMessage, OnUpsert);
            hookedMessaging.RegisterNamedMessageHandler(RemoveMessage, OnRemove);
            hookedMessaging.RegisterNamedMessageHandler(HitMessage, OnHit);
        }

        if (network.IsClient)
            hookedMessaging.RegisterNamedMessageHandler(ResultMessage, OnResult);
    }

    private void Unhook()
    {
        if (hookedMessaging == null)
            return;

        try
        {
            foreach (string name in new[] { RequestMessage, BuyMessage, DismantleMessage, FullMessage, UpsertMessage, RemoveMessage, HitMessage, ResultMessage })
                hookedMessaging.UnregisterNamedMessageHandler(name);
        }
        catch (Exception)
        {
            // NetworkManager đã tắt.
        }

        hookedMessaging = null;
    }

    // ==================================================
    // SERVER: ĐẶT MÁY
    // ==================================================

    private bool TrySpawnServer()
    {
        if (machines.Count >= maxMachines)
            return false;

        List<ZimboOnlinePlayerProgression> players = ZimboOnlinePlayerProgression.Active;
        ZimboOnlinePlayerProgression player = players[random.Next(players.Count)];

        if (!player)
            return false;

        for (int attempt = 0; attempt < 12; attempt++)
        {
            float angle = (float)random.NextDouble() * Mathf.PI * 2f;
            float distance = Mathf.Lerp(spawnDistance.x, spawnDistance.y, (float)random.NextDouble());
            Vector3 point = player.transform.position + new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle)) * distance;

            if (!FindGround(point, out Vector3 ground) || !IsFree(ground))
                continue;

            SavedMachine data = new SavedMachine
            {
                id = nextId++,
                position = ground,
                rotation = random.Next(4),
                style = random.Next(3),
                slots = RollStock(player)
            };

            if (data.slots.Count == 0)
                return false;

            Upsert(data);
            BroadcastUpsert(data);
            ZimboWorldSaveSystem.RequestSaveSoon();
            return true;
        }

        return false;
    }

    private static bool FindGround(Vector3 point, out Vector3 ground)
    {
        ground = point;

        if (!Physics.Raycast(point + Vector3.up * 60f, Vector3.down, out RaycastHit hit, 140f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
            return false;

        if (hit.normal.y < 0.85f ||
            hit.collider.GetComponentInParent<ZimboStructureMarker>() ||
            hit.collider.GetComponentInParent<ZimboVendingMachine>() ||
            hit.collider.attachedRigidbody)
        {
            return false;
        }

        ground = hit.point;
        return true;
    }

    private bool IsFree(Vector3 ground)
    {
        foreach (Live live in machines.Values)
        {
            if ((live.data.position - ground).sqrMagnitude < minSpacing * minSpacing)
                return false;
        }

        // Không đè lên vật cản (nhà, cây, công trình...), bỏ qua mặt đất bên dưới.
        Vector3 center = ground + Vector3.up * 1.15f;

        if (Physics.CheckBox(center, new Vector3(0.9f, 0.95f, 0.8f), Quaternion.identity, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
            return false;

        foreach (ZimboOnlinePlayerProgression player in ZimboOnlinePlayerProgression.Active)
        {
            if (player && (player.transform.position - ground).sqrMagnitude < 16f)
                return false;
        }

        return true;
    }

    private List<ZimboVendingSlot> RollStock(ZimboOnlinePlayerProgression reference)
    {
        List<ZimboVendingSlot> slots = new List<ZimboVendingSlot>();
        ZimboOnlineInventory inventory = reference ? reference.GetComponent<ZimboOnlineInventory>() : null;
        ZimboItemDatabase database = inventory ? inventory.Database : null;
        HashSet<string> used = new HashSet<string>();

        // Luôn có ít nhất 1 đồ ăn hoặc nước và 1 loại đạn.
        AddFromGroup(slots, used, database, g => g == 0 || g == 1);
        AddFromGroup(slots, used, database, g => g == 2);

        int target = 4 + random.Next(3);

        for (int guard = 0; slots.Count < target && guard < 30; guard++)
            AddFromGroup(slots, used, database, g => true);

        if (reference && random.NextDouble() < upgradeChance)
        {
            IReadOnlyList<ZimboUpgradeCard> cards = reference.Cards;

            if (cards != null && cards.Count > 0)
            {
                ZimboUpgradeCard card = cards[random.Next(cards.Count)];

                if (card != null && !string.IsNullOrEmpty(card.id))
                {
                    slots.Insert(0, new ZimboVendingSlot
                    {
                        itemId = ZimboVendingSlot.CardPrefix + card.id,
                        amount = 1,
                        price = UpgradePrice,
                        stock = 1
                    });
                }
            }
        }

        return slots;
    }

    private void AddFromGroup(List<ZimboVendingSlot> slots, HashSet<string> used, ZimboItemDatabase database, Func<int, bool> group)
    {
        int total = 0;

        foreach (Offer offer in Offers)
        {
            if (group(offer.group) && !used.Contains(offer.itemId) && IsKnown(database, offer.itemId))
                total += offer.weight;
        }

        if (total <= 0)
            return;

        int roll = random.Next(total);

        foreach (Offer offer in Offers)
        {
            if (!group(offer.group) || used.Contains(offer.itemId) || !IsKnown(database, offer.itemId))
                continue;

            roll -= offer.weight;

            if (roll >= 0)
                continue;

            used.Add(offer.itemId);

            // Giá dao động ±15% mỗi máy.
            int price = Mathf.Max(1, Mathf.RoundToInt(offer.price * (0.85f + 0.3f * (float)random.NextDouble()) / 5f) * 5);

            slots.Add(new ZimboVendingSlot
            {
                itemId = offer.itemId,
                amount = offer.amount,
                price = price,
                stock = offer.minStock + random.Next(offer.maxStock - offer.minStock + 1)
            });
            return;
        }
    }

    private static bool IsKnown(ZimboItemDatabase database, string itemId)
    {
        return !database || database.TryGetItem(itemId, out ZimboItemDefinition _);
    }

    // ==================================================
    // SERVER: MUA / THÁO
    // ==================================================

    private void OnRequest(ulong sender, FastBufferReader reader)
    {
        SendFull(sender);
    }

    private void OnBuy(ulong sender, FastBufferReader reader)
    {
        try
        {
            reader.ReadValueSafe(out int id);
            reader.ReadValueSafe(out int slot);
            HandleBuy(sender, id, slot);
        }
        catch (Exception)
        {
            // Gói hỏng.
        }
    }

    private void OnDismantle(ulong sender, FastBufferReader reader)
    {
        try
        {
            reader.ReadValueSafe(out int id);
            reader.ReadValueSafe(out int _);
            HandleDismantle(sender, id);
        }
        catch (Exception)
        {
            // Gói hỏng.
        }
    }

    private static ZimboOnlinePlayerProgression FindPlayer(ulong clientId)
    {
        foreach (ZimboOnlinePlayerProgression player in ZimboOnlinePlayerProgression.Active)
        {
            if (player && player.IsSpawned && player.OwnerClientId == clientId)
                return player;
        }

        return null;
    }

    private bool InReach(ZimboOnlinePlayerProgression player, Live live)
    {
        Vector3 delta = live.data.position - player.transform.position;
        delta.y = 0f;
        return delta.magnitude <= ZimboVendingMachine.UseRadius + 1.2f;
    }

    private void HandleBuy(ulong clientId, int id, int slotIndex)
    {
        ZimboOnlinePlayerProgression player = FindPlayer(clientId);

        if (!player || !machines.TryGetValue(id, out Live live))
        {
            SendResult(clientId, false, "This machine is gone");
            return;
        }

        ZimboOnlinePlayerHealth health = player.GetComponent<ZimboOnlinePlayerHealth>();
        ZimboOnlinePlayerSurvival survival = player.GetComponent<ZimboOnlinePlayerSurvival>();
        ZimboOnlineInventory inventory = player.GetComponent<ZimboOnlineInventory>();

        if ((health && health.IsDead) || !survival || !InReach(player, live))
        {
            SendResult(clientId, false, "Too far away");
            return;
        }

        if (slotIndex < 0 || slotIndex >= live.data.slots.Count)
            return;

        ZimboVendingSlot slot = live.data.slots[slotIndex];

        if (slot.stock <= 0)
        {
            SendResult(clientId, false, "Sold out");
            return;
        }

        if (survival.Money < slot.price)
        {
            SendResult(clientId, false, "Not enough coins");
            return;
        }

        string bought;

        if (slot.IsCard)
        {
            int cardIndex = player.CardIndexOf(slot.CardId);

            if (cardIndex < 0)
            {
                SendResult(clientId, false, "Unknown upgrade");
                return;
            }

            if (player.IsCardMaxed(cardIndex))
            {
                SendResult(clientId, false, "Upgrade already maxed");
                return;
            }

            if (!survival.TrySpendMoneyServer(slot.price))
            {
                SendResult(clientId, false, "Not enough coins");
                return;
            }

            player.TryGrantCardServer(cardIndex);
            bought = player.Cards[cardIndex].title;
            ZimboOnlineChat.PostEventServer(ZimboOnlineChat.NameOf(clientId) + " bought the " + bought + " upgrade");
        }
        else
        {
            if (!inventory)
                return;

            int added = inventory.TryAddItemServer(slot.itemId, slot.amount);

            if (added < slot.amount)
            {
                // Túi đầy: trả lại phần đã thêm, không trừ tiền.
                if (added > 0)
                    inventory.TryRemoveItemServer(slot.itemId, added);

                SendResult(clientId, false, "Backpack full");
                return;
            }

            if (!survival.TrySpendMoneyServer(slot.price))
            {
                inventory.TryRemoveItemServer(slot.itemId, added);
                SendResult(clientId, false, "Not enough coins");
                return;
            }

            bought = DisplayNameOf(inventory, slot.itemId) + (slot.amount > 1 ? " x" + slot.amount : string.Empty);
        }

        slot.stock--;
        live.data.slots[slotIndex] = slot;
        live.view.SetSlots(live.data.slots.ToArray());
        BroadcastUpsert(live.data);
        ZimboWorldSaveSystem.RequestSaveSoon();
        SendResult(clientId, true, "Bought " + bought);
    }

    private void HandleDismantle(ulong clientId, int id)
    {
        ZimboOnlinePlayerProgression player = FindPlayer(clientId);

        if (!player || !machines.TryGetValue(id, out Live live))
            return;

        ZimboOnlinePlayerHealth health = player.GetComponent<ZimboOnlinePlayerHealth>();

        if ((health && health.IsDead) || !InReach(player, live))
        {
            SendResult(clientId, false, "Too far away");
            return;
        }

        // Còn hàng thì không được tháo (không bao giờ làm rơi hàng).
        foreach (ZimboVendingSlot slot in live.data.slots)
        {
            if (slot.stock > 0)
            {
                SendResult(clientId, false, "Still has stock - buy it out first");
                return;
            }
        }

        Vector3 position = live.data.position;
        RemoveLocal(id, true);
        BroadcastRemove(id);

        ZimboOnlineWorldItemStore itemStore = ZimboOnlineWorldItemStore.Instance;

        for (int i = 0; i < dismantleItems.Length && i < dismantleAmounts.Length; i++)
        {
            if (string.IsNullOrEmpty(dismantleItems[i]) || dismantleAmounts[i] <= 0)
                continue;

            if (itemStore && itemStore.WorldItemPrefab)
                ZimboWorldItem.SpawnServer(itemStore.WorldItemPrefab, dismantleItems[i], dismantleAmounts[i], position + Vector3.up * 0.8f, true);
        }

        ZimboWorldSaveSystem.RequestSaveSoon();
        SendResult(clientId, true, "Machine dismantled for parts");
    }

    /// <summary>
    /// Server: máy bị đạn / vũ khí cận chiến đánh trúng.
    /// Máy nào cũng phá được (còn hàng hay hết hàng); hết máu thì vỡ,
    /// chỉ rơi vật liệu, không bao giờ rơi hàng đang bán.
    /// </summary>
    public void DamageMachineServer(ZimboVendingMachine machine, float damage)
    {
        NetworkManager network = NetworkManager.Singleton;

        if (!machine || damage <= 0f || !network || !network.IsServer ||
            !machines.TryGetValue(machine.Id, out Live live))
        {
            return;
        }

        machineDamage.TryGetValue(machine.Id, out float taken);
        taken += damage;

        live.view.PlayHitFeedback();
        BroadcastHit(machine.Id);

        if (taken < machineHealth)
        {
            machineDamage[machine.Id] = taken;
            ZimboCameraShake.Add(0.05f, live.data.position);
            return;
        }

        machineDamage.Remove(machine.Id);
        Vector3 position = live.data.position;
        RemoveLocal(machine.Id, true);
        BroadcastRemove(machine.Id);

        ZimboOnlineWorldItemStore itemStore = ZimboOnlineWorldItemStore.Instance;

        if (itemStore && itemStore.WorldItemPrefab)
        {
            for (int i = 0; i < dismantleItems.Length && i < dismantleAmounts.Length; i++)
            {
                if (!string.IsNullOrEmpty(dismantleItems[i]) && dismantleAmounts[i] > 0)
                    ZimboWorldItem.SpawnServer(itemStore.WorldItemPrefab, dismantleItems[i], dismantleAmounts[i], position + Vector3.up * 0.8f, true);
            }
        }

        ZimboWorldSaveSystem.RequestSaveSoon();
    }

    private static string DisplayNameOf(ZimboOnlineInventory inventory, string itemId)
    {
        return inventory && inventory.Database && inventory.Database.TryGetItem(itemId, out ZimboItemDefinition definition) && definition
            ? definition.DisplayName
            : itemId;
    }

    // ==================================================
    // ĐỒNG BỘ
    // ==================================================

    private static void Write(FastBufferWriter writer, SavedMachine data)
    {
        writer.WriteValueSafe(data.id);
        writer.WriteValueSafe(data.position);
        writer.WriteValueSafe((byte)data.rotation);
        writer.WriteValueSafe((byte)data.style);
        writer.WriteValueSafe((byte)data.slots.Count);

        foreach (ZimboVendingSlot slot in data.slots)
        {
            writer.WriteValueSafe(slot.itemId ?? string.Empty);
            writer.WriteValueSafe(slot.amount);
            writer.WriteValueSafe(slot.price);
            writer.WriteValueSafe(slot.stock);
        }
    }

    private static SavedMachine Read(FastBufferReader reader)
    {
        SavedMachine data = new SavedMachine();
        reader.ReadValueSafe(out data.id);
        reader.ReadValueSafe(out data.position);
        reader.ReadValueSafe(out byte rotation);
        reader.ReadValueSafe(out byte style);
        reader.ReadValueSafe(out byte count);
        data.rotation = rotation;
        data.style = style;

        for (int i = 0; i < count; i++)
        {
            ZimboVendingSlot slot = new ZimboVendingSlot();
            reader.ReadValueSafe(out slot.itemId);
            reader.ReadValueSafe(out slot.amount);
            reader.ReadValueSafe(out slot.price);
            reader.ReadValueSafe(out slot.stock);
            data.slots.Add(slot);
        }

        return data;
    }

    private void SendFull(ulong clientId)
    {
        NetworkManager network = NetworkManager.Singleton;

        if (!network || network.CustomMessagingManager == null || clientId == network.LocalClientId)
            return;

        using (FastBufferWriter writer = new FastBufferWriter(1024, Allocator.Temp, 64 * 1024))
        {
            writer.WriteValueSafe(machines.Count);

            foreach (Live live in machines.Values)
                Write(writer, live.data);

            network.CustomMessagingManager.SendNamedMessage(FullMessage, clientId, writer, NetworkDelivery.ReliableFragmentedSequenced);
        }
    }

    private void BroadcastUpsert(SavedMachine data)
    {
        NetworkManager network = NetworkManager.Singleton;

        if (!network || network.CustomMessagingManager == null || !CollectTargets(network))
            return;

        using (FastBufferWriter writer = new FastBufferWriter(256, Allocator.Temp, 8192))
        {
            Write(writer, data);
            network.CustomMessagingManager.SendNamedMessage(UpsertMessage, sendTargets, writer, NetworkDelivery.ReliableSequenced);
        }
    }

    private void BroadcastRemove(int id)
    {
        NetworkManager network = NetworkManager.Singleton;

        if (!network || network.CustomMessagingManager == null || !CollectTargets(network))
            return;

        using (FastBufferWriter writer = new FastBufferWriter(8, Allocator.Temp))
        {
            writer.WriteValueSafe(id);
            network.CustomMessagingManager.SendNamedMessage(RemoveMessage, sendTargets, writer, NetworkDelivery.ReliableSequenced);
        }
    }

    private void BroadcastHit(int id)
    {
        NetworkManager network = NetworkManager.Singleton;
        if (!network || network.CustomMessagingManager == null || !CollectTargets(network))
            return;

        using (FastBufferWriter writer = new FastBufferWriter(8, Allocator.Temp))
        {
            writer.WriteValueSafe(id);
            network.CustomMessagingManager.SendNamedMessage(HitMessage, sendTargets, writer, NetworkDelivery.ReliableSequenced);
        }
    }

    private bool CollectTargets(NetworkManager network)
    {
        sendTargets.Clear();

        foreach (ulong id in network.ConnectedClientsIds)
        {
            if (id != network.LocalClientId)
                sendTargets.Add(id);
        }

        return sendTargets.Count > 0;
    }

    private void SendResult(ulong clientId, bool success, string message)
    {
        NetworkManager network = NetworkManager.Singleton;

        if (!network)
            return;

        if (clientId == network.LocalClientId)
        {
            if (network.IsClient)
                ResultReceived?.Invoke(success, message);

            return;
        }

        using (FastBufferWriter writer = new FastBufferWriter(128, Allocator.Temp, 1024))
        {
            writer.WriteValueSafe(success);
            writer.WriteValueSafe(message ?? string.Empty);
            network.CustomMessagingManager.SendNamedMessage(ResultMessage, clientId, writer, NetworkDelivery.ReliableSequenced);
        }
    }

    private void OnFull(ulong sender, FastBufferReader reader)
    {
        try
        {
            reader.ReadValueSafe(out int count);
            HashSet<int> keep = new HashSet<int>();

            for (int i = 0; i < count; i++)
            {
                SavedMachine data = Read(reader);
                keep.Add(data.id);
                Upsert(data);
            }

            foreach (int id in new List<int>(machines.Keys))
            {
                if (!keep.Contains(id))
                    RemoveLocal(id, false);
            }

            clientHasState = true;
        }
        catch (Exception)
        {
            // Gói hỏng: hỏi lại sau.
        }
    }

    private void OnUpsert(ulong sender, FastBufferReader reader)
    {
        try
        {
            Upsert(Read(reader));
        }
        catch (Exception)
        {
            // Gói hỏng.
        }
    }

    private void OnRemove(ulong sender, FastBufferReader reader)
    {
        try
        {
            reader.ReadValueSafe(out int id);
            RemoveLocal(id, true);
        }
        catch (Exception)
        {
            // Gói hỏng.
        }
    }

    private void OnHit(ulong sender, FastBufferReader reader)
    {
        try
        {
            NetworkManager network = NetworkManager.Singleton;
            if (!network || sender != NetworkManager.ServerClientId)
                return;

            reader.ReadValueSafe(out int id);
            if (machines.TryGetValue(id, out Live live) && live.view)
                live.view.PlayHitFeedback();
        }
        catch (Exception)
        {
            // Gói hỏng.
        }
    }

    private void OnResult(ulong sender, FastBufferReader reader)
    {
        try
        {
            reader.ReadValueSafe(out bool success);
            reader.ReadValueSafe(out string message);
            ResultReceived?.Invoke(success, message);
        }
        catch (Exception)
        {
            // Gói hỏng.
        }
    }

    // ==================================================
    // DỰNG / XÓA (CHUNG)
    // ==================================================

    private Material BaseMaterial()
    {
        if (baseMaterial)
            return baseMaterial;

        // Dùng chung vật liệu URP Lit của công trình (prefab tường) để cùng kiểu ánh sáng.
        ZimboBuildCatalog catalog = ZimboBuildCatalog.Load();

        if (catalog)
        {
            foreach (ZimboBuildCatalog.Piece piece in catalog.Pieces)
            {
                MeshRenderer renderer = piece.prefab ? piece.prefab.GetComponentInChildren<MeshRenderer>(true) : null;

                if (renderer && renderer.sharedMaterial)
                {
                    baseMaterial = renderer.sharedMaterial;
                    break;
                }
            }
        }

        return baseMaterial;
    }

    private void Upsert(SavedMachine data)
    {
        if (machines.TryGetValue(data.id, out Live live))
        {
            live.data = data;

            if (live.view)
                live.view.SetSlots(data.slots.ToArray());

            return;
        }

        ZimboVendingMachine view = ZimboVendingMachine.Create(data.id, data.position, data.rotation, data.style, BaseMaterial(), transform);
        view.SetSlots(data.slots.ToArray());
        machines[data.id] = new Live { data = data, view = view };
    }

    private void RemoveLocal(int id, bool effects)
    {
        if (!machines.TryGetValue(id, out Live live))
            return;

        machines.Remove(id);

        if (effects)
        {
            Vector3 at = live.data.position + Vector3.up * 1f;
            ZimboVfx.Debris(at, new[] { new Color(0.72f, 0.16f, 0.14f), new Color(0.55f, 0.57f, 0.6f), new Color(0.22f, 0.23f, 0.25f) }, 22);
            ZimboSfx.Play(ZimboSfx.Kind.Demolish, live.data.position);
            ZimboCameraShake.Add(0.15f, live.data.position);
        }

        if (live.view)
            Destroy(live.view.gameObject);
    }

    // ==================================================
    // WORLD SAVE
    // ==================================================

    public string CaptureWorldState()
    {
        VendingDocument document = new VendingDocument { nextId = nextId, spawnTimer = spawnTimer };

        foreach (Live live in machines.Values)
            document.machines.Add(live.data);

        document.machines.Sort((a, b) => a.id.CompareTo(b.id));
        return JsonUtility.ToJson(document);
    }

    public void ApplyWorldState(string json)
    {
        VendingDocument document = JsonUtility.FromJson<VendingDocument>(json);

        if (document == null || document.version != 1 || document.machines == null)
            throw new InvalidOperationException("Vending Save không hợp lệ.");

        foreach (int id in new List<int>(machines.Keys))
            RemoveLocal(id, false);

        nextId = Mathf.Max(1, document.nextId);
        spawnTimer = Mathf.Clamp(document.spawnTimer, 5f, spawnInterval);

        foreach (SavedMachine machine in document.machines)
        {
            if (machine == null || machine.slots == null)
                continue;

            // Stock đã lưu có thể chứa giá card cũ. Giá card luôn lấy
            // theo UpgradePrice hiện tại, kể cả sau khi tải lại World.
            for (int i = 0; i < machine.slots.Count; i++)
            {
                ZimboVendingSlot slot = machine.slots[i];

                if (!slot.IsCard)
                    continue;

                slot.price = UpgradePrice;
                machine.slots[i] = slot;
            }

            Upsert(machine);
            nextId = Mathf.Max(nextId, machine.id + 1);
        }
    }

    public void InitializeForNewWorld()
    {
        foreach (int id in new List<int>(machines.Keys))
            RemoveLocal(id, false);

        nextId = 1;
        spawnTimer = spawnInterval * 0.5f;
    }
}
