using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using Unity.Collections;
using Unity.Netcode;
using UnityEngine;

/// <summary>Quyền và chế độ Admin của từng Player.</summary>
[Flags]
public enum ZimboAdminFlags : byte
{
    None = 0,
    Admin = 1,
    God = 2,
    InfiniteAmmo = 4,
    FreeBuild = 8,
    NoTarget = 16,
    Creative = God | InfiniteAmmo | FreeBuild
}

/// <summary>
/// Chế độ Admin / Sáng tạo (Server quyết định).
///
/// - Lệnh chat bắt đầu bằng "/" (ví dụ /give, /time, /weather, /spawn, /tp...).
///   Gõ /help để xem danh sách. Bảng Admin (F7 hoặc /admin) gửi cùng các lệnh này.
/// - Chỉ Host luôn có quyền Admin; Host cấp quyền cho người khác bằng /op tên.
///   Quyền và các thiết lập Admin chỉ giữ trong phiên chơi hiện tại.
/// - Creative = God (không mất máu, không đói/khát) + Vô hạn đạn + Xây tự do.
/// - Dùng Named Message của NGO, không cần NetworkObject hay sửa Prefab.
/// Tự tạo, tồn tại suốt phiên chơi.
/// </summary>
[DisallowMultipleComponent]
public sealed class ZimboAdmin : MonoBehaviour
{
    private const string CommandMessage = "Zimbo.Admin.Cmd";
    private const string StateMessage = "Zimbo.Admin.State";
    private const string ReplyMessage = "Zimbo.Admin.Reply";

    public const int MaxCommandLength = 400;

    public static ZimboAdmin Instance { get; private set; }

    // ---------- Client: trạng thái đồng bộ từ Server ----------

    /// <summary>Quyền / chế độ của Player trên máy này.</summary>
    public static ZimboAdminFlags LocalFlags { get; private set; }

    /// <summary>Thời tiết đang bị ép (-1 = tự nhiên).</summary>
    public static int WeatherOverride { get; private set; } = -1;

    public static float TimeScale { get; private set; } = 1f;

    public static bool SpawningPaused { get; private set; }

    public static bool LocalIsAdmin => (LocalFlags & ZimboAdminFlags.Admin) != 0;
    public static bool LocalGod => (LocalFlags & ZimboAdminFlags.God) != 0;
    public static bool LocalInfiniteAmmo => (LocalFlags & ZimboAdminFlags.InfiniteAmmo) != 0;
    public static bool LocalFreeBuild => (LocalFlags & ZimboAdminFlags.FreeBuild) != 0;
    public static bool LocalNoTarget => (LocalFlags & ZimboAdminFlags.NoTarget) != 0;

    /// <summary>Client: trạng thái Admin vừa đổi.</summary>
    public static event Action StateChanged;

    /// <summary>Client: phản hồi lệnh (nội dung, thành công).</summary>
    public static event Action<string, bool> ReplyReceived;

    public static string LastReply { get; private set; } = string.Empty;
    public static bool LastReplyOk { get; private set; } = true;

    // ---------- Server ----------

    private static readonly Dictionary<ulong, ZimboAdminFlags> serverFlags = new Dictionary<ulong, ZimboAdminFlags>();
    private static bool bypassGod;

    private readonly HashSet<ulong> syncedClients = new HashSet<ulong>();
    private readonly List<ulong> scratchIds = new List<ulong>();
    private bool stateDirty;

    private NetworkManager hookedNetwork;
    private CustomMessagingManager hookedMessaging;

    private delegate string CommandHandler(ulong sender, List<string> args);

    private sealed class Command
    {
        public string name;
        public string[] aliases;
        public string usage;
        public string help;
        public bool everyone;
        public CommandHandler run;
    }

    private readonly List<Command> commands = new List<Command>();
    private readonly Dictionary<string, Command> commandLookup = new Dictionary<string, Command>(StringComparer.OrdinalIgnoreCase);

    // Lỗi trong lệnh: ném ra để dừng lệnh và báo lại người gõ.
    private sealed class CommandError : Exception
    {
        public CommandError(string message) : base(message) { }
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        Instance = null;
        StateChanged = null;
        ReplyReceived = null;
        serverFlags.Clear();
        bypassGod = false;
        ResetClientState();
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Bootstrap()
    {
        EnsureInstance();
    }

    public static ZimboAdmin EnsureInstance()
    {
        if (Instance)
            return Instance;

        GameObject go = new GameObject("Zimbo Admin");
        DontDestroyOnLoad(go);
        return go.AddComponent<ZimboAdmin>();
    }

