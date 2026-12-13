using System.Threading.Tasks;
using UnityEngine;

/// <summary>
/// Chế độ Host (giống Minecraft: máy người chơi vừa là
/// Server vừa có Player để điều khiển) và vào World qua
/// Join Code (Unity Relay, chơi qua Internet).
///
/// Dedicated Server Build vẫn dùng StartDedicatedServer.
/// </summary>
public sealed partial class ZimboNetcodeBootstrap
{
    /// <summary>
    /// Mã mời bạn bè của phiên Host qua Relay (rỗng nếu
    /// World không mở cho Internet).
    /// </summary>
    public string JoinCode { get; private set; } = string.Empty;

    /// <summary>Phiên hiện tại đi qua Unity Relay.</summary>
    public bool UsesRelay { get; private set; }

    /// <summary>Port UDP của phiên Host LAN (Direct Connect).</summary>
    public ushort LanPort { get; private set; }

    /// <summary>
    /// Thông báo lỗi tiếng Anh cho Menu (không dùng
    /// status tiếng Việt của bảng kiểm thử OnGUI).
    /// </summary>
    public string LastMenuError { get; private set; } = string.Empty;

    /// <summary>
    /// Mở World cho người chơi trên máy này (Host).
    ///
    /// newWorldName khác null: tạo World mới, Seed ngẫu nhiên.
    /// allowInternet: cấp phát Relay và tạo Join Code. Nếu
    /// Relay lỗi (chưa liên kết Unity Services, mất mạng),
    /// World vẫn mở ở chế độ LAN và fellBackToLan = true.
    /// </summary>
    public async Task<HostStartResult> StartHostFromMenuAsync(
        string worldId,
        string newWorldName,
        string profile,
        bool allowInternet,
        int maxPlayers,
        ushort lanPort)
    {
        HostStartResult result = new HostStartResult();

        LastMenuError = string.Empty;
        JoinCode = string.Empty;
        UsesRelay = false;
        LanPort = lanPort;

        if (!ValidateComponents() ||
            networkManager.IsListening ||
            networkManager.ShutdownInProgress)
        {
            return Fail(result, "The network is busy. Please try again.");
        }

        if (!IsValidProfile(profile))
            return Fail(result, "Invalid player name.");

        ActiveClientProfile = profile;

        // 1. Relay trước, World sau: nếu Relay lỗi thì chưa
        //    có World nào bị khóa vào phiên này.
        if (allowInternet)
        {
            ZimboRelayService.HostAllocation relay =
                await ZimboRelayService.CreateHostAsync(
                    transport,
                    Mathf.Max(1, maxPlayers - 1)
                );

            if (!this || !networkManager)
                return Fail(result, "The game was closed.");

            if (relay.success)
            {
                UsesRelay = true;
                JoinCode = relay.joinCode;
            }
            else
            {
                result.fellBackToLan = true;
                result.relayError = relay.error;
            }
        }

        if (!UsesRelay)
        {
            // LAN / chơi một mình: lắng nghe mọi giao diện mạng
            // để máy khác trong mạng nội bộ vẫn vào được.
            transport.SetConnectionData(
                "127.0.0.1",
                lanPort,
                serverListenAddress
            );
        }

        // 2. Chuẩn bị World Save trước StartHost.
        ZimboWorldSaveSystem saveSystem = ZimboWorldSaveSystem.Instance;

        if (newWorldName != null)
        {
            if (!saveSystem ||
                !saveSystem.PrepareDedicatedServerNewWorld(newWorldName))
            {
                return Fail(result, "Could not create the new world.");
            }

            worldIdInput = saveSystem.WorldId;
        }
        else
        {
            worldIdInput = worldId ?? string.Empty;
        }

        if (!ValidateWorldSaveForServer())
            return Fail(result, "Could not load the world save.");

        // 3. Host: Server + Player của máy này.
        wantsClientConnection = false;
        reconnectPending = false;
        shutdownRequestedForReconnect = false;
        reconnectAttempts = 0;

        bool started = networkManager.StartHost();

        // Relay cấp phát được nhưng Transport không khởi động được
        // (xem Console): tắt phiên lỗi rồi mở lại World ở chế độ LAN.
        if (!started && UsesRelay)
        {
            Debug.LogWarning("[Zimbo Netcode] StartHost qua Relay thất bại, thử lại ở chế độ LAN.", this);

            if (networkManager.IsListening || networkManager.ShutdownInProgress)
                networkManager.Shutdown();

            float waitUntil = Time.realtimeSinceStartup + 3f;

            while (networkManager.ShutdownInProgress && Time.realtimeSinceStartup < waitUntil)
                await System.Threading.Tasks.Task.Yield();

            UsesRelay = false;
            JoinCode = string.Empty;
            transport.SetConnectionData("127.0.0.1", lanPort, serverListenAddress);

            started = networkManager.StartHost();

            if (started)
            {
                result.fellBackToLan = true;
                result.relayError = "Online play could not start (Relay transport error).";
            }
        }

        if (!started)
        {
            return Fail(
                result,
                UsesRelay
                    ? "Could not start the world."
                    : "Could not start the world. Port " + lanPort +
                      " may already be in use."
            );
        }

        status = UsesRelay
            ? "Host qua Relay, Join Code: " + JoinCode
            : "Host LAN tại UDP " + lanPort;

        Debug.Log("[Zimbo Netcode] " + status, this);

        result.success = true;
        return result;
    }

