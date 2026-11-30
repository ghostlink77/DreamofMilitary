using DreamOfMilitary.Localization;
using DreamOfMilitary.Audio;
using DreamOfMilitary.Progression;
using DreamOfMilitary.Routine;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using TMPro;

public sealed class SettingsMenu : MonoBehaviour
{
    [SerializeField] private GameObject panel;
    [SerializeField] private Button settingsButton;
    [SerializeField] private Button closeButton;
    [SerializeField] private Button deleteSaveButton;
    [SerializeField] private Slider musicSlider;
    [SerializeField] private Slider effectsSlider;
    [SerializeField] private GameObject trainingControls;
    [SerializeField] private Button retryTrainingButton;
    [SerializeField] private Button trainingSelectionButton;
    [SerializeField] private Button trainingHelpButton;
    [SerializeField] private Button sessionHelpButton;
    [SerializeField] private Toggle trainingTimeLimitToggle;
    [SerializeField] private TMP_Text trainingTimeLimitLabel;
    [SerializeField] private Button abandonButton;
    [SerializeField] private TMP_Text abandonText;
    [SerializeField] private GameObject confirmationRoot;
    [SerializeField] private TMP_Text confirmationText;
    [SerializeField] private Button confirmButton;
    [SerializeField] private Button cancelButton;
    [SerializeField] private TMP_Text musicValueText;
    [SerializeField] private TMP_Text effectsValueText;
    [SerializeField] private Button developerDeleteSaveButton;

    private static SettingsMenu openMenu;
    private static int lastClosedFrame = -1;
    private float previousTimeScale;
    private bool previousCursorVisible;
    private GameObject previousSelection;

    public static bool BlocksGameplayInput => openMenu != null || Time.frameCount == lastClosedFrame || TrainingHelpMenu.BlocksGameplayInput || DreamOfMilitary.Localization.LanguageSelector.BlocksGameplayInput;

    private void Awake()
    {
        if (settingsButton != null) settingsButton.onClick.AddListener(OpenFromButton);
        closeButton.onClick.AddListener(Close);
        deleteSaveButton.onClick.AddListener(DeleteSave);
        retryTrainingButton.onClick.AddListener(RetryTraining);
        trainingSelectionButton.onClick.AddListener(SelectTraining);
        trainingHelpButton.gameObject.SetActive(false);
        sessionHelpButton.onClick.AddListener(OpenHelp);
        trainingTimeLimitToggle.onValueChanged.AddListener(SetTimeLimit);
        if (trainingTimeLimitLabel == null) trainingTimeLimitLabel = trainingTimeLimitToggle.GetComponentInChildren<TMP_Text>(true);
        musicSlider.onValueChanged.AddListener(UpdateMusicValue);
        effectsSlider.onValueChanged.AddListener(UpdateEffectsValue);
        abandonButton.onClick.AddListener(AskToAbandon);
        confirmButton.onClick.AddListener(ConfirmAbandon);
        cancelButton.onClick.AddListener(CancelAbandon);
        developerDeleteSaveButton = deleteSaveButton;
        panel.SetActive(false);
        confirmationRoot.SetActive(false);
        BuildDeveloperTools();
    }

    private void Update()
    {
        RefreshSettingsButtonVisibility();
        if (Keyboard.current == null || !Keyboard.current.escapeKey.wasPressedThisFrame) return;
        if (DreamOfMilitary.Localization.LanguageSelector.ConsumeEscape()) return;
        if (TrainingHelpMenu.ConsumeEscape()) return;
        if (confirmationRoot.activeSelf) CancelAbandon();
        else if (panel.activeSelf) Close();
        else Open(false);
    }

    public void OpenFromButton()
    {
        var keyboard = Keyboard.current;
        Open(keyboard != null && keyboard.ctrlKey.isPressed && keyboard.shiftKey.isPressed);
    }

