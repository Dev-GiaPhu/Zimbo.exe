using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Âm thanh hiệu ứng tổng hợp bằng code (không cần file âm thanh):
/// súng, cận chiến, trúng đòn, vỡ thùng, nhặt đồ, tiền, XP, lên cấp,
/// chế tạo, xây, sấm, chết, nút bấm...
///
/// - Mỗi loại tạo một lần rồi giữ trong bộ nhớ (vài chục KB).
/// - Dùng chung một nhóm AudioSource, không tạo rác mỗi lần phát.
/// - Âm 3D theo vị trí, mỗi loại có giới hạn số lần phát/giây.
/// - Âm lượng lưu trên máy: PlayerPrefs "Zimbo.SfxVolume" (0..1).
/// Dedicated Server không phát.
/// </summary>
public static class ZimboSfx
{
    // Muối cho bộ sinh nhiễu tổng hợp âm (giữ cố định để âm thanh ổn định giữa các bản).
    private const uint NoiseSalt = 0xE59369CCu;

    public enum Kind
    {
        PistolShot,
        RifleShot,
        ShotgunShot,
        MeleeSwing,
        Hit,
        Break,
        Open,
        Pickup,
        Coin,
        Xp,
        LevelUp,
        Craft,
        Error,
        Build,
        Demolish,
        Reload,
        Eat,
        Heal,
        Thunder,
        Death,
        Click,
        BloodMoon,
        MagOut,
        MagIn,
        SlideRack,
        ShellInsert,
        PumpRack,
        DamageTaken,
        ChatPing,
        Purchase,
        DryFire
    }

    // Âm hẹn giờ (chuỗi thay đạn nhiều nhịp).
    private struct Pending
    {
        public float at;
        public Kind kind;
        public Vector3 position;
        public float gain;
        public int owner;
    }

    private static readonly List<Pending> pending = new List<Pending>();

    private sealed class Runner : MonoBehaviour
    {
        private void Update()
        {
            float now = Time.unscaledTime;

            for (int i = pending.Count - 1; i >= 0; i--)
            {
                if (pending[i].at > now)
                    continue;

                Pending p = pending[i];
                pending.RemoveAt(i);
                PlayInternal(p.kind, p.position, p.gain, true);
            }
        }
    }

    /// <summary>Phát âm sau một khoảng trễ (giây, không phụ thuộc TimeScale).</summary>
    public static void PlayDelayed(Kind kind, Vector3 position, float delay, float gain = 1f, int owner = 0)
    {
        if (delay <= 0.001f)
        {
            Play(kind, position, gain);
            return;
        }

        NextSource();
        pending.Add(new Pending { at = Time.unscaledTime + delay, kind = kind, position = position, gain = gain, owner = owner });
    }

    /// <summary>Hủy các âm hẹn giờ của một chủ (thay đạn bị ngắt: đổi súng, chết...).</summary>
    public static void CancelDelayed(int owner)
    {
        if (owner == 0)
            return;

        for (int i = pending.Count - 1; i >= 0; i--)
        {
            if (pending[i].owner == owner)
                pending.RemoveAt(i);
        }
    }

    /// <summary>
    /// Chuỗi thay băng đạn thật: tháo băng → lắp băng → kéo khóa nòng,
    /// chia theo thời gian thay đạn của súng.
    /// </summary>
    public static void PlayMagazineReload(Vector3 position, float duration, int owner = 0)
    {
        duration = Mathf.Max(0.3f, duration);
        CancelDelayed(owner);
        Play(Kind.MagOut, position);
        PlayDelayed(Kind.MagIn, position, duration * 0.52f, 1f, owner);
        PlayDelayed(Kind.SlideRack, position, Mathf.Max(duration * 0.52f + 0.12f, duration - 0.3f), 1f, owner);
    }

    /// <summary>Nhịp nạp đạn Shotgun: nhét từng viên hoặc kéo bơm.</summary>
    public static void PlayShotgunStage(bool rack, Vector3 position, float duration, int owner = 0)
    {
        // Mỗi bước chỉ một âm: bỏ âm còn chờ của bước trước (không chồng tiếng).
        CancelDelayed(owner);

        if (rack)
            PlayDelayed(Kind.PumpRack, position, Mathf.Max(0f, duration * 0.2f), 1f, owner);
        else
            PlayDelayed(Kind.ShellInsert, position, Mathf.Max(0f, duration * 0.45f), 1f, owner);
    }

