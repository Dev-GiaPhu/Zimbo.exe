
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// ZIMBO BAT WAVE ATTACK
/// ============================================================
///
/// HỆ THỐNG ĐÁNH CẬN CHIẾN:
/// - Nhận đòn Attack từ WeaponVisualDirection.
/// - Chờ Animation Start Delay.
/// - Phát sóng Bat trên mặt phẳng XZ.
/// - Hỗ trợ Arc Angle từ 0 đến 360 độ.
/// - Gây damage khi sóng lan tới Zimbo.
/// - Phát Impact khi gặp vật thể có Surface marker.
///
/// TƯƠNG TÁC BỤI CÂY:
/// - Tìm Grass Trigger bằng truy vấn riêng.
/// - Tái sử dụng ZimboGrassBulletPassThrough.
/// - Tái sử dụng Particle Prefab và Leaf Pool hiện có.
/// - Mỗi bụi chỉ phát lá một lần trong mỗi cú đánh.
/// - Sóng không bị chặn bởi bụi cây.
/// - Không tạo hệ thống Particle trùng chức năng.
///
/// LIVE PREVIEW:
/// - Có thể bật xem trước liên tục trong Play Mode.
/// - Có thể giữ sóng tại một tiến độ cố định.
/// - Cập nhật vị trí, hướng và thông số theo Inspector.
/// - Preview không gây Damage hoặc Grass Impact.
/// - Preview độc lập với đòn đánh thật.
///
/// TƯƠNG THÍCH:
/// - Giữ nguyên tên các Serialized Fields hiện có.
/// - Không thay đổi public API của Wave Visual.
/// - Không thay WeaponData hoặc Weapon Combat.
/// - Không tạo lại Material/Prefab.
/// - Tiếp tục hỗ trợ công cụ Save Play Mode.
/// ============================================================
/// </summary>
[DisallowMultipleComponent]
[DefaultExecutionOrder(1300)]
public class ZimboBatWaveAttack : MonoBehaviour
{
    // ========================================================
    // 1. ENUMS
    // ========================================================

    public enum WaveOriginMode
    {
        Player,
        Weapon,
        CustomTransform
    }

    public enum LivePreviewMode
    {
        Loop,
        HoldAtProgress
    }

    // ========================================================
    // 2. REFERENCES
    // ========================================================

    [Header("1. References")]

    [Tooltip(
        "WEAPON VISUAL DIRECTION\n\n" +
        "Component điều khiển animation và trạng thái " +
        "vũ khí đang trang bị.\n\n" +
        "Dùng để:\n" +
        "- Xác định vũ khí hiện tại có phải Bat/Melee.\n" +
        "- Phát hiện một Attack đã được chấp nhận.\n" +
        "- Đọc NextAttackTime để tránh lặp đòn.\n\n" +
        "Để trống sẽ tự tìm trên GameObject Weapon.\n\n" +
        "Cả damage và hiệu ứng lá chỉ được tạo " +
        "sau khi Attack thật được chấp nhận."
    )]
    [SerializeField]
    private WeaponVisualDirection weaponVisual;

    [Tooltip(
        "PLAYER MOVEMENT\n\n" +
        "Component quản lý hướng ngắm của Player.\n\n" +
        "Script sử dụng AimDirectionWorldXZ để " +
        "xác định hướng lan của sóng.\n\n" +
        "Hướng này cũng điều khiển chiều bay " +
        "của Particle lá khi sóng chạm bụi.\n\n" +
        "Để trống sẽ tự tìm trong Parent."
    )]
    [SerializeField]
    private ZimboPlayerMovement playerMovement;
    private ZimboOnlinePlayerProgression progression;
    private ZimboOnlineWeaponCombat onlineWeaponCombat;

    [Tooltip(
        "BAT WAVE PREFAB\n\n" +
        "Prefab được sử dụng để tạo sóng Bat.\n\n" +
        "Thông thường: PF_BatArcWave.\n\n" +
        "Prefab sở hữu:\n" +
        "- Material.\n" +
        "- Color Over Lifetime Gradient.\n" +
        "- Build Real Pixel Cells.\n" +
        "- Max Pixel Cells.\n\n" +
        "Các giá trị này được chỉnh trên Prefab.\n" +
        "Script chỉ tạo instance khi cần.\n\n" +
        "Không liên quan đến Particle lá của bụi cây."
    )]
    [SerializeField]
    private ZimboBatArcWaveVisual wavePrefab;

    // ========================================================
    // 3. ATTACK TIMING
    // ========================================================

    [Header("2. Animation / Damage Timing")]

    [Tooltip(
        "ATTACK START DELAY (GIÂY)\n\n" +
        "Thời gian chờ sau khi animation Bat Attack " +
        "được chấp nhận trước khi tạo sóng.\n\n" +
        "Ví dụ:\n" +
        "0 = Phát sóng ngay.\n" +
        "0.08 = Chờ 80 mili giây.\n" +
        "0.15 = Chờ 150 mili giây.\n\n" +
        "Damage và hiệu ứng lá chỉ có thể bắt đầu " +
        "sau khi sóng thật xuất hiện.\n\n" +
        "Không ảnh hưởng Live Preview.\n" +
        "Không giới hạn giá trị nhập Inspector."
    )]
    [SerializeField]
    private float attackStartDelay = 0.08f;

    [Tooltip(
        "ADDITIONAL DAMAGE DELAY (GIÂY)\n\n" +
        "Độ trễ của damage so với hình ảnh sóng.\n\n" +
        "0 = Damage đi cùng sóng.\n" +
        "0.05 = Damage muộn 50 mili giây.\n" +
        "0.2 = Damage muộn 200 mili giây.\n\n" +
        "Hiệu ứng lá sử dụng tiến độ của hình ảnh sóng, " +
        "KHÔNG sử dụng Additional Damage Delay.\n\n" +
        "Nhờ vậy lá văng khi vệt sóng chạm bụi, " +
        "không bị trễ theo thời điểm trừ HP."
    )]
    [SerializeField]
    private float additionalDamageDelay = 0f;

    [Tooltip(
        "TRAVEL TIME (GIÂY)\n\n" +
        "Thời gian sóng lan từ Min Range tới Max Range.\n\n" +
        "0.1 = Sóng rất nhanh.\n" +
        "0.22 = Mặc định.\n" +
        "0.5 = Sóng chậm hơn.\n" +
        "1 = Sóng lan trong một giây.\n\n" +
        "Ảnh hưởng tốc độ Visual, Damage, " +
        "thời điểm tương tác bụi cây và Preview Loop.\n\n" +
        "Không giới hạn giá trị nhập.\n" +
        "Runtime bảo vệ phép chia cho 0."
    )]
    [SerializeField]
    private float travelTime = 0.22f;

    // ========================================================
    // 4. ATTACK AREA
    // ========================================================

    [Header("3. Attack Area - XZ")]

    [Tooltip(
        "MIN RANGE (UNITY UNIT)\n\n" +
        "Bán kính bắt đầu của tâm sóng.\n\n" +
        "0 = Bắt đầu từ Origin.\n" +
        "0.25 = Bắt đầu cách Origin 0.25 unit.\n" +
        "1 = Bắt đầu cách Origin 1 unit.\n\n" +
        "Ảnh hưởng vùng damage, hình ảnh " +
        "và thời điểm sóng chạm bụi cây.\n\n" +
        "Không giới hạn nhập Inspector."
    )]
    [SerializeField]
    private float minRange = 0.25f;

