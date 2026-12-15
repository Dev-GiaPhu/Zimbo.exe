using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Đám khói độc để lại khi lướt (thẻ Toxic Trail).
/// - Server: gây sát thương cho Zimbo trong bán kính theo nhịp.
/// - Client: chỉ hiển thị khói (dealDamage = false).
/// Mỗi Zimbo chỉ nhận 1 nhịp sát thương mỗi TickInterval dù đứng trong nhiều đám khói.
/// </summary>
public sealed class ZimboToxicCloud : MonoBehaviour
{
    public const float Lifetime = 3f;
    public const float Radius = 1.4f;
    private const float TickInterval = 0.5f;
    private const float VfxInterval = 0.2f;

    private static readonly Color Gas = new Color(0.45f, 0.9f, 0.25f);
    private static readonly Color GasDark = new Color(0.28f, 0.6f, 0.2f);
    private static readonly Collider[] Buffer = new Collider[64];
    private static readonly Dictionary<ZimboEnemyHealth, float> NextHitTime =
        new Dictionary<ZimboEnemyHealth, float>();
    private static readonly List<ZimboEnemyHealth> StaleKeys = new List<ZimboEnemyHealth>();

    private float damagePerSecond;
    private bool dealDamage;
    private float endTime;
    private float nextTick;
    private float nextVfx;

    public static void Spawn(Vector3 position, float damagePerSecond, bool dealDamage)
    {
        GameObject cloudObject = new GameObject("ZimboToxicCloud");
        cloudObject.transform.position = position;

        ZimboToxicCloud cloud = cloudObject.AddComponent<ZimboToxicCloud>();
        cloud.damagePerSecond = Mathf.Max(0f, damagePerSecond);
        cloud.dealDamage = dealDamage && damagePerSecond > 0f;
        cloud.endTime = Time.time + Lifetime;
        cloud.nextTick = Time.time;

        ZimboVfx.Dust(position + Vector3.up * 0.3f, Gas, 6, 1.1f, Radius);
    }

    private void Update()
    {
        if (Time.time >= endTime)
        {
            Destroy(gameObject);
            return;
        }

        if (dealDamage && Time.time >= nextTick)
        {
            nextTick = Time.time + TickInterval;
            DamageEnemies();
        }

        if (Time.time >= nextVfx)
        {
            nextVfx = Time.time + VfxInterval;
            Vector2 offset = Random.insideUnitCircle * Radius * 0.6f;
            Vector3 position = transform.position + new Vector3(offset.x, 0.25f, offset.y);
            ZimboVfx.Dust(position, Random.value < 0.5f ? Gas : GasDark, 2, 0.9f, 0.5f);
        }
    }

    private void DamageEnemies()
    {
        int count = Physics.OverlapSphereNonAlloc(
            transform.position + Vector3.up * 0.5f,
            Radius,
            Buffer,
            ~0,
            QueryTriggerInteraction.Collide
        );

        float now = Time.time;

        for (int i = 0; i < count; i++)
        {
            Collider hit = Buffer[i];
            Buffer[i] = null;

            if (!hit)
                continue;

            ZimboEnemyHealth enemy = hit.GetComponentInParent<ZimboEnemyHealth>();

            if (!enemy || enemy.IsDead)
                continue;

            if (NextHitTime.TryGetValue(enemy, out float next) && now < next)
                continue;

            NextHitTime[enemy] = now + TickInterval * 0.95f;
            enemy.TakeDamage(damagePerSecond * TickInterval);
        }

        if (NextHitTime.Count > 256)
            CleanUp(now);
    }

    private static void CleanUp(float now)
    {
        StaleKeys.Clear();

        foreach (KeyValuePair<ZimboEnemyHealth, float> pair in NextHitTime)
        {
            if (!pair.Key || pair.Key.IsDead || pair.Value < now)
                StaleKeys.Add(pair.Key);
        }

        foreach (ZimboEnemyHealth key in StaleKeys)
            NextHitTime.Remove(key);
    }
}
