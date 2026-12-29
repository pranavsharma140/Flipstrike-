using UnityEngine;

namespace FlipStrike
{
    /// <summary>
    /// Synthesizes clean, royalty-free, WebGL-safe sporty SFX procedurally at runtime.
    /// Zero external audio downloads or copyrighted files required.
    /// </summary>
    public class ProceduralAudio : MonoBehaviour
    {
        private AudioSource _source;
        private AudioClip _startClip;
        private AudioClip _hitClip;
        private AudioClip _streakHitClip;
        private AudioClip _missClip;
        private AudioClip _tickClip;
        private AudioClip _winClip;
        private AudioClip _timeoutClip;
        private AudioClip _cueClip;

        private const int SampleRate = 22050;

        private void Awake()
        {
            _source = gameObject.AddComponent<AudioSource>();
            _source.playOnAwake = false;
            _source.spatialBlend = 0f;

            _startClip = CreateToneSweep("SFX_Start", 0.24f, 330f, 660f, 0.22f);
            _hitClip = CreateChordPop("SFX_Hit", 0.42f, new[] { 523.25f, 659.25f, 783.99f }, 0.30f);
            _streakHitClip = CreateChordPop("SFX_StreakHit", 0.52f, new[] { 587.33f, 739.99f, 880f, 1174.66f }, 0.32f);
            _missClip = CreateWaterPlop("SFX_Miss", 0.22f, 0.24f);
            _tickClip = CreateToneSweep("SFX_Tick", 0.08f, 920f, 740f, 0.18f);
            _winClip = CreateFanfare("SFX_Win", 0.78f, 0.28f);
            _timeoutClip = CreateToneSweep("SFX_Timeout", 0.45f, 440f, 220f, 0.22f);
            _cueClip = CreateToneSweep("SFX_Cue", 0.11f, 660f, 740f, 0.10f);
        }

        public void PlayStart() => PlayClip(_startClip);
        public void PlayHit(int streak) => PlayClip(streak >= 2 ? _streakHitClip : _hitClip);
        public void PlayMiss() => PlayClip(_missClip);
        public void PlayTick() => PlayClip(_tickClip);
        public void PlayComplete(bool completedAll) => PlayClip(completedAll ? _winClip : _timeoutClip);
        public void PlayCue() => PlayClip(_cueClip);

        private void PlayClip(AudioClip clip)
        {
            if (_source != null && clip != null)
            {
                _source.PlayOneShot(clip);
            }
        }

        private static AudioClip CreateToneSweep(string name, float duration, float fStart, float fEnd, float gain)
        {
            int count = Mathf.CeilToInt(SampleRate * duration);
            float[] data = new float[count];
            float phase = 0f;
            for (int i = 0; i < count; i++)
            {
                float u = (float)i / count;
                float env = Mathf.Sin(Mathf.Clamp01(u * 12f) * Mathf.PI * 0.5f) * Mathf.Pow(1f - u, 1.8f);
                float freq = Mathf.Lerp(fStart, fEnd, u);
                phase += (2f * Mathf.PI * freq) / SampleRate;
                data[i] = Mathf.Sin(phase) * env * gain;
            }
            AudioClip clip = AudioClip.Create(name, count, 1, SampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }

        private static AudioClip CreateChordPop(string name, float duration, float[] freqs, float gain)
        {
            int count = Mathf.CeilToInt(SampleRate * duration);
            float[] data = new float[count];
            float inv = 1f / freqs.Length;
            for (int i = 0; i < count; i++)
            {
                float t = (float)i / SampleRate;
                float u = (float)i / count;
                float env = Mathf.Min(1f, t / 0.012f) * Mathf.Pow(1f - u, 2.1f);
                float sum = 0f;
                for (int f = 0; f < freqs.Length; f++)
                {
                    sum += Mathf.Sin(2f * Mathf.PI * freqs[f] * t);
                }
                // Crisp splash pop transient at t < 0.045s
                float noise = (Mathf.PerlinNoise(t * 2400f, 1.7f) * 2f - 1f) * Mathf.Exp(-t * 65f) * 0.55f;
                data[i] = (sum * inv * env + noise) * gain;
            }
            AudioClip clip = AudioClip.Create(name, count, 1, SampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }

        private static AudioClip CreateWaterPlop(string name, float duration, float gain)
        {
            int count = Mathf.CeilToInt(SampleRate * duration);
            float[] data = new float[count];
            float phase = 0f;
            for (int i = 0; i < count; i++)
            {
                float t = (float)i / SampleRate;
                float u = (float)i / count;
                float env = Mathf.Min(1f, t / 0.010f) * Mathf.Pow(1f - u, 2.4f);
                float freq = Mathf.Lerp(210f, 430f, Mathf.Pow(u, 0.45f));
                phase += (2f * Mathf.PI * freq) / SampleRate;
                float bubble = Mathf.Sin(phase) * env;
                float splash = (Mathf.PerlinNoise(t * 1900f, 3.3f) * 2f - 1f) * Mathf.Exp(-t * 28f) * 0.35f;
                data[i] = (bubble + splash) * gain;
            }
            AudioClip clip = AudioClip.Create(name, count, 1, SampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }

        private static AudioClip CreateFanfare(string name, float duration, float gain)
        {
            int count = Mathf.CeilToInt(SampleRate * duration);
            float[] data = new float[count];
            float[] notes = { 523.25f, 659.25f, 783.99f, 1046.5f };
            float[] starts = { 0f, 0.11f, 0.22f, 0.33f };
            for (int i = 0; i < count; i++)
            {
                float t = (float)i / SampleRate;
                float sample = 0f;
                for (int n = 0; n < notes.Length; n++)
                {
                    float nt = t - starts[n];
                    if (nt < 0f) continue;
                    float noteDur = n == notes.Length - 1 ? 0.45f : 0.28f;
                    if (nt > noteDur) continue;
                    float env = Mathf.Min(1f, nt / 0.015f) * Mathf.Pow(1f - nt / noteDur, 1.5f);
                    sample += (Mathf.Sin(2f * Mathf.PI * notes[n] * nt) + 0.25f * Mathf.Sin(4f * Mathf.PI * notes[n] * nt)) * env * 0.32f;
                }
                data[i] = Mathf.Clamp(sample * gain * 1.4f, -0.95f, 0.95f);
            }
            AudioClip clip = AudioClip.Create(name, count, 1, SampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }
    }
}
