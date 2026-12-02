using System;
using UnityEngine;

namespace Deadzone.Core
{
    /// <summary>
    /// [PLACEHOLDER] Synthesized sound effects and loops (no audio files, so they add nothing to the install size). They exist so the game is not silent
    /// during development; real licensed music and sound design replace them in PHASE 09 (see ASSET_LIST.md). Pure functions: same input, same samples.
    /// </summary>
    public static class ProceduralAudio
    {
        public const int SampleRate = 22050;

        private static float Hz(int note) => 440f * Mathf.Pow(2f, (note - 69) / 12f);

        private static float[] Buffer(float seconds) => new float[Mathf.Max(1, Mathf.RoundToInt(seconds * SampleRate))];

        private static float Env(int i, int n, float attack, float release)
        {
            float t = i / (float)SampleRate;
            float total = n / (float)SampleRate;
            float a = attack <= 0f ? 1f : Mathf.Clamp01(t / attack);
            float r = release <= 0f ? 1f : Mathf.Clamp01((total - t) / release);
            return a * r;
        }

        /// <summary>Short UI tick.</summary>
        public static float[] Click()
        {
            float[] s = Buffer(0.06f);
            for (int i = 0; i < s.Length; i++)
            {
                float t = i / (float)SampleRate;
                s[i] = Mathf.Sin(2f * Mathf.PI * 1200f * t) * Mathf.Exp(-t * 60f) * 0.5f;
            }
            return s;
        }

        /// <summary>Rising two-note chime for rewards and upgrades.</summary>
        public static float[] Reward()
        {
            float[] s = Buffer(0.5f);
            for (int i = 0; i < s.Length; i++)
            {
                float t = i / (float)SampleRate;
                float f = t < 0.18f ? Hz(79) : Hz(84);
                float local = t < 0.18f ? t : t - 0.18f;
                s[i] = (Mathf.Sin(2f * Mathf.PI * f * t) + 0.4f * Mathf.Sin(4f * Mathf.PI * f * t)) * Mathf.Exp(-local * 6f) * 0.35f;
            }
            return s;
        }

        /// <summary>Low double buzz for refused actions.</summary>
        public static float[] Error()
        {
            float[] s = Buffer(0.28f);
            for (int i = 0; i < s.Length; i++)
            {
                float t = i / (float)SampleRate;
                float gate = (t % 0.14f) < 0.1f ? 1f : 0f;
                s[i] = Mathf.Sign(Mathf.Sin(2f * Mathf.PI * 140f * t)) * 0.25f * gate * Env(i, s.Length, 0.005f, 0.05f);
            }
            return s;
        }

        /// <summary>Noise burst with a low thump: a hit or an explosion.</summary>
        public static float[] Impact()
        {
            float[] s = Buffer(0.4f);
            var rng = new System.Random(7);
            for (int i = 0; i < s.Length; i++)
            {
                float t = i / (float)SampleRate;
                float noise = (float)(rng.NextDouble() * 2.0 - 1.0) * Mathf.Exp(-t * 14f);
                float thump = Mathf.Sin(2f * Mathf.PI * (90f - 60f * t) * t) * Mathf.Exp(-t * 9f);
                s[i] = (noise * 0.5f + thump * 0.7f) * 0.6f;
            }
            return s;
        }

        /// <summary>Rising three-note fanfare for a won battle.</summary>
        public static float[] Victory()
        {
            float[] s = Buffer(1.1f);
            int[] notes = { 72, 76, 79, 84 };
            for (int i = 0; i < s.Length; i++)
            {
                float t = i / (float)SampleRate;
                int index = Mathf.Min(notes.Length - 1, (int)(t / 0.18f));
                float local = Mathf.Min(0.5f, t - index * 0.18f);
                float f = Hz(notes[index]);
                s[i] = (Mathf.Sin(2f * Mathf.PI * f * t) + 0.35f * Mathf.Sin(4f * Mathf.PI * f * t)) * Mathf.Exp(-local * 4.5f) * 0.32f;
            }
            return s;
        }

        /// <summary>Descending minor sting for a lost battle.</summary>
        public static float[] Defeat()
        {
            float[] s = Buffer(1.2f);
            int[] notes = { 67, 63, 60 };
            for (int i = 0; i < s.Length; i++)
            {
                float t = i / (float)SampleRate;
                int index = Mathf.Min(notes.Length - 1, (int)(t / 0.35f));
                float local = Mathf.Min(0.6f, t - index * 0.35f);
                float f = Hz(notes[index]);
                s[i] = (Mathf.Sin(2f * Mathf.PI * f * t) + 0.25f * Mathf.Sin(4f * Mathf.PI * f * t)) * Mathf.Exp(-local * 3.2f) * 0.3f;
            }
            return s;
        }

        /// <summary>Short shimmering arpeggio for opening a reward chest.</summary>
        public static float[] Chest()
        {
            float[] s = Buffer(0.55f);
            int[] notes = { 84, 88, 91, 96 };
            for (int i = 0; i < s.Length; i++)
            {
                float t = i / (float)SampleRate;
                int index = Mathf.Min(notes.Length - 1, (int)(t / 0.1f));
                float local = Mathf.Min(0.2f, t - index * 0.1f);
                float f = Hz(notes[index]);
                s[i] = (Mathf.Sin(2f * Mathf.PI * f * t) + 0.5f * Mathf.Sin(6f * Mathf.PI * f * t)) * Mathf.Exp(-local * 9f) * 0.28f;
            }
            return s;
        }

