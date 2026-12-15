
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Điều khiển từng viên đạn được tạo bởi Weapon Combat.
///
/// Chức năng:
/// 1. Đạn bay theo mặt phẳng XZ.
/// 2. Hiển thị Sprite theo hướng bay và Camera.
/// 3. Dò Collider thật bằng SphereCast.
/// 4. Gây Damage, Knockback, Death Variant theo WD.
/// 5. Kích hoạt Bullet Impact khi trúng vật cản.
/// 6. Phát lá khi đi xuyên qua Trigger của bụi cỏ.
///
/// Bụi cỏ có ZimboGrassBulletPassThrough
/// không làm viên đạn bị hủy.
///
/// Không xử lý Reload hoặc Fire Rate ở đây.
/// </summary>
public class ZimboProjectile : MonoBehaviour
{
    // ==========================================
    // 1. VISUAL REFERENCES
    // ==========================================

    [Header("1. Prefab Visual")]

    [Tooltip(
        "Transform chứa hình ảnh viên đạn.\n\n" +
        "Chỉ Visual Root xoay theo Camera.\n" +
        "Không xoay toàn bộ Projectile vì có thể " +
        "ảnh hưởng LightAnchor và các object con khác."
    )]
    [SerializeField]
    private Transform visualRoot;

    [Tooltip(
        "SpriteRenderer hiển thị hình viên đạn.\n\n" +
        "Nếu bỏ trống, script tự tìm trong các object con.\n" +
        "Prefab Projectile phải có Sprite hợp lệ."
    )]
    [SerializeField]
    private SpriteRenderer spriteRenderer;

    // ==========================================
    // 2. DIRECTION / BILLBOARD
    // ==========================================

    [Header("2. Direction / Billboard")]

    [Tooltip(
        "Cho hình viên đạn luôn hướng về Gameplay Camera.\n\n" +
        "ON: Phù hợp phong cách 2.5D của Zimbo.exe.\n" +
        "OFF: Giữ hướng Visual theo Transform.\n\n" +
        "Chỉ ảnh hưởng hình ảnh, không thay đổi đường bay."
    )]
    [SerializeField]
    private bool billboardToCamera = true;

    [Tooltip(
        "Cho Sprite viên đạn xoay theo hướng chuyển động " +
        "trên màn hình.\n\n" +
        "ON: Đầu đạn hướng về phía nó đang bay.\n" +
        "OFF: Sprite giữ góc quay ban đầu."
    )]
    [SerializeField]
    private bool rotateToTravelDirection = true;

    [Tooltip(
        "Góc xoay bù của Sprite, tính bằng độ.\n\n" +
        "0 = Không bù.\n" +
        "90 = Xoay thêm 90 độ.\n" +
        "-90 = Xoay ngược 90 độ.\n\n" +
        "Chỉnh khi đầu Sprite không khớp với hướng bay."
    )]
    [SerializeField]
    private float headingOffsetDegrees = 0f;

    // ==========================================
    // 3. FALLBACK DAMAGE
    // ==========================================

    [Header("3. Fallback Damage")]

    [Tooltip(
        "Sát thương dự phòng của Projectile.\n\n" +
        "CHỈ dùng khi không được cấu hình từ WeaponData.\n\n" +
        "AK, Pistol và Shotgun bắn từ ZimboWeaponCombat " +
        "sử dụng Projectile Damage trong WD."
    )]
    [Min(0f)]
    [SerializeField]
    private float damage = 20f;

    // ==========================================
    // 4. BULLET IMPACT
    // ==========================================

    [Header("4. Bullet Impact")]

    [Tooltip(
        "Bật hoặc tắt hiệu ứng va chạm khi viên đạn " +
        "trúng một Collider chặn đạn.\n\n" +
        "ON: Gọi ZimboImpactEffects.PlayImpact.\n" +
        "OFF: Không phát Particle Impact.\n\n" +
        "Không ảnh hưởng đến Damage hoặc Knockback.\n" +
        "Bật/tắt từng loại bề mặt trong ZimboImpactManager."
    )]
    [SerializeField]
    private bool spawnImpactEffect = true;

    // ==========================================
    // 5. GRASS INTERACTION
    // ==========================================

    [Header("5. Grass Interaction")]

