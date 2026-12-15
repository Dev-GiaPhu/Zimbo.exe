using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Gợi ý phím tương tác nổi phía trên mục tiêu gần nhất:
/// "[E] Pick up Bandage x2", "[E] Open Supply Chest".
///
/// - Chỉ đọc dữ liệu phía Client (Player cục bộ), không gửi
///   gì lên Server. Cùng thứ tự ưu tiên với phím tương tác:
///   vật phẩm trước, rồi mới tới vật chứa mở được.
/// - Ẩn khi Player chết, khi mở Menu/Inventory chặn phím.
/// - Hiện/ẩn có hiệu ứng nảy và mờ dần, nhấp nhô nhẹ.
///
/// Được dựng sẵn bên trong prefab Menu trong World
/// (ZimboPauseMenu.Build), không cần đặt vào Scene.
/// </summary>
[DisallowMultipleComponent]
public sealed class ZimboInteractionPrompt : MonoBehaviour
{
    [Header("1. Liên kết (tự tạo khi dựng prefab)")]

    [SerializeField] private RectTransform root;
    [SerializeField] private CanvasGroup group;
    [SerializeField] private TMP_Text keyText;
    [SerializeField] private TMP_Text actionText;
    [SerializeField] private RectTransform keyBadge;

    [Header("2. Vị trí")]

    [Tooltip("Độ cao (World) phía trên gốc mục tiêu để đặt gợi ý.")]
    [SerializeField]
    [Min(0f)]
    private float worldHeight = 1.25f;

    [Tooltip("Dịch thêm theo trục dọc màn hình (pixel tham chiếu 1080p).")]
    [SerializeField]
    private float screenOffset = 24f;

    [Tooltip("Tốc độ bám theo mục tiêu (lớn = bám sát hơn).")]
    [SerializeField]
    [Min(1f)]
    private float followSharpness = 22f;

    [Header("3. Hiệu ứng")]

    [Tooltip("Thời gian hiện/ẩn (giây).")]
    [SerializeField]
    [Min(0.01f)]
    private float fadeTime = 0.12f;

    [Tooltip("Biên độ nhấp nhô (pixel).")]
    [SerializeField]
    [Min(0f)]
    private float bobAmount = 4f;

    [Tooltip("Tốc độ nhấp nhô.")]
    [SerializeField]
    [Min(0f)]
    private float bobSpeed = 3.2f;

    [Tooltip("Màu tên mục tiêu.")]
    [SerializeField]
    private Color highlightColor = new Color(1f, 0.82f, 0.45f, 1f);

    private Object currentTarget;
    private Vector2 currentPosition;
    private float visibility;
    private float popTimer;
    private Camera cachedCamera;
    private string lastText;
    private string lastKey;

    private void Awake()
    {
        if (group)
            group.alpha = 0f;

        if (root)
            root.localScale = Vector3.zero;
    }

    private void LateUpdate()
    {
        if (!root || !group)
            return;

        bool show = TryGetTarget(
            out Object target,
            out Vector3 worldPosition,
            out string action);

        Vector2 screen = default;

        if (show && !TryProject(worldPosition, out screen))
            show = false;

        float dt = Time.unscaledDeltaTime;

        if (show)
        {
            string key = ZimboInputBindings.GetKeyLabel(
                ZimboInputBindings.GetKey(ZimboInputAction.Interact, 0));

            if (!ReferenceEquals(target, currentTarget) || visibility <= 0.01f)
            {
                // Mục tiêu mới: nhảy thẳng tới vị trí, phát nảy.
                currentTarget = target;
                currentPosition = screen;
                popTimer = 0f;
            }

            if (action != lastText || key != lastKey)
            {
                lastText = action;
                lastKey = key;

                keyText.text = key;
                actionText.text = action;
            }

            float t = 1f - Mathf.Exp(-followSharpness * dt);
            currentPosition = Vector2.Lerp(currentPosition, screen, t);
        }

        visibility = Mathf.MoveTowards(visibility, show ? 1f : 0f, dt / fadeTime);

        if (visibility <= 0f)
        {
            currentTarget = null;

            if (root.gameObject.activeSelf)
                root.gameObject.SetActive(false);

            return;
        }

        if (!root.gameObject.activeSelf)
            root.gameObject.SetActive(true);

        popTimer += dt;

        // Nảy: phóng to quá đà rồi về 1.
        float pop = 1f + 0.18f * Mathf.Exp(-popTimer * 9f) * Mathf.Sin(popTimer * 22f);
        float ease = 1f - (1f - visibility) * (1f - visibility);

        root.localScale = Vector3.one * Mathf.Lerp(0.6f, 1f, ease) * pop;
        group.alpha = ease;

        float bob = Mathf.Sin(Time.unscaledTime * bobSpeed) * bobAmount;

        root.anchoredPosition = currentPosition + new Vector2(0f, screenOffset + bob);

        if (keyBadge)
        {
            // Phím nhấp nháy nhẹ để thu hút ánh nhìn.
            float pulse = 1f + 0.06f * Mathf.Sin(Time.unscaledTime * 6f);
            keyBadge.localScale = new Vector3(pulse, pulse, 1f);
        }
    }

