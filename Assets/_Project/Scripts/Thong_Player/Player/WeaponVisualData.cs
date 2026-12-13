
using System;
using UnityEngine;

public enum WeaponVisualPreset
{
    AK,
    Pistol,
    Shotgun,
    Bat
}

public enum WeaponAnimationType
{
    Shoot,
    Reload,
    Reload1,
    Reload2,
    Reload3,
    Reload4,
    ReloadFirstPart,
    ReloadSecondPart,
    ReloadThirdPart,
    Racking,
    Attack,
    Death
}

[Serializable]
public class WeaponAnimation
{
    public WeaponAnimationType type;

    public Sprite[] frames;

    [Min(0.1f)]
    public float framesPerSecond = 12f;

    [HideInInspector]
    public UnityEngine.Object sourceSheet;
}

[Serializable]
public class WeaponDirectionVisual
{
    [Header("Idle / Run")]
    public Sprite[] idleRun = new Sprite[6];

    [HideInInspector]
    public UnityEngine.Object idleRunSource;

    [Header("Other Animations")]
    public WeaponAnimation[] animations;

    [Header("Muzzle Position")]
    public Vector3 muzzleLocalPosition;

    public WeaponAnimation GetAnimation(
        WeaponAnimationType type)
    {
        if (animations == null)
            return null;

        foreach (WeaponAnimation animation in animations)
        {
            if (animation != null &&
                animation.type == type)
            {
                return animation;
            }
        }

        return null;
    }
}

[CreateAssetMenu(
    fileName = "WV_NewWeapon",
    menuName = "Zimbo/Weapon Visual Data"
)]
public class WeaponVisualData : ScriptableObject
{
    [Header("Weapon")]
    public WeaponVisualPreset weaponPreset =
        WeaponVisualPreset.AK;

    [Min(0.1f)]
    public float globalFramesPerSecond = 12f;

    [HideInInspector]
    public bool presetInitialized;

    [Header("Directions")]
    public WeaponDirectionVisual down = new();
    public WeaponDirectionVisual up = new();
    public WeaponDirectionVisual left = new();
    public WeaponDirectionVisual right = new();

    public WeaponDirectionVisual GetDirection(
        string direction)
    {
        return direction switch
        {
            "Up" => up,
            "Left" => left,
            "Right" => right,
            _ => down
        };
    }
}
