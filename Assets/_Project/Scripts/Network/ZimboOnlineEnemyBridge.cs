
using System;
using System.Collections.Generic;
using Unity.Collections;
using Unity.Netcode;
using Unity.Netcode.Components;
using UnityEngine;
using UnityEngine.AI;

/// <summary>
/// Đồng bộ Zimbo giữa Dedicated Server và Client.
///
/// Server:
/// - Chạy AI, HP, Combat, NavMesh và CharacterController.
/// - Quyết định animation và trạng thái chết.
/// - Đồng bộ chỉ số Sprite và thời gian biến mất.
///
/// Client:
/// - Không chạy AI, Combat hoặc Physics.
/// - Hiển thị frame Sprite từ Server.
/// - Phát Blink/Scale đồng bộ theo NetworkTime.
/// - Chờ Server Despawn sau khi chết.
/// </summary>
[DisallowMultipleComponent]
[RequireComponent(typeof(NetworkObject))]
[RequireComponent(typeof(NetworkTransform))]
[RequireComponent(typeof(ZimboEnemyMovement))]
[RequireComponent(typeof(ZimboEnemyVisual))]
[DefaultExecutionOrder(1100)]
public sealed class ZimboOnlineEnemyBridge : NetworkBehaviour
{
    /// <summary>
    /// Server: một Zimbo vừa chết (dùng cho tiền rơi, XP...).
    /// </summary>
    public static event Action<ZimboOnlineEnemyBridge> ServerEnemyDied;

    [Header("0. Phần thưởng")]

    [Tooltip(
        "Tỉ lệ % loại Zimbo này làm rơi tiền khi chết.\n" +
        "Số tiền lấy ngẫu nhiên trong khoảng Min/Max chung " +
        "của ZimboOnlineRewardDirector."
    )]
    [Range(0f, 100f)]
    [SerializeField]
    private float moneyDropChance = 35f;

    [Tooltip(
        "XP rơi ra khi loại Zimbo này chết (trước khi nhân " +
        "hệ số theo ngày World)."
    )]
    [Min(0)]
    [SerializeField]
    private int xpReward = 10;

    /// <summary>Server: các Zimbo đang tồn tại (công trình, Blood Moon...).</summary>
    public static readonly List<ZimboOnlineEnemyBridge> ServerActive =
        new List<ZimboOnlineEnemyBridge>();

    /// <summary>Mọi máy: các Zimbo đang spawn (kiểm tra chỗ đặt công trình).</summary>
    public static readonly List<ZimboOnlineEnemyBridge> AllSpawned =
        new List<ZimboOnlineEnemyBridge>();

    public bool IsDeadSynced => syncedDead.Value;

    /// <summary>
    /// Server: Zimbo đang đánh công trình (INT-DF-16) =
    /// đang truy đuổi/tìm Player và bị chặn đứng (gần như không di chuyển).
    /// Zimbo đi lang thang ngang qua không tính.
    /// </summary>
    public bool IsAttackingStructureServer
    {
        get
        {
            if (!movement || syncedDead.Value)
                return false;

            ZimboEnemyMovement.AwarenessMode mode = movement.CurrentMode;

            if (mode == ZimboEnemyMovement.AwarenessMode.Wandering)
                return false;

            if (agent && agent.enabled)
            {
                Vector3 v = agent.velocity;
                v.y = 0f;
                return v.sqrMagnitude < 0.5f * 0.5f;
            }

            return true;
        }
    }

    public float MoneyDropChance => moneyDropChance;

    public int XpReward => xpReward;

