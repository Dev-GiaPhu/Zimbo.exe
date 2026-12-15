using System;
using System.Collections.Generic;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Combat Online do Server quản lý.
///
/// Client chỉ gửi input bắn và nạp đạn.
/// Server xác thực trang bị, đạn, tốc độ bắn,
/// reload, projectile và damage.
///
/// Không gửi input chiến đấu khi người dùng
/// đang tương tác Inventory hoặc Hotbar.
///
/// Không cho tiếp tục giữ cò khi con trỏ
/// rời khỏi UI mà chuột trái chưa được nhả.
/// </summary>
[DisallowMultipleComponent]
[RequireComponent(typeof(NetworkObject))]
[RequireComponent(typeof(ZimboPlayerMovement))]
[RequireComponent(typeof(PlayerEquipmentVisual))]
[RequireComponent(typeof(ZimboOnlineEquipmentBridge))]
[DefaultExecutionOrder(1100)]
public sealed class ZimboOnlineWeaponCombat : NetworkBehaviour
{
    private enum ReloadStage : byte
    {
        Ready = 0,
        Magazine = 1,
        ShotgunFirst = 2,
        ShotgunInsert = 3,
        ShotgunThird = 4,
        RackAfterReload = 5,
        RackAfterShot = 6,
        RackPending = 7
    }

    [Header("1. Tham chiếu")]

    [Tooltip(
        "WeaponVisualDirection trên Visual/Weapon.\n" +
        "Dùng để phát animation và xác định MuzzlePoint."
    )]
    [SerializeField]
    private WeaponVisualDirection weaponVisual;

    [Tooltip(
        "Script di chuyển và ngắm của Player.\n" +
        "Hướng ngắm được Server xác nhận."
    )]
    [SerializeField]
    private ZimboPlayerMovement playerMovement;

    [Tooltip(
        "Trang bị đang được Server đồng bộ."
    )]
    [SerializeField]
    private PlayerEquipmentVisual equipment;

    [Header("2. Prefab Projectile thật (chỉ Server tạo)")]

    [Tooltip("Prefab đạn AK chứa ZimboProjectile.")]
    [SerializeField]
    private ZimboProjectile akProjectilePrefab;

    [Tooltip("Prefab đạn Pistol hiện có.")]
    [SerializeField]
    private ZimboProjectile pistolProjectilePrefab;

    [Tooltip("Prefab đạn Shotgun hiện có.")]
    [SerializeField]
    private ZimboProjectile shotgunProjectilePrefab;

    [Header("3. Muzzle Flash (Client hiển thị)")]

    [Tooltip("Muzzle Flash khi ngắm xuống.")]
    [SerializeField]
    private ZimboMuzzleFlash flashDownPrefab;

    [Tooltip("Muzzle Flash khi ngắm lên.")]
    [SerializeField]
    private ZimboMuzzleFlash flashUpPrefab;

    [Tooltip("Muzzle Flash khi ngắm trái.")]
    [SerializeField]
    private ZimboMuzzleFlash flashLeftPrefab;

    [Tooltip("Muzzle Flash khi ngắm phải.")]
    [SerializeField]
    private ZimboMuzzleFlash flashRightPrefab;

    [Header("4. Quy tắc chiến đấu — Server")]

    [Tooltip(
        "Bật đạn AK.\n" +
        "Tắt để kiểm tra Animation không tạo đạn."
    )]
    [SerializeField]
    private bool enableAKProjectiles = true;

    [Tooltip("Bật đạn Pistol.")]
    [SerializeField]
    private bool enablePistolProjectiles = true;

    [Tooltip("Bật đạn Shotgun.")]
    [SerializeField]
    private bool enableShotgunProjectiles = true;

    [Tooltip(
        "Cho Bat gây sát thương trực tiếp " +
        "theo cung phía trước trên Server."
    )]
    [SerializeField]
    private bool enableMeleeHits = true;

    [Tooltip("Góc cung trúng đòn cận chiến, đơn vị độ.")]
    [SerializeField]
    private float meleeHitArc = 110f;

    [Tooltip("Tốc độ bay của đạn, đơn vị World/giây.")]
    [SerializeField]
    private float projectileSpeed = 24f;

    [Tooltip(
        "Bán kính kiểm tra va chạm " +
        "của viên đạn thật trên Server."
    )]
    [SerializeField]
    private float projectileCollisionRadius = 0.045f;

    [Tooltip(
        "Layer mà đạn hoặc Bat có thể va chạm " +
        "và gây tác động trên Server."
    )]
    [SerializeField]
    private LayerMask projectileHitLayers = ~0;

    [Tooltip(
        "Cho phép nhấn R để nạp đạn theo WeaponData.\n" +
        "Shotgun nạp từng viên."
    )]
    [SerializeField]
    private bool enableReload = true;

    [Tooltip(
        "Nạp đạn trừ Item đạn trong túi đồ theo Ammo Type " +
        "của WeaponData (GDD: đạn lấy từ Loot).\n" +
        "Tắt: nạp đạn vô hạn (chỉ để kiểm thử)."
    )]
    [SerializeField]
    private bool consumeInventoryAmmo = true;

    [Header("5. Client Input")]

    [Tooltip(
        "Số lần mỗi giây Client gửi trạng thái " +
        "nút bắn và nạp."
    )]
    [SerializeField]
    private float clientInputRate = 20f;

    [Tooltip(
        "Số yêu cầu input tối đa Server " +
        "chấp nhận mỗi giây."
    )]
    [SerializeField]
    private float maxAcceptedInputsPerSecond = 40f;

    [Tooltip(
        "Nếu mất input lâu hơn thời gian này, " +
        "Server ngừng giữ cò tự động."
    )]
    [SerializeField]
    private float inputTimeoutSeconds = 0.3f;

    [Header("6. VFX / Debug")]

    [Tooltip(
        "Cho các Client phát Muzzle Flash " +
        "khi Server xác nhận phát bắn."
    )]
    [SerializeField]
    private bool enableMuzzleFlash = true;

    [Tooltip(
        "Cho Client hiển thị projectile ảo.\n" +
        "Projectile ảo không gây damage."
    )]
    [SerializeField]
    private bool showCosmeticProjectiles = true;

    [Tooltip(
        "Bật bảng đạn thử nghiệm " +
        "của Player đang điều khiển."
    )]
    [SerializeField]
    private bool showAmmoDebugHUD = true;

    [Tooltip(
        "Bật log Server khi chấp nhận phát bắn " +
        "hoặc thay đổi trạng thái nạp đạn."
    )]
    [SerializeField]
    private bool logServerCombat = false;

    [Header("7. Input Inventory")]

    [Tooltip(
        "Ghi Console khi Inventory hoặc Hotbar " +
        "khóa hoặc mở lại input chiến đấu.\n" +
        "Chỉ phục vụ kiểm thử, không ghi mỗi frame."
    )]
    [SerializeField]
    private bool logUIInputBlocking = false;

    private readonly NetworkVariable<int> syncedAmmo =
        new NetworkVariable<int>(
            0,
            NetworkVariableReadPermission.Everyone,
            NetworkVariableWritePermission.Server
        );

    private readonly NetworkVariable<int> syncedMagazine =
        new NetworkVariable<int>(
            0,
            NetworkVariableReadPermission.Everyone,
            NetworkVariableWritePermission.Server
        );

    private readonly NetworkVariable<byte> syncedStage =
        new NetworkVariable<byte>(
            (byte)ReloadStage.Ready,
            NetworkVariableReadPermission.Everyone,
            NetworkVariableWritePermission.Server
        );

    // Số viên đạn dự trữ trong túi cho súng đang cầm
    // (-1: súng không dùng đạn trong túi).
    private readonly NetworkVariable<int> syncedReserve =
        new NetworkVariable<int>(
            -1,
            NetworkVariableReadPermission.Everyone,
            NetworkVariableWritePermission.Server
        );

    // Hệ số từ thẻ nâng cấp (Server đặt, chỉ Server dùng).
    public float DamageMultiplier { get; set; } = 1f;
    public float FireRateMultiplier { get; set; } = 1f;
    public float ReloadSpeedMultiplier { get; set; } = 1f;
    public float SpreadMultiplier { get; set; } = 1f;
    public int ExtraProjectiles { get; set; }

    // Thẻ Wild Shots: cộng thêm độ tản (độ) để đổi lấy sát thương đạn.
    public float ExtraSpreadDegrees { get; set; }
    public float ProjectileDamageMultiplier { get; set; } = 1f;

    // Thẻ Heavy Swing: sát thương gậy (nhân thêm với DamageMultiplier).
    public float MeleeDamageMultiplier { get; set; } = 1f;
    public float MeleeDamageScale => CurrentDamageScale() * MeleeDamageMultiplier;

    // Thẻ Incendiary Rounds: đạn trúng Zimbo gây cháy.
    public float BurnDamagePerSecond { get; set; }
    public const float BurnDuration = 3f;

    // Góc giữa các tia khi có viên thêm (súng 1 viên), trước khi nhân độ chính xác.
    public const float ExtraProjectileFanStep = 10f;

    // Cân bằng Extra Rounds: mỗi viên thêm làm mọi viên yếu đi 15%
    // (2 viên = 2 x 85%, 3 viên = 3 x 70%), tối thiểu 55%.
    public const float ExtraProjectileDamagePenalty = 0.15f;

    // Thẻ Blood Pact: hồi máu theo tỉ lệ sát thương gây ra.
    public float LifestealFraction { get; set; }

    // Thẻ Static Charge: tỉ lệ đòn đánh phóng điện sang Zimbo gần đó.
    public float ChainChance { get; set; }
    public const float ChainRadius = 4f;
    public const int ChainTargets = 2;
    public const float ChainDamageFraction = 0.6f;

    // Thẻ Cryo Rounds: đạn làm chậm Zimbo (0.15 = chậm 15%).
    public float ChillAmount { get; set; }
    public const float ChillDuration = 2f;

    // Thẻ Executioner: sát thương thêm lên Zimbo dưới ExecuteThreshold máu.
    public float ExecuteBonus { get; set; }
    public const float ExecuteThreshold = 0.35f;

    // Thẻ Last Stand: sát thương thêm khi máu Player dưới LowHealthThreshold.
    public float LowHealthDamageBonus { get; set; }
    public const float LowHealthThreshold = 0.35f;

    private ZimboOnlinePlayerHealth ownHealth;
    private ZimboOnlinePlayerProgression ownProgression;
    private float lifestealBuffer;
    private static readonly Collider[] ChainBuffer = new Collider[48];

    /// <summary>Hệ số sát thương hiện tại (gồm Last Stand khi máu thấp). Server.</summary>
    public float CurrentDamageScale()
    {
        float scale = DamageMultiplier;

        if (LowHealthDamageBonus > 0f)
        {
            if (!ownHealth)
                ownHealth = GetComponent<ZimboOnlinePlayerHealth>();

            if (ownHealth &&
                !ownHealth.IsDead &&
                ownHealth.MaxHealth > 0f &&
                ownHealth.CurrentHealth <= ownHealth.MaxHealth * LowHealthThreshold)
            {
                scale *= 1f + LowHealthDamageBonus;
            }
        }

        return scale;
    }

    public int ReserveAmmo => syncedReserve.Value;

    public int CurrentAmmo => syncedAmmo.Value;

    public int MagazineSize => syncedMagazine.Value;
    private float nextDryFireSoundTime;

    public bool IsReloading =>
        syncedStage.Value != (byte)ReloadStage.Ready;

    private readonly Dictionary<WeaponData, int> ammoByWeapon =
        new Dictionary<WeaponData, int>();

    // ADV-DF-18: đạn đã lưu theo tên WeaponData, dùng khi vũ khí được chọn lần đầu.
    private readonly Dictionary<string, int> savedAmmoByName =
        new Dictionary<string, int>();

    /// <summary>Server: xuất đạn trong băng để lưu World.</summary>
    public void ExportAmmoServer(List<ZimboSavedMagazine> output)
    {
        if (output == null)
            return;

        Dictionary<string, int> merged = new Dictionary<string, int>(savedAmmoByName);

        foreach (KeyValuePair<WeaponData, int> pair in ammoByWeapon)
        {
            if (pair.Key)
                merged[pair.Key.name] = pair.Value;
        }

        foreach (KeyValuePair<string, int> pair in merged)
            output.Add(new ZimboSavedMagazine { weapon = pair.Key, ammo = pair.Value });
    }

    /// <summary>Server: nhận đạn đã lưu khi Player vào lại World.</summary>
    public void ImportAmmoServer(List<ZimboSavedMagazine> saved)
    {
        savedAmmoByName.Clear();

        if (saved == null)
            return;

        foreach (ZimboSavedMagazine entry in saved)
        {
            if (entry != null && !string.IsNullOrEmpty(entry.weapon))
                savedAmmoByName[entry.weapon] = Mathf.Max(0, entry.ammo);
        }

        // Vũ khí đã được chọn trước khi nạp Save: áp dụng ngay.
        List<WeaponData> known = new List<WeaponData>(ammoByWeapon.Keys);

        foreach (WeaponData weapon in known)
        {
            if (weapon && savedAmmoByName.TryGetValue(weapon.name, out int ammo))
                SetAmmo(weapon, ammo);
        }
    }

    private int InitialAmmo(WeaponData weapon)
    {
        int full = Mathf.Max(0, weapon.magazineSize);

        return savedAmmoByName.TryGetValue(weapon.name, out int saved)
            ? Mathf.Clamp(saved, 0, full)
            : full;
    }

    private ZimboOnlineEquipmentBridge equipmentBridge;

    private ZimboOnlineInventory inventory;

    private WeaponData activeWeapon;

    private ReloadStage stage = ReloadStage.Ready;

    private float stageEndTime;
    private float rackStartTime;
    private float nextAttackTime;

    // Trạng thái input phía Client.
    private bool clientPressedLatch;
    private bool clientReloadLatch;
    private float nextClientSendTime;

    private bool clientWasUIBlocked;

    // Nếu giữ chuột khi thao tác UI, bắt buộc phải
    // nhả chuột trước khi có thể bắn trở lại.
    private bool clientRequireFireRelease;

    // Trạng thái input phía Server.
    private bool serverTriggerHeld;
    private bool serverPressed;
    private bool serverReloadRequested;
    private bool serverUIBlocked;

    private float lastServerInputTime;
    private float nextAllowedInputTime;

    // Phát bắn được Server xác nhận trong Update
    // và thực hiện projectile/damage trong LateUpdate.
    private bool hasPendingAttack;
    private bool pendingMelee;
    private WeaponData pendingWeapon;
    private Vector3 pendingAim;
    private string pendingFacing;

    private void Awake()
    {
        if (!equipment)
        {
            equipment =
                GetComponent<PlayerEquipmentVisual>();
        }

        if (!playerMovement)
        {
            playerMovement =
                GetComponent<ZimboPlayerMovement>();
        }

        if (!weaponVisual)
        {
            weaponVisual =
                GetComponentInChildren<WeaponVisualDirection>(
                    true
                );
        }

        equipmentBridge =
            GetComponent<ZimboOnlineEquipmentBridge>();

        inventory =
            GetComponent<ZimboOnlineInventory>();
    }

    public override void OnNetworkSpawn()
    {
        clientPressedLatch = false;
        clientReloadLatch = false;

        clientWasUIBlocked = false;
        clientRequireFireRelease = false;

        serverTriggerHeld = false;
        serverPressed = false;
        serverReloadRequested = false;
        serverUIBlocked = false;

        hasPendingAttack = false;

        nextClientSendTime = 0f;
        nextAllowedInputTime = 0f;

        lastServerInputTime = Time.unscaledTime;

        if (IsServer)
        {
            ammoByWeapon.Clear();

            activeWeapon = null;

            stage = ReloadStage.Ready;

            nextAttackTime = 0f;

            UpdateServerSnapshot();
        }
    }

    private void Update()
    {
        if (!IsSpawned)
            return;

        if (IsClient && IsOwner)
            SendLocalCombatInput();

        if (!IsServer)
            return;

        WeaponData selected =
            GetServerEquippedWeapon();

        if (selected != activeWeapon)
            HandleWeaponChange(selected);

        UpdateReloadServer();

        // Xóa toàn bộ input đã quá hạn.
        // Không giữ lại phát bắn hoặc yêu cầu reload cũ.
        if (Time.unscaledTime -
            lastServerInputTime >
            inputTimeoutSeconds)
        {
            ClearServerCombatInput();
        }

        ZimboOnlinePlayerBuilder serverSleepBuilder = GetComponent<ZimboOnlinePlayerBuilder>();
        bool wantsFire =
            !serverUIBlocked &&
            !(serverSleepBuilder && serverSleepBuilder.IsSleeping) &&
            activeWeapon &&
            (activeWeapon.weaponType == WeaponType.Rifle
                ? serverTriggerHeld || serverPressed
                : serverPressed);

        bool wantsReload =
            !serverUIBlocked &&
            serverReloadRequested;

        serverPressed = false;
        serverReloadRequested = false;

        if (wantsReload)
            StartReloadServer();

        if (wantsFire)
            TryAttackServer();

        // Hết đạn trong băng mà còn đạn dự trữ: tự nạp (StartReloadServer tự kiểm tra đủ điều kiện).
        if (activeWeapon && !activeWeapon.IsMelee && activeWeapon.magazineSize > 0 &&
            stage == ReloadStage.Ready && GetAmmo(activeWeapon) <= 0)
        {
            StartReloadServer();
        }

        UpdateServerSnapshot();
    }

