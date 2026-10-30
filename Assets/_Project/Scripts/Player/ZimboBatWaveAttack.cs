
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// BAT WAVE ATTACK - TIMING / POSITION / PIXEL SCALE
///
/// - Quan sát animation Attack được Combat chấp nhận.
/// - Đợi Attack Start Delay trước khi tạo sóng.
/// - Sóng mở rộng từ Min Range đến Max Range.
/// - Damage được kiểm tra theo vùng cung đang lan.
/// - Có thể tinh chỉnh delay damage riêng.
/// - Pixel tự lấy PPU từ Sprite của vũ khí.
/// - Căn vị trí theo Player / Weapon / Transform riêng.
/// - Dùng ZimboImpactEffects khi đánh trúng.
///
/// Phải tắt Enable Melee Hits cũ trên ZimboWeaponCombat
/// để tránh gây damage hai lần.
///
/// Script không thay đổi AK, Reload hoặc WeaponData.
/// </summary>
[DisallowMultipleComponent]
[DefaultExecutionOrder(1300)]
public class ZimboBatWaveAttack : MonoBehaviour
{
    public enum WaveOriginMode
    {
        Player,
        Weapon,
        CustomTransform
    }

    [Header("1. References")]

    [Tooltip(
        "Component điều khiển animation và vũ khí.\n" +
        "Để trống: tự tìm trên Weapon."
    )]
    [SerializeField]
    private WeaponVisualDirection weaponVisual;

    [Tooltip(
        "Component Player Movement để đọc hướng ngắm XZ.\n" +
        "Để trống: tự tìm trong Parent."
    )]
    [SerializeField]
    private ZimboPlayerMovement playerMovement;

    [Tooltip(
        "Prefab Mesh hình cung pixel.\n\n" +
        "Color Over Lifetime và Material được chỉnh " +
        "trực tiếp trong PF_BatArcWave.\n" +
        "Script này chỉ tạo instance và điều khiển sóng."
    )]
    [SerializeField]
    private ZimboBatArcWaveVisual wavePrefab;

    [Header("2. Animation / Damage Timing")]

    [Tooltip(
        "THỜI GIAN CHỜ sau khi animation Attack được chấp nhận.\n\n" +
        "0 = Phát sóng ngay.\n" +
        "0.08 = Chờ 80 ms.\n" +
        "0.12 = Chờ 120 ms.\n" +
        "0.2 = Chờ 200 ms.\n\n" +
        "CẢ HIỆU ỨNG VÀ VÙNG DAMAGE cùng bắt đầu " +
        "sau khoảng delay này.\n\n" +
        "Chỉnh để khớp frame Bat thực sự vung tới mục tiêu."
    )]
    [Range(0f, 1f)]
    [SerializeField]
    private float attackStartDelay = 0.08f;

    [Tooltip(
        "DELAY DAMAGE BỔ SUNG sau khi vệt sóng xuất hiện.\n\n" +
        "0 = Damage đi cùng vệt sóng, KHUYẾN NGHỊ.\n" +
        "0.03 = Damage muộn hơn sóng 30 ms.\n" +
        "0.08 = Damage muộn hơn 80 ms.\n\n" +
        "Nếu tăng thông số này, sóng damage sẽ đi sau " +
        "vệt hình ảnh, có thể tạo cảm giác lệch.\n" +
        "Dùng Attack Start Delay để đồng bộ cả hai."
    )]
    [Range(0f, 0.4f)]
    [SerializeField]
    private float additionalDamageDelay = 0f;

    [Tooltip(
        "Thời gian sóng lan từ Min Range đến Max Range.\n\n" +
        "0.12 = Sóng nhanh.\n" +
        "0.22 = Mức vừa.\n" +
        "0.4 = Sóng chậm.\n\n" +
        "Mục tiêu xa nhận damage muộn hơn mục tiêu gần."
    )]
    [Range(0.05f, 1f)]
    [SerializeField]
    private float travelTime = 0.22f;

