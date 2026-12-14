using System.Collections.Generic;
using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

/// <summary>
/// Khung chat góc dưới trái (trên thanh HP).
///
/// - [Enter] mở ô nhập, [Enter] gửi, [Esc] hủy. Khi gõ chữ, phím điều khiển nhân vật bị khóa.
/// - Tin nhắn Player: tên màu riêng theo Player. Thông báo hệ thống: chữ nghiêng, màu theo loại.
/// - Không gõ thì chỉ hiện vài dòng mới nhất rồi mờ dần, không che màn hình.
///
/// Đặt sẵn trong Canvas của Scene (Tools/Zimbo/HUD) để chỉnh trực tiếp.
/// </summary>
[DisallowMultipleComponent]
public sealed class ZimboChatUI : MonoBehaviour
{
    public static ZimboChatUI Instance { get; private set; }

    [Header("1. Liên kết (tự tạo khi dựng)")]
    [SerializeField] private TMP_Text logText;
    [SerializeField] private Image logBackground;
    [SerializeField] private CanvasGroup inputGroup;
    [SerializeField] private TMP_InputField input;
    [SerializeField] private TMP_Text hintText;

    [Header("2. Hiển thị")]
    [Tooltip("Số dòng tối đa hiện cùng lúc.")]
    [Range(3, 20)]
    [SerializeField] private int visibleLines = 8;

    [Tooltip("Thời gian (giây) một dòng còn hiện khi không mở chat.")]
    [Min(2f)]
    [SerializeField] private float lineLifetime = 12f;

    [Tooltip("Độ mờ nền khung chat khi đang gõ.")]
    [Range(0f, 1f)]
    [SerializeField] private float typingBackgroundAlpha = 0.55f;

    [Tooltip("Độ đậm ô nhập khi không gõ (vẫn thấy chỗ gõ).")]
    [Range(0f, 1f)]
    [SerializeField] private float idleInputAlpha = 0.35f;

    [Header("3. Màu")]
    [SerializeField] private Color messageColor = new Color(0.95f, 0.95f, 0.92f);
    [SerializeField] private Color systemColor = new Color(0.75f, 0.8f, 0.9f);
    [SerializeField] private Color joinColor = new Color(0.55f, 1f, 0.55f);
    [SerializeField] private Color leaveColor = new Color(1f, 0.7f, 0.4f);
    [SerializeField] private Color deathColor = new Color(1f, 0.4f, 0.38f);
    [SerializeField] private Color levelColor = new Color(1f, 0.88f, 0.4f);
    [SerializeField] private Color eventColor = new Color(0.6f, 0.85f, 1f);

    private static readonly Color[] NameColors =
    {
        new Color(0.45f, 0.85f, 1f), new Color(1f, 0.7f, 0.35f), new Color(0.6f, 1f, 0.5f), new Color(1f, 0.55f, 0.75f),
        new Color(0.85f, 0.7f, 1f), new Color(1f, 0.95f, 0.45f), new Color(0.45f, 1f, 0.85f), new Color(1f, 0.5f, 0.45f)
    };

    private readonly StringBuilder builder = new StringBuilder(1024);
    private bool typing;
    private bool blockPushed;
    private int openedFrame = -1;
    private int closedFrame = -1;
    private float refreshTimer;
    private bool dirty = true;

    // Cuộn lịch sử khi mở chat (dựng lúc chạy quanh logText, không cần sửa Scene).
    private ScrollRect scroll;
    private RectTransform viewport;
    private RectTransform content;
    private Scrollbar scrollbar;
    private CanvasGroup scrollbarGroup;
    private bool stickToBottom = true;
    private const float ScrollbarWidth = 8f;
    private const float WheelStepPixels = 60f;

    public bool IsTyping => typing;

    /// <summary>Đang gõ hoặc vừa đóng bằng Esc: Pause Menu không mở.</summary>
    public static bool BlocksPause => Instance && (Instance.typing || Instance.closedFrame == Time.frameCount);