    [Tooltip(
        "Bật hiệu ứng lá bay khi đạn xuyên qua bụi cỏ.\n\n" +
        "ON: Dò các vùng Grass Trigger trên đường bay.\n" +
        "OFF: Không dò và không tạo hiệu ứng lá.\n\n" +
        "Chức năng này độc lập với Bullet Impact.\n" +
        "Phải bật trên từng Prefab đạn AK/Pistol/Shotgun."
    )]
    [SerializeField]
    private bool enableGrassInteraction = true;

    [Tooltip(
        "Bán kính phát hiện bụi cỏ, tính bằng Unity unit.\n\n" +
        "0.1 = Phải đi khá sát lá cỏ.\n" +
        "0.28 = Giá trị thử nghiệm.\n" +
        "0.5 = Dễ kích hoạt khi bay gần bụi cỏ.\n\n" +
        "KHÔNG thay đổi bán kính va chạm thật của đạn.\n" +
        "Nếu AK không kích hoạt lá, thử 0.35 - 0.45."
    )]
    [Min(0.01f)]
    [SerializeField]
    private float grassDetectionRadius = 0.28f;

    [Tooltip(
        "Các Layer chứa vùng BoxCollider Trigger " +
        "của bụi cỏ trang trí.\n\n" +
        "Everything = Dò tất cả Layer.\n" +
        "Nên tạo Layer riêng như GrassBush nếu Scene lớn.\n\n" +
        "Layer này ĐỘC LẬP với Projectile Hit Layers " +
        "trong ZimboWeaponCombat.\n\n" +
        "Nếu chọn sai Layer, AK/Pistol/Shotgun sẽ không " +
        "nhận diện được Trigger bụi cỏ."
    )]
    [SerializeField]
    private LayerMask grassTriggerLayers = ~0;

    [Tooltip(
        "In tên bụi cỏ mà viên đạn đi qua vào Console.\n\n" +
        "Dùng để kiểm tra AK không phát Leaf FX.\n" +
        "Khi hoạt động ổn định, nên tắt để tránh spam Log."
    )]
    [SerializeField]
    private bool logGrassInteractions = false;

    // ==========================================
    // 6. RUNTIME DATA
    // ==========================================

    // Mỗi viên đạn chỉ tạo một đợt lá cho
    // mỗi bụi cỏ, dù có nhiều frame overlap.
    private readonly HashSet<int> touchedGrass = new();

    // Bộ nhớ tạm sử dụng lại cho truy vấn Grass.
    // Tránh cấp phát mảng mới mỗi frame.
    private readonly Collider[] grassBuffer =
        new Collider[96];

    private Camera gameplayCamera;

    // Hướng bay trong thế giới XZ.
    private Vector3 moveDirection;

    // Các giá trị nhận từ ZimboWeaponCombat.
    private float speed;
    private float maxDistance;
    private float traveledDistance;
    private float collisionRadius;

    // Layer cho va chạm thật của viên đạn.
    // Được truyền từ Projectile Hit Layers của Combat.
    private LayerMask hitLayers;

    // Root của Player đã bắn viên đạn này.
    // Dùng để bỏ qua va chạm với chính Player.
    private Transform shooterRoot;

    private Quaternion initialVisualLocalRotation;

    private bool initialized;
    private bool logHits;

    // Các thông số Damage được chụp từ WD
    // tại thời điểm viên đạn được tạo.
    private float impactDamage;
    private float impactKnockbackForce;

    private ZimboDeathVariant impactDeathVariant =
        ZimboDeathVariant.Auto;

    // ==========================================
    // 7. INITIALIZATION
    // ==========================================

    private void Awake()
    {
        // Tìm SpriteRenderer nếu chưa gán.
        if (!spriteRenderer)
        {
            spriteRenderer =
                GetComponentInChildren<SpriteRenderer>(true);
        }

        if (!visualRoot && spriteRenderer)
            visualRoot = spriteRenderer.transform;

        initialVisualLocalRotation = visualRoot
            ? visualRoot.localRotation
            : Quaternion.identity;

        // Giá trị dự phòng khi Projectile không
        // được tạo bởi Weapon Combat.
        impactDamage = damage;
        impactKnockbackForce = 0f;
    }

