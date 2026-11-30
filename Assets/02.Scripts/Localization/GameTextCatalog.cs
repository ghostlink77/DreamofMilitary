using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;

namespace DreamOfMilitary.Localization
{
    public sealed class GameTextCatalog : ScriptableObject
    {
        [Serializable] public sealed class Entry { public string korean, english, japanese, chinese; }
        [Serializable] public sealed class LanguageFont { public string language; public TMP_FontAsset tmp; public Font legacy; }
        [SerializeField] private Entry[] entries = Array.Empty<Entry>();
        [SerializeField] private LanguageFont[] fonts = Array.Empty<LanguageFont>();
        private Dictionary<string, Entry> lookup;
        public IReadOnlyList<Entry> Entries => entries;
        public void Configure(Entry[] strings, LanguageFont[] languageFonts) { entries = strings; fonts = languageFonts; lookup = null; }
        private static string Normalize(string value) => (value ?? string.Empty).Replace("\r\n", "\n").Trim();
        public string Resolve(string source, string language)
        {
            if (language == "ko" || string.IsNullOrEmpty(source)) return source ?? string.Empty;
            if (lookup == null)
            {
                lookup = new Dictionary<string, Entry>(StringComparer.Ordinal);
                foreach (var entry in entries) lookup[Normalize(entry.korean)] = entry;
            }
            if (!lookup.TryGetValue(Normalize(source), out var found)) return source;
            var translated = language switch { "en" => found.english, "ja" => found.japanese, "zh" => found.chinese, _ => null };
            return string.IsNullOrEmpty(translated) ? source : translated;
        }
        public LanguageFont FontFor(string language)
        {
            foreach (var font in fonts) if (font.language == language) return font;
            return null;
        }
        private void OnEnable() => lookup = null;
        private void OnValidate() => lookup = null;
    }
}
