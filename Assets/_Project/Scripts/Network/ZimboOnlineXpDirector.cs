using System.Collections.Generic;
using Unity.Netcode;
using UnityEngine;

/// <summary>
/// Viên XP rơi khi Zimbo chết (GDD: XP rơi thành vật, vào phạm vi hút
/// thì bay dần về Player và CHỈ cộng khi chạm).
///
/// - Server giữ danh sách viên XP và quyết định ai nhặt.
/// - Client nhận lệnh tạo/xóa qua RPC của Player và tự mô phỏng
///   đường bay giống Server (cùng hạt giống ngẫu nhiên) để vẽ.
/// - Vẽ bằng MỘT ParticleSystem (SetParticles), không tạo GameObject
///   cho từng viên. Dedicated Server không vẽ.
/// Tự tạo khi Player vào World.
/// </summary>
[DisallowMultipleComponent]
public sealed class ZimboOnlineXpDirector : MonoBehaviour
{
    private struct Orb
    {
        public int id;
        public int amount;
        public Vector3 position;
        public Vector3 velocity;
        public float homingTime;
        public float age;
        public float groundY;
        public bool homing;
    }

    public static ZimboOnlineXpDirector Instance { get; private set; }

    private static bool applicationQuitting;

    // Enter Play Mode tắt Domain Reload: biến static giữ giá trị "đang thoát" từ lần Play trước,
    // khiến hệ thống không tự tạo lại (mất XP, công trình, lưu). Reset mỗi lần Play.
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetQuitFlag() { applicationQuitting = false; }

    [Header("1. Rơi XP")]

    [Tooltip("XP tối đa trong một viên. XP lớn hơn được chia nhiều viên.")]
    [Min(1)]
    [SerializeField]
    private int xpPerOrb = 5;

    [Tooltip("Số viên tối đa mỗi Zimbo.")]
    [Range(1, 10)]
    [SerializeField]
    private int maxOrbsPerKill = 4;

    [Tooltip("Thời gian tồn tại của viên XP (giây).")]
    [Min(5f)]
    [SerializeField]
    private float orbLifetime = 90f;

    [Header("2. Bay về Player")]

    [Tooltip("Gia tốc khi bay về Player.")]
    [Min(1f)]
    [SerializeField]
    private float homingAcceleration = 40f;

    [Tooltip("Tốc độ tối đa khi bay về Player.")]
    [Min(1f)]
    [SerializeField]
    private float homingMaxSpeed = 16f;

    [Tooltip("Khoảng cách tính là chạm Player.")]
    [Min(0.1f)]
    [SerializeField]
    private float collectRadius = 0.55f;

    [Header("3. Hiển thị")]

    [Tooltip("Màu viên XP.")]
    [SerializeField]
    private Color orbColor = new Color(0.35f, 1f, 0.75f, 1f);

    [Tooltip("Kích thước viên XP.")]
    [Min(0.05f)]
    [SerializeField]
    private float orbSize = 0.32f;

    private readonly List<Orb> orbs = new List<Orb>();
    private int nextId = 1;
    private ParticleSystem renderSystem;
    private ParticleSystem.Particle[] particles = new ParticleSystem.Particle[64];

