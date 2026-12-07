using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;
using UnityEngine.UI;

/// <summary>
/// Màn hình Settings: gán lại phím (GDD Q323–Q328).
///
/// - Bấm ô phím rồi nhấn phím mới. Esc: hủy.
/// - Không cho trùng phím: cảnh báo và chờ phím khác (Q324).
/// - Lưu trên máy, dùng chung mọi World (Q325).
/// - Khôi phục mặc định có xác nhận (Q326, Q328).
/// - Chuột không đổi được (Q327).
///
/// Dùng chung cho Menu chính và Menu Tạm dừng.
/// </summary>
[DisallowMultipleComponent]
public sealed class ZimboKeyBindingPanel : MonoBehaviour
{
    [Serializable]
    private sealed class BindingRow
    {
        public ZimboInputAction action;
        public Button primary;
        public Button secondary;
    }

    [SerializeField]
    private List<BindingRow> rows = new List<BindingRow>();

    [SerializeField]
    private TMP_Text statusText;

    [SerializeField]
    private Button resetButton;

    [SerializeField]
    private Button backButton;

    [Tooltip("Hộp thoại dùng để chờ phím và xác nhận.")]
    [SerializeField]
    private ZimboMenuDialog dialog;

    [Tooltip("Màu ô phím bình thường.")]
    [SerializeField]
    private Color slotColor = Color.white;

    [Tooltip("Màu ô phím đang chờ nhấn phím mới.")]
    [SerializeField]
    private Color listeningColor = new Color(0.85f, 0.72f, 0.3f, 1f);

    [Tooltip("Màu chữ thông báo thường.")]
    [SerializeField]
    private Color noteColor = new Color(0.68f, 0.7f, 0.62f, 1f);

    [Tooltip("Màu chữ cảnh báo.")]
    [SerializeField]
    private Color warningColor = new Color(1f, 0.55f, 0.35f, 1f);

    /// <summary>Người chơi bấm Back (hoặc Esc).</summary>
    public event Action BackRequested;

    private bool initialized;
    private bool listening;
    private ZimboInputAction listenAction;
    private int listenSlot;

    public bool IsOpen => gameObject.activeSelf;

    public bool IsListening => listening;

    public void SetDialog(ZimboMenuDialog value)
    {
        dialog = value;
    }

    private void Initialize()
    {
        if (initialized)
            return;

        initialized = true;

        foreach (BindingRow row in rows)
        {
            ZimboInputAction action = row.action;

            if (row.primary)
                row.primary.onClick.AddListener(() => BeginListening(action, 0));

            if (row.secondary)
                row.secondary.onClick.AddListener(() => BeginListening(action, 1));
        }

        if (resetButton)
            resetButton.onClick.AddListener(OnResetClicked);

        if (backButton)
            backButton.onClick.AddListener(() => BackRequested?.Invoke());

        ZimboInputBindings.BindingsChanged += Refresh;
    }

    private void OnDestroy()
    {
        ZimboInputBindings.BindingsChanged -= Refresh;
    }

    public void Open()
    {
        Initialize();

        gameObject.SetActive(true);

        if (statusText)
            statusText.text = string.Empty;

        Refresh();
    }

    public void Close()
    {
        StopListening();
        gameObject.SetActive(false);
    }

    /// <summary>
    /// Xử lý Esc. Trả về true nếu panel đã dùng phím này.
    /// </summary>
    public bool HandleEscape()
    {
        if (!IsOpen)
            return false;

        if (listening)
        {
            StopListening();
            return true;
        }

        if (dialog && dialog.IsOpen)
        {
            dialog.Cancel();
            return true;
        }

        BackRequested?.Invoke();
        return true;
    }

    private void Update()
    {
        if (listening)
            UpdateListening();
    }

    // ==================================================
    // GÁN PHÍM
    // ==================================================

    private void BeginListening(ZimboInputAction action, int slot)
    {
        listening = true;
        listenAction = action;
        listenSlot = slot;

        if (statusText)
            statusText.text = string.Empty;

        if (dialog)
        {
            dialog.Show(
                "Change Key",
                "Press a new key for \"" +
                ZimboInputBindings.GetActionLabel(action) + "\" (" +
                (slot == 0 ? "primary" : "secondary") + ").\n" +
                "Press Esc to cancel.",
                null,
                null,
                "Cancel",
                StopListening,
                slot > 0 ? "Clear" : null,
                slot > 0 ? (Action)ClearListeningSlot : null
            );
        }

        Refresh();
    }

    private void StopListening()
    {
        if (!listening)
            return;

        listening = false;

        if (dialog && dialog.IsOpen)
            dialog.Close();

        Refresh();
    }

    private void ClearListeningSlot()
    {
        ZimboInputBindings.TryRebind(
            listenAction,
            listenSlot,
            Key.None,
            out _,
            out _
        );

        StopListening();
    }

