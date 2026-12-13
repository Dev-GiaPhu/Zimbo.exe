
using TMPro;
using UnityEngine;

/// <summary>
/// Hiển thị số lượng ở góc dưới bên phải Icon
/// của vật phẩm trên mặt đất.
///
/// Đọc trực tiếp Amount đã được đồng bộ từ Server.
/// Không tạo NetworkVariable hoặc dữ liệu Save riêng.
///
/// Tự cập nhật khi nhặt một phần, thả đồ,
/// gộp Stack hoặc khôi phục World.
/// </summary>
[DisallowMultipleComponent]
[RequireComponent(typeof(ZimboWorldItem))]
[DefaultExecutionOrder(100)]
public sealed class ZimboWorldItemQuantityView : MonoBehaviour
{
    [Header("1. Hiển thị số lượng")]

    [Tooltip(
        "Bật hiển thị số lượng bên cạnh Icon World Item.\n" +
        "Chỉ hiển thị khi Amount lớn hơn 1.\n" +
        "Ví dụ: x2, x10, x25.\n" +
        "Vật phẩm có số lượng bằng 1 hoặc đã được " +
        "nhặt hết sẽ không hiển thị số lượng."
    )]
    [SerializeField]
    private bool showQuantity = true;

    [Tooltip(
        "SpriteRenderer đang hiển thị Icon của World Item.\n" +
        "Dùng để xác định kích thước, vị trí và hướng " +
        "hiển thị thực tế của Icon.\n" +
        "Không thay đổi SpriteRenderer này."
    )]
    [SerializeField]
    private SpriteRenderer itemRenderer;

    [Tooltip(
        "TextMeshPro hiển thị số lượng trong không gian 3D.\n" +
        "Có thể chỉnh Font, Font Size, Color và Material " +
        "trực tiếp trên component TextMeshPro.\n" +
        "Không sử dụng TextMeshProUGUI hoặc Canvas " +
        "để tránh tạo Canvas riêng cho mỗi World Item."
    )]
    [SerializeField]
    private TextMeshPro quantityText;

    [Header("2. Vị trí")]

    [Tooltip(
        "Khoảng cách bổ sung tính từ góc dưới bên phải Icon.\n" +
        "Đơn vị: mét Unity, theo hướng hiển thị của Icon.\n" +
        "X dương: dịch sang phải.\n" +
        "Y dương: dịch lên trên.\n" +
        "Z âm: dịch về phía trước mặt Icon để tránh " +
        "chữ bị che bởi Sprite.\n" +
        "Ví dụ (0.06, -0.06, -0.02) giúp số lượng " +
        "nằm lệch nhẹ xuống góc dưới bên phải.\n" +
        "Khoảng cách không phụ thuộc kích thước Sprite."
    )]
    [SerializeField]
    private Vector3 quantityOffset =
        new Vector3(0.06f, -0.06f, -0.02f);

    private ZimboWorldItem worldItem;

    private int displayedAmount = -1;

    private void Awake()
    {
        worldItem =
            GetComponent<ZimboWorldItem>();

        if (!itemRenderer)
        {
            itemRenderer =
                GetComponentInChildren<SpriteRenderer>(
                    true
                );
        }

        HideQuantity();
    }

    private void LateUpdate()
    {
        // Chạy sau LateUpdate của ZimboWorldItem
        // để lấy đúng vị trí nhấp nhô và hướng Icon
        // trong frame hiện tại.
        //
        // Không dùng IsAvailable vì số lượng vẫn cần
        // hiển thị trong lúc vật phẩm đang văng.
        if (!showQuantity ||
            !worldItem ||
            !worldItem.IsSpawned ||
            !itemRenderer ||
            !itemRenderer.enabled ||
            !itemRenderer.sprite ||
            !itemRenderer.gameObject.activeInHierarchy ||
            !quantityText ||
            worldItem.Amount <= 1)
        {
            HideQuantity();
            return;
        }

        // Client và NGO Host hiển thị bình thường.
        // Dedicated Server chỉ hiển thị trong Editor
        // nếu SpriteRenderer hiện tại đang được bật.
        if (!ShouldShowQuantity(
            worldItem.IsClient,
            worldItem.IsServer,
            Application.isEditor))
        {
            HideQuantity();
            return;
        }

        int amount = worldItem.Amount;

        // Chỉ thay đổi nội dung Text khi số lượng đổi.
        // Không tạo chuỗi mới mỗi frame.
        if (displayedAmount != amount)
        {
            displayedAmount = amount;

            quantityText.SetText(
                "x{0}",
                amount
            );
        }

        UpdateQuantityPosition();

        if (!quantityText.enabled)
            quantityText.enabled = true;
    }

    private static bool ShouldShowQuantity(
        bool isClient,
        bool isServer,
        bool isEditor)
    {
        return isClient || (isEditor && isServer);
    }

    /// <summary>
    /// Xác định góc dưới bên phải dựa trên Bounds
    /// của Sprite hiện tại.
    ///
    /// TransformPoint xử lý đúng scale và rotation
    /// của Icon, kể cả khi Sprite có kích thước khác.
    ///
    /// Text là con của root World Item, không phải
    /// con của Visual đang được ResizeVisual thay đổi
    /// scale. Vì vậy font không bị phóng to hoặc
    /// thu nhỏ theo từng loại Sprite.
    /// </summary>
    private void UpdateQuantityPosition()
    {
        Transform visual =
            itemRenderer.transform;

        Bounds spriteBounds =
            itemRenderer.sprite.bounds;

        Vector3 corner =
            new Vector3(
                spriteBounds.max.x,
                spriteBounds.min.y,
                spriteBounds.center.z
            );

        Vector3 worldCorner =
            visual.TransformPoint(corner);

        // Offset được tính theo mét Unity thay vì
        // nhân tiếp với scale của SpriteRenderer.
        Vector3 worldOffset =
            visual.rotation * quantityOffset;

        Transform quantityTransform =
            quantityText.transform;

        quantityTransform.SetPositionAndRotation(
            worldCorner + worldOffset,
            visual.rotation
        );
    }

    private void HideQuantity()
    {
        displayedAmount = -1;

        if (quantityText &&
            quantityText.enabled)
        {
            quantityText.enabled = false;
        }
    }

    private void OnDisable()
    {
        HideQuantity();
    }
}
