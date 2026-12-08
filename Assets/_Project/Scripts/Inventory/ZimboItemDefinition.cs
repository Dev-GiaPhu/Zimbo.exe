
using UnityEngine;

/// <summary>
/// Phân loại vật phẩm.
/// Giữ nguyên giá trị enum để bảo toàn dữ liệu cũ.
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
/// Nhóm đạn tương thích với từng loại súng.
/// Box và Crate cùng nhóm sử dụng cùng loại đạn.
/// </summary>
public enum ZimboAmmoType
{
    None = 0,
    Rifle = 1,
    Pistol = 2,
    Shotgun = 3
}

[CreateAssetMenu(
    fileName = "ITM_NewItem",
    menuName = "Zimbo/Inventory/Item Definition"
)]
public sealed class ZimboItemDefinition : ScriptableObject
{
    public const int DefaultMaxStack = 25;

    [Header("1. Item Identity")]

    [Tooltip(
        "ID duy nhất và ổn định của vật phẩm.\n" +
        "Không đổi ID sau khi dữ liệu World đã được lưu."
    )]
    [SerializeField]
    private string itemId;

    [Tooltip("Tên vật phẩm hiển thị trong UI.")]
    [SerializeField]
    private string displayName;

    [Tooltip(
        "Firearm: súng.\n" +
        "MeleeWeapon: vũ khí cận chiến.\n" +
        "Tool: công cụ.\n" +
        "Consumable: vật phẩm sử dụng.\n" +
        "Material: nguyên liệu và vật phẩm thông thường."
    )]
    [SerializeField]
    private ZimboItemCategory category;

    [Header("2. Display")]

    [Tooltip(
        "Sprite hiển thị trong Inventory, " +
        "Hotbar, Tooltip và World."
    )]
    [SerializeField]
    private Sprite icon;

    [Tooltip(
        "Mô tả dành cho vật phẩm thông thường.\n" +
        "Vũ khí và đạn sử dụng mô tả tự động."
    )]
    [TextArea(3, 8)]
    [SerializeField]
    private string description;

    [Header("3. Weapon Data")]

    [Tooltip(
        "Dữ liệu vũ khí hiện có của dự án.\n" +
        "Bắt buộc đối với Firearm và MeleeWeapon."
    )]
    [SerializeField]
    private WeaponData weaponData;

    [Header("4. Ammunition")]

    [Tooltip(
        "Nhóm đạn của Item.\n" +
        "None: không phải Item đạn.\n" +
        "Rifle: đạn súng trường.\n" +
        "Pistol: đạn súng lục.\n" +
        "Shotgun: đạn Shotgun."
    )]
    [SerializeField]
    private ZimboAmmoType ammoType =
        ZimboAmmoType.None;

    [Tooltip(
        "Số VIÊN ĐẠN tối đa trong một Stack.\n" +
        "Box có sức chứa nhỏ hơn Crate.\n" +
        "Giá trị tối đa là 25 viên.\n" +
        "Amount là số viên đạn thực tế, " +
        "không phải số lượng hộp đạn.\n" +
        "Không áp dụng nếu Ammo Type là None."
    )]
    [Range(1, DefaultMaxStack)]
    [SerializeField]
    private int ammoStackLimit = DefaultMaxStack;

    [Header("5. Sử dụng (Consumable, ô Hotbar 4)")]

    [Tooltip(
        "Lượng HP hồi NGAY khi dùng (băng gạc, bộ sơ cứu).\n" +
        "Item có Heal Amount > 0 và không hồi đói/khát được coi " +
        "là đồ hồi máu: dùng tức thì, chỉ dùng được khi HP chưa đầy."
    )]
    [Min(0f)]
    [SerializeField]
    private float healAmount;

    [Tooltip("Điểm no (thanh đói) hồi lại khi ăn xong.")]
    [Min(0f)]
    [SerializeField]
    private float hungerRestore;