    /// <summary>
    /// Vào World của bạn bè bằng Join Code (Unity Relay).
    /// </summary>
    public async Task<bool> JoinWithCodeFromMenuAsync(
        string joinCode,
        string profile)
    {
        LastMenuError = string.Empty;
        JoinCode = string.Empty;
        UsesRelay = false;

        if (!ValidateComponents() ||
            networkManager.IsListening ||
            networkManager.ShutdownInProgress)
        {
            LastMenuError = "The network is busy. Please try again.";
            return false;
        }

        if (!IsValidProfile(profile))
        {
            LastMenuError = "Invalid player name.";
            return false;
        }

        ZimboRelayService.JoinAllocation relay =
            await ZimboRelayService.JoinAsync(transport, joinCode);

        if (!this || !networkManager)
            return false;

        if (!relay.success)
        {
            LastMenuError = relay.error;
            return false;
        }

        // Client không dùng World Save trên máy này.
        ZimboWorldSaveSystem saveSystem = ZimboWorldSaveSystem.Instance;

        if (saveSystem && !saveSystem.PrepareNetworkClient())
        {
            LastMenuError = "Could not switch to client mode.";
            return false;
        }

        ActiveClientProfile = profile;
        UsesRelay = true;
        JoinCode = joinCode.Trim().ToUpperInvariant();

        // Allocation Relay chỉ dùng được một lần: không
        // tự kết nối lại bằng địa chỉ IP cũ.
        wantsClientConnection = false;
        reconnectPending = false;
        reconnectAttempts = 0;

        if (!networkManager.StartClient())
        {
            LastMenuError = "Could not connect to the world.";
            return false;
        }

        status = "Đang vào World bằng Join Code " + JoinCode;
        return true;
    }

    /// <summary>Tên người chơi hợp lệ làm hồ sơ lưu túi đồ.</summary>
    public static bool IsValidPlayerProfile(string profile)
    {
        return IsValidProfile(profile);
    }

    private HostStartResult Fail(HostStartResult result, string message)
    {
        LastMenuError = message;
        result.success = false;
        result.error = message;
        return result;
    }

    public sealed class HostStartResult
    {
        public bool success;
        public string error = string.Empty;

        /// <summary>Relay lỗi, World mở ở chế độ LAN.</summary>
        public bool fellBackToLan;

        public string relayError = string.Empty;
    }
}
