using System;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.InputSystem;

/// <summary>
/// Chế tạo và Xây dựng của Player Online.
///
/// Chế tạo (GDD: công thức cơ bản trong Inventory, biết sẵn, làm ngay):
/// - Client gửi chỉ số công thức, Server kiểm tra nguyên liệu,
///   trừ nguyên liệu, thêm thành phẩm (túi đầy thì rơi xuống đất).
///
/// Xây dựng (phím mặc định B):
/// - Bóng mờ xanh/đỏ theo lưới, cuộn chuột đổi loại, R xoay,
///   chuột trái đặt (tiêu hao 1 Item), chuột phải tháo (hoàn Item).
/// - Server quyết định và đồng bộ qua ZimboOnlineStructureStore.
/// </summary>
[DisallowMultipleComponent]
public sealed class ZimboOnlinePlayerBuilder : NetworkBehaviour
{
    public static ZimboOnlinePlayerBuilder Local { get; private set; }

    /// <summary>Máy này đang ở chế độ Xây (khóa bắn/nạp đạn).</summary>
    public static bool LocalBuildModeActive { get; private set; }

    [Header("1. Xây dựng")]

    [Tooltip("Màu bóng mờ khi đặt được.")]
    [SerializeField]
    private Color validColor = new Color(0.4f, 1f, 0.5f, 0.45f);

    [Tooltip("Màu bóng mờ khi không đặt được.")]
    [SerializeField]
    private Color invalidColor = new Color(1f, 0.3f, 0.25f, 0.45f);

    [Header("2. Trader (máy bán hàng)")]

    [Tooltip("Bán kính Server chấp nhận khi kiểm tra Player đứng gần máy bán hàng.")]
    [Min(0.5f)]
    [SerializeField] private float traderServerRadius = 3f;

    private ZimboOnlineInventory inventory;
    private bool buildMode;
    private int selectedPiece;
    private int rotation;
    private GameObject ghost;
    private int ghostPiece = -1;
    private Material ghostMaterial;
    private bool ghostValid;
    private Vector3 ghostPosition;

    /// <summary>Client chủ: kết quả chế tạo/xây (HUD hiện thông báo).</summary>
    public event Action<bool, string> Feedback;

    public bool BuildMode => buildMode;
    public int SelectedPiece => selectedPiece;
    public bool GhostValid => ghostValid;

    private void Awake()
    {
        inventory = GetComponent<ZimboOnlineInventory>();
    }

    public override void OnNetworkSpawn()
    {
        ZimboOnlineStructureStore store = ZimboOnlineStructureStore.EnsureInstance();

        if (IsOwner)
            Local = this;

        // Client mới vào: Server gửi toàn bộ công trình hiện có.
        if (IsServer && !IsOwnedByServer && store)
            FullStateRpc(store.Snapshot());
    }

    public override void OnNetworkDespawn()
    {
        if (Local == this)
        {
            Local = null;
            SetBuildMode(false);
        }
    }

    // ==================================================
    // CHẾ TẠO
    // ==================================================

    public bool CanCraft(ZimboRecipeBook.Recipe recipe)
    {
        if (recipe == null || !recipe.result || !inventory)
            return false;

        foreach (ZimboRecipeBook.Ingredient ingredient in recipe.ingredients)
        {
            if (ingredient == null || !ingredient.item ||
                inventory.CountItem(ingredient.item.ItemId) < ingredient.amount)
            {
                return false;
            }
        }

        return true;
    }

    public void RequestCraft(int recipeIndex)
    {
        if (IsOwner)
            CraftRpc(recipeIndex);
    }