    private void UpdateListening()
    {
        Keyboard keyboard = Keyboard.current;

        if (keyboard == null)
            return;

        // Esc do Menu gọi HandleEscape xử lý.
        if (keyboard.escapeKey.wasPressedThisFrame)
            return;

        foreach (KeyControl control in keyboard.allKeys)
        {
            if (control == null || !control.wasPressedThisFrame)
                continue;

            Key key = control.keyCode;

            if (!ZimboInputBindings.IsValidKey(key))
                continue;

            ZimboInputAction action = listenAction;

            if (ZimboInputBindings.TryRebind(
                action,
                listenSlot,
                key,
                out ZimboInputAction owner,
                out int ownerSlot))
            {
                StopListening();

                SetStatus(
                    ZimboInputBindings.GetKeyLabel(key) +
                    " is now \"" +
                    ZimboInputBindings.GetActionLabel(action) + "\".",
                    false
                );
            }
            else if (ownerSlot >= 0 && dialog)
            {
                // Q324: không cho trùng phím, cảnh báo và
                // tiếp tục chờ phím khác.
                dialog.SetMessage(
                    ZimboInputBindings.GetKeyLabel(key) +
                    " is already used by \"" +
                    ZimboInputBindings.GetActionLabel(owner) +
                    "\".\nPress a different key (Esc to cancel).",
                    true
                );
            }

            return;
        }
    }

    private void OnResetClicked()
    {
        if (!dialog)
        {
            ZimboInputBindings.ResetAllToDefault();
            return;
        }

        // Q328: xác nhận trước khi khôi phục toàn bộ phím.
        dialog.ShowConfirm(
            "Reset Controls",
            "Reset all keys to their defaults?",
            "Reset",
            () =>
            {
                ZimboInputBindings.ResetAllToDefault();
                SetStatus("All keys were reset to default.", false);
            }
        );
    }

    private void SetStatus(string message, bool warning)
    {
        if (!statusText)
            return;

        statusText.text = message;
        statusText.color = warning ? warningColor : noteColor;
    }

    private void Refresh()
    {
        foreach (BindingRow row in rows)
        {
            RefreshSlot(row.action, 0, row.primary);
            RefreshSlot(row.action, 1, row.secondary);
        }
    }

    private void RefreshSlot(
        ZimboInputAction action,
        int slot,
        Button button)
    {
        if (!button)
            return;

        bool active =
            listening && listenAction == action && listenSlot == slot;

        Key key = ZimboInputBindings.GetKey(action, slot);

        ZimboMenuUIBuilder.SetButtonLabel(
            button,
            active
                ? "..."
                : ZimboInputBindings.GetKeyLabel(key)
        );

        Image image = button.GetComponent<Image>();

        if (image)
            image.color = active ? listeningColor : slotColor;
    }

    // ==================================================
    // DỰNG PREFAB
    // ==================================================

    public static ZimboKeyBindingPanel Build(
        ZimboMenuUIBuilder ui,
        RectTransform canvas)
    {
        RectTransform panel = ui.CreateScreen(
            canvas,
            "Screen_Controls",
            1200f,
            true,
            out GameObject screenRoot
        );

        ZimboKeyBindingPanel component =
            screenRoot.AddComponent<ZimboKeyBindingPanel>();

        ui.CreateHeader(panel, "Controls");

        ui.CreateNote(
            panel,
            "Click a key slot, then press the new key. Mouse buttons " +
            "cannot be changed. Keys are saved on this computer for all worlds.",
            70f
        );

        RectTransform header = ui.CreateRow(panel, 44f);

        ui.CreateText(header, "Action", ui.Style.smallFontSize,
            ui.Style.mutedTextColor, TextAlignmentOptions.MidlineLeft, 44f, 440f);
        ui.CreateText(header, "Primary", ui.Style.smallFontSize,
            ui.Style.mutedTextColor, TextAlignmentOptions.Center, 44f, 280f);
        ui.CreateText(header, "Secondary", ui.Style.smallFontSize,
            ui.Style.mutedTextColor, TextAlignmentOptions.Center, 44f, 280f);

        RectTransform list = ui.CreateScrollList(panel, 420f);

        foreach (ZimboInputAction action in ZimboInputBindings.AllActions)
        {
            RectTransform row = ui.CreateRow(list, 64f);
            row.name = "Row_" + action;

            ui.CreateText(
                row,
                ZimboInputBindings.GetActionLabel(action),
                ui.Style.bodyFontSize,
                ui.Style.textColor,
                TextAlignmentOptions.MidlineLeft,
                64f,
                440f
            );

            component.rows.Add(
                new BindingRow
                {
                    action = action,
                    primary = ui.CreateButton(row, "-", 280f, 60f),
                    secondary = ui.CreateButton(row, "-", 280f, 60f)
                }
            );
        }

        RectTransform buttons = ui.CreateRow(panel, ui.ButtonHeight);

        component.resetButton = ui.CreateButton(buttons, "Reset Defaults", 440f);
        component.backButton = ui.CreateButton(buttons, "Back", 320f);

        component.statusText = ui.CreateNote(panel, string.Empty, 38f);
        component.statusText.name = "Status";

        component.slotColor = ui.Style.buttonColor;
        component.listeningColor = ui.Style.selectedColor;
        component.noteColor = ui.Style.mutedTextColor;
        component.warningColor = ui.Style.warningTextColor;

        screenRoot.SetActive(false);

        return component;
    }
}