    [Tooltip(
        "MAX RANGE (UNITY UNIT)\n\n" +
        "Bán kính xa nhất của tâm sóng.\n\n" +
        "1.2 = Tầm gần.\n" +
        "1.6 = Tầm vừa.\n" +
        "3 = Tầm xa.\n" +
        "5 = Sóng lớn.\n\n" +
        "Bụi cây nằm ngoài vùng này sẽ không " +
        "kích hoạt hiệu ứng lá, ngoại trừ phần " +
        "độ dày của dải sóng ở mép.\n\n" +
        "Không phụ thuộc meleeRange của WeaponData."
    )]
    [SerializeField]
    private float maxRange = 1.6f;

    [Tooltip(
        "ARC ANGLE (ĐỘ)\n\n" +
        "Góc mở toàn bộ của vùng sóng trên XZ.\n\n" +
        "30 = Quạt rất hẹp.\n" +
        "90 = Một phần tư vòng tròn.\n" +
        "110 = Mặc định.\n" +
        "180 = Nửa vòng tròn.\n" +
        "270 = Ba phần tư vòng tròn.\n" +
        "360 = Vòng tròn đầy đủ.\n\n" +
        "Cả damage, hình ảnh và tương tác bụi cây " +
        "đều sử dụng cùng một góc.\n\n" +
        "Với 360 độ, bụi cây phía sau cũng có thể " +
        "bị sóng chạm tới.\n\n" +
        "Không giới hạn ô nhập Inspector."
    )]
    [SerializeField]
    private float arcAngle = 60f;

    [Tooltip(
        "WAVE WIDTH (UNITY UNIT)\n\n" +
        "Độ dày của dải sóng.\n\n" +
        "0.05 = Mỏng.\n" +
        "0.18 = Mặc định.\n" +
        "0.5 = Dải dày.\n" +
        "1 = Dải rất rộng.\n\n" +
        "Được sử dụng để mở rộng vùng quét " +
        "theo bán kính giữa hai frame.\n\n" +
        "Vì vậy bụi cây không cần có tâm nằm " +
        "chính xác trên đường bán kính của sóng.\n\n" +
        "Không giới hạn giá trị nhập Inspector."
    )]
    [SerializeField]
    private float waveWidth = 0.18f;

    // ========================================================
    // 5. WAVE POSITION
    // ========================================================

    [Header("4. Position / Weapon Alignment")]

    [Tooltip(
        "WAVE ORIGIN MODE\n\n" +
        "PLAYER:\n" +
        "Lấy tâm sóng tại Player.\n\n" +
        "WEAPON:\n" +
        "Lấy tâm sóng tại Transform Weapon.\n\n" +
        "CUSTOM TRANSFORM:\n" +
        "Lấy tâm sóng từ Transform tự chỉ định.\n\n" +
        "Damage và tương tác bụi cây đều sử dụng " +
        "cùng Origin với Visual.\n\n" +
        "Origin của Attack được chốt khi hết delay; " +
        "Live Preview cập nhật theo vị trí hiện tại."
    )]
    [SerializeField]
    private WaveOriginMode originMode =
        WaveOriginMode.Player;

    [Tooltip(
        "CUSTOM ORIGIN TRANSFORM\n\n" +
        "Được sử dụng khi Origin Mode = CustomTransform.\n\n" +
        "Có thể tạo Empty GameObject BatWaveOrigin " +
        "làm con của Weapon để căn tại đầu Bat.\n\n" +
        "Nếu chưa gán, sử dụng Transform của " +
        "component này làm điểm dự phòng."
    )]
    [SerializeField]
    private Transform customOrigin;

    [Tooltip(
        "WAVE POSITION OFFSET (UNITY UNIT)\n\n" +
        "Dịch chuyển tâm sóng theo hướng ngắm.\n\n" +
        "X = Sang phải hoặc trái.\n" +
        "Y = Cao hoặc thấp.\n" +
        "Z = Tiến hoặc lùi.\n\n" +
        "Ví dụ:\n" +
        "(0, 0, 0) = Không offset.\n" +
        "(0.2, 0, 0) = Sang phải 0.2.\n" +
        "(0, 0, 0.3) = Tiến tới 0.3.\n\n" +
        "Ảnh hưởng Visual, Damage và Grass Interaction.\n" +
        "Hỗ trợ giá trị âm hoặc dương."
    )]
    [SerializeField]
    private Vector3 wavePositionOffset =
        Vector3.zero;

    [Tooltip(
        "WAVE HEIGHT (UNITY UNIT)\n\n" +
        "Độ cao bổ sung riêng cho Mesh sóng.\n\n" +
        "Giá trị dương nâng hiệu ứng lên.\n" +
        "Giá trị âm hạ hiệu ứng xuống.\n\n" +
        "Không thay đổi vị trí tâm quét collider " +
        "của Enemy hoặc Grass Trigger.\n\n" +
        "Có thể điều chỉnh trực tiếp bằng Live Preview."
    )]
    [SerializeField]
    private float waveHeight = 0.52f;

    [Tooltip(
        "HIT DETECTION HEIGHT (UNITY UNIT)\n\n" +
        "Độ cao của tâm vùng Physics quét mục tiêu.\n\n" +
        "0.2 = Gần mặt đất.\n" +
        "0.5 = Mặc định.\n" +
        "1 = Cao hơn.\n\n" +
        "Dùng chung để kiểm tra Zimbo và Grass Trigger.\n\n" +
        "Không làm thay đổi chiều cao hiển thị Mesh."
    )]
    [SerializeField]
    private float hitDetectionHeight = 0.5f;

    // ========================================================
    // 6. PIXEL RENDERING
    // ========================================================

    [Header("5. Pixel Scale / Resolution")]

    [Tooltip(
        "PIXEL SNAP MODE\n\n" +
        "NONE:\n" +
        "Không Pixel Snap.\n\n" +
        "MANUAL WORLD STEP:\n" +
        "Dùng kích thước pixel theo Unity Unit.\n\n" +
        "MATCH SPRITE PPU:\n" +
        "Dùng Pixels Per Unit của Sprite Weapon.\n\n" +
        "CAMERA SCREEN PIXELS:\n" +
        "Canh Mesh theo pixel màn hình Camera.\n\n" +
        "Với Real Pixel Cells bật trên Prefab, " +
        "hai chế độ World Step và MatchSpritePPU " +
        "dựng các ô pixel thật.\n\n" +
        "Không ảnh hưởng thuật toán phát hiện bụi cây."
    )]
    [SerializeField]
    private ZimboBatArcWaveVisual.PixelSnapMode
        pixelSnapMode =
        ZimboBatArcWaveVisual.PixelSnapMode.MatchSpritePPU;

    [Tooltip(
        "PIXEL REFERENCE RENDERER\n\n" +
        "SpriteRenderer dùng để đọc Pixels Per Unit.\n\n" +
        "Để trống sẽ thử lấy Renderer của Weapon.\n\n" +
        "Nếu không tìm được Sprite, " +
        "Fallback Pixels Per Unit được sử dụng."
    )]
    [SerializeField]
    private SpriteRenderer pixelReferenceRenderer;

