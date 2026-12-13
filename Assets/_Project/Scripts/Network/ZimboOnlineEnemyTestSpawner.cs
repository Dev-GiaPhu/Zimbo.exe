
using Unity.Netcode;
using UnityEngine;
using UnityEngine.AI;

/// <summary>
/// Spawn Zimbo Online trong Scene kiểm thử.
///
/// Chỉ Dedicated Server được tạo Zimbo.
/// Client nhận Zimbo thông qua NGO.
///
/// Đây là spawner của Scene kiểm thử kết nối.
/// Khi triển khai World thật, Zimbo Spawner
/// sẽ tích hợp với World/Chunk server-authoritative.
/// </summary>
[DisallowMultipleComponent]
public sealed class ZimboOnlineEnemyTestSpawner : MonoBehaviour
{
    [Header("1. Netcode")]

    [Tooltip(
        "NetworkManager của Scene Online.\n" +
        "Dùng để kiểm tra Dedicated Server đã chạy.\n" +
        "Để trống sẽ tự tìm trong Scene."
    )]
    [SerializeField]
    private NetworkManager networkManager;

    [Header("2. Prefab Zimbo")]

    [Tooltip(
        "Prefab Zimbo Small Online cần Spawn.\n" +
        "Phải có NetworkObject, NetworkTransform\n" +
        "và ZimboOnlineEnemyBridge.\n" +
        "Prefab cũng phải được đăng ký trong\n" +
        "Network Prefabs List của NetworkManager.\n" +
        "Không kéo một instance trong Hierarchy vào đây."
    )]
    [SerializeField]
    private NetworkObject enemyPrefab;

    [Header("3. Vị trí Spawn")]

    [Tooltip(
        "Transform xác định vị trí Spawn.\n" +
        "Nếu để trống, sử dụng vị trí của\n" +
        "GameObject đang gắn script này.\n" +
        "Vị trí phải gần bề mặt NavMesh đã Bake."
    )]
    [SerializeField]
    private Transform spawnPoint;

    [Tooltip(
        "Bán kính tìm điểm hợp lệ gần Spawn Point.\n" +
        "Đơn vị: Unity Unit. Mặc định 3.\n" +
        "Server dùng NavMesh.SamplePosition.\n" +
        "Nếu không tìm thấy NavMesh trong bán kính,\n" +
        "không Spawn Zimbo và ghi lỗi Console."
    )]
    [SerializeField]
    private float navMeshSearchRadius = 3f;

    [Header("4. Debug")]

    [Tooltip(
        "Bật log thông tin Spawn Zimbo trên Server.\n" +
        "Bao gồm tên Prefab và NetworkObjectId.\n" +
        "Không thay đổi vị trí hoặc số lượng Spawn."
    )]
    [SerializeField]
    private bool logSpawn = false;

    private NetworkManager subscribedManager;
    private NetworkObject spawnedEnemy;

    private void Awake()
    {
        ResolveNetworkManager();
    }

    private void OnEnable()
    {
        SubscribeEvents();
    }

    private void Start()
    {
        SubscribeEvents();

        // Trường hợp Server đã Start trước khi
        // GameObject Spawner được kích hoạt.
        if (networkManager && networkManager.IsServer)
            SpawnEnemyOnServer();
    }

    private void ResolveNetworkManager()
    {
        if (!networkManager)
            networkManager = NetworkManager.Singleton;

        if (!networkManager)
        {
            networkManager =
                FindFirstObjectByType<NetworkManager>();
        }
    }

    private void SubscribeEvents()
    {
        ResolveNetworkManager();

        if (!networkManager ||
            subscribedManager == networkManager)
        {
            return;
        }

        UnsubscribeEvents();

        subscribedManager = networkManager;

        subscribedManager.OnServerStarted +=
            OnServerStarted;

        subscribedManager.OnServerStopped +=
            OnServerStopped;
    }

    private void UnsubscribeEvents()
    {
        if (!subscribedManager)
            return;

        subscribedManager.OnServerStarted -=
            OnServerStarted;

        subscribedManager.OnServerStopped -=
            OnServerStopped;

        subscribedManager = null;
    }

    private void OnServerStarted()
    {
        SpawnEnemyOnServer();
    }

    private void OnServerStopped(bool wasHost)
    {
        // NGO chịu trách nhiệm dọn NetworkObjects.
        // Đây chỉ là dọn tham chiếu của Spawner test.
        if (spawnedEnemy &&
            !spawnedEnemy.IsSpawned)
        {
            Destroy(spawnedEnemy.gameObject);
        }

        spawnedEnemy = null;
    }

    /// <summary>
    /// Chỉ Server được Spawn Zimbo.
    /// Một Spawner chỉ tạo một Zimbo đang tồn tại.
    /// </summary>
    private void SpawnEnemyOnServer()
    {
        if (!networkManager ||
            !networkManager.IsServer ||
            !networkManager.IsListening)
        {
            return;
        }

        if (spawnedEnemy)
            return;

        if (!enemyPrefab)
        {
            Debug.LogError(
                "[Zimbo Online Spawner] " +
                "Chưa gán Enemy Prefab.",
                this
            );

            return;
        }

        if (!enemyPrefab.GetComponent<
            ZimboOnlineEnemyBridge>())
        {
            Debug.LogError(
                "[Zimbo Online Spawner] " +
                "Prefab thiếu ZimboOnlineEnemyBridge.",
                this
            );

            return;
        }

        Vector3 requestedPosition = spawnPoint
            ? spawnPoint.position
            : transform.position;

        float radius = Mathf.Max(
            0.1f,
            navMeshSearchRadius
        );

        if (!NavMesh.SamplePosition(
            requestedPosition,
            out NavMeshHit hit,
            radius,
            NavMesh.AllAreas))
        {
            Debug.LogError(
                "[Zimbo Online Spawner] " +
                "Không tìm thấy NavMesh gần vị trí Spawn. " +
                "Kiểm tra NavMeshSurface và Bake.",
                this
            );

            return;
        }

        // Tạo Prefab ở Server.
        NetworkObject enemy =
            Instantiate(
                enemyPrefab,
                hit.position,
                Quaternion.identity
            );

        // Đăng ký đối tượng mới với NGO.
        // Client tự nhận bản sao tương ứng.
        enemy.Spawn(true);

        spawnedEnemy = enemy;

        if (logSpawn)
        {
            Debug.Log(
                "[Zimbo Online Spawner] Spawn " +
                enemy.name +
                " | NetworkId=" +
                enemy.NetworkObjectId,
                this
            );
        }
    }

    private void OnDisable()
    {
        UnsubscribeEvents();
    }

    private void OnValidate()
    {
        navMeshSearchRadius =
            Mathf.Max(0.1f, navMeshSearchRadius);
    }
}
