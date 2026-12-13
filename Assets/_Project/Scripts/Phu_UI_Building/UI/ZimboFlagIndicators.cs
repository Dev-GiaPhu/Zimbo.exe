using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Mũi tên chỉ về chân cột các cờ đánh dấu kèm tên cờ (người chơi đặt tên khi cắm cờ),
/// để mỗi người chơi nhận ra đường về nhà của mình.
/// Đặt sẵn trong Canvas của Scene; mẫu "FlagMarker" chỉnh được trong Editor, lúc chạy chỉ nhân bản mẫu.
/// Thêm vào Scene: Tools/Zimbo/HUD/Thêm HUD còn thiếu vào Scene.
/// </summary>
public sealed class ZimboFlagIndicators : MonoBehaviour
{
    [Tooltip("Mẫu một mũi tên (con: Arrow = Image, Label = chữ). Để tắt sẵn.")]
    [SerializeField] private RectTransform template;
    [Tooltip("Khoảng cách tới mép màn hình khi cờ nằm ngoài tầm nhìn.")]
    [SerializeField] private float edgePadding = 70f;
    [Tooltip("Điểm mũi tên chỉ tới: độ cao trên gốc cờ (mét). 0 = chân cột cờ.")]
    [SerializeField] private float worldHeight = 0f;
    [Tooltip("Khi cờ trong tầm nhìn: mũi tên nằm cao hơn điểm chỉ tới bao nhiêu pixel (đầu mũi tên chạm chân cột).")]
    [SerializeField] private float onScreenArrowLift = 26f;
    [Tooltip("Hiện khoảng cách (m) sau tên.")]
    [SerializeField] private bool showDistance = true;
    [Tooltip("Màu mũi tên và số mét (giống kiểu mũi tên chỉ đồng đội).")]
    [SerializeField] private Color flagColor = new Color(1f, 0.32f, 0.25f);
    [Tooltip("Ẩn mũi tên khi đứng gần cờ hơn khoảng này (m).")]
    [SerializeField] private float hideWithin = 4f;

    private sealed class Marker
    {
        public RectTransform root;
        public RectTransform arrow;
        public TMP_Text label;
        public Image arrowImage;
    }

    private readonly List<(int id, Vector3 position, string owner)> flags = new List<(int, Vector3, string)>();
    private readonly List<Marker> markers = new List<Marker>();
    private RectTransform area;
    private Canvas canvas;

    private void Awake()
    {
        area = (RectTransform)transform;
        canvas = GetComponentInParent<Canvas>();

        if (template)
            template.gameObject.SetActive(false);
    }

    private void LateUpdate()
    {
        ZimboOnlineStructureStore store = ZimboOnlineStructureStore.Instance;
        ZimboOnlinePlayerBuilder local = ZimboOnlinePlayerBuilder.Local;
        Camera view = Camera.main;

        if (!template || !store || !local || !view)
        {
            HideFrom(0);
            return;
        }

        store.CollectMarkerFlags(flags);
        flags.Sort((a, b) => a.id.CompareTo(b.id));


        Camera uiCamera = canvas && canvas.renderMode != RenderMode.ScreenSpaceOverlay ? canvas.worldCamera : null;
        Rect rect = area.rect;
        int used = 0;

        foreach (var flag in flags)
        {

            float distance = Vector3.Distance(local.transform.position, flag.position);
            if (distance < hideWithin)
                continue;

            Marker marker = GetMarker(used++);
            // Chỉ hiện tên cờ (người chơi tự đặt khi cắm cờ).
            string name = string.IsNullOrEmpty(flag.owner) ? "Flag" : flag.owner;
            if (showDistance)
                name += " <color=#" + ColorUtility.ToHtmlStringRGB(flagColor) + ">" + Mathf.RoundToInt(distance) + "m</color>";
            marker.label.text = name;
            if (marker.arrowImage)
                marker.arrowImage.color = flagColor;

            Vector3 screen = view.WorldToScreenPoint(flag.position + Vector3.up * worldHeight);
            bool behind = screen.z < 0f;
            if (behind)
                screen = -screen;

            RectTransformUtility.ScreenPointToLocalPointInRectangle(area, screen, uiCamera, out Vector2 local2);
            local2 -= rect.center;
            Vector2 half = new Vector2(rect.width * 0.5f - edgePadding, rect.height * 0.5f - edgePadding);
            bool onScreen = !behind && Mathf.Abs(local2.x) <= half.x && Mathf.Abs(local2.y) <= half.y;
            Vector2 position;

            if (onScreen)
            {
                // Giống mũi tên đồng đội: dấu nhỏ chỉ xuống chân cột cờ, chữ phía trên.
                position = local2 + Vector2.up * onScreenArrowLift;
                marker.arrow.localRotation = Quaternion.Euler(0f, 0f, 180f);
                marker.arrow.localScale = Vector3.one * 0.7f;
                marker.label.rectTransform.anchoredPosition = new Vector2(0f, 36f);
            }
            else
            {
                // Ngoài màn hình: bám mép, mũi tên quay về phía cờ, chữ nằm phía trong.
                Vector2 direction = local2.sqrMagnitude > 0.01f ? local2.normalized : Vector2.up;
                float scale = Mathf.Min(
                    Mathf.Abs(direction.x) > 0.0001f ? half.x / Mathf.Abs(direction.x) : float.MaxValue,
                    Mathf.Abs(direction.y) > 0.0001f ? half.y / Mathf.Abs(direction.y) : float.MaxValue);
                position = direction * scale;
                float angle = Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg - 90f;
                marker.arrow.localRotation = Quaternion.Euler(0f, 0f, angle);
                marker.arrow.localScale = Vector3.one;
                marker.label.rectTransform.anchoredPosition = -direction * 46f;
            }

            marker.root.anchoredPosition = position;
        }

        HideFrom(used);
    }

