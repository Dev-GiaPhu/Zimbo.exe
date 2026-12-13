using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Mũi tên chỉ hướng tới đồng đội + tên + khoảng cách (m).
///
/// - Đồng đội ngoài màn hình: mũi tên bám mép màn hình, xoay về phía họ.
/// - Đồng đội trong màn hình và ở xa: dấu nhỏ trên đầu kèm khoảng cách.
/// - Ở gần (dưới hideDistance) thì ẩn để không rối màn hình.
/// - Màu theo Player (giống màu tên trong chat).
///
/// Đặt sẵn trong Canvas của Scene (Tools/Zimbo/HUD) để chỉnh trực tiếp.
/// </summary>
[DisallowMultipleComponent]
public sealed class ZimboPlayerIndicatorHUD : MonoBehaviour
{
    [Tooltip("Mẫu một chỉ báo (Arrow + Label). Ẩn sẵn, tự nhân bản khi cần.")]
    [SerializeField] private RectTransform template;

    [Tooltip("Khoảng cách (m) dưới mức này thì ẩn chỉ báo.")]
    [Min(0f)]
    [SerializeField] private float hideDistance = 9f;

    [Tooltip("Lề (px Canvas) giữa mũi tên và mép màn hình.")]
    [Min(0f)]
    [SerializeField] private float edgeMargin = 70f;

    [Tooltip("Độ cao (m) trên đầu Player để đặt dấu khi họ trong màn hình.")]
    [SerializeField] private float headHeight = 2.2f;

    [Tooltip("Hiện tên Player cạnh khoảng cách.")]
    [SerializeField] private bool showNames = true;

    private sealed class Item
    {
        public RectTransform root;
        public RectTransform arrow;
        public Image arrowImage;
        public TMP_Text label;
        public CanvasGroup group;
        public float alpha;
    }

    private readonly List<Item> items = new List<Item>();
    private RectTransform area;
    private Camera cachedCamera;
    private Sprite arrowSprite;

    private void Awake()
    {
        if (GetComponentInParent<ZimboPauseMenu>(true))
        {
            Destroy(gameObject);
            return;
        }

        area = (RectTransform)transform;

        if (template)
            template.gameObject.SetActive(false);
    }

    private void LateUpdate()
    {
        ZimboOnlinePlayerProgression local = ZimboOnlinePlayerProgression.Local;

        if (!cachedCamera || !cachedCamera.isActiveAndEnabled)
            cachedCamera = Camera.main;

        int used = 0;

        if (local && cachedCamera && template)
        {
            Vector3 origin = local.transform.position;
            Rect rect = area.rect;
            Vector2 half = new Vector2(rect.width * 0.5f - edgeMargin, rect.height * 0.5f - edgeMargin);

            foreach (ZimboOnlinePlayerProgression player in ZimboOnlinePlayerProgression.Active)
            {
                if (!player || player == local || !player.IsSpawned)
                    continue;

                Vector3 target = player.transform.position;
                Vector3 flat = target - origin;
                flat.y = 0f;
                float distance = flat.magnitude;

                if (distance < hideDistance)
                    continue;

                Item item = GetItem(used++);
                Place(item, player, target, distance, half);
            }
        }

        float dt = Time.unscaledDeltaTime;

        for (int i = 0; i < items.Count; i++)
        {
            Item item = items[i];
            bool shown = i < used;
            item.alpha = Mathf.MoveTowards(item.alpha, shown ? 1f : 0f, dt * 6f);
            item.group.alpha = item.alpha;

            if (!shown && item.alpha <= 0f && item.root.gameObject.activeSelf)
                item.root.gameObject.SetActive(false);
        }
    }

    private void Place(Item item, ZimboOnlinePlayerProgression player, Vector3 target, float distance, Vector2 half)
    {
        if (!item.root.gameObject.activeSelf)
        {
            item.root.gameObject.SetActive(true);
            item.alpha = 0f;
        }

        Color color = ZimboChatUI.NameColor(player.OwnerClientId);
        item.arrowImage.color = color;

        Vector3 screen = cachedCamera.WorldToScreenPoint(target + Vector3.up * headHeight);
        bool behind = screen.z < 0f;

        if (behind)
            screen = -screen;

        Vector2 local;
        RectTransformUtility.ScreenPointToLocalPointInRectangle(area, screen, UiCamera(), out local);
        local -= area.rect.center;

        bool onScreen = !behind && Mathf.Abs(local.x) <= half.x && Mathf.Abs(local.y) <= half.y;
        Vector2 position;

        if (onScreen)
        {
            // Trong màn hình: dấu nhỏ chỉ xuống trên đầu.
            position = local;
            item.arrow.localRotation = Quaternion.Euler(0f, 0f, 180f);
            item.arrow.localScale = Vector3.one * 0.7f;
            item.label.rectTransform.anchoredPosition = new Vector2(0f, 36f);
        }
        else
        {
            // Ngoài màn hình: bám mép, mũi tên quay về phía Player.
            Vector2 direction = local.sqrMagnitude > 0.01f ? local.normalized : Vector2.up;
            float scale = Mathf.Min(
                Mathf.Abs(direction.x) > 0.0001f ? half.x / Mathf.Abs(direction.x) : float.MaxValue,
                Mathf.Abs(direction.y) > 0.0001f ? half.y / Mathf.Abs(direction.y) : float.MaxValue);
            position = direction * scale;
            float angle = Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg - 90f;
            item.arrow.localRotation = Quaternion.Euler(0f, 0f, angle);
            item.arrow.localScale = Vector3.one;
            item.label.rectTransform.anchoredPosition = -direction * 46f;
        }

        // 1 - e^(-41.6*dt) ~ Lerp 0.5 mỗi frame ở 60 FPS, độc lập frame rate.
        item.root.anchoredPosition = Vector2.Lerp(item.root.anchoredPosition, position,
            item.alpha < 0.05f ? 1f : 1f - Mathf.Exp(-41.6f * Time.unscaledDeltaTime));

        string meters = Mathf.RoundToInt(distance) + "m";
        item.label.text = showNames
            ? ZimboOnlineChat.NameOf(player.OwnerClientId) + " <color=#" + ColorUtility.ToHtmlStringRGB(color) + ">" + meters + "</color>"
            : meters;
    }

