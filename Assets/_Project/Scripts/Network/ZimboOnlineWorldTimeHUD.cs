using System;
using TMPro;
using UnityEngine;

/// <summary>
/// Hiển thị thời gian World do Server đồng bộ.
/// Không tự tính hoặc thay đổi thời gian gameplay.
/// </summary>
[DisallowMultipleComponent]
public sealed class ZimboOnlineWorldTimeHUD : MonoBehaviour
{
    [Header("1. Tham chiếu UI")]

    [Tooltip(
        "TextMeshPro hiển thị ngày và tháng hiện tại.\n" +
        "Ví dụ: 01/01.\n" +
        "Để trống nếu không cần hiển thị."
    )]
    [SerializeField]
    private TMP_Text dateText;

    [Tooltip(
        "TextMeshPro hiển thị giờ World theo định dạng 24 giờ.\n" +
        "Ví dụ: 06:30.\n" +
        "Dữ liệu được lấy trực tiếp từ Server."
    )]
    [SerializeField]
    private TMP_Text timeText;

    [Tooltip(
        "TextMeshPro hiển thị ngày sinh tồn của World.\n" +
        "World bắt đầu từ Day 1 và tăng theo ngày lịch.\n" +
        "Không reset khi Player kết nối lại."
    )]
    [SerializeField]
    private TMP_Text dayText;

    [Tooltip(
        "TextMeshPro hiển thị trạng thái môi trường.\n" +
        "Bao gồm Daytime, Nighttime và Blood Moon.\n" +
        "Để trống nếu không cần hiển thị."
    )]
    [SerializeField]
    private TMP_Text statusText;

    [Header("2. Nội dung hiển thị")]

    [Tooltip(
        "Tiền tố đứng trước số ngày sinh tồn.\n" +
        "Ví dụ: Day 1 hoặc Ngày 1."
    )]
    [SerializeField]
    private string dayPrefix = "Day ";

    [Tooltip("Nội dung hiển thị khi World đang là ban ngày.")]
    [SerializeField]
    private string daytimeLabel = "Daytime";

    [Tooltip("Nội dung hiển thị khi World đang là ban đêm thường.")]
    [SerializeField]
    private string nighttimeLabel = "Nighttime";

    [Tooltip("Nội dung hiển thị trong đêm Blood Moon.")]
    [SerializeField]
    private string bloodMoonLabel = "Blood Moon";

    [Tooltip("Nội dung hiển thị trong đêm Horde.")]
    [SerializeField]
    private string hordeLabel = "Horde Night";

    [Tooltip("Hiện đếm ngược tới đêm Horde sau số ngày, ví dụ: Day 5 · Horde in 2d.")]
    [SerializeField]
    private bool showHordeCountdown = true;

    [Tooltip(
        "Nội dung hiển thị khi Client chưa nhận được " +
        "dữ liệu đồng hồ từ Server."
    )]
    [SerializeField]
    private string waitingLabel = "Synchronizing...";

    [Tooltip(
        "Bật để hiển thị cả năm trong Date Text.\n" +
        "Tắt: dd/MM.\n" +
        "Bật: dd/MM/yyyy."
    )]
    [SerializeField]
    private bool showYear = false;

    [Header("3. Màu sắc")]

    [Tooltip("Màu chữ trạng thái vào ban ngày.")]
    [SerializeField]
    private Color daytimeColor = Color.white;

    [Tooltip("Màu chữ trạng thái vào ban đêm thường.")]
    [SerializeField]
    private Color nighttimeColor =
        new Color(0.45f, 0.65f, 1f, 1f);

    [Tooltip("Màu chữ trạng thái khi Blood Moon đang diễn ra.")]
    [SerializeField]
    private Color bloodMoonColor =
        new Color(1f, 0.2f, 0.2f, 1f);

    [Tooltip("Màu chữ trạng thái khi Horde Night đang diễn ra.")]
    [SerializeField]
    private Color hordeColor =
        new Color(1f, 0.55f, 0.1f, 1f);

