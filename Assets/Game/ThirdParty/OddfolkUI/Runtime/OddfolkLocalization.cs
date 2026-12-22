using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using UnityEngine;

namespace OddfolkUI
{
    /// <summary>Stable locale IDs. Their order is also the serialized PlayerPrefs contract.</summary>
    public static class OddfolkLocales
    {
        public const int Count = 6;
        public static bool IsSupported(OddfolkLocale locale) => (int)locale >= 0 && (int)locale < Count;
        public static OddfolkLocale Normalize(OddfolkLocale locale) => IsSupported(locale) ? locale : OddfolkLocale.English;
        public static string Code(OddfolkLocale locale) => new[] { "en", "ru", "es", "pt-BR", "fr", "de" }[(int)Normalize(locale)];
        public static string[] DisplayNames() => new[] { "English", "Русский", "Español", "Português (Brasil)", "Français", "Deutsch" };
        public static CultureInfo Culture(OddfolkLocale locale) => CultureInfo.GetCultureInfo(Code(locale));
    }

    [Serializable]
    public sealed class OddfolkLocalizationEntry
    {
        public string key;
        [Tooltip("Ordered en, ru, es, pt-BR, fr, de. Empty translations use the English entry.")]
        public string[] values;
    }

    [Serializable]
    public sealed class OddfolkLocalizationCatalog
    {
        public OddfolkLocalizationEntry[] entries;
    }

    /// <summary>Shared editable six-locale JSON catalogs. Overrides belong in the host project, outside Assets/Game/ThirdParty/OddfolkUI.</summary>
    public static class OddfolkLocalization
    {
        private static readonly Dictionary<string, string[]> Copy = new Dictionary<string, string[]>(StringComparer.Ordinal);
        private static readonly Dictionary<string, string[]> Overrides = new Dictionary<string, string[]>(StringComparer.Ordinal);
        private static readonly HashSet<string> Missing = new HashSet<string>(StringComparer.Ordinal);
        private static bool _loaded;
        public static event Action CatalogChanged;
        // A fresh player/play session must not inherit a previous session's extension or override layer.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetSession()
        {
            Copy.Clear(); Overrides.Clear(); Missing.Clear(); _loaded = false;
        }

