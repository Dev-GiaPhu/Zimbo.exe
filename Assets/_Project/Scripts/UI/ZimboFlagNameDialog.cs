using System;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

/// <summary>
/// Bảng đặt tên cờ đánh dấu, hiện khi người chơi cắm cờ.
/// Tên cần ít nhất 1 ký tự; tên hiện trên mũi tên chỉ đường tới cờ.
/// Đặt sẵn trong Canvas của Scene: Tools/Zimbo/HUD/Thêm HUD còn thiếu vào Scene.
/// </summary>
public sealed class ZimboFlagNameDialog : MonoBehaviour
{
    public const int MaxNameLength = 24;

    [Tooltip("Khung bảng (ẩn/hiện cả bảng).")]
    [SerializeField] private CanvasGroup panel;
    [Tooltip("Ô nhập tên cờ.")]
    [SerializeField] private TMP_InputField nameField;
    [Tooltip("Nút xác nhận đặt cờ.")]
    [SerializeField] private Button confirmButton;
    [Tooltip("Nút hủy.")]
    [SerializeField] private Button cancelButton;
    [Tooltip("Dòng báo lỗi (ví dụ: chưa nhập tên).")]
    [SerializeField] private TMP_Text errorText;

    public static ZimboFlagNameDialog Instance { get; private set; }
    public static bool IsOpen => Instance && Instance.open;
    public static bool BlocksPause => Instance && (Instance.open || Instance.closedFrame == Time.frameCount);

    private Action<string> onConfirm;
    private bool open;
    private int closedFrame = -1;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        Instance = null;
    }

    private void Awake()
    {
        Instance = this;

        if (confirmButton)
            confirmButton.onClick.AddListener(Confirm);
        if (cancelButton)
            cancelButton.onClick.AddListener(Cancel);
        if (nameField)
        {
            nameField.characterLimit = MaxNameLength;
            nameField.onSubmit.AddListener(_ => Confirm());
        }

        SetVisible(false);
    }

    private void OnDestroy()
    {
        if (open)
            ZimboInputBindings.PopGameplayBlock();
        if (Instance == this)
            Instance = null;
    }

    /// <summary>Mở bảng; trả về false nếu Scene chưa có bảng.</summary>
    public static bool Open(Action<string> confirm)
    {
        if (!Instance || Instance.open)
            return Instance;

        Instance.onConfirm = confirm;
        Instance.open = true;
        ZimboInputBindings.PushGameplayBlock();
        Instance.SetVisible(true);

        if (Instance.errorText)
            Instance.errorText.text = string.Empty;
        if (Instance.nameField)
        {
            Instance.nameField.text = string.Empty;
            Instance.nameField.ActivateInputField();
        }

        return true;
    }

    /// <summary>Làm sạch tên cờ (dùng chung Client và Server).</summary>
    public static string CleanName(string value)
    {
        value = (value ?? string.Empty).Replace("<", string.Empty).Replace(">", string.Empty).Trim();
        return value.Length > MaxNameLength ? value.Substring(0, MaxNameLength) : value;
    }

    private void Update()
    {
        if (open && Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
            Cancel();
    }

    private void Confirm()
    {
        if (!open)
            return;

        string name = CleanName(nameField ? nameField.text : string.Empty);

        if (name.Length == 0)
        {
            if (errorText)
                errorText.text = "Enter at least 1 character";
            if (nameField)
                nameField.ActivateInputField();
            return;
        }

        Action<string> callback = onConfirm;
        Close();
        callback?.Invoke(name);
    }

    private void Cancel()
    {
        if (open)
            Close();
    }

    private void Close()
    {
        open = false;
        onConfirm = null;
        closedFrame = Time.frameCount;
        ZimboInputBindings.PopGameplayBlock();
        SetVisible(false);
    }

    private void SetVisible(bool visible)
    {
        if (!panel)
            return;

        panel.alpha = visible ? 1f : 0f;
        panel.blocksRaycasts = visible;
        panel.interactable = visible;
    }

#if UNITY_EDITOR
    /// <summary>Editor: dựng mặc định trong Canvas của Scene (gọi từ công cụ HUD).</summary>
    public static ZimboFlagNameDialog Build(ZimboMenuUIBuilder ui, RectTransform canvas)
    {
        GameObject layer = new GameObject("FlagNameDialog", typeof(RectTransform), typeof(Canvas), typeof(GraphicRaycaster));
        layer.transform.SetParent(canvas, false);
        RectTransform layerRect = (RectTransform)layer.transform;
        ZimboMenuUIBuilder.Stretch(layerRect);
        Canvas layerCanvas = layer.GetComponent<Canvas>();
        layerCanvas.overrideSorting = true;
        layerCanvas.sortingOrder = 45;

        ZimboFlagNameDialog view = layer.AddComponent<ZimboFlagNameDialog>();

        RectTransform panelRect = ui.CreatePanel(layerRect, "Panel", 620f);
        view.panel = panelRect.gameObject.AddComponent<CanvasGroup>();

        ui.CreateTitle(panelRect, "NAME YOUR FLAG");
        ui.CreateNote(panelRect, "The name shows on the arrow that points to this flag.", 40f);
        view.nameField = ui.CreateInputField(panelRect, string.Empty, TMP_InputField.ContentType.Standard, 500f, "Home");
        view.errorText = ui.CreateNote(panelRect, string.Empty, 32f, true);

        RectTransform row = ui.CreateRow(panelRect, ui.Style.buttonHeight);
        view.confirmButton = ui.CreateButton(row, "Place", 220f);
        view.cancelButton = ui.CreateButton(row, "Cancel", 220f);

        view.panel.alpha = 0f;
        view.panel.blocksRaycasts = false;
        view.panel.interactable = false;
        return view;
    }
#endif
}
