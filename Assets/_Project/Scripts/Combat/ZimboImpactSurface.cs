
using UnityEngine;

public enum ZimboImpactSurfaceType
{
    Default,
    Ground,
    Wood,
    Metal,
    Stone
}

[DisallowMultipleComponent]
public class ZimboImpactSurface : MonoBehaviour
{
    [Header("1. Material Type")]
    [SerializeField]
    private ZimboImpactSurfaceType surfaceType =
        ZimboImpactSurfaceType.Default;

    [Header("2. Color Override")]
    [Tooltip(
        "Bật để dùng màu riêng cho mảnh vụn " +
        "thay vì lấy màu tự động từ Sprite."
    )]
    [SerializeField]
    private bool overrideImpactColor = false;

    [SerializeField]
    private Color impactColor = Color.white;

    [Header("3. Optional Source Texture")]
    [Tooltip(
        "Bật để thử dùng texture Sprite gốc " +
        "cho mảnh vụn. Không áp dụng cho bụi/tia."
    )]
    [SerializeField]
    private bool useSourceSpriteTexture = false;

    [Tooltip(
        "Để trống sẽ tự tìm SpriteRenderer " +
        "trên object hoặc các object liên quan."
    )]
    [SerializeField]
    private SpriteRenderer sourceSpriteRenderer;

    public ZimboImpactSurfaceType SurfaceType =>
        surfaceType;

    public bool OverrideImpactColor =>
        overrideImpactColor;

    public Color ImpactColor =>
        impactColor;

    public bool UseSourceSpriteTexture =>
        useSourceSpriteTexture;

    public SpriteRenderer SourceSpriteRenderer =>
        sourceSpriteRenderer;

    public SpriteRenderer ResolveSpriteRenderer()
    {
        if (sourceSpriteRenderer)
            return sourceSpriteRenderer;

        SpriteRenderer sr =
            GetComponent<SpriteRenderer>();

        if (!sr)
            sr = GetComponentInParent<SpriteRenderer>();

        if (!sr)
            sr = GetComponentInChildren<SpriteRenderer>();

        return sr;
    }
}
