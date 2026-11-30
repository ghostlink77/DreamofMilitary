using System;
using DreamOfMilitary.Audio;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.Events;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace DreamOfMilitary.Localization
{
    public sealed class LanguageSelector : MonoBehaviour
    {
        [Serializable]
        public sealed class Option
        {
            public string code;
            public Button button;
            public TextMeshProUGUI label;
            public GameObject selectedMark;
            public Image background;
        }

        [SerializeField] private ImageTextCatalog catalog;
        [SerializeField] private Button openButton;
        [SerializeField] private RectTransform popupRoot;
        [SerializeField] private RectTransform card;
        [SerializeField] private TextMeshProUGUI heading;
        [SerializeField] private Button backdrop;
        [SerializeField] private Option[] options = Array.Empty<Option>();
        private UnityAction[] optionActions;
        private bool initialized;
        private static LanguageSelector opened;
        private static int lastClosedFrame = -1;
        private static int escapeConsumedFrame = -1;

        public bool IsOpen => popupRoot != null && popupRoot.gameObject.activeSelf;
        public static bool BlocksGameplayInput => opened != null || lastClosedFrame == Time.frameCount;

        public void Configure(ImageTextCatalog source, Button trigger, RectTransform popup, RectTransform panel,
            TextMeshProUGUI title, Button dismiss, Option[] choices)
        {
            catalog = source; openButton = trigger; popupRoot = popup; card = panel;
            heading = title; backdrop = dismiss; options = choices;
            Refresh();
        }

        private void Awake() { Initialize(); popupRoot.gameObject.SetActive(false); }
        private void OnEnable() { ImageTextLocalization.LanguageChanged += Refresh; Refresh(); }
        private void OnDisable() { ImageTextLocalization.LanguageChanged -= Refresh; Hide(false, false); }
        private void Update()
        {
            if (opened == this && Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
                ConsumeEscape();
        }

        private void Initialize()
        {
            if (initialized) return;
            openButton.onClick.AddListener(Toggle);
            backdrop.onClick.AddListener(Close);
            optionActions = new UnityAction[options.Length];
            for (var i = 0; i < options.Length; i++)
            {
                var code = options[i].code;
                optionActions[i] = () => Choose(code);
                options[i].button.onClick.AddListener(optionActions[i]);
            }
            initialized = true;
        }

        private void OnDestroy()
        {
            Hide(false, false);
            if (popupRoot != null && !popupRoot.IsChildOf(transform)) Destroy(popupRoot.gameObject);
            if (!initialized) return;
            if (openButton != null) openButton.onClick.RemoveListener(Toggle);
            if (backdrop != null) backdrop.onClick.RemoveListener(Close);
            for (var i = 0; i < options.Length; i++)
                if (options[i].button != null) options[i].button.onClick.RemoveListener(optionActions[i]);
        }

        private void Toggle() { if (IsOpen) Close(); else Open(); }

        public void Open()
        {
            if (IsOpen) return;
            Initialize();
            if (opened != null && opened != this) opened.Hide(false);
            var canvas = GetComponentInParent<Canvas>().rootCanvas;
            var canvasRect = (RectTransform)canvas.transform;
            popupRoot.SetParent(canvasRect, false);
            popupRoot.anchorMin = Vector2.zero; popupRoot.anchorMax = Vector2.one;
            popupRoot.offsetMin = popupRoot.offsetMax = Vector2.zero;
            popupRoot.SetAsLastSibling();
            popupRoot.gameObject.SetActive(true);
            opened = this;
            Refresh();
            Canvas.ForceUpdateCanvases();
            var corners = new Vector3[4];
            ((RectTransform)openButton.transform).GetWorldCorners(corners);
            var camera = canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera;
            var screen = RectTransformUtility.WorldToScreenPoint(camera, corners[3]);
            RectTransformUtility.ScreenPointToLocalPointInRectangle(canvasRect, screen, camera, out var local);
            var bounds = canvasRect.rect;
            var width = card.rect.width; var height = card.rect.height;
            var x = Mathf.Clamp(local.x, bounds.xMin + width + 18f, bounds.xMax - 18f);
            var y = Mathf.Clamp(local.y - 10f, bounds.yMin + height + 18f, bounds.yMax - 18f);
            card.anchorMin = card.anchorMax = canvasRect.pivot;
            card.pivot = new Vector2(1f, 1f);
            card.anchoredPosition = new Vector2(x, y);
            foreach (var option in options)
                if (option.code == ImageTextLocalization.Language) { option.button.Select(); break; }
            GameAudioController.Instance?.PlayUiClick();
        }

        public void Close() => Hide(true);

        private void Hide(bool focusButton, bool restoreParent = true)
        {
            if (popupRoot == null || !popupRoot.gameObject.activeSelf) return;
            popupRoot.gameObject.SetActive(false);
            if (restoreParent)
            {
                popupRoot.SetParent(transform, false);
                popupRoot.anchorMin = Vector2.zero; popupRoot.anchorMax = Vector2.one;
                popupRoot.offsetMin = popupRoot.offsetMax = Vector2.zero;
            }
            if (opened == this) opened = null;
            lastClosedFrame = Time.frameCount;
            if (focusButton && openButton != null && openButton.IsActive()) openButton.Select();
        }

        private void Choose(string code)
        {
            ImageTextLocalization.SetLanguage(code);
            GameAudioController.Instance?.PlayUiClick();
            Hide(true);
        }

        public void Refresh()
        {
            if (catalog == null || heading == null) return;
            heading.text = catalog.Resolve("language.heading", "언어");
            heading.font = catalog.GetFont();
            foreach (var option in options)
            {
                var selected = option.code == ImageTextLocalization.Language;
                option.selectedMark.SetActive(selected);
                option.background.color = selected ? new Color(.88f, .93f, 1f) : Color.white;
            }
        }

        public static bool ConsumeEscape()
        {
            if (escapeConsumedFrame == Time.frameCount) return true;
            if (opened == null) return false;
            opened.Hide(true); escapeConsumedFrame = Time.frameCount;
            return true;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() { opened = null; lastClosedFrame = -1; escapeConsumedFrame = -1; }
    }
}
