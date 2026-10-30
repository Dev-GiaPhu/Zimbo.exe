
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

[DefaultExecutionOrder(1100)]
public class ZimboWeaponCombat : MonoBehaviour
{
    private enum ShotgunAction
    {
        None,
        ReloadFirst,
        ReloadInsert,
        ReloadThird,
        RackAfterReload,
        RackAfterShot
    }

    [Header("1. Tham chiếu")]
    [SerializeField] private ZimboPlayerMovement playerMovement;
    [SerializeField] private WeaponVisualDirection weaponVisual;
    [SerializeField] private Camera gameplayCamera;

    [Header("2. Điều khiển")]
    [SerializeField] private bool enableMouseAttack = true;

    [Header("3. Projectile Prefabs")]
    [SerializeField] private ZimboProjectile akProjectilePrefab;
    [SerializeField] private ZimboProjectile pistolProjectilePrefab;
    [SerializeField] private ZimboProjectile shotgunProjectilePrefab;

    [Header("4. Muzzle Flash Prefabs")]
    [SerializeField] private ZimboMuzzleFlash flashDownPrefab;
    [SerializeField] private ZimboMuzzleFlash flashUpPrefab;
    [SerializeField] private ZimboMuzzleFlash flashLeftPrefab;
    [SerializeField] private ZimboMuzzleFlash flashRightPrefab;

    [Header("5. Projectile / Melee")]
    [SerializeField] private bool enableAKProjectiles = true;
    [SerializeField] private bool enablePistolProjectiles = true;
    [SerializeField] private bool enableShotgunProjectiles = true;
    [SerializeField] private bool enableMeleeHits = true;

    [Range(1f, 180f)]
    [SerializeField] private float meleeHitArc = 110f;

    [Header("6. Projectile Physics")]
    [Min(0.1f)]
    [SerializeField] private float projectileSpeed = 24f;

    [Min(0.005f)]
    [SerializeField] private float projectileCollisionRadius = 0.045f;

    [SerializeField] private LayerMask projectileHitLayers = ~0;

    [Header("7. Reload")]
    [Tooltip("Chỉ nhấn R mới bắt đầu reload.")]
    [SerializeField] private bool enableReload = true;

    [Header("8. Effects")]
    [SerializeField] private bool enableMuzzleFlash = true;

    [Header("9. Debug")]
    [SerializeField] private bool logProjectileHits = false;
    [SerializeField] private bool logCombatSettings = false;
    [SerializeField] private bool showAmmoDebugHUD = true;

    public int CurrentAmmo => GetAmmo(ammoWeapon);

    public bool IsReloading =>
        isReloading || IsShotgunReloading;

    private readonly Dictionary<WeaponData, int> ammoByWeapon =
        new Dictionary<WeaponData, int>();

    private WeaponData ammoWeapon;

    // AK / Pistol reload.
    private bool isReloading;
    private float reloadCompleteTime;

    // Shotgun state machine.
    private ShotgunAction shotgunAction = ShotgunAction.None;
    private float shotgunActionEndTime;

    private bool shotgunRackPending;
    private float shotgunRackStartTime;

    // Attack requests.
    private bool pendingShot;
    private bool pendingMelee;

    private WeaponData pendingWeapon;
    private string pendingDirection;
    private Vector3 pendingAimDirection;

    private bool IsShotgunReloading =>
        shotgunAction == ShotgunAction.ReloadFirst ||
        shotgunAction == ShotgunAction.ReloadInsert ||
        shotgunAction == ShotgunAction.ReloadThird ||
        shotgunAction == ShotgunAction.RackAfterReload;

    private bool IsShotgunInsertPhase =>
        shotgunAction == ShotgunAction.ReloadFirst ||
        shotgunAction == ShotgunAction.ReloadInsert ||
        shotgunAction == ShotgunAction.ReloadThird;

    private bool IsShotgunBusy =>
        shotgunRackPending ||
        shotgunAction != ShotgunAction.None;

    private void Awake()
    {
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

        if (!gameplayCamera)
            gameplayCamera = Camera.main;
    }

