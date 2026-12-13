
using System.Collections.Generic;
using Unity.Netcode;
using UnityEngine;

/// <summary>
/// Danh sách Player Online đang được Server quản lý.
///
/// Zimbo chỉ đọc registry trên Server để chọn mục tiêu.
/// Không dùng FindObjectsByType trong từng Enemy và không
/// cho Client tự quyết định mục tiêu AI.
///
/// Entry của Player đã chết vẫn được giữ khi NetworkObject
/// còn Spawn để hỗ trợ trường hợp hồi sinh trên cùng object.
/// Player chỉ bị gỡ khỏi registry khi NetworkObject Despawn.
/// </summary>
public static class ZimboOnlinePlayerRegistry
{
    /// <summary>
    /// Tham chiếu các thành phần thuộc cùng một Player Online.
    /// IsRegistered kiểm tra vòng đời NetworkObject.
    /// IsValid kiểm tra Player còn sống và có thể làm mục tiêu.
    /// </summary>
    public readonly struct PlayerEntry
    {
        public readonly NetworkObject NetworkObject;
        public readonly ZimboOnlinePlayerHealth OnlineHealth;
        public readonly ZimboPlayerHealth LegacyHealth;
        public readonly ZimboPlayerMovement Movement;

        public Transform Transform =>
            NetworkObject
                ? NetworkObject.transform
                : null;

        /// <summary>
        /// Player vẫn thuộc một NetworkObject đang Spawn,
        /// có đủ thành phần và HP gốc đã được khởi tạo.
        /// Không yêu cầu Movement.enabled vì hệ HP sẽ tắt
        /// Movement khi Player chết và bật lại khi hồi sinh.
        /// </summary>
        public bool IsRegistered =>
            NetworkObject &&
            NetworkObject.IsSpawned &&
            OnlineHealth &&
            OnlineHealth.IsSpawned &&
            LegacyHealth &&
            LegacyHealth.IsInitialized &&
            Movement &&
            Movement.gameObject.activeInHierarchy;

        /// <summary>
        /// Chỉ Player còn sống mới được chọn làm mục tiêu.
        /// Kiểm tra cả HP Online và HP gốc trên Server để
        /// tránh dùng trạng thái NetworkVariable cũ trong
        /// cùng frame xử lý sự kiện chết.
        /// </summary>
        public bool IsValid =>
            IsRegistered &&
            !OnlineHealth.IsDead &&
            !LegacyHealth.IsDead;

        /// <summary>
        /// Zimbo được phép chọn Player này làm mục tiêu
        /// (còn sống và không bật Admin /notarget).
        /// </summary>
        public bool IsZimboTargetable =>
            IsValid &&
            !ZimboAdmin.IsIgnoredByZimbo(NetworkObject.OwnerClientId);

        public PlayerEntry(
            NetworkObject networkObject,
            ZimboOnlinePlayerHealth onlineHealth,
            ZimboPlayerHealth legacyHealth,
            ZimboPlayerMovement movement)
        {
            NetworkObject = networkObject;
            OnlineHealth = onlineHealth;
            LegacyHealth = legacyHealth;
            Movement = movement;
        }
    }

    private static readonly List<PlayerEntry> serverPlayers =
        new List<PlayerEntry>(8);