    [Tooltip(
        "FALLBACK PIXELS PER UNIT\n\n" +
        "PPU dự phòng khi không đọc được Sprite.\n\n" +
        "16 PPU: 1 pixel = 0.0625 Unity unit.\n" +
        "32 PPU: 1 pixel = 0.03125 Unity unit.\n\n" +
        "Giá trị lớn làm kích thước pixel nhỏ hơn.\n" +
        "Không giới hạn nhập Inspector."
    )]
    [SerializeField]
    private float fallbackPixelsPerUnit = 16f;

    [Tooltip(
        "SPRITE PIXELS PER STEP\n\n" +
        "Số pixel gốc ứng với một ô Pixel Cell.\n\n" +
        "1 = Một pixel Sprite.\n" +
        "2 = Hai pixel Sprite.\n" +
        "4 = Bốn pixel Sprite.\n\n" +
        "Chỉ áp dụng khi MatchSpritePPU được chọn.\n\n" +
        "Số lớn hơn tạo các ô Pixel Cell lớn hơn."
    )]
    [SerializeField]
    private int spritePixelsPerStep = 1;

    [Tooltip(
        "PIXEL STEP (UNITY UNIT)\n\n" +
        "Kích thước một ô trong ManualWorldStep.\n\n" +
        "0.03125 = Ô nhỏ.\n" +
        "0.0625 = Tương ứng một pixel với 16 PPU.\n" +
        "0.125 = Ô lớn hơn.\n\n" +
        "Không ảnh hưởng kích thước Particle lá.\n" +
        "Particle vẫn dùng prefab Grass Leaf có sẵn."
    )]
    [SerializeField]
    private float pixelStep = 0.0625f;

    [Tooltip(
        "SCREEN PIXELS PER STEP\n\n" +
        "Số pixel màn hình được gom thành một bậc.\n\n" +
        "1 = Lưới 1 pixel.\n" +
        "2 = Lưới 2 pixel.\n" +
        "4 = Lưới 4 pixel.\n\n" +
        "Chỉ dùng cho CameraScreenPixels " +
        "khi Auto Screen Pixel Scale tắt."
    )]
    [SerializeField]
    private int screenPixelsPerStep = 2;

    [Tooltip(
        "AUTO SCREEN PIXEL SCALE\n\n" +
        "ON:\n" +
        "Tự ước lượng kích thước một pixel Sprite " +
        "sau khi chiếu qua Camera.\n\n" +
        "OFF:\n" +
        "Dùng Screen Pixels Per Step thủ công.\n\n" +
        "Chỉ ảnh hưởng CameraScreenPixels."
    )]
    [SerializeField]
    private bool autoScreenPixelScale = false;

    // Arc Segments không còn là một thiết lập Inspector.
    // API SetArc vẫn nhận segments để giữ chế độ
    // Polygon fallback và tương thích công cụ Editor.

    // ========================================================
    // 7. DAMAGE / IMPACT
    // ========================================================

    [Header("6. Hit / Damage")]

    [Tooltip(
        "HIT LAYERS\n\n" +
        "Các Layer được phép nhận kiểm tra Damage " +
        "và Surface Impact.\n\n" +
        "Nên bao gồm Enemy và vật thể có Surface marker.\n\n" +
        "Không bắt buộc chứa Layer Grass Trigger.\n" +
        "Grass sử dụng LayerMask riêng bên dưới.\n\n" +
        "Tách hai lớp truy vấn giúp tránh " +
        "Trigger bụi cây chiếm buffer của Enemy."
    )]
    [SerializeField]
    private LayerMask hitLayers = ~0;

    [Tooltip(
        "ENABLE WAVE DAMAGE\n\n" +
        "ON:\n" +
        "Sóng thật gây damage cho Zimbo.\n\n" +
        "OFF:\n" +
        "Sóng không trừ HP của Zimbo.\n\n" +
        "Damage, Knockback và Death Variant " +
        "được lấy từ WeaponData.\n\n" +
        "Tắt Damage không làm mất hiệu ứng lá " +
        "khi sóng thật chạm bụi cây."
    )]
    [SerializeField]
    private bool enableWaveDamage = true;

    [Tooltip(
        "IMPACT ON MARKED SURFACES\n\n" +
        "Cho phép sóng tạo Particle Impact khi gặp " +
        "vật thể có ZimboImpactSurface.\n\n" +
        "Không tạo Ground Impact liên tục.\n\n" +
        "Thông số này KHÔNG điều khiển Grass Leaf FX.\n" +
        "Bụi cây được xử lý riêng để tiếp tục " +
        "sử dụng hệ thống lá của Projectile."
    )]
    [SerializeField]
    private bool impactOnMarkedSurfaces = true;

    [Tooltip(
        "FALLBACK HIT PREFAB\n\n" +
        "Particle dự phòng khi không lấy được " +
        "RaycastHit chính xác của mục tiêu.\n\n" +
        "Không dùng cho bụi cây.\n\n" +
        "Bụi cây sẽ sử dụng Leaf Burst Prefab " +
        "được gán trên ZimboGrassBulletPassThrough."
    )]
    [SerializeField]
    private ParticleSystem fallbackHitPrefab;

    [Tooltip(
        "MAX TARGETS TO PROCESS\n\n" +
        "Dung lượng buffer collider tái sử dụng " +
        "cho các truy vấn Physics.\n\n" +
        "128 = Mặc định.\n" +
        "256 = Phù hợp khi có nhiều collider hơn.\n\n" +
        "Một truy vấn chỉ nhận tối đa số collider " +
        "bằng dung lượng buffer.\n\n" +
        "Được sử dụng cho cả Damage và Grass Scan.\n\n" +
        "Runtime có ngưỡng bảo vệ bộ nhớ 65536."
    )]
    [SerializeField]
    private int maxTargetsToProcess = 128;

    // ========================================================
    // 8. GRASS INTERACTION
    // ========================================================

    [Header("7. Grass Interaction - Bat Wave")]

    [Tooltip(
        "ENABLE GRASS INTERACTION\n\n" +
        "ON:\n" +
        "Sóng Bat thật có thể làm lá văng ra " +
        "khi chạm bụi cây.\n\n" +
        "OFF:\n" +
        "Không tìm Grass Trigger và không tạo lá.\n\n" +
        "Sử dụng trực tiếp:\n" +
        "ZimboGrassBulletPassThrough.OnBulletPassed().\n\n" +
        "Do đó hiệu ứng dùng lại:\n" +
        "- Prefab lá đang có trên từng bụi.\n" +
        "- Màu Leaf Tint của từng bụi.\n" +
        "- Pool Particle lá đang có.\n\n" +
        "Không làm đứt sóng hoặc giảm damage.\n" +
        "Không hoạt động với Live Preview."
    )]
    [SerializeField]
    private bool enableGrassInteraction = true;

    [Tooltip(
        "GRASS TRIGGER LAYERS\n\n" +
        "LayerMask chứa các BoxCollider Trigger " +
        "được gắn trên bụi cây.\n\n" +
        "Everything:\n" +
        "Tìm trên tất cả Layer. Dễ kiểm tra ban đầu.\n\n" +
        "Layer riêng, ví dụ GrassBush:\n" +
        "Chỉ quét các bụi cây, giảm chi phí Physics " +
        "và tránh bỏ sót khi có nhiều collider khác.\n\n" +
        "Layer này độc lập với Hit Layers bên trên.\n\n" +
        "Nếu bạn chuyển bụi cây sang Layer riêng, " +
        "phải chọn Layer đó cả trong Projectile " +
        "Grass Trigger Layers và ở đây.\n\n" +
        "KHÔNG chọn nhầm Ground Terrain."
    )]
    [SerializeField]
    private LayerMask grassTriggerLayers = ~0;

