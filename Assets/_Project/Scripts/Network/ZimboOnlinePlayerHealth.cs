
using System;
using Unity.Netcode;
using UnityEngine;

/// <summary>
/// HP Online của từng Player.
///
/// Server sử dụng ZimboPlayerHealth hiện có để
/// xử lý damage, healing, MaxHP và trạng thái chết.
///
/// Mỗi NetworkObject Player có một NetworkVariable
/// riêng. Client chỉ nhận bản sao để hiển thị.
///
/// Không quản lý Canvas, Slider hoặc TextMeshPro.
/// Các thành phần HUD thuộc ZimboOnlineHealthHUD.
/// </summary>
[DisallowMultipleComponent]
[RequireComponent(typeof(NetworkObject))]
[RequireComponent(typeof(ZimboPlayerHealth))]
[DefaultExecutionOrder(1000)]
public sealed class ZimboOnlinePlayerHealth : NetworkBehaviour
{
    /// <summary>
    /// Gói trạng thái HP đồng bộ.
    /// Current, Maximum và Dead được cập nhật
    /// cùng nhau để tránh trạng thái không nhất quán.
    /// </summary>
    public struct HealthState :
        INetworkSerializable,
        IEquatable<HealthState>
    {
        public float current;
        public float maximum;
        public bool dead;

        public void NetworkSerialize<T>(
            BufferSerializer<T> serializer)
            where T : IReaderWriter
        {
            serializer.SerializeValue(ref current);
            serializer.SerializeValue(ref maximum);
            serializer.SerializeValue(ref dead);
        }

        public bool Equals(HealthState other)
        {
            return current.Equals(other.current) &&
                   maximum.Equals(other.maximum) &&
                   dead == other.dead;
        }

        public override bool Equals(object obj)
        {
            return obj is HealthState other &&
                   Equals(other);
        }

        public override int GetHashCode()
        {
            unchecked
            {
                int hash = current.GetHashCode();
                hash = hash * 397 + maximum.GetHashCode();
                hash = hash * 397 + dead.GetHashCode();
                return hash;
            }
        }
    }

    [Header("1. Thành phần gameplay")]

    [Tooltip(
        "Hệ thống HP gốc của Player, nằm trên cùng " +
        "GameObject. Server sử dụng hệ này để xử lý " +
        "damage, healing, MaxHP và chống damage trùng. " +
        "Trên prefab Online phải Disable component này " +
        "để không đăng ký SaveKey player.health chung. " +
        "Không xóa component. Để trống sẽ tự tìm."
    )]
    [SerializeField]
    private ZimboPlayerHealth playerHealth;

    [Tooltip(
        "Hệ thống chiến đấu Online nằm trên Player. " +
        "Khi Player chết, Server vô hiệu hóa combat. " +
        "Khi HP được khởi tạo lại bằng lệnh hợp lệ " +
        "trên Server, combat được khôi phục nếu chính " +
        "hệ thống này đã tắt nó. Để trống sẽ tự tìm."
    )]
    [SerializeField]
    private ZimboOnlineWeaponCombat onlineCombat;

    [Header("2. Debug")]

    [Tooltip(
        "Bật log Console khi Server cập nhật HP " +
        "hoặc trạng thái chết của Player. " +
        "Log bao gồm Client ID, CurrentHP, MaxHP " +
        "và trạng thái Dead. Không thay đổi gameplay. " +
        "Nên tắt sau khi kiểm thử."
    )]
    [SerializeField]
    private bool logHealth = false;

    // Chỉ Server được ghi dữ liệu HP.
    // Mỗi NetworkObject có trạng thái riêng.
    private readonly NetworkVariable<HealthState>
        syncedHealth = new NetworkVariable<HealthState>(
            new HealthState
            {
                current = 100f,
                maximum = 100f,
                dead = false
            },
            NetworkVariableReadPermission.Everyone,
            NetworkVariableWritePermission.Server
        );

