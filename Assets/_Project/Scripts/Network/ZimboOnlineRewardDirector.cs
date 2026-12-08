using System;
using Unity.Netcode;
using UnityEngine;

/// <summary>
/// Server: phát thưởng khi Zimbo chết.
/// - Tiền: theo tỉ lệ riêng từng loại Zimbo, số lượng Min/Max chung,
///   rơi thành MỘT cục tiền, tự biến mất sau thời gian sống.
/// - XP: chia cho Player gần nhất (hệ Level đăng ký qua EnemyKilled).
/// Tự tạo khi Player đầu tiên vào World; có thể đặt sẵn trong Scene để chỉnh.
/// </summary>
[DisallowMultipleComponent]
public sealed class ZimboOnlineRewardDirector : MonoBehaviour
{
    public static ZimboOnlineRewardDirector Instance { get; private set; }

    /// <summary>
    /// Server: Zimbo chết, kèm vị trí (hệ XP lắng nghe).
    /// </summary>
    public static event Action<ZimboOnlineEnemyBridge, Vector3> EnemyKilled;

    private static bool applicationQuitting;

    // Enter Play Mode tắt Domain Reload: biến static giữ giá trị "đang thoát" từ lần Play trước,
    // khiến hệ thống không tự tạo lại (mất XP, công trình, lưu). Reset mỗi lần Play.
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetQuitFlag() { applicationQuitting = false; }

    [Header("1. Tiền rơi")]

    [Tooltip("ID Item tiền trong ZimboItemDatabase (Item có 'Là tiền').")]
    [SerializeField]
    private string moneyItemId = "currency.coins";

    [Tooltip("Số tiền tối thiểu mỗi lần rơi.")]
    [Min(1)]
    [SerializeField]
    private int moneyDropMin = 5;

    [Tooltip("Số tiền tối đa mỗi lần rơi.")]
    [Min(1)]
    [SerializeField]
    private int moneyDropMax = 20;

    [Tooltip("Thời gian (giây) cục tiền tồn tại trước khi biến mất.")]
    [Min(1f)]
    [SerializeField]
    private float moneyLifetime = 60f;

    public string MoneyItemId => moneyItemId;

    public static ZimboOnlineRewardDirector EnsureInstance()
    {
        if (Instance)
            return Instance;

        if (!Application.isPlaying || applicationQuitting)
            return null;

        ZimboOnlineRewardDirector existing =
            FindFirstObjectByType<ZimboOnlineRewardDirector>();

        if (existing)
        {
            Instance = existing;
            return existing;
        }

        GameObject host = new GameObject("Zimbo Reward Director (Auto)");
        return host.AddComponent<ZimboOnlineRewardDirector>();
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
        ZimboOnlineEnemyBridge.ServerEnemyDied += HandleEnemyDied;
    }

    private void OnDisable()
    {
        ZimboOnlineEnemyBridge.ServerEnemyDied -= HandleEnemyDied;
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

    private void HandleEnemyDied(ZimboOnlineEnemyBridge enemy)
    {
        NetworkManager network = NetworkManager.Singleton;

        if (!enemy || !network || !network.IsServer)
            return;

        Vector3 position = enemy.transform.position;

        if (UnityEngine.Random.value * 100f < enemy.MoneyDropChance)
            SpawnMoneyServer(position);

        try
        {
            EnemyKilled?.Invoke(enemy, position);
        }
        catch (Exception exception)
        {
            Debug.LogException(exception, this);
        }
    }

    /// <summary>
    /// Server: rơi một cục tiền tại vị trí.
    /// </summary>
    public void SpawnMoneyServer(Vector3 position)
    {
        ZimboOnlineWorldItemStore itemStore = ZimboOnlineWorldItemStore.Instance;
        ZimboWorldItem prefab = itemStore ? itemStore.WorldItemPrefab : null;

        if (!prefab || string.IsNullOrWhiteSpace(moneyItemId))
            return;

        int min = Mathf.Min(moneyDropMin, moneyDropMax);
        int amount = UnityEngine.Random.Range(min, Mathf.Max(min, moneyDropMax) + 1);

        ZimboWorldItem coin = ZimboWorldItem.SpawnServer(
            prefab,
            moneyItemId,
            amount,
            position + Vector3.up * 0.4f,
            true
        );

        if (coin)
            StartCoroutine(DespawnLater(coin, moneyLifetime));
    }

    private static System.Collections.IEnumerator DespawnLater(
        ZimboWorldItem coin,
        float delay)
    {
        yield return new WaitForSeconds(delay);

        if (!coin)
            yield break;

        Vector3 spot = coin.transform.position;

        // Thu hồi qua API chuẩn để cập nhật WorldSave (không hồi sinh cục tiền cũ).
        if (coin.TryCollectWholeServer(spot, 1f) > 0)
            ZimboVfx.Sparkle(spot, new Color(1f, 0.85f, 0.2f));
    }
}
