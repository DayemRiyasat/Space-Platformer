using UnityEngine;

// The project ships with no audio files, so every sound here is synthesised
// into an AudioClip at startup: short subtractive blips for the SFX and a
// looping pad for the ambience. Swap in real .wav assets later by assigning
// them to the matching fields and skipping the generator.
[RequireComponent(typeof(AudioSource))]
public class AudioDirector : MonoBehaviour
{
    [Header("Mix")]
    [SerializeField, Range(0f, 1f)] float sfxVolume = 0.55f;
    [SerializeField, Range(0f, 1f)] float musicVolume = 0.22f;

    [Header("Optional overrides (leave empty to synthesise)")]
    [SerializeField] AudioClip jumpOverride;
    [SerializeField] AudioClip landOverride;
    [SerializeField] AudioClip deathOverride;

    AudioSource sfx;
    AudioSource music;

    AudioClip jump, doubleJump, land, dash, death, checkpoint, collect, goal, ambience;

    const int Rate = 44100;

    void Awake()
    {
        sfx = GetComponent<AudioSource>();
        sfx.playOnAwake = false;
        sfx.spatialBlend = 0f;
        sfx.volume = sfxVolume;

        music = gameObject.AddComponent<AudioSource>();
        music.playOnAwake = false;
        music.loop = true;
        music.spatialBlend = 0f;
        music.volume = musicVolume;

        BuildClips();

        music.clip = ambience;
        music.Play();
    }

    void OnEnable()
    {
        GameEvents.Jumped += OnJump;
        GameEvents.DoubleJumped += OnDoubleJump;
        GameEvents.Landed += OnLand;
        GameEvents.Dashed += OnDash;
        GameEvents.Died += OnDeath;
        GameEvents.CheckpointReached += OnCheckpoint;
        GameEvents.Collected += OnCollect;
        GameEvents.Finished += OnFinish;
    }

    void OnDisable()
    {
        GameEvents.Jumped -= OnJump;
        GameEvents.DoubleJumped -= OnDoubleJump;
        GameEvents.Landed -= OnLand;
        GameEvents.Dashed -= OnDash;
        GameEvents.Died -= OnDeath;
        GameEvents.CheckpointReached -= OnCheckpoint;
        GameEvents.Collected -= OnCollect;
        GameEvents.Finished -= OnFinish;
    }

    void OnJump(Vector3 at) { Play(jump, 1f); }
    void OnDoubleJump(Vector3 at) { Play(doubleJump, 0.9f); }
    void OnDash(Vector3 at) { Play(dash, 0.85f); }
    void OnDeath(Vector3 at) { Play(death, 1f); }
    void OnCheckpoint(string label, Vector3 at) { Play(checkpoint, 0.9f); }
    void OnCollect(Vector3 at) { Play(collect, 0.75f); }
    void OnFinish() { Play(goal, 1f); }

    void OnLand(Vector3 at, float impact)
    {
        Play(land, Mathf.Clamp(impact / 18f, 0.25f, 1f));
    }

    void Play(AudioClip clip, float volume)
    {
        if (clip != null) sfx.PlayOneShot(clip, volume);
    }

    // ---------- synthesis ----------

    void BuildClips()
    {
        jump = jumpOverride != null ? jumpOverride : Sweep("sfx_jump", 0.18f, 380f, 780f, Wave.Sine, 13f, 0.35f);
        doubleJump = Sweep("sfx_double", 0.16f, 580f, 1180f, Wave.Sine, 14f, 0.3f);
        land = landOverride != null ? landOverride : BuildLand();
        dash = BuildDash();
        death = deathOverride != null ? deathOverride : Sweep("sfx_death", 0.55f, 420f, 70f, Wave.Square, 4.5f, 0f);
        checkpoint = Arpeggio("sfx_checkpoint", new[] { 784f, 1175f }, 0.2f, 0.22f);
        collect = Arpeggio("sfx_collect", new[] { 1047f, 1319f, 1568f }, 0.075f, 0.05f);
        goal = Chord("sfx_goal", new[] { 523.25f, 659.25f, 783.99f, 1046.5f }, 1.8f);
        ambience = BuildAmbience(16f);
    }

