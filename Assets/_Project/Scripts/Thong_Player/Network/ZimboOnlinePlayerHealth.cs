
using System;
using System.Collections.Generic;
using Unity.Netcode;
using UnityEngine;

/// <summary>
/// HP Online của từng Player.
///
/// Server:
/// - Quản lý HP gameplay thông qua ZimboPlayerHealth.
/// - Xác nhận damage và healing.
/// - Đồng bộ CurrentHP, MaxHP và trạng thái chết.
///
/// Client:
/// - Chỉ đọc trạng thái HP do Server gửi.
/// - Không gọi TakeDamage để thay đổi gameplay.
/// - Phát hiệu ứng DamageTaken riêng khi HP giảm.
/// - Giữ trạng thái HP chính xác theo snapshot Server.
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
    /// Current, Maximum và Dead được cập nhật cùng nhau.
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
        "Hệ thống HP gốc của Player trên cùng GameObject.\n" +
        "Server sử dụng để xử lý damage, healing, " +
        "MaxHP và chống damage trùng.\n" +
        "Trên Prefab Online phải Disable component này " +
        "để không đăng ký SaveKey player.health chung.\n" +
        "Không xóa component.\n" +
        "Để trống sẽ tự tìm."
    )]
    [SerializeField]
    private ZimboPlayerHealth playerHealth;

    [Tooltip(
        "Hệ thống chiến đấu Online của Player.\n" +
        "Khi Player chết, Server vô hiệu hóa Combat.\n" +
        "Khi HP được khởi tạo lại bằng lệnh hợp lệ, " +
        "Combat được khôi phục nếu chính hệ thống " +
        "này đã tắt nó.\n" +
        "Để trống sẽ tự tìm."
    )]
    [SerializeField]
    private ZimboOnlineWeaponCombat onlineCombat;

    [Header("2. Debug")]

    [Tooltip(
        "Ghi Console khi Server cập nhật HP " +
        "hoặc trạng thái chết của Player.\n" +
        "Hiển thị Client ID, CurrentHP, MaxHP và Dead.\n" +
        "Không ảnh hưởng gameplay.\n" +
        "Nên tắt sau khi kiểm thử."
    )]
    [SerializeField]
    private bool logHealth = false;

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
    /// HUD và hệ thống gameplay khác có thể theo dõi
    /// trạng thái HP được Server đồng bộ.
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

            // Mỗi Player được Server khởi tạo
            // trạng thái HP gameplay độc lập.
            playerHealth.InitializeForNewWorld();

            PublishServerHealth();
            UpdateServerCombatState();

            ZimboOnlinePlayerRegistry.Register(
                this,
                playerHealth
            );
        }
        else
        {
            // Client mới tham gia hoặc reconnect:
            // áp dụng snapshot hiện tại, không phát
            // hiệu ứng damage giả khi vừa Spawn.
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
    /// Nhận thay đổi từ HP gameplay trên Server.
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
    /// Gửi snapshot HP thật.
    /// NetworkVariable chỉ ghi khi trạng thái thay đổi.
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
    /// Client áp dụng snapshot HP từ Server.
    /// Không gọi gameplay TakeDamage trên Client.
    ///
    /// Nếu HP thực sự giảm, chỉ phát hiệu ứng trực quan.
    /// Server vẫn giữ toàn bộ quyền gây sát thương.
    /// </summary>
    private void OnHealthReplicated(
        HealthState previous,
        HealthState current)
    {
        if (!IsSpawned)
            return;

        // Mọi máy đều thấy Player này nháy trắng khi mất máu (bất kể nguồn sát thương).
        if (!current.dead && current.current < previous.current - 0.01f)
        {
            Transform visual = transform.Find("Visual");
            ZimboSpriteWhiteFlash.Play(visual ? visual : transform);
            ZimboDamageNumbers.Show(transform.position, previous.current - current.current, true);
        }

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
    /// Cập nhật HP bản sao trên Client.
    ///
    /// 1. Kiểm tra snapshot hợp lệ.
    /// 2. Phát DamageTaken dùng cho hiệu ứng hình ảnh.
    /// 3. Áp dụng đúng HP Server.
    ///
    /// Không thực hiện damage gameplay trên Client.
    /// Knockback vật lý sẽ được Server xử lý và
    /// vị trí mới được đồng bộ bằng Player Bridge.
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

        // Chỉ phát DamageTaken nếu đang có snapshot cũ,
        // Player chưa chết và lượng HP thực tế đã giảm.
        //
        // Không phát hiệu ứng khi chỉ đổi MaxHP.
        if (playDamageFeedback &&
            playerHealth.IsInitialized &&
            !playerHealth.IsDead &&
            current < playerHealth.CurrentHealth &&
            Mathf.Approximately(
                playerHealth.MaxHealth,
                maximum
            ))
        {
            float actualDamage =
                playerHealth.CurrentHealth - current;

            playerHealth.PlayReplicatedDamageFeedback(
                actualDamage
            );
        }

        // HP gameplay bản sao chỉ được cập nhật
        // từ snapshot đã nhận của Server.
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
    /// Khi Player chết, Server dừng chiến đấu Online.
    /// Chỉ khôi phục component nếu hệ thống này đã
    /// vô hiệu hóa nó trước đó.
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
    /// uniqueHitKey chống tính trùng cùng một đòn.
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

    // Log tạm để kiểm tra PvP (client đánh host). Tắt khi đã ổn.
    private static readonly bool LogPvpHits = true;

    /// <summary>
    /// Server: sát thương PvP (súng hoặc cận chiến của Player khác).
    /// Nháy trắng và số sát thương đã có sẵn qua OnHealthReplicated;
    /// hàm này bổ sung tiếng Hit trên mọi máy, giống khi đánh Zimbo.
    /// playHitSound = false khi nơi gọi đã tự phát tiếng Hit trên Server.
    /// </summary>
    public bool TakePvpDamageServer(
        float amount,
        Vector3 hitPoint,
        ulong attackerClientId,
        bool playHitSound = true)
    {
        float before = playerHealth ? playerHealth.CurrentHealth : 0f;

        if (!TakeServerDamage(amount))
        {
            if (LogPvpHits)
            {
                Debug.Log(
                    "[Zimbo PvP] Bỏ qua: client " + attackerClientId +
                    " -> client " + OwnerClientId +
                    " | IsServer=" + IsServer +
                    " IsSpawned=" + IsSpawned +
                    " Init=" + (playerHealth && playerHealth.IsInitialized) +
                    " Dead=" + (playerHealth && playerHealth.IsDead) +
                    " Damage=" + amount,
                    this
                );
            }

            return false;
        }

        if (LogPvpHits)
        {
            Debug.Log(
                "[Zimbo PvP] Trúng: client " + attackerClientId +
                " -> client " + OwnerClientId +
                " | -" + (before - playerHealth.CurrentHealth) + " HP",
                this
            );
        }

        if (playHitSound && IsClient)
            ZimboSfx.Play(ZimboSfx.Kind.Hit, hitPoint);

        PvpHitSoundClientRpc(hitPoint);
        return true;
    }

    [Rpc(SendTo.NotServer)]
    private void PvpHitSoundClientRpc(Vector3 hitPoint)
    {
        ZimboSfx.Play(ZimboSfx.Kind.Hit, hitPoint);
    }

    /// <summary>Bán kính thân Player khi tính trúng PvP (CharacterController 0.4).</summary>
    public const float PvpBodyRadius = 0.45f;

    private static readonly List<ZimboOnlinePlayerRegistry.PlayerEntry> pvpEntries =
        new List<ZimboOnlinePlayerRegistry.PlayerEntry>();

    /// <summary>
    /// Server + Friendly Fire bật: các Player còn sống, khác người tấn công.
    /// Lấy từ registry của Server (giống Zimbo chọn mục tiêu), không dựa vào
    /// Collider hay Layer nên không bị lệch độ cao đạn/sóng.
    /// Client hoặc Friendly Fire tắt: danh sách rỗng.
    /// </summary>
    public static void CopyPvpTargets(
        List<ZimboOnlinePlayerHealth> destination,
        ulong attackerClientId)
    {
        destination.Clear();

        if (!ZimboOnlinePlayerBuilder.FriendlyFireEnabled)
            return;

        ZimboOnlinePlayerRegistry.CopyServerPlayersTo(pvpEntries);

        foreach (ZimboOnlinePlayerRegistry.PlayerEntry entry in pvpEntries)
        {
            if (entry.IsValid &&
                entry.OnlineHealth.OwnerClientId != attackerClientId)
            {
                destination.Add(entry.OnlineHealth);
            }
        }
    }

    /// <summary>
    /// Server hồi phục HP cho Player.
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
    /// preserveRatio = true: giữ phần trăm HP hiện tại.
    /// preserveRatio = false: giữ HP hiện tại.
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
    /// Player được hồi sinh theo gameplay.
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

    /// <summary>
    /// Server hồi sinh Player với tỉ lệ HP, giữ MaxHP.
    /// </summary>
    public void ReviveOnServer(float healthRatio)
    {
        if (!IsServer ||
            !IsSpawned ||
            !playerHealth)
        {
            return;
        }

        playerHealth.Revive(healthRatio);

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
