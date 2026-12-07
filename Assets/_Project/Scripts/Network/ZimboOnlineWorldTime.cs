using System;
using Unity.Netcode;
using UnityEngine;

/// <summary>
/// Đồng bộ đồng hồ World từ Server tới Client.
/// Server sử dụng ZimboWorldTime và SaveSystem hiện có.
/// Client chỉ nhận và hiển thị trạng thái.
/// </summary>
[DisallowMultipleComponent]
[RequireComponent(typeof(NetworkObject))]
[DefaultExecutionOrder(800)]
public sealed class ZimboOnlineWorldTime : NetworkBehaviour
{
    public struct ClockState :
        INetworkSerializable,
        IEquatable<ClockState>
    {
        public bool ready;
        public long ticks;
        public int moonDay;
        public bool daytime;
        public bool bloodMoon;
        public double elapsedSeconds;

        public void NetworkSerialize<T>(
            BufferSerializer<T> serializer)
            where T : IReaderWriter
        {
            serializer.SerializeValue(ref ready);
            serializer.SerializeValue(ref ticks);
            serializer.SerializeValue(ref moonDay);
            serializer.SerializeValue(ref daytime);
            serializer.SerializeValue(ref bloodMoon);
            serializer.SerializeValue(ref elapsedSeconds);
        }

        public bool Equals(ClockState other)
        {
            return ready == other.ready &&
                   ticks == other.ticks &&
                   moonDay == other.moonDay &&
                   daytime == other.daytime &&
                   bloodMoon == other.bloodMoon &&
                   elapsedSeconds.Equals(other.elapsedSeconds);
        }

        public override bool Equals(object obj)
        {
            return obj is ClockState other &&
                   Equals(other);
        }

        public override int GetHashCode()
        {
            unchecked
            {
                int hash = ready.GetHashCode();

                hash = hash * 397 + ticks.GetHashCode();
                hash = hash * 397 + moonDay.GetHashCode();
                hash = hash * 397 + daytime.GetHashCode();
                hash = hash * 397 + bloodMoon.GetHashCode();
                hash = hash * 397 +
                       elapsedSeconds.GetHashCode();

                return hash;
            }
        }
    }

    public static ZimboOnlineWorldTime Instance
    {
        get;
        private set;
    }

    [Header("1. Đồng hồ World")]

    [Tooltip(
        "Đồng hồ World chính của Server.\n" +
        "Để trống sẽ tự tìm ZimboWorldTime.Instance.\n" +
        "Server sử dụng thời gian và lịch Blood Moon " +
        "đã được khôi phục từ World Save."
    )]
    [SerializeField]
    private ZimboWorldTime worldTime;

    [Header("2. Đồng bộ mạng")]

    [Tooltip(
        "Khoảng thời gian giữa hai lần gửi trạng thái " +
        "đồng hồ từ Server đến Client.\n" +
        "Đơn vị: giây thực.\n" +
        "Mặc định 0.25 giây, tương đương 4 lần mỗi giây.\n" +
        "Giảm giá trị giúp Client cập nhật nhanh hơn " +
        "nhưng tăng lưu lượng mạng.\n" +
        "Đổi ngày, ngày đêm và Blood Moon được " +
        "đồng bộ ngay khi Server phát sự kiện."
    )]
    [SerializeField]
    private float syncInterval = 0.25f;

    [Header("3. Debug")]

    [Tooltip(
        "Ghi Console khi nhận trạng thái thời gian đầu tiên " +
        "hoặc khi đổi ngày, ngày đêm và Blood Moon.\n" +
        "Không ghi log mỗi lần nhận snapshot.\n" +
        "Nên tắt sau khi kiểm thử."
    )]
    [SerializeField]
    private bool logWorldTime = false;

    private readonly NetworkVariable<ClockState> clock =
        new NetworkVariable<ClockState>(
            default,
            NetworkVariableReadPermission.Everyone,
            NetworkVariableWritePermission.Server
        );

    private ZimboWorldTime subscribedClock;
    private ZimboWorldSaveSystem subscribedSave;

    private float nextSyncAt;

    public bool IsReady =>
        IsSpawned && clock.Value.ready;

