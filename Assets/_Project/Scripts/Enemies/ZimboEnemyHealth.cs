
using System;
using System.Collections;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.AI;

/// <summary>
/// Quản lý HP, Knockback, Death và biến mất của Zimbo.
/// Giữ nguyên hoạt động Offline.
///
/// Online:
/// - Chỉ Server được gây damage.
/// - Báo thời điểm bắt đầu biến mất cho Network Bridge.
/// - Server Despawn NetworkObject sau toàn bộ hiệu ứng.
/// </summary>
[DisallowMultipleComponent]
[DefaultExecutionOrder(250)]
public class ZimboEnemyHealth : MonoBehaviour
{
    public enum DisappearMode
    {
        None,
        Scale,
        Blink,
        ScaleAndBlink
    }

    [Header("1. Máu Zimbo (Health)")]

    [Tooltip(
        "HP tối đa khi Zimbo được khởi tạo.\n" +
        "Đơn vị: điểm HP. Mặc định: 100.\n" +
        "Phải lớn hơn hoặc bằng 1.\n" +
        "HP hiện tại bắt đầu bằng MaxHP.\n" +
        "Không tự thay đổi HP runtime khi sửa Inspector."
    )]
    [Min(1f)]
    [SerializeField] private float maxHealth = 100f;

    [Header("2. Bật lùi khi trúng đòn (Knockback)")]

    [Tooltip(
        "Bật/tắt Knockback khi Zimbo nhận damage.\n" +
        "Chỉ có tác dụng khi Zimbo còn sống.\n" +
        "Đòn đánh cần truyền hướng và lực hợp lệ.\n" +
        "Không ảnh hưởng Knockback của Player."
    )]
    [SerializeField] private bool enableKnockback = true;

    [Tooltip(
        "Thời gian bật lùi của Zimbo.\n" +
        "Đơn vị: giây. Mặc định: 0.15.\n" +
        "0: không thực hiện Knockback.\n" +
        "Đòn mới hợp lệ thay thế đòn Knockback đang chạy."
    )]
    [Min(0f)]
    [SerializeField] private float knockbackDuration = 0.15f;

    [Tooltip(
        "Đường cong giảm vận tốc Knockback.\n" +
        "X: tiến độ thời gian, từ 0 đến 1.\n" +
        "Y: hệ số nhân lực Knockback.\n" +
        "Mặc định giảm mượt từ 1 về 0.\n" +
        "Giá trị âm được ép về 0 khi tính toán."
    )]
    [SerializeField]
    private AnimationCurve knockbackFalloff =
        AnimationCurve.EaseInOut(0f, 1f, 1f, 0f);

    [Header("3. Thời gian sau animation chết (Death)")]

    [Tooltip(
        "Thời gian giữ hình ảnh Zimbo sau khi\n" +
        "Death Animation đã phát xong.\n" +
        "Đơn vị: giây. Mặc định: 0.2.\n" +
        "Hết thời gian mới bắt đầu hiệu ứng biến mất.\n" +
        "0: không giữ thêm sau Death Animation."
    )]
    [Min(0f)]
    [SerializeField] private float deathHoldTime = 0.2f;

    [Header("4. Hiệu ứng biến mất (Disappear)")]

    [Tooltip(
        "Chọn kiểu biến mất sau Death Animation.\n" +
        "None: kết thúc ngay sau thời gian giữ xác.\n" +
        "Scale: thu nhỏ Visual.\n" +
        "Blink: nhấp nháy SpriteRenderer.\n" +
        "ScaleAndBlink: kết hợp cả hai.\n" +
        "Online và Offline sử dụng cùng thiết lập."
    )]
    [SerializeField]
    private DisappearMode disappearMode =
        DisappearMode.ScaleAndBlink;

    [Tooltip(
        "Thời lượng hiệu ứng biến mất.\n" +
        "Đơn vị: giây. Mặc định: 0.35.\n" +
        "0: kết thúc ngay sau thời gian giữ xác.\n" +
        "Sau thời gian này Server Despawn Zimbo Online,\n" +
        "hoặc Destroy GameObject trong chế độ Offline."
    )]
    [Min(0f)]
    [SerializeField] private float disappearDuration = 0.35f;

    [Tooltip(
        "Tỷ lệ kích thước Visual ở cuối hiệu ứng.\n" +
        "0 = thu nhỏ hoàn toàn.\n" +
        "0.5 = còn 50% kích thước gốc.\n" +
        "1 = không thu nhỏ.\n" +
        "Chỉ dùng với Scale hoặc ScaleAndBlink.\n" +
        "Không thay đổi kích thước Collider."
    )]
    [Range(0f, 1f)]
    [SerializeField] private float finalScale = 0f;