    [Tooltip("Điểm nước (thanh khát) hồi lại khi uống xong.")]
    [Min(0f)]
    [SerializeField]
    private float thirstRestore;

    [Tooltip(
        "HP hồi thêm khi ăn/uống xong. Bị giới hạn bởi trần hồi " +
        "máu do ăn uống của Player (khoảng 50% MaxHP)."
    )]
    [Min(0f)]
    [SerializeField]
    private float foodHealAmount;

    [Tooltip(
        "Thời gian ăn/uống (giây). Chỉ khi hoàn tất mới hồi chỉ số " +
        "và trừ 1 vật phẩm. Đồ hồi máu luôn dùng tức thì."
    )]
    [Min(0f)]
    [SerializeField]
    private float useTime = 1.5f;

    [Header("6. Tiền")]

    [Tooltip(
        "Item là tiền rơi trên đất: khi nhặt, số lượng được cộng " +
        "vào ví của Player thay vì vào túi đồ."
    )]
    [SerializeField]
    private bool isCurrency;

    [Tooltip(
        "Item là thẻ nâng cấp hiếm: khi nhặt, Player nhận thêm " +
        "một lượt chọn thẻ (theo số lượng) thay vì vào túi đồ."
    )]
    [SerializeField]
    private bool isUpgradeCard;

    [Header("6b. Hiệu ứng đặc biệt")]

    [Tooltip("Tăng tốc chạy sau khi dùng (0.2 = +20%). 0: không có.")]
    [Range(0f, 1f)]
    [SerializeField]
    private float speedBoost;

    [Tooltip("Thời gian tăng tốc (giây).")]
    [Min(0f)]
    [SerializeField]
    private float boostSeconds;

    public float SpeedBoost => speedBoost;
    public float BoostSeconds => boostSeconds;
    public bool HasBoost => speedBoost > 0f && boostSeconds > 0f;

    [Header("7. Trọng lượng")]

    [Tooltip(
        "Khối lượng một đơn vị (kg). Balo càng nặng thì đói và khát " +
        "càng nhanh. -1: tự tính theo loại vật phẩm.")]
    [SerializeField]
    private float weight = -1f;

    /// <summary>Khối lượng một đơn vị (kg), tự suy ra theo loại nếu chưa đặt.</summary>
    public float UnitWeight
    {
        get
        {
            if (weight >= 0f)
                return weight;

            if (isCurrency || isUpgradeCard)
                return 0f;

            if (IsAmmo)
                return 0.03f;

            string id = itemId ?? string.Empty;

            if (id.StartsWith("building"))
                return 4f;

            switch (category)
            {
                case ZimboItemCategory.Firearm:
                    return 3f;
                case ZimboItemCategory.MeleeWeapon:
                    return 1.5f;
                case ZimboItemCategory.Tool:
                    return 1f;
                case ZimboItemCategory.Consumable:
                    return healAmount > 0f && !IsFoodOrDrink ? 0.2f : 0.45f;
                default:
                    if (id.Contains("rock")) return 1f;
                    if (id.Contains("wood")) return 0.8f;
                    if (id.Contains("scrap")) return 0.6f;
                    if (id.Contains("cloth")) return 0.15f;
                    return 0.5f;
            }
        }
    }

    public float HealAmount => healAmount;
    public float HungerRestore => hungerRestore;
    public float ThirstRestore => thirstRestore;
    public float FoodHealAmount => foodHealAmount;
    public float UseTime => useTime;
    public bool IsCurrency => isCurrency;
    public bool IsUpgradeCard => isUpgradeCard;

    /// <summary>Đồ ăn/uống: có hồi đói hoặc khát, dùng có thời gian.</summary>
    public bool IsFoodOrDrink => hungerRestore > 0f || thirstRestore > 0f;

    /// <summary>Đồ hồi máu tức thì (băng gạc...).</summary>
    public bool IsHealing => !IsFoodOrDrink && healAmount > 0f;

    public string ItemId => itemId;

