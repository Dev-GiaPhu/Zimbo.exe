
using UnityEngine;

public enum WeaponType
{
    Pistol,
    Rifle,
    Shotgun,
    Melee
}

[CreateAssetMenu(
    fileName = "WD_NewWeapon",
    menuName = "Zimbo/Weapon Data"
)]
public class WeaponData : ScriptableObject
{
    [Header("Weapon")]
    public string weaponName = "New Weapon";
    public WeaponType weaponType;

    [Header("Visual")]
    public WeaponVisualData visualData;

    [Header("Custom Weapon Positions")]
    public bool useCustomWeaponPositions = false;

    public Vector3 downPosition =
        new Vector3(0f, 0.4f, -0.7f);

    public Vector3 upPosition =
        new Vector3(0f, 0.4f, 0.7f);

    public Vector3 leftPosition =
        new Vector3(-0.3f, 0.4f, -0.3f);

    public Vector3 rightPosition =
        new Vector3(0.3f, 0.4f, -0.3f);

    [Header("Custom Weapon Rotation X")]
    public bool useCustomWeaponRotationX = false;

    public float downRotationX = 75f;
    public float upRotationX = -75f;
    public float leftRotationX = 75f;
    public float rightRotationX = 75f;

    [Header("Combat - Configure Later")]
    [Min(0.1f)]
    public float fireRate = 4f;

    [Min(0)]
    public int magazineSize = 12;

    [Min(0f)]
    public float reloadTime = 1.5f;

    [Min(1)]
    public int projectilesPerShot = 1;

    [Range(0f, 90f)]
    public float spreadAngle = 0f;

    [Min(0f)]
    public float projectileRange = 15f;

    [Header("Melee - Configure Later")]
    [Min(0f)]
    public float meleeDamage = 15f;

    [Min(0f)]
    public float meleeRange = 1.2f;

    public bool IsMelee =>
        weaponType == WeaponType.Melee;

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
}
