
using UnityEngine;
using UnityEngine.InputSystem;
using Unity.Netcode;

/// <summary>
/// Di chuyển Player theo mô hình Server Authoritative.
///
/// Client:
/// - Đọc bàn phím.
/// - Gửi hướng di chuyển.
/// - Nhận và hiển thị vị trí Server xác nhận.
///
/// Server:
/// - Xác minh quyền điều khiển.
/// - Giới hạn input và tần suất nhận.
/// - Tính di chuyển bằng CharacterController.
/// - Công bố vị trí chính thức.
///
/// Không tin vị trí hoặc tốc độ do Client tự gửi.
/// </summary>
[DisallowMultipleComponent]
[RequireComponent(typeof(NetworkObject))]
[RequireComponent(typeof(CharacterController))]
public sealed class ZimboOnlinePlayerMotor : NetworkBehaviour
{
    /// <summary>True while the server has placed this player in a bed.</summary>
    public bool IsSleeping => sleeping.Value;

    /// <summary>Owner: xin rời giường (bấm E lần nữa).</summary>
    public void RequestWakeFromBed()
    {
        if (IsOwner && IsSpawned && sleeping.Value)
            RequestWakeFromBedRpc();
    }

    [Header("1. Di chuyển Server")]

    [SerializeField]
    [Tooltip(
        "Tốc độ di chuyển chính thức. " +
        "Chỉ Server dùng thông số này để di chuyển."
    )]
    private float serverMoveSpeed = 4f;

    [SerializeField]
    [Tooltip(
        "Thời gian tối đa Server giữ input cũ. " +
        "Nếu Client không gửi thêm input, " +
        "Player sẽ dừng."
    )]
    private float inputTimeoutSeconds = 0.25f;

    [SerializeField]
    [Tooltip(
        "Tần suất tối đa Server chấp nhận " +
        "lệnh di chuyển từ một Client mỗi giây."
    )]
    private float maxAcceptedInputsPerSecond = 30f;

    [Header("2. Client")]

    [SerializeField]
    [Tooltip(
        "Số lần Client gửi hướng di chuyển mỗi giây."
    )]
    private float inputSendRate = 20f;

    [SerializeField]
    [Tooltip(
        "Tốc độ nội suy vị trí Client nhận từ Server. " +
        "Giá trị lớn giúp bám sát vị trí Server hơn."
    )]
    private float clientInterpolation = 14f;

    [Header("3. Kiểm thử")]

    [SerializeField]
    [Tooltip(
        "Tách vị trí spawn của các Player kiểm thử. " +
        "Không phải hệ thống Spawn chính thức."
    )]
    private float testSpawnSpacing = 2f;

    private readonly NetworkVariable<Vector3> serverPosition =
        new NetworkVariable<Vector3>(
            Vector3.zero,
            NetworkVariableReadPermission.Everyone,
            NetworkVariableWritePermission.Server
        );

    private readonly NetworkVariable<bool> sleeping =
        new NetworkVariable<bool>(false,
            NetworkVariableReadPermission.Everyone,
            NetworkVariableWritePermission.Server);

    private CharacterController controller;

    private Vector2 currentServerInput;

    private float lastInputAt;
    private float nextAllowedServerInputAt;
    private float nextClientSendAt;

    private void Awake()
    {
        controller = GetComponent<CharacterController>();
    }

    public override void OnNetworkSpawn()
    {
        currentServerInput = Vector2.zero;
        lastInputAt = Time.time;
        nextAllowedServerInputAt = 0f;
        nextClientSendAt = 0f;

        if (IsServer)
        {
            // Chỉ sử dụng cho Scene kiểm thử.
            // Việc chọn vị trí Spawn thật sẽ do
            // hệ thống World Spawn của Server xử lý.
            int slot = (int)(OwnerClientId % 10UL);

            transform.position = new Vector3(
                slot * testSpawnSpacing,
                transform.position.y,
                0f
            );

            serverPosition.Value = transform.position;
        }
        else
        {
            // Client không được tự xử lý va chạm
            // hoặc điều khiển vị trí chính thức.
            if (controller)
                controller.enabled = false;

            transform.position = serverPosition.Value;
        }
    }

    private void Update()
    {
        if (!IsSpawned)
            return;

        if (IsClient && IsOwner)
        {
            SendLocalInput();
        }

        if (!IsServer)
        {
            ApplyServerPosition();
        }
    }

    private void SendLocalInput()
    {
        if (Time.time < nextClientSendAt)
            return;

        nextClientSendAt =
            Time.time + 1f / Mathf.Max(1f, inputSendRate);

        Vector2 input = ReadMovementInput();

        // Đang ngủ: nằm yên, không gửi di chuyển. Rời giường bằng phím E (ZimboOnlineItemPickup).
        if (sleeping.Value)
            return;

        // Chỉ gửi ý định di chuyển.
        // Không gửi position hoặc moveSpeed.
        SubmitMovementRpc(input);
    }

