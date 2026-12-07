using UnityEngine;

/// <summary>
/// Rung màn hình kiểu "trauma": mỗi cú va chạm cộng thêm độ
/// rung, độ rung giảm dần theo thời gian. Biên độ = trauma²
/// nên cú nhẹ rung rất ít, cú mạnh rung rõ.
///
/// Gắn tự động lên Camera.main khi có hiệu ứng đầu tiên.
/// Chạy sau ZimboCameraFollow và gỡ độ lệch của khung hình
/// trước ở Update, nên không làm lệch Camera Follow.
/// </summary>
[DefaultExecutionOrder(10000)]
[DisallowMultipleComponent]
public sealed class ZimboCameraShake : MonoBehaviour
{
    [Tooltip("Độ lệch vị trí tối đa khi trauma = 1 (đơn vị World).")]
    [SerializeField]
    [Min(0f)]
    private float maxOffset = 0.32f;

    [Tooltip("Tần số rung (Perlin noise).")]
    [SerializeField]
    [Min(1f)]
    private float frequency = 24f;

    [Tooltip("Trauma giảm bao nhiêu mỗi giây.")]
    [SerializeField]
    [Min(0.1f)]
    private float decay = 1.8f;

    [Tooltip(
        "Khoảng cách (World) mà va chạm ở xa hơn không còn " +
        "gây rung. Va chạm càng gần người chơi rung càng mạnh."
    )]
    [SerializeField]
    [Min(1f)]
    private float hearingDistance = 14f;

    /// <summary>Hệ số rung toàn cục (Settings: 0 = tắt).</summary>
    public static float GlobalScale = 1f;

    private static ZimboCameraShake instance;

    private float trauma;
    private float seed;
    private Vector3 appliedOffset;

    /// <summary>
    /// Thêm rung. worldPosition: nơi va chạm (null = rung đầy đủ).
    /// </summary>
    public static void Add(float amount, Vector3? worldPosition = null)
    {
#if UNITY_SERVER
        return;
#else
        if (amount <= 0f || GlobalScale <= 0f || !Application.isPlaying)
            return;

        ZimboCameraShake shake = GetOrCreate();

        if (!shake)
            return;

        float falloff = 1f;

        if (worldPosition.HasValue)
        {
            Vector3 listener = shake.GetListenerPosition();
            Vector3 delta = worldPosition.Value - listener;
            delta.y = 0f;

            falloff = 1f - Mathf.Clamp01(delta.magnitude / shake.hearingDistance);
        }

        shake.trauma = Mathf.Clamp01(shake.trauma + amount * falloff * GlobalScale);
#endif
    }

    private static ZimboCameraShake GetOrCreate()
    {
        if (instance)
            return instance;

        Camera camera = Camera.main;

        if (!camera)
            return null;

        instance = camera.GetComponent<ZimboCameraShake>();

        if (!instance)
            instance = camera.gameObject.AddComponent<ZimboCameraShake>();

        return instance;
    }

    private void Awake()
    {
        seed = Random.value * 100f;
    }

    private void OnDisable()
    {
        RemoveOffset();
        trauma = 0f;
    }

    private void Update()
    {
        // Gỡ độ lệch trước khi Camera Follow chạy LateUpdate.
        RemoveOffset();
    }

    private void LateUpdate()
    {
        if (trauma <= 0f)
            return;

        trauma = Mathf.Max(0f, trauma - decay * Time.unscaledDeltaTime);

        float strength = trauma * trauma * maxOffset;
        float t = Time.unscaledTime * frequency;

        Vector3 offset =
            transform.right * (Mathf.PerlinNoise(seed, t) * 2f - 1f) +
            transform.up * (Mathf.PerlinNoise(seed + 17.3f, t) * 2f - 1f);

        appliedOffset = offset * strength;
        transform.position += appliedOffset;
    }

    private void RemoveOffset()
    {
        if (appliedOffset == Vector3.zero)
            return;

        transform.position -= appliedOffset;
        appliedOffset = Vector3.zero;
    }

    /// <summary>
    /// Điểm Camera đang nhìn trên mặt đất (y = 0).
    /// </summary>
    private Vector3 GetListenerPosition()
    {
        Vector3 origin = transform.position - appliedOffset;
        Vector3 forward = transform.forward;

        if (Mathf.Abs(forward.y) > 0.01f)
        {
            float distance = -origin.y / forward.y;

            if (distance > 0f && distance < 500f)
                return origin + forward * distance;
        }

        return origin;
    }
}
