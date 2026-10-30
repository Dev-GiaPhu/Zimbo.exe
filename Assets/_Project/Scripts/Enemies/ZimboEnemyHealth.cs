
using System;
using System.Collections;
using UnityEngine;
using UnityEngine.AI;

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

    [Header("1. Health")]
    [Min(1f)]
    [SerializeField] private float maxHealth = 100f;

    [Header("2. Knockback")]
    [SerializeField] private bool enableKnockback = true;

    [Min(0f)]
    [SerializeField] private float knockbackDuration = 0.15f;

    [SerializeField]
    private AnimationCurve knockbackFalloff =
        AnimationCurve.EaseInOut(0f, 1f, 1f, 0f);

    [Header("3. Death")]
    [Min(0f)]
    [SerializeField] private float deathHoldTime = 0.2f;

    [Header("4. Disappear")]
    [SerializeField] private DisappearMode disappearMode =
        DisappearMode.ScaleAndBlink;

    [Min(0f)]
    [SerializeField] private float disappearDuration = 0.35f;

    [Range(0f, 1f)]
    [SerializeField] private float finalScale = 0f;

    [Min(1f)]
    [SerializeField] private float blinkFrequency = 12f;

    [Header("5. Debug")]
    [SerializeField] private bool logDamage = false;

    public float MaxHealth => maxHealth;
    public float CurrentHealth { get; private set; }
    public bool IsDead { get; private set; }

    public event Action<float, float> HealthChanged;
    public event Action Died;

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

    private void Awake()
    {
        CurrentHealth = Mathf.Max(1f, maxHealth);

        movement = GetComponent<ZimboEnemyMovement>();
        enemyVisual = GetComponent<ZimboEnemyVisual>();
        agent = GetComponent<NavMeshAgent>();
        controller = GetComponent<CharacterController>();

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
        {
            agent.nextPosition = transform.position;
        }

        knockbackTimer = Mathf.Max(
            0f,
            knockbackTimer - Time.deltaTime
        );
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

    public void TakeDamage(
        float amount,
        Vector3 hitDirection,
        float knockbackForce,
        ZimboDeathVariant deathVariant)
    {
        if (IsDead || amount <= 0f)
            return;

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

        // Không tắt Visual vì nó phát Death.
        if (enemyVisual)
            enemyVisual.PlayDeath(deathVariant);

        // Zimbo chết không tiếp tục chặn Projectile.
        foreach (Collider hitbox in
            GetComponentsInChildren<Collider>())
        {
            hitbox.enabled = false;
        }

        Died?.Invoke();

        StartCoroutine(DeathSequence());
    }

    private IEnumerator DeathSequence()
    {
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

        if (deathHoldTime > 0f)
        {
            yield return new WaitForSeconds(
                deathHoldTime
            );
        }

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

        Destroy(gameObject);
    }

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
