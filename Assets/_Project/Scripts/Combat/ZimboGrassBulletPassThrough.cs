
using System.Collections.Generic;
using UnityEngine;

[DisallowMultipleComponent]
public class ZimboGrassBulletPassThrough : MonoBehaviour
{
    [Header("1. Leaf Effect")]
    [SerializeField] private ParticleSystem leafBurstPrefab;

    [Min(0f)]
    [SerializeField] private float effectHeightOffset = 0.08f;

    [Header("2. Leaf Color")]
    [Tooltip(
        "Màu lá bay khi đạn xuyên qua. " +
        "Có thể tự động lấy từ Sprite bụi cỏ bằng Editor."
    )]
    [SerializeField]
    private Color leafTint =
        new Color(0.29f, 0.36f, 0.19f, 1f);

    [Tooltip(
        "Nếu tắt, sử dụng màu mặc định trong Particle Prefab."
    )]
    [SerializeField] private bool applyLeafTint = true;

    [Header("3. Debug")]
    [SerializeField] private bool logBulletPassThrough;

    public Color LeafTint => leafTint;

    public void OnBulletPassed(
        Vector3 position,
        Vector3 bulletDirection)
    {
        if (!isActiveAndEnabled || !leafBurstPrefab)
            return;

        Vector3 spawnPosition =
            position + Vector3.up * effectHeightOffset;

        ZimboGrassLeafPool.Play(
            leafBurstPrefab,
            spawnPosition,
            bulletDirection,
            leafTint,
            applyLeafTint
        );

        if (logBulletPassThrough)
        {
            Debug.Log(
                "[Zimbo Grass] Leaf FX: " +
                gameObject.name +
                " | Color: " + leafTint,
                this
            );
        }
    }
}

// ============================================
// SHARED LEAF PARTICLE POOL
// ============================================

internal sealed class ZimboGrassLeafPool : MonoBehaviour
{
    private sealed class ActiveEffect
    {
        public ParticleSystem prefab;
        public ParticleSystem instance;
        public int spawnFrame;
    }

    private static ZimboGrassLeafPool instance;

    private const int MaxActive = 96;
    private const int MaxInactivePerPrefab = 32;

    private readonly Dictionary<
        ParticleSystem,
        Queue<ParticleSystem>
    > inactive = new();

    private readonly List<ActiveEffect> active = new();

    public static void Play(
        ParticleSystem prefab,
        Vector3 position,
        Vector3 direction,
        Color leafColor,
        bool applyTint)
    {
        if (!prefab)
            return;

        if (!instance)
        {
            GameObject go =
                new GameObject("ZimboGrassLeafPool");

            instance =
                go.AddComponent<ZimboGrassLeafPool>();
        }

        instance.Spawn(
            prefab,
            position,
            direction,
            leafColor,
            applyTint
        );
    }

    private void Spawn(
        ParticleSystem prefab,
        Vector3 position,
        Vector3 direction,
        Color leafColor,
        bool applyTint)
    {
        if (active.Count >= MaxActive)
            return;

        ParticleSystem effect = Acquire(prefab);

        if (!effect)
            return;

        direction.y = 0f;

        if (direction.sqrMagnitude < 0.0001f)
            direction = Vector3.forward;

        direction.Normalize();

        Vector3 burstDirection =
            (Vector3.up + direction * 0.45f).normalized;

        Quaternion rotation =
            Quaternion.FromToRotation(
                Vector3.up,
                burstDirection
            );

        effect.transform.SetPositionAndRotation(
            position,
            rotation
        );

        if (applyTint)
        {
            ApplyColors(effect, leafColor);
        }
        else
        {
            // Khôi phục màu mặc định từ prefab
            // khi instance cũ được tái sử dụng.
            RestorePrefabColors(effect, prefab);
        }

        effect.gameObject.SetActive(true);

        effect.Stop(
            true,
            ParticleSystemStopBehavior.StopEmittingAndClear
        );

        effect.Play(true);

        active.Add(new ActiveEffect
        {
            prefab = prefab,
            instance = effect,
            spawnFrame = Time.frameCount
        });
    }

