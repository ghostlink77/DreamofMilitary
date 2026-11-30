using DreamOfMilitary.Localization;
using System;
using DreamOfMilitary.Audio;
using DreamOfMilitary.Routine;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using TMPro;
using System.Collections.Generic;

public sealed class TrainingHelpMenu : MonoBehaviour
{
    [SerializeField] private RoutineRunner runner;
    [SerializeField] private MinigameGuideData guideData;
    [SerializeField] private Button helpButton;
    [SerializeField] private Button closeButton;
    [SerializeField] private GameObject panel;
    [SerializeField] private TMP_Text titleText;
    [SerializeField] private TMP_Text instructionsText;
    private static TrainingHelpMenu instance;
    private static TrainingHelpMenu openMenu;
    private static int lastClosedFrame = -1;
    private float previousTimeScale;
    private bool previousCursorVisible;
    private GameObject previousSelection;
    private bool isOpen;
    private Action returnToSettings;
    private Button treatmentPreviewButton;
    private Image helpBackdrop;
    private Color helpBackdropOriginalColor;
    private CanvasGroup helpWindowGroup;
    private float helpWindowOriginalAlpha;
    private Image helpWindowImage;
    private Color helpWindowOriginalColor;
    private Outline helpWindowOutline;
    private bool helpWindowOutlineOriginallyEnabled;
    private RectTransform previewRoot;
    private readonly List<RectTransform> treatmentTargets = new();
    private readonly List<RectTransform> treatmentBoxes = new();
    private Canvas parentCanvas;
    private int originalCanvasOrder;
    public static bool BlocksGameplayInput => openMenu != null || Time.frameCount == lastClosedFrame;
    private void Awake()
    {
        helpBackdrop = panel.GetComponent<Image>();
        if (helpBackdrop != null) helpBackdropOriginalColor = helpBackdrop.color;
        panel.SetActive(false);
        instance = this;
        parentCanvas = GetComponentInParent<Canvas>();
        if (parentCanvas != null) originalCanvasOrder = parentCanvas.sortingOrder;
        var window = panel.transform.Find("HelpWindow");
        if (window != null)
        {
            helpWindowGroup = window.GetComponent<CanvasGroup>();
            if (helpWindowGroup == null) helpWindowGroup = window.gameObject.AddComponent<CanvasGroup>();
            helpWindowOriginalAlpha = helpWindowGroup.alpha;
            helpWindowImage = window.GetComponent<Image>();
            if (helpWindowImage != null) helpWindowOriginalColor = helpWindowImage.color;
            helpWindowOutline = window.GetComponent<Outline>();
            if (helpWindowOutline != null) helpWindowOutlineOriginallyEnabled = helpWindowOutline.enabled;
        }
        BuildTreatmentPreviewButton(window);
        BuildTreatmentPreviewBoxes(window);
        helpButton.onClick.AddListener(Open);
        closeButton.onClick.AddListener(Close);
    }
    private void OnEnable() { instance = this; runner.StateChanged += Refresh; Refresh(runner.State); }
    private void OnDisable() { runner.StateChanged -= Refresh; Close(); if (instance == this) instance = null; }
    private void OnDestroy()
    {
        helpButton.onClick.RemoveListener(Open);
        closeButton.onClick.RemoveListener(Close);
    }
    private void Refresh(RoutineRunState state)
    {
        var available = runner.IsRunning && runner.CurrentRunMode == RoutineRunMode.Training;
        helpButton.gameObject.SetActive(available);
        if (!runner.IsRunning) Close();
    }
    public void Open()
    {
        TryOpen(null);
    }

