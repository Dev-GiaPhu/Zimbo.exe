
using System;
using System.Collections.Generic;
using UnityEngine;

public enum ZimboHealingSource
{
    FoodOrDrink,
    Bandage,
    Other
}

[Serializable]
public class ZimboPlayerHealthSaveData
{
    public int version = 1;
    public float currentHealth;
    public float maxHealth;
    public bool isDead;
}

/// <summary>
/// Hệ thống HP chính thức của Player.
///
/// Offline:
/// - Quản lý damage, healing, MaxHP và trạng thái chết.
/// - Lưu dữ liệu qua ZimboWorldSaveSystem.
/// - Không tự xử lý hồi sinh hoặc mất Inventory.
///
/// Online:
/// - Server được quyền thay đổi HP thật.
/// - Client không được tự gây damage hoặc hồi HP.
/// - Client chỉ áp dụng snapshot từ ZimboOnlinePlayerHealth.
/// - Client có thể phát DamageTaken chỉ để hiển thị hiệu ứng,
///   không thay đổi HP hoặc trạng thái gameplay.
/// </summary>
[DefaultExecutionOrder(-7000)]
[DisallowMultipleComponent]
public class ZimboPlayerHealth :
    MonoBehaviour,
    IZimboWorldSaveParticipant
{
    [Header("1. HP cơ sở")]

    [Tooltip(
        "HP tối đa khi Player bắt đầu một World mới.\n" +
        "Đơn vị: điểm HP.\n" +
        "Mặc định thử nghiệm: 100.\n" +
        "Phải lớn hơn 0.\n" +
        "Nâng cấp MaxHP trong gameplay được tính riêng " +
        "và được lưu theo World."
    )]
    [Min(1f)]
    [SerializeField]
    private float baseMaxHealth = 100f;

    [Header("2. Quy tắc hồi phục")]

    [Tooltip(
        "Giới hạn HP có thể hồi bằng ăn hoặc uống.\n" +
        "Đơn vị: tỷ lệ MaxHP, từ 0 đến 1.\n" +
        "Mặc định 0.5 = 50% MaxHP theo GDD.\n" +
        "Không giới hạn hồi HP từ băng gạc.\n" +
        "Ví dụ MaxHP 100, giá trị 0.5 cho phép " +
        "ăn/uống hồi tới tối đa 50 HP."
    )]
    [Range(0f, 1f)]
    [SerializeField]
    private float foodDrinkHealingCap = 0.5f;

    [Header("3. Debug")]

    [Tooltip(
        "Bật để ghi Console khi Player nhận damage, " +
        "hồi HP hoặc chết.\n" +
        "Không thay đổi gameplay.\n" +
        "Có thể tắt sau khi kiểm thử."
    )]
    [SerializeField]
    private bool logHealthEvents = false;

    private const int SaveVersion = 1;
    private const int RecentHitLimit = 256;

    private readonly HashSet<string> recentHitKeys =
        new HashSet<string>();

    private readonly Queue<string> hitKeyOrder =
        new Queue<string>();

    private ZimboPlayerMovement movement;
    private ZimboWeaponCombat weaponCombat;
    private PlayerEquipmentVisual equipment;
    private ZimboBatWaveAttack batWave;

    // Có component này thì Player thuộc hệ thống Online.
    // Chỉ NetworkObject đã Spawn mới chịu giới hạn quyền.
    private ZimboOnlinePlayerHealth onlineHealth;

    private bool initialized;
    private bool registered;
    private bool isDead;

    private bool controlsCaptured;
    private bool movementWasEnabled;
    private bool combatWasEnabled;
    private bool equipmentWasEnabled;
    private bool batWaveWasEnabled;

    public string SaveKey => "player.health";

    public float CurrentHealth { get; private set; }

    public float MaxHealth { get; private set; }

    public float BaseMaxHealth => Mathf.Max(1f, baseMaxHealth);

    public bool IsDead => initialized && isDead;

    public bool IsInitialized => initialized;

    public float HealthNormalized =>
        MaxHealth > 0f
            ? Mathf.Clamp01(CurrentHealth / MaxHealth)
            : 0f;

    public float FoodDrinkHealingCap =>
        foodDrinkHealingCap;

    public event Action<float, float> HealthChanged;
    public event Action<float> DamageTaken;
    public event Action<float> HealthRestored;
    public event Action Died;

    private void Awake()
    {
        movement =
            GetComponent<ZimboPlayerMovement>();

        weaponCombat =
            GetComponent<ZimboWeaponCombat>();

        equipment =
            GetComponent<PlayerEquipmentVisual>();

        batWave =
            GetComponentInChildren<ZimboBatWaveAttack>(true);

        onlineHealth =
            GetComponent<ZimboOnlinePlayerHealth>();
    }

    private void OnEnable()
    {
        TryRegisterWithWorld();
    }

    private void Start()
    {
        if (!registered)
            TryRegisterWithWorld();

        // Player Online được khởi tạo bởi Server,
        // không phụ thuộc WorldSave Offline.
        if (onlineHealth)
            return;

        if (!registered || !initialized)
        {
            Debug.LogError(
                "[Zimbo Player HP] Không khởi tạo được " +
                "trạng thái HP từ World Save.",
                this
            );
        }
    }

    private void TryRegisterWithWorld()
    {
        // Online không dùng chung SaveKey player.health
        // cho nhiều Player trong cùng World.
        if (onlineHealth)
            return;

        ZimboWorldSaveSystem save =
            ZimboWorldSaveSystem.Instance;

        if (save == null || !save.IsReady)
            return;

        registered = save.Register(this);
    }

    /// <summary>
    /// Đối tượng đã Spawn trên Client không có quyền
    /// thay đổi HP thật.
    ///
    /// Offline và Server vẫn có thể thực hiện gameplay.
    /// </summary>
    private bool IsOnlineClientReplica()
    {
        return onlineHealth &&
               onlineHealth.IsSpawned &&
               !onlineHealth.IsServer;
    }

    /// <summary>
    /// Nhận một lần sát thương hợp lệ.
    ///
    /// Online:
    /// - Chỉ Server được thực hiện thành công.
    /// - Client không thể tự trừ HP khi gọi hàm này.
    ///
    /// uniqueHitKey:
    /// - null/rỗng: mỗi lần gọi được tính là một hit.
    /// - Có giá trị: cùng khóa không gây damage lần hai
    ///   trong cửa sổ lịch sử hit gần nhất.
    /// </summary>
    /// <summary>Hệ số sát thương nhận vào (thẻ Kevlar Vest), Server đặt.</summary>
    public float DamageTakenMultiplier { get; set; } = 1f;

    public bool TakeDamage(
        float amount,
        string uniqueHitKey = null)
    {
        amount *= Mathf.Clamp(DamageTakenMultiplier, 0.1f, 1f);

        if (IsOnlineClientReplica() ||
            !initialized ||
            isDead ||
            !IsValidPositiveNumber(amount))
        {
            return false;
        }

        // Admin: chế độ bất tử (God / Creative).
        if (ZimboAdmin.BlocksDamage(this))
            return false;

        if (!string.IsNullOrEmpty(uniqueHitKey) &&
            recentHitKeys.Contains(uniqueHitKey))
        {
            return false;
        }

        float before = CurrentHealth;

        CurrentHealth = Mathf.Max(
            0f,
            CurrentHealth - amount
        );

        float actualDamage =
            before - CurrentHealth;

        if (actualDamage <= 0f)
            return false;

        RegisterHitKey(uniqueHitKey);

        DamageTaken?.Invoke(actualDamage);

        if (logHealthEvents)
        {
            Debug.Log(
                "[Zimbo Player HP] -" +
                actualDamage +
                " HP | " +
                CurrentHealth + "/" + MaxHealth,
                this
            );
        }

        if (CurrentHealth <= 0f)
        {
            isDead = true;
            ApplyLifeState();
        }

        HealthChanged?.Invoke(
            CurrentHealth,
            MaxHealth
        );

        if (isDead)
        {
            if (logHealthEvents)
            {
                Debug.Log(
                    "[Zimbo Player HP] Player đã chết.",
                    this
                );
            }

            Died?.Invoke();
        }

        return true;
    }

    /// <summary>
    /// Chỉ phát hiệu ứng khi Client nhận damage từ Server.
    ///
    /// Không trừ HP.
    /// Không ghi nhận HitKey.
    /// Không thay đổi IsDead.
    /// Không thay đổi CharacterController trực tiếp.
    ///
    /// ZimboOnlinePlayerHealth gọi hàm này trước khi áp
    /// dụng snapshot HP mới, để dùng lại hiệu ứng
    /// nháy trắng hiện có của ZimboPlayerDamageFeedback.
    /// </summary>
    public void PlayReplicatedDamageFeedback(float amount)
    {
        if (!IsOnlineClientReplica() ||
            !initialized ||
            isDead ||
            !IsValidPositiveNumber(amount))
        {
            return;
        }

        DamageTaken?.Invoke(amount);
    }

    /// <summary>
    /// Hồi HP theo nguồn hồi phục.
    ///
    /// FoodOrDrink chỉ hồi đến trần đã thiết lập.
    /// Bandage có thể hồi đến MaxHP.
    /// Other dành cho các hiệu ứng gameplay khác.
    ///
    /// Online chỉ Server được hồi HP.
    /// Không hồi HP khi Player đã chết.
    /// </summary>
    public bool Heal(
        float amount,
        ZimboHealingSource source)
    {
        if (IsOnlineClientReplica() ||
            !initialized ||
            isDead ||
            !IsValidPositiveNumber(amount))
        {
            return false;
        }

        float limit = MaxHealth;

        if (source == ZimboHealingSource.FoodOrDrink)
        {
            limit =
                MaxHealth * foodDrinkHealingCap;
        }

        if (CurrentHealth >= limit)
            return false;

        float before = CurrentHealth;

        CurrentHealth = Mathf.Min(
            limit,
            CurrentHealth + amount
        );

        float restored =
            CurrentHealth - before;

        if (restored <= 0f)
            return false;

        HealthRestored?.Invoke(restored);

        HealthChanged?.Invoke(
            CurrentHealth,
            MaxHealth
        );

        if (logHealthEvents)
        {
            Debug.Log(
                "[Zimbo Player HP] +" +
                restored +
                " HP | Nguồn: " + source,
                this
            );
        }

        return true;
    }

    /// <summary>
    /// Thay đổi MaxHP thật khi nhận nâng cấp hoặc hiệu ứng.
    ///
    /// Online chỉ Server được thay đổi MaxHP.
    /// preserveRatio = true: giữ tỷ lệ HP hiện tại.
    /// preserveRatio = false: giữ lượng HP hiện tại.
    /// Không dùng hàm này để hồi sinh.
    /// </summary>
    public bool SetMaxHealth(
        float newMaxHealth,
        bool preserveRatio)
    {
        if (IsOnlineClientReplica() ||
            !initialized ||
            !IsValidPositiveNumber(newMaxHealth))
        {
            return false;
        }

        if (Mathf.Approximately(
            MaxHealth,
            newMaxHealth
        ))
        {
            return false;
        }

        float oldMax = MaxHealth;
        float oldCurrent = CurrentHealth;

        MaxHealth = Mathf.Max(
            1f,
            newMaxHealth
        );

        if (preserveRatio && oldMax > 0f)
        {
            CurrentHealth =
                Mathf.Clamp01(oldCurrent / oldMax) *
                MaxHealth;
        }
        else
        {
            CurrentHealth = Mathf.Min(
                oldCurrent,
                MaxHealth
            );
        }

        // Thay đổi MaxHP không hồi sinh Player.
        if (isDead)
            CurrentHealth = 0f;

        HealthChanged?.Invoke(
            CurrentHealth,
            MaxHealth
        );

        return true;
    }

    public bool AddMaxHealth(
        float amount,
        bool preserveRatio)
    {
        if (IsOnlineClientReplica() ||
            !initialized ||
            float.IsNaN(amount) ||
            float.IsInfinity(amount))
        {
            return false;
        }

        return SetMaxHealth(
            Mathf.Max(
                1f,
                MaxHealth + amount
            ),
            preserveRatio
        );
    }

    private void RegisterHitKey(string key)
    {
        if (string.IsNullOrEmpty(key))
            return;

        if (!recentHitKeys.Add(key))
            return;

        hitKeyOrder.Enqueue(key);

        while (hitKeyOrder.Count > RecentHitLimit)
        {
            string oldest = hitKeyOrder.Dequeue();
            recentHitKeys.Remove(oldest);
        }
    }

    private void ClearRecentHits()
    {
        recentHitKeys.Clear();
        hitKeyOrder.Clear();
    }

    private static bool IsValidPositiveNumber(float value)
    {
        return value > 0f &&
               !float.IsNaN(value) &&
               !float.IsInfinity(value);
    }

    /// <summary>
    /// Khi chết, dừng các điều khiển đang có.
    /// Không tự tạo cơ chế hồi sinh tạm thời.
    /// Khi chuyển World và Player còn sống,
    /// khôi phục trạng thái component trước đó.
    /// </summary>
    private void ApplyLifeState()
    {
        if (isDead)
        {
            if (!controlsCaptured)
            {
                movementWasEnabled =
                    movement != null &&
                    movement.enabled;

                combatWasEnabled =
                    weaponCombat != null &&
                    weaponCombat.enabled;

                equipmentWasEnabled =
                    equipment != null &&
                    equipment.enabled;

                batWaveWasEnabled =
                    batWave != null &&
                    batWave.enabled;

                controlsCaptured = true;
            }

            if (movement != null)
                movement.enabled = false;

            if (weaponCombat != null)
                weaponCombat.enabled = false;

            if (equipment != null)
                equipment.enabled = false;

            if (batWave != null)
                batWave.enabled = false;
        }
        else if (controlsCaptured)
        {
            if (movement != null)
                movement.enabled = movementWasEnabled;

            if (weaponCombat != null)
                weaponCombat.enabled = combatWasEnabled;

            if (equipment != null)
                equipment.enabled = equipmentWasEnabled;

            if (batWave != null)
                batWave.enabled = batWaveWasEnabled;

            controlsCaptured = false;
        }
    }

    public string CaptureWorldState()
    {
        if (!initialized)
        {
            throw new InvalidOperationException(
                "Player HP chưa được khởi tạo."
            );
        }

        ZimboPlayerHealthSaveData data =
            new ZimboPlayerHealthSaveData
            {
                version = SaveVersion,
                currentHealth = CurrentHealth,
                maxHealth = MaxHealth,
                isDead = isDead
            };

        return JsonUtility.ToJson(data);
    }

    /// <summary>
    /// Áp dụng dữ liệu HP từ World Save hoặc
    /// snapshot đã được Online Health xác nhận.
    ///
    /// Không phát DamageTaken tại đây.
    /// Client Online chỉ phát hiệu ứng bằng
    /// PlayReplicatedDamageFeedback.
    /// </summary>
    public void ApplyWorldState(string json)
    {
        ZimboPlayerHealthSaveData data =
            JsonUtility.FromJson<ZimboPlayerHealthSaveData>(
                json
            );

        if (data == null ||
            data.version != SaveVersion ||
            !IsValidPositiveNumber(data.maxHealth) ||
            float.IsNaN(data.currentHealth) ||
            float.IsInfinity(data.currentHealth) ||
            data.currentHealth < 0f ||
            data.currentHealth > data.maxHealth ||
            data.isDead != (data.currentHealth <= 0f))
        {
            throw new InvalidOperationException(
                "Dữ liệu Player HP trong Save không hợp lệ."
            );
        }

        bool wasDead = isDead;

        MaxHealth = data.maxHealth;
        CurrentHealth = data.currentHealth;

        isDead = data.isDead;
        initialized = true;

        ClearRecentHits();
        ApplyLifeState();

        HealthChanged?.Invoke(
            CurrentHealth,
            MaxHealth
        );

        if (!wasDead && isDead)
            Died?.Invoke();
    }

    /// <summary>
    /// Khởi tạo HP khi tạo World mới.
    /// Online chỉ Server khởi tạo HP gameplay.
    /// </summary>
    public void InitializeForNewWorld()
    {
        if (IsOnlineClientReplica())
            return;

        MaxHealth =
            Mathf.Max(1f, baseMaxHealth);

        CurrentHealth = MaxHealth;

        isDead = false;
        initialized = true;

        ClearRecentHits();
        ApplyLifeState();

        HealthChanged?.Invoke(
            CurrentHealth,
            MaxHealth
        );
    }

    /// <summary>
    /// Hồi sinh Player với tỉ lệ HP (0-1).
    /// Giữ nguyên MaxHP hiện tại (nâng cấp từ thẻ).
    /// </summary>
    public void Revive(float healthRatio)
    {
        if (IsOnlineClientReplica())
            return;

        if (!initialized)
        {
            InitializeForNewWorld();
            return;
        }

        CurrentHealth = Mathf.Clamp(
            MaxHealth * Mathf.Clamp01(healthRatio),
            1f,
            MaxHealth
        );

        isDead = false;

        ClearRecentHits();
        ApplyLifeState();

        HealthChanged?.Invoke(
            CurrentHealth,
            MaxHealth
        );
    }

#if UNITY_EDITOR
    [ContextMenu("Zimbo/Test HP/Take 25 Damage")]
    private void EditorTakeDamage()
    {
        if (!Application.isPlaying)
            return;

        TakeDamage(
            25f,
            "EditorTest-" +
            Guid.NewGuid().ToString("N")
        );
    }

    [ContextMenu("Zimbo/Test HP/Heal 25 FoodOrDrink")]
    private void EditorHealFood()
    {
        if (!Application.isPlaying)
            return;

        Heal(
            25f,
            ZimboHealingSource.FoodOrDrink
        );
    }

    [ContextMenu("Zimbo/Test HP/Heal 25 Bandage")]
    private void EditorHealBandage()
    {
        if (!Application.isPlaying)
            return;

        Heal(
            25f,
            ZimboHealingSource.Bandage
        );
    }

    [ContextMenu("Zimbo/Test HP/Reset Health For Editor")]
    private void EditorResetHealth()
    {
        if (!Application.isPlaying)
            return;

        InitializeForNewWorld();
    }
#endif

    private void OnDisable()
    {
        if (!registered)
            return;

        ZimboWorldSaveSystem save =
            ZimboWorldSaveSystem.Instance;

        if (save != null)
            save.Unregister(this);

        registered = false;
    }

    private void OnValidate()
    {
        baseMaxHealth =
            Mathf.Max(1f, baseMaxHealth);

        foodDrinkHealingCap =
            Mathf.Clamp01(foodDrinkHealingCap);
    }
}