    public struct DisappearState :
        INetworkSerializable,
        IEquatable<DisappearState>
    {
        public bool active;
        public byte mode;
        public double startServerTime;
        public float duration;
        public float finalScale;
        public float blinkFrequency;

        public void NetworkSerialize<T>(
            BufferSerializer<T> serializer)
            where T : IReaderWriter
        {
            serializer.SerializeValue(ref active);
            serializer.SerializeValue(ref mode);
            serializer.SerializeValue(ref startServerTime);
            serializer.SerializeValue(ref duration);
            serializer.SerializeValue(ref finalScale);
            serializer.SerializeValue(ref blinkFrequency);
        }

        public bool Equals(DisappearState other)
        {
            return active == other.active &&
                   mode == other.mode &&
                   startServerTime.Equals(other.startServerTime) &&
                   duration.Equals(other.duration) &&
                   finalScale.Equals(other.finalScale) &&
                   blinkFrequency.Equals(other.blinkFrequency);
        }

        public override bool Equals(object obj)
        {
            return obj is DisappearState other &&
                   Equals(other);
        }

        public override int GetHashCode()
        {
            unchecked
            {
                int hash = active.GetHashCode();
                hash = hash * 397 + mode.GetHashCode();
                hash = hash * 397 + startServerTime.GetHashCode();
                hash = hash * 397 + duration.GetHashCode();
                hash = hash * 397 + finalScale.GetHashCode();
                hash = hash * 397 + blinkFrequency.GetHashCode();
                return hash;
            }
        }
    }

    [Header("1. Thành phần Zimbo")]

    [Tooltip(
        "ZimboEnemyMovement hiện có.\n" +
        "Chỉ Dedicated Server chạy AI, NavMesh,\n" +
        "tầm nhìn, nghe tiếng động và truy đuổi.\n" +
        "Để trống sẽ tự tìm trên GameObject."
    )]
    [SerializeField]
    private ZimboEnemyMovement movement;

    [Tooltip(
        "ZimboEnemyVisual quản lý Sprite Animation.\n" +
        "Server quyết định frame hiện tại.\n" +
        "Client hiển thị frame nhận được từ Server.\n" +
        "Để trống sẽ tự tìm."
    )]
    [SerializeField]
    private ZimboEnemyVisual visual;

    [Tooltip(
        "ZimboEnemyHealth hiện có.\n" +
        "Server quản lý HP, Knockback và Death.\n" +
        "Bridge lắng nghe sự kiện Died và\n" +
        "DisappearanceStarted để đồng bộ hiệu ứng.\n" +
        "Để trống sẽ tự tìm."
    )]
    [SerializeField]
    private ZimboEnemyHealth health;

    [Tooltip(
        "Combat cận chiến của Zimbo Small và Big.\n" +
        "Chỉ Server chạy component này.\n" +
        "Không sử dụng thì để trống."
    )]
    [SerializeField]
    private ZimboEnemyAttack meleeCombat;

    [Tooltip(
        "Combat của Zimbo Axe.\n" +
        "Chỉ Server chạy ném rìu, nhặt rìu\n" +
        "và các đòn đánh liên quan.\n" +
        "Không sử dụng thì để trống."
    )]
    [SerializeField]
    private ZimboAxeCombat axeCombat;

    [Tooltip(
        "NavMeshAgent của Zimbo.\n" +
        "Server dùng để tính đường đi.\n" +
        "Client tắt NavMeshAgent để không\n" +
        "thay đổi vị trí do NetworkTransform quản lý."
    )]
    [SerializeField]
    private NavMeshAgent agent;

    [Tooltip(
        "CharacterController của Zimbo.\n" +
        "Server dùng cho di chuyển và va chạm.\n" +
        "Client không tự mô phỏng chuyển động.\n" +
        "Không tháo component khỏi Prefab."
    )]
    [SerializeField]
    private CharacterController controller;

    [Tooltip(
        "Icon nhận biết Player trên đầu Zimbo.\n" +
        "Tạm tắt trên Client vì trạng thái\n" +
        "cảnh báo chưa được đồng bộ trong bước này.\n" +
        "Không ảnh hưởng AI trên Server."
    )]
    [SerializeField]
    private ZimboAwarenessIndicator awarenessIndicator;

    // ==================================================
    // INT-DF-13 / INT-DF-14: hiệu ứng tấn công cho Client
    // ==================================================

    public void ServerBroadcastAxeThrow(Vector3 spawnPoint, Vector3 direction, string facing)
    {
        if (IsServer && IsSpawned)
            AxeThrownClientRpc(spawnPoint, direction, new FixedString32Bytes(facing ?? ""));
    }

    public void ServerBroadcastAxeCollected()
    {
        if (IsServer && IsSpawned)
            AxeCollectedClientRpc();
    }

    public void ServerBroadcastShockwave(Vector3 position)
    {
        if (IsServer && IsSpawned)
            ShockwaveClientRpc(position);
    }