    public static ZimboOnlineXpDirector EnsureInstance()
    {
        if (Instance)
            return Instance;

        if (!Application.isPlaying || applicationQuitting)
            return null;

        ZimboOnlineXpDirector existing = FindFirstObjectByType<ZimboOnlineXpDirector>();

        if (existing)
        {
            Instance = existing;
            return existing;
        }

        GameObject host = new GameObject("Zimbo XP Director (Auto)");
        return host.AddComponent<ZimboOnlineXpDirector>();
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

    private void OnEnable()
    {
        ZimboOnlineRewardDirector.EnemyKilled += HandleEnemyKilled;
    }

    private void OnDisable()
    {
        ZimboOnlineRewardDirector.EnemyKilled -= HandleEnemyKilled;
    }

    private void OnDestroy()
    {
        if (Instance == this)
            Instance = null;

        if (renderSystem)
            Destroy(renderSystem.gameObject);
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

    // ==================================================
    // SERVER
    // ==================================================

    private void HandleEnemyKilled(ZimboOnlineEnemyBridge enemy, Vector3 position)
    {
        if (!enemy || !IsServer)
            return;

        SpawnXpServer(position, enemy.XpReward);
    }

    /// <summary>Server: rơi tổng số XP tại vị trí (chia thành vài viên).</summary>
    public void SpawnXpServer(Vector3 position, int totalXp)
    {
        if (!IsServer || totalXp <= 0 || ZimboOnlinePlayerProgression.Active.Count == 0)
            return;

        int count = Mathf.Clamp(Mathf.CeilToInt(totalXp / (float)xpPerOrb), 1, maxOrbsPerKill);
        int remaining = totalXp;

        for (int i = 0; i < count; i++)
        {
            int amount = i == count - 1 ? remaining : Mathf.Max(1, totalXp / count);
            remaining -= amount;

            int id = nextId++;
            AddOrb(id, position, amount);

            ZimboOnlinePlayerProgression sender = ZimboOnlinePlayerProgression.Active[0];

            if (sender)
                sender.BroadcastOrbSpawn(id, position, amount);
        }
    }

    // ==================================================
    // CLIENT (gọi từ RPC của Player)
    // ==================================================

    public void ClientSpawn(int id, Vector3 position, int amount)
    {
        if (IsServer)
            return;

        AddOrb(id, position, amount);
    }

    /// <summary>Server: gửi các viên XP hiện có cho Player vừa vào (INT-DF-11).</summary>
    public void ServerSendSnapshot(ZimboOnlinePlayerProgression target)
    {
        if (!IsServer || !target)
            return;

        for (int i = 0; i < orbs.Count; i++)
            target.SendOrbSnapshot(orbs[i].id, orbs[i].position, orbs[i].amount, orbs[i].age);
    }

    /// <summary>Client vào sau: tạo viên XP tại vị trí hiện tại (đã nằm đất).</summary>
    public void ClientSpawnSnapshot(int id, Vector3 position, int amount, float age)
    {
        if (IsServer || orbs.Exists(o => o.id == id))
            return;

        orbs.Add(new Orb
        {
            id = id,
            amount = amount,
            position = position,
            velocity = Vector3.zero,
            groundY = position.y,
            age = age
        });
    }

    public void ClientCollect(int id, ulong collectorObjectId)
    {
        if (IsServer)
            return;

        int index = orbs.FindIndex(o => o.id == id);

        if (index >= 0)
        {
            Sparkle(orbs[index].position);
            orbs.RemoveAt(index);
        }
    }

    // ==================================================
    // MÔ PHỎNG CHUNG
    // ==================================================

    private void AddOrb(int id, Vector3 position, int amount)
    {
        // Văng ra cùng hướng trên Server và Client (hạt giống = id).
        System.Random random = new System.Random(id * 7919);
        float angle = (float)random.NextDouble() * Mathf.PI * 2f;
        float speed = 1.5f + (float)random.NextDouble() * 2f;

        orbs.Add(new Orb
        {
            id = id,
            amount = amount,
            position = position + Vector3.up * 0.4f,
            velocity = new Vector3(Mathf.Cos(angle) * speed, 4f + (float)random.NextDouble() * 1.5f, Mathf.Sin(angle) * speed),
            groundY = position.y + 0.25f,
            age = 0f
        });
    }

    private void Update()
    {
        float dt = Time.deltaTime;
        bool server = IsServer;

        for (int i = orbs.Count - 1; i >= 0; i--)
        {
            Orb orb = orbs[i];
            orb.age += dt;

            if (orb.age >= orbLifetime)
            {
                orbs.RemoveAt(i);
                continue;
            }

            ZimboOnlinePlayerProgression target = orb.age > 0.45f ? FindTarget(orb.position, orb.homing) : null;

            if (target)
            {
                orb.homing = true;
                Vector3 goal = target.transform.position + Vector3.up * 0.6f;
                Vector3 toGoal = goal - orb.position;
                float distance = toGoal.magnitude;

                // Bước di chuyển frame này đủ chạm người chơi thì tính là hút luôn
                // (tránh vọt qua rồi quay vòng quanh người chơi).
                float step = orb.velocity.magnitude * dt;

                if (distance <= collectRadius + step)
                {
                    if (server)
                    {
                        target.AddXpServer(orb.amount);
                        target.BroadcastOrbCollect(orb.id);
                        Sparkle(orb.position);
                        orbs.RemoveAt(i);
                        continue;
                    }

                    // Client: ẩn ngay khi chạm, chờ Server xác nhận XP.
                    Sparkle(orb.position);
                    orbs.RemoveAt(i);
                    continue;
                }

                // Lái thẳng về phía người chơi (không dùng gia tốc thuần,
                // vốn tạo quỹ đạo quay vòng khi người chơi di chuyển).
                float speed = Mathf.Min(homingMaxSpeed, 4f + homingAcceleration * 0.25f * orb.homingTime);
                Vector3 desired = toGoal / Mathf.Max(0.01f, distance) * speed;
                orb.velocity = Vector3.Lerp(orb.velocity, desired, 1f - Mathf.Exp(-12f * dt));
                orb.homingTime += dt;
                orb.position += orb.velocity * dt;
            }
            else
            {
                orb.homing = false;
                orb.homingTime = 0f;

                // Văng, rơi và nảy nhẹ trên mặt đất, rồi lơ lửng.
                orb.velocity.y -= 14f * dt;
                orb.velocity.x *= 1f - Mathf.Clamp01(dt * 2.5f);
                orb.velocity.z *= 1f - Mathf.Clamp01(dt * 2.5f);
                orb.position += orb.velocity * dt;

                if (orb.position.y < orb.groundY)
                {
                    orb.position.y = orb.groundY;
                    orb.velocity.y = Mathf.Abs(orb.velocity.y) * 0.35f;

                    if (orb.velocity.y < 0.4f)
                        orb.velocity.y = 0f;
                }
            }

            orbs[i] = orb;
        }

        Render();
    }

    private ZimboOnlinePlayerProgression FindTarget(Vector3 position, bool alreadyHoming)
    {
        ZimboOnlinePlayerProgression best = null;
        float bestSqr = float.MaxValue;

        foreach (ZimboOnlinePlayerProgression player in ZimboOnlinePlayerProgression.Active)
        {
            if (!player || !player.IsSpawned)
                continue;

            ZimboOnlinePlayerHealth health = player.GetComponent<ZimboOnlinePlayerHealth>();

            if (health && health.IsDead)
                continue;

            Vector3 delta = player.transform.position - position;
            delta.y = 0f;
            float sqr = delta.sqrMagnitude;

            // Đã bị hút thì giữ mục tiêu dù ra ngoài phạm vi một chút.
            float radius = player.MagnetRadius * (alreadyHoming ? 1.6f : 1f);

            if (sqr <= radius * radius && sqr < bestSqr)
            {
                best = player;
                bestSqr = sqr;
            }
        }

        return best;
    }

    private void Sparkle(Vector3 position)
    {
        ZimboVfx.Sparkle(position, orbColor, 6, 0.25f, 0.07f);
    }

    private void Render()
    {
        if (!renderSystem)
        {
            if (orbs.Count == 0)
                return;

            renderSystem = ZimboVfx.CreateSoftSystem("XP Orbs", 512);

            if (!renderSystem)
                return;
        }

        int count = Mathf.Min(orbs.Count, 512);

        if (particles.Length < count)
            particles = new ParticleSystem.Particle[Mathf.NextPowerOfTwo(count)];

        float time = Time.time;

        for (int i = 0; i < count; i++)
        {
            Orb orb = orbs[i];
            float bob = orb.homing ? 0f : Mathf.Sin(time * 4f + orb.id) * 0.08f;
            float pulse = 1f + Mathf.Sin(time * 9f + orb.id * 1.7f) * 0.15f;
            float sizeScale = Mathf.Clamp(0.8f + orb.amount * 0.06f, 0.8f, 1.6f);
            bool fading = orb.age > orbLifetime - 5f;
            float alpha = fading ? (Mathf.Sin(time * 20f) > 0f ? 1f : 0.3f) : 1f;

            particles[i].position = orb.position + Vector3.up * bob;
            particles[i].startSize = orbSize * pulse * sizeScale;
            particles[i].startColor = new Color(orbColor.r, orbColor.g, orbColor.b, alpha);
            particles[i].remainingLifetime = 10f;
            particles[i].startLifetime = 10f;
        }

        renderSystem.SetParticles(particles, count);
    }
}