    [Tooltip(
        "LOG GRASS INTERACTIONS\n\n" +
        "ON:\n" +
        "Ghi tên bụi cây khi sóng Bat kích hoạt lá.\n\n" +
        "Ví dụ:\n" +
        "[Bat Wave] GRASS HIT: Bush_01\n\n" +
        "Dùng để kiểm tra:\n" +
        "- LayerMask.\n" +
        "- Grass Trigger.\n" +
        "- Vùng sóng đã chạm tới bụi hay chưa.\n\n" +
        "OFF:\n" +
        "Không ghi log, giảm lượng thông tin Console."
    )]
    [SerializeField]
    private bool logGrassInteractions = false;

    // Không thêm Prefab Particle lá vào component này.
    // Prefab và Leaf Tint đã thuộc về từng bụi cây.
    // Như vậy không có hai nơi quản lý cùng một cấu hình.

    // ========================================================
    // 9. LIVE PREVIEW
    // ========================================================

    [Header("8. Live Preview - Play Mode")]

    [Tooltip(
        "ENABLE LIVE PREVIEW\n\n" +
        "ON:\n" +
        "Hiển thị một sóng xem trước khi Play " +
        "và đang trang bị Bat.\n\n" +
        "OFF:\n" +
        "Chỉ hiển thị sóng khi Attack thật xảy ra.\n\n" +
        "Preview không gây:\n" +
        "- Damage.\n" +
        "- Surface Impact.\n" +
        "- Grass Leaf Burst.\n" +
        "- Cooldown hoặc tiêu hao tài nguyên.\n\n" +
        "Do đó bật Preview không làm lá bay " +
        "liên tục quanh Player."
    )]
    [SerializeField]
    private bool enableLivePreview = true;

    [Tooltip(
        "LIVE PREVIEW MODE\n\n" +
        "LOOP:\n" +
        "Sóng liên tục chạy từ gần tới xa " +
        "theo Travel Time.\n\n" +
        "HOLD AT PROGRESS:\n" +
        "Giữ sóng ở một tiến độ cố định.\n\n" +
        "Dùng Hold để căn Arc Angle, Width, " +
        "Pixel Size, Origin và Wave Height.\n\n" +
        "Cả hai chỉ điều khiển hình ảnh xem trước."
    )]
    [SerializeField]
    private LivePreviewMode livePreviewMode =
        LivePreviewMode.Loop;

    [Tooltip(
        "PREVIEW PROGRESS\n\n" +
        "Tiến độ dùng trong HoldAtProgress.\n\n" +
        "0 = Sóng vừa xuất hiện.\n" +
        "0.25 = 25% hành trình.\n" +
        "0.5 = 50% hành trình.\n" +
        "0.75 = 75% hành trình.\n" +
        "1 = Sóng ở Max Range.\n\n" +
        "Điều khiển cả bán kính và Gradient " +
        "Color Over Lifetime trong Preview.\n\n" +
        "Không kích hoạt Grass Interaction."
    )]
    [SerializeField]
    private float previewProgress = 0.5f;

    // ========================================================
    // 10. DEBUG
    // ========================================================

    [Header("9. Debug")]

    [Tooltip(
        "SHOW ATTACK GIZMOS\n\n" +
        "Hiển thị đường viền Min Range, Max Range " +
        "và Arc Angle trong Scene View.\n\n" +
        "Gizmos không tạo collider hoặc Particle.\n" +
        "Có thể kiểm tra vùng sóng kể cả khi " +
        "Live Preview đang tắt."
    )]
    [SerializeField]
    private bool showAttackGizmos = true;

    [Tooltip(
        "LOG WAVE HITS\n\n" +
        "ON:\n" +
        "Ghi thông tin khi sóng thật bắt đầu " +
        "và khi trúng Enemy/Surface.\n\n" +
        "Log của Grass Interaction có nút riêng " +
        "để không trộn thông tin debug.\n\n" +
        "OFF: Không in các log gameplay này."
    )]
    [SerializeField]
    private bool logWaveHits = false;

    // ========================================================
    // 11. SAFE RUNTIME VALUES
    // ========================================================

    // Chỉ chuẩn hóa khi sử dụng.
    // Không tự thay đổi giá trị lưu trong Inspector.

    private float NearRange =>
        Mathf.Max(0f, Mathf.Min(minRange, maxRange));

    private float FarRange =>
        Mathf.Max(0f, Mathf.Max(minRange, maxRange)) *
        (progression ? progression.MeleeRangeMultiplier : 1f);

    private float EffectiveWidth =>
        Mathf.Max(0.0001f, waveWidth);

    private float EffectiveAngle =>
        Mathf.Clamp(arcAngle, 0f, 360f);

    /// <summary>Tầm xa nhất sóng đòn lan chạm tới (mét).</summary>
    public float WaveReach => FarRange + EffectiveWidth * 0.5f;

    /// <summary>Góc quét của sóng đòn lan (độ).</summary>
    public float WaveArc => EffectiveAngle;

    private float EffectiveDuration =>
        Mathf.Max(0.0001f, travelTime);

    // ========================================================
    // 12. WAVE STATE
    // ========================================================

    /// <summary>
    /// Trạng thái riêng của một đòn Bat đã chấp nhận.
    ///
    /// hitTargets:
    /// Giữ các Enemy/Surface đã xử lý trong đòn.
    ///
    /// touchedGrass:
    /// Giữ các bụi cây đã phát lá trong đòn.
    ///
    /// Hai HashSet tách riêng vì một Enemy và một
    /// bụi cây có thể có nhiều Collider con.
    ///
    /// Mỗi Attack mới có HashSet riêng nên cùng một
    /// bụi cây vẫn có thể phát lá ở đòn tiếp theo.
    /// </summary>
    private sealed class WaveState
    {
        public WeaponData weapon;

        public float acceptedAt;
        public bool started;
        public float startedAt;

        public Vector3 origin;
        public Vector3 direction;

        public float previousDamageRadius;
        public float previousGrassRadius;

        public ZimboBatArcWaveVisual visual;

        public readonly HashSet<int> hitTargets =
            new HashSet<int>();

        public readonly HashSet<int> touchedGrass =
            new HashSet<int>();
    }

    private readonly List<WaveState> waves =
        new List<WaveState>();

    // Một buffer tái sử dụng cho hai truy vấn độc lập.
    // Mỗi truy vấn hoàn tất trước khi truy vấn sau chạy.
    private Collider[] nearbyColliders;

    private Camera gameplayCamera;
    private Transform playerRoot;

    private float lastAttackToken =
        float.NegativeInfinity;

    // ========================================================
    // 13. LIVE PREVIEW STATE
    // ========================================================

    private ZimboBatArcWaveVisual previewVisual;
    private ZimboBatArcWaveVisual previewSourcePrefab;

    private float previewStartedAt;

    // Cache chỉ dành cho việc tránh dựng lại
    // Mesh Preview khi Hold mà hình dạng không đổi.
    private float lastPreviewRadius = float.NaN;
    private float lastPreviewWidth = float.NaN;
    private float lastPreviewAngle = float.NaN;
    private float lastPreviewPixelStep = float.NaN;

