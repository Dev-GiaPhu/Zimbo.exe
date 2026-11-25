using UnityEngine;

/// <summary>
/// Nhóm phân loại vật phẩm của Zimbo.exe.
/// Giá trị enum được giữ ổn định để phục vụ serialization.
/// </summary>
public enum ZimboItemCategory
{
    Firearm = 0,
    MeleeWeapon = 1,
    Tool = 2,
    Consumable = 3,
    Material = 4
}

/// <summary>
/// Dữ liệu định nghĩa một loại vật phẩm.
/// Đây là dữ liệu dùng chung, không phải một vật phẩm
/// riêng lẻ đang nằm trong Inventory của Player.
/// </summary>
[CreateAssetMenu(
    fileName = "ITM_NewItem",
    menuName = "Zimbo/Inventory/Item Definition"
)]
public sealed class ZimboItemDefinition : ScriptableObject
{
    [Header("1. Định danh vật phẩm")]

    [Tooltip(
        "ID duy nhất và ổn định của vật phẩm.\\n" +
        "Ví dụ: weapon.ak, weapon.bat, consumable.bandage.\\n" +
        "Không đổi ID sau khi dữ liệu World đã được lưu."
    )]
    [SerializeField]
    private string itemId;

    [Tooltip(
        "Tên vật phẩm hiển thị trong Inventory và Hotbar.\\n" +
        "Không dùng ID kỹ thuật thay cho tên hiển thị."
    )]
    [SerializeField]
    private string displayName;

    [Tooltip(
        "Nhóm chức năng của vật phẩm.\\n" +
        "Firearm: súng; MeleeWeapon: vũ khí cận chiến;\\n" +
        "Tool: công cụ; Consumable: vật phẩm sử dụng;\\n" +
        "Material: nguyên liệu thông thường."
    )]
    [SerializeField]
    private ZimboItemCategory category;

    [Header("2. Hiển thị")]

    [Tooltip(
        "Sprite biểu tượng của vật phẩm trong Inventory và Hotbar.\\n" +
        "Dùng Sprite từ Asset Pack hiện có.\\n" +
        "Không dùng Texture hoặc tạo Sprite giả."
    )]
    [SerializeField]
    private Sprite icon;

    [Header("3. Dữ liệu vũ khí")]

    [Tooltip(
        "WeaponData hiện có của dự án.\\n" +
        "Bắt buộc đối với Firearm và MeleeWeapon.\\n" +
        "Giữ nguyên toàn bộ thông số bắn, sát thương, animation, " +
        "tốc độ di chuyển và recoil trong WeaponData."
    )]
    [SerializeField]
    private WeaponData weaponData;

    public string ItemId => itemId;
    public string DisplayName => displayName;
    public ZimboItemCategory Category => category;
    public Sprite Icon => icon;
    public WeaponData WeaponData => weaponData;

    /// <summary>
    /// Max Stack tuân thủ luật GDD:
    /// vũ khí/công cụ chỉ chứa một vật phẩm;
    /// vật phẩm thông thường chứa tối đa 25.
    /// </summary>
    public int MaxStack
    {
        get
        {
            switch (category)
            {
                case ZimboItemCategory.Firearm:
                case ZimboItemCategory.MeleeWeapon:
                case ZimboItemCategory.Tool:
                    return 1;

                default:
                    return 25;
            }
        }
    }

    public bool IsStackable => MaxStack > 1;

    public bool IsWeapon =>
        category == ZimboItemCategory.Firearm ||
        category == ZimboItemCategory.MeleeWeapon;

    /// <summary>
    /// Kiểm tra loại vật phẩm có được đặt vào Hotbar
    /// theo đúng vị trí ô đã được GDD xác nhận hay không.
    /// </summary>
    public bool CanPlaceInHotbarSlot(int slot)
    {
        switch (slot)
        {
            case 1:
            case 2:
                return category == ZimboItemCategory.Firearm;

            case 3:
                return category == ZimboItemCategory.MeleeWeapon ||
                       category == ZimboItemCategory.Tool;

            case 4:
                return category == ZimboItemCategory.Consumable;

            default:
                return false;
        }
    }

    /// <summary>
    /// Kiểm tra cấu hình dữ liệu trước khi đưa vào Database.
    /// Không tự sửa ID hoặc ghi đè WeaponData của người dùng.
    /// </summary>
    public bool ValidateDefinition(out string error)
    {
        error = null;

        if (string.IsNullOrWhiteSpace(itemId))
        {
            error = "Item ID đang trống.";
            return false;
        }

        if (itemId != itemId.Trim())
        {
            error = "Item ID có khoảng trắng ở đầu hoặc cuối.";
            return false;
        }

        if (string.IsNullOrWhiteSpace(displayName))
        {
            error = "Tên hiển thị đang trống.";
            return false;
        }

        if (category == ZimboItemCategory.Firearm)
        {
            if (!weaponData || weaponData.IsMelee)
            {
                error = "Firearm phải có WeaponData hợp lệ.";
                return false;
            }
        }

        if (category == ZimboItemCategory.MeleeWeapon)
        {
            if (!weaponData || !weaponData.IsMelee)
            {
                error = "MeleeWeapon phải có WeaponData loại Melee.";
                return false;
            }
        }

        return true;
    }
}