    // ==================================================
    // INPUT CLIENT
    // ==================================================

    /// <summary>
    /// Chỉ kiểm tra UI của Player trên máy hiện tại.
    /// Không sử dụng UI của Player từ xa.
    /// </summary>
    private bool IsLocalCombatBlocked()
    {
        if (equipmentBridge &&
            equipmentBridge.IsHotbarDragActive)
        {
            return true;
        }

        // Đang ngủ trên giường: không tấn công.
        ZimboOnlinePlayerBuilder sleepBuilder = GetComponent<ZimboOnlinePlayerBuilder>();
        if (sleepBuilder && sleepBuilder.IsSleeping)
            return true;

        // Menu/Pause/Settings đang mở: không bắn, không nạp đạn.
        if (ZimboInputBindings.GameplayInputBlocked ||
            ZimboOnlinePlayerBuilder.LocalBuildModeActive)
            return true;

        ZimboOnlineInventoryUI ui =
            ZimboOnlineInventoryUI.LocalInstance;

        return ui && ui.BlocksCombatInput();
    }

    private void SendLocalCombatInput()
    {
        Mouse mouse = Mouse.current;
        Keyboard keyboard = Keyboard.current;

        bool mouseHeld =
            mouse != null &&
            mouse.leftButton.isPressed;

        bool mousePressed =
            mouse != null &&
            mouse.leftButton.wasPressedThisFrame;

        bool blocked =
            IsLocalCombatBlocked();

        float now = Time.unscaledTime;

        bool blockingChanged =
            blocked != clientWasUIBlocked;

        if (blockingChanged &&
            logUIInputBlocking)
        {
            Debug.Log(
                "[Zimbo Combat Input] " +
                (blocked
                    ? "Khóa input vì Inventory/Hotbar."
                    : "Đã rời vùng khóa input."),
                this
            );
        }

        if (blocked)
        {
            // Không giữ lại click hoặc phím R đã
            // phát sinh trong lúc thao tác giao diện.
            clientPressedLatch = false;
            clientReloadLatch = false;

            if (mouseHeld || mousePressed)
                clientRequireFireRelease = true;

            if (!mouseHeld && !mousePressed)
                clientRequireFireRelease = false;

            // Gửi trạng thái thả cò ngay khi bắt đầu
            // bị khóa, không đợi chu kỳ input kế tiếp.
            if (blockingChanged ||
                now >= nextClientSendTime)
            {
                nextClientSendTime =
                    now +
                    1f / Mathf.Max(1f, clientInputRate);

                SubmitCombatInputRpc(
                    false,
                    false,
                    false,
                    true
                );
            }

            clientWasUIBlocked = true;

            return;
        }

        // Nếu click bắt đầu trong UI rồi kéo chuột
        // ra World, tuyệt đối không biến thao tác đó
        // thành một lần giữ cò tự động.
        if (clientRequireFireRelease)
        {
            if (!mouseHeld)
            {
                clientRequireFireRelease = false;
            }
            else
            {
                mouseHeld = false;
            }

            mousePressed = false;
        }

        // Bóp cò khi hết sạch đạn (không còn đạn dự trữ để tự nạp): tiếng "rắc" khô.
        if (mousePressed && MagazineSize > 0 && CurrentAmmo <= 0 && !IsReloading &&
            now >= nextDryFireSoundTime)
        {
            nextDryFireSoundTime = now + 0.12f;
            ZimboSfx.Play(ZimboSfx.Kind.DryFire, transform.position, 0.9f);
        }

        clientWasUIBlocked = false;

        clientPressedLatch |= mousePressed;

        if (keyboard != null)
        {
            // Phím nạp đạn đọc từ Settings (gán lại được).
            clientReloadLatch |=
                ZimboInputBindings.WasPressedThisFrame(
                    ZimboInputAction.Reload
                );
        }

        if (!blockingChanged &&
            now < nextClientSendTime)
        {
            return;
        }

        nextClientSendTime =
            now +
            1f / Mathf.Max(1f, clientInputRate);

        SubmitCombatInputRpc(
            mouseHeld,
            clientPressedLatch,
            clientReloadLatch,
            false
        );

        clientPressedLatch = false;
        clientReloadLatch = false;
    }

    // ==================================================
    // INPUT SERVER
    // ==================================================

    [Rpc(SendTo.Server)]
    private void SubmitCombatInputRpc(
        bool triggerHeld,
        bool pressed,
        bool reload,
        bool blockedByUI,
        RpcParams rpcParams = default)
    {
        if (!IsServer ||
            !IsSpawned ||
            rpcParams.Receive.SenderClientId !=
                OwnerClientId)
        {
            return;
        }

        float now = Time.unscaledTime;

        // Yêu cầu ngừng bắn không tạo damage.
        // Áp dụng ngay cả khi chưa hết cooldown
        // để không giữ cò khi người dùng mở Inventory.
        if (blockedByUI)
        {
            serverUIBlocked = true;

            ClearServerCombatInput();

            lastServerInputTime = now;

            return;
        }

        // Server vẫn xác thực phiên kéo.
        // Client không thể lấy vũ khí ra để bắn
        // trong lúc Server đang tạm cất nó.
        if (equipmentBridge &&
            equipmentBridge.IsHotbarDragActive)
        {
            ClearServerCombatInput();

            return;
        }

        if (now < nextAllowedInputTime)
            return;

        nextAllowedInputTime =
            now +
            1f / Mathf.Max(
                1f,
                maxAcceptedInputsPerSecond
            );

        lastServerInputTime = now;

        serverUIBlocked = false;

        serverTriggerHeld = triggerHeld;

        serverPressed |= pressed;

        serverReloadRequested |= reload;
    }

    /// <summary>
    /// Xóa toàn bộ input chiến đấu chưa xử lý.
    /// Không tạo thêm phát bắn hoặc reload.
    /// </summary>
    private void ClearServerCombatInput()
    {
        serverTriggerHeld = false;
        serverPressed = false;
        serverReloadRequested = false;
    }

    // ==================================================
    // KIỂM TRA TRANG BỊ
    // ==================================================

    private WeaponData GetServerEquippedWeapon()
    {
        if (!equipmentBridge ||
            !equipmentBridge.IsWeaponEquipped ||
            equipmentBridge.IsHotbarDragActive)
        {
            return null;
        }

        if (!inventory ||
            !inventory.IsPersistenceReady)
        {
            return null;
        }

        if (!equipment ||
            !equipment.IsEquipped ||
            !weaponVisual ||
            !weaponVisual.isActiveAndEnabled ||
            !weaponVisual.gameObject.activeInHierarchy ||
            !playerMovement ||
            !playerMovement.isActiveAndEnabled)
        {
            return null;
        }

        WeaponData selected =
            equipment.SelectedWeapon;

        if (!selected ||
            selected != weaponVisual.EquippedWeapon)
        {
            return null;
        }

        // Kiểm tra thêm vật phẩm thật để không thể
        // sử dụng vũ khí đã bị chuyển khỏi Hotbar.
        int index = inventory.SelectedHotbar;

        if (index < 0 ||
            index >= inventory.HotbarCount ||
            !inventory.Database)
        {
            return null;
        }

        ZimboItemStack stack =
            inventory.GetSlot(true, index);

        if (stack.IsEmpty || stack.Amount != 1)
            return null;

        if (!inventory.Database.TryGetItem(
            stack.ItemId.ToString(),
            out ZimboItemDefinition definition))
        {
            return null;
        }

        if (!definition ||
            !definition.IsWeapon ||
            definition.WeaponData != selected ||
            !definition.CanPlaceInHotbarSlot(index + 1))
        {
            return null;
        }

        return selected;
    }

    private void HandleWeaponChange(
        WeaponData selected)
    {
        CancelReloadServer();

        activeWeapon = selected;

        if (!selected)
        {
            ClearServerCombatInput();
        }

        if (selected &&
            !ammoByWeapon.ContainsKey(selected))
        {
            ammoByWeapon.Add(
                selected,
                InitialAmmo(selected)
            );
        }
    }

    // ==================================================
    // ĐẠN VÀ TRẠNG THÁI RELOAD
    // ==================================================

    private int GetAmmo(WeaponData weapon)
    {
        if (!weapon)
            return 0;

        return ammoByWeapon.TryGetValue(
            weapon,
            out int value)
                ? value
                : InitialAmmo(weapon);
    }

    private void SetAmmo(
        WeaponData weapon,
        int amount)
    {
        if (weapon)
        {
            ammoByWeapon[weapon] =
                Mathf.Clamp(
                    amount,
                    0,
                    Mathf.Max(
                        0,
                        weapon.magazineSize
                    )
                );
        }
    }

