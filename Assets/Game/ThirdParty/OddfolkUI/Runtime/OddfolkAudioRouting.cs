using System;
using System.Collections.Generic;
using UnityEngine;

namespace OddfolkUI
{
    /// <summary>
    /// Opt-in source routing. A registered source uses base volume × master × channel.
    /// Do not also apply these settings in an AudioMixer or write its volume elsewhere.
    /// </summary>
    public sealed class OddfolkAudioRouting
    {
        private sealed class Route
        {
            public AudioSource source;
            public OddfolkAudioChannel channel;
            public float baseVolume, originalVolume;
            public bool originalIgnoreListenerVolume;
        }

        private readonly List<Route> _routes = new List<Route>();
        private OddfolkSettings _settings = OddfolkSettings.Defaults;
        private bool _focused = true;
        public int RegisteredCount => _routes.Count;

        public void Register(AudioSource source, OddfolkAudioChannel channel)
        {
            if (source == null) throw new ArgumentNullException(nameof(source));
            var existing = _routes.Find(item => item.source == source);
            Register(source, channel, existing != null ? existing.baseVolume : source.volume);
        }

        public void Register(AudioSource source, OddfolkAudioChannel channel, float baseVolume)
        {
            if (source == null) throw new ArgumentNullException(nameof(source));
            if (!Enum.IsDefined(typeof(OddfolkAudioChannel), channel)) throw new ArgumentOutOfRangeException(nameof(channel));
            if (float.IsNaN(baseVolume) || float.IsInfinity(baseVolume)) throw new ArgumentOutOfRangeException(nameof(baseVolume));
            for (var i = _routes.Count - 1; i >= 0; i--) if (_routes[i].source == null) _routes.RemoveAt(i);
            var route = _routes.Find(item => item.source == source);
            if (route == null)
            {
                route = new Route
                {
                    source = source, originalVolume = source.volume,
                    originalIgnoreListenerVolume = source.ignoreListenerVolume
                };
                _routes.Add(route);
            }
            route.channel = channel;
            route.baseVolume = Mathf.Clamp01(baseVolume);
            Apply(route);
        }

        public bool Unregister(AudioSource source)
        {
            var route = _routes.Find(item => item.source == source);
            if (route == null) return false;
            Restore(route);
            _routes.Remove(route);
            return true;
        }

        public void ApplySettings(OddfolkSettings settings, bool focused)
        {
            _settings = settings.Normalized();
            _focused = focused;
            for (var i = _routes.Count - 1; i >= 0; i--)
            {
                if (_routes[i].source == null) _routes.RemoveAt(i);
                else Apply(_routes[i]);
            }
        }

        public void ReleaseAll()
        {
            foreach (var route in _routes) Restore(route);
            _routes.Clear();
        }

        private void Apply(Route route)
        {
            // Bypass only listener volume, preventing the global master from being applied twice.
            // Existing listener-pause and AudioSource.mute behavior are preserved.
            route.source.ignoreListenerVolume = true;
            route.source.volume = route.baseVolume * _settings.EffectiveGain(route.channel, _focused);
        }

        private static void Restore(Route route)
        {
            if (route.source == null) return;
            route.source.volume = route.originalVolume;
            route.source.ignoreListenerVolume = route.originalIgnoreListenerVolume;
        }
    }
}
