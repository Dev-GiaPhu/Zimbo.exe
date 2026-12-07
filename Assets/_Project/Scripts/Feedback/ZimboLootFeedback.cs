using UnityEngine;

/// <summary>
/// Hiệu ứng cho vật chứa Loot trên mọi máy có màn hình:
/// - Trúng đòn: chớp sáng, nảy, vài mảnh vụn, rung nhẹ.
/// - Vỡ: mảnh vỡ khối văng tung tóe, bụi, rung màn hình.
/// - Mở: nảy, chấm sáng vàng bay lên, bụi nhẹ.
///
/// Chỉ nghe sự kiện từ Loot Source Store / Source Base,
/// không ảnh hưởng gameplay hay dữ liệu Server.
/// </summary>
public static class ZimboLootFeedback
{
    private static readonly Color OpenSparkleColor = new Color(1f, 0.85f, 0.35f, 1f);
    private static readonly Color DustColor = new Color(0.55f, 0.5f, 0.45f, 0.8f);

    private static bool subscribed;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Subscribe()
    {
        if (subscribed)
            return;

        subscribed = true;

        ZimboOnlineLootSourceStore.ContainerHit += OnContainerHit;
        ZimboLootSourceBase.LiveStateChanged += OnLiveStateChanged;
    }

    private static void OnContainerHit(
        ZimboLootContainer container,
        float healthFraction,
        Vector3 sourcePosition)
    {
        if (!container)
            return;

        // Càng gần vỡ, nảy càng mạnh.
        float strength = Mathf.Lerp(1.4f, 0.7f, healthFraction);

        ZimboHitFlash.Play(container.gameObject, strength);
        ZimboSfx.Play(ZimboSfx.Kind.Hit, container.transform.position);

        Vector3 center = GetCenter(container);
        Vector3 push = center - sourcePosition;

        ZimboVfx.Debris(
            center,
            container.DebrisColors,
            Mathf.Max(2, container.DebrisCount / 5),
            2.5f,
            0.07f,
            container.transform.position.y,
            push
        );

        ZimboCameraShake.Add(container.BreakShake * 0.25f, center);
    }

    private static void OnLiveStateChanged(
        ZimboLootSourceBase source,
        ZimboLootSourceState previous,
        ZimboLootSourceState state)
    {
        if (!(source is ZimboLootContainer container) || !container)
            return;

        Vector3 center = GetCenter(container);

        if (state == ZimboLootSourceState.Broken)
        {
            ZimboVfx.Debris(
                center,
                container.DebrisColors,
                container.DebrisCount,
                4.5f,
                0.11f,
                container.transform.position.y
            );

            ZimboVfx.Dust(container.transform.position + Vector3.up * 0.2f, DustColor, 10, 0.8f, 1.6f);
            ZimboSfx.Play(ZimboSfx.Kind.Break, center);
            ZimboCameraShake.Add(container.BreakShake, center);
            return;
        }

        if (state == ZimboLootSourceState.Opened)
        {
            ZimboHitFlash.Play(container.gameObject, 0.8f);
            ZimboVfx.Sparkle(center + Vector3.up * 0.2f, OpenSparkleColor, 16, 0.45f);
            ZimboVfx.Dust(container.transform.position + Vector3.up * 0.1f, DustColor, 5, 0.5f, 0.8f);
            ZimboSfx.Play(ZimboSfx.Kind.Open, center);
            ZimboCameraShake.Add(container.BreakShake * 0.3f, center);
        }
    }

    private static Vector3 GetCenter(ZimboLootContainer container)
    {
        Renderer[] renderers = container.GetComponentsInChildren<Renderer>();

        bool found = false;
        Bounds bounds = default;

        foreach (Renderer r in renderers)
        {
            if (!r || r is ParticleSystemRenderer)
                continue;

            if (!found)
            {
                bounds = r.bounds;
                found = true;
            }
            else
            {
                bounds.Encapsulate(r.bounds);
            }
        }

        return found
            ? bounds.center
            : container.transform.position + Vector3.up * 0.4f;
    }
}
