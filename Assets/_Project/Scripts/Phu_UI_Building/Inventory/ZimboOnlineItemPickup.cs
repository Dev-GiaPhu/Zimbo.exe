using System;
using System.Collections.Generic;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.InputSystem;

[DisallowMultipleComponent]
[RequireComponent(typeof(NetworkObject))]
[RequireComponent(typeof(ZimboOnlineInventory))]
public sealed class ZimboOnlineItemPickup : NetworkBehaviour
{
    public enum PickupResult : byte
    {
        Success,
        Partial,
        InventoryFull,
        OutOfRange,
        NoItem,
        Unavailable
    }

    [Header("1. Tham chiếu")]

    [Tooltip("Inventory của Player trên cùng GameObject.")]
    [SerializeField]
    private ZimboOnlineInventory inventory;

    [Tooltip("Kiểm tra Player còn sống trước khi nhặt.")]
    [SerializeField]
    private ZimboOnlinePlayerHealth playerHealth;

    [Header("2. Tương tác")]

    // Phím nhặt/mở vật chứa (mặc định F) được gán
    // trong Settings (ZimboInputBindings).

    [Tooltip(
        "Bán kính nhặt vật phẩm trên mặt phẳng XZ.\n" +
        "Server sử dụng giá trị này để xác thực."
    )]
    [SerializeField]
    [Min(0.1f)]
    private float pickupRadius = 2f;

    [Tooltip("Khoảng thời gian tối thiểu giữa hai lần nhặt.")]
    [SerializeField]
    [Min(0.01f)]
    private float pickupCooldown = 0.15f;

    [Header("3. Debug")]

    [Tooltip("Hiển thị phạm vi nhặt trong Scene View.")]
    [SerializeField]
    private bool showPickupRadius = true;

    [Tooltip("Ghi kết quả nhặt vật phẩm trong Console.")]
    [SerializeField]
    private bool logPickup = true;

    private readonly NetworkVariable<float> syncedPickupRadius =
        new NetworkVariable<float>(
            2f,
            NetworkVariableReadPermission.Everyone,
            NetworkVariableWritePermission.Server
        );

    private readonly List<ZimboWorldItem> nearbyItems =
        new List<ZimboWorldItem>();

    private readonly List<ZimboWorldItem> serverNearbyItems =
        new List<ZimboWorldItem>();

    private float nextLocalPickupTime;
    private float nextServerPickupTime;

    public float PickupRadius =>
        IsSpawned
            ? syncedPickupRadius.Value
            : pickupRadius;

    public IReadOnlyList<ZimboWorldItem> NearbyItems =>
        nearbyItems;

    public ZimboWorldItem NearestItem =>
        nearbyItems.Count > 0
            ? nearbyItems[0]
            : null;

    /// <summary>
    /// Nearby UI có thể đăng ký sự kiện này
    /// để hiển thị kết quả nhặt vật phẩm.
    /// </summary>
    public event Action<PickupResult, int> PickupCompleted;

    private void Awake()
    {
        ResolveReferences();
    }

    private void ResolveReferences()
    {
        if (!inventory)
        {
            inventory =
                GetComponent<ZimboOnlineInventory>();
        }

        if (!playerHealth)
        {
            playerHealth =
                GetComponent<ZimboOnlinePlayerHealth>();
        }
    }

    /// <summary>
    /// Bộ nhặt đồ của Player do máy này điều khiển
    /// (gợi ý phím tương tác dùng để hiển thị).
    /// </summary>
    public static ZimboOnlineItemPickup Local { get; private set; }

    /// <summary>Player của bộ nhặt đồ này đã chết.</summary>
    public bool IsOwnerDead =>
        playerHealth && playerHealth.IsDead;

    public override void OnNetworkSpawn()
    {
        ResolveReferences();

        if (IsClient && IsOwner)
            Local = this;

        nextLocalPickupTime = 0f;
        nextServerPickupTime = 0f;

        nearbyItems.Clear();
        serverNearbyItems.Clear();

        if (IsServer)
        {
            syncedPickupRadius.Value =
                Mathf.Max(0.1f, pickupRadius);
        }
    }