    private void UpdateServerSnapshot()
    {
        if (!IsServer || !IsSpawned)
            return;

        int ammo =
            activeWeapon && !activeWeapon.IsMelee
                ? GetAmmo(activeWeapon)
                : 0;

        int capacity =
            activeWeapon && !activeWeapon.IsMelee
                ? Mathf.Max(0, activeWeapon.magazineSize)
                : 0;

        if (syncedAmmo.Value != ammo)
            syncedAmmo.Value = ammo;

        if (syncedMagazine.Value != capacity)
            syncedMagazine.Value = capacity;

        int reserve =
            activeWeapon && !activeWeapon.IsMelee && UsesInventoryAmmo(activeWeapon)
                ? CountReserveAmmoServer(activeWeapon.ammoType)
                : -1;

        if (syncedReserve.Value != reserve)
            syncedReserve.Value = reserve;

        if (syncedStage.Value != (byte)stage)
            syncedStage.Value = (byte)stage;
    }

    // ==================================================
    // TẤN CÔNG SERVER
    // ==================================================

    private void TryAttackServer()
    {
        if (serverUIBlocked ||
            !equipmentBridge ||
            equipmentBridge.IsHotbarDragActive)
        {
            return;
        }

        WeaponData weapon = activeWeapon;

        if (!weapon ||
            weapon != GetServerEquippedWeapon() ||
            !playerMovement ||
            !weaponVisual ||
            !weaponVisual.isActiveAndEnabled ||
            weaponVisual.IsPoseEditing ||
            Time.time < nextAttackTime ||
            hasPendingAttack)
        {
            return;
        }

        bool shotgun =
            weapon.weaponType == WeaponType.Shotgun;

        if (stage == ReloadStage.Magazine ||
            stage == ReloadStage.RackAfterReload ||
            stage == ReloadStage.RackAfterShot ||
            stage == ReloadStage.RackPending)
        {
            return;
        }

        bool infiniteAmmo = ZimboAdmin.HasInfiniteAmmo(OwnerClientId);

        // Admin vô hạn đạn: băng đạn rỗng được nạp đầy ngay.
        if (infiniteAmmo &&
            !weapon.IsMelee &&
            weapon.magazineSize > 0 &&
            GetAmmo(weapon) <= 0)
        {
            SetAmmo(weapon, weapon.magazineSize);
        }

        if (!weapon.IsMelee &&
            weapon.magazineSize > 0 &&
            GetAmmo(weapon) <= 0)
        {
            return;
        }

        // Shotgun có thể ngừng nạp từng viên
        // để bắn nếu đã có đạn trong súng.
        if (shotgun &&
            (stage == ReloadStage.ShotgunFirst ||
             stage == ReloadStage.ShotgunInsert ||
             stage == ReloadStage.ShotgunThird))
        {
            CancelReloadServer();
        }

        Vector3 aim =
            playerMovement.AimDirectionWorldXZ;

        aim.y = 0f;

        if (!IsFinite(aim) ||
            aim.sqrMagnitude < 0.000001f)
        {
            return;
        }

        aim.Normalize();

        if (!weaponVisual.TryPlayAttackAnimation())
            return;

        nextAttackTime =
            Time.time +
            1f / Mathf.Max(0.1f, weapon.fireRate * FireRateMultiplier);

        if (!weapon.IsMelee)
        {
            if (weapon.magazineSize > 0 && !infiniteAmmo)
                SetAmmo(weapon, GetAmmo(weapon) - 1);

            // Recoil chỉ tính trên Server.
            playerMovement.ApplyShootingSlowdown();
        }

        pendingWeapon = weapon;
        pendingMelee = weapon.IsMelee;
        pendingAim = aim;
        pendingFacing = playerMovement.FacingDirection;

        hasPendingAttack = true;

        if (shotgun)
        {
            rackStartTime = Mathf.Max(
                Time.time,
                weaponVisual.CurrentAttackEndTime
            );

            stage = ReloadStage.RackPending;
        }

        if (logServerCombat)
        {
            Debug.Log(
                "[Zimbo Online Combat] Player " +
                OwnerClientId +
                " dùng " + weapon.weaponName +
                " | đạn=" + GetAmmo(weapon),
                this
            );
        }
    }

    private void LateUpdate()
    {
        if (!IsSpawned ||
            !IsServer ||
            !hasPendingAttack)
        {
            return;
        }

        hasPendingAttack = false;

        // Kiểm tra lại trang bị để không sử dụng
        // WeaponData đã bị thay đổi trong cùng frame.
        if (!pendingWeapon ||
            pendingWeapon != activeWeapon ||
            pendingWeapon != GetServerEquippedWeapon() ||
            !weaponVisual ||
            !weaponVisual.gameObject.activeInHierarchy)
        {
            return;
        }

        Vector3 aim = pendingAim;

        bool melee = pendingMelee;

        int face = GetFacingCode(pendingFacing);

        int seed = UnityEngine.Random.Range(
            1,
            int.MaxValue
        );

        Vector3 origin = transform.position;

        if (melee)
        {
            if (enableMeleeHits)
                ApplyServerMelee(pendingWeapon, aim);
        }
        else
        {
            Transform muzzle = weaponVisual.MuzzlePoint;

            if (!muzzle ||
                !muzzle.gameObject.activeInHierarchy)
            {
                return;
            }

            origin = muzzle.position;

            SpawnServerProjectiles(
                pendingWeapon,
                origin,
                aim,
                seed
            );
        }

        // Zimbo nghe tiếng súng / tiếng đánh (Server mô phỏng AI).
        ZimboPlayerNoiseEmitter noise = GetComponent<ZimboPlayerNoiseEmitter>();

        if (noise)
            noise.EmitWeaponNoise(pendingWeapon.weaponType, origin);

        int projectileCount = EffectiveProjectileCount(pendingWeapon);
        float halfSpread = EffectiveHalfSpread(pendingWeapon);
        float fanStep = EffectiveFanStep(pendingWeapon);

        if (IsClient)
        {
            ZimboSfx.PlayAttack(melee, projectileCount, pendingWeapon.fireRate, origin);

            // Host không nhận PlayAttackVisualRpc (SendTo.NotServer)
            // nên tự phát Muzzle Flash tại đây.
            if (!melee && enableMuzzleFlash)
                SpawnClientMuzzleFlash(aim, face);
        }

        // RPC này chỉ đồng bộ hình ảnh.
        // Damage đã được Server xử lý riêng.
        PlayAttackVisualRpc(
            melee,
            (byte)pendingWeapon.weaponType,
            origin,
            aim,
            seed,
            face,
            projectileCount,
            halfSpread,
            fanStep,
            Mathf.Max(
                0.1f,
                pendingWeapon.projectileRange
            )
        );
    }

    // ==================================================
    // SÁT THƯƠNG CẬN CHIẾN
    // ==================================================

    private readonly List<ZimboOnlinePlayerHealth> pvpTargets =
        new List<ZimboOnlinePlayerHealth>();