    private const int SampleRate = 22050;
    private const int PoolSize = 20;
    private const string VolumeKey = "Zimbo.SfxVolume";

    private static readonly Dictionary<Kind, AudioClip> clips = new Dictionary<Kind, AudioClip>();
    private static readonly Dictionary<Kind, float> lastPlayed = new Dictionary<Kind, float>();
    private static AudioSource[] pool;
    private static int nextSource;
    private static float volume = -1f;
    private static System.Random random = new System.Random(4242);

    public static float Volume
    {
        get
        {
            if (volume < 0f)
                volume = PlayerPrefs.GetFloat(VolumeKey, 0.8f);

            return volume;
        }
        set
        {
            volume = Mathf.Clamp01(value);
            PlayerPrefs.SetFloat(VolumeKey, volume);
        }
    }

    private static bool CanPlay
    {
        get
        {
#if UNITY_SERVER
            return false;
#else
            return Application.isPlaying && !Application.isBatchMode && Volume > 0.001f;
#endif
        }
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        pool = null;
        lastPlayed.Clear();
        recorded.Clear();
        nextSource = 0;
    }

    // ==================================================
    // API
    // ==================================================

    /// <summary>Âm tấn công theo loại vũ khí.</summary>
    public static void PlayAttack(bool melee, int pellets, float fireRate, Vector3 position)
    {
        if (melee)
            Play(Kind.MeleeSwing, position);
        else if (pellets > 1)
            Play(Kind.ShotgunShot, position, 1f);
        else if (fireRate >= 6f)
            Play(Kind.RifleShot, position, 0.9f);
        else
            Play(Kind.PistolShot, position, 0.85f);
    }

    /// <summary>Phát âm tại vị trí World (3D).</summary>
    public static void Play(Kind kind, Vector3 position, float gain = 1f)
    {
        PlayInternal(kind, position, gain, true);
    }

    /// <summary>Phát âm giao diện (2D, không theo vị trí).</summary>
    public static void PlayUi(Kind kind, float gain = 1f)
    {
        PlayInternal(kind, Vector3.zero, gain, false);
    }

    private static void PlayInternal(Kind kind, Vector3 position, float gain, bool spatial)
    {
        if (!CanPlay)
            return;

        float now = Time.unscaledTime;

        // Giới hạn tần suất để 20 Zimbo trúng đạn không thành tiếng rè.
        float minGap = kind == Kind.Hit || kind == Kind.Xp || kind == Kind.Pickup ? 0.045f : 0.02f;

        // Âm thay đạn của nhiều Player cùng lúc vẫn nghe đủ.
        if (kind >= Kind.MagOut && kind <= Kind.PumpRack)
            minGap = 0.005f;

        if (lastPlayed.TryGetValue(kind, out float last) && now - last < minGap)
            return;

        lastPlayed[kind] = now;

        AudioClip clip = GetClip(kind);
        AudioSource source = NextSource();

        if (!clip || !source)
            return;

        source.transform.position = position;
        source.spatialBlend = spatial ? 0.85f : 0f;
        source.pitch = 1f + ((float)random.NextDouble() - 0.5f) * 0.12f;
        source.volume = Mathf.Clamp01(Volume * gain * BaseGain(kind));
        source.clip = clip;
        source.Play();
    }

    private static float BaseGain(Kind kind)
    {
        switch (kind)
        {
            case Kind.Thunder: return 0.9f;
            case Kind.BloodMoon: return 0.8f;
            case Kind.Hit: return 0.7f;
            case Kind.Xp: return 0.4f;
            case Kind.Click: return 0.5f;
            case Kind.MagOut:
            case Kind.MagIn:
            case Kind.ShellInsert: return 0.6f;
            case Kind.SlideRack:
            case Kind.PumpRack: return 0.75f;
            case Kind.DamageTaken: return 0.55f;
            case Kind.ChatPing: return 0.3f;
            default: return 0.7f;
        }
    }