    private int lastPreviewSegments = -1;
    private int lastPreviewScreenStep = -1;

    private ZimboBatArcWaveVisual.PixelSnapMode
        lastPreviewSnapMode;

    private Vector3 lastPreviewPosition;
    private Quaternion lastPreviewRotation;

    // ========================================================
    // 14. INITIALIZATION
    // ========================================================

    private void Awake()
    {
        if (!weaponVisual)
        {
            weaponVisual =
                GetComponent<WeaponVisualDirection>();
        }

        if (!playerMovement)
        {
            playerMovement =
                GetComponentInParent<ZimboPlayerMovement>();
        }

        progression =
            GetComponentInParent<ZimboOnlinePlayerProgression>();
        onlineWeaponCombat =
            GetComponentInParent<ZimboOnlineWeaponCombat>();

        playerRoot = playerMovement
            ? playerMovement.transform.root
            : transform.root;

        gameplayCamera = Camera.main;

        EnsureColliderBuffer();

        previewStartedAt = Time.time;
    }

    /// <summary>
    /// Buffer dùng cho OverlapSphereNonAlloc.
    ///
    /// Không cấp phát mảng collider mới mỗi frame.
    /// Kích thước chỉ đổi nếu cấu hình Inspector đổi.
    /// </summary>
    private void EnsureColliderBuffer()
    {
        int capacity = Mathf.Clamp(
            maxTargetsToProcess,
            1,
            65536
        );

        if (nearbyColliders == null ||
            nearbyColliders.Length != capacity)
        {
            nearbyColliders = new Collider[capacity];
        }
    }

    // ========================================================
    // 15. MAIN UPDATE
    // ========================================================

    private void LateUpdate()
    {
        // Nhận Attack thực từ WeaponVisual.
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

        // Preview độc lập với gameplay.
        // Không gọi ScanWaveHits hoặc ScanGrassHits
        // từ nhánh xử lý này.
        UpdateLivePreview();
    }

    // ========================================================
    // 16. ACCEPT ATTACK
    // ========================================================

    private void DetectAcceptedAttack()
    {
        if (!weaponVisual ||
            !playerMovement ||
            weaponVisual.IsPoseEditing ||
            !weaponVisual.IsShootAnimationPlaying)
        {
            return;
        }

        WeaponData weapon =
            weaponVisual.EquippedWeapon;

        if (!weapon || !weapon.IsMelee)
            return;

        float token = weaponVisual.NextAttackTime;

        if (token <= 0f ||
            token == lastAttackToken)
        {
            return;
        }

        lastAttackToken = token;

        waves.Add(new WaveState
        {
            weapon = weapon,
            acceptedAt = Time.time
        });
    }

    // ========================================================
    // 17. START ACTUAL WAVE
    // ========================================================

    private void StartWave(WaveState wave)
    {
        Vector3 aim = ResolveAimDirection();

        // Chốt vị trí/hướng tại thời điểm bắt đầu.
        // Sóng đã phát ra không đổi hướng theo chuột.
        wave.direction = aim;
        wave.origin = ResolveAttackOrigin(aim);

        wave.started = true;
        wave.startedAt = Time.time;

        wave.previousDamageRadius =
            NearRange - EffectiveWidth;

        // Grass dùng tiến độ riêng của Visual.
        // Không phụ thuộc Additional Damage Delay.
        wave.previousGrassRadius =
            NearRange - EffectiveWidth;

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

            RenderVisual(
                wave.visual,
                wave.origin,
                NearRange,
                0f
            );
        }

