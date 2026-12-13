using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Chớp đỏ viền màn hình khi Player của máy này mất máu.
///
/// - Rõ nhưng không che tầm nhìn: chỉ đậm ở viền, giữa gần trong suốt.
/// - Đòn càng mạnh (theo % máu tối đa) chớp càng đậm, tắt dần nhanh.
/// - Không chớp khi hồi máu / hồi sinh.
///
/// Đặt sẵn trong Canvas của Scene (Tools/Zimbo/HUD) để chỉnh trực tiếp.
/// </summary>
[DisallowMultipleComponent]
public sealed class ZimboDamageFlash : MonoBehaviour
{
    [Tooltip("Ảnh phủ toàn màn hình (tự tạo Sprite viền nếu để trống).")]
    [SerializeField] private Image overlay;

    [Tooltip("Màu chớp.")]
    [SerializeField] private Color flashColor = new Color(0.85f, 0.05f, 0.05f, 1f);

    [Tooltip("Độ đậm tối thiểu / tối đa của một lần chớp (0-1).")]
    [SerializeField] private Vector2 intensityRange = new Vector2(0.32f, 0.7f);

    [Tooltip("Thời gian (giây) để chớp tắt hẳn.")]
    [Min(0.05f)]
    [SerializeField] private float fadeSeconds = 0.5f;

    [Tooltip("Mất từ % máu tối đa này trở lên thì chớp đậm nhất.")]
    [Range(0.05f, 1f)]
    [SerializeField] private float heavyHitFraction = 0.25f;

    private ZimboOnlinePlayerHealth bound;
    private float lastHealth = -1f;
    private float intensity;

    private void Awake()
    {
        if (GetComponentInParent<ZimboPauseMenu>(true))
        {
            Destroy(gameObject);
            return;
        }

        if (overlay && !overlay.sprite)
            overlay.sprite = CreateEdgeSprite();

        Apply();
    }

    private void Update()
    {
        ZimboOnlinePlayerProgression local = ZimboOnlinePlayerProgression.Local;
        ZimboOnlinePlayerHealth health = local ? local.GetComponent<ZimboOnlinePlayerHealth>() : null;

        if (health != bound)
        {
            bound = health;
            lastHealth = health ? health.CurrentHealth : -1f;
            intensity = 0f;
        }

        if (bound)
        {
            float current = bound.CurrentHealth;

            if (lastHealth >= 0f && current < lastHealth - 0.01f)
            {
                float fraction = (lastHealth - current) / Mathf.Max(1f, bound.MaxHealth);
                float hit = Mathf.Lerp(intensityRange.x, intensityRange.y, Mathf.Clamp01(fraction / heavyHitFraction));
                intensity = Mathf.Max(intensity, hit);
                ZimboSfx.PlayUi(ZimboSfx.Kind.DamageTaken, 0.6f + hit * 0.4f);
            }

            lastHealth = current;
        }

        if (intensity > 0f)
        {
            intensity = Mathf.MoveTowards(intensity, 0f, Time.unscaledDeltaTime * intensityRange.y / fadeSeconds);
            Apply();
        }
    }

    private void Apply()
    {
        if (!overlay)
            return;

        Color color = flashColor;
        color.a = intensity * flashColor.a;
        overlay.color = color;
        overlay.enabled = intensity > 0.002f;
    }

    private static Sprite CreateEdgeSprite()
    {
        const int size = 96;
        Texture2D texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
        texture.wrapMode = TextureWrapMode.Clamp;

        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float dx = (x + 0.5f) / size * 2f - 1f;
                float dy = (y + 0.5f) / size * 2f - 1f;
                float d = Mathf.Sqrt(dx * dx + dy * dy) / 1.41421f;
                float a = 0.06f + 0.94f * Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.3f, 0.95f, d));
                texture.SetPixel(x, y, new Color(1f, 1f, 1f, a));
            }
        }

        texture.Apply();
        return Sprite.Create(texture, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f));
    }

    // ==================================================
    // DỰNG GIAO DIỆN (Editor)
    // ==================================================

    public static ZimboDamageFlash Build(RectTransform canvas)
    {
        GameObject layer = new GameObject("DamageFlash", typeof(RectTransform), typeof(Canvas), typeof(Image));
        layer.transform.SetParent(canvas, false);
        RectTransform rect = (RectTransform)layer.transform;
        ZimboMenuUIBuilder.Stretch(rect);

        Canvas layerCanvas = layer.GetComponent<Canvas>();
        layerCanvas.overrideSorting = true;
        layerCanvas.sortingOrder = 29;

        ZimboDamageFlash flash = layer.AddComponent<ZimboDamageFlash>();
        flash.overlay = layer.GetComponent<Image>();
        flash.overlay.raycastTarget = false;
        flash.overlay.color = new Color(0.85f, 0.05f, 0.05f, 0f);
        flash.overlay.enabled = false;
        return flash;
    }
}
