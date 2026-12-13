using System.Collections.Generic;
using TMPro;
using UnityEngine;

/// <summary>
/// Số sát thương trong World: font pixel của game, nháy sáng trắng rồi về màu, nảy lên nhẹ rồi rơi xuống và mờ dần.
/// Hiệu ứng tạm thời nên tạo lúc chạy bằng pool; màu/cỡ chỉnh ở các hằng bên dưới.
/// Gọi: ZimboDamageNumbers.Show(vị trí, sát thương, isPlayer).
/// </summary>
public sealed class ZimboDamageNumbers : MonoBehaviour
{
    private const float Lifetime = 0.9f;
    private const float PopSpeed = 2.6f;
    private const float Gravity = 7.5f;
    private const float FlashTime = 0.12f;
    private const float BaseSize = 2.8f;
    private const float BigHitThreshold = 25f;

    // Chuỗi màu theo thời gian: trắng (nháy) → đỏ → cam → vàng rồi mờ.
    private static readonly Color HitRed = new Color(1f, 0.16f, 0.12f);
    private static readonly Color HitOrange = new Color(1f, 0.55f, 0.1f);
    private static readonly Color HitYellow = new Color(1f, 0.9f, 0.25f);
    private static readonly Color PlayerColor = new Color(1f, 0.2f, 0.2f);

    private sealed class Number
    {
        public TextMeshPro text;
        public Vector3 origin;
        public Vector3 drift;
        public float started;
        public float scale;
        public Color color;
    }

    private static ZimboDamageNumbers instance;
    private static TMP_FontAsset font;

    private readonly List<Number> active = new List<Number>();
    private readonly Stack<TextMeshPro> pool = new Stack<TextMeshPro>();

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        instance = null;
        font = null;
    }

    public static void Show(Vector3 position, float damage, bool isPlayer)
    {
        if (damage < 0.5f || Application.isBatchMode)
            return;

        if (!instance)
        {
            GameObject host = new GameObject("Zimbo Damage Numbers (Runtime)");
            instance = host.AddComponent<ZimboDamageNumbers>();
        }

        instance.Spawn(position, damage, isPlayer);
    }

    private void Spawn(Vector3 position, float damage, bool isPlayer)
    {
        if (!font)
        {
            // Ưu tiên font pixel của game (pixelpro) cho đồng bộ với HUD.
            // Font đặt trong Resources/UI/ZimboHudSkin (Damage Font = pixelpro-2p SDF).
            ZimboHudSkin skin = ZimboHudSkin.Load();
            if (skin && skin.damageFont)
                font = skin.damageFont;

            if (!font)
            foreach (TMP_FontAsset candidate in Resources.FindObjectsOfTypeAll<TMP_FontAsset>())
            {
                string lower = candidate.name.ToLowerInvariant();
                if (lower.Contains("pixelpro")) { font = candidate; break; }
                if (!font && lower.Contains("pixel")) font = candidate;
            }

            if (!font)
                font = TMP_Settings.defaultFontAsset;
        }

        TextMeshPro text = pool.Count > 0 ? pool.Pop() : CreateText();
        text.gameObject.SetActive(true);

        bool big = !isPlayer && damage >= BigHitThreshold;
        text.text = Mathf.RoundToInt(damage).ToString();
        Color color = isPlayer ? PlayerColor : HitRed;
        text.color = Color.white;

        active.Add(new Number
        {
            text = text,
            origin = position + Vector3.up * 1.6f,
            drift = new Vector3(Random.Range(-0.6f, 0.6f), 0f, Random.Range(-0.2f, 0.2f)),
            started = Time.time,
            scale = big ? 1.3f : 1f,
            color = color
        });
    }

    private TextMeshPro CreateText()
    {
        GameObject go = new GameObject("DamageNumber");
        go.transform.SetParent(transform, false);
        TextMeshPro text = go.AddComponent<TextMeshPro>();

        if (font)
            text.font = font;

        text.fontSize = BaseSize;
        text.alignment = TextAlignmentOptions.Center;
        text.textWrappingMode = TextWrappingModes.NoWrap;
        text.fontStyle = FontStyles.Bold;
        text.outlineWidth = 0.38f;
        text.outlineColor = new Color32(20, 10, 10, 255);
        text.sortingOrder = 500;
        text.rectTransform.sizeDelta = new Vector2(4f, 1.5f);
        return text;
    }

    private void LateUpdate()
    {
        Camera camera = Camera.main;

        for (int i = active.Count - 1; i >= 0; i--)
        {
            Number n = active[i];
            float t = (Time.time - n.started) / Lifetime;

            if (t >= 1f || !n.text)
            {
                if (n.text)
                {
                    n.text.gameObject.SetActive(false);
                    pool.Push(n.text);
                }

                active.RemoveAt(i);
                continue;
            }

            // Nảy lên nhẹ rồi rơi xuống theo trọng lực, trôi ngang một chút.
            float seconds = t * Lifetime;
            float height = PopSpeed * seconds - 0.5f * Gravity * seconds * seconds;
            n.text.transform.position = n.origin + n.drift * seconds + Vector3.up * height;

            // Nháy sáng: trắng và to lúc đầu, về màu chính rất nhanh.
            float flash = Mathf.Clamp01(seconds / FlashTime);
            float pop = Mathf.Lerp(1.5f, 1f, flash);
            n.text.transform.localScale = Vector3.one * (n.scale * pop);

            Color c;
            if (flash < 1f)
                c = Color.Lerp(Color.white, n.color, flash);
            else if (n.color != HitRed)
                c = n.color;
            else
            {
                // Sau nháy trắng: đỏ → cam → vàng theo thời gian sống.
                float k = Mathf.InverseLerp(FlashTime / Lifetime, 0.8f, t);
                c = k < 0.5f ? Color.Lerp(HitRed, HitOrange, k * 2f) : Color.Lerp(HitOrange, HitYellow, (k - 0.5f) * 2f);
            }

            c.a = t < 0.55f ? 1f : 1f - (t - 0.55f) / 0.45f;
            n.text.color = c;

            if (camera)
                n.text.transform.rotation = camera.transform.rotation;
        }
    }
}