    [Header("3. Attack Area - XZ")]

    [Tooltip(
        "Bán kính GẦN NHẤT từ tâm sóng.\n\n" +
        "Mục tiêu gần hơn Min Range không trúng.\n" +
        "Tính từ Origin sau khi áp dụng Position Offset."
    )]
    [Min(0f)]
    [SerializeField]
    private float minRange = 0.25f;

    [Tooltip(
        "Bán kính XA NHẤT mà sóng có thể đi tới.\n\n" +
        "1.2 = Tầm ngắn.\n" +
        "1.6 = Tầm vừa.\n" +
        "2 = Tầm xa.\n\n" +
        "Không phụ thuộc WD_Bat.meleeRange cũ."
    )]
    [Min(0.05f)]
    [SerializeField]
    private float maxRange = 1.6f;

    [Tooltip(
        "Góc mở toàn bộ vùng hình quạt.\n\n" +
        "60 = Quạt hẹp.\n" +
        "110 = Quạt vừa.\n" +
        "180 = Nửa vòng tròn phía trước.\n\n" +
        "Cả Mesh và vùng Damage dùng chung góc này."
    )]
    [Range(5f, 180f)]
    [SerializeField]
    private float arcAngle = 110f;

    [Tooltip(
        "Độ dày của vệt cung.\n\n" +
        "0.08 = Mỏng.\n" +
        "0.18 = Vừa.\n" +
        "0.3 = Dày.\n\n" +
        "Cũng dùng để xác định vùng sóng vừa đi qua."
    )]
    [Range(0.03f, 0.6f)]
    [SerializeField]
    private float waveWidth = 0.18f;

    [Header("4. Position / Weapon Alignment")]

    [Tooltip(
        "Nơi lấy tâm ban đầu của sóng.\n\n" +
        "Player: Từ Transform Player, ổn định.\n" +
        "Weapon: Từ Transform của vũ khí, " +
        "thuận tiện để canh với Bat.\n" +
        "CustomTransform: Từ một điểm tùy chỉnh.\n\n" +
        "Tâm vùng DAMAGE cũng dùng vị trí này."
    )]
    [SerializeField]
    private WaveOriginMode originMode =
        WaveOriginMode.Player;

    [Tooltip(
        "Transform tùy chỉnh khi Origin Mode = CustomTransform.\n\n" +
        "Ví dụ tạo một object BatWaveOrigin làm con " +
        "của Weapon, đặt tại vị trí đầu gậy.\n" +
        "Điểm đó có thể được canh trong Scene View."
    )]
    [SerializeField]
    private Transform customOrigin;

    [Tooltip(
        "OFFSET VỊ TRÍ của cả hiệu ứng và vùng đánh.\n\n" +
        "X = Sang phải/trái theo hướng ngắm.\n" +
        "Y = Lên/xuống theo trục Y thế giới.\n" +
        "Z = Tiến/lùi theo hướng ngắm.\n\n" +
        "Ví dụ (0.1, 0, 0.3): dịch sang phải " +
        "0.1 và tiến về trước 0.3 unit.\n\n" +
        "Đổi hướng ngắm thì offset tự xoay theo."
    )]
    [SerializeField]
    private Vector3 wavePositionOffset =
        Vector3.zero;

    [Tooltip(
        "Độ cao BỔ SUNG riêng cho hình ảnh sóng.\n\n" +
        "Được cộng vào Offset Y của vị trí gốc.\n" +
        "Không thay đổi khoảng cách Min/Max Damage.\n" +
        "Chỉnh nếu vệt cung bị thấp hoặc cao hơn Bat."
    )]
    [SerializeField]
    private float waveHeight = 0.52f;

    [Tooltip(
        "Độ cao tâm OverlapSphere dò Collider, " +
        "tính từ Origin đã áp dụng Position Offset.\n\n" +
        "Chỉnh để vùng kiểm tra giao với Collider Zimbo.\n" +
        "Không thay đổi chiều cao của Mesh sóng."
    )]
    [SerializeField]
    private float hitDetectionHeight = 0.5f;