    public override void OnNetworkDespawn()
    {
        if (Local == this)
            Local = null;

        nearbyItems.Clear();
        serverNearbyItems.Clear();
    }

    // Giữ E để giương lại bẫy kẹp.
    private const float TrapHoldSeconds = 1.2f;
    private int trapHoldId = -1;
    private float trapHoldTime;

    /// <summary>Tiến độ giữ E của người chơi cục bộ (0..1), để gợi ý hiện %.</summary>
    public static float TrapHoldProgress { get; private set; }

    private void UpdateTrapHold(ZimboInteractionTargeting.Target target)
    {
        bool holding = target.IsValid && target.kind == ZimboInteractionTargeting.Kind.Trap &&
                       ZimboInputBindings.IsPressed(ZimboInputAction.Interact);

        if (!holding || target.gateId != trapHoldId)
        {
            trapHoldId = holding ? target.gateId : -1;
            trapHoldTime = 0f;
            TrapHoldProgress = 0f;

            if (!holding)
                return;
        }

        trapHoldTime += Time.unscaledDeltaTime;
        TrapHoldProgress = Mathf.Clamp01(trapHoldTime / TrapHoldSeconds);

        if (trapHoldTime >= TrapHoldSeconds)
        {
            ZimboOnlinePlayerBuilder builder = GetComponent<ZimboOnlinePlayerBuilder>();
            if (builder)
                builder.RequestRearmTrap(trapHoldId);

            ZimboSfx.Play(ZimboSfx.Kind.SlideRack, transform.position, 0.8f);
            trapHoldId = -1;
            trapHoldTime = -10f;
            TrapHoldProgress = 0f;
        }
    }

    private void Update()
    {
#if UNITY_EDITOR

        // Cho phép chỉnh bán kính trực tiếp
        // trong Inspector phía Server khi Play Mode.
        if (IsSpawned && IsServer)
        {
            float radius =
                Mathf.Max(0.1f, pickupRadius);

            if (!Mathf.Approximately(
                syncedPickupRadius.Value,
                radius))
            {
                syncedPickupRadius.Value = radius;
            }
        }

#endif

        if (!IsSpawned ||
            !IsClient ||
            !IsOwner)
        {
            return;
        }

        if (playerHealth && playerHealth.IsDead)
        {
            nearbyItems.Clear();
            return;
        }

        RefreshNearbyItems();

        Keyboard keyboard = Keyboard.current;

        if (keyboard == null ||
            ZimboInputBindings.GameplayInputBlocked)
        {
            return;
        }

        if (IsOwner)
            UpdateTrapHold(ZimboInteractionTargeting.Resolve(this));

        // Một phím [E] cho mọi tương tác (kể cả khi Inventory mở).
        // Mục tiêu do ZimboInteractionTargeting chọn: ưu tiên vật
        // đang nhìn / trỏ chuột vào, sau đó tới vật gần nhất, bỏ qua
        // vật bị tường che. Prompt trên màn hình dùng cùng kết quả.
        if (ZimboInputBindings.WasPressedThisFrame(
            ZimboInputAction.Interact))
        {
            // Đang nằm trên giường: E = rời giường.
            ZimboOnlinePlayerBuilder sleepBuilder = GetComponent<ZimboOnlinePlayerBuilder>();
            if (sleepBuilder && sleepBuilder.IsSleeping)
            {
                sleepBuilder.RequestWakeFromBed();
                return;
            }

            Interact(ZimboInteractionTargeting.Resolve(this));
        }
    }

