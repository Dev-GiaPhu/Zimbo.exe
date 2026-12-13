using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Hiệu ứng nháy trắng khi trúng đòn cho mọi đối tượng có SpriteRenderer
/// (Zimbo, Player khác...). Tạo lớp phủ trắng bám theo từng Sprite rồi mờ dần.
/// Gọi: ZimboSpriteWhiteFlash.Play(rootTransform).
/// </summary>
public sealed class ZimboSpriteWhiteFlash : MonoBehaviour
{
    private const string ShaderName = "Zimbo/PlayerHitWhiteFlashLit";
    private const float Duration = 0.16f;

    private static Material sharedMaterial;
    private static bool shaderMissing;

    private readonly List<SpriteRenderer> sources = new List<SpriteRenderer>();
    private readonly List<SpriteRenderer> overlays = new List<SpriteRenderer>();
    private float startedAt = -10f;

    /// <summary>Nháy trắng toàn bộ Sprite dưới root (chạy trên máy đang gọi).</summary>
    public static void Play(Transform root)
    {
        if (!root || !EnsureMaterial())
            return;

        ZimboSpriteWhiteFlash flash = root.GetComponent<ZimboSpriteWhiteFlash>();
        if (!flash)
            flash = root.gameObject.AddComponent<ZimboSpriteWhiteFlash>();

        flash.Begin();
    }

    private static bool EnsureMaterial()
    {
        if (sharedMaterial)
            return true;

        if (shaderMissing)
            return false;

        Shader shader = Shader.Find(ShaderName);
        if (!shader)
        {
            shaderMissing = true;
            Debug.LogWarning("[Zimbo White Flash] Không tìm thấy shader " + ShaderName + ".");
            return false;
        }

        sharedMaterial = new Material(shader) { name = "M_ZimboHitFlash_Runtime" };
        return true;
    }

    private void Begin()
    {
        RefreshOverlays();
        startedAt = Time.time;
        enabled = true;
    }

    private void RefreshOverlays()
    {
        foreach (SpriteRenderer source in GetComponentsInChildren<SpriteRenderer>(true))
        {
            if (!source || overlays.Contains(source) || sources.Contains(source))
                continue;

            GameObject go = new GameObject("FX_HitFlash");
            go.transform.SetParent(source.transform, false);
            SpriteRenderer overlay = go.AddComponent<SpriteRenderer>();
            overlay.sharedMaterial = sharedMaterial;
            overlay.enabled = false;
            sources.Add(source);
            overlays.Add(overlay);
        }
    }

    private void LateUpdate()
    {
        float t = (Time.time - startedAt) / Duration;
        float alpha = t >= 1f ? 0f : 1f - t * t;

        for (int i = 0; i < sources.Count; i++)
        {
            SpriteRenderer source = sources[i];
            SpriteRenderer overlay = overlays[i];

            if (!source || !overlay)
                continue;

            bool visible = alpha > 0.001f && source.enabled && !source.forceRenderingOff &&
                           source.gameObject.activeInHierarchy && source.sprite;
            overlay.enabled = visible;

            if (!visible)
                continue;

            // Bám theo animation, lật hình và thứ tự vẽ của Sprite gốc.
            overlay.sprite = source.sprite;
            overlay.flipX = source.flipX;
            overlay.flipY = source.flipY;
            overlay.drawMode = source.drawMode;
            overlay.size = source.size;
            overlay.sortingLayerID = source.sortingLayerID;
            overlay.sortingOrder = source.sortingOrder + 1;
            overlay.color = new Color(1f, 1f, 1f, alpha * source.color.a);
        }

        if (alpha <= 0f)
            enabled = false;
    }
}
