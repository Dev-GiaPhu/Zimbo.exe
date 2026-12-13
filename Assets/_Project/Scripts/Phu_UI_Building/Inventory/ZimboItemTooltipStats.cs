
using System.Globalization;
using TMPro;
using UnityEngine;

/// <summary>
/// Quản lý hai chế độ mô tả trong Item Tooltip:
/// - Item thường: một Text mô tả riêng.
/// - Vũ khí: bốn Text thông số độc lập.
/// </summary>
[DisallowMultipleComponent]
public sealed class ZimboItemTooltipStats : MonoBehaviour
{
    [Header("1. Normal Item Description")]

    [Tooltip(
        "Text mô tả riêng của Item thông thường.\n" +
        "Lấy nội dung Description từ ZimboItemDefinition.\n" +
        "Tự động ẩn khi hiển thị vũ khí."
    )]
    [SerializeField]
    private TMP_Text descriptionText;

    [Header("2. Weapon Stats")]

    [Tooltip(
        "Container chứa bốn Text thông số vũ khí.\n" +
        "Tự động ẩn khi hiển thị Item thông thường."
    )]
    [SerializeField]
    private RectTransform descriptionRow;

    [Tooltip("Text hiển thị loại đạn hoặc nhóm vũ khí.")]
    [SerializeField]
    private TMP_Text ammoTypeText;

    [Tooltip(
        "Text sát thương lấy trực tiếp từ WeaponData.\n" +
        "Shotgun hiển thị Damage × số Projectile."
    )]
    [SerializeField]
    private TMP_Text damageText;

    [Tooltip(
        "Text sức chứa tối đa của băng đạn.\n" +
        "Vũ khí cận chiến hiển thị tầm đánh."
    )]
    [SerializeField]
    private TMP_Text magazineText;

    [Tooltip(
        "Text tốc độ bắn hoặc tốc độ tấn công.\n" +
        "Súng: Fire Rate × 60, đơn vị RPM.\n" +
        "Cận chiến: số lần tấn công mỗi giây."
    )]
    [SerializeField]
    private TMP_Text fireRateText;

    [Header("3. Display Format")]

    [Tooltip("In đậm các giá trị thông số vũ khí.")]
    [SerializeField]
    private bool boldValues = true;

    [Tooltip("Tên nhóm đạn súng trường.")]
    [SerializeField]
    private string rifleAmmoLabel = "Rifle Ammo";

    [Tooltip("Tên nhóm đạn súng ngắn.")]
    [SerializeField]
    private string pistolAmmoLabel = "Pistol Ammo";

    [Tooltip("Tên nhóm đạn Shotgun.")]
    [SerializeField]
    private string shotgunAmmoLabel = "Shotgun Shell";

    [Tooltip("Tên nhóm vũ khí cận chiến.")]
    [SerializeField]
    private string meleeLabel = "Melee";

    /// <summary>
    /// Chọn chế độ hiển thị dựa trên Item Definition.
    /// </summary>
    public void Render(ZimboItemDefinition definition)
    {
        if (!definition)
        {
            Clear();
            return;
        }

        WeaponData weapon = definition.WeaponData;

        bool isWeapon =
            definition.IsWeapon && weapon != null;

        // Hai vùng mô tả không xuất hiện đồng thời.
        SetVisible(
            descriptionText,
            !isWeapon &&
            !string.IsNullOrWhiteSpace(
                definition.Description
            )
        );

        if (descriptionRow)
        {
            descriptionRow.gameObject.SetActive(
                isWeapon
            );
        }

        if (!isWeapon)
        {
            RenderNormalItem(definition);
            return;
        }

        SetText(descriptionText, "");

        if (weapon.IsMelee)
        {
            RenderMeleeWeapon(weapon);
        }
        else
        {
            RenderFirearm(weapon);
        }
    }

    /// <summary>
    /// Item thường chỉ sử dụng Description riêng.
    /// Không sử dụng bất kỳ Text thông số vũ khí nào.
    /// </summary>
    private void RenderNormalItem(
        ZimboItemDefinition definition)
    {
        SetText(
            descriptionText,
            definition.Description
        );

        ClearWeaponStats();
    }

    /// <summary>
    /// Đọc trực tiếp thông số súng từ WeaponData.
    /// </summary>
    private void RenderFirearm(WeaponData weapon)
    {
        SetText(
            ammoTypeText,
            GetAmmoLabel(weapon.weaponType)
        );

        string damage =
            FormatNumber(weapon.projectileDamage);

        // Sát thương mỗi Projectile nhân số Projectile.
        if (weapon.projectilesPerShot > 1)
        {
            damage +=
                "×" + weapon.projectilesPerShot;
        }

        SetText(
            damageText,
            "DMG " + FormatValue(damage)
        );

        SetText(
            magazineText,
            "MAG " + FormatValue(
                weapon.magazineSize.ToString(
                    CultureInfo.InvariantCulture
                )
            )
        );

        // Fire Rate là số phát mỗi giây.
        float rpm = weapon.fireRate * 60f;

        SetText(
            fireRateText,
            FormatValue(FormatNumber(rpm)) +
            " RPM"
        );
    }

    /// <summary>
    /// Vũ khí cận chiến không có đạn và băng đạn.
    /// Thay bằng nhóm vũ khí, sát thương, tầm đánh
    /// và tốc độ tấn công.
    /// </summary>
    private void RenderMeleeWeapon(WeaponData weapon)
    {
        SetText(
            ammoTypeText,
            meleeLabel
        );

        SetText(
            damageText,
            "DMG " + FormatValue(
                FormatNumber(weapon.meleeDamage)
            )
        );

        SetText(
            magazineText,
            "RNG " + FormatValue(
                FormatNumber(weapon.meleeRange)
            )
        );

        SetText(
            fireRateText,
            FormatValue(
                FormatNumber(weapon.fireRate)
            ) + " ATK/s"
        );
    }

    private string GetAmmoLabel(WeaponType type)
    {
        switch (type)
        {
            case WeaponType.Rifle:
                return rifleAmmoLabel;

            case WeaponType.Pistol:
                return pistolAmmoLabel;

            case WeaponType.Shotgun:
                return shotgunAmmoLabel;

            default:
                return "";
        }
    }

    /// <summary>
    /// Loại bỏ các số 0 thập phân không cần thiết.
    /// </summary>
    private static string FormatNumber(float value)
    {
        return value.ToString(
            "0.##",
            CultureInfo.InvariantCulture
        );
    }

    /// <summary>
    /// In đậm giá trị bằng Rich Text.
    /// </summary>
    private string FormatValue(string value)
    {
        return boldValues
            ? "<b>" + value + "</b>"
            : value;
    }

    private static void SetText(
        TMP_Text target,
        string value)
    {
        if (!target)
            return;

        target.text = value ?? "";
    }

    private static void SetVisible(
        TMP_Text target,
        bool visible)
    {
        if (!target)
            return;

        target.gameObject.SetActive(visible);
    }

    /// <summary>
    /// Xóa thông số của vũ khí trước đó.
    /// </summary>
    private void ClearWeaponStats()
    {
        SetText(ammoTypeText, "");
        SetText(damageText, "");
        SetText(magazineText, "");
        SetText(fireRateText, "");
    }

    public void Clear()
    {
        SetText(descriptionText, "");
        SetVisible(descriptionText, false);

        ClearWeaponStats();

        if (descriptionRow)
        {
            descriptionRow.gameObject.SetActive(
                false
            );
        }
    }
}
