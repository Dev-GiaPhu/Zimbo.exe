
using System;
using UnityEngine;

[Serializable]
public class ZimboEnemyDirectionSprites
{
    [Tooltip("Các frame Idle theo thứ tự.")]
    public Sprite[] idle = new Sprite[0];

    [Tooltip("Các frame Walk theo thứ tự.")]
    public Sprite[] walk = new Sprite[0];

    [Tooltip("First Death. Chỉ sử dụng cho Left/Right.")]
    public Sprite[] firstDeath = new Sprite[0];

    [Tooltip("Second Death. Chỉ sử dụng cho Left/Right.")]
    public Sprite[] secondDeath = new Sprite[0];

    [HideInInspector] public UnityEngine.Object idleSource;
    [HideInInspector] public UnityEngine.Object walkSource;

    [HideInInspector]
    public UnityEngine.Object firstDeathSource;

    [HideInInspector]
    public UnityEngine.Object secondDeathSource;
}

[CreateAssetMenu(
    fileName = "ZV_NewEnemy",
    menuName = "Zimbo/Enemies/Visual Data"
)]
public class ZimboEnemyVisualData : ScriptableObject
{
    [Header("Sprite theo 4 hướng")]

    public ZimboEnemyDirectionSprites down =
        new ZimboEnemyDirectionSprites();

    public ZimboEnemyDirectionSprites up =
        new ZimboEnemyDirectionSprites();

    public ZimboEnemyDirectionSprites left =
        new ZimboEnemyDirectionSprites();

    public ZimboEnemyDirectionSprites right =
        new ZimboEnemyDirectionSprites();

    public Sprite[] GetFrames(
        string direction,
        bool moving)
    {
        ZimboEnemyDirectionSprites group =
            GetDirectionGroup(direction);

        Sprite[] selected = moving
            ? group.walk
            : group.idle;

        if (selected != null && selected.Length > 0)
            return selected;

        Sprite[] fallback = moving
            ? group.idle
            : group.walk;

        return fallback ?? Array.Empty<Sprite>();
    }

    public Sprite[] GetDeathFrames(
        string side,
        bool useSecondDeath)
    {
        ZimboEnemyDirectionSprites group =
            side == "Left" ? left : right;

        Sprite[] selected = useSecondDeath
            ? group.secondDeath
            : group.firstDeath;

        if (selected != null && selected.Length > 0)
            return selected;

        // Nếu một kiểu Death chưa được gán,
        // sử dụng kiểu còn lại của cùng hướng.
        Sprite[] fallback = useSecondDeath
            ? group.firstDeath
            : group.secondDeath;

        if (fallback != null && fallback.Length > 0)
            return fallback;

        return Array.Empty<Sprite>();
    }

    public ZimboEnemyDirectionSprites GetDirectionGroup(
        string direction)
    {
        switch (direction)
        {
            case "Up":
                return up;

            case "Left":
                return left;

            case "Right":
                return right;

            default:
                return down;
        }
    }
}