    /// <summary>
    /// Nhận các chỉ số sát thương từ WeaponData.
    ///
    /// Được ZimboWeaponCombat gọi trước Initialize().
    /// Không thay đổi các giá trị này khi đạn đang bay.
    /// </summary>
    public void ConfigureWeaponImpact(WeaponData weapon)
    {
        ConfigureWeaponImpactCore(weapon);
    }

    /// <summary>
    /// Nhân sát thương (thẻ nâng cấp). Gọi sau ConfigureWeaponImpact.
    /// </summary>
    public void ScaleDamage(float multiplier)
    {
        impactDamage *= Mathf.Max(0f, multiplier);
    }

    /// <summary>
    /// Server: gọi khi đạn trúng Zimbo (thẻ Incendiary Rounds dùng để gây cháy).
    /// </summary>
    public System.Action<ZimboEnemyHealth, float> EnemyHitCallback { get; set; }

    private void ConfigureWeaponImpactCore(WeaponData weapon)
    {
        if (!weapon)
            return;

        impactDamage =
            Mathf.Max(0f, weapon.projectileDamage);

        impactKnockbackForce =
            Mathf.Max(0f, weapon.knockbackForce);

        impactDeathVariant =
            weapon.ResolveDeathVariant();

        // Đạn chùm (Shotgun): gần thì mạnh hơn, xa thì yếu dần.
        pelletFalloff = weapon.projectilesPerShot > 1;
    }

    // Sát thương theo khoảng cách cho đạn chùm: x1.4 sát nòng → x0.6 cuối tầm.
    private bool pelletFalloff;

    private float DamageAtDistance()
    {
        if (!pelletFalloff || maxDistance <= 0.01f)
            return impactDamage;

        float t = Mathf.Clamp01(traveledDistance / maxDistance);
        return impactDamage * Mathf.Lerp(1.4f, 0.6f, t * t);
    }

    /// <summary>
    /// Khởi tạo đường bay sau khi Instantiate Projectile.
    ///
    /// direction      : Hướng đạn theo XZ.
    /// moveSpeed      : Tốc độ đạn, Unity unit/giây.
    /// range          : Tầm bay tối đa.
    /// radius         : Bán kính va chạm thật.
    /// collisionMask  : Layer vật cản thật của đạn.
    /// owner          : Player bắn viên đạn.
    /// camera         : Camera dùng để billboard Sprite.
    /// sortingLayer   : Sorting Layer hình ảnh.
    /// sortingOrder   : Sorting Order hình ảnh.
    /// enableHitLogs  : Bật Log trúng đạn.
    /// </summary>
    public void Initialize(
        Vector3 direction,
        float moveSpeed,
        float range,
        float radius,
        LayerMask collisionMask,
        Transform owner,
        Camera camera,
        int sortingLayer,
        int sortingOrder,
        bool enableHitLogs)
    {
        if (!spriteRenderer || !spriteRenderer.sprite)
        {
            Debug.LogError(
                "[Zimbo Projectile] Thiếu SpriteRenderer " +
                "hoặc Sprite của viên đạn.",
                this
            );

            Destroy(gameObject);
            return;
        }

        // Đạn bay trên XZ, không tự đổi độ cao Y.
        moveDirection = direction;
        moveDirection.y = 0f;

        if (moveDirection.sqrMagnitude < 0.000001f)
        {
            Destroy(gameObject);
            return;
        }

        moveDirection.Normalize();

        speed = Mathf.Max(0.1f, moveSpeed);
        maxDistance = Mathf.Max(0.1f, range);

        collisionRadius =
            Mathf.Max(0.005f, radius);

        hitLayers = collisionMask;

        shooterRoot =
            owner ? owner.root : null;

        gameplayCamera = camera;
        logHits = enableHitLogs;

        spriteRenderer.sortingLayerID = 0;
        spriteRenderer.sortingOrder = 0;

        traveledDistance = 0f;
        touchedGrass.Clear();

        initialized = true;

        UpdateVisualOrientation();
    }

    // ==========================================
    // 8. PROJECTILE UPDATE
    // ==========================================