        public static IEnumerable<string> Keys { get { EnsureLoaded(); var keys = new HashSet<string>(Copy.Keys, StringComparer.Ordinal); keys.UnionWith(Overrides.Keys); var result = new List<string>(keys); result.Sort(StringComparer.Ordinal); return result; } }
        /// <summary>A deduplicated snapshot: locale, key and reason. Clear at the start of a validation session.</summary>
        public static string[] MissingReport { get { var result = new string[Missing.Count]; Missing.CopyTo(result); Array.Sort(result, StringComparer.Ordinal); return result; } }
        public static void ClearMissingReport() => Missing.Clear();
        public static bool Contains(string key) { EnsureLoaded(); return key != null && (Overrides.ContainsKey(key) || Copy.ContainsKey(key)); }
        public static string Get(string key, OddfolkLocale locale)
        {
            if (key == null) return string.Empty;
            EnsureLoaded();
            locale = OddfolkLocales.Normalize(locale);
            var index = (int)locale;
            if (Overrides.TryGetValue(key, out var custom))
            {
                if (Has(custom, index)) return custom[index];
                // A partial override inherits the shipped translation. New keys inherit their own English.
                if (!Copy.ContainsKey(key) && Has(custom, 0)) { Report(key, locale, "translation missing; English override"); return custom[0]; }
            }
            if (Copy.TryGetValue(key, out var values))
            {
                if (Has(values, index)) return values[index];
                Report(key, locale, "translation missing; English fallback");
                if (Has(values, 0)) return values[0];
            }
            Report(key, locale, "key missing; no English entry");
            return key;
        }
        public static string Format(string key, OddfolkLocale locale, params object[] arguments)
        {
            var text = Get(key, locale);
            try { return string.Format(OddfolkLocales.Culture(locale), text, arguments); }
            catch (FormatException)
            {
                Report(key, locale, "invalid placeholders; English fallback");
                // Malformed user overrides must not break a player window.
                EnsureLoaded();
                if ((Copy.TryGetValue(key, out var values) || Overrides.TryGetValue(key, out values)) && Has(values, 0))
                {
                    try { return string.Format(CultureInfo.InvariantCulture, values[0], arguments); }
                    catch (FormatException) { return values[0]; }
                }
                return key;
            }
        }
        /// <summary>Replace the optional override layer; pass null to restore shipped copy. Call before mounting UI, or refresh on CatalogChanged.</summary>
        public static void SetOverrideCatalog(TextAsset catalog)
        {
            EnsureLoaded();
            var replacement = new Dictionary<string, string[]>(StringComparer.Ordinal);
            if (catalog != null) Add(Parse(catalog.text), replacement, "override");
            ValidateEnglish(replacement, Copy);
            Overrides.Clear();
            foreach (var entry in replacement) Overrides.Add(entry.Key, entry.Value);
            CatalogChanged?.Invoke();
        }
        /// <summary>Register an additional stable-key catalog, e.g. a host game's content. Existing keys require the explicit override API.</summary>
        public static void RegisterCatalog(TextAsset catalog)
        {
            if (catalog == null) throw new ArgumentNullException(nameof(catalog));
            EnsureLoaded();
            var replacement = new Dictionary<string, string[]>(Copy, StringComparer.Ordinal);
            Add(Parse(catalog.text), replacement, catalog.name);
            ValidateEnglish(replacement, null);
            Copy.Clear();
            foreach (var entry in replacement) Copy.Add(entry.Key, entry.Value);
            CatalogChanged?.Invoke();
        }
        // Kept for external R07 bilingual content packs. New content should use catalog keys.
        internal static string LegacyText(string english, string russian, OddfolkLocale locale)
        {
            var values = new[] { english, russian };
            var index = (int)OddfolkLocales.Normalize(locale);
            if (Has(values, index)) return values[index];
            Report(english, locale, "legacy bilingual content; English fallback");
            return english ?? string.Empty;
        }
        private static bool Has(string[] values, int index) => values != null && index < values.Length && !string.IsNullOrWhiteSpace(values[index]);
        private static void Report(string key, OddfolkLocale locale, string reason) => Missing.Add(OddfolkLocales.Code(locale) + "\t" + key + "\t" + reason);
        private static OddfolkLocalizationCatalog Parse(string json)
        {
            var result = JsonUtility.FromJson<OddfolkLocalizationCatalog>(json);
            if (result == null || result.entries == null) throw new ArgumentException("Localization JSON requires an entries array.");
            return result;
        }
        private static void Add(OddfolkLocalizationCatalog catalog, Dictionary<string, string[]> target, string source)
        {
            foreach (var entry in catalog.entries)
            {
                if (entry == null || string.IsNullOrWhiteSpace(entry.key)) throw new ArgumentException("Localization key is empty in " + source);
                if (target.ContainsKey(entry.key)) throw new ArgumentException("Duplicate localization key: " + entry.key + " in " + source);
                if (entry.values == null || entry.values.Length > OddfolkLocales.Count) throw new ArgumentException("Localization values must follow the six-locale order: " + entry.key);
                var values = new string[OddfolkLocales.Count];
                for (var i = 0; i < entry.values.Length; i++) values[i] = entry.values[i]?.Normalize(NormalizationForm.FormC);
                target.Add(entry.key, values);
            }
        }
        private static void ValidateEnglish(Dictionary<string, string[]> entries, Dictionary<string, string[]> inherited)
        {
            foreach (var entry in entries)
                if (!Has(entry.Value, 0) && (inherited == null || !inherited.ContainsKey(entry.Key)))
                    throw new ArgumentException("An English fallback is required for new key: " + entry.Key);
        }
        private static void EnsureLoaded()
        {
            if (_loaded) return;
            var catalogs = Resources.LoadAll<TextAsset>("OddfolkUI/Localization");
            Array.Sort(catalogs, (left, right) => string.CompareOrdinal(left.name, right.name));
            var loaded = new Dictionary<string, string[]>(StringComparer.Ordinal);
            foreach (var catalog in catalogs) Add(Parse(catalog.text), loaded, catalog.name);
            ValidateEnglish(loaded, null);
            Copy.Clear();
            foreach (var entry in loaded) Copy.Add(entry.Key, entry.Value);
            _loaded = true;
        }
    }
}
