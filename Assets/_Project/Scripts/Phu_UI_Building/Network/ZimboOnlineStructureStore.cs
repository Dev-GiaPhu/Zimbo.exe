using System;
using System.Collections;
using System.Collections.Generic;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.AI;

/// <summary>
/// Dữ liệu một công trình gửi qua mạng.
/// </summary>
public struct ZimboStructureNet : INetworkSerializable
{
    public int id;
    public byte piece;
    public byte rotation;
    public Vector3 position;
    public float health;
    public bool open;

    // Súng tự động: số viên đạn đang nạp.
    public short ammo;

    // Tên người đặt (hiện ở mũi tên chỉ hướng cờ đánh dấu).
    public Unity.Collections.FixedString64Bytes owner;

    public void NetworkSerialize<T>(BufferSerializer<T> serializer) where T : IReaderWriter
    {
        serializer.SerializeValue(ref id);
        serializer.SerializeValue(ref piece);
        serializer.SerializeValue(ref rotation);
        serializer.SerializeValue(ref position);
        serializer.SerializeValue(ref health);
        serializer.SerializeValue(ref open);
        serializer.SerializeValue(ref ammo);
        serializer.SerializeValue(ref owner);
    }
}

/// <summary>
/// Công trình Player xây trong World (tường, cổng).
/// - Server giữ danh sách chính thức, lưu vào WorldSave.
/// - Client nhận toàn bộ khi vào World và từng thay đổi qua RPC
///   của Player (ZimboOnlinePlayerBuilder), tự dựng GameObject.
/// - Cổng tự mở khi Player đứng gần; Zimbo không qua được và
///   cào phá công trình khi bị chặn.
/// - NavMeshObstacle (carve) để Zimbo đi vòng.
/// Tự tạo khi Player vào World.
/// </summary>
[DisallowMultipleComponent]
public sealed class ZimboOnlineStructureStore : MonoBehaviour, IZimboWorldSaveParticipant
{
    [Serializable]
    private sealed class SavedStructure
    {
        public int id;
        public string itemId;
        public int rotation;
        public Vector3 position;
        public float health;
        public bool open;
        public int ammo;
        public string owner;
    }

    [Serializable]
    private sealed class StructureDocument
    {
        public int version = 1;
        public int nextId = 1;
        public List<SavedStructure> entries = new List<SavedStructure>();
    }

    private sealed class Live
    {
        public ZimboStructureNet data;
        public GameObject instance;
        public GameObject closedVisual;
        public GameObject openedVisual;
        public Collider blocker;
        public NavMeshObstacle obstacle;
        public float hitFlash;
        public float openT;
        public bool isGate;
        public ZimboDefenseKind defense;
        public ZimboDefenseVisual defenseVisual;
        public float defenseTimer;
        public double rearmAt;
    }

    // Bản lề cánh cổng (theo mô hình: cột trái, x = -12px / 16).
    private static readonly Vector3 GateHinge = new Vector3(-0.75f, 0f, 0f);
    private const float GateOpenAngle = -90f;
    private const float GateSwingSpeed = 2.6f;

    // Tỉ lệ diện tích chồng lên nhau tối đa (so với công trình nhỏ hơn) vẫn cho đặt.
    private const float MaxOverlapFraction = 0.3f;

    public static ZimboOnlineStructureStore Instance { get; private set; }

    private static bool applicationQuitting;

    // Enter Play Mode tắt Domain Reload: biến static giữ giá trị "đang thoát" từ lần Play trước,
    // khiến hệ thống không tự tạo lại (mất XP, công trình, lưu). Reset mỗi lần Play.
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetQuitFlag() { applicationQuitting = false; }

    [Header("1. Đặt công trình")]

    [Tooltip("Khoảng cách tối đa từ Player tới vị trí đặt.")]
    [Min(1f)]
    [SerializeField]
    private float maxPlaceDistance = 6f;

    [Tooltip("Lưới đặt (đơn vị World).")]
    [Min(0.25f)]
    [SerializeField]
    private float gridSize = 1f;

    [Tooltip("Layer chặn đặt công trình (vật cản, nhà, đồ vật).")]
    [SerializeField]
    private LayerMask blockingLayers = 1 << 7;

    [Header("2. Cổng")]

    [Tooltip("Khoảng cách tối đa (m) từ Player tới cổng để mở/đóng bằng phím Tương tác (F).\nCổng không còn tự mở.")]
    [Min(0.5f)]
    [SerializeField]
    private float gateOpenRadius = 1.8f;

    [Header("3. Zimbo phá công trình")]

    [Tooltip("Zimbo trong bán kính này (tính từ tâm công trình) sẽ cào phá.")]
    [Min(0.2f)]
    [SerializeField]
    private float zombieReach = 1.3f;

    [Tooltip("Sát thương mỗi giây của một Zimbo lên công trình.")]
    [Min(0f)]
    [SerializeField]
    private float zombieDamagePerSecond = 6f;

    [Header("4. Bẫy và súng tự động")]

    [Tooltip("Bẫy chông: sát thương mỗi lần đâm (mỗi 0,5 giây) lên mỗi Zimbo đứng trên bẫy.")]
    [Min(0f)]
    [SerializeField]
    private float spikeDamage = 9f;

    [Tooltip("Bẫy chông: độ bền mất đi mỗi lần đâm trúng một Zimbo.")]
    [Min(0f)]
    [SerializeField]
    private float spikeWear = 3f;

    [Tooltip("Bẫy kẹp: sát thương khi sập.")]
    [Min(0f)]
    [SerializeField]
    private float bearTrapDamage = 70f;

    [Tooltip("Bẫy kẹp: độ bền mất đi mỗi lần sập (độ bền tối đa 100 → dùng được khoảng 100/giá trị này lần).")]
    [Min(0f)]
    [SerializeField]
    private float bearTrapWear = 20f;

    [Tooltip("Bẫy kẹp: tỉ lệ hỏng ngay khi sập (0..1).")]
    [Range(0f, 1f)]
    [SerializeField]
    private float bearTrapBreakChance = 0.08f;

    [Tooltip("Bẫy kẹp: khoảng cách tối đa để giữ E giương lại bẫy (m).")]
    [Min(0.5f)]
    [SerializeField]
    private float bearTrapRearmRange = 2.5f;

    [Tooltip("Súng tự động: sát thương mỗi phát.")]
    [Min(0f)]
    [SerializeField]
    private float turretDamage = 12f;

    [Tooltip("Súng tự động: thời gian giữa hai phát (giây).")]
    [Min(0.05f)]
    [SerializeField]
    private float turretFireInterval = 0.45f;

    [Tooltip("Súng tự động: số viên đạn chứa tối đa.")]
    [Min(1)]
    [SerializeField]
    private int turretCapacity = 60;

    [Tooltip("ID vật phẩm đạn nạp cho súng tự động (1 vật phẩm = 1 viên).")]
    [SerializeField]
    private string turretAmmoItemId = "ammo.box_blue";

    private readonly Dictionary<int, Live> structures = new Dictionary<int, Live>();
    private double defenseClock;
    private readonly List<int> removeBuffer = new List<int>();
    private ZimboBuildCatalog catalog;
    private ZimboWorldSaveSystem saveSystem;
    private bool registered;
    private int nextId = 1;
    private float tickTimer;
    private bool sleepTransitionRunning;
    private string sleepStatusMessage;
    private float sleepStatusClearAt;