    private bool TryOpen(Action onClosed)
    {
        if (isOpen || !runner.IsRunning || runner.CurrentDefinition == null) return false;
        if (onClosed != null && runner.CurrentRunMode == RoutineRunMode.Training) return false;
        if (onClosed == null &&
            (runner.CurrentRunMode != RoutineRunMode.Training || SettingsMenu.BlocksGameplayInput)) return false;
        if (!guideData.TryGet(runner.CurrentDefinition.Prefab, out var guide)) return false;
        GameTextLocalization.Set(titleText, guide.Title);
        GameTextLocalization.Set(instructionsText, guide.Instructions);
        var tccc = UnityEngine.Object.FindFirstObjectByType<TCCC>();
        treatmentTargets.Clear();
        if (tccc != null && tccc.TreatmentPreviewTargets != null)
            foreach (var target in tccc.TreatmentPreviewTargets)
                if (target != null && target.TryGetComponent<RectTransform>(out var rect)) treatmentTargets.Add(rect);
        treatmentPreviewButton.gameObject.SetActive(treatmentTargets.Count == 3);
        SetTreatmentPreview(false);
        previousTimeScale = Time.timeScale;
        previousCursorVisible = Cursor.visible;
        previousSelection = EventSystem.current?.currentSelectedGameObject;
        isOpen = true;
        returnToSettings = onClosed;
        openMenu = this;
        Time.timeScale = 0f;
        Cursor.visible = true;
        panel.SetActive(true);
        if (onClosed != null && parentCanvas != null) parentCanvas.sortingOrder = 101;
        closeButton.Select();
        GameAudioController.Instance?.PlayUiClick();
        return true;
    }
    public void Close()
    {
        if (!isOpen) return;
        isOpen = false;
        panel.SetActive(false);
        SetTreatmentPreview(false);
        var onClosed = returnToSettings;
        returnToSettings = null;
        if (parentCanvas != null && onClosed != null) parentCanvas.sortingOrder = originalCanvasOrder;
        openMenu = null;
        lastClosedFrame = Time.frameCount;
        Time.timeScale = previousTimeScale;
        Cursor.visible = previousCursorVisible;
        onClosed?.Invoke();
        EventSystem.current?.SetSelectedGameObject(previousSelection);
    }
    public static bool ConsumeEscape()
    {
        if (openMenu == null) return false;
        openMenu.Close();
        return true;
    }
    public static void CloseOpen() { if (openMenu != null) openMenu.Close(); }

    public static bool OpenFromSettings(Action onClosed)
    {
        return instance != null && instance.TryOpen(onClosed);
    }