    private void Interact(ZimboInteractionTargeting.Target target)
    {
        if (!target.IsValid)
            return;

        switch (target.kind)
        {
            case ZimboInteractionTargeting.Kind.Item:
                RequestPickupItem((ZimboWorldItem)target.obj);
                break;

            case ZimboInteractionTargeting.Kind.Container:
                RequestOpenContainer((ZimboLootContainer)target.obj);
                break;

            case ZimboInteractionTargeting.Kind.Station:
                if (ZimboCraftingStationUI.Instance)
                    ZimboCraftingStationUI.Instance.Open((ZimboCraftingStation)target.obj);
                break;

            case ZimboInteractionTargeting.Kind.Gate:
                // Cổng chỉ mở/đóng khi bấm phím, Server đồng bộ cho mọi người.
                ZimboOnlinePlayerBuilder builder = GetComponent<ZimboOnlinePlayerBuilder>();

                if (builder)
                    builder.RequestToggleGate(target.gateId);
                break;

            case ZimboInteractionTargeting.Kind.Turret:
                ZimboOnlinePlayerBuilder loader = GetComponent<ZimboOnlinePlayerBuilder>();

                if (loader)
                    loader.RequestLoadTurret(target.gateId);
                break;

            case ZimboInteractionTargeting.Kind.Bed:
                ZimboOnlinePlayerBuilder sleeper = GetComponent<ZimboOnlinePlayerBuilder>();

                if (sleeper)
                    sleeper.RequestSleep(target.gateId);
                break;

            case ZimboInteractionTargeting.Kind.Vending:
                if (ZimboVendingMachineUI.Instance)
                    ZimboVendingMachineUI.Instance.Open((ZimboVendingMachine)target.obj);
                break;
        }
    }

    // ==================================================
    // MỞ VẬT CHỨA LOOT
    // ==================================================

    /// <summary>
    /// Gửi yêu cầu mở vật chứa gần nhất.
    /// Client chỉ chọn mục tiêu; Server kiểm tra lại
    /// khoảng cách, chế độ mở và trạng thái vật chứa.
    /// </summary>
    public void RequestOpenNearestContainer()
    {
        RequestOpenContainer(
            ZimboLootContainer.FindNearestOpenable(
                transform.position,
                PickupRadius
            ));
    }

    /// <summary>Mở đúng vật chứa được chọn (Server kiểm tra lại phạm vi).</summary>
    public void RequestOpenContainer(ZimboLootContainer container)
    {
        if (!CanSendPickupRequest())
            return;

        if (!container ||
            !container.HasSourceKey ||
            System.Text.Encoding.UTF8.GetByteCount(
                container.SourceKey) > 120)
        {
            return;
        }

        nextLocalPickupTime =
            Time.unscaledTime +
            pickupCooldown;

        OpenLootContainerRpc(
            new Unity.Collections.FixedString128Bytes(
                container.SourceKey
            )
        );
    }

    [Rpc(SendTo.Server)]
    private void OpenLootContainerRpc(
        Unity.Collections.FixedString128Bytes sourceKey,
        RpcParams rpcParams = default)
    {
        if (!ValidateServerRequest(
            rpcParams.Receive.SenderClientId))
        {
            return;
        }

        ZimboOnlineLootSourceStore store =
            ZimboOnlineLootSourceStore.Instance;

        if (!store)
            return;

        bool opened =
            store.TryOpenContainerServer(
                sourceKey.ToString(),
                transform.position,
                PickupRadius,
                out string reason
            );

        if (logPickup)
        {
            Debug.Log(
                "[Zimbo Online Pickup] Mở vật chứa" +
                " | Key=" + sourceKey +
                " | Result=" + (opened ? "OK" : reason),
                this
            );
        }
    }

    /// <summary>
    /// Cập nhật danh sách từ gần đến xa.
    /// Nearby UI sử dụng trực tiếp danh sách này.
    /// </summary>
    public void RefreshNearbyItems()
    {
        if (!IsSpawned ||
            !IsClient ||
            !IsOwner ||
            (playerHealth && playerHealth.IsDead))
        {
            nearbyItems.Clear();
            return;
        }

        ZimboWorldItem.GetNearbyItems(
            transform.position,
            PickupRadius,
            nearbyItems
        );
    }

    /// <summary>
    /// Nhấn F: Server tự tìm vật phẩm gần nhất.
    /// Không yêu cầu Client cung cấp khoảng cách.
    /// </summary>
    public void RequestPickupNearest()
    {
        if (!CanSendPickupRequest())
            return;

        RefreshNearbyItems();

        if (nearbyItems.Count == 0)
            return;

        nextLocalPickupTime =
            Time.unscaledTime +
            pickupCooldown;

        PickupNearestRpc();
    }

