using System;
using System.Collections.Generic;
using Unity.Netcode;
using UnityEngine;

/// <summary>
/// Dữ liệu sinh tồn và tiến trình của một Player trong World.
/// Lưu trên Server theo token phiên.
/// </summary>
[Serializable]
public sealed class ZimboPlayerStatsData
{
    public string id;
    public float hunger = -1f;
    public float thirst = -1f;
    public int money;
    public int xp;
    public int level = 1;
    public int pendingCards;
    public string cards = string.Empty;

    public ZimboPlayerStatsData Clone()
    {
        return (ZimboPlayerStatsData)MemberwiseClone();
    }
}

/// <summary>
/// Lưu Đói/Khát/Tiền/XP/Level/Thẻ của Player Online theo World.
/// Tự tạo khi cần. Chỉ Server ghi dữ liệu.
/// </summary>
[DisallowMultipleComponent]
[DefaultExecutionOrder(500)]
public sealed class ZimboOnlineWorldPlayerStatsStore :
    MonoBehaviour, IZimboWorldSaveParticipant
{
    [Serializable]
    private sealed class StatsDocument
    {
        public int version = 1;

        public List<ZimboPlayerStatsData> entries =
            new List<ZimboPlayerStatsData>();
    }

    public static ZimboOnlineWorldPlayerStatsStore Instance
    {
        get;
        private set;
    }

    private static bool applicationQuitting;

    // Enter Play Mode tắt Domain Reload: biến static giữ giá trị "đang thoát" từ lần Play trước,
    // khiến hệ thống không tự tạo lại (mất XP, công trình, lưu). Reset mỗi lần Play.
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetQuitFlag() { applicationQuitting = false; }

    private readonly Dictionary<string, ZimboPlayerStatsData> stats =
        new Dictionary<string, ZimboPlayerStatsData>(
            StringComparer.Ordinal
        );

    private ZimboWorldSaveSystem saveSystem;
    private bool registered;

    public string SaveKey =>
        "network.online-player-stats";

    public static ZimboOnlineWorldPlayerStatsStore EnsureInstance()
    {
        if (Instance)
            return Instance;

        if (!Application.isPlaying || applicationQuitting)
            return null;

        ZimboOnlineWorldPlayerStatsStore existing =
            FindFirstObjectByType<ZimboOnlineWorldPlayerStatsStore>();

        if (existing)
        {
            Instance = existing;
            return existing;
        }

        GameObject host =
            new GameObject("Zimbo Player Stats Store (Auto)");

        return host.AddComponent<ZimboOnlineWorldPlayerStatsStore>();
    }

    private void Awake()
    {
        if (Instance && Instance != this)
        {
            enabled = false;
            return;
        }

        Instance = this;
    }

    private void OnApplicationQuit()
    {
        applicationQuitting = true;
    }

    private void OnDestroy()
    {
        if (Instance == this)
            Instance = null;
    }

    private void Start()
    {
        TryRegister();
    }

    private void TryRegister()
    {
        NetworkManager network = NetworkManager.Singleton;

        if (network &&
            network.IsListening &&
            !network.IsServer)
        {
            return;
        }

        if (!saveSystem)
            saveSystem = ZimboWorldSaveSystem.Instance;

        if (!registered &&
            saveSystem &&
            saveSystem.IsReady)
        {
            registered = saveSystem.Register(this);
        }
    }

    public bool TryGetServer(
        string token,
        out ZimboPlayerStatsData data)
    {
        data = null;
        TryRegister();

        if (string.IsNullOrWhiteSpace(token) ||
            !stats.TryGetValue(token, out ZimboPlayerStatsData found))
        {
            return false;
        }

        data = found.Clone();
        return true;
    }

    public void RecordServer(ZimboPlayerStatsData data)
    {
        NetworkManager network = NetworkManager.Singleton;

        if (data == null ||
            string.IsNullOrWhiteSpace(data.id) ||
            !network ||
            !network.IsListening ||
            !network.IsServer)
        {
            return;
        }

        TryRegister();
        stats[data.id] = data.Clone();
    }

    public string CaptureWorldState()
    {
        StatsDocument document = new StatsDocument();

        foreach (ZimboPlayerStatsData entry in stats.Values)
        {
            if (entry != null &&
                !string.IsNullOrWhiteSpace(entry.id))
            {
                document.entries.Add(entry.Clone());
            }
        }

        document.entries.Sort(
            (a, b) => string.CompareOrdinal(a.id, b.id)
        );

        return JsonUtility.ToJson(document);
    }

    public void ApplyWorldState(string json)
    {
        StatsDocument document =
            JsonUtility.FromJson<StatsDocument>(json);

        if (document == null ||
            document.version != 1 ||
            document.entries == null)
        {
            throw new InvalidOperationException(
                "Online Player Stats Save không hợp lệ."
            );
        }

        stats.Clear();

        foreach (ZimboPlayerStatsData entry in document.entries)
        {
            if (entry == null ||
                string.IsNullOrWhiteSpace(entry.id))
            {
                continue;
            }

            entry.cards ??= string.Empty;
            entry.level = Mathf.Max(1, entry.level);
            stats[entry.id] = entry;
        }
    }

    public void InitializeForNewWorld()
    {
        stats.Clear();
    }
}