    private static AudioSource NextSource()
    {
        if (pool == null || pool.Length == 0 || !pool[0])
        {
            GameObject root = new GameObject("Zimbo SFX");
            Object.DontDestroyOnLoad(root);
            root.AddComponent<Runner>();
            pool = new AudioSource[PoolSize];

            for (int i = 0; i < PoolSize; i++)
            {
                GameObject child = new GameObject("Source " + i);
                child.transform.SetParent(root.transform, false);
                AudioSource source = child.AddComponent<AudioSource>();
                source.playOnAwake = false;
                source.rolloffMode = AudioRolloffMode.Linear;
                source.minDistance = 6f;
                source.maxDistance = 45f;
                source.dopplerLevel = 0f;
                pool[i] = source;
            }
        }

        AudioSource chosen = pool[nextSource];
        nextSource = (nextSource + 1) % pool.Length;
        return chosen;
    }

    // ==================================================
    // TỔNG HỢP ÂM
    // ==================================================

    // Âm thu thật (ưu tiên): đặt file vào Assets/_Project/Resources/Audio/Sfx/
    // tên đúng loại âm, ví dụ PistolShot.wav, Hit.wav; thêm biến thể PistolShot_2, PistolShot_3...
    // Không có file thì dùng âm tổng hợp bên dưới.
    public const string RecordedFolder = "Audio/Sfx/";
    private static readonly Dictionary<Kind, AudioClip[]> recorded = new Dictionary<Kind, AudioClip[]>();

    private static AudioClip GetRecorded(Kind kind)
    {
        if (!recorded.TryGetValue(kind, out AudioClip[] variants))
        {
            var found = new List<AudioClip>();
            AudioClip first = Resources.Load<AudioClip>(RecordedFolder + kind);
            if (first)
                found.Add(first);

            for (int i = 2; i <= 6; i++)
            {
                AudioClip extra = Resources.Load<AudioClip>(RecordedFolder + kind + "_" + i);
                if (!extra)
                    break;
                found.Add(extra);
            }

            variants = found.ToArray();
            recorded[kind] = variants;
        }

        return variants.Length == 0 ? null : variants[random.Next(variants.Length)];
    }

    private static AudioClip GetClip(Kind kind)
    {
        AudioClip real = GetRecorded(kind);
        if (real)
            return real;

        if (clips.TryGetValue(kind, out AudioClip clip) && clip)
            return clip;

        float[] data = Synthesize(kind);
        clip = AudioClip.Create("SFX_" + kind, data.Length, 1, SampleRate, false);
        clip.SetData(data, 0);
        clips[kind] = clip;
        return clip;
    }

    private static float[] Synthesize(Kind kind)
    {
        System.Random r = new System.Random((int)kind * 977 + 13);

        switch (kind)
        {
            case Kind.PistolShot: return RealisticShot(r, 0.5f, 110f, 0.9f, 0.6f);
            case Kind.RifleShot: return RealisticShot(r, 0.5f, 95f, 1f, 0.7f);
            case Kind.ShotgunShot: return RealisticShot(r, 0.85f, 65f, 1.1f, 0.4f);
            case Kind.MeleeSwing: return Whoosh(r, 0.2f);
            case Kind.Hit: return Impact(r, 0.11f, 1f);
            case Kind.Break: return Crunch(r, 0.38f);
            case Kind.Open: return Creak(r, 0.3f);
            case Kind.Pickup: return Blip(0.11f, 660f, 990f, 0.35f, true);
            case Kind.Coin: return Arp(new[] { 1318f, 1760f }, 0.07f, 0.35f, 0.4f);
            case Kind.Xp: return Blip(0.08f, 1200f, 1700f, 0.3f, false);
            case Kind.LevelUp: return Arp(new[] { 523f, 659f, 784f, 1046f, 1318f }, 0.085f, 0.45f, 0.38f);
            case Kind.Craft: return Arp(new[] { 880f, 1175f }, 0.06f, 0.25f, 0.35f, true);
            case Kind.Error: return Blip(0.16f, 220f, 160f, 0.35f, true);
            case Kind.Build: return Thud(r, 0.25f, 95f, 1f);
            case Kind.Demolish: return Crunch(r, 0.55f);
            case Kind.Reload: return Clicks(r);
            case Kind.Eat: return Munch(r);
            case Kind.Heal: return Arp(new[] { 784f, 988f, 1175f }, 0.07f, 0.35f, 0.3f);
            case Kind.Thunder: return Thunder(r);
            case Kind.Death: return Sweep(0.9f, 300f, 60f, 0.45f);
            case Kind.Click: return Blip(0.04f, 900f, 700f, 0.3f, true);
            case Kind.BloodMoon: return Drone(r);
            case Kind.MagOut: return MagOut(r);
            case Kind.MagIn: return MagIn(r);
            case Kind.SlideRack: return Rack(r, 1650f, 2300f, 0.13f);
            case Kind.ShellInsert: return ShellInsert(r);
            case Kind.PumpRack: return Rack(r, 900f, 1250f, 0.16f);
            case Kind.DamageTaken: return Impact(r, 0.14f, 0.9f);
            case Kind.ChatPing: return Blip(0.06f, 1400f, 1600f, 0.25f, false);
            case Kind.DryFire: return DryFire(r);
            case Kind.Purchase: return Arp(new[] { 988f, 1318f, 1568f }, 0.06f, 0.3f, 0.35f, true);
            default: return new float[1];
        }
    }