    [Rpc(SendTo.Server)]
    private void CraftRpc(int recipeIndex, RpcParams rpcParams = default)
    {
        if (rpcParams.Receive.SenderClientId != OwnerClientId)
            return;

        ZimboRecipeBook book = ZimboRecipeBook.Load();
        ZimboOnlinePlayerHealth health = GetComponent<ZimboOnlinePlayerHealth>();

        if (!book || recipeIndex < 0 || recipeIndex >= book.Recipes.Count || (health && health.IsDead))
            return;

        ZimboRecipeBook.Recipe recipe = book.Recipes[recipeIndex];

        if (!CanCraft(recipe))
        {
            FeedbackRpc(false, "Missing materials");
            return;
        }

        foreach (ZimboRecipeBook.Ingredient ingredient in recipe.ingredients)
            inventory.TryRemoveItemServer(ingredient.item.ItemId, ingredient.amount);

        int added = inventory.TryAddItemServer(recipe.result.ItemId, recipe.resultAmount);
        int leftover = recipe.resultAmount - added;

        if (leftover > 0)
        {
            ZimboOnlineWorldItemStore itemStore = ZimboOnlineWorldItemStore.Instance;

            if (itemStore && itemStore.WorldItemPrefab)
                ZimboWorldItem.SpawnServer(itemStore.WorldItemPrefab, recipe.result.ItemId, leftover, transform.position + Vector3.up * 0.5f, true);
        }

        FeedbackRpc(true, "Crafted " + recipe.result.DisplayName + (recipe.resultAmount > 1 ? " x" + recipe.resultAmount : string.Empty));
    }

    // ==================================================
    // TRADER (MÁY BÁN HÀNG)
    // ==================================================

    public bool CanAfford(ZimboTraderCatalog.Offer offer)
    {
        ZimboOnlinePlayerSurvival survival = GetComponent<ZimboOnlinePlayerSurvival>();
        return offer != null && offer.item && survival && survival.Money >= offer.price;
    }

    public void RequestBuy(int offerIndex)
    {
        if (IsOwner)
            BuyRpc(offerIndex);
    }

    [Rpc(SendTo.Server)]
    private void BuyRpc(int offerIndex, RpcParams rpcParams = default)
    {
        if (rpcParams.Receive.SenderClientId != OwnerClientId) return;

        ZimboTraderCatalog catalog = ZimboTraderCatalog.Load();
        ZimboOnlinePlayerHealth health = GetComponent<ZimboOnlinePlayerHealth>();
        ZimboOnlinePlayerSurvival survival = GetComponent<ZimboOnlinePlayerSurvival>();

        if (!catalog || !survival || !inventory || offerIndex < 0 || offerIndex >= catalog.Offers.Count || (health && health.IsDead))
        {
            return;
        }

        if (!ZimboTraderMachine.FindNearest(transform.position, traderServerRadius))
        {
            FeedbackRpc(false, "Too far from the machine");
            return;
        }

        ZimboTraderCatalog.Offer offer = catalog.Offers[offerIndex];

        if (offer == null || !offer.item) return;

        if (!survival.TrySpendMoneyServer(offer.price))
        {
            FeedbackRpc(false, "Not enough money");
            return;
        }

        int added = inventory.TryAddItemServer(offer.item.ItemId, offer.amount);
        int leftover = offer.amount - added;

        if (leftover > 0)
        {
            ZimboOnlineWorldItemStore itemStore = ZimboOnlineWorldItemStore.Instance;

            if (itemStore && itemStore.WorldItemPrefab)
                ZimboWorldItem.SpawnServer(itemStore.WorldItemPrefab, offer.item.ItemId, leftover, transform.position + Vector3.up * 0.5f, true);
        }

        FeedbackRpc(true, "Bought " + offer.item.DisplayName + (offer.amount > 1 ? " x" + offer.amount : string.Empty));
    }

    [Rpc(SendTo.Owner)]
    private void FeedbackRpc(bool success, string message)
    {
        Feedback?.Invoke(success, message);

        if (success)
            ZimboVfx.Sparkle(transform.position + Vector3.up, new Color(1f, 0.85f, 0.4f), 16, 0.6f, 0.08f);
    }

    // ==================================================
    // XÂY DỰNG - MẠNG
    // ==================================================

