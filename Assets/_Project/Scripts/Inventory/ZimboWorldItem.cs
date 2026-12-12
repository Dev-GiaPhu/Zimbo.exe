using System.Collections.Generic;
using System.Text;
using Unity.Netcode;
using Unity.Netcode.Components;
using UnityEngine;

/// <summary>
/// Quản lý vật phẩm trên World.
///
/// Server quản lý số lượng, chuyển động, va chạm,
/// nhặt vật phẩm và dữ liệu lưu trữ.
///
/// Client nhận dữ liệu qua NetworkVariable
/// và vị trí qua NetworkTransform.
///
/// World Item Store giữ dữ liệu khi vật phẩm
/// bị giải phóng do Chunk unload hoặc Server dừng.
/// </summary>
[DisallowMultipleComponent]
[RequireComponent(typeof(NetworkObject))]
public sealed class ZimboWorldItem : NetworkBehaviour
{
    [Header("1. Dữ liệu vật phẩm")]

    [Tooltip(
        "Item Database dùng chung với Inventory."
    )]
    [SerializeField]
    private ZimboItemDatabase database;

    [Tooltip(
        "Vật phẩm ban đầu khi đặt trực tiếp trong Scene."
    )]
    [SerializeField]
    private ZimboItemDefinition initialItem;

    [Tooltip(
        "Số lượng ban đầu của vật phẩm đặt trong Scene.\n" +
        "Chỉ dùng khi World chưa có bản ghi tương ứng.\n" +
        "Nếu đã có Save, ưu tiên số lượng trong Save."
    )]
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

    [Tooltip(
        "Ghi thông tin khởi tạo, nhặt vật phẩm, " +
        "bắt đầu và kết thúc hiệu ứng văng đồ."
    )]
    [SerializeField]
    private bool logWorldItem = true;

    [Tooltip(
        "Hiển thị Icon của World Item trên Dedicated Server " +
        "khi kiểm thử trong Unity Editor.\n" +
        "Chỉ thay đổi phần hiển thị, không thay đổi quyền " +
        "Server, số lượng, Save hoặc khả năng nhặt.\n" +
        "Không áp dụng cho Dedicated Server Build."
    )]
    [SerializeField]
    private bool previewServerItemsInEditor = true;

    [Header("5. Hiệu ứng văng khi thả đồ")]

    [Tooltip(
        "Chiều cao bắt đầu văng so với vị trí gốc " +
        "của Player, tính bằng mét Unity.\n" +
        "Player hiện tại có CharacterController cao 1m. " +
        "Giá trị 0.5 giúp vật phẩm văng từ giữa thân.\n" +
        "Tăng để vật phẩm xuất hiện cao hơn khi thả. " +
        "Nếu vị trí này nằm trong vật cản, Server " +
        "sẽ từ chối thả để không làm mất vật phẩm."
    )]
    [SerializeField]
    private float dropLaunchHeight = 0.5f;

    [Tooltip(
        "Khoảng tốc độ văng ngang ngẫu nhiên, đơn vị m/s.\n" +
        "X: tốc độ nhỏ nhất.\n" +
        "Y: tốc độ lớn nhất.\n" +
        "Hướng văng được chọn ngẫu nhiên trong 360 độ " +
        "trên mặt phẳng XZ.\n" +
        "Tăng tốc độ để vật phẩm văng xa hơn.\n" +
        "X và Y phải không âm, Y không nhỏ hơn X."
    )]
    [SerializeField]
    private Vector2 dropHorizontalSpeed =
        new Vector2(1.2f, 2.6f);

    [Tooltip(
        "Khoảng tốc độ ban đầu theo chiều lên, " +
        "đơn vị m/s.\n" +
        "X: tốc độ nhỏ nhất.\n" +
        "Y: tốc độ lớn nhất.\n" +
        "Tăng để vật phẩm văng cao hơn và bay lâu hơn.\n" +
        "Đặt cả hai bằng 0 nếu chỉ muốn văng ngang.\n" +
        "Trọng lực của Project Settings vẫn tác động " +
        "trong toàn bộ quá trình rơi."
    )]
    [SerializeField]
    private Vector2 dropVerticalSpeed =
        new Vector2(2.5f, 3.5f);

    [Header("6. Va chạm khi rơi")]

    [Tooltip(
        "Các Layer được tính là môi trường có va chạm.\n" +
        "Mặc định gồm Default, NavGround và NavObstacle.\n" +
        "Default: cây, thùng và một số vật cản.\n" +
        "NavGround: mặt đất.\n" +
        "NavObstacle: Container và vật cản khác.\n" +
        "Trigger, Player và Zimbo được bỏ qua để " +
        "không làm vật phẩm mắc kẹt trong nhân vật.\n" +
        "Bổ sung Layer nếu có thêm Layer riêng " +
        "cho tường hoặc công trình."
    )]
    [SerializeField]
    private LayerMask dropCollisionLayers =
        (1 << 0) | (1 << 6) | (1 << 7);

    [Tooltip(
        "Bán kính hình cầu kiểm tra va chạm, " +
        "tính bằng mét Unity.\n" +
        "Đây là vùng va chạm ảo, không tạo Collider " +
        "thật để cản đường Player hoặc chặn đạn.\n" +
        "Tăng để vật phẩm giữ khoảng cách lớn hơn " +
        "với tường và vật cản.\n" +
        "Nên chọn phù hợp với Visual Size."
    )]
    [SerializeField]
    private float dropCollisionRadius = 0.2f;

    [Tooltip(
        "Tỷ lệ vận tốc bật lại sau va chạm.\n" +
        "0: không nảy theo phương pháp tuyến.\n" +
        "0.35: giữ 35% tốc độ bật theo phương đó.\n" +
        "1: bật lại toàn bộ tốc độ theo phương đó.\n" +
        "Giá trị hợp lệ từ 0 đến 1.\n" +
        "Tăng để vật phẩm nảy mạnh hơn."
    )]
    [SerializeField]
    private float dropBounciness = 0.35f;

    [Tooltip(
        "Tỷ lệ giảm vận tốc dọc bề mặt " +
        "sau mỗi lần va chạm.\n" +
        "0: không giảm tốc độ dọc bề mặt.\n" +
        "1: loại bỏ toàn bộ tốc độ dọc bề mặt.\n" +
        "Giá trị hợp lệ từ 0 đến 1.\n" +
        "Tăng để vật phẩm ngừng trượt sớm hơn."
    )]
    [SerializeField]
    private float dropSurfaceFriction = 0.45f;

    [Tooltip(
        "Ngưỡng tốc độ kết thúc chuyển động, " +
        "đơn vị m/s.\n" +
        "Khi tốc độ bật lên và tốc độ trượt đều " +
        "không vượt ngưỡng, vật phẩm sẽ dừng.\n" +
        "Tăng để vật phẩm ổn định nhanh hơn."
    )]
    [SerializeField]
    private float dropStopSpeed = 0.25f;

    [Header("7. Bảo vệ vị trí vật phẩm")]

    [Tooltip(
        "Khoảng cách tối đa tìm mặt đất bên dưới " +
        "vật phẩm, tính bằng mét Unity.\n" +
        "Dùng để kiểm tra vị trí thả ban đầu và " +
        "khôi phục khi vật phẩm rơi khỏi vùng có nền.\n" +
        "Tăng nếu World có chênh lệch độ cao lớn.\n" +
        "Không tìm thấy nền hợp lệ lúc bắt đầu thả " +
        "thì vật phẩm vẫn được giữ trong Inventory."
    )]
    [SerializeField]
    private float dropGroundSearchDistance = 2.5f;

    [Tooltip(
        "Thời gian tối đa xử lý chuyển động của " +
        "một lần thả, tính bằng giây.\n" +
        "Dùng để bảo vệ khi vật phẩm mắc kẹt, " +
        "nảy liên tục hoặc rơi vào vùng không có nền.\n" +
        "Khi hết thời gian, Server tìm vị trí an toàn " +
        "để kết thúc chuyển động.\n" +
        "Không phải thời gian tồn tại của vật phẩm."
    )]
    [SerializeField]
    private float dropMaxFlightTime = 5f;

    [Header("8. Lưu trữ World")]

