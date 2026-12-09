using System.Collections.Generic;
using Unity.Netcode;
using UnityEngine;

/// <summary>
/// Horde Night: cứ mỗi N ngày, đêm đó Zimbo kéo tới căn cứ của Player theo từng đợt.
///
/// - Chỉ Server sinh Zimbo, phát tiếng ồn kéo Zimbo và phát thưởng.
/// - Client tự biết đêm Horde qua ZimboHordeSchedule (đồng hồ World đã đồng bộ),
///   nên không cần NetworkVariable riêng.
/// - Gắn vào cùng GameObject với ZimboOnlineWorldEnemySpawner trong Scene ZimboOnlineWorld.
/// </summary>
[DisallowMultipleComponent]
public sealed class ZimboHordeDirector : MonoBehaviour
{
    /// <summary>True khi Server đang trong đêm Horde. Client luôn false.</summary>
    public static bool ServerHordeActive { get; private set; }

    [Header("1. Lịch")]
    [Tooltip("Cứ mỗi bao nhiêu ngày có một đêm Horde. Đặt 1 để test nhanh.")]
    [Min(1)] [SerializeField] private int everyDays = 7;

    [Header("2. Đợt tấn công")]
    [Tooltip("Thời gian giữa các đợt (giây thực).")]
    [Min(5f)] [SerializeField] private float waveInterval = 45f;
    [Tooltip("Số Zimbo của đợt trong đêm Horde đầu tiên.")]
    [Min(1)] [SerializeField] private int baseWaveSize = 6;
    [Tooltip("Mỗi đêm Horde sau tăng thêm bao nhiêu Zimbo/đợt.")]
    [Min(0)] [SerializeField] private int extraPerHorde = 2;
    [Tooltip("Tối đa số Zimbo còn sống cùng lúc trong đêm Horde.")]
    [Min(1)] [SerializeField] private int hordeCap = 40;

    [Header("3. Kéo Zimbo về căn cứ")]
    [Tooltip("Tìm công trình trong bán kính này quanh Player để làm tâm căn cứ.")]
    [Min(1f)] [SerializeField] private float baseSearchRadius = 25f;
    [Tooltip("Bán kính tiếng ồn kéo Zimbo về tâm căn cứ.")]
    [Min(1f)] [SerializeField] private float lureRadius = 45f;
    [Tooltip("Cứ bao nhiêu giây phát tiếng ồn một lần.")]
    [Min(0.5f)] [SerializeField] private float lureInterval = 4f;

    [Header("4. Thưởng khi trời sáng")]
    [Tooltip("Số túi tiền rơi cạnh mỗi Player còn sống.")]
    [Min(0)] [SerializeField] private int moneyDropsPerPlayer = 6;

    [Header("5. Tham chiếu")]
    [SerializeField] private ZimboOnlineWorldEnemySpawner spawner;
    [SerializeField] private bool logEvents = true;

    private readonly List<ZimboOnlinePlayerRegistry.PlayerEntry> players =
        new List<ZimboOnlinePlayerRegistry.PlayerEntry>(8);
    private readonly List<Vector3> targets = new List<Vector3>(8);

    private bool wasHorde;
    private float nextWaveAt;
    private float nextLureAt;
    private int hordeDay;
    private int waveNumber;

    private void Awake()
    {
        // Chạy cả trên Client để HUD dùng chung lịch.
        ZimboHordeSchedule.EveryDays = everyDays;

        if (!spawner)
            spawner = GetComponent<ZimboOnlineWorldEnemySpawner>();
        if (!spawner)
            spawner = FindFirstObjectByType<ZimboOnlineWorldEnemySpawner>();
    }

    private void OnValidate()
    {
        ZimboHordeSchedule.EveryDays = everyDays;
    }

    private void OnDisable()
    {
        ServerHordeActive = false;
        wasHorde = false;
    }