    private static void ApplyColors(
        ParticleSystem effect,
        Color color)
    {
        color.a = 1f;

        // Lá có biến thiên sáng tối nhẹ,
        // nhưng không biến thành xanh neon.
        Color darker = Color.Lerp(
            color,
            Color.black,
            0.16f
        );

        Color lighter = Color.Lerp(
            color,
            Color.white,
            0.10f
        );

        darker.a = 1f;
        lighter.a = 1f;

        var leafMain = effect.main;

        leafMain.startColor =
            new ParticleSystem.MinMaxGradient(
                darker,
                lighter
            );

        // Child Dust có tông giống bụi cỏ,
        // nhưng alpha thấp hơn nhiều.
        ParticleSystem[] systems =
            effect.GetComponentsInChildren<
                ParticleSystem>(true);

        foreach (ParticleSystem system in systems)
        {
            if (!system || system == effect)
                continue;

            Color dustDark = Color.Lerp(
                color,
                Color.gray,
                0.25f
            );

            Color dustLight = Color.Lerp(
                color,
                Color.gray,
                0.45f
            );

            dustDark.a = 0.18f;
            dustLight.a = 0.29f;

            var main = system.main;

            main.startColor =
                new ParticleSystem.MinMaxGradient(
                    dustDark,
                    dustLight
                );
        }
    }

    private static void RestorePrefabColors(
        ParticleSystem effect,
        ParticleSystem prefab)
    {
        var main = effect.main;
        main.startColor = prefab.main.startColor;

        ParticleSystem[] effectChildren =
            effect.GetComponentsInChildren<
                ParticleSystem>(true);

        ParticleSystem[] prefabChildren =
            prefab.GetComponentsInChildren<
                ParticleSystem>(true);

        int count = Mathf.Min(
            effectChildren.Length,
            prefabChildren.Length
        );

        for (int i = 1; i < count; i++)
        {
            var childMain = effectChildren[i].main;

            childMain.startColor =
                prefabChildren[i].main.startColor;
        }
    }

    private ParticleSystem Acquire(
        ParticleSystem prefab)
    {
        if (!prefab)
            return null;

        if (inactive.TryGetValue(
            prefab,
            out Queue<ParticleSystem> pool))
        {
            while (pool.Count > 0)
            {
                ParticleSystem reused = pool.Dequeue();

                if (reused)
                    return reused;
            }
        }

        ParticleSystem created =
            Instantiate(prefab, transform);

        created.name =
            prefab.name + " (Pooled)";

        created.Stop(
            true,
            ParticleSystemStopBehavior.StopEmittingAndClear
        );

        created.gameObject.SetActive(false);

        return created;
    }

    private void Update()
    {
        for (int i = active.Count - 1; i >= 0; i--)
        {
            ActiveEffect item = active[i];

            if (!item.instance)
            {
                active.RemoveAt(i);
                continue;
            }

            if (Time.frameCount <= item.spawnFrame + 1)
                continue;

            if (item.instance.IsAlive(true))
                continue;

            ReturnToPool(
                item.prefab,
                item.instance
            );

            active.RemoveAt(i);
        }
    }

    private void ReturnToPool(
        ParticleSystem prefab,
        ParticleSystem effect)
    {
        effect.Stop(
            true,
            ParticleSystemStopBehavior.StopEmittingAndClear
        );

        if (!inactive.TryGetValue(
            prefab,
            out Queue<ParticleSystem> pool))
        {
            pool = new Queue<ParticleSystem>();
            inactive.Add(prefab, pool);
        }

        if (pool.Count >= MaxInactivePerPrefab)
        {
            Destroy(effect.gameObject);
            return;
        }

        effect.gameObject.SetActive(false);
        pool.Enqueue(effect);
    }

    private void OnDestroy()
    {
        if (instance == this)
            instance = null;
    }
}
