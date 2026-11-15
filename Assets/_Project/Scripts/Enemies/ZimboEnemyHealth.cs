
using System;
using System.Collections;
using UnityEngine;
using UnityEngine.AI;

/// <summary>
/// Quản lý HP, phản ứng bật lùi, trạng thái chết và hiệu ứng biến mất của Zimbo.
///
/// Trách nhiệm của các thành phần liên quan:
/// - ZimboEnemyMovement: điều khiển di chuyển và tìm đường khi Zimbo còn sống.
/// - ZimboEnemyVisual: hiển thị sprite và phát animation chết.
/// - NavMeshAgent: tính đường; CharacterController: xử lý dịch chuyển/va chạm.
///
/// Script này không tự gây sát thương cho Player, không xử lý AI nhận biết
/// và không tự quyết định biến thể animation chết của từng đòn đánh.
/// Các nguồn gây sát thương phải gọi TakeDamage(...) với thông số phù hợp.
/// </summary>
[DisallowMultipleComponent]
[DefaultExecutionOrder(250)]
public class ZimboEnemyHealth : MonoBehaviour
{
    /// <summary>
    /// Các cách hiển thị Zimbo biến mất sau khi animation chết hoàn tất.
    /// Đây là hiệu ứng hình ảnh; kết thúc quá trình vẫn hủy GameObject.
    /// </summary>
    public enum DisappearMode
    {
        /// <summary>Không phát hiệu ứng biến mất; hủy sau thời gian giữ xác.</summary>
        None,

        /// <summary>Thu nhỏ phần Visual theo thời gian.</summary>
        Scale,

        /// <summary>Nhấp nháy SpriteRenderer theo thời gian.</summary>
        Blink,

        /// <summary>Thu nhỏ và nhấp nháy đồng thời.</summary>
        ScaleAndBlink
    }

    [Header("1. Máu Zimbo (Health)")]

    [Tooltip(
        "HP tối đa của Zimbo khi đối tượng được khởi tạo.\n" +
        "Đơn vị: điểm máu (HP). Mặc định: 100 HP.\n" +
        "Giá trị càng cao, Zimbo cần nhận nhiều sát thương hơn mới chết.\n" +
        "Phải >= 1. CurrentHealth được đặt bằng giá trị này trong Awake.\n" +
        "Thay đổi trong Inspector khi đang Play không tự đồng bộ lại " +
        "CurrentHealth; đây là HP cơ sở, không phải thanh HP trực tiếp."
    )]
    [Min(1f)]
    [SerializeField] private float maxHealth = 100f;

    [Header("2. Bật lùi khi trúng đòn (Knockback)")]

    [Tooltip(
        "Bật/tắt hiệu ứng đẩy lùi Zimbo khi nhận sát thương mà vẫn sống.\n" +
        "Bật: dùng hướng và lực do TakeDamage(...) truyền vào.\n" +
        "Tắt: Zimbo vẫn mất HP và có thể chết, nhưng không bật lùi.\n" +
        "Không ảnh hưởng knockback của Player hoặc giá trị sát thương.\n" +
        "Đòn đánh không truyền hướng/lực hợp lệ sẽ không gây bật lùi."
    )]
    [SerializeField] private bool enableKnockback = true;

    [Tooltip(
        "Thời gian tồn tại của một lần bật lùi.\n" +
        "Đơn vị: giây. Mặc định: 0.15 giây.\n" +
        "Tăng: Zimbo bị đẩy trong thời gian dài hơn; giảm: bật lùi ngắn hơn.\n" +
        "Đặt 0 để bỏ qua bật lùi, dù Enable Knockback đang bật.\n" +
        "Quãng đường thực tế còn phụ thuộc lực truyền vào và " +
        "Knockback Falloff. Một đòn mới hợp lệ sẽ thay hướng/lực " +
        "và bắt đầu lại thời gian bật lùi."
    )]
    [Min(0f)]
    [SerializeField] private float knockbackDuration = 0.15f;

