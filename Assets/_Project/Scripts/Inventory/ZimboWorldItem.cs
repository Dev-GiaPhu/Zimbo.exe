using System.Collections.Generic;
using System.Text;
using Unity.Netcode;
using UnityEngine;

/// <summary>
/// Quản lý vật phẩm rơi trên World.
/// Server quản lý dữ liệu, Client hiển thị Icon.
/// </summary>
[DisallowMultipleComponent]
[RequireComponent(typeof(NetworkObject))]
public sealed class ZimboWorldItem : NetworkBehaviour
{
    [Header("1. Dữ liệu vật phẩm")]

    [Tooltip("Item Database dùng chung với Inventory.")]
    [SerializeField]
    private ZimboItemDatabase database;

    [Tooltip("Vật phẩm ban đầu khi đặt trực tiếp trong Scene.")]
    [SerializeField]
    private ZimboItemDefinition initialItem;

    [Tooltip("Số lượng ban đầu của vật phẩm.")]
    [SerializeField]
    [Min(1)]
    private int initialAmount = 1;

    [Header("2. Hiển thị")]

    [Tooltip("SpriteRenderer dùng để hiển thị Icon.")]
    [SerializeField]
    private SpriteRenderer itemRenderer;

    [Tooltip("Chiều cao Icon so với mặt đất.")]
    [SerializeField]
    private float visualHeight = 0.25f;

    [Tooltip("Kích thước lớn nhất của Icon trong World.")]
    [SerializeField]
    [Min(0.01f)]
    private float visualSize = 0.5f;

    [Tooltip("Xoay Icon hướng về Camera của Client.")]
    [SerializeField]
    private bool faceCamera = true;

    [Header("3. Animation")]

    [Tooltip("Bật hiệu ứng Icon nhấp nhô nhẹ.")]
    [SerializeField]
    private bool enableFloating = true;

    [Tooltip("Biên độ nhấp nhô.")]
    [SerializeField]
    [Min(0f)]
    private float floatingHeight = 0.06f;

    [Tooltip("Tốc độ nhấp nhô.")]
    [SerializeField]
    [Min(0f)]
    private float floatingSpeed = 2f;

    [Header("4. Debug")]

    [Tooltip("Ghi thông tin khởi tạo và nhặt vật phẩm.")]
    [SerializeField]
    private bool logWorldItem = true;

    private readonly NetworkVariable<ZimboItemStack> itemState =
        new NetworkVariable<ZimboItemStack>(
            default,
            NetworkVariableReadPermission.Everyone,
            NetworkVariableWritePermission.Server
        );

    private static readonly HashSet<ZimboWorldItem> activeItems =
        new HashSet<ZimboWorldItem>();

    public static IReadOnlyCollection<ZimboWorldItem> ActiveItems =>
        activeItems;

    public ZimboItemStack Stack => itemState.Value;

    public string ItemId => Stack.ItemId.ToString();

    public int Amount => Stack.Amount;

    public bool IsAvailable =>
        IsSpawned &&
        isActiveAndEnabled &&
        !Stack.IsEmpty &&
        !pickupInProgress;

    private bool initializedBeforeSpawn;
    private bool pickupInProgress;

    private ZimboItemStack pendingInitialStack;

    private Camera localCamera;
    private Vector3 visualBasePosition;
    private float floatingPhase;