    private static Vector2 ReadMovementInput()
    {
        Keyboard keyboard = Keyboard.current;

        if (keyboard == null)
            return Vector2.zero;

        // Menu/Pause/Settings đang mở: không di chuyển.
        if (ZimboInputBindings.GameplayInputBlocked)
            return Vector2.zero;

        float horizontal = 0f;
        float vertical = 0f;

        // Phím đọc từ Settings (gán lại được).
        if (ZimboInputBindings.IsPressed(ZimboInputAction.MoveLeft))
            horizontal -= 1f;

        if (ZimboInputBindings.IsPressed(ZimboInputAction.MoveRight))
            horizontal += 1f;

        if (ZimboInputBindings.IsPressed(ZimboInputAction.MoveDown))
            vertical -= 1f;

        if (ZimboInputBindings.IsPressed(ZimboInputAction.MoveUp))
            vertical += 1f;

        return Vector2.ClampMagnitude(
            new Vector2(horizontal, vertical),
            1f
        );
    }

    [Rpc(SendTo.Server)]
    private void SubmitMovementRpc(
        Vector2 input,
        RpcParams rpcParams = default)
    {
        if (!IsServer || !IsSpawned || sleeping.Value)
            return;

        // Không chấp nhận lệnh điều khiển
        // thực thể không thuộc kết nối gửi.
        if (rpcParams.Receive.SenderClientId != OwnerClientId)
            return;

        if (Time.time < nextAllowedServerInputAt)
            return;

        nextAllowedServerInputAt =
            Time.time +
            1f / Mathf.Max(1f, maxAcceptedInputsPerSecond);

        // Loại giá trị không hợp lệ có thể
        // làm hỏng kết quả mô phỏng vị trí.
        if (float.IsNaN(input.x) ||
            float.IsNaN(input.y) ||
            float.IsInfinity(input.x) ||
            float.IsInfinity(input.y))
        {
            return;
        }

        currentServerInput =
            Vector2.ClampMagnitude(input, 1f);

        lastInputAt = Time.time;
    }

    [Rpc(SendTo.Server)]
    private void RequestWakeFromBedRpc(RpcParams rpcParams = default)
    {
        if (!IsServer || !IsSpawned ||
            rpcParams.Receive.SenderClientId != OwnerClientId ||
            !sleeping.Value)
            return;

        ZimboOnlinePlayerBuilder builder = GetComponent<ZimboOnlinePlayerBuilder>();
        if (builder)
            builder.WakeFromSleepServer();
    }

    private void FixedUpdate()
    {
        if (!IsSpawned || !IsServer || sleeping.Value)
            return;

        if (!controller || !controller.enabled)
            return;

        Vector2 movementInput = currentServerInput;

        if (Time.time - lastInputAt > inputTimeoutSeconds)
        {
            movementInput = Vector2.zero;
            currentServerInput = Vector2.zero;
        }

        Vector3 movement = new Vector3(
            movementInput.x,
            0f,
            movementInput.y
        );

        // Chỉ Server tính vận tốc và va chạm.
        Vector3 displacement =
            movement *
            Mathf.Max(0f, serverMoveSpeed) *
            Time.fixedDeltaTime;

        controller.Move(displacement);

        // NetworkVariable chỉ cho Server ghi.
        // Client nhận trạng thái này để hiển thị.
        serverPosition.Value = transform.position;
    }

    public void SetSleepingServer(bool value)
    {
        if (!IsServer || !IsSpawned)
            return;
        sleeping.Value = value;
        currentServerInput = Vector2.zero;
        lastInputAt = Time.time;
        serverPosition.Value = transform.position;
    }

    private void ApplyServerPosition()
    {
        Vector3 target = serverPosition.Value;

        float factor = 1f - Mathf.Exp(
            -Mathf.Max(0.1f, clientInterpolation) *
            Time.deltaTime
        );

        transform.position = Vector3.Lerp(
            transform.position,
            target,
            factor
        );
    }

    public override void OnNetworkDespawn()
    {
        currentServerInput = Vector2.zero;

        if (controller && !controller.enabled)
            controller.enabled = true;
    }

    private void OnValidate()
    {
        serverMoveSpeed =
            Mathf.Max(0f, serverMoveSpeed);

        inputTimeoutSeconds =
            Mathf.Max(0.05f, inputTimeoutSeconds);

        maxAcceptedInputsPerSecond =
            Mathf.Max(1f, maxAcceptedInputsPerSecond);

        inputSendRate =
            Mathf.Max(1f, inputSendRate);

        clientInterpolation =
            Mathf.Max(0.1f, clientInterpolation);

        testSpawnSpacing =
            Mathf.Max(0f, testSpawnSpacing);
    }
}