    [Header("5. Pixel Scale / Resolution")]

    [Tooltip(
        "CÁCH CANH PIXEL CỦA VỆT SÓNG.\n\n" +
        "MatchSpritePPU: Dùng Pixels Per Unit của Sprite " +
        "vũ khí. Phù hợp mặc định với Zimbo.exe (16 PPU).\n\n" +
        "CameraScreenPixels: Căn đỉnh Mesh vào lưới " +
        "pixel của Game Camera. Hữu ích với camera góc nghiêng.\n\n" +
        "ManualWorldStep: Dùng Pixel Step trực tiếp.\n" +
        "None: Không làm tròn pixel."
    )]
    [SerializeField]
    private ZimboBatArcWaveVisual.PixelSnapMode
        pixelSnapMode =
            ZimboBatArcWaveVisual.PixelSnapMode.MatchSpritePPU;

    [Tooltip(
        "SpriteRenderer tham chiếu để tự lấy Pixels Per Unit.\n\n" +
        "Nếu không gán, script lấy SpriteRenderer " +
        "của Weapon đang trang bị.\n" +
        "Nếu không tìm được, sử dụng Fallback PPU."
    )]
    [SerializeField]
    private SpriteRenderer pixelReferenceRenderer;

    [Tooltip(
        "PPU dự phòng khi không đọc được Sprite.\n\n" +
        "Sprite Bat hiện tại trong Zimbo.exe dùng 16 PPU.\n" +
        "16 PPU tương đương 1 pixel = 0.0625 world unit."
    )]
    [Min(1f)]
    [SerializeField]
    private float fallbackPixelsPerUnit = 16f;

    [Tooltip(
        "Độ lớn bậc pixel, theo số pixel của Sprite.\n\n" +
        "1 = Mỗi bậc bằng 1 pixel gốc.\n" +
        "2 = Mỗi bậc bằng 2 pixel.\n" +
        "3 = Mỗi bậc bằng 3 pixel.\n\n" +
        "Dùng cho MatchSpritePPU."
    )]
    [Range(1, 8)]
    [SerializeField]
    private int spritePixelsPerStep = 1;

    [Tooltip(
        "Độ dài mỗi bậc pixel theo Unity Unit.\n\n" +
        "Chỉ dùng trong ManualWorldStep.\n" +
        "Ví dụ 0.0625 tương ứng 16 PPU."
    )]
    [Range(0.005f, 0.2f)]
    [SerializeField]
    private float pixelStep = 0.0625f;

    [Tooltip(
        "Số pixel màn hình gom thành một bậc.\n\n" +
        "1 = Căn theo pixel màn hình thực.\n" +
        "2 = Mỗi bậc 2 pixel.\n" +
        "4 = Mỗi bậc 4 pixel.\n\n" +
        "Dùng trong CameraScreenPixels."
    )]
    [Range(1, 16)]
    [SerializeField]
    private int screenPixelsPerStep = 2;

    [Tooltip(
        "Khi dùng CameraScreenPixels:\n" +
        "ON: Ước lượng cỡ một pixel Sprite tại " +
        "vị trí sóng rồi tự chọn độ lớn bậc.\n" +
        "OFF: Sử dụng Screen Pixels Per Step.\n\n" +
        "Với Perspective Camera, kết quả có thể " +
        "thay đổi theo khoảng cách tới Camera."
    )]
    [SerializeField]
    private bool autoScreenPixelScale = false;

    [Tooltip(
        "Số đoạn dựng Mesh trước khi Snap Pixel.\n\n" +
        "32 = Ít đỉnh hơn.\n" +
        "64 = Đường cong tương đối chi tiết.\n" +
        "96 = Nhiều đỉnh.\n\n" +
        "Số đoạn không phải số pixel."
    )]
    [Range(12, 128)]
    [SerializeField]
    private int arcSegments = 64;

