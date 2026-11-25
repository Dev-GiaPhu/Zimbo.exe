using Unity.Collections;
using Unity.Netcode;
using UnityEngine;

/// <summary>
/// Inventory có Server làm nguồn dữ liệu chính.
/// Client chỉ gửi yêu cầu di chuyển stack/gán Hotbar.
/// Các hệ thống Loot/Pickup gọi AddItemServer trên Server.
/// </summary>
[DisallowMultipleComponent]
[RequireComponent(typeof(NetworkObject))]
public sealed class ZimboPlayerInventory : NetworkBehaviour
{
    private const int HotbarSlotCount = 4;

    [Header("1. Database")]
    [SerializeField] private ZimboItemDatabase itemDatabase;

    [Header("2. Capacity")]
    [Min(1)]
    [SerializeField] private int inventoryCapacity = 24;

    // Các collection được tạo trước NetworkSpawn để NGO quản lý lifecycle.
    private readonly NetworkList<ZimboInventoryStack> stacks =
        new NetworkList<ZimboInventoryStack>();

    // Giá trị là index trong stacks; -1 nghĩa là ô Hotbar trống.
    private readonly NetworkList<int> hotbarIndices =
        new NetworkList<int>();

    public int Capacity => inventoryCapacity;
    public int HotbarSlotCountValue => HotbarSlotCount;
    public NetworkList<ZimboInventoryStack> Stacks => stacks;
    public NetworkList<int> HotbarIndices => hotbarIndices;

    public override void OnNetworkSpawn()
    {
        if (!itemDatabase)
        {
            Debug.LogError("[Zimbo Inventory] Chưa gán ZimboItemDatabase.", this);
            return;
        }

        if (IsServer)
        {
            InitializeCollectionsServer();
        }
    }

    private void InitializeCollectionsServer()
    {
        while (stacks.Count < inventoryCapacity)
            stacks.Add(default);

        while (stacks.Count > inventoryCapacity)
            stacks.RemoveAt(stacks.Count - 1);

        if (hotbarIndices.Count != HotbarSlotCount)
        {
            hotbarIndices.Clear();
            for (int i = 0; i < HotbarSlotCount; i++)
                hotbarIndices.Add(-1);
        }
    }

    /// <summary>
    /// API dành cho gameplay chạy trên Server (loot, pickup, reward).
    /// Trả về số lượng chưa thêm được vì Inventory đã đầy.
    /// Không expose RPC cho Client tự tạo item.
    /// </summary>
    public int AddItemServer(string itemId, int amount)
    {
        if (!IsServer || !IsSpawned || !itemDatabase ||
            !itemDatabase.TryGetItem(itemId, out ZimboItemDefinition definition) ||
            amount <= 0)
            return amount;

        int remaining = amount;
        int maxStack = definition.MaxStack;

        if (maxStack > 1)
        {
            for (int i = 0; i < stacks.Count && remaining > 0; i++)
            {
                ZimboInventoryStack stack = stacks[i];
                if (stack.IsEmpty || stack.ItemId.ToString() != itemId)
                    continue;

                int space = maxStack - stack.Quantity;
                if (space <= 0)
                    continue;

                int added = Mathf.Min(space, remaining);
                stack.Quantity += added;
                stacks[i] = stack;
                remaining -= added;
            }
        }

        for (int i = 0; i < stacks.Count && remaining > 0; i++)
        {
            if (!stacks[i].IsEmpty)
                continue;

            int added = Mathf.Min(maxStack, remaining);
            stacks[i] = new ZimboInventoryStack(new FixedString64Bytes(itemId), added);
            remaining -= added;
        }

        return remaining;
    }

    /// <summary>Trừ số lượng theo Item ID, từ các stack đầu tiên.</summary>
    public bool RemoveItemServer(string itemId, int amount)
    {
        if (!IsServer || !IsSpawned || string.IsNullOrWhiteSpace(itemId) || amount <= 0)
            return false;

        int available = 0;
        for (int i = 0; i < stacks.Count; i++)
        {
            ZimboInventoryStack stack = stacks[i];
            if (!stack.IsEmpty && stack.ItemId.ToString() == itemId)
                available += stack.Quantity;
        }

        if (available < amount)
            return false;

        int remaining = amount;
        for (int i = 0; i < stacks.Count && remaining > 0; i++)
        {
            ZimboInventoryStack stack = stacks[i];
            if (stack.IsEmpty || stack.ItemId.ToString() != itemId)
                continue;

            int removed = Mathf.Min(stack.Quantity, remaining);
            stack.Quantity -= removed;
            remaining -= removed;

            if (stack.Quantity <= 0)
            {
                stacks[i] = default;
                ClearHotbarReferencesServer(i);
            }
            else
            {
                stacks[i] = stack;
            }
        }

        return true;
    }