    private Marker GetMarker(int index)
    {
        while (markers.Count <= index)
        {
            RectTransform clone = Instantiate(template, template.parent);
            clone.name = "FlagMarker_" + markers.Count;
            markers.Add(new Marker
            {
                root = clone,
                arrow = clone.Find("Arrow") as RectTransform,
                label = clone.GetComponentInChildren<TMP_Text>(true),
                arrowImage = clone.Find("Arrow") ? clone.Find("Arrow").GetComponent<Image>() : null
            });
        }

        Marker marker = markers[index];
        if (!marker.root.gameObject.activeSelf)
            marker.root.gameObject.SetActive(true);
        if (!marker.arrow)
            marker.arrow = marker.root;
        return marker;
    }

    private void HideFrom(int start)
    {
        for (int i = start; i < markers.Count; i++)
        {
            if (markers[i].root && markers[i].root.gameObject.activeSelf)
                markers[i].root.gameObject.SetActive(false);
        }
    }

#if UNITY_EDITOR
    /// <summary>Editor: dựng mặc định trong Canvas của Scene (gọi từ công cụ HUD).</summary>
    public static ZimboFlagIndicators Build(ZimboMenuUIBuilder ui, RectTransform canvasRect)
    {
        // Cùng kiểu với PlayerIndicators (mũi tên chỉ đồng đội), nằm ngay dưới lớp đó.
        GameObject root = new GameObject("FlagIndicators", typeof(RectTransform), typeof(Canvas));
        RectTransform rootRect = (RectTransform)root.transform;
        rootRect.SetParent(canvasRect, false);
        ZimboMenuUIBuilder.Stretch(rootRect);
        Canvas layerCanvas = root.GetComponent<Canvas>();
        layerCanvas.overrideSorting = true;
        layerCanvas.sortingOrder = 30;
        ZimboFlagIndicators indicators = root.AddComponent<ZimboFlagIndicators>();

        GameObject markerGo = new GameObject("FlagMarker", typeof(RectTransform), typeof(CanvasGroup));
        RectTransform marker = (RectTransform)markerGo.transform;
        marker.SetParent(rootRect, false);
        marker.anchorMin = marker.anchorMax = new Vector2(0.5f, 0.5f);
        marker.sizeDelta = new Vector2(48f, 48f);
        CanvasGroup group = markerGo.GetComponent<CanvasGroup>();
        group.blocksRaycasts = false;
        group.interactable = false;

        GameObject arrowGo = new GameObject("Arrow", typeof(RectTransform), typeof(Image));
        RectTransform arrow = (RectTransform)arrowGo.transform;
        arrow.SetParent(marker, false);
        arrow.sizeDelta = new Vector2(40f, 40f);
        Image image = arrowGo.GetComponent<Image>();
        image.sprite = UnityEditor.AssetDatabase.LoadAssetAtPath<Sprite>("Assets/_Project/Art/UI/HUD/HUD_FlagArrow.png");
        image.raycastTarget = false;

        GameObject labelGo = new GameObject("Label", typeof(RectTransform), typeof(TextMeshProUGUI));
        RectTransform labelRect = (RectTransform)labelGo.transform;
        labelRect.SetParent(marker, false);
        labelRect.sizeDelta = new Vector2(260f, 34f);
        TextMeshProUGUI label = labelGo.GetComponent<TextMeshProUGUI>();
        if (ui != null)
        {
            label.font = ui.BodyFont;
            label.fontSize = ui.Style.smallFontSize * 0.5f;
        }
        label.text = "Home 120m";
        label.color = Color.white;
        label.alignment = TextAlignmentOptions.Center;
        label.textWrappingMode = TextWrappingModes.NoWrap;
        label.richText = true;
        label.raycastTarget = false;
        label.outlineWidth = 0.22f;
        label.outlineColor = new Color32(0, 0, 0, 220);

        markerGo.SetActive(false);
        indicators.template = marker;
        return indicators;
    }
#endif
}
