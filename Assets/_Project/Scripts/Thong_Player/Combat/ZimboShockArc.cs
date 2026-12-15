using UnityEngine;

/// <summary>
/// Tia điện giữa hai điểm (thẻ Static Charge). Chỉ là hình ảnh.
/// </summary>
public static class ZimboShockArc
{
    private static readonly Color ArcA = new Color(0.55f, 0.9f, 1f);
    private static readonly Color ArcB = new Color(1f, 1f, 0.75f);

    public static void Play(Vector3 from, Vector3 to)
    {
        Vector3 delta = to - from;
        float length = delta.magnitude;

        if (length < 0.05f)
            return;

        int steps = Mathf.Clamp(Mathf.CeilToInt(length / 0.35f), 3, 24);
        Vector3 side = Vector3.Cross(delta.normalized, Vector3.up);

        for (int i = 0; i <= steps; i++)
        {
            float t = (float)i / steps;
            float jitter = (i == 0 || i == steps) ? 0f : Random.Range(-0.18f, 0.18f);
            Vector3 point = Vector3.Lerp(from, to, t) + side * jitter + Vector3.up * Random.Range(-0.08f, 0.08f);
            ZimboVfx.Sparkle(point, (i % 2 == 0) ? ArcA : ArcB, 2, 0.06f, 0.09f);
        }

        ZimboVfx.Sparkle(to, ArcB, 8, 0.3f, 0.1f);
    }
}