    [Tooltip(
        "Đường cong nhân vận tốc bật lùi theo tiến độ của một lần đẩy.\n" +
        "Trục ngang X: thời gian chuẩn hóa 0 = bắt đầu, 1 = kết thúc.\n" +
        "Trục dọc Y: hệ số nhân lực đẩy; 1 = 100%, 0 = dừng.\n" +
        "Mặc định: giảm dần mượt từ 1 về 0 bằng EaseInOut.\n" +
        "Kéo điểm đường cong lên làm đẩy mạnh hơn tại thời điểm đó; " +
        "kéo xuống làm đẩy yếu hơn. Giá trị Y âm được ép về 0, " +
        "còn Y > 1 có thể làm lực lớn hơn lực truyền vào.\n" +
        "Chỉ có tác dụng khi Enable Knockback bật, Duration > 0 " +
        "và đòn đánh truyền lực/hướng hợp lệ."
    )]
    [SerializeField]
    private AnimationCurve knockbackFalloff =
        AnimationCurve.EaseInOut(0f, 1f, 1f, 0f);

    [Header("3. Thời gian sau animation chết (Death)")]

    [Tooltip(
        "Thời gian giữ Zimbo nguyên trạng sau khi animation chết hoàn tất, " +
        "trước khi bắt đầu biến mất hoặc bị hủy.\n" +
        "Đơn vị: giây. Mặc định: 0.2 giây.\n" +
        "Tăng: xác Zimbo còn nhìn thấy lâu hơn; giảm: biến mất sớm hơn.\n" +
        "Đặt 0 để bỏ qua thời gian chờ thêm.\n" +
        "Không rút ngắn thời lượng animation chết. Được tính sau khi " +
        "ZimboEnemyVisual báo IsDeathFinished, không phải lúc HP về 0."
    )]
    [Min(0f)]
    [SerializeField] private float deathHoldTime = 0.2f;

    [Header("4. Hiệu ứng biến mất (Disappear)")]

    [Tooltip(
        "Chọn kiểu hiệu ứng sau animation chết và Death Hold Time.\n" +
        "None: hủy ngay, không chạy hiệu ứng.\n" +
        "Scale: phần Visual thu nhỏ dần đến Final Scale.\n" +
        "Blink: SpriteRenderer nhấp nháy theo Blink Frequency.\n" +
        "ScaleAndBlink: thu nhỏ và nhấp nháy đồng thời.\n" +
        "Mặc định: ScaleAndBlink.\n" +
        "Nếu Disappear Duration = 0 hoặc không tìm thấy Visual, " +
        "đối tượng được hủy mà không chạy hiệu ứng."
    )]
    [SerializeField] private DisappearMode disappearMode =
        DisappearMode.ScaleAndBlink;

    [Tooltip(
        "Tổng thời gian phát hiệu ứng biến mất sau Death Hold Time.\n" +
        "Đơn vị: giây. Mặc định: 0.35 giây.\n" +
        "Tăng: thu nhỏ/nhấp nháy chậm hơn; giảm: biến mất nhanh hơn.\n" +
        "Đặt 0 để hủy ngay sau thời gian giữ xác.\n" +
        "Chỉ có tác dụng khi Disappear Mode khác None và có Visual.\n" +
        "Kết thúc thời gian này, toàn bộ GameObject Zimbo bị Destroy."
    )]
    [Min(0f)]
    [SerializeField] private float disappearDuration = 0.35f;

    [Tooltip(
        "Tỷ lệ kích thước cuối của phần Visual so với kích thước gốc.\n" +
        "Đơn vị: hệ số từ 0 đến 1. Mặc định: 0 = thu nhỏ về 0%.\n" +
        "0.5 = còn 50% kích thước; 1 = không thay đổi kích thước.\n" +
        "Chỉ có tác dụng với Disappear Mode = Scale hoặc ScaleAndBlink.\n" +
        "Chỉ scale Visual Root (hoặc Transform chứa sprite dự phòng), " +
        "không scale Transform gốc của Zimbo."
    )]
    [Range(0f, 1f)]
    [SerializeField] private float finalScale = 0f;

    [Tooltip(
        "Tần số chu kỳ nhấp nháy của SpriteRenderer khi biến mất.\n" +
        "Đơn vị: chu kỳ sáng/tắt mỗi giây. Mặc định: 12.\n" +
        "Tăng: nhấp nháy nhanh hơn; giảm: nhấp nháy chậm hơn.\n" +
        "Một chu kỳ gồm hai lần chuyển trạng thái bật/tắt; " +
        "mã dùng Blink Frequency * 2 để tính những lần chuyển này.\n" +
        "Giá trị tối thiểu: 1. Chỉ có tác dụng với Blink hoặc " +
        "ScaleAndBlink, và khi tìm thấy SpriteRenderer.\n" +
        "Đây là hiệu ứng bật/tắt renderer, không đổi màu sprite."
    )]
    [Min(1f)]
    [SerializeField] private float blinkFrequency = 12f;