    private bool combatDisabledByDeath;

    public float CurrentHealth =>
        syncedHealth.Value.current;

    public float MaxHealth =>
        syncedHealth.Value.maximum;

    public bool IsDead =>
        syncedHealth.Value.dead;

    public float HealthNormalized =>
        MaxHealth > 0f
            ? Mathf.Clamp01(CurrentHealth / MaxHealth)
            : 0f;

    /// <summary>
    /// Thông báo HP đã được Server đồng bộ.
    /// HUD đăng ký sự kiện này để cập nhật Slider.
    /// </summary>
    public event Action<float, float> HealthChanged;

    public event Action Died;

    private void Awake()
    {
        if (!playerHealth)
        {
            playerHealth =
                GetComponent<ZimboPlayerHealth>();
        }

        if (!onlineCombat)
        {
            onlineCombat =
                GetComponent<ZimboOnlineWeaponCombat>();
        }
    }

    public override void OnNetworkSpawn()
    {
        if (!playerHealth)
        {
            Debug.LogError(
                "[Zimbo Online HP] " +
                "Thiếu ZimboPlayerHealth.",
                this
            );

            return;
        }

        combatDisabledByDeath = false;

        // Không cho HP Offline đăng ký SaveKey
        // dùng chung giữa nhiều Player Online.
        if (playerHealth.enabled)
        {
            Debug.LogWarning(
                "[Zimbo Online HP] " +
                "Tự Disable ZimboPlayerHealth để " +
                "tránh đăng ký SaveKey chung.",
                this
            );

            playerHealth.enabled = false;
        }

        syncedHealth.OnValueChanged +=
            OnHealthReplicated;

        if (IsServer)
        {
            playerHealth.HealthChanged +=
                OnServerHealthChanged;

            playerHealth.Died +=
                OnServerDied;

            // Mỗi Player mới được Server khởi tạo
            // một trạng thái HP độc lập.
            playerHealth.InitializeForNewWorld();

            PublishServerHealth();
            UpdateServerCombatState();

            // Chỉ Server đăng ký Player sau khi HP gốc đã được
            // khởi tạo. AI Zimbo sẽ lấy danh sách từ registry này
            // thay vì tự quét một Player đầu tiên trong Scene.
            ZimboOnlinePlayerRegistry.Register(
                this,
                playerHealth
            );
        }
        else
        {
            // Client mới kết nối nhận snapshot
            // HP hiện tại của Player.
            ApplyClientHealth(
                syncedHealth.Value,
                false
            );
        }

        HealthChanged?.Invoke(
            CurrentHealth,
            MaxHealth
        );
    }

    /// <summary>
    /// Nhận thay đổi HP từ hệ thống gốc.
    /// Chỉ Server xuất bản dữ liệu lên mạng.
    /// </summary>
    private void OnServerHealthChanged(
        float current,
        float maximum)
    {
        if (!IsServer || !IsSpawned)
            return;

        PublishServerHealth();
        UpdateServerCombatState();
    }

    private void OnServerDied()
    {
        if (!IsServer || !IsSpawned)
            return;

        UpdateServerCombatState();
    }

    /// <summary>
    /// Gửi snapshot HP chính xác của Server.
    /// Chỉ ghi khi trạng thái thực sự thay đổi.
    /// </summary>
    private void PublishServerHealth()
    {
        if (!IsServer ||
            !IsSpawned ||
            !playerHealth ||
            !playerHealth.IsInitialized)
        {
            return;
        }

        HealthState next = new HealthState
        {
            current = playerHealth.CurrentHealth,
            maximum = playerHealth.MaxHealth,
            dead = playerHealth.IsDead
        };

        if (syncedHealth.Value.Equals(next))
            return;

        syncedHealth.Value = next;

        if (logHealth)
        {
            Debug.Log(
                "[Zimbo Online HP] Player " +
                OwnerClientId +
                " | HP=" + next.current +
                "/" + next.maximum +
                " | Dead=" + next.dead,
                this
            );
        }
    }