    private bool TryGetTarget(
        out Object target,
        out Vector3 worldPosition,
        out string action)
    {
        target = null;
        worldPosition = default;
        action = null;

        ZimboOnlineItemPickup pickup = ZimboOnlineItemPickup.Local;

        if (!pickup ||
            pickup.IsOwnerDead ||
            ZimboInputBindings.GameplayInputBlocked)
        {
            return false;
        }

        ZimboInteractionTargeting.Target chosen = ZimboInteractionTargeting.Resolve(pickup);

        if (!chosen.IsValid)
            return false;

        switch (chosen.kind)
        {
            case ZimboInteractionTargeting.Kind.Item:
            {
                ZimboWorldItem item = (ZimboWorldItem)chosen.obj;
                string name = item.TryGetDefinition(out ZimboItemDefinition definition) &&
                              definition &&
                              !string.IsNullOrWhiteSpace(definition.DisplayName)
                    ? definition.DisplayName
                    : "Item";

                string amount = item.Amount > 1 ? " x" + item.Amount : string.Empty;

                target = item;
                worldPosition = item.transform.position + Vector3.up * (worldHeight * 0.6f);
                action = "Pick up " + Highlight(name) + amount;
                return true;
            }

            case ZimboInteractionTargeting.Kind.Container:
            {
                ZimboLootContainer container = (ZimboLootContainer)chosen.obj;
                Vector3 top = container.transform.position;
                top.y = container.TopHeight();

                target = container;
                worldPosition = top + Vector3.up * (worldHeight * 0.45f);
                action = "Open " + Highlight(container.DisplayName);
                return true;
            }

            case ZimboInteractionTargeting.Kind.Station:
            {
                ZimboCraftingStation station = (ZimboCraftingStation)chosen.obj;
                target = station;
                worldPosition = station.transform.position + Vector3.up * worldHeight;
                action = "Use " + Highlight(station.DisplayName);
                return true;
            }

            case ZimboInteractionTargeting.Kind.Gate:
            {
                ZimboOnlineStructureStore structures = ZimboOnlineStructureStore.Instance;

                if (!structures)
                    return false;

                target = structures;
                worldPosition = structures.StructurePosition(chosen.gateId) + Vector3.up * (worldHeight + 0.6f);
                action = (structures.IsGateOpen(chosen.gateId) ? "Close " : "Open ") + Highlight("Gate");
                return true;
            }

            case ZimboInteractionTargeting.Kind.Turret:
            {
                ZimboOnlineStructureStore structures = ZimboOnlineStructureStore.Instance;

                if (!structures)
                    return false;

                target = structures;
                worldPosition = structures.StructurePosition(chosen.gateId) + Vector3.up * (worldHeight + 0.5f);
                action = "Load " + Highlight("Turret") + " (" + structures.TurretAmmo(chosen.gateId) + "/" + structures.TurretCapacity + " ammo)";
                return true;
            }

            case ZimboInteractionTargeting.Kind.Trap:
            {
                ZimboOnlineStructureStore structures = ZimboOnlineStructureStore.Instance;

                if (!structures)
                    return false;

                target = structures;
                worldPosition = structures.StructurePosition(chosen.gateId) + Vector3.up * (worldHeight + 0.4f);
                float hold = ZimboOnlineItemPickup.TrapHoldProgress;
                action = "Hold to re-arm " + Highlight("Bear Trap") +
                         (hold > 0f ? " " + Mathf.RoundToInt(hold * 100f) + "%" : " (" + structures.StructureHealthPercent(chosen.gateId) + "% durability)");
                return true;
            }

            case ZimboInteractionTargeting.Kind.Bed:
            {
                ZimboOnlineStructureStore structures = ZimboOnlineStructureStore.Instance;

                if (!structures)
                    return false;

                target = structures;
                worldPosition = structures.StructurePosition(chosen.gateId) + Vector3.up * (worldHeight + 0.7f);
                action = "Sleep until dawn or the rain stops (safe area only)";
                return true;
            }

            case ZimboInteractionTargeting.Kind.Vending:
            {
                ZimboVendingMachine machine = (ZimboVendingMachine)chosen.obj;
                target = machine;
                worldPosition = machine.transform.position + Vector3.up * (worldHeight + 0.8f);
                action = machine.IsEmpty
                    ? "Use " + Highlight("Vending Machine") + " (empty)"
                    : "Shop " + Highlight("Vending Machine");
                return true;
            }
        }

        return false;
    }

