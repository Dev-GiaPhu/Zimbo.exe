using System;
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

    public void NetworkSerialize<T>(BufferSerializer<T> serializer) where T : IReaderWriter
    {
        serializer.SerializeValue(ref id);
        serializer.SerializeValue(ref piece);
        serializer.SerializeValue(ref rotation);
        serializer.SerializeValue(ref position);
        serializer.SerializeValue(ref health);
        serializer.SerializeValue(ref open);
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
    }

    // Bản lề cánh cổng (theo mô hình: cột trái, x = -12px / 16).
    private static readonly Vector3 GateHinge = new Vector3(-0.75f, 0f, 0f);
    private const float GateOpenAngle = -90f;
    private const float GateSwingSpeed = 2.6f;

    // Tỉ lệ diện tích chồng lên nhau tối đa (so với công trình nhỏ hơn) vẫn cho đặt.
    private const float MaxOverlapFraction = 0.3f;

    public static ZimboOnlineStructureStore Instance { get; private set; }

    private static bool applicationQuitting;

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

    private readonly Dictionary<int, Live> structures = new Dictionary<int, Live>();
    private readonly List<int> removeBuffer = new List<int>();
    private ZimboBuildCatalog catalog;
    private ZimboWorldSaveSystem saveSystem;
    private bool registered;
    private int nextId = 1;
    private float tickTimer;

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
    public bool CanPlace(int pieceIndex, Vector3 position, int rotation, out string reason)
    {
        reason = null;
        ZimboBuildCatalog.Piece piece = GetPiece(pieceIndex);

        if (piece == null || !piece.prefab)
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

    public bool TryPlaceServer(ZimboOnlinePlayerBuilder builder, int pieceIndex, Vector3 position, int rotation, out string reason)
    {
        reason = null;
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

        if (delta.magnitude > maxPlaceDistance + 0.5f)
        {
            reason = "Too far";
            return false;
        }

        if (!CanPlace(pieceIndex, position, rotation, out reason))
            return false;

        if (!inventory.TryRemoveItemServer(piece.item.ItemId, 1))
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
            health = piece.maxHealth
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

        if (delta.magnitude > maxPlaceDistance + 0.5f)
            return false;

        ZimboBuildCatalog.Piece piece = GetPiece(live.data.piece);
        ZimboOnlineInventory inventory = builder.GetComponent<ZimboOnlineInventory>();

        // Hoàn lại Item nếu công trình còn nguyên vẹn trên 50%.
        if (piece != null && piece.item && inventory && live.data.health >= piece.maxHealth * 0.5f)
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
        if (!IsServer || structures.Count == 0)
        {
            AnimateHits();
            return;
        }

        TryRegister();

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

            if (piece == null)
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

            live.data = data;
            ApplyVisual(live);
            return;
        }

        ZimboBuildCatalog.Piece piece = GetPiece(data.piece);

        if (piece == null || !piece.prefab)
            return;

        GameObject instance = Instantiate(piece.prefab, data.position, RotationOf(data.rotation), transform);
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
            openT = data.open ? 1f : 0f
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

        if (live.blocker)
            live.blocker.enabled = !open;

        // Cổng mở vẫn chặn Zimbo trên NavMesh (chỉ Player đi qua).
        if (live.obstacle)
            live.obstacle.enabled = true;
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
                open = live.data.open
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
                open = saved.open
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
