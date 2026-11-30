using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;

namespace DreamOfMilitary.Localization
{
    [CreateAssetMenu(menuName = "Dream Of Military/Localized Image Text")]
    public sealed class ImageTextCatalog : ScriptableObject
    {
        [Serializable]
        public sealed class Label
        {
            public string key;
            [TextArea] public string korean;
            public Rect pixels;
            public float fontSize = 40f;
            public float rotation;
            public Color color = Color.black;
            public float outline;
        }

        [Serializable]
        public sealed class ImageEntry
        {
            public Sprite sprite;
            public Vector2 textureSize;
            public Label[] labels = Array.Empty<Label>();
        }

        [Serializable]
        public sealed class Translation
        {
            public string key;
            public string language;
            [TextArea] public string value;
        }

        [Serializable]
        public sealed class LanguageFont
        {
            public string language;
            public TMP_FontAsset font;
            public Material outlinedMaterial;
        }

        [Serializable]
        public sealed class TextStyle
        {
            public string key;
            public string language;
            public TMP_FontAsset font;
            public Material material;
            public float fontSizeMultiplier = 1f;
        }

        [SerializeField] private TMP_FontAsset defaultFont;
        [SerializeField] private LanguageFont[] languageFonts = Array.Empty<LanguageFont>();
        [SerializeField] private TextStyle[] textStyles = Array.Empty<TextStyle>();
        [SerializeField] private ImageEntry[] images = Array.Empty<ImageEntry>();
        [SerializeField] private Translation[] translations = Array.Empty<Translation>();
        private Dictionary<Sprite, ImageEntry> imageLookup;
        private Dictionary<string, string> textLookup;

        public IReadOnlyList<ImageEntry> Images => images;

        public ImageEntry Find(Sprite sprite)
        {
            if (sprite == null) return null;
            if (imageLookup == null)
            {
                imageLookup = new Dictionary<Sprite, ImageEntry>();
                foreach (var image in images)
                    if (image.sprite != null) imageLookup[image.sprite] = image;
            }
            return imageLookup.TryGetValue(sprite, out var found) ? found : null;
        }

        public string Resolve(string key, string korean)
        {
            if (ImageTextLocalization.Language == "ko") return korean;
            if (textLookup == null)
            {
                textLookup = new Dictionary<string, string>(StringComparer.Ordinal);
                foreach (var item in translations)
                    if (!string.IsNullOrEmpty(item.key) && !string.IsNullOrEmpty(item.language))
                        textLookup[item.language + ":" + item.key] = item.value;
            }
            return textLookup.TryGetValue(ImageTextLocalization.Language + ":" + key, out var value)
                && !string.IsNullOrEmpty(value) ? value : korean;
        }

        public TMP_FontAsset GetFont(string key = null)
        {
            var style = FindStyle(key);
            return style != null && style.font != null ? style.font : GetFontForLanguage(ImageTextLocalization.Language);
        }

        public float GetFontSizeMultiplier(string key)
        {
            var style = FindStyle(key);
            return style != null && style.fontSizeMultiplier > 0f ? style.fontSizeMultiplier : 1f;
        }

        private TextStyle FindStyle(string key)
        {
            if (string.IsNullOrEmpty(key)) return null;
            foreach (var style in textStyles)
                if (style.key == key && style.language == ImageTextLocalization.Language) return style;
            return null;
        }

        public TMP_FontAsset GetFontForLanguage(string language)
        {
            foreach (var item in languageFonts)
                if (item.language == language && item.font != null) return item.font;
            return defaultFont;
        }

        public Material GetMaterial(bool outlined, string key = null)
        {
            var style = FindStyle(key);
            if (style != null && style.material != null) return style.material;
            if (style != null && style.font != null) return style.font.material;
            if (outlined)
                foreach (var item in languageFonts)
                    if (item.language == ImageTextLocalization.Language && item.outlinedMaterial != null)
                        return item.outlinedMaterial;
            return GetFont(key).material;
        }

        public void Configure(TMP_FontAsset font, ImageEntry[] entries, Translation[] strings, LanguageFont[] fonts)
        {
            defaultFont = font;
            images = entries;
            translations = strings;
            languageFonts = fonts;
            Invalidate();
        }

        private void OnEnable() => Invalidate();
        private void OnValidate() => Invalidate();
        private void Invalidate() { imageLookup = null; textLookup = null; }
    }
}