    public string DisplayName => displayName;

    public ZimboItemCategory Category => category;

    public Sprite Icon => icon;

    public WeaponData WeaponData => weaponData;

    public ZimboAmmoType AmmoType => ammoType;

    public bool IsAmmo =>
        ammoType != ZimboAmmoType.None &&
        category == ZimboItemCategory.Material;

    public bool IsWeapon =>
        category == ZimboItemCategory.Firearm ||
        category == ZimboItemCategory.MeleeWeapon;

    /// <summary>
    /// Tạo mô tả đạn trực tiếp từ giới hạn Stack.
    /// Không nhập lại sức chứa trong Description.
    /// </summary>
    public string Description
    {
        get
        {
            if (IsAmmo)
            {
                return
                    "Capacity: <b>" +
                    MaxStack +
                    "</b> rounds.";
            }

            return description;
        }
    }

    /// <summary>
    /// Giới hạn số lượng trong một ô Inventory.
    ///
    /// Vũ khí và công cụ: tối đa 1.
    /// Vật phẩm thông thường: tối đa 25.
    /// Đạn: giới hạn riêng trong Inspector, tối đa 25.
    ///
    /// Đối với Ammo, Amount luôn là số viên đạn.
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
            }

            // Tiền: một cục tiền chứa cả số tiền rơi ra.
            if (isCurrency || isUpgradeCard)
                return 9999;

            if (IsAmmo)
            {
                return Mathf.Clamp(
                    ammoStackLimit,
                    1,
                    DefaultMaxStack
                );
            }

            return DefaultMaxStack;
        }
    }

    public bool IsStackable => MaxStack > 1;

    /// <summary>
    /// Kiểm tra Item đạn có cùng nhóm đạn hay không.
    /// Không đồng nghĩa hai Item có thể gộp Stack.
    ///
    /// Box và Crate vẫn có Item ID riêng.
    /// </summary>
    public bool IsSameAmmoType(
        ZimboItemDefinition other)
    {
        return other &&
               IsAmmo &&
               other.IsAmmo &&
               AmmoType == other.AmmoType;
    }

    /// <summary>
    /// Giữ nguyên quy tắc Hotbar hiện tại.
    /// </summary>
    public bool CanPlaceInHotbarSlot(int slot)
    {
        switch (slot)
        {
            case 1:
            case 2:
                return category ==
                    ZimboItemCategory.Firearm;

            case 3:
                return category ==
                    ZimboItemCategory.MeleeWeapon ||
                    category == ZimboItemCategory.Tool;

            case 4:
                return category ==
                    ZimboItemCategory.Consumable;

            default:
                return false;
        }
    }

    /// <summary>
    /// Kiểm tra dữ liệu mà không tự sửa Item.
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
            error =
                "Item ID có khoảng trắng ở đầu hoặc cuối.";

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
                error =
                    "Firearm phải có WeaponData hợp lệ.";

                return false;
            }
        }

        if (category == ZimboItemCategory.MeleeWeapon)
        {
            if (!weaponData || !weaponData.IsMelee)
            {
                error =
                    "MeleeWeapon phải có WeaponData Melee.";

                return false;
            }
        }

        // Kiểm tra dữ liệu của Item đạn.
        if (ammoType != ZimboAmmoType.None)
        {
            if (category != ZimboItemCategory.Material)
            {
                error =
                    "Item đạn phải thuộc Category Material.";

                return false;
            }

            if (weaponData)
            {
                error =
                    "Item đạn không được chứa WeaponData.";

                return false;
            }

            if (ammoStackLimit < 1 ||
                ammoStackLimit > DefaultMaxStack)
            {
                error =
                    "Ammo Stack Limit phải nằm trong 1–25.";

                return false;
            }
        }

        return true;
    }

    private void OnValidate()
    {
        ammoStackLimit = Mathf.Clamp(
            ammoStackLimit,
            1,
            DefaultMaxStack
        );
    }
}
