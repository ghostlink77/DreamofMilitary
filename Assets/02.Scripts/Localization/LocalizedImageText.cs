using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace DreamOfMilitary.Localization
{
    [DisallowMultipleComponent, RequireComponent(typeof(Image))]
    public sealed class LocalizedImageText : MonoBehaviour
    {
        [SerializeField] private ImageTextCatalog catalog;
        [SerializeField] private Sprite boundSprite;
        [SerializeField] private RectTransform textRoot;
        [SerializeField] private TextMeshProUGUI[] labels = Array.Empty<TextMeshProUGUI>();
        private Image image;
        private bool refreshing;

        public void Configure(ImageTextCatalog source) { catalog = source; Refresh(); }
        private void OnEnable()
        {
            image = GetComponent<Image>();
            image.RegisterDirtyVerticesCallback(SyncTint);
            Refresh();
        }
        private void OnDisable()
        {
            if (image != null) image.UnregisterDirtyVerticesCallback(SyncTint);
        }
        private void OnRectTransformDimensionsChange() { if (!refreshing && textRoot != null) UpdateLayout(); }

        public static void RefreshFor(Image target)
        {
            if (target != null && target.TryGetComponent<LocalizedImageText>(out var localized)) localized.Refresh();
        }

        public void Refresh()
        {
            if (refreshing || catalog == null) return;
            refreshing = true;
            try
            {
                if (image == null) image = GetComponent<Image>();
                var entry = catalog.Find(image.sprite);
                if (entry == null)
                {
                    if (textRoot != null) textRoot.gameObject.SetActive(false);
                    boundSprite = null;
                    return;
                }
                if (textRoot == null || boundSprite != image.sprite || labels.Length != entry.labels.Length)
                {
                    // Only this component's owned children are rebuilt; gameplay/UI children are untouched.
                    if (textRoot != null)
                    {
                        textRoot.gameObject.SetActive(false);
                        if (Application.isPlaying) Destroy(textRoot.gameObject); else DestroyImmediate(textRoot.gameObject);
                    }
                    var root = new GameObject("LocalizedText", typeof(RectTransform));
                    textRoot = (RectTransform)root.transform;
                    textRoot.SetParent(transform, false);
                    textRoot.anchorMin = textRoot.anchorMax = new Vector2(.5f, .5f);
                    textRoot.pivot = new Vector2(.5f, .5f);
                    labels = new TextMeshProUGUI[entry.labels.Length];
                    for (var i = 0; i < labels.Length; i++)
                    {
                        var spec = entry.labels[i];
                        var child = new GameObject(spec.key, typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
                        child.transform.SetParent(textRoot, false);
                        var label = child.GetComponent<TextMeshProUGUI>();
                        label.raycastTarget = false;
                        label.color = spec.color;
                        label.alignment = TextAlignmentOptions.Center;
                        label.enableAutoSizing = true;
                        label.textWrappingMode = TextWrappingModes.Normal;
                        label.overflowMode = TextOverflowModes.Truncate;
                        label.margin = Vector4.zero;
                        label.extraPadding = true;
                        label.font = catalog.GetFont();
                        child.AddComponent<LocalizedImageLabel>().Configure(catalog, spec.key, spec.korean, spec.outline > 0f);
                        labels[i] = label;
                    }
                    boundSprite = image.sprite;
                }
                textRoot.gameObject.SetActive(image.enabled);
                UpdateLayout();
                SyncTint();
            }
            finally { refreshing = false; }
        }

        private void SyncTint()
        {
            var entry = catalog != null && image != null ? catalog.Find(image.sprite) : null;
            if (entry == null) return;
            for (var i = 0; i < labels.Length && i < entry.labels.Length; i++)
                if (labels[i] != null) labels[i].color = entry.labels[i].color * image.color;
        }

        private void UpdateLayout()
        {
            if (image == null) image = GetComponent<Image>();
            var entry = catalog != null ? catalog.Find(image.sprite) : null;
            if (entry == null || textRoot == null) return;
            var spriteRect = image.sprite.rect;
            var draw = image.GetPixelAdjustedRect();
            if (image.preserveAspect && spriteRect.height > 0f)
            {
                var ratio = spriteRect.width / spriteRect.height;
                var pivot = image.rectTransform.pivot;
                if (ratio > draw.width / draw.height)
                {
                    var h = draw.width / ratio;
                    draw.y += (draw.height - h) * pivot.y; draw.height = h;
                }
                else
                {
                    var w = draw.height * ratio;
                    draw.x += (draw.width - w) * pivot.x; draw.width = w;
                }
            }
            textRoot.localPosition = draw.center;
            textRoot.sizeDelta = draw.size;
            textRoot.gameObject.layer = gameObject.layer;
            var scale = draw.height / spriteRect.height;
            for (var i = 0; i < labels.Length && i < entry.labels.Length; i++)
            {
                if (labels[i] == null) continue;
                labels[i].gameObject.layer = gameObject.layer;
                var spec = entry.labels[i];
                // Catalog rectangles use top-left texture pixels; sprite.rect is bottom-left and may be tightly cropped.
                var box = spec.pixels;
                var left = (box.x - spriteRect.x) / spriteRect.width;
                var right = (box.xMax - spriteRect.x) / spriteRect.width;
                var top = (entry.textureSize.y - box.y - spriteRect.y) / spriteRect.height;
                var bottom = (entry.textureSize.y - box.yMax - spriteRect.y) / spriteRect.height;
                var rect = labels[i].rectTransform;
                rect.anchorMin = new Vector2(left, bottom);
                rect.anchorMax = new Vector2(right, top);
                rect.offsetMin = rect.offsetMax = Vector2.zero;
                rect.localRotation = Quaternion.Euler(0f, 0f, spec.rotation);
                var size = spec.fontSize * scale * catalog.GetFontSizeMultiplier(spec.key);
                labels[i].fontSizeMax = size;
                labels[i].fontSizeMin = size * .2f;
                labels[i].fontSize = size;
            }
        }
    }
}