    private void Update()
    {
        pendingShot = false;
        pendingMelee = false;

        if (!weaponVisual ||
            !weaponVisual.isActiveAndEnabled ||
            !weaponVisual.gameObject.activeInHierarchy)
        {
            if (IsReloading || IsShotgunBusy)
                CancelReload();

            return;
        }

        WeaponData weapon = weaponVisual.EquippedWeapon;

        if (ammoWeapon != weapon)
            OnWeaponChanged(weapon);

        UpdateGunReload();
        UpdateShotgunAction();

        if (!weapon)
            return;

        if (!weapon.IsMelee &&
            enableReload &&
            Keyboard.current != null &&
            Keyboard.current.rKey.wasPressedThisFrame)
        {
            StartReload();
        }

        if (!enableMouseAttack ||
            !playerMovement ||
            !playerMovement.isActiveAndEnabled ||
            weaponVisual.IsPoseEditing ||
            Mouse.current == null)
        {
            return;
        }

        if (weapon.IsMelee)
        {
            HandleMeleeInput(weapon);
            return;
        }

        HandleGunInput(weapon);
    }

    private void HandleGunInput(WeaponData weapon)
    {
        bool automatic =
            weapon.weaponType == WeaponType.Rifle;

        bool wantsAttack = automatic
            ? Mouse.current.leftButton.isPressed
            : Mouse.current.leftButton.wasPressedThisFrame;

        if (!wantsAttack)
            return;

        bool shotgun =
            weapon.weaponType == WeaponType.Shotgun;

        // Không bắn trong lúc Shotgun đang Racking.
        if (shotgun &&
            (shotgunRackPending ||
             shotgunAction == ShotgunAction.RackAfterShot ||
             shotgunAction == ShotgunAction.RackAfterReload))
        {
            return;
        }

        if (isReloading)
            return;

        if (UsesMagazine(weapon) && GetAmmo(weapon) <= 0)
        {
            if (Mouse.current.leftButton.wasPressedThisFrame)
            {
                Debug.Log(
                    "[Zimbo Ammo] " + weapon.weaponName +
                    " hết đạn. Nhấn R để nạp.",
                    this
                );
            }

            // Nếu Shotgun đang nạp từ 0 viên,
            // cứ tiếp tục nạp cho đến khi có viên.
            return;
        }

        // Shotgun có thể ngắt First/Insert/Third
        // để bắn, miễn là băng còn ít nhất 1 viên.
        if (shotgun && IsShotgunInsertPhase)
        {
            if (Time.time < weaponVisual.NextAttackTime)
                return;

            CancelReload();
        }

        if (!weaponVisual.TryPlayAttackAnimation())
            return;

        if (UsesMagazine(weapon))
        {
            ammoByWeapon[weapon] =
                Mathf.Max(0, GetAmmo(weapon) - 1);
        }

        playerMovement.ApplyShootingSlowdown();

        pendingShot = true;
        pendingWeapon = weapon;
        pendingDirection = playerMovement.FacingDirection;
        pendingAimDirection =
            playerMovement.AimDirectionWorldXZ;

        if (shotgun)
        {
            // Sau Shoot mới chạy Racking.
            // Mỗi lần bóp cò chỉ Racking một lần,
            // không phụ thuộc số pellet.
            shotgunRackPending = true;

            shotgunRackStartTime = Mathf.Max(
                Time.time,
                weaponVisual.CurrentAttackEndTime
            );
        }

        if (logCombatSettings)
        {
            Debug.Log(
                "[Zimbo Combat] " + weapon.weaponName +
                " | Ammo: " + GetAmmo(weapon) +
                " | Damage: " + weapon.projectileDamage +
                " | Knockback: " + weapon.knockbackForce +
                " | Spread: " + weapon.spreadAngle,
                this
            );
        }
    }

    private void HandleMeleeInput(WeaponData weapon)
    {
        if (!Mouse.current.leftButton.wasPressedThisFrame)
            return;

        if (!weaponVisual.TryPlayAttackAnimation())
            return;

        pendingMelee = true;
        pendingWeapon = weapon;

        pendingAimDirection =
            playerMovement.AimDirectionWorldXZ;
    }