    /// <summary>Màu tên Player (dùng chung với mũi tên chỉ hướng).</summary>
    public static Color NameColor(ulong clientId)
    {
        return NameColors[(int)(clientId % (ulong)NameColors.Length)];
    }

    private void Awake()
    {
        if (GetComponentInParent<ZimboPauseMenu>(true))
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        ZimboOnlineChat.EnsureInstance();
        ZimboOnlineChat.LineReceived += OnLine;

        if (input)
        {
            input.characterLimit = ZimboOnlineChat.MaxTextLength;
            input.lineType = TMP_InputField.LineType.SingleLine;
            input.richText = false;
        }

        SetupScroll();
        SetTyping(false);
    }

    private void OnDestroy()
    {
        ZimboOnlineChat.LineReceived -= OnLine;

        if (blockPushed)
        {
            ZimboInputBindings.PopGameplayBlock();
            blockPushed = false;
        }

        if (Instance == this)
            Instance = null;
    }

    private void OnDisable()
    {
        if (typing)
            SetTyping(false);
    }

    private void OnLine(ZimboChatLine line)
    {
        dirty = true;

        if (line.kind == ZimboChatKind.Player)
        {
            ZimboOnlinePlayerProgression local = ZimboOnlinePlayerProgression.Local;

            if (!local || line.senderId != local.OwnerClientId)
                ZimboSfx.PlayUi(ZimboSfx.Kind.ChatPing);
        }
    }

    private void Update()
    {
        bool inWorld = ZimboOnlinePlayerProgression.Local;

        if (!inWorld)
        {
            if (typing)
                SetTyping(false);

            if (logText && logText.enabled)
                logText.enabled = false;

            if (inputGroup && inputGroup.alpha > 0f)
            {
                inputGroup.alpha = 0f;
                inputGroup.blocksRaycasts = false;
            }

            return;
        }

        HandleKeys();

        // Túi đồ mở: ẩn khung chat (trừ khi đang gõ) để không đè lên túi.
        ZimboOnlineInventoryUI bag = ZimboOnlineInventoryUI.LocalInstance;
        bool bagOpen = !typing && bag && bag.IsInventoryOpen;

        if (logText && logText.enabled == bagOpen)
        {
            logText.enabled = !bagOpen;
            dirty = true;
        }

        if (inputGroup)
        {
            // Ô nhập mờ chỉ để biết chỗ gõ: không nhận chuột (không cản bắn),
            // chỉ mở bằng Enter.
            float target = bagOpen ? 0f : (typing ? 1f : idleInputAlpha);
            inputGroup.blocksRaycasts = typing;
            inputGroup.interactable = typing;

            if (!Mathf.Approximately(inputGroup.alpha, target))
                inputGroup.alpha = Mathf.MoveTowards(inputGroup.alpha, target, Time.unscaledDeltaTime * 5f);
        }

        HandleWheel();
        refreshTimer -= Time.unscaledDeltaTime;

        // Đang gõ thì chữ không mờ dần: chỉ vẽ lại khi có tin mới.
        if (dirty || (!typing && refreshTimer <= 0f))
        {
            refreshTimer = 0.2f;
            dirty = false;
            Redraw();
        }
    }

    private void HandleKeys()
    {
        Keyboard keyboard = Keyboard.current;

        if (keyboard == null)
            return;

        bool enter = keyboard.enterKey.wasPressedThisFrame || keyboard.numpadEnterKey.wasPressedThisFrame;

        if (!typing)
        {
            // Chỉ mở bằng Enter.
            if (enter && !ZimboInputBindings.GameplayInputBlocked)
                SetTyping(true);

            return;
        }

        if (Time.frameCount == openedFrame)
            return;

        if (keyboard.escapeKey.wasPressedThisFrame)
        {
            SetTyping(false);
            return;
        }

        if (enter)
        {
            string text = input ? input.text : string.Empty;
            ZimboOnlineChat.Send(text);
            SetTyping(false);
            return;
        }

        // Giữ con trỏ trong ô nhập khi đang gõ.
        if (input && !input.isFocused)
            input.ActivateInputField();
    }

