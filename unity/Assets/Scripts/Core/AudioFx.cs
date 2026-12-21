// Sound effects. Every sound is synthesised at start-up so the project needs no audio files.
// To use your own, drop a clip at Assets/Resources/Audio/<name> (for example Audio/dice.wav);
// it replaces the built-in one. Assets/Resources/Audio/music is played as a loop when present.
using System;
using System.Collections.Generic;
using UnityEngine;

namespace Ludo
{
    public enum Sfx { Click, Dice, Hop, Capture, Home, Win, Lose, Turn, Six, Coin, Error, Pop, Whoosh, Tick }

    public static class AudioFx
    {
        const int Rate = 44100;
        static AudioSource source, musicSource;
        static readonly Dictionary<Sfx, AudioClip> clips = new Dictionary<Sfx, AudioClip>();
        static System.Random rng = new System.Random(7);

        public static void Init(GameObject host)
        {
            source = host.AddComponent<AudioSource>();
            source.playOnAwake = false;
            musicSource = host.AddComponent<AudioSource>();
            musicSource.playOnAwake = false;
            musicSource.loop = true;
            musicSource.volume = 0.35f;
            RefreshMusic();
        }

        public static void RefreshMusic()
        {
            if (musicSource == null) return;
            var clip = Resources.Load<AudioClip>("Audio/music");
            if (clip == null || !Prefs.Music)
            {
                musicSource.Stop();
                return;
            }
            if (musicSource.clip != clip) musicSource.clip = clip;
            if (!musicSource.isPlaying) musicSource.Play();
        }

        public static void Play(Sfx s, float volume = 1f, float pitch = 1f)
        {
            if (source == null || !Prefs.Sound) return;
            source.pitch = pitch;
            source.PlayOneShot(Get(s), volume);
        }

        public static void Vibrate()
        {
            if (!Prefs.Vibration) return;
#if (UNITY_ANDROID || UNITY_IOS) && !UNITY_EDITOR
            Handheld.Vibrate();
#endif
        }

        static AudioClip Get(Sfx s)
        {
            AudioClip c;
            if (clips.TryGetValue(s, out c) && c != null) return c;
            c = Resources.Load<AudioClip>("Audio/" + s.ToString().ToLowerInvariant());
            if (c == null) c = Make(s);
            clips[s] = c;
            return c;
        }

        static AudioClip Make(Sfx s)
        {
            switch (s)
            {
                case Sfx.Click: return Tone("click", 0.05f, f => 1100, Env(0.002f, 0.045f), 0.35f, Wave.Sine);
                case Sfx.Pop: return Tone("pop", 0.09f, f => Mathf.Lerp(500, 1100, f), Env(0.003f, 0.08f), 0.4f, Wave.Sine);
                case Sfx.Tick: return Tone("tick", 0.04f, f => 1800, Env(0.001f, 0.035f), 0.25f, Wave.Triangle);
                case Sfx.Hop: return Tone("hop", 0.08f, f => Mathf.Lerp(520, 880, f), Env(0.004f, 0.07f), 0.35f, Wave.Triangle);
                case Sfx.Whoosh: return Noise("whoosh", 0.25f, 0.18f, true);
                case Sfx.Dice: return DiceRattle();
                case Sfx.Capture: return Mix("capture", 0.45f,
                    Tone(null, 0.42f, f => Mathf.Lerp(760, 180, f), Env(0.005f, 0.4f), 0.45f, Wave.Square),
                    Noise(null, 0.2f, 0.25f, false));
                case Sfx.Home: return Notes("home", new[] { 523.25f, 659.25f, 783.99f, 1046.5f }, 0.09f, 0.45f);
                case Sfx.Six: return Notes("six", new[] { 880f, 1174.66f, 1567.98f }, 0.06f, 0.35f);
                case Sfx.Turn: return Notes("turn", new[] { 659.25f, 987.77f }, 0.11f, 0.35f);
                case Sfx.Coin: return Notes("coin", new[] { 1318.5f, 1975.5f }, 0.07f, 0.35f);
                case Sfx.Error: return Tone("error", 0.22f, f => 140, Env(0.01f, 0.2f), 0.35f, Wave.Square);
                case Sfx.Lose: return Notes("lose", new[] { 523.25f, 466.16f, 392f, 311.13f }, 0.16f, 0.35f);
                case Sfx.Win: return Fanfare();
                default: return Tone("blip", 0.05f, f => 800, Env(0.002f, 0.04f), 0.3f, Wave.Sine);
            }
        }

        enum Wave { Sine, Square, Triangle }

        static Func<float, float> Env(float attack, float release)
        {
            return t => t < attack ? t / attack : Mathf.Exp(-(t - attack) / Mathf.Max(0.001f, release) * 3f);
        }

        static float Osc(Wave w, float phase)
        {
            switch (w)
            {
                case Wave.Square: return Mathf.Sin(phase) >= 0 ? 0.6f : -0.6f;
                case Wave.Triangle: return 2f / Mathf.PI * Mathf.Asin(Mathf.Sin(phase));
                default: return Mathf.Sin(phase);
            }
        }

