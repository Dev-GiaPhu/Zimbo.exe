using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// Hiển thị một vật phẩm trong Nearby Panel.
///
/// Hiển thị Icon, tên và số lượng.
/// Click trái một lần để nhặt.
/// Không sử dụng Tooltip khi rê chuột.
/// </summary>
[DisallowMultipleComponent]
public sealed class ZimboNearbySlotView :
    MonoBehaviour,
    IPointerClickHandler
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

    public ZimboWorldItem WorldItem => worldItem;

    public void Initialize(
        ZimboNearbyItemsUI ui,
        ZimboWorldItem item)
    {
        owner = ui;
        worldItem = item;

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

        // Hiển thị Icon đúng với Item Definition.
        if (itemIcon)
        {
            itemIcon.sprite =
                available && definition
                    ? definition.Icon
                    : null;

            itemIcon.enabled =
                itemIcon.sprite != null;

            itemIcon.preserveAspect = true;
            itemIcon.raycastTarget = false;
        }

        // Hiển thị tên thay cho Tooltip.
        if (itemNameText)
        {
            itemNameText.text =
                available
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
                available && worldItem.Amount > 1
                    ? "x" + worldItem.Amount
                    : "";

            quantityText.raycastTarget = false;
        }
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

        if (!owner ||
            !worldItem ||
            !worldItem.IsAvailable)
        {
            return;
        }

        owner.RequestPickup(worldItem);
    }

    /// <summary>
    /// Xóa nội dung trước khi đưa Slot về Pool.
    /// </summary>
    public void Clear()
    {
        worldItem = null;

        Refresh();
    }
}