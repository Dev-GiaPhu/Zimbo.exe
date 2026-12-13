using System;
using System.Collections.Generic;
using Unity.Collections;
using Unity.Netcode;
using UnityEngine;

/// <summary>Loại dòng chat (Player hay thông báo hệ thống).</summary>
public enum ZimboChatKind : byte
{
    Player = 0,
    System = 1,
    Join = 2,
    Leave = 3,
    Death = 4,
    LevelUp = 5,
    Event = 6
}

public struct ZimboChatLine
{
    public ZimboChatKind kind;
    public ulong senderId;
    public string sender;
    public string text;
    public float time;
}

/// <summary>
/// Chat nhiều người + thông báo hệ thống (Server quyết định).
///
/// - Dùng Named Message của NGO, không cần NetworkObject riêng.
/// - Client gửi tên Player (ZimboPlayerSettings) khi vào World;
///   Server giữ danh sách tên, gửi lại cho mọi Client (dùng cho
///   chat và mũi tên chỉ hướng đồng đội).
/// - Server tự báo: vào/rời World, chết, lên cấp và sự kiện khác
///   (PostEventServer).
/// - Chống spam: giới hạn độ dài và tần suất mỗi Player.
/// Tự tạo, tồn tại suốt phiên chơi.
/// </summary>
[DisallowMultipleComponent]
public sealed class ZimboOnlineChat : MonoBehaviour
{
    private const string HelloMessage = "Zimbo.Chat.Hello";
    private const string SayMessage = "Zimbo.Chat.Say";
    private const string LineMessage = "Zimbo.Chat.Line";
    private const string RosterMessage = "Zimbo.Chat.Roster";

    public const int MaxTextLength = 120;
    public const int MaxNameLength = 20;
    private const int HistorySize = 150;
    private const float MinSecondsBetweenMessages = 0.4f;

    public static ZimboOnlineChat Instance { get; private set; }

    /// <summary>Client: nhận một dòng chat mới.</summary>
    public static event Action<ZimboChatLine> LineReceived;

    private static readonly List<ZimboChatLine> history = new List<ZimboChatLine>();
    private static readonly Dictionary<ulong, string> names = new Dictionary<ulong, string>();

    public static IReadOnlyList<ZimboChatLine> History => history;

    /// <summary>Danh sách Player đang trong World (ClientId -> tên), dùng cho bảng Admin.</summary>
    public static IReadOnlyDictionary<ulong, string> Roster => names;

    private readonly Dictionary<ulong, float> lastSay = new Dictionary<ulong, float>();
    private readonly Dictionary<ulong, bool> lastDead = new Dictionary<ulong, bool>();
    private readonly Dictionary<ulong, int> lastLevel = new Dictionary<ulong, int>();
    private readonly List<ulong> sendTargets = new List<ulong>();

    private NetworkManager hookedNetwork;
    private CustomMessagingManager hookedMessaging;
    private bool helloSent;
    private float pollTimer;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        Instance = null;
        LineReceived = null;
        history.Clear();
        names.Clear();
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Bootstrap()
    {
        EnsureInstance();
    }

    public static ZimboOnlineChat EnsureInstance()
    {
        if (Instance)
            return Instance;

        GameObject go = new GameObject("Zimbo Online Chat");
        DontDestroyOnLoad(go);
        return go.AddComponent<ZimboOnlineChat>();
    }