    private void LateUpdate()
    {
        if (!pendingShot && !pendingMelee)
            return;

        bool performMelee = pendingMelee;

        pendingShot = false;
        pendingMelee = false;

        if (!pendingWeapon ||
            !weaponVisual ||
            !weaponVisual.gameObject.activeInHierarchy ||
            weaponVisual.EquippedWeapon != pendingWeapon)
        {
            return;
        }

        Vector3 aim = pendingAimDirection;
        aim.y = 0f;

        if (aim.sqrMagnitude < 0.000001f)
            return;

        aim.Normalize();

        if (performMelee)
        {
            if (enableMeleeHits)
                PerformMeleeHit(pendingWeapon, aim);

            return;
        }

        Transform muzzle = weaponVisual.MuzzlePoint;

        if (!muzzle || !muzzle.gameObject.activeInHierarchy)
            return;

        SpriteRenderer renderer =
            weaponVisual.GetComponent<SpriteRenderer>();

        int sortingLayer = renderer
            ? renderer.sortingLayerID
            : 0;

        int sortingOrder = renderer
            ? renderer.sortingOrder + 5
            : 100;

        ZimboProjectile prefab =
            GetProjectilePrefab(pendingWeapon.weaponType);

        if (ShouldSpawnProjectiles(pendingWeapon.weaponType))
        {
            if (prefab)
            {
                SpawnProjectiles(
                    prefab,
                    pendingWeapon,
                    muzzle.position,
                    aim,
                    sortingLayer,
                    sortingOrder
                );
            }
            else
            {
                Debug.LogWarning(
                    "[Zimbo Combat] Thiếu Projectile Prefab: " +
                    pendingWeapon.weaponType,
                    this
                );
            }
        }

        if (!enableMuzzleFlash)
            return;

        ZimboMuzzleFlash flashPrefab =
            GetFlashPrefab(pendingDirection);

        if (!flashPrefab)
            return;

        ZimboMuzzleFlash flash = Instantiate(
            flashPrefab,
            muzzle,
            false
        );

        flash.Initialize(
            aim,
            pendingDirection,
            gameplayCamera,
            sortingLayer,
            sortingOrder + 1
        );
    }

    // ======================================
    // RELOAD ENTRY
    // ======================================

    public void StartReload()
    {
        if (!enableReload ||
            !ammoWeapon ||
            ammoWeapon.IsMelee ||
            !UsesMagazine(ammoWeapon) ||
            IsReloading ||
            GetAmmo(ammoWeapon) >= ammoWeapon.magazineSize)
        {
            return;
        }

        if (ammoWeapon.weaponType == WeaponType.Shotgun)
        {
            // Không bắt đầu reload trong lúc
            // Shoot/Racking vẫn chưa hoàn thành.
            if (IsShotgunBusy)
                return;

            StartShotgunAction(
                ShotgunAction.ReloadFirst,
                WeaponAnimationType.ReloadFirstPart,
                weaponVisual.GetAnimationDuration(
                    WeaponAnimationType.ReloadFirstPart
                )
            );

            return;
        }

        // AK/Pistol nạp cả băng.
        isReloading = true;

        float duration =
            Mathf.Max(0f, ammoWeapon.reloadTime);

        reloadCompleteTime = Time.time + duration;

        weaponVisual.BeginReloadAnimation(duration);

        Debug.Log(
            "[Zimbo Reload] " +
            ammoWeapon.weaponName +
            " | Nạp cả băng: " + duration + "s",
            this
        );
    }

    private void UpdateGunReload()
    {
        if (!isReloading ||
            Time.time < reloadCompleteTime)
        {
            return;
        }

        isReloading = false;

        if (weaponVisual)
            weaponVisual.StopReloadAnimation();

        if (!ammoWeapon)
            return;

        ammoByWeapon[ammoWeapon] =
            Mathf.Max(0, ammoWeapon.magazineSize);

        Debug.Log(
            "[Zimbo Reload] " +
            ammoWeapon.weaponName +
            " | Hoàn tất: " +
            GetAmmo(ammoWeapon) +
            "/" + ammoWeapon.magazineSize,
            this
        );
    }

    // ======================================
    // SHOTGUN STATE MACHINE
    // ======================================