    private void ApplyServerMelee(
        WeaponData weapon,
        Vector3 aim)
    {
        float range =
            Mathf.Max(0f, weapon.meleeRange);

        if (range <= 0f ||
            weapon.meleeDamage <= 0f)
        {
            return;
        }

        Vector3 origin = transform.position;

        Collider[] hits = Physics.OverlapSphere(
            origin + Vector3.up * 0.5f,
            range,
            projectileHitLayers,
            QueryTriggerInteraction.Collide
        );

        HashSet<ZimboEnemyHealth> damaged =
            new HashSet<ZimboEnemyHealth>();

        float minimumDot = Mathf.Cos(
            Mathf.Clamp(
                meleeHitArc,
                1f,
                180f
            ) * 0.5f * Mathf.Deg2Rad
        );

        foreach (Collider hit in hits)
        {
            if (!hit)
                continue;

            ZimboEnemyHealth enemy =
                hit.GetComponentInParent<ZimboEnemyHealth>();

            if (!enemy ||
                enemy.IsDead ||
                !damaged.Add(enemy))
            {
                continue;
            }

            Vector3 towards =
                enemy.transform.position - origin;

            towards.y = 0f;

            if (towards.sqrMagnitude < 0.0001f ||
                towards.sqrMagnitude > range * range)
            {
                continue;
            }

            Vector3 direction = towards.normalized;

            if (Vector3.Dot(aim, direction) < minimumDot)
                continue;

            float meleeHit = weapon.meleeDamage * MeleeDamageScale;

            enemy.TakeDamage(
                meleeHit,
                direction,
                weapon.knockbackForce,
                weapon.ResolveDeathVariant()
            );

            OnEnemyHitServer(enemy, meleeHit, false);
        }

        // PvP (Friendly Fire bật): Player khác trong tầm và góc đánh.
        // Bat có sóng đòn thì sóng đã tính PvP (ZimboBatWaveAttack),
        // bỏ qua ở đây để mỗi cú đánh chỉ trúng một lần.
        ZimboBatWaveAttack batWave = GetComponentInChildren<ZimboBatWaveAttack>();

        if (batWave && batWave.isActiveAndEnabled &&
            weapon.weaponType == WeaponType.Melee)
            pvpTargets.Clear();
        else
            ZimboOnlinePlayerHealth.CopyPvpTargets(pvpTargets, OwnerClientId);

        foreach (ZimboOnlinePlayerHealth target in pvpTargets)
        {
            Vector3 toTarget = target.transform.position - origin;
            toTarget.y = 0f;

            float reach = range + ZimboOnlinePlayerHealth.PvpBodyRadius;

            if (toTarget.sqrMagnitude > reach * reach ||
                (toTarget.sqrMagnitude > 0.0001f &&
                 Vector3.Dot(aim, toTarget.normalized) < minimumDot))
            {
                continue;
            }

            target.TakePvpDamageServer(
                weapon.meleeDamage * MeleeDamageScale,
                target.transform.position + Vector3.up * 0.5f,
                OwnerClientId
            );
        }

        // Vật phá được (thùng, cây, đá, đèn đường): dùng cùng tầm và góc
        // với sóng đòn lan đang hiển thị, để chỗ nào có hiệu ứng là có sát thương.
        // Quét mọi Layer mặc định vì vật chứa không nhất thiết nằm trong
        // Projectile Hit Layers.
        float containerRange = range;
        float containerDot = minimumDot;
        ZimboBatWaveAttack wave = GetComponentInChildren<ZimboBatWaveAttack>(true);

        if (wave && weapon.weaponType == WeaponType.Melee)
        {
            containerRange = Mathf.Max(range, wave.WaveReach);
            containerDot = Mathf.Min(minimumDot, Mathf.Cos(Mathf.Clamp(wave.WaveArc, 1f, 360f) * 0.5f * Mathf.Deg2Rad));
        }

        Collider[] containerHits = Physics.OverlapSphere(
            origin + Vector3.up * 0.5f,
            containerRange,
            Physics.DefaultRaycastLayers,
            QueryTriggerInteraction.Collide
        );

        ApplyServerMeleeToLootContainers(
            containerHits,
            weapon,
            origin,
            aim,
            containerRange,
            containerDot
        );
    }

    /// <summary>
    /// Đòn cận chiến trúng vật chứa phá được (thùng, hộp).
    /// Dùng cùng phạm vi và góc đánh với Zimbo.
    /// Collider vật chứa phải thuộc Projectile Hit Layers.
    /// </summary>
    private void ApplyServerMeleeToLootContainers(
        Collider[] hits,
        WeaponData weapon,
        Vector3 origin,
        Vector3 aim,
        float range,
        float minimumDot)
    {
        HashSet<ZimboLootContainer> damaged =
            new HashSet<ZimboLootContainer>();
        HashSet<ZimboVendingMachine> damagedMachines =
            new HashSet<ZimboVendingMachine>();

        foreach (Collider hit in hits)
        {
            if (!hit)
                continue;

            // Máy bán hàng cũng phá được.
            ZimboVendingMachine machine = hit.GetComponentInParent<ZimboVendingMachine>();

            if (machine)
            {
                if (ZimboOnlineVendingStore.Instance)
                {
                    Vector3 towardsMachine = hit.ClosestPoint(origin + Vector3.up * 0.5f) - origin;
                    towardsMachine.y = 0f;

                    if (towardsMachine.sqrMagnitude <= range * range &&
                        (towardsMachine.sqrMagnitude < 0.0001f || Vector3.Dot(aim, towardsMachine.normalized) >= minimumDot) &&
                        damagedMachines.Add(machine))
                    {
                        ZimboOnlineVendingStore.Instance.DamageMachineServer(machine, weapon.meleeDamage * MeleeDamageScale);
                    }
                }

                continue;
            }

            ZimboLootContainer container =
                hit.GetComponentInParent<ZimboLootContainer>();

            if (!container ||
                !container.CanBeBroken ||
                !damaged.Add(container))
            {
                continue;
            }

            // Dùng điểm gần nhất của Collider để vật chứa lớn
            // vẫn trúng khi gốc nằm xa tâm đòn đánh.
            Vector3 closest =
                hit.ClosestPoint(origin + Vector3.up * 0.5f);

            Vector3 towards = closest - origin;
            towards.y = 0f;

            if (towards.sqrMagnitude > range * range)
                continue;

            if (towards.sqrMagnitude >= 0.0001f &&
                Vector3.Dot(aim, towards.normalized) < minimumDot)
            {
                continue;
            }

            container.ApplyDamageServer(
                weapon.meleeDamage * MeleeDamageScale,
                origin
            );
        }

        // Máy bán hàng có Collider gốc lớn, đôi khi lớp Hit Mask của Bat
        // không chứa nó. Quét danh sách máy server-side để Bat luôn trúng
        // khi máy nằm trong tầm và cung đánh.
        foreach (ZimboVendingMachine machine in ZimboVendingMachine.Active)
        {
            if (!machine || !damagedMachines.Add(machine) || !ZimboOnlineVendingStore.Instance)
                continue;

            Collider machineCollider = machine.GetComponent<Collider>();
            Vector3 closest = machineCollider
                ? machineCollider.ClosestPoint(origin + Vector3.up * 0.5f)
                : machine.transform.position;
            Vector3 towards = closest - origin;
            towards.y = 0f;

            if (towards.sqrMagnitude > range * range ||
                (towards.sqrMagnitude > 0.0001f && Vector3.Dot(aim, towards.normalized) < minimumDot))
                continue;

            ZimboOnlineVendingStore.Instance.DamageMachineServer(machine, weapon.meleeDamage * MeleeDamageScale);
        }
    }

    // ==================================================
    // PROJECTILE SERVER
    // ==================================================

    private void SpawnServerProjectiles(
        WeaponData weapon,
        Vector3 origin,
        Vector3 aim,
        int seed)
    {
        if (!ShouldSpawnProjectiles(weapon.weaponType))
            return;

        ZimboProjectile prefab =
            GetProjectilePrefab(weapon.weaponType);

        if (!prefab)
        {
            Debug.LogWarning(
                "[Zimbo Online Combat] Thiếu Projectile " +
                "Prefab cho " + weapon.weaponType,
                this
            );

            return;
        }

        int count = EffectiveProjectileCount(weapon);
        float halfSpread = EffectiveHalfSpread(weapon);
        float fanStep = EffectiveFanStep(weapon);

        System.Random random =
            new System.Random(seed);

        for (int i = 0; i < count; i++)
        {
            Vector3 direction =
                GetFanSpreadDirection(
                    aim,
                    halfSpread,
                    FanAngle(i, fanStep),
                    random
                );

            ZimboProjectile projectile =
                Instantiate(
                    prefab,
                    origin,
                    Quaternion.identity
                );

            projectile.ConfigureWeaponImpact(weapon);
            projectile.ScaleDamage(
                CurrentDamageScale() *
                ProjectileDamageMultiplier *
                ExtraProjectileDamageScale(weapon)
            );

            if (HasOnHitEffects)
                projectile.EnemyHitCallback = OnServerProjectileHitEnemy;

            projectile.Initialize(
                direction,
                projectileSpeed,
                Mathf.Max(
                    0.1f,
                    weapon.projectileRange
                ),
                projectileCollisionRadius,
                projectileHitLayers,
                transform,
                null,
                0,
                0,
                logServerCombat
            );
        }
    }

    private int EffectiveProjectileCount(WeaponData weapon)
    {
        if (!weapon)
            return 1;

        return Mathf.Clamp(
            weapon.projectilesPerShot + ExtraProjectiles,
            1,
            100
        );
    }

    private float EffectiveHalfSpread(WeaponData weapon)
    {
        if (!weapon)
            return 0f;

        float spread =
            Mathf.Clamp(weapon.spreadAngle, 0f, 90f) +
            Mathf.Max(0f, ExtraSpreadDegrees);

        return Mathf.Clamp(spread, 0f, 90f) *
               0.5f * Mathf.Clamp(SpreadMultiplier, 0.2f, 1f);
    }

    /// <summary>
    /// Góc giữa các tia của viên thêm (thẻ Extra Rounds).
    /// Chỉ súng bắn 1 viên mới xếp thành quạt; Shotgun vốn đã loe nên
    /// viên thêm chỉ rải ngẫu nhiên trong độ tản như các viên khác (trả về 0).
    /// Thẻ tăng độ chính xác thu hẹp góc này.
    /// </summary>
    private float EffectiveFanStep(WeaponData weapon)
    {
        if (!weapon ||
            weapon.projectilesPerShot > 1 ||
            ExtraProjectiles <= 0)
        {
            return 0f;
        }

        return ExtraProjectileFanStep *
               Mathf.Clamp(SpreadMultiplier, 0.2f, 1f);
    }