    private static float Noise(System.Random r)
    {
        return (float)r.NextDouble() * 2f - 1f;
    }

    private static float[] Buffer(float seconds)
    {
        return new float[Mathf.Max(1, Mathf.RoundToInt(seconds * SampleRate))];
    }

    // Tiếng súng: nổ nhiễu trắng lọc thấp dần + nhịp trầm.
    private static float[] Gunshot(System.Random r, float seconds, float thumpHz, float gain, float brightness)
    {
        float[] d = Buffer(seconds);
        float low = 0f;
        float alpha = Mathf.Clamp01(brightness / SampleRate * 6.28f);

        for (int i = 0; i < d.Length; i++)
        {
            float t = (float)i / SampleRate;
            float env = Mathf.Exp(-t * 22f);
            low += (Noise(r) - low) * Mathf.Lerp(alpha, alpha * 0.25f, t / seconds);
            float thump = Mathf.Sin(t * thumpHz * 6.28f * (1f - t * 1.5f)) * Mathf.Exp(-t * 30f);
            d[i] = Mathf.Clamp((low * 1.6f * env + thump * 0.9f) * gain, -1f, 1f);
        }

        return d;
    }

    // Tiếng súng: không dùng sóng tụt cao độ (nghe "pew" hoạt hình). Chỉ nhiễu đã lọc:
    // crack (chát, rất ngắn) + body (nén trầm) + punch (trầm cố định) + tail (vang tối).
    private static float[] RealisticShot(System.Random r, float seconds, float bodyHz, float gain, float crackBright)
    {
        float[] d = Buffer(seconds);
        float hp = 0f, prev = 0f, b1 = 0f, b2 = 0f, t1 = 0f, t2 = 0f;

        for (int i = 0; i < d.Length; i++)
        {
            float t = (float)i / SampleRate;
            float n = Noise(r);

            hp = 0.97f * (hp + n - prev);
            prev = n;
            float crack = hp * Mathf.Exp(-t * 420f) * (1.2f + crackBright);

            // Body: lọc thấp 2 tầng, tần cắt hạ dần theo thời gian (tiếng nổ "tối" dần).
            float cut = Mathf.Lerp(0.35f, 0.08f, Mathf.Clamp01(t * 12f));
            b1 += (n - b1) * cut;
            b2 += (b1 - b2) * cut;
            float body = b2 * 3.4f * Mathf.Exp(-t * 30f);

            float punch = Mathf.Sin(t * bodyHz * 6.28f) * Mathf.Exp(-t * 48f) * 0.55f;

            t1 += (n - t1) * 0.05f;
            t2 += (t1 - t2) * 0.15f;
            float tail = t2 * 3f * Mathf.Min(1f, t / 0.015f) * Mathf.Exp(-t * 8.5f);

            float mix = (crack + body + punch + tail) * gain;
            d[i] = (float)System.Math.Tanh(mix * 2.2f) * 0.95f;
        }

        return d;
    }