    public DateTime CurrentDateTime =>
        IsReady
            ? new DateTime(
                clock.Value.ticks,
                DateTimeKind.Unspecified
            )
            : DateTime.MinValue;

    public int Year => CurrentDateTime.Year;
    public int Month => CurrentDateTime.Month;
    public int Day => CurrentDateTime.Day;

    public int Hour => CurrentDateTime.Hour;
    public int Minute => CurrentDateTime.Minute;

    public int BloodMoonDay => clock.Value.moonDay;

    public bool IsDaytime =>
        IsReady && clock.Value.daytime;

    public bool IsNighttime =>
        IsReady && !clock.Value.daytime;

    public bool IsBloodMoonNight =>
        IsReady && clock.Value.bloodMoon;

    public double TotalWorldSeconds =>
        IsReady ? clock.Value.elapsedSeconds : 0d;

    public string FormattedTime =>
        IsReady
            ? CurrentDateTime.ToString("dd/MM/yyyy HH:mm")
            : "--/--/---- --:--";

    public event Action<DateTime> MinuteChanged;
    public event Action<DateTime> DateChanged;
    public event Action<bool> DaytimeChanged;
    public event Action<bool> BloodMoonChanged;
    public event Action<double> WorldSecondsAdvanced;
    public event Action ClockSynchronized;

    private void Awake()
    {
        ResolveReferences();
    }

    private void ResolveReferences()
    {
        if (!worldTime)
        {
            worldTime = ZimboWorldTime.Instance;

            if (!worldTime)
            {
                worldTime =
                    FindFirstObjectByType<ZimboWorldTime>();
            }
        }
    }

    public override void OnNetworkSpawn()
    {
        // Hiệu ứng ngày-đêm, thời tiết, Blood Moon phía Client.
        ZimboDayNightWeather.EnsureInstance();

        if (Instance && Instance != this)
        {
            Debug.LogError(
                "[Zimbo Online Time] Có đồng hồ mạng bị trùng.",
                this
            );

            return;
        }

        Instance = this;

        ResolveReferences();

        clock.OnValueChanged += OnClockChanged;

        if (IsServer)
        {
            BindServerEvents();
            PublishClock();
            nextSyncAt = 0f;
        }
        else
        {
            // Client không tiếp tục mô phỏng đồng hồ offline.
            // WorldTime gốc vẫn được giữ trong Scene để Server
            // và chế độ Offline sử dụng bình thường.
            ZimboWorldSaveSystem save =
                ZimboWorldSaveSystem.Instance;

            if (save)
                save.EnterReadOnlyNetworkClientMode();

            if (worldTime)
                worldTime.enabled = false;

            // NetworkVariable đã nhận trạng thái ban đầu
            // trước OnNetworkSpawn, kể cả khi vào World muộn.
            OnClockChanged(default, clock.Value);
        }
    }

    private void BindServerEvents()
    {
        if (!IsServer)
            return;

        ResolveReferences();

        if (subscribedClock != worldTime)
        {
            UnbindClockEvents();

            subscribedClock = worldTime;

            if (subscribedClock)
            {
                subscribedClock.DateChanged +=
                    OnServerDateChanged;

                subscribedClock.DaytimeChanged +=
                    OnServerPhaseChanged;

                subscribedClock.BloodMoonChanged +=
                    OnServerPhaseChanged;
            }
        }

        ZimboWorldSaveSystem save =
            ZimboWorldSaveSystem.Instance;

        if (subscribedSave != save)
        {
            if (subscribedSave)
            {
                subscribedSave.WorldLoaded -=
                    OnServerWorldLoaded;
            }

            subscribedSave = save;

            if (subscribedSave)
            {
                subscribedSave.WorldLoaded +=
                    OnServerWorldLoaded;
            }
        }
    }

    private void LateUpdate()
    {
        // Client tuyệt đối không ghi NetworkVariable.
        if (!IsSpawned || !IsServer)
            return;

        if (Time.unscaledTime < nextSyncAt)
            return;

        float interval = syncInterval;

        // Bảo vệ giá trị không hợp lệ tại runtime,
        // không ghi đè thông số trong Inspector.
        if (float.IsNaN(interval) ||
            float.IsInfinity(interval) ||
            interval <= 0f)
        {
            interval = 0.25f;
        }

        nextSyncAt =
            Time.unscaledTime + interval;

        BindServerEvents();
        PublishClock();
    }