    private void Update()
    {
        if (!initialized)
            return;

        // Đạn biến mất khi hết tầm bay.
        float remaining =
            maxDistance - traveledDistance;

        if (remaining <= 0f)
        {
            Destroy(gameObject);
            return;
        }

        // Tính quãng đường đi trong frame.
        // Dùng Cast theo đoạn bay để hạn chế
        // xuyên qua vật cản khi FPS thấp.
        float step = Mathf.Min(
            speed * Time.deltaTime,
            remaining
        );

        if (step <= 0f)
            return;

        // ----------------------------------
        // BƯỚC 1: VẬT CẢN THẬT
        // ----------------------------------

        bool hasSolidHit = TryFindSolidHit(
            step,
            out RaycastHit hit
        );

        // ----------------------------------
        // BƯỚC 2: BỤI CỎ KHÔNG CHẶN ĐẠN
        // ----------------------------------

        if (enableGrassInteraction)
        {
            // Nếu sắp trúng tường, chỉ quét cỏ
            // tới vị trí tường, không quét phía sau.
            float scanDistance = hasSolidHit
                ? Mathf.Clamp(hit.distance, 0f, step)
                : step;

            ScanGrassOnPath(scanDistance);
        }

        // ----------------------------------
        // BƯỚC 2B: PVP (FRIENDLY FIRE BẬT)
        // ----------------------------------

        if (TryHitPvpTarget(
                hasSolidHit ? hit.distance : step))
        {
            Destroy(gameObject);
            return;
        }

        // ----------------------------------
        // BƯỚC 3: XỬ LÝ VA CHẠM
        // ----------------------------------

        if (hasSolidHit)
        {
            if (logHits)
            {
                Debug.Log(
                    "[Zimbo Projectile] Hit: " +
                    hit.collider.name,
                    hit.collider
                );
            }

            // Dò Zimbo trên Collider hoặc Parent.
            ZimboEnemyHealth health =
                hit.collider.GetComponentInParent<
                    ZimboEnemyHealth>();

            // Hiệu ứng chỉ là hình ảnh,
            // không thay đổi Damage của Projectile.
            if (spawnImpactEffect)
            {
                ZimboImpactEffects.PlayImpact(
                    hit,
                    health != null
                );
            }

            if (health)
            {
                bool wasAlive = !health.IsDead;
                float dealt = DamageAtDistance();

                health.TakeDamage(
                    dealt,
                    moveDirection,
                    impactKnockbackForce,
                    impactDeathVariant
                );

                if (wasAlive)
                    EnemyHitCallback?.Invoke(health, dealt);
            }
            else
            {
                // Thùng/hộp phá được. Chỉ có tác dụng khi
                // đang chạy Server Online; Offline bỏ qua.
                ZimboLootContainer container =
                    hit.collider.GetComponentInParent<
                        ZimboLootContainer>();

                if (container)
                {
                    container.ApplyDamageServer(
                        impactDamage,
                        shooterRoot
                            ? shooterRoot.position
                            : hit.point
                    );
                }
                else
                {
                    ZimboVendingMachine machine =
                        hit.collider.GetComponentInParent<ZimboVendingMachine>();

                    if (machine && ZimboOnlineVendingStore.Instance)
                        ZimboOnlineVendingStore.Instance.DamageMachineServer(machine, impactDamage);
                }
            }

            // Vật cản thật sẽ tiêu hủy viên đạn.
            Destroy(gameObject);
            return;
        }

        // ----------------------------------
        // BƯỚC 4: TIẾP TỤC BAY
        // ----------------------------------

        transform.position += moveDirection * step;
        traveledDistance += step;

        UpdateVisualOrientation();

        if (traveledDistance >= maxDistance)
            Destroy(gameObject);
    }

    // ==========================================
    // 9. SOLID COLLISION DETECTION
    // ==========================================