    private void SetTyping(bool value)
    {
        if (!value && typing)
            closedFrame = Time.frameCount;

        typing = value;
        dirty = true;

        if (value)
        {
            openedFrame = Time.frameCount;

            if (!blockPushed)
            {
                ZimboInputBindings.PushGameplayBlock();
                blockPushed = true;
            }
        }
        else if (blockPushed)
        {
            ZimboInputBindings.PopGameplayBlock();
            blockPushed = false;
        }

        if (inputGroup)
        {
            // Không gõ: ô nhập vẫn hiện mờ để biết chỗ gõ; độ mờ chuyển mượt trong Update.
            inputGroup.blocksRaycasts = value;
            inputGroup.interactable = value;
        }

        if (input)
        {
            if (value)
            {
                input.text = string.Empty;
                input.Select();
                input.ActivateInputField();
            }
            else
            {
                input.DeactivateInputField();
                input.text = string.Empty;
            }
        }

        if (logBackground)
        {
            Color color = logBackground.color;
            color.a = value ? typingBackgroundAlpha : 0f;
            logBackground.color = color;
            logBackground.enabled = value;
            // Đang gõ: nhận chuột để kéo cuộn khung chat.
            logBackground.raycastTarget = value && scroll;
        }

        // Mở/đóng chat đều quay về tin mới nhất.
        stickToBottom = true;

        // ScrollRect (Permanent) tự bật lại GameObject thanh cuộn mỗi khung hình,
        // nên ẩn bằng CanvasGroup: chỉ thấy và kéo được khi đang mở chat.
        SetScrollbarVisible(value);

        if (hintText)
            hintText.enabled = value;

        SetPlaceholder(value);
    }

    // Lúc chưa gõ: ô nhập mờ ghi rõ phím để mở chat.
    private void SetPlaceholder(bool isTyping)
    {
        if (input && input.placeholder is TMP_Text placeholder)
            placeholder.text = isTyping ? "Say something..." : "Press [Enter] to chat";
    }

    private void Redraw()
    {
        if (!logText)
            return;

        IReadOnlyList<ZimboChatLine> history = ZimboOnlineChat.History;
        float now = Time.unscaledTime;
        builder.Clear();

        // Đang gõ: hiện toàn bộ lịch sử để cuộn xem lại. Không gõ: chỉ vài dòng mới nhất.
        int start = typing && scroll ? 0 : Mathf.Max(0, history.Count - (typing ? visibleLines * 2 : visibleLines));

        for (int i = start; i < history.Count; i++)
        {
            ZimboChatLine line = history[i];
            float age = now - line.time;
            float alpha = typing ? 1f : Mathf.Clamp01((lineLifetime - age) / 2f);

            if (alpha <= 0.01f)
                continue;

            if (builder.Length > 0)
                builder.Append('\n');

            builder.Append("<alpha=#").Append(((int)(alpha * 255f)).ToString("X2")).Append('>');

            if (line.kind == ZimboChatKind.Player)
            {
                builder.Append("<color=#").Append(ColorUtility.ToHtmlStringRGB(NameColor(line.senderId))).Append('>')
                    .Append(line.sender).Append("</color>")
                    .Append("<color=#").Append(ColorUtility.ToHtmlStringRGB(messageColor)).Append(">: <noparse>")
                    .Append(line.text).Append("</noparse></color>");
            }
            else
            {
                builder.Append("<i><color=#").Append(ColorUtility.ToHtmlStringRGB(KindColor(line.kind))).Append('>')
                    .Append(KindIcon(line.kind)).Append(' ').Append("<noparse>").Append(line.text).Append("</noparse></color></i>");
            }
        }

        logText.text = builder.ToString();
        FitContent();
    }

    // ==================================================
    // CUỘN LỊCH SỬ
    // ==================================================