    [Rpc(SendTo.NotServer)]
    private void AxeThrownClientRpc(Vector3 spawnPoint, Vector3 direction, FixedString32Bytes facing)
    {
        ZimboAxeCombat axe = GetComponent<ZimboAxeCombat>();

        if (axe)
            axe.ClientSpawnVisualAxe(spawnPoint, direction, facing.ToString());
    }

    [Rpc(SendTo.NotServer)]
    private void AxeCollectedClientRpc()
    {
        ZimboAxeCombat axe = GetComponent<ZimboAxeCombat>();

        if (axe)
            axe.ClientRemoveVisualAxe();
    }

    [Rpc(SendTo.NotServer)]
    private void ShockwaveClientRpc(Vector3 position)
    {
        ZimboEnemyAttack attack = GetComponent<ZimboEnemyAttack>();

        if (attack)
            attack.ClientSpawnVisualShockwave(position);
    }

    [Header("2. Đồng bộ Animation")]

    [Tooltip(
        "Tần suất Server kiểm tra frame Sprite.\n" +
        "Đơn vị: lần mỗi giây. Mặc định: 30.\n" +
        "Chỉ gửi NetworkVariable khi frame thay đổi.\n" +
        "Tăng để bắt được các animation nhanh hơn.\n" +
        "Không điều khiển tần số Blink;\n" +
        "Blink được tái hiện riêng trên Client."
    )]
    [SerializeField]
    private float spriteSnapshotRate = 30f;

    [Header("3. Debug")]

    [Tooltip(
        "Ghi Console khi Zimbo Network Spawn,\n" +
        "Death hoặc bắt đầu biến mất.\n" +
        "Dùng để kiểm tra Server Authority.\n" +
        "Nên tắt khi có nhiều Zimbo."
    )]
    [SerializeField]
    private bool logNetworkState = false;

    private readonly NetworkVariable<int>
        syncedSpriteIndex = new NetworkVariable<int>(
            -1,
            NetworkVariableReadPermission.Everyone,
            NetworkVariableWritePermission.Server
        );

    // INT-DF-12: trạng thái icon ?/! (0 ẩn, 1 nghi ngờ, 2 phát hiện).
    private readonly NetworkVariable<byte>
        syncedAwareness = new NetworkVariable<byte>(
            0,
            NetworkVariableReadPermission.Everyone,
            NetworkVariableWritePermission.Server
        );

    public byte SyncedAwareness => syncedAwareness.Value;

    private readonly NetworkVariable<bool>
        syncedDead = new NetworkVariable<bool>(
            false,
            NetworkVariableReadPermission.Everyone,
            NetworkVariableWritePermission.Server
        );

    private readonly NetworkVariable<DisappearState>
        syncedDisappear =
        new NetworkVariable<DisappearState>(
            new DisappearState(),
            NetworkVariableReadPermission.Everyone,
            NetworkVariableWritePermission.Server
        );

    // Bảng Sprite có thứ tự cố định trên Server/Client.
    // Không truyền InstanceID của Unity qua mạng.
    private readonly List<Sprite> spriteTable =
        new List<Sprite>();

    private readonly Dictionary<Sprite, int> spriteLookup =
        new Dictionary<Sprite, int>();

    private SpriteRenderer spriteRenderer;
    private Transform visualTransform;

    private Vector3 originalVisualScale;
    private bool originalRendererEnabled;
    private float nextSpriteSampleTime;
    private bool warnedUnknownSprite;
    private float hitReactionStarted = -10f;
    private const float HitReactionDuration = 0.16f;

    private void Awake()
    {
        ResolveReferences();

        if (visualTransform)
            originalVisualScale = visualTransform.localScale;

        if (spriteRenderer)
            originalRendererEnabled = spriteRenderer.enabled;
    }