    private string Highlight(string text)
    {
        return "<color=#" + ColorUtility.ToHtmlStringRGB(highlightColor) + ">" + text + "</color>";
    }

    private bool TryProject(Vector3 worldPosition, out Vector2 anchored)
    {
        anchored = default;

        if (!cachedCamera || !cachedCamera.isActiveAndEnabled)
            cachedCamera = Camera.main;

        if (!cachedCamera)
            return false;

        Vector3 screen = cachedCamera.WorldToScreenPoint(worldPosition);

        if (screen.z <= 0f)
            return false;

        RectTransform parent = root.parent as RectTransform;

        if (!parent)
            return false;

        return RectTransformUtility.ScreenPointToLocalPointInRectangle(
            parent,
            screen,
            null,
            out anchored);
    }

    /// <summary>
    /// Dựng gợi ý trong Canvas của Menu (gọi từ công cụ Editor).
    /// </summary>
    public static ZimboInteractionPrompt Build(ZimboMenuUIBuilder ui, RectTransform canvas)
    {
        ZimboGameMenuStyle style = ui.Style;

        // Canvas con, thứ tự vẽ thấp hơn Menu (Menu che gợi ý).
        GameObject layer = new GameObject("InteractionPrompt", typeof(RectTransform), typeof(Canvas));
        layer.transform.SetParent(canvas, false);

        RectTransform layerRect = (RectTransform)layer.transform;
        layerRect.anchorMin = Vector2.zero;
        layerRect.anchorMax = Vector2.one;
        layerRect.offsetMin = Vector2.zero;
        layerRect.offsetMax = Vector2.zero;

        Canvas layerCanvas = layer.GetComponent<Canvas>();
        layerCanvas.overrideSorting = true;
        layerCanvas.sortingOrder = 40;

        ZimboInteractionPrompt prompt = layer.AddComponent<ZimboInteractionPrompt>();

        // Gốc gợi ý: tâm màn hình, toạ độ do script cập nhật.
        GameObject rootGo = new GameObject(
            "Prompt",
            typeof(RectTransform),
            typeof(CanvasGroup),
            typeof(Image),
            typeof(HorizontalLayoutGroup),
            typeof(ContentSizeFitter));

        rootGo.transform.SetParent(layerRect, false);

        RectTransform rootRect = (RectTransform)rootGo.transform;
        rootRect.anchorMin = rootRect.anchorMax = new Vector2(0.5f, 0.5f);
        rootRect.pivot = new Vector2(0.5f, 0f);

        Image background = rootGo.GetComponent<Image>();
        background.color = new Color(0.05f, 0.04f, 0.05f, 0.82f);
        background.raycastTarget = false;
        ui.ApplySliced(background, style.panelSprite);

        // Cùng khung với Inventory / Crafting khi có HUD Skin (giữ kiểu Menu nếu thiếu).
        ZimboHudSkin skin = ZimboHudSkin.Load();
        bool skinned = skin && skin.panel;

        if (skinned)
        {
            background.color = new Color(1f, 1f, 1f, 0.94f);
            ZimboHudSkin.Apply(background, skin.panel, ZimboHudSkin.ThumbCellScale);
        }

        HorizontalLayoutGroup layout = rootGo.GetComponent<HorizontalLayoutGroup>();
        layout.padding = skinned ? new RectOffset(16, 26, 14, 14) : new RectOffset(12, 22, 10, 10);
        layout.spacing = 14f;
        layout.childAlignment = TextAnchor.MiddleCenter;
        layout.childControlWidth = true;
        layout.childControlHeight = true;
        layout.childForceExpandWidth = false;
        layout.childForceExpandHeight = false;

        ContentSizeFitter fitter = rootGo.GetComponent<ContentSizeFitter>();
        fitter.horizontalFit = ContentSizeFitter.FitMode.PreferredSize;
        fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

        // Ô phím.
        GameObject badge = new GameObject(
            "KeyBadge",
            typeof(RectTransform),
            typeof(Image),
            typeof(LayoutElement));

        badge.transform.SetParent(rootRect, false);

        Image badgeImage = badge.GetComponent<Image>();
        badgeImage.color = style.buttonColor;
        badgeImage.raycastTarget = false;
        ui.ApplySliced(badgeImage, style.buttonSprite);

        // Ô phím dùng ô craftCell của pack (21 px x 2.5 ~ 52 px, vừa khít ô 52).
        if (skin && skin.craftCell)
        {
            badgeImage.color = Color.white;
            ZimboHudSkin.Apply(badgeImage, skin.craftCell, ZimboHudSkin.ThumbCellScale);
        }

        LayoutElement badgeLayout = badge.GetComponent<LayoutElement>();
        badgeLayout.minWidth = 52f;
        badgeLayout.minHeight = 52f;
        badgeLayout.preferredWidth = 52f;
        badgeLayout.preferredHeight = 52f;

        TMP_Text key = CreateLabel(ui, (RectTransform)badge.transform, "E", style.bodyFontSize * 0.85f, style.textHoverColor);
        RectTransform keyRect = key.rectTransform;
        keyRect.anchorMin = Vector2.zero;
        keyRect.anchorMax = Vector2.one;
        keyRect.offsetMin = Vector2.zero;
        keyRect.offsetMax = new Vector2(0f, 2f);
        key.alignment = TextAlignmentOptions.Center;
        key.enableAutoSizing = true;
        key.fontSizeMin = 14f;
        key.fontSizeMax = style.bodyFontSize * 0.85f;

        // Chữ hành động.
        TMP_Text action = CreateLabel(ui, rootRect, "Open Crate", style.bodyFontSize * 0.8f, style.textColor);
        action.alignment = TextAlignmentOptions.MidlineLeft;
        action.textWrappingMode = TextWrappingModes.NoWrap;

        prompt.root = rootRect;
        prompt.group = rootGo.GetComponent<CanvasGroup>();
        prompt.group.alpha = 0f;
        prompt.group.blocksRaycasts = false;
        prompt.group.interactable = false;
        prompt.keyText = key;
        prompt.actionText = action;
        prompt.keyBadge = (RectTransform)badge.transform;
        prompt.highlightColor = style.selectedColor;

        rootGo.SetActive(false);

        return prompt;
    }

    private static TMP_Text CreateLabel(
        ZimboMenuUIBuilder ui,
        RectTransform parent,
        string text,
        float size,
        Color color)
    {
        GameObject go = new GameObject("Text", typeof(RectTransform), typeof(TextMeshProUGUI));
        go.transform.SetParent(parent, false);

        TextMeshProUGUI tmp = go.GetComponent<TextMeshProUGUI>();
        tmp.font = ui.BodyFont;
        tmp.text = text;
        tmp.fontSize = size;
        tmp.color = color;
        tmp.raycastTarget = false;
        tmp.richText = true;

        return tmp;
    }
}