    [Header("6. Hit / Damage")]

    [Tooltip(
        "Các Layer có thể bị sóng kiểm tra.\n\n" +
        "Nên chọn Enemy và các vật thể có " +
        "ZimboImpactSurface.\n" +
        "Không cần chọn Grass Trigger hoặc mặt đất."
    )]
    [SerializeField]
    private LayerMask hitLayers = ~0;

    [Tooltip(
        "Bật Damage khi sóng chạm Zimbo.\n" +
        "Sát thương, Knockback và Death Variant " +
        "lấy từ WeaponData đang dùng lúc đánh."
    )]
    [SerializeField]
    private bool enableWaveDamage = true;

    [Tooltip(
        "Cho sóng tạo hiệu ứng Impact khi chạm " +
        "vật thể có ZimboImpactSurface.\n\n" +
        "Dùng cùng hệ thống Particle của đạn."
    )]
    [SerializeField]
    private bool impactOnMarkedSurfaces = true;

    [Tooltip(
        "Particle dự phòng khi không lấy được " +
        "RaycastHit từ Collider.\n\n" +
        "Có thể gán PF_BatHit."
    )]
    [SerializeField]
    private ParticleSystem fallbackHitPrefab;

    [Tooltip(
        "Số Collider tối đa xử lý trong một frame.\n" +
        "Không ảnh hưởng số Particle."
    )]
    [Range(16, 256)]
    [SerializeField]
    private int maxTargetsToProcess = 128;

    [Header("7. Debug")]

    [Tooltip(
        "Vẽ đường viền vùng đánh trong Scene View.\n" +
        "Hiển thị vị trí đã áp dụng Offset."
    )]
    [SerializeField]
    private bool showAttackGizmos = true;

    [Tooltip(
        "In thời điểm bắt đầu sóng và khi trúng mục tiêu.\n" +
        "Dùng để canh Delay với animation."
    )]
    [SerializeField]
    private bool logWaveHits = false;

    // ==========================================
    // RUNTIME STATE
    // ==========================================

    private sealed class WaveState
    {
        public WeaponData weapon;
        public float acceptedAt;

        public bool started;
        public float startedAt;

        public Vector3 origin;
        public Vector3 direction;

        public float previousDamageRadius;
        public ZimboBatArcWaveVisual visual;

        public readonly HashSet<int> hitTargets = new();
    }

    private readonly List<WaveState> waves = new();

    private readonly Collider[] nearbyColliders =
        new Collider[256];

    private Camera gameplayCamera;
    private Transform playerRoot;

    private float lastAttackToken = float.NegativeInfinity;

    // ==========================================
    // UNITY LIFECYCLE
    // ==========================================

    private void Awake()
    {
        if (!weaponVisual)
            weaponVisual =
                GetComponent<WeaponVisualDirection>();

        if (!playerMovement)
            playerMovement =
                GetComponentInParent<ZimboPlayerMovement>();

        playerRoot = playerMovement
            ? playerMovement.transform.root
            : transform.root;

        gameplayCamera = Camera.main;
    }

    private void LateUpdate()
    {
        DetectAcceptedAttack();

        for (int i = waves.Count - 1; i >= 0; i--)
        {
            WaveState wave = waves[i];

            if (!wave.started)
            {
                if (Time.time - wave.acceptedAt <
                    attackStartDelay)
                {
                    continue;
                }

                if (!weaponVisual ||
                    weaponVisual.EquippedWeapon != wave.weapon)
                {
                    waves.RemoveAt(i);
                    continue;
                }

                StartWave(wave);
            }

            if (UpdateWave(wave))
                waves.RemoveAt(i);
        }
    }

    // ==========================================
    // ATTACK ACCEPTANCE
    // ==========================================