    /// <summary>
    /// Góc cố định của tia thứ index: 0, +step, -step, +2step, -2step...
    /// 1 viên: đúng hướng ngắm. 2 viên: 1 thẳng, 1 lệch một bên.
    /// 3 viên: thẳng + đối xứng hai bên.
    /// </summary>
    private static float FanAngle(int index, float step)
    {
        if (step <= 0f || index <= 0)
            return 0f;

        int ring = (index + 1) / 2;
        float sign = (index % 2 == 1) ? 1f : -1f;
        return sign * ring * step;
    }

    private static Vector3 GetSpreadDirection(
        Vector3 aim,
        float halfSpread,
        System.Random random)
    {
        return GetFanSpreadDirection(aim, halfSpread, 0f, random);
    }

    private static Vector3 GetFanSpreadDirection(
        Vector3 aim,
        float halfSpread,
        float fanAngle,
        System.Random random)
    {
        float angle = fanAngle + (halfSpread > 0f
            ? (float)(
                (random.NextDouble() * 2.0 - 1.0) *
                halfSpread
              )
            : 0f);

        Vector3 direction =
            Quaternion.AngleAxis(
                angle,
                Vector3.up
            ) * aim;

        direction.y = 0f;

        return direction.normalized;
    }

    // ==================================================
    // HIỆU ỨNG KHI TRÚNG (thẻ Incendiary, Cryo, Blood Pact, Static Charge,
    // Executioner, Adrenaline Rush)
    // ==================================================

    private bool HasOnHitEffects
    {
        get
        {
            if (!ownProgression)
                ownProgression = GetComponent<ZimboOnlinePlayerProgression>();

            return BurnDamagePerSecond > 0f ||
                   LifestealFraction > 0f ||
                   ChainChance > 0f ||
                   ChillAmount > 0f ||
                   ExecuteBonus > 0f ||
                   (ownProgression && ownProgression.AdrenalineSpeedBonus > 0f);
        }
    }

    private float ExtraProjectileDamageScale(WeaponData weapon)
    {
        if (!weapon || ExtraProjectiles <= 0)
            return 1f;

        return Mathf.Max(0.55f, 1f - ExtraProjectileDamagePenalty * ExtraProjectiles);
    }

    // Server: đạn của Player này vừa trúng Zimbo.
    private void OnServerProjectileHitEnemy(ZimboEnemyHealth enemy, float damage)
    {
        OnEnemyHitServer(enemy, damage, true);
    }

    /// <summary>
    /// Server: hiệu ứng khi đòn của Player này trúng Zimbo (đạn hoặc gậy).
    /// Sát thương phụ (Executioner, phóng điện) không kích hoạt lại hàm này.
    /// </summary>
    public void OnEnemyHitServer(ZimboEnemyHealth enemy, float damage, bool fromProjectile)
    {
        if (!this || !IsServer || !IsSpawned || !enemy || damage <= 0f)
            return;

        if (!ownProgression)
            ownProgression = GetComponent<ZimboOnlinePlayerProgression>();

        bool killed = enemy.IsDead;

        // Executioner: kết liễu Zimbo máu thấp.
        if (!killed &&
            ExecuteBonus > 0f &&
            enemy.MaxHealth > 0f &&
            enemy.CurrentHealth <= enemy.MaxHealth * ExecuteThreshold)
        {
            float bonus = damage * ExecuteBonus;
            enemy.TakeDamage(bonus);
            damage += bonus;
            killed = enemy.IsDead;
        }

        if (fromProjectile && !killed)
        {
            if (BurnDamagePerSecond > 0f)
            {
                ZimboBurnStatus.Apply(enemy.gameObject, BurnDamagePerSecond, BurnDuration, true);
                SendStatusVisual(enemy, StatusBurn, BurnDuration);
            }

            if (ChillAmount > 0f)
            {
                ZimboChillStatus.Apply(enemy.gameObject, ChillAmount, ChillDuration, true);
                SendStatusVisual(enemy, StatusChill, ChillDuration);
            }
        }

        if (ChainChance > 0f && UnityEngine.Random.value < ChainChance)
            ChainShockServer(enemy, damage * ChainDamageFraction);

        if (LifestealFraction > 0f)
        {
            if (!ownHealth)
                ownHealth = GetComponent<ZimboOnlinePlayerHealth>();

            lifestealBuffer += damage * LifestealFraction;

            if (lifestealBuffer >= 1f && ownHealth && !ownHealth.IsDead)
            {
                float amount = Mathf.Floor(lifestealBuffer);
                lifestealBuffer -= amount;

                if (ownHealth.CurrentHealth < ownHealth.MaxHealth)
                    ownHealth.HealOnServer(amount, ZimboHealingSource.Other);
            }
        }

        if (killed && ownProgression)
            ownProgression.TriggerAdrenalineServer();
    }

    private void ChainShockServer(ZimboEnemyHealth source, float damage)
    {
        if (damage <= 0f)
            return;

        Vector3 from = source.transform.position + Vector3.up * 0.7f;
        int count = Physics.OverlapSphereNonAlloc(
            source.transform.position + Vector3.up * 0.5f,
            ChainRadius,
            ChainBuffer,
            ~0,
            QueryTriggerInteraction.Collide
        );

        List<ZimboEnemyHealth> targets = new List<ZimboEnemyHealth>();

        for (int i = 0; i < count; i++)
        {
            Collider hit = ChainBuffer[i];
            ChainBuffer[i] = null;

            ZimboEnemyHealth other = hit ? hit.GetComponentInParent<ZimboEnemyHealth>() : null;

            if (other && other != source && !other.IsDead && !targets.Contains(other))
                targets.Add(other);
        }

        targets.Sort((a, b) =>
            (a.transform.position - source.transform.position).sqrMagnitude.CompareTo(
            (b.transform.position - source.transform.position).sqrMagnitude));

        for (int i = 0; i < targets.Count && i < ChainTargets; i++)
        {
            ZimboEnemyHealth target = targets[i];
            Vector3 to = target.transform.position + Vector3.up * 0.7f;
            target.TakeDamage(damage);

            if (IsClient)
                ZimboShockArc.Play(from, to);

            ChainVisualRpc(from, to);
        }
    }

    [Rpc(SendTo.NotServer)]
    private void ChainVisualRpc(Vector3 from, Vector3 to)
    {
        ZimboShockArc.Play(from, to);
    }

    private const byte StatusBurn = 0;
    private const byte StatusChill = 1;

    private void SendStatusVisual(ZimboEnemyHealth enemy, byte kind, float duration)
    {
        NetworkObject target = enemy.GetComponentInParent<NetworkObject>();

        if (target && target.IsSpawned)
            StatusVisualRpc(target, kind, duration);
    }

    // Client: chỉ hiển thị lửa / băng, không gây sát thương hay làm chậm.
    [Rpc(SendTo.NotServer)]
    private void StatusVisualRpc(
        NetworkObjectReference target,
        byte kind,
        float duration)
    {
        if (target.TryGet(out NetworkObject networkObject) &&
            networkObject)
        {
            ZimboEnemyHealth enemy =
                networkObject.GetComponentInChildren<ZimboEnemyHealth>();
            GameObject host = enemy ? enemy.gameObject : networkObject.gameObject;

            if (kind == StatusChill)
                ZimboChillStatus.Apply(host, 0f, duration, false);
            else
                ZimboBurnStatus.Apply(host, 0f, duration, false);
        }
    }

    // ==================================================
    // HÌNH ẢNH CHIẾN ĐẤU CLIENT
    // ==================================================

