using UnityEngine;

/// <summary>
/// Nhạc nền tự tổng hợp lúc chạy (không cần file âm thanh):
/// - Menu: pad ấm + bass + arpeggio có tiếng vọng (La thứ, 72 BPM).
/// - Trong World: nền u tối hơn, chậm hơn, gió nhẹ, nốt thưa.
/// Vòng lặp liền mạch, chuyển nhạc bằng cross-fade.
/// Âm lượng lưu chung (PlayerPrefs) cho menu chính và menu tạm dừng.
/// Tự khởi tạo, không cần đặt vào Scene.
/// </summary>
public sealed class ZimboMusic : MonoBehaviour
{
    private const string VolumeKey = "Zimbo.MusicVolume";
    private const int SampleRate = 22050;
    private const float FadeSeconds = 2.5f;

    private static float volume = -1f;
    private static ZimboMusic instance;

    private AudioSource[] sources;
    private int active;
    private AudioClip menuClip;
    private AudioClip worldClip;
    private AudioClip wanted;
    private AudioListener fallbackListener;
    private float nextListenerCheck;

    public static float Volume
    {
        get
        {
            if (volume < 0f)
                volume = PlayerPrefs.GetFloat(VolumeKey, 0.5f);

            return volume;
        }
        set
        {
            volume = Mathf.Clamp01(value);
            PlayerPrefs.SetFloat(VolumeKey, volume);
        }
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Bootstrap()
    {
#if UNITY_SERVER
        return;
#else
        if (Application.isBatchMode || instance)
            return;

        GameObject host = new GameObject("Zimbo Music (Auto)");
        DontDestroyOnLoad(host);
        instance = host.AddComponent<ZimboMusic>();
#endif
    }

    private void Awake()
    {
        sources = new AudioSource[2];

        for (int i = 0; i < 2; i++)
        {
            AudioSource source = gameObject.AddComponent<AudioSource>();
            source.loop = true;
            source.playOnAwake = false;
            source.spatialBlend = 0f;
            source.volume = 0f;
            source.priority = 0;
            sources[i] = source;
        }
    }

    private void Update()
    {
        EnsureListener();

        // Soạn sẵn nhạc World khi đang ở menu (tránh khựng lúc vào World).
        if (!worldClip && Time.unscaledTime > 3f)
            worldClip = Compose(true);

        bool inWorld = ZimboOnlinePlayerProgression.Local;
        AudioClip target = inWorld ? WorldClip : MenuClip;

        if (target != wanted)
        {
            wanted = target;
            active = 1 - active;
            sources[active].clip = target;
            sources[active].volume = 0f;
            sources[active].Play();
        }

        float master = Volume * 0.55f;
        float step = Time.unscaledDeltaTime / FadeSeconds;

        for (int i = 0; i < 2; i++)
        {
            AudioSource source = sources[i];
            float goal = i == active ? master : 0f;

            // Đổi âm lượng trong cài đặt: áp dụng gần như ngay.
            float speed = i == active && source.volume > goal ? 4f : 1f;
            source.volume = Mathf.MoveTowards(source.volume, goal, step * Mathf.Max(master, 0.05f) * speed * 1.5f);

            if (i != active && source.isPlaying && source.volume <= 0.001f)
                source.Stop();
        }
    }

    // Scene menu không có AudioListener nên không nghe được gì: tự gắn một cái
    // khi Scene thiếu, gỡ ra khi Scene đã có (camera World) để tránh trùng.
    private void EnsureListener()
    {
        if (Time.unscaledTime < nextListenerCheck)
            return;

        nextListenerCheck = Time.unscaledTime + 0.5f;
        bool other = false;

        foreach (AudioListener listener in FindObjectsByType<AudioListener>(FindObjectsSortMode.None))
        {
            if (listener != fallbackListener && listener.isActiveAndEnabled)
            {
                other = true;
                break;
            }
        }

        if (!fallbackListener)
            fallbackListener = gameObject.AddComponent<AudioListener>();

        fallbackListener.enabled = !other;
    }

    private AudioClip MenuClip => menuClip ? menuClip : (menuClip = Compose(false));
    private AudioClip WorldClip => worldClip ? worldClip : (worldClip = Compose(true));

    // ==================================================
    // TỔNG HỢP
    // ==================================================

    private static float Midi(int note)
    {
        return 440f * Mathf.Pow(2f, (note - 69) / 12f);
    }

    private static AudioClip Compose(bool world)
    {
        float bpm = world ? 56f : 72f;
        float beat = 60f / bpm;
        const int beatsPerChord = 4;

        int[][] chords = world
            ? new[] { new[] { 57, 60, 64 }, new[] { 55, 59, 64 }, new[] { 57, 60, 65 }, new[] { 56, 59, 64 } }
            : new[] { new[] { 57, 60, 64 }, new[] { 57, 60, 65 }, new[] { 55, 60, 64 }, new[] { 55, 59, 62 } };

        int[] roots = world ? new[] { 45, 40, 41, 40 } : new[] { 45, 41, 48, 43 };

        int chordCount = chords.Length * 2;
        float chordSeconds = beat * beatsPerChord;
        int length = Mathf.RoundToInt(chordSeconds * chordCount * SampleRate);

        float[] pad = new float[length];
        float[] arp = new float[length];
        float[] mix = new float[length];
        System.Random random = new System.Random(world ? 913 : 377);

        int chordSamples = Mathf.RoundToInt(chordSeconds * SampleRate);

        for (int c = 0; c < chordCount; c++)
        {
            int[] chord = chords[c % chords.Length];
            int start = c * chordSamples;
            int span = chordSamples + SampleRate * 2; // đuôi ngân tràn sang hợp âm sau

            // ---- Pad: 3 nốt, 2 giọng lệch nhẹ, bồi âm mềm ----
            foreach (int note in chord)
            {
                float f = Midi(note);

                for (int v = 0; v < 2; v++)
                {
                    float detune = f * (v == 0 ? 0.997f : 1.003f);
                    float phase = (float)random.NextDouble() * 6.283f;

                    for (int i = 0; i < span; i++)
                    {
                        float t = i / (float)SampleRate;
                        float attack = Mathf.Clamp01(t / 0.9f);
                        float release = i < chordSamples ? 1f : 1f - (i - chordSamples) / (float)(SampleRate * 2);
                        float env = attack * release;
                        float w = 6.2831853f * detune * t + phase;
                        float s = Mathf.Sin(w) + 0.35f * Mathf.Sin(2f * w) + 0.12f * Mathf.Sin(3f * w);
                        pad[(start + i) % length] += s * env * 0.05f;
                    }
                }
            }

            // ---- Bass: nốt gốc, nhấn phách 1 và 3 ----
            float bf = Midi(roots[c % roots.Length] - 12);

            for (int b = 0; b < beatsPerChord; b += 2)
            {
                int bStart = start + Mathf.RoundToInt(b * beat * SampleRate);
                int bLen = Mathf.RoundToInt(beat * 2f * SampleRate);

                for (int i = 0; i < bLen; i++)
                {
                    float t = i / (float)SampleRate;
                    float env = Mathf.Clamp01(t / 0.03f) * Mathf.Exp(-t * (world ? 0.9f : 1.6f));
                    float s = Mathf.Sin(6.2831853f * bf * t) + 0.25f * Mathf.Sin(6.2831853f * bf * 2f * t);
                    mix[(bStart + i) % length] += s * env * 0.16f;
                }
            }

            // ---- Arpeggio (menu: móc 8 nốt; world: 2 nốt thưa) ----
            int[] pattern = world ? new[] { 0, -1, -1, -1, 2, -1, -1, -1 } : new[] { 0, 2, 1, 2, 3, 2, 1, 2 };
            float step = beat * 0.5f;

            for (int k = 0; k < pattern.Length; k++)
            {
                if (pattern[k] < 0)
                    continue;

                int idx = pattern[k];
                int note = idx == 3 ? chord[0] + 12 : chord[idx];
                float f = Midi(note + 12);
                int nStart = start + Mathf.RoundToInt(k * step * SampleRate);
                int nLen = Mathf.RoundToInt(SampleRate * (world ? 2.2f : 1.1f));

                for (int i = 0; i < nLen; i++)
                {
                    float t = i / (float)SampleRate;
                    float env = Mathf.Clamp01(t / 0.004f) * Mathf.Exp(-t * (world ? 2.2f : 4.5f));
                    // Tam giác mềm (giống tiếng pluck 8-bit đã lọc).
                    float x = f * t;
                    float tri = 4f * Mathf.Abs(x - Mathf.Floor(x + 0.5f)) - 1f;
                    float s = 0.6f * tri + 0.4f * Mathf.Sin(6.2831853f * f * t);
                    arp[(nStart + i) % length] += s * env * (world ? 0.07f : 0.06f);
                }
            }
        }

        // ---- Tiếng vọng cho arpeggio (lặp 2 vòng để nối liền mạch) ----
        int delay = Mathf.RoundToInt(beat * 0.75f * SampleRate);

        for (int pass = 0; pass < 2; pass++)
        {
            for (int i = 0; i < length; i++)
                arp[i] += arp[(i - delay + length) % length] * 0.32f * (pass == 0 ? 1f : 0.5f);
        }

        // ---- Gió (chỉ trong World): nhiễu lọc thấp, dâng hạ chậm ----
        float wind = 0f;

        for (int i = 0; i < length; i++)
        {
            float t = i / (float)SampleRate;
            float value = pad[i] + arp[i] + mix[i];

            if (world)
            {
                float noise = (float)random.NextDouble() * 2f - 1f;
                wind += (noise - wind) * 0.02f;
                float swell = 0.5f + 0.5f * Mathf.Sin(6.2831853f * t / (length / (float)SampleRate) * 3f);
                value += wind * 0.35f * (0.4f + 0.6f * swell);
            }

            mix[i] = value;
        }

        // Chuẩn hóa đỉnh và làm mềm (tránh vỡ tiếng).
        float peak = 0.0001f;

        for (int i = 0; i < length; i++)
            peak = Mathf.Max(peak, Mathf.Abs(mix[i]));

        float gain = 0.8f / peak;

        for (int i = 0; i < length; i++)
        {
            float x = mix[i] * gain;
            mix[i] = x / (1f + Mathf.Abs(x) * 0.25f);
        }

        AudioClip clip = AudioClip.Create(world ? "Music_World" : "Music_Menu", length, 1, SampleRate, false);
        clip.SetData(mix, 0);
        return clip;
    }
}