    /// <summary>
    /// Bọc logText trong ScrollRect (Viewport có RectMask2D + thanh cuộn dọc bên phải).
    /// Dựng lúc chạy để khung chat đã đặt sẵn trong Scene không phải dựng lại.
    /// </summary>
    private void SetupScroll()
    {
        if (scroll || !logText || !logBackground)
            return;

        RectTransform frame = logBackground.rectTransform;
        RectTransform textRect = logText.rectTransform;

        if (textRect.parent != frame)
            return;

        Vector2 padMin = textRect.offsetMin;
        Vector2 padMax = textRect.offsetMax;

        GameObject viewGo = new GameObject("Viewport", typeof(RectTransform), typeof(RectMask2D));
        viewGo.layer = gameObject.layer;
        viewport = (RectTransform)viewGo.transform;
        viewport.SetParent(frame, false);
        viewport.anchorMin = textRect.anchorMin;
        viewport.anchorMax = textRect.anchorMax;
        viewport.pivot = textRect.pivot;
        viewport.offsetMin = padMin;
        viewport.offsetMax = padMax - new Vector2(ScrollbarWidth + 4f, 0f);

        // Nội dung bám đáy khung: ít dòng thì nằm dưới cùng, nhiều dòng thì dài lên trên.
        content = textRect;
        content.SetParent(viewport, false);
        content.anchorMin = new Vector2(0f, 0f);
        content.anchorMax = new Vector2(1f, 0f);
        content.pivot = new Vector2(0f, 0f);
        content.offsetMin = Vector2.zero;
        content.offsetMax = Vector2.zero;
        content.sizeDelta = new Vector2(0f, viewport.rect.height);
        content.anchoredPosition = Vector2.zero;
        logText.overflowMode = TextOverflowModes.Overflow;

        GameObject barGo = new GameObject("Scrollbar", typeof(RectTransform), typeof(CanvasGroup), typeof(Image), typeof(Scrollbar));
        barGo.layer = gameObject.layer;
        RectTransform barRect = (RectTransform)barGo.transform;
        barRect.SetParent(frame, false);
        barRect.anchorMin = new Vector2(1f, 0f);
        barRect.anchorMax = new Vector2(1f, 1f);
        barRect.pivot = new Vector2(1f, 0.5f);
        barRect.sizeDelta = new Vector2(ScrollbarWidth, padMax.y - padMin.y);
        barRect.anchoredPosition = new Vector2(padMax.x, (padMin.y + padMax.y) * 0.5f);
        barGo.GetComponent<Image>().color = new Color(1f, 1f, 1f, 0.08f);

        GameObject handleGo = new GameObject("Handle", typeof(RectTransform), typeof(Image));
        handleGo.layer = gameObject.layer;
        RectTransform handleRect = (RectTransform)handleGo.transform;
        handleRect.SetParent(barRect, false);
        handleRect.offsetMin = Vector2.zero;
        handleRect.offsetMax = Vector2.zero;
        Image handle = handleGo.GetComponent<Image>();
        handle.color = new Color(1f, 1f, 1f, 0.45f);

        scrollbar = barGo.GetComponent<Scrollbar>();
        scrollbarGroup = barGo.GetComponent<CanvasGroup>();
        scrollbar.direction = Scrollbar.Direction.BottomToTop;
        scrollbar.handleRect = handleRect;
        scrollbar.targetGraphic = handle;

        scroll = frame.gameObject.AddComponent<ScrollRect>();
        scroll.viewport = viewport;
        scroll.content = content;
        scroll.horizontal = false;
        scroll.vertical = true;
        scroll.movementType = ScrollRect.MovementType.Clamped;
        scroll.inertia = false;
        scroll.scrollSensitivity = 0f; // Lăn chuột xử lý trong HandleWheel (không cần trỏ chuột lên khung).
        scroll.verticalScrollbar = scrollbar;
        scroll.verticalScrollbarVisibility = ScrollRect.ScrollbarVisibility.Permanent;

        SetScrollbarVisible(false);
    }