    /// <summary>
    /// Xóa tham chiếu static khi Unity bắt đầu Play Session mới.
    /// Hữu ích khi tắt Domain Reload trong Enter Play Mode Options.
    /// </summary>
    [RuntimeInitializeOnLoadMethod(
        RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        serverPlayers.Clear();
    }

    /// <summary>
    /// Đăng ký Player sau khi Server đã khởi tạo HP.
    /// Mỗi NetworkObject chỉ có đúng một entry.
    /// </summary>
    public static void Register(
        ZimboOnlinePlayerHealth onlineHealth,
        ZimboPlayerHealth legacyHealth)
    {
        if (!onlineHealth ||
            !legacyHealth ||
            !onlineHealth.IsSpawned ||
            !onlineHealth.IsServer)
        {
            return;
        }

        NetworkManager manager = NetworkManager.Singleton;

        if (!manager ||
            !manager.IsListening ||
            !manager.IsServer)
        {
            return;
        }

        NetworkObject networkObject =
            onlineHealth.GetComponent<NetworkObject>();

        ZimboPlayerMovement movement =
            onlineHealth.GetComponent<ZimboPlayerMovement>();

        if (!networkObject || !movement)
        {
            Debug.LogError(
                "[Zimbo Online Player Registry] " +
                "Player thiếu NetworkObject hoặc ZimboPlayerMovement: " +
                onlineHealth.name,
                onlineHealth
            );

            return;
        }

        PlayerEntry entry = new PlayerEntry(
            networkObject,
            onlineHealth,
            legacyHealth,
            movement
        );

        if (!entry.IsRegistered)
            return;

        // Dọn các entry đã Despawn trước khi thêm Player mới.
        // Không xóa entry chỉ vì Player đang chết: Player có thể
        // được hồi sinh trên cùng NetworkObject.
        for (int i = serverPlayers.Count - 1; i >= 0; i--)
        {
            PlayerEntry current = serverPlayers[i];

            if (!current.IsRegistered)
            {
                serverPlayers.RemoveAt(i);
                continue;
            }

            if (current.NetworkObject == networkObject)
            {
                serverPlayers[i] = entry;
                return;
            }
        }

        serverPlayers.Add(entry);
    }

    /// <summary>
    /// Gỡ Player ngay khi NGO gọi OnNetworkDespawn.
    /// </summary>
    public static void Unregister(
        ZimboOnlinePlayerHealth onlineHealth)
    {
        if (!onlineHealth)
            return;

        NetworkObject networkObject =
            onlineHealth.GetComponent<NetworkObject>();

        for (int i = serverPlayers.Count - 1; i >= 0; i--)
        {
            PlayerEntry entry = serverPlayers[i];

            if (entry.OnlineHealth == onlineHealth ||
                (networkObject &&
                 entry.NetworkObject == networkObject))
            {
                serverPlayers.RemoveAt(i);
            }
        }
    }

    /// <summary>
    /// Sao chép các Player còn thuộc NetworkObject Spawn vào
    /// buffer do Enemy sở hữu. Không tạo mảng mới mỗi lần gọi.
    /// Entry đã chết vẫn nằm trong buffer nhưng IsValid = false.
    /// </summary>
    public static void CopyServerPlayersTo(
        List<PlayerEntry> destination)
    {
        if (destination == null)
            return;

        destination.Clear();

        if (!IsServerActive())
            return;

        for (int i = serverPlayers.Count - 1; i >= 0; i--)
        {
            PlayerEntry entry = serverPlayers[i];

            // Chỉ xóa entry khi NetworkObject thực sự không còn
            // hợp lệ/Spawn. Player chết vẫn được giữ để có thể revive.
            if (!entry.IsRegistered)
            {
                serverPlayers.RemoveAt(i);
                continue;
            }

            destination.Add(entry);
        }
    }

    /// <summary>
    /// Tìm đúng Player theo Transform gốc.
    /// Trả về entry kể cả khi Player đã chết để bên gọi có thể
    /// phân biệt "đã đăng ký nhưng không còn sống" với "không tồn tại".
    /// </summary>
    public static bool TryGetServerPlayer(
        Transform playerTransform,
        out PlayerEntry result)
    {
        result = default;

        if (!playerTransform || !IsServerActive())
            return false;

        for (int i = serverPlayers.Count - 1; i >= 0; i--)
        {
            PlayerEntry entry = serverPlayers[i];

            if (!entry.IsRegistered)
            {
                serverPlayers.RemoveAt(i);
                continue;
            }

            if (entry.Transform != playerTransform)
                continue;

            result = entry;
            return true;
        }

        return false;
    }

    private static bool IsServerActive()
    {
        NetworkManager manager = NetworkManager.Singleton;

        return manager &&
               manager.IsListening &&
               manager.IsServer;
    }
}