    private void Open(bool showDelete)
    {
        TrainingHelpMenu.CloseOpen();
        GameAudioController.Instance?.PlayUiClick();
        if (_developerPanel != null) _developerPanel.SetActive(showDelete);
        deleteSaveButton.gameObject.SetActive(showDelete);
        if (panel.activeSelf) return;

        previousSelection = EventSystem.current?.currentSelectedGameObject;
        previousCursorVisible = Cursor.visible;
        previousTimeScale = Time.timeScale;
        openMenu = this;
        Time.timeScale = 0f;
        Cursor.visible = true;
        confirmationRoot.SetActive(false);
        RefreshSessionControls();
        RefreshDeveloperValues();
        panel.SetActive(true);
        GameAudioController.Instance?.BindVolumeSliders(musicSlider, effectsSlider);
        UpdateMusicValue(musicSlider.value);
        UpdateEffectsValue(effectsSlider.value);
        closeButton.Select();
    }

    private void RefreshSessionControls()
    {
        var flow = RoutineFlowController.Instance;
        var running = flow != null && flow.IsSessionRunning;
        var training = running && flow.CurrentRunMode == RoutineRunMode.Training;
        var session = running && (flow.CurrentRunMode == RoutineRunMode.Routine || flow.CurrentRunMode == RoutineRunMode.Exam);
        trainingControls.SetActive(training);
        trainingHelpButton.gameObject.SetActive(false);
        sessionHelpButton.gameObject.SetActive(session);
        abandonButton.gameObject.SetActive(session);
        if (training)
        {
            trainingTimeLimitToggle.SetIsOnWithoutNotify(flow.TrainingTimeLimitEnabled);
            UpdateTrainingTimeLimitLabel();
        }

        if (session)
            GameTextLocalization.Set(abandonText, flow.CurrentRunMode == RoutineRunMode.Exam ? "심사 때려치기" : "일과 때려치기");
        RefreshSettingsButtonVisibility();
    }

    private void RefreshSettingsButtonVisibility()
    {
        if (settingsButton == null) return;

        var flow = RoutineFlowController.Instance;
        var hideDuringSession = flow != null && flow.IsSessionRunning &&
                                flow.CurrentRunMode != RoutineRunMode.Training;
        var visible = !hideDuringSession;
        if (settingsButton.gameObject.activeSelf != visible)
            settingsButton.gameObject.SetActive(visible);
    }

    private void Close()
    {
        GameAudioController.Instance?.PlayUiClick();
        confirmationRoot.SetActive(false);
        panel.SetActive(false);
        deleteSaveButton.gameObject.SetActive(false);
        if (_developerPanel != null) _developerPanel.SetActive(false);
        if (developerDeleteSaveButton != null) developerDeleteSaveButton.gameObject.SetActive(false);
        RestoreGameplay();
        EventSystem.current?.SetSelectedGameObject(previousSelection);
    }

    private void RetryTraining()
    {
        var flow = RoutineFlowController.Instance;
        Close();
        flow.RetryTraining();
    }

    private void SelectTraining()
    {
        var flow = RoutineFlowController.Instance;
        Close();
        flow.ReturnToTrainingSelection();
    }

    private void SetTimeLimit(bool enabled)
    {
        GameAudioController.Instance?.PlayUiClick();
        RoutineFlowController.Instance?.SetTrainingTimeLimit(enabled);
        UpdateTrainingTimeLimitLabel();
    }

    private void UpdateTrainingTimeLimitLabel()
    {
        if (trainingTimeLimitLabel == null) return;
        var flow = RoutineFlowController.Instance;
        var runner = FindFirstObjectByType<RoutineRunner>();
        var seconds = runner != null && runner.CurrentDefinition != null ? runner.CurrentDefinition.TimeLimitSeconds : 5f;
        GameTextLocalization.Format(trainingTimeLimitLabel, flow == null || flow.TrainingTimeLimitEnabled ? "제한시간 {0}초" : "제한시간 없음", Mathf.RoundToInt(seconds));
    }

    private void OpenHelp()
    {
        var flow = RoutineFlowController.Instance;
        if (flow == null || !flow.IsSessionRunning || flow.CurrentRunMode == RoutineRunMode.Training) return;

        var showDeveloperPanel = _developerPanel != null && _developerPanel.activeSelf;
        if (!TrainingHelpMenu.OpenFromSettings(() =>
        {
            if (openMenu != this || !isActiveAndEnabled) return;
            panel.SetActive(true);
            if (showDeveloperPanel) _developerPanel.SetActive(true);
        })) return;

        panel.SetActive(false);
        if (showDeveloperPanel) _developerPanel.SetActive(false);
    }