    private void SetScrollbarVisible(bool visible)
    {
        if (!scrollbarGroup)
            return;

        scrollbarGroup.alpha = visible ? 1f : 0f;
        scrollbarGroup.blocksRaycasts = visible;
        scrollbarGroup.interactable = visible;
    }

    /// <summary>Đang ở tin mới nhất (đáy) hay đã cuộn lên xem tin cũ.</summary>
    private bool AtBottom => !content || content.anchoredPosition.y >= -2f;

    private float MaxScroll => content && viewport ? Mathf.Max(0f, content.sizeDelta.y - viewport.rect.height) : 0f;

    private void HandleWheel()
    {
        if (!typing || !scroll)
            return;

        Mouse mouse = Mouse.current;

        if (mouse == null)
            return;

        float wheel = mouse.scroll.ReadValue().y;

        if (Mathf.Abs(wheel) > 0.01f)
        {
            // Lăn lên (dương) = xem tin cũ hơn = kéo nội dung xuống.
            Vector2 pos = content.anchoredPosition;
            pos.y = Mathf.Clamp(pos.y - Mathf.Sign(wheel) * WheelStepPixels, -MaxScroll, 0f);
            content.anchoredPosition = pos;
        }

        stickToBottom = AtBottom;
    }

    // Đặt chiều cao nội dung theo chữ; giữ nguyên chỗ đang xem nếu đã cuộn lên.
    private void FitContent()
    {
        if (!scroll || !content || !viewport)
            return;

        float width = viewport.rect.width;
        float height = Mathf.Max(viewport.rect.height, logText.GetPreferredValues(logText.text, width, 0f).y);
        float oldHeight = content.sizeDelta.y;
        bool follow = !typing || stickToBottom;

        content.sizeDelta = new Vector2(0f, height);
        Vector2 pos = content.anchoredPosition;
        pos.y = follow ? 0f : Mathf.Clamp(pos.y - (height - oldHeight), -MaxScroll, 0f);
        content.anchoredPosition = pos;
        scroll.StopMovement();
    }

    private Color KindColor(ZimboChatKind kind)
    {
        switch (kind)
        {
            case ZimboChatKind.Join: return joinColor;
            case ZimboChatKind.Leave: return leaveColor;
            case ZimboChatKind.Death: return deathColor;
            case ZimboChatKind.LevelUp: return levelColor;
            case ZimboChatKind.Event: return eventColor;
            default: return systemColor;
        }
    }

    private static string KindIcon(ZimboChatKind kind)
    {
        switch (kind)
        {
            case ZimboChatKind.Join: return "+";
            case ZimboChatKind.Leave: return "-";
            case ZimboChatKind.Death: return "x";
            case ZimboChatKind.LevelUp: return "^";
            default: return "*";
        }
    }

    // ==================================================
    // DỰNG GIAO DIỆN (Editor)
    // ==================================================