        if (logWaveHits)
        {
            Debug.Log(
                "[Bat Wave] START | Angle: " +
                EffectiveAngle.ToString("F1") +
                " | Delay: " +
                attackStartDelay.ToString("F3"),
                this
            );
        }
    }

    // ========================================================
    // 18. AIM / ORIGIN
    // ========================================================

    private Vector3 ResolveAimDirection()
    {
        Vector3 aim = playerMovement
            ? playerMovement.AimDirectionWorldXZ
            : Vector3.forward;

        aim.y = 0f;

        if (aim.sqrMagnitude < 0.000001f)
            aim = Vector3.forward;

        return aim.normalized;
    }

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

        Vector3 right = new Vector3(
            aim.z,
            0f,
            -aim.x
        );

        return anchor.position +
            right * wavePositionOffset.x +
            Vector3.up * wavePositionOffset.y +
            aim * wavePositionOffset.z;
    }

    // ========================================================
    // 19. UPDATE ACTUAL WAVE
    // ========================================================

    /// <summary>
    /// Visual và Grass chạy theo tiến độ sóng thực tế.
    ///
    /// Damage có thể trễ hơn theo Additional Damage Delay.
    ///
    /// Mỗi frame:
    /// 1. Tính bán kính hiện tại của Visual.
    /// 2. Cập nhật Mesh.
    /// 3. Quét Grass Trigger nếu bật.
    /// 4. Quét Enemy/Surface theo thời gian Damage.
    ///
    /// Việc tách hai bước quét đảm bảo không làm
    /// mất lá khi tắt Wave Damage hoặc Surface Impact.
    /// </summary>
    private bool UpdateWave(WaveState wave)
    {
        float elapsed =
            Time.time - wave.startedAt;

        float duration = EffectiveDuration;

        float visualProgress =
            Mathf.Clamp01(elapsed / duration);

        float visualRadius =
            Mathf.Lerp(
                NearRange,
                FarRange,
                visualProgress
            );

        RenderVisual(
            wave.visual,
            wave.origin,
            visualRadius,
            visualProgress
        );

        // ----------------------------------------
        // GRASS - PHỤ THUỘC VISUAL
        // ----------------------------------------

        if (enableGrassInteraction)
        {
            ScanGrassHits(
                wave,
                wave.previousGrassRadius,
                visualRadius
            );
        }

        wave.previousGrassRadius = visualRadius;

        // ----------------------------------------
        // DAMAGE - CÓ THỂ CÓ DELAY RIÊNG
        // ----------------------------------------

        float damageElapsed =
            elapsed - additionalDamageDelay;

        if (damageElapsed >= 0f)
        {
            float damageProgress =
                Mathf.Clamp01(damageElapsed / duration);

            float damageRadius =
                Mathf.Lerp(
                    NearRange,
                    FarRange,
                    damageProgress
                );

            if (wave.weapon &&
                (enableWaveDamage ||
                 impactOnMarkedSurfaces))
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

        if (elapsed >= duration && wave.visual)
        {
            Destroy(wave.visual.gameObject);
            wave.visual = null;
        }

        float totalDuration =
            duration +
            Mathf.Max(0f, additionalDamageDelay);

        if (elapsed < totalDuration)
            return false;

        if (wave.visual)
            Destroy(wave.visual.gameObject);

        return true;
    }

    // ========================================================
    // 20. GRASS INTERACTION - NEW
    // ========================================================

    /// <summary>
    /// QUÉT BỤI CÂY KHI SÓNG THẬT ĐI QUA
    /// ========================================================
    ///
    /// Dùng Physics query riêng, tương tự Projectile.
    ///
    /// Chỉ nhận Collider:
    /// - Thuộc Grass Trigger Layers.
    /// - Có isTrigger = true.
    /// - Có ZimboGrassBulletPassThrough ở chính object
    ///   hoặc trong Parent.
    ///
    /// VÙNG XÉT:
    /// - Bán kính sóng đã đi qua giữa hai frame.
    /// - Góc Arc Angle trên mặt phẳng XZ.
    /// - Vị trí Collider gần dải sóng.
    ///
    /// MỘT BỤI MỘT LẦN:
    /// HashSet dùng ID của Grass marker,
    /// không phải ID của từng Collider.
    ///
    /// Không làm:
    /// - Destroy Collider.
    /// - Chặn sóng.
    /// - Gây damage.
    /// - Phát Surface Impact.
    ///
    /// Hàm này KHÔNG được gọi từ Live Preview.
    /// ========================================================
    /// </summary>
    private void ScanGrassHits(
        WaveState wave,
        float fromRadius,
        float toRadius)
    {
        if (EffectiveAngle <= 0f ||
            grassTriggerLayers.value == 0)
        {
            return;
        }

        EnsureColliderBuffer();

        // Truy vấn vật lý riêng của bụi cây.
        // Không dùng Hit Layers của Enemy.
        Vector3 scanCenter =
            wave.origin +
            Vector3.up * hitDetectionHeight;

        float scanRadius =
            FarRange + EffectiveWidth;

        int count = Physics.OverlapSphereNonAlloc(
            scanCenter,
            scanRadius,
            nearbyColliders,
            grassTriggerLayers,
            QueryTriggerInteraction.Collide
        );

        // Nếu count == buffer.Length, có khả năng
        // truy vấn đã đầy buffer. Nên dùng Layer riêng
        // cho bụi cây để giảm collider không cần thiết.
        if (logGrassInteractions &&
            count == nearbyColliders.Length)
        {
            Debug.LogWarning(
                "[Bat Wave] Grass Collider Buffer đầy. " +
                "Nên chọn Layer riêng cho bụi cây " +
                "hoặc tăng Max Targets To Process.",
                this
            );
        }

        float halfWidth =
            EffectiveWidth * 0.5f;

        // Khoảng bán kính mà sóng vừa đi qua
        // trong frame hiện tại.
        float startRadius = Mathf.Max(
            0f,
            Mathf.Min(fromRadius, toRadius) - halfWidth
        );

        float endRadius =
            Mathf.Max(fromRadius, toRadius) + halfWidth;

        bool fullCircle =
            EffectiveAngle >= 359.999f;

        float minDot = fullCircle
            ? -1f
            : Mathf.Cos(
                EffectiveAngle *
                0.5f *
                Mathf.Deg2Rad
            );

        for (int i = 0; i < count; i++)
        {
            Collider collider =
                nearbyColliders[i];

            if (!collider || !collider.isTrigger)
                continue;

            if (playerRoot &&
                collider.transform.IsChildOf(playerRoot))
            {
                continue;
            }

            // Tái sử dụng đúng marker đang được
            // Projectile dùng để phát lá.
            ZimboGrassBulletPassThrough grass =
                collider.GetComponentInParent<
                    ZimboGrassBulletPassThrough>();

            if (!grass || !grass.isActiveAndEnabled)
                continue;

            int grassId =
                grass.GetInstanceID();

            // Một bụi có nhiều Collider Trigger
            // vẫn chỉ phát một lần cho mỗi đòn.
            if (wave.touchedGrass.Contains(grassId))
                continue;

            Bounds bounds = collider.bounds;

            // ----------------------------------------
            // A. HƯỚNG TỪ TÂM SÓNG ĐẾN BỤI CÂY
            // ----------------------------------------

            Vector3 towardBush =
                bounds.center - wave.origin;

            towardBush.y = 0f;

            if (towardBush.sqrMagnitude < 0.000001f)
            {
                towardBush = wave.direction;
            }
            else
            {
                towardBush.Normalize();
            }

            // Góc < 360 phải thuộc hình quạt.
            if (!fullCircle &&
                Vector3.Dot(
                    wave.direction,
                    towardBush
                ) < minDot)
            {
                continue;
            }

            // ----------------------------------------
            // B. LẤY ĐIỂM TIẾP XÚC GẦN MẶT SÓNG
            // ----------------------------------------

            // Chọn một điểm dọc hướng về bụi,
            // tại bán kính mà sóng vừa lan tới.
            //
            // Collider.ClosestPoint dùng để tìm
            // điểm gần nhất nằm trên/trong Collider.
            //
            // Cách này tốt hơn chỉ xét tâm bụi:
            // một bụi lớn có thể bị chạm ở mép trước
            // khi sóng tới chính giữa bụi.
            float currentRadius =
                Mathf.Clamp(
                    toRadius,
                    NearRange,
                    FarRange
                );

            Vector3 samplePoint =
                wave.origin +
                towardBush * currentRadius;

            samplePoint.y = Mathf.Clamp(
                scanCenter.y,
                bounds.min.y,
                bounds.max.y
            );

            Vector3 contactPoint =
                collider.ClosestPoint(samplePoint);

            // Đo bán kính tiếp xúc trên XZ,
            // không tính chênh lệch chiều cao.
            Vector3 radial =
                contactPoint - wave.origin;

            radial.y = 0f;

            float distance =
                radial.magnitude;

            // ----------------------------------------
            // C. KIỂM TRA DẢI BÁN KÍNH
            // ----------------------------------------

            // Sóng có độ dày, nên kiểm tra vùng
            // mở rộng quanh bán kính tâm sóng.
            if (distance <
                Mathf.Max(0f, NearRange - halfWidth))
            {
                continue;
            }

            if (distance > FarRange + halfWidth)
                continue;

            if (distance < startRadius ||
                distance > endRadius)
            {
                continue;
            }

            // Khi Collider rộng, điểm gần nhất có thể
            // lệch so với hướng tâm. Kiểm tra góc lại
            // theo hướng điểm thực sự được chọn.
            Vector3 contactDirection =
                distance > 0.000001f
                    ? radial / distance
                    : towardBush;

            if (!fullCircle &&
                Vector3.Dot(
                    wave.direction,
                    contactDirection
                ) < minDot)
            {
                continue;
            }

            // ----------------------------------------
            // D. PHÁT LÁ
            // ----------------------------------------

            // Chỉ đánh dấu sau khi đã vượt qua
            // toàn bộ kiểm tra hình học.
            wave.touchedGrass.Add(grassId);

            // Dùng lại API có sẵn.
            //
            // Mặc dù tên API là OnBulletPassed,
            // hàm thực chất nhận vị trí và hướng
            // để phát Particle lá từ prefab của bụi.
            //
            // Không đổi tên API để tránh làm hỏng
            // code Projectile đang hoạt động.
            grass.OnBulletPassed(
                contactPoint,
                contactDirection
            );

            if (logGrassInteractions)
            {
                Debug.Log(
                    "[Bat Wave] GRASS HIT: " +
                    grass.gameObject.name +
                    " | Radius: " +
                    distance.ToString("F2") +
                    " | Angle: " +
                    EffectiveAngle.ToString("F1"),
                    grass
                );
            }
        }
    }

    // ========================================================
    // 21. SHARED VISUAL RENDERING
    // ========================================================

    /// <summary>
    /// Dùng chung cho:
    /// - Attack thật.
    /// - Live Preview.
    ///
    /// Chỉ cập nhật Mesh và Gradient.
    /// Không gọi Physics, Damage hoặc Grass.
    /// </summary>
    private void RenderVisual(
        ZimboBatArcWaveVisual visual,
        Vector3 origin,
        float radius,
        float progress)
    {
        if (!visual)
            return;

        float ppu = ResolvePixelsPerUnit();

        float worldStep =
            ResolveWorldPixelStep(ppu);

        int screenStep =
            ResolveScreenPixelStep(origin, ppu);

        if (!gameplayCamera)
            gameplayCamera = Camera.main;

        visual.SetArc(
            radius,
            EffectiveWidth,
            EffectiveAngle,
            worldStep,
            CalculateAutomaticStripSegments(),
            pixelSnapMode,
            gameplayCamera,
            screenStep
        );

        visual.SetNormalizedLifetime(progress);
    }

    // ========================================================
    // 22. PIXEL HELPERS
    // ========================================================

    /// <summary>
    /// Tính số đoạn của Polygon fallback tự động.
    ///
    /// Không dùng Arc Segments trong Inspector.
    /// Real Pixel Cells bỏ qua tham số này.
    /// </summary>
    private int CalculateAutomaticStripSegments()
    {
        return Mathf.Clamp(
            Mathf.CeilToInt(EffectiveAngle * 0.6f),
            3,
            360
        );
    }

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
                0.000001f,
                renderer.sprite.pixelsPerUnit
            );
        }

        return fallbackPixelsPerUnit > 0f
            ? fallbackPixelsPerUnit
            : 16f;
    }

    private float ResolveWorldPixelStep(float ppu)
    {
        if (pixelSnapMode ==
            ZimboBatArcWaveVisual.PixelSnapMode.MatchSpritePPU)
        {
            return Mathf.Max(
                0.000001f,
                spritePixelsPerStep / ppu
            );
        }

        return Mathf.Max(
            0.000001f,
            pixelStep
        );
    }

    private int ResolveScreenPixelStep(
        Vector3 worldPosition,
        float ppu)
    {
        if (pixelSnapMode !=
            ZimboBatArcWaveVisual.PixelSnapMode.CameraScreenPixels ||
            !autoScreenPixelScale)
        {
            return Mathf.Max(1, screenPixelsPerStep);
        }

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
                Mathf.Max(0.000001f, ppu)
            );

        if (a.z <= 0f || b.z <= 0f)
            return Mathf.Max(1, screenPixelsPerStep);

        float pixelWidth =
            Vector2.Distance(
                new Vector2(a.x, a.y),
                new Vector2(b.x, b.y)
            );

        float step =
            Mathf.Round(pixelWidth) *
            Mathf.Max(1, spritePixelsPerStep);

        return Mathf.Clamp(
            Mathf.RoundToInt(step),
            1,
            65536
        );
    }

    // ========================================================
    // 23. LIVE PREVIEW
    // ========================================================

    /// <summary>
    /// Preview chỉ điều khiển Visual.
    ///
    /// Không tạo WaveState Attack.
    /// Không gọi ScanWaveHits.
    /// Không gọi ScanGrassHits.
    ///
    /// Vì vậy khi bật Preview, bụi cây không bị
    /// kích hoạt lá liên tục.
    /// </summary>
    private void UpdateLivePreview()
    {
        if (!Application.isPlaying)
            return;

        if (!enableLivePreview ||
            !wavePrefab ||
            !weaponVisual ||
            !playerMovement ||
            !weaponVisual.EquippedWeapon ||
            !weaponVisual.EquippedWeapon.IsMelee)
        {
            DestroyLivePreview();
            return;
        }

        if (previewVisual &&
            previewSourcePrefab != wavePrefab)
        {
            DestroyLivePreview();
        }

        if (!previewVisual)
            CreateLivePreview();

        if (!previewVisual)
            return;

        Vector3 aim = ResolveAimDirection();
        Vector3 origin = ResolveAttackOrigin(aim);

        Vector3 position =
            origin + Vector3.up * waveHeight;

        Quaternion rotation =
            Quaternion.LookRotation(aim, Vector3.up);

        previewVisual.transform.SetPositionAndRotation(
            position,
            rotation
        );

        float progress;

        if (livePreviewMode ==
            LivePreviewMode.HoldAtProgress)
        {
            progress =
                Mathf.Clamp01(previewProgress);
        }
        else
        {
            float elapsed =
                Time.time - previewStartedAt;

            progress = Mathf.Repeat(
                elapsed / EffectiveDuration,
                1f
            );
        }

        float radius =
            Mathf.Lerp(
                NearRange,
                FarRange,
                progress
            );

        float ppu = ResolvePixelsPerUnit();

        float worldStep =
            ResolveWorldPixelStep(ppu);

        int screenStep =
            ResolveScreenPixelStep(origin, ppu);

        int segments =
            CalculateAutomaticStripSegments();

        bool cameraScreenMode =
            pixelSnapMode ==
            ZimboBatArcWaveVisual.PixelSnapMode.CameraScreenPixels;

        bool changed =
            radius != lastPreviewRadius ||
            EffectiveWidth != lastPreviewWidth ||
            EffectiveAngle != lastPreviewAngle ||
            worldStep != lastPreviewPixelStep ||
            segments != lastPreviewSegments ||
            screenStep != lastPreviewScreenStep ||
            pixelSnapMode != lastPreviewSnapMode;

        if (cameraScreenMode &&
            (position != lastPreviewPosition ||
             rotation != lastPreviewRotation))
        {
            changed = true;
        }

        if (changed)
        {
            if (!gameplayCamera)
                gameplayCamera = Camera.main;

            previewVisual.SetArc(
                radius,
                EffectiveWidth,
                EffectiveAngle,
                worldStep,
                segments,
                pixelSnapMode,
                gameplayCamera,
                screenStep
            );

            lastPreviewRadius = radius;
            lastPreviewWidth = EffectiveWidth;
            lastPreviewAngle = EffectiveAngle;
            lastPreviewPixelStep = worldStep;

            lastPreviewSegments = segments;
            lastPreviewScreenStep = screenStep;
            lastPreviewSnapMode = pixelSnapMode;

            lastPreviewPosition = position;
            lastPreviewRotation = rotation;
        }

        previewVisual.SetNormalizedLifetime(progress);
    }

    private void CreateLivePreview()
    {
        if (!wavePrefab)
            return;

        Vector3 aim = ResolveAimDirection();
        Vector3 origin = ResolveAttackOrigin(aim);

        Vector3 position =
            origin + Vector3.up * waveHeight;

        Quaternion rotation =
            Quaternion.LookRotation(aim, Vector3.up);

        previewVisual = Instantiate(
            wavePrefab,
            position,
            rotation
        );

        previewVisual.name =
            "Bat Wave - LIVE PREVIEW (Visual Only)";

        previewSourcePrefab = wavePrefab;
        previewStartedAt = Time.time;

        ResetPreviewCache();
    }

    private void ResetPreviewCache()
    {
        lastPreviewRadius = float.NaN;
        lastPreviewWidth = float.NaN;
        lastPreviewAngle = float.NaN;
        lastPreviewPixelStep = float.NaN;

        lastPreviewSegments = -1;
        lastPreviewScreenStep = -1;
    }

    private void DestroyLivePreview()
    {
        if (previewVisual)
        {
            if (Application.isPlaying)
                Destroy(previewVisual.gameObject);
            else
                DestroyImmediate(previewVisual.gameObject);
        }

        previewVisual = null;
        previewSourcePrefab = null;

        ResetPreviewCache();
    }

    // ========================================================
    // 24. ENEMY / SURFACE DAMAGE
    // ========================================================

    /// <summary>
    /// Quét vùng damage của sóng thật.
    ///
    /// Giữ nguyên:
    /// - Enemy Health.
    /// - WeaponData meleeDamage.
    /// - Knockback.
    /// - Death Variant.
    /// - Material Impact.
    ///
    /// Không tìm Grass trong hàm này.
    /// Grass được quét riêng ở ScanGrassHits.
    /// </summary>
    private void ScanWaveHits(
        WaveState wave,
        float fromRadius,
        float toRadius)
    {
        if (EffectiveAngle <= 0f)
            return;

        EnsureColliderBuffer();

        float near = NearRange;
        float far = FarRange;
        float width = EffectiveWidth;

        Vector3 scanCenter =
            wave.origin +
            Vector3.up * hitDetectionHeight;

        int count = Physics.OverlapSphereNonAlloc(
            scanCenter,
            far + width,
            nearbyColliders,
            hitLayers,
            QueryTriggerInteraction.Collide
        );

        float halfWidth = width * 0.5f;

        float startRadius = Mathf.Max(
            near,
            Mathf.Min(fromRadius, toRadius) - halfWidth
        );

        float endRadius = Mathf.Min(
            far,
            Mathf.Max(fromRadius, toRadius) + halfWidth
        );

        bool fullCircle =
            EffectiveAngle >= 359.999f;

        float minDot = fullCircle
            ? -1f
            : Mathf.Cos(
                EffectiveAngle * 0.5f * Mathf.Deg2Rad
            );

        for (int i = 0; i < count; i++)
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

            if (distance < near ||
                distance > far)
            {
                continue;
            }

            if (distance < startRadius ||
                distance > endRadius)
            {
                continue;
            }

            Vector3 direction =
                distance > 0.000001f
                    ? toTarget / distance
                    : wave.direction;

            if (!fullCircle &&
                Vector3.Dot(
                    wave.direction,
                    direction
                ) < minDot)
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
                float waveHit =
                    wave.weapon.meleeDamage *
                    (onlineWeaponCombat
                        ? onlineWeaponCombat.MeleeDamageScale
                        : 1f);
                bool wasAlive = !health.IsDead;

                health.TakeDamage(
                    waveHit,
                    direction,
                    wave.weapon.knockbackForce,
                    wave.weapon.ResolveDeathVariant()
                );

                if (wasAlive && onlineWeaponCombat)
                    onlineWeaponCombat.OnEnemyHitServer(health, waveHit, false);
            }

            if (logWaveHits)
            {
                Debug.Log(
                    "[Bat Wave] HIT: " +
                    collider.name +
                    " | Distance: " +
                    distance.ToString("F2"),
                    collider
                );
            }
        }

        if (enableWaveDamage)
        {
            ScanWavePlayerHits(
                wave,
                near,
                far,
                startRadius,
                endRadius,
                fullCircle,
                minDot
            );
        }
    }

    private readonly List<ZimboOnlinePlayerHealth> pvpTargets =
        new List<ZimboOnlinePlayerHealth>();

    /// <summary>
    /// PvP (Friendly Fire bật, chỉ Server): sóng đòn trúng Player khác
    /// theo cùng vùng vòng cung với Zimbo. Lấy Player từ registry Server
    /// nên không phụ thuộc Collider/Layer.
    /// </summary>
    private void ScanWavePlayerHits(
        WaveState wave,
        float near,
        float far,
        float startRadius,
        float endRadius,
        bool fullCircle,
        float minDot)
    {
        if (!onlineWeaponCombat || !onlineWeaponCombat.IsServer)
            return;

        ZimboOnlinePlayerHealth.CopyPvpTargets(
            pvpTargets,
            onlineWeaponCombat.OwnerClientId
        );

        float body = ZimboOnlinePlayerHealth.PvpBodyRadius;

        foreach (ZimboOnlinePlayerHealth target in pvpTargets)
        {
            int id = target.GetInstanceID();

            if (wave.hitTargets.Contains(id))
                continue;

            Vector3 toTarget = target.transform.position - wave.origin;
            toTarget.y = 0f;

            float distance = toTarget.magnitude;

            if (distance < near - body ||
                distance > far + body ||
                distance < startRadius - body ||
                distance > endRadius + body)
            {
                continue;
            }

            Vector3 direction = distance > 0.000001f
                ? toTarget / distance
                : wave.direction;

            if (!fullCircle &&
                distance > body &&
                Vector3.Dot(wave.direction, direction) < minDot)
            {
                continue;
            }

            wave.hitTargets.Add(id);

            target.TakePvpDamageServer(
                wave.weapon.meleeDamage * onlineWeaponCombat.MeleeDamageScale,
                target.transform.position + Vector3.up * 0.5f,
                onlineWeaponCombat.OwnerClientId
            );
        }
    }

    // ========================================================
    // 25. MATERIAL IMPACT
    // ========================================================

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

    // ========================================================
    // 26. GIZMOS
    // ========================================================

    private void OnDrawGizmosSelected()
    {
        if (!showAttackGizmos ||
            EffectiveAngle <= 0f)
        {
            return;
        }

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

        Vector3 center =
            ResolvePreviewOrigin(player, aim) +
            Vector3.up * waveHeight;

        Gizmos.color =
            new Color(1f, 0.75f, 0.2f, 1f);

        int steps = Mathf.Max(
            48,
            Mathf.CeilToInt(EffectiveAngle / 3f)
        );

        Vector3 previousNear = Vector3.zero;
        Vector3 previousFar = Vector3.zero;

        for (int i = 0; i <= steps; i++)
        {
            float t = (float)i / steps;

            float degrees = Mathf.Lerp(
                -EffectiveAngle * 0.5f,
                EffectiveAngle * 0.5f,
                t
            );

            Vector3 direction =
                Quaternion.AngleAxis(
                    degrees,
                    Vector3.up
                ) * aim;

            Vector3 nearPoint =
                center + direction * NearRange;

            Vector3 farPoint =
                center + direction * FarRange;

            if (i > 0)
            {
                Gizmos.DrawLine(
                    previousNear,
                    nearPoint
                );

                Gizmos.DrawLine(
                    previousFar,
                    farPoint
                );
            }

            if (EffectiveAngle < 359.999f &&
                (i == 0 || i == steps))
            {
                Gizmos.DrawLine(
                    nearPoint,
                    farPoint
                );
            }

            previousNear = nearPoint;
            previousFar = farPoint;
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
        else if (
            originMode == WaveOriginMode.CustomTransform &&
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
            new Vector3(
                aim.z,
                0f,
                -aim.x
            );

        return anchor.position +
            right * wavePositionOffset.x +
            Vector3.up * wavePositionOffset.y +
            aim * wavePositionOffset.z;
    }

    // ========================================================
    // 27. CLEANUP
    // ========================================================

    private void OnDisable()
    {
        foreach (WaveState wave in waves)
        {
            if (!wave.visual)
                continue;

            if (Application.isPlaying)
                Destroy(wave.visual.gameObject);
            else
                DestroyImmediate(wave.visual.gameObject);
        }

        waves.Clear();

        lastAttackToken =
            float.NegativeInfinity;

        DestroyLivePreview();
    }

    // Không dùng OnValidate để tự ép các thông số.
    // Các giá trị người dùng nhập được giữ nguyên
    // trong Inspector và được xử lý an toàn khi chạy.
}