    private void DetectAcceptedAttack()
    {
        if (!weaponVisual ||
            !playerMovement ||
            weaponVisual.IsPoseEditing ||
            !weaponVisual.IsShootAnimationPlaying)
        {
            return;
        }

        WeaponData weapon = weaponVisual.EquippedWeapon;

        if (!weapon || !weapon.IsMelee)
            return;

        // NextAttackTime thay đổi khi Combat chấp
        // nhận animation Attack mới.
        float token = weaponVisual.NextAttackTime;

        if (token <= 0f || token == lastAttackToken)
            return;

        lastAttackToken = token;

        // Lưu đòn đã chấp nhận.
        // Hướng/vị trí được đọc lại khi hết delay,
        // để khớp với tư thế vũ khí lúc đó.
        waves.Add(new WaveState
        {
            weapon = weapon,
            acceptedAt = Time.time
        });
    }

    // ==========================================
    // START WAVE AFTER DELAY
    // ==========================================

    private void StartWave(WaveState wave)
    {
        Vector3 aim =
            playerMovement.AimDirectionWorldXZ;

        aim.y = 0f;

        if (aim.sqrMagnitude < 0.000001f)
            aim = Vector3.forward;

        aim.Normalize();

        wave.direction = aim;
        wave.origin = ResolveAttackOrigin(aim);

        wave.started = true;
        wave.startedAt = Time.time;

        // Cho hit đầu tiên có thể xảy ra ngay
        // khi sóng bắt đầu ở Min Range.
        wave.previousDamageRadius =
            minRange - waveWidth;

        if (wavePrefab)
        {
            Vector3 position =
                wave.origin +
                Vector3.up * waveHeight;

            Quaternion rotation =
                Quaternion.LookRotation(
                    aim,
                    Vector3.up
                );

            wave.visual = Instantiate(
                wavePrefab,
                position,
                rotation
            );

            UpdateWaveVisual(wave, 0f, minRange);
        }

        if (logWaveHits)
        {
            Debug.Log(
                "[Bat Wave] START | Animation Delay: " +
                attackStartDelay.ToString("F3") + "s",
                this
            );
        }
    }

    // ==========================================
    // POSITION OFFSET
    // ==========================================

    private Vector3 ResolveAttackOrigin(Vector3 aim)
    {
        Transform anchor;

        switch (originMode)
        {
            case WaveOriginMode.Weapon:
                anchor = weaponVisual
                    ? weaponVisual.transform
                    : transform;
                break;

            case WaveOriginMode.CustomTransform:
                anchor = customOrigin
                    ? customOrigin
                    : transform;
                break;

            default:
                anchor = playerMovement
                    ? playerMovement.transform
                    : transform;
                break;
        }

        // X = phải theo hướng ngắm.
        // Y = cao lên.
        // Z = tiến theo hướng ngắm.
        Vector3 right =
            new Vector3(aim.z, 0f, -aim.x);

        return anchor.position +
            right * wavePositionOffset.x +
            Vector3.up * wavePositionOffset.y +
            aim * wavePositionOffset.z;
    }

    // ==========================================
    // WAVE UPDATE / DAMAGE TIMING
    // ==========================================

