
using System;
using System.Collections.Generic;
using Unity.Netcode;
using UnityEngine;

/// <summary>
/// Lưu vị trí Player Online theo World trên Dedicated Server.
///
/// Sử dụng cùng ZimboWorldSaveSystem hiện tại.
/// Không lưu vị trí gameplay trong PlayerPrefs Client.
///
/// Token phiên hiện chỉ dành cho kiểm thử.
/// Hệ thống tài khoản chính thức phải cung cấp danh tính
/// đã được Server xác thực.
/// </summary>
[DisallowMultipleComponent]
[DefaultExecutionOrder(500)]
public sealed class ZimboOnlineWorldPlayerPositionStore :
    MonoBehaviour, IZimboWorldSaveParticipant
{
    [Serializable]
    private sealed class PositionEntry
    {
        public string id;
        public Vector3 position;
    }

    [Serializable]
    private sealed class PositionDocument
    {
        public int version = 1;

        public List<PositionEntry> entries =
            new List<PositionEntry>();
    }

    public static ZimboOnlineWorldPlayerPositionStore Instance
    {
        get;
        private set;
    }

    [Header("1. Save Server")]

    [Tooltip(
        "Ghi Console khi thêm, lưu hoặc khôi phục " +
        "vị trí Player trong World.\n" +
        "Chỉ phục vụ kiểm thử, không đổi gameplay."
    )]
    [SerializeField]
    private bool logPositionStore = false;

    [Tooltip(
        "Lưu World ngay khi Player disconnect.\n" +
        "AutoSave của World vẫn hoạt động riêng.\n" +
        "Bật để giảm khả năng mất vị trí gần nhất."
    )]
    [SerializeField]
    private bool saveOnPlayerDisconnect = true;

    private readonly Dictionary<string, Vector3> positions =
        new Dictionary<string, Vector3>(
            StringComparer.Ordinal
        );

    private ZimboWorldSaveSystem saveSystem;
    private bool registered;

    public string SaveKey =>
        "network.online-player-positions";

    private void Awake()
    {
        if (Instance && Instance != this)
        {
            Debug.LogError(
                "[Zimbo Online Save] " +
                "Trùng Player Position Store.",
                this
            );

            enabled = false;
            return;
        }

        Instance = this;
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

    /// <summary>
    /// Chỉ Server lưu vị trí thực của Player.
    /// Không chấp nhận tọa độ do Client gửi trực tiếp.
    /// </summary>
    public void RecordServerPosition(
        string token,
        Vector3 position)
    {
        NetworkManager network = NetworkManager.Singleton;

        if (!network ||
            !network.IsListening ||
            !network.IsServer ||
            string.IsNullOrWhiteSpace(token) ||
            !IsFinite(position))
        {
            return;
        }

        TryRegister();

        if (!registered)
            return;

        positions[token] = position;
    }

    /// <summary>
    /// Đọc vị trí đã lưu từ WorldSave của Server.
    /// </summary>
    public bool TryGetServerPosition(
        string token,
        out Vector3 position)
    {
        position = default;

        NetworkManager network = NetworkManager.Singleton;

        if (!network ||
            !network.IsListening ||
            !network.IsServer ||
            string.IsNullOrWhiteSpace(token))
        {
            return false;
        }

        TryRegister();

        return registered &&
               positions.TryGetValue(token, out position) &&
               IsFinite(position);
    }

    public void SaveDisconnect()
    {
        NetworkManager network = NetworkManager.Singleton;

        if (!saveOnPlayerDisconnect ||
            !registered ||
            !network ||
            !network.IsListening ||
            !network.IsServer ||
            !saveSystem)
        {
            return;
        }

        if (!saveSystem.SaveNow())
        {
            Debug.LogWarning(
                "[Zimbo Online Save] " +
                "Save World khi disconnect thất bại.",
                this
            );
        }
    }

    /// <summary>
    /// Ghi danh sách vị trí vào tài liệu WorldSave.
    /// Thứ tự được cố định để dễ đối chiếu dữ liệu.
    /// </summary>
    public string CaptureWorldState()
    {
        PositionDocument document =
            new PositionDocument();

        foreach (
            KeyValuePair<string, Vector3> entry
            in positions)
        {
            if (string.IsNullOrWhiteSpace(entry.Key) ||
                !IsFinite(entry.Value))
            {
                continue;
            }

            document.entries.Add(
                new PositionEntry
                {
                    id = entry.Key,
                    position = entry.Value
                }
            );
        }

        document.entries.Sort(
            (a, b) => string.CompareOrdinal(a.id, b.id)
        );

        return JsonUtility.ToJson(document);
    }

    /// <summary>
    /// Khôi phục vị trí của đúng World được mở.
    /// Dữ liệu trùng ID hoặc sai tọa độ bị từ chối.
    /// </summary>
    public void ApplyWorldState(string json)
    {
        PositionDocument document =
            JsonUtility.FromJson<PositionDocument>(json);

        if (document == null ||
            document.version != 1 ||
            document.entries == null)
        {
            throw new InvalidOperationException(
                "Online Player Position Save không hợp lệ."
            );
        }

        Dictionary<string, Vector3> restored =
            new Dictionary<string, Vector3>(
                StringComparer.Ordinal
            );

        foreach (PositionEntry entry in document.entries)
        {
            if (entry == null ||
                string.IsNullOrWhiteSpace(entry.id) ||
                !IsFinite(entry.position) ||
                restored.ContainsKey(entry.id))
            {
                throw new InvalidOperationException(
                    "Save chứa vị trí trống, trùng ID " +
                    "hoặc tọa độ sai."
                );
            }

            restored.Add(
                entry.id,
                entry.position
            );
        }

        positions.Clear();

        foreach (
            KeyValuePair<string, Vector3> entry
            in restored)
        {
            positions.Add(entry.Key, entry.Value);
        }

        if (logPositionStore)
        {
            Debug.Log(
                "[Zimbo Online Save] Đã khôi phục " +
                positions.Count +
                " vị trí Player.",
                this
            );
        }
    }

    public void InitializeForNewWorld()
    {
        positions.Clear();
    }

    private void OnDisable()
    {
        if (registered && saveSystem)
            saveSystem.Unregister(this);

        registered = false;
        saveSystem = null;
    }

    private void OnDestroy()
    {
        if (Instance == this)
            Instance = null;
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
}
