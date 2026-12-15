using UnityEngine;

/// <summary>
/// Trạng thái lạnh trên Zimbo (thẻ Cryo Rounds).
/// - Server: giảm tốc độ chạy của Zimbo trong thời gian lạnh, hết thì trả lại.
/// - Client: chỉ hiển thị tinh thể băng (applySlow = false).
/// Trúng thêm khi đang lạnh: làm mới thời gian, giữ mức chậm mạnh nhất.
/// </summary>
[DisallowMultipleComponent]
public sealed class ZimboChillStatus : MonoBehaviour
{
    private const float MaxSlow = 0.6f;
    private const float VfxInterval = 0.18f;

    private static readonly Color IceA = new Color(0.55f, 0.85f, 1f);
    private static readonly Color IceB = new Color(0.9f, 0.97f, 1f);

    private ZimboEnemyMovement movement;
    private ZimboEnemyHealth health;
    private float appliedSlow;
    private float endTime;
    private float nextVfx;

    public static void Apply(GameObject target, float slow, float duration, bool applySlow)
    {
        if (!target || duration <= 0f)
            return;

        ZimboChillStatus status = target.GetComponent<ZimboChillStatus>();

        if (!status)
            status = target.AddComponent<ZimboChillStatus>();

        if (!status.health)
            status.health = target.GetComponent<ZimboEnemyHealth>();

        if (applySlow && slow > 0f)
        {
            if (!status.movement)
                status.movement = target.GetComponentInChildren<ZimboEnemyMovement>();

            float wanted = Mathf.Clamp(slow, 0f, MaxSlow);

            if (status.movement && wanted > status.appliedSlow)
            {
                status.Restore();
                status.movement.ApplySpeedMultiplier(1f - wanted);
                status.appliedSlow = wanted;
            }
        }

        status.endTime = Mathf.Max(status.endTime, Time.time + duration);
        status.enabled = true;
    }

    private void Restore()
    {
        if (movement && appliedSlow > 0f)
            movement.ApplySpeedMultiplier(1f / (1f - appliedSlow));

        appliedSlow = 0f;
    }

    private void OnDisable()
    {
        Restore();
    }

    private void Update()
    {
        if (Time.time >= endTime || (health && health.IsDead))
        {
            enabled = false;
            return;
        }

        if (Time.time >= nextVfx)
        {
            nextVfx = Time.time + VfxInterval;
            Vector3 position = transform.position + Vector3.up * 0.6f;
            ZimboVfx.Sparkle(position, Random.value < 0.5f ? IceA : IceB, 3, 0.45f, 0.08f);
        }
    }
}