    [Rpc(SendTo.Owner)]
    private void FullStateRpc(ZimboStructureNet[] all)
    {
        ZimboOnlineStructureStore store = ZimboOnlineStructureStore.EnsureInstance();

        if (store)
            store.ClientApplyFull(all);
    }

    public void BroadcastStructure(ZimboStructureNet data, bool removed)
    {
        if (IsServer && IsSpawned)
            StructureRpc(data, removed);
    }

    [Rpc(SendTo.NotServer)]
    private void StructureRpc(ZimboStructureNet data, bool removed)
    {
        ZimboOnlineStructureStore store = ZimboOnlineStructureStore.EnsureInstance();

        if (store)
            store.ClientApply(data, removed);
    }

    [Rpc(SendTo.Server)]
    private void PlaceRpc(int piece, Vector3 position, int rot, RpcParams rpcParams = default)
    {
        if (rpcParams.Receive.SenderClientId != OwnerClientId)
            return;

        ZimboOnlinePlayerHealth health = GetComponent<ZimboOnlinePlayerHealth>();
        ZimboOnlineStructureStore store = ZimboOnlineStructureStore.EnsureInstance();

        if (!store || (health && health.IsDead))
            return;

        if (!store.TryPlaceServer(this, piece, position, rot, out string reason))
            FeedbackRpc(false, reason ?? "Cannot build here");
    }

    [Rpc(SendTo.Server)]
    private void RemoveRpc(int id, RpcParams rpcParams = default)
    {
        if (rpcParams.Receive.SenderClientId != OwnerClientId)
            return;

        ZimboOnlineStructureStore store = ZimboOnlineStructureStore.EnsureInstance();

        if (store)
            store.TryRemoveServer(this, id);
    }

    // ==================================================
    // XÂY DỰNG - CLIENT CHỦ
    // ==================================================

    private void Update()
    {
        if (!IsOwner || !IsSpawned)
            return;

        ZimboOnlinePlayerHealth health = GetComponent<ZimboOnlinePlayerHealth>();
        bool dead = health && health.IsDead;

        if (buildMode && (dead || ZimboInputBindings.GameplayInputBlocked))
        {
            // Menu mở hoặc chết: tạm ẩn bóng mờ, chết thì thoát hẳn.
            if (dead)
                SetBuildMode(false);
            else if (ghost)
                ghost.SetActive(false);

            return;
        }

        if (!dead &&
            !ZimboInputBindings.GameplayInputBlocked &&
            ZimboInputBindings.WasPressedThisFrame(ZimboInputAction.BuildMode))
        {
            SetBuildMode(!buildMode);
        }

        if (buildMode)
            UpdateBuildMode();
    }

    private void SetBuildMode(bool active)
    {
        buildMode = active;
        LocalBuildModeActive = active && IsOwner;

        if (!active && ghost)
        {
            Destroy(ghost);
            ghost = null;
            ghostPiece = -1;
        }
    }

    public int CountFor(int pieceIndex)
    {
        ZimboOnlineStructureStore store = ZimboOnlineStructureStore.Instance;
        ZimboBuildCatalog.Piece piece = store ? store.GetPiece(pieceIndex) : null;
        return piece != null && piece.item && inventory ? inventory.CountItem(piece.item.ItemId) : 0;
    }

