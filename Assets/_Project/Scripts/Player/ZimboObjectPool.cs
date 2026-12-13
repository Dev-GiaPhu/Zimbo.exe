using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Pool đơn giản theo prefab cho các object sống ngắn tạo liên tục
/// (đạn, đạn hiển thị phía client, lửa đầu nòng).
///
/// - Get: lấy bản đã trả về (bật lại) hoặc Instantiate bản mới.
/// - Release: tắt và cất vào pool; object không do pool tạo thì Destroy.
///
/// Các bản đang cất nằm dưới một root trong Scene hiện tại, nên bị hủy
/// cùng Scene. Khi root mất (đổi Scene), pool tự xóa sạch và các bản cũ
/// còn đang bay sẽ bị Destroy thay vì cất lại (không giữ tham chiếu qua Scene).
/// </summary>
public static class ZimboObjectPool
{
    private const int MaxPooledPerKey = 256;

    private static readonly Dictionary<long, Stack<ZimboPooledObject>> pools =
        new Dictionary<long, Stack<ZimboPooledObject>>();

    private static Transform root;
    private static int generation;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        pools.Clear();
        root = null;
        generation++;
    }

    /// <summary>Số bản đang cất trong pool của một prefab (dùng cho test).</summary>
    public static int CountPooled(Object prefab, int variant = 0)
    {
        ValidateRoot();
        return prefab && pools.TryGetValue(Key(prefab, variant), out Stack<ZimboPooledObject> stack)
            ? stack.Count
            : 0;
    }

    /// <summary>
    /// Lấy một bản sao của prefab tại vị trí/hướng cho trước (không có cha).
    /// reused = true nếu là bản tái sử dụng (đã chạy Awake từ trước).
    /// variant phân biệt các kiểu dùng khác nhau của cùng prefab
    /// (ví dụ đạn thật và đạn chỉ để hiển thị).
    /// </summary>
    public static T Get<T>(T prefab, int variant, Vector3 position, Quaternion rotation, out bool reused)
        where T : Component
    {
        reused = false;

        if (!prefab)
            return null;

        ZimboPooledObject pooled = Pop(prefab, variant);

        if (pooled)
        {
            reused = true;
            Transform t = pooled.transform;
            t.SetParent(null, false);
            t.SetPositionAndRotation(position, rotation);
            t.localScale = prefab.transform.localScale;
            pooled.inPool = false;
            pooled.gameObject.SetActive(true);
            return pooled.GetComponent<T>();
        }

        T created = Object.Instantiate(prefab, position, rotation);
        Mark(created.gameObject, prefab, variant);
        return created;
    }

    /// <summary>Lấy một bản sao làm con của parent với transform cục bộ như prefab.</summary>
    public static T GetChild<T>(T prefab, int variant, Transform parent, out bool reused)
        where T : Component
    {
        reused = false;

        if (!prefab)
            return null;

        ZimboPooledObject pooled = Pop(prefab, variant);

        if (pooled)
        {
            reused = true;
            Transform t = pooled.transform;
            Transform source = prefab.transform;
            t.SetParent(parent, false);
            t.localPosition = source.localPosition;
            t.localRotation = source.localRotation;
            t.localScale = source.localScale;
            pooled.inPool = false;
            pooled.gameObject.SetActive(true);
            return pooled.GetComponent<T>();
        }

        T created = Object.Instantiate(prefab, parent, false);
        Mark(created.gameObject, prefab, variant);
        return created;
    }

    /// <summary>
    /// Trả object về pool. Object không do pool tạo (hoặc thuộc Scene cũ)
    /// được Destroy như trước.
    /// </summary>
    public static void Release(GameObject instance)
    {
        if (!instance)
            return;

        ZimboPooledObject pooled = instance.GetComponent<ZimboPooledObject>();

        if (!pooled || !Application.isPlaying)
        {
            DestroyObject(instance);
            return;
        }

        if (pooled.inPool)
            return;

        ValidateRoot();

        if (pooled.generation != generation ||
            !pools.TryGetValue(pooled.key, out Stack<ZimboPooledObject> stack) ||
            stack.Count >= MaxPooledPerKey)
        {
            DestroyObject(instance);
            return;
        }

        EnsureRoot();

        pooled.inPool = true;
        instance.SetActive(false);
        instance.transform.SetParent(root, false);
        stack.Push(pooled);
    }

    private static ZimboPooledObject Pop(Object prefab, int variant)
    {
        ValidateRoot();

        if (!pools.TryGetValue(Key(prefab, variant), out Stack<ZimboPooledObject> stack))
            return null;

        while (stack.Count > 0)
        {
            ZimboPooledObject candidate = stack.Pop();

            if (candidate && candidate.inPool)
                return candidate;
        }

        return null;
    }

    private static void Mark(GameObject instance, Object prefab, int variant)
    {
        if (!Application.isPlaying)
            return;

        ValidateRoot();

        long key = Key(prefab, variant);

        if (!pools.ContainsKey(key))
            pools[key] = new Stack<ZimboPooledObject>();

        ZimboPooledObject pooled = instance.GetComponent<ZimboPooledObject>();
        if (!pooled)
            pooled = instance.AddComponent<ZimboPooledObject>();

        pooled.key = key;
        pooled.generation = generation;
        pooled.inPool = false;
    }

    // Root đã bị hủy (đổi Scene): bỏ toàn bộ pool cũ.
    private static void ValidateRoot()
    {
        if (ReferenceEquals(root, null) || root)
            return;

        pools.Clear();
        root = null;
        generation++;
    }

    private static void EnsureRoot()
    {
        if (root)
            return;

        GameObject go = new GameObject("[ZimboObjectPool]");
        root = go.transform;
    }

    private static long Key(Object prefab, int variant)
    {
        return ((long)prefab.GetInstanceID() << 8) | (uint)(variant & 0xFF);
    }

    // Giữ đúng hành vi cũ (Destroy) cho object không thuộc pool.
    private static void DestroyObject(GameObject instance)
    {
        Object.Destroy(instance);
    }
}
