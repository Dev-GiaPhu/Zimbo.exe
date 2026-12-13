using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Hiệu ứng chuyển màn hình cho menu: mỗi lần màn hình được bật,
/// nội dung mờ dần vào + trượt nhẹ lên + phóng từ 96%, các nút
/// xuất hiện lần lượt (so le). Dùng thời gian thực (không phụ thuộc
/// Time.timeScale). Không đổi bố cục: chỉ đặt lại khi xong.
/// Tự gắn lúc chạy bởi ZimboMainMenu, không cần đặt vào Scene.
/// </summary>
[DisallowMultipleComponent]
public sealed class ZimboMenuTransition : MonoBehaviour
{
    [SerializeField]
    private float duration = 0.32f;

    [SerializeField]
    private float slide = 22f;

    [SerializeField]
    private float stagger = 0.045f;

    private sealed class Item
    {
        public RectTransform rect;
        public CanvasGroup group;
        public Vector3 scale;
        public float delay;
    }

    private readonly List<Item> items = new List<Item>();
    private CanvasGroup group;
    private RectTransform rect;
    private Vector2 basePosition;
    private bool captured;
    private float time;
    private bool playing;

    /// <summary>Chuẩn bị các thành phần hiệu ứng khi dựng prefab trong Editor.</summary>
    public static void Author(GameObject screen)
    {
        if (!screen)
            return;

        if (!screen.GetComponent<CanvasGroup>())
            screen.AddComponent<CanvasGroup>();
        if (!screen.GetComponent<ZimboMenuTransition>())
            screen.AddComponent<ZimboMenuTransition>();

        foreach (Button button in screen.GetComponentsInChildren<Button>(true))
        {
            if (button.GetComponentInParent<ScrollRect>(true))
                continue;
            if (!button.GetComponent<CanvasGroup>())
                button.gameObject.AddComponent<CanvasGroup>();
        }
    }

    private void Capture()
    {
        if (captured)
            return;

        captured = true;
        rect = transform as RectTransform;
        group = GetComponent<CanvasGroup>();

        if (!group)
        {
            Debug.LogError("[Zimbo Menu] Screen thiếu CanvasGroup đã author trong prefab.", this);
            enabled = false;
            return;
        }

        if (rect)
            basePosition = rect.anchoredPosition;

        int index = 0;

        foreach (Button button in GetComponentsInChildren<Button>(true))
        {
            if (index >= 14)
                break;

            // Bỏ qua nút trong danh sách cuộn (World...): chúng được tạo lại
            // bằng Instantiate từ mẫu, nếu mẫu đang mờ thì bản sao sẽ bị ẩn mãi.
            if (button.GetComponentInParent<ScrollRect>(true))
                continue;

            CanvasGroup buttonGroup = button.GetComponent<CanvasGroup>();

            if (!buttonGroup)
                continue;

            items.Add(new Item
            {
                rect = (RectTransform)button.transform,
                group = buttonGroup,
                scale = button.transform.localScale,
                delay = 0.08f + index * stagger
            });

            index++;
        }
    }

    private void OnEnable()
    {
        Capture();
        time = 0f;
        playing = true;
        Apply(0f);
    }

    private void OnDisable()
    {
        if (playing)
            Finish();
    }

    private void Update()
    {
        if (!playing)
            return;

        time += Mathf.Min(Time.unscaledDeltaTime, 0.05f);
        float total = duration + (items.Count > 0 ? items[items.Count - 1].delay : 0f);

        if (time >= total)
        {
            Finish();
            return;
        }

        Apply(time);
    }

    private void Apply(float t)
    {
        float k = EaseOut(Mathf.Clamp01(t / duration));

        group.alpha = k;

        if (rect)
            rect.anchoredPosition = basePosition + new Vector2(0f, -slide * (1f - k));

        transform.localScale = Vector3.one * Mathf.Lerp(0.96f, 1f, k);

        foreach (Item item in items)
        {
            if (!item.rect)
                continue;

            float local = Mathf.Clamp01((t - item.delay) / (duration * 0.8f));
            float e = EaseOutBack(local);
            item.group.alpha = Mathf.Clamp01(local * 1.6f);
            item.rect.localScale = item.scale * Mathf.LerpUnclamped(0.88f, 1f, e);
        }
    }

    private void Finish()
    {
        playing = false;
        group.alpha = 1f;

        if (rect)
            rect.anchoredPosition = basePosition;

        transform.localScale = Vector3.one;

        foreach (Item item in items)
        {
            if (!item.rect)
                continue;

            item.group.alpha = 1f;
            item.rect.localScale = item.scale;
        }
    }

    private static float EaseOut(float x)
    {
        return 1f - (1f - x) * (1f - x) * (1f - x);
    }

    private static float EaseOutBack(float x)
    {
        const float c1 = 1.70158f;
        const float c3 = c1 + 1f;
        float p = x - 1f;
        return 1f + c3 * p * p * p + c1 * p * p;
    }
}