    private void UpdateShotgunAction()
    {
        if (!ammoWeapon ||
            ammoWeapon.weaponType != WeaponType.Shotgun)
        {
            return;
        }

        // Shoot -> Racking.
        if (shotgunRackPending &&
            Time.time >= shotgunRackStartTime)
        {
            shotgunRackPending = false;

            StartShotgunAction(
                ShotgunAction.RackAfterShot,
                WeaponAnimationType.Racking,
                weaponVisual.GetAnimationDuration(
                    WeaponAnimationType.Racking
                )
            );

            return;
        }

        if (shotgunAction == ShotgunAction.None ||
            Time.time < shotgunActionEndTime)
        {
            return;
        }

        switch (shotgunAction)
        {
            case ShotgunAction.ReloadFirst:
                StartShotgunInsert();
                break;

            case ShotgunAction.ReloadInsert:
                // Chỉ cộng viên đạn sau khi
                // chu kỳ nạp viên hoàn tất.
                ammoByWeapon[ammoWeapon] = Mathf.Min(
                    ammoWeapon.magazineSize,
                    GetAmmo(ammoWeapon) + 1
                );

                if (logCombatSettings)
                {
                    Debug.Log(
                        "[Shotgun Reload] +1 viên | " +
                        GetAmmo(ammoWeapon) +
                        "/" + ammoWeapon.magazineSize,
                        this
                    );
                }

                if (GetAmmo(ammoWeapon) <
                    ammoWeapon.magazineSize)
                {
                    StartShotgunInsert();
                }
                else
                {
                    StartShotgunAction(
                        ShotgunAction.ReloadThird,
                        WeaponAnimationType.ReloadThirdPart,
                        weaponVisual.GetAnimationDuration(
                            WeaponAnimationType.ReloadThirdPart
                        )
                    );
                }

                break;

            case ShotgunAction.ReloadThird:
                // Kết thúc nạp phải Racking.
                StartShotgunAction(
                    ShotgunAction.RackAfterReload,
                    WeaponAnimationType.Racking,
                    weaponVisual.GetAnimationDuration(
                        WeaponAnimationType.Racking
                    )
                );
                break;

            case ShotgunAction.RackAfterReload:
            case ShotgunAction.RackAfterShot:
                shotgunAction = ShotgunAction.None;
                shotgunActionEndTime = 0f;

                weaponVisual.StopReloadAnimation();
                break;
        }
    }

    private void StartShotgunInsert()
    {
        if (!ammoWeapon ||
            GetAmmo(ammoWeapon) >= ammoWeapon.magazineSize)
        {
            StartShotgunAction(
                ShotgunAction.ReloadThird,
                WeaponAnimationType.ReloadThirdPart,
                weaponVisual.GetAnimationDuration(
                    WeaponAnimationType.ReloadThirdPart
                )
            );

            return;
        }

        // WD.reloadTime = thời gian nạp MỖI VIÊN.
        StartShotgunAction(
            ShotgunAction.ReloadInsert,
            WeaponAnimationType.ReloadSecondPart,
            Mathf.Max(0.01f, ammoWeapon.reloadTime)
        );
    }

    private void StartShotgunAction(
        ShotgunAction action,
        WeaponAnimationType animation,
        float duration)
    {
        shotgunAction = action;

        duration = Mathf.Max(0.01f, duration);

        shotgunActionEndTime = Time.time + duration;

        if (weaponVisual)
        {
            weaponVisual.BeginShotgunStage(
                animation,
                duration
            );
        }
    }

    // Hủy nạp giữ nguyên số viên đã nạp xong.
    // Không cộng viên đang ở giữa Second Part.
    private void CancelReload()
    {
        isReloading = false;
        reloadCompleteTime = 0f;

        shotgunAction = ShotgunAction.None;
        shotgunActionEndTime = 0f;

        shotgunRackPending = false;
        shotgunRackStartTime = 0f;

        if (weaponVisual)
            weaponVisual.StopReloadAnimation();
    }

    // ======================================
    // AMMO
    // ======================================

    private void OnWeaponChanged(WeaponData weapon)
    {
        CancelReload();

        ammoWeapon = weapon;

        if (weapon &&
            !ammoByWeapon.ContainsKey(weapon))
        {
            ammoByWeapon.Add(
                weapon,
                Mathf.Max(0, weapon.magazineSize)
            );
        }
    }

    private static bool UsesMagazine(WeaponData weapon)
    {
        return weapon && weapon.magazineSize > 0;
    }

    private int GetAmmo(WeaponData weapon)
    {
        if (!weapon)
            return 0;

        if (ammoByWeapon.TryGetValue(
            weapon,
            out int count))
        {
            return count;
        }

        return Mathf.Max(0, weapon.magazineSize);
    }

    // ======================================
    // MELEE
    // ======================================

    private void PerformMeleeHit(
        WeaponData weapon,
        Vector3 aim)
    {
        float range = Mathf.Max(0f, weapon.meleeRange);

        if (range <= 0f || weapon.meleeDamage <= 0f)
            return;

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
            meleeHitArc * 0.5f * Mathf.Deg2Rad
        );

