using System;
using System.Threading.Tasks;
using Unity.Netcode.Transports.UTP;
using Unity.Services.Authentication;
using Unity.Services.Core;
using Unity.Services.Relay;
using Unity.Services.Relay.Models;
using UnityEngine;

/// <summary>
/// Kết nối qua Internet bằng Unity Relay (gói
/// com.unity.services.multiplayer).
///
/// Host xin cấp phát Relay và nhận Join Code (ví dụ K7XQ2P);
/// bạn bè nhập Join Code để vào World, không cần mở Port
/// hay biết IP.
///
/// Yêu cầu một lần: liên kết dự án với Unity Cloud Project
/// (Edit > Project Settings > Services) và bật Relay trên
/// Unity Dashboard.
/// </summary>
public static class ZimboRelayService
{
    // udp: không qua lớp DTLS/TLS. Trên Mac, Burst không biên dịch được
    // callback UnityTLS (DTLSLayer) nên StartHost lỗi; Relay UDP vẫn đi qua Internet.
    private const string ConnectionType = "udp";

    public struct HostAllocation
    {
        public bool success;
        public string joinCode;
        public string error;
    }

    public struct JoinAllocation
    {
        public bool success;
        public string error;
    }

    public static async Task<HostAllocation> CreateHostAsync(
        UnityTransport transport,
        int maxConnections)
    {
        HostAllocation result = new HostAllocation();

        try
        {
            await SignInAsync();

            Allocation allocation =
                await RelayService.Instance.CreateAllocationAsync(maxConnections);

            string joinCode =
                await RelayService.Instance.GetJoinCodeAsync(allocation.AllocationId);

            transport.SetRelayServerData(
                AllocationUtils.ToRelayServerData(allocation, ConnectionType)
            );

            result.success = true;
            result.joinCode = joinCode;
        }
        catch (Exception exception)
        {
            result.error = Describe(exception);

            Debug.LogWarning(
                "[Zimbo Relay] Không tạo được Relay cho Host:\n" + exception
            );
        }

        return result;
    }

    public static async Task<JoinAllocation> JoinAsync(
        UnityTransport transport,
        string joinCode)
    {
        JoinAllocation result = new JoinAllocation();

        string code = (joinCode ?? string.Empty).Trim().ToUpperInvariant();

        if (code.Length < 6)
        {
            result.error = "Please enter a valid join code.";
            return result;
        }

        try
        {
            await SignInAsync();

            Unity.Services.Relay.Models.JoinAllocation allocation =
                await RelayService.Instance.JoinAllocationAsync(joinCode: code);

            transport.SetRelayServerData(
                AllocationUtils.ToRelayServerData(allocation, ConnectionType)
            );

            result.success = true;
        }
        catch (Exception exception)
        {
            result.error = exception is RelayServiceException
                ? "Join code not found. Check the code and try again."
                : Describe(exception);

            Debug.LogWarning(
                "[Zimbo Relay] Không vào được World bằng Join Code:\n" +
                exception
            );
        }

        return result;
    }

    private static async Task SignInAsync()
    {
        if (UnityServices.State != ServicesInitializationState.Initialized)
            await UnityServices.InitializeAsync();

        if (!AuthenticationService.Instance.IsSignedIn)
            await AuthenticationService.Instance.SignInAnonymouslyAsync();
    }

    private static string Describe(Exception exception)
    {
        if (exception is RelayServiceException)
            return "Online service error. Please try again later.";

        if (exception is AuthenticationException ||
            exception is RequestFailedException)
        {
            return "Could not reach Unity online services. " +
                   "Check your internet connection.";
        }

        return "Online play is not set up for this project yet.";
    }
}