    /// <summary>
    /// Server-side move/merge/split/swap.
    /// amount nhỏ hơn quantity nguồn sẽ tách stack.
    /// </summary>
    public bool MoveStackServer(int sourceIndex, int destinationIndex, int amount)
    {
        if (!IsServer || !IsSpawned ||
            sourceIndex < 0 || sourceIndex >= stacks.Count ||
            destinationIndex < 0 || destinationIndex >= stacks.Count ||
            sourceIndex == destinationIndex || amount <= 0)
            return false;

        ZimboInventoryStack source = stacks[sourceIndex];
        ZimboInventoryStack destination = stacks[destinationIndex];

        if (source.IsEmpty || amount > source.Quantity)
            return false;

        // Chuyển toàn bộ stack sang ô trống hoặc tách một phần.
        if (destination.IsEmpty)
        {
            destination = new ZimboInventoryStack(source.ItemId, amount);
            source.Quantity -= amount;

            stacks[destinationIndex] = destination;
            stacks[sourceIndex] = source.IsEmpty ? default : source;

            if (source.IsEmpty)
                MoveHotbarReferencesServer(sourceIndex, destinationIndex);

            return true;
        }

        // Chỉ merge khi cùng Item ID và còn sức chứa.
        if (destination.ItemId.Equals(source.ItemId))
        {
            if (!itemDatabase.TryGetItem(source.ItemId.ToString(), out ZimboItemDefinition definition))
                return false;

            int space = definition.MaxStack - destination.Quantity;
            if (space <= 0 || amount > space)
                return false;

            destination.Quantity += amount;
            source.Quantity -= amount;

            stacks[destinationIndex] = destination;
            stacks[sourceIndex] = source.IsEmpty ? default : source;

            if (source.IsEmpty)
                MoveHotbarReferencesServer(sourceIndex, destinationIndex);

            return true;
        }

        // Khác loại chỉ cho swap khi chuyển toàn bộ stack.
        if (amount != source.Quantity)
            return false;

        stacks[sourceIndex] = destination;
        stacks[destinationIndex] = source;
        SwapHotbarReferencesServer(sourceIndex, destinationIndex);
        return true;
    }


    /// <summary>
    /// Tra cứu vật phẩm đang gán vào Hotbar (slot 1-4).
    /// Dùng được trên Server và Client sau khi NetworkList đã đồng bộ.
    /// </summary>
    public bool TryGetHotbarItem(
        int hotbarSlot,
        out ZimboItemDefinition definition,
        out int quantity)
    {
        definition = null;
        quantity = 0;

        if (!itemDatabase ||
            hotbarSlot < 1 ||
            hotbarSlot > HotbarSlotCount ||
            hotbarIndices.Count != HotbarSlotCount)
            return false;

        int inventoryIndex = hotbarIndices[hotbarSlot - 1];
        if (inventoryIndex < 0 || inventoryIndex >= stacks.Count)
            return false;

        ZimboInventoryStack stack = stacks[inventoryIndex];
        if (stack.IsEmpty ||
            !itemDatabase.TryGetItem(stack.ItemId.ToString(), out definition))
            return false;

        quantity = stack.Quantity;
        return true;
    }

    /// <summary>
    /// Xác nhận item trong slot đúng luật GDD.
    /// Slot 1-2: Firearm; 3: Melee/Tool; 4: Consumable.
    /// </summary>
    public bool HasValidHotbarItem(int hotbarSlot)
    {
        return TryGetHotbarItem(hotbarSlot, out _, out _);
    }

    public void RequestMoveStack(int sourceIndex, int destinationIndex, int amount)
    {
        if (!IsSpawned || !IsClient || !IsOwner)
            return;

        RequestMoveStackRpc(sourceIndex, destinationIndex, amount);
    }

    public void RequestAssignHotbar(int hotbarSlot, int inventoryIndex)
    {
        if (!IsSpawned || !IsClient || !IsOwner)
            return;

        RequestAssignHotbarRpc(hotbarSlot, inventoryIndex);
    }

    public void RequestClearHotbar(int hotbarSlot)
    {
        if (!IsSpawned || !IsClient || !IsOwner)
            return;

        RequestAssignHotbarRpc(hotbarSlot, -1);
    }

    [Rpc(SendTo.Server)]
    private void RequestMoveStackRpc(
        int sourceIndex,
        int destinationIndex,
        int amount,
        RpcParams rpcParams = default)
    {
        if (!IsServer || rpcParams.Receive.SenderClientId != OwnerClientId)
            return;

        MoveStackServer(sourceIndex, destinationIndex, amount);
    }

    [Rpc(SendTo.Server)]
    private void RequestAssignHotbarRpc(
        int hotbarSlot,
        int inventoryIndex,
        RpcParams rpcParams = default)
    {
        if (!IsServer ||
            rpcParams.Receive.SenderClientId != OwnerClientId ||
            !itemDatabase ||
            hotbarSlot < 0 || hotbarSlot >= HotbarSlotCount)
            return;

        if (inventoryIndex == -1)
        {
            hotbarIndices[hotbarSlot] = -1;
            return;
        }

        if (inventoryIndex < 0 || inventoryIndex >= stacks.Count)
            return;

        ZimboInventoryStack stack = stacks[inventoryIndex];
        if (stack.IsEmpty ||
            !itemDatabase.TryGetItem(stack.ItemId.ToString(), out ZimboItemDefinition definition) ||
            !definition.CanPlaceInHotbarSlot(hotbarSlot + 1))
            return;

        hotbarIndices[hotbarSlot] = inventoryIndex;
    }

    private void ClearHotbarReferencesServer(int inventoryIndex)
    {
        for (int i = 0; i < hotbarIndices.Count; i++)
        {
            if (hotbarIndices[i] == inventoryIndex)
                hotbarIndices[i] = -1;
        }
    }

    private void MoveHotbarReferencesServer(int fromIndex, int toIndex)
    {
        for (int i = 0; i < hotbarIndices.Count; i++)
        {
            if (hotbarIndices[i] == fromIndex)
                hotbarIndices[i] = toIndex;
        }
    }

    private void SwapHotbarReferencesServer(int firstIndex, int secondIndex)
    {
        for (int i = 0; i < hotbarIndices.Count; i++)
        {
            if (hotbarIndices[i] == firstIndex)
                hotbarIndices[i] = secondIndex;
            else if (hotbarIndices[i] == secondIndex)
                hotbarIndices[i] = firstIndex;
        }
    }

    private void OnValidate()
    {
        inventoryCapacity = Mathf.Max(1, inventoryCapacity);
    }
}