    /// <summary>
    /// Dùng SphereCastAll tìm vật cản gần nhất.
    ///
    /// Chỉ bỏ qua:
    /// - Collider thuộc Player bắn đạn.
    /// - Trigger có ZimboGrassBulletPassThrough.
    ///
    /// Zimbo, tường, đá và các Collider đặc khác
    /// vẫn chặn đạn như trước.
    /// </summary>
    private bool TryFindSolidHit(
        float distance,
        out RaycastHit closestHit)
    {
        closestHit = default;

        RaycastHit[] hits = Physics.SphereCastAll(
            transform.position,
            collisionRadius,
            moveDirection,
            distance,
            hitLayers,
            QueryTriggerInteraction.Collide
        );

        bool found = false;
        float closestDistance = float.MaxValue;

        foreach (RaycastHit hit in hits)
        {
            Collider collider = hit.collider;

            if (!collider)
                continue;

            // Không bắn trúng chính Player.
            if (IsFromShooter(collider))
                continue;

            // Player khác không chặn đạn: trúng PvP được tính riêng
            // ở TryHitPvpTarget (chỉ khi Friendly Fire bật).
            if (collider.GetComponentInParent<ZimboOnlinePlayerHealth>())
                continue;

            // Trigger được đánh dấu là bụi cỏ
            // không được làm viên đạn biến mất.
            if (GetGrassMarker(collider))
                continue;

            // Chỉ lấy vật cản gần nhất.
            if (hit.distance < closestDistance)
            {
                closestDistance = hit.distance;
                closestHit = hit;
                found = true;
            }
        }

        return found;
    }

    // ==========================================
    // 10. GRASS PASS-THROUGH DETECTION
    // ==========================================

    /// <summary>
    /// Dò bụi cỏ bằng một truy vấn RIÊNG.
    ///
    /// Không phụ thuộc Projectile Hit Layers.
    /// Điều này giúp AK/Pistol/Shotgun phát hiện
    /// bụi cỏ ngay cả khi layer của cỏ không nằm
    /// trong collisionMask của đạn.
    ///
    /// OverlapCapsule cũng phát hiện trường hợp
    /// đạn bắt đầu khi đang ở trong Trigger.
    /// </summary>
    private void ScanGrassOnPath(float distance)
    {
        Vector3 start = transform.position;

        Vector3 end =
            start + moveDirection * distance;

        float radius = Mathf.Max(
            collisionRadius,
            grassDetectionRadius
        );

        // NonAlloc sử dụng mảng có sẵn.
        // Không tạo mảng Collider mới mỗi frame.
        int count = Physics.OverlapCapsuleNonAlloc(
            start,
            end,
            radius,
            grassBuffer,
            grassTriggerLayers,
            QueryTriggerInteraction.Collide
        );

        for (int i = 0; i < count; i++)
        {
            Collider collider = grassBuffer[i];

            if (!collider)
                continue;

            if (IsFromShooter(collider))
                continue;

            // Chỉ xử lý Trigger có component
            // ZimboGrassBulletPassThrough.
            ZimboGrassBulletPassThrough grass =
                GetGrassMarker(collider);

            if (!grass || !grass.isActiveAndEnabled)
                continue;

            int id = grass.GetInstanceID();

            // Một viên đạn chỉ kích hoạt mỗi
            // bụi cỏ một lần, kể cả khi ở trong
            // vùng Trigger nhiều frame liên tiếp.
            if (!touchedGrass.Add(id))
                continue;

            // Tính vị trí gần tâm bụi cỏ nhất
            // nằm trên đoạn đường đạn.
            Vector3 center = collider.bounds.center;

            float along = Vector3.Dot(
                center - start,
                moveDirection
            );

            along = Mathf.Clamp(
                along,
                0f,
                distance
            );

            Vector3 effectPosition =
                start + moveDirection * along;

            // Phát lá nhưng KHÔNG Destroy đạn,
            // KHÔNG giảm Damage và KHÔNG đổi Range.
            grass.OnBulletPassed(
                effectPosition,
                moveDirection
            );

            if (logGrassInteractions)
            {
                Debug.Log(
                    "[Zimbo Projectile] Grass: " +
                    grass.name +
                    " | Projectile: " + name,
                    grass
                );
            }
        }
    }

    // ==========================================
    // 11. COLLIDER HELPERS
    // ==========================================

    /// <summary>
    /// Kiểm tra Collider có thuộc Player bắn
    /// viên đạn hiện tại hay không.
    /// </summary>
    private bool IsFromShooter(Collider collider)
    {
        return shooterRoot &&
            collider.transform.IsChildOf(shooterRoot);
    }

    private static readonly List<ZimboOnlinePlayerHealth> pvpTargets =
        new List<ZimboOnlinePlayerHealth>();