    [Tooltip(
        "Tần số nhấp nháy khi Zimbo biến mất.\n" +
        "Đơn vị: chu kỳ sáng/tắt mỗi giây.\n" +
        "Mặc định: 12.\n" +
        "Mỗi chu kỳ gồm một pha hiện và một pha ẩn.\n" +
        "Chỉ dùng với Blink hoặc ScaleAndBlink."
    )]
    [Min(1f)]
    [SerializeField] private float blinkFrequency = 12f;

    [Header("5. Nhật ký kiểm tra (Debug)")]

    [Tooltip(
        "Ghi Console khi Zimbo nhận sát thương,\n" +
        "thay đổi HP hoặc chết.\n" +
        "Không thay đổi gameplay.\n" +
        "Nên tắt khi có nhiều Zimbo."
    )]
    [SerializeField] private bool logDamage = false;

    public float MaxHealth => maxHealth;
    public float CurrentHealth { get; private set; }

    /// <summary>Server, trước khi Spawn: nhân máu tối đa (ADV-DF-36 Blood Moon).</summary>
    public void ApplyHealthMultiplier(float multiplier)
    {
        maxHealth = Mathf.Max(1f, maxHealth * Mathf.Max(0.1f, multiplier));
        CurrentHealth = maxHealth;
    }
    public bool IsDead { get; private set; }

    public bool IsKnockedBack =>
        !IsDead &&
        enableKnockback &&
        knockbackTimer > 0f &&
        controller != null &&
        controller.enabled;

    // API chỉ đọc phục vụ đồng bộ hiệu ứng Online.
    public DisappearMode CurrentDisappearMode =>
        disappearMode;

    public float DisappearDuration =>
        disappearDuration;

    public float DisappearFinalScale =>
        finalScale;

    public float DisappearBlinkFrequency =>
        blinkFrequency;

    public event Action<float, float> HealthChanged;
    public event Action Died;

    /// <summary>
    /// Phát sau Death Animation và Death Hold Time,
    /// ngay khi bắt đầu Blink hoặc Scale.
    ///
    /// Network Bridge nhận sự kiện để đồng bộ
    /// thời điểm hiệu ứng tới mọi Client.
    /// </summary>
    public event Action DisappearanceStarted;

    private ZimboEnemyMovement movement;
    private ZimboEnemyVisual enemyVisual;
    private NavMeshAgent agent;
    private CharacterController controller;

    private Transform visualTransform;
    private SpriteRenderer spriteRenderer;
    private Vector3 originalScale;

    private Vector3 knockbackDirection;
    private float knockbackSpeed;
    private float knockbackTimer;

    private NetworkObject networkObject;

    private void Awake()
    {
        CurrentHealth = Mathf.Max(1f, maxHealth);

        movement = GetComponent<ZimboEnemyMovement>();
        enemyVisual = GetComponent<ZimboEnemyVisual>();
        agent = GetComponent<NavMeshAgent>();
        controller = GetComponent<CharacterController>();
        networkObject = GetComponent<NetworkObject>();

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

        if (visualTransform)
            originalScale = visualTransform.localScale;
    }

    private void Update()
    {
        // Client không mô phỏng HP hoặc Knockback.
        if (!HasGameplayAuthority())
            return;

        if (IsDead || !enableKnockback)
            return;

        if (knockbackTimer <= 0f ||
            !controller ||
            !controller.enabled)
        {
            return;
        }

        float duration =
            Mathf.Max(0.001f, knockbackDuration);

        float normalizedTime =
            1f - knockbackTimer / duration;

        float multiplier = Mathf.Max(
            0f,
            knockbackFalloff.Evaluate(normalizedTime)
        );

        Vector3 displacement =
            knockbackDirection *
            knockbackSpeed *
            multiplier *
            Time.deltaTime;

        controller.Move(displacement);

        if (agent && agent.enabled && agent.isOnNavMesh)
            agent.nextPosition = transform.position;

        knockbackTimer = Mathf.Max(
            0f,
            knockbackTimer - Time.deltaTime
        );
    }

    /// <summary>
    /// Offline không có NetworkObject được Spawn.
    /// Online chỉ Server được thay đổi HP và vật lý.
    /// </summary>
    private bool HasGameplayAuthority()
    {
        if (!networkObject || !networkObject.IsSpawned)
            return true;

        NetworkManager manager = NetworkManager.Singleton;

        return manager != null && manager.IsServer;
    }