    /// <summary>
    /// true nghĩa là đòn đã hoàn tất.
    ///
    /// Visual dùng thời gian từ startedAt.
    /// Damage có thể dùng thêm Additional Damage Delay.
    /// </summary>
    private bool UpdateWave(WaveState wave)
    {
        float elapsed =
            Time.time - wave.startedAt;

        float duration = Mathf.Max(0.01f, travelTime);

        float visualProgress =
            Mathf.Clamp01(elapsed / duration);

        float visualRadius =
            Mathf.Lerp(
                minRange,
                maxRange,
                visualProgress
            );

        UpdateWaveVisual(
            wave,
            visualProgress,
            visualRadius
        );

        // Chỉ bắt đầu quét Damage sau khi
        // hết delay bổ sung (nếu có).
        float damageElapsed =
            elapsed - additionalDamageDelay;

        if (damageElapsed >= 0f)
        {
            float damageProgress =
                Mathf.Clamp01(damageElapsed / duration);

            float damageRadius =
                Mathf.Lerp(
                    minRange,
                    maxRange,
                    damageProgress
                );

            if (enableWaveDamage && wave.weapon)
            {
                ScanWaveHits(
                    wave,
                    wave.previousDamageRadius,
                    damageRadius
                );
            }

            wave.previousDamageRadius =
                damageRadius;
        }

        // Khi hình ảnh sóng chạy xong, hủy
        // đúng instance của đòn này.
        if (elapsed >= duration && wave.visual)
        {
            Destroy(wave.visual.gameObject);
            wave.visual = null;
        }

        // Cho phép Damage Delay kết thúc độc lập
        // mà không làm mất những mục tiêu ở cuối sóng.
        if (elapsed <
            duration + additionalDamageDelay)
        {
            return false;
        }

        if (wave.visual)
            Destroy(wave.visual.gameObject);

        return true;
    }

    private void UpdateWaveVisual(
        WaveState wave,
        float progress,
        float radius)
    {
        if (!wave.visual)
            return;

        float ppu = ResolvePixelsPerUnit();

        float worldPixelStep =
            pixelSnapMode ==
            ZimboBatArcWaveVisual.PixelSnapMode.MatchSpritePPU
                ? spritePixelsPerStep / Mathf.Max(1f, ppu)
                : pixelStep;

        int screenStep = screenPixelsPerStep;

        if (pixelSnapMode ==
            ZimboBatArcWaveVisual.PixelSnapMode.CameraScreenPixels &&
            autoScreenPixelScale)
        {
            screenStep = EstimateScreenPixelStep(
                wave.origin,
                ppu
            );
        }

        if (!gameplayCamera)
            gameplayCamera = Camera.main;

        wave.visual.SetArc(
            radius,
            waveWidth,
            arcAngle,
            worldPixelStep,
            arcSegments,
            pixelSnapMode,
            gameplayCamera,
            screenStep
        );

        // Gradient đọc từ PREFAB sóng.
        wave.visual.SetNormalizedLifetime(progress);
    }

    // ==========================================
    // PIXEL RESOLUTION
    // ==========================================

    private float ResolvePixelsPerUnit()
    {
        SpriteRenderer renderer =
            pixelReferenceRenderer;

        if (!renderer && weaponVisual)
        {
            renderer =
                weaponVisual.GetComponent<SpriteRenderer>();
        }

        if (renderer && renderer.sprite)
        {
            return Mathf.Max(
                1f,
                renderer.sprite.pixelsPerUnit
            );
        }

        return Mathf.Max(
            1f,
            fallbackPixelsPerUnit
        );
    }

    /// <summary>
    /// Ước lượng số pixel màn hình được chiếm
    /// bởi một pixel Sprite ở khoảng cách hiện tại.
    ///
    /// Với Camera Perspective, đây là giá trị
    /// xấp xỉ và thay đổi theo độ sâu.
    /// </summary>
    private int EstimateScreenPixelStep(
        Vector3 worldPosition,
        float ppu)
    {
        if (!gameplayCamera)
            gameplayCamera = Camera.main;

        if (!gameplayCamera)
            return Mathf.Max(1, screenPixelsPerStep);

        Vector3 a =
            gameplayCamera.WorldToScreenPoint(worldPosition);

        Vector3 b =
            gameplayCamera.WorldToScreenPoint(
                worldPosition +
                gameplayCamera.transform.right /
                Mathf.Max(1f, ppu)
            );

        if (a.z <= 0f || b.z <= 0f)
            return Mathf.Max(1, screenPixelsPerStep);

        float pixelWidth =
            Vector2.Distance(
                new Vector2(a.x, a.y),
                new Vector2(b.x, b.y)
            );

        return Mathf.Clamp(
            Mathf.RoundToInt(pixelWidth) *
            spritePixelsPerStep,
            1,
            32
        );
    }