    private void Awake()
    {
        if (Instance && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        RegisterCommands();

        if (!GetComponent<ZimboAdminPanel>())
            gameObject.AddComponent<ZimboAdminPanel>();
    }

    private void OnDestroy()
    {
        Unhook();

        if (Instance == this)
            Instance = null;
    }

    private static void ResetClientState()
    {
        LocalFlags = ZimboAdminFlags.None;
        WeatherOverride = -1;
        TimeScale = 1f;
        SpawningPaused = false;
        LastReply = string.Empty;
        LastReplyOk = true;
    }

    // ==================================================
    // API DÙNG CHUNG (hook trong các hệ thống khác)
    // ==================================================

    private static bool ServerActive
    {
        get
        {
            NetworkManager network = NetworkManager.Singleton;
            return network && network.IsListening && network.IsServer;
        }
    }

    private static ZimboAdminFlags FlagsOf(ulong clientId)
    {
        return serverFlags.TryGetValue(clientId, out ZimboAdminFlags flags) ? flags : ZimboAdminFlags.None;
    }

    /// <summary>Server: Player có quyền Admin không (Host luôn có).</summary>
    public static bool IsAdmin(ulong clientId)
    {
        NetworkManager network = NetworkManager.Singleton;

        if (!network || !network.IsServer)
            return false;

        if (network.IsHost && clientId == network.LocalClientId)
            return true;

        return (FlagsOf(clientId) & ZimboAdminFlags.Admin) != 0;
    }

    /// <summary>Server: Player đang bất tử (God / Creative).</summary>
    public static bool IsGod(ulong clientId)
    {
        return ServerActive && (FlagsOf(clientId) & ZimboAdminFlags.God) != 0;
    }

    /// <summary>Server: Player đang vô hạn đạn.</summary>
    public static bool HasInfiniteAmmo(ulong clientId)
    {
        return ServerActive && (FlagsOf(clientId) & ZimboAdminFlags.InfiniteAmmo) != 0;
    }

    /// <summary>Server: Player đang xây tự do (không tốn Item, không giới hạn khoảng cách).</summary>
    public static bool HasFreeBuild(ulong clientId)
    {
        return ServerActive && (FlagsOf(clientId) & ZimboAdminFlags.FreeBuild) != 0;
    }

    /// <summary>Server: Zimbo bỏ qua Player này (không phát hiện, không đuổi, không đánh).</summary>
    public static bool IsIgnoredByZimbo(ulong clientId)
    {
        return serverFlags.Count > 0 && ServerActive && (FlagsOf(clientId) & ZimboAdminFlags.NoTarget) != 0;
    }

    /// <summary>Server: chặn sát thương lên Player đang bật God.</summary>
    public static bool BlocksDamage(Component target)
    {
        if (bypassGod || !target || serverFlags.Count == 0 || !ServerActive)
            return false;

        NetworkObject networkObject = target.GetComponentInParent<NetworkObject>();
        return networkObject && networkObject.IsSpawned && IsGod(networkObject.OwnerClientId);
    }

    /// <summary>Client: gửi một lệnh Admin (có hoặc không có dấu "/").</summary>
    public static void SendCommand(string line)
    {
        line = (line ?? string.Empty).Trim();

        if (line.Length == 0)
            return;

        if (line[0] != '/')
            line = "/" + line;

        if (line.Length > MaxCommandLength)
            line = line.Substring(0, MaxCommandLength);

        // Lệnh chỉ chạy trên máy này.
        string head = line.Split(' ')[0].ToLowerInvariant();

        if (head == "/admin" || head == "/panel")
        {
            if (LocalIsAdmin || ServerActive)
                ZimboAdminPanel.Toggle();
            else
                ShowReply("You are not an admin. Ask the host for /op.", false);

            return;
        }

        NetworkManager network = NetworkManager.Singleton;
        ZimboAdmin admin = EnsureInstance();

        if (!network || !network.IsListening || network.CustomMessagingManager == null)
        {
            ShowReply("Not connected to a world.", false);
            return;
        }

        if (network.IsServer)
        {
            admin.Execute(network.LocalClientId, line);
            return;
        }

        using (FastBufferWriter writer = new FastBufferWriter(128, Allocator.Temp, 4096))
        {
            writer.WriteValueSafe(line);
            network.CustomMessagingManager.SendNamedMessage(CommandMessage, NetworkManager.ServerClientId, writer, NetworkDelivery.ReliableSequenced);
        }
    }

    /// <summary>Server: chạy lệnh của một Player (lệnh đến từ kênh chat).</summary>
    public static void ExecuteServer(ulong clientId, string line)
    {
        if (ServerActive)
            EnsureInstance().Execute(clientId, line);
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

        if (network.IsServer)
        {
            // Player mới vào: gửi trạng thái hiện tại.
            foreach (ulong id in network.ConnectedClientsIds)
            {
                if (!syncedClients.Contains(id))
                {
                    stateDirty = true;
                    break;
                }
            }

            if (stateDirty)
            {
                stateDirty = false;
                BroadcastState(network);
            }
        }
    }

    private void Hook(NetworkManager network)
    {
        Unhook();

        hookedNetwork = network;
        hookedMessaging = network.CustomMessagingManager;
        serverFlags.Clear();
        syncedClients.Clear();
        ResetClientState();

        if (network.IsServer)
        {
            // Phiên mới: trả thiết lập World về mặc định.
            ZimboWorldTime.AdminTimeScale = 1f;
            ZimboOnlineWorldEnemySpawner.AdminSpawningPaused = false;
            ZimboDayNightWeather.DebugWeatherOverride = -1;

            hookedMessaging.RegisterNamedMessageHandler(CommandMessage, OnCommandMessage);
            network.OnClientDisconnectCallback += OnClientDisconnected;
            stateDirty = true;
        }

        if (network.IsClient)
        {
            hookedMessaging.RegisterNamedMessageHandler(StateMessage, OnStateMessage);
            hookedMessaging.RegisterNamedMessageHandler(ReplyMessage, OnReplyMessage);
        }

        StateChanged?.Invoke();
    }

    private void Unhook()
    {
        bool wasServer = hookedNetwork && hookedNetwork.IsServer;

        if (hookedMessaging != null)
        {
            try
            {
                hookedMessaging.UnregisterNamedMessageHandler(CommandMessage);
                hookedMessaging.UnregisterNamedMessageHandler(StateMessage);
                hookedMessaging.UnregisterNamedMessageHandler(ReplyMessage);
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
        serverFlags.Clear();
        syncedClients.Clear();

        if (wasServer)
        {
            ZimboWorldTime.AdminTimeScale = 1f;
            ZimboOnlineWorldEnemySpawner.AdminSpawningPaused = false;
        }

        // Thời tiết ép do Host đặt không được mang sang World khác.
        ZimboDayNightWeather.DebugWeatherOverride = -1;
        ResetClientState();
        StateChanged?.Invoke();
    }

    private void OnClientDisconnected(ulong clientId)
    {
        serverFlags.Remove(clientId);
        syncedClients.Remove(clientId);
    }

    // ==================================================
    // ĐỒNG BỘ TRẠNG THÁI
    // ==================================================

    private void BroadcastState(NetworkManager network)
    {
        if (!network || !network.IsServer || network.CustomMessagingManager == null)
            return;

        sbyte weather = (sbyte)Mathf.Clamp(ZimboDayNightWeather.DebugWeatherOverride, -1, 4);
        float scale = ZimboWorldTime.AdminTimeScale;
        bool paused = ZimboOnlineWorldEnemySpawner.AdminSpawningPaused;

        scratchIds.Clear();
        scratchIds.AddRange(network.ConnectedClientsIds);

        foreach (ulong id in scratchIds)
        {
            ZimboAdminFlags flags = FlagsOf(id);

            if (IsAdmin(id))
                flags |= ZimboAdminFlags.Admin;

            syncedClients.Add(id);

            if (id == network.LocalClientId)
            {
                if (network.IsClient)
                    ApplyState(flags, weather, scale, paused);

                continue;
            }

            using (FastBufferWriter writer = new FastBufferWriter(32, Allocator.Temp))
            {
                writer.WriteValueSafe((byte)flags);
                writer.WriteValueSafe(weather);
                writer.WriteValueSafe(scale);
                writer.WriteValueSafe(paused);
                network.CustomMessagingManager.SendNamedMessage(StateMessage, id, writer, NetworkDelivery.ReliableSequenced);
            }
        }
    }

    private void OnStateMessage(ulong senderClientId, FastBufferReader reader)
    {
        try
        {
            reader.ReadValueSafe(out byte flags);
            reader.ReadValueSafe(out sbyte weather);
            reader.ReadValueSafe(out float scale);
            reader.ReadValueSafe(out bool paused);
            ApplyState((ZimboAdminFlags)flags, weather, scale, paused);
        }
        catch (Exception)
        {
            // Gói hỏng: bỏ qua.
        }
    }

    private static void ApplyState(ZimboAdminFlags flags, int weather, float scale, bool paused)
    {
        LocalFlags = flags;
        WeatherOverride = weather;
        TimeScale = scale;
        SpawningPaused = paused;

        // Thời tiết tính riêng trên từng máy: Client dùng cùng giá trị ép của Server.
        ZimboDayNightWeather.DebugWeatherOverride = weather;

        StateChanged?.Invoke();
    }

    private void OnReplyMessage(ulong senderClientId, FastBufferReader reader)
    {
        try
        {
            reader.ReadValueSafe(out bool ok);
            reader.ReadValueSafe(out string text);
            ShowReply(text, ok);
        }
        catch (Exception)
        {
            // Gói hỏng: bỏ qua.
        }
    }

    private static void ShowReply(string text, bool ok)
    {
        if (string.IsNullOrEmpty(text))
            return;

        LastReply = text;
        LastReplyOk = ok;

        foreach (string line in text.Split('\n'))
        {
            if (line.Length > 0)
                ZimboOnlineChat.ShowLocal(line, ok ? ZimboChatKind.System : ZimboChatKind.Death);
        }

        ReplyReceived?.Invoke(text, ok);
    }

    private void Reply(ulong clientId, string text, bool ok)
    {
        NetworkManager network = NetworkManager.Singleton;

        if (string.IsNullOrEmpty(text) || !network || !network.IsServer)
            return;

        if (clientId == network.LocalClientId)
        {
            if (network.IsClient)
                ShowReply(text, ok);

            return;
        }

        if (network.CustomMessagingManager == null)
            return;

        using (FastBufferWriter writer = new FastBufferWriter(256, Allocator.Temp, 16384))
        {
            writer.WriteValueSafe(ok);
            writer.WriteValueSafe(text);
            network.CustomMessagingManager.SendNamedMessage(ReplyMessage, clientId, writer, NetworkDelivery.ReliableSequenced);
        }
    }

    // ==================================================
    // THỰC THI LỆNH (Server)
    // ==================================================

    private void OnCommandMessage(ulong senderClientId, FastBufferReader reader)
    {
        try
        {
            reader.ReadValueSafe(out string line);
            Execute(senderClientId, line);
        }
        catch (Exception)
        {
            // Gói hỏng: bỏ qua.
        }
    }

    private void Execute(ulong sender, string line)
    {
        if (!ServerActive || string.IsNullOrWhiteSpace(line))
            return;

        line = line.Trim();

        if (line.Length > MaxCommandLength)
            line = line.Substring(0, MaxCommandLength);

        if (line[0] == '/')
            line = line.Substring(1);

        List<string> args = Tokenize(line);

        if (args.Count == 0)
            return;

        string name = args[0];
        args.RemoveAt(0);

        if (!commandLookup.TryGetValue(name, out Command command))
        {
            Reply(sender, "Unknown command /" + name + ". Type /help.", false);
            return;
        }

        if (!command.everyone && !IsAdmin(sender))
        {
            Reply(sender, "You are not an admin. Ask the host for /op.", false);
            return;
        }

        try
        {
            string result = command.run(sender, args);
            Reply(sender, result, true);
        }
        catch (CommandError error)
        {
            Reply(sender, error.Message + (string.IsNullOrEmpty(command.usage) ? string.Empty : "\nUsage: /" + command.name + " " + command.usage), false);
        }
        catch (Exception exception)
        {
            Debug.LogException(exception, this);
            Reply(sender, "/" + command.name + " failed: " + exception.Message, false);
        }
    }

    private static List<string> Tokenize(string line)
    {
        List<string> result = new List<string>();
        StringBuilder current = new StringBuilder();
        bool quoted = false;

        foreach (char c in line)
        {
            if (c == '"')
            {
                quoted = !quoted;
                continue;
            }

            if (char.IsWhiteSpace(c) && !quoted)
            {
                if (current.Length > 0)
                {
                    result.Add(current.ToString());
                    current.Clear();
                }

                continue;
            }

            current.Append(c);
        }

        if (current.Length > 0)
            result.Add(current.ToString());

        return result;
    }

    private void Add(string name, string usage, string help, CommandHandler run, bool everyone = false, params string[] aliases)
    {
        Command command = new Command
        {
            name = name,
            usage = usage,
            help = help,
            run = run,
            everyone = everyone,
            aliases = aliases ?? new string[0]
        };

        commands.Add(command);
        commandLookup[name] = command;

        foreach (string alias in command.aliases)
            commandLookup[alias] = command;
    }

    private void RegisterCommands()
    {
        commands.Clear();
        commandLookup.Clear();

        Add("help", "[command]", "List commands or show one command.", CmdHelp, true, "?", "commands");

        // Vật phẩm
        Add("give", "<item> [amount] [player|all]", "Give items (id or name).", CmdGive, false, "i");
        Add("take", "<item> [amount|all] [player|all]", "Take items away.", CmdTake);
        Add("clearinv", "[player|all]", "Remove every item from the inventory.", CmdClearInventory, false, "clear");
        Add("items", "[filter]", "List item ids.", CmdItems);
        Add("money", "<amount> [player|all]", "Give money.", CmdMoney, false, "coins");

        // Player
        Add("heal", "[player|all]", "Full HP, hunger and thirst (revives the dead).", CmdHeal);
        Add("feed", "[player|all]", "Fill hunger and thirst.", CmdFeed);
        Add("revive", "[player|all]", "Revive a dead player in place (keeps items).", CmdRevive);
        Add("kill", "[player|all]", "Kill a player.", CmdKill);
        Add("god", "[on|off] [player|all]", "No damage, no hunger/thirst.", (s, a) => CmdToggle(s, a, ZimboAdminFlags.God, "God mode"));
        Add("ammo", "[on|off] [player|all]", "Infinite ammo.", (s, a) => CmdToggle(s, a, ZimboAdminFlags.InfiniteAmmo, "Infinite ammo"), false, "infammo");
        Add("freebuild", "[on|off] [player|all]", "Build anywhere without using items.", (s, a) => CmdToggle(s, a, ZimboAdminFlags.FreeBuild, "Free build"), false, "build");
        Add("notarget", "[on|off] [player|all]", "Zimbo ignore the player (no chasing, no attacks).", (s, a) => CmdToggle(s, a, ZimboAdminFlags.NoTarget, "No target"), false, "ignore", "invisible");
        Add("creative", "[on|off] [player|all]", "God + infinite ammo + free build.", (s, a) => CmdToggle(s, a, ZimboAdminFlags.Creative, "Creative mode"), false, "gm");
        Add("xp", "<amount> [player|all]", "Give XP.", CmdXp);
        Add("level", "<level> [player|all]", "Set level (level-ups grant card picks).", CmdLevel, false, "lvl");
        Add("cards", "<count> [player|all]", "Grant upgrade card picks.", CmdCards, false, "card");
        Add("tp", "<player> | <x> <z> [player] | <player> <target>", "Teleport.", CmdTeleport, false, "teleport");
        Add("bring", "<player|all>", "Teleport players to you.", CmdBring, false, "tphere");

        // World
        Add("time", "[set HH:MM | day | noon | dusk | night | midnight | add <hours> | speed <x> | freeze | resume]", "Show or change world time.", CmdTime);
        Add("weather", "<clear|cloudy|rain|storm|fog|auto>", "Force the weather for everyone.", CmdWeather);
        Add("bloodmoon", "[start|end]", "Jump to the next Blood Moon night (or end it).", CmdBloodMoon, false, "bm");
        Add("spawn", "[type|list] [count] [player]", "Summon Zimbo near a player.", CmdSpawn, false, "summon");
        Add("killzimbo", "[radius]", "Kill every Zimbo (or within radius of you).", CmdKillZimbo, false, "killall", "butcher");
        Add("spawning", "<on|off>", "Turn natural Zimbo spawning on or off.", CmdSpawning);
        Add("supplydrop", "", "Drop a supply crate now.", CmdSupplyDrop, false, "drop");
        Add("pvp", "<on|off>", "Friendly fire between players.", CmdPvp);
        Add("save", "", "Save the world now.", CmdSave);
        Add("announce", "<text>", "Send an announcement to everyone.", CmdAnnounce, false, "say", "broadcast");

        // Quyền
        Add("op", "<player>", "Give admin rights (host only).", CmdOp);
        Add("deop", "<player|all>", "Remove admin rights (host only).", CmdDeop, false, "unop");
        Add("admins", "", "List admins and active modes.", CmdAdmins, true, "who", "players");
        Add("admin", "", "Open the admin panel (F7).", (s, a) => "Admin panel: press F7.", true, "panel");
    }

    // ==================================================
    // TIỆN ÍCH CHO LỆNH
    // ==================================================

    private static NetworkManager Network => NetworkManager.Singleton;

    private static bool IsPlayerToken(string token)
    {
        if (string.IsNullOrEmpty(token))
            return false;

        string lower = token.ToLowerInvariant();
        return lower == "me" || lower == "all" || lower == "@a" || lower == "@s" || lower == "@p" || TryFindPlayer(token, out _);
    }

    private static bool TryFindPlayer(string token, out ulong clientId)
    {
        clientId = 0;
        NetworkManager network = Network;

        if (!network || string.IsNullOrEmpty(token))
            return false;

        // #ID hoặc số ID kết nối.
        string idText = token.StartsWith("#") ? token.Substring(1) : token;

        if (ulong.TryParse(idText, NumberStyles.Integer, CultureInfo.InvariantCulture, out ulong id) &&
            token.StartsWith("#") &&
            network.ConnectedClients.ContainsKey(id))
        {
            clientId = id;
            return true;
        }

        ulong match = 0;
        int matches = 0;

        foreach (ulong candidate in network.ConnectedClientsIds)
        {
            string name = ZimboOnlineChat.NameOf(candidate);

            if (string.Equals(name, token, StringComparison.OrdinalIgnoreCase))
            {
                clientId = candidate;
                return true;
            }

            if (name.StartsWith(token, StringComparison.OrdinalIgnoreCase))
            {
                match = candidate;
                matches++;
            }
        }

        if (matches == 1)
        {
            clientId = match;
            return true;
        }

        return false;
    }

    /// <summary>Đọc danh sách Player từ token (me, all, tên, #id). Token rỗng = người gõ.</summary>
    private static List<ulong> ResolvePlayers(ulong sender, string token)
    {
        List<ulong> result = new List<ulong>();
        NetworkManager network = Network;

        if (string.IsNullOrEmpty(token) || token.Equals("me", StringComparison.OrdinalIgnoreCase) || token == "@s" || token == "@p")
        {
            result.Add(sender);
            return result;
        }

        if (token.Equals("all", StringComparison.OrdinalIgnoreCase) || token == "@a")
        {
            result.AddRange(network.ConnectedClientsIds);
            return result;
        }

        if (!TryFindPlayer(token, out ulong id))
            throw new CommandError("Player not found: " + token);

        result.Add(id);
        return result;
    }

    private static T PlayerComponent<T>(ulong clientId) where T : Component
    {
        NetworkManager network = Network;

        if (!network ||
            !network.ConnectedClients.TryGetValue(clientId, out NetworkClient client) ||
            !client.PlayerObject)
        {
            return null;
        }

        return client.PlayerObject.GetComponent<T>();
    }

    private static Transform PlayerTransform(ulong clientId)
    {
        NetworkManager network = Network;

        return network &&
               network.ConnectedClients.TryGetValue(clientId, out NetworkClient client) &&
               client.PlayerObject
            ? client.PlayerObject.transform
            : null;
    }

    private static string Names(List<ulong> ids)
    {
        if (ids.Count > 3)
            return ids.Count + " players";

        StringBuilder builder = new StringBuilder();

        for (int i = 0; i < ids.Count; i++)
        {
            if (i > 0)
                builder.Append(", ");

            builder.Append(ZimboOnlineChat.NameOf(ids[i]));
        }

        return builder.ToString();
    }

    private static int ParseInt(string text, string what, int min, int max)
    {
        if (!int.TryParse(text, NumberStyles.Integer, CultureInfo.InvariantCulture, out int value))
            throw new CommandError(what + " must be a number: " + text);

        return Mathf.Clamp(value, min, max);
    }

    private static float ParseFloat(string text, string what)
    {
        if (!float.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out float value) ||
            float.IsNaN(value) || float.IsInfinity(value))
        {
            throw new CommandError(what + " must be a number: " + text);
        }

        return value;
    }

    private static string Arg(List<string> args, int index)
    {
        return index < args.Count ? args[index] : null;
    }

    private static ZimboItemDatabase Database(ulong sender)
    {
        ZimboOnlineInventory inventory = PlayerComponent<ZimboOnlineInventory>(sender);

        if (inventory && inventory.Database)
            return inventory.Database;

        NetworkManager network = Network;

        if (network)
        {
            foreach (NetworkClient client in network.ConnectedClientsList)
            {
                ZimboOnlineInventory other = client.PlayerObject ? client.PlayerObject.GetComponent<ZimboOnlineInventory>() : null;

                if (other && other.Database)
                    return other.Database;
            }
        }

        throw new CommandError("Item database is not ready");
    }

    private static string Simplify(string text)
    {
        if (string.IsNullOrEmpty(text))
            return string.Empty;

        StringBuilder builder = new StringBuilder(text.Length);

        foreach (char c in text)
        {
            if (char.IsLetterOrDigit(c))
                builder.Append(char.ToLowerInvariant(c));
        }

        return builder.ToString();
    }

    /// <summary>Tìm Item theo ID, tên hiển thị, hoặc một phần duy nhất của ID/tên.</summary>
    private static ZimboItemDefinition ResolveItem(ulong sender, string token)
    {
        if (string.IsNullOrEmpty(token))
            throw new CommandError("Missing item");

        ZimboItemDatabase database = Database(sender);

        if (database.TryGetItem(token, out ZimboItemDefinition exact) && exact)
            return exact;

        string key = Simplify(token);
        List<ZimboItemDefinition> partial = new List<ZimboItemDefinition>();

        foreach (ZimboItemDefinition item in database.Items)
        {
            if (!item)
                continue;

            string id = Simplify(item.ItemId);
            string name = Simplify(item.DisplayName);

            if (id == key || name == key)
                return item;

            if (id.Contains(key) || name.Contains(key))
                partial.Add(item);
        }

        if (partial.Count == 1)
            return partial[0];

        if (partial.Count == 0)
            throw new CommandError("Item not found: " + token + " (try /items)");

        StringBuilder builder = new StringBuilder("Several items match '" + token + "': ");

        for (int i = 0; i < partial.Count && i < 6; i++)
        {
            if (i > 0)
                builder.Append(", ");

            builder.Append(partial[i].ItemId);
        }

        throw new CommandError(builder.ToString());
    }

    /// <summary>Đọc "[on|off] [player]" cho các lệnh bật/tắt.</summary>
    private static List<ulong> ReadToggle(ulong sender, List<string> args, out bool? value)
    {
        value = null;
        string first = Arg(args, 0);
        int playerIndex = 0;

        if (first != null)
        {
            string lower = first.ToLowerInvariant();

            if (lower == "on" || lower == "true" || lower == "1" || lower == "enable")
            {
                value = true;
                playerIndex = 1;
            }
            else if (lower == "off" || lower == "false" || lower == "0" || lower == "disable")
            {
                value = false;
                playerIndex = 1;
            }
        }

        return ResolvePlayers(sender, Arg(args, playerIndex));
    }

    private static bool ReadOnOff(string token)
    {
        string lower = (token ?? string.Empty).ToLowerInvariant();

        if (lower == "on" || lower == "true" || lower == "1" || lower == "enable")
            return true;

        if (lower == "off" || lower == "false" || lower == "0" || lower == "disable")
            return false;

        throw new CommandError("Expected on or off");
    }

    private void MarkDirty()
    {
        stateDirty = true;
    }

    // ==================================================
    // LỆNH
    // ==================================================

    private string CmdHelp(ulong sender, List<string> args)
    {
        string topic = Arg(args, 0);

        if (!string.IsNullOrEmpty(topic))
        {
            if (topic.StartsWith("/"))
                topic = topic.Substring(1);

            if (!commandLookup.TryGetValue(topic, out Command command))
                throw new CommandError("Unknown command: " + topic);

            string aliases = command.aliases.Length > 0 ? " (also /" + string.Join(", /", command.aliases) + ")" : string.Empty;
            return "/" + command.name + " " + command.usage + "\n" + command.help + aliases;
        }

        bool admin = IsAdmin(sender);
        StringBuilder builder = new StringBuilder(admin ? "Admin commands (F7 opens the panel):" : "Commands:");

        foreach (Command command in commands)
        {
            if (!admin && !command.everyone)
                continue;

            builder.Append("\n/").Append(command.name);

            if (!string.IsNullOrEmpty(command.usage))
                builder.Append(' ').Append(command.usage);
        }

        if (!admin)
            builder.Append("\nOnly the host and players given /op can use admin commands.");

        return builder.ToString();
    }

    private string CmdGive(ulong sender, List<string> args)
    {
        ZimboItemDefinition item = ResolveItem(sender, Arg(args, 0));
        int amount = 1;
        int playerIndex = 1;

        if (Arg(args, 1) != null && int.TryParse(args[1], NumberStyles.Integer, CultureInfo.InvariantCulture, out int parsed))
        {
            amount = Mathf.Clamp(parsed, 1, 9999);
            playerIndex = 2;
        }

        List<ulong> targets = ResolvePlayers(sender, Arg(args, playerIndex));
        int totalDropped = 0;
        int totalAdded = 0;

        foreach (ulong id in targets)
        {
            ZimboOnlineInventory inventory = PlayerComponent<ZimboOnlineInventory>(id);

            if (!inventory)
                continue;

            int added = inventory.TryAddItemServer(item.ItemId, amount);
            int leftover = amount - added;
            totalAdded += added;

            // Túi đầy: phần còn lại rơi xuống chân Player.
            if (leftover > 0)
            {
                ZimboOnlineWorldItemStore store = ZimboOnlineWorldItemStore.Instance;

                if (store && store.WorldItemPrefab &&
                    ZimboWorldItem.SpawnServer(store.WorldItemPrefab, item.ItemId, leftover, inventory.transform.position + Vector3.up * 0.5f, true))
                {
                    totalDropped += leftover;
                }
            }

            if (id != sender)
                Reply(id, ZimboOnlineChat.NameOf(sender) + " gave you " + amount + " x " + item.DisplayName, true);
        }

        return "Gave " + amount + " x " + item.DisplayName + " to " + Names(targets) +
               (totalDropped > 0 ? " (" + totalDropped + " dropped on the ground, bag full)" : string.Empty);
    }

    private string CmdTake(ulong sender, List<string> args)
    {
        ZimboItemDefinition item = ResolveItem(sender, Arg(args, 0));
        int amount = int.MaxValue;
        int playerIndex = 1;
        string second = Arg(args, 1);

        if (second != null)
        {
            if (second.Equals("all", StringComparison.OrdinalIgnoreCase) && Arg(args, 2) != null)
            {
                playerIndex = 2;
            }
            else if (int.TryParse(second, NumberStyles.Integer, CultureInfo.InvariantCulture, out int parsed))
            {
                amount = Mathf.Max(1, parsed);
                playerIndex = 2;
            }
        }

        List<ulong> targets = ResolvePlayers(sender, Arg(args, playerIndex));
        int taken = 0;

        foreach (ulong id in targets)
        {
            ZimboOnlineInventory inventory = PlayerComponent<ZimboOnlineInventory>(id);

            if (!inventory)
                continue;

            int count = Mathf.Min(amount, inventory.CountItem(item.ItemId));

            if (count > 0 && inventory.TryRemoveItemServer(item.ItemId, count))
                taken += count;
        }

        return "Took " + taken + " x " + item.DisplayName + " from " + Names(targets);
    }

    private string CmdClearInventory(ulong sender, List<string> args)
    {
        List<ulong> targets = ResolvePlayers(sender, Arg(args, 0));
        ZimboItemDatabase database = Database(sender);
        int removed = 0;

        foreach (ulong id in targets)
        {
            ZimboOnlineInventory inventory = PlayerComponent<ZimboOnlineInventory>(id);

            if (!inventory)
                continue;

            foreach (ZimboItemDefinition item in database.Items)
            {
                if (!item)
                    continue;

                int count = inventory.CountItem(item.ItemId);

                if (count > 0 && inventory.TryRemoveItemServer(item.ItemId, count))
                    removed += count;
            }
        }

        return "Cleared " + removed + " items from " + Names(targets);
    }

    private string CmdItems(ulong sender, List<string> args)
    {
        ZimboItemDatabase database = Database(sender);
        string filter = Simplify(Arg(args, 0));
        StringBuilder builder = new StringBuilder();
        int shown = 0;
        int total = 0;

        foreach (ZimboItemDefinition item in database.Items)
        {
            if (!item)
                continue;

            if (filter.Length > 0 &&
                !Simplify(item.ItemId).Contains(filter) &&
                !Simplify(item.DisplayName).Contains(filter))
            {
                continue;
            }

            total++;

            if (shown >= 40)
                continue;

            builder.Append(shown == 0 ? string.Empty : "\n").Append(item.ItemId).Append("  (").Append(item.DisplayName).Append(')');
            shown++;
        }

        if (total == 0)
            return "No item matches.";

        if (total > shown)
            builder.Append("\n... ").Append(total - shown).Append(" more, add a filter: /items rifle");

        return builder.ToString();
    }

    private string CmdMoney(ulong sender, List<string> args)
    {
        int amount = ParseInt(Arg(args, 0) ?? string.Empty, "Amount", 1, 1000000);
        List<ulong> targets = ResolvePlayers(sender, Arg(args, 1));

        foreach (ulong id in targets)
        {
            ZimboOnlinePlayerSurvival survival = PlayerComponent<ZimboOnlinePlayerSurvival>(id);

            if (survival)
                survival.AddMoneyServer(amount);
        }

        return "Gave $" + amount + " to " + Names(targets);
    }

    private string CmdHeal(ulong sender, List<string> args)
    {
        List<ulong> targets = ResolvePlayers(sender, Arg(args, 0));

        foreach (ulong id in targets)
        {
            ZimboOnlinePlayerSurvival survival = PlayerComponent<ZimboOnlinePlayerSurvival>(id);

            if (survival)
                survival.AdminRestoreServer(true);
        }

        return "Healed " + Names(targets);
    }

    private string CmdFeed(ulong sender, List<string> args)
    {
        List<ulong> targets = ResolvePlayers(sender, Arg(args, 0));

        foreach (ulong id in targets)
        {
            ZimboOnlinePlayerSurvival survival = PlayerComponent<ZimboOnlinePlayerSurvival>(id);

            if (survival)
                survival.RestoreStatsServer(survival.MaxHunger, survival.MaxThirst);
        }

        return "Fed " + Names(targets);
    }

    private string CmdRevive(ulong sender, List<string> args)
    {
        List<ulong> targets = ResolvePlayers(sender, Arg(args, 0));
        int revived = 0;

        foreach (ulong id in targets)
        {
            ZimboOnlinePlayerSurvival survival = PlayerComponent<ZimboOnlinePlayerSurvival>(id);

            if (survival && survival.IsDead)
            {
                survival.AdminRestoreServer(true);
                revived++;
            }
        }

        return "Revived " + revived + " player(s)";
    }

    private string CmdKill(ulong sender, List<string> args)
    {
        List<ulong> targets = ResolvePlayers(sender, Arg(args, 0));

        bypassGod = true;

        try
        {
            foreach (ulong id in targets)
            {
                ZimboOnlinePlayerHealth health = PlayerComponent<ZimboOnlinePlayerHealth>(id);

                if (health && !health.IsDead)
                    health.TakeServerDamage(health.MaxHealth * 100f + 100000f);
            }
        }
        finally
        {
            bypassGod = false;
        }

        return "Killed " + Names(targets);
    }

    private string CmdToggle(ulong sender, List<string> args, ZimboAdminFlags mode, string label)
    {
        List<ulong> targets = ReadToggle(sender, args, out bool? value);

        // Không ghi rõ on/off: đảo trạng thái theo người đầu tiên.
        bool enable = value ?? (FlagsOf(targets[0]) & mode) != mode;

        foreach (ulong id in targets)
        {
            ZimboAdminFlags flags = FlagsOf(id);
            flags = enable ? flags | mode : flags & ~mode;
            serverFlags[id] = flags;

            if (id != sender)
                Reply(id, label + " " + (enable ? "enabled" : "disabled") + " by " + ZimboOnlineChat.NameOf(sender), true);
        }

        MarkDirty();
        return label + " " + (enable ? "ON" : "OFF") + " for " + Names(targets);
    }

    private string CmdXp(ulong sender, List<string> args)
    {
        int amount = ParseInt(Arg(args, 0) ?? string.Empty, "Amount", 1, 10000000);
        List<ulong> targets = ResolvePlayers(sender, Arg(args, 1));

        foreach (ulong id in targets)
        {
            ZimboOnlinePlayerProgression progression = PlayerComponent<ZimboOnlinePlayerProgression>(id);

            if (progression)
                progression.AddXpServer(amount);
        }

        return "Gave " + amount + " XP to " + Names(targets);
    }

    private string CmdLevel(ulong sender, List<string> args)
    {
        int level = ParseInt(Arg(args, 0) ?? string.Empty, "Level", 1, 999);
        List<ulong> targets = ResolvePlayers(sender, Arg(args, 1));

        foreach (ulong id in targets)
        {
            ZimboOnlinePlayerProgression progression = PlayerComponent<ZimboOnlinePlayerProgression>(id);

            if (progression)
                progression.AdminSetLevelServer(level);
        }

        return "Set level " + level + " for " + Names(targets);
    }

    private string CmdCards(ulong sender, List<string> args)
    {
        int count = ParseInt(Arg(args, 0) ?? "1", "Count", 1, 99);
        List<ulong> targets = ResolvePlayers(sender, Arg(args, 1));

        foreach (ulong id in targets)
        {
            ZimboOnlinePlayerProgression progression = PlayerComponent<ZimboOnlinePlayerProgression>(id);

            if (progression)
                progression.AdminAddPendingCardsServer(count);
        }

        return "Granted " + count + " upgrade card pick(s) to " + Names(targets);
    }

    private static void Teleport(ulong clientId, Vector3 position)
    {
        ZimboOnlinePlayerBridge bridge = PlayerComponent<ZimboOnlinePlayerBridge>(clientId);

        if (!bridge || !bridge.TeleportServer(position))
            throw new CommandError("Cannot teleport " + ZimboOnlineChat.NameOf(clientId));
    }

    private string CmdTeleport(ulong sender, List<string> args)
    {
        if (args.Count == 0)
            throw new CommandError("Missing target");

        // /tp x z [player]
        if (args.Count >= 2 &&
            float.TryParse(args[0], NumberStyles.Float, CultureInfo.InvariantCulture, out float x) &&
            float.TryParse(args[1], NumberStyles.Float, CultureInfo.InvariantCulture, out float z))
        {
            List<ulong> who = ResolvePlayers(sender, Arg(args, 2));

            foreach (ulong id in who)
            {
                Transform current = PlayerTransform(id);
                Teleport(id, new Vector3(x, current ? current.position.y : 0f, z));
            }

            return "Teleported " + Names(who) + " to " + x.ToString("0.#", CultureInfo.InvariantCulture) + ", " + z.ToString("0.#", CultureInfo.InvariantCulture);
        }

        // /tp target   hoặc   /tp player target
        List<ulong> movers = args.Count >= 2 ? ResolvePlayers(sender, args[0]) : new List<ulong> { sender };
        List<ulong> destination = ResolvePlayers(sender, args.Count >= 2 ? args[1] : args[0]);

        if (destination.Count != 1)
            throw new CommandError("Teleport target must be one player");

        Transform target = PlayerTransform(destination[0]);

        if (!target)
            throw new CommandError("Target has no body yet");

        foreach (ulong id in movers)
        {
            if (id != destination[0])
                Teleport(id, target.position + new Vector3(UnityEngine.Random.Range(-0.6f, 0.6f), 0f, UnityEngine.Random.Range(-0.6f, 0.6f)));
        }

        return "Teleported " + Names(movers) + " to " + ZimboOnlineChat.NameOf(destination[0]);
    }

    private string CmdBring(ulong sender, List<string> args)
    {
        List<ulong> movers = ResolvePlayers(sender, Arg(args, 0) ?? "all");
        Transform target = PlayerTransform(sender);

        if (!target)
            throw new CommandError("You have no body yet");

        int moved = 0;

        foreach (ulong id in movers)
        {
            if (id == sender)
                continue;

            Teleport(id, target.position + new Vector3(UnityEngine.Random.Range(-1f, 1f), 0f, UnityEngine.Random.Range(-1f, 1f)));
            moved++;
        }

        return "Brought " + moved + " player(s) to you";
    }

    private static ZimboWorldTime Clock()
    {
        ZimboWorldTime clock = ZimboWorldTime.Instance;

        if (!clock || !clock.IsInitialized)
            throw new CommandError("World time is not ready");

        return clock;
    }

    private static string DescribeTime(ZimboWorldTime clock)
    {
        string speed = ZimboWorldTime.AdminTimeScale <= 0f
            ? "frozen"
            : "x" + ZimboWorldTime.AdminTimeScale.ToString("0.##", CultureInfo.InvariantCulture);

        return "World time " + clock.FormattedTime + " (" + (clock.IsBloodMoonNight ? "Blood Moon" : clock.IsDaytime ? "day" : "night") + ", speed " + speed + ")";
    }

    private string CmdTime(ulong sender, List<string> args)
    {
        ZimboWorldTime clock = Clock();
        string mode = (Arg(args, 0) ?? string.Empty).ToLowerInvariant();

        switch (mode)
        {
            case "":
            case "get":
            case "query":
                return DescribeTime(clock);

            case "day":
            case "morning":
                clock.AdminJumpToHour(clock.DayStartHour + 2);
                break;

            case "dawn":
                clock.AdminJumpToHour(clock.DayStartHour);
                break;

            case "noon":
                clock.AdminJumpToHour(12);
                break;

            case "dusk":
            case "evening":
                clock.AdminJumpToHour(Mathf.Max(0, clock.NightStartHour - 1));
                break;

            case "night":
                clock.AdminJumpToHour(clock.NightStartHour + 1);
                break;

            case "midnight":
                clock.AdminJumpToHour(0);
                break;

            case "add":
            {
                float hours = ParseFloat(Arg(args, 1) ?? string.Empty, "Hours");

                if (hours <= 0f || hours > 24f * 60f)
                    throw new CommandError("Hours must be between 0 and 1440 (time only moves forward)");

                clock.AdminAdvanceTo(clock.CurrentDateTime.AddHours(hours));
                break;
            }

            case "speed":
            {
                float speed = Mathf.Clamp(ParseFloat(Arg(args, 1) ?? string.Empty, "Speed"), 0f, 100f);
                ZimboWorldTime.AdminTimeScale = speed;
                MarkDirty();
                break;
            }

            case "freeze":
            case "stop":
            case "pause":
                ZimboWorldTime.AdminTimeScale = 0f;
                MarkDirty();
                break;

            case "resume":
            case "unfreeze":
            case "normal":
                ZimboWorldTime.AdminTimeScale = 1f;
                MarkDirty();
                break;

            case "set":
            default:
            {
                string text = mode == "set" ? Arg(args, 1) : Arg(args, 0);

                if (string.IsNullOrEmpty(text))
                    throw new CommandError("Missing hour");

                string[] parts = text.Split(':');
                int hour = ParseInt(parts[0], "Hour", 0, 23);
                int minute = parts.Length > 1 ? ParseInt(parts[1], "Minute", 0, 59) : 0;
                clock.AdminJumpToHour(hour, minute);
                break;
            }
        }

        return DescribeTime(clock);
    }

    private string CmdWeather(ulong sender, List<string> args)
    {
        string mode = (Arg(args, 0) ?? string.Empty).ToLowerInvariant();
        int value;

        switch (mode)
        {
            case "auto":
            case "natural":
            case "reset":
                value = -1;
                break;
            case "clear":
            case "sun":
            case "sunny":
                value = (int)ZimboDayNightWeather.Weather.Clear;
                break;
            case "cloudy":
            case "cloud":
            case "clouds":
                value = (int)ZimboDayNightWeather.Weather.Cloudy;
                break;
            case "rain":
                value = (int)ZimboDayNightWeather.Weather.Rain;
                break;
            case "storm":
            case "thunder":
                value = (int)ZimboDayNightWeather.Weather.Storm;
                break;
            case "fog":
            case "foggy":
                value = (int)ZimboDayNightWeather.Weather.Fog;
                break;
            default:
                throw new CommandError("Unknown weather: " + mode);
        }

        ZimboDayNightWeather.DebugWeatherOverride = value;
        MarkDirty();
        return value < 0 ? "Weather back to natural" : "Weather forced to " + (ZimboDayNightWeather.Weather)value;
    }

    private string CmdBloodMoon(ulong sender, List<string> args)
    {
        ZimboWorldTime clock = Clock();
        string mode = (Arg(args, 0) ?? "start").ToLowerInvariant();

        if (mode == "end" || mode == "stop" || mode == "off")
        {
            if (!clock.IsBloodMoonNight)
                return "No Blood Moon right now";

            clock.AdminJumpToHour(clock.DayStartHour);
            return "Blood Moon ended. " + DescribeTime(clock);
        }

        if (clock.IsBloodMoonNight)
            return "Blood Moon is already rising!";

        if (!clock.AdminAdvanceTo(clock.NextBloodMoonStart()))
            throw new CommandError("Could not find the next Blood Moon");

        ZimboOnlineChat.PostEventServer("The Blood Moon rises...");
        return DescribeTime(clock);
    }

    private static ZimboOnlineWorldEnemySpawner Spawner()
    {
        ZimboOnlineWorldEnemySpawner spawner = FindFirstObjectByType<ZimboOnlineWorldEnemySpawner>();

        if (!spawner)
            throw new CommandError("Zimbo spawner not found in this world");

        return spawner;
    }

    private string CmdSpawn(ulong sender, List<string> args)
    {
        ZimboOnlineWorldEnemySpawner spawner = Spawner();
        List<string> types = new List<string>();
        spawner.CopyEnemyTypeIds(types);

        string type = null;
        int index = 0;
        string first = Arg(args, 0);

        if (first != null && first.Equals("list", StringComparison.OrdinalIgnoreCase))
            return "Zimbo types: " + (types.Count > 0 ? string.Join(", ", types) : "(none)");

        // Tên loại (không phải số và không phải tên Player).
        if (first != null && !int.TryParse(first, out _))
        {
            string match = null;

            foreach (string id in types)
            {
                if (id.Equals(first, StringComparison.OrdinalIgnoreCase) ||
                    (match == null && id.IndexOf(first, StringComparison.OrdinalIgnoreCase) >= 0))
                {
                    match = id;
                }
            }

            if (match != null)
            {
                type = match;
                index = 1;
            }
            else if (!first.Equals("random", StringComparison.OrdinalIgnoreCase) && !IsPlayerToken(first))
            {
                throw new CommandError("Unknown Zimbo type: " + first + " (try /spawn list)");
            }
            else if (first.Equals("random", StringComparison.OrdinalIgnoreCase))
            {
                index = 1;
            }
        }

        int count = 1;

        if (Arg(args, index) != null && int.TryParse(args[index], NumberStyles.Integer, CultureInfo.InvariantCulture, out int parsed))
        {
            count = Mathf.Clamp(parsed, 1, 50);
            index++;
        }

        List<ulong> targets = ResolvePlayers(sender, Arg(args, index));
        int spawned = 0;
        string error = null;

        foreach (ulong id in targets)
        {
            Transform target = PlayerTransform(id);

            if (target)
                spawned += spawner.AdminSpawnServer(type, target.position, count, out error);
        }

        if (spawned == 0)
            throw new CommandError(error ?? "Nothing spawned");

        return "Summoned " + spawned + " " + (type ?? "Zimbo") + " near " + Names(targets);
    }

    private string CmdKillZimbo(ulong sender, List<string> args)
    {
        ZimboOnlineWorldEnemySpawner spawner = Spawner();
        float radius = Arg(args, 0) != null ? Mathf.Max(0f, ParseFloat(args[0], "Radius")) : 0f;
        Transform me = PlayerTransform(sender);
        int killed = spawner.AdminKillServer(me ? me.position : Vector3.zero, me ? radius : 0f);
        return "Killed " + killed + " Zimbo" + (radius > 0f ? " within " + radius + "m" : string.Empty);
    }

    private string CmdSpawning(ulong sender, List<string> args)
    {
        bool on = ReadOnOff(Arg(args, 0));
        ZimboOnlineWorldEnemySpawner.AdminSpawningPaused = !on;
        MarkDirty();
        return "Natural Zimbo spawning " + (on ? "ON" : "OFF");
    }

    private string CmdSupplyDrop(ulong sender, List<string> args)
    {
        if (!ZimboSupplyDropEvent.AdminDropNow())
            throw new CommandError("Supply drop is not available");

        return "Supply drop requested";
    }

    private string CmdPvp(ulong sender, List<string> args)
    {
        bool on = ReadOnOff(Arg(args, 0));

        if (!ZimboOnlinePlayerBuilder.SetHostFriendlyFire(on))
            throw new CommandError("Only works while the host is in the world");

        ZimboOnlineChat.PostEventServer("Friendly fire " + (on ? "ON" : "OFF"));
        return "Friendly fire " + (on ? "ON" : "OFF");
    }

    private string CmdSave(ulong sender, List<string> args)
    {
        ZimboWorldSaveSystem.RequestSaveSoon();
        return "World save requested";
    }

    private string CmdAnnounce(ulong sender, List<string> args)
    {
        if (args.Count == 0)
            throw new CommandError("Missing text");

        string text = ZimboOnlineChat.CleanText(string.Join(" ", args), 160);
        ZimboOnlineChat.PostEventServer("[" + ZimboOnlineChat.NameOf(sender) + "] " + text);
        return null;
    }

    /// <summary>Chỉ Host được cấp / gỡ quyền Admin.</summary>
    private static void RequireHost(ulong sender)
    {
        NetworkManager network = Network;

        if (!network || !network.IsHost || sender != network.LocalClientId)
            throw new CommandError("Only the host can give or remove admin rights");
    }

    private string CmdOp(ulong sender, List<string> args)
    {
        RequireHost(sender);
        List<ulong> targets = ResolvePlayers(sender, Arg(args, 0) ?? throw new CommandError("Missing player"));

        foreach (ulong id in targets)
        {
            serverFlags[id] = FlagsOf(id) | ZimboAdminFlags.Admin;

            if (id != sender)
                Reply(id, ZimboOnlineChat.NameOf(sender) + " made you an admin. Press F7 or type /help.", true);
        }

        MarkDirty();
        return Names(targets) + " is now admin";
    }

    private string CmdDeop(ulong sender, List<string> args)
    {
        RequireHost(sender);
        List<ulong> targets = ResolvePlayers(sender, Arg(args, 0) ?? throw new CommandError("Missing player"));
        NetworkManager network = Network;

        foreach (ulong id in targets)
        {
            if (network.IsHost && id == network.LocalClientId)
                continue;

            serverFlags[id] = FlagsOf(id) & ~ZimboAdminFlags.Admin;

            if (id != sender)
                Reply(id, "Your admin rights were removed.", false);
        }

        MarkDirty();
        return "Removed admin from " + Names(targets) + " (the host always stays admin)";
    }

    private string CmdAdmins(ulong sender, List<string> args)
    {
        NetworkManager network = Network;
        StringBuilder builder = new StringBuilder("Players:");

        foreach (ulong id in network.ConnectedClientsIds)
        {
            ZimboAdminFlags flags = FlagsOf(id);
            builder.Append("\n#").Append(id).Append(' ').Append(ZimboOnlineChat.NameOf(id));

            if (IsAdmin(id))
                builder.Append(network.IsHost && id == network.LocalClientId ? " [host]" : " [admin]");

            if ((flags & ZimboAdminFlags.God) != 0)
                builder.Append(" god");

            if ((flags & ZimboAdminFlags.InfiniteAmmo) != 0)
                builder.Append(" ammo");

            if ((flags & ZimboAdminFlags.FreeBuild) != 0)
                builder.Append(" build");

            if ((flags & ZimboAdminFlags.NoTarget) != 0)
                builder.Append(" notarget");
        }

        return builder.ToString();
    }
}