    public void TakeDamage(float amount)
    {
        TakeDamage(
            amount,
            Vector3.zero,
            0f,
            ZimboDeathVariant.Auto
        );
    }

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
    /// Xử lý damage và Knockback hiện có.
    /// Khi HP về 0, phát animation chết trước.
    /// Chỉ Server xử lý damage của Zimbo Online.
    /// </summary>
    public void TakeDamage(
        float amount,
        Vector3 hitDirection,
        float knockbackForce,
        ZimboDeathVariant deathVariant)
    {
        if (!HasGameplayAuthority() ||
            IsDead ||
            amount <= 0f ||
            float.IsNaN(amount) ||
            float.IsInfinity(amount))
        {
            return;
        }

        CurrentHealth = Mathf.Max(
            0f,
            CurrentHealth - amount
        );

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

        ApplyKnockback(
            hitDirection,
            knockbackForce
        );
    }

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

        if (direction.sqrMagnitude < 0.0001f)
            return;

        knockbackDirection = direction.normalized;
        knockbackSpeed = force;
        knockbackTimer = knockbackDuration;
    }

    private void Die(ZimboDeathVariant deathVariant)
    {
        if (IsDead)
            return;

        IsDead = true;
        knockbackTimer = 0f;

        if (movement)
            movement.enabled = false;

        if (agent && agent.enabled)
        {
            if (agent.isOnNavMesh)
                agent.ResetPath();

            agent.enabled = false;
        }

        // Death Animation phải hoàn tất trước khi Despawn.
        if (enemyVisual)
            enemyVisual.PlayDeath(deathVariant);

        // Giữ đúng cơ chế bỏ va chạm khi Zimbo chết.
        foreach (
            Collider hitbox in
            GetComponentsInChildren<Collider>()
        )
        {
            hitbox.enabled = false;
        }

        Died?.Invoke();

        StartCoroutine(DeathSequence());
    }

    private IEnumerator DeathSequence()
    {
        // Đợi toàn bộ animation chết kết thúc.
        if (enemyVisual && enemyVisual.isActiveAndEnabled)
        {
            while (
                enemyVisual &&
                enemyVisual.isActiveAndEnabled &&
                !enemyVisual.IsDeathFinished)
            {
                yield return null;
            }
        }

        if (deathHoldTime > 0f)
            yield return new WaitForSeconds(deathHoldTime);

        if (disappearMode == DisappearMode.None ||
            disappearDuration <= 0f ||
            !visualTransform)
        {
            DespawnOrDestroy();
            yield break;
        }

        // Bắt đầu đồng bộ thời điểm biến mất.
        // Client sẽ tự phát Blink/Scale với thời gian Server.
        DisappearanceStarted?.Invoke();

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
                float scaleMultiplier =
                    Mathf.Lerp(1f, finalScale, t);

                visualTransform.localScale =
                    originalScale * scaleMultiplier;
            }

            if (useBlink && spriteRenderer)
            {
                bool visible =
                    Mathf.FloorToInt(
                        elapsed * blinkFrequency * 2f
                    ) % 2 == 0;

                spriteRenderer.enabled = visible;
            }

            yield return null;
        }

        DespawnOrDestroy();
    }

    /// <summary>
    /// Kết thúc vòng đời Zimbo.
    ///
    /// Online: Server gửi Despawn tới mọi Client
    /// và hủy GameObject đúng quy trình NGO.
    ///
    /// Offline: giữ hành vi Destroy như cũ.
    /// </summary>
    private void DespawnOrDestroy()
    {
        if (networkObject && networkObject.IsSpawned)
        {
            NetworkManager manager = NetworkManager.Singleton;

            if (manager != null && manager.IsServer)
            {
                networkObject.Despawn(true);
            }

            // Tuyệt đối không Destroy NetworkObject đang
            // được Spawn từ phía Client.
            return;
        }

        Destroy(gameObject);
    }

    private void OnValidate()
    {
        maxHealth = Mathf.Max(1f, maxHealth);
        knockbackDuration = Mathf.Max(0f, knockbackDuration);
        deathHoldTime = Mathf.Max(0f, deathHoldTime);
        disappearDuration = Mathf.Max(0f, disappearDuration);
        finalScale = Mathf.Clamp01(finalScale);
        blinkFrequency = Mathf.Max(1f, blinkFrequency);
    }
}
