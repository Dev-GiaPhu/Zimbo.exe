using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Phản hồi khi trúng đòn cho vật thể: chớp sáng trắng và
/// nảy co giãn (squash &amp; stretch) rồi tự hồi về.
///
/// - MeshRenderer (model khối): đẩy màu Emission qua
///   MaterialPropertyBlock (vật liệu cần bật Emission).
/// - SpriteRenderer: nhuộm màu sáng.
///
/// Tự thêm vào vật thể ở lần trúng đòn đầu tiên, không cần
/// đặt sẵn trong prefab.
/// </summary>
[DisallowMultipleComponent]
public sealed class ZimboHitFlash : MonoBehaviour
{
    private static readonly int EmissionId = Shader.PropertyToID("_EmissionColor");

    [Tooltip("Thời gian chớp sáng (giây).")]
    [SerializeField]
    [Min(0.01f)]
    private float flashTime = 0.09f;

    [Tooltip("Độ cứng lò xo khi nảy (lớn = hồi nhanh).")]
    [SerializeField]
    [Min(1f)]
    private float springStiffness = 260f;

    [Tooltip("Độ tắt dần của lò xo.")]
    [SerializeField]
    [Min(0f)]
    private float springDamping = 14f;

    private readonly List<Renderer> renderers = new List<Renderer>();
    private readonly List<Color> spriteColors = new List<Color>();
    private MaterialPropertyBlock block;

    private Vector3 baseScale;
    private float squash;
    private float squashVelocity;
    private float flashUntil;
    private bool flashing;
    private bool initialized;

    /// <summary>Chớp sáng + nảy trên vật thể (tự thêm component).</summary>
    public static void Play(GameObject target, float strength = 1f, Color? flashColor = null)
    {
        if (!target)
            return;

        ZimboHitFlash flash = target.GetComponent<ZimboHitFlash>();

        if (!flash)
            flash = target.AddComponent<ZimboHitFlash>();

        flash.Trigger(strength, flashColor ?? Color.white);
    }

    private void Initialize()
    {
        if (initialized)
            return;

        initialized = true;
        baseScale = transform.localScale;
        block = new MaterialPropertyBlock();

        GetComponentsInChildren(true, renderers);
        renderers.RemoveAll(r => !r || r is ParticleSystemRenderer);

        spriteColors.Clear();

        foreach (Renderer r in renderers)
            spriteColors.Add(r is SpriteRenderer sprite ? sprite.color : Color.white);
    }

    public void Trigger(float strength, Color color)
    {
        Initialize();

        // Nảy: ép dẹt rồi bật lại.
        squashVelocity += 9f * Mathf.Clamp(strength, 0.2f, 2f);

        flashUntil = Time.unscaledTime + flashTime;
        flashing = true;

        SetFlash(color * 0.85f);

        enabled = true;
    }

    private void Update()
    {
        if (!initialized)
        {
            enabled = false;
            return;
        }

        float dt = Mathf.Min(Time.unscaledDeltaTime, 0.05f);

        // Lò xo tắt dần quanh 0.
        squashVelocity += (-springStiffness * squash - springDamping * squashVelocity) * dt;
        squash += squashVelocity * dt;

        float s = Mathf.Clamp(squash, -0.35f, 0.35f);

        transform.localScale = new Vector3(
            baseScale.x * (1f + s * 0.6f),
            baseScale.y * (1f - s),
            baseScale.z * (1f + s * 0.6f)
        );

        if (flashing && Time.unscaledTime >= flashUntil)
        {
            flashing = false;
            SetFlash(Color.black);
        }

        if (!flashing &&
            Mathf.Abs(squash) < 0.001f &&
            Mathf.Abs(squashVelocity) < 0.01f)
        {
            squash = 0f;
            squashVelocity = 0f;
            transform.localScale = baseScale;
            enabled = false;
        }
    }

    private void OnDisable()
    {
        if (!initialized)
            return;

        transform.localScale = baseScale;

        if (flashing)
        {
            flashing = false;
            SetFlash(Color.black);
        }
    }

    private void SetFlash(Color color)
    {
        bool off = color == Color.black;

        for (int i = 0; i < renderers.Count; i++)
        {
            Renderer r = renderers[i];

            if (!r)
                continue;

            if (r is SpriteRenderer sprite)
            {
                sprite.color = off
                    ? spriteColors[i]
                    : Color.Lerp(spriteColors[i], new Color(1f, 0.85f, 0.8f, spriteColors[i].a), 0.6f);

                continue;
            }

            r.GetPropertyBlock(block);
            block.SetColor(EmissionId, color);
            r.SetPropertyBlock(block);
        }
    }
}
