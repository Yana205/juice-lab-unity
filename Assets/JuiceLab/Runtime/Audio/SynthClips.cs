using System;
using UnityEngine;

namespace JuiceLab
{
    public enum SoundId { Pick, Drop, Merge, Deliver, ChestLand, Rattle, ChestOpen, Coin, Prize, Dismiss }

    /// <summary>
    /// Every sound in the game, made from sine waves and noise when the game starts. No audio files, no third-party
    /// assets. They are stand-in sounds: an audio designer replaces them by assigning clips on the AudioManager.
    /// </summary>
    public static class SynthClips
    {
        const int Rate = 22050;

        public static AudioClip Build(SoundId id)
        {
            float[] data;
            switch (id)
            {
                case SoundId.Pick:
                    data = Buffer(0.06f);
                    Tone(data, 0f, 0.06f, 620f, 760f, 0.35f, 3f);
                    break;
                case SoundId.Drop:
                    data = Buffer(0.07f);
                    Tone(data, 0f, 0.07f, 480f, 360f, 0.35f, 3f);
                    break;
                case SoundId.Merge:
                    data = Buffer(0.2f);
                    Tone(data, 0f, 0.2f, 520f, 880f, 0.45f, 2.5f);
                    Tone(data, 0.03f, 0.15f, 1040f, 1320f, 0.2f, 3f);
                    Noise(data, 0f, 0.04f, 0.2f, 0.4f, 11);
                    break;
                case SoundId.Deliver:
                    data = Buffer(0.36f);
                    Tone(data, 0f, 0.14f, 523f, 523f, 0.35f, 2.5f);
                    Tone(data, 0.09f, 0.14f, 659f, 659f, 0.35f, 2.5f);
                    Tone(data, 0.18f, 0.18f, 784f, 784f, 0.4f, 2.5f);
                    break;
                case SoundId.ChestLand:
                    data = Buffer(0.3f);
                    Tone(data, 0f, 0.3f, 130f, 48f, 0.9f, 2.2f);
                    Noise(data, 0f, 0.09f, 0.45f, 0.85f, 23);
                    break;
                case SoundId.Rattle:
                    data = Buffer(0.26f);
                    for (int i = 0; i < 4; i++)
                    {
                        Noise(data, i * 0.06f, 0.035f, 0.3f, 0.5f, 31 + i);
                        Tone(data, i * 0.06f, 0.04f, 300f + i * 40f, 240f, 0.25f, 2f);
                    }
                    break;
                case SoundId.ChestOpen:
                    data = Buffer(0.7f);
                    Noise(data, 0f, 0.22f, 0.4f, 0.75f, 41, true);
                    Tone(data, 0.05f, 0.6f, 523f, 523f, 0.28f, 2f);
                    Tone(data, 0.08f, 0.58f, 659f, 659f, 0.24f, 2f);
                    Tone(data, 0.11f, 0.56f, 784f, 784f, 0.24f, 2f);
                    Tone(data, 0.14f, 0.54f, 1047f, 1047f, 0.22f, 2f);
                    break;
                case SoundId.Coin:
                    data = Buffer(0.14f);
                    Tone(data, 0f, 0.14f, 1568f, 1568f, 0.3f, 3.5f);
                    Tone(data, 0f, 0.1f, 2349f, 2349f, 0.18f, 4f);
                    break;
                case SoundId.Prize:
                    data = Buffer(0.8f);
                    float[] notes = { 1047f, 1319f, 1568f, 2093f };
                    for (int i = 0; i < notes.Length; i++) Tone(data, i * 0.09f, 0.5f, notes[i], notes[i], 0.26f, 3f);
                    break;
                default:
                    data = Buffer(0.18f);
                    Tone(data, 0f, 0.18f, 660f, 330f, 0.3f, 2.5f);
                    break;
            }

            AudioClip clip = AudioClip.Create(id.ToString(), data.Length, 1, Rate, false);
            clip.SetData(data, 0);
            return clip;
        }

        static float[] Buffer(float seconds) => new float[Mathf.CeilToInt(seconds * Rate)];

        /// <summary>Adds a sine wave that slides from one pitch to another and fades out.</summary>
        static void Tone(float[] data, float start, float seconds, float fromHz, float toHz, float volume, float fadePower)
        {
            int first = (int)(start * Rate), count = (int)(seconds * Rate);
            double phase = 0.0;
            for (int i = 0; i < count && first + i < data.Length; i++)
            {
                float t = i / (float)count;
                phase += 2.0 * Math.PI * Mathf.Lerp(fromHz, toHz, t) / Rate;
                float attack = Mathf.Clamp01(i / (0.004f * Rate)); // 4 ms fade in, so there is no click
                data[first + i] += (float)Math.Sin(phase) * volume * attack * Mathf.Pow(1f - t, fadePower);
            }
        }

        /// <summary>Adds noise. Smooth 0 is hiss, close to 1 is a dull thump. Rising makes it swell instead of fade.</summary>
        static void Noise(float[] data, float start, float seconds, float volume, float smooth, int seed, bool rising = false)
        {
            int first = (int)(start * Rate), count = (int)(seconds * Rate);
            var random = new System.Random(seed);
            float last = 0f;
            for (int i = 0; i < count && first + i < data.Length; i++)
            {
                float t = i / (float)count;
                float white = (float)(random.NextDouble() * 2.0 - 1.0);
                last = Mathf.Lerp(white, last, smooth);
                float shape = rising ? Mathf.Sin(t * Mathf.PI) : (1f - t) * (1f - t);
                data[first + i] += last * volume * shape;
            }
        }
    }
}
