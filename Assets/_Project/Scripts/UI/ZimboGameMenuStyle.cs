using TMPro;
using UnityEngine;

/// <summary>
/// Giao diện của Menu Game (font, sprite, màu, cỡ chữ).
///
/// Asset: Assets/_Project/Data/UI/ZimboGameMenuStyle.asset.
/// Công cụ Tools/Zimbo/Menu đọc asset này để dựng prefab Menu.
/// Sửa asset rồi chạy "Dựng lại Prefab Menu" để áp dụng.
///
/// Ảnh Menu (Assets/_Project/Art/Menu) là pixel art nhỏ, hiển
/// thị phóng to pixelScale lần để giữ nét pixel đều nhau.
/// </summary>
[CreateAssetMenu(
    fileName = "ZimboGameMenuStyle",
    menuName = "Zimbo/UI/Game Menu Style"
)]
public sealed class ZimboGameMenuStyle : ScriptableObject
{
    /// <summary>
    /// Phiên bản giao diện. Công cụ Editor nâng cấp asset cũ
    /// (đặt lại sprite, màu, cỡ chữ) khi số này nhỏ hơn.
    /// </summary>
    public const int CurrentVersion = 2;

    [HideInInspector]
    public int styleVersion;

    [Header("1. Font (TextMeshPro)")]

    [Tooltip(
        "Font chữ chính của Menu. " +
        "Font pixel 9 px/em: cỡ chữ là bội số của 9 sẽ nét nhất."
    )]
    public TMP_FontAsset bodyFont;

    [Tooltip("Font tiêu đề. Bỏ trống để dùng Body Font.")]
    public TMP_FontAsset titleFont;

    [Header("2. Sprite nút, khung, ô nhập (9-slice)")]

    public Sprite buttonSprite;
    public Sprite buttonHoverSprite;
    public Sprite buttonPressedSprite;
    public Sprite buttonDisabledSprite;

    [Tooltip("Khung bảng (Select World, Settings, hộp thoại).")]
    public Sprite panelSprite;

    [Tooltip("Nền ô nhập chữ và danh sách cuộn.")]
    public Sprite fieldSprite;

    [Tooltip(
        "Số pixel UI cho mỗi pixel ảnh (Canvas 1920x1080). " +
        "4 = viền 3 px của ảnh hiện thành 12 px."
    )]
    [Min(0.25f)]
    public float buttonPixelScale = 4f;

    [Header("3. Ảnh nền Menu chính")]

    [Tooltip("Logo ZIMBO.EXE (pixel art, hiển thị x8).")]
    public Sprite logoSprite;

    [Tooltip("Bầu trời: dải màu dọc, kéo giãn toàn màn hình.")]
    public Sprite skySprite;

    public Sprite moonSprite;

    [Tooltip("Quầng sáng mềm (trăng, sương).")]
    public Sprite glowSprite;

    [Tooltip("Ô vuông 1 pixel trắng (sao, tàn lửa).")]
    public Sprite pixelSprite;

    [Tooltip("Thành phố xa (lặp ngang, Wrap Mode = Repeat).")]
    public Texture2D skylineFar;

    [Tooltip("Thành phố gần (lặp ngang, Wrap Mode = Repeat).")]
    public Texture2D skylineNear;

    [Tooltip("Khung hình Idle của nhân vật đứng trên nền Menu.")]
    public Sprite[] playerIdleFrames;

    public Sprite[] zombieSmallIdleFrames;
    public Sprite[] zombieBigIdleFrames;
    public Sprite[] zombieAxeIdleFrames;

    [Header("4. Màu")]

    [Tooltip("Màu nền tối phủ lên World khi mở Menu.")]
    public Color screenDimColor = new Color(0.02f, 0.01f, 0.01f, 0.75f);

    [Tooltip("Màu nền khi thiếu ảnh bầu trời.")]
    public Color menuBackgroundColor = new Color(0.05f, 0.04f, 0.05f, 1f);

    [Tooltip("Màu nhân với sprite khung (để trắng nếu dùng sprite).")]
    public Color panelColor = Color.white;

    [Tooltip("Màu khung khi không có sprite.")]
    public Color panelBorderColor = new Color(0.33f, 0.38f, 0.23f, 1f);

    [Tooltip(
        "Màu nút khi không có sprite. " +
        "Khi có sprite, màu này nhân với sprite."
    )]
    public Color buttonColor = DefaultButtonColor;

    public static readonly Color DefaultButtonColor =
        new Color(0.27f, 0.31f, 0.22f, 1f);

    [Tooltip("Màu nhân với nút đang được chọn (World, ô phím).")]
    public Color selectedColor = new Color(1f, 0.82f, 0.45f, 1f);

    [Tooltip("Màu chữ chính.")]
    public Color textColor = new Color(0.92f, 0.9f, 0.82f, 1f);

    [Tooltip("Màu chữ nút khi rê chuột.")]
    public Color textHoverColor = new Color(0.89f, 0.96f, 0.48f, 1f);

    [Tooltip("Màu chữ nút bị khóa.")]
    public Color textDisabledColor = new Color(0.45f, 0.45f, 0.41f, 1f);

    [Tooltip("Màu chữ phụ (ghi chú, trạng thái).")]
    public Color mutedTextColor = new Color(0.6f, 0.58f, 0.51f, 1f);

    [Tooltip("Màu chữ cảnh báo (trùng phím, lỗi).")]
    public Color warningTextColor = new Color(1f, 0.5f, 0.38f, 1f);

    [Tooltip("Màu chữ tiêu đề bảng.")]
    public Color titleColor = new Color(0.65f, 0.82f, 0.35f, 1f);

    [Tooltip("Màu khẩu hiệu dưới logo.")]
    public Color taglineColor = new Color(0.85f, 0.64f, 0.56f, 1f);

    [Tooltip("Màu bóng đổ của chữ.")]
    public Color textShadowColor = new Color(0.04f, 0.03f, 0.03f, 1f);

    [Header("5. Cỡ chữ (bội số của 9)")]

    [Min(9f)]
    public float titleFontSize = 72f;

    [Min(9f)]
    public float headerFontSize = 54f;

    [Min(9f)]
    public float bodyFontSize = 36f;

    [Min(9f)]
    public float smallFontSize = 27f;

    [Header("6. Kích thước")]

    [Tooltip("Chiều rộng nút Menu chính.")]
    [Min(100f)]
    public float mainButtonWidth = 480f;

    [Tooltip("Chiều cao nút.")]
    [Min(40f)]
    public float buttonHeight = 84f;
}
