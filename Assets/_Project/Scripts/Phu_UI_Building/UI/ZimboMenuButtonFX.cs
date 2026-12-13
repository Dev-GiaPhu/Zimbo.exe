using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// Hiệu ứng chữ trên nút Menu: đổi màu khi rê chuột hoặc
/// chọn bằng bàn phím, chữ lún xuống khi nhấn, mờ khi khóa.
/// Sprite nền nút đổi bằng Sprite Swap của Button.
/// </summary>
[DisallowMultipleComponent]
[RequireComponent(typeof(Button))]
public sealed class ZimboMenuButtonFX : MonoBehaviour,
    IPointerEnterHandler,
    IPointerExitHandler,
    IPointerDownHandler,
    IPointerUpHandler,
    ISelectHandler,
    IDeselectHandler
{
    [SerializeField] private TMP_Text label;

    [SerializeField] private Color normalColor = Color.white;
    [SerializeField] private Color hoverColor = Color.yellow;
    [SerializeField] private Color disabledColor = Color.gray;

    [Tooltip("Chữ lún xuống bao nhiêu pixel UI khi nhấn.")]
    [SerializeField]
    [Min(0f)]
    private float pressOffset = 4f;

    private Button button;
    private Vector2 labelBasePosition;
    private bool hovered;
    private bool selected;
    private bool pressed;
    private bool lastInteractable = true;
    private bool initialized;

    public void Setup(TMP_Text text, Color normal, Color hover, Color disabled)
    {
        label = text;
        normalColor = normal;
        hoverColor = hover;
        disabledColor = disabled;
    }

    /// <summary>Màu chữ thường (ví dụ chữ cảnh báo).</summary>
    public void SetNormalColor(Color color)
    {
        normalColor = color;
        Apply();
    }

    private void Awake()
    {
        Initialize();
    }

    private void Initialize()
    {
        if (initialized)
            return;

        initialized = true;
        button = GetComponent<Button>();

        if (label)
            labelBasePosition = label.rectTransform.anchoredPosition;
    }

    private void OnEnable()
    {
        Initialize();

        hovered = false;
        pressed = false;
        Apply();
    }

    private void OnDisable()
    {
        selected = false;
    }

    private void LateUpdate()
    {
        if (button && button.interactable != lastInteractable)
            Apply();
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        hovered = true;
        Apply();
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        hovered = false;
        pressed = false;
        Apply();
    }

    public void OnPointerDown(PointerEventData eventData)
    {
        if (eventData.button != PointerEventData.InputButton.Left)
            return;

        pressed = true;
        Apply();
        ZimboSfx.PlayUi(ZimboSfx.Kind.Click);
    }

    public void OnPointerUp(PointerEventData eventData)
    {
        pressed = false;
        Apply();
    }

    public void OnSelect(BaseEventData eventData)
    {
        selected = true;
        Apply();
    }

    public void OnDeselect(BaseEventData eventData)
    {
        selected = false;
        Apply();
    }

    private void Apply()
    {
        if (!label || !button)
            return;

        lastInteractable = button.interactable;

        if (!lastInteractable)
            label.color = disabledColor;
        else if (hovered || selected)
            label.color = hoverColor;
        else
            label.color = normalColor;

        label.rectTransform.anchoredPosition =
            labelBasePosition +
            (pressed && lastInteractable
                ? new Vector2(0f, -pressOffset)
                : Vector2.zero);
    }
}