    public static ZimboChatUI Build(ZimboMenuUIBuilder ui, RectTransform canvas)
    {
        ZimboGameMenuStyle style = ui.Style;

        GameObject layer = new GameObject("ChatUI", typeof(RectTransform), typeof(Canvas), typeof(GraphicRaycaster));
        layer.transform.SetParent(canvas, false);
        RectTransform layerRect = (RectTransform)layer.transform;
        ZimboMenuUIBuilder.Stretch(layerRect);

        Canvas layerCanvas = layer.GetComponent<Canvas>();
        layerCanvas.overrideSorting = true;
        layerCanvas.sortingOrder = 36;

        ZimboChatUI view = layer.AddComponent<ZimboChatUI>();

        // Khung log: dưới trái, phía trên thanh HP/Đói/Khát.
        GameObject logGo = new GameObject("ChatLog", typeof(RectTransform), typeof(Image));
        logGo.transform.SetParent(layerRect, false);
        RectTransform logRect = (RectTransform)logGo.transform;
        logRect.anchorMin = logRect.anchorMax = new Vector2(0f, 0f);
        logRect.pivot = new Vector2(0f, 0f);
        logRect.sizeDelta = new Vector2(600f, 250f);
        logRect.anchoredPosition = new Vector2(180f, 272f);
        view.logBackground = logGo.GetComponent<Image>();
        view.logBackground.color = new Color(0f, 0f, 0f, 0f);
        view.logBackground.raycastTarget = false;

        if (style.panelSprite)
            ui.ApplySliced(view.logBackground, style.panelSprite);

        view.logBackground.color = new Color(0.05f, 0.05f, 0.06f, 0f);
        view.logBackground.enabled = false;

        GameObject textGo = new GameObject("Lines", typeof(RectTransform), typeof(TextMeshProUGUI));
        textGo.transform.SetParent(logRect, false);
        RectTransform textRect = (RectTransform)textGo.transform;
        ZimboMenuUIBuilder.Stretch(textRect);
        textRect.offsetMin = new Vector2(18f, 14f);
        textRect.offsetMax = new Vector2(-18f, -14f);

        TextMeshProUGUI tmp = textGo.GetComponent<TextMeshProUGUI>();
        tmp.font = ui.BodyFont;
        tmp.fontSize = style.smallFontSize * 0.6f;
        tmp.color = Color.white;
        tmp.alignment = TextAlignmentOptions.BottomLeft;
        tmp.textWrappingMode = TextWrappingModes.Normal;
        tmp.overflowMode = TextOverflowModes.Truncate;
        tmp.richText = true;
        tmp.raycastTarget = false;
        tmp.lineSpacing = 4f;
        tmp.outlineWidth = 0.18f;
        tmp.outlineColor = new Color32(0, 0, 0, 200);
        tmp.text = string.Empty;
        view.logText = tmp;

        // Ô nhập: ngay dưới khung log.
        GameObject inputRoot = new GameObject("ChatInput", typeof(RectTransform), typeof(CanvasGroup), typeof(VerticalLayoutGroup));
        inputRoot.transform.SetParent(layerRect, false);
        RectTransform inputRect = (RectTransform)inputRoot.transform;
        inputRect.anchorMin = inputRect.anchorMax = new Vector2(0f, 0f);
        inputRect.pivot = new Vector2(0f, 0f);
        inputRect.sizeDelta = new Vector2(600f, 66f);
        inputRect.anchoredPosition = new Vector2(180f, 200f);
        VerticalLayoutGroup inputLayout = inputRoot.GetComponent<VerticalLayoutGroup>();
        inputLayout.childControlHeight = true;
        inputLayout.childControlWidth = true;
        inputLayout.childForceExpandHeight = true;
        view.inputGroup = inputRoot.GetComponent<CanvasGroup>();

        view.input = ui.CreateInputField(inputRect, string.Empty, TMP_InputField.ContentType.Standard, 0f, "Say something...");
        view.input.pointSize = style.smallFontSize * 0.65f;

        foreach (TMP_Text text in view.input.GetComponentsInChildren<TMP_Text>(true))
            text.fontSize = style.smallFontSize * 0.65f;

        view.hintText = ui.CreateText(layerRect, "[Enter] send   [Esc] cancel", style.smallFontSize * 0.45f, style.mutedTextColor, TextAlignmentOptions.Left, 30f);
        RectTransform hintRect = view.hintText.rectTransform;
        hintRect.anchorMin = hintRect.anchorMax = new Vector2(0f, 0f);
        hintRect.pivot = new Vector2(0f, 1f);
        hintRect.sizeDelta = new Vector2(600f, 30f);
        hintRect.anchoredPosition = new Vector2(188f, 198f);
        view.hintText.enabled = false;

        view.SetPlaceholder(false);
        view.inputGroup.alpha = 0f;
        view.inputGroup.blocksRaycasts = false;
        view.inputGroup.interactable = false;
        return view;
    }
}
