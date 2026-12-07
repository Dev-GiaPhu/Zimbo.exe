using TMPro;
using UnityEngine;

/// <summary>
/// Giao diện của Menu Game (font, sprite nút, màu).
///
/// Đặt asset tại Resources/UI/ZimboGameMenuStyle để Menu
/// tự tìm thấy. Có thể tạo bằng
/// Tools/Zimbo/Menu/Tạo hoặc cập nhật Menu Style.
///
/// Thiếu asset này Menu vẫn chạy với font TMP mặc định
/// và nút màu trơn.
/// </summary>
[CreateAssetMenu(
    fileName = "ZimboGameMenuStyle",
    menuName = "Zimbo/UI/Game Menu Style"
)]
public sealed class ZimboGameMenuStyle : ScriptableObject
{
    public const string ResourcesPath = "UI/ZimboGameMenuStyle";

    [Header("1. Font (TextMeshPro)")]

    [Tooltip(
        "Font chữ chính của Menu. " +
        "Nên dùng font có đủ dấu tiếng Việt."
    )]
    public TMP_FontAsset bodyFont;

    [Tooltip(
        "Font tiêu đề lớn (tên game). " +
        "Bỏ trống để dùng Body Font."
    )]
    public TMP_FontAsset titleFont;

    [Header("2. Sprite nút")]

    [Tooltip("Sprite nút ở trạng thái thường.")]
    public Sprite buttonSprite;

    [Tooltip("Sprite nút khi đang nhấn (Sprite Swap).")]
    public Sprite buttonPressedSprite;

    [Header("3. Màu")]

    [Tooltip("Màu nền tối phủ lên World khi mở Menu.")]
    public Color screenDimColor =
        new Color(0f, 0f, 0f, 0.72f);

    [Tooltip("Màu nền khung Menu.")]
    public Color panelColor =
        new Color(0.08f, 0.09f, 0.08f, 0.94f);

    [Tooltip("Màu viền khung Menu.")]
    public Color panelBorderColor =
        new Color(0.55f, 0.6f, 0.38f, 1f);

    [Tooltip(
        "Màu nút khi không có sprite. " +
        "Khi có sprite, màu này nhân với sprite."
    )]
    public Color buttonColor = DefaultButtonColor;

    public static readonly Color DefaultButtonColor =
        new Color(0.27f, 0.31f, 0.22f, 1f);

    [Tooltip(
        "Phóng to viền pixel của sprite nút (9-slice). " +
        "Giá trị lớn: viền dày hơn."
    )]
    [Min(0.25f)]
    public float buttonPixelScale = 4f;

    [Tooltip("Màu nút đang được chọn (World, ô phím).")]
    public Color selectedColor =
        new Color(0.85f, 0.72f, 0.3f, 1f);

    [Tooltip("Màu chữ chính.")]
    public Color textColor =
        new Color(0.93f, 0.92f, 0.84f, 1f);

    [Tooltip("Màu chữ phụ (ghi chú, trạng thái).")]
    public Color mutedTextColor =
        new Color(0.68f, 0.7f, 0.62f, 1f);

    [Tooltip("Màu chữ cảnh báo (trùng phím, lỗi).")]
    public Color warningTextColor =
        new Color(1f, 0.55f, 0.35f, 1f);

    [Tooltip("Màu chữ tiêu đề.")]
    public Color titleColor =
        new Color(0.86f, 0.9f, 0.45f, 1f);

    [Header("4. Cỡ chữ")]

    [Min(10f)]
    public float titleFontSize = 96f;

    [Min(10f)]
    public float headerFontSize = 44f;

    [Min(8f)]
    public float bodyFontSize = 28f;

    [Min(8f)]
    public float smallFontSize = 22f;
}
