using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Full-screen fade used while the server advances the night to dawn.</summary>
public sealed class ZimboSleepTransition : MonoBehaviour
{
    [SerializeField] private Image blackout;
    [SerializeField] private TMP_Text clockText;
    private Coroutine transition;
    private string statusOverride;

    public static ZimboSleepTransition FindInScene()
    {
        ZimboSleepTransition existing = FindFirstObjectByType<ZimboSleepTransition>(FindObjectsInactive.Include);
        if (!existing)
            Debug.LogError("[Zimbo UI] Không tìm thấy Sleep Transition UI trong Scene. Hãy thêm bằng Tools/Zimbo/UI.");
        return existing;
    }

    private void Awake()
    {
        if (!blackout || !clockText)
        {
            Debug.LogError("[Zimbo UI] Sleep Transition UI thiếu Darkness hoặc Sleep Clock trong Scene.", this);
            enabled = false;
            return;
        }
    }

    /// <summary>Chỉ dùng khi dựng giao diện trong Editor; kết quả được lưu vào Scene.</summary>
    public static ZimboSleepTransition Build(RectTransform parent)
    {
        GameObject root = new GameObject("Sleep Transition UI", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        root.transform.SetParent(parent, false);
        Canvas canvas = root.GetComponent<Canvas>();
        canvas.overrideSorting = true;
        canvas.sortingOrder = 9000;
        root.GetComponent<CanvasScaler>().uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;

        GameObject shade = new GameObject("Darkness", typeof(RectTransform), typeof(Image));
        shade.transform.SetParent(root.transform, false);
        RectTransform shadeRect = (RectTransform)shade.transform;
        shadeRect.anchorMin = Vector2.zero;
        shadeRect.anchorMax = Vector2.one;
        shadeRect.offsetMin = Vector2.zero;
        shadeRect.offsetMax = Vector2.zero;
        Image blackout = shade.GetComponent<Image>();
        blackout.color = new Color(0f, 0f, 0f, 0f);
        blackout.raycastTarget = false;

        GameObject label = new GameObject("Sleep Clock", typeof(RectTransform), typeof(TextMeshProUGUI));
        label.transform.SetParent(root.transform, false);
        RectTransform labelRect = (RectTransform)label.transform;
        labelRect.anchorMin = new Vector2(0.2f, 0.4f);
        labelRect.anchorMax = new Vector2(0.8f, 0.6f);
        labelRect.offsetMin = Vector2.zero;
        labelRect.offsetMax = Vector2.zero;
        TMP_Text clockText = label.GetComponent<TMP_Text>();
        clockText.alignment = TextAlignmentOptions.Center;
        clockText.fontSize = 36f;
        clockText.color = Color.white;
        clockText.text = "Sleeping...";
        clockText.raycastTarget = false;

        root.SetActive(false);
        ZimboSleepTransition view = root.AddComponent<ZimboSleepTransition>();
        view.blackout = blackout;
        view.clockText = clockText;
        return view;
    }

    public void Begin()
    {
        if (transition != null)
            StopCoroutine(transition);
        gameObject.SetActive(true);
        transition = StartCoroutine(FadeThroughNight());
    }

    public void End()
    {
        if (transition != null)
            StopCoroutine(transition);
        gameObject.SetActive(true);
        transition = StartCoroutine(Fade(blackout.color.a, 0f, 1.2f));
        StartCoroutine(HideAfterFade());
    }

    public void ShowStatus(string message)
    {
        if (!blackout || !clockText)
            return;

        statusOverride = string.IsNullOrWhiteSpace(message) ? null : message;

        if (statusOverride == null)
        {
            if (transition == null && gameObject.activeSelf)
                gameObject.SetActive(false);
            return;
        }

        if (!gameObject.activeSelf)
        {
            Color color = blackout.color;
            color.a = 0f;
            blackout.color = color;
            gameObject.SetActive(true);
        }

        clockText.text = statusOverride;
    }

    private IEnumerator HideAfterFade()
    {
        yield return new WaitForSecondsRealtime(1.25f);
        gameObject.SetActive(false);
        transition = null;
    }

    private IEnumerator FadeThroughNight()
    {
        yield return Fade(0f, 1f, 1.2f);
        while (true)
        {
            ZimboOnlineWorldTime clock = ZimboOnlineWorldTime.Instance;
            if (clock && clock.IsReady)
            {
                clockText.text = string.IsNullOrEmpty(statusOverride)
                    ? "Sleeping  ·  " + clock.CurrentDateTime.ToString("HH:mm")
                    : statusOverride;
                if (clock.IsDaytime)
                    break;
            }
            yield return null;
        }
        yield return Fade(1f, 0f, 1.2f);
        gameObject.SetActive(false);
        transition = null;
    }

    private IEnumerator Fade(float from, float to, float duration)
    {
        float elapsed = 0f;
        while (elapsed < duration)
        {
            elapsed += Time.unscaledDeltaTime;
            float t = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(elapsed / duration));
            Color color = blackout.color;
            color.a = Mathf.Lerp(from, to, t);
            blackout.color = color;
            yield return null;
        }
        Color final = blackout.color;
        final.a = to;
        blackout.color = final;
    }
}
