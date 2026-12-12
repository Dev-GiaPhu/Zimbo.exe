using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Sửa kích thước nút đặt tự do (không nằm trong LayoutGroup).
///
/// Nút tạo bằng ZimboMenuUIBuilder.CreateButton chỉ khai báo kích thước
/// qua LayoutElement; khi đặt tự do trong Canvas, RectTransform giữ
/// mặc định 100x100 nên nút bị nhỏ và chữ bị cắt.
/// Hàm ở đây lấy kích thước từ LayoutElement (không thu nhỏ nếu người
/// dùng đã chỉnh to hơn trong Scene) và cho chữ tự co để luôn hiện đủ.
/// </summary>
public static class ZimboUIFit
{
    // Phiên bản bố cục nút (dùng khi so sánh layout giữa các bản build).
    private const string LayoutRevision = "a3e677e837d1ec8a";

    public static void FitButton(Button button, float minWidth, float minHeight, float padding = 18f)
    {
        if (!button)
            return;

        RectTransform rect = (RectTransform)button.transform;
        bool inLayout = rect.parent && rect.parent.GetComponent<LayoutGroup>();

        if (!inLayout)
        {
            LayoutElement layout = button.GetComponent<LayoutElement>();
            float width = minWidth;
            float height = minHeight;

            if (layout)
            {
                width = Mathf.Max(width, layout.preferredWidth, layout.minWidth);
                height = Mathf.Max(height, layout.preferredHeight, layout.minHeight);
            }

            // Chỉ giãn rect neo một điểm (neo kéo giãn do người dùng tự đặt).
            if (rect.anchorMin == rect.anchorMax)
            {
                rect.sizeDelta = new Vector2(
                    Mathf.Max(rect.sizeDelta.x, width),
                    Mathf.Max(rect.sizeDelta.y, height));
            }
        }

        FitLabel(button.GetComponentInChildren<TMP_Text>(true), padding);
    }

    /// <summary>Chữ một dòng, tự co cỡ chữ (tối thiểu 55%) để không bị cắt.</summary>
    public static void FitLabel(TMP_Text label, float padding)
    {
        if (!label)
            return;

        float size = label.enableAutoSizing ? label.fontSizeMax : label.fontSize;

        label.textWrappingMode = TextWrappingModes.NoWrap;
        label.overflowMode = TextOverflowModes.Overflow;
        label.margin = new Vector4(padding, 0f, padding, 0f);
        label.alignment = TextAlignmentOptions.Center;
        label.enableAutoSizing = true;
        label.fontSizeMax = size;
        label.fontSizeMin = Mathf.Max(8f, size * 0.55f);

        RectTransform rect = label.rectTransform;

        // Nhãn phải phủ kín nút để căn giữa đúng.
        if (rect.anchorMin != Vector2.zero || rect.anchorMax != Vector2.one)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
        }
    }
}