    private void PublishClock()
    {
        if (!IsSpawned || !IsServer)
            return;

        ResolveReferences();

        ZimboWorldSaveSystem save =
            ZimboWorldSaveSystem.Instance;

        if (!worldTime ||
            !worldTime.IsInitialized ||
            !save ||
            !save.IsReady)
        {
            if (clock.Value.ready)
                clock.Value = default;

            return;
        }

        // Các dữ liệu đều lấy từ đồng hồ thật
        // của Server, không chọn lại lịch Blood Moon.
        ClockState state = new ClockState
        {
            ready = true,
            ticks = worldTime.CurrentDateTime.Ticks,
            moonDay = worldTime.BloodMoonDay,
            daytime = worldTime.IsDaytime,
            bloodMoon = worldTime.IsBloodMoonNight,
            elapsedSeconds = worldTime.TotalWorldSeconds
        };

        if (!clock.Value.Equals(state))
            clock.Value = state;
    }

    private void OnServerDateChanged(DateTime date)
    {
        PublishClock();
    }

    private void OnServerPhaseChanged(bool active)
    {
        PublishClock();
    }

    private void OnServerWorldLoaded()
    {
        PublishClock();
    }

    private void OnClockChanged(
        ClockState previous,
        ClockState current)
    {
        if (!current.ready)
            return;

        DateTime dateTime = new DateTime(
            current.ticks,
            DateTimeKind.Unspecified
        );

        bool firstSync = !previous.ready;

        bool dateChanged =
            firstSync ||
            previous.ticks / TimeSpan.TicksPerDay !=
            current.ticks / TimeSpan.TicksPerDay;

        bool minuteChanged =
            firstSync ||
            previous.ticks / TimeSpan.TicksPerMinute !=
            current.ticks / TimeSpan.TicksPerMinute;

        bool daytimeChanged =
            firstSync ||
            previous.daytime != current.daytime;

        bool bloodMoonChanged =
            firstSync ||
            previous.bloodMoon != current.bloodMoon;

        if (dateChanged)
            DateChanged?.Invoke(dateTime);

        if (minuteChanged)
            MinuteChanged?.Invoke(dateTime);

        if (daytimeChanged)
            DaytimeChanged?.Invoke(current.daytime);

        if (bloodMoonChanged)
            BloodMoonChanged?.Invoke(current.bloodMoon);

        // Không phát lượng thời gian âm hoặc cộng toàn bộ
        // thời gian đã tồn tại khi Client vừa kết nối.
        if (!firstSync)
        {
            double delta =
                current.elapsedSeconds -
                previous.elapsedSeconds;

            if (delta > 0d)
                WorldSecondsAdvanced?.Invoke(delta);
        }

        ClockSynchronized?.Invoke();

        if (logWorldTime &&
            (dateChanged ||
             daytimeChanged ||
             bloodMoonChanged))
        {
            Debug.Log(
                "[Zimbo Online Time] " +
                FormattedTime +
                " | Daytime=" + current.daytime +
                " | BloodMoon=" + current.bloodMoon +
                " | BloodMoonDay=" + current.moonDay,
                this
            );
        }
    }

    private void UnbindClockEvents()
    {
        if (subscribedClock)
        {
            subscribedClock.DateChanged -=
                OnServerDateChanged;

            subscribedClock.DaytimeChanged -=
                OnServerPhaseChanged;

            subscribedClock.BloodMoonChanged -=
                OnServerPhaseChanged;
        }

        subscribedClock = null;
    }

    public override void OnNetworkDespawn()
    {
        clock.OnValueChanged -= OnClockChanged;

        UnbindClockEvents();

        if (subscribedSave)
        {
            subscribedSave.WorldLoaded -=
                OnServerWorldLoaded;
        }

        subscribedSave = null;

        if (Instance == this)
            Instance = null;
    }

    private void Reset()
    {
        ResolveReferences();
    }
}