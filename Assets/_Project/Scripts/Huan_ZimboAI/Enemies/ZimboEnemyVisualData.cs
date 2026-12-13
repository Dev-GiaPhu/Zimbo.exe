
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
        "Zimbo Axe dùng bộ animation ném rìu riêng.\n" +
        "Thời điểm phát đòn được chỉnh ở Combat."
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

    [Tooltip(
        "Các frame nhặt lại rìu của Zimbo Axe.\n" +
        "Chỉ dùng cho bộ No-Axe.\n" +
        "Không tự chuyển trạng thái gameplay khi phát Sprite.\n" +
        "Animation lấy từ thư mục No-Axe/Taking-Axe."
    )]
    public Sprite[] takingAxe = new Sprite[0];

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

    [HideInInspector]
    public UnityEngine.Object takingAxeSource;
}

/// <summary>
/// Sprite của chính chiếc rìu khi đã được ném.
/// Tách khỏi animation cơ thể Zimbo Axe.
/// </summary>
[Serializable]
public class ZimboAxeProjectileSprites
{
    [Tooltip(
        "Các frame rìu đang bay theo đúng thứ tự.\n" +
        "Sử dụng Sheet Thrown trong thư mục Axe.\n" +
        "Hướng Up và Down cùng dùng Sheet Vertical.\n" +
        "Không gây sát thương trực tiếp từ Visual Data."
    )]
    public Sprite[] thrown = new Sprite[0];

    [Tooltip(
        "Các frame rìu tiếp đất theo đúng thứ tự.\n" +
        "Chỉ dùng khi có Sheet Landing tương ứng.\n" +
        "Asset gốc không có Sheet Landing hướng Up.\n" +
        "Không được tự thay bằng Sheet của hướng khác."
    )]
    public Sprite[] landing = new Sprite[0];

    [Tooltip(
        "Sprite rìu đã nằm trên đất.\n" +
        "Thường chỉ có một Sprite trong mảng.\n" +
        "Không gây damage trong trạng thái nằm trên đất.\n" +
        "Được dùng cho đối tượng rìu rơi ở bước M06/2."
    )]
    public Sprite[] landed = new Sprite[0];

    [HideInInspector]
    public UnityEngine.Object thrownSource;

    [HideInInspector]
    public UnityEngine.Object landingSource;

    [HideInInspector]
    public UnityEngine.Object landedSource;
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
        "Không dùng để chứa Sprite của hướng khác."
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

    [Header("Zimbo Axe — Không cầm rìu")]

    [Tooltip(
        "Animation Zimbo Axe không cầm rìu — hướng Down.\n" +
        "Gồm Idle, Walk, First-Attack và Taking-Axe.\n" +
        "Được Auto Find từ thư mục No-Axe."
    )]
    public ZimboEnemyDirectionSprites noAxeDown =
        new ZimboEnemyDirectionSprites();

    [Tooltip(
        "Animation Zimbo Axe không cầm rìu — hướng Up.\n" +
        "Gồm Idle, Walk, First-Attack và Taking-Axe.\n" +
        "Được Auto Find từ thư mục No-Axe."
    )]
    public ZimboEnemyDirectionSprites noAxeUp =
        new ZimboEnemyDirectionSprites();

    [Tooltip(
        "Animation Zimbo Axe không cầm rìu — hướng Left.\n" +
        "Gồm Idle, Walk, First-Attack, Taking-Axe và Death.\n" +
        "Không sử dụng animation của trạng thái cầm rìu."
    )]
    public ZimboEnemyDirectionSprites noAxeLeft =
        new ZimboEnemyDirectionSprites();

    [Tooltip(
        "Animation Zimbo Axe không cầm rìu — hướng Right.\n" +
        "Gồm Idle, Walk, First-Attack, Taking-Axe và Death.\n" +
        "Không sử dụng animation của trạng thái cầm rìu."
    )]
    public ZimboEnemyDirectionSprites noAxeRight =
        new ZimboEnemyDirectionSprites();

    [Header("Zimbo Axe — Rìu bay và tiếp đất")]

    [Tooltip(
        "Sprite rìu bay, tiếp đất, nằm đất theo hướng Down.\n" +
        "Thrown dùng Sheet Vertical của asset gốc."
    )]
    public ZimboAxeProjectileSprites axeDown =
        new ZimboAxeProjectileSprites();

    [Tooltip(
        "Sprite rìu bay và nằm đất theo hướng Up.\n" +
        "Thrown dùng Sheet Vertical của asset gốc.\n" +
        "Asset không có Landing-Sheet hướng Up."
    )]
    public ZimboAxeProjectileSprites axeUp =
        new ZimboAxeProjectileSprites();

