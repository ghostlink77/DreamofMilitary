using TMPro;
using UnityEngine;

namespace DreamOfMilitary.Localization
{
    [DisallowMultipleComponent, RequireComponent(typeof(TextMeshProUGUI))]
    public sealed class LocalizedImageLabel : MonoBehaviour
    {
        [SerializeField] private ImageTextCatalog catalog;
        [SerializeField] private string key;
        [SerializeField, TextArea] private string korean;
        [SerializeField] private bool outlined;
        private TextMeshProUGUI label;
        public string Key => key;

        public void Configure(ImageTextCatalog source, string textKey, string fallback, bool useOutline)
        {
            catalog = source; key = textKey; korean = fallback; outlined = useOutline;
            Refresh();
        }

        private void OnEnable() { ImageTextLocalization.LanguageChanged += Refresh; Refresh(); }
        private void OnDisable() => ImageTextLocalization.LanguageChanged -= Refresh;

        public void Refresh()
        {
            if (label == null) label = GetComponent<TextMeshProUGUI>();
            if (catalog == null) return;
            label.text = catalog.Resolve(key, korean);
            label.font = catalog.GetFont(key);
            label.fontSharedMaterial = catalog.GetMaterial(outlined, key);
        }
    }
}