        static float[] ToneData(float length, Func<float, float> freq, Func<float, float> env, float gain, Wave w)
        {
            int n = Mathf.CeilToInt(length * Rate);
            var data = new float[n];
            float phase = 0;
            for (int i = 0; i < n; i++)
            {
                float t = (float)i / Rate;
                phase += 2f * Mathf.PI * freq(t / length) / Rate;
                data[i] = Osc(w, phase) * env(t) * gain;
            }
            return data;
        }

        static AudioClip Tone(string name, float length, Func<float, float> freq, Func<float, float> env, float gain, Wave w)
        {
            return Clip(name ?? "tone", ToneData(length, freq, env, gain, w));
        }

        static AudioClip Noise(string name, float length, float gain, bool swell)
        {
            int n = Mathf.CeilToInt(length * Rate);
            var data = new float[n];
            float lp = 0;
            for (int i = 0; i < n; i++)
            {
                float t = (float)i / n;
                float env = swell ? Mathf.Sin(t * Mathf.PI) : Mathf.Exp(-t * 6f);
                float white = (float)(rng.NextDouble() * 2 - 1);
                lp += (white - lp) * 0.25f;
                data[i] = lp * env * gain;
            }
            return Clip(name ?? "noise", data);
        }

        static AudioClip DiceRattle()
        {
            int n = Mathf.CeilToInt(0.55f * Rate);
            var data = new float[n];
            float[] hits = { 0f, 0.07f, 0.13f, 0.2f, 0.26f, 0.33f, 0.41f, 0.47f };
            foreach (var h in hits)
            {
                int start = Mathf.FloorToInt((h + (float)rng.NextDouble() * 0.02f) * Rate);
                float pitch = 1800 + (float)rng.NextDouble() * 1600;
                float amp = 0.5f * (1f - h * 1.2f);
                int len = (int)(0.035f * Rate);
                float phase = 0;
                for (int i = 0; i < len && start + i < n; i++)
                {
                    float t = (float)i / Rate;
                    phase += 2f * Mathf.PI * pitch / Rate;
                    float noise = (float)(rng.NextDouble() * 2 - 1);
                    data[start + i] += (Mathf.Sin(phase) * 0.6f + noise * 0.4f) * Mathf.Exp(-t * 120f) * amp;
                }
            }
            return Clip("dice", data);
        }

        static AudioClip Notes(string name, float[] freqs, float step, float gain)
        {
            float length = step * freqs.Length + 0.3f;
            int n = Mathf.CeilToInt(length * Rate);
            var data = new float[n];
            for (int k = 0; k < freqs.Length; k++)
            {
                int start = Mathf.FloorToInt(k * step * Rate);
                float phase = 0;
                for (int i = 0; start + i < n; i++)
                {
                    float t = (float)i / Rate;
                    phase += 2f * Mathf.PI * freqs[k] / Rate;
                    float env = (t < 0.005f ? t / 0.005f : 1f) * Mathf.Exp(-t * 7f);
                    data[start + i] += (Mathf.Sin(phase) + 0.3f * Mathf.Sin(phase * 2f)) * env * gain * 0.6f;
                }
            }
            return Clip(name, data);
        }

        static AudioClip Fanfare()
        {
            float[] f = { 523.25f, 523.25f, 523.25f, 659.25f, 783.99f, 659.25f, 783.99f, 1046.5f };
            float[] d = { 0.12f, 0.12f, 0.12f, 0.3f, 0.18f, 0.12f, 0.18f, 0.7f };
            float total = 0;
            foreach (var x in d) total += x;
            int n = Mathf.CeilToInt((total + 0.5f) * Rate);
            var data = new float[n];
            float at = 0;
            for (int k = 0; k < f.Length; k++)
            {
                int start = Mathf.FloorToInt(at * Rate);
                int len = Mathf.FloorToInt((d[k] + 0.4f) * Rate);
                float phase = 0;
                for (int i = 0; i < len && start + i < n; i++)
                {
                    float t = (float)i / Rate;
                    phase += 2f * Mathf.PI * f[k] / Rate;
                    float env = (t < 0.01f ? t / 0.01f : 1f) * Mathf.Exp(-t * 3.5f);
                    float v = Mathf.Sin(phase) * 0.5f + Mathf.Sin(phase * 2f) * 0.25f + Mathf.Sin(phase * 3f) * 0.12f;
                    data[start + i] += v * env * 0.4f;
                }
                at += d[k];
            }
            return Clip("win", data);
        }

        static AudioClip Mix(string name, float length, params AudioClip[] parts)
        {
            int n = Mathf.CeilToInt(length * Rate);
            var data = new float[n];
            foreach (var p in parts)
            {
                var buf = new float[p.samples];
                p.GetData(buf, 0);
                for (int i = 0; i < buf.Length && i < n; i++) data[i] += buf[i];
            }
            return Clip(name, data);
        }

        static AudioClip Clip(string name, float[] data)
        {
            float peak = 0;
            foreach (var v in data) peak = Mathf.Max(peak, Mathf.Abs(v));
            if (peak > 0.95f)
                for (int i = 0; i < data.Length; i++) data[i] *= 0.95f / peak;
            var clip = AudioClip.Create(name, Mathf.Max(1, data.Length), 1, Rate, false);
            clip.SetData(data, 0);
            return clip;
        }
    }
}
