
using UnityEngine;
using UnityEngine.InputSystem;

[DefaultExecutionOrder(1100)]
public class ZimboWeaponCombat : MonoBehaviour
{
    [Header("1. Tham chiếu")]

    [Tooltip("Script Player dùng để lấy hướng chuột trên XZ.")]
    [SerializeField]
    private ZimboPlayerMovement playerMovement;

    [Tooltip("Script Weapon quản lý animation và MuzzlePoint.")]
    [SerializeField]
    private WeaponVisualDirection weaponVisual;

    [Tooltip("Camera dùng để định hướng sprite 2.5D.")]
    [SerializeField]
    private Camera gameplayCamera;

    [Header("2. Điều khiển")]

    [Tooltip(
        "Bật để Combat xử lý chuột trái.\n" +
        "Trong WeaponVisualDirection phải tắt " +
        "Play Shoot On Left Click để tránh xử lý hai lần."
    )]
    [SerializeField]
    private bool enableMouseAttack = true;

    [Header("3. Prefab đạn")]

    [Tooltip("Prefab đạn AK.")]
    [SerializeField]
    private ZimboProjectile akProjectilePrefab;

    [Tooltip("Prefab đạn Pistol.")]
    [SerializeField]
    private ZimboProjectile pistolProjectilePrefab;

    [Tooltip("Prefab đạn Shotgun.")]
    [SerializeField]
    private ZimboProjectile shotgunProjectilePrefab;

    [Header("4. Prefab Muzzle Flash")]

    [Tooltip("Prefab Fire hướng Down.")]
    [SerializeField]
    private ZimboMuzzleFlash flashDownPrefab;

    [Tooltip("Prefab Fire hướng Up.")]
    [SerializeField]
    private ZimboMuzzleFlash flashUpPrefab;

    [Tooltip("Prefab Fire hướng Left.")]
    [SerializeField]
    private ZimboMuzzleFlash flashLeftPrefab;

    [Tooltip("Prefab Fire hướng Right.")]
    [SerializeField]
    private ZimboMuzzleFlash flashRightPrefab;

    [Header("5. Bật / tắt đạn")]

    [Tooltip("Bật tạo Projectile cho AK.")]
    [SerializeField]
    private bool enableAKProjectiles = true;

    [Tooltip("Bật tạo Projectile cho Pistol.")]
    [SerializeField]
    private bool enablePistolProjectiles = true;

    [Tooltip("Bật tạo chùm Projectile cho Shotgun.")]
    [SerializeField]
    private bool enableShotgunProjectiles = true;

    [Header("6. Thông số Projectile")]

    [Tooltip(
        "Tốc độ bay chung của đạn, đơn vị Unity/giây.\n" +
        "Giá trị đề xuất: 24 (giảm khoảng 14% từ 28).\n" +
        "Không ảnh hưởng Fire Rate."
    )]
    [Min(0.1f)]
    [SerializeField]
    private float projectileSpeed = 24f;

    [Tooltip(
        "Tầm bay của AK và Pistol, đơn vị Unity.\n" +
        "Shotgun sử dụng tầm bay riêng ở phía dưới."
    )]
    [Min(0.1f)]
    [SerializeField]
    private float projectileRange = 24f;

    [Tooltip(
        "Bán kính SphereCast kiểm tra va chạm, đơn vị Unity.\n" +
        "Không phải kích thước hình ảnh đạn.\n" +
        "Muốn làm hình đạn nhỏ hơn, chỉnh Scale " +
        "của Visual bên trong Projectile Prefab."
    )]
    [Min(0.005f)]
    [SerializeField]
    private float projectileCollisionRadius = 0.045f;

    [Tooltip(
        "Những Layer mà Projectile có thể va chạm.\n" +
        "Nên bao gồm Enemy và Obstacle.\n" +
        "Collider của Player được bỏ qua."
    )]
    [SerializeField]
    private LayerMask projectileHitLayers = ~0;

    [Header("7. Shotgun — Random Spread")]

    [Tooltip(
        "Số viên đạn được tạo ra mỗi lần Shotgun bắn.\n" +
        "Giá trị đề xuất: 4.\n" +
        "Mỗi viên có hướng tỏa ngẫu nhiên riêng."
    )]
    [Range(1, 20)]
    [SerializeField]
    private int shotgunPelletCount = 4;

    [Tooltip(
        "Tổng góc tỏa của Shotgun, tính bằng độ.\n" +
        "Ví dụ 24 độ: mỗi viên chọn góc ngẫu nhiên " +
        "trong khoảng -12 đến +12 độ so với hướng chuột.\n" +
        "Các viên KHÔNG còn được chia đều."
    )]
    [Range(0f, 90f)]
    [SerializeField]
    private float shotgunSpreadAngle = 24f;

    [Tooltip(
        "Tầm bay riêng của Shotgun, đơn vị Unity.\n" +
        "Giá trị đề xuất: 12.\n" +
        "Ngắn hơn AK và Pistol, không ảnh hưởng " +
        "đến Projectile Range chung."
    )]
    [Min(0.1f)]
    [SerializeField]
    private float shotgunProjectileRange = 12f;

    [Header("8. Hiệu ứng")]

    [Tooltip(
        "Bật/tắt Muzzle Flash Prefab.\n" +
        "Animation và góc xoay Fire được xử lý " +
        "bởi Prefab và dữ liệu F7 đã lưu."
    )]
    [SerializeField]
    private bool enableMuzzleFlash = true;

    [Header("9. Debug")]

