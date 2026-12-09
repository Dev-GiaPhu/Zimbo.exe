using System;
using UnityEngine;

/// <summary>
/// Phân loại tiếng động gameplay mà AI Zimbo có thể nghe.
/// Đây là tín hiệu logic, không phải AudioClip phát cho người chơi.
/// Mỗi nguồn phát tự cung cấp bán kính nghe riêng theo Q430.
/// </summary>
public enum ZimboNoiseKind
{
    Gunshot,
    Melee,
    Footstep,
    // Horde Night: tiếng ồn kéo Zimbo về căn cứ (do ZimboHordeDirector phát).
    Horde
}

/// <summary>
/// Dữ liệu của một tiếng động tại đúng thời điểm phát ra.
/// Không lưu hoặc cập nhật theo vị trí Player ở những frame sau.
/// </summary>
public struct ZimboNoiseSignal
{
    public Vector3 position;
    public float radius;
    public ZimboNoiseKind kind;
    public Transform source;
}

/// <summary>
/// Cảnh báo do một Zimbo trực tiếp phát hiện Player gửi tới Zimbo ở gần.
/// Người nhận chỉ nhận vùng nghi ngờ rộng, không nhận tọa độ chính xác.
/// </summary>
public struct ZimboDirectAlert
{
    public ZimboEnemyMovement sender;
    public Vector3 senderPosition;
    public Vector3 reportedPosition;
    public float radius;
}

/// <summary>
/// Kênh sự kiện tĩnh để Player phát tiếng động và Zimbo đang hoạt động tiếp nhận.
/// Không phải MonoBehaviour, không cần GameObject hoặc component riêng trong Scene.
/// Không lưu tín hiệu, không relay cảnh báo và không mô phỏng Chunk Unload.
/// Mỗi Zimbo tự đăng ký/hủy đăng ký trong OnEnable/OnDisable.
/// </summary>
public static class ZimboWorldNoiseSignals
{
    /// <summary>Phát khi Player hoặc nguồn khác tạo một tiếng động gameplay.</summary>
    public static event Action<ZimboNoiseSignal> NoiseEmitted;

    /// <summary>Phát khi Zimbo trực tiếp phát hiện Player và cảnh báo đồng loại gần nó.</summary>
    public static event Action<ZimboDirectAlert> DirectAlertRaised;

    /// <summary>
    /// Đăng một tiếng động tại vị trí phát sinh.
    /// Bán kính là đơn vị World; phải hữu hạn và lớn hơn 0.
    /// Vật cản không được kiểm tra vì Q431 xác nhận âm thanh không bị chặn.
    /// source chỉ giúp AI phân biệt tín hiệu do Player phát ra; không dùng source.position làm đích điều tra.
    /// </summary>
    public static void EmitNoise(
        Vector3 position,
        float radius,
        ZimboNoiseKind kind,
        Transform source = null)
    {
        if (radius <= 0f || float.IsNaN(radius) || float.IsInfinity(radius))
            return;

        NoiseEmitted?.Invoke(new ZimboNoiseSignal
        {
            position = position,
            radius = radius,
            kind = kind,
            source = source
        });
    }

    /// <summary>
    /// Gửi một cảnh báo AI từ cá thể trực tiếp phát hiện Player bằng cảm biến hợp lệ.
    /// Chỉ cá thể phát hiện trực tiếp được gọi; callback người nhận không relay.
    /// reportedPosition là vị trí cuối nhìn thấy hoặc vị trí nguồn tiếng khi phát hiện bằng thính giác;
    /// mỗi người nhận tự tạo vùng nghi ngờ rộng, không sử dụng nó làm mục tiêu chính xác.
    /// </summary>
    public static void EmitDirectAlert(
        ZimboEnemyMovement sender,
        Vector3 senderPosition,
        Vector3 reportedPosition,
        float radius)
    {
        if (!sender || radius <= 0f ||
            float.IsNaN(radius) || float.IsInfinity(radius))
        {
            return;
        }

        DirectAlertRaised?.Invoke(new ZimboDirectAlert
        {
            sender = sender,
            senderPosition = senderPosition,
            reportedPosition = reportedPosition,
            radius = radius
        });
    }
}