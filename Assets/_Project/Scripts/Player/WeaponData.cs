
using UnityEngine;
using UnityEngine.Serialization;

public enum WeaponType
{
    Pistol,
    Rifle,
    Shotgun,
    Melee
}

public enum ZimboDeathVariant
{
    Auto,
    First,
    Second
}

[CreateAssetMenu(
    fileName = "WD_NewWeapon",
    menuName = "Zimbo/Weapon Data"
)]
public class WeaponData : ScriptableObject
{
    [Header("1. Weapon")]
    public string weaponName = "New Weapon";
    public WeaponType weaponType;

    [Header("2. Visual")]
    public WeaponVisualData visualData;

    [Header("3. Custom Weapon Positions")]
    public bool useCustomWeaponPositions = false;

    public Vector3 downPosition =
        new Vector3(0f, 0.4f, -0.7f);

    public Vector3 upPosition =
        new Vector3(0f, 0.4f, 0.7f);

    public Vector3 leftPosition =
        new Vector3(-0.3f, 0.4f, -0.3f);

    public Vector3 rightPosition =
        new Vector3(0.3f, 0.4f, -0.3f);

    [Header("4. Custom Weapon Rotation X")]
    public bool useCustomWeaponRotationX = false;

    public float downRotationX = 75f;
    public float upRotationX = -75f;
    public float leftRotationX = 75f;
    public float rightRotationX = 75f;

    [Header("5. Fire & Magazine")]

    [Tooltip("Số lần tấn công tối đa mỗi giây.")]
    [Min(0.1f)]
    public float fireRate = 4f;

    [Tooltip("Sức chứa băng đạn. 0 = không dùng băng.")]
    [Min(0)]
    public int magazineSize = 12;

    [Tooltip("Thời gian nạp đạn khi nhấn R.")]
    [Min(0f)]
    public float reloadTime = 1.5f;

    [Tooltip(
        "Loại đạn súng dùng khi nạp đạn.\n" +
        "Nạp đạn sẽ trừ Item đạn cùng loại trong túi đồ " +
        "(hộp và thùng đạn đều được).\n" +
        "None: không cần đạn trong túi (nạp vô hạn)."
    )]
    public ZimboAmmoType ammoType = ZimboAmmoType.None;

    [Tooltip("Số Projectile tạo ra mỗi phát.")]
    [Min(1)]
    public int projectilesPerShot = 1;

    [Tooltip("Tổng góc tỏa ngẫu nhiên.")]
    [Range(0f, 90f)]
    public float spreadAngle = 0f;

    [Tooltip("Tầm bay Projectile.")]
    [Min(0f)]
    public float projectileRange = 15f;

    [Header("6. Projectile Hit")]

    [Tooltip(
        "Sát thương MỖI Projectile.\n" +
        "Shotgun: mỗi pellet có damage riêng."
    )]
    [Min(0f)]
    public float projectileDamage = 20f;

    [Tooltip(
        "Lực bật lùi Zimbo khi bị trúng.\n" +
        "Được áp dụng từ WeaponData thay vì Prefab đạn."
    )]
    [Min(0f)]
    public float knockbackForce = 4f;

    [Header("7. Zimbo Death Animation")]

    [Tooltip(
        "Auto: Rifle/Pistol = First; " +
        "Shotgun/Melee = Second.\n" +
        "First: luôn chọn First Death.\n" +
        "Second: luôn chọn Second Death."
    )]
    public ZimboDeathVariant deathVariant =
        ZimboDeathVariant.Auto;

    [Header("8. Tốc độ khi đang cầm súng")]

    [Tooltip(
        "Nhân vào tốc độ di chuyển CẢ KHI KHÔNG BẮN, " +
        "miễn là Player đang trang bị súng này.\n" +
        "1 = tốc độ gốc, 0.85 = còn 85%, 0.5 = còn 50%.\n" +
        "Bắn KHÔNG tạo thêm hiệu ứng giảm tốc.\n" +
        "Cất súng trở về tốc độ gốc. Bat không sử dụng hệ số này."
    )]
    [FormerlySerializedAs("shootingSpeedMultiplier")]
    [Range(0.1f, 1f)]
    public float equippedMoveSpeedMultiplier = 0.85f;

    [Header("9. Bật lùi Player khi bắn")]

    [Tooltip(
        "Khoảng cách Player bị đẩy NGƯỢC HƯỚNG BẮN sau một phát " +
        "bằng súng này, tính theo đơn vị World/Unity.\n" +
        "0 = không bật lùi. VD: 0.08 nhẹ, 0.25 rõ hơn.\n" +
        "Khác với Knockback Force phía trên (đẩy Zimbo)."
    )]
    [Min(0f)]
    public float playerRecoilDistance = 0.12f;

    [Tooltip(
        "Thời gian hoàn thành một lần bật lùi Player, đơn vị giây.\n" +
        "Càng ngắn càng giật nhanh. 0 = tắt bật lùi.\n" +
        "Đây KHÔNG phải thời gian giảm tốc di chuyển."
    )]
    [Min(0f)]
    public float playerRecoilDuration = 0.14f;

    [Tooltip(
        "Giới hạn cộng dồn nhiều phát bắn liên tiếp, " +
        "theo bội số Player Recoil Distance.\n" +
        "2 = có thể còn tối đa 2 lần khoảng cách bật lùi " +
        "đang chờ thực hiện. Ngăn bật lùi cộng vô hạn."
    )]
    [Range(1f, 5f)]
    public float playerRecoilStackLimit = 2f;

    [Header("10. Melee")]

    [Min(0f)]
    public float meleeDamage = 15f;

    [Min(0f)]
    public float meleeRange = 1.2f;

    public bool IsMelee =>
        weaponType == WeaponType.Melee;

    public ZimboDeathVariant ResolveDeathVariant()
    {
        if (deathVariant != ZimboDeathVariant.Auto)
            return deathVariant;

        return weaponType == WeaponType.Shotgun ||
               weaponType == WeaponType.Melee
            ? ZimboDeathVariant.Second
            : ZimboDeathVariant.First;
    }

    public Vector3 GetWeaponPosition(string direction)
    {
        switch (direction)
        {
            case "Up":
                return upPosition;

            case "Left":
                return leftPosition;

            case "Right":
                return rightPosition;

            default:
                return downPosition;
        }
    }

    public float GetWeaponRotationX(string direction)
    {
        switch (direction)
        {
            case "Up":
                return upRotationX;

            case "Left":
                return leftRotationX;

            case "Right":
                return rightRotationX;

            default:
                return downRotationX;
        }
    }

    private void OnValidate()
    {
        fireRate = Mathf.Max(0.1f, fireRate);
        magazineSize = Mathf.Max(0, magazineSize);
        reloadTime = Mathf.Max(0f, reloadTime);
        projectilesPerShot = Mathf.Max(1, projectilesPerShot);
        projectileRange = Mathf.Max(0f, projectileRange);
        projectileDamage = Mathf.Max(0f, projectileDamage);
        knockbackForce = Mathf.Max(0f, knockbackForce);
        equippedMoveSpeedMultiplier = Mathf.Clamp(equippedMoveSpeedMultiplier, 0.1f, 1f);
        playerRecoilDistance = Mathf.Max(0f, playerRecoilDistance);
        playerRecoilDuration = Mathf.Max(0f, playerRecoilDuration);
        playerRecoilStackLimit = Mathf.Clamp(playerRecoilStackLimit, 1f, 5f);
        meleeDamage = Mathf.Max(0f, meleeDamage);
        meleeRange = Mathf.Max(0f, meleeRange);
    }
}