    private void ResolveReferences()
    {
        if (!movement)
            movement = GetComponent<ZimboEnemyMovement>();

        if (!visual)
            visual = GetComponent<ZimboEnemyVisual>();

        if (!health)
            health = GetComponent<ZimboEnemyHealth>();

        if (!meleeCombat)
            meleeCombat = GetComponent<ZimboEnemyAttack>();

        if (!axeCombat)
            axeCombat = GetComponent<ZimboAxeCombat>();

        if (!agent)
            agent = GetComponent<NavMeshAgent>();

        if (!controller)
            controller = GetComponent<CharacterController>();

        if (!awarenessIndicator)
        {
            awarenessIndicator =
                GetComponentInChildren<ZimboAwarenessIndicator>(
                    true
                );
        }

        if (visual)
        {
            spriteRenderer = visual.MainSpriteRenderer;
            visualTransform = visual.VisualRoot;
        }

        if (!spriteRenderer)
        {
            spriteRenderer =
                GetComponentInChildren<SpriteRenderer>(true);
        }

        if (!visualTransform && spriteRenderer)
            visualTransform = spriteRenderer.transform;
    }

    public override void OnNetworkSpawn()
    {
        if (IsServer && !ServerActive.Contains(this))
            ServerActive.Add(this);

        if (!AllSpawned.Contains(this))
            AllSpawned.Add(this);

        ResolveReferences();

        if (IsServer && health)
        {
            health.HealthChanged -= OnServerHealthChanged;
            health.HealthChanged += OnServerHealthChanged;
        }
        BuildSpriteTable();

        nextSpriteSampleTime = 0f;
        warnedUnknownSprite = false;

        if (IsServer)
        {
            // Mỗi phiên Spawn bắt đầu từ trạng thái mới.
            syncedDead.Value =
                health != null && health.IsDead;

            syncedDisappear.Value =
                new DisappearState();

            if (health)
            {
                health.Died += OnServerDied;

                health.DisappearanceStarted +=
                    OnServerDisappearanceStarted;
            }

            SampleServerSprite();
        }
        else
        {
            DisableClientGameplay();

            // Khôi phục phần Visual nếu đối tượng
            // được tái sử dụng bởi pool trong tương lai.
            if (visual)
                visual.enabled = !syncedDead.Value;

            if (spriteRenderer)
            {
                spriteRenderer.enabled =
                    originalRendererEnabled;
            }

            if (visualTransform)
            {
                visualTransform.localScale =
                    originalVisualScale;
            }

            UpdateClientVisual();
        }

        if (logNetworkState)
        {
            Debug.Log(
                "[Zimbo Online Enemy] Spawn " + name +
                " | NetworkId=" + NetworkObjectId +
                " | Server=" + IsServer +
                " | Client=" + IsClient +
                " | SpriteCount=" + spriteTable.Count,
                this
            );
        }
    }

    /// <summary>
    /// Không để Client chạy các hệ gameplay.
    /// Combat được tắt trước Movement để tránh
    /// logic kết thúc đòn bật lại AI.
    /// </summary>
    private void DisableClientGameplay()
    {
        if (meleeCombat)
            meleeCombat.enabled = false;

        if (axeCombat)
            axeCombat.enabled = false;

        if (movement)
            movement.enabled = false;

        if (health)
            health.enabled = false;

        if (agent)
            agent.enabled = false;

        if (controller)
            controller.enabled = false;

        // INT-DF-12: giữ icon ?/! bật trên Client, nó đọc syncedAwareness.
    }

    private void OnServerDied()
    {
        if (!IsServer || !IsSpawned)
            return;

        syncedDead.Value = true;

        try
        {
            ServerEnemyDied?.Invoke(this);
        }
        catch (Exception exception)
        {
            Debug.LogException(exception, this);
        }

        if (logNetworkState)
        {
            Debug.Log(
                "[Zimbo Online Enemy] Death: " + name,
                this
            );
        }
    }

    /// <summary>
    /// Server chỉ gửi một lần thời điểm bắt đầu
    /// hiệu ứng biến mất và các thông số thật
    /// của ZimboEnemyHealth.
    ///
    /// Client tự tính nhấp nháy/thu nhỏ.
    /// Không gửi Scale qua mạng mỗi Frame.
    /// </summary>
    private void OnServerDisappearanceStarted()
    {
        if (!IsServer ||
            !IsSpawned ||
            !health ||
            NetworkManager == null)
        {
            return;
        }

        syncedDisappear.Value =
            new DisappearState
            {
                active = true,
                mode = (byte)health.CurrentDisappearMode,
                startServerTime =
                    NetworkManager.ServerTime.Time,
                duration =
                    Mathf.Max(0f, health.DisappearDuration),
                finalScale =
                    Mathf.Clamp01(health.DisappearFinalScale),
                blinkFrequency =
                    Mathf.Max(
                        1f,
                        health.DisappearBlinkFrequency
                    )
            };

        if (logNetworkState)
        {
            Debug.Log(
                "[Zimbo Online Enemy] Bắt đầu biến mất: " +
                name,
                this
            );
        }
    }