    /// <summary>
    /// API cho Nearby Panel.
    /// Nhặt vật phẩm được click thay vì item gần nhất.
    /// </summary>
    public void RequestPickupItem(
        ZimboWorldItem item)
    {
        if (!CanSendPickupRequest() ||
            !item ||
            !item.IsAvailable)
        {
            return;
        }

        if (item.GetSqrDistanceXZ(
            transform.position) >
            PickupRadius * PickupRadius)
        {
            PublishResult(
                PickupResult.OutOfRange,
                0
            );

            return;
        }

        nextLocalPickupTime =
            Time.unscaledTime +
            pickupCooldown;

        PickupSpecificItemRpc(
            new NetworkObjectReference(
                item.NetworkObject
            )
        );
    }

    private bool CanSendPickupRequest()
    {
        return IsSpawned &&
               IsClient &&
               IsOwner &&
               inventory &&
               (!playerHealth ||
                !playerHealth.IsDead) &&
               Time.unscaledTime >=
                   nextLocalPickupTime;
    }

    // ==================================================
    // NHẶT VẬT PHẨM GẦN NHẤT
    // ==================================================

    [Rpc(SendTo.Server)]
    private void PickupNearestRpc(
        RpcParams rpcParams = default)
    {
        if (!ValidateServerRequest(
            rpcParams.Receive.SenderClientId))
        {
            return;
        }

        ZimboWorldItem.GetNearbyItems(
            transform.position,
            PickupRadius,
            serverNearbyItems
        );

        if (serverNearbyItems.Count == 0)
        {
            PickupResultRpc(
                (byte)PickupResult.NoItem,
                0
            );

            return;
        }

        // Chỉ xét vật phẩm gần nhất.
        // Không tự chuyển sang item xa hơn
        // nếu Inventory không đủ sức chứa.
        ZimboWorldItem nearest =
            serverNearbyItems[0];

        ExecutePickupServer(nearest);
    }

    // ==================================================
    // NHẶT VẬT PHẨM ĐƯỢC CHỌN
    // ==================================================

    [Rpc(SendTo.Server)]
    private void PickupSpecificItemRpc(
        NetworkObjectReference itemReference,
        RpcParams rpcParams = default)
    {
        if (!ValidateServerRequest(
            rpcParams.Receive.SenderClientId))
        {
            return;
        }

        if (!itemReference.TryGet(
            out NetworkObject targetObject,
            NetworkManager))
        {
            PickupResultRpc(
                (byte)PickupResult.Unavailable,
                0
            );

            return;
        }

        if (!targetObject ||
            !targetObject.TryGetComponent(
                out ZimboWorldItem item))
        {
            PickupResultRpc(
                (byte)PickupResult.Unavailable,
                0
            );

            return;
        }

        ExecutePickupServer(item);
    }

    private bool ValidateServerRequest(
        ulong senderClientId)
    {
        if (!IsServer ||
            !IsSpawned ||
            senderClientId != OwnerClientId ||
            !inventory ||
            !inventory.IsSpawned ||
            !inventory.IsPersistenceReady)
        {
            return false;
        }

        if (playerHealth &&
            playerHealth.IsDead)
        {
            return false;
        }

        float now = Time.unscaledTime;

        if (now < nextServerPickupTime)
            return false;

        nextServerPickupTime =
            now +
            Mathf.Max(0.01f, pickupCooldown);

        return true;
    }

    // ==================================================
    // THỰC HIỆN NHẶT TRÊN SERVER
    // ==================================================

