using UnityEngine;

/// <summary>
/// Bộ sprite cho HUD trong game (lấy từ PostApocalypse pack,
/// phần thiếu tự vẽ cùng phong cách trong Art/UI/HUD).
/// Đặt tại Resources/UI/ZimboHudSkin để HUD tự tìm khi dựng.
/// Đổi sprite ở đây rồi chạy Tools/Zimbo/Menu để dựng lại prefab.
/// </summary>
[CreateAssetMenu(menuName = "Zimbo/UI/HUD Skin", fileName = "ZimboHudSkin")]
public sealed class ZimboHudSkin : ScriptableObject
{
    public const string ResourcePath = "UI/ZimboHudSkin";

    /// <summary>Tỷ lệ pixel chung cho nút skin.button ở mọi bảng (gần buttonPixelScale 4 của Menu).</summary>
    public const float ButtonScale = 4f;

    /// <summary>Tỷ lệ cho ô craftCell nhỏ (~54 px) trong danh sách công thức = một nửa panelScale.</summary>
    public const float ThumbCellScale = 2.5f;

    [Header("Khung + nền")]

    [Tooltip("Khung bảng (9-slice): Inventory_1.")]
    public Sprite panel;

    [Tooltip("Ô vật phẩm (9-slice): Inventory-Cell.")]
    public Sprite cell;

    [Tooltip("Ô được chọn (9-slice): Inventory-Chosen.")]
    public Sprite cellChosen;

    [Tooltip("Ô công thức chế tạo: Crafting-cell.")]
    public Sprite craftCell;

    [Tooltip("Dấu bằng giữa lưới chế tạo và ô kết quả: Crafting_Equal.")]
    public Sprite craftEqual;

    [Header("Thẻ nâng cấp")]

    [Tooltip("Icon từng loại thẻ, đúng thứ tự ZimboUpgradeStat: Damage, FireRate, ReloadSpeed, MoveSpeed, MaxHealth, HealthRegen, MagnetRange, SurvivalDrain.")]
    public Sprite[] cardIcons = new Sprite[8];

    /// <summary>Icon của loại thẻ, null nếu chưa gán.</summary>
    public Sprite CardIcon(ZimboUpgradeStat stat)
    {
        int index = (int)stat;
        return cardIcons != null && index >= 0 && index < cardIcons.Length ? cardIcons[index] : null;
    }

    [Tooltip("Nút trống (9-slice): Blank_Not-Pressed.")]
    public Sprite button;

    [Tooltip("Nút khi bấm: Blank_Pressed.")]
    public Sprite buttonPressed;

    [Header("Thanh chỉ số (khung có icon bên trái, 9-slice ngang)")]

    public Sprite hungerBar;
    public Sprite hungerFill;
    public Sprite thirstBar;
    public Sprite thirstFill;
    public Sprite xpBar;
    public Sprite xpFill;

    [Header("Đạn (nhỏ): Pistol / Gun / Shotgun")]

    public Sprite pistolBullet;
    public Sprite pistolBulletEmpty;
    public Sprite rifleBullet;
    public Sprite rifleBulletEmpty;
    public Sprite shotgunShell;
    public Sprite shotgunShellEmpty;

    [Header("Font")]

    [Tooltip("Font của số sát thương bay lên (pixelpro-2p SDF).")]
    public TMPro.TMP_FontAsset damageFont;

    [Header("Tỷ lệ pixel")]

    [Tooltip("1 pixel sprite = bao nhiêu đơn vị UI (Canvas 1920x1080). Thanh HP sẵn có ~7.5.")]
    [Min(1f)]
    public float pixelScale = 7.5f;

    [Tooltip("Tỷ lệ cho khung bảng / ô (nhỏ hơn để viền mảnh).")]
    [Min(1f)]
    public float panelScale = 5f;

    private static ZimboHudSkin cached;

    public static ZimboHudSkin Load()
    {
        if (!cached)
            cached = Resources.Load<ZimboHudSkin>(ResourcePath);

        return cached;
    }

    /// <summary>
    /// pixelsPerUnitMultiplier để 1 pixel sprite (PPU 16) hiện thành
    /// "scale" đơn vị UI trên Canvas tham chiếu (PPU 100).
    /// </summary>
    public static float Multiplier(float scale)
    {
        return 100f / 16f / Mathf.Max(0.01f, scale);
    }

    /// <summary>Gán sprite pixel: 9-slice nếu có viền, giữ đúng tỷ lệ pixel.</summary>
    public static void Apply(UnityEngine.UI.Image image, Sprite sprite, float scale)
    {
        if (!image)
            return;

        image.sprite = sprite;
        image.preserveAspect = false;
        image.type = sprite && sprite.border != Vector4.zero
            ? UnityEngine.UI.Image.Type.Sliced
            : UnityEngine.UI.Image.Type.Simple;
        image.fillCenter = true;
        image.pixelsPerUnitMultiplier = Multiplier(scale);
    }

    /// <summary>
    /// Thanh chỉ số kiểu pack (khung 11px, icon trái 10px, ruột 2px ở hàng 4-5 từ dưới).
    /// Trả về gốc thanh; fill là Image Filled ngang.
    /// </summary>
    public static RectTransform BuildBar(
        ZimboHudSkin skin,
        RectTransform parent,
        string name,
        Sprite frame,
        Sprite fillSprite,
        Vector2 position,
        float width,
        out UnityEngine.UI.Image fill)
    {
        float s = skin.pixelScale;
        float height = (frame ? frame.rect.height : 11f) * s;

        GameObject go = new GameObject("Bar_" + name, typeof(RectTransform), typeof(UnityEngine.UI.Image));
        go.transform.SetParent(parent, false);
        RectTransform rect = (RectTransform)go.transform;
        rect.anchorMin = rect.anchorMax = Vector2.zero;
        rect.pivot = Vector2.zero;
        rect.sizeDelta = new Vector2(width, height);
        rect.anchoredPosition = position;

        UnityEngine.UI.Image frameImage = go.GetComponent<UnityEngine.UI.Image>();
        frameImage.raycastTarget = false;
        Apply(frameImage, frame, s);

        GameObject fillGo = new GameObject("Fill", typeof(RectTransform), typeof(UnityEngine.UI.Image));
        fillGo.transform.SetParent(rect, false);
        RectTransform fillRect = (RectTransform)fillGo.transform;
        fillRect.anchorMin = Vector2.zero;
        fillRect.anchorMax = new Vector2(1f, 0f);
        fillRect.pivot = new Vector2(0f, 0f);
        fillRect.offsetMin = new Vector2(10f * s, 4f * s);
        fillRect.offsetMax = new Vector2(-2f * s, 6f * s);

        fill = fillGo.GetComponent<UnityEngine.UI.Image>();
        fill.sprite = fillSprite;
        fill.raycastTarget = false;
        fill.type = UnityEngine.UI.Image.Type.Filled;
        fill.fillMethod = UnityEngine.UI.Image.FillMethod.Horizontal;
        fill.fillOrigin = 0;
        fill.fillAmount = 1f;
        return rect;
    }
}