    [Tooltip("Màu chữ khi đang chờ đồng bộ từ Server.")]
    [SerializeField]
    private Color waitingColor = Color.gray;

    private static readonly DateTime WorldStartDate =
        new DateTime(2050, 1, 1);

    private ZimboOnlineWorldTime subscribedClock;

    private void OnEnable()
    {
        BindClock();
        RefreshHUD();
    }

    private void Update()
    {
        // Tự tìm lại đồng hồ khi kết nối hoặc reconnect.
        // Không cần gán NetworkObject vào Inspector.
        if (subscribedClock != ZimboOnlineWorldTime.Instance)
        {
            BindClock();
            RefreshHUD();
        }
    }

    private void BindClock()
    {
        UnbindClock();

        subscribedClock = ZimboOnlineWorldTime.Instance;

        if (subscribedClock)
        {
            subscribedClock.ClockSynchronized += RefreshHUD;
        }
    }

    private void UnbindClock()
    {
        if (subscribedClock)
        {
            subscribedClock.ClockSynchronized -= RefreshHUD;
        }

        subscribedClock = null;
    }

    private void RefreshHUD()
    {
        // Không hiển thị thời gian giả khi chưa đồng bộ.
        if (!subscribedClock || !subscribedClock.IsReady)
        {
            SetText(dateText, "--/--");
            SetText(timeText, "--:--");
            SetText(dayText, dayPrefix + "--");
            SetText(statusText, waitingLabel);

            if (statusText)
                statusText.color = waitingColor;

            return;
        }

        DateTime currentTime =
            subscribedClock.CurrentDateTime;

        // Tính số ngày theo ngày lịch World.
        // Ngày đầu tiên là Day 1, không phải Day 0.
        int survivalDay = Math.Max(
            1,
            (currentTime.Date - WorldStartDate).Days + 1
        );

        SetText(
            dateText,
            currentTime.ToString(
                showYear ? "dd/MM/yyyy" : "dd/MM"
            )
        );

        SetText(
            timeText,
            currentTime.ToString("HH:mm")
        );

        SetText(dayText, dayPrefix + survivalDay);

        bool hordeNight = ZimboHordeSchedule.IsHordeNight(currentTime);

        // Đếm ngược Horde đặt thành dòng thứ hai dưới trạng thái
        // (ô Day hẹp, thêm chữ vào đó sẽ xuống dòng đè lên ngày tháng).
        // Chỉ dùng ký tự ASCII vì font pixel không có dấu đặc biệt.
        string hordeLine = string.Empty;

        if (showHordeCountdown && !hordeNight)
        {
            int left = ZimboHordeSchedule.DaysUntilNext(survivalDay);

            if (left == 0)
                hordeLine = "\nHorde tonight!";
            else if (left < int.MaxValue)
                hordeLine = "\nHorde in " + left + "d";
        }

        // Horde > Blood Moon > ngày/đêm thường.
        if (hordeNight)
        {
            SetText(statusText, hordeLabel);

            if (statusText)
                statusText.color = hordeColor;
        }
        else if (subscribedClock.IsBloodMoonNight)
        {
            SetText(statusText, bloodMoonLabel + hordeLine);

            if (statusText)
                statusText.color = bloodMoonColor;
        }
        else if (subscribedClock.IsDaytime)
        {
            SetText(statusText, daytimeLabel + hordeLine);

            if (statusText)
                statusText.color = daytimeColor;
        }
        else
        {
            SetText(statusText, nighttimeLabel + hordeLine);

            if (statusText)
                statusText.color = nighttimeColor;
        }
    }

    private static void SetText(
        TMP_Text target,
        string value)
    {
        // Tránh cập nhật lại TMP khi nội dung không đổi,
        // hạn chế việc dựng lại mesh chữ không cần thiết.
        if (target && target.text != value)
        {
            target.text = value;
        }
    }

    private void OnDisable()
    {
        UnbindClock();
    }
}