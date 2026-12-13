using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using Unity.Netcode;

/// <summary>
/// Đồng bộ Player Online theo cơ chế Server Authoritative.
///
/// Client chỉ gửi Input và mã phiên kiểm thử.
/// Server quản lý vị trí, hướng di chuyển và Inventory.
///
/// Khi reconnect:
/// - Khôi phục vị trí từ World Save.
/// - Khôi phục Inventory từ cùng Session Token.
/// - Không nhận dữ liệu vật phẩm hoặc tọa độ từ Client.
///
/// Session Token hiện chỉ dùng cho kiểm thử,
/// chưa phải hệ thống tài khoản được xác thực.
/// </summary>
[DisallowMultipleComponent]
[RequireComponent(typeof(NetworkObject))]
[RequireComponent(typeof(CharacterController))]
[RequireComponent(typeof(ZimboPlayerMovement))]
[DefaultExecutionOrder(700)]
public sealed class ZimboOnlinePlayerBridge : NetworkBehaviour
{
    private sealed class ReconnectState
    {
        public Vector3 LastPosition;
        public bool HasPosition;
        public string WorldId;
        public ZimboOnlinePlayerBridge ActivePlayer;
    }

    private static readonly Dictionary<string, ReconnectState>
        reconnectStates =
            new Dictionary<string, ReconnectState>(
                StringComparer.Ordinal
            );

    private const string SessionPrefsPrefix =
        "zimbo.online.test.session.";

