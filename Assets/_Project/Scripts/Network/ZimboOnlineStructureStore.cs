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
    }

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

    [Tooltip("Player trong bán kính này thì cổng tự mở.")]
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
        // Gần đúng bằng hộp bao trục XZ (góc xoay luôn bội số 90°).
        Vector2 ea = AxisExtents(ra, sa);
        Vector2 eb = AxisExtents(rb, sb);

        return Mathf.Abs(a.x - b.x) < ea.x + eb.x - 0.05f &&
               Mathf.Abs(a.z - b.z) < ea.y + eb.y - 0.05f;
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

        position = Snap(position);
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

            if (piece.isGate)
            {
                bool open = false;

                foreach (ZimboOnlinePlayerProgression player in ZimboOnlinePlayerProgression.Active)
                {
                    if (player && InsideFootprint(player.transform.position, live.data.position, rot, piece.footprint, gateOpenRadius - 0.5f))
                    {
                        open = true;
                        break;
                    }
                }

                if (open != live.data.open)
                {
                    live.data.open = open;
                    ApplyVisual(live);
                    Broadcast(live.data);
                }
            }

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
            obstacle = instance.GetComponent<NavMeshObstacle>()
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

        if (live.closedVisual)
            live.closedVisual.SetActive(!open);

        if (live.openedVisual)
            live.openedVisual.SetActive(open);

        if (live.blocker)
            live.blocker.enabled = !open;

        // Cổng mở vẫn chặn Zimbo trên NavMesh (chỉ Player đi qua).
        if (live.obstacle)
            live.obstacle.enabled = true;
    }

    private void AnimateHits()
    {
        float dt = Time.deltaTime;

        foreach (Live live in structures.Values)
        {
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
                health = live.data.health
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
                health = saved.health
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