    // Trúng đòn: cú "bốp" khô và đanh, không có sóng tụt cao độ.
    private static float[] Impact(System.Random r, float seconds, float gain)
    {
        float[] d = Buffer(seconds);
        float hp = 0f, prev = 0f, l1 = 0f, l2 = 0f;

        for (int i = 0; i < d.Length; i++)
        {
            float t = (float)i / SampleRate;
            float n = Noise(r);
            hp = 0.92f * (hp + n - prev);
            prev = n;
            l1 += (n - l1) * 0.22f;
            l2 += (l1 - l2) * 0.22f;

            float snap = hp * Mathf.Exp(-t * 520f) * 1.3f;
            float body = l2 * Mathf.Exp(-t * 55f) * 3.2f;
            float low = Mathf.Sin(t * 72f * 6.28f) * Mathf.Exp(-t * 52f) * 0.5f;

            d[i] = (float)System.Math.Tanh((snap + body + low) * gain * 2.4f) * 0.92f;
        }

        return d;
    }

    private static float[] Whoosh(System.Random r, float seconds)
    {
        float[] d = Buffer(seconds);
        float low = 0f;

        for (int i = 0; i < d.Length; i++)
        {
            float t = (float)i / d.Length;
            float env = Mathf.Sin(t * Mathf.PI);
            low += (Noise(r) - low) * Mathf.Lerp(0.05f, 0.25f, t);
            d[i] = low * env * 1.2f;
        }

        return d;
    }

    private static float[] Thud(System.Random r, float seconds, float hz, float gain)
    {
        float[] d = Buffer(seconds);

        float low = 0f;

        for (int i = 0; i < d.Length; i++)
        {
            float t = (float)i / SampleRate;
            float env = Mathf.Exp(-t * 34f);
            // Cao độ cố định (không trượt) + nhiễu lọc thấp: tiếng va chạm thật, không "boing".
            float tone = Mathf.Sin(t * hz * 6.28f);
            low += (Noise(r) - low) * 0.2f;
            d[i] = (float)System.Math.Tanh((tone * 0.45f + low * 1.6f) * env * gain * 1.6f);
        }

        return d;
    }

    private static float[] Crunch(System.Random r, float seconds)
    {
        float[] d = Buffer(seconds);
        float low = 0f;

        for (int i = 0; i < d.Length; i++)
        {
            float t = (float)i / SampleRate;
            float env = Mathf.Exp(-t * 9f);

            // Nhiễu nhấp nhả tạo cảm giác gỗ/kim loại gãy vụn.
            float grain = (i / 300) % 3 == 0 ? 1f : 0.35f;
            low += (Noise(r) - low) * 0.35f;
            d[i] = Mathf.Clamp(low * grain * env * 1.5f + Mathf.Sin(t * 90f * 6.28f) * Mathf.Exp(-t * 18f) * 0.5f, -1f, 1f);
        }

        return d;
    }

    private static float[] Creak(System.Random r, float seconds)
    {
        float[] d = Buffer(seconds);

        for (int i = 0; i < d.Length; i++)
        {
            float t = (float)i / SampleRate;
            float hz = 180f + Mathf.Sin(t * 20f) * 40f;
            float saw = (t * hz) % 1f * 2f - 1f;
            float env = Mathf.Sin(Mathf.Clamp01(t / seconds) * Mathf.PI);
            d[i] = saw * env * 0.25f + Noise(r) * 0.04f * env;
        }

        return d;
    }

    private static float[] Blip(float seconds, float fromHz, float toHz, float gain, bool square)
    {
        float[] d = Buffer(seconds);
        float phase = 0f;

        for (int i = 0; i < d.Length; i++)
        {
            float t = (float)i / d.Length;
            float hz = Mathf.Lerp(fromHz, toHz, t);
            phase += hz / SampleRate;
            float wave = square ? (phase % 1f < 0.5f ? 1f : -1f) : Mathf.Sin(phase * 6.28f);
            float env = Mathf.Min(1f, t * 20f) * (1f - t);
            d[i] = wave * env * gain;
        }

        return d;
    }

    private static float[] Arp(float[] notes, float noteSeconds, float tail, float gain, bool square = false)
    {
        float[] d = Buffer(noteSeconds * notes.Length + tail);
        float phase = 0f;

        for (int i = 0; i < d.Length; i++)
        {
            float t = (float)i / SampleRate;
            int note = Mathf.Min(notes.Length - 1, (int)(t / noteSeconds));
            phase += notes[note] / SampleRate;
            float local = t - note * noteSeconds;
            float wave = square ? (phase % 1f < 0.5f ? 0.7f : -0.7f) : Mathf.Sin(phase * 6.28f);
            float env = Mathf.Exp(-local * (note == notes.Length - 1 ? 6f : 14f));
            d[i] = wave * env * gain;
        }

        return d;
    }

