using System;
using UnityEngine;

namespace EchoesOfTheFog.Core
{
    public enum AudioChannel { Master, Music, Ambience, Effects, Interface }

    public static class GameAudioLevels
    {
        private static readonly float[] Levels = { 1f, 1f, 1f, 1f, 1f };
        public static event Action<AudioChannel> Changed;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Load()
        {
            for (int i = 0; i < Levels.Length; i++)
                Levels[i] = Mathf.Clamp01(PlayerPrefs.GetFloat("Audio." + (AudioChannel)i, 1f));
            AudioListener.volume = Get(AudioChannel.Master);
        }

        public static float Get(AudioChannel channel) => Levels[(int)channel];

        public static void Set(AudioChannel channel, float value)
        {
            value = Mathf.Clamp01(value);
            Levels[(int)channel] = value;
            PlayerPrefs.SetFloat("Audio." + channel, value);
            if (channel == AudioChannel.Master) AudioListener.volume = value;
            Changed?.Invoke(channel);
        }
    }
}
