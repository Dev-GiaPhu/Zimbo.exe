using UnityEngine;

/// <summary>
/// Trạng thái cháy trên Zimbo (thẻ Incendiary Rounds).
/// - Server: gây sát thương theo nhịp trong thời gian cháy.
/// - Client: chỉ hiển thị lửa (dealDamage = false).
/// Trúng thêm khi đang cháy sẽ làm mới thời gian cháy, không cộng dồn sát thương.
/// </summary>
[DisallowMultipleComponent]
public sealed class ZimboBurnStatus : MonoBehaviour
{
    private const float TickInterval = 0.5f;
    private const float VfxInterval = 0.12f;

    private static readonly Color FireA = new Color(1f, 0.5f, 0.12f);
    private static readonly Color FireB = new Color(1f, 0.85f, 0.3f);
    private static readonly Color Smoke = new Color(0.22f, 0.2f, 0.18f);

    private ZimboEnemyHealth health;
    private float damagePerSecond;
    private bool dealDamage;
    private float endTime;
    private float nextTick;
    private float nextVfx;

    public static void Apply(GameObject target, float damagePerSecond, float duration, bool dealDamage)
    {
        if (!target || duration <= 0f)
            return;

        ZimboBurnStatus status = target.GetComponent<ZimboBurnStatus>();

        if (!status)
            status = target.AddComponent<ZimboBurnStatus>();

        if (!status.health)
            status.health = target.GetComponent<ZimboEnemyHealth>();

        if (dealDamage && damagePerSecond > 0f)
        {
            if (!status.dealDamage)
                status.nextTick = Time.time + TickInterval;

            status.dealDamage = true;
            status.damagePerSecond = Mathf.Max(status.damagePerSecond, damagePerSecond);
        }

        status.endTime = Mathf.Max(status.endTime, Time.time + duration);
        status.enabled = true;
    }

    private void Update()
    {
        if (Time.time >= endTime || (health && health.IsDead))
        {
            dealDamage = false;
            damagePerSecond = 0f;
            enabled = false;
            return;
        }

        if (dealDamage && Time.time >= nextTick)
        {
            nextTick += TickInterval;

            if (health)
                health.TakeDamage(damagePerSecond * TickInterval);
        }

        if (Time.time >= nextVfx)
        {
            nextVfx = Time.time + VfxInterval;
            Vector3 position = transform.position + Vector3.up * 0.7f;
            ZimboVfx.Sparkle(position, Random.value < 0.5f ? FireA : FireB, 3, 0.35f, 0.11f);

            if (Random.value < 0.35f)
                ZimboVfx.Dust(position + Vector3.up * 0.3f, Smoke, 1, 0.4f, 0.3f);
        }
    }
}
