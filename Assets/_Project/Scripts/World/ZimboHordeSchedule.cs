using System;

/// Lịch Horde Night: tính thuần từ thời gian World nên server và client cho cùng kết quả, Save/Load không cần lưu gì
public static class ZimboHordeSchedule
{
    public const int DayStartHour = 5;
    public const int NightStartHour = 19;
    public const int WarningHour = 17;
    public static readonly DateTime WorldStartDate = new DateTime(2050, 1, 1);

    public static int EveryDays = 7;

    // ngày sinh tồn (Day 1 = ngày đầu). từ 00:00 đến 05:00 vẫn tính là đêm của hôm trước
    public static int NightOwnerDay(DateTime t)
    {
        DateTime d = t.Hour < DayStartHour ? t.Date.AddDays(-1) : t.Date;
        return (d - WorldStartDate).Days + 1;
    }

    public static bool IsHordeDay(int day) => EveryDays > 0 && day > 0 && day % EveryDays == 0;

    public static bool IsHordeNight(DateTime t)
    {
        bool night = t.Hour >= NightStartHour || t.Hour < DayStartHour;
        return night && IsHordeDay(NightOwnerDay(t));
    }

    public static bool IsWarning(DateTime t ) => t.Hour >= WarningHour && t.Hour < NightStartHour && IsHordeDay(NightOwnerDay(t));

    // Lần Horde thứ mấy (1, 2, 3,...) để tăng độ khó
    public static int HordeIndex(int day) => EveryDays > 0 ? day / EveryDays : 0;

    // Còn bao nhiêu ngày tới đêm Horde kế tiếp (0 = đêm nay)
    public static int DaysUntilNext(int day)
    {
        if (EveryDays <= 0) return int.MaxValue;
        int r = day % EveryDays;
        return r == 0 ? 0 : EveryDays - r;
    }

    // Ngày sinh tồn theo lịch (Day 1 = 01/01/2050), dùng cho HUD đếm ngược
    public static int SurvivalDay(DateTime t) => (t.Date - WorldStartDate).Days + 1;
}