        foreach (Collider hit in hits)
        {
            if (!hit)
                continue;

            ZimboEnemyHealth health =
                hit.GetComponentInParent<ZimboEnemyHealth>();

            if (!health ||
                health.IsDead ||
                damaged.Contains(health))
            {
                continue;
            }

            Vector3 toEnemy =
                health.transform.position - origin;

            toEnemy.y = 0f;

            if (toEnemy.sqrMagnitude < 0.0001f ||
                toEnemy.sqrMagnitude > range * range)
            {
                continue;
            }

            Vector3 hitDirection = toEnemy.normalized;

            if (Vector3.Dot(aim, hitDirection) < minimumDot)
                continue;

            damaged.Add(health);

            health.TakeDamage(
                weapon.meleeDamage,
                hitDirection,
                weapon.knockbackForce,
                weapon.ResolveDeathVariant()
            );
        }
    }

    // ======================================
    // PROJECTILES
    // ======================================

    private void SpawnProjectiles(
        ZimboProjectile prefab,
        WeaponData weapon,
        Vector3 origin,
        Vector3 aim,
        int sortingLayer,
        int sortingOrder)
    {
        int count = Mathf.Clamp(
            weapon.projectilesPerShot,
            1,
            100
        );

        float halfSpread =
            Mathf.Clamp(
                weapon.spreadAngle,
                0f,
                90f
            ) * 0.5f;

        float range =
            Mathf.Max(0.1f, weapon.projectileRange);

        for (int i = 0; i < count; i++)
        {
            float angle = halfSpread > 0f
                ? Random.Range(-halfSpread, halfSpread)
                : 0f;

            Vector3 direction =
                Quaternion.AngleAxis(
                    angle,
                    Vector3.up
                ) * aim;

            direction.y = 0f;
            direction.Normalize();

            ZimboProjectile projectile = Instantiate(
                prefab,
                origin,
                Quaternion.identity
            );

            projectile.ConfigureWeaponImpact(weapon);

            projectile.Initialize(
                direction,
                projectileSpeed,
                range,
                projectileCollisionRadius,
                projectileHitLayers,
                transform,
                gameplayCamera,
                sortingLayer,
                sortingOrder,
                logProjectileHits
            );
        }
    }

    private ZimboProjectile GetProjectilePrefab(WeaponType type)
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

    private bool ShouldSpawnProjectiles(WeaponType type)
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

    private void OnDisable()
    {
        pendingShot = false;
        pendingMelee = false;
        CancelReload();
    }

#if UNITY_EDITOR
    private void OnGUI()
    {
        if (!showAmmoDebugHUD ||
            !Application.isPlaying ||
            !weaponVisual ||
            !weaponVisual.gameObject.activeInHierarchy)
        {
            return;
        }

        WeaponData weapon = weaponVisual.EquippedWeapon;

        if (!weapon || weapon.IsMelee)
            return;

        string ammo = UsesMagazine(weapon)
            ? GetAmmo(weapon) + "/" + weapon.magazineSize
            : "Unlimited";

        string status = "READY";

        if (isReloading)
        {
            status = "RELOADING " +
                Mathf.Max(0f, reloadCompleteTime - Time.time)
                    .ToString("F1") + "s";
        }
        else if (shotgunRackPending)
        {
            status = "SHOT -> RACKING";
        }
        else
        {
            switch (shotgunAction)
            {
                case ShotgunAction.ReloadFirst:
                    status = "RELOAD START";
                    break;
                case ShotgunAction.ReloadInsert:
                    status = "INSERTING SHELL";
                    break;
                case ShotgunAction.ReloadThird:
                    status = "RELOAD FINISH";
                    break;
                case ShotgunAction.RackAfterReload:
                case ShotgunAction.RackAfterShot:
                    status = "RACKING";
                    break;
                default:
                    if (UsesMagazine(weapon) &&
                        GetAmmo(weapon) == 0)
                    {
                        status = "EMPTY - PRESS R";
                    }
                    else
                    {
                        status = "PRESS R TO RELOAD";
                    }
                    break;
            }
        }

        GUI.Box(
            new Rect(12f, 12f, 310f, 65f),
            weapon.weaponName +
            "\nAMMO: " + ammo + " | " + status
        );
    }
#endif
}