    private static float[] Clicks(System.Random r)
    {
        float[] d = Buffer(0.25f);

        foreach (float at in new[] { 0f, 0.12f })
        {
            int start = Mathf.RoundToInt(at * SampleRate);

            for (int i = 0; i < 600 && start + i < d.Length; i++)
            {
                float t = (float)i / SampleRate;
                d[start + i] += (Noise(r) * 0.6f + Mathf.Sin(t * 2400f * 6.28f) * 0.4f) * Mathf.Exp(-t * 180f);
            }
        }

        return d;
    }

    // ---------- Âm cơ khí thay đạn ----------

    // Cộng một tiếng "tách" kim loại: nhiễu ngắn + tần số cộng hưởng tắt nhanh.
    private static void MetalClick(float[] d, System.Random r, float at, float ringHz, float gain, float decay, float noise)
    {
        int start = Mathf.RoundToInt(at * SampleRate);
        int length = Mathf.Min(d.Length - start, Mathf.RoundToInt(SampleRate * 6f / decay));

        for (int i = 0; i < length; i++)
        {
            float t = (float)i / SampleRate;
            float env = Mathf.Exp(-t * decay);
            // Kim loại thật: nhiều tần số lệch nhau, tắt nhanh, nhiều nhiễu cơ khí hơn tiếng "tinh".
            float ring = (Mathf.Sin(t * ringHz * 6.28f) +
                          Mathf.Sin(t * ringHz * 1.47f * 6.28f) * 0.6f +
                          Mathf.Sin(t * ringHz * 2.33f * 6.28f) * 0.35f) * 0.28f * Mathf.Exp(-t * decay * 0.6f);
            float grit = Noise(r) * (noise + 0.35f) * Mathf.Exp(-t * decay * 1.6f);
            d[start + i] += (float)System.Math.Tanh((grit + ring) * 1.8f) * env * gain;
        }
    }

    // Tiếng kim loại trượt (lọc thấp nhiễu, biên độ hình chuông).
    private static void Scrape(float[] d, System.Random r, float at, float seconds, float gain, float smooth)
    {
        int start = Mathf.RoundToInt(at * SampleRate);
        int length = Mathf.Min(d.Length - start, Mathf.RoundToInt(seconds * SampleRate));
        float low = 0f;

        for (int i = 0; i < length; i++)
        {
            float k = (float)i / length;
            low += (Noise(r) - low) * smooth;
            d[start + i] += low * Mathf.Sin(k * Mathf.PI) * gain;
        }
    }

    private static void Clamp(float[] d)
    {
        for (int i = 0; i < d.Length; i++)
            d[i] = Mathf.Clamp(d[i], -1f, 1f);
    }

    private static float[] MagOut(System.Random r)
    {
        float[] d = Buffer(0.26f);
        MetalClick(d, r, 0f, 2600f, 0.55f, 160f, 0.7f);   // Nút nhả băng.
        Scrape(d, r, 0.02f, 0.12f, 0.35f, 0.25f);          // Băng trượt ra.
        MetalClick(d, r, 0.13f, 700f, 0.35f, 60f, 0.4f);    // Băng rời tay.
        Clamp(d);
        return d;
    }

    private static float[] MagIn(System.Random r)
    {
        float[] d = Buffer(0.24f);
        Scrape(d, r, 0f, 0.06f, 0.3f, 0.3f);
        float[] thump = Thud(r, 0.1f, 190f, 0.6f);

        for (int i = 0; i < thump.Length && i + 1300 < d.Length; i++)
            d[i + 1300] += thump[i];

        MetalClick(d, r, 0.062f, 3100f, 0.75f, 140f, 0.8f); // Chốt khóa băng "cách".
        Clamp(d);
        return d;
    }