    [Tooltip(
        "Sprite rìu bay, tiếp đất, nằm đất theo hướng Left.\n" +
        "Sử dụng các Sheet Side-left của asset gốc."
    )]
    public ZimboAxeProjectileSprites axeLeft =
        new ZimboAxeProjectileSprites();

    [Tooltip(
        "Sprite rìu bay, tiếp đất, nằm đất theo hướng Right.\n" +
        "Sử dụng các Sheet Side của asset gốc."
    )]
    public ZimboAxeProjectileSprites axeRight =
        new ZimboAxeProjectileSprites();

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

    /// <summary>
    /// Nhóm Sprite riêng khi Zimbo Axe không cầm rìu.
    /// Chưa tự chuyển trạng thái; Combat sẽ quyết định ở M06/2.
    /// </summary>
    public ZimboEnemyDirectionSprites GetNoAxeDirectionGroup(
        string direction)
    {
        switch (direction)
        {
            case "Up":
                return noAxeUp;

            case "Left":
                return noAxeLeft;

            case "Right":
                return noAxeRight;

            default:
                return noAxeDown;
        }
    }

    /// <summary>
    /// Idle/Walk khi không cầm rìu.
    /// Chỉ fallback giữa Idle và Walk của chính No-Axe.
    /// Không bao giờ sử dụng nhầm bộ cầm rìu.
    /// </summary>
    public Sprite[] GetNoAxeFrames(
        string direction,
        bool moving)
    {
        ZimboEnemyDirectionSprites group =
            GetNoAxeDirectionGroup(direction);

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
    /// First-Attack riêng trong trạng thái No-Axe.
    /// </summary>
    public Sprite[] GetNoAxeFirstAttackFrames(
        string direction)
    {
        return GetNoAxeDirectionGroup(direction)
            .firstAttack ?? Array.Empty<Sprite>();
    }

    /// <summary>
    /// Animation lấy lại rìu có ba frame trong asset gốc.
    /// Không tự áp dụng thay đổi trạng thái ở đây.
    /// </summary>
    public Sprite[] GetTakingAxeFrames(
        string direction)
    {
        return GetNoAxeDirectionGroup(direction)
            .takingAxe ?? Array.Empty<Sprite>();
    }

    /// <summary>
    /// Death riêng cho Zimbo Axe không cầm rìu.
    /// Cùng quy tắc Left/Right và fallback kiểu Death cũ.
    /// </summary>
    public Sprite[] GetNoAxeDeathFrames(
        string side,
        bool useSecondDeath)
    {
        ZimboEnemyDirectionSprites group =
            side == "Left" ? noAxeLeft : noAxeRight;

        Sprite[] selected = useSecondDeath
            ? group.secondDeath
            : group.firstDeath;

        if (selected != null && selected.Length > 0)
            return selected;

        Sprite[] fallback = useSecondDeath
            ? group.firstDeath
            : group.secondDeath;

        return fallback ?? Array.Empty<Sprite>();
    }

    /// <summary>
    /// Lấy bộ Sprite của vật thể rìu theo hướng.
    /// </summary>
    public ZimboAxeProjectileSprites GetAxeProjectileGroup(
        string direction)
    {
        switch (direction)
        {
            case "Up":
                return axeUp;

            case "Left":
                return axeLeft;

            case "Right":
                return axeRight;

            default:
                return axeDown;
        }
    }

    /// <summary>
    /// Animation rìu đang bay.
    /// Hướng Up/Down dùng chung nguồn Vertical,
    /// nhưng được lưu riêng để gameplay dễ truy xuất.
    /// </summary>
    public Sprite[] GetAxeThrownFrames(
        string direction)
    {
        return GetAxeProjectileGroup(direction)
            .thrown ?? Array.Empty<Sprite>();
    }

    /// <summary>
    /// Animation rìu đang tiếp đất.
    /// Up có thể trống vì asset gốc không cung cấp Sheet.
    /// </summary>
    public Sprite[] GetAxeLandingFrames(
        string direction)
    {
        return GetAxeProjectileGroup(direction)
            .landing ?? Array.Empty<Sprite>();
    }

    /// <summary>
    /// Sprite rìu đã nằm trên đất.
    /// Không dùng Sprite này để gây damage.
    /// </summary>
    public Sprite GetAxeLandedSprite(
        string direction)
    {
        Sprite[] frames =
            GetAxeProjectileGroup(direction).landed;

        return frames != null && frames.Length > 0
            ? frames[0]
            : null;
    }
}
