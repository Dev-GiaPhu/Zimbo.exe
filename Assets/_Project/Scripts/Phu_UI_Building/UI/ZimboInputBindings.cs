using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Các hành động gameplay trên bàn phím PC có thể gán lại phím
/// trong Settings (GDD Q323). Nút chuột KHÔNG thuộc danh sách
/// này và luôn giữ mặc định (Q327).
///
/// Không đổi số của giá trị đã có vì được lưu theo tên.
/// </summary>
public enum ZimboInputAction
{
    MoveUp = 0,
    MoveDown = 1,
    MoveLeft = 2,
    MoveRight = 3,
    Interact = 4,
    Reload = 5,
    Inventory = 6,
    DropItem = 7,
    DropStackModifier = 8,
    Hotbar1 = 9,
    Hotbar2 = 10,
    Hotbar3 = 11,
    Hotbar4 = 12,
    Upgrades = 13,
    Crafting = 14,
    BuildMode = 15
}

/// <summary>
/// Bộ gán phím dùng chung cho toàn game.
///
/// - Mỗi hành động có 2 ô phím: Chính và Phụ.
/// - Không cho phép một phím gán cho hai hành động/ô (Q324).
/// - Lưu trên thiết bị bằng PlayerPrefs, dùng chung mọi World (Q325).
/// - Có khôi phục toàn bộ mặc định (Q326, xác nhận ở Menu theo Q328).
///
/// Ngoài ra giữ cờ chặn input gameplay khi Menu/Pause/Settings
/// đang mở. World Online vẫn tiếp tục chạy (GDD JR), chỉ
/// Player trên máy này không nhận lệnh di chuyển/bắn/nhặt.
/// </summary>
public static class ZimboInputBindings
{
    public const int SlotCount = 2;

    private const string PrefKey = "Zimbo.InputBindings.V1";

    [Serializable]
    private sealed class BindingEntry
    {
        public string action;
        public string primary;
        public string secondary;
    }

    [Serializable]
    private sealed class BindingDocument
    {
        public int version = 2;

        public List<BindingEntry> entries =
            new List<BindingEntry>();
    }

    private static readonly ZimboInputAction[] allActions =
        (ZimboInputAction[])Enum.GetValues(typeof(ZimboInputAction));

    private static readonly Dictionary<ZimboInputAction, Key[]> bindings =
        new Dictionary<ZimboInputAction, Key[]>();

    private static bool loaded;

    private static int gameplayBlockCount;

    // Bảng giao diện vẫn cho di chuyển (bảng Admin, chọn thẻ nâng cấp).
    private static int uiBlockCount;

    /// <summary>
    /// Gọi khi bất kỳ phím nào thay đổi (gán lại hoặc khôi phục).
    /// </summary>
    public static event Action BindingsChanged;

    public static IReadOnlyList<ZimboInputAction> AllActions =>
        allActions;

    [RuntimeInitializeOnLoadMethod(
        RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        bindings.Clear();
        loaded = false;
        gameplayBlockCount = 0;
        uiBlockCount = 0;
        BindingsChanged = null;
    }

    // ==================================================
    // CHẶN INPUT GAMEPLAY KHI MENU MỞ
    // ==================================================

    /// <summary>
    /// True khi Menu/Pause/Settings đang mở trên máy này.
    /// </summary>
    public static bool GameplayInputBlocked =>
        gameplayBlockCount > 0 || uiBlockCount > 0;

    /// <summary>
    /// True khi có Menu chặn cả di chuyển. Bảng dùng PushUiBlock
    /// (Admin, chọn thẻ) chặn bắn/phím tắt nhưng vẫn cho đi lại.
    /// </summary>
    public static bool MovementBlocked =>
        gameplayBlockCount > 0;

    /// <summary>Bảng giao diện không khóa di chuyển: chặn bắn và phím tắt, vẫn đi được bằng phím di chuyển.</summary>
    public static void PushUiBlock()
    {
        uiBlockCount++;
    }

    public static void PopUiBlock()
    {
        uiBlockCount = Mathf.Max(0, uiBlockCount - 1);
    }

    public static void PushGameplayBlock()
    {
        gameplayBlockCount++;
    }

    public static void PopGameplayBlock()
    {
        gameplayBlockCount =
            Mathf.Max(0, gameplayBlockCount - 1);
    }

    /// <summary>
    /// Xóa mọi cờ chặn khi đổi Scene (Menu cũ đã bị hủy).
    /// </summary>
    public static void ClearGameplayBlocks()
    {
        gameplayBlockCount = 0;
        uiBlockCount = 0;
    }

    // ==================================================
    // MẶC ĐỊNH
    // ==================================================

    /// <summary>
    /// Phím mặc định giữ đúng điều khiển hiện có của game:
    /// WASD + mũi tên, E tương tác, R nạp đạn, Tab Inventory,
    /// Q thả đồ, Ctrl thả cả Stack, 1–4 và Numpad 1–4 chọn Hotbar.
    /// </summary>
    public static Key GetDefault(
        ZimboInputAction action,
        int slot)
    {
        bool primary = slot == 0;

        switch (action)
        {
            case ZimboInputAction.MoveUp:
                return primary ? Key.W : Key.UpArrow;
            case ZimboInputAction.MoveDown:
                return primary ? Key.S : Key.DownArrow;
            case ZimboInputAction.MoveLeft:
                return primary ? Key.A : Key.LeftArrow;
            case ZimboInputAction.MoveRight:
                return primary ? Key.D : Key.RightArrow;
            case ZimboInputAction.Interact:
                return primary ? Key.E : Key.None;
            case ZimboInputAction.Reload:
                return primary ? Key.R : Key.None;
            case ZimboInputAction.Inventory:
                return primary ? Key.Tab : Key.None;
            case ZimboInputAction.DropItem:
                return primary ? Key.Q : Key.None;
            case ZimboInputAction.DropStackModifier:
                return primary ? Key.LeftCtrl : Key.RightCtrl;
            case ZimboInputAction.Hotbar1:
                return primary ? Key.Digit1 : Key.Numpad1;
            case ZimboInputAction.Hotbar2:
                return primary ? Key.Digit2 : Key.Numpad2;
            case ZimboInputAction.Hotbar3:
                return primary ? Key.Digit3 : Key.Numpad3;
            case ZimboInputAction.Hotbar4:
                return primary ? Key.Digit4 : Key.Numpad4;
            case ZimboInputAction.Upgrades:
                return primary ? Key.U : Key.None;
            case ZimboInputAction.Crafting:
                return primary ? Key.C : Key.None;
            case ZimboInputAction.BuildMode:
                return primary ? Key.B : Key.None;
        }

        return Key.None;
    }

    public static string GetActionLabel(ZimboInputAction action)
    {
        switch (action)
        {
            // Chữ hiển thị trong game dùng tiếng Anh.
            case ZimboInputAction.MoveUp: return "Move Up";
            case ZimboInputAction.MoveDown: return "Move Down";
            case ZimboInputAction.MoveLeft: return "Move Left";
            case ZimboInputAction.MoveRight: return "Move Right";
            case ZimboInputAction.Interact: return "Pick Up / Interact";
            case ZimboInputAction.Reload: return "Reload";
            case ZimboInputAction.Inventory: return "Inventory";
            case ZimboInputAction.DropItem: return "Drop Item";
            case ZimboInputAction.DropStackModifier: return "Drop Whole Stack (Hold)";
            case ZimboInputAction.Hotbar1: return "Hotbar Slot 1";
            case ZimboInputAction.Hotbar2: return "Hotbar Slot 2";
            case ZimboInputAction.Hotbar3: return "Hotbar Slot 3";
            case ZimboInputAction.Hotbar4: return "Hotbar Slot 4";
            case ZimboInputAction.Upgrades: return "Upgrade Cards";
            case ZimboInputAction.Crafting: return "Crafting";
            case ZimboInputAction.BuildMode: return "Build Mode";
        }

        return action.ToString();
    }

    public static string GetKeyLabel(Key key)
    {
        if (key == Key.None)
            return "-";

        Keyboard keyboard = Keyboard.current;

        if (keyboard != null)
        {
            string display = keyboard[key].displayName;

            if (!string.IsNullOrWhiteSpace(display))
                return display;
        }

        return key.ToString();
    }

    // ==================================================
    // ĐỌC TRẠNG THÁI PHÍM
    // ==================================================

    public static Key GetKey(
        ZimboInputAction action,
        int slot)
    {
        EnsureLoaded();

        if (slot < 0 || slot >= SlotCount)
            return Key.None;

        return bindings.TryGetValue(action, out Key[] keys)
            ? keys[slot]
            : Key.None;
    }

    /// <summary>
    /// Đang giữ một trong các phím của hành động.
    /// Không kiểm tra cờ chặn gameplay; nơi gọi tự quyết định.
    /// </summary>
    public static bool IsPressed(ZimboInputAction action)
    {
        Keyboard keyboard = Keyboard.current;

        if (keyboard == null)
            return false;

        EnsureLoaded();

        if (!bindings.TryGetValue(action, out Key[] keys))
            return false;

        foreach (Key key in keys)
        {
            if (IsValidKey(key) && keyboard[key].isPressed)
                return true;
        }

        return false;
    }

    public static bool WasPressedThisFrame(ZimboInputAction action)
    {
        Keyboard keyboard = Keyboard.current;

        if (keyboard == null)
            return false;

        EnsureLoaded();

        if (!bindings.TryGetValue(action, out Key[] keys))
            return false;

        foreach (Key key in keys)
        {
            if (IsValidKey(key) &&
                keyboard[key].wasPressedThisFrame)
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>
    /// Phím gameplay hợp lệ: có trên bàn phím, không phải
    /// Esc (dành cho Pause/Menu).
    /// </summary>
    public static bool IsValidKey(Key key)
    {
        return key != Key.None &&
               key != Key.Escape &&
               Enum.IsDefined(typeof(Key), key);
    }

    // ==================================================
    // GÁN LẠI PHÍM
    // ==================================================

    /// <summary>
    /// Gán phím mới. Trả về false và hành động/ô đang dùng
    /// phím đó nếu bị trùng (Q324: không cho trùng, yêu cầu
    /// chọn phím khác). Key.None để xóa ô phím Phụ.
    /// </summary>
    public static bool TryRebind(
        ZimboInputAction action,
        int slot,
        Key key,
        out ZimboInputAction conflictAction,
        out int conflictSlot)
    {
        EnsureLoaded();

        conflictAction = action;
        conflictSlot = -1;

        if (slot < 0 || slot >= SlotCount)
            return false;

        if (key != Key.None && !IsValidKey(key))
            return false;

        // Ô Chính luôn phải có phím để hành động dùng được.
        if (key == Key.None && slot == 0)
            return false;

        if (key != Key.None &&
            TryFindKeyOwner(
                key,
                out conflictAction,
                out conflictSlot) &&
            !(conflictAction == action && conflictSlot == slot))
        {
            return false;
        }

        conflictSlot = -1;

        bindings[action][slot] = key;

        Save();

        BindingsChanged?.Invoke();

        return true;
    }

    public static bool TryFindKeyOwner(
        Key key,
        out ZimboInputAction owner,
        out int slot)
    {
        EnsureLoaded();

        foreach (ZimboInputAction action in allActions)
        {
            Key[] keys = bindings[action];

            for (int i = 0; i < keys.Length; i++)
            {
                if (keys[i] == key)
                {
                    owner = action;
                    slot = i;
                    return true;
                }
            }
        }

        owner = default;
        slot = -1;
        return false;
    }

    /// <summary>
    /// Khôi phục toàn bộ phím mặc định (Q326).
    /// Menu hỏi xác nhận trước khi gọi (Q328).
    /// </summary>
    public static void ResetAllToDefault()
    {
        bindings.Clear();

        foreach (ZimboInputAction action in allActions)
            bindings[action] = CreateDefaults(action);

        loaded = true;

        Save();

        BindingsChanged?.Invoke();
    }

    // ==================================================
    // LƯU / ĐỌC
    // ==================================================

    private static Key[] CreateDefaults(ZimboInputAction action)
    {
        Key[] keys = new Key[SlotCount];

        for (int i = 0; i < SlotCount; i++)
            keys[i] = GetDefault(action, i);

        return keys;
    }

    private static void EnsureLoaded()
    {
        if (loaded)
            return;

        loaded = true;

        bindings.Clear();

        foreach (ZimboInputAction action in allActions)
            bindings[action] = CreateDefaults(action);

        string json = PlayerPrefs.GetString(PrefKey, string.Empty);

        if (string.IsNullOrWhiteSpace(json))
            return;

        BindingDocument document;

        try
        {
            document = JsonUtility.FromJson<BindingDocument>(json);
        }
        catch (Exception exception)
        {
            Debug.LogWarning(
                "[Zimbo Input] Không đọc được phím đã lưu, " +
                "dùng mặc định.\n" + exception.Message
            );

            return;
        }

        if (document == null ||
            document.version < 1 ||
            document.entries == null)
        {
            return;
        }

        Dictionary<ZimboInputAction, Key[]> candidate =
            new Dictionary<ZimboInputAction, Key[]>();

        foreach (ZimboInputAction action in allActions)
            candidate[action] = CreateDefaults(action);

        foreach (BindingEntry entry in document.entries)
        {
            if (entry == null ||
                !Enum.TryParse(entry.action, out ZimboInputAction action) ||
                !candidate.ContainsKey(action))
            {
                continue;
            }

            candidate[action][0] = ParseKey(entry.primary, candidate[action][0]);
            candidate[action][1] = ParseKey(entry.secondary, candidate[action][1]);

            if (candidate[action][0] == Key.None)
                candidate[action][0] = GetDefault(action, 0);
        }

        // Bản lưu cũ (v1) dùng F để tương tác: chuyển một lần sang E
        // nếu E chưa bị hành động khác chiếm.
        if (document.version < 2 &&
            candidate.TryGetValue(ZimboInputAction.Interact, out Key[] interact) &&
            interact[0] == Key.F)
        {
            bool eTaken = false;

            foreach (var pair in candidate)
            {
                if (pair.Key == ZimboInputAction.Interact)
                    continue;

                foreach (Key key in pair.Value)
                    eTaken |= key == Key.E;
            }

            if (!eTaken)
                interact[0] = Key.E;
        }

        // Dữ liệu lưu bị trùng (sửa tay hoặc lỗi): giữ mặc định
        // để không có hai hành động dùng chung một phím.
        HashSet<Key> used = new HashSet<Key>();

        foreach (var pair in candidate)
        {
            foreach (Key key in pair.Value)
            {
                if (key == Key.None)
                    continue;

                if (!used.Add(key))
                {
                    Debug.LogWarning(
                        "[Zimbo Input] Phím đã lưu bị trùng, " +
                        "khôi phục mặc định."
                    );

                    return;
                }
            }
        }

        foreach (var pair in candidate)
            bindings[pair.Key] = pair.Value;
    }

    private static Key ParseKey(string value, Key fallback)
    {
        if (string.IsNullOrEmpty(value))
            return fallback;

        if (value == "None")
            return Key.None;

        return Enum.TryParse(value, out Key key) && IsValidKey(key)
            ? key
            : fallback;
    }

    private static void Save()
    {
        BindingDocument document = new BindingDocument();

        foreach (ZimboInputAction action in allActions)
        {
            Key[] keys = bindings[action];

            document.entries.Add(
                new BindingEntry
                {
                    action = action.ToString(),
                    primary = keys[0].ToString(),
                    secondary = keys[1].ToString()
                }
            );
        }

        PlayerPrefs.SetString(
            PrefKey,
            JsonUtility.ToJson(document)
        );

        PlayerPrefs.Save();
    }
}