    /// <summary>
    /// NetworkVariable thông báo trạng thái mới.
    /// Client áp dụng snapshot vào bản sao HP
    /// nhằm tái sử dụng các sự kiện visual cũ.
    /// </summary>
    private void OnHealthReplicated(
        HealthState previous,
        HealthState current)
    {
        if (!IsSpawned)
            return;

        if (!IsServer)
        {
            ApplyClientHealth(
                current,
                true
            );
        }

        HealthChanged?.Invoke(
            current.current,
            current.maximum
        );

        if (!previous.dead && current.dead)
        {
            Died?.Invoke();
        }
    }

    /// <summary>
    /// Client đồng bộ bản sao của HP gốc.
    ///
    /// Khi HP giảm, phát DamageTaken thông qua
    /// TakeDamage để dùng lại hiệu ứng nháy trắng.
    ///
    /// Snapshot cuối cùng của Server luôn có
    /// quyền ưu tiên cao nhất.
    ///
    /// Knockback vật lý thực cần xử lý trên Server,
    /// không để Client tự thay đổi vị trí Player.
    /// </summary>
    private void ApplyClientHealth(
        HealthState state,
        bool playDamageFeedback)
    {
        if (!playerHealth)
            return;

        if (!IsFinitePositive(state.maximum) ||
            !IsFiniteNonNegative(state.current) ||
            state.current > state.maximum ||
            state.dead != (state.current <= 0f))
        {
            Debug.LogWarning(
                "[Zimbo Online HP] Snapshot HP " +
                "không hợp lệ, bỏ qua.",
                this
            );
            return;
        }

        float maximum = state.maximum;
        float current = state.current;

        // Kích hoạt phản hồi damage trên Client
        // khi HP thực sự giảm.
        if (playDamageFeedback &&
            playerHealth.IsInitialized &&
            !playerHealth.IsDead &&
            current < playerHealth.CurrentHealth &&
            Mathf.Approximately(
                playerHealth.MaxHealth,
                maximum
            ))
        {
            float damage =
                playerHealth.CurrentHealth - current;

            playerHealth.TakeDamage(damage);
        }

        // Áp dụng chính xác dữ liệu Server.
        // Không phụ thuộc các sự kiện trung gian
        // có thể bị gộp trong quá trình đồng bộ.
        ZimboPlayerHealthSaveData data =
            new ZimboPlayerHealthSaveData
            {
                version = 1,
                currentHealth = current,
                maxHealth = maximum,
                isDead = state.dead
            };

        playerHealth.ApplyWorldState(
            JsonUtility.ToJson(data)
        );
    }

    /// <summary>
    /// Server ngừng chiến đấu khi Player chết.
    /// Chỉ khôi phục component nếu chính hệ thống
    /// này đã vô hiệu hóa nó trước đó.
    /// </summary>
    private void UpdateServerCombatState()
    {
        if (!IsServer ||
            !playerHealth ||
            !onlineCombat)
        {
            return;
        }

        if (playerHealth.IsDead)
        {
            if (onlineCombat.enabled)
            {
                onlineCombat.enabled = false;
                combatDisabledByDeath = true;
            }
        }
        else if (combatDisabledByDeath)
        {
            onlineCombat.enabled = true;
            combatDisabledByDeath = false;
        }
    }

    /// <summary>
    /// API gây sát thương chính thức cho Player Online.
    ///
    /// Chỉ Server được gọi thành công.
    /// uniqueHitKey dùng để ngăn cùng một đòn
    /// bị tính sát thương nhiều lần.
    /// </summary>
    public bool TakeServerDamage(
        float amount,
        string uniqueHitKey = null)
    {
        if (!IsServer ||
            !IsSpawned ||
            !playerHealth ||
            !playerHealth.IsInitialized ||
            !IsFinitePositive(amount))
        {
            return false;
        }

        return playerHealth.TakeDamage(
            amount,
            uniqueHitKey
        );
    }