        /// <summary>Two rising beeps for a completed research.</summary>
        public static float[] Research()
        {
            float[] s = Buffer(0.42f);
            int[] notes = { 76, 81 };
            for (int i = 0; i < s.Length; i++)
            {
                float t = i / (float)SampleRate;
                int index = Mathf.Min(notes.Length - 1, (int)(t / 0.19f));
                float local = Mathf.Min(0.3f, t - index * 0.19f);
                float f = Hz(notes[index]);
                s[i] = (Mathf.Sin(2f * Mathf.PI * f * t) + 0.3f * Mathf.Sin(4f * Mathf.PI * f * t)) * Mathf.Exp(-local * 7f) * 0.3f;
            }
            return s;
        }

        /// <summary>Filtered noise rain bed, seamless for looping during rain and storms.</summary>
        public static float[] RainLoop(float seconds = 4f)
        {
            float[] s = Buffer(seconds);
            var rng = new System.Random(23);
            float low = 0f;
            for (int i = 0; i < s.Length; i++)
            {
                float noise = (float)(rng.NextDouble() * 2.0 - 1.0);
                low = low * 0.82f + noise * 0.18f;
                float droplets = (i % 997) < 3 ? noise * 0.6f : 0f;
                s[i] = low * 0.55f + noise * 0.22f + droplets;
            }
            return LoopSafe(s);
        }

        /// <summary>Low wind bed with slow gusting, seamless for looping in snow and fog.</summary>
        public static float[] WindLoop(float seconds = 6f)
        {
            float[] s = Buffer(seconds);
            var rng = new System.Random(29);
            float low = 0f;
            for (int i = 0; i < s.Length; i++)
            {
                float t = i / (float)SampleRate;
                float gust = 0.55f + 0.45f * Mathf.Sin(2f * Mathf.PI * t / seconds * 2f);
                float noise = (float)(rng.NextDouble() * 2.0 - 1.0);
                low = low * 0.985f + noise * 0.015f;
                s[i] = (low * 1.6f + noise * 0.08f) * gust * 0.5f;
            }
            return LoopSafe(s);
        }

        /// <summary>Seamless low drone with slow movement and a little wind noise: base ambience.</summary>
        public static float[] AmbienceLoop(float seconds = 8f)
        {
            float[] s = Buffer(seconds);
            int n = s.Length;
            var rng = new System.Random(11);
            float wind = 0f;
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)SampleRate;
                float lfo = 0.6f + 0.4f * Mathf.Sin(2f * Mathf.PI * t / seconds * 2f);
                float drone = Mathf.Sin(2f * Mathf.PI * Hz(33) * t) * 0.5f + Mathf.Sin(2f * Mathf.PI * Hz(40) * t) * 0.3f;
                wind = wind * 0.98f + (float)(rng.NextDouble() * 2.0 - 1.0) * 0.02f;
                s[i] = (drone * lfo * 0.25f + wind * 0.8f);
            }
            return LoopSafe(s);
        }

        /// <summary>Slow minor pad: menu music placeholder.</summary>
        public static float[] MenuLoop(float seconds = 12f)
        {
            float[] s = Buffer(seconds);
            int[] chord = { 57, 60, 64, 67 }; // A minor 7
            for (int i = 0; i < s.Length; i++)
            {
                float t = i / (float)SampleRate;
                float swell = 0.5f + 0.5f * Mathf.Sin(2f * Mathf.PI * t / seconds * 2f - Mathf.PI / 2f);
                float v = 0f;
                foreach (int note in chord) v += Mathf.Sin(2f * Mathf.PI * Hz(note) * t);
                s[i] = v / chord.Length * 0.3f * (0.4f + 0.6f * swell);
            }
            return LoopSafe(s);
        }

        /// <summary>Driving pulse at 120 BPM: combat music placeholder.</summary>
        public static float[] CombatLoop(float seconds = 8f)
        {
            float[] s = Buffer(seconds);
            float beat = 0.5f;
            for (int i = 0; i < s.Length; i++)
            {
                float t = i / (float)SampleRate;
                float inBeat = t % beat;
                float kick = Mathf.Sin(2f * Mathf.PI * (110f - 120f * inBeat) * inBeat) * Mathf.Exp(-inBeat * 12f);
                float bass = Mathf.Sign(Mathf.Sin(2f * Mathf.PI * Hz(33 + ((int)(t / (beat * 4f)) % 2) * 3) * t)) * 0.12f * (1f - inBeat / beat);
                s[i] = kick * 0.5f + bass;
            }
            return LoopSafe(s);
        }

        /// <summary>Fades the last 50 ms into the first so the loop point does not click.</summary>
        public static float[] LoopSafe(float[] samples)
        {
            int fade = Mathf.Min(samples.Length / 2, SampleRate / 20);
            for (int i = 0; i < fade; i++)
            {
                float k = i / (float)fade;
                int tail = samples.Length - fade + i;
                samples[tail] = samples[tail] * (1f - k) + samples[i] * k;
            }
            // Force the wrap point itself to match so the loop has no click at the seam.
            int edge = Mathf.Min(32, samples.Length / 4);
            for (int i = 0; i < edge; i++)
            {
                float k = i / (float)edge;
                int tail = samples.Length - 1 - i;
                samples[tail] = Mathf.Lerp(samples[0], samples[tail], k);
            }
            return samples;
        }

        /// <summary>Loudest absolute sample, used by tests and normalisation.</summary>
        public static float Peak(float[] samples)
        {
            float peak = 0f;
            foreach (float v in samples) peak = Mathf.Max(peak, Mathf.Abs(v));
            return peak;
        }

        public static AudioClip ToClip(string name, float[] samples)
        {
            var clip = AudioClip.Create(name + "_PH", samples.Length, 1, SampleRate, false);
            clip.SetData(samples, 0);
            return clip;
        }
    }
}
