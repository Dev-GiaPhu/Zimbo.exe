
using System;
using System.Collections.Generic;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Combat Online do Server quản lý cho Zimbo.exe.
///
/// Client chỉ gửi nút bắn/nạp. Server quyết định vũ khí,
/// tốc độ bắn, đạn, reload, đường bay và damage.
/// Client nhận sự kiện để phát hình ảnh và animation.
///
/// Script này THAY ZimboWeaponCombat trên prefab Online;
/// không được gắn cả hai lên cùng một Player.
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

    [Tooltip("WD trên Visual/Weapon, dùng để phát animation và xác định MuzzlePoint.")]
    [SerializeField] private WeaponVisualDirection weaponVisual;

    [Tooltip("Script di chuyển/ngắm Player. Hướng ngắm được Server xác nhận.")]
    [SerializeField] private ZimboPlayerMovement playerMovement;

    [Tooltip("Trang bị đang được Server đồng bộ qua ZimboOnlineEquipmentBridge.")]
    [SerializeField] private PlayerEquipmentVisual equipment;

    [Header("2. Prefab Projectile thật (chỉ Server tạo)")]

    [Tooltip("Prefab đạn AK hiện có, chứa ZimboProjectile.")]
    [SerializeField] private ZimboProjectile akProjectilePrefab;

    [Tooltip("Prefab đạn Pistol hiện có, chứa ZimboProjectile.")]
    [SerializeField] private ZimboProjectile pistolProjectilePrefab;

    [Tooltip("Prefab đạn Shotgun hiện có, chứa ZimboProjectile.")]
    [SerializeField] private ZimboProjectile shotgunProjectilePrefab;

    [Header("3. Muzzle Flash (Client hiển thị)")]

    [Tooltip("Muzzle Flash khi ngắm xuống.")]
    [SerializeField] private ZimboMuzzleFlash flashDownPrefab;

    [Tooltip("Muzzle Flash khi ngắm lên.")]
    [SerializeField] private ZimboMuzzleFlash flashUpPrefab;

    [Tooltip("Muzzle Flash khi ngắm trái.")]
    [SerializeField] private ZimboMuzzleFlash flashLeftPrefab;

    [Tooltip("Muzzle Flash khi ngắm phải.")]
    [SerializeField] private ZimboMuzzleFlash flashRightPrefab;

    [Header("4. Quy tắc chiến đấu — Server")]

    [Tooltip("Bật đạn AK. Tắt để kiểm tra animation mà không tạo đạn.")]
    [SerializeField] private bool enableAKProjectiles = true;

    [Tooltip("Bật đạn Pistol.")]
    [SerializeField] private bool enablePistolProjectiles = true;

    [Tooltip("Bật đạn Shotgun.")]
    [SerializeField] private bool enableShotgunProjectiles = true;

    [Tooltip("Cho Bat gây sát thương trực tiếp theo cung phía trước trên Server.")]
    [SerializeField] private bool enableMeleeHits = true;

    [Tooltip("Góc cung trúng đòn cận chiến theo hướng ngắm, đơn vị độ.")]
    [SerializeField] private float meleeHitArc = 110f;

    [Tooltip("Tốc độ bay của các loại đạn, đơn vị World/giây.")]
    [SerializeField] private float projectileSpeed = 24f;

    [Tooltip("Bán kính kiểm tra va chạm của viên đạn thật trên Server.")]
    [SerializeField] private float projectileCollisionRadius = 0.045f;

    [Tooltip("Các Layer đạn/Bat có thể va chạm và gây tác động trên Server.")]
    [SerializeField] private LayerMask projectileHitLayers = ~0;

    [Tooltip("Cho phép nhấn R để nạp đạn theo WD; Shotgun nạp từng viên.")]
    [SerializeField] private bool enableReload = true;

    [Header("5. Client Input")]

    [Tooltip("Số lần mỗi giây Client gửi trạng thái nút bắn và nạp.")]
    [SerializeField] private float clientInputRate = 20f;

    [Tooltip("Số yêu cầu input tối đa Server chấp nhận mỗi giây.")]
    [SerializeField] private float maxAcceptedInputsPerSecond = 40f;

    [Tooltip("Nếu mất input lâu hơn thời gian này, Server ngừng giữ cò tự động.")]
    [SerializeField] private float inputTimeoutSeconds = 0.3f;

    [Header("6. VFX / Debug")]

    [Tooltip("Cho các Client phát Muzzle Flash khi Server xác nhận phát bắn.")]
    [SerializeField] private bool enableMuzzleFlash = true;

    [Tooltip("Cho Client hiển thị projectile ảo, hoàn toàn không gây damage.")]
    [SerializeField] private bool showCosmeticProjectiles = true;

    [Tooltip("Bật bảng đạn thử nghiệm của Player đang điều khiển.")]
    [SerializeField] private bool showAmmoDebugHUD = true;

    [Tooltip("Bật log Server khi chấp nhận phát bắn hoặc thay đổi trạng thái nạp.")]
    [SerializeField] private bool logServerCombat = false;

    // Client chỉ đọc; chỉ Server sửa được các số đạn và trạng thái nạp.
    private readonly NetworkVariable<int> syncedAmmo = new NetworkVariable<int>(
        0, NetworkVariableReadPermission.Everyone,
        NetworkVariableWritePermission.Server);

    private readonly NetworkVariable<int> syncedMagazine = new NetworkVariable<int>(
        0, NetworkVariableReadPermission.Everyone,
        NetworkVariableWritePermission.Server);

    private readonly NetworkVariable<byte> syncedStage = new NetworkVariable<byte>(
        (byte)ReloadStage.Ready, NetworkVariableReadPermission.Everyone,
        NetworkVariableWritePermission.Server);

    public int CurrentAmmo => syncedAmmo.Value;
    public int MagazineSize => syncedMagazine.Value;
    public bool IsReloading =>
        syncedStage.Value != (byte)ReloadStage.Ready;

    private readonly Dictionary<WeaponData, int> ammoByWeapon =
        new Dictionary<WeaponData, int>();

    private WeaponData activeWeapon;
    private ReloadStage stage = ReloadStage.Ready;
    private float stageEndTime;
    private float rackStartTime;
    private float nextAttackTime;

    private bool clientPressedLatch;
    private bool clientReloadLatch;
    private float nextClientSendTime;

    private bool serverTriggerHeld;
    private bool serverPressed;
    private bool serverReloadRequested;
    private float lastServerInputTime;
    private float nextAllowedInputTime;

    private bool hasPendingAttack;
    private bool pendingMelee;
    private WeaponData pendingWeapon;
    private Vector3 pendingAim;
    private string pendingFacing;

    private void Awake()
    {
        if (!equipment)
            equipment = GetComponent<PlayerEquipmentVisual>();

        if (!playerMovement)
            playerMovement = GetComponent<ZimboPlayerMovement>();

        if (!weaponVisual)
        {
            weaponVisual = GetComponentInChildren<WeaponVisualDirection>(true);
        }
    }

    public override void OnNetworkSpawn()
    {
        clientPressedLatch = false;
        clientReloadLatch = false;
        serverTriggerHeld = false;
        serverPressed = false;
        serverReloadRequested = false;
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

        WeaponData selected = GetServerEquippedWeapon();

        if (selected != activeWeapon)
            HandleWeaponChange(selected);

        UpdateReloadServer();

        if (Time.unscaledTime - lastServerInputTime > inputTimeoutSeconds)
            serverTriggerHeld = false;

        bool wantsFire = activeWeapon &&
            (activeWeapon.weaponType == WeaponType.Rifle
                ? (serverTriggerHeld || serverPressed) : serverPressed);

        bool wantsReload = serverReloadRequested;
        serverPressed = false;
        serverReloadRequested = false;

        if (wantsReload)
            StartReloadServer();

        if (wantsFire)
            TryAttackServer();

        UpdateServerSnapshot();
    }

    private void SendLocalCombatInput()
    {
        Mouse mouse = Mouse.current;
        Keyboard keyboard = Keyboard.current;

        if (mouse != null)
            clientPressedLatch |= mouse.leftButton.wasPressedThisFrame;

        if (keyboard != null)
            clientReloadLatch |= keyboard.rKey.wasPressedThisFrame;

        if (Time.unscaledTime < nextClientSendTime)
            return;

        nextClientSendTime = Time.unscaledTime +
            1f / Mathf.Max(1f, clientInputRate);

        bool held = mouse != null && mouse.leftButton.isPressed;

        SubmitCombatInputRpc(held, clientPressedLatch, clientReloadLatch);

        clientPressedLatch = false;
        clientReloadLatch = false;
    }

    [Rpc(SendTo.Server)]
    private void SubmitCombatInputRpc(
        bool triggerHeld, bool pressed, bool reload,
        RpcParams rpcParams = default)
    {
        if (!IsServer || !IsSpawned ||
            rpcParams.Receive.SenderClientId != OwnerClientId)
            return;

        float now = Time.unscaledTime;
        if (now < nextAllowedInputTime)
            return;

        nextAllowedInputTime = now +
            1f / Mathf.Max(1f, maxAcceptedInputsPerSecond);

        lastServerInputTime = now;
        serverTriggerHeld = triggerHeld;
        serverPressed |= pressed;
        serverReloadRequested |= reload;
    }

    private WeaponData GetServerEquippedWeapon()
    {
        if (!equipment || !equipment.IsEquipped ||
            !weaponVisual || !weaponVisual.isActiveAndEnabled ||
            !weaponVisual.gameObject.activeInHierarchy ||
            !playerMovement || !playerMovement.isActiveAndEnabled)
            return null;

        WeaponData selected = equipment.SelectedWeapon;
        return selected && selected == weaponVisual.EquippedWeapon
            ? selected : null;
    }

    private void HandleWeaponChange(WeaponData selected)
    {
        CancelReloadServer();
        activeWeapon = selected;

        if (selected && !ammoByWeapon.ContainsKey(selected))
            ammoByWeapon.Add(selected, Mathf.Max(0, selected.magazineSize));
    }

    private int GetAmmo(WeaponData weapon)
    {
        if (!weapon)
            return 0;

        return ammoByWeapon.TryGetValue(weapon, out int value)
            ? value : Mathf.Max(0, weapon.magazineSize);
    }

    private void SetAmmo(WeaponData weapon, int amount)
    {
        if (weapon)
            ammoByWeapon[weapon] = Mathf.Clamp(amount, 0,
                Mathf.Max(0, weapon.magazineSize));
    }

    private void UpdateServerSnapshot()
    {
        if (!IsServer || !IsSpawned)
            return;

        int ammo = activeWeapon && !activeWeapon.IsMelee
            ? GetAmmo(activeWeapon) : 0;
        int capacity = activeWeapon && !activeWeapon.IsMelee
            ? Mathf.Max(0, activeWeapon.magazineSize) : 0;

        if (syncedAmmo.Value != ammo)
            syncedAmmo.Value = ammo;

        if (syncedMagazine.Value != capacity)
            syncedMagazine.Value = capacity;

        if (syncedStage.Value != (byte)stage)
            syncedStage.Value = (byte)stage;
    }

    private void TryAttackServer()
    {
        WeaponData weapon = activeWeapon;

        if (!weapon || !playerMovement ||
            !weaponVisual || !weaponVisual.isActiveAndEnabled ||
            weaponVisual.IsPoseEditing ||
            Time.time < nextAttackTime ||
            hasPendingAttack)
            return;

        bool shotgun = weapon.weaponType == WeaponType.Shotgun;

        if (stage == ReloadStage.Magazine ||
            stage == ReloadStage.RackAfterReload ||
            stage == ReloadStage.RackAfterShot ||
            stage == ReloadStage.RackPending)
            return;

        if (!weapon.IsMelee && weapon.magazineSize > 0 &&
            GetAmmo(weapon) <= 0)
            return;

        // Shotgun được phép hủy giai đoạn nạp viên để bắn
        // nếu đã có ít nhất một viên được nạp hoàn tất.
        if (shotgun &&
            (stage == ReloadStage.ShotgunFirst ||
             stage == ReloadStage.ShotgunInsert ||
             stage == ReloadStage.ShotgunThird))
        {
            CancelReloadServer();
        }

        Vector3 aim = playerMovement.AimDirectionWorldXZ;
        aim.y = 0f;

        if (!IsFinite(aim) || aim.sqrMagnitude < 0.000001f)
            return;

        aim.Normalize();

        if (!weaponVisual.TryPlayAttackAnimation())
            return;

        nextAttackTime = Time.time +
            1f / Mathf.Max(0.1f, weapon.fireRate);

        if (!weapon.IsMelee)
        {
            if (weapon.magazineSize > 0)
                SetAmmo(weapon, GetAmmo(weapon) - 1);

            // Recoil chỉ được tính trong PlayerMovement trên Server.
            playerMovement.ApplyShootingSlowdown();
        }

        pendingWeapon = weapon;
        pendingMelee = weapon.IsMelee;
        pendingAim = aim;
        pendingFacing = playerMovement.FacingDirection;
        hasPendingAttack = true;

        if (shotgun)
        {
            rackStartTime = Mathf.Max(Time.time,
                weaponVisual.CurrentAttackEndTime);
            stage = ReloadStage.RackPending;
        }

        if (logServerCombat)
            Debug.Log("[Zimbo Online Combat] Player " + OwnerClientId +
                " dùng " + weapon.weaponName +
                " | đạn=" + GetAmmo(weapon), this);
    }

    private void LateUpdate()
    {
        if (!IsSpawned || !IsServer || !hasPendingAttack)
            return;

        hasPendingAttack = false;

        if (!pendingWeapon || pendingWeapon != activeWeapon ||
            !weaponVisual || !weaponVisual.gameObject.activeInHierarchy)
            return;

        Vector3 aim = pendingAim;
        bool melee = pendingMelee;
        int face = GetFacingCode(pendingFacing);
        int seed = UnityEngine.Random.Range(1, int.MaxValue);
        Vector3 origin = transform.position;

        if (melee)
        {
            if (enableMeleeHits)
                ApplyServerMelee(pendingWeapon, aim);
        }
        else
        {
            Transform muzzle = weaponVisual.MuzzlePoint;
            if (!muzzle || !muzzle.gameObject.activeInHierarchy)
                return;

            origin = muzzle.position;
            SpawnServerProjectiles(pendingWeapon, origin, aim, seed);
        }

        // Gửi dữ liệu hình ảnh; không có damage trong RPC này.
        PlayAttackVisualRpc(
            melee, (byte)pendingWeapon.weaponType,
            origin, aim, seed, face,
            Mathf.Clamp(pendingWeapon.projectilesPerShot, 1, 100),
            Mathf.Clamp(pendingWeapon.spreadAngle, 0f, 90f) * 0.5f,
            Mathf.Max(0.1f, pendingWeapon.projectileRange));
    }

    private void ApplyServerMelee(WeaponData weapon, Vector3 aim)
    {
        float range = Mathf.Max(0f, weapon.meleeRange);
        if (range <= 0f || weapon.meleeDamage <= 0f)
            return;

        Vector3 origin = transform.position;
        Collider[] hits = Physics.OverlapSphere(
            origin + Vector3.up * 0.5f, range,
            projectileHitLayers, QueryTriggerInteraction.Collide);

        HashSet<ZimboEnemyHealth> damaged =
            new HashSet<ZimboEnemyHealth>();

        float minimumDot = Mathf.Cos(
            Mathf.Clamp(meleeHitArc, 1f, 180f) *
            0.5f * Mathf.Deg2Rad);

        foreach (Collider hit in hits)
        {
            if (!hit)
                continue;

            ZimboEnemyHealth enemy =
                hit.GetComponentInParent<ZimboEnemyHealth>();

            if (!enemy || enemy.IsDead || !damaged.Add(enemy))
                continue;

            Vector3 towards = enemy.transform.position - origin;
            towards.y = 0f;

            if (towards.sqrMagnitude < 0.0001f ||
                towards.sqrMagnitude > range * range)
                continue;

            Vector3 direction = towards.normalized;
            if (Vector3.Dot(aim, direction) < minimumDot)
                continue;

            enemy.TakeDamage(
                weapon.meleeDamage, direction,
                weapon.knockbackForce, weapon.ResolveDeathVariant());
        }
    }

    private void SpawnServerProjectiles(
        WeaponData weapon, Vector3 origin, Vector3 aim, int seed)
    {
        if (!ShouldSpawnProjectiles(weapon.weaponType))
            return;

        ZimboProjectile prefab = GetProjectilePrefab(weapon.weaponType);
        if (!prefab)
        {
            Debug.LogWarning("[Zimbo Online Combat] Thiếu Projectile Prefab cho " +
                weapon.weaponType, this);
            return;
        }

        int count = Mathf.Clamp(weapon.projectilesPerShot, 1, 100);
        float halfSpread = Mathf.Clamp(weapon.spreadAngle, 0f, 90f) * 0.5f;
        var random = new System.Random(seed);

        for (int i = 0; i < count; i++)
        {
            Vector3 direction = GetSpreadDirection(
                aim, halfSpread, random);

            ZimboProjectile projectile = Instantiate(
                prefab, origin, Quaternion.identity);

            projectile.ConfigureWeaponImpact(weapon);
            projectile.Initialize(
                direction, projectileSpeed,
                Mathf.Max(0.1f, weapon.projectileRange),
                projectileCollisionRadius, projectileHitLayers,
                transform, null, 0, 0, logServerCombat);
        }
    }

    private static Vector3 GetSpreadDirection(
        Vector3 aim, float halfSpread, System.Random random)
    {
        float angle = halfSpread > 0f
            ? (float)((random.NextDouble() * 2.0 - 1.0) * halfSpread)
            : 0f;

        Vector3 direction = Quaternion.AngleAxis(angle, Vector3.up) * aim;
        direction.y = 0f;
        return direction.normalized;
    }

    [Rpc(SendTo.NotServer)]
    private void PlayAttackVisualRpc(
        bool melee, byte weaponType, Vector3 origin, Vector3 aim,
        int seed, int facing, int pelletCount, float halfSpread, float range)
    {
        if (!IsClient || !IsSpawned)
            return;

        // Đây chỉ là animation; Client không tạo hit hoặc damage.
        if (weaponVisual && weaponVisual.gameObject.activeInHierarchy)
            weaponVisual.TryPlayAttackAnimation();

        if (melee)
            return;

        if (enableMuzzleFlash)
            SpawnClientMuzzleFlash(aim, facing);

        if (!showCosmeticProjectiles ||
            !ShouldSpawnProjectiles((WeaponType)weaponType))
            return;

        ZimboProjectile prefab = GetProjectilePrefab((WeaponType)weaponType);
        if (!prefab)
            return;

        System.Random random = new System.Random(seed);
        int count = Mathf.Clamp(pelletCount, 1, 100);

        for (int i = 0; i < count; i++)
        {
            Vector3 direction = GetSpreadDirection(aim, halfSpread, random);
            ZimboProjectile cosmetic = Instantiate(
                prefab, origin, Quaternion.identity);

            // Không bao giờ để script đạn gameplay chạy ở Client.
            foreach (ZimboProjectile script in
                cosmetic.GetComponentsInChildren<ZimboProjectile>(true))
                script.enabled = false;

            foreach (Collider collider in
                cosmetic.GetComponentsInChildren<Collider>(true))
                collider.enabled = false;

            foreach (Rigidbody body in
                cosmetic.GetComponentsInChildren<Rigidbody>(true))
            {
                body.isKinematic = true;
                body.detectCollisions = false;
            }

            var visual = cosmetic.gameObject.AddComponent<ZimboOnlineCosmeticProjectile>();
            visual.Initialize(direction, projectileSpeed, range);
        }
    }

    private void SpawnClientMuzzleFlash(Vector3 aim, int facing)
    {
        if (!weaponVisual)
            return;

        Transform muzzle = weaponVisual.MuzzlePoint;
        if (!muzzle || !muzzle.gameObject.activeInHierarchy)
            return;

        string direction = GetFacingText(facing);
        ZimboMuzzleFlash prefab = GetFlashPrefab(direction);
        if (!prefab)
            return;

        ZimboMuzzleFlash flash = Instantiate(prefab, muzzle, false);
        flash.Initialize(aim, direction, Camera.main, 0, 0);
    }

    private void StartReloadServer()
    {
        if (!enableReload || !activeWeapon || activeWeapon.IsMelee ||
            activeWeapon.magazineSize <= 0 ||
            GetAmmo(activeWeapon) >= activeWeapon.magazineSize ||
            stage != ReloadStage.Ready ||
            !weaponVisual)
            return;

        if (activeWeapon.weaponType == WeaponType.Shotgun)
        {
            StartShotgunStage(ReloadStage.ShotgunFirst,
                WeaponAnimationType.ReloadFirstPart,
                weaponVisual.GetAnimationDuration(WeaponAnimationType.ReloadFirstPart));
            return;
        }

        stage = ReloadStage.Magazine;
        float duration = Mathf.Max(0.01f, activeWeapon.reloadTime);
        stageEndTime = Time.time + duration;
        weaponVisual.BeginReloadAnimation(duration);
        PlayReloadVisualRpc((byte)stage, duration);
    }

    private void UpdateReloadServer()
    {
        if (!activeWeapon || !weaponVisual)
            return;

        if (stage == ReloadStage.RackPending)
        {
            if (Time.time >= rackStartTime)
            {
                StartShotgunStage(ReloadStage.RackAfterShot,
                    WeaponAnimationType.Racking,
                    weaponVisual.GetAnimationDuration(WeaponAnimationType.Racking));
            }
            return;
        }

        if (stage == ReloadStage.Ready || Time.time < stageEndTime)
            return;

        switch (stage)
        {
            case ReloadStage.Magazine:
                SetAmmo(activeWeapon, activeWeapon.magazineSize);
                FinishReloadServer();
                break;

            case ReloadStage.ShotgunFirst:
                StartShotgunInsert();
                break;

            case ReloadStage.ShotgunInsert:
                SetAmmo(activeWeapon, GetAmmo(activeWeapon) + 1);
                if (GetAmmo(activeWeapon) < activeWeapon.magazineSize)
                    StartShotgunInsert();
                else
                    StartShotgunStage(ReloadStage.ShotgunThird,
                        WeaponAnimationType.ReloadThirdPart,
                        weaponVisual.GetAnimationDuration(WeaponAnimationType.ReloadThirdPart));
                break;

            case ReloadStage.ShotgunThird:
                StartShotgunStage(ReloadStage.RackAfterReload,
                    WeaponAnimationType.Racking,
                    weaponVisual.GetAnimationDuration(WeaponAnimationType.Racking));
                break;

            case ReloadStage.RackAfterReload:
            case ReloadStage.RackAfterShot:
                FinishReloadServer();
                break;
        }
    }

    private void StartShotgunInsert()
    {
        if (!activeWeapon)
            return;

        if (GetAmmo(activeWeapon) >= activeWeapon.magazineSize)
        {
            StartShotgunStage(ReloadStage.ShotgunThird,
                WeaponAnimationType.ReloadThirdPart,
                weaponVisual.GetAnimationDuration(WeaponAnimationType.ReloadThirdPart));
            return;
        }

        StartShotgunStage(ReloadStage.ShotgunInsert,
            WeaponAnimationType.ReloadSecondPart,
            Mathf.Max(0.01f, activeWeapon.reloadTime));
    }

    private void StartShotgunStage(
        ReloadStage newStage, WeaponAnimationType animation, float duration)
    {
        stage = newStage;
        duration = Mathf.Max(0.01f, duration);
        stageEndTime = Time.time + duration;
        weaponVisual.BeginShotgunStage(animation, duration);
        PlayReloadVisualRpc((byte)stage, duration);
    }

    private void FinishReloadServer()
    {
        stage = ReloadStage.Ready;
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

    [Rpc(SendTo.NotServer)]
    private void PlayReloadVisualRpc(byte stageCode, float duration)
    {
        if (!IsClient || !weaponVisual ||
            !weaponVisual.gameObject.activeInHierarchy)
            return;

        ReloadStage visualStage = (ReloadStage)stageCode;
        if (visualStage == ReloadStage.Magazine)
        {
            weaponVisual.BeginReloadAnimation(duration);
            return;
        }

        WeaponAnimationType type;
        switch (visualStage)
        {
            case ReloadStage.ShotgunFirst:
                type = WeaponAnimationType.ReloadFirstPart;
                break;
            case ReloadStage.ShotgunInsert:
                type = WeaponAnimationType.ReloadSecondPart;
                break;
            case ReloadStage.ShotgunThird:
                type = WeaponAnimationType.ReloadThirdPart;
                break;
            case ReloadStage.RackAfterReload:
            case ReloadStage.RackAfterShot:
                type = WeaponAnimationType.Racking;
                break;
            default:
                return;
        }

        weaponVisual.BeginShotgunStage(type, duration);
    }

    [Rpc(SendTo.NotServer)]
    private void StopReloadVisualRpc()
    {
        if (IsClient && weaponVisual)
            weaponVisual.StopReloadAnimation();
    }

    private ZimboProjectile GetProjectilePrefab(WeaponType type)
    {
        switch (type)
        {
            case WeaponType.Rifle: return akProjectilePrefab;
            case WeaponType.Pistol: return pistolProjectilePrefab;
            case WeaponType.Shotgun: return shotgunProjectilePrefab;
            default: return null;
        }
    }

    private bool ShouldSpawnProjectiles(WeaponType type)
    {
        switch (type)
        {
            case WeaponType.Rifle: return enableAKProjectiles;
            case WeaponType.Pistol: return enablePistolProjectiles;
            case WeaponType.Shotgun: return enableShotgunProjectiles;
            default: return false;
        }
    }

    private ZimboMuzzleFlash GetFlashPrefab(string direction)
    {
        switch (direction)
        {
            case "Up": return flashUpPrefab;
            case "Left": return flashLeftPrefab;
            case "Right": return flashRightPrefab;
            default: return flashDownPrefab;
        }
    }

    private static int GetFacingCode(string facing)
    {
        switch (facing)
        {
            case "Up": return 1;
            case "Left": return 2;
            case "Right": return 3;
            default: return 0;
        }
    }

    private static string GetFacingText(int code)
    {
        switch (code)
        {
            case 1: return "Up";
            case 2: return "Left";
            case 3: return "Right";
            default: return "Down";
        }
    }

    private static bool IsFinite(Vector3 v)
    {
        return !float.IsNaN(v.x) && !float.IsNaN(v.y) &&
            !float.IsNaN(v.z) && !float.IsInfinity(v.x) &&
            !float.IsInfinity(v.y) && !float.IsInfinity(v.z);
    }

    private void OnGUI()
    {
        if (!IsSpawned || !IsClient || !IsOwner ||
            !showAmmoDebugHUD || !equipment ||
            !equipment.IsEquipped || !equipment.SelectedWeapon ||
            equipment.SelectedWeapon.IsMelee)
            return;

        GUI.Box(new Rect(12f, 215f, 315f, 62f),
            equipment.SelectedWeapon.weaponName + "\nAMMO " +
            (syncedMagazine.Value > 0
                ? syncedAmmo.Value + "/" + syncedMagazine.Value
                : "Unlimited") +
            " | " + ((ReloadStage)syncedStage.Value));
    }

    public override void OnNetworkDespawn()
    {
        clientPressedLatch = false;
        clientReloadLatch = false;
        serverPressed = false;
        serverTriggerHeld = false;
        serverReloadRequested = false;
        hasPendingAttack = false;

        // Despawn không phát RPC khi NetworkObject đã rời mạng.
        stage = ReloadStage.Ready;
        stageEndTime = 0f;
        rackStartTime = 0f;
        if (weaponVisual)
            weaponVisual.StopReloadAnimation();
    }

    private void OnValidate()
    {
        meleeHitArc = Mathf.Clamp(meleeHitArc, 1f, 180f);
        projectileSpeed = Mathf.Max(0.1f, projectileSpeed);
        projectileCollisionRadius = Mathf.Max(0.005f, projectileCollisionRadius);
        clientInputRate = Mathf.Max(1f, clientInputRate);
        maxAcceptedInputsPerSecond = Mathf.Max(1f, maxAcceptedInputsPerSecond);
        inputTimeoutSeconds = Mathf.Max(0.05f, inputTimeoutSeconds);
    }
}