    public float GridSize => gridSize;
    public float MaxPlaceDistance => maxPlaceDistance;
    public ZimboBuildCatalog Catalog => catalog ? catalog : (catalog = ZimboBuildCatalog.Load());
    public string SaveKey => "network.online-structures";

    public static ZimboOnlineStructureStore EnsureInstance()
    {
        if (Instance)
            return Instance;

        if (!Application.isPlaying || applicationQuitting)
            return null;

        ZimboOnlineStructureStore existing = FindFirstObjectByType<ZimboOnlineStructureStore>();

        if (existing)
        {
            Instance = existing;
            return existing;
        }

        return new GameObject("Zimbo Structure Store (Auto)").AddComponent<ZimboOnlineStructureStore>();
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

    private void OnDestroy()
    {
        if (Instance == this)
            Instance = null;
    }

    private void OnApplicationQuit()
    {
        applicationQuitting = true;
    }

    private static bool IsServer
    {
        get
        {
            NetworkManager network = NetworkManager.Singleton;
            return network && network.IsListening && network.IsServer;
        }
    }

    private void TryRegister()
    {
        if (registered || !IsServer)
            return;

        if (!saveSystem)
            saveSystem = ZimboWorldSaveSystem.Instance;

        if (saveSystem && saveSystem.IsReady)
            registered = saveSystem.Register(this);
    }

    // ==================================================
    // TRUY VẤN
    // ==================================================

    public Quaternion RotationOf(int steps)
    {
        return Quaternion.Euler(0f, (steps & 3) * 90f, 0f);
    }

    public Vector3 Snap(Vector3 position)
    {
        float g = Mathf.Max(0.25f, gridSize);
        return new Vector3(Mathf.Round(position.x / g) * g, position.y, Mathf.Round(position.z / g) * g);
    }

    /// <summary>Kiểm tra vị trí đặt hợp lệ (Client dùng để tô màu bóng mờ).</summary>
    /// <summary>Có công trình người chơi nằm đè lên điểm này (cộng thêm padding) không.</summary>
    public bool IsBlockedByStructure(Vector3 point, float padding)
    {
        foreach (Live live in structures.Values)
        {
            ZimboBuildCatalog.Piece other = GetPiece(live.data.piece);

            if (other != null && InsideFootprint(point, live.data.position, RotationOf(live.data.rotation), other.footprint, padding))
                return true;
        }

        return false;
    }

    public bool CanPlace(int pieceIndex, Vector3 position, int rotation, out string reason)
    {
        reason = null;
        ZimboBuildCatalog.Piece piece = GetPiece(pieceIndex);

        if (piece == null || !piece.HasVisual)
        {
            reason = "Unknown piece";
            return false;
        }

        Quaternion rot = RotationOf(rotation);
        Vector3 half = new Vector3(piece.footprint.x * 0.5f - 0.05f, 0.8f, piece.footprint.y * 0.5f + 0.05f);
        Vector3 center = position + Vector3.up * 0.9f;

        // Trùng công trình khác.
        foreach (Live live in structures.Values)
        {
            ZimboBuildCatalog.Piece other = GetPiece(live.data.piece);

            if (other == null)
                continue;

            if (Overlaps(position, rot, piece.footprint, live.data.position, RotationOf(live.data.rotation), other.footprint))
            {
                reason = "Blocked by a structure";
                return false;
            }
        }

        Collider[] hits = Physics.OverlapBox(center, half, rot, blockingLayers, QueryTriggerInteraction.Ignore);

        foreach (Collider hit in hits)
        {
            if (hit && !hit.GetComponentInParent<ZimboStructureMarker>())
            {
                reason = "Blocked";
                return false;
            }
        }

        // Không đặt đè lên Player hoặc Zimbo.
        foreach (ZimboOnlinePlayerProgression player in ZimboOnlinePlayerProgression.Active)
        {
            if (player && InsideFootprint(player.transform.position, position, rot, piece.footprint, 0.45f))
            {
                reason = "Someone is standing there";
                return false;
            }
        }

        // INT-DF-15: không đặt đè lên Zimbo còn sống.
        foreach (ZimboOnlineEnemyBridge enemy in ZimboOnlineEnemyBridge.AllSpawned)
        {
            if (enemy && !enemy.IsDeadSynced &&
                InsideFootprint(enemy.transform.position, position, rot, piece.footprint, 0.5f))
            {
                reason = "A Zimbo is in the way";
                return false;
            }
        }

        return true;
    }

    private static bool InsideFootprint(Vector3 point, Vector3 center, Quaternion rot, Vector2 size, float padding)
    {
        Vector3 local = Quaternion.Inverse(rot) * (point - center);
        return Mathf.Abs(local.x) <= size.x * 0.5f + padding && Mathf.Abs(local.z) <= size.y * 0.5f + padding;
    }

    private static bool Overlaps(Vector3 a, Quaternion ra, Vector2 sa, Vector3 b, Quaternion rb, Vector2 sb)
    {
        // Hộp bao trục XZ (góc xoay luôn bội số 90°).
        // Cho phép chồng nhẹ (nối đầu, góc, chữ T) để tường kín không khe hở;
        // chỉ chặn khi phần chồng chiếm quá MaxOverlapFraction công trình nhỏ hơn.
        Vector2 ea = AxisExtents(ra, sa);
        Vector2 eb = AxisExtents(rb, sb);

        float overlapX = ea.x + eb.x - Mathf.Abs(a.x - b.x);
        float overlapZ = ea.y + eb.y - Mathf.Abs(a.z - b.z);

        if (overlapX <= 0.001f || overlapZ <= 0.001f)
            return false;

        overlapX = Mathf.Min(overlapX, 2f * Mathf.Min(ea.x, eb.x));
        overlapZ = Mathf.Min(overlapZ, 2f * Mathf.Min(ea.y, eb.y));

        float smaller = Mathf.Min(sa.x * sa.y, sb.x * sb.y);
        return overlapX * overlapZ > smaller * MaxOverlapFraction;
    }

    private static Vector2 AxisExtents(Quaternion rotation, Vector2 size)
    {
        bool turned = Mathf.Abs(Mathf.Sin(rotation.eulerAngles.y * Mathf.Deg2Rad)) > 0.5f;
        return turned ? new Vector2(size.y * 0.5f, size.x * 0.5f) : new Vector2(size.x * 0.5f, size.y * 0.5f);
    }

    public ZimboBuildCatalog.Piece GetPiece(int index)
    {
        ZimboBuildCatalog book = Catalog;
        return book && index >= 0 && index < book.Pieces.Count ? book.Pieces[index] : null;
    }

    /// <summary>Cổng gần nhất Player có thể mở/đóng (-1 nếu không có).</summary>
    public int FindGateNear(Vector3 point, float padding = 0f)
    {
        int best = -1;
        float bestSqr = float.MaxValue;

        foreach (Live live in structures.Values)
        {
            if (!live.isGate)
                continue;

            ZimboBuildCatalog.Piece piece = GetPiece(live.data.piece);

            if (piece == null ||
                !InsideFootprint(point, live.data.position, RotationOf(live.data.rotation), piece.footprint, gateOpenRadius - 0.3f + padding))
            {
                continue;
            }

            Vector3 delta = live.data.position - point;
            delta.y = 0f;

            if (delta.sqrMagnitude < bestSqr)
            {
                bestSqr = delta.sqrMagnitude;
                best = live.data.id;
            }
        }

        return best;
    }

    /// <summary>Mọi cổng có thể bấm mở từ điểm này (dùng cho chọn mục tiêu tương tác).</summary>
    public void CollectGatesNear(Vector3 point, List<int> results)
    {
        results.Clear();

        foreach (Live live in structures.Values)
        {
            if (!live.isGate)
                continue;

            ZimboBuildCatalog.Piece piece = GetPiece(live.data.piece);

            if (piece != null &&
                InsideFootprint(point, live.data.position, RotationOf(live.data.rotation), piece.footprint, gateOpenRadius - 0.3f))
            {
                results.Add(live.data.id);
            }
        }
    }

    /// <summary>GameObject hiển thị của công trình (để bỏ qua khi kiểm tra tầm nhìn).</summary>
    public GameObject StructureInstance(int id)
    {
        return structures.TryGetValue(id, out Live live) ? live.instance : null;
    }

    public bool IsGateOpen(int id)
    {
        return structures.TryGetValue(id, out Live live) && live.data.open;
    }

    private static string Truncate(string text, int max)
    {
        if (string.IsNullOrEmpty(text))
            return string.Empty;
        return text.Length <= max ? text : text.Substring(0, max);
    }

    /// <summary>Cờ đánh dấu hiện có (mọi máy): id, vị trí, tên người đặt.</summary>
    public void CollectMarkerFlags(List<(int id, Vector3 position, string owner)> result)
    {
        result.Clear();

        foreach (Live live in structures.Values)
        {
            if (live.defense == ZimboDefenseKind.MarkerFlag)
                result.Add((live.data.id, live.data.position, live.data.owner.ToString()));
        }
    }

    public Vector3 StructurePosition(int id)
    {
        return structures.TryGetValue(id, out Live live) ? live.data.position : Vector3.zero;
    }

    /// <summary>Server: mở/đóng cổng theo yêu cầu Player (đã kiểm tra khoảng cách).</summary>
    public bool TryToggleGateServer(int id, Vector3 playerPosition)
    {
        if (!IsServer || !structures.TryGetValue(id, out Live live) || !live.isGate)
            return false;

        ZimboBuildCatalog.Piece piece = GetPiece(live.data.piece);

        if (piece == null ||
            !InsideFootprint(playerPosition, live.data.position, RotationOf(live.data.rotation), piece.footprint, gateOpenRadius + 0.5f))
        {
            return false;
        }

        live.data.open = !live.data.open;
        ApplyVisual(live);
        Broadcast(live.data);
        ZimboWorldSaveSystem.RequestSaveSoon();
        return true;
    }

    /// <summary>
    /// Bám đầu nối: tường/cổng đặt gần công trình khác sẽ tự nối
    /// vào cột đầu (thẳng hàng hoặc góc vuông), chồng nhẹ không hở.
    /// </summary>
    public Vector3 SnapToNeighbors(int pieceIndex, Vector3 position, int rotation, out bool snapped)
    {
        snapped = false;
        ZimboBuildCatalog.Piece piece = GetPiece(pieceIndex);

        if (piece == null || piece.footprint.x < 1.5f)
            return position;

        Quaternion rot = RotationOf(rotation);
        Vector3 axis = rot * Vector3.right;
        float halfSpan = piece.footprint.x * 0.5f - 0.125f;
        Vector3 best = position;
        float bestSqr = 0.95f * 0.95f;

        foreach (Live live in structures.Values)
        {
            ZimboBuildCatalog.Piece other = GetPiece(live.data.piece);

            if (other == null || other.footprint.x < 1.5f)
                continue;

            Vector3 otherCenter = live.data.position;

            if ((otherCenter - position).sqrMagnitude > 9f)
                continue;

            Vector3 otherAxis = RotationOf(live.data.rotation) * Vector3.right;
            float otherHalf = other.footprint.x * 0.5f - 0.125f;

            for (int end = -1; end <= 1; end += 2)
            {
                // Tâm cột đầu của công trình kia.
                Vector3 post = otherCenter + otherAxis * (otherHalf * end);

                for (int side = -1; side <= 1; side += 2)
                {
                    Vector3 candidate = post + axis * (halfSpan * side);
                    candidate.y = position.y;

                    // Bỏ vị trí trùng chính công trình kia.
                    if ((candidate - otherCenter).sqrMagnitude < 0.04f)
                        continue;

                    float sqr = (candidate - position).sqrMagnitude;

                    if (sqr < bestSqr)
                    {
                        bestSqr = sqr;
                        best = candidate;
                        snapped = true;
                    }
                }
            }
        }

        return best;
    }

    public int FindStructureAt(Vector3 point, float radius)
    {
        int best = -1;
        float bestSqr = radius * radius;

        foreach (Live live in structures.Values)
        {
            Vector3 delta = live.data.position - point;
            delta.y = 0f;

            ZimboBuildCatalog.Piece piece = GetPiece(live.data.piece);

            if (piece != null && InsideFootprint(point, live.data.position, RotationOf(live.data.rotation), piece.footprint, 0.3f))
                return live.data.id;

            if (delta.sqrMagnitude < bestSqr)
            {
                bestSqr = delta.sqrMagnitude;
                best = live.data.id;
            }
        }

        return best;
    }

    /// <summary>Tạo GameObject hiển thị của một loại công trình (Prefab hoặc mô hình phòng thủ).</summary>
    public GameObject InstantiatePiece(ZimboBuildCatalog.Piece piece, Transform parent)
    {
        if (piece.prefab)
            return Instantiate(piece.prefab, parent);

        GameObject go = ZimboDefenseVisual.Create(piece.defense, BaseMaterial());
        go.transform.SetParent(parent, false);
        return go;
    }

    private Material baseMaterial;

    private Material BaseMaterial()
    {
        if (baseMaterial)
            return baseMaterial;

        ZimboBuildCatalog book = Catalog;

        for (int i = 0; book && i < book.Pieces.Count; i++)
        {
            GameObject prefab = book.Pieces[i].prefab;
            MeshRenderer renderer = prefab ? prefab.GetComponentInChildren<MeshRenderer>(true) : null;

            if (renderer && renderer.sharedMaterial)
            {
                baseMaterial = renderer.sharedMaterial;
                break;
            }
        }

        return baseMaterial;
    }

    public int TurretCapacity => turretCapacity;
    public string TurretAmmoItemId => turretAmmoItemId;

    /// <summary>Mọi súng tự động trong tầm nạp đạn từ điểm này.</summary>
    public void CollectTurretsNear(Vector3 point, float radius, List<int> results)
    {
        results.Clear();

        foreach (Live live in structures.Values)
        {
            if (!IsTurret(live.defense))
                continue;

            Vector3 delta = live.data.position - point;
            delta.y = 0f;

            if (delta.sqrMagnitude <= radius * radius)
                results.Add(live.data.id);
        }
    }

    /// <summary>Bẫy kẹp đã sập (cần giương lại) trong bán kính.</summary>
    public void CollectSprungTrapsNear(Vector3 point, float radius, List<int> results)
    {
        results.Clear();
        float radiusSqr = radius * radius;

        foreach (Live live in structures.Values)
        {
            if (live.defense != ZimboDefenseKind.BearTrap || !live.data.open)
                continue;

            Vector3 delta = live.data.position - point;
            delta.y = 0f;

            if (delta.sqrMagnitude <= radiusSqr)
                results.Add(live.data.id);
        }
    }

    /// <summary>Độ bền còn lại theo % (0..100) để hiện trên gợi ý.</summary>
    public int StructureHealthPercent(int id)
    {
        if (!structures.TryGetValue(id, out Live live))
            return 0;

        ZimboBuildCatalog.Piece piece = GetPiece(live.data.piece);
        float max = piece != null && piece.maxHealth > 0f ? piece.maxHealth : 100f;
        return Mathf.Clamp(Mathf.RoundToInt(live.data.health / max * 100f), 0, 100);
    }

    /// <summary>Server: người chơi giữ E đủ lâu để giương lại bẫy kẹp đã sập.</summary>
    public bool TryRearmTrapServer(ZimboOnlinePlayerBuilder builder, int id, out string message)
    {
        message = null;

        if (!IsServer || !builder || !structures.TryGetValue(id, out Live live) ||
            live.defense != ZimboDefenseKind.BearTrap)
        {
            message = "Trap unavailable";
            return false;
        }

        if (!live.data.open)
        {
            message = "Trap is already set";
            return false;
        }

        Vector3 delta = builder.transform.position - live.data.position;
        delta.y = 0f;

        if (delta.sqrMagnitude > bearTrapRearmRange * bearTrapRearmRange)
        {
            message = "Too far from trap";
            return false;
        }

        live.data.open = false;
        live.defenseTimer = 0.5f;
        ApplyVisual(live);
        Broadcast(live.data);
        ZimboWorldSaveSystem.RequestSaveSoon();
        message = "Trap set";
        return true;
    }

    /// <summary>Mọi giường có thể dùng trong bán kính.</summary>
    public void CollectBedsNear(Vector3 point, float radius, List<int> results)
    {
        results.Clear();
        float radiusSqr = radius * radius;

        foreach (Live live in structures.Values)
        {
            if (live.defense != ZimboDefenseKind.Bed)
                continue;

            Vector3 delta = live.data.position - point;
            delta.y = 0f;

            if (delta.sqrMagnitude <= radiusSqr)
                results.Add(live.data.id);
        }
    }

    /// <summary>Server: ngủ tới sáng nếu ban đêm và không có Zimbo gần giường.</summary>
    public bool TrySleepServer(
        ZimboOnlinePlayerBuilder builder,
        int bedId,
        out string message)
    {
        message = null;

        ZimboOnlinePlayerMotor playerMotor = builder
            ? builder.GetComponent<ZimboOnlinePlayerMotor>()
            : null;
        if ((playerMotor && playerMotor.IsSleeping) || (builder && builder.IsSleeping))
        {
            message = "You are already sleeping";
            return false;
        }

        if (!IsServer || !builder ||
            !structures.TryGetValue(bedId, out Live bed) ||
            bed.defense != ZimboDefenseKind.Bed)
        {
            message = "Bed unavailable";
            return false;
        }

        // Mỗi giường chỉ một người: giường tự trống khi người đó dậy hoặc thoát game.
        if (IsBedOccupied(bed.data.position, builder))
        {
            message = "Bed is occupied";
            return false;
        }

        Vector3 delta = builder.transform.position - bed.data.position;
        delta.y = 0f;

        if (delta.sqrMagnitude > 3f * 3f)
        {
            message = "Too far from bed";
            return false;
        }

        ZimboWorldTime clock = ZimboWorldTime.Instance;

        if (!clock || !CanSleepNow(clock))
        {
            message = "You can only sleep at night or while it rains";
            return false;
        }

        const float safeRadius = 14f;
        float safeRadiusSqr = safeRadius * safeRadius;

        foreach (ZimboOnlineEnemyBridge enemy in ZimboOnlineEnemyBridge.ServerActive)
        {
            if (!enemy || enemy.IsDeadSynced)
                continue;

            Vector3 enemyDelta = enemy.transform.position - bed.data.position;
            enemyDelta.y = 0f;

            if (enemyDelta.sqrMagnitude <= safeRadiusSqr)
            {
                message = "Zimbo nearby; clear the area first";
                return false;
            }
        }

        Quaternion bedRotation = Quaternion.Euler(0f, bed.data.rotation * 90f, 0f);
        builder.BeginSleepServer(bed.data.position, bedRotation);
        UpdateSleepConsensus();
        message = sleepTransitionRunning
            ? "Everyone is sleeping. Skipping to dawn."
            : "Waiting for all players to sleep.";
        return true;
    }

    private void UpdateSleepConsensus()
    {
        if (!IsServer)
            return;

        ZimboWorldTime clock = ZimboWorldTime.Instance;
        int sleepingPlayers = CountOnlinePlayers(out int connectedPlayers,
            out ZimboOnlinePlayerBuilder announcer);
        bool allSleeping = HasSleepConsensus(connectedPlayers, sleepingPlayers);

        if (!clock)
            return;

        if (!CanSleepNow(clock))
        {
            if (!sleepTransitionRunning && sleepingPlayers > 0)
            {
                WakeConnectedPlayers();
                SetSleepStatus("Dawn has arrived.", announcer);
                sleepStatusClearAt = Time.unscaledTime + 3f;
            }

            if (sleepStatusClearAt > 0f && Time.unscaledTime >= sleepStatusClearAt)
            {
                SetSleepStatus(string.Empty, announcer);
                sleepStatusClearAt = 0f;
            }

            return;
        }

        sleepStatusClearAt = 0f;

        if (sleepingPlayers == 0)
        {
            SetSleepStatus(string.Empty, announcer);
            return;
        }

        if (connectedPlayers > 0 && allSleeping)
        {
            if (!sleepTransitionRunning)
            {
                sleepTransitionRunning = true;
                SetSleepStatus("Everyone is sleeping. Skipping to dawn.", announcer);
                StartCoroutine(SleepUntilDawn(clock));
            }

            return;
        }

        if (!sleepTransitionRunning)
            SetSleepStatus("Waiting for all players to sleep.", announcer);
    }

    private static bool IsBedOccupied(Vector3 bedPosition, ZimboOnlinePlayerBuilder requester)
    {
        NetworkManager network = NetworkManager.Singleton;
        if (!network || !network.IsListening)
            return false;

        foreach (NetworkClient client in network.ConnectedClientsList)
        {
            NetworkObject playerObject = client != null ? client.PlayerObject : null;
            ZimboOnlinePlayerBuilder other = playerObject
                ? playerObject.GetComponent<ZimboOnlinePlayerBuilder>()
                : null;

            if (!other || other == requester || !other.IsSleeping)
                continue;

            if (other.TryGetSleepBed(out Vector3 used) && (used - bedPosition).sqrMagnitude < 0.01f)
                return true;
        }

        return false;
    }

    public void NotifySleepStateChangedServer()
    {
        if (IsServer)
            UpdateSleepConsensus();
    }

    private int CountOnlinePlayers(
        out int connectedPlayers,
        out ZimboOnlinePlayerBuilder announcer)
    {
        connectedPlayers = 0;
        announcer = null;

        NetworkManager network = NetworkManager.Singleton;
        if (!network || !network.IsListening)
            return 0;

        int sleepingPlayers = 0;

        foreach (NetworkClient client in network.ConnectedClientsList)
        {
            NetworkObject playerObject = client != null ? client.PlayerObject : null;
            ZimboOnlinePlayerBuilder builder = playerObject
                ? playerObject.GetComponent<ZimboOnlinePlayerBuilder>()
                : null;
            ZimboOnlinePlayerMotor motor = playerObject
                ? playerObject.GetComponent<ZimboOnlinePlayerMotor>()
                : null;

            // Count actual spawned player objects only. NGO can briefly keep a
            // connection in the list before its PlayerObject has spawned.
            if (!playerObject || !playerObject.IsSpawned || !builder)
                continue;

            connectedPlayers++;

            if (!announcer && builder)
                announcer = builder;

            if (builder.IsSleeping || (motor && motor.IsSleeping))
                sleepingPlayers++;
        }

        return sleepingPlayers;
    }

    private static bool HasSleepConsensus(int connectedPlayers, int sleepingPlayers)
    {
        return connectedPlayers > 0 && sleepingPlayers == connectedPlayers;
    }

    private void SetSleepStatus(string message, ZimboOnlinePlayerBuilder announcer)
    {
        if (sleepStatusMessage == message)
            return;

        sleepStatusMessage = message;
        if (announcer)
            announcer.BroadcastSleepStatusServer(message);
    }

    private int WakeConnectedPlayers()
    {
        NetworkManager network = NetworkManager.Singleton;
        if (!network || !network.IsListening)
            return 0;

        int woken = 0;
        foreach (NetworkClient client in network.ConnectedClientsList)
        {
            NetworkObject playerObject = client != null ? client.PlayerObject : null;
            ZimboOnlinePlayerBuilder builder = playerObject
                ? playerObject.GetComponent<ZimboOnlinePlayerBuilder>()
                : null;
            ZimboOnlinePlayerMotor motor = playerObject
                ? playerObject.GetComponent<ZimboOnlinePlayerMotor>()
                : null;

            if (builder && (builder.IsSleeping || (motor && motor.IsSleeping)) && builder.WakeFromSleepServer())
                woken++;
        }

        return woken;
    }

    private void SetSleepOverlayForConnectedPlayers(bool visible)
    {
        NetworkManager network = NetworkManager.Singleton;
        if (!network || !network.IsListening)
            return;

        foreach (NetworkClient client in network.ConnectedClientsList)
        {
            NetworkObject playerObject = client != null ? client.PlayerObject : null;
            ZimboOnlinePlayerBuilder builder = playerObject
                ? playerObject.GetComponent<ZimboOnlinePlayerBuilder>()
                : null;
            ZimboOnlinePlayerMotor motor = playerObject
                ? playerObject.GetComponent<ZimboOnlinePlayerMotor>()
                : null;

            if (builder && builder.IsSleeping)
                builder.SetSleepOverlayServer(visible);
        }
    }

    // Ngủ được khi trời tối hoặc đang mưa/bão.
    private static bool IsRainingNow(ZimboWorldTime clock)
    {
        ZimboDayNightWeather weather = ZimboDayNightWeather.Instance;
        return clock && weather && weather.IsWetAt(clock.TotalWorldSeconds, clock.BloodMoonDay);
    }

    private static bool CanSleepNow(ZimboWorldTime clock)
    {
        return clock && (clock.IsNighttime || IsRainingNow(clock));
    }

    // Số giây World cần tua: tới bình minh (nếu đang đêm), rồi tiếp tới khi hết mưa.
    private static double SleepTargetSeconds(ZimboWorldTime clock)
    {
        double toDawn = clock.IsNighttime ? clock.SleepSecondsUntilDawn : 0d;
        ZimboDayNightWeather weather = ZimboDayNightWeather.Instance;
        double toDry = weather ? weather.SecondsUntilDry(clock.TotalWorldSeconds + toDawn, clock.BloodMoonDay) : 0d;
        return toDawn + toDry;
    }

    private IEnumerator SleepUntilDawn(ZimboWorldTime clock)
    {
        const float fadeInSeconds = 1.2f;
        const float timeLapseSeconds = 7f;
        double targetWorldSeconds = SleepTargetSeconds(clock);
        double advanced = 0d;
        float elapsed = 0f;
        bool wasNight = clock.IsNighttime;

        clock.SetSleepTimeLapseActive(true);
        yield return new WaitForSecondsRealtime(fadeInSeconds);

        while (clock && advanced < targetWorldSeconds && elapsed < timeLapseSeconds)
        {
            int sleepingPlayers = CountOnlinePlayers(out int connectedPlayers, out _);
            if (!HasSleepConsensus(connectedPlayers, sleepingPlayers))
                break;

            float delta = Mathf.Min(Time.unscaledDeltaTime, timeLapseSeconds - elapsed);
            elapsed += delta;
            double step = System.Math.Min(targetWorldSeconds * delta / timeLapseSeconds, targetWorldSeconds - advanced);
            clock.AdvanceSleepStep(step);
            advanced += step;
            yield return null;
        }

        if (clock && advanced < targetWorldSeconds && elapsed >= timeLapseSeconds)
        {
            int sleepingPlayers = CountOnlinePlayers(out int connectedPlayers, out _);
            if (HasSleepConsensus(connectedPlayers, sleepingPlayers))
                clock.AdvanceSleepStep(targetWorldSeconds - advanced);
        }

        clock.SetSleepTimeLapseActive(false);
        sleepTransitionRunning = false;

        if (clock && CanSleepNow(clock))
        {
            // Có người rời giường trước bình minh: thời gian về bình thường ngay,
            // người còn lại vẫn nằm (không tua) cho tới khi tất cả ngủ lại.
            UpdateSleepConsensus();
            yield break;
        }

        WakeConnectedPlayers();
        CountOnlinePlayers(out _, out ZimboOnlinePlayerBuilder announcer);
        SetSleepStatus(wasNight ? "Dawn has arrived." : "The rain has stopped.", announcer);
        sleepStatusClearAt = Time.unscaledTime + 3f;
        ZimboWorldSaveSystem.RequestSaveSoon();
    }

    public int TurretAmmo(int id)
    {
        return structures.TryGetValue(id, out Live live) ? live.data.ammo : 0;
    }

    /// <summary>Server: nạp đạn từ túi Player vào súng tự động.</summary>
    public bool TryLoadTurretServer(int id, ZimboOnlineInventory inventory, Vector3 playerPosition, out string message)
    {
        message = null;

        if (!IsServer || !inventory || !structures.TryGetValue(id, out Live live) ||
            !IsTurret(live.defense))
        {
            return false;
        }

        Vector3 delta = live.data.position - playerPosition;
        delta.y = 0f;

        if (delta.magnitude > 3f)
        {
            message = "Too far away";
            return false;
        }

        int space = turretCapacity - live.data.ammo;

        if (space <= 0)
        {
            message = "Turret is full";
            return false;
        }

        int have = inventory.CountItem(turretAmmoItemId);
        int amount = Mathf.Min(space, have);

        if (amount <= 0 || !inventory.TryRemoveItemServer(turretAmmoItemId, amount))
        {
            message = "No Pistol Ammo to load";
            return false;
        }

        live.data.ammo = (short)(live.data.ammo + amount);
        Broadcast(live.data);
        ZimboWorldSaveSystem.RequestSaveSoon();
        message = "Loaded " + amount + " rounds (" + live.data.ammo + "/" + turretCapacity + ")";
        return true;
    }

    // ==================================================
    // BẪY / SÚNG TỰ ĐỘNG (SERVER)
    // ==================================================

    private readonly List<int> defenseRemoveBuffer = new List<int>();

    private void TickDefensesServer(float dt)
    {
        defenseClock += dt;
        defenseRemoveBuffer.Clear();

        foreach (Live live in structures.Values)
        {
            if (live.defense == ZimboDefenseKind.None)
                continue;

            ZimboBuildCatalog.Piece piece = GetPiece(live.data.piece);

            if (piece == null)
                continue;

            live.defenseTimer -= dt;

            switch (live.defense)
            {
                case ZimboDefenseKind.SpikeTrap:
                    TickSpikeTrap(live, piece);
                    break;

                case ZimboDefenseKind.BearTrap:
                    TickBearTrap(live, piece);
                    break;

                case ZimboDefenseKind.Turret:
                case ZimboDefenseKind.RapidTurret:
                case ZimboDefenseKind.HeavyTurret:
                    TickTurret(live);
                    break;
            }

            if (live.data.health <= 0f)
                defenseRemoveBuffer.Add(live.data.id);
        }

        foreach (int id in defenseRemoveBuffer)
        {
            DestroyStructure(id, true);
            Broadcast(new ZimboStructureNet { id = id }, true);
        }

        if (defenseRemoveBuffer.Count > 0)
            ZimboWorldSaveSystem.RequestSaveSoon();
    }

    private void TickSpikeTrap(Live live, ZimboBuildCatalog.Piece piece)
    {
        if (live.defenseTimer > 0f)
            return;

        live.defenseTimer = 0.5f;
        Quaternion rot = RotationOf(live.data.rotation);
        int hits = 0;

        foreach (ZimboOnlineEnemyBridge enemy in ZimboOnlineEnemyBridge.ServerActive)
        {
            if (!enemy || enemy.IsDeadSynced ||
                !InsideFootprint(enemy.transform.position, live.data.position, rot, piece.footprint, 0.1f))
            {
                continue;
            }

            DamageEnemy(enemy, spikeDamage, live.data.position, 0.5f);
            hits++;
        }

        if (hits <= 0)
            return;

        live.data.health -= spikeWear * hits;

        if (live.defenseVisual)
            live.defenseVisual.PulseSpikes();

        if (live.data.health > 0f)
            Broadcast(live.data);
    }

    private void TickBearTrap(Live live, ZimboBuildCatalog.Piece piece)
    {
        // Đã sập: nằm yên cho tới khi người chơi giữ E giương lại (TryRearmTrapServer).
        if (live.data.open)
            return;

        if (live.defenseTimer > 0f)
            return;

        live.defenseTimer = 0.1f;
        Quaternion rot = RotationOf(live.data.rotation);

        foreach (ZimboOnlineEnemyBridge enemy in ZimboOnlineEnemyBridge.ServerActive)
        {
            if (!enemy || enemy.IsDeadSynced ||
                !InsideFootprint(enemy.transform.position, live.data.position, rot, piece.footprint, 0.05f))
            {
                continue;
            }

            DamageEnemy(enemy, bearTrapDamage, live.data.position, 0f);
            live.data.open = true;
            live.data.health -= bearTrapWear;

            // Tỉ lệ gãy ngay khi sập.
            if (UnityEngine.Random.value < bearTrapBreakChance)
                live.data.health = 0f;
            ApplyVisual(live);

            if (live.data.health > 0f)
                Broadcast(live.data);

            return;
        }
    }

    private void TickTurret(Live live)
    {
        if (live.data.ammo <= 0)
        {
            if (live.defenseTimer > 0f)
                return;

            live.defenseTimer = 1f;
            TryAutoReloadTurret(live);
            return;
        }

        if (live.defenseTimer > 0f)
            return;

        live.defenseTimer = 0.15f;

        ZimboOnlineEnemyBridge target = null;
        float bestSqr = ZimboDefenseVisual.TurretRange * ZimboDefenseVisual.TurretRange;
        Vector3 eye = live.data.position + Vector3.up * 0.75f;

        foreach (ZimboOnlineEnemyBridge enemy in ZimboOnlineEnemyBridge.ServerActive)
        {
            if (!enemy || enemy.IsDeadSynced)
                continue;

            Vector3 delta = enemy.transform.position - live.data.position;
            delta.y = 0f;
            float sqr = delta.sqrMagnitude;

            if (sqr >= bestSqr)
                continue;

            // Không bắn xuyên tường / nhà.
            Vector3 aim = enemy.transform.position + Vector3.up * 0.7f;

            if (Physics.Linecast(eye, aim, out RaycastHit hit, blockingLayers, QueryTriggerInteraction.Ignore) &&
                !hit.collider.transform.IsChildOf(enemy.transform) &&
                !(live.instance && hit.collider.transform.IsChildOf(live.instance.transform)))
            {
                continue;
            }

            bestSqr = sqr;
            target = enemy;
        }

        if (!target)
            return;

        float damage = turretDamage;
        float fireInterval = turretFireInterval;

        if (live.defense == ZimboDefenseKind.RapidTurret)
        {
            damage *= 0.6f;
            fireInterval *= 0.38f;
        }
        else if (live.defense == ZimboDefenseKind.HeavyTurret)
        {
            damage *= 2.5f;
            fireInterval *= 2f;
        }

        live.defenseTimer = fireInterval;
        live.data.ammo--;
        DamageEnemy(target, damage, live.data.position, 1.5f);

        // Tiếng súng tự động cũng thu hút Zimbo như súng Player.
        ZimboWorldNoiseSignals.EmitNoise(live.data.position, 18f, ZimboNoiseKind.Gunshot, null);

        if (live.defenseVisual)
            live.defenseVisual.PlayShot();

        if (ZimboOnlinePlayerProgression.Active.Count > 0)
        {
            ZimboOnlinePlayerProgression player =
                ZimboOnlinePlayerProgression.Active[0];
            ZimboOnlinePlayerBuilder builder =
                player ? player.GetComponent<ZimboOnlinePlayerBuilder>() : null;
            Vector3 aimPoint = target.transform.position + Vector3.up * 0.7f;

            if (builder)
                builder.BroadcastTurretShot(
                    eye,
                    (aimPoint - eye).normalized
                );
        }

        Broadcast(live.data);

        if (live.data.ammo == 0)
            ZimboWorldSaveSystem.RequestSaveSoon();
    }

    private void TryAutoReloadTurret(Live live)
    {
        foreach (ZimboOnlinePlayerProgression player in ZimboOnlinePlayerProgression.Active)
        {
            if (!player)
                continue;

            Vector3 delta = player.transform.position - live.data.position;
            delta.y = 0f;
            if (delta.sqrMagnitude > 4f * 4f)
                continue;

            ZimboOnlineInventory inventory = player.GetComponent<ZimboOnlineInventory>();
            if (!inventory)
                continue;

            int amount = Mathf.Min(turretCapacity, inventory.CountItem(turretAmmoItemId));
            if (amount <= 0 || !inventory.TryRemoveItemServer(turretAmmoItemId, amount))
                continue;

            live.data.ammo = (short)amount;
            Broadcast(live.data);
            ZimboWorldSaveSystem.RequestSaveSoon();
            return;
        }
    }

    private static bool IsTurret(ZimboDefenseKind kind) =>
        kind == ZimboDefenseKind.Turret ||
        kind == ZimboDefenseKind.RapidTurret ||
        kind == ZimboDefenseKind.HeavyTurret;

    private static void DamageEnemy(ZimboOnlineEnemyBridge enemy, float damage, Vector3 from, float knockback)
    {
        ZimboEnemyHealth health = enemy.GetComponentInChildren<ZimboEnemyHealth>();

        if (!health)
            return;

        Vector3 direction = enemy.transform.position - from;
        direction.y = 0f;
        health.TakeDamage(damage, direction.sqrMagnitude > 0.0001f ? direction.normalized : Vector3.zero, knockback);
        if (!health.IsDead)
            enemy.PlayHitReaction();
    }

    public ZimboStructureNet[] Snapshot()
    {
        ZimboStructureNet[] result = new ZimboStructureNet[structures.Count];
        int i = 0;

        foreach (Live live in structures.Values)
            result[i++] = live.data;

        return result;
    }

    // ==================================================
    // SERVER
    // ==================================================

    public bool TryPlaceServer(ZimboOnlinePlayerBuilder builder, int pieceIndex, Vector3 position, int rotation, string label, out string reason)
    {
        reason = null;
        label = ZimboFlagNameDialog.CleanName(label);
        TryRegister();

        ZimboBuildCatalog.Piece piece = GetPiece(pieceIndex);
        ZimboOnlineInventory inventory = builder ? builder.GetComponent<ZimboOnlineInventory>() : null;

        if (!IsServer || piece == null || !piece.item || !inventory)
        {
            reason = "Cannot build";
            return false;
        }

        // Giữ vị trí đã bám đầu nối (Client tính cùng công thức), nếu không thì bám lưới.
        Vector3 neighbor = SnapToNeighbors(pieceIndex, position, rotation, out bool joined);
        position = joined && (neighbor - position).sqrMagnitude < 0.0025f ? neighbor : Snap(position);
        position.y = builder.transform.position.y;

        Vector3 delta = position - builder.transform.position;
        delta.y = 0f;

        // Admin Free Build: không giới hạn khoảng cách, không tiêu hao Item.
        bool freeBuild = ZimboAdmin.HasFreeBuild(builder.OwnerClientId);

        if (!freeBuild && delta.magnitude > maxPlaceDistance + 0.5f)
        {
            reason = "Too far";
            return false;
        }

        if (!CanPlace(pieceIndex, position, rotation, out reason))
            return false;

        if (piece.defense == ZimboDefenseKind.MarkerFlag && label.Length == 0)
        {
            reason = "Name the flag first";
            return false;
        }

        if (!freeBuild && !inventory.TryRemoveItemServer(piece.item.ItemId, 1))
        {
            reason = "Missing " + piece.item.DisplayName;
            return false;
        }

        ZimboStructureNet data = new ZimboStructureNet
        {
            id = nextId++,
            piece = (byte)pieceIndex,
            rotation = (byte)(rotation & 3),
            position = position,
            health = piece.maxHealth,
            // Cờ: lưu tên cờ người chơi đặt. Công trình khác: tên người đặt.
            owner = new Unity.Collections.FixedString64Bytes(
                piece.defense == ZimboDefenseKind.MarkerFlag ? label : builder.PlayerName)
        };

        Upsert(data, true);
        builder.BroadcastStructure(data, false);
        ZimboWorldSaveSystem.RequestSaveSoon();
        return true;
    }

    public bool TryRemoveServer(ZimboOnlinePlayerBuilder builder, int id)
    {
        if (!IsServer || !builder || !structures.TryGetValue(id, out Live live))
            return false;

        Vector3 delta = live.data.position - builder.transform.position;
        delta.y = 0f;

        bool freeBuild = ZimboAdmin.HasFreeBuild(builder.OwnerClientId);

        if (!freeBuild && delta.magnitude > maxPlaceDistance + 0.5f)
            return false;

        ZimboBuildCatalog.Piece piece = GetPiece(live.data.piece);
        ZimboOnlineInventory inventory = builder.GetComponent<ZimboOnlineInventory>();

        // Hoàn lại Item nếu công trình còn nguyên vẹn trên 50% (Free Build không hoàn để tránh nhân đồ).
        if (!freeBuild && piece != null && piece.item && inventory && live.data.health >= piece.maxHealth * 0.5f)
        {
            if (inventory.TryAddItemServer(piece.item.ItemId, 1) <= 0)
            {
                ZimboOnlineWorldItemStore itemStore = ZimboOnlineWorldItemStore.Instance;

                if (itemStore && itemStore.WorldItemPrefab)
                    ZimboWorldItem.SpawnServer(itemStore.WorldItemPrefab, piece.item.ItemId, 1, live.data.position + Vector3.up * 0.5f, true);
            }
        }

        DestroyStructure(id, true);
        builder.BroadcastStructure(new ZimboStructureNet { id = id }, true);
        ZimboWorldSaveSystem.RequestSaveSoon();
        return true;
    }

    private void Update()
    {
        // Store có thể được tạo sau khi SaveSystem quét các participant
        // lúc khởi động Scene. Đăng ký kể cả khi World hiện chưa có công trình,
        // nếu không Save cũ sẽ không được khôi phục cho đến lần đặt tiếp theo.
        if (IsServer)
        {
            TryRegister();
            UpdateSleepConsensus();
        }

        if (!IsServer || structures.Count == 0)
        {
            AnimateHits();
            return;
        }

        TickDefensesServer(Time.deltaTime);

        tickTimer += Time.deltaTime;

        if (tickTimer < 0.25f)
        {
            AnimateHits();
            return;
        }

        float dt = tickTimer;
        tickTimer = 0f;
        removeBuffer.Clear();

        foreach (Live live in structures.Values)
        {
            ZimboBuildCatalog.Piece piece = GetPiece(live.data.piece);

            // Bẫy nằm dưới đất: Zimbo đi qua, không cào phá.
            if (piece == null || piece.IsTrap)
                continue;

            Quaternion rot = RotationOf(live.data.rotation);

            int attackers = 0;

            foreach (ZimboOnlineEnemyBridge enemy in ZimboOnlineEnemyBridge.ServerActive)
            {
                if (enemy && !enemy.IsDeadSynced && enemy.IsAttackingStructureServer &&
                    InsideFootprint(enemy.transform.position, live.data.position, rot, piece.footprint, zombieReach))
                {
                    attackers++;
                }
            }

            if (attackers <= 0 || zombieDamagePerSecond <= 0f)
                continue;

            live.data.health -= zombieDamagePerSecond * attackers * dt;
            live.hitFlash = 1f;

            if (live.data.health <= 0f)
                removeBuffer.Add(live.data.id);
            else
                Broadcast(live.data);
        }

        foreach (int id in removeBuffer)
        {
            DestroyStructure(id, true);
            Broadcast(new ZimboStructureNet { id = id }, true);
        }

        if (removeBuffer.Count > 0)
            ZimboWorldSaveSystem.RequestSaveSoon();

        AnimateHits();
    }

    private static void Broadcast(ZimboStructureNet data, bool removed = false)
    {
        if (ZimboOnlinePlayerProgression.Active.Count == 0)
            return;

        ZimboOnlinePlayerBuilder sender =
            ZimboOnlinePlayerProgression.Active[0]
                ? ZimboOnlinePlayerProgression.Active[0].GetComponent<ZimboOnlinePlayerBuilder>()
                : null;

        if (sender)
            sender.BroadcastStructure(data, removed);
    }

    // ==================================================
    // CLIENT + CHUNG
    // ==================================================

    public void ClientApplyFull(ZimboStructureNet[] all)
    {
        if (IsServer)
            return;

        foreach (int id in new List<int>(structures.Keys))
            DestroyStructure(id, false);

        foreach (ZimboStructureNet data in all)
            Upsert(data, false);
    }

    public void ClientApply(ZimboStructureNet data, bool removed)
    {
        if (IsServer)
            return;

        if (removed)
            DestroyStructure(data.id, true);
        else
            Upsert(data, false);
    }

    private void Upsert(ZimboStructureNet data, bool fresh)
    {
        if (structures.TryGetValue(data.id, out Live live))
        {
            if (data.health < live.data.health - 0.01f)
            {
                live.hitFlash = 1f;
                ZimboSfx.Play(ZimboSfx.Kind.Hit, data.position, 0.7f);
            }

            if (live.defenseVisual && !IsServer)
            {
                if (IsTurret(live.defense) && data.ammo < live.data.ammo)
                    live.defenseVisual.PlayShot();

                if (live.defense == ZimboDefenseKind.SpikeTrap && data.health < live.data.health)
                    live.defenseVisual.PulseSpikes();
            }

            live.data = data;
            ApplyVisual(live);
            return;
        }

        ZimboBuildCatalog.Piece piece = GetPiece(data.piece);

        if (piece == null || !piece.HasVisual)
            return;

        GameObject instance = InstantiatePiece(piece, transform);
        instance.transform.SetPositionAndRotation(data.position, RotationOf(data.rotation));
        instance.name = "Structure_" + data.id + "_" + piece.displayName;

        if (!instance.GetComponent<ZimboStructureMarker>())
            instance.AddComponent<ZimboStructureMarker>().StructureId = data.id;

        live = new Live
        {
            data = data,
            instance = instance,
            closedVisual = FindChild(instance.transform, "Closed"),
            openedVisual = FindChild(instance.transform, "Opened"),
            blocker = instance.GetComponent<Collider>(),
            obstacle = instance.GetComponent<NavMeshObstacle>(),
            isGate = piece.isGate,
            openT = data.open ? 1f : 0f,
            defense = piece.defense,
            defenseVisual = instance.GetComponent<ZimboDefenseVisual>()
        };

        structures[data.id] = live;
        ApplyVisual(live);

        if (fresh || !IsServer)
        {
            ZimboVfx.Dust(data.position, new Color(0.7f, 0.6f, 0.45f), 10, 0.8f, 1.4f);
            ZimboSfx.Play(ZimboSfx.Kind.Build, data.position);
            ZimboCameraShake.Add(0.08f, data.position);
        }
    }

    private static GameObject FindChild(Transform root, string name)
    {
        Transform child = root.Find(name);
        return child ? child.gameObject : null;
    }

    private void ApplyVisual(Live live)
    {
        bool open = live.data.open;

        if (live.isGate && live.closedVisual)
        {
            // Cánh cổng xoay mượt quanh bản lề (AnimateHits), không đổi mô hình tức thì.
            live.closedVisual.SetActive(true);

            if (live.openedVisual)
                live.openedVisual.SetActive(false);

            PoseGate(live);
        }
        else
        {
            if (live.closedVisual)
                live.closedVisual.SetActive(!open);

            if (live.openedVisual)
                live.openedVisual.SetActive(open);
        }

        if (live.defenseVisual)
            live.defenseVisual.SetSprung(open);

        if (live.blocker && !live.isGate && live.defense != ZimboDefenseKind.None)
            live.blocker.enabled = true;
        else if (live.blocker)
            live.blocker.enabled = !open;

        // Cổng mở phải giải phóng cả NavMesh để Zimbo có thể đuổi Player qua cửa.
        if (live.obstacle)
            live.obstacle.enabled = !(live.isGate && open);
    }

    private static void PoseGate(Live live)
    {
        float t = live.openT;
        float eased = t * t * (3f - 2f * t);
        Quaternion swing = Quaternion.Euler(0f, GateOpenAngle * eased, 0f);
        Transform panel = live.closedVisual.transform;
        panel.localRotation = swing;
        panel.localPosition = GateHinge - swing * GateHinge;
    }

    private void AnimateHits()
    {
        float dt = Time.deltaTime;

        foreach (Live live in structures.Values)
        {
            if (live.isGate && live.closedVisual)
            {
                float target = live.data.open ? 1f : 0f;

                if (!Mathf.Approximately(live.openT, target))
                {
                    float before = live.openT;
                    live.openT = Mathf.MoveTowards(live.openT, target, dt * GateSwingSpeed);
                    PoseGate(live);

                    if (before == 0f || before == 1f)
                        ZimboSfx.Play(live.data.open ? ZimboSfx.Kind.Open : ZimboSfx.Kind.Click, live.data.position, 0.8f);
                }
            }

            if (live.hitFlash <= 0f || !live.instance)
                continue;

            live.hitFlash = Mathf.Max(0f, live.hitFlash - dt * 4f);
            float shake = live.hitFlash * 0.06f;
            Vector3 offset = new Vector3(Mathf.Sin(Time.time * 70f) * shake, 0f, Mathf.Cos(Time.time * 63f) * shake);
            live.instance.transform.position = live.data.position + offset;
        }
    }

    private void DestroyStructure(int id, bool effects)
    {
        if (!structures.TryGetValue(id, out Live live))
            return;

        structures.Remove(id);

        if (effects && live.instance)
        {
            ZimboVfx.Debris(live.data.position + Vector3.up * 0.6f, new[] { new Color(0.6f, 0.42f, 0.25f), new Color(0.4f, 0.28f, 0.16f) }, 18);
            ZimboSfx.Play(ZimboSfx.Kind.Demolish, live.data.position);
            ZimboCameraShake.Add(0.15f, live.data.position);
        }

        if (live.instance)
            Destroy(live.instance);
    }

    // ==================================================
    // WORLD SAVE
    // ==================================================

    public string CaptureWorldState()
    {
        StructureDocument document = new StructureDocument { nextId = nextId };

        foreach (Live live in structures.Values)
        {
            ZimboBuildCatalog.Piece piece = GetPiece(live.data.piece);

            if (piece == null || !piece.item)
                continue;

            document.entries.Add(new SavedStructure
            {
                id = live.data.id,
                itemId = piece.item.ItemId,
                rotation = live.data.rotation,
                position = live.data.position,
                health = live.data.health,
                open = live.data.open,
                ammo = live.data.ammo,
                owner = live.data.owner.ToString()
            });
        }

        document.entries.Sort((a, b) => a.id.CompareTo(b.id));
        return JsonUtility.ToJson(document);
    }

    public void ApplyWorldState(string json)
    {
        StructureDocument document = JsonUtility.FromJson<StructureDocument>(json);

        if (document == null || document.version != 1 || document.entries == null)
            throw new InvalidOperationException("Structure Save không hợp lệ.");

        foreach (int id in new List<int>(structures.Keys))
            DestroyStructure(id, false);

        nextId = Mathf.Max(1, document.nextId);
        ZimboBuildCatalog book = Catalog;

        foreach (SavedStructure saved in document.entries)
        {
            int pieceIndex = -1;

            for (int i = 0; book && i < book.Pieces.Count; i++)
            {
                if (book.Pieces[i].item && book.Pieces[i].item.ItemId == saved.itemId)
                {
                    pieceIndex = i;
                    break;
                }
            }

            if (pieceIndex < 0)
                continue;

            Upsert(new ZimboStructureNet
            {
                id = saved.id,
                piece = (byte)pieceIndex,
                rotation = (byte)(saved.rotation & 3),
                position = saved.position,
                health = saved.health,
                open = saved.open,
                ammo = (short)Mathf.Clamp(saved.ammo, 0, short.MaxValue),
                owner = new Unity.Collections.FixedString64Bytes(Truncate(saved.owner, 20))
            }, false);

            nextId = Mathf.Max(nextId, saved.id + 1);
        }
    }

    public void InitializeForNewWorld()
    {
        foreach (int id in new List<int>(structures.Keys))
            DestroyStructure(id, false);

        nextId = 1;
    }
}

/// <summary>
/// Đánh dấu GameObject là công trình Player xây (để nhận diện khi trúng đòn/đặt).
/// </summary>
public sealed class ZimboStructureMarker : MonoBehaviour
{
    public int StructureId;
}
