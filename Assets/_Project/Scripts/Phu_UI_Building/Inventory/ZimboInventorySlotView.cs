
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// Hiển thị một ô Inventory hoặc Hotbar.
/// Không thay đổi RectTransform, Font hoặc màu sắc
/// đã được thiết kế trong Prefab.
///
/// Chuyển tiếp sự kiện chuột cho Inventory UI,
/// bao gồm vị trí kết thúc kéo để thả đồ ra World.
/// </summary>
[DisallowMultipleComponent]
public sealed class ZimboInventorySlotView :
    MonoBehaviour,
    IPointerClickHandler,
    IPointerEnterHandler,
    IPointerExitHandler,
    IBeginDragHandler,
    IDragHandler,
    IEndDragHandler,
    IDropHandler
{
    [Header("1. Sprite của Slot")]

    [Tooltip("Image nền chính của Slot.")]
    [SerializeField]
    private Image slotBackground;

    [Tooltip("Sprite khi ô không được chọn.")]
    [SerializeField]
    private Sprite normalSprite;

    [Tooltip(
        "Sprite hoàn chỉnh khi ô được chọn.\n" +
        "Thay trực tiếp Sprite nền, không tạo lớp phủ."
    )]
    [SerializeField]
    private Sprite selectedSprite;

    [Header("2. Nội dung")]

    [Tooltip("Image hiển thị Icon của Item.")]
    [SerializeField]
    private Image itemIcon;

    [Tooltip(
        "Text số lượng Item ở góc dưới bên phải.\n" +
        "Chỉ hiển thị từ x2 trở lên."
    )]
    [SerializeField]
    private TMP_Text quantityText;

    [Tooltip("Text số thứ tự của ô Hotbar.")]
    [SerializeField]
    private TMP_Text slotNumberText;

    // Giữ các field cũ để tương thích với
    // Prefab và Editor Tool phiên bản trước.
    // Tool nâng cấp sẽ loại bỏ các reference này.
    [SerializeField, HideInInspector]
    private GameObject selectionVisual;

    [SerializeField, HideInInspector]
    private TMP_Text itemNameText;

    private ZimboOnlineInventoryUI ui;

    private bool isHotbar;
    private int index;

    public void Initialize(
        ZimboOnlineInventoryUI owner,
        bool hotbar,
        int slotIndex)
    {
        ui = owner;
        isHotbar = hotbar;
        index = slotIndex;

        if (!slotBackground)
            slotBackground = GetComponent<Image>();

        // Tương thích với Sprite người dùng đã gán.
        if (!normalSprite && slotBackground)
            normalSprite = slotBackground.sprite;

        if (selectionVisual &&
            selectionVisual != gameObject)
        {
            selectionVisual.SetActive(false);
        }

        if (itemNameText)
        {
            itemNameText.text = "";
            itemNameText.enabled = false;
        }

        if (slotNumberText)
        {
            slotNumberText.text = isHotbar
                ? (index + 1).ToString()
                : "";
        }
    }

    public void SetContent(
        ZimboItemStack stack,
        ZimboItemDefinition definition,
        bool selected)
    {
        // Chỉ thay Sprite, không thay màu,
        // kích thước hoặc vị trí của Image nền.
        if (slotBackground)
        {
            slotBackground.sprite =
                selected && selectedSprite
                    ? selectedSprite
                    : normalSprite;
        }

        bool empty = stack.IsEmpty;

        if (itemIcon)
        {
            itemIcon.sprite =
                !empty && definition
                    ? definition.Icon
                    : null;

            itemIcon.enabled =
                !empty && itemIcon.sprite != null;
        }

        if (quantityText)
        {
            quantityText.text =
                !empty && stack.Amount > 1
                    ? "x" + stack.Amount
                    : "";
        }
    }

    public void OnPointerEnter(
        PointerEventData eventData)
    {
        if (ui)
        {
            ui.HoverSlot(
                isHotbar,
                index,
                eventData
            );
        }
    }

    public void OnPointerExit(
        PointerEventData eventData)
    {
        if (ui)
            ui.ExitSlot(isHotbar, index);
    }

    public void OnPointerClick(
        PointerEventData eventData)
    {
        if (ui)
        {
            ui.OnSlotClicked(
                isHotbar,
                index,
                eventData.button
            );
        }
    }

    public void OnBeginDrag(
        PointerEventData eventData)
    {
        if (ui)
            ui.BeginDrag(isHotbar, index, eventData);
    }

    public void OnDrag(
        PointerEventData eventData)
    {
        if (ui)
            ui.MoveDrag(eventData);
    }

    public void OnEndDrag(
        PointerEventData eventData)
    {
        if (ui)
        {
            // Cần truyền vị trí kết thúc kéo.
            // Nếu không có Slot đích hợp lệ,
            // Inventory UI sẽ kiểm tra xem đây là
            // thao tác hủy kéo hay thả đồ ra World.
            ui.EndDrag(eventData);
        }
    }

    public void OnDrop(
        PointerEventData eventData)
    {
        if (ui)
        {
            // Inventory UI tự phân biệt nguồn kéo
            // là Inventory, Hotbar hay Nearby.
            ui.DropOn(isHotbar, index);
        }
    }
}
