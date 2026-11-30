using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace DreamOfMilitary.Localization
{
    [DisallowMultipleComponent]
    public sealed class LocalizedGameText : MonoBehaviour
    {
        [SerializeField, TextArea] private string korean;
        [SerializeField] private bool captured;
        [SerializeField] private TMP_FontAsset koreanTMPFont;
        [SerializeField] private Material koreanMaterial;
        [SerializeField] private FontStyles koreanTMPStyle;
        [SerializeField] private FontWeight koreanWeight;
        [SerializeField] private Font koreanLegacyFont;
        [SerializeField] private FontStyle koreanLegacyStyle;
        [SerializeField] private float koreanSize, koreanMin, koreanMax;
        [SerializeField] private bool koreanAutoSize;
        private TMP_Text tmp;
        private Text legacy;
        private object[] arguments;
        private string renderedLanguage;
        private Material translatedMaterial;
        private TMP_FontAsset materialFont;
        public string Korean => korean;
        public TMP_FontAsset KoreanTMPFont => koreanTMPFont;

        public void CaptureOriginal()
        {
            FindTarget();
            korean = tmp != null ? tmp.text : legacy.text;
            CaptureTypography();
            captured = true;
        }
        private void FindTarget()
        {
            if (tmp == null && legacy == null)
            {
                tmp = GetComponent<TMP_Text>();
                if (tmp == null) legacy = GetComponent<Text>();
                if (tmp == null && legacy == null) throw new InvalidOperationException("LocalizedGameText requires a TMP or uGUI Text component.");
            }
        }
        private void CaptureTypography()
        {
            if (tmp != null)
            {
                koreanTMPFont = tmp.font; koreanMaterial = tmp.fontSharedMaterial;
                koreanTMPStyle = tmp.fontStyle; koreanWeight = tmp.fontWeight;
                koreanSize = tmp.fontSize; koreanAutoSize = tmp.enableAutoSizing; koreanMin = tmp.fontSizeMin; koreanMax = tmp.fontSizeMax;
            }
            else
            {
                koreanLegacyFont = legacy.font; koreanLegacyStyle = legacy.fontStyle;
                koreanSize = legacy.fontSize; koreanAutoSize = legacy.resizeTextForBestFit; koreanMin = legacy.resizeTextMinSize; koreanMax = legacy.resizeTextMaxSize;
            }
        }
        private void OnEnable()
        {
            if (!Application.isPlaying) return;
            FindTarget(); if (!captured) CaptureOriginal();
            ImageTextLocalization.LanguageChanged += Refresh;
            Refresh();
        }
        private void OnDisable() => ImageTextLocalization.LanguageChanged -= Refresh;
        private void OnDestroy()
        {
            if (translatedMaterial != null) { if (Application.isPlaying) Destroy(translatedMaterial); else DestroyImmediate(translatedMaterial); }
        }
        public void SetSource(string source, object[] values = null)
        {
            FindTarget(); if (!captured) CaptureOriginal();
            source ??= string.Empty;
            var equal = korean == source && (arguments?.Length ?? 0) == (values?.Length ?? 0);
            if (equal && values != null)
                for (var i = 0; i < values.Length; i++) if (!Equals(arguments[i], values[i])) { equal = false; break; }
            if (equal && renderedLanguage == ImageTextLocalization.Language) return;
            korean = source; arguments = values != null ? (object[])values.Clone() : null;
            Refresh();
        }
        public void Refresh()
        {
            FindTarget(); if (!captured) CaptureOriginal();
            var language = ImageTextLocalization.Language;
            // Capture live Korean style overrides before switching away; never sample a translated font.
            if (renderedLanguage == "ko" && language != "ko") CaptureTypography();
            var value = GameTextLocalization.Render(korean, arguments);
            if (language == "ko")
            {
                if (renderedLanguage != null && renderedLanguage != "ko") RestoreTypography();
            }
            else
            {
                var font = GameTextLocalization.Catalog != null ? GameTextLocalization.Catalog.FontFor(language) : null;
                if (font != null && (value != korean || ContainsKorean(korean))) ApplyTranslatedTypography(font);
            }
            if (tmp != null) tmp.text = value; else legacy.text = value;
            renderedLanguage = language;
        }
        private static bool ContainsKorean(string text)
        {
            if (text == null) return false;
            foreach (var c in text) if (c >= '\uAC00' && c <= '\uD7A3') return true;
            return false;
        }
        private void RestoreTypography()
        {
            if (tmp != null)
            {
                tmp.font = koreanTMPFont; tmp.fontSharedMaterial = koreanMaterial;
                tmp.fontStyle = koreanTMPStyle; tmp.fontWeight = koreanWeight;
                tmp.enableAutoSizing = koreanAutoSize; tmp.fontSizeMin = koreanMin; tmp.fontSizeMax = koreanMax; tmp.fontSize = koreanSize;
            }
            else
            {
                legacy.font = koreanLegacyFont; legacy.fontStyle = koreanLegacyStyle;
                legacy.resizeTextForBestFit = koreanAutoSize; legacy.resizeTextMinSize = (int)koreanMin; legacy.resizeTextMaxSize = (int)koreanMax; legacy.fontSize = (int)koreanSize;
            }
        }
        private void ApplyTranslatedTypography(GameTextCatalog.LanguageFont font)
        {
            var maximum = koreanAutoSize && koreanMax > 0 ? koreanMax : koreanSize;
            if (tmp != null && font.tmp != null)
            {
                if (translatedMaterial == null || materialFont != font.tmp)
                {
                    if (translatedMaterial != null) { if (Application.isPlaying) Destroy(translatedMaterial); else DestroyImmediate(translatedMaterial); }
                    translatedMaterial = new Material(font.tmp.material) { hideFlags = HideFlags.HideAndDontSave };
                    materialFont = font.tmp;
                    if (koreanMaterial != null)
                    {
                        foreach (var property in new[] { "_FaceDilate", "_OutlineWidth", "_OutlineSoftness", "_UnderlayOffsetX", "_UnderlayOffsetY", "_UnderlayDilate", "_UnderlaySoftness" })
                            if (koreanMaterial.HasProperty(property) && translatedMaterial.HasProperty(property)) translatedMaterial.SetFloat(property, koreanMaterial.GetFloat(property));
                        foreach (var property in new[] { "_FaceColor", "_OutlineColor", "_UnderlayColor" })
                            if (koreanMaterial.HasProperty(property) && translatedMaterial.HasProperty(property)) translatedMaterial.SetColor(property, koreanMaterial.GetColor(property));
                        foreach (var keyword in new[] { "OUTLINE_ON", "UNDERLAY_ON", "UNDERLAY_INNER" })
                            if (koreanMaterial.IsKeywordEnabled(keyword)) translatedMaterial.EnableKeyword(keyword);
                    }
                }
                tmp.font = font.tmp; tmp.fontSharedMaterial = translatedMaterial;
                tmp.fontStyle = koreanTMPStyle; tmp.fontWeight = koreanWeight;
                tmp.enableAutoSizing = true; tmp.fontSizeMax = maximum; tmp.fontSizeMin = Mathf.Max(1, maximum * .35f); tmp.fontSize = maximum;
            }
            else if (legacy != null && font.legacy != null)
            {
                legacy.font = font.legacy; legacy.fontStyle = koreanLegacyStyle;
                legacy.resizeTextForBestFit = true; legacy.resizeTextMaxSize = Mathf.RoundToInt(maximum); legacy.resizeTextMinSize = Mathf.Max(1, Mathf.RoundToInt(maximum * .35f)); legacy.fontSize = Mathf.RoundToInt(maximum);
            }
        }
    }
}