    private static float[] Rack(System.Random r, float backHz, float forwardHz, float gap)
    {
        float[] d = Buffer(gap + 0.2f);
        MetalClick(d, r, 0f, backHz, 0.6f, 90f, 0.6f);
        Scrape(d, r, 0.01f, gap * 0.8f, 0.22f, 0.4f);
        MetalClick(d, r, gap, forwardHz, 0.9f, 75f, 0.7f);
        float[] thump = Thud(r, 0.08f, 140f, 0.5f);
        int at = Mathf.RoundToInt(gap * SampleRate);

        for (int i = 0; i < thump.Length && i + at < d.Length; i++)
            d[i + at] += thump[i];

        Clamp(d);
        return d;
    }

    // Bóp cò khi hết đạn: búa đập chốt khô "rắc" đanh + tiếng lò xo cò nhả "tách" ngắn, không vang kiểu hoạt hình.
    private static float[] DryFire(System.Random r)
    {
        float[] d = Buffer(0.12f);
        MetalClick(d, r, 0f, 3100f, 0.55f, 260f, 0.9f);     // Cò nhả.
        MetalClick(d, r, 0.012f, 4200f, 1f, 200f, 1.1f);    // Búa đập chốt: đanh, nhiều nhiễu.
        MetalClick(d, r, 0.016f, 1700f, 0.45f, 150f, 0.6f); // Thân súng rung nhẹ.
        float[] thump = Thud(r, 0.04f, 320f, 0.25f);
        int at = Mathf.RoundToInt(0.012f * SampleRate);

        for (int i = 0; i < thump.Length && i + at < d.Length; i++)
            d[i + at] += thump[i];

        Clamp(d);
        return d;
    }

    private static float[] ShellInsert(System.Random r)
    {
        float[] d = Buffer(0.16f);
        Scrape(d, r, 0f, 0.05f, 0.25f, 0.35f);
        MetalClick(d, r, 0.045f, 1900f, 0.5f, 120f, 0.5f);
        float[] thump = Thud(r, 0.07f, 240f, 0.45f);

        for (int i = 0; i < thump.Length && i + 990 < d.Length; i++)
            d[i + 990] += thump[i];

        Clamp(d);
        return d;
    }

    private static float[] Munch(System.Random r)
    {
        float[] d = Buffer(0.3f);
        float low = 0f;

        for (int i = 0; i < d.Length; i++)
        {
            float t = (float)i / SampleRate;
            float gate = Mathf.Abs(Mathf.Sin(t * 22f));
            low += (Noise(r) - low) * 0.2f;
            d[i] = low * gate * gate * 0.8f;
        }

        return d;
    }

    private static float[] Thunder(System.Random r)
    {
        float[] d = Buffer(2.2f);
        float low = 0f;
        float lower = 0f;

        for (int i = 0; i < d.Length; i++)
        {
            float t = (float)i / SampleRate;
            float env = Mathf.Exp(-t * 1.6f) * (t < 0.05f ? t / 0.05f : 1f);
            float crackle = t < 0.25f ? Noise(r) * 0.5f * Mathf.Exp(-t * 20f) : 0f;
            low += (Noise(r) - low) * 0.03f;
            lower += (low - lower) * 0.1f;
            float rumble = lower * 6f * (0.7f + 0.3f * Mathf.Sin(t * 7f));
            d[i] = Mathf.Clamp((rumble + crackle) * env, -1f, 1f);
        }

        return d;
    }

    private static float[] Sweep(float seconds, float fromHz, float toHz, float gain)
    {
        float[] d = Buffer(seconds);
        float phase = 0f;

        for (int i = 0; i < d.Length; i++)
        {
            float t = (float)i / d.Length;
            phase += Mathf.Lerp(fromHz, toHz, t) / SampleRate;
            float saw = phase % 1f * 2f - 1f;
            d[i] = saw * (1f - t) * gain * 0.6f;
        }

        return d;
    }

    private static float[] Drone(System.Random r)
    {
        float[] d = Buffer(3f);

        for (int i = 0; i < d.Length; i++)
        {
            float t = (float)i / SampleRate;
            float env = Mathf.Min(1f, t * 2f) * Mathf.Exp(-Mathf.Max(0f, t - 1.5f) * 2f);
            float a = Mathf.Sin(t * 55f * 6.28f);
            float b = Mathf.Sin(t * 58.3f * 6.28f);
            float c = Mathf.Sin(t * 82.4f * 6.28f) * 0.5f;
            d[i] = (a + b + c) * 0.3f * env + Noise(r) * 0.02f * env;
        }

        return d;
    }
}
