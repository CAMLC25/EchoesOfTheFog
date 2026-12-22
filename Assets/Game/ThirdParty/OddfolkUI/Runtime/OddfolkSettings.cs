using System;
using UnityEngine;

namespace OddfolkUI
{
    public enum OddfolkLocale { English = 0, Russian = 1, Spanish = 2, PortugueseBrazil = 3, French = 4, German = 5 }
    public enum OddfolkSkin { Ember = 0, Moss = 1, Dusk = 2 }
    public enum OddfolkAudioChannel { Music = 0, SoundEffects = 1, Interface = 2 }

    /// <summary>Local UI preferences only. This is not a game-save system.</summary>
    [Serializable]
    public struct OddfolkSettings
    {
        public float masterVolume, musicVolume, effectsVolume, interfaceVolume;
        public bool muteUnfocused;
        public int textSize;
        public bool highContrast;
        public bool reducedMotion;
        public OddfolkLocale locale;
        public OddfolkSkin skin;
        private const string Prefix = "OddfolkUI.v2.";
        private const string LegacyPrefix = "OddfolkUI.v1.";

        public static OddfolkSettings Defaults => new OddfolkSettings
        {
            masterVolume = 0.7f,
            musicVolume = 1f,
            effectsVolume = 1f,
            interfaceVolume = 1f,
            muteUnfocused = false,
            textSize = 0,
            highContrast = false,
            reducedMotion = false,
            locale = OddfolkLocale.English,
            skin = OddfolkSkin.Ember
        };

        public OddfolkSettings Normalized()
        {
            var value = this;
            value.masterVolume = NormalizeLevel(masterVolume, Defaults.masterVolume);
            value.musicVolume = NormalizeLevel(musicVolume, Defaults.musicVolume);
            value.effectsVolume = NormalizeLevel(effectsVolume, Defaults.effectsVolume);
            value.interfaceVolume = NormalizeLevel(interfaceVolume, Defaults.interfaceVolume);
            value.textSize = Mathf.Clamp(textSize, 0, 2);
            value.locale = OddfolkLocales.Normalize(locale);
            value.skin = skin == OddfolkSkin.Moss || skin == OddfolkSkin.Dusk ? skin : OddfolkSkin.Ember;
            return value;
        }

        private static float NormalizeLevel(float value, float fallback) =>
            float.IsNaN(value) || float.IsInfinity(value) ? fallback : Mathf.Clamp01(value);

        public float ChannelLevel(OddfolkAudioChannel channel)
        {
            var value = Normalized();
            switch (channel)
            {
                case OddfolkAudioChannel.Music: return value.musicVolume;
                case OddfolkAudioChannel.SoundEffects: return value.effectsVolume;
                case OddfolkAudioChannel.Interface: return value.interfaceVolume;
                default: throw new ArgumentOutOfRangeException(nameof(channel));
            }
        }

        public float EffectiveGain(OddfolkAudioChannel channel, bool focused = true)
        {
            var value = Normalized();
            return value.masterVolume * value.ChannelLevel(channel) * (value.muteUnfocused && !focused ? 0f : 1f);
        }

        public bool HasSameValues(OddfolkSettings other)
        {
            var left = Normalized();
            var right = other.Normalized();
            return Mathf.Abs(left.masterVolume - right.masterVolume) < 0.0001f &&
                Mathf.Abs(left.musicVolume - right.musicVolume) < 0.0001f &&
                Mathf.Abs(left.effectsVolume - right.effectsVolume) < 0.0001f &&
                Mathf.Abs(left.interfaceVolume - right.interfaceVolume) < 0.0001f &&
                left.muteUnfocused == right.muteUnfocused && left.textSize == right.textSize &&
                left.highContrast == right.highContrast && left.reducedMotion == right.reducedMotion &&
                left.locale == right.locale && left.skin == right.skin;
        }

        public static OddfolkSettings Load()
        {
            var defaults = Defaults;
            // Reading legacy preferences is side-effect free. Apply writes v2 without deleting v1.
            var prefix = PlayerPrefs.GetInt(Prefix + "Version", 0) == 2 ? Prefix : LegacyPrefix;
            return new OddfolkSettings
            {
                masterVolume = PlayerPrefs.GetFloat(prefix + "MasterVolume", defaults.masterVolume),
                musicVolume = prefix == Prefix ? PlayerPrefs.GetFloat(Prefix + "MusicVolume", defaults.musicVolume) : defaults.musicVolume,
                effectsVolume = prefix == Prefix ? PlayerPrefs.GetFloat(Prefix + "EffectsVolume", defaults.effectsVolume) : defaults.effectsVolume,
                interfaceVolume = prefix == Prefix ? PlayerPrefs.GetFloat(Prefix + "InterfaceVolume", defaults.interfaceVolume) : defaults.interfaceVolume,
                muteUnfocused = prefix == Prefix && PlayerPrefs.GetInt(Prefix + "MuteUnfocused", 0) != 0,
                textSize = PlayerPrefs.GetInt(prefix + "TextSize", defaults.textSize),
                highContrast = PlayerPrefs.GetInt(prefix + "HighContrast", 0) != 0,
                reducedMotion = PlayerPrefs.GetInt(prefix + "ReducedMotion", 0) != 0,
                locale = (OddfolkLocale)PlayerPrefs.GetInt(prefix + "Locale", (int)defaults.locale),
                skin = (OddfolkSkin)PlayerPrefs.GetInt(prefix + "Skin", (int)defaults.skin)
            }.Normalized();
        }

        public void Save()
        {
            var value = Normalized();
            PlayerPrefs.SetFloat(Prefix + "MasterVolume", value.masterVolume);
            PlayerPrefs.SetFloat(Prefix + "MusicVolume", value.musicVolume);
            PlayerPrefs.SetFloat(Prefix + "EffectsVolume", value.effectsVolume);
            PlayerPrefs.SetFloat(Prefix + "InterfaceVolume", value.interfaceVolume);
            PlayerPrefs.SetInt(Prefix + "MuteUnfocused", value.muteUnfocused ? 1 : 0);
            PlayerPrefs.SetInt(Prefix + "TextSize", value.textSize);
            PlayerPrefs.SetInt(Prefix + "HighContrast", value.highContrast ? 1 : 0);
            PlayerPrefs.SetInt(Prefix + "ReducedMotion", value.reducedMotion ? 1 : 0);
            PlayerPrefs.SetInt(Prefix + "Locale", (int)value.locale);
            PlayerPrefs.SetInt(Prefix + "Skin", (int)value.skin);
            PlayerPrefs.SetInt(Prefix + "Version", 2);
            PlayerPrefs.Save();
        }
    }

    public static class OddfolkSkins
    {
        public static string ClassName(OddfolkSkin skin)
        {
            switch (skin)
            {
                case OddfolkSkin.Moss: return "skin-moss";
                case OddfolkSkin.Dusk: return "skin-dusk";
                default: return "skin-ember";
            }
        }
    }
}
