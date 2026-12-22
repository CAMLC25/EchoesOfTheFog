using System;
using UnityEngine;

namespace OddfolkUI
{
    /// <summary>Small generated reference sounds; no external clips or asset licenses required.</summary>
    public static class OddfolkAudioSamples
    {
        public static AudioClip Create(OddfolkAudioChannel channel)
        {
            const int rate = 22050;
            var duration = channel == OddfolkAudioChannel.Music ? 2.4f : channel == OddfolkAudioChannel.SoundEffects ? 0.9f : 0.12f;
            var data = new float[Mathf.CeilToInt(rate * duration)];
            var random = new System.Random(1741);
            var notes = new[] { 261.63f, 329.63f, 392f, 329.63f, 293.66f, 261.63f };
            var smoothNoise = 0f;
            for (var i = 0; i < data.Length; i++)
            {
                var t = i / (float)rate;
                float sample;
                switch (channel)
                {
                    case OddfolkAudioChannel.Music:
                        var note = Mathf.Min(notes.Length - 1, Mathf.FloorToInt(t / 0.4f));
                        var local = t - note * 0.4f;
                        var envelope = Mathf.Min(1f, local / 0.018f) * Mathf.Exp(-7f * local) * Mathf.Clamp01((0.4f - local) / 0.035f);
                        sample = 0.21f * envelope * (Mathf.Sin(2 * Mathf.PI * notes[note] * t) + 0.2f * Mathf.Sin(4 * Mathf.PI * notes[note] * t));
                        break;
                    case OddfolkAudioChannel.SoundEffects:
                        smoothNoise = Mathf.Lerp(smoothNoise, (float)random.NextDouble() * 2f - 1f, 0.35f);
                        var rustle = smoothNoise * Mathf.Sin(Mathf.PI * Mathf.Clamp01(t / 0.4f)) * (t < 0.4f ? 0.28f : 0f);
                        var chimeTime = Mathf.Max(0f, t - 0.25f);
                        var chime = t < 0.25f ? 0f : 0.25f * Mathf.Min(1f, chimeTime / 0.008f) * Mathf.Exp(-8f * chimeTime) * Mathf.Sin(2f * Mathf.PI * 880f * chimeTime);
                        sample = rustle + chime;
                        break;
                    case OddfolkAudioChannel.Interface:
                        sample = 0.32f * Mathf.Min(1f, t / 0.003f) * Mathf.Exp(-55f * t) * Mathf.Sin(2f * Mathf.PI * (1400f * t - 2500f * t * t));
                        break;
                    default: throw new ArgumentOutOfRangeException(nameof(channel));
                }
                var endFade = Mathf.Clamp01((duration - t) / 0.02f);
                data[i] = Mathf.Clamp(sample * endFade, -1f, 1f);
            }
            var clip = AudioClip.Create("Oddfolk " + channel + " sample", data.Length, 1, rate, false);
            clip.SetData(data, 0);
            return clip;
        }
    }
}
