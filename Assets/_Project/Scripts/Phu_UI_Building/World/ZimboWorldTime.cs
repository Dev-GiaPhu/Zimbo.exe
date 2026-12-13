
using System;
using System.Globalization;
using UnityEngine;

[Serializable]
public class ZimboWorldTimeState
{
    public int version = 1;
    public long worldTicks;

    public int moonYear;
    public int moonMonth;
    public int moonDay;
}

/// <summary>
/// Đồng hồ World của Zimbo.exe.
///
/// Dùng lịch Gregorian đầy đủ.
/// World mới bắt đầu lúc 06:00 ngày 01/01/2050.
/// 24 giờ World mặc định bằng 15 phút thực.
///
/// Script chỉ quản lý thời gian và sự kiện.
/// Không trực tiếp thay đổi ánh sáng, Spawn hoặc buff Zimbo.
/// </summary>
[DefaultExecutionOrder(-9000)]
[DisallowMultipleComponent]
public class ZimboWorldTime :
    MonoBehaviour,
    IZimboWorldSaveParticipant
{
    public static ZimboWorldTime Instance
    {
        get;
        private set;
    }

    private static readonly DateTime StartDate =
        new DateTime(
            2050, 1, 1,
            6, 0, 0,
            DateTimeKind.Unspecified
        );

    [Header("1. Tốc độ World")]

    [Tooltip(
        "Thời gian thực cần để đồng hồ World chạy đủ 24 giờ.\n" +
        "Đơn vị: phút thực.\n" +
        "Theo GDD: mặc định 15 phút.\n" +
        "Giảm số này: World chạy nhanh hơn.\n" +
        "Tăng số này: World chạy chậm hơn.\n" +
        "Phải lớn hơn 0.\n" +
        "Thời gian dừng khi Time.timeScale = 0."
    )]
    [SerializeField]
    private float realMinutesPerWorldDay = 11f;

    [Header("2. Ngày và đêm")]

    [Tooltip(
        "Giờ bắt đầu ban ngày.\n" +
        "Theo GDD: 05:00.\n" +
        "Giá trị nguyên 0–23.\n" +
        "Cần nhỏ hơn giờ bắt đầu ban đêm.\n" +
        "Mốc này không thay đổi theo mùa."
    )]
    [SerializeField]
    private int dayStartHour = 5;

    [Tooltip(
        "Giờ bắt đầu ban đêm.\n" +
        "Theo GDD: 19:00.\n" +
        "Giá trị nguyên 0–23.\n" +
        "Đêm kéo dài tới giờ bắt đầu ban ngày hôm sau.\n" +
        "Blood Moon bắt đầu tại mốc giờ này."
    )]
    [SerializeField]
    private int nightStartHour = 19;

    [Header("3. Debug")]

    [Tooltip(
        "Bật để hiện log khi đổi ngày, " +
        "bắt đầu ban đêm hoặc Blood Moon.\n" +
        "Không ghi log mỗi frame.\n" +
        "Có thể tắt khi không cần theo dõi."
    )]
    [SerializeField]
    private bool logWorldEvents = false;

    private DateTime currentTime;

    // Phần lẻ tick chưa đủ một tick được giữ lại
    // để đồng hồ không bị mất độ chính xác.
    private double fractionalTicks;

    private int selectedMoonYear;
    private int selectedMoonMonth;
    private int selectedMoonDay;

    private bool initialized;
    private bool sleepTimeLapseActive;

    public string SaveKey => "core.world-time";

    public bool IsInitialized => initialized;

    public DateTime CurrentDateTime => currentTime;

    public int Year => currentTime.Year;
    public int Month => currentTime.Month;
    public int Day => currentTime.Day;

    public int Hour => currentTime.Hour;
    public int Minute => currentTime.Minute;

    public int BloodMoonDay => selectedMoonDay;

    public bool IsDaytime =>
        initialized && EvaluateDaytime(currentTime);

    public bool IsNighttime =>
        initialized && !EvaluateDaytime(currentTime);

    public bool IsBloodMoonNight =>
        initialized && EvaluateBloodMoon(currentTime);

    public string FormattedTime =>
        initialized
            ? currentTime.ToString(
                "dd/MM/yyyy HH:mm",
                CultureInfo.InvariantCulture
            )
            : "--/--/---- --:--";

    public double TotalWorldSeconds =>
        initialized
            ? (currentTime - StartDate).TotalSeconds
            : 0d;

    /// <summary>
    /// Khi đồng hồ qua mốc phút World mới.
    /// </summary>
    public event Action<DateTime> MinuteChanged;

    /// <summary>
    /// Khi World đổi ngày.
    /// </summary>
    public event Action<DateTime> DateChanged;

    /// <summary>
    /// true: bắt đầu ban ngày.
    /// false: bắt đầu ban đêm.
    /// </summary>
    public event Action<bool> DaytimeChanged;

    /// <summary>
    /// true: Blood Moon bắt đầu.
    /// false: Blood Moon kết thúc.
    /// </summary>
    public event Action<bool> BloodMoonChanged;

    /// <summary>
    /// Lượng giây World đã tiến triển trong frame.
    /// Những hệ thống mô phỏng có thể dùng sự kiện này.
    /// </summary>
    public event Action<double> WorldSecondsAdvanced;

    private void OnEnable()
    {
        if (Instance != null && Instance != this)
        {
            Debug.LogError(
                "[Zimbo Time] Đồng hồ World bị trùng.",
                this
            );

            enabled = false;
            return;
        }

        Instance = this;

        ZimboWorldSaveSystem save =
            ZimboWorldSaveSystem.Instance;

        if (save != null && save.IsReady)
            save.Register(this);
    }

    private void Start()
    {
        // Không tự chạy trên đồng hồ giả nếu World Save lỗi.
        if (ZimboWorldSaveSystem.Instance == null ||
            !ZimboWorldSaveSystem.Instance.IsReady ||
            !initialized)
        {
            Debug.LogError(
                "[Zimbo Time] Chưa có World Save hợp lệ.",
                this
            );

            enabled = false;
            return;
        }

        if (!ValidateConfiguration())
        {
            enabled = false;
            return;
        }

        if (logWorldEvents)
        {
            Debug.Log(
                "[Zimbo Time] " + FormattedTime +
                " | Blood Moon ngày " + BloodMoonDay
            );
        }
    }

    private bool ValidateConfiguration()
    {
        if (realMinutesPerWorldDay <= 0f ||
            float.IsNaN(realMinutesPerWorldDay) ||
            float.IsInfinity(realMinutesPerWorldDay))
        {
            Debug.LogError(
                "[Zimbo Time] Real Minutes Per World Day " +
                "phải là số dương hữu hạn.",
                this
            );
            return false;
        }

        if (dayStartHour < 0 ||
            dayStartHour > 23 ||
            nightStartHour < 0 ||
            nightStartHour > 23 ||
            dayStartHour >= nightStartHour)
        {
            Debug.LogError(
                "[Zimbo Time] Giờ sáng/tối không hợp lệ.",
                this
            );
            return false;
        }

        return true;
    }

    private void Update()
    {
        if (!initialized || sleepTimeLapseActive)
            return;

        if (Time.deltaTime <= 0f)
            return;

        if (realMinutesPerWorldDay <= 0f)
            return;

        // 86400 giây trong 24 giờ World.
        // 15 phút thực = 900 giây thực.
        // Hệ số World Time bằng 86400 / 900 = 96.
        double speed =
            86400d / (realMinutesPerWorldDay * 60d) *
            Math.Max(0d, AdminTimeScale);

        if (double.IsNaN(speed) ||
            double.IsInfinity(speed) ||
            speed <= 0d)
        {
            return;
        }

        AdvanceWorldSeconds(
            Time.deltaTime * speed
        );
    }

    private void AdvanceWorldSeconds(double seconds)
    {
        if (!initialized ||
            seconds <= 0d ||
            double.IsNaN(seconds) ||
            double.IsInfinity(seconds))
        {
            return;
        }

        // Đổi giây World sang DateTime ticks.
        double totalTicks =
            seconds * TimeSpan.TicksPerSecond +
            fractionalTicks;

        if (totalTicks < 1d)
        {
            fractionalTicks = totalTicks;
            return;
        }

        if (totalTicks >
            DateTime.MaxValue.Ticks - currentTime.Ticks)
        {
            Debug.LogError(
                "[Zimbo Time] World Time vượt giới hạn.",
                this
            );

            enabled = false;
            return;
        }

        long ticksToAdvance =
            (long)Math.Floor(totalTicks);

        fractionalTicks =
            totalTicks - ticksToAdvance;

        DateTime targetTime =
            currentTime.AddTicks(ticksToAdvance);

        // Tiến đồng hồ tới từng mốc phút,
        // bảo đảm không bỏ qua sự kiện 05:00, 19:00
        // hoặc chuyển ngày nếu một frame kéo dài.
        //
        // Các hệ thống nhận thời gian từ World Time
        // không cần tự dò lại những mốc này.
        while (currentTime < targetTime)
        {
            long currentMinute =
                currentTime.Ticks / TimeSpan.TicksPerMinute;

            long nextMinuteTicks =
                (currentMinute + 1L) *
                TimeSpan.TicksPerMinute;

            DateTime nextTime =
                nextMinuteTicks <= targetTime.Ticks
                    ? new DateTime(
                        nextMinuteTicks,
                        DateTimeKind.Unspecified
                    )
                    : targetTime;

            DateTime previous = currentTime;

            bool previousDaytime =
                EvaluateDaytime(previous);

            bool previousBloodMoon =
                EvaluateBloodMoon(previous);

            currentTime = nextTime;
            EnsureMoonSelection();

            if (previous.Date != currentTime.Date)
            {
                DateChanged?.Invoke(currentTime);

                if (logWorldEvents)
                {
                    Debug.Log(
                        "[Zimbo Time] Ngày mới: " +
                        FormattedTime
                    );
                }
            }

            if (previous.Ticks / TimeSpan.TicksPerMinute !=
                currentTime.Ticks / TimeSpan.TicksPerMinute)
            {
                MinuteChanged?.Invoke(currentTime);
            }

            bool daytime =
                EvaluateDaytime(currentTime);

            if (previousDaytime != daytime)
            {
                DaytimeChanged?.Invoke(daytime);

                if (logWorldEvents)
                {
                    Debug.Log(
                        "[Zimbo Time] " +
                        (daytime
                            ? "Bắt đầu ban ngày."
                            : "Bắt đầu ban đêm.")
                    );
                }
            }

            bool bloodMoon =
                EvaluateBloodMoon(currentTime);

            if (previousBloodMoon != bloodMoon)
            {
                BloodMoonChanged?.Invoke(bloodMoon);

                if (logWorldEvents)
                {
                    Debug.Log(
                        "[Zimbo Time] Blood Moon " +
                        (bloodMoon
                            ? "bắt đầu."
                            : "kết thúc.")
                    );
                }
            }
        }

        // Gửi tổng thời gian World đã trôi qua.
        // Admin tua giờ: không tính là thời gian trôi (không đói/khát, không hồi đồ).
        if (!suppressSecondsAdvanced)
            WorldSecondsAdvanced?.Invoke(
            ticksToAdvance /
            (double)TimeSpan.TicksPerSecond
        );
    }

    private bool EvaluateDaytime(DateTime time)
    {
        TimeSpan hour = time.TimeOfDay;

        return hour >= TimeSpan.FromHours(dayStartHour) &&
               hour < TimeSpan.FromHours(nightStartHour);
    }

    private bool EvaluateBloodMoon(DateTime time)
    {
        int moonDay = GetBloodMoonDayForMonth(
            time.Year,
            time.Month
        );

        // Buổi tối của ngày Blood Moon:
        // từ 19:00 đến 00:00.
        if (time.TimeOfDay >=
            TimeSpan.FromHours(nightStartHour))
        {
            return time.Day == moonDay;
        }

        // Phần sau nửa đêm:
        // từ 00:00 đến trước 05:00 hôm sau.
        if (time.TimeOfDay <
            TimeSpan.FromHours(dayStartHour))
        {
            return time.Day == moonDay + 1;
        }

        return false;
    }

    private void EnsureMoonSelection()
    {
        if (selectedMoonYear == currentTime.Year &&
            selectedMoonMonth == currentTime.Month &&
            selectedMoonDay >= 14 &&
            selectedMoonDay <= 16)
        {
            return;
        }

        selectedMoonYear = currentTime.Year;
        selectedMoonMonth = currentTime.Month;

        selectedMoonDay = CalculateMoonDay(
            ZimboWorldSaveSystem.Instance.WorldSeed,
            selectedMoonYear,
            selectedMoonMonth
        );
    }

    public int GetBloodMoonDayForMonth(int year, int month)
    {
        if (year < 1 || year > 9999 ||
            month < 1 || month > 12)
        {
            throw new ArgumentOutOfRangeException(
                "Ngày tháng World không hợp lệ."
            );
        }

        if (year == selectedMoonYear &&
            month == selectedMoonMonth)
        {
            return selectedMoonDay;
        }

        return CalculateMoonDay(
            ZimboWorldSaveSystem.Instance.WorldSeed,
            year,
            month
        );
    }

    private static int CalculateMoonDay(
        int seed,
        int year,
        int month)
    {
        // Chọn ngày dựa vào Seed, năm và tháng.
        // Không gọi Unity Random.
        //
        // Cùng World + cùng tháng sẽ luôn có
        // cùng ngày Blood Moon sau Save/Load.
        unchecked
        {
            uint hash = (uint)seed;

            hash ^= (uint)year * 0x9E3779B9u;
            hash ^= (uint)month * 0x85EBCA6Bu;

            hash ^= hash >> 16;
            hash *= 0x7FEB352Du;
            hash ^= hash >> 15;
            hash *= 0x846CA68Bu;
            hash ^= hash >> 16;

            return 14 + (int)(hash % 3u);
        }
    }

    public string CaptureWorldState()
    {
        if (!initialized)
        {
            throw new InvalidOperationException(
                "World Time chưa khởi tạo."
            );
        }

        ZimboWorldTimeState state =
            new ZimboWorldTimeState
            {
                version = 1,
                worldTicks = currentTime.Ticks,
                moonYear = selectedMoonYear,
                moonMonth = selectedMoonMonth,
                moonDay = selectedMoonDay
            };

        return JsonUtility.ToJson(state);
    }

    public void ApplyWorldState(string json)
    {
        ZimboWorldTimeState state =
            JsonUtility.FromJson<ZimboWorldTimeState>(json);

        if (state == null || state.version != 1)
        {
            throw new InvalidOperationException(
                "Phiên bản World Time không hợp lệ."
            );
        }

        DateTime loadedTime =
            new DateTime(
                state.worldTicks,
                DateTimeKind.Unspecified
            );

        if (loadedTime < StartDate ||
            state.moonYear != loadedTime.Year ||
            state.moonMonth != loadedTime.Month ||
            state.moonDay < 14 ||
            state.moonDay > 16)
        {
            throw new InvalidOperationException(
                "Dữ liệu World Time không hợp lệ."
            );
        }

        // Đối chiếu ngày trăng với World Seed.
        int expectedMoonDay = CalculateMoonDay(
            ZimboWorldSaveSystem.Instance.WorldSeed,
            state.moonYear,
            state.moonMonth
        );

        if (state.moonDay != expectedMoonDay)
        {
            throw new InvalidOperationException(
                "Lịch Blood Moon không khớp World Seed."
            );
        }

        currentTime = loadedTime;

        selectedMoonYear = state.moonYear;
        selectedMoonMonth = state.moonMonth;
        selectedMoonDay = state.moonDay;

        fractionalTicks = 0d;
        initialized = true;
    }

    public void InitializeForNewWorld()
    {
        currentTime = StartDate;
        fractionalTicks = 0d;

        selectedMoonYear = 0;
        selectedMoonMonth = 0;
        selectedMoonDay = 0;

        initialized = true;

        EnsureMoonSelection();
    }

    /// <summary>Tiến nhanh tới bình minh gần nhất; chỉ gọi bởi Server khi đang ban đêm.</summary>
    public bool TrySleepUntilDawn()
    {
        if (!initialized || !IsNighttime)
            return false;

        DateTime dawn = currentTime.Date.AddHours(dayStartHour);

        if (dawn <= currentTime)
            dawn = dawn.AddDays(1);

        AdvanceWorldSeconds((dawn - currentTime).TotalSeconds);
        return IsDaytime;
    }

    public double SleepSecondsUntilDawn
    {
        get
        {
            if (!initialized || !IsNighttime)
                return 0d;
            DateTime dawn = currentTime.Date.AddHours(dayStartHour);
            if (dawn <= currentTime)
                dawn = dawn.AddDays(1);
            return (dawn - currentTime).TotalSeconds;
        }
    }

    /// <summary>Tiến đồng hồ từng bước trong hoạt ảnh ngủ, dừng đúng bình minh.</summary>
    public bool AdvanceSleepToDawnStep(double seconds)
    {
        if (!initialized || !IsNighttime || seconds <= 0d ||
            double.IsNaN(seconds) || double.IsInfinity(seconds))
            return IsDaytime;

        DateTime dawn = currentTime.Date.AddHours(dayStartHour);
        if (dawn <= currentTime)
            dawn = dawn.AddDays(1);

        AdvanceWorldSeconds(Math.Min(seconds, (dawn - currentTime).TotalSeconds));
        return IsDaytime;
    }

    /// <summary>Tiến đồng hồ khi ngủ (dùng cả cho ngủ qua cơn mưa ban ngày).</summary>
    public void AdvanceSleepStep(double seconds)
    {
        if (!initialized || seconds <= 0d || double.IsNaN(seconds) || double.IsInfinity(seconds))
            return;

        AdvanceWorldSeconds(seconds);
    }

    // ==================================================
    // ADMIN (Server)
    // ==================================================

    /// <summary>Admin: hệ số tốc độ đồng hồ World (1 = bình thường, 0 = đóng băng).</summary>
    public static float AdminTimeScale = 1f;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetAdminStatics()
    {
        AdminTimeScale = 1f;
    }

    private bool suppressSecondsAdvanced;

    /// <summary>
    /// Admin: tua đồng hồ tới mốc giờ chỉ định gần nhất phía trước.
    /// Chỉ tiến, không lùi, để các hệ thống theo dõi thời gian không bị âm.
    /// Không phát WorldSecondsAdvanced (không tính đói/khát cho đoạn tua).
    /// </summary>
    public bool AdminJumpToHour(int hour, int minute = 0)
    {
        if (!initialized)
            return false;

        DateTime target = currentTime.Date
            .AddHours(Mathf.Clamp(hour, 0, 23))
            .AddMinutes(Mathf.Clamp(minute, 0, 59));

        if (target <= currentTime)
            target = target.AddDays(1);

        return AdminAdvanceTo(target);
    }

    /// <summary>Admin: tua tới thời điểm chỉ định (phải nằm phía trước).</summary>
    public bool AdminAdvanceTo(DateTime target)
    {
        if (!initialized || target <= currentTime)
            return false;

        // Tối đa 400 ngày một lần để tránh treo.
        if ((target - currentTime).TotalDays > 400d)
            return false;

        suppressSecondsAdvanced = true;

        try
        {
            AdvanceWorldSeconds((target - currentTime).TotalSeconds);
        }
        finally
        {
            suppressSecondsAdvanced = false;
        }

        return true;
    }

    /// <summary>Admin: thời điểm bắt đầu đêm Blood Moon kế tiếp (hoặc đêm hiện tại nếu đang diễn ra).</summary>
    public DateTime NextBloodMoonStart()
    {
        DateTime month = new DateTime(currentTime.Year, currentTime.Month, 1);

        for (int i = 0; i < 3; i++)
        {
            DateTime candidateMonth = month.AddMonths(i);
            int day = GetBloodMoonDayForMonth(candidateMonth.Year, candidateMonth.Month);
            DateTime start = new DateTime(candidateMonth.Year, candidateMonth.Month, Mathf.Clamp(day, 1, DateTime.DaysInMonth(candidateMonth.Year, candidateMonth.Month)))
                .AddHours(nightStartHour);

            if (start > currentTime)
                return start;
        }

        return currentTime;
    }

    public int DayStartHour => dayStartHour;
    public int NightStartHour => nightStartHour;

    public void SetSleepTimeLapseActive(bool active)
    {
        sleepTimeLapseActive = active;
    }

    /// <summary>
    /// Cho phép hệ thống kiểm thử mô phỏng thời gian
    /// mà không thay đổi thiết lập ngày World.
    /// Chỉ dành cho Editor, không có phím cheat trong build.
    /// </summary>
#if UNITY_EDITOR
    [ContextMenu("Zimbo/Test/Advance One World Day")]
    private void EditorAdvanceOneDay()
    {
        if (!Application.isPlaying)
            return;

        AdvanceWorldSeconds(86400d);
    }

    /// <summary>Editor (World Manager): tua thời gian World tới (chỉ tiến, không lùi).</summary>
    public void EditorAdvanceSeconds(double seconds)
    {
        if (Application.isPlaying && initialized && seconds > 0d)
            AdvanceWorldSeconds(seconds);
    }

    /// <summary>Editor (World Manager): tua tới giờ chỉ định gần nhất phía trước.</summary>
    public void EditorJumpToHour(int hour, int minute = 0)
    {
        if (!Application.isPlaying || !initialized)
            return;

        DateTime target = currentTime.Date.AddHours(Mathf.Clamp(hour, 0, 23)).AddMinutes(Mathf.Clamp(minute, 0, 59));
        if (target <= currentTime)
            target = target.AddDays(1);

        AdvanceWorldSeconds((target - currentTime).TotalSeconds);
    }
#endif

    private void OnDisable()
    {
        sleepTimeLapseActive = false;

        if (Instance != this)
            return;

        if (ZimboWorldSaveSystem.Instance != null)
        {
            ZimboWorldSaveSystem.Instance.Unregister(this);
        }

        Instance = null;
    }
}
