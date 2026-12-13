using System.Collections;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Full-screen fade used while the server advances the night to dawn.</summary>
public sealed class ZimboSleepTransition : MonoBehaviour
{
    [SerializeField] private Image blackout;
    [Tooltip("Độ tối tối đa khi đang tua thời gian (1 = đen hẳn, nhỏ hơn để vẫn thấy trời chuyển sáng).")]
    [Range(0f, 1f)]
    [SerializeField] private float sleepDarkness = 0.7f;
    private Coroutine transition;

    public static ZimboSleepTransition FindInScene()
    {
        ZimboSleepTransition existing = FindFirstObjectByType<ZimboSleepTransition>(FindObjectsInactive.Include);
        if (!existing)
            Debug.LogError("[Zimbo UI] Không tìm thấy Sleep Transition UI trong Scene. Hãy thêm bằng Tools/Zimbo/UI.");
        return existing;
    }

    private void Awake()
    {
        if (!blackout)
        {
            Debug.LogError("[Zimbo UI] Sleep Transition UI thiếu Darkness trong Scene.", this);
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
        // Render after the world camera but before the existing HUD canvases.
        canvas.sortingOrder = -1;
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
        RectTransform rootRect = (RectTransform)root.transform;
        rootRect.anchorMin = Vector2.zero;
        rootRect.anchorMax = Vector2.one;
        rootRect.offsetMin = Vector2.zero;
        rootRect.offsetMax = Vector2.zero;
        rootRect.pivot = new Vector2(0.5f, 0.5f);

        root.SetActive(false);
        ZimboSleepTransition view = root.AddComponent<ZimboSleepTransition>();
        view.blackout = blackout;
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
        transition = StartCoroutine(FadeOutAndHide());
    }

    public void ShowStatus(string message)
    {
        if (!blackout)
            return;

        // Sleep transition is visual only; progress/status belongs to the existing world-time HUD.
    }

    public void Cancel()
    {
        End();
    }

    private IEnumerator FadeThroughNight()
    {
        // Nhắm mắt: chớp nặng mí một lần rồi tối dần và giữ cho tới khi rời giường.
        yield return Fade(blackout.color.a, sleepDarkness * 0.6f, 0.5f);
        yield return Fade(blackout.color.a, sleepDarkness * 0.25f, 0.35f);
        yield return Fade(blackout.color.a, sleepDarkness, 1.4f);
        transition = null;
    }

    private IEnumerator FadeOutAndHide()
    {
        yield return Fade(blackout.color.a, 0f, 1.2f);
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

#if UNITY_EDITOR
    public bool RepairSceneLayout()
    {
        bool changed = false;
        RectTransform root = transform as RectTransform;
        if (root && (root.anchorMin != Vector2.zero || root.anchorMax != Vector2.one ||
                     root.offsetMin != Vector2.zero || root.offsetMax != Vector2.zero))
        {
            root.anchorMin = Vector2.zero;
            root.anchorMax = Vector2.one;
            root.offsetMin = Vector2.zero;
            root.offsetMax = Vector2.zero;
            root.pivot = new Vector2(0.5f, 0.5f);
            changed = true;
        }

        Transform obsoleteClock = transform.Find("Sleep Clock");
        if (obsoleteClock)
        {
            UnityEditor.Undo.DestroyObjectImmediate(obsoleteClock.gameObject);
            changed = true;
        }

        if (blackout)
        {
            RectTransform shade = blackout.rectTransform;
            if (shade.anchorMin != Vector2.zero || shade.anchorMax != Vector2.one ||
                shade.offsetMin != Vector2.zero || shade.offsetMax != Vector2.zero)
            {
                shade.anchorMin = Vector2.zero;
                shade.anchorMax = Vector2.one;
                shade.offsetMin = Vector2.zero;
                shade.offsetMax = Vector2.zero;
                changed = true;
            }

            blackout.raycastTarget = false;
            Color color = blackout.color;
            if (color.a != 0f)
            {
                color.a = 0f;
                blackout.color = color;
                changed = true;
            }
        }

        if (changed)
            UnityEditor.EditorUtility.SetDirty(this);
        return changed;
    }
#endif
}