    private void BuildTreatmentPreviewButton(Transform window)
    {
        if (window == null) return;
        var go = new GameObject("TreatmentPreviewButton", typeof(RectTransform), typeof(CanvasRenderer), typeof(SettingsPanelGraphic), typeof(Button), typeof(UnityEngine.EventSystems.EventTrigger));
        go.transform.SetParent(window, false);
        var rect = (RectTransform)go.transform;
        rect.anchorMin = new Vector2(0f, 1f); rect.anchorMax = new Vector2(0f, 1f); rect.pivot = new Vector2(0f, 1f);
        rect.anchoredPosition = new Vector2(40f, -232f); rect.sizeDelta = new Vector2(280f, 44f);
        go.GetComponent<SettingsPanelGraphic>().color = Color.white;
        treatmentPreviewButton = go.GetComponent<Button>(); treatmentPreviewButton.transition = Selectable.Transition.None;
        var labelGo = new GameObject("Label", typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
        labelGo.transform.SetParent(go.transform, false);
        var labelRect = (RectTransform)labelGo.transform; labelRect.anchorMin = Vector2.zero; labelRect.anchorMax = Vector2.one; labelRect.offsetMin = Vector2.zero; labelRect.offsetMax = Vector2.zero;
        var label = labelGo.GetComponent<TextMeshProUGUI>(); label.text = "처치 부위 보기"; label.font = GameTextLocalization.KoreanFont(titleText); label.fontSize = 22f; label.color = Color.black; label.alignment = TextAlignmentOptions.Center; label.raycastTarget = false; GameTextLocalization.Set(label, "처치 부위 보기");
        var trigger = go.GetComponent<UnityEngine.EventSystems.EventTrigger>();
        trigger.triggers = new List<UnityEngine.EventSystems.EventTrigger.Entry>();
        var enter = new UnityEngine.EventSystems.EventTrigger.Entry { eventID = UnityEngine.EventSystems.EventTriggerType.PointerEnter };
        enter.callback.AddListener(_ => SetTreatmentPreview(true)); trigger.triggers.Add(enter);
        var exit = new UnityEngine.EventSystems.EventTrigger.Entry { eventID = UnityEngine.EventSystems.EventTriggerType.PointerExit };
        exit.callback.AddListener(_ => SetTreatmentPreview(false)); trigger.triggers.Add(exit);
        treatmentPreviewButton.gameObject.SetActive(false);
    }

    private void BuildTreatmentPreviewBoxes(Transform window)
    {
        if (window == null) return;
        var root = new GameObject("TreatmentPreviewBoxes", typeof(RectTransform));
        root.transform.SetParent(panel.transform, false);
        previewRoot = (RectTransform)root.transform;
        previewRoot.anchorMin = Vector2.zero; previewRoot.anchorMax = Vector2.one; previewRoot.offsetMin = Vector2.zero; previewRoot.offsetMax = Vector2.zero;
        for (var i = 0; i < 3; i++)
        {
            var box = new GameObject("TreatmentArea_" + i, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            box.transform.SetParent(previewRoot, false);
            var rect = (RectTransform)box.transform; rect.pivot = new Vector2(.5f, .5f); rect.anchorMin = new Vector2(.5f, .5f); rect.anchorMax = new Vector2(.5f, .5f);
            var image = box.GetComponent<Image>(); image.color = new Color(1f, .03f, .03f, .2f); image.raycastTarget = false;
            treatmentBoxes.Add(rect);
        }
        root.transform.SetSiblingIndex(window.GetSiblingIndex());
        root.SetActive(false);
    }

    private void SetTreatmentPreview(bool show)
    {
        show = show && isOpen && treatmentTargets.Count == 3;
        if (helpBackdrop != null)
        {
            var backdropColor = helpBackdropOriginalColor;
            if (show) backdropColor.a = 0f;
            helpBackdrop.color = backdropColor;
        }
        // Fade the entire window once, including TMP text and buttons.
        // Keep the background's original alpha so it is not multiplied by 0.2 twice.
        if (helpWindowImage != null) helpWindowImage.color = helpWindowOriginalColor;
        if (helpWindowGroup != null) helpWindowGroup.alpha = show ? .2f : helpWindowOriginalAlpha;
        // Outline duplicates the entire filled quad: it bleeds white through a translucent background.
        if (helpWindowOutline != null) helpWindowOutline.enabled = !show && helpWindowOutlineOriginallyEnabled;
        if (previewRoot == null) return;
        previewRoot.gameObject.SetActive(show);
        if (!show) return;
        var canvasRect = (RectTransform)parentCanvas.transform;
        var camera = parentCanvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : parentCanvas.worldCamera;
        for (var i = 0; i < 3; i++)
        {
            var corners = new Vector3[4]; treatmentTargets[i].GetWorldCorners(corners);
            Vector2 min = new(float.MaxValue, float.MaxValue), max = new(float.MinValue, float.MinValue);
            for (var c = 0; c < 4; c++)
            {
                var screen = RectTransformUtility.WorldToScreenPoint(camera, corners[c]);
                if (RectTransformUtility.ScreenPointToLocalPointInRectangle(canvasRect, screen, camera, out var local))
                { min = Vector2.Min(min, local); max = Vector2.Max(max, local); }
            }
            treatmentBoxes[i].anchoredPosition = (min + max) * .5f;
            treatmentBoxes[i].sizeDelta = max - min;
        }
    }
}