    private Camera UiCamera()
    {
        Canvas canvas = GetComponentInParent<Canvas>();
        Canvas root = canvas ? canvas.rootCanvas : null;
        return root && root.renderMode != RenderMode.ScreenSpaceOverlay ? root.worldCamera : null;
    }

    private Item GetItem(int index)
    {
        while (items.Count <= index)
        {
            RectTransform root = Instantiate(template, template.parent);
            root.name = "Indicator_" + items.Count;
            root.gameObject.SetActive(false);

            Item item = new Item
            {
                root = root,
                arrow = (RectTransform)root.Find("Arrow"),
                label = root.GetComponentInChildren<TMP_Text>(true),
                group = root.GetComponent<CanvasGroup>()
            };

            if (!item.group)
                item.group = root.gameObject.AddComponent<CanvasGroup>();

            item.group.blocksRaycasts = false;
            item.group.interactable = false;

            if (!item.arrow)
                item.arrow = root;

            item.arrowImage = item.arrow.GetComponent<Image>();

            if (item.arrowImage && !item.arrowImage.sprite)
                item.arrowImage.sprite = ArrowSprite();

            items.Add(item);
        }

        return items[index];
    }

    private Sprite ArrowSprite()
    {
        if (arrowSprite)
            return arrowSprite;

        // Mũi tên pixel 16x16 hướng lên, viền tối (tự vẽ vì gói ảnh không có).
        string[] rows =
        {
            ".......KK.......",
            "......KwwK......",
            ".....KwwwwK.....",
            "....KwwwwwwK....",
            "...KwwwwwwwwK...",
            "..KwwwwwwwwwwK..",
            ".KwwwwwwwwwwwwK.",
            "KKKKKwwwwwwKKKKK",
            "....KwwwwwwK....",
            "....KwwwwwwK....",
            "....KwwwwwwK....",
            "....KKKKKKKK...."
        };

        Texture2D texture = new Texture2D(16, 16, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
        Color clear = new Color(0f, 0f, 0f, 0f);
        Color dark = new Color(0.08f, 0.06f, 0.06f, 1f);

        for (int y = 0; y < 16; y++)
        {
            for (int x = 0; x < 16; x++)
            {
                int row = 15 - y - 2;
                char c = row >= 0 && row < rows.Length ? rows[row][x] : '.';
                texture.SetPixel(x, y, c == 'w' ? Color.white : c == 'K' ? dark : clear);
            }
        }

        texture.Apply();
        arrowSprite = Sprite.Create(texture, new Rect(0, 0, 16, 16), new Vector2(0.5f, 0.5f), 16f);
        return arrowSprite;
    }

    // ==================================================
    // DỰNG GIAO DIỆN (Editor)
    // ==================================================

    public static ZimboPlayerIndicatorHUD Build(ZimboMenuUIBuilder ui, RectTransform canvas)
    {
        GameObject layer = new GameObject("PlayerIndicators", typeof(RectTransform), typeof(Canvas));
        layer.transform.SetParent(canvas, false);
        RectTransform layerRect = (RectTransform)layer.transform;
        ZimboMenuUIBuilder.Stretch(layerRect);

        Canvas layerCanvas = layer.GetComponent<Canvas>();
        layerCanvas.overrideSorting = true;
        layerCanvas.sortingOrder = 31;

        ZimboPlayerIndicatorHUD hud = layer.AddComponent<ZimboPlayerIndicatorHUD>();

        GameObject itemGo = new GameObject("IndicatorTemplate", typeof(RectTransform), typeof(CanvasGroup));
        itemGo.transform.SetParent(layerRect, false);
        RectTransform itemRect = (RectTransform)itemGo.transform;
        itemRect.anchorMin = itemRect.anchorMax = new Vector2(0.5f, 0.5f);
        itemRect.sizeDelta = new Vector2(48f, 48f);

        GameObject arrowGo = new GameObject("Arrow", typeof(RectTransform), typeof(Image));
        arrowGo.transform.SetParent(itemRect, false);
        RectTransform arrowRect = (RectTransform)arrowGo.transform;
        arrowRect.sizeDelta = new Vector2(40f, 40f);
        Image arrow = arrowGo.GetComponent<Image>();
        arrow.raycastTarget = false;

        GameObject labelGo = new GameObject("Label", typeof(RectTransform), typeof(TextMeshProUGUI));
        labelGo.transform.SetParent(itemRect, false);
        RectTransform labelRect = (RectTransform)labelGo.transform;
        labelRect.sizeDelta = new Vector2(260f, 34f);
        TextMeshProUGUI label = labelGo.GetComponent<TextMeshProUGUI>();
        label.font = ui.BodyFont;
        label.fontSize = ui.Style.smallFontSize * 0.5f;
        label.alignment = TextAlignmentOptions.Center;
        label.textWrappingMode = TextWrappingModes.NoWrap;
        label.richText = true;
        label.raycastTarget = false;
        label.outlineWidth = 0.22f;
        label.outlineColor = new Color32(0, 0, 0, 220);

        hud.template = itemRect;
        itemGo.SetActive(false);
        return hud;
    }
}