    [Tooltip(
        "ID lưu trữ cố định của vật phẩm đặt trong Scene.\n" +
        "Ví dụ: test_item_001, test_item_002.\n" +
        "Mỗi vật phẩm Scene phải có ID khác nhau.\n" +
        "Không thay đổi ID sau khi World đã có Save, " +
        "vì Server sử dụng ID để biết vật phẩm này " +
        "đã được nhặt hết hoặc còn bao nhiêu.\n" +
        "Để trống trên Prefab gốc ZimboWorldItem.\n" +
        "Vật phẩm sinh bằng code sử dụng GUID riêng, " +
        "không sử dụng giá trị của trường này."
    )]
    [SerializeField]
    private string persistentSceneId;

    [Header("9. Tự hút và gộp vật phẩm")]

    [Tooltip(
        "Cho phép World Item tự hút và gộp khi cùng Item ID.\n" +
        "Chỉ hoạt động trên Server sau khi vật phẩm đã dừng rơi.\n" +
        "Không gộp Box với Crate hoặc các loại đạn khác nhau.\n" +
        "Sức chứa lấy từ MaxStack của Item Definition."
    )]
    [SerializeField]
    private bool enableAutoMerge = true;

    [Tooltip(
        "Bán kính tìm vật phẩm cùng loại trên mặt phẳng XZ, " +
        "đơn vị mét Unity.\n" +
        "Ví dụ 2 nghĩa là bắt đầu hút khi cách nhau tối đa 2m.\n" +
        "Tăng bán kính làm tăng số đối tượng phải kiểm tra."
    )]
    [SerializeField]
    private float mergeRadius = 2f;

    [Tooltip(
        "Khoảng cách thực hiện gộp, đơn vị mét Unity.\n" +
        "Phải lớn hơn 0 và không vượt Merge Radius.\n" +
        "Nếu còn dư, vật phẩm đứng gần Stack đã đầy."
    )]
    [SerializeField]
    private float mergeDistance = 0.35f;

    [Tooltip(
        "Hệ số hút, đơn vị m²/s.\n" +
        "Tốc độ hút = hệ số / khoảng cách XZ.\n" +
        "Ví dụ hệ số 1: cách 2m đi 0.5m/s; " +
        "cách 0.5m đi 2m/s.\n" +
        "Tăng hệ số để vật phẩm tiến nhanh hơn."
    )]
    [SerializeField]
    private float mergeAttractionStrength = 1f;

    [Tooltip(
        "Tốc độ hút tối đa, đơn vị m/s.\n" +
        "Giới hạn kỹ thuật khi khoảng cách rất nhỏ, " +
        "tránh chuyển động quá nhanh giữa các bước vật lý."
    )]
    [SerializeField]
    private float mergeMaxSpeed = 4f;

    [Tooltip(
        "Thời gian giữa các lần tìm mục tiêu, tính bằng giây.\n" +
        "Ví dụ 0.2: quét tối đa 5 lần/giây mỗi Item.\n" +
        "Tăng để giảm chi phí tìm kiếm khi World có nhiều Item.\n" +
        "Không ảnh hưởng tốc độ di chuyển sau khi đã ghép cặp."
    )]
    [SerializeField]
    private float mergeScanInterval = 0.2f;

    [Tooltip(
        "Thời gian chờ sau khi Spawn, kết thúc văng, " +
        "nhặt một phần hoặc kết thúc một lần gộp, tính bằng giây.\n" +
        "0 cho phép bắt đầu lại ngay ở bước vật lý tiếp theo.\n" +
        "Tăng để giảm việc liên tục đổi cặp khi nhiều Item ở gần."
    )]
    [SerializeField]
    private float mergeCooldown = 0.3f;

    [Tooltip(
        "Chênh lệch độ cao tối đa giữa hai vị trí có nền, " +
        "đơn vị mét Unity.\n" +
        "Ngăn gộp qua tầng hoặc bậc cao hơn ngưỡng này.\n" +
        "Dùng chung Drop Collision Layers và Drop Collision Radius " +
        "để kiểm tra nền và vật cản, không tạo Collider mới."
    )]
    [SerializeField]
    private float mergeHeightTolerance = 0.35f;

    [Tooltip(
        "Ghi log khi gộp thành công, bao gồm số lượng trước, " +
        "số chuyển đi và số lượng còn lại.\n" +
        "Tắt khi không cần kiểm thử để giảm log trên Server."
    )]
    [SerializeField]
    private bool logAutoMerge = false;

    // Khoảng cách kỹ thuật chống sai số khi tiếp xúc.
    private const float ContactSkin = 0.005f;

    // Bảo vệ vòng lặp va chạm tại góc tường.
    private const int MaxContactsPerStep = 6;

    // Chỉ coi mặt đủ hướng lên là mặt hỗ trợ vật phẩm.
    private const float GroundNormalY = 0.5f;

    private readonly NetworkVariable<ZimboItemStack> itemState =
        new NetworkVariable<ZimboItemStack>(
            default,
            NetworkVariableReadPermission.Everyone,
            NetworkVariableWritePermission.Server
        );

    private readonly NetworkVariable<bool> flyingState =
        new NetworkVariable<bool>(
            false,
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

    public bool IsFlying => flyingState.Value;

    public bool IsAvailable =>
        IsSpawned &&
        isActiveAndEnabled &&
        !Stack.IsEmpty &&
        !pickupInProgress &&
        (
            !IsServer ||
            (
                persistenceStore &&
                persistenceStore.IsAttached(
                    persistentId,
                    this
                )
            )
        );

    private bool initializedBeforeSpawn;
    private bool pickupInProgress;

    private ZimboItemStack pendingInitialStack;

    private string pendingRestoredId;

    private ZimboOnlineWorldItemStore persistenceStore;

    // ID riêng chỉ dùng trên Server và trong Save.
    // Không phụ thuộc NetworkObjectId của phiên mạng.
    private string persistentId;

    private bool persistentSceneItem;

    private Vector3 sceneOriginalPosition;

    private Camera localCamera;
    private Vector3 visualBasePosition;
    private float floatingPhase;

    private NetworkTransform networkTransform;

    private Vector3 flightVelocity;
    private float flightElapsedTime;

    // Vị trí có nền hỗ trợ gần nhất.
    // Dùng khi Save trong lúc vật phẩm đang bay.
    private Vector3 lastSupportedPosition;

    // Mỗi Item chỉ tham gia một cặp để tránh chuyển động vòng.
    private ZimboWorldItem mergeTarget;
    private ZimboWorldItem mergeIncoming;
    private float mergeReadyTime;
    private float nextMergeScanTime;

    [RuntimeInitializeOnLoadMethod(
        RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetRegistry()
    {
        activeItems.Clear();
    }

    private void Awake()
    {
        sceneOriginalPosition =
            transform.position;

        ResolveVisualReferences();

        networkTransform =
            GetComponent<NetworkTransform>();

        floatingPhase =
            Random.Range(
                0f,
                Mathf.PI * 2f
            );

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
                GetComponentInChildren<SpriteRenderer>(
                    true
                );
        }
    }

    public override void OnNetworkSpawn()
    {
        pickupInProgress = false;

        flightVelocity = Vector3.zero;
        flightElapsedTime = 0f;

        ReleaseAutoMergePair();

        ResolveVisualReferences();

        if (!networkTransform)
        {
            networkTransform =
                GetComponent<NetworkTransform>();
        }

        itemState.OnValueChanged +=
            OnItemStateChanged;

        if (IsServer)
        {
            flyingState.Value = false;

            LogInitializationState();

            if (!InitializeItemStateServer())
            {
                // Không cho nhặt một vật phẩm
                // chưa có dữ liệu lưu trữ hợp lệ.
                itemState.Value = default;

                Debug.LogError(
                    "[Zimbo World Item] Khởi tạo thất bại." +
                    " | Object=" + gameObject.name +
                    " | Scene=" + gameObject.scene.name,
                    this
                );

                return;
            }
        }

        // Scene Item đã nhặt hết vẫn có thể
        // tồn tại dưới dạng NetworkObject rỗng.
        // IsAvailable sẽ loại nó khỏi Nearby.
        activeItems.Add(this);

        RefreshVisual();

        if (logWorldItem && IsServer)
        {
            Debug.Log(
                "[Zimbo World Item] Spawn thành công" +
                " | Object=" + gameObject.name +
                " | Persistent ID=" + persistentId +
                " | Item=" + ItemId +
                " | Amount=" + Amount,
                this
            );
        }
    }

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
            "\nPersistent Scene ID: " + persistentSceneId +
            "\nInitialized Before Spawn: " +
            initializedBeforeSpawn,
            this
        );
    }

