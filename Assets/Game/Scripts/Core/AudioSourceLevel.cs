using UnityEngine;

namespace EchoesOfTheFog.Core
{
    [DisallowMultipleComponent, RequireComponent(typeof(AudioSource))]
    public sealed class AudioSourceLevel : MonoBehaviour
    {
        [SerializeField] private AudioChannel channel;
        private AudioSource source;
        private float baseVolume;

        private void Awake()
        {
            source = GetComponent<AudioSource>();
            baseVolume = source.volume;
        }

        private void OnEnable()
        {
            GameAudioLevels.Changed += OnLevelChanged;
            OnLevelChanged(channel);
        }

        private void OnDisable() => GameAudioLevels.Changed -= OnLevelChanged;

        private void OnLevelChanged(AudioChannel changed)
        {
            if (changed == channel) source.volume = baseVolume * GameAudioLevels.Get(channel);
        }
    }
}