    private void Awake()
    {
        if (Instance && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
    }

    private void OnDestroy()
    {
        Unhook();

        if (Instance == this)
            Instance = null;
    }

    // ==================================================
    // API
    // ==================================================

    /// <summary>Tên hiển thị của Player theo ClientId.</summary>
    public static string NameOf(ulong clientId)
    {
        return names.TryGetValue(clientId, out string name) && !string.IsNullOrEmpty(name)
            ? name
            : "Player " + (clientId + 1);
    }

    /// <summary>Client: gửi tin nhắn chat.</summary>
    public static void Send(string text)
    {
        NetworkManager network = NetworkManager.Singleton;
        text = CleanText(text, MaxTextLength);

        if (string.IsNullOrEmpty(text) ||
            !network ||
            !network.IsListening ||
            network.CustomMessagingManager == null ||
            !Instance)
        {
            return;
        }

        // Lệnh /xxx: gửi tới hệ thống Admin, không phát lên kênh chat.
        if (text[0] == '/')
        {
            ZimboAdmin.SendCommand(text);
            return;
        }

        if (network.IsServer)
        {
            Instance.HandleSay(network.LocalClientId, text);
            return;
        }

        using (FastBufferWriter writer = new FastBufferWriter(64, Allocator.Temp, 2048))
        {
            writer.WriteValueSafe(text);
            network.CustomMessagingManager.SendNamedMessage(SayMessage, NetworkManager.ServerClientId, writer, NetworkDelivery.ReliableSequenced);
        }
    }

    /// <summary>Server: gửi một dòng thông báo riêng cho một Player (phản hồi lệnh Admin).</summary>
    public static void SendPrivateServer(ulong clientId, string text, ZimboChatKind kind = ZimboChatKind.System)
    {
        NetworkManager network = NetworkManager.Singleton;

        if (!Instance || !network || !network.IsServer || network.CustomMessagingManager == null)
            return;

        if (clientId == network.LocalClientId)
        {
            if (network.IsClient)
                Deliver(kind, NetworkManager.ServerClientId, string.Empty, text);

            return;
        }

        using (FastBufferWriter writer = new FastBufferWriter(128, Allocator.Temp, 8192))
        {
            writer.WriteValueSafe((byte)kind);
            writer.WriteValueSafe(NetworkManager.ServerClientId);
            writer.WriteValueSafe(string.Empty);
            writer.WriteValueSafe(text ?? string.Empty);
            network.CustomMessagingManager.SendNamedMessage(LineMessage, clientId, writer, NetworkDelivery.ReliableSequenced);
        }
    }

    /// <summary>Client: hiện một dòng hệ thống chỉ trên máy này.</summary>
    public static void ShowLocal(string text, ZimboChatKind kind = ZimboChatKind.System)
    {
        Deliver(kind, NetworkManager.ServerClientId, string.Empty, text);
    }

    /// <summary>Server: thông báo sự kiện cho mọi Player.</summary>
    public static void PostEventServer(string text, ZimboChatKind kind = ZimboChatKind.Event)
    {
        NetworkManager network = NetworkManager.Singleton;

        if (!Instance || !network || !network.IsServer)
            return;

        Instance.BroadcastLine(kind, NetworkManager.ServerClientId, string.Empty, text);
    }

    // ==================================================
    // KẾT NỐI
    // ==================================================

    private void Update()
    {
        NetworkManager network = NetworkManager.Singleton;
        bool live = network &&
                    network.IsListening &&
                    !network.ShutdownInProgress &&
                    network.CustomMessagingManager != null;

        if (!live)
        {
            if (hookedMessaging != null)
                Unhook();

            return;
        }

        if (!ReferenceEquals(hookedMessaging, network.CustomMessagingManager))
            Hook(network);

        // Máy bán hàng sống trong Scene World (cùng chỗ với kho công trình).
        if (!ZimboOnlineVendingStore.Instance && ZimboOnlineStructureStore.Instance)
            ZimboOnlineVendingStore.EnsureInstance();

        if (network.IsClient && !helloSent && (network.IsServer || network.IsConnectedClient))
        {
            helloSent = true;
            SendHello(network);
        }

        if (network.IsServer)
        {
            pollTimer -= Time.unscaledDeltaTime;

            if (pollTimer <= 0f)
            {
                pollTimer = 0.25f;
                PollServerEvents();
            }
        }
    }

    private void Hook(NetworkManager network)
    {
        Unhook();

        hookedNetwork = network;
        hookedMessaging = network.CustomMessagingManager;
        helloSent = false;
        history.Clear();
        names.Clear();
        lastSay.Clear();
        lastDead.Clear();
        lastLevel.Clear();

        if (network.IsServer)
        {
            hookedMessaging.RegisterNamedMessageHandler(HelloMessage, OnHelloMessage);
            hookedMessaging.RegisterNamedMessageHandler(SayMessage, OnSayMessage);
            network.OnClientDisconnectCallback += OnClientDisconnected;
        }

        if (network.IsClient)
        {
            hookedMessaging.RegisterNamedMessageHandler(LineMessage, OnLineMessage);
            hookedMessaging.RegisterNamedMessageHandler(RosterMessage, OnRosterMessage);
        }
    }

    private void Unhook()
    {
        if (hookedMessaging != null)
        {
            try
            {
                hookedMessaging.UnregisterNamedMessageHandler(HelloMessage);
                hookedMessaging.UnregisterNamedMessageHandler(SayMessage);
                hookedMessaging.UnregisterNamedMessageHandler(LineMessage);
                hookedMessaging.UnregisterNamedMessageHandler(RosterMessage);
            }
            catch (Exception)
            {
                // NetworkManager đã tắt: bỏ qua.
            }
        }

        if (hookedNetwork)
            hookedNetwork.OnClientDisconnectCallback -= OnClientDisconnected;

        hookedNetwork = null;
        hookedMessaging = null;
        helloSent = false;
        names.Clear();
    }

    private void SendHello(NetworkManager network)
    {
        string name = CleanText(ZimboPlayerSettings.PlayerName, MaxNameLength);

        if (network.IsServer)
        {
            HandleHello(network.LocalClientId, name);
            return;
        }

        using (FastBufferWriter writer = new FastBufferWriter(64, Allocator.Temp, 512))
        {
            writer.WriteValueSafe(name ?? string.Empty);
            network.CustomMessagingManager.SendNamedMessage(HelloMessage, NetworkManager.ServerClientId, writer, NetworkDelivery.ReliableSequenced);
        }
    }

    // ==================================================
    // SERVER
    // ==================================================

    private void OnHelloMessage(ulong senderClientId, FastBufferReader reader)
    {
        try
        {
            reader.ReadValueSafe(out string name);
            HandleHello(senderClientId, name);
        }
        catch (Exception)
        {
            // Gói hỏng: bỏ qua.
        }
    }

    private void OnSayMessage(ulong senderClientId, FastBufferReader reader)
    {
        try
        {
            reader.ReadValueSafe(out string text);
            HandleSay(senderClientId, text);
        }
        catch (Exception)
        {
            // Gói hỏng: bỏ qua.
        }
    }

    private void HandleHello(ulong clientId, string name)
    {
        name = CleanText(name, MaxNameLength);

        if (string.IsNullOrEmpty(name))
            name = "Player " + (clientId + 1);

        // Tên trùng: thêm số phía sau.
        string unique = name;
        int suffix = 2;

        while (NameTaken(unique, clientId))
            unique = name + " " + suffix++;

        bool isNew = !names.ContainsKey(clientId);
        names[clientId] = unique;
        BroadcastRoster();

        if (isNew)
            BroadcastLine(ZimboChatKind.Join, clientId, unique, unique + " joined the world");
    }

    private static bool NameTaken(string name, ulong exceptClient)
    {
        foreach (KeyValuePair<ulong, string> pair in names)
        {
            if (pair.Key != exceptClient && string.Equals(pair.Value, name, StringComparison.OrdinalIgnoreCase))
                return true;
        }

        return false;
    }

    private void HandleSay(ulong clientId, string text)
    {
        text = CleanText(text, MaxTextLength);

        if (string.IsNullOrEmpty(text))
            return;

        // Client cũ gửi lệnh qua kênh chat: chuyển cho Admin, không phát lên chat.
        if (text[0] == '/')
        {
            ZimboAdmin.ExecuteServer(clientId, text);
            return;
        }

        float now = Time.unscaledTime;

        if (lastSay.TryGetValue(clientId, out float last) && now - last < MinSecondsBetweenMessages)
            return;

        lastSay[clientId] = now;
        BroadcastLine(ZimboChatKind.Player, clientId, NameOf(clientId), text);
    }

    private void OnClientDisconnected(ulong clientId)
    {
        NetworkManager network = NetworkManager.Singleton;

        if (!network || !network.IsServer || clientId == network.LocalClientId)
            return;

        lastSay.Remove(clientId);
        lastDead.Remove(clientId);
        lastLevel.Remove(clientId);

        if (!names.TryGetValue(clientId, out string name))
            return;

        names.Remove(clientId);
        BroadcastLine(ZimboChatKind.Leave, clientId, name, name + " left the world");
        BroadcastRoster();
    }

    private void PollServerEvents()
    {
        foreach (ZimboOnlinePlayerProgression player in ZimboOnlinePlayerProgression.Active)
        {
            if (!player || !player.IsSpawned)
                continue;

            ulong id = player.OwnerClientId;
            ZimboOnlinePlayerHealth health = player.GetComponent<ZimboOnlinePlayerHealth>();
            bool dead = health && health.IsDead;
            int level = player.Level;

            if (lastDead.TryGetValue(id, out bool wasDead) && dead && !wasDead)
                BroadcastLine(ZimboChatKind.Death, id, NameOf(id), NameOf(id) + " was killed");

            if (lastLevel.TryGetValue(id, out int wasLevel) && level > wasLevel)
                BroadcastLine(ZimboChatKind.LevelUp, id, NameOf(id), NameOf(id) + " reached level " + level);

            lastDead[id] = dead;
            lastLevel[id] = level;
        }
    }

    private void BroadcastLine(ZimboChatKind kind, ulong senderId, string sender, string text)
    {
        NetworkManager network = NetworkManager.Singleton;

        if (!network || !network.IsServer || network.CustomMessagingManager == null)
            return;

        using (FastBufferWriter writer = new FastBufferWriter(128, Allocator.Temp, 2048))
        {
            writer.WriteValueSafe((byte)kind);
            writer.WriteValueSafe(senderId);
            writer.WriteValueSafe(sender ?? string.Empty);
            writer.WriteValueSafe(text ?? string.Empty);

            SendToRemoteClients(network, LineMessage, writer);
        }

        // Host: tự nhận dòng của mình.
        if (network.IsClient)
            Deliver(kind, senderId, sender, text);
    }

    private void BroadcastRoster()
    {
        NetworkManager network = NetworkManager.Singleton;

        if (!network || !network.IsServer || network.CustomMessagingManager == null)
            return;

        using (FastBufferWriter writer = new FastBufferWriter(256, Allocator.Temp, 8192))
        {
            writer.WriteValueSafe(names.Count);

            foreach (KeyValuePair<ulong, string> pair in names)
            {
                writer.WriteValueSafe(pair.Key);
                writer.WriteValueSafe(pair.Value);
            }

            SendToRemoteClients(network, RosterMessage, writer);
        }
    }

    private void SendToRemoteClients(NetworkManager network, string message, FastBufferWriter writer)
    {
        sendTargets.Clear();

        foreach (ulong id in network.ConnectedClientsIds)
        {
            if (id != network.LocalClientId)
                sendTargets.Add(id);
        }

        if (sendTargets.Count > 0)
            network.CustomMessagingManager.SendNamedMessage(message, sendTargets, writer, NetworkDelivery.ReliableSequenced);
    }

    // ==================================================
    // CLIENT
    // ==================================================

    private void OnLineMessage(ulong senderClientId, FastBufferReader reader)
    {
        try
        {
            reader.ReadValueSafe(out byte kind);
            reader.ReadValueSafe(out ulong senderId);
            reader.ReadValueSafe(out string sender);
            reader.ReadValueSafe(out string text);
            Deliver((ZimboChatKind)kind, senderId, sender, text);
        }
        catch (Exception)
        {
            // Gói hỏng: bỏ qua.
        }
    }

    private void OnRosterMessage(ulong senderClientId, FastBufferReader reader)
    {
        try
        {
            reader.ReadValueSafe(out int count);
            names.Clear();

            for (int i = 0; i < count && i < 256; i++)
            {
                reader.ReadValueSafe(out ulong id);
                reader.ReadValueSafe(out string name);
                names[id] = name;
            }
        }
        catch (Exception)
        {
            // Gói hỏng: bỏ qua.
        }
    }

    private static void Deliver(ZimboChatKind kind, ulong senderId, string sender, string text)
    {
        ZimboChatLine line = new ZimboChatLine
        {
            kind = kind,
            senderId = senderId,
            sender = sender ?? string.Empty,
            text = text ?? string.Empty,
            time = Time.unscaledTime
        };

        history.Add(line);

        if (history.Count > HistorySize)
            history.RemoveRange(0, history.Count - HistorySize);

        LineReceived?.Invoke(line);
    }

    /// <summary>Bỏ ký tự điều khiển, thẻ định dạng, cắt độ dài.</summary>
    public static string CleanText(string text, int maxLength)
    {
        if (string.IsNullOrWhiteSpace(text))
            return string.Empty;

        System.Text.StringBuilder builder = new System.Text.StringBuilder(Mathf.Min(text.Length, maxLength));

        foreach (char c in text)
        {
            if (builder.Length >= maxLength)
                break;

            if (char.IsControl(c) || c == '<' || c == '>')
                continue;

            builder.Append(c);
        }

        return builder.ToString().Trim();
    }
}
