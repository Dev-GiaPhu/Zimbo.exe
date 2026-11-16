
using System;
using UnityEngine;

/// <summary>
/// Dữ liệu Sprite Animation theo từng hướng của Zimbo.
/// Mọi animation của cùng một Zimbo được cấu hình
/// trong Visual Data, không gán lặp ở script gameplay.
/// </summary>
[Serializable]
public class ZimboEnemyDirectionSprites
{
    [Tooltip(
        "Các frame Idle theo đúng thứ tự phát.\n" +
        "Dùng khi Zimbo đứng yên.\n" +
        "Mỗi hướng có danh sách frame riêng.\n" +
        "Chỉnh trực tiếp trong Visual Data."
    )]
    public Sprite[] idle = new Sprite[0];

    [Tooltip(
        "Các frame Walk theo đúng thứ tự phát.\n" +
        "Dùng khi Zimbo di chuyển.\n" +
        "Số frame có thể khác nhau giữa các loại Zimbo."
    )]
    public Sprite[] walk = new Sprite[0];

    [Tooltip(
        "Các frame First-Attack theo thứ tự phát.\n" +
        "Zimbo Small V1 chỉ sử dụng animation này để đánh.\n" +
        "Asset Zimbo Small có 4 frame cho mỗi hướng.\n" +
        "Thời điểm gây damage và FPS được chỉnh ở Combat,\n" +
        "không lưu trong mảng Sprite."
    )]
    public Sprite[] firstAttack = new Sprite[0];

    [Tooltip(
        "Các frame Second-Attack theo đúng thứ tự phát.\n" +
        "Zimbo Big dùng animation này để nện đất.\n" +
        "Zimbo Small V1 không sử dụng Second-Attack.\n" +
        "Thời điểm phát sóng và tốc độ được chỉnh trong Combat."
    )]
    public Sprite[] secondAttack = new Sprite[0];

    [Tooltip(
        "Các frame First Death theo thứ tự.\n" +
        "Hiện chỉ sử dụng cho Left và Right.\n" +
        "Giữ nguyên dữ liệu Death đã có."
    )]
    public Sprite[] firstDeath = new Sprite[0];

    [Tooltip(
        "Các frame Second Death theo thứ tự.\n" +
        "Hiện chỉ sử dụng cho Left và Right.\n" +
        "Giữ nguyên dữ liệu Death đã có."
    )]
    public Sprite[] secondDeath = new Sprite[0];

    // Nguồn Sprite Sheet của từng animation.
    // Custom Editor quản lý các trường này.
    // Không lưu Sprite Sheet tại component Attack.
    [HideInInspector]
    public UnityEngine.Object idleSource;

    [HideInInspector]
    public UnityEngine.Object walkSource;

    [HideInInspector]
    public UnityEngine.Object firstAttackSource;

    [HideInInspector]
    public UnityEngine.Object secondAttackSource;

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

    [Tooltip(
        "Toàn bộ Sprite Animation hướng Down.\n" +
        "Gồm Idle, Walk, First-Attack và các animation hợp lệ.\n" +
        "Không dùng để chứa sprite của hướng khác."
    )]
    public ZimboEnemyDirectionSprites down =
        new ZimboEnemyDirectionSprites();

    [Tooltip(
        "Toàn bộ Sprite Animation hướng Up.\n" +
        "Gồm Idle, Walk, First-Attack và các animation hợp lệ."
    )]
    public ZimboEnemyDirectionSprites up =
        new ZimboEnemyDirectionSprites();

    [Tooltip(
        "Toàn bộ Sprite Animation hướng Left.\n" +
        "Gồm Idle, Walk, First-Attack và Death."
    )]
    public ZimboEnemyDirectionSprites left =
        new ZimboEnemyDirectionSprites();

    [Tooltip(
        "Toàn bộ Sprite Animation hướng Right.\n" +
        "Gồm Idle, Walk, First-Attack và Death."
    )]
    public ZimboEnemyDirectionSprites right =
        new ZimboEnemyDirectionSprites();

    /// <summary>
    /// Trả về Idle hoặc Walk của hướng yêu cầu.
    /// Giữ nguyên hành vi fallback đã có ở M03.
    /// </summary>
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

    /// <summary>
    /// Lấy First-Attack theo hướng.
    /// Không fallback sang Idle/Walk để tránh trường hợp
    /// animation thiếu mà gameplay vẫn gây damage.
    /// </summary>
    public Sprite[] GetFirstAttackFrames(
        string direction)
    {
        ZimboEnemyDirectionSprites group =
            GetDirectionGroup(direction);

        return group.firstAttack ??
            Array.Empty<Sprite>();
    }

    /// <summary>
    /// Lấy Second-Attack đúng hướng từ Visual Data.
    /// Không fallback để tránh đánh khi thiếu frame.
    /// </summary>
    public Sprite[] GetSecondAttackFrames(
        string direction)
    {
        ZimboEnemyDirectionSprites group =
            GetDirectionGroup(direction);

        return group.secondAttack ??
            Array.Empty<Sprite>();
    }

    /// <summary>
    /// Trả về animation Death.
    /// Giữ nguyên logic fallback giữa First/Second Death.
    /// </summary>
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

    /// <summary>
    /// Trả về đúng nhóm Sprite theo hướng.
    /// Giữ nguyên cách chọn hướng của Visual hiện tại.
    /// </summary>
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
