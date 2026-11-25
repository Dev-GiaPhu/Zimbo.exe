
using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using Unity.Netcode;

/// <summary>
/// Đồng bộ di chuyển và hướng ngắm Player Online.
///
/// Client chỉ gửi input.
/// Server quyết định vị trí thực.
/// Client nội suy vị trí và hiển thị animation.
///
/// Khôi phục vị trí khi Client kết nối lại:
/// - Client giữ mã phiên kiểm thử trong PlayerPrefs.
/// - Server ghi nhớ vị trí thực của Player.
/// - Khi reconnect, Server khôi phục vị trí tương ứng.
/// - Client không được gửi tọa độ để tự dịch chuyển.
///
/// Bộ nhớ vị trí chỉ tồn tại khi Server còn chạy.
/// Chưa thay thế hệ thống tài khoản và WorldSave.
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
        "Dùng để hạn chế gửi input quá thường xuyên.\n" +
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
        "Chỉ dùng khi Player chưa có vị trí được lưu.\n" +
        "Sau này thay bằng hệ Spawn World thật."
    )]
    [SerializeField]
    private float testSpawnSpacing = 2.5f;

    [Header("4. Khôi phục phiên kiểm thử")]

    [Tooltip(
        "Bật log Console khi Server nhận mã phiên, " +
        "lưu vị trí trước khi disconnect hoặc " +
        "khôi phục vị trí Player.\n" +
        "Chỉ phục vụ kiểm thử Online.\n" +
        "Tắt khi không cần theo dõi."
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

    private ZimboPlayerMovement movement;
    private CharacterController controller;
    private ZimboCameraFollow localCameraFollow;

    private Vector3 serverMove;
    private Vector3 serverAim = Vector3.back;

    private Vector3 localMove;
    private Vector3 localAim = Vector3.back;

    private float lastServerInputTime;
    private float nextAllowedServerInputTime;
    private float nextClientSendTime;

    // Chỉ Server lưu mã phiên đã xác nhận.
    private string serverSessionToken;

    private void Awake()
    {
        movement = GetComponent<ZimboPlayerMovement>();
        controller = GetComponent<CharacterController>();
    }

    public override void OnNetworkSpawn()
    {
        serverMove = Vector3.zero;
        serverAim = Vector3.back;

        localMove = Vector3.zero;
        localAim = Vector3.back;

        serverSessionToken = null;

        lastServerInputTime = Time.unscaledTime;
        nextAllowedServerInputTime = 0f;
        nextClientSendTime = 0f;

        if (IsServer)
        {
            // Vị trí Spawn mặc định dành cho Player
            // chưa có bản ghi phiên kiểm thử trên Server.
            int slot = (int)(OwnerClientId % 12UL);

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
        }
        else
        {
            // Client không chạy CharacterController.
            // Vị trí được cung cấp bởi Server.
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

            StartCoroutine(RegisterSessionAfterSpawn());
        }
    }

    /// <summary>
    /// Gửi mã phiên sau khi NetworkObject Spawn hoàn chỉnh.
    /// Không gửi vị trí Player từ Client.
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

        string token = GetOrCreateLocalSessionToken();

        if (string.IsNullOrEmpty(token))
            yield break;

        RegisterTestSessionRpc(token);
    }

    private static string GetOrCreateLocalSessionToken()
    {
        string profile =
            ZimboNetcodeBootstrap.ActiveClientProfile;

        if (string.IsNullOrWhiteSpace(profile))
            profile = "client-1";

        string key = SessionPrefsPrefix + profile;

        string token = PlayerPrefs.GetString(
            key,
            string.Empty
        );

        if (IsValidSessionToken(token))
            return token;

        token = Guid.NewGuid().ToString("N");

        PlayerPrefs.SetString(key, token);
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
    /// Server đăng ký phiên Player và tìm vị trí cũ.
    ///
    /// Chỉ Owner được gửi yêu cầu.
    /// Client không cung cấp tọa độ hoặc trạng thái gameplay.
    ///
    /// Mã phiên chỉ dùng cho kiểm thử.
    /// Không phải tài khoản được xác thực.
    /// </summary>
    [Rpc(SendTo.Server)]
    private void RegisterTestSessionRpc(
        string token,
        RpcParams rpcParams = default)
    {
        if (!IsServer ||
            !IsSpawned ||
            rpcParams.Receive.SenderClientId != OwnerClientId ||
            !IsValidSessionToken(token))
        {
            return;
        }

        // Không cho một Player đổi mã phiên liên tục
        // trong khi đang kết nối.
        if (!string.IsNullOrEmpty(serverSessionToken))
            return;

        if (reconnectStates.TryGetValue(
            token,
            out ReconnectState state))
        {
            // Một mã phiên không được có hai Player
            // đang Spawn cùng lúc.
            if (state.ActivePlayer &&
                state.ActivePlayer != this &&
                state.ActivePlayer.IsSpawned)
            {
                Debug.LogWarning(
                    "[Zimbo Online Reconnect] " +
                    "Mã phiên đang được Client khác sử dụng. " +
                    "Chọn hồ sơ Client khác.",
                    this
                );

                return;
            }

            serverSessionToken = token;
            state.ActivePlayer = this;

            if (state.HasPosition &&
                IsFinite(state.LastPosition))
            {
                RestoreServerPosition(
                    state.LastPosition
                );

                if (logReconnectState)
                {
                    Debug.Log(
                        "[Zimbo Online Reconnect] " +
                        "Khôi phục vị trí Player " +
                        OwnerClientId + ": " +
                        state.LastPosition,
                        this
                    );
                }
            }
        }
        else
        {
            // Player mới: lưu vị trí do Server xác định.
            state = new ReconnectState
            {
                LastPosition = transform.position,
                HasPosition = true,
                ActivePlayer = this
            };

            reconnectStates.Add(token, state);
            serverSessionToken = token;

            if (logReconnectState)
            {
                Debug.Log(
                    "[Zimbo Online Reconnect] " +
                    "Đăng ký Player mới " +
                    OwnerClientId,
                    this
                );
            }
        }
    }

    /// <summary>
    /// Chỉ Server khôi phục vị trí đã được lưu.
    /// Tắt CharacterController tạm thời khi dịch chuyển
    /// để không mang trạng thái va chạm từ tọa độ cũ.
    /// </summary>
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

        if (IsClient && IsOwner)
        {
            ReadLocalControls(
                out localMove,
                out localAim
            );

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
                    localAim
                );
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

            if (movement)
            {
                movement.SetAuthoritativeNetworkInput(
                    serverMove,
                    serverAim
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
                    displayAim
                );
            }

            float interpolation =
                1f - Mathf.Exp(
                    -Mathf.Max(
                        0.1f,
                        clientPositionInterpolation
                    ) * Time.deltaTime
                );

            transform.position = Vector3.Lerp(
                transform.position,
                authoritativePosition.Value,
                interpolation
            );
        }
    }

    private void LateUpdate()
    {
        if (!IsSpawned || !IsServer)
            return;

        authoritativePosition.Value =
            transform.position;

        authoritativeMovement.Value =
            serverMove;

        authoritativeAim.Value =
            serverAim;

        // Chỉ lưu vị trí do Server xử lý.
        if (!string.IsNullOrEmpty(serverSessionToken) &&
            reconnectStates.TryGetValue(
                serverSessionToken,
                out ReconnectState state) &&
            state.ActivePlayer == this)
        {
            state.LastPosition = transform.position;
            state.HasPosition = true;
        }
    }

    /// <summary>
    /// Chỉ Owner được gửi input tới Server.
    /// Không nhận tọa độ hoặc tốc độ di chuyển tùy ý.
    /// </summary>
    [Rpc(SendTo.Server)]
    private void SubmitPlayerInputRpc(
        Vector3 requestedMove,
        Vector3 requestedAim,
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

        float horizontal = 0f;
        float vertical = 0f;

        if (keyboard.aKey.isPressed ||
            keyboard.leftArrowKey.isPressed)
        {
            horizontal -= 1f;
        }

        if (keyboard.dKey.isPressed ||
            keyboard.rightArrowKey.isPressed)
        {
            horizontal += 1f;
        }

        if (keyboard.wKey.isPressed ||
            keyboard.upArrowKey.isPressed)
        {
            vertical += 1f;
        }

        if (keyboard.sKey.isPressed ||
            keyboard.downArrowKey.isPressed)
        {
            vertical -= 1f;
        }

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
        worldMovement = ReadKeyboardMovement();
        worldAim = localAim;

        Camera camera = Camera.main;

        if (!camera || Mouse.current == null)
            return;

        Vector2 mousePosition =
            Mouse.current.position.ReadValue();

        Ray ray =
            camera.ScreenPointToRay(mousePosition);

        Plane plane = new Plane(
            Vector3.up,
            transform.position
        );

        if (!plane.Raycast(ray, out float distance) ||
            distance < 0f)
        {
            return;
        }

        Vector3 hitPoint = ray.GetPoint(distance);

        Vector3 direction =
            hitPoint - transform.position;

        direction.y = 0f;

        if (direction.sqrMagnitude > 0.0001f)
            worldAim = direction.normalized;
    }

    /// <summary>
    /// NGO gọi khi Player không còn Spawn.
    /// Server chụp lại vị trí cuối trước khi Player bị hủy.
    ///
    /// Client cũ không được tiếp tục chạy Collider
    /// hoặc Movement sau khi Despawn.
    /// </summary>
    public override void OnNetworkDespawn()
    {
        if (IsServer &&
            !string.IsNullOrEmpty(serverSessionToken) &&
            reconnectStates.TryGetValue(
                serverSessionToken,
                out ReconnectState state) &&
            state.ActivePlayer == this)
        {
            state.LastPosition = transform.position;
            state.HasPosition = true;
            state.ActivePlayer = null;

            if (logReconnectState)
            {
                Debug.Log(
                    "[Zimbo Online Reconnect] " +
                    "Đã lưu vị trí Player " +
                    OwnerClientId + ": " +
                    state.LastPosition,
                    this
                );
            }
        }

        serverSessionToken = null;

        serverMove = Vector3.zero;
        localMove = Vector3.zero;

        if (IsClient && IsOwner && localCameraFollow)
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

        // NGO 2.14 sử dụng InScenePlaced
        // thay cho IsSceneObject đã obsolete.
        //
        // Chỉ dọn Player Prefab được Spawn động,
        // không tự hủy NetworkObject đặt sẵn trong Scene.
        if (NetworkObject &&
            !NetworkObject.InScenePlaced)
        {
            StartCoroutine(
                CleanupRuntimePlayerAfterDespawn()
            );
        }
    }

    /// <summary>
    /// Dọn Player runtime cũ nếu còn tồn tại sau Despawn.
    /// Không hủy Player mới đã Spawn lại.
    /// </summary>
    private IEnumerator CleanupRuntimePlayerAfterDespawn()
    {
        yield return null;

        if (!this || IsSpawned)
            yield break;

        // InScenePlaced là API thay thế trong NGO 2.14.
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
            Mathf.Max(0.05f, inputTimeoutSeconds);

        clientPositionInterpolation =
            Mathf.Max(
                0.1f,
                clientPositionInterpolation
            );

        testSpawnSpacing =
            Mathf.Max(0f, testSpawnSpacing);
    }
}