    private void LateUpdate()
    {
        if (!IsSpawned)
            return;

        if (IsServer)
        {
            if (awarenessIndicator)
            {
                byte awareness = awarenessIndicator.ServerAwarenessState;

                if (syncedAwareness.Value != awareness)
                    syncedAwareness.Value = awareness;
            }

            if (Time.unscaledTime >= nextSpriteSampleTime)
            {
                nextSpriteSampleTime =
                    Time.unscaledTime +
                    1f / Mathf.Max(1f, spriteSnapshotRate);

                SampleServerSprite();
            }
        }
        else
        {
            UpdateClientVisual();
        }

        UpdateHitReaction();
    }

    /// <summary>Server: phát phản ứng trúng đòn cho mọi client.</summary>
    public void PlayHitReaction()
    {
        if (!IsServer || !IsSpawned || IsDeadSynced)
            return;

        hitReactionStarted = Time.unscaledTime;
        ZimboSpriteWhiteFlash.Play(visualTransform ? visualTransform : transform);
        HitReactionClientRpc();
    }

    // Server: mọi nguồn sát thương (súng, cận chiến, bẫy, súng tự động) đều nháy trắng.
    private float lastServerHealth = -1f;

    private void OnServerHealthChanged(float current, float maximum)
    {
        if (lastServerHealth >= 0f && current < lastServerHealth - 0.001f)
        {
            float damage = lastServerHealth - current;
            ZimboDamageNumbers.Show(transform.position, damage, false);
            DamageNumberClientRpc(damage);

            if (current > 0f)
                PlayHitReaction();
        }

        lastServerHealth = current;
    }

    [Rpc(SendTo.NotServer)]
    private void DamageNumberClientRpc(float damage)
    {
        ZimboDamageNumbers.Show(transform.position, damage, false);
    }

    [Rpc(SendTo.NotServer)]
    private void HitReactionClientRpc()
    {
        hitReactionStarted = Time.unscaledTime;
        ZimboSpriteWhiteFlash.Play(visualTransform ? visualTransform : transform);
    }

    private void UpdateHitReaction()
    {
        if (!visualTransform || IsDeadSynced || hitReactionStarted < 0f)
            return;

        float progress = (Time.unscaledTime - hitReactionStarted) / HitReactionDuration;
        if (progress >= 1f)
        {
            visualTransform.localScale = originalVisualScale;
            hitReactionStarted = -10f;
            return;
        }

        // Squash and stretch the sprite root for a short readable impact reaction.
        float pulse = Mathf.Sin(progress * Mathf.PI);
        visualTransform.localScale = Vector3.Scale(
            originalVisualScale,
            new Vector3(1f + 0.2f * pulse, 1f - 0.16f * pulse, 1f));
    }

    private void SampleServerSprite()
    {
        if (!IsServer || !spriteRenderer)
            return;

        Sprite sprite = spriteRenderer.sprite;

        if (!sprite)
            return;

        if (!spriteLookup.TryGetValue(
            sprite,
            out int index))
        {
            if (!warnedUnknownSprite)
            {
                warnedUnknownSprite = true;

                Debug.LogWarning(
                    "[Zimbo Online Enemy] " +
                    "Sprite chưa có trong Visual Data: " +
                    sprite.name,
                    this
                );
            }

            return;
        }

        if (syncedSpriteIndex.Value != index)
            syncedSpriteIndex.Value = index;
    }

    private void UpdateClientVisual()
    {
        if (!IsClient)
            return;

        // Ngăn ZimboEnemyVisual tự quay lại Idle
        // khi Server đã báo Zimbo chết.
        if (syncedDead.Value && visual && visual.enabled)
            visual.enabled = false;

        ApplyClientSprite();
        ApplyClientDisappear();
    }

