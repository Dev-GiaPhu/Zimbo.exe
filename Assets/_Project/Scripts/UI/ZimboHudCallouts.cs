using System.Collections.Generic;
using TMPro;
using UnityEngine;

/// <summary>
/// Thông báo trên HUD (đặt sẵn trong Canvas của Scene, chỉnh được trong Editor):
/// - Chữ BLOOD MOON lao từ phía trước màn hình vào (to → vừa) rồi mờ dần.
/// - Gợi ý ngắn ở góc màn hình: không chặn chuột/phím, mỗi gợi ý chỉ hiện một lần.
/// Thêm vào Scene: Tools/Zimbo/HUD/Thêm HUD còn thiếu vào Scene.
/// </summary>
public sealed class ZimboHudCallouts : MonoBehaviour
{
    [Header("Blood Moon")]
    [Tooltip("Chữ thông báo Blood Moon.")]
    [SerializeField] private TMP_Text bloodMoonText;
    [Tooltip("Độ phóng lúc bắt đầu (lớn = như lao từ trước camera vào).")]
    [SerializeField] private float slamStartScale = 6f;
    [Tooltip("Thời gian lao vào (giây).")]
    [SerializeField] private float slamDuration = 0.35f;
    [Tooltip("Thời gian giữ trên màn hình (giây).")]
    [SerializeField] private float holdDuration = 1.8f;
    [Tooltip("Thời gian mờ dần (giây).")]
    [SerializeField] private float fadeDuration = 1.2f;

    [Header("Gợi ý")]
    [Tooltip("Dòng gợi ý ngắn.")]
    [SerializeField] private TMP_Text hintText;
    [Tooltip("Thời gian hiện mỗi gợi ý (giây).")]
    [SerializeField] private float hintDuration = 6f;
    [Tooltip("Khoảng nghỉ giữa hai gợi ý (giây).")]
    [SerializeField] private float hintGap = 20f;

    private const string HintPrefsPrefix = "Zimbo.Hint.";

    // Gợi ý theo thứ tự; điều kiện null = hiện khi tới lượt.
    private static readonly (string id, string text)[] Hints =
    {
        ("move", "Shift to dash past danger"),
        ("loot", "Break crates and machines for materials"),
        ("craft", "Craft weapons, traps and turrets at a workbench"),
        ("build", "Build walls and gates to hold the night"),
        ("night", "Nights are dangerous. Sleep in a bed when no Zimbo is near"),
        ("cards", "Level up to unlock upgrade cards"),
        ("chat", "Press Enter to chat with your team"),
    };

    private static ZimboHudCallouts active;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        active = null;
    }

    /// <summary>Hiện một thông báo ngắn ở dòng gợi ý (ưu tiên hơn gợi ý).</summary>
    public static void ShowMessage(string message)
    {
        if (!active || !active.hintText || string.IsNullOrEmpty(message))
            return;

        active.hintText.text = message;
        active.hintShownAt = Time.unscaledTime;
        active.hintVisible = true;
    }

    private void OnEnable()
    {
        active = this;
    }

    private readonly Queue<(string id, string text)> pendingHints = new Queue<(string, string)>();
    private ZimboOnlineWorldTime boundClock;
    private float bloodMoonStarted = -100f;
    private float hintShownAt = -100f;
    private float nextHintAt;
    private bool hintVisible;

    private void Awake()
    {
        if (bloodMoonText)
            bloodMoonText.gameObject.SetActive(false);

        if (hintText)
            hintText.alpha = 0f;

        foreach (var hint in Hints)
        {
            if (PlayerPrefs.GetInt(HintPrefsPrefix + hint.id, 0) == 0)
                pendingHints.Enqueue(hint);
        }

        nextHintAt = Time.unscaledTime + 8f;
    }

    private void OnDisable()
    {
        if (active == this)
            active = null;

        Unbind();
    }

    private void Unbind()
    {
        if (boundClock)
            boundClock.BloodMoonChanged -= OnBloodMoonChanged;

        boundClock = null;
    }

    private void OnBloodMoonChanged(bool active)
    {
        if (active)
            ShowBloodMoon();
    }

    /// <summary>Phát hiệu ứng chữ Blood Moon.</summary>
    public void ShowBloodMoon()
    {
        if (!bloodMoonText)
            return;

        bloodMoonStarted = Time.unscaledTime;
        bloodMoonText.gameObject.SetActive(true);
    }

    private void Update()
    {
        ZimboOnlineWorldTime clock = ZimboOnlineWorldTime.Instance;

        if (clock != boundClock)
        {
            Unbind();
            boundClock = clock;

            if (boundClock)
                boundClock.BloodMoonChanged += OnBloodMoonChanged;
        }

        UpdateBloodMoon();
        UpdateHints();
    }

    private void UpdateBloodMoon()
    {
        if (!bloodMoonText || !bloodMoonText.gameObject.activeSelf)
            return;

        float t = Time.unscaledTime - bloodMoonStarted;
        RectTransform rect = bloodMoonText.rectTransform;

        if (t < slamDuration)
        {
            // Lao từ trước màn hình vào: thu nhỏ nhanh, chậm dần cuối (ease-out) và hiện dần.
            float k = Mathf.Clamp01(t / slamDuration);
            float ease = 1f - Mathf.Pow(1f - k, 3f);
            rect.localScale = Vector3.one * Mathf.Lerp(slamStartScale, 1f, ease);
            bloodMoonText.alpha = Mathf.Clamp01(k * 2f);
            return;
        }

        float after = t - slamDuration;

        // Nảy nhẹ khi "đập" vào màn hình.
        float bounce = after < 0.2f ? 1f + Mathf.Sin(after / 0.2f * Mathf.PI) * 0.08f : 1f;
        rect.localScale = Vector3.one * bounce;

        if (after < holdDuration)
        {
            bloodMoonText.alpha = 1f;
            return;
        }

        float fade = (after - holdDuration) / Mathf.Max(0.01f, fadeDuration);
        bloodMoonText.alpha = 1f - Mathf.Clamp01(fade);
        rect.localScale = Vector3.one * (1f + Mathf.Clamp01(fade) * 0.15f);

        if (fade >= 1f)
            bloodMoonText.gameObject.SetActive(false);
    }

    private void UpdateHints()
    {
        if (!hintText)
            return;

        bool inWorld = ZimboOnlinePlayerProgression.Local;
        float now = Time.unscaledTime;

        if (hintVisible)
        {
            float age = now - hintShownAt;
            hintText.alpha = Mathf.Clamp01(age * 3f) * Mathf.Clamp01((hintDuration - age) * 1.5f);

            if (age >= hintDuration || !inWorld)
            {
                hintVisible = false;
                hintText.alpha = 0f;
                nextHintAt = now + hintGap;
            }

            return;
        }

        if (!inWorld || now < nextHintAt || pendingHints.Count == 0)
            return;

        var hint = pendingHints.Dequeue();
        PlayerPrefs.SetInt(HintPrefsPrefix + hint.id, 1);
        hintText.text = hint.text;
        hintShownAt = now;
        hintVisible = true;
    }