    private void UpdateMusicValue(float value)
    {
        if (musicValueText != null) GameTextLocalization.Set(musicValueText, $"{Mathf.RoundToInt(value * 100f)}%");
    }

    private void UpdateEffectsValue(float value)
    {
        if (effectsValueText != null) GameTextLocalization.Set(effectsValueText, $"{Mathf.RoundToInt(value * 100f)}%");
    }

    private void BuildDeveloperTools()
    {
        if (developerDeleteSaveButton == null) return;
        var root = new GameObject("DeveloperSettings", typeof(RectTransform), typeof(CanvasRenderer), typeof(SettingsPanelGraphic));
        root.transform.SetParent(transform, false);
        var rect = (RectTransform)root.transform;
        rect.anchorMin = new Vector2(1f, 1f);
        rect.anchorMax = new Vector2(1f, 1f);
        rect.pivot = new Vector2(1f, 1f);
        rect.anchoredPosition = new Vector2(-4f, -130f);
        rect.sizeDelta = new Vector2(112f, 224f);
        root.GetComponent<SettingsPanelGraphic>().color = Color.white;
        root.SetActive(false);

        var font = GameTextLocalization.KoreanFont(musicValueText);
        var title = CreateDeveloperText(root.transform, "개발자", font, 16, new Vector2(4f, -7f), new Vector2(104f, 26f), TextAlignmentOptions.Center);
        title.fontStyle = FontStyles.Bold;
        CreateDeveloperRow(root.transform, "점수", 1, font);
        CreateDeveloperRow(root.transform, "계급", 2, font);

        developerDeleteSaveButton.transform.SetParent(root.transform, false);
        var deleteRect = developerDeleteSaveButton.GetComponent<RectTransform>();
        deleteRect.anchorMin = new Vector2(0f, 1f);
        deleteRect.anchorMax = new Vector2(0f, 1f);
        deleteRect.pivot = new Vector2(0f, 1f);
        deleteRect.anchoredPosition = new Vector2(6f, -182f);
        deleteRect.sizeDelta = new Vector2(100f, 30f);
        developerDeleteSaveButton.gameObject.SetActive(false);
        root.transform.SetAsLastSibling();
        _developerPanel = root;
        GameTextLocalization.BindHierarchy(root);
        RefreshDeveloperValues();
    }

    private GameObject _developerPanel;
    private TMP_Text _developerScoreText;
    private TMP_Text _developerRankText;

    private void CreateDeveloperRow(Transform parent, string label, int row, TMP_FontAsset font)
    {
        var y = row == 1 ? -38f : -108f;
        var value = CreateDeveloperText(parent, label, font, 14, new Vector2(4f, y), new Vector2(104f, 26f), TextAlignmentOptions.Center);
        if (row == 1) _developerScoreText = value; else _developerRankText = value;
        var buttonY = row == 1 ? -66f : -136f;
        CreateDeveloperButton(parent, row == 1 ? "−100" : "−", font, new Vector2(4f, buttonY), () => AdjustDeveloperValue(row, -1));
        CreateDeveloperButton(parent, row == 1 ? "+100" : "+", font, new Vector2(58f, buttonY), () => AdjustDeveloperValue(row, 1));
    }

    private void AdjustDeveloperValue(int row, int direction)
    {
        var state = GameState.Instance;
        if (state == null) return;
        if (row == 1) state.SetProgressFromDeveloperTools(state.TotalPoints + direction * 100, state.CurrentRank);
        else state.SetProgressFromDeveloperTools(state.TotalPoints, (MilitaryRank)Mathf.Clamp((int)state.CurrentRank + direction, (int)MilitaryRank.PrivateSecondClass, (int)MilitaryRank.Sergeant));
        RefreshDeveloperValues();
        GameAudioController.Instance?.PlayUiClick();
    }