    /// <summary>
    /// Server hồi phục HP cho Player.
    /// Giữ quy tắc hồi phục theo nguồn từ hệ HP gốc.
    /// Không hồi sinh Player đã chết.
    /// </summary>
    public bool HealOnServer(
        float amount,
        ZimboHealingSource source)
    {
        if (!IsServer ||
            !IsSpawned ||
            !playerHealth ||
            !IsFinitePositive(amount))
        {
            return false;
        }

        return playerHealth.Heal(
            amount,
            source
        );
    }

    /// <summary>
    /// Thay đổi MaxHP từ hệ nâng cấp trên Server.
    ///
    /// preserveRatio = true:
    /// giữ phần trăm HP hiện tại.
    ///
    /// preserveRatio = false:
    /// giữ lượng HP hiện tại trong giới hạn mới.
    /// </summary>
    public bool SetMaxHealthOnServer(
        float maximum,
        bool preserveRatio)
    {
        if (!IsServer ||
            !IsSpawned ||
            !playerHealth ||
            !IsFinitePositive(maximum))
        {
            return false;
        }

        return playerHealth.SetMaxHealth(
            maximum,
            preserveRatio
        );
    }

    /// <summary>
    /// Khởi tạo lại HP khi Server đã xác nhận
    /// việc hồi sinh theo gameplay.
    ///
    /// Không tự động hồi sinh khi HP về 0.
    /// </summary>
    public void ResetHealthOnServer()
    {
        if (!IsServer ||
            !IsSpawned ||
            !playerHealth)
        {
            return;
        }

        playerHealth.InitializeForNewWorld();

        PublishServerHealth();
        UpdateServerCombatState();
    }

    private static bool IsFinitePositive(float value)
    {
        return value > 0f &&
               !float.IsNaN(value) &&
               !float.IsInfinity(value);
    }

    private static bool IsFiniteNonNegative(float value)
    {
        return value >= 0f &&
               !float.IsNaN(value) &&
               !float.IsInfinity(value);
    }

    public override void OnNetworkDespawn()
    {
        // Gỡ Player khỏi danh sách mục tiêu trước khi kết thúc
        // vòng đời NetworkObject (disconnect/despawn).
        ZimboOnlinePlayerRegistry.Unregister(this);

        syncedHealth.OnValueChanged -=
            OnHealthReplicated;

        if (IsServer && playerHealth)
        {
            playerHealth.HealthChanged -=
                OnServerHealthChanged;

            playerHealth.Died -=
                OnServerDied;
        }

        combatDisabledByDeath = false;
    }

    private void Reset()
    {
        playerHealth =
            GetComponent<ZimboPlayerHealth>();

        onlineCombat =
            GetComponent<ZimboOnlineWeaponCombat>();
    }

#if UNITY_EDITOR
    // Chỉ có hiệu lực khi thực thi trên Server.
    // Không tạo RPC debug để Client thay đổi HP.

    [ContextMenu("Zimbo Online/Server: Damage 25 HP")]
    private void EditorTestDamage()
    {
        if (!Application.isPlaying || !IsServer)
            return;

        TakeServerDamage(
            25f,
            Guid.NewGuid().ToString("N")
        );
    }

    [ContextMenu("Zimbo Online/Server: Heal 25 HP")]
    private void EditorTestHeal()
    {
        if (!Application.isPlaying || !IsServer)
            return;

        HealOnServer(
            25f,
            ZimboHealingSource.Bandage
        );
    }

    [ContextMenu("Zimbo Online/Server: Reset HP")]
    private void EditorTestReset()
    {
        if (!Application.isPlaying || !IsServer)
            return;

        ResetHealthOnServer();
    }
#endif
}