    private void ApplyClientSprite()
    {
        if (!spriteRenderer)
            return;

        int index = syncedSpriteIndex.Value;

        if (index < 0 || index >= spriteTable.Count)
            return;

        Sprite sprite = spriteTable[index];

        if (sprite && spriteRenderer.sprite != sprite)
            spriteRenderer.sprite = sprite;
    }

    private void ApplyClientDisappear()
    {
        if (!spriteRenderer)
            return;

        DisappearState state = syncedDisappear.Value;

        if (!state.active)
        {
            spriteRenderer.enabled =
                originalRendererEnabled;

            return;
        }

        if (NetworkManager == null)
            return;

        double serverNow = NetworkManager.ServerTime.Time;

        float elapsed = Mathf.Max(
            0f,
            (float)(serverNow - state.startServerTime)
        );

        float t = state.duration > 0f
            ? Mathf.Clamp01(elapsed / state.duration)
            : 1f;

        ZimboEnemyHealth.DisappearMode mode =
            (ZimboEnemyHealth.DisappearMode)state.mode;

        bool scale =
            mode == ZimboEnemyHealth.DisappearMode.Scale ||
            mode == ZimboEnemyHealth.DisappearMode.ScaleAndBlink;

        bool blink =
            mode == ZimboEnemyHealth.DisappearMode.Blink ||
            mode == ZimboEnemyHealth.DisappearMode.ScaleAndBlink;

        if (scale && visualTransform)
        {
            float multiplier = Mathf.Lerp(
                1f,
                state.finalScale,
                t
            );

            visualTransform.localScale =
                originalVisualScale * multiplier;
        }

        if (blink)
        {
            bool visible =
                Mathf.FloorToInt(
                    elapsed *
                    Mathf.Max(1f, state.blinkFrequency) *
                    2f
                ) % 2 == 0;

            spriteRenderer.enabled =
                originalRendererEnabled && visible;
        }
        else
        {
            spriteRenderer.enabled =
                originalRendererEnabled;
        }
    }

    private void BuildSpriteTable()
    {
        spriteTable.Clear();
        spriteLookup.Clear();

        if (!visual || !visual.VisualData)
        {
            Debug.LogError(
                "[Zimbo Online Enemy] " +
                "Thiếu ZimboEnemyVisualData: " + name,
                this
            );
            return;
        }

        ZimboEnemyVisualData data = visual.VisualData;

        AddDirectionGroup(data.down);
        AddDirectionGroup(data.up);
        AddDirectionGroup(data.left);
        AddDirectionGroup(data.right);

        AddDirectionGroup(data.noAxeDown);
        AddDirectionGroup(data.noAxeUp);
        AddDirectionGroup(data.noAxeLeft);
        AddDirectionGroup(data.noAxeRight);
    }

    private void AddDirectionGroup(
        ZimboEnemyDirectionSprites group)
    {
        if (group == null)
            return;

        AddFrames(group.idle);
        AddFrames(group.walk);
        AddFrames(group.firstAttack);
        AddFrames(group.secondAttack);
        AddFrames(group.firstDeath);
        AddFrames(group.secondDeath);
        AddFrames(group.takingAxe);
    }

    private void AddFrames(Sprite[] frames)
    {
        if (frames == null)
            return;

        foreach (Sprite sprite in frames)
        {
            if (!sprite || spriteLookup.ContainsKey(sprite))
                continue;

            int index = spriteTable.Count;

            spriteTable.Add(sprite);
            spriteLookup.Add(sprite, index);
        }
    }

    public override void OnNetworkDespawn()
    {
        ServerActive.Remove(this);
        AllSpawned.Remove(this);

        if (IsServer && health)
        {
            health.HealthChanged -= OnServerHealthChanged;
            health.Died -= OnServerDied;

            health.DisappearanceStarted -=
                OnServerDisappearanceStarted;
        }

        // Nếu đây là NetworkObject đặt trực tiếp
        // trong Scene, không để hình ảnh cũ hiện
        // sau khi NetworkObject đã Despawn.
        if (!IsServer && spriteRenderer)
            spriteRenderer.enabled = false;

        nextSpriteSampleTime = 0f;
        warnedUnknownSprite = false;
    }

    private void Reset()
    {
        ResolveReferences();
    }

    private void OnValidate()
    {
        spriteSnapshotRate =
            Mathf.Max(1f, spriteSnapshotRate);
    }
}