    // ==========================================
    // SWEPT ARC DAMAGE
    // ==========================================

    private void ScanWaveHits(
        WaveState wave,
        float fromRadius,
        float toRadius)
    {
        Vector3 scanCenter =
            wave.origin +
            Vector3.up * hitDetectionHeight;

        int count = Physics.OverlapSphereNonAlloc(
            scanCenter,
            maxRange + waveWidth,
            nearbyColliders,
            hitLayers,
            QueryTriggerInteraction.Collide
        );

        float halfWidth = waveWidth * 0.5f;

        float minDot = Mathf.Cos(
            arcAngle * 0.5f * Mathf.Deg2Rad
        );

        float startRadius = Mathf.Max(
            minRange,
            fromRadius - halfWidth
        );

        float endRadius = Mathf.Min(
            maxRange,
            toRadius + halfWidth
        );

        int limit =
            Mathf.Min(count, maxTargetsToProcess);

        for (int i = 0; i < limit; i++)
        {
            Collider collider = nearbyColliders[i];

            if (!collider)
                continue;

            if (playerRoot &&
                collider.transform.IsChildOf(playerRoot))
            {
                continue;
            }

            ZimboEnemyHealth health =
                collider.GetComponentInParent<
                    ZimboEnemyHealth>();

            ZimboImpactSurface surface =
                collider.GetComponentInParent<
                    ZimboImpactSurface>();

            bool isEnemy =
                health && !health.IsDead;

            bool isSurface =
                impactOnMarkedSurfaces &&
                surface &&
                surface.SurfaceType !=
                    ZimboImpactSurfaceType.Ground;

            if (collider.isTrigger && !isEnemy)
                continue;

            if (!isEnemy && !isSurface)
                continue;

            int id = isEnemy
                ? health.GetInstanceID()
                : collider.GetInstanceID();

            if (wave.hitTargets.Contains(id))
                continue;

            Vector3 targetPosition = isEnemy
                ? health.transform.position
                : collider.ClosestPoint(
                    new Vector3(
                        wave.origin.x,
                        collider.bounds.center.y,
                        wave.origin.z
                    )
                );

            Vector3 toTarget =
                targetPosition - wave.origin;

            toTarget.y = 0f;

            float distance = toTarget.magnitude;

            if (distance < 0.0001f ||
                distance < minRange ||
                distance > maxRange)
            {
                continue;
            }

            Vector3 direction =
                toTarget / distance;

            if (Vector3.Dot(
                wave.direction,
                direction
            ) < minDot)
            {
                continue;
            }

            // Vệt sóng phải đi tới bán kính này
            // thì mục tiêu mới trúng.
            if (distance < startRadius ||
                distance > endRadius)
            {
                continue;
            }

            wave.hitTargets.Add(id);

            SpawnImpact(
                collider,
                direction,
                isEnemy
            );

            if (isEnemy && enableWaveDamage)
            {
                health.TakeDamage(
                    wave.weapon.meleeDamage,
                    direction,
                    wave.weapon.knockbackForce,
                    wave.weapon.ResolveDeathVariant()
                );
            }

            if (logWaveHits)
            {
                Debug.Log(
                    "[Bat Wave] HIT " +
                    collider.name +
                    " | Distance: " +
                    distance.ToString("F2"),
                    collider
                );
            }
        }
    }

    // ==========================================
    // IMPACT PARTICLES
    // ==========================================

