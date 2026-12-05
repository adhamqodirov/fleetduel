using System;
using UnityEngine;

namespace FleetDuel.Infrastructure
{
    /// <summary>
    /// Synthesises the game's short sound effects at startup, so the project needs no audio assets.
    /// Everything is mono 44.1 kHz; noise is seeded so sounds are identical on every run.
    /// </summary>
    public static class SoundSynth
    {
        private const int Rate = 44100;

        public static AudioClip Create(SoundId id)
        {
            switch (id)
            {
                case SoundId.Tap: return Tone("tap", 0.035f, 1300f, 1100f, 0.35f, Wave.Sine, 6f);
                case SoundId.Place: return Tone("place", 0.12f, 260f, 150f, 0.6f, Wave.Sine, 3f);
                case SoundId.Rotate: return Tone("rotate", 0.08f, 600f, 950f, 0.35f, Wave.Triangle, 4f);
                case SoundId.Invalid: return Beeps("invalid", new[] { 180f, 150f }, 0.07f, 0.03f, 0.35f, Wave.Square);
                case SoundId.Fire: return Noise("fire", 0.28f, 0.45f, 0.35f, 0.02f, 6f, 3200f, 500f);
                case SoundId.Miss: return Noise("miss", 0.5f, 0.5f, 0.6f, 0.01f, 5f, 2400f, 900f);
                case SoundId.Hit: return Boom("hit", 0.65f, 70f, 40f, 0.9f);
                case SoundId.Sunk: return Boom("sunk", 1.2f, 55f, 25f, 1f);
                case SoundId.Win: return Beeps("win", new[] { 523f, 659f, 784f, 1047f }, 0.13f, 0.01f, 0.35f, Wave.Triangle);
                case SoundId.Lose: return Beeps("lose", new[] { 392f, 330f, 262f, 196f }, 0.2f, 0.02f, 0.35f, Wave.Triangle);
                default: throw new ArgumentOutOfRangeException(nameof(id), id, null);
            }
        }

        private enum Wave
        {
            Sine,
            Triangle,
            Square
        }

        private static float Osc(Wave wave, float phase)
        {
            float p = phase - Mathf.Floor(phase);
            switch (wave)
            {
                case Wave.Triangle: return 4f * Mathf.Abs(p - 0.5f) - 1f;
                case Wave.Square: return p < 0.5f ? 0.6f : -0.6f;
                default: return Mathf.Sin(p * Mathf.PI * 2f);
            }
        }

        /// <summary>Pitch-swept tone with exponential decay.</summary>
        private static AudioClip Tone(string name, float seconds, float fromHz, float toHz, float volume, Wave wave, float decay)
        {
            int count = Mathf.CeilToInt(seconds * Rate);
            var data = new float[count];
            float phase = 0f;
            for (int i = 0; i < count; i++)
            {
                float t = (float)i / count;
                float hz = Mathf.Lerp(fromHz, toHz, t);
                phase += hz / Rate;
                float envelope = Attack(i, 0.003f) * Mathf.Exp(-decay * t);
                data[i] = Osc(wave, phase) * envelope * volume * (1f - t);
            }

            return Build(name, data);
        }

        private static AudioClip Beeps(string name, float[] notes, float noteSeconds, float gapSeconds, float volume, Wave wave)
        {
            int noteSamples = Mathf.CeilToInt(noteSeconds * Rate);
            int gapSamples = Mathf.CeilToInt(gapSeconds * Rate);
            var data = new float[notes.Length * (noteSamples + gapSamples) + noteSamples];
            int offset = 0;
            for (int n = 0; n < notes.Length; n++)
            {
                float phase = 0f;
                bool last = n == notes.Length - 1;
                int length = last ? noteSamples * 2 : noteSamples;
                for (int i = 0; i < length && offset + i < data.Length; i++)
                {
                    float t = (float)i / length;
                    phase += notes[n] / Rate;
                    float envelope = Attack(i, 0.005f) * (1f - t) * (1f - t);
                    data[offset + i] += Osc(wave, phase) * envelope * volume;
                }

                offset += noteSamples + gapSamples;
            }

            return Build(name, data);
        }

        /// <summary>Filtered noise burst; the low-pass cutoff sweeps from <paramref name="fromCutoff"/> to <paramref name="toCutoff"/>.</summary>
        private static AudioClip Noise(string name, float seconds, float volume, float peakAt, float attack, float decay, float fromCutoff, float toCutoff)
        {
            var random = new System.Random(name.GetHashCode());
            int count = Mathf.CeilToInt(seconds * Rate);
            var data = new float[count];
            float low = 0f;
            for (int i = 0; i < count; i++)
            {
                float t = (float)i / count;
                float cutoff = Mathf.Lerp(fromCutoff, toCutoff, t);
                float alpha = Mathf.Clamp01(2f * Mathf.PI * cutoff / Rate);
                float white = (float)(random.NextDouble() * 2.0 - 1.0);
                low += alpha * (white - low);
                float rise = Mathf.Clamp01(t / Mathf.Max(peakAt * 0.2f, attack));
                float envelope = rise * Mathf.Exp(-decay * t);
                data[i] = low * envelope * volume * 2.2f;
            }

            return Build(name, data);
        }

        /// <summary>Explosion: heavily low-passed noise plus a falling sine thump.</summary>
        private static AudioClip Boom(string name, float seconds, float fromHz, float toHz, float volume)
        {
            var random = new System.Random(name.GetHashCode());
            int count = Mathf.CeilToInt(seconds * Rate);
            var data = new float[count];
            float low = 0f;
            float phase = 0f;
            for (int i = 0; i < count; i++)
            {
                float t = (float)i / count;
                float alpha = Mathf.Clamp01(2f * Mathf.PI * Mathf.Lerp(1800f, 250f, t) / Rate);
                float white = (float)(random.NextDouble() * 2.0 - 1.0);
                low += alpha * (white - low);
                phase += Mathf.Lerp(fromHz, toHz, t) / Rate;
                float envelope = Attack(i, 0.004f) * Mathf.Exp(-4.5f * t);
                data[i] = (low * 2.4f + Mathf.Sin(phase * Mathf.PI * 2f) * 0.7f) * envelope * volume;
            }

            return Build(name, data);
        }

        private static float Attack(int sample, float seconds) => Mathf.Clamp01(sample / (seconds * Rate));

        private static AudioClip Build(string name, float[] data)
        {
            for (int i = 0; i < data.Length; i++)
            {
                data[i] = Mathf.Clamp(data[i], -1f, 1f);
            }

            AudioClip clip = AudioClip.Create(name, data.Length, 1, Rate, false);
            clip.SetData(data, 0);
            return clip;
        }
    }
}
