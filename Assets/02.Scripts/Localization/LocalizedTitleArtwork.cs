using UnityEngine;
using UnityEngine.UI;

namespace DreamOfMilitary.Localization
{
    [DisallowMultipleComponent, RequireComponent(typeof(Image))]
    public sealed class LocalizedTitleArtwork : MonoBehaviour
    {
        [SerializeField] private Sprite korean;
        [SerializeField] private Sprite english;
        [SerializeField] private Sprite japanese;
        [SerializeField] private Sprite chinese;
        private Image target;

        public void Configure(Sprite ko, Sprite en, Sprite ja, Sprite zh)
        {
            korean = ko; english = en; japanese = ja; chinese = zh;
            Refresh();
        }

        private void OnEnable() { ImageTextLocalization.LanguageChanged += Refresh; Refresh(); }
        private void OnDisable() => ImageTextLocalization.LanguageChanged -= Refresh;

        public void Refresh()
        {
            if (target == null) target = GetComponent<Image>();
            var sprite = ImageTextLocalization.Language switch
            {
                "en" => english,
                "ja" => japanese,
                "zh" => chinese,
                _ => korean
            };
            target.sprite = sprite != null ? sprite : korean;
            target.preserveAspect = true;
        }
    }
}
