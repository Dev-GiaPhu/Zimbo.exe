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
        HordeHorn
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
            case Kind.HordeHorn: return 0.9f;
            case Kind.Hit: return 0.55f;
            case Kind.Xp: return 0.4f;
            case Kind.Click: return 0.5f;
            default: return 0.7f;
        }
    }

    private static AudioSource NextSource()
    {
        if (pool == null || pool.Length == 0 || !pool[0])
        {
            GameObject root = new GameObject("Zimbo SFX");
            Object.DontDestroyOnLoad(root);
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

    private static AudioClip GetClip(Kind kind)
    {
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
            case Kind.PistolShot: return Gunshot(r, 0.22f, 140f, 0.9f, 3200f);
            case Kind.RifleShot: return Gunshot(r, 0.2f, 110f, 1f, 2600f);
            case Kind.ShotgunShot: return Gunshot(r, 0.42f, 70f, 1f, 1600f);
            case Kind.MeleeSwing: return Whoosh(r, 0.2f);
            case Kind.Hit: return Thud(r, 0.12f, 160f, 0.8f);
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
            case Kind.HordeHorn: return Sweep(2.2f, 150f, 95f, 0.6f); // còi trầm, kéo dài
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

        for (int i = 0; i < d.Length; i++)
        {
            float t = (float)i / SampleRate;
            float env = Mathf.Exp(-t * 28f);
            float tone = Mathf.Sin(t * hz * 6.28f * (1f - t * 2f));
            d[i] = (tone * 0.8f + Noise(r) * 0.3f * Mathf.Exp(-t * 60f)) * env * gain;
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
