using System;
using UnityEngine;

namespace DreamOfMilitary.Localization
{
    // Shared language selection for artwork labels and existing game UI.
    public static class ImageTextLocalization
    {
        private const string PreferenceKey = "Localization.ImageText.Language";
        private static string language;
        public static event Action LanguageChanged;
        public static string Language => language ??= PlayerPrefs.GetString(PreferenceKey, "ko");

        public static void SetLanguage(string code)
        {
            if (string.IsNullOrWhiteSpace(code)) throw new ArgumentException("A language code is required.", nameof(code));
            code = code.Trim().ToLowerInvariant();
            var separator = code.IndexOfAny(new[] { '-', '_' });
            if (separator >= 0) code = code.Substring(0, separator);
            if (Language == code) return;
            language = code;
            if (Application.isPlaying) { PlayerPrefs.SetString(PreferenceKey, language); PlayerPrefs.Save(); }
            LanguageChanged?.Invoke();
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Reset() { language = null; LanguageChanged = null; }
    }
}