    private void Update()
    {
        NetworkManager nm = NetworkManager.Singleton;
        ZimboOnlineWorldTime clock = ZimboOnlineWorldTime.Instance;

        if (!nm || !nm.IsServer || !clock || !clock.IsReady || !spawner)
        {
            ServerHordeActive = false;
            return;
        }

        bool horde = ZimboHordeSchedule.IsHordeNight(clock.CurrentDateTime);

        if (horde && !wasHorde) BeginHorde(clock);
        if (!horde && wasHorde) EndHorde();

        wasHorde = horde;
        ServerHordeActive = horde;

        if (!horde)
            return;

        float now = Time.unscaledTime;

        if (now >= nextLureAt)
        {
            nextLureAt = now + lureInterval;
            RefreshTargets();

            foreach (Vector3 t in targets)
                ZimboWorldNoiseSignals.EmitNoise(t, lureRadius, ZimboNoiseKind.Horde);
        }

        if (now >= nextWaveAt)
        {
            nextWaveAt = now + waveInterval;
            SpawnWave();
        }
    }

    private void BeginHorde(ZimboOnlineWorldTime clock)
    {
        hordeDay = ZimboHordeSchedule.NightOwnerDay(clock.CurrentDateTime);
        waveNumber = 0;
        nextWaveAt = Time.unscaledTime + 3f; // để banner và còi chạy trước
        nextLureAt = 0f;

        if (logEvents)
            Debug.Log("[Horde] Bắt đầu Horde Night, Day " + hordeDay, this);
    }

    private void SpawnWave()
    {
        RefreshTargets();

        if (targets.Count == 0)
            return;

        int hordeIndex = Mathf.Max(1, ZimboHordeSchedule.HordeIndex(hordeDay));
        int size = baseWaveSize + extraPerHorde * (hordeIndex - 1);
        int spawned = 0;

        // Chia đều cho từng căn cứ/Player.
        for (int i = 0; i < size * targets.Count; i++)
        {
            Vector3 center = targets[i % targets.Count];

            if (spawner.SpawnHordeEnemyServer(center, hordeDay, hordeCap))
                spawned++;
            else if (spawner.ActiveEnemyCount >= hordeCap)
                break;
        }

        waveNumber++;

        if (logEvents)
            Debug.Log("[Horde] Đợt " + waveNumber + ": sinh " + spawned + " Zimbo, đang sống " + spawner.ActiveEnemyCount, this);
    }

    /// <summary>Mỗi Player: tâm các công trình quanh họ, không có thì lấy vị trí Player.</summary>
    private void RefreshTargets()
    {
        targets.Clear();
        ZimboOnlinePlayerRegistry.CopyServerPlayersTo(players);

        ZimboOnlineStructureStore store = ZimboOnlineStructureStore.Instance;
        ZimboStructureNet[] all = store ? store.Snapshot() : null;
        float r2 = baseSearchRadius * baseSearchRadius;

        foreach (ZimboOnlinePlayerRegistry.PlayerEntry p in players)
        {
            if (!p.IsValid || !p.Transform)
                continue;

            if (p.OnlineHealth && p.OnlineHealth.IsDead)
                continue;

            Vector3 pos = p.Transform.position;
            Vector3 sum = Vector3.zero;
            int n = 0;

            if (all != null)
            {
                foreach (ZimboStructureNet s in all)
                {
                    if ((s.position - pos).sqrMagnitude <= r2)
                    {
                        sum += s.position;
                        n++;
                    }
                }
            }

            targets.Add(n > 0 ? sum / n : pos);
        }
    }

    private void EndHorde()
    {
        if (logEvents)
            Debug.Log("[Horde] Trời sáng sau " + waveNumber + " đợt, phát thưởng", this);

        if (moneyDropsPerPlayer <= 0)
            return;

        ZimboOnlineRewardDirector reward = ZimboOnlineRewardDirector.EnsureInstance();

        if (!reward)
            return;

        ZimboOnlinePlayerRegistry.CopyServerPlayersTo(players);

        foreach (ZimboOnlinePlayerRegistry.PlayerEntry p in players)
        {
            if (!p.IsValid || !p.Transform)
                continue;

            // Chỉ thưởng cho ai còn sống tới sáng.
            if (p.OnlineHealth && p.OnlineHealth.IsDead)
                continue;

            for (int i = 0; i < moneyDropsPerPlayer; i++)
            {
                Vector2 r = Random.insideUnitCircle * 1.5f;
                reward.SpawnMoneyServer(p.Transform.position + new Vector3(r.x, 0f, r.y));
            }
        }
    }
}
