
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// Hiển thị một vật phẩm trong Nearby Panel.
///
/// Hiển thị Icon, tên và số lượng.
/// Click trái một lần để nhặt.
/// Kéo chuột trái để nhặt vào đúng Slot chỉ định.
///
/// Không sử dụng Tooltip khi rê chuột.
/// </summary>
[DisallowMultipleComponent]
public sealed class ZimboNearbySlotView :
    MonoBehaviour,
    IPointerDownHandler,
    IPointerClickHandler,
    IBeginDragHandler,
    IDragHandler,
    IEndDragHandler
{
    [Header("1. Hiển thị")]

    [Tooltip(
        "Image hiển thị Sprite của vật phẩm.\n" +
        "Nên bật Preserve Aspect để giữ đúng tỷ lệ Icon."
    )]
    [SerializeField]
    private Image itemIcon;

    [Tooltip(
        "TextMeshPro hiển thị tên vật phẩm.\n" +
        "Tên được lấy từ Display Name trong Item Definition."
    )]
    [SerializeField]
    private TMP_Text itemNameText;

    [Tooltip(
        "TextMeshPro hiển thị số lượng vật phẩm.\n" +
        "Chỉ hiển thị khi số lượng lớn hơn 1."
    )]
    [SerializeField]
    private TMP_Text quantityText;

    private ZimboNearbyItemsUI owner;
    private ZimboWorldItem worldItem;

    // Ghi nhớ World Item tại thời điểm nhấn chuột.
    // Nearby Slot được tái sử dụng bằng Pool nên
    // World Item hiện tại có thể đã thay đổi khi
    // người chơi thả chuột.
    private ZimboWorldItem pressedItem;

    private ZimboOnlineInventoryUI dragUI;
    private ZimboWorldItem dragItem;

    // Phân biệt click thông thường và kéo thả.
    // Không để kết thúc kéo đồng thời kích hoạt
    // chức năng click nhặt vật phẩm lần thứ hai.
    private bool dragStarted;

    public ZimboWorldItem WorldItem => worldItem;

    public void Initialize(
        ZimboNearbyItemsUI ui,
        ZimboWorldItem item)
    {
        // Nếu Slot được Pool tái sử dụng,
        // hủy liên kết với thao tác kéo cũ.
        CancelOwnedDrag();

        owner = ui;
        worldItem = item;

        pressedItem = null;
        dragStarted = false;

        Refresh();
    }

    /// <summary>
    /// Cập nhật nội dung theo trạng thái World Item.
    /// Không thay đổi thiết kế RectTransform của Slot.
    /// </summary>
    public void Refresh()
    {
        bool available =
            worldItem &&
            worldItem.IsAvailable;

        ZimboItemDefinition definition = null;

        if (available)
        {
            worldItem.TryGetDefinition(
                out definition
            );
        }

        ZimboOnlineInventoryUI inventoryUI =
            ZimboOnlineInventoryUI.LocalInstance;

        // Chỉ tạm ẩn nội dung Slot trên Client
        // đang kéo vật phẩm đó. Không xóa Sprite
        // hoặc dữ liệu của World Item thật.
        bool hiddenByDrag =
            available &&
            inventoryUI &&
            inventoryUI.IsDraggingNearbyItem(
                worldItem
            );

        bool showContent =
            available && !hiddenByDrag;

        // Hiển thị Icon đúng với Item Definition.
        if (itemIcon)
        {
            itemIcon.sprite =
                available && definition
                    ? definition.Icon
                    : null;

            itemIcon.enabled =
                showContent &&
                itemIcon.sprite != null;

            itemIcon.preserveAspect = true;
            itemIcon.raycastTarget = false;
        }

        // Hiển thị tên thay cho Tooltip.
        if (itemNameText)
        {
            itemNameText.text =
                showContent
                    ? definition
                        ? definition.DisplayName
                        : worldItem.ItemId
                    : "";

            itemNameText.raycastTarget = false;
        }

        // Cập nhật số lượng khi Server thay đổi Stack.
        if (quantityText)
        {
            quantityText.text =
                showContent && worldItem.Amount > 1
                    ? "x" + worldItem.Amount
                    : "";

            quantityText.raycastTarget = false;
        }
    }

    public void OnPointerDown(
        PointerEventData eventData)
    {
        if (eventData.button !=
            PointerEventData.InputButton.Left)
        {
            return;
        }

        // Bắt đầu một thao tác chuột mới.
        // Ghi lại Item thật tại thời điểm nhấn,
        // không dựa trên vị trí trong danh sách.
        pressedItem = worldItem;
        dragStarted = false;
    }

    /// <summary>
    /// Click trái một lần để nhặt đúng World Item.
    /// Server chịu trách nhiệm xác thực yêu cầu.
    /// </summary>
    public void OnPointerClick(
        PointerEventData eventData)
    {
        if (eventData.button !=
            PointerEventData.InputButton.Left)
        {
            return;
        }

        if (dragStarted ||
            !owner ||
            !worldItem ||
            !worldItem.IsAvailable ||
            !ReferenceEquals(pressedItem, worldItem))
        {
            return;
        }

        owner.RequestPickup(worldItem);
    }

    // ==================================================
    // KÉO VẬT PHẨM NEARBY
    // ==================================================

    public void OnBeginDrag(
        PointerEventData eventData)
    {
        if (eventData.button !=
            PointerEventData.InputButton.Left)
        {
            return;
        }

        // Đã vượt ngưỡng kéo của EventSystem.
        // Dù yêu cầu kéo bị từ chối, cũng không
        // được biến lần kéo này thành click nhặt.
        dragStarted = true;

        if (!worldItem ||
            !worldItem.IsAvailable ||
            !ReferenceEquals(pressedItem, worldItem))
        {
            return;
        }

        ZimboOnlineInventoryUI inventoryUI =
            ZimboOnlineInventoryUI.LocalInstance;

        if (!inventoryUI ||
            !inventoryUI.BeginNearbyDrag(
                worldItem,
                eventData))
        {
            return;
        }

        // Ghi nhớ UI và vật phẩm của thao tác này.
        // Không dùng index vì Nearby thay đổi thứ tự
        // liên tục khi Player di chuyển.
        dragUI = inventoryUI;
        dragItem = worldItem;

        Refresh();
    }

    public void OnDrag(
        PointerEventData eventData)
    {
        if (!dragUI ||
            !dragUI.IsDraggingNearbyItem(dragItem))
        {
            return;
        }

        // Sử dụng DragGhost chung của Inventory.
        dragUI.MoveDrag(eventData);
    }

    public void OnEndDrag(
        PointerEventData eventData)
    {
        if (dragUI)
        {
            // Nếu Slot đích đã xử lý OnDrop,
            // Inventory UI sẽ không còn trạng thái
            // kéo Nearby và lời gọi này không làm gì.
            //
            // Nếu thả ngoài Slot, chỉ hủy kéo,
            // không tự nhặt vật phẩm vào túi.
            dragUI.EndNearbyDrag(dragItem);
        }

        dragUI = null;
        dragItem = null;
        pressedItem = null;

        Refresh();
    }

    /// <summary>
    /// Hủy thao tác kéo do Slot bị thu hồi,
    /// Player đi ra khỏi bán kính hoặc World Item
    /// đã được Player khác nhặt trước.
    /// </summary>
    private void CancelOwnedDrag()
    {
        ZimboOnlineInventoryUI previousUI =
            dragUI;

        ZimboWorldItem previousItem =
            dragItem;

        dragUI = null;
        dragItem = null;

        if (previousUI)
        {
            previousUI.CancelNearbyDrag(
                previousItem
            );
        }
    }

    /// <summary>
    /// Xóa nội dung trước khi đưa Slot về Pool.
    /// </summary>
    public void Clear()
    {
        CancelOwnedDrag();

        worldItem = null;
        pressedItem = null;

        dragStarted = false;

        Refresh();
    }

    private void OnDisable()
    {
        // OnEndDrag có thể không được gọi nếu Slot
        // đã bị tắt trong lúc kéo chuột.
        CancelOwnedDrag();

        pressedItem = null;
    }
}
