using System;

/// <summary>
/// Chỉ một bảng giao diện lớn mở tại một thời điểm (túi đồ, chế tạo,
/// máy bán hàng, chế độ xây...). Bảng mới mở thì bảng cũ tự đóng,
/// không còn chồng lên nhau.
/// </summary>
public static class ZimboPanelGroup
{
    private static object current;
    private static Action closeCurrent;

    /// <summary>Gọi khi một bảng vừa mở. Bảng đang mở trước đó (nếu khác) sẽ bị đóng.</summary>
    public static void Opened(object owner, Action close)
    {
        if (owner == null)
            return;

        if (current != null && !ReferenceEquals(current, owner))
        {
            Action previous = closeCurrent;
            current = null;
            closeCurrent = null;
            previous?.Invoke();
        }

        current = owner;
        closeCurrent = close;
    }

    /// <summary>Gọi khi bảng tự đóng.</summary>
    public static void Closed(object owner)
    {
        if (ReferenceEquals(current, owner))
        {
            current = null;
            closeCurrent = null;
        }
    }

    /// <summary>Đóng bảng đang mở (ví dụ khi mở menu tạm dừng).</summary>
    public static void CloseCurrent()
    {
        Action close = closeCurrent;
        current = null;
        closeCurrent = null;
        close?.Invoke();
    }
}