    [Tooltip("In tên Collider khi Projectile va chạm.")]
    [SerializeField]
    private bool logProjectileHits = false;

    private bool pendingShot;
    private WeaponType pendingWeaponType;
    private string pendingDirection;
    private Vector3 pendingAimDirection;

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
        {
            gameplayCamera = Camera.main;
        }
    }

    private void Update()
    {
        pendingShot = false;

        if (!enableMouseAttack ||
            !playerMovement ||
            !playerMovement.isActiveAndEnabled ||
            !weaponVisual ||
            !weaponVisual.isActiveAndEnabled ||
            !weaponVisual.gameObject.activeInHierarchy ||
            weaponVisual.IsPoseEditing ||
            Mouse.current == null)
        {
            return;
        }

        WeaponData weapon =
            weaponVisual.EquippedWeapon;

        if (!weapon)
            return;

        bool automatic =
            weapon.weaponType == WeaponType.Rifle;

        bool wantsAttack = automatic
            ? Mouse.current.leftButton.isPressed
            : Mouse.current.leftButton.wasPressedThisFrame;

        if (!wantsAttack)
            return;

        // Giữ nguyên Fire Rate và Shoot Animation.
        if (!weaponVisual.TryPlayAttackAnimation())
            return;

        // Bat chỉ dùng Attack Animation.
        if (weapon.weaponType == WeaponType.Melee)
            return;

        pendingShot = true;
        pendingWeaponType = weapon.weaponType;
        pendingDirection = playerMovement.FacingDirection;

        pendingAimDirection =
            playerMovement.AimDirectionWorldXZ;
    }

    private void LateUpdate()
    {
        if (!pendingShot)
            return;

        pendingShot = false;

        if (!weaponVisual ||
            !weaponVisual.gameObject.activeInHierarchy)
        {
            return;
        }

        Transform muzzle =
            weaponVisual.MuzzlePoint;

        if (!muzzle ||
            !muzzle.gameObject.activeInHierarchy)
        {
            return;
        }

        Vector3 aim = pendingAimDirection;
        aim.y = 0f;

        if (aim.sqrMagnitude < 0.000001f)
            return;

        aim.Normalize();

        SpriteRenderer weaponRenderer =
            weaponVisual.GetComponent<SpriteRenderer>();

        int sortingLayer = weaponRenderer
            ? weaponRenderer.sortingLayerID
            : 0;

        int sortingOrder = weaponRenderer
            ? weaponRenderer.sortingOrder + 5
            : 100;

        ZimboProjectile projectilePrefab =
            GetProjectilePrefab(pendingWeaponType);

        if (ShouldSpawnProjectiles(pendingWeaponType))
        {
            if (projectilePrefab)
            {
                if (pendingWeaponType ==
                    WeaponType.Shotgun)
                {
                    SpawnShotgun(
                        projectilePrefab,
                        muzzle.position,
                        aim,
                        sortingLayer,
                        sortingOrder
                    );
                }
                else
                {
                    SpawnProjectile(
                        projectilePrefab,
                        muzzle.position,
                        aim,
                        projectileRange,
                        sortingLayer,
                        sortingOrder
                    );
                }
            }
            else
            {
                Debug.LogWarning(
                    "[Zimbo Combat] Chưa gán Projectile Prefab " +
                    "cho " + pendingWeaponType,
                    this
                );
            }
        }

        if (!enableMuzzleFlash)
            return;

        ZimboMuzzleFlash flashPrefab =
            GetFlashPrefab(pendingDirection);

        if (!flashPrefab)
        {
            Debug.LogWarning(
                "[Zimbo Combat] Thiếu Muzzle Flash Prefab: " +
                pendingDirection,
                this
            );

            return;
        }

        // Fire đi theo MuzzlePoint.
        // Góc xoay lấy từ hệ thống F7 đã lưu.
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

    // ===========================================
    // SHOTGUN: TỎA NGẪU NHIÊN
    // ===========================================

    private void SpawnShotgun(
        ZimboProjectile prefab,
        Vector3 origin,
        Vector3 aim,
        int sortingLayer,
        int sortingOrder)
    {
        int count = Mathf.Max(
            1,
            shotgunPelletCount
        );

        float halfSpread =
            shotgunSpreadAngle * 0.5f;

        for (int i = 0; i < count; i++)
        {
            // Mỗi viên được tạo một góc ngẫu nhiên.
            // Không dùng Lerp chia đều như bản cũ.
            float randomAngle = Random.Range(
                -halfSpread,
                halfSpread
            );

            // Chỉ xoay quanh trục Y vì game
            // đang dùng mặt phẳng di chuyển XZ.
            Vector3 randomDirection =
                Quaternion.AngleAxis(
                    randomAngle,
                    Vector3.up
                ) * aim;

            randomDirection.y = 0f;
            randomDirection.Normalize();

            SpawnProjectile(
                prefab,
                origin,
                randomDirection,
                shotgunProjectileRange,
                sortingLayer,
                sortingOrder
            );
        }
    }

    // ===========================================
    // SPAWN PROJECTILE
    // ===========================================

    private void SpawnProjectile(
        ZimboProjectile prefab,
        Vector3 origin,
        Vector3 direction,
        float range,
        int sortingLayer,
        int sortingOrder)
    {
        // Projectile là object độc lập,
        // không di chuyển theo Player sau khi bắn.
        ZimboProjectile projectile = Instantiate(
            prefab,
            origin,
            Quaternion.identity
        );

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