    private void ExecutePickupServer(
        ZimboWorldItem item)
    {
        if (!IsServer ||
            !item ||
            !item.IsAvailable)
        {
            PickupResultRpc(
                (byte)PickupResult.Unavailable,
                0
            );

            return;
        }

        float radius = PickupRadius;

        if (item.GetSqrDistanceXZ(
            transform.position) >
            radius * radius)
        {
            PickupResultRpc(
                (byte)PickupResult.OutOfRange,
                0
            );

            return;
        }

        if (!inventory.Database ||
            !inventory.Database.IsValid ||
            !inventory.Database.TryGetItem(
                item.ItemId,
                out _))
        {
            PickupResultRpc(
                (byte)PickupResult.Unavailable,
                0
            );

            return;
        }

        int originalAmount =
            item.Amount;

        // Tiền: cộng vào ví, không chiếm ô túi đồ.
        if (inventory.Database.TryGetItem(
                item.ItemId,
                out ZimboItemDefinition pickedDefinition) &&
            pickedDefinition.IsCurrency)
        {
            ZimboOnlinePlayerSurvival survival =
                GetComponent<ZimboOnlinePlayerSurvival>();

            int coins = survival
                ? item.TryCollectWholeServer(transform.position, radius)
                : 0;

            if (coins > 0)
                survival.AddMoneyServer(coins);

            PickupResultRpc(
                (byte)(coins > 0 ? PickupResult.Success : PickupResult.Unavailable),
                coins
            );

            return;
        }

        int pickedAmount =
            item.TryPickupServer(
                inventory,
                radius
            );

        PickupResult result;

        if (pickedAmount <= 0)
        {
            result =
                PickupResult.InventoryFull;
        }
        else if (pickedAmount < originalAmount)
        {
            result =
                PickupResult.Partial;
        }
        else
        {
            result =
                PickupResult.Success;
        }

        PickupResultRpc(
            (byte)result,
            pickedAmount
        );
    }

    // ==================================================
    // PHẢN HỒI CHO OWNER
    // ==================================================

    [Rpc(SendTo.Owner)]
    private void PickupResultRpc(
        byte resultCode,
        int pickedAmount)
    {
        if (!IsClient ||
            !IsOwner ||
            !IsSpawned)
        {
            return;
        }

        PublishResult(
            (PickupResult)resultCode,
            pickedAmount
        );
    }

    private void PublishResult(
        PickupResult result,
        int pickedAmount)
    {
        PickupCompleted?.Invoke(
            result,
            pickedAmount
        );

        if (result == PickupResult.Success || result == PickupResult.Partial)
            ZimboSfx.PlayUi(ZimboSfx.Kind.Pickup);
        else if (result == PickupResult.InventoryFull)
            ZimboSfx.PlayUi(ZimboSfx.Kind.Error);

        if (!logPickup)
            return;

        switch (result)
        {
            case PickupResult.Success:

                Debug.Log(
                    "[Zimbo Pickup] Nhặt thành công x" +
                    pickedAmount,
                    this
                );

                break;

            case PickupResult.Partial:

                Debug.Log(
                    "[Zimbo Pickup] Nhặt một phần x" +
                    pickedAmount +
                    ". Phần dư vẫn nằm trên đất.",
                    this
                );

                break;

            case PickupResult.InventoryFull:

                Debug.Log(
                    "[Zimbo Pickup] Inventory Full",
                    this
                );

                break;

            case PickupResult.OutOfRange:

                Debug.Log(
                    "[Zimbo Pickup] Item ngoài phạm vi.",
                    this
                );

                break;

            case PickupResult.Unavailable:

                Debug.Log(
                    "[Zimbo Pickup] Item không còn khả dụng.",
                    this
                );

                break;

            case PickupResult.NoItem:

                Debug.Log(
                    "[Zimbo Pickup] Không có vật phẩm gần.",
                    this
                );

                break;
        }
    }

    private void OnDrawGizmosSelected()
    {
        if (!showPickupRadius)
            return;

        Gizmos.color =
            new Color(1f, 0.85f, 0.2f, 1f);

        float radius =
            Application.isPlaying
                ? PickupRadius
                : pickupRadius;

        const int segments = 64;

        Vector3 center =
            transform.position +
            Vector3.up * 0.03f;

        Vector3 previous =
            center +
            Vector3.right * radius;

        for (int i = 1;
             i <= segments;
             i++)
        {
            float angle =
                i * Mathf.PI * 2f / segments;

            Vector3 current =
                center +
                new Vector3(
                    Mathf.Cos(angle) * radius,
                    0f,
                    Mathf.Sin(angle) * radius
                );

            Gizmos.DrawLine(
                previous,
                current
            );

            previous = current;
        }
    }

    private void Reset()
    {
        ResolveReferences();
    }

    private void OnValidate()
    {
        pickupRadius =
            Mathf.Max(0.1f, pickupRadius);

        pickupCooldown =
            Mathf.Max(0.01f, pickupCooldown);
    }
}