#if UNITY_EDITOR
    /// <summary>Editor: dựng mặc định trong Canvas của Scene (gọi từ công cụ HUD).</summary>
    public static ZimboHudCallouts Build(ZimboMenuUIBuilder ui, RectTransform canvas)
    {
        GameObject root = new GameObject("HudCallouts", typeof(RectTransform));
        RectTransform rootRect = (RectTransform)root.transform;
        rootRect.SetParent(canvas, false);
        rootRect.anchorMin = Vector2.zero;
        rootRect.anchorMax = Vector2.one;
        rootRect.offsetMin = rootRect.offsetMax = Vector2.zero;
        ZimboHudCallouts callouts = root.AddComponent<ZimboHudCallouts>();

        TMP_Text blood = NewText(rootRect, "BloodMoonText", "BLOOD MOON", 110f, new Color(1f, 0.18f, 0.15f), ui != null ? ui.TitleFont : null);
        blood.rectTransform.anchorMin = blood.rectTransform.anchorMax = new Vector2(0.5f, 0.62f);
        blood.rectTransform.sizeDelta = new Vector2(1400f, 180f);
        blood.alignment = TextAlignmentOptions.Center;
        blood.outlineWidth = 0.25f;
        blood.outlineColor = new Color32(30, 0, 0, 255);
        blood.gameObject.SetActive(false);
        callouts.bloodMoonText = blood;

        TMP_Text hint = NewText(rootRect, "HintText", "Hint", 26f, new Color(1f, 0.92f, 0.7f), ui != null ? ui.BodyFont : null);
        hint.rectTransform.anchorMin = hint.rectTransform.anchorMax = new Vector2(0.5f, 0f);
        hint.rectTransform.pivot = new Vector2(0.5f, 0f);
        hint.rectTransform.anchoredPosition = new Vector2(0f, 170f);
        hint.rectTransform.sizeDelta = new Vector2(1100f, 44f);
        hint.alignment = TextAlignmentOptions.Center;
        hint.outlineWidth = 0.2f;
        hint.outlineColor = new Color32(0, 0, 0, 220);
        hint.alpha = 0f;
        callouts.hintText = hint;

        return callouts;
    }

    private static TMP_Text NewText(RectTransform parent, string name, string text, float size, Color color, TMP_FontAsset font)
    {
        GameObject go = new GameObject(name, typeof(RectTransform), typeof(TextMeshProUGUI));
        go.transform.SetParent(parent, false);
        TextMeshProUGUI tmp = go.GetComponent<TextMeshProUGUI>();
        if (font)
            tmp.font = font;
        tmp.text = text;
        tmp.fontSize = size;
        tmp.color = color;
        tmp.raycastTarget = false;
        tmp.textWrappingMode = TextWrappingModes.NoWrap;
        return tmp;
    }
#endif
}