    private void SpawnImpact(
        Collider collider,
        Vector3 direction,
        bool isZimbo)
    {
        Bounds bounds = collider.bounds;

        float castDistance =
            bounds.extents.magnitude + 0.6f;

        Ray ray = new Ray(
            bounds.center -
            direction * castDistance,
            direction
        );

        if (collider.Raycast(
            ray,
            out RaycastHit hit,
            castDistance * 2f
        ))
        {
            if (ZimboImpactEffects.Instance)
            {
                ZimboImpactEffects.PlayImpact(
                    hit,
                    isZimbo
                );

                return;
            }
        }

        // Prefab dự phòng khi không tạo được
        // RaycastHit chính xác.
        if (!fallbackHitPrefab)
            return;

        ParticleSystem fx = Instantiate(
            fallbackHitPrefab,
            bounds.center,
            Quaternion.identity
        );

        fx.Play(true);
        Destroy(fx.gameObject, 3f);
    }

    // ==========================================
    // GIZMOS
    // ==========================================

    private void OnDrawGizmosSelected()
    {
        if (!showAttackGizmos)
            return;

        ZimboPlayerMovement player = playerMovement
            ? playerMovement
            : GetComponentInParent<ZimboPlayerMovement>();

        Vector3 aim = player
            ? player.AimDirectionWorldXZ
            : Vector3.forward;

        aim.y = 0f;

        if (aim.sqrMagnitude < 0.0001f)
            aim = Vector3.forward;

        aim.Normalize();

        Vector3 origin = ResolvePreviewOrigin(
            player,
            aim
        );

        Vector3 center =
            origin + Vector3.up * waveHeight;

        Gizmos.color =
            new Color(1f, 0.75f, 0.2f, 1f);

        const int Steps = 48;

        Vector3 previousNear = Vector3.zero;
        Vector3 previousFar = Vector3.zero;

        for (int i = 0; i <= Steps; i++)
        {
            float t = (float)i / Steps;

            float degrees = Mathf.Lerp(
                -arcAngle * 0.5f,
                arcAngle * 0.5f,
                t
            );

            Vector3 direction =
                Quaternion.AngleAxis(
                    degrees,
                    Vector3.up
                ) * aim;

            Vector3 near =
                center + direction * minRange;

            Vector3 far =
                center + direction * maxRange;

            if (i > 0)
            {
                Gizmos.DrawLine(
                    previousNear,
                    near
                );

                Gizmos.DrawLine(
                    previousFar,
                    far
                );
            }

            if (i == 0 || i == Steps)
                Gizmos.DrawLine(near, far);

            previousNear = near;
            previousFar = far;
        }
    }

    private Vector3 ResolvePreviewOrigin(
        ZimboPlayerMovement player,
        Vector3 aim)
    {
        Transform anchor = transform;

        if (originMode == WaveOriginMode.Player && player)
        {
            anchor = player.transform;
        }
        else if (originMode == WaveOriginMode.CustomTransform &&
                 customOrigin)
        {
            anchor = customOrigin;
        }
        else if (originMode == WaveOriginMode.Weapon)
        {
            anchor = weaponVisual
                ? weaponVisual.transform
                : transform;
        }

        Vector3 right =
            new Vector3(aim.z, 0f, -aim.x);

        return anchor.position +
            right * wavePositionOffset.x +
            Vector3.up * wavePositionOffset.y +
            aim * wavePositionOffset.z;
    }

    // ==========================================
    // CLEANUP
    // ==========================================

    private void OnDisable()
    {
        foreach (WaveState wave in waves)
        {
            if (wave.visual)
            {
                if (Application.isPlaying)
                    Destroy(wave.visual.gameObject);
                else
                    DestroyImmediate(wave.visual.gameObject);
            }
        }

        waves.Clear();
        lastAttackToken = float.NegativeInfinity;
    }

    private void OnValidate()
    {
        minRange = Mathf.Max(0f, minRange);

        maxRange = Mathf.Max(
            minRange + 0.05f,
            maxRange
        );

        fallbackPixelsPerUnit =
            Mathf.Max(1f, fallbackPixelsPerUnit);

        travelTime = Mathf.Max(0.05f, travelTime);

        arcSegments =
            Mathf.Clamp(arcSegments, 12, 128);

        maxTargetsToProcess =
            Mathf.Clamp(maxTargetsToProcess, 16, 256);
    }
}