    enum Wave { Sine, Square, Saw, Triangle }

    static float Osc(Wave wave, float phase01)
    {
        switch (wave)
        {
            case Wave.Square: return phase01 < 0.5f ? 1f : -1f;
            case Wave.Saw: return phase01 * 2f - 1f;
            case Wave.Triangle: return 4f * Mathf.Abs(phase01 - 0.5f) - 1f;
            default: return Mathf.Sin(phase01 * Mathf.PI * 2f);
        }
    }

    static AudioClip FromSamples(string name, float[] data)
    {
        var clip = AudioClip.Create(name, data.Length, 1, Rate, false);
        clip.SetData(data, 0);
        return clip;
    }

    // Frequency glide with an exponential decay envelope.
    static AudioClip Sweep(string name, float duration, float startHz, float endHz, Wave wave, float decay, float noiseMix)
    {
        int count = Mathf.CeilToInt(duration * Rate);
        var data = new float[count];
        float phase = 0f;
        uint rng = 0x9E3779B9;

        for (int i = 0; i < count; i++)
        {
            float t = i / (float)Rate;
            float u = t / duration;
            float hz = Mathf.Lerp(startHz, endHz, u);

            phase += hz / Rate;
            if (phase >= 1f) phase -= 1f;

            float value = Osc(wave, phase);
            if (noiseMix > 0f) value = Mathf.Lerp(value, NextNoise(ref rng), noiseMix * (1f - u));

            data[i] = value * Mathf.Exp(-t * decay) * Fade(i, count);
        }
        return FromSamples(name, data);
    }

    static AudioClip BuildLand()
    {
        float duration = 0.2f;
        int count = Mathf.CeilToInt(duration * Rate);
        var data = new float[count];
        float phase = 0f;
        uint rng = 0x1234567;
        float lowpass = 0f;

        for (int i = 0; i < count; i++)
        {
            float t = i / (float)Rate;
            float hz = Mathf.Lerp(160f, 55f, t / duration);
            phase += hz / Rate;
            if (phase >= 1f) phase -= 1f;

            // One-pole filtered noise gives the thump some grit without a hiss.
            lowpass += (NextNoise(ref rng) - lowpass) * 0.22f;

            float thump = Mathf.Sin(phase * Mathf.PI * 2f) * Mathf.Exp(-t * 24f);
            float grit = lowpass * Mathf.Exp(-t * 46f) * 0.7f;
            data[i] = (thump + grit) * Fade(i, count);
        }
        return FromSamples("sfx_land", data);
    }

    static AudioClip BuildDash()
    {
        float duration = 0.28f;
        int count = Mathf.CeilToInt(duration * Rate);
        var data = new float[count];
        uint rng = 0xABCDEF;
        float band = 0f, prev = 0f;

        for (int i = 0; i < count; i++)
        {
            float t = i / (float)Rate;
            float u = t / duration;

            float noise = NextNoise(ref rng);
            // Sweeping bandpass-ish shape: bright at the start, dark at the end.
            float cutoff = Mathf.Lerp(0.55f, 0.06f, u);
            band += (noise - band) * cutoff;
            float shaped = band - prev * 0.5f;
            prev = band;

            float envelope = Mathf.Sin(Mathf.Clamp01(u * 3f) * Mathf.PI * 0.5f) * Mathf.Exp(-t * 8f);
            data[i] = shaped * envelope * 1.6f * Fade(i, count);
        }
        return FromSamples("sfx_dash", data);
    }