    // ==================================================
    // KHỞI TẠO VÀ KHÔI PHỤC DỮ LIỆU
    // ==================================================

    /// <summary>
    /// Khôi phục dữ liệu từ World Item Store trước
    /// khi cho phép vật phẩm xuất hiện trong Nearby.
    ///
    /// Scene Item chỉ sử dụng Initial Item khi
    /// World chưa từng lưu ID của vật phẩm này.
    /// </summary>
    private bool InitializeItemStateServer()
    {
        if (!IsServer || !IsSpawned)
            return false;

        if (!ValidateDatabase())
            return false;

        bool fromRuntime =
            initializedBeforeSpawn;

        ZimboItemStack initialStack;

        if (fromRuntime)
        {
            initialStack =
                pendingInitialStack;

            if (!TryValidateItem(
                initialStack.ItemId.ToString(),
                initialStack.Amount))
            {
                return false;
            }
        }
        else
        {
            if (!initialItem)
            {
                Debug.LogError(
                    "[Zimbo World Item] Initial Item " +
                    "chưa được gán." +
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
                    "[Zimbo World Item] Item Definition " +
                    "không hợp lệ." +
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

            initialStack =
                new ZimboItemStack(
                    initialItem.ItemId,
                    initialAmount
                );
        }

        ZimboOnlineWorldItemStore store =
            ZimboOnlineWorldItemStore.Instance;

        if (!store)
        {
            Debug.LogError(
                "[Zimbo World Item] Thiếu " +
                "ZimboOnlineWorldItemStore trong Scene.",
                this
            );

            return false;
        }

        if (!store.TryAttachServer(
            this,
            !fromRuntime,
            persistentSceneId,
            pendingRestoredId,
            initialStack,
            out string savedId,
            out ZimboItemStack restoredStack,
            out Vector3 restoredPosition))
        {
            return false;
        }

        persistenceStore = store;
        persistentId = savedId;

        persistentSceneItem =
            !fromRuntime;

        // Áp dụng vị trí được lưu trước khi
        // NetworkTransform đồng bộ trạng thái.
        transform.position =
            restoredPosition;

        lastSupportedPosition =
            restoredPosition;

        itemState.Value =
            restoredStack;

        pendingInitialStack = default;
        pendingRestoredId = null;
        initializedBeforeSpawn = false;

        return true;
    }

    /// <summary>
    /// Kiểm tra dữ liệu Item được đọc từ Save.
    /// Không tự sửa hoặc cấp vật phẩm khác nếu
    /// Item Definition bị thiếu.
    /// </summary>
    public bool CanRestoreSavedItemServer(
        string itemId,
        int amount)
    {
        return IsServer &&
               IsSpawned &&
               TryValidateItem(
                   itemId,
                   amount
               );
    }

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
                "[Zimbo World Item] Item không tồn tại." +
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

    /// <summary>
    /// Chuẩn bị dữ liệu trước khi Spawn runtime.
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

    // ==================================================
    // VÒNG ĐỜI WORLD ITEM
    // ==================================================

    /// <summary>
    /// Vị trí dùng để lưu dữ liệu World.
    ///
    /// Vật phẩm đã đứng yên:
    /// lưu vị trí thực tế.
    ///
    /// Vật phẩm đang bay:
    /// lưu vị trí có nền hỗ trợ gần nhất để
    /// không khôi phục vật phẩm lơ lửng trên không.
    /// </summary>
    public Vector3 GetPersistentPosition()
    {
        if (flyingState.Value &&
            IsFinite(lastSupportedPosition))
        {
            return lastSupportedPosition;
        }

        return transform.position;
    }

    private void RecordPersistentState()
    {
        if (!persistenceStore ||
            string.IsNullOrEmpty(persistentId))
        {
            return;
        }

        persistenceStore.RecordServer(
            persistentId,
            this,
            Stack,
            GetPersistentPosition()
        );
    }

    private void DetachPersistentState()
    {
        ZimboOnlineWorldItemStore store =
            persistenceStore;

        string id = persistentId;

        persistenceStore = null;
        persistentId = null;

        if (!store ||
            string.IsNullOrEmpty(id))
        {
            return;
        }

        // Không phụ thuộc IsServer hoặc IsListening
        // tại đây vì NGO có thể đang Shutdown.
        //
        // Chỉ đối tượng đã được Server đăng ký
        // mới có persistenceStore và persistentId.
        store.DetachServer(
            id,
            this,
            Stack,
            GetPersistentPosition()
        );
    }

    public override void OnNetworkDespawn()
    {
        ReleaseAutoMergePair();

        // Phải ghi Snapshot trước khi xóa trạng thái
        // chuyển động hoặc giải phóng dữ liệu.
        DetachPersistentState();

        itemState.OnValueChanged -=
            OnItemStateChanged;

        activeItems.Remove(this);

        pickupInProgress = false;

        initializedBeforeSpawn = false;
        pendingInitialStack = default;
        pendingRestoredId = null;

        flightVelocity = Vector3.zero;
        flightElapsedTime = 0f;

        if (itemRenderer)
            itemRenderer.enabled = false;
    }

    public override void OnDestroy()
    {
        ReleaseAutoMergePair();

        // Bảo vệ trường hợp Destroy không đi qua
        // luồng Despawn thông thường.
        DetachPersistentState();

        activeItems.Remove(this);

        base.OnDestroy();
    }

    /// <summary>
    /// Xử lý đối tượng đang tồn tại khi World thay đổi.
    ///
    /// Runtime Item được giải phóng.
    /// Scene Item sử dụng bản ghi của World mới.
    /// </summary>
    public void ReconcileWorldChangeServer()
    {
        if (!IsServer || !IsSpawned)
            return;

        ReleaseAutoMergePair();

        persistenceStore = null;
        persistentId = null;

        if (!persistentSceneItem)
        {
            NetworkObject.Despawn(true);
            return;
        }

        pickupInProgress = false;

        flightVelocity = Vector3.zero;
        flightElapsedTime = 0f;

        flyingState.Value = false;

        pendingInitialStack = default;
        pendingRestoredId = null;
        initializedBeforeSpawn = false;

        transform.position =
            sceneOriginalPosition;

        if (!InitializeItemStateServer())
        {
            itemState.Value = default;
            RefreshVisual();
            return;
        }

        if (networkTransform &&
            networkTransform.enabled)
        {
            networkTransform.Teleport(
                transform.position,
                transform.rotation,
                transform.localScale
            );
        }

        activeItems.Add(this);

        RefreshVisual();
    }

    // ==================================================
    // HIỂN THỊ VẬT PHẨM
    // ==================================================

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

    /// <summary>
    /// Client và NGO Host hiển thị như bình thường.
    /// Dedicated Server chỉ hiển thị để debug trong Editor.
    /// Không chuyển Server thành Client để hiển thị Sprite.
    /// </summary>
    private bool CanRenderWorldItem()
    {
        return IsClient ||
               (Application.isEditor && IsServer &&
                previewServerItemsInEditor);
    }

    private void RefreshVisual()
    {
        if (!CanRenderWorldItem())
            return;

        ResolveVisualReferences();

        if (!itemRenderer)
        {
            Debug.LogError(
                "[Zimbo World Item] Không tìm thấy " +
                "SpriteRenderer.",
                this
            );

            return;
        }

        // Scene Item đã được nhặt hết sẽ không
        // còn Sprite, dù NetworkObject vẫn được giữ.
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

        itemRenderer.sprite =
            definition.Icon;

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

    // Thẻ nâng cấp rơi ra: lấp lánh vàng + nhịp sáng để dễ thấy.
    private float nextGlowTime;
    private int rareCheckedFor = -1;
    private bool isRareDrop;

    private void UpdateRareGlow(Transform visual)
    {
        int key = Stack.ItemId.GetHashCode();

        if (rareCheckedFor != key)
        {
            rareCheckedFor = key;
            isRareDrop = TryGetDefinition(out ZimboItemDefinition definition) &&
                         definition && definition.IsUpgradeCard;

            if (!isRareDrop)
                itemRenderer.color = Color.white;
        }

        if (!isRareDrop || flyingState.Value)
            return;

        float pulse = 0.5f + 0.5f * Mathf.Sin(Time.time * 5f);
        itemRenderer.color = Color.Lerp(Color.white, new Color(1f, 0.92f, 0.55f), pulse);

        if (Time.time >= nextGlowTime)
        {
            nextGlowTime = Time.time + 0.18f;
            ZimboVfx.Sparkle(visual.position, new Color(1f, 0.82f, 0.3f), 2, 0.35f, 0.07f);
        }
    }

    private void LateUpdate()
    {
        if (!IsSpawned ||
            !CanRenderWorldItem() ||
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

        if (flyingState.Value)
        {
            // Chuyển động rơi đã được đồng bộ
            // qua NetworkTransform.
            position.y = 0f;
        }
        else
        {
            position.y = visualHeight;

            if (enableFloating)
            {
                position.y +=
                    Mathf.Sin(
                        Time.time * floatingSpeed +
                        floatingPhase
                    ) * floatingHeight;
            }
        }

        visual.localPosition = position;

        UpdateRareGlow(visual);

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

    // ==================================================
    // NHẶT VẬT PHẨM
    // ==================================================

    /// <summary>
    /// Nhặt tự động bằng F hoặc click Nearby.
    /// Ưu tiên Hotbar trước Inventory.
    /// </summary>
    public int TryPickupServer(
        ZimboOnlineInventory inventory,
        float pickupRadius)
    {
        return TryPickupInternalServer(
            inventory,
            pickupRadius,
            false,
            false,
            -1,
            Amount
        );
    }

    /// <summary>
    /// Nhặt vào đúng Slot được người dùng kéo thả.
    /// Không tự chuyển sang Slot Hotbar khác.
    /// </summary>
    public int TryPickupToSlotServer(
        ZimboOnlineInventory inventory,
        float pickupRadius,
        bool targetHotbar,
        int targetIndex,
        int requestedAmount)
    {
        return TryPickupInternalServer(
            inventory,
            pickupRadius,
            true,
            targetHotbar,
            targetIndex,
            requestedAmount
        );
    }

    /// <summary>
    /// Thu toàn bộ vật phẩm tiền (không vào túi đồ).
    /// Trả về số tiền đã thu, 0 nếu không hợp lệ.
    /// </summary>
    public int TryCollectWholeServer(
        Vector3 collectorPosition,
        float pickupRadius)
    {
        if (!IsServer ||
            !IsAvailable ||
            pickupRadius <= 0f ||
            GetSqrDistanceXZ(collectorPosition) > pickupRadius * pickupRadius)
        {
            return 0;
        }

        ZimboItemStack current = itemState.Value;

        if (current.Amount <= 0)
            return 0;

        pickupInProgress = true;

        try
        {
            ReleaseAutoMergePair();

            flyingState.Value = false;
            flightVelocity = Vector3.zero;
            itemState.Value = default;

            RecordPersistentState();

            if (!persistentSceneItem)
            {
                activeItems.Remove(this);
                NetworkObject.Despawn(true);
            }

            return current.Amount;
        }
        finally
        {
            pickupInProgress = false;
        }
    }

    private int TryPickupInternalServer(
        ZimboOnlineInventory inventory,
        float pickupRadius,
        bool useSpecificSlot,
        bool targetHotbar,
        int targetIndex,
        int requestedAmount)
    {
        if (!IsServer ||
            !IsAvailable ||
            !inventory ||
            !inventory.IsSpawned ||
            !inventory.IsPersistenceReady ||
            float.IsNaN(pickupRadius) ||
            float.IsInfinity(pickupRadius) ||
            pickupRadius <= 0f ||
            requestedAmount <= 0)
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

        int amount =
            Mathf.Min(
                requestedAmount,
                current.Amount
            );

        if (amount <= 0)
            return 0;

        pickupInProgress = true;

        try
        {
            int picked;

            if (useSpecificSlot)
            {
                picked =
                    inventory.TryAddItemToSlotServer(
                        current.ItemId.ToString(),
                        amount,
                        targetHotbar,
                        targetIndex
                    );
            }
            else
            {
                picked =
                    TryPickupAutomaticallyServer(
                        inventory,
                        current.ItemId.ToString(),
                        amount
                    );
            }

            if (picked <= 0)
                return 0;

            // Đã nhặt thành công: hủy cặp hút trước khi đổi Amount.
            ReleaseAutoMergePair();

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

                // Lưu phần còn lại ngay trong bộ nhớ.
                RecordPersistentState();
            }
            else
            {
                flyingState.Value = false;

                flightVelocity = Vector3.zero;

                itemState.Value = default;

                // Phải ghi nhận số lượng bằng 0
                // trước khi Despawn đối tượng.
                RecordPersistentState();

                if (!persistentSceneItem)
                {
                    activeItems.Remove(this);

                    NetworkObject.Despawn(true);
                }

                // Scene Item giữ NetworkObject rỗng.
                //
                // Điều này giúp bảo toàn ID gốc
                // và cho phép phục hồi nó khi
                // chuyển sang World khác.
                //
                // Sprite đã bị ẩn và IsAvailable
                // trả về false nên không thể nhặt.
            }

            return picked;
        }
        finally
        {
            pickupInProgress = false;
        }
    }

    // ==================================================
    // ƯU TIÊN HOTBAR
    // ==================================================

    private int TryPickupAutomaticallyServer(
        ZimboOnlineInventory inventory,
        string itemId,
        int amount)
    {
        if (!IsServer ||
            !inventory ||
            !inventory.IsPersistenceReady ||
            !inventory.Database ||
            !inventory.Database.IsValid ||
            amount <= 0)
        {
            return 0;
        }

        if (!inventory.Database.TryGetItem(
            itemId,
            out ZimboItemDefinition definition) ||
            !definition)
        {
            return 0;
        }

        int remaining = amount;

        // Ưu tiên gộp Stack Hotbar cùng loại.
        remaining =
            AddToHotbarPassServer(
                inventory,
                definition,
                remaining,
                true
            );

        // Sau đó tìm Hotbar hợp lệ đang trống.
        if (remaining > 0)
        {
            remaining =
                AddToHotbarPassServer(
                    inventory,
                    definition,
                    remaining,
                    false
                );
        }

        // Chỉ đưa vào Inventory nếu Hotbar
        // không thể nhận toàn bộ số lượng.
        if (remaining > 0)
        {
            int addedToBag =
                inventory.TryAddItemServer(
                    itemId,
                    remaining
                );

            remaining -= addedToBag;
        }

        return amount - remaining;
    }

    private int AddToHotbarPassServer(
        ZimboOnlineInventory inventory,
        ZimboItemDefinition definition,
        int remaining,
        bool mergeExisting)
    {
        if (!IsServer ||
            !inventory ||
            !definition ||
            remaining <= 0)
        {
            return remaining;
        }

        string itemId =
            definition.ItemId;

        for (int i = 0;
             i < inventory.HotbarCount &&
             remaining > 0;
             i++)
        {
            if (!definition.CanPlaceInHotbarSlot(i + 1))
                continue;

            ZimboItemStack slot =
                inventory.GetSlot(true, i);

            if (mergeExisting)
            {
                if (slot.IsEmpty ||
                    slot.ItemId.ToString() != itemId ||
                    slot.Amount >= definition.MaxStack)
                {
                    continue;
                }
            }
            else
            {
                if (!slot.IsEmpty)
                    continue;
            }

            int added =
                inventory.TryAddItemToSlotServer(
                    itemId,
                    remaining,
                    true,
                    i
                );

            remaining -= added;

            if (logWorldItem && added > 0)
            {
                Debug.Log(
                    "[Zimbo World Item] Pickup To Hotbar" +
                    " | Player=" +
                    inventory.OwnerClientId +
                    " | Slot=" + (i + 1) +
                    " | ID=" + itemId +
                    " | Amount=" + added,
                    inventory
                );
            }
        }

        return remaining;
    }

    // ==================================================
    // KIỂM TRA CẤU HÌNH THẢ ĐỒ
    // ==================================================

    private static bool IsFinite(float value)
    {
        return !float.IsNaN(value) &&
               !float.IsInfinity(value);
    }

    private static bool IsFinite(Vector3 value)
    {
        return IsFinite(value.x) &&
               IsFinite(value.y) &&
               IsFinite(value.z);
    }

    private static bool IsValidSpeedRange(
        Vector2 value)
    {
        return IsFinite(value.x) &&
               IsFinite(value.y) &&
               value.x >= 0f &&
               value.y >= value.x;
    }

    private bool ValidateDropSettings()
    {
        bool valid =
            IsFinite(dropLaunchHeight) &&
            dropLaunchHeight >= 0f &&

            IsValidSpeedRange(
                dropHorizontalSpeed
            ) &&

            IsValidSpeedRange(
                dropVerticalSpeed
            ) &&

            dropCollisionLayers.value != 0 &&

            IsFinite(dropCollisionRadius) &&
            dropCollisionRadius > 0f &&

            IsFinite(dropBounciness) &&
            dropBounciness >= 0f &&
            dropBounciness <= 1f &&

            IsFinite(dropSurfaceFriction) &&
            dropSurfaceFriction >= 0f &&
            dropSurfaceFriction <= 1f &&

            IsFinite(dropStopSpeed) &&
            dropStopSpeed > 0f &&

            IsFinite(dropGroundSearchDistance) &&
            dropGroundSearchDistance > 0f &&

            IsFinite(dropMaxFlightTime) &&
            dropMaxFlightTime > 0f;

        if (!valid)
        {
            Debug.LogError(
                "[Zimbo World Item] Cấu hình " +
                "thả đồ không hợp lệ.",
                this
            );
        }

        return valid;
    }

    // ==================================================
    // XÁC ĐỊNH COLLIDER MÔI TRƯỜNG
    // ==================================================

    private bool IsEnvironmentCollider(
        Collider candidate)
    {
        if (!candidate ||
            !candidate.enabled ||
            candidate.isTrigger)
        {
            return false;
        }

        Transform target =
            candidate.transform;

        if (target == transform ||
            target.IsChildOf(transform))
        {
            return false;
        }

        if (candidate is CharacterController)
            return false;

        if (candidate.GetComponentInParent<
            ZimboOnlinePlayerBridge>())
        {
            return false;
        }

        if (candidate.GetComponentInParent<
            ZimboOnlineEnemyBridge>())
        {
            return false;
        }

        if (candidate.GetComponentInParent<
            ZimboWorldItem>())
        {
            return false;
        }

        return true;
    }

    /// <summary>
    /// Kiểm tra hình cầu ảo không nằm bên trong
    /// Collider môi trường.
    /// </summary>
    private bool IsPositionClear(
        Vector3 position)
    {
        if (!IsFinite(position))
            return false;

        Collider[] overlaps =
            Physics.OverlapSphere(
                position,
                dropCollisionRadius,
                dropCollisionLayers,
                QueryTriggerInteraction.Ignore
            );

        foreach (Collider candidate in overlaps)
        {
            if (IsEnvironmentCollider(candidate))
                return false;
        }

        return true;
    }

    /// <summary>
    /// Quét toàn bộ đoạn di chuyển để phát hiện
    /// vật cản nằm giữa hai vị trí.
    /// </summary>
    private bool TrySweep(
        Vector3 origin,
        Vector3 direction,
        float distance,
        out RaycastHit nearestHit)
    {
        nearestHit = default;

        if (!IsFinite(origin) ||
            !IsFinite(direction) ||
            !IsFinite(distance) ||
            distance <= 0f ||
            direction.sqrMagnitude <= 0f)
        {
            return false;
        }

        RaycastHit[] hits =
            Physics.SphereCastAll(
                origin,
                dropCollisionRadius,
                direction.normalized,
                distance,
                dropCollisionLayers,
                QueryTriggerInteraction.Ignore
            );

        return TrySelectNearestSweepHit(
            hits,
            out nearestHit
        );
    }

    private bool TrySelectNearestSweepHit(
        RaycastHit[] hits,
        out RaycastHit nearestHit)
    {
        nearestHit = default;

        if (hits == null || hits.Length == 0)
            return false;

        bool found = false;

        float nearestDistance =
            float.PositiveInfinity;

        foreach (RaycastHit hit in hits)
        {
            if (!IsEnvironmentCollider(
                hit.collider))
            {
                continue;
            }

            if (!IsValidSweepHit(hit))
            {
                continue;
            }

            if (hit.distance >= nearestDistance)
                continue;

            nearestDistance =
                hit.distance;

            nearestHit = hit;

            found = true;
        }

        return found;
    }

    private static bool IsValidSweepHit(RaycastHit hit)
    {
        return IsFinite(hit.distance) &&
               IsFinite(hit.normal) &&
               hit.distance >= 0f &&
               hit.normal.sqrMagnitude > 0f;
    }

    // ==================================================
    // TÌM VỊ TRÍ CÓ NỀN HỖ TRỢ
    // ==================================================

    private bool TryFindSupportedPosition(
        Vector3 origin,
        out Vector3 supportedPosition)
    {
        supportedPosition = origin;

        if (!IsPositionClear(origin))
            return false;

        if (!TrySweep(
            origin,
            Vector3.down,
            dropGroundSearchDistance,
            out RaycastHit hit))
        {
            return false;
        }

        if (hit.normal.y < GroundNormalY)
            return false;

        float travel =
            Mathf.Max(
                0f,
                hit.distance - ContactSkin
            );

        Vector3 candidate =
            origin + Vector3.down * travel;

        if (!IsPositionClear(candidate))
            return false;

        supportedPosition = candidate;

        return true;
    }

    // ==================================================
    // CHUẨN BỊ VĂNG VẬT PHẨM
    // ==================================================

    /// <summary>Điểm đặt dự phòng: chiếu thẳng xuống mặt đất gần nhất, không có thì giữ nguyên.</summary>
    private static Vector3 FindFallbackGround(Vector3 position)
    {
        if (Physics.Raycast(position + Vector3.up * 3f, Vector3.down, out RaycastHit hit, 12f,
                Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
        {
            return hit.point + Vector3.up * 0.05f;
        }

        return position;
    }

    private bool TryPrepareFlight(
        Vector3 sourcePosition,
        out Vector3 launchPosition,
        out Vector3 safePosition)
    {
        launchPosition = sourcePosition;
        safePosition = sourcePosition;

        if (!ValidateDropSettings() ||
            !IsFinite(sourcePosition))
        {
            return false;
        }

        if (!networkTransform)
        {
            networkTransform =
                GetComponent<NetworkTransform>();
        }

        if (!networkTransform ||
            !networkTransform.enabled)
        {
            Debug.LogError(
                "[Zimbo World Item] Thiếu hoặc chưa bật " +
                "NetworkTransform trên World Item Prefab.",
                this
            );

            return false;
        }

        launchPosition =
            sourcePosition +
            Vector3.up * dropLaunchHeight;

        Physics.SyncTransforms();

        if (!IsPositionClear(launchPosition))
        {
            if (logWorldItem)
            {
                Debug.LogWarning(
                    "[Zimbo World Item] Vị trí bắt đầu " +
                    "thả bị vật cản chiếm chỗ.",
                    this
                );
            }

            return false;
        }

        if (!TryFindSupportedPosition(
            launchPosition,
            out safePosition))
        {
            if (logWorldItem)
            {
                Debug.LogWarning(
                    "[Zimbo World Item] Không tìm thấy " +
                    "mặt đất hợp lệ tại vị trí thả.",
                    this
                );
            }

            return false;
        }

        return true;
    }

    private void BeginFlightServer(
        Vector3 safePosition)
    {
        if (!IsServer ||
            !IsSpawned ||
            Stack.IsEmpty)
        {
            return;
        }

        ReleaseAutoMergePair();

        float angle =
            Random.Range(
                0f,
                Mathf.PI * 2f
            );

        Vector3 horizontalDirection =
            new Vector3(
                Mathf.Cos(angle),
                0f,
                Mathf.Sin(angle)
            );

        float horizontalSpeed =
            Random.Range(
                dropHorizontalSpeed.x,
                dropHorizontalSpeed.y
            );

        float verticalSpeed =
            Random.Range(
                dropVerticalSpeed.x,
                dropVerticalSpeed.y
            );

        flightVelocity =
            horizontalDirection * horizontalSpeed +
            Vector3.up * verticalSpeed;

        flightElapsedTime = 0f;

        lastSupportedPosition =
            safePosition;

        flyingState.Value = true;

        // Nếu Save xảy ra ngay sau khi thả,
        // Store đã có vị trí an toàn để khôi phục.
        RecordPersistentState();

        if (logWorldItem)
        {
            Debug.Log(
                "[Zimbo World Item] Begin Drop Flight" +
                " | ID=" + ItemId +
                " | Position=" + transform.position +
                " | Velocity=" + flightVelocity,
                this
            );
        }
    }

    // ==================================================
    // MÔ PHỎNG VẬT LÝ TRÊN SERVER
    // ==================================================

    private void FixedUpdate()
    {
        // Khi đã dừng văng, dùng cùng bước vật lý để tự hút.
        // Hai cơ chế không được cùng điều khiển root một lúc.
        if (IsServer && IsSpawned && !flyingState.Value)
        {
            UpdateAutoMergeServer(Time.fixedDeltaTime);
            return;
        }

        if (!IsServer ||
            !IsSpawned ||
            !flyingState.Value ||
            Stack.IsEmpty)
        {
            return;
        }

        // Không tiếp tục mô phỏng nếu đối tượng
        // đang chờ giải phóng khi chuyển World.
        if (!persistenceStore ||
            !persistenceStore.IsAttached(
                persistentId,
                this))
        {
            return;
        }

        float deltaTime =
            Time.fixedDeltaTime;

        if (!IsFinite(deltaTime) ||
            deltaTime <= 0f)
        {
            return;
        }

        flightElapsedTime += deltaTime;

        if (!IsPositionClear(transform.position))
        {
            RecoverFlightPositionServer();
            return;
        }

        flightVelocity +=
            Physics.gravity * deltaTime;

        if (!IsFinite(flightVelocity))
        {
            RecoverFlightPositionServer();
            return;
        }

        SimulateFlightStepServer(deltaTime);

        if (!flyingState.Value)
            return;

        bool fellTooFar =
            transform.position.y <
            lastSupportedPosition.y -
            dropGroundSearchDistance;

        bool exceededTime =
            flightElapsedTime >=
            dropMaxFlightTime;

        if (fellTooFar || exceededTime)
        {
            RecoverFlightPositionServer();
        }
    }

    /// <summary>
    /// Quét hình cầu theo vận tốc.
    /// Xử lý độ nảy và ma sát sau mỗi va chạm.
    /// Không bỏ qua vật cản giữa hai bước vật lý.
    /// </summary>
    private void SimulateFlightStepServer(
        float deltaTime)
    {
        float remainingTime =
            deltaTime;

        Vector3 position =
            transform.position;

        for (int contactIndex = 0;
             contactIndex < MaxContactsPerStep;
             contactIndex++)
        {
            if (remainingTime <= 0f)
                break;

            Vector3 displacement =
                flightVelocity * remainingTime;

            float distance =
                displacement.magnitude;

            if (distance <= 0.000001f)
                break;

            Vector3 direction =
                displacement / distance;

            if (!TrySweep(
                position,
                direction,
                distance,
                out RaycastHit hit))
            {
                Vector3 destination =
                    position + displacement;

                if (!IsPositionClear(destination))
                {
                    transform.position = position;

                    RecoverFlightPositionServer();
                    return;
                }

                position = destination;

                remainingTime = 0f;
                break;
            }

            float travel =
                Mathf.Max(
                    0f,
                    hit.distance - ContactSkin
                );

            position +=
                direction * travel;

            if (!IsPositionClear(position))
            {
                RecoverFlightPositionServer();
                return;
            }

            Vector3 normal =
                hit.normal.normalized;

            float normalSpeed =
                Vector3.Dot(
                    flightVelocity,
                    normal
                );

            Vector3 normalVelocity =
                normal * normalSpeed;

            Vector3 tangentVelocity =
                flightVelocity -
                normalVelocity;

            Vector3 reflectedVelocity =
                normalSpeed < 0f
                    ? -normalVelocity * dropBounciness
                    : normalVelocity;

            Vector3 reducedTangent =
                tangentVelocity *
                (1f - dropSurfaceFriction);

            flightVelocity =
                reflectedVelocity +
                reducedTangent;

            bool isGround =
                normal.y >= GroundNormalY;

            if (isGround)
            {
                lastSupportedPosition =
                    position;

                float bounceSpeed =
                    Mathf.Abs(
                        Vector3.Dot(
                            flightVelocity,
                            normal
                        )
                    );

                float slideSpeed =
                    reducedTangent.magnitude;

                if (bounceSpeed <= dropStopSpeed &&
                    slideSpeed <= dropStopSpeed)
                {
                    FinishFlightServer(
                        position,
                        false
                    );

                    return;
                }

                if (bounceSpeed <= dropStopSpeed)
                {
                    flightVelocity =
                        reducedTangent;
                }
            }

            float usedFraction =
                Mathf.Clamp01(
                    hit.distance / distance
                );

            remainingTime *=
                1f - usedFraction;
        }

        // Không đi xuyên vật cản để bù phần
        // thời gian còn lại khi quá nhiều va chạm.
        transform.position = position;
    }

    // ==================================================
    // KHÔI PHỤC VỊ TRÍ AN TOÀN
    // ==================================================

    private void RecoverFlightPositionServer()
    {
        if (!IsServer ||
            !IsSpawned)
        {
            return;
        }

        Vector3 currentPosition =
            transform.position;

        if (TryFindSupportedPosition(
            currentPosition,
            out Vector3 supportedPosition))
        {
            FinishFlightServer(
                supportedPosition,
                true
            );

            return;
        }

        Vector3 recoveryOrigin =
            lastSupportedPosition +
            Vector3.up * ContactSkin;

        if (TryFindSupportedPosition(
            recoveryOrigin,
            out Vector3 recoveredPosition))
        {
            FinishFlightServer(
                recoveredPosition,
                true
            );

            return;
        }

        // Nếu Chunk vừa bị unload, giữ lại
        // vị trí an toàn gần nhất trong Save.
        //
        // Store sẽ giải phóng NetworkObject
        // và khôi phục khi Chunk được tải lại.
        if (logWorldItem)
        {
            Debug.LogWarning(
                "[Zimbo World Item] Không tìm lại được nền." +
                " Giữ vị trí an toàn cuối cùng." +
                " | ID=" + ItemId +
                " | Position=" + lastSupportedPosition,
                this
            );
        }

        FinishFlightServer(
            lastSupportedPosition,
            true
        );
    }

    private void FinishFlightServer(
        Vector3 position,
        bool teleport)
    {
        if (!IsServer ||
            !IsSpawned)
        {
            return;
        }

        flightVelocity = Vector3.zero;
        flightElapsedTime = 0f;

        lastSupportedPosition = position;

        if (teleport &&
            networkTransform &&
            networkTransform.enabled)
        {
            networkTransform.Teleport(
                position,
                transform.rotation,
                transform.localScale
            );
        }
        else
        {
            transform.position = position;
        }

        flyingState.Value = false;

        DelayAutoMerge();

        // Cập nhật vị trí cuối cùng sau khi
        // vật phẩm đã văng, nảy và dừng lại.
        RecordPersistentState();

        if (logWorldItem)
        {
            Debug.Log(
                "[Zimbo World Item] Finish Drop Flight" +
                " | ID=" + ItemId +
                " | Position=" + position,
                this
            );
        }
    }

    // ==================================================
    // KHOẢNG CÁCH VÀ NEARBY
    // ==================================================

    public float GetSqrDistanceXZ(
        Vector3 playerPosition)
    {
        Vector3 delta =
            transform.position - playerPosition;

        delta.y = 0f;

        return delta.sqrMagnitude;
    }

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

        float sqrRadius =
            radius * radius;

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

    // ==================================================
    // SINH VẬT PHẨM TRÊN SERVER
    // ==================================================

    /// <summary>
    /// Sinh vật phẩm từ gameplay hoặc khôi phục Save.
    ///
    /// launch = true:
    /// văng ngẫu nhiên từ vị trí nguồn.
    ///
    /// launch = false:
    /// sinh đứng yên tại vị trí đã lưu.
    ///
    /// restoredId:
    /// ID runtime đã được lưu.
    /// Nếu null, Store tạo GUID mới.
    ///
    /// Giữ tương thích với lời gọi SpawnServer
    /// hiện tại từ ZimboOnlineInventory.
    /// </summary>
    public static ZimboWorldItem SpawnServer(
        ZimboWorldItem prefab,
        string itemId,
        int amount,
        Vector3 position,
        bool launch = true,
        string restoredId = null)
    {
        NetworkManager manager =
            NetworkManager.Singleton;

        if (!prefab ||
            !manager ||
            !manager.IsListening ||
            !manager.IsServer ||
            manager.ShutdownInProgress ||
            amount <= 0 ||
            !IsFinite(position))
        {
            return null;
        }

        bool restoring =
            !string.IsNullOrEmpty(restoredId);

        // Khi khôi phục Save không được phát lại
        // hiệu ứng văng hoặc chọn vị trí ngẫu nhiên.
        if (restoring && launch)
            return null;

        ZimboWorldItem instance = null;

        try
        {
            instance =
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

            instance.pendingRestoredId =
                restoredId;

            Vector3 safePosition =
                position;

            if (launch)
            {
                if (instance.TryPrepareFlight(
                    position,
                    out Vector3 launchPosition,
                    out safePosition))
                {
                    instance.transform.position =
                        launchPosition;
                }
                else
                {
                    // Không văng được (vật cản / chưa thấy mặt đất):
                    // đặt thẳng xuống đất thay vì hủy, để không mất đồ.
                    launch = false;
                    instance.transform.position =
                        FindFallbackGround(position);
                }
            }

            instance.NetworkObject.Spawn(true);

            if (!instance.IsSpawned ||
                instance.Stack.IsEmpty ||
                !instance.persistenceStore ||
                string.IsNullOrEmpty(
                    instance.persistentId))
            {
                CleanupFailedSpawn(
                    instance,
                    restoring
                );

                return null;
            }

            if (launch)
            {
                instance.BeginFlightServer(
                    safePosition
                );
            }
            else
            {
                instance.RecordPersistentState();
            }

            return instance;
        }
        catch (System.Exception exception)
        {
            CleanupFailedSpawn(
                instance,
                restoring
            );

            Debug.LogException(exception);

            return null;
        }
    }

    /// <summary>
    /// Dọn NetworkObject khởi tạo thất bại.
    ///
    /// Vật phẩm mới bị hủy bản ghi.
    /// Vật phẩm từ Save giữ nguyên bản ghi
    /// để có thể khôi phục lại về sau.
    /// </summary>
    private static void CleanupFailedSpawn(
        ZimboWorldItem instance,
        bool restoring)
    {
        if (!instance)
            return;

        activeItems.Remove(instance);

        instance.pickupInProgress = true;

        if (instance.persistenceStore)
        {
            instance.persistenceStore.AbortSpawn(
                instance.persistentId,
                instance,
                restoring
            );
        }

        // Gỡ liên kết trước khi xóa NetworkVariable,
        // tránh OnNetworkDespawn ghi nhầm Stack = 0
        // vào bản ghi cần giữ.
        instance.persistenceStore = null;
        instance.persistentId = null;

        instance.flightVelocity =
            Vector3.zero;

        NetworkObject networkObject =
            instance.NetworkObject;

        if (networkObject &&
            networkObject.IsSpawned)
        {
            instance.flyingState.Value = false;
            instance.itemState.Value = default;

            networkObject.Despawn(true);
        }
        else
        {
            Destroy(instance.gameObject);
        }
    }

    // ==================================================
    // TỰ HÚT VÀ GỘP WORLD ITEM TRÊN SERVER
    // ==================================================

    private void DelayAutoMerge()
    {
        float delay = IsFinite(mergeCooldown)
            ? Mathf.Max(0f, mergeCooldown)
            : 0f;

        mergeReadyTime = Time.time + delay;
        nextMergeScanTime = mergeReadyTime;
    }

    /// <summary>
    /// Giải phóng hai chiều của cặp. Không thay đổi Amount,
    /// không ghi Store tại đây vì có thể đang chuyển World.
    /// Vị trí di chuyển đã được ghi qua RecordPersistentState.
    /// </summary>
    private void ReleaseAutoMergePair()
    {
        ZimboWorldItem target = mergeTarget;
        ZimboWorldItem incoming = mergeIncoming;

        mergeTarget = null;
        mergeIncoming = null;
        DelayAutoMerge();

        if (target && target.mergeIncoming == this)
        {
            target.mergeIncoming = null;
            target.DelayAutoMerge();
        }

        if (incoming && incoming.mergeTarget == this)
        {
            incoming.mergeTarget = null;
            incoming.DelayAutoMerge();
        }
    }

    private bool HasValidMergeSettings()
    {
        return enableAutoMerge &&
               IsFinite(mergeRadius) && mergeRadius > 0f &&
               IsFinite(mergeDistance) && mergeDistance > 0f &&
               mergeDistance <= mergeRadius &&
               IsFinite(mergeAttractionStrength) &&
               mergeAttractionStrength > 0f &&
               IsFinite(mergeMaxSpeed) && mergeMaxSpeed > 0f &&
               IsFinite(mergeScanInterval) && mergeScanInterval > 0f &&
               IsFinite(mergeHeightTolerance) && mergeHeightTolerance >= 0f &&
               IsFinite(mergeCooldown) && mergeCooldown >= 0f &&
               IsFinite(dropCollisionRadius) && dropCollisionRadius > 0f &&
               IsFinite(dropGroundSearchDistance) && dropGroundSearchDistance > 0f &&
               dropCollisionLayers.value != 0;
    }

    /// <summary>
    /// Chỉ cho vật phẩm đứng yên, đã gắn Store, chưa đầy
    /// và có NetworkTransform tham gia. Không dùng hệ đồng bộ
    /// vị trí riêng để tránh xung đột với cơ chế văng đồ.
    /// </summary>
    private bool CanParticipateInMerge(out int maxStack)
    {
        maxStack = 0;

        if (!IsServer || !IsAvailable || IsFlying ||
            !HasValidMergeSettings() ||
            !networkTransform || !networkTransform.enabled ||
            Time.time < mergeReadyTime ||
            !TryGetDefinition(out ZimboItemDefinition definition) ||
            !definition || !definition.IsStackable)
        {
            return false;
        }

        maxStack = definition.MaxStack;

        // Không sửa hoặc cắt mất dữ liệu World cũ vượt MaxStack.
        return Amount > 0 && Amount < maxStack;
    }

    private bool CanMergeWith(ZimboWorldItem other)
    {
        if (!other || other == this ||
            !CanParticipateInMerge(out int maxStack) ||
            !other.CanParticipateInMerge(out int otherMax) ||
            maxStack != otherMax ||
            persistenceStore != other.persistenceStore ||
            gameObject.scene != other.gameObject.scene ||
            !Stack.ItemId.Equals(other.Stack.ItemId))
        {
            return false;
        }

        float radius = Mathf.Min(mergeRadius, other.mergeRadius);
        return other.GetSqrDistanceXZ(transform.position) <= radius * radius;
    }

    /// <summary>
    /// Tìm tâm hình cầu có nền bên dưới vị trí Item.
    /// Nâng điểm bắt đầu để hỗ trợ cả Scene Item đặt sát đất
    /// và Runtime Item có tâm cách mặt đất một bán kính.
    /// </summary>
    private bool TryGetMergeSupport(Vector3 position, out Vector3 support)
    {
        Vector3 origin = position + Vector3.up *
            (dropCollisionRadius + ContactSkin * 2f);

        if (!TryFindSupportedPosition(origin, out support))
            return false;

        return Mathf.Abs(position.y - support.y) <=
            dropCollisionRadius + mergeHeightTolerance + ContactSkin * 2f;
    }

    /// <summary>
    /// Dùng SphereCast và bộ lọc Collider hiện có của hiệu ứng
    /// văng đồ. Kiểm tra theo tâm hình cầu có nền, tránh hút
    /// xuyên vật cản hoặc nối hai tầng khác nhau.
    /// </summary>
    private bool HasClearMergePath(Vector3 fromSupport, Vector3 toSupport)
    {
        Vector3 from = fromSupport + Vector3.up * ContactSkin;
        Vector3 to = toSupport + Vector3.up * ContactSkin;
        Vector3 delta = to - from;
        float distance = delta.magnitude;

        if (distance <= 0.00001f)
            return true;

        return !TrySweep(from, delta / distance, distance, out _);
    }

    private bool TryGetMergePath(
        ZimboWorldItem other,
        out Vector3 fromSupport,
        out Vector3 toSupport)
    {
        fromSupport = default;
        toSupport = default;

        if (!TryGetMergeSupport(transform.position, out fromSupport) ||
            !other.TryGetMergeSupport(other.transform.position, out toSupport))
        {
            return false;
        }

        float tolerance = Mathf.Min(mergeHeightTolerance, other.mergeHeightTolerance);

        return Mathf.Abs(fromSupport.y - toSupport.y) <= tolerance &&
               HasClearMergePath(fromSupport, toSupport);
    }

    private void UpdateAutoMergeServer(float deltaTime)
    {
        NetworkManager manager = NetworkManager.Singleton;

        if (!manager || manager.ShutdownInProgress ||
            !CanParticipateInMerge(out _) ||
            !IsFinite(deltaTime) || deltaTime <= 0f)
        {
            if (mergeTarget || mergeIncoming)
                ReleaseAutoMergePair();

            return;
        }

        if (mergeTarget)
        {
            MoveTowardsMergeTargetServer(deltaTime);
            return;
        }

        mergeTarget = null;

        // Item nhận đứng yên để chỉ một bên tiến tới.
        if (mergeIncoming)
        {
            if (mergeIncoming.mergeTarget == this &&
                CanMergeWith(mergeIncoming))
            {
                return;
            }

            ReleaseAutoMergePair();
            return;
        }

        mergeIncoming = null;

        if (Time.time < nextMergeScanTime)
            return;

        nextMergeScanTime = Time.time + mergeScanInterval;
        FindAutoMergeTarget();
    }

    private void FindAutoMergeTarget()
    {
        float bestDistance = mergeRadius * mergeRadius;
        ZimboWorldItem best = null;

        foreach (ZimboWorldItem other in activeItems)
        {
            if (!CanMergeWith(other) || other.mergeTarget || other.mergeIncoming)
                continue;

            // Stack ít hơn di chuyển về Stack nhiều hơn.
            // Khi bằng nhau dùng NetworkObjectId để tránh cả hai
            // cùng di chuyển và liên tục đổi vai trò.
            if (other.Amount < Amount ||
                (other.Amount == Amount && other.NetworkObjectId >= NetworkObjectId))
            {
                continue;
            }

            float distance = other.GetSqrDistanceXZ(transform.position);

            if (distance > bestDistance ||
                (best && distance == bestDistance &&
                 other.NetworkObjectId > best.NetworkObjectId))
            {
                continue;
            }

            if (!TryGetMergePath(other, out _, out _))
                continue;

            best = other;
            bestDistance = distance;
        }

        if (!best)
            return;

        mergeTarget = best;
        best.mergeIncoming = this;
    }

    /// <summary>
    /// Kiểm tra nền tại vị trí mới, giữ độ cao tương đối
    /// của root so với nền và quét toàn bộ đoạn di chuyển.
    /// Không hút Item vào vùng Chunk không còn Collider nền.
    /// </summary>
    private bool TryMoveOnMergeGround(Vector3 destination)
    {
        Vector3 current = transform.position;
        destination.y = current.y;

        if (!TryGetMergeSupport(current, out Vector3 fromSupport) ||
            !TryGetMergeSupport(destination, out Vector3 toSupport) ||
            Mathf.Abs(toSupport.y - fromSupport.y) > mergeHeightTolerance ||
            !HasClearMergePath(fromSupport, toSupport))
        {
            return false;
        }

        destination.y = toSupport.y + current.y - fromSupport.y;

        // NetworkTransform đã có chịu trách nhiệm đồng bộ root.
        transform.position = destination;
        lastSupportedPosition = destination;

        // Ghi vị trí thật vào Store để unload/save vẫn giữ đúng.
        // Không tạo hoặc thay đổi persistentId khi di chuyển.
        RecordPersistentState();
        return true;
    }

    private void MoveTowardsMergeTargetServer(float deltaTime)
    {
        ZimboWorldItem target = mergeTarget;

        if (!CanMergeWith(target) || target.mergeIncoming != this ||
            !TryGetMergePath(target, out _, out _))
        {
            ReleaseAutoMergePair();
            return;
        }

        Vector3 current = transform.position;
        Vector3 destination = target.transform.position;
        destination.y = current.y;
        float distance = Vector3.Distance(current, destination);
        float contactDistance = Mathf.Min(mergeDistance, target.mergeDistance);

        if (distance <= contactDistance + 0.0001f)
        {
            TryMergeIntoTargetServer(target);
            return;
        }

        // v = k/d; chỉ chặn tốc độ tối đa để tránh vượt đích.
        float speed = Mathf.Min(mergeMaxSpeed, mergeAttractionStrength / distance);
        float travel = Mathf.Min(speed * deltaTime, distance - contactDistance);

        Vector3 next = Vector3.MoveTowards(current, destination, travel);

        if (!TryMoveOnMergeGround(next))
        {
            ReleaseAutoMergePair();
            return;
        }

        if (target.GetSqrDistanceXZ(transform.position) <=
            (contactDistance + 0.0001f) * (contactDistance + 0.0001f))
        {
            TryMergeIntoTargetServer(target);
        }
    }

    private void SeparateMergeRemainder(ZimboWorldItem target)
    {
        // Nếu hai Item đã nằm chồng lên nhau trước khi hút,
        // thử tách phần dư đến vị trí có nền và không có vật cản.
        float spacing = Mathf.Min(mergeDistance, target.mergeDistance);
        Vector3 center = target.transform.position;
        Vector3 offset = transform.position - center;
        offset.y = 0f;

        if (offset.sqrMagnitude >= spacing * spacing - 0.0001f)
            return;

        Vector3 direction = offset.sqrMagnitude > 0.000001f
            ? offset.normalized
            : Vector3.right;

        for (int i = 0; i < 4; i++)
        {
            Vector3 candidate = center +
                Quaternion.Euler(0f, i * 90f, 0f) * direction * spacing;

            if (TryMoveOnMergeGround(candidate))
                return;
        }
    }

    /// <summary>
    /// Gộp đúng số đơn vị còn chứa được. Với đạn, Amount
    /// là số viên. Không nhân với số hộp và không vượt MaxStack.
    /// Cập nhật cả hai NetworkVariable và Store trước khi
    /// giải phóng Runtime Item; Scene Item giữ bản ghi rỗng.
    /// </summary>
    private void TryMergeIntoTargetServer(ZimboWorldItem target)
    {
        if (!CanMergeWith(target) || mergeTarget != target ||
            target.mergeIncoming != this ||
            !TryGetDefinition(out ZimboItemDefinition definition) ||
            !TryGetMergePath(target, out _, out _))
        {
            ReleaseAutoMergePair();
            return;
        }

        float distance = Mathf.Min(mergeDistance, target.mergeDistance) + 0.0001f;

        if (target.GetSqrDistanceXZ(transform.position) > distance * distance)
            return;

        ZimboItemStack sourceStack = Stack;
        ZimboItemStack targetStack = target.Stack;
        int beforeSource = sourceStack.Amount;
        int beforeTarget = targetStack.Amount;
        int transferred = Mathf.Min(sourceStack.Amount,
            definition.MaxStack - targetStack.Amount);

        if (transferred <= 0)
        {
            ReleaseAutoMergePair();
            return;
        }

        // NGO và Physics chạy trên Unity main thread.
        // Khóa cả hai trong thời gian cập nhật để Pickup không
        // xử lý lại cùng số lượng qua callback đồng bộ.
        pickupInProgress = true;
        target.pickupInProgress = true;

        try
        {
            sourceStack.Amount -= transferred;
            targetStack.Amount += transferred;

            target.itemState.Value = targetStack;
            itemState.Value = sourceStack.Amount > 0 ? sourceStack : default;

            // Cả hai số lượng đã được cập nhật trước khi ghi Store.
            // Không xóa ID của Scene Item đã được gộp hết.
            target.RecordPersistentState();
            RecordPersistentState();

            if (logAutoMerge || target.logAutoMerge)
            {
                Debug.Log(
                    "[Zimbo World Merge] " + targetStack.ItemId +
                    " | Before=" + beforeTarget + "+" + beforeSource +
                    " | Moved=" + transferred +
                    " | Target=" + targetStack.Amount +
                    " | Remaining=" + sourceStack.Amount,
                    target
                );
            }

            ReleaseAutoMergePair();

            if (sourceStack.Amount > 0)
            {
                SeparateMergeRemainder(target);
            }
            else if (!persistentSceneItem)
            {
                activeItems.Remove(this);
                NetworkObject.Despawn(true);
            }
            // Scene Item rỗng được giữ lại giống TryPickupInternalServer.
        }
        finally
        {
            pickupInProgress = false;
            target.pickupInProgress = false;
            ReleaseAutoMergePair();
        }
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