    [Header("5. Nhật ký kiểm tra (Debug)")]

    [Tooltip(
        "Bật ghi thông tin mỗi lần Zimbo nhận sát thương hợp lệ.\n" +
        "Console hiển thị tên Zimbo, HP hiện tại/HP tối đa " +
        "và biến thể animation chết được yêu cầu.\n" +
        "Mặc định: tắt. Không thay đổi sát thương hoặc AI.\n" +
        "Chỉ bật lúc kiểm thử; nhiều Zimbo nhận damage liên tục " +
        "có thể tạo nhiều log và làm khó theo dõi Console."
    )]
    [SerializeField] private bool logDamage = false;

    /// <summary>HP tối đa cấu hình của Zimbo.</summary>
    public float MaxHealth => maxHealth;

    /// <summary>HP hiện tại; bắt đầu bằng MaxHealth khi Awake.</summary>
    public float CurrentHealth { get; private set; }

    /// <summary>True ngay sau khi HP xuống 0 và Die(...) được gọi.</summary>
    public bool IsDead { get; private set; }

    /// <summary>
    /// True khi Zimbo đang chịu Knockback hợp lệ.
    /// Damage không kèm lực hoặc hướng Knockback sẽ không bật trạng thái này.
    /// Dùng để hủy đòn tấn công đang phát mà không hủy vì damage thường.
    /// </summary>
    public bool IsKnockedBack =>
        !IsDead &&
        enableKnockback &&
        knockbackTimer > 0f &&
        controller != null &&
        controller.enabled;

    /// <summary>
    /// Phát khi nhận sát thương hợp lệ; tham số là (HP hiện tại, HP tối đa).
    /// </summary>
    public event Action<float, float> HealthChanged;

    /// <summary>
    /// Phát đúng một lần khi Die(...) xảy ra, trước quá trình biến mất.
    /// </summary>
    public event Action Died;

    // Tham chiếu tới các component đang có trên cùng GameObject Zimbo.
    private ZimboEnemyMovement movement;
    private ZimboEnemyVisual enemyVisual;
    private NavMeshAgent agent;
    private CharacterController controller;

    // Chỉ thao tác phần hình ảnh khi chết, không thay đổi kích thước collider.
    private Transform visualTransform;
    private SpriteRenderer spriteRenderer;
    private Vector3 originalScale;

    // Dữ liệu của lần knockback gần nhất. Mỗi lần trúng đòn hợp lệ sẽ ghi đè.
    private Vector3 knockbackDirection;
    private float knockbackSpeed;
    private float knockbackTimer;

    private void Awake()
    {
        // Khởi tạo HP trước khi những script khác bắt đầu sử dụng đối tượng.
        CurrentHealth = Mathf.Max(1f, maxHealth);

        movement = GetComponent<ZimboEnemyMovement>();
        enemyVisual = GetComponent<ZimboEnemyVisual>();
        agent = GetComponent<NavMeshAgent>();
        controller = GetComponent<CharacterController>();

        // Ưu tiên tham chiếu do ZimboEnemyVisual quản lý để hiệu ứng
        // biến mất dùng cùng một sprite/visual với animation chết.
        if (enemyVisual)
        {
            visualTransform = enemyVisual.VisualRoot;
            spriteRenderer = enemyVisual.MainSpriteRenderer;
        }

        if (!spriteRenderer)
        {
            spriteRenderer =
                GetComponentInChildren<SpriteRenderer>(true);
        }

        if (!visualTransform && spriteRenderer)
            visualTransform = spriteRenderer.transform;

        // Lưu scale ban đầu; không nhân dồn qua các frame biến mất.
        if (visualTransform)
            originalScale = visualTransform.localScale;
    }