    static AudioClip Arpeggio(string name, float[] notes, float noteLength, float gap)
    {
        float step = noteLength + gap;
        int count = Mathf.CeilToInt(notes.Length * step * Rate);
        var data = new float[count];

        for (int n = 0; n < notes.Length; n++)
        {
            int offset = Mathf.RoundToInt(n * step * Rate);
            int length = Mathf.Min(Mathf.CeilToInt(noteLength * Rate), count - offset);
            float phase = 0f;

            for (int i = 0; i < length; i++)
            {
                float t = i / (float)Rate;
                phase += notes[n] / Rate;
                if (phase >= 1f) phase -= 1f;

                float tone = Mathf.Sin(phase * Mathf.PI * 2f) * 0.8f
                           + Mathf.Sin(phase * Mathf.PI * 4f) * 0.2f;
                data[offset + i] += tone * Mathf.Exp(-t * 11f) * 0.7f;
            }
        }

        for (int i = 0; i < count; i++) data[i] *= Fade(i, count);
        return FromSamples(name, data);
    }

    static AudioClip Chord(string name, float[] notes, float duration)
    {
        int count = Mathf.CeilToInt(duration * Rate);
        var data = new float[count];
        var phases = new float[notes.Length];

        for (int i = 0; i < count; i++)
        {
            float t = i / (float)Rate;
            float attack = Mathf.Clamp01(t / 0.04f);
            float envelope = attack * Mathf.Exp(-t * 2.1f);
            float sum = 0f;

            for (int n = 0; n < notes.Length; n++)
            {
                phases[n] += notes[n] / Rate;
                if (phases[n] >= 1f) phases[n] -= 1f;
                sum += Mathf.Sin(phases[n] * Mathf.PI * 2f);
            }

            data[i] = sum / notes.Length * envelope * Fade(i, count);
        }
        return FromSamples(name, data);
    }

    // Slow minor pad. Every frequency is rounded so it completes a whole number
    // of cycles inside the loop, which is what makes the seam inaudible.
    static AudioClip BuildAmbience(float duration)
    {
        int count = Mathf.CeilToInt(duration * Rate);
        var data = new float[count];

        float[] notes = { 110f, 130.81f, 164.81f, 196f, 220f, 329.63f };
        float[] gains = { 0.30f, 0.22f, 0.20f, 0.16f, 0.12f, 0.07f };

        var voices = new float[notes.Length * 2];
        var voiceHz = new float[notes.Length * 2];
        var voiceLfo = new float[notes.Length * 2];

        for (int n = 0; n < notes.Length; n++)
        {
            // Two slightly detuned copies per note for a chorused, wide pad.
            voiceHz[n * 2] = Quantise(notes[n] * 0.999f, duration);
            voiceHz[n * 2 + 1] = Quantise(notes[n] * 1.001f, duration);
            voiceLfo[n * 2] = Quantise(0.05f + n * 0.017f, duration);
            voiceLfo[n * 2 + 1] = Quantise(0.07f + n * 0.013f, duration);
        }

        for (int i = 0; i < count; i++)
        {
            float t = i / (float)Rate;
            float sum = 0f;

            for (int v = 0; v < voices.Length; v++)
            {
                voices[v] += voiceHz[v] / Rate;
                if (voices[v] >= 1f) voices[v] -= 1f;

                float swell = 0.55f + 0.45f * Mathf.Sin(t * voiceLfo[v] * Mathf.PI * 2f);
                sum += Mathf.Sin(voices[v] * Mathf.PI * 2f) * gains[v / 2] * swell;
            }

            data[i] = Mathf.Clamp(sum * 0.5f, -1f, 1f);
        }
        return FromSamples("music_ambience", data);
    }

    // Round a frequency to the nearest whole cycle count over the loop length.
    static float Quantise(float hz, float loopSeconds)
    {
        float cycles = Mathf.Max(1f, Mathf.Round(hz * loopSeconds));
        return cycles / loopSeconds;
    }

    // Tiny fade at both ends so no clip starts or stops on a click.
    static float Fade(int index, int count)
    {
        int ramp = Mathf.Min(220, count / 8);
        if (ramp <= 0) return 1f;
        if (index < ramp) return index / (float)ramp;
        if (index > count - ramp) return (count - index) / (float)ramp;
        return 1f;
    }

    static float NextNoise(ref uint state)
    {
        state ^= state << 13;
        state ^= state >> 17;
        state ^= state << 5;
        return (state / (float)uint.MaxValue) * 2f - 1f;
    }
}