    private void UpdateBuildMode()
    {
        ZimboOnlineStructureStore store = ZimboOnlineStructureStore.EnsureInstance();
        ZimboBuildCatalog catalog = store ? store.Catalog : null;

        if (!catalog || catalog.Pieces.Count == 0)
            return;

        Mouse mouse = Mouse.current;
        Keyboard keyboard = Keyboard.current;

        if (mouse != null)
        {
            float scroll = mouse.scroll.ReadValue().y;

            if (Mathf.Abs(scroll) > 0.01f)
                selectedPiece = (selectedPiece + (scroll > 0f ? -1 : 1) + catalog.Pieces.Count) % catalog.Pieces.Count;
        }

        selectedPiece = Mathf.Clamp(selectedPiece, 0, catalog.Pieces.Count - 1);

        if (keyboard != null && ZimboInputBindings.WasPressedThisFrame(ZimboInputAction.Reload))
            rotation = (rotation + 1) & 3;

        if (!TryGetMouseGround(out Vector3 point))
        {
            if (ghost)
                ghost.SetActive(false);

            return;
        }

        Vector3 position = store.Snap(point);
        position.y = transform.position.y;

        Vector3 delta = position - transform.position;
        delta.y = 0f;

        bool inRange = delta.magnitude <= store.MaxPlaceDistance;
        bool hasItem = CountFor(selectedPiece) > 0;
        ghostValid = inRange && hasItem && store.CanPlace(selectedPiece, position, rotation, out _);
        ghostPosition = position;

        UpdateGhost(store, position);

        // Không đặt khi con trỏ đang trên giao diện.
        ZimboOnlineInventoryUI ui = ZimboOnlineInventoryUI.LocalInstance;
        bool overUi = ui && ui.BlocksCombatInput();

        if (mouse == null || overUi)
            return;

        if (mouse.leftButton.wasPressedThisFrame)
        {
            if (ghostValid)
                PlaceRpc(selectedPiece, ghostPosition, rotation);
            else
                Feedback?.Invoke(false, !hasItem ? "Craft this piece first [C]" : !inRange ? "Too far" : "Blocked");
        }

        if (mouse.rightButton.wasPressedThisFrame)
        {
            int id = store.FindStructureAt(point, 1.2f);

            if (id >= 0)
                RemoveRpc(id);
        }
    }

    private bool TryGetMouseGround(out Vector3 point)
    {
        point = default;
        Camera camera = Camera.main;

        if (!camera || Mouse.current == null)
            return false;

        Ray ray = camera.ScreenPointToRay(Mouse.current.position.ReadValue());
        Plane plane = new Plane(Vector3.up, transform.position);

        if (!plane.Raycast(ray, out float distance))
            return false;

        point = ray.GetPoint(distance);
        return true;
    }

    private void UpdateGhost(ZimboOnlineStructureStore store, Vector3 position)
    {
        ZimboBuildCatalog.Piece piece = store.GetPiece(selectedPiece);

        if (piece == null || !piece.prefab)
            return;

        if (!ghost || ghostPiece != selectedPiece)
        {
            if (ghost)
                Destroy(ghost);

            ghost = Instantiate(piece.prefab);
            ghost.name = "BuildGhost";
            ghostPiece = selectedPiece;

            foreach (Collider collider in ghost.GetComponentsInChildren<Collider>(true))
                Destroy(collider);

            foreach (NavMeshObstacle obstacle in ghost.GetComponentsInChildren<NavMeshObstacle>(true))
                Destroy(obstacle);

            if (!ghostMaterial)
                ghostMaterial = ZimboVfx.CreateParticleMaterial(true, null);

            foreach (Renderer renderer in ghost.GetComponentsInChildren<Renderer>(true))
            {
                Material[] materials = new Material[renderer.sharedMaterials.Length];

                for (int i = 0; i < materials.Length; i++)
                    materials[i] = ghostMaterial;

                renderer.sharedMaterials = materials;
                renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }

            Transform opened = ghost.transform.Find("Opened");

            if (opened)
                opened.gameObject.SetActive(false);
        }

        ghost.SetActive(true);
        ghost.transform.SetPositionAndRotation(
            Vector3.Lerp(ghost.transform.position, position, ghost.activeSelf ? 0.5f : 1f),
            Quaternion.Slerp(ghost.transform.rotation, store.RotationOf(rotation), 0.4f));

        float pulse = 0.8f + 0.2f * Mathf.Sin(Time.unscaledTime * 6f);
        Color color = ghostValid ? validColor : invalidColor;
        ghostMaterial.SetColor("_BaseColor", new Color(color.r, color.g, color.b, color.a * pulse));
    }
}