    private void Update()
    {
        // Không tiếp tục đẩy lùi Zimbo đã chết hoặc khi tính năng đã tắt.
        if (IsDead || !enableKnockback)
            return;

        if (knockbackTimer <= 0f ||
            !controller ||
            !controller.enabled)
        {
            return;
        }

        // Chuẩn hóa tiến độ về khoảng 0..1 để đọc AnimationCurve.
        // knockbackTimer giảm dần, nên thời gian chuẩn hóa tăng dần.
        float duration =
            Mathf.Max(0.001f, knockbackDuration);

        float normalizedTime =
            1f - knockbackTimer / duration;

        // Chặn hệ số âm để không vô tình đảo ngược chiều đẩy.
        float multiplier = Mathf.Max(
            0f,
            knockbackFalloff.Evaluate(normalizedTime)
        );

        // KnockbackSpeed là lực/tốc độ do đòn đánh truyền vào;
        // nhân deltaTime để dịch chuyển không phụ thuộc FPS.
        // Chiều Y đã bị bỏ khi nhận đòn: Zimbo chỉ lùi trên mặt phẳng XZ.
        Vector3 displacement =
            knockbackDirection *
            knockbackSpeed *
            multiplier *
            Time.deltaTime;

        controller.Move(displacement);

        // NavMeshAgent chỉ tính đường. Đồng bộ vị trí mô phỏng với
        // CharacterController sau khi bị đẩy để tránh lệch đường đi.
        if (agent && agent.enabled && agent.isOnNavMesh)
        {
            agent.nextPosition = transform.position;
        }

        knockbackTimer = Mathf.Max(
            0f,
            knockbackTimer - Time.deltaTime
        );
    }

    /// <summary>
    /// Gây sát thương HP thuần, không truyền hướng hoặc lực bật lùi.
    /// </summary>
    /// <param name="amount">Lượng HP bị trừ, đơn vị điểm HP.</param>
    public void TakeDamage(float amount)
    {
        TakeDamage(
            amount,
            Vector3.zero,
            0f,
            ZimboDeathVariant.Auto
        );
    }

    /// <summary>
    /// Gây sát thương và tùy chọn đẩy lùi. Biến thể chết để Auto.
    /// </summary>
    /// <param name="amount">Lượng HP bị trừ.</param>
    /// <param name="hitDirection">Hướng đẩy lùi trong World, dùng trục XZ.</param>
    /// <param name="knockbackForce">Lực/tốc độ đẩy, phải lớn hơn 0 để có hiệu lực.</param>
    public void TakeDamage(
        float amount,
        Vector3 hitDirection,
        float knockbackForce)
    {
        TakeDamage(
            amount,
            hitDirection,
            knockbackForce,
            ZimboDeathVariant.Auto
        );
    }

    /// <summary>
    /// API nhận sát thương đầy đủ được Projectile hoặc vũ khí gọi.
    /// Nếu HP về 0, chuyển sang chết ngay, không thực hiện knockback.
    /// Không cộng dồn lực: đòn mới thay thế lượt bật lùi đang chạy.
    /// </summary>
    /// <param name="amount">Lượng HP trừ, phải lớn hơn 0.</param>
    /// <param name="hitDirection">Hướng bật lùi dạng vector World.</param>
    /// <param name="knockbackForce">Lực bật lùi; 0 nghĩa là không bật lùi.</param>
    /// <param name="deathVariant">Kiểu animation chết do nguồn sát thương chọn.</param>
    public void TakeDamage(
        float amount,
        Vector3 hitDirection,
        float knockbackForce,
        ZimboDeathVariant deathVariant)
    {
        // Tránh nhận damage sau khi chết và bỏ các đòn có damage <= 0.
        if (IsDead || amount <= 0f)
            return;

        CurrentHealth = Mathf.Max(
            0f,
            CurrentHealth - amount
        );

        // Thông báo ngay cho các hệ thống đang theo dõi HP.
        HealthChanged?.Invoke(
            CurrentHealth,
            maxHealth
        );

        if (logDamage)
        {
            Debug.Log(
                "[Zimbo Health] " +
                name + ": " +
                CurrentHealth + "/" + maxHealth +
                " | Death: " + deathVariant,
                this
            );
        }

        if (CurrentHealth <= 0f)
        {
            Die(deathVariant);
            return;
        }

        // Chỉ gây bật lùi khi Zimbo còn sống sau đòn đánh.
        ApplyKnockback(
            hitDirection,
            knockbackForce
        );
    }

    /// <summary>
    /// Chuẩn hóa hướng đẩy trên mặt phẳng XZ và lưu trạng thái knockback.
    /// Đây là phần khởi tạo; dịch chuyển thực tế chạy trong Update().
    /// </summary>
    private void ApplyKnockback(
        Vector3 direction,
        float force)
    {
        if (!enableKnockback ||
            force <= 0f ||
            knockbackDuration <= 0f)
        {
            return;
        }

        direction.y = 0f;

        // Vector gần bằng 0 không có hướng đẩy đáng tin cậy.
        if (direction.sqrMagnitude < 0.0001f)
            return;

        knockbackDirection = direction.normalized;
        knockbackSpeed = force;
        knockbackTimer = knockbackDuration;
    }

