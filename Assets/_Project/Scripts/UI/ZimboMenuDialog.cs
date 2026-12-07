using System;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// Hộp thoại dùng chung của Menu: xác nhận (Yes/Cancel),
/// nhập tên, thông báo, chờ phím khi gán phím.
///
/// Prefab được tạo bởi Tools/Zimbo/Menu. Có thể chỉnh màu,
/// font, kích thước trực tiếp trong prefab.
/// </summary>
[DisallowMultipleComponent]
public sealed class ZimboMenuDialog : MonoBehaviour
{
    [Tooltip("GameObject gốc của hộp thoại (bật/tắt).")]
    [SerializeField]
    private GameObject root;

    [SerializeField]
    private TMP_Text titleText;

    [SerializeField]
    private TMP_Text messageText;

    [Tooltip("Ô nhập chữ, chỉ hiện khi hộp thoại cần nhập.")]
    [SerializeField]
    private TMP_InputField input;

    [SerializeField]
    private Button yesButton;

    [SerializeField]
    private Button extraButton;

    [SerializeField]
    private Button noButton;

    [Tooltip("Màu chữ thường của nội dung.")]
    [SerializeField]
    private Color messageColor = Color.white;

    [Tooltip("Màu chữ cảnh báo (ví dụ trùng phím).")]
    [SerializeField]
    private Color warningColor = new Color(1f, 0.55f, 0.35f, 1f);

    private Action onYes;
    private Action onNo;
    private Action onExtra;

    public bool IsOpen => root && root.activeSelf;

    public string InputText => input ? input.text : string.Empty;

    private bool listenersAdded;

    // Gắn sự kiện nút một lần (prefab hoặc dựng lúc chạy).
    private void EnsureListeners()
    {
        if (listenersAdded)
            return;

        listenersAdded = true;

        if (yesButton)
            yesButton.onClick.AddListener(() => Finish(onYes));

        if (noButton)
            noButton.onClick.AddListener(() => Finish(onNo));

        if (extraButton)
            extraButton.onClick.AddListener(() => Finish(onExtra));
    }

    public void Show(
        string title,
        string message,
        string yesLabel,
        Action yes,
        string noLabel,
        Action no = null,
        string extraLabel = null,
        Action extra = null)
    {
        EnsureListeners();

        titleText.text = title;
        messageText.text = message;
        messageText.color = messageColor;

        onYes = yes;
        onNo = no;
        onExtra = extra;

        SetupButton(yesButton, yesLabel);
        SetupButton(noButton, noLabel);
        SetupButton(extraButton, extraLabel);

        if (input)
            input.gameObject.SetActive(false);

        root.SetActive(true);
        root.transform.SetAsLastSibling();

        if (EventSystem.current)
            EventSystem.current.SetSelectedGameObject(null);
    }

    public void ShowConfirm(
        string title,
        string message,
        string yesLabel,
        Action yes)
    {
        Show(title, message, yesLabel, yes, "Cancel");
    }

    public void ShowTextInput(
        string title,
        string message,
        string defaultValue,
        string yesLabel,
        Action<string> yes)
    {
        Show(
            title,
            message,
            yesLabel,
            () => yes?.Invoke(InputText),
            "Cancel"
        );

        if (!input)
            return;

        input.gameObject.SetActive(true);
        input.text = defaultValue;
        input.ActivateInputField();
        input.Select();
    }

    /// <summary>
    /// Đổi nội dung đang hiện (giữ nguyên các nút).
    /// </summary>
    public void SetMessage(string message, bool warning)
    {
        messageText.text = message;
        messageText.color = warning ? warningColor : messageColor;
    }

    /// <summary>
    /// Esc: hủy hộp thoại (như bấm nút Cancel).
    /// </summary>
    public void Cancel()
    {
        Finish(onNo);
    }

    public void Close()
    {
        if (root)
            root.SetActive(false);

        onYes = null;
        onNo = null;
        onExtra = null;
    }

    private void Finish(Action action)
    {
        Close();
        action?.Invoke();
    }

    private static void SetupButton(Button button, string label)
    {
        if (!button)
            return;

        button.gameObject.SetActive(label != null);

        if (label != null)
            ZimboMenuUIBuilder.SetButtonLabel(button, label);
    }

    // ==================================================
    // DỰNG PREFAB
    // ==================================================

    /// <summary>
    /// Dựng hộp thoại bên trong Canvas cha.
    /// Gọi từ công cụ Editor hoặc khi thiếu prefab.
    /// </summary>
    public static ZimboMenuDialog Build(
        ZimboMenuUIBuilder ui,
        RectTransform canvas)
    {
        GameObject host = new GameObject("Dialog", typeof(RectTransform));
        host.transform.SetParent(canvas, false);
        ZimboMenuUIBuilder.Stretch((RectTransform)host.transform);

        ZimboMenuDialog dialog = host.AddComponent<ZimboMenuDialog>();

        // Lớp chặn click phía sau hộp thoại.
        ui.CreateFullScreenImage(
            (RectTransform)host.transform,
            "Blocker",
            new Color(0f, 0f, 0f, 0.55f)
        );

        RectTransform panel = ui.CreatePanel(
            (RectTransform)host.transform,
            "Panel",
            1060f
        );

        dialog.root = host;
        dialog.titleText = ui.CreateHeader(panel, "Title");

        dialog.messageText = ui.CreateText(
            panel,
            "Message",
            ui.Style.bodyFontSize,
            ui.Style.textColor,
            TextAlignmentOptions.Center,
            90f
        );

        dialog.messageText.name = "Message";

        dialog.input = ui.CreateInputField(
            panel,
            string.Empty,
            TMP_InputField.ContentType.Standard,
            720f
        );

        dialog.input.characterLimit = 32;

        RectTransform row = ui.CreateRow(panel, ui.ButtonHeight);

        dialog.yesButton = ui.CreateButton(row, "Yes", 300f);
        dialog.extraButton = ui.CreateButton(row, "Other", 300f);
        dialog.noButton = ui.CreateButton(row, "Cancel", 300f);

        dialog.messageColor = ui.Style.textColor;
        dialog.warningColor = ui.Style.warningTextColor;

        host.SetActive(false);

        return dialog;
    }
}