    private void RefreshDeveloperValues()
    {
        var state = GameState.Instance;
        if (state == null) return;
        if (_developerScoreText != null) GameTextLocalization.Format(_developerScoreText, "점수 {0}", state.TotalPoints);
        if (_developerRankText != null) GameTextLocalization.Format(_developerRankText, "계급 {0}", GetRankName(state.CurrentRank));
    }

    private static string GetRankName(MilitaryRank rank)
    {
        return rank switch
        {
            MilitaryRank.PrivateSecondClass => "이병",
            MilitaryRank.PrivateFirstClass => "일병",
            MilitaryRank.Corporal => "상병",
            MilitaryRank.Sergeant => "병장",
            _ => rank.ToString()
        };
    }

    private void CreateDeveloperButton(Transform parent, string label, TMP_FontAsset font, Vector2 position, UnityEngine.Events.UnityAction action)
    {
        var item = new GameObject("Developer_" + label, typeof(RectTransform), typeof(CanvasRenderer), typeof(SettingsPanelGraphic), typeof(Button));
        item.transform.SetParent(parent, false);
        var rect = (RectTransform)item.transform;
        rect.anchorMin = new Vector2(0f, 1f); rect.anchorMax = new Vector2(0f, 1f); rect.pivot = new Vector2(0f, 1f);
        rect.anchoredPosition = position; rect.sizeDelta = new Vector2(50f, 30f);
        item.GetComponent<SettingsPanelGraphic>().color = Color.white;
        var button = item.GetComponent<Button>(); button.transition = Selectable.Transition.None; button.onClick.AddListener(action);
        var text = CreateDeveloperText(item.transform, label, font, label.Length > 1 ? 12 : 18, Vector2.zero, Vector2.zero, TextAlignmentOptions.Center);
        var textRect = (RectTransform)text.transform; textRect.anchorMin = Vector2.zero; textRect.anchorMax = Vector2.one; textRect.offsetMin = Vector2.zero; textRect.offsetMax = Vector2.zero;
    }

    private TMP_Text CreateDeveloperText(Transform parent, string value, TMP_FontAsset font, float size, Vector2 position, Vector2 dimensions, TextAlignmentOptions alignment)
    {
        var item = new GameObject("Text_" + value, typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
        item.transform.SetParent(parent, false);
        var rect = (RectTransform)item.transform; rect.anchorMin = new Vector2(0f, 1f); rect.anchorMax = new Vector2(0f, 1f); rect.pivot = new Vector2(0f, 1f); rect.anchoredPosition = position; rect.sizeDelta = dimensions;
        var text = item.GetComponent<TextMeshProUGUI>(); text.text = value; text.font = font; text.fontSize = size; text.color = Color.black; text.alignment = alignment; text.raycastTarget = false;
        return text;
    }

    private void AskToAbandon()
    {
        var flow = RoutineFlowController.Instance;
        GameTextLocalization.Set(confirmationText, flow.CurrentRunMode == RoutineRunMode.Exam
            ? "정말 심사를 종료하시겠습니까?"
            : "정말 일과를 종료하시겠습니까?");
        confirmationRoot.SetActive(true);
        cancelButton.Select();
    }

    private void ConfirmAbandon()
    {
        var flow = RoutineFlowController.Instance;
        Close();
        flow.AbandonSession();
    }

    private void CancelAbandon()
    {
        confirmationRoot.SetActive(false);
        abandonButton.Select();
    }

    private void OnDisable()
    {
        if (openMenu == this)
        {
            if (!panel.activeSelf) TrainingHelpMenu.CloseOpen();
            panel.SetActive(false);
            RestoreGameplay();
        }
    }

    private void RestoreGameplay()
    {
        openMenu = null;
        lastClosedFrame = Time.frameCount;
        Time.timeScale = previousTimeScale;
        Cursor.visible = previousCursorVisible;
    }

    private void DeleteSave()
    {
        PlayerPrefs.DeleteAll();
        PlayerPrefs.Save();
        GameState.Instance?.ResetAfterPlayerPrefsClear();
        GameAudioController.Instance?.LoadVolumePreferences();
        SceneManager.LoadScene(gameObject.scene.name == "Lobby" ? "Lobby" : "Title");
    }
}