    [Rpc(SendTo.NotServer)]
    private void PlayAttackVisualRpc(
        bool melee,
        byte weaponType,
        Vector3 origin,
        Vector3 aim,
        int seed,
        int facing,
        int pelletCount,
        float halfSpread,
        float fanStep,
        float range)
    {
        if (!IsClient || !IsSpawned)
            return;

        // Chỉ phát Animation, không gây damage.
        if (weaponVisual &&
            weaponVisual.gameObject.activeInHierarchy)
        {
            weaponVisual.TryPlayAttackAnimation();
        }

        ZimboSfx.PlayAttack(melee, pelletCount, weaponType == (byte)WeaponType.Rifle ? 8f : 3f, origin);

        if (melee)
            return;

        if (enableMuzzleFlash)
            SpawnClientMuzzleFlash(aim, facing);

        if (!showCosmeticProjectiles ||
            !ShouldSpawnProjectiles(
                (WeaponType)weaponType))
        {
            return;
        }

        ZimboProjectile prefab =
            GetProjectilePrefab(
                (WeaponType)weaponType
            );

        if (!prefab)
            return;

        System.Random random =
            new System.Random(seed);

        int count =
            Mathf.Clamp(pelletCount, 1, 100);

        for (int i = 0; i < count; i++)
        {
            Vector3 direction =
                GetFanSpreadDirection(
                    aim,
                    halfSpread,
                    FanAngle(i, fanStep),
                    random
                );

            ZimboProjectile cosmetic =
                Instantiate(
                    prefab,
                    origin,
                    Quaternion.identity
                );

            // Projectile Client chỉ dùng hiển thị.
            foreach (ZimboProjectile script in
                cosmetic.GetComponentsInChildren
                    <ZimboProjectile>(true))
            {
                script.enabled = false;
            }

            foreach (Collider collider in
                cosmetic.GetComponentsInChildren
                    <Collider>(true))
            {
                collider.enabled = false;
            }

            foreach (Rigidbody body in
                cosmetic.GetComponentsInChildren
                    <Rigidbody>(true))
            {
                body.isKinematic = true;
                body.detectCollisions = false;
            }

            ZimboOnlineCosmeticProjectile visual =
                cosmetic.gameObject.AddComponent
                    <ZimboOnlineCosmeticProjectile>();

            visual.Initialize(
                direction,
                projectileSpeed,
                range
            );
        }
    }

    /// <summary>Prefab đạn AK của một Player bất kỳ (súng tự động dùng chung hình viên đạn).</summary>
    public static ZimboProjectile SharedBulletPrefab
    {
        get
        {
            ZimboOnlineWeaponCombat any = FindAnyObjectByType<ZimboOnlineWeaponCombat>();
            return any ? (any.akProjectilePrefab ? any.akProjectilePrefab : any.pistolProjectilePrefab) : null;
        }
    }

    /// <summary>Tạo viên đạn chỉ để hiển thị (không gây sát thương, không va chạm).</summary>
    public static void SpawnCosmeticBullet(ZimboProjectile prefab, Vector3 origin, Vector3 direction, float speed, float range)
    {
        if (!prefab || direction.sqrMagnitude < 0.0001f)
            return;

        ZimboProjectile cosmetic = Instantiate(prefab, origin, Quaternion.identity);

        foreach (ZimboProjectile script in cosmetic.GetComponentsInChildren<ZimboProjectile>(true))
            script.enabled = false;

        foreach (Collider collider in cosmetic.GetComponentsInChildren<Collider>(true))
            collider.enabled = false;

        foreach (Rigidbody body in cosmetic.GetComponentsInChildren<Rigidbody>(true))
        {
            body.isKinematic = true;
            body.detectCollisions = false;
        }

        cosmetic.gameObject.AddComponent<ZimboOnlineCosmeticProjectile>().Initialize(direction.normalized, speed, range);
    }

    private void SpawnClientMuzzleFlash(
        Vector3 aim,
        int facing)
    {
        if (!weaponVisual)
            return;

        Transform muzzle =
            weaponVisual.MuzzlePoint;

        if (!muzzle ||
            !muzzle.gameObject.activeInHierarchy)
        {
            return;
        }

        string direction =
            GetFacingText(facing);

        ZimboMuzzleFlash prefab =
            GetFlashPrefab(direction);

        if (!prefab)
            return;

        ZimboMuzzleFlash flash =
            Instantiate(
                prefab,
                muzzle,
                false
            );

        flash.Initialize(
            aim,
            direction,
            Camera.main,
            0,
            0
        );
    }

    // ==================================================
    // RELOAD SERVER
    // ==================================================

    private void StartReloadServer()
    {
        if (serverUIBlocked ||
            !equipmentBridge ||
            equipmentBridge.IsHotbarDragActive ||
            !enableReload ||
            !activeWeapon ||
            activeWeapon != GetServerEquippedWeapon() ||
            activeWeapon.IsMelee ||
            activeWeapon.magazineSize <= 0 ||
            GetAmmo(activeWeapon) >= activeWeapon.magazineSize ||
            (UsesInventoryAmmo(activeWeapon) &&
             CountReserveAmmoServer(activeWeapon.ammoType) <= 0) ||
            stage != ReloadStage.Ready ||
            !weaponVisual)
        {
            return;
        }

        if (activeWeapon.weaponType == WeaponType.Shotgun)
        {
            StartShotgunStage(
                ReloadStage.ShotgunFirst,
                WeaponAnimationType.ReloadFirstPart,
                weaponVisual.GetAnimationDuration(
                    WeaponAnimationType.ReloadFirstPart
                )
            );

            return;
        }

        stage = ReloadStage.Magazine;

        float duration = Mathf.Max(
            0.01f,
            activeWeapon.reloadTime / Mathf.Max(0.1f, ReloadSpeedMultiplier)
        );

        stageEndTime = Time.time + duration;

        if (IsClient)
            ZimboSfx.PlayMagazineReload(transform.position, duration, GetInstanceID());

        weaponVisual.BeginReloadAnimation(duration);

        PlayReloadVisualRpc(
            (byte)stage,
            duration
        );
    }

    private void UpdateReloadServer()
    {
        if (!activeWeapon || !weaponVisual)
            return;

        if (stage == ReloadStage.RackPending)
        {
            if (Time.time >= rackStartTime)
            {
                StartShotgunStage(
                    ReloadStage.RackAfterShot,
                    WeaponAnimationType.Racking,
                    weaponVisual.GetAnimationDuration(
                        WeaponAnimationType.Racking
                    )
                );
            }

            return;
        }

        if (stage == ReloadStage.Ready ||
            Time.time < stageEndTime)
        {
            return;
        }

        switch (stage)
        {
            case ReloadStage.Magazine:

                SetAmmo(
                    activeWeapon,
                    GetAmmo(activeWeapon) +
                    TakeReserveAmmoServer(
                        activeWeapon,
                        activeWeapon.magazineSize -
                        GetAmmo(activeWeapon)
                    )
                );

                FinishReloadServer();
                break;

            case ReloadStage.ShotgunFirst:

                StartShotgunInsert();
                break;

            case ReloadStage.ShotgunInsert:

                SetAmmo(
                    activeWeapon,
                    GetAmmo(activeWeapon) +
                    TakeReserveAmmoServer(activeWeapon, 1)
                );

                if (GetAmmo(activeWeapon) <
                    activeWeapon.magazineSize)
                {
                    StartShotgunInsert();
                }
                else
                {
                    StartShotgunStage(
                        ReloadStage.ShotgunThird,
                        WeaponAnimationType.ReloadThirdPart,
                        weaponVisual.GetAnimationDuration(
                            WeaponAnimationType.ReloadThirdPart
                        )
                    );
                }

                break;

            case ReloadStage.ShotgunThird:

                StartShotgunStage(
                    ReloadStage.RackAfterReload,
                    WeaponAnimationType.Racking,
                    weaponVisual.GetAnimationDuration(
                        WeaponAnimationType.Racking
                    )
                );

                break;

            case ReloadStage.RackAfterReload:
            case ReloadStage.RackAfterShot:

                FinishReloadServer();
                break;
        }
    }

    // ==================================================
    // ĐẠN TRONG TÚI ĐỒ
    // ==================================================

    private bool UsesInventoryAmmo(WeaponData weapon)
    {
        return consumeInventoryAmmo &&
               weapon &&
               weapon.ammoType != ZimboAmmoType.None &&
               inventory &&
               inventory.Database;
    }

    /// <summary>Tổng số viên đạn cùng loại trong túi + Hotbar.</summary>
    private int CountReserveAmmoServer(ZimboAmmoType type)
    {
        if (!inventory || !inventory.Database)
            return 0;

        int total = 0;

        for (int pass = 0; pass < 2; pass++)
        {
            bool hotbarList = pass == 1;
            int count = hotbarList ? inventory.HotbarCount : inventory.BagCount;

            for (int i = 0; i < count; i++)
            {
                ZimboItemStack stack = inventory.GetSlot(hotbarList, i);

                if (stack.IsEmpty ||
                    !inventory.Database.TryGetItem(
                        stack.ItemId.ToString(),
                        out ZimboItemDefinition definition) ||
                    !definition.IsAmmo ||
                    definition.AmmoType != type)
                {
                    continue;
                }

                total += stack.Amount;
            }
        }

        return total;
    }

