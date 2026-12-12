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

    private readonly NetworkVariable<bool> hostFriendlyFire =
        new NetworkVariable<bool>(
            false,
            NetworkVariableReadPermission.Everyone,
            NetworkVariableWritePermission.Server
        );

    /// <summary>Friendly fire setting replicated from the host's player object.</summary>
    public static bool FriendlyFireEnabled
    {
        get
        {
            NetworkManager manager = NetworkManager.Singleton;
            if (!manager || !manager.IsListening ||
                !manager.ConnectedClients.TryGetValue(NetworkManager.ServerClientId, out NetworkClient hostClient) ||
                !hostClient.PlayerObject)
                return false;

            ZimboOnlinePlayerBuilder host = hostClient.PlayerObject.GetComponent<ZimboOnlinePlayerBuilder>();
            return host && host.hostFriendlyFire.Value;
        }
    }

    /// <summary>Only the host's owned player object may change this server setting.</summary>
    public static bool SetHostFriendlyFire(bool enabled)
    {
        NetworkManager manager = NetworkManager.Singleton;
        if (!manager || !manager.IsHost ||
            !manager.ConnectedClients.TryGetValue(NetworkManager.ServerClientId, out NetworkClient hostClient) ||
            !hostClient.PlayerObject)
            return false;

        ZimboOnlinePlayerBuilder host = hostClient.PlayerObject.GetComponent<ZimboOnlinePlayerBuilder>();
        if (!host || !host.IsServer || !host.IsOwner || !host.IsSpawned)
            return false;

        host.hostFriendlyFire.Value = enabled;
        return true;
    }

    /// <summary>Máy này đang ở chế độ Xây (khóa bắn/nạp đạn).</summary>
    public static bool LocalBuildModeActive { get; private set; }

    [Header("1. Xây dựng")]

    [Tooltip("Màu bóng mờ khi đặt được.")]
    [SerializeField]
    private Color validColor = new Color(0.4f, 1f, 0.5f, 0.45f);

    [Tooltip("Màu bóng mờ khi không đặt được.")]
    [SerializeField]
    private Color invalidColor = new Color(1f, 0.3f, 0.25f, 0.45f);

    private ZimboOnlineInventory inventory;
    private bool buildMode;
    private Vector3 sleepBedPosition;
    private Quaternion sleepBedRotation;
    private bool hasSleepBed;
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
        return CanCraft(recipe, out _);
    }

    /// <summary>Công thức đã mở khóa theo cấp Player chưa (ADV-42).</summary>
    public bool IsUnlocked(ZimboRecipeBook.Recipe recipe)
    {
        if (recipe == null || recipe.unlockLevel <= 1)
            return true;

        ZimboOnlinePlayerProgression progression = GetComponent<ZimboOnlinePlayerProgression>();
        return progression && progression.Level >= recipe.unlockLevel;
    }

    /// <summary>Player đang đứng gần Bàn chế tạo.</summary>
    public bool NearStation =>
        ZimboCraftingStation.AnyInRange(transform.position, IsServer && !IsOwner ? 0.75f : 0f);

    /// <summary>Kiểm tra đủ điều kiện chế; reason là lý do hiển thị khi không chế được.</summary>
    public bool CanCraft(ZimboRecipeBook.Recipe recipe, out string reason)
    {
        reason = null;

        if (recipe == null || !recipe.result || !inventory)
        {
            reason = "Unknown recipe";
            return false;
        }

        if (!IsUnlocked(recipe))
        {
            reason = "Unlocks at level " + recipe.unlockLevel;
            return false;
        }

        if (recipe.requiresStation && !NearStation)
        {
            reason = "Needs a Workbench";
            return false;
        }

        if (MaxCraftable(recipe) <= 0)
        {
            reason = "Missing materials";
            return false;
        }

        return true;
    }

    /// <summary>Số lần chế tối đa theo nguyên liệu đang có.</summary>
    public int MaxCraftable(ZimboRecipeBook.Recipe recipe)
    {
        if (recipe == null || !recipe.result || !inventory)
            return 0;

        int max = int.MaxValue;

        foreach (ZimboRecipeBook.Ingredient ingredient in recipe.ingredients)
        {
            if (ingredient == null || !ingredient.item || ingredient.amount <= 0)
                continue;

            max = Mathf.Min(max, inventory.CountItem(ingredient.item.ItemId) / ingredient.amount);
        }

        return max == int.MaxValue ? 0 : max;
    }


    public void RequestCraft(int recipeIndex)
    {
        RequestCraft(recipeIndex, 1);
    }

    /// <summary>Chế times lần (Shift-click = chế tối đa).</summary>
    public void RequestCraft(int recipeIndex, int times)
    {
        if (IsOwner)
            CraftRpc(recipeIndex, Mathf.Clamp(times, 1, 99));
    }

    [Rpc(SendTo.Server)]
    private void CraftRpc(int recipeIndex, int times, RpcParams rpcParams = default)
    {
        if (rpcParams.Receive.SenderClientId != OwnerClientId)
            return;

        ZimboRecipeBook book = ZimboRecipeBook.Load();
        ZimboOnlinePlayerHealth health = GetComponent<ZimboOnlinePlayerHealth>();

        if (!book || recipeIndex < 0 || recipeIndex >= book.Recipes.Count || (health && health.IsDead))
            return;

        ZimboRecipeBook.Recipe recipe = book.Recipes[recipeIndex];

        if (!CanCraft(recipe, out string reason))
        {
            FeedbackRpc(false, reason ?? "Missing materials");
            return;
        }

        int count = Mathf.Min(Mathf.Clamp(times, 1, 99), MaxCraftable(recipe));

        for (int c = 0; c < count; c++)
        {
            foreach (ZimboRecipeBook.Ingredient ingredient in recipe.ingredients)
            {
                if (ingredient != null && ingredient.item)
                    inventory.TryRemoveItemServer(ingredient.item.ItemId, ingredient.amount);
            }
        }

        int total = recipe.resultAmount * count;
        int added = inventory.TryAddItemServer(recipe.result.ItemId, total);
        int leftover = total - added;
        bool droppedRemainder = false;

        if (leftover > 0)
        {
            ZimboOnlineWorldItemStore itemStore = ZimboOnlineWorldItemStore.Instance;

            if (itemStore && itemStore.WorldItemPrefab)
            {
                droppedRemainder = ZimboWorldItem.SpawnServer(
                    itemStore.WorldItemPrefab,
                    recipe.result.ItemId,
                    leftover,
                    transform.position + Vector3.up * 0.5f,
                    true
                ) != null;
            }

            if (!droppedRemainder)
            {
                // Không làm mất thành phẩm khi túi đầy nhưng World Item
                // chưa sẵn sàng: hoàn tác thành phẩm và trả nguyên liệu.
                if (added > 0)
                    inventory.TryRemoveItemServer(recipe.result.ItemId, added);

                foreach (ZimboRecipeBook.Ingredient ingredient in recipe.ingredients)
                {
                    if (ingredient != null && ingredient.item)
                        inventory.TryAddItemServer(
                            ingredient.item.ItemId,
                            ingredient.amount * count
                        );
                }

                FeedbackRpc(false, "Inventory full; unable to keep or drop the crafted item");
                return;
            }
        }

        string message = "Crafted " + recipe.result.DisplayName +
                         (total > 1 ? " x" + total : string.Empty);

        if (droppedRemainder)
            message += "; inventory full, remaining items dropped nearby";

        FeedbackRpc(true, message);
        ZimboWorldSaveSystem.RequestSaveSoon();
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

    /// <summary>Phát hiệu ứng viên đạn súng tự động tới các Client.</summary>
    public void BroadcastTurretShot(Vector3 origin, Vector3 direction)
    {
        if (!IsServer || !IsSpawned)
            return;

        const float speed = 18f;
        const float range = 18f;

        if (!Application.isBatchMode)
        {
            ZimboOnlineWeaponCombat.SpawnCosmeticBullet(
                ZimboOnlineWeaponCombat.SharedBulletPrefab,
                origin,
                direction,
                speed,
                range
            );
        }

        TurretShotRpc(origin, direction, speed, range);
    }

    [Rpc(SendTo.NotServer)]
    private void TurretShotRpc(
        Vector3 origin,
        Vector3 direction,
        float speed,
        float range)
    {
        ZimboOnlineWeaponCombat.SpawnCosmeticBullet(
            ZimboOnlineWeaponCombat.SharedBulletPrefab,
            origin,
            direction,
            speed,
            range
        );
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

    /// <summary>Nạp đạn từ túi vào súng tự động (phím Tương tác).</summary>
    public void RequestLoadTurret(int id)
    {
        if (IsOwner && IsSpawned && id >= 0)
            LoadTurretRpc(id);
    }

    [Rpc(SendTo.Server)]
    private void LoadTurretRpc(int id, RpcParams rpcParams = default)
    {
        if (rpcParams.Receive.SenderClientId != OwnerClientId)
            return;

        ZimboOnlinePlayerHealth health = GetComponent<ZimboOnlinePlayerHealth>();

        if (health && health.IsDead)
            return;

        ZimboOnlineStructureStore store = ZimboOnlineStructureStore.EnsureInstance();

        if (!store)
            return;

        bool ok = store.TryLoadTurretServer(id, GetComponent<ZimboOnlineInventory>(), transform.position, out string message);

        if (!string.IsNullOrEmpty(message))
            FeedbackRpc(ok, message);
    }

    /// <summary>Mở/đóng cổng gần nhất (phím Tương tác).</summary>
    public void RequestToggleGate(int id)
    {
        if (IsOwner && IsSpawned && id >= 0)
            ToggleGateRpc(id);
    }

    public void RequestSleep(int bedId)
    {
        if (IsOwner && IsSpawned && bedId >= 0)
            SleepRpc(bedId);
    }

    [Rpc(SendTo.Server)]
    private void SleepRpc(int bedId, RpcParams rpcParams = default)
    {
        if (rpcParams.Receive.SenderClientId != OwnerClientId)
            return;

        ZimboOnlinePlayerHealth health = GetComponent<ZimboOnlinePlayerHealth>();

        if (health && health.IsDead)
            return;

        ZimboOnlineStructureStore store = ZimboOnlineStructureStore.EnsureInstance();

        if (!store)
            return;

        bool ok = store.TrySleepServer(this, bedId, out string message);
        FeedbackRpc(ok, message ?? "Could not sleep");
    }

    public void BeginSleepServer(Vector3 bedPosition, Quaternion bedRotation)
    {
        if (!IsServer || !IsSpawned)
            return;

        sleepBedPosition = bedPosition;
        sleepBedRotation = bedRotation;
        hasSleepBed = true;

        CharacterController controller = GetComponent<CharacterController>();
        ZimboOnlinePlayerMotor motor = GetComponent<ZimboOnlinePlayerMotor>();
        if (controller)
            controller.enabled = false;
        transform.SetPositionAndRotation(bedPosition + Vector3.up * 0.43f, bedRotation);
        if (controller)
            controller.enabled = true;
        if (motor)
            motor.SetSleepingServer(true);
        SleepVisualClientRpc(true);
    }

    public void EndSleepServer(Vector3 exitPosition, Quaternion bedRotation)
    {
        if (!IsServer || !IsSpawned)
            return;

        hasSleepBed = false;

        CharacterController controller = GetComponent<CharacterController>();
        ZimboOnlinePlayerMotor motor = GetComponent<ZimboOnlinePlayerMotor>();
        if (controller)
            controller.enabled = false;
        transform.SetPositionAndRotation(exitPosition + Vector3.up * 0.03f, bedRotation);
        if (controller)
            controller.enabled = true;
        if (motor)
            motor.SetSleepingServer(false);
        SleepVisualClientRpc(false);
    }

    public bool WakeFromSleepServer()
    {
        if (!IsServer || !IsSpawned || !hasSleepBed)
            return false;

        Vector3 exitPosition = sleepBedPosition + sleepBedRotation * Vector3.forward * 1.2f;
        EndSleepServer(exitPosition, sleepBedRotation);
        return true;
    }

    public void BroadcastSleepStatusServer(string message)
    {
        if (IsServer && IsSpawned)
            SleepStatusClientRpc(message ?? string.Empty);
    }

    [ClientRpc]
    private void SleepVisualClientRpc(bool sleeping)
    {
        ZimboPlayerMovement movement = GetComponent<ZimboPlayerMovement>();
        if (movement)
            movement.SetSleepingVisual(sleeping);
        if (IsOwner)
        {
            ZimboSleepTransition screen = ZimboSleepTransition.FindInScene();
            if (!screen)
                return;
            if (sleeping)
                screen.Begin();
            else
                screen.End();
        }
    }

    [ClientRpc]
    private void SleepStatusClientRpc(string message)
    {
        ZimboSleepTransition screen = UnityEngine.Object.FindFirstObjectByType<ZimboSleepTransition>(
            FindObjectsInactive.Include);
        if (screen)
            screen.ShowStatus(message);
    }

    [Rpc(SendTo.Server)]
    private void ToggleGateRpc(int id, RpcParams rpcParams = default)
    {
        if (rpcParams.Receive.SenderClientId != OwnerClientId)
            return;

        ZimboOnlinePlayerHealth health = GetComponent<ZimboOnlinePlayerHealth>();

        if (health && health.IsDead)
            return;

        ZimboOnlineStructureStore store = ZimboOnlineStructureStore.EnsureInstance();

        if (store)
            store.TryToggleGateServer(id, transform.position);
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
        bool changed = buildMode != active;
        buildMode = active;
        LocalBuildModeActive = active && IsOwner;

        if (active && changed)
        {
            ZimboOnlineStructureStore store = ZimboOnlineStructureStore.Instance;
            ZimboBuildCatalog catalog = store ? store.Catalog : null;

            // Chọn công trình người chơi vừa có trong túi thay vì mặc định
            // vào một loại khác đang có số lượng 0.
            if (catalog)
            {
                for (int i = 0; i < catalog.Pieces.Count; i++)
                {
                    if (CountFor(i) > 0)
                    {
                        selectedPiece = i;
                        break;
                    }
                }
            }
        }

        if (changed && IsOwner)
        {
            if (active)
                ZimboPanelGroup.Opened(this, () => SetBuildMode(false));
            else
                ZimboPanelGroup.Closed(this);
        }

        if (!active && ghost)
        {
            Destroy(ghost);
            ghost = null;
            ghostPiece = -1;
        }
    }

    /// <summary>Chọn công trình từ bảng chọn (click thay cho lăn chuột).</summary>
    public void SelectPiece(int pieceIndex)
    {
        ZimboOnlineStructureStore store = ZimboOnlineStructureStore.Instance;
        ZimboBuildCatalog catalog = store ? store.Catalog : null;

        if (!catalog || pieceIndex < 0 || pieceIndex >= catalog.Pieces.Count)
            return;

        selectedPiece = pieceIndex;
        ZimboSfx.PlayUi(ZimboSfx.Kind.Click);
    }

    public int CountFor(int pieceIndex)
    {
        if (!inventory)
            inventory = GetComponent<ZimboOnlineInventory>();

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

        // Ưu tiên bám đầu nối tường/cổng gần đó, không có thì bám lưới.
        point.y = transform.position.y;
        Vector3 joinedPosition = store.SnapToNeighbors(selectedPiece, point, rotation, out bool joined);
        Vector3 position = joined ? joinedPosition : store.Snap(point);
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
        bool overUi = (ui && ui.BlocksCombatInput()) || ZimboBuildPalette.PointerOver;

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

        if (piece == null || !piece.HasVisual)
            return;

        if (!ghost || ghostPiece != selectedPiece)
        {
            if (ghost)
                Destroy(ghost);

            ghost = store.InstantiatePiece(piece, null);
            ghost.name = "BuildGhost";

            // Ghost chỉ để xem: tắt hiệu ứng / âm thanh của mô hình phòng thủ.
            foreach (ZimboDefenseVisual visual in ghost.GetComponentsInChildren<ZimboDefenseVisual>(true))
                Destroy(visual);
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