    [RuntimeInitializeOnLoadMethod(
        RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetReconnectStates()
    {
        reconnectStates.Clear();
    }

    [Header("1. Gửi Input")]

    [Tooltip(
        "Số lần Client gửi hướng di chuyển và " +
        "hướng ngắm mỗi giây.\n" +
        "Mặc định: 20 lần/giây.\n" +
        "Giá trị thấp giảm lưu lượng mạng nhưng " +
        "có thể làm điều khiển phản hồi chậm hơn."
    )]
    [SerializeField]
    private float inputSendRate = 20f;

    [Tooltip(
        "Số input tối đa Server chấp nhận mỗi giây " +
        "cho từng Player.\n" +
        "Mặc định: 40 lần/giây.\n" +
        "Không thay đổi tốc độ di chuyển gameplay."
    )]
    [SerializeField]
    private float maxAcceptedInputsPerSecond = 40f;

    [Tooltip(
        "Số giây Server chờ input mới trước khi " +
        "dừng chuyển động Player.\n" +
        "Mặc định: 0.3 giây.\n" +
        "Không tự ngắt kết nối Client."
    )]
    [SerializeField]
    private float inputTimeoutSeconds = 0.3f;

    [Header("2. Hiển thị Client")]

    [Tooltip(
        "Tốc độ nội suy vị trí trên Client về " +
        "tọa độ thực của Server.\n" +
        "Mặc định: 16.\n" +
        "Giá trị cao bám sát Server nhanh hơn.\n" +
        "Không thay đổi vị trí do Server quản lý."
    )]
    [SerializeField]
    private float clientPositionInterpolation = 16f;

    [Header("3. Kiểm thử Spawn")]

    [Tooltip(
        "Khoảng cách giữa vị trí Spawn thử nghiệm " +
        "của các Player trên Dedicated Server.\n" +
        "Mặc định: 2.5 Unity Unit.\n" +
        "Chỉ dùng khi Player chưa có vị trí được lưu."
    )]
    [SerializeField]
    private float testSpawnSpacing = 2.5f;

    [Header("4. Khôi phục phiên kiểm thử")]

    [Tooltip(
        "Bật log Console khi Server nhận mã phiên, " +
        "lưu hoặc khôi phục vị trí và Inventory.\n" +
        "Chỉ phục vụ kiểm thử Online."
    )]
    [SerializeField]
    private bool logReconnectState = true;

    private readonly NetworkVariable<Vector3>
        authoritativePosition =
            new NetworkVariable<Vector3>(
                Vector3.zero,
                NetworkVariableReadPermission.Everyone,
                NetworkVariableWritePermission.Server
            );

    private readonly NetworkVariable<Vector3>
        authoritativeMovement =
            new NetworkVariable<Vector3>(
                Vector3.zero,
                NetworkVariableReadPermission.Everyone,
                NetworkVariableWritePermission.Server
            );

    private readonly NetworkVariable<Vector3>
        authoritativeAim =
            new NetworkVariable<Vector3>(
                Vector3.back,
                NetworkVariableReadPermission.Everyone,
                NetworkVariableWritePermission.Server
            );

    private readonly NetworkVariable<bool> authoritativeDash =
        new NetworkVariable<bool>(false, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);

    private ZimboPlayerMovement movement;
    private ZimboOnlinePlayerBuilder sleepBuilder;
    private CharacterController controller;
    private ZimboCameraFollow localCameraFollow;

    // Inventory nằm trên cùng Player Prefab.
    // Tự tìm Component, không cần gán Inspector.
    private ZimboOnlineInventory inventory;

    private Vector3 serverMove;
    private Vector3 serverAim = Vector3.back;
    private bool serverDash;
    private bool pendingDashRequest;
    private float dashUntil;
    private float nextDashAt;

    private Vector3 localMove;
    private Vector3 localAim = Vector3.back;

    private float lastServerInputTime;
    private float nextAllowedServerInputTime;
    private float nextClientSendTime;

    // Chỉ Server giữ mã phiên đã được chấp nhận.
    private string serverSessionToken;

    /// <summary>
    /// Mã phiên của Player trên Server (dùng làm khóa lưu
    /// chỉ số theo Player). Null trên Client hoặc khi chưa đăng ký.
    /// </summary>
    public string ServerSessionToken => serverSessionToken;

    /// <summary>
    /// Server đưa Player tới vị trí mới qua Spawn Director
    /// (chờ Chunk tải, tìm ô đi được). Dùng khi hồi sinh.
    /// </summary>
    public void RespawnAtServer(Vector3 requested)
    {
        if (!IsServer || !IsSpawned)
            return;

        ZimboOnlineWorldSpawnDirector.HoldPlayer(this);

        if (!ZimboOnlineWorldSpawnDirector.RequestPlacement(this, requested, true))
            RestoreServerPosition(requested);
    }

    private bool inventorySessionBound;

    private void Awake()
    {
        movement =
            GetComponent<ZimboPlayerMovement>();

        controller =
            GetComponent<CharacterController>();

        inventory =
            GetComponent<ZimboOnlineInventory>();
    }

    public override void OnNetworkSpawn()
    {
        serverMove = Vector3.zero;
        serverAim = Vector3.back;

        localMove = Vector3.zero;
        localAim = Vector3.back;

        serverSessionToken = null;
        inventorySessionBound = false;

        lastServerInputTime = Time.unscaledTime;
        nextAllowedServerInputTime = 0f;
        nextClientSendTime = 0f;
        serverDash = false;
        pendingDashRequest = false;
        dashUntil = 0f;
        nextDashAt = 0f;
        authoritativeDash.OnValueChanged += OnDashChanged;

        if (IsServer)
        {
            // Vị trí mặc định cho Player mới.
            int slot =
                (int)(OwnerClientId % 12UL);

            transform.position = new Vector3(
                slot * testSpawnSpacing,
                transform.position.y,
                0f
            );

            authoritativePosition.Value =
                transform.position;

            authoritativeMovement.Value =
                Vector3.zero;

            authoritativeAim.Value =
                Vector3.back;

            ZimboOnlineWorldSpawnDirector.HoldPlayer(this);
        }
        else
        {
            // Client chỉ nhận vị trí từ Server.
            if (controller)
                controller.enabled = false;

            transform.position =
                authoritativePosition.Value;
        }

        if (IsClient && IsOwner)
        {
            localCameraFollow =
                FindFirstObjectByType<ZimboCameraFollow>();

            if (localCameraFollow)
            {
                localCameraFollow.SetTarget(
                    transform,
                    true
                );
            }

            StartCoroutine(
                RegisterSessionAfterSpawn()
            );
        }
    }

    /// <summary>
    /// Gửi mã phiên sau khi toàn bộ NetworkBehaviour
    /// trên Player đã hoàn thành OnNetworkSpawn.
    /// </summary>
    private IEnumerator RegisterSessionAfterSpawn()
    {
        yield return null;

        if (!this ||
            !IsSpawned ||
            !IsClient ||
            !IsOwner)
        {
            yield break;
        }

        string token =
            GetOrCreateLocalSessionToken();

        if (string.IsNullOrEmpty(token))
            yield break;

        RegisterTestSessionRpc(token);
    }

    /// <summary>
    /// Chỉ lưu mã nhận diện phiên kiểm thử ở Client.
    /// Không lưu Inventory hoặc vị trí gameplay
    /// trong PlayerPrefs.
    /// </summary>
    private static string GetOrCreateLocalSessionToken()
    {
        string profile =
            ZimboNetcodeBootstrap.ActiveClientProfile;

        if (string.IsNullOrWhiteSpace(profile))
            profile = "client-1";

        string key =
            SessionPrefsPrefix + profile;

        // Vào từ Menu chính: mã người chơi cố định theo máy, không theo tên.
        // Đổi tên trong Settings chỉ đổi tên hiển thị, túi đồ và vị trí vẫn giữ.
        // Hồ sơ kiểm thử gõ tay (nhiều Client trên một máy) vẫn dùng mã riêng theo hồ sơ.
        bool menuProfile = profile == ZimboPlayerSettings.Profile;
        string stableKey = SessionPrefsPrefix + "#me" + ZimboPlayerSettings.IdentitySuffix;

        if (menuProfile)
        {
            string stable = PlayerPrefs.GetString(stableKey, string.Empty);

            if (IsValidSessionToken(stable))
                return stable;
        }

        string token = PlayerPrefs.GetString(
            key,
            string.Empty
        );

        if (!IsValidSessionToken(token))
            token = Guid.NewGuid().ToString("N");

        PlayerPrefs.SetString(menuProfile ? stableKey : key, token);
        PlayerPrefs.Save();

        return token;
    }

    private static bool IsValidSessionToken(string token)
    {
        return !string.IsNullOrEmpty(token) &&
               Guid.TryParseExact(
                   token,
                   "N",
                   out _
               );
    }

    /// <summary>
    /// Server đăng ký phiên và khôi phục dữ liệu Player.
    ///
    /// Chỉ Owner được gửi mã phiên.
    /// Không cho hai Player đang Spawn cùng sử dụng
    /// một Session Token.
    ///
    /// Inventory phải khôi phục thành công trước
    /// khi Player được đưa vào World.
    /// </summary>
    [Rpc(SendTo.Server)]
    private void RegisterTestSessionRpc(
        string token,
        RpcParams rpcParams = default)
    {
        if (!IsServer ||
            !IsSpawned ||
            rpcParams.Receive.SenderClientId !=
                OwnerClientId ||
            !IsValidSessionToken(token))
        {
            return;
        }

        if (!string.IsNullOrEmpty(serverSessionToken))
            return;

        ZimboWorldSaveSystem saveSystem =
            ZimboWorldSaveSystem.Instance;

        string worldId = saveSystem
            ? saveSystem.WorldId
            : string.Empty;

        ZimboOnlineWorldPlayerPositionStore positionStore =
            ZimboOnlineWorldPlayerPositionStore.Instance;

        if (!reconnectStates.TryGetValue(
            token,
            out ReconnectState state))
        {
            state = new ReconnectState
            {
                WorldId = worldId,
                HasPosition = false,
                LastPosition = Vector3.zero,
                ActivePlayer = null
            };

            reconnectStates.Add(token, state);
        }

        // Bảo vệ Session không bị sử dụng đồng thời.
        if (state.ActivePlayer &&
            state.ActivePlayer != this &&
            state.ActivePlayer.IsSpawned)
        {
            Debug.LogWarning(
                "[Zimbo Online Reconnect] " +
                "Session đang được Player khác sử dụng.",
                this
            );

            return;
        }

        // Khôi phục Inventory trước khi hoàn tất Session.
        // Nếu Save bị lỗi, giữ Player ở trạng thái chờ.
        // Không tạo Inventory mới để ghi đè dữ liệu cũ.
        if (!TryBindInventorySession(token))
            return;

        bool sameWorld = string.Equals(
            state.WorldId,
            worldId,
            StringComparison.Ordinal
        );

        bool restore =
            sameWorld &&
            state.HasPosition &&
            IsFinite(state.LastPosition);

        Vector3 restorePosition =
            state.LastPosition;

        // Ưu tiên vị trí runtime, sau đó là World Save.
        if (!restore &&
            positionStore &&
            positionStore.TryGetServerPosition(
                token,
                out Vector3 diskPosition))
        {
            restore = true;
            restorePosition = diskPosition;
        }

        serverSessionToken = token;

        state.WorldId = worldId;
        state.ActivePlayer = this;
        state.HasPosition = restore;
        state.LastPosition = restorePosition;

        bool handled =
            ZimboOnlineWorldSpawnDirector.RequestPlacement(
                this,
                restore
                    ? restorePosition
                    : Vector3.zero,
                restore
            );

        if (!handled && restore)
        {
            // Giữ tương thích với Scene kiểm thử
            // chưa sử dụng hệ thống World Chunk.
            RestoreServerPosition(restorePosition);
        }

        if (logReconnectState)
        {
            Debug.Log(
                "[Zimbo Online Reconnect] Client " +
                OwnerClientId +
                (restore
                    ? " khôi phục trong World "
                    : " Spawn mới trong World ") +
                worldId +
                " | InventoryReady=" +
                inventorySessionBound,
                this
            );
        }
    }

    /// <summary>
    /// Liên kết Inventory với Session Token
    /// do PlayerBridge quản lý trên Server.
    /// Không tạo một RPC nhận diện riêng cho Inventory.
    /// </summary>
    private bool TryBindInventorySession(string token)
    {
        if (!IsServer || !IsSpawned)
            return false;

        // Giữ tương thích với các Scene kiểm thử
        // cũ chưa được gắn Inventory.
        if (!inventory)
            return true;

        if (!inventory.Database ||
            !inventory.Database.IsValid)
        {
            Debug.LogError(
                "[Zimbo Online Reconnect] " +
                "Inventory Database không hợp lệ.",
                this
            );

            return false;
        }

        ZimboOnlineWorldPlayerInventoryStore store =
            ZimboOnlineWorldPlayerInventoryStore.Instance;

        if (!store)
        {
            Debug.LogError(
                "[Zimbo Online Reconnect] " +
                "Thiếu ZimboOnlineWorldPlayerInventoryStore.",
                this
            );

            return false;
        }

        if (!store.BindPlayer(token, inventory))
        {
            Debug.LogError(
                "[Zimbo Online Reconnect] " +
                "Không thể khôi phục Inventory. " +
                "Dừng đăng ký Session để bảo vệ Save.",
                this
            );

            return false;
        }

        inventorySessionBound = true;

        return true;
    }

    /// <summary>
    /// Kết thúc liên kết Inventory khi Player Despawn.
    /// Store giữ dữ liệu gần nhất để lần reconnect
    /// sau có thể khôi phục đúng trạng thái.
    /// </summary>
    private void UnbindInventorySession()
    {
        if (!inventorySessionBound ||
            string.IsNullOrEmpty(serverSessionToken))
        {
            return;
        }

        ZimboOnlineWorldPlayerInventoryStore store =
            ZimboOnlineWorldPlayerInventoryStore.Instance;

        if (store && inventory)
        {
            store.UnbindPlayer(
                serverSessionToken,
                inventory
            );
        }

        inventorySessionBound = false;

        if (inventory)
        {
            inventory.ClearPersistenceReadyServer();
        }
    }

    /// <summary>
    /// Server khôi phục vị trí đã lưu.
    /// Tạm tắt CharacterController khi dịch chuyển
    /// để tránh giữ trạng thái va chạm cũ.
    /// </summary>
    /// <summary>Admin: dịch chuyển Player tới vị trí (Server quyết định, mọi máy đặt thẳng).</summary>
    public bool TeleportServer(Vector3 position)
    {
        if (!IsServer || !IsSpawned)
            return false;

        RestoreServerPosition(position);
        return true;
    }

    private void RestoreServerPosition(Vector3 position)
    {
        if (!IsServer || !IsSpawned)
            return;

        bool controllerWasEnabled =
            controller && controller.enabled;

        if (controllerWasEnabled)
            controller.enabled = false;

        transform.position = position;

        if (controllerWasEnabled)
            controller.enabled = true;

        serverMove = Vector3.zero;

        lastServerInputTime =
            Time.unscaledTime;

        authoritativePosition.Value =
            transform.position;

        authoritativeMovement.Value =
            Vector3.zero;
    }

    private void Update()
    {
        if (!IsSpawned)
            return;

        if (!sleepBuilder)
            sleepBuilder = GetComponent<ZimboOnlinePlayerBuilder>();

        bool asleep = sleepBuilder && sleepBuilder.IsSleeping;

        if (IsClient && IsOwner)
        {
            ReadLocalControls(
                out localMove,
                out localAim
            );

            // Đang ngủ: nằm yên, không di chuyển/lướt/xoay theo chuột.
            if (asleep)
            {
                localMove = Vector3.zero;
            }

            if (!asleep && Keyboard.current != null && Keyboard.current.leftShiftKey.wasPressedThisFrame)
                pendingDashRequest = true;

            if (Time.unscaledTime >= nextClientSendTime)
            {
                nextClientSendTime =
                    Time.unscaledTime +
                    1f / Mathf.Max(
                        1f,
                        inputSendRate
                    );

                SubmitPlayerInputRpc(
                    localMove,
                    localAim,
                    pendingDashRequest
                );

                pendingDashRequest = false;
            }
        }

        if (IsServer)
        {
            if (Time.unscaledTime -
                lastServerInputTime >
                inputTimeoutSeconds)
            {
                serverMove = Vector3.zero;
            }

            if (asleep)
            {
                serverMove = Vector3.zero;
                serverDash = false;
            }

            if (movement)
            {
                movement.SetAuthoritativeNetworkInput(
                    serverMove,
                    serverAim,
                    serverDash
                );
            }
        }
        else
        {
            Vector3 displayMove = IsOwner
                ? localMove
                : authoritativeMovement.Value;

            Vector3 displayAim = IsOwner
                ? localAim
                : authoritativeAim.Value;

            if (movement)
            {
                movement.SetClientNetworkVisualInput(
                    displayMove,
                    displayAim,
                    authoritativeDash.Value
                );
            }

            float interpolation =
                1f - Mathf.Exp(
                    -Mathf.Max(
                        0.1f,
                        clientPositionInterpolation
                    ) * Time.deltaTime
                );

            // Dịch chuyển xa (hồi sinh): đặt thẳng, không trượt.
            if ((authoritativePosition.Value - transform.position).sqrMagnitude > 100f)
            {
                transform.position = authoritativePosition.Value;
            }
            else
            {
                transform.position = Vector3.Lerp(
                    transform.position,
                    authoritativePosition.Value,
                    interpolation
                );
            }
        }
    }

    private void OnDashChanged(bool previous, bool current)
    {
        if (current && movement)
            movement.PlayDashEffect();
    }

    private void LateUpdate()
    {
        if (!IsSpawned || !IsServer)
            return;

        authoritativePosition.Value =
            transform.position;

        authoritativeMovement.Value =
            serverMove;

        authoritativeDash.Value = serverDash;

        authoritativeAim.Value =
            serverAim;

        // Không ghi vị trí khi Chunk chưa sẵn sàng.
        if (!ZimboOnlineWorldSpawnDirector.IsWaiting(this) &&
            !string.IsNullOrEmpty(serverSessionToken) &&
            reconnectStates.TryGetValue(
                serverSessionToken,
                out ReconnectState state) &&
            state.ActivePlayer == this)
        {
            state.LastPosition =
                transform.position;

            state.HasPosition = true;

            state.WorldId =
                ZimboWorldSaveSystem.Instance
                    ? ZimboWorldSaveSystem.Instance.WorldId
                    : string.Empty;

            if (ZimboOnlineWorldPlayerPositionStore.Instance)
            {
                ZimboOnlineWorldPlayerPositionStore.Instance
                    .RecordServerPosition(
                        serverSessionToken,
                        transform.position
                    );
            }
        }
    }

    /// <summary>
    /// Chỉ Owner được gửi Input tới Server.
    /// Không nhận tọa độ hoặc tốc độ tùy ý.
    /// </summary>
    [Rpc(SendTo.Server)]
    private void SubmitPlayerInputRpc(
        Vector3 requestedMove,
        Vector3 requestedAim,
        bool requestDash,
        RpcParams rpcParams = default)
    {
        if (!IsServer || !IsSpawned)
            return;

        if (rpcParams.Receive.SenderClientId !=
            OwnerClientId)
        {
            return;
        }

        float now = Time.unscaledTime;

        if (now < nextAllowedServerInputTime)
            return;

        nextAllowedServerInputTime =
            now +
            1f / Mathf.Max(
                1f,
                maxAcceptedInputsPerSecond
            );

        if (!IsFinite(requestedMove) ||
            !IsFinite(requestedAim))
        {
            return;
        }

        requestedMove.y = 0f;
        requestedAim.y = 0f;

        serverMove = Vector3.ClampMagnitude(
            requestedMove,
            1f
        );

        if (requestDash && serverMove.sqrMagnitude > 0.01f && now >= nextDashAt)
        {
            dashUntil = now + 0.18f;
            ZimboOnlinePlayerProgression progression =
                GetComponent<ZimboOnlinePlayerProgression>();
            float cooldownMultiplier = progression
                ? progression.DashCooldownMultiplier
                : 1f;
            nextDashAt = now + 2.5f * Mathf.Clamp(cooldownMultiplier, 0.25f, 1f);
        }
        serverDash = now < dashUntil;

        if (requestedAim.sqrMagnitude > 0.0001f)
            serverAim = requestedAim.normalized;

        lastServerInputTime = now;
    }

    private static bool IsFinite(Vector3 value)
    {
        return
            !float.IsNaN(value.x) &&
            !float.IsNaN(value.y) &&
            !float.IsNaN(value.z) &&
            !float.IsInfinity(value.x) &&
            !float.IsInfinity(value.y) &&
            !float.IsInfinity(value.z);
    }

    private static Vector3 ReadKeyboardMovement()
    {
        Keyboard keyboard = Keyboard.current;

        if (keyboard == null)
            return Vector3.zero;

        // Menu/Pause/Settings đang mở: không di chuyển.
        if (ZimboInputBindings.GameplayInputBlocked)
            return Vector3.zero;

        float horizontal = 0f;
        float vertical = 0f;

        // Phím đọc từ Settings (gán lại được).
        if (ZimboInputBindings.IsPressed(ZimboInputAction.MoveLeft))
            horizontal -= 1f;

        if (ZimboInputBindings.IsPressed(ZimboInputAction.MoveRight))
            horizontal += 1f;

        if (ZimboInputBindings.IsPressed(ZimboInputAction.MoveUp))
            vertical += 1f;

        if (ZimboInputBindings.IsPressed(ZimboInputAction.MoveDown))
            vertical -= 1f;

        Camera camera = Camera.main;

        Vector3 right = camera
            ? camera.transform.right
            : Vector3.right;

        Vector3 forward = camera
            ? camera.transform.forward
            : Vector3.forward;

        right.y = 0f;
        forward.y = 0f;

        if (right.sqrMagnitude < 0.0001f)
            right = Vector3.right;

        if (forward.sqrMagnitude < 0.0001f)
            forward = Vector3.forward;

        right.Normalize();
        forward.Normalize();

        Vector3 worldMovement =
            right * horizontal +
            forward * vertical;

        return Vector3.ClampMagnitude(
            worldMovement,
            1f
        );
    }

    private void ReadLocalControls(
        out Vector3 worldMovement,
        out Vector3 worldAim)
    {
        worldMovement =
            ReadKeyboardMovement();

        worldAim = localAim;

        Camera camera = Camera.main;

        if (!camera || Mouse.current == null)
            return;

        Vector2 mousePosition =
            Mouse.current.position.ReadValue();

        Ray ray =
            camera.ScreenPointToRay(
                mousePosition
            );

        Plane plane = new Plane(
            Vector3.up,
            transform.position
        );

        if (!plane.Raycast(ray, out float distance) ||
            distance < 0f)
        {
            return;
        }

        Vector3 hitPoint =
            ray.GetPoint(distance);

        Vector3 direction =
            hitPoint - transform.position;

        direction.y = 0f;

        if (direction.sqrMagnitude > 0.0001f)
            worldAim = direction.normalized;
    }

    /// <summary>
    /// Lưu trạng thái Player khi ngắt kết nối.
    ///
    /// Ghi vị trí cuối trước khi Inventory Store
    /// yêu cầu WorldSave ghi dữ liệu.
    ///
    /// Không Destroy Inventory UI của Canvas cha.
    /// </summary>
    public override void OnNetworkDespawn()
    {
        authoritativeDash.OnValueChanged -= OnDashChanged;
        if (IsServer &&
            !string.IsNullOrEmpty(serverSessionToken) &&
            reconnectStates.TryGetValue(
                serverSessionToken,
                out ReconnectState state) &&
            state.ActivePlayer == this)
        {
            if (!ZimboOnlineWorldSpawnDirector.IsWaiting(this))
            {
                state.LastPosition =
                    transform.position;

                state.HasPosition = true;

                if (ZimboOnlineWorldPlayerPositionStore.Instance)
                {
                    ZimboOnlineWorldPlayerPositionStore.Instance
                        .RecordServerPosition(
                            serverSessionToken,
                            transform.position
                        );
                }
            }

            // Inventory Store đã giữ Snapshot mới nhất
            // từ những thao tác Inventory hoàn chỉnh.
            UnbindInventorySession();

            state.ActivePlayer = null;

            if (ZimboOnlineWorldPlayerPositionStore.Instance)
            {
                ZimboOnlineWorldPlayerPositionStore.Instance
                    .SaveDisconnect();
            }

            if (logReconnectState)
            {
                Debug.Log(
                    "[Zimbo Online Reconnect] " +
                    "Đã kết thúc phiên Player " +
                    OwnerClientId +
                    " | Position=" +
                    state.LastPosition,
                    this
                );
            }
        }

        // Dọn Session cả khi trạng thái vị trí
        // không còn tồn tại trong bộ nhớ.
        UnbindInventorySession();

        ZimboOnlineWorldSpawnDirector.ForgetPlayer(this);

        serverSessionToken = null;

        serverMove = Vector3.zero;
        localMove = Vector3.zero;

        if (IsClient &&
            IsOwner &&
            localCameraFollow)
        {
            localCameraFollow.SetTarget(
                null,
                false
            );
        }

        localCameraFollow = null;

        if (!IsServer)
        {
            if (controller)
                controller.enabled = false;

            if (movement)
                movement.enabled = false;
        }

        // NGO 2.14 sử dụng InScenePlaced.
        // Chỉ dọn Player Prefab được Spawn động.
        if (NetworkObject &&
            !NetworkObject.InScenePlaced)
        {
            StartCoroutine(
                CleanupRuntimePlayerAfterDespawn()
            );
        }
    }

    /// <summary>
    /// Dọn Player runtime cũ sau Despawn.
    /// Không hủy Player mới nếu đã được Spawn lại.
    /// </summary>
    private IEnumerator CleanupRuntimePlayerAfterDespawn()
    {
        yield return null;

        if (!this || IsSpawned)
            yield break;

        if (NetworkObject &&
            NetworkObject.InScenePlaced)
        {
            yield break;
        }

        Destroy(gameObject);
    }

    private void OnValidate()
    {
        inputSendRate =
            Mathf.Max(1f, inputSendRate);

        maxAcceptedInputsPerSecond =
            Mathf.Max(
                1f,
                maxAcceptedInputsPerSecond
            );

        inputTimeoutSeconds =
            Mathf.Max(
                0.05f,
                inputTimeoutSeconds
            );

        clientPositionInterpolation =
            Mathf.Max(
                0.1f,
                clientPositionInterpolation
            );

        testSpawnSpacing =
            Mathf.Max(
                0f,
                testSpawnSpacing
            );
    }
}
