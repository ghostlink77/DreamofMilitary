using System.Globalization;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace DreamOfMilitary.Localization
{
    public static class GameTextLocalization
    {
        private static GameTextCatalog catalog;
        public static GameTextCatalog Catalog => catalog != null ? catalog : catalog = Resources.Load<GameTextCatalog>("Localization/GameTextCatalog");
        public static string Translate(string source) => Catalog != null ? Catalog.Resolve(source, ImageTextLocalization.Language) : source;
        public static string Render(string source, object[] arguments)
        {
            var template = Translate(source);
            if (arguments == null || arguments.Length == 0) return template;
            var translated = new object[arguments.Length];
            for (var i = 0; i < arguments.Length; i++) translated[i] = arguments[i] is string value ? Translate(value) : arguments[i];
            return string.Format(CultureInfo.CurrentCulture, template, translated);
        }
        public static void Set(TMP_Text target, string korean) => SetSource(target, korean, null);
        public static void Set(Text target, string korean) => SetSource(target, korean, null);
        public static void Format(TMP_Text target, string template, params object[] values) => SetSource(target, template, values);
        public static void Format(Text target, string template, params object[] values) => SetSource(target, template, values);
        private static void SetSource(Component target, string source, object[] arguments)
        {
            if (target == null) return;
            var localized = target.GetComponent<LocalizedGameText>();
            if (localized == null) localized = target.gameObject.AddComponent<LocalizedGameText>();
            localized.SetSource(source, arguments);
        }
        public static void BindHierarchy(GameObject root)
        {
            foreach (var text in root.GetComponentsInChildren<TMP_Text>(true))
                if (text.GetComponent<LocalizedImageLabel>() == null && text.GetComponentInParent<LanguageSelector>(true) == null)
                    Set(text, text.text);
        }
        public static TMP_FontAsset KoreanFont(TMP_Text text) => text != null && text.TryGetComponent<LocalizedGameText>(out var localized) ? localized.KoreanTMPFont : text != null ? text.font : null;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => catalog = null;
    }
}