    /// <summary>
    /// Trừ tối đa amount viên đạn đúng loại trong túi.
    /// Trả về số viên thực sự lấy được.
    /// Súng không dùng đạn túi: trả đủ amount (nạp vô hạn).
    /// </summary>
    private int TakeReserveAmmoServer(WeaponData weapon, int amount)
    {
        if (amount <= 0)
            return 0;

        if (!UsesInventoryAmmo(weapon))
            return amount;

        int taken = 0;

        for (int pass = 0; pass < 2 && taken < amount; pass++)
        {
            bool hotbarList = pass == 1;
            int count = hotbarList ? inventory.HotbarCount : inventory.BagCount;

            for (int i = 0; i < count && taken < amount; i++)
            {
                ZimboItemStack stack = inventory.GetSlot(hotbarList, i);

                if (stack.IsEmpty ||
                    !inventory.Database.TryGetItem(
                        stack.ItemId.ToString(),
                        out ZimboItemDefinition definition) ||
                    !definition.IsAmmo ||
                    definition.AmmoType != weapon.ammoType)
                {
                    continue;
                }

                int take = Mathf.Min(stack.Amount, amount - taken);

                if (inventory.TryRemoveItemServer(stack.ItemId.ToString(), take))
                    taken += take;
            }
        }

        return taken;
    }

    private void StartShotgunInsert()
    {
        if (!activeWeapon)
            return;

        if (GetAmmo(activeWeapon) >=
            activeWeapon.magazineSize ||
            (UsesInventoryAmmo(activeWeapon) &&
             CountReserveAmmoServer(activeWeapon.ammoType) <= 0))
        {
            StartShotgunStage(
                ReloadStage.ShotgunThird,
                WeaponAnimationType.ReloadThirdPart,
                weaponVisual.GetAnimationDuration(
                    WeaponAnimationType.ReloadThirdPart
                )
            );

            return;
        }

        StartShotgunStage(
            ReloadStage.ShotgunInsert,
            WeaponAnimationType.ReloadSecondPart,
            Mathf.Max(
                0.01f,
                activeWeapon.reloadTime / Mathf.Max(0.1f, ReloadSpeedMultiplier)
            )
        );
    }

    private void StartShotgunStage(
        ReloadStage newStage,
        WeaponAnimationType animation,
        float duration)
    {
        stage = newStage;

        duration = Mathf.Max(
            0.01f,
            duration
        );

        stageEndTime = Time.time + duration;

        // Đúng 1 tiếng cho mỗi viên nạp (chỉ ở bước nhét đạn) + 1 tiếng kéo bơm.
        // Bước mở/đóng khoang đạn không phát âm để tránh 3 tiếng cho 1 viên.
        if (IsClient && IsShotgunSoundStage(stage))
        {
            ZimboSfx.PlayShotgunStage(
                stage != ReloadStage.ShotgunInsert,
                transform.position,
                duration,
                GetInstanceID());
        }

        weaponVisual.BeginShotgunStage(
            animation,
            duration
        );

        PlayReloadVisualRpc(
            (byte)stage,
            duration
        );
    }

    private static bool IsShotgunSoundStage(ReloadStage value)
    {
        return value == ReloadStage.ShotgunInsert ||
               value == ReloadStage.RackAfterReload ||
               value == ReloadStage.RackAfterShot;
    }

    private void FinishReloadServer()
    {
        stage = ReloadStage.Ready;

        ZimboSfx.CancelDelayed(GetInstanceID());

        stageEndTime = 0f;
        rackStartTime = 0f;

        if (weaponVisual)
            weaponVisual.StopReloadAnimation();

        StopReloadVisualRpc();
    }

    private void CancelReloadServer()
    {
        if (stage == ReloadStage.Ready)
            return;

        FinishReloadServer();
    }

    // ==================================================
    // RELOAD CLIENT
    // ==================================================

    [Rpc(SendTo.NotServer)]
    private void PlayReloadVisualRpc(
        byte stageCode,
        float duration)
    {
        if (!IsClient ||
            !weaponVisual ||
            !weaponVisual.gameObject.activeInHierarchy)
        {
            return;
        }

        ReloadStage visualStage =
            (ReloadStage)stageCode;

        if (visualStage == ReloadStage.Magazine)
        {
            ZimboSfx.PlayMagazineReload(transform.position, duration, GetInstanceID());
            weaponVisual.BeginReloadAnimation(duration);
            return;
        }

        WeaponAnimationType type;

        switch (visualStage)
        {
            case ReloadStage.ShotgunFirst:

                type =
                    WeaponAnimationType.ReloadFirstPart;
                break;

            case ReloadStage.ShotgunInsert:

                type =
                    WeaponAnimationType.ReloadSecondPart;
                break;

            case ReloadStage.ShotgunThird:

                type =
                    WeaponAnimationType.ReloadThirdPart;
                break;

            case ReloadStage.RackAfterReload:
            case ReloadStage.RackAfterShot:

                type =
                    WeaponAnimationType.Racking;
                break;

            default:
                return;
        }

        if (IsShotgunSoundStage(visualStage))
        {
            ZimboSfx.PlayShotgunStage(
                visualStage != ReloadStage.ShotgunInsert,
                transform.position,
                duration,
                GetInstanceID());
        }

        weaponVisual.BeginShotgunStage(
            type,
            duration
        );
    }

    [Rpc(SendTo.NotServer)]
    private void StopReloadVisualRpc()
    {
        ZimboSfx.CancelDelayed(GetInstanceID());

        if (IsClient && weaponVisual)
            weaponVisual.StopReloadAnimation();
    }

    // ==================================================
    // THAM CHIẾU PROJECTILE VÀ VFX
    // ==================================================

    private ZimboProjectile GetProjectilePrefab(
        WeaponType type)
    {
        switch (type)
        {
            case WeaponType.Rifle:
                return akProjectilePrefab;

            case WeaponType.Pistol:
                return pistolProjectilePrefab;

            case WeaponType.Shotgun:
                return shotgunProjectilePrefab;

            default:
                return null;
        }
    }

    private bool ShouldSpawnProjectiles(
        WeaponType type)
    {
        switch (type)
        {
            case WeaponType.Rifle:
                return enableAKProjectiles;

            case WeaponType.Pistol:
                return enablePistolProjectiles;

            case WeaponType.Shotgun:
                return enableShotgunProjectiles;

            default:
                return false;
        }
    }

    private ZimboMuzzleFlash GetFlashPrefab(
        string direction)
    {
        switch (direction)
        {
            case "Up":
                return flashUpPrefab;

            case "Left":
                return flashLeftPrefab;

            case "Right":
                return flashRightPrefab;

            default:
                return flashDownPrefab;
        }
    }

    private static int GetFacingCode(
        string facing)
    {
        switch (facing)
        {
            case "Up":
                return 1;

            case "Left":
                return 2;

            case "Right":
                return 3;

            default:
                return 0;
        }
    }

    private static string GetFacingText(
        int code)
    {
        switch (code)
        {
            case 1:
                return "Up";

            case 2:
                return "Left";

            case 3:
                return "Right";

            default:
                return "Down";
        }
    }

    private static bool IsFinite(Vector3 value)
    {
        return
            !float.IsNaN(value.x) &&
            !float.IsNaN(value.y) &&
            !float.IsNaN(value.z) &&
            !float.IsInfinity(value.x) &&
            !float.IsInfinity(value.y) &&
            !float.IsInfinity(value.z);
    }

    // ==================================================
    // HUD KIỂM THỬ
    // ==================================================

    private void OnGUI()
    {
        if (!ZimboDebugOverlay.Visible)
            return;

        if (!IsSpawned ||
            !IsClient ||
            !IsOwner ||
            !showAmmoDebugHUD ||
            !equipment ||
            !equipment.IsEquipped ||
            !equipment.SelectedWeapon ||
            equipment.SelectedWeapon.IsMelee)
        {
            return;
        }

        GUI.Box(
            new Rect(12f, 215f, 315f, 62f),

            equipment.SelectedWeapon.weaponName +
            "\nAMMO " +

            (syncedMagazine.Value > 0
                ? syncedAmmo.Value + "/" +
                  syncedMagazine.Value
                : "Unlimited") +

            " | " +
            ((ReloadStage)syncedStage.Value)
        );
    }

    public override void OnNetworkDespawn()
    {
        clientPressedLatch = false;
        clientReloadLatch = false;

        clientWasUIBlocked = false;
        clientRequireFireRelease = false;

        serverUIBlocked = false;

        ClearServerCombatInput();

        hasPendingAttack = false;

        // Không gửi RPC khi Player đã Despawn.
        stage = ReloadStage.Ready;

        stageEndTime = 0f;
        rackStartTime = 0f;

        if (weaponVisual)
            weaponVisual.StopReloadAnimation();
    }

    private void OnValidate()
    {
        meleeHitArc =
            Mathf.Clamp(meleeHitArc, 1f, 180f);

        projectileSpeed =
            Mathf.Max(0.1f, projectileSpeed);

        projectileCollisionRadius =
            Mathf.Max(
                0.005f,
                projectileCollisionRadius
            );

        clientInputRate =
            Mathf.Max(1f, clientInputRate);

        maxAcceptedInputsPerSecond =
            Mathf.Max(
                1f,
                maxAcceptedInputsPerSecond
            );

        inputTimeoutSeconds =
            Mathf.Max(
                0.05f,
                inputTimeoutSeconds
            );
    }
}
