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

    [Tooltip("TextMeshPro riêng hiển thị tọa độ X/Z. Không dùng chung với Date, Time hoặc Day.")]
    [SerializeField]
    private TMP_Text coordinateText;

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

    [Tooltip("Màu chữ khi đang chờ đồng bộ từ Server.")]
    [SerializeField]
    private Color waitingColor = Color.gray;

    private static readonly DateTime WorldStartDate =
        new DateTime(2050, 1, 1);

    private ZimboOnlineWorldTime subscribedClock;
    private Transform localPlayer;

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

        RefreshCoordinates();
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

            RefreshCoordinates();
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
        RefreshCoordinates();

        // Blood Moon được ưu tiên hiển thị hơn
        // trạng thái ban đêm thông thường.
        if (subscribedClock.IsBloodMoonNight)
        {
            SetText(statusText, bloodMoonLabel);

            if (statusText)
                statusText.color = bloodMoonColor;
        }
        else if (subscribedClock.IsDaytime)
        {
            SetText(statusText, daytimeLabel);

            if (statusText)
                statusText.color = daytimeColor;
        }
        else
        {
            SetText(statusText, nighttimeLabel);

            if (statusText)
                statusText.color = nighttimeColor;
        }
    }

    // Cache tọa độ đã hiển thị: chỉ ghép chuỗi khi số đổi.
    private int shownCoordX = int.MinValue;
    private int shownCoordZ = int.MinValue;
    private bool shownNoCoordinates;
    private TMP_Text shownCoordTarget;

    // Tọa độ có TextMeshPro riêng; không sửa text ngày hoặc thời gian.
    private void RefreshCoordinates()
    {
        if (!localPlayer)
        {
            ZimboOnlinePlayerProgression online =
                ZimboOnlinePlayerProgression.Local;
            ZimboPlayerMovement offline =
                online ? null : FindFirstObjectByType<ZimboPlayerMovement>();

            localPlayer = online
                ? online.transform
                : offline ? offline.transform : null;
        }

        if (!coordinateText)
            return;

        if (shownCoordTarget != coordinateText)
        {
            shownCoordTarget = coordinateText;
            shownCoordX = int.MinValue;
            shownCoordZ = int.MinValue;
            shownNoCoordinates = false;
        }

        if (localPlayer)
        {
            Vector3 p = localPlayer.position;
            int x = Mathf.RoundToInt(p.x);
            int z = Mathf.RoundToInt(p.z);

            if (x != shownCoordX || z != shownCoordZ || shownNoCoordinates)
            {
                shownCoordX = x;
                shownCoordZ = z;
                shownNoCoordinates = false;
                SetText(coordinateText, "X " + x + "   Z " + z);
            }
        }
        else if (!shownNoCoordinates)
        {
            shownNoCoordinates = true;
            SetText(coordinateText, "X --   Z --");
        }
    }

#if UNITY_EDITOR
    /// <summary>Bind the already authored Scene label so gameplay never searches or creates UI by name.</summary>
    public bool BindCoordinateTextInSceneEditor(TMP_Text target)
    {
        if (coordinateText || !target)
            return false;

        coordinateText = target;
        UnityEditor.EditorUtility.SetDirty(this);
        return true;
    }
#endif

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
