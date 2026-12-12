using System.Text;
using UnityEngine;

/// <summary>
/// Thiết lập người chơi lưu trên máy này (PlayerPrefs):
/// tên người chơi, lựa chọn mở World cho Internet, thông
/// tin kết nối lần trước.
///
/// Tên người chơi cũng là hồ sơ (profile) lưu túi đồ trên
/// Server, nên chỉ gồm chữ cái tiếng Anh, số, '-' và '_'.
/// </summary>
public static class ZimboPlayerSettings
{
    public const int MinNameLength = 3;
    public const int MaxNameLength = 16;

    private const string NameKey = "Zimbo.Player.Name";
    private const string AllowOnlineKey = "Zimbo.Menu.AllowOnline";
    private const string JoinCodeKey = "Zimbo.Menu.JoinCode";
    private const string AddressKey = "Zimbo.Menu.Address";
    private const string PortKey = "Zimbo.Menu.Port";

    /// <summary>Tên hiển thị của người chơi.</summary>
    public static string PlayerName
    {
        get
        {
            string name = Sanitize(PlayerPrefs.GetString(NameKey, string.Empty));

            if (name.Length >= MinNameLength)
                return name;

            // Lần đầu chơi: tạo tên mặc định Player1234.
            name = "Player" + Random.Range(1000, 10000);

            PlayerPrefs.SetString(NameKey, name);
            PlayerPrefs.Save();

            return name;
        }
    }

    /// <summary>
    /// Hồ sơ gửi lên Server (tên người chơi). Trong Editor
    /// bản sao (ParrelSync, Multiplayer Play Mode) được thêm
    /// hậu tố riêng để hai cửa sổ trên cùng máy không dùng
    /// chung túi đồ.
    /// </summary>
    public static string Profile => PlayerName + EditorCloneSuffix();

    /// <summary>
    /// Hậu tố định danh máy này (bản sao Editor có hậu tố riêng).
    /// Mã người chơi gắn với máy, không gắn với tên: đổi tên chỉ đổi tên hiển thị.
    /// </summary>
    public static string IdentitySuffix => EditorCloneSuffix();

    /// <summary>Mở World cho bạn bè qua Internet (Join Code).</summary>
    public static bool AllowOnline
    {
        get => PlayerPrefs.GetInt(AllowOnlineKey, 1) == 1;
        set
        {
            PlayerPrefs.SetInt(AllowOnlineKey, value ? 1 : 0);
            PlayerPrefs.Save();
        }
    }

    public static string LastJoinCode
    {
        get => PlayerPrefs.GetString(JoinCodeKey, string.Empty);
        set => SaveString(JoinCodeKey, value);
    }

    public static string LastAddress
    {
        get => PlayerPrefs.GetString(AddressKey, "127.0.0.1");
        set => SaveString(AddressKey, value);
    }

    public static string LastPort
    {
        get => PlayerPrefs.GetString(PortKey, "7777");
        set => SaveString(PortKey, value);
    }

    /// <summary>
    /// Đổi tên người chơi. Trả về thông báo lỗi tiếng Anh
    /// (hiện trên Menu) hoặc chuỗi rỗng nếu thành công.
    /// </summary>
    public static string TrySetPlayerName(string value)
    {
        string name = Sanitize(value);

        if (name.Length < MinNameLength)
        {
            return "Name must have " + MinNameLength + "-" + MaxNameLength +
                   " letters or numbers.";
        }

        PlayerPrefs.SetString(NameKey, name);
        PlayerPrefs.Save();

        return string.Empty;
    }

    /// <summary>
    /// Giữ lại chữ cái A-Z, số, '-' và '_'; khoảng trắng
    /// thành '_'; cắt tối đa MaxNameLength ký tự.
    /// </summary>
    public static string Sanitize(string value)
    {
        if (string.IsNullOrEmpty(value))
            return string.Empty;

        StringBuilder builder = new StringBuilder(MaxNameLength);

        foreach (char raw in value.Trim())
        {
            char c = raw == ' ' ? '_' : raw;

            bool allowed =
                (c >= 'a' && c <= 'z') ||
                (c >= 'A' && c <= 'Z') ||
                (c >= '0' && c <= '9') ||
                c == '-' ||
                c == '_';

            if (!allowed)
                continue;

            builder.Append(c);

            if (builder.Length >= MaxNameLength)
                break;
        }

        return builder.ToString();
    }

    private static string EditorCloneSuffix()
    {
#if UNITY_EDITOR
        return EditorCloneSuffixForPath(Application.dataPath);
#else
        return string.Empty;
#endif
    }

#if UNITY_EDITOR
    private static string EditorCloneSuffixForPath(string dataPath)
    {
        string path = (dataPath ?? string.Empty).Replace('\\', '/');

        bool isClone = path.Contains("_clone") || path.Contains("/Library/VP/");

        if (!isClone)
            return string.Empty;

        // Băm đường dẫn: mỗi bản sao một hậu tố cố định.
        uint hash = 2166136261;

        foreach (char c in path)
            hash = (hash ^ c) * 16777619;

        return "-" + (hash % 0xFFFFFF).ToString("x6");
    }
#endif

    private static void SaveString(string key, string value)
    {
        PlayerPrefs.SetString(key, value ?? string.Empty);
        PlayerPrefs.Save();
    }
}
