
using System;
using UnityEngine;

[Serializable]
public class ZimboEnemyDirectionSprites
{
    [Tooltip("Các frame Idle của hướng này, theo thứ tự.")]
    public Sprite[] idle = new Sprite[0];

    [Tooltip("Các frame Walk của hướng này, theo thứ tự.")]
    public Sprite[] walk = new Sprite[0];
}

[CreateAssetMenu(
    fileName = "ZV_NewEnemy",
    menuName = "Zimbo/Enemies/Visual Data"
)]
public class ZimboEnemyVisualData : ScriptableObject
{
    [Header("Sprite theo 4 hướng")]

    [Tooltip("Sprite khi Zimbo nhìn xuống màn hình.")]
    public ZimboEnemyDirectionSprites down =
        new ZimboEnemyDirectionSprites();

    [Tooltip("Sprite khi Zimbo nhìn lên màn hình.")]
    public ZimboEnemyDirectionSprites up =
        new ZimboEnemyDirectionSprites();

    [Tooltip("Sprite khi Zimbo nhìn sang trái.")]
    public ZimboEnemyDirectionSprites left =
        new ZimboEnemyDirectionSprites();

    [Tooltip("Sprite khi Zimbo nhìn sang phải.")]
    public ZimboEnemyDirectionSprites right =
        new ZimboEnemyDirectionSprites();

    public Sprite[] GetFrames(string direction, bool moving)
    {
        ZimboEnemyDirectionSprites group;

        switch (direction)
        {
            case "Up":
                group = up;
                break;
            case "Left":
                group = left;
                break;
            case "Right":
                group = right;
                break;
            default:
                group = down;
                break;
        }

        Sprite[] selected = moving
            ? group.walk
            : group.idle;

        if (selected != null && selected.Length > 0)
            return selected;

        // Nếu chưa có Walk, dùng Idle thay thế.
        Sprite[] fallback = moving
            ? group.idle
            : group.walk;

        return fallback ?? new Sprite[0];
    }
}