    /// <summary>
    /// PvP (chỉ Server, Friendly Fire bật): đạn trúng Player khác nếu
    /// đường bay trên mặt phẳng XZ đi qua thân Player, trước vật cản.
    /// Không dùng Collider nên không lệch theo độ cao nòng súng.
    /// </summary>
    private bool TryHitPvpTarget(float distance)
    {
        Unity.Netcode.NetworkObject shooter = shooterRoot
            ? shooterRoot.GetComponent<Unity.Netcode.NetworkObject>()
            : null;

        if (!shooter || !shooter.IsSpawned)
            return false;

        ZimboOnlinePlayerHealth.CopyPvpTargets(
            pvpTargets,
            shooter.OwnerClientId
        );

        Vector2 origin = new Vector2(transform.position.x, transform.position.z);
        Vector2 direction = new Vector2(moveDirection.x, moveDirection.z).normalized;
        float radius = ZimboOnlinePlayerHealth.PvpBodyRadius + collisionRadius;

        ZimboOnlinePlayerHealth best = null;
        float bestDistance = float.MaxValue;

        foreach (ZimboOnlinePlayerHealth target in pvpTargets)
        {
            Vector2 center = new Vector2(
                target.transform.position.x,
                target.transform.position.z
            );

            Vector2 toCenter = center - origin;
            float along = Vector2.Dot(toCenter, direction);
            float side = Mathf.Abs(
                direction.x * toCenter.y - direction.y * toCenter.x
            );

            if (side > radius)
                continue;

            float enter = along - Mathf.Sqrt(radius * radius - side * side);

            // Đã đi qua Player này, hoặc chưa tới trong bước này.
            if (along + radius < 0f || enter > distance)
                continue;

            enter = Mathf.Max(0f, enter);

            if (enter < bestDistance)
            {
                bestDistance = enter;
                best = target;
            }
        }

        if (!best)
            return false;

        Vector3 point = transform.position + moveDirection * bestDistance;

        best.TakePvpDamageServer(
            DamageAtDistance(),
            point,
            shooter.OwnerClientId
        );

        return true;
    }

    /// <summary>
    /// Trả về marker bụi cỏ chỉ khi Collider
    /// là Trigger và có component phù hợp.
    ///
    /// Marker có thể nằm ngay trên Collider
    /// hoặc trên GameObject cha.
    /// </summary>
    private static ZimboGrassBulletPassThrough
        GetGrassMarker(Collider collider)
    {
        if (!collider || !collider.isTrigger)
            return null;

        return collider.GetComponentInParent<
            ZimboGrassBulletPassThrough>();
    }

    // ==========================================
    // 12. PROJECTILE VISUAL
    // ==========================================

    /// <summary>
    /// Hiển thị Sprite viên đạn đúng hướng
    /// trên màn hình theo Gameplay Camera.
    ///
    /// Chỉ xoay VisualRoot, không xoay
    /// Projectile root hoặc LightAnchor.
    /// </summary>
    private void UpdateVisualOrientation()
    {
        if (!visualRoot || !billboardToCamera)
            return;

        if (!gameplayCamera)
            gameplayCamera = Camera.main;

        if (!gameplayCamera)
            return;

        float screenAngle = 0f;

        if (rotateToTravelDirection)
        {
            Vector3 cameraRight =
                gameplayCamera.transform.right;

            Vector3 cameraUp =
                gameplayCamera.transform.up;

            // Chiếu hướng bay vào không gian Camera
            // để xác định góc hiển thị trên màn hình.
            float x = Vector3.Dot(
                moveDirection,
                cameraRight
            );

            float y = Vector3.Dot(
                moveDirection,
                cameraUp
            );

            screenAngle =
                Mathf.Atan2(y, x) * Mathf.Rad2Deg;
        }

        visualRoot.rotation =
            gameplayCamera.transform.rotation *
            Quaternion.Euler(
                0f,
                0f,
                screenAngle + headingOffsetDegrees
            ) *
            initialVisualLocalRotation;
    }

    // ==========================================
    // 13. INSPECTOR VALIDATION
    // ==========================================

    private void OnValidate()
    {
        // Không cho bán kính Grass bằng 0.
        grassDetectionRadius =
            Mathf.Max(0.01f, grassDetectionRadius);

        damage = Mathf.Max(0f, damage);
    }
}