    /// <summary>
    /// Khóa trạng thái chết một lần, ngừng Movement/NavMesh,
    /// phát animation Death, vô hiệu hóa va chạm, phát event Died
    /// rồi mới bắt đầu Coroutine chờ biến mất.
    /// </summary>
    private void Die(ZimboDeathVariant deathVariant)
    {
        if (IsDead)
            return;

        IsDead = true;
        knockbackTimer = 0f;

        // Dừng AI/di chuyển để Zimbo không còn đuổi Player.
        if (movement)
            movement.enabled = false;

        if (agent && agent.enabled)
        {
            if (agent.isOnNavMesh)
                agent.ResetPath();

            agent.enabled = false;
        }

        // Không tắt Visual vì ZimboEnemyVisual phải tiếp tục phát Death.
        if (enemyVisual)
            enemyVisual.PlayDeath(deathVariant);

        // Zimbo chết không tiếp tục chặn Projectile hoặc va chạm vật lý.
        // Chỉ vô hiệu hóa Collider; không hủy visual ngay lúc chết.
        foreach (Collider hitbox in
            GetComponentsInChildren<Collider>())
        {
            hitbox.enabled = false;
        }

        // Các hệ thống theo dõi cái chết có thể nhận thông báo tại đây.
        Died?.Invoke();

        StartCoroutine(DeathSequence());
    }

    /// <summary>
    /// Chờ animation Death, giữ xác theo Inspector, phát hiệu ứng biến mất
    /// (nếu bật) và hủy GameObject khi kết thúc.
    /// </summary>
    private IEnumerator DeathSequence()
    {
        // Chờ Visual hoàn tất animation để không cắt ngang các frame chết.
        if (enemyVisual &&
            enemyVisual.isActiveAndEnabled)
        {
            while (
                enemyVisual &&
                enemyVisual.isActiveAndEnabled &&
                !enemyVisual.IsDeathFinished)
            {
                yield return null;
            }
        }

        // Khoảng dừng này bắt đầu SAU animation chết.
        if (deathHoldTime > 0f)
        {
            yield return new WaitForSeconds(
                deathHoldTime
            );
        }

        // None/Duration=0/thiếu Visual: kết thúc mà không chạy fade.
        if (disappearMode == DisappearMode.None ||
            disappearDuration <= 0f ||
            !visualTransform)
        {
            Destroy(gameObject);
            yield break;
        }

        bool useScale =
            disappearMode == DisappearMode.Scale ||
            disappearMode == DisappearMode.ScaleAndBlink;

        bool useBlink =
            disappearMode == DisappearMode.Blink ||
            disappearMode == DisappearMode.ScaleAndBlink;

        float elapsed = 0f;

        while (elapsed < disappearDuration)
        {
            elapsed += Time.deltaTime;

            float t = Mathf.Clamp01(
                elapsed / disappearDuration
            );

            if (useScale)
            {
                // Lerp từ 100% scale gốc tới tỷ lệ Final Scale.
                // Chỉ thay đổi Transform Visual, không đổi collider gốc.
                float scaleMultiplier =
                    Mathf.Lerp(1f, finalScale, t);

                visualTransform.localScale =
                    originalScale * scaleMultiplier;
            }

            if (useBlink && spriteRenderer)
            {
                // Nhân 2: mỗi chu kỳ có một pha hiện và một pha ẩn.
                // Chỉ bật/tắt renderer, không can thiệp màu/material.
                bool visible =
                    Mathf.FloorToInt(
                        elapsed * blinkFrequency * 2f
                    ) % 2 == 0;

                spriteRenderer.enabled = visible;
            }

            yield return null;
        }

        // Kết thúc dứt điểm để tránh giữ đối tượng chết trong Scene.
        Destroy(gameObject);
    }

    /// <summary>
    /// Giữ các giá trị Inspector trong phạm vi hợp lệ khi chỉnh ở Editor.
    /// Giữ nguyên giới hạn và default của script gốc để tương thích prefab.
    /// </summary>
    private void OnValidate()
    {
        maxHealth = Mathf.Max(1f, maxHealth);

        knockbackDuration =
            Mathf.Max(0f, knockbackDuration);

        deathHoldTime =
            Mathf.Max(0f, deathHoldTime);

        disappearDuration =
            Mathf.Max(0f, disappearDuration);

        finalScale = Mathf.Clamp01(finalScale);

        blinkFrequency =
            Mathf.Max(1f, blinkFrequency);
    }
}