    [RuntimeInitializeOnLoadMethod(
        RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetRegistry()
    {
        activeItems.Clear();
    }

    private void Awake()
    {
        ResolveVisualReferences();

        floatingPhase =
            Random.Range(0f, Mathf.PI * 2f);

        if (itemRenderer)
        {
            if (itemRenderer.transform != transform)
            {
                visualBasePosition =
                    itemRenderer.transform.localPosition;

                visualBasePosition.y = visualHeight;
            }

            itemRenderer.enabled = false;
        }
    }

    private void ResolveVisualReferences()
    {
        if (!itemRenderer)
        {
            itemRenderer =
                GetComponentInChildren<SpriteRenderer>(true);
        }
    }

    public override void OnNetworkSpawn()
    {
        pickupInProgress = false;

        ResolveVisualReferences();

        itemState.OnValueChanged += OnItemStateChanged;

        if (IsServer)
        {
            LogInitializationState();

            if (!InitializeItemStateServer())
            {
                Debug.LogError(
                    "[Zimbo World Item] Khởi tạo thất bại." +
                    " | Object=" + gameObject.name +
                    " | Scene=" + gameObject.scene.name,
                    this
                );

                return;
            }
        }

        activeItems.Add(this);

        RefreshVisual();

        if (logWorldItem && IsServer)
        {
            Debug.Log(
                "[Zimbo World Item] Spawn thành công" +
                " | Object=" + gameObject.name +
                " | ID=" + ItemId +
                " | Amount=" + Amount,
                this
            );
        }
    }

    /// <summary>
    /// Ghi đầy đủ trạng thái Inspector phía Server.
    /// </summary>
    private void LogInitializationState()
    {
        if (!logWorldItem)
            return;

        Debug.Log(
            "[Zimbo World Item] Initialization" +
            "\nObject: " + gameObject.name +
            "\nScene: " + gameObject.scene.name +
            "\nPosition: " + transform.position +
            "\nDatabase: " +
            (database ? database.name : "NULL") +
            "\nDatabase IsValid: " +
            (database && database.IsValid) +
            "\nInitial Item: " +
            (initialItem ? initialItem.name : "NULL") +
            "\nInitial Item ID: " +
            (initialItem ? initialItem.ItemId : "NULL") +
            "\nInitial Amount: " + initialAmount +
            "\nInitialized Before Spawn: " +
            initializedBeforeSpawn,
            this
        );
    }

    /// <summary>
    /// Khởi tạo NetworkVariable sau khi NetworkObject Spawn.
    /// Hỗ trợ cả Item đặt trong Scene và Item sinh bằng code.
    /// </summary>
    private bool InitializeItemStateServer()
    {
        if (!IsServer || !IsSpawned)
            return false;

        if (!ValidateDatabase())
            return false;

        // Trường hợp vật phẩm được sinh bằng code.
        if (initializedBeforeSpawn)
        {
            string pendingId =
                pendingInitialStack.ItemId.ToString();

            int pendingAmount =
                pendingInitialStack.Amount;

            if (!TryValidateItem(
                pendingId,
                pendingAmount))
            {
                return false;
            }

            itemState.Value = pendingInitialStack;

            pendingInitialStack = default;
            initializedBeforeSpawn = false;

            return true;
        }

        // Không khởi tạo lại dữ liệu đã tồn tại.
        if (!itemState.Value.IsEmpty)
        {
            return TryValidateItem(
                itemState.Value.ItemId.ToString(),
                itemState.Value.Amount
            );
        }

        // Trường hợp vật phẩm đặt trực tiếp trong Scene.
        if (!initialItem)
        {
            Debug.LogError(
                "[Zimbo World Item] Initial Item chưa được gán." +
                " | Object=" + gameObject.name +
                " | Scene=" + gameObject.scene.name,
                this
            );

            return false;
        }

        if (!initialItem.ValidateDefinition(
            out string definitionError))
        {
            Debug.LogError(
                "[Zimbo World Item] Item Definition không hợp lệ." +
                " | Definition=" + initialItem.name +
                " | Error=" + definitionError,
                this
            );

            return false;
        }

        if (!TryValidateItem(
            initialItem.ItemId,
            initialAmount))
        {
            return false;
        }

        itemState.Value =
            new ZimboItemStack(
                initialItem.ItemId,
                initialAmount
            );

        return true;
    }

    /// <summary>
    /// Chủ động xây dựng lại Lookup của Database.
    /// Không phụ thuộc thứ tự khởi tạo các hệ thống.
    /// </summary>
    private bool ValidateDatabase()
    {
        if (!database)
        {
            Debug.LogError(
                "[Zimbo World Item] Database chưa được gán." +
                " | Object=" + gameObject.name,
                this
            );

            return false;
        }

        if (!database.ValidateDatabase(true))
        {
            Debug.LogError(
                "[Zimbo World Item] Database không hợp lệ." +
                " | Database=" + database.name +
                " | Object=" + gameObject.name,
                this
            );

            return false;
        }

        return true;
    }

    private bool TryValidateItem(
        string itemId,
        int amount)
    {
        if (!database)
        {
            Debug.LogError(
                "[Zimbo World Item] Database NULL.",
                this
            );

            return false;
        }

        if (!database.IsValid &&
            !ValidateDatabase())
        {
            return false;
        }

        if (string.IsNullOrWhiteSpace(itemId))
        {
            Debug.LogError(
                "[Zimbo World Item] Item ID đang trống." +
                " | Object=" + gameObject.name,
                this
            );

            return false;
        }

        if (Encoding.UTF8.GetByteCount(itemId) > 60)
        {
            Debug.LogError(
                "[Zimbo World Item] Item ID quá dài." +
                " | ID=" + itemId,
                this
            );

            return false;
        }

        if (amount <= 0)
        {
            Debug.LogError(
                "[Zimbo World Item] Số lượng không hợp lệ." +
                " | Amount=" + amount,
                this
            );

            return false;
        }

        if (!database.TryGetItem(
            itemId,
            out ZimboItemDefinition definition) ||
            !definition)
        {
            Debug.LogError(
                "[Zimbo World Item] Item không tồn tại trong Database." +
                " | ID=" + itemId +
                " | Database=" + database.name,
                this
            );

            return false;
        }

        if (!definition.Icon)
        {
            Debug.LogError(
                "[Zimbo World Item] Item chưa có Sprite Icon." +
                " | ID=" + itemId +
                " | Definition=" + definition.name,
                this
            );

            return false;
        }

        return true;
    }

    public override void OnNetworkDespawn()
    {
        itemState.OnValueChanged -= OnItemStateChanged;

        activeItems.Remove(this);

        pickupInProgress = false;
        initializedBeforeSpawn = false;
        pendingInitialStack = default;

        if (itemRenderer)
            itemRenderer.enabled = false;
    }

    public override void OnDestroy()
    {
        activeItems.Remove(this);

        base.OnDestroy();
    }

    /// <summary>
    /// Chuẩn bị dữ liệu trước khi Spawn.
    /// Chưa ghi NetworkVariable tại thời điểm này.
    /// </summary>
    public bool InitializeBeforeSpawnServer(
        string itemId,
        int amount)
    {
        NetworkManager manager =
            NetworkManager.Singleton;

        if (!manager ||
            !manager.IsListening ||
            !manager.IsServer ||
            IsSpawned)
        {
            return false;
        }

        if (!ValidateDatabase() ||
            !TryValidateItem(itemId, amount))
        {
            return false;
        }

        pendingInitialStack =
            new ZimboItemStack(
                itemId,
                amount
            );

        initializedBeforeSpawn = true;

        return true;
    }

    public bool TryGetDefinition(
        out ZimboItemDefinition definition)
    {
        definition = null;

        return database &&
               !Stack.IsEmpty &&
               database.TryGetItem(
                   ItemId,
                   out definition
               );
    }

    private void OnItemStateChanged(
        ZimboItemStack previous,
        ZimboItemStack current)
    {
        RefreshVisual();
    }

    private void RefreshVisual()
    {
        if (!IsClient)
            return;

        ResolveVisualReferences();

        if (!itemRenderer)
        {
            Debug.LogError(
                "[Zimbo World Item] Không tìm thấy SpriteRenderer." +
                " | Object=" + gameObject.name,
                this
            );

            return;
        }

        if (Stack.IsEmpty)
        {
            itemRenderer.sprite = null;
            itemRenderer.enabled = false;

            return;
        }

        if (!TryGetDefinition(
            out ZimboItemDefinition definition) ||
            !definition.Icon)
        {
            itemRenderer.sprite = null;
            itemRenderer.enabled = false;

            Debug.LogError(
                "[Zimbo World Item] Không thể hiển thị Icon." +
                " | ID=" + ItemId +
                " | Database=" +
                (database ? database.name : "NULL"),
                this
            );

            return;
        }

        itemRenderer.sprite = definition.Icon;
        itemRenderer.enabled = true;

        ResizeVisual();

        if (itemRenderer.transform != transform)
        {
            itemRenderer.transform.localPosition =
                visualBasePosition;
        }
    }

    private void ResizeVisual()
    {
        if (!itemRenderer ||
            !itemRenderer.sprite ||
            itemRenderer.transform == transform)
        {
            return;
        }

        Vector3 size =
            itemRenderer.sprite.bounds.size;

        float largestSide =
            Mathf.Max(size.x, size.y);

        if (largestSide <= 0f)
            return;

        float scale =
            visualSize / largestSide;

        itemRenderer.transform.localScale =
            Vector3.one * scale;
    }

    private void LateUpdate()
    {
        if (!IsSpawned ||
            !IsClient ||
            Stack.IsEmpty ||
            !itemRenderer ||
            !itemRenderer.enabled ||
            itemRenderer.transform == transform)
        {
            return;
        }

        Transform visual =
            itemRenderer.transform;

        Vector3 position =
            visualBasePosition;

        if (enableFloating)
        {
            position.y +=
                Mathf.Sin(
                    Time.time * floatingSpeed +
                    floatingPhase
                ) * floatingHeight;
        }

        visual.localPosition = position;

        if (faceCamera)
        {
            if (!localCamera ||
                !localCamera.isActiveAndEnabled)
            {
                localCamera = Camera.main;
            }

            if (localCamera)
            {
                visual.rotation =
                    localCamera.transform.rotation;
            }
        }
    }

    /// <summary>
    /// Nhặt vật phẩm trên Server.
    /// Phần không chứa được vẫn nằm trên World.
    /// </summary>
    public int TryPickupServer(
        ZimboOnlineInventory inventory,
        float pickupRadius)
    {
        if (!IsServer ||
            !IsAvailable ||
            !inventory ||
            !inventory.IsSpawned ||
            !inventory.IsPersistenceReady ||
            float.IsNaN(pickupRadius) ||
            float.IsInfinity(pickupRadius) ||
            pickupRadius <= 0f)
        {
            return 0;
        }

        if (GetSqrDistanceXZ(
            inventory.transform.position) >
            pickupRadius * pickupRadius)
        {
            return 0;
        }

        ZimboItemStack current =
            itemState.Value;

        pickupInProgress = true;

        try
        {
            int picked =
                inventory.TryAddItemServer(
                    current.ItemId.ToString(),
                    current.Amount
                );

            if (picked <= 0)
                return 0;

            int remaining =
                current.Amount - picked;

            if (logWorldItem)
            {
                Debug.Log(
                    "[Zimbo World Item] Pickup" +
                    " | Player=" +
                    inventory.OwnerClientId +
                    " | ID=" + current.ItemId +
                    " | Picked=" + picked +
                    " | Remaining=" + remaining,
                    inventory
                );
            }

            if (remaining > 0)
            {
                current.Amount = remaining;

                itemState.Value = current;
            }
            else
            {
                itemState.Value = default;

                activeItems.Remove(this);

                NetworkObject.Despawn(true);
            }

            return picked;
        }
        finally
        {
            pickupInProgress = false;
        }
    }

    public float GetSqrDistanceXZ(
        Vector3 playerPosition)
    {
        Vector3 delta =
            transform.position - playerPosition;

        delta.y = 0f;

        return delta.sqrMagnitude;
    }

    /// <summary>
    /// Danh sách vật phẩm từ gần đến xa.
    /// </summary>
    public static void GetNearbyItems(
        Vector3 position,
        float radius,
        List<ZimboWorldItem> results)
    {
        if (results == null)
            return;

        results.Clear();

        if (radius <= 0f ||
            float.IsNaN(radius) ||
            float.IsInfinity(radius))
        {
            return;
        }

        float sqrRadius = radius * radius;

        foreach (ZimboWorldItem item in activeItems)
        {
            if (!item ||
                !item.IsAvailable ||
                item.GetSqrDistanceXZ(position) >
                    sqrRadius)
            {
                continue;
            }

            results.Add(item);
        }

        results.Sort((a, b) =>
        {
            int comparison =
                a.GetSqrDistanceXZ(position)
                .CompareTo(
                    b.GetSqrDistanceXZ(position)
                );

            if (comparison != 0)
                return comparison;

            return a.NetworkObjectId.CompareTo(
                b.NetworkObjectId
            );
        });
    }

    /// <summary>
    /// Sinh vật phẩm từ các hệ thống gameplay.
    /// </summary>
    public static ZimboWorldItem SpawnServer(
        ZimboWorldItem prefab,
        string itemId,
        int amount,
        Vector3 position)
    {
        NetworkManager manager =
            NetworkManager.Singleton;

        if (!prefab ||
            !manager ||
            !manager.IsListening ||
            !manager.IsServer)
        {
            return null;
        }

        ZimboWorldItem instance =
            Instantiate(
                prefab,
                position,
                Quaternion.identity
            );

        if (!instance.InitializeBeforeSpawnServer(
            itemId,
            amount))
        {
            Destroy(instance.gameObject);

            return null;
        }

        instance.NetworkObject.Spawn(true);

        if (instance.Stack.IsEmpty)
        {
            instance.NetworkObject.Despawn(true);

            return null;
        }

        return instance;
    }

    private void OnValidate()
    {
        initialAmount =
            Mathf.Max(1, initialAmount);

        visualSize =
            Mathf.Max(0.01f, visualSize);

        floatingHeight =
            Mathf.Max(0f, floatingHeight);

        floatingSpeed =
            Mathf.Max(0f, floatingSpeed);
    }
}