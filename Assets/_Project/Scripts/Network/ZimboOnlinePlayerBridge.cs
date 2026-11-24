
using System.Collections;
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
/// Khi disconnect, không cho Player cũ
/// tiếp tục giữ Collider hoặc di chuyển.
/// </summary>
[DisallowMultipleComponent]
[RequireComponent(typeof(NetworkObject))]
[RequireComponent(typeof(CharacterController))]
[RequireComponent(typeof(ZimboPlayerMovement))]
[DefaultExecutionOrder(700)]
public sealed class ZimboOnlinePlayerBridge : NetworkBehaviour
{
    [Header("1. Gửi Input")]

    [Tooltip(
        "Số lần Client gửi hướng di chuyển và\n" +
        "hướng ngắm mỗi giây.\n" +
        "Mặc định 20. Giá trị nhỏ giảm lưu lượng mạng\n" +
        "nhưng có thể làm điều khiển chậm hơn."
    )]
    [SerializeField]
    private float inputSendRate = 20f;

    [Tooltip(
        "Số input tối đa Server chấp nhận mỗi giây\n" +
        "cho từng Player.\n" +
        "Mặc định 40. Dùng để giới hạn spam input.\n" +
        "Không ảnh hưởng tốc độ di chuyển gameplay."
    )]
    [SerializeField]
    private float maxAcceptedInputsPerSecond = 40f;

    [Tooltip(
        "Số giây Server chờ input mới trước khi\n" +
        "dừng chuyển động Player.\n" +
        "Mặc định 0.3 giây.\n" +
        "Không tự ngắt kết nối Client."
    )]
    [SerializeField]
    private float inputTimeoutSeconds = 0.3f;

    [Header("2. Hiển thị Client")]

    [Tooltip(
        "Tốc độ nội suy vị trí trên Client\n" +
        "về vị trí thực của Server.\n" +
        "Mặc định 16. Giá trị cao bám sát Server hơn.\n" +
        "Không thay đổi vị trí do Server quản lý."
    )]
    [SerializeField]
    private float clientPositionInterpolation = 16f;

    [Header("3. Kiểm thử Spawn")]

    [Tooltip(
        "Khoảng cách giữa vị trí Spawn thử nghiệm\n" +
        "của các Player trên Dedicated Server.\n" +
        "Mặc định 2.5 Unity Unit.\n" +
        "Sau này được thay bằng hệ Spawn World thật."
    )]
    [SerializeField]
    private float testSpawnSpacing = 2.5f;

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

        lastServerInputTime = Time.unscaledTime;
        nextAllowedServerInputTime = 0f;
        nextClientSendTime = 0f;

        if (IsServer)
        {
            // Server quyết định vị trí Spawn.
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
            // Client không được tự chạy CharacterController.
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
        }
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
                    1f / Mathf.Max(1f, inputSendRate);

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
    }

    /// <summary>
    /// Chỉ Owner gửi input tới Server.
    /// Không gửi tọa độ Player hoặc tốc độ tùy ý.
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
    ///
    /// Không bật lại CharacterController trên Client,
    /// vì Player cũ không còn quyền tương tác.
    ///
    /// Ngoài việc NGO tự Destroy Network Prefab,
    /// có một lượt dọn dự phòng nếu GameObject
    /// vẫn tồn tại sau Despawn.
    /// </summary>
    public override void OnNetworkDespawn()
    {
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

        // Chỉ dùng cho Player Prefab tạo động.
        // Không tự hủy NetworkObject đặt sẵn trong Scene.
        if (NetworkObject &&
            NetworkObject.IsSceneObject == false)
        {
            StartCoroutine(
                CleanupRuntimePlayerAfterDespawn()
            );
        }
    }

    /// <summary>
    /// Nếu NGO đã tự Destroy, coroutine sẽ tự dừng.
    /// Nếu đối tượng cũ vẫn còn sau Despawn,
    /// dọn GameObject đã mất quyền mạng.
    ///
    /// Không hủy Player mới đã được Spawn lại.
    /// </summary>
    private IEnumerator CleanupRuntimePlayerAfterDespawn()
    {
        yield return null;

        if (!this || IsSpawned)
            yield break;

        if (NetworkObject &&
            NetworkObject.IsSceneObject == true)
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
            Mathf.Max(1f, maxAcceptedInputsPerSecond);

        inputTimeoutSeconds =
            Mathf.Max(0.05f, inputTimeoutSeconds);

        clientPositionInterpolation =
            Mathf.Max(0.1f, clientPositionInterpolation);

        testSpawnSpacing =
            Mathf.Max(0f, testSpawnSpacing);
    }
}
