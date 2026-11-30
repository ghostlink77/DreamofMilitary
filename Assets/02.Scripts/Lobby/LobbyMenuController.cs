using DreamOfMilitary.Localization;
using DreamOfMilitary.Progression;
using UnityEngine;
using UnityEngine.UI;
using DreamOfMilitary.Audio;

public sealed class LobbyMenuController : MonoBehaviour
{
    [Header("Rank UI")]
    [SerializeField] private LobbyUIData lobbyUIData;
    [SerializeField] private GameObject[] rankLayers;
    [SerializeField] private Image portraitImage;
    [SerializeField] private Text rankText;
    [SerializeField] private Text serviceMonthsText;

    [Header("Menu")]
    [SerializeField] private Button stageButton;
    [SerializeField] private Button settingButton;
    [SerializeField] private SettingsMenu settingsMenu;
    [SerializeField] private Slider pointSlider;
    [SerializeField] private Text pointText;
    [SerializeField] private Text stageButtonText;
    [SerializeField] private Sprite promotionExamButtonSprite;
    [SerializeField] private string miniGameSceneName = "SampleMiniGameScene";

    public bool CanTakeExam => _canTakeExam;

    private bool _canTakeExam;

    private void Awake()
    {
        stageButton.onClick.AddListener(OnStageButtonClicked);
        settingButton.onClick.AddListener(settingsMenu.OpenFromButton);
    }

    private void Start()
    {
        var gameState = GameState.Instance;

        RefreshRankUI(gameState.CurrentRank);
        GameTextLocalization.Format(serviceMonthsText, "복무 {0}개월 차", gameState.ServiceMonths);

        var routineFlow = DreamOfMilitary.Routine.RoutineFlowController.Instance;
        _canTakeExam = routineFlow.RefreshLobbyPointUI(pointSlider, pointText);

        if (_canTakeExam)
        {
            stageButton.image.sprite = promotionExamButtonSprite;
            GameTextLocalization.Set(stageButtonText, routineFlow.IsDischargeExam() ? "전역 심사" : "진급 심사");
        }
    }

    private void OnDestroy()
    {
        stageButton.onClick.RemoveListener(OnStageButtonClicked);
        settingButton.onClick.RemoveListener(settingsMenu.OpenFromButton);
    }

    private void RefreshRankUI(MilitaryRank rank)
    {
        var rankUI = lobbyUIData.GetRankUI(rank);

        SetRankLayer(rank);
        portraitImage.sprite = rankUI.PortraitSprite;
        GameTextLocalization.Set(rankText, rankUI.RankText);
    }

    private void SetRankLayer(MilitaryRank rank)
    {
        var selectedIndex = (int)rank;
        for (var index = 0; index < rankLayers.Length; index++)
        {
            if (rankLayers[index] != null)
                rankLayers[index].SetActive(index == selectedIndex);
        }
    }

    private void OnStageButtonClicked()
    {
        GameAudioController.Instance?.PlayUiClick();
        var routineFlow = DreamOfMilitary.Routine.RoutineFlowController.Instance;

        if (_canTakeExam)
        {
            routineFlow.BeginExam(miniGameSceneName);
        }
        else
        {
            routineFlow.BeginRoutine(miniGameSceneName);
        }
    }
}
