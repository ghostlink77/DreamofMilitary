using DreamOfMilitary.Localization;
using System;
using System.Collections.Generic;
using DreamOfMilitary.Progression;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace DreamOfMilitary.Routine
{
    [DisallowMultipleComponent]
    public sealed class RoutineFlowController : MonoBehaviour
    {
        public static RoutineFlowController Instance { get; private set; }

        [SerializeField] private ProgressionConfig progressionConfig;
        [SerializeField] private RoutineConfig routineConfig;
        [SerializeField] private MinigameCatalog minigameCatalog;
        [SerializeField] private string endingSceneName;

        private RoutineSelector _routineSelector;
        private IReadOnlyList<MinigameDef> _selectedRoutine;
        private RoutineRunner _activeRunner;
        private RoutineResultView _activeResultView;
        private RoutineExamResultView _activeExamResultView;
        private TrainingResultView _trainingResultView;
        private bool _trainingSelectionRequested;
        private RoutineRunMode _runMode;
        private string _lobbySceneName;
        private string _minigameSceneName;
        private int _sessionSeed;
        private int _examRequiredSuccessCount;
        private int _examSuccessCount;
        private int _examFailureCount;
        private bool _isTransitioning;
        private bool _sessionAbandoned;
        private bool _trainingTimeLimitEnabled;

        public RoutineRunMode CurrentRunMode => _runMode;
        public bool IsSessionRunning => _activeRunner != null && _activeRunner.IsRunning;
        public bool TrainingTimeLimitEnabled => _trainingTimeLimitEnabled;
        public IReadOnlyList<MinigameDef> TrainingDefinitions => minigameCatalog.Definitions;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;
            DontDestroyOnLoad(gameObject);

            if (progressionConfig == null)
            {
                throw new InvalidOperationException("ProgressionConfig가 연결되지 않았습니다.");
            }

            if (routineConfig == null)
            {
                throw new InvalidOperationException("RoutineConfig가 연결되지 않았습니다.");
            }

            if (minigameCatalog == null)
            {
                throw new InvalidOperationException("MinigameCatalog가 연결되지 않았습니다.");
            }

            _routineSelector = new RoutineSelector(minigameCatalog);
            _trainingTimeLimitEnabled = PlayerPrefs.GetInt("Training.TimeLimitEnabled", 1) != 0;
        }

        private void OnEnable()
        {
            SceneManager.sceneLoaded += OnSceneLoaded;
        }

        private void OnDisable()
        {
            SceneManager.sceneLoaded -= OnSceneLoaded;
            UnsubscribeActiveRunner();
        }

        private void OnDestroy()
        {
            if (Instance == this)
            {
                Instance = null;
            }
        }

        public void BeginRoutine(string minigameSceneName)
        {
            if (_isTransitioning || _activeRunner != null)
            {
                return;
            }

            var snapshot = ValidateAndCaptureSnapshot(minigameSceneName);
            var stage = progressionConfig.GetRoutineStage(snapshot.Rank);

            _sessionSeed = Environment.TickCount;
            _selectedRoutine = _routineSelector.SelectRoutine(stage, routineConfig.MinigameCount, _sessionSeed);
            _runMode = RoutineRunMode.Routine;
            _sessionAbandoned = false;
            _examRequiredSuccessCount = 0;

            BeginTransition(minigameSceneName);
        }

        public void BeginExam(string minigameSceneName)
        {
            if (_isTransitioning || _activeRunner != null)
            {
                return;
            }

            var snapshot = ValidateAndCaptureSnapshot(minigameSceneName);

            if (!progressionConfig.CanTakeExam(snapshot))
            {
                throw new InvalidOperationException("현재 심사 자격 조건을 충족하지 않았습니다.");
            }

            var stage = progressionConfig.GetRoutineStage(snapshot.Rank);
            var examMinigameCount = progressionConfig.GetExamMinigameCount(snapshot.Rank);

            _sessionSeed = Environment.TickCount;
            _selectedRoutine = _routineSelector.SelectRoutine(stage, examMinigameCount, _sessionSeed);
            _runMode = RoutineRunMode.Exam;
            _sessionAbandoned = false;
            _examRequiredSuccessCount = progressionConfig.GetExamRequiredSuccessCount(snapshot.Rank);
            _examSuccessCount = 0;
            _examFailureCount = 0;

            BeginTransition(minigameSceneName);
        }

        public IReadOnlyList<MinigameDef> GetUnlockedTrainingGames(MilitaryRank rank)
        {
            var stage = progressionConfig.GetRoutineStage(rank);
            var unlocked = new List<MinigameDef>();
            foreach (var definition in minigameCatalog.Definitions)
            {
                if (definition == null || definition.Prefab == null) continue;
                for (var index = 0; index <= (int)stage; index++)
                {
                    if (!definition.SupportsStage((RoutineStage)index)) continue;
                    unlocked.Add(definition);
                    break;
                }
            }
            return unlocked;
        }

        public void BeginTraining(MinigameDef definition, string minigameSceneName)
        {
            if (_isTransitioning || _activeRunner != null) return;
            var snapshot = ValidateAndCaptureSnapshot(minigameSceneName);
            if (!Application.CanStreamedLevelBeLoaded(minigameSceneName))
                throw new InvalidOperationException("훈련을 실행할 씬이 빌드 목록에 없습니다.");

            var unlocked = GetUnlockedTrainingGames(snapshot.Rank);
            var available = false;
            foreach (var candidate in unlocked)
                if (candidate == definition) available = true;
            if (!available)
                throw new InvalidOperationException("해금된 미니게임과 난이도만 훈련할 수 있습니다.");

            _sessionSeed = Environment.TickCount;
            _selectedRoutine = new[] { definition };
            _runMode = RoutineRunMode.Training;
            _sessionAbandoned = false;
            BeginTransition(minigameSceneName);
        }

        public bool ConsumeTrainingSelectionRequest()
        {
            var requested = _trainingSelectionRequested;
            _trainingSelectionRequested = false;
            return requested;
        }

        public void SetTrainingTimeLimit(bool enabled)
        {
            _trainingTimeLimitEnabled = enabled;
            PlayerPrefs.SetInt("Training.TimeLimitEnabled", enabled ? 1 : 0);
            PlayerPrefs.Save();
            if (_activeRunner != null && _runMode == RoutineRunMode.Training)
                _activeRunner.SetTrainingTimeLimit(enabled);
        }

        public void AbandonSession()
        {
            if (!IsSessionRunning || _runMode == RoutineRunMode.Training) return;
            _sessionAbandoned = true;
            _activeRunner.CompleteEarly();
        }

        public void RetryTraining()
        {
            if (_runMode != RoutineRunMode.Training || string.IsNullOrEmpty(_minigameSceneName)) return;
            CancelActiveTraining();
            _sessionSeed = Environment.TickCount;
            _isTransitioning = true;
            SceneManager.LoadScene(_minigameSceneName);
        }

        public void ReturnToTrainingSelection()
        {
            if (_runMode != RoutineRunMode.Training) return;
            CancelActiveTraining();
            _trainingSelectionRequested = true;
            ReturnToLobby();
        }

        private void CancelActiveTraining()
        {
            var runner = _activeRunner;
            UnsubscribeActiveRunner();
            runner?.CancelRoutine();
        }

        public bool IsDischargeExam()
        {
            return progressionConfig.IsDischargeExam(GameState.Instance.CaptureSnapshot());
        }

        public bool RefreshLobbyPointUI(Slider pointSlider, Text pointText)
        {
            var state = GameState.Instance.CaptureSnapshot();
            var requiredPoints = progressionConfig.GetRequiredCumulativePoints(state.Rank);

            pointSlider.minValue = 0;
            pointSlider.maxValue = requiredPoints;
            pointSlider.value = state.TotalPoints;
            pointSlider.interactable = false;
            GameTextLocalization.Set(pointText, $"{state.TotalPoints} / {requiredPoints}");
            return state.TotalPoints >= requiredPoints;
        }

        private GameStateSnapshot ValidateAndCaptureSnapshot(string minigameSceneName)
        {
            if (string.IsNullOrWhiteSpace(minigameSceneName))
            {
                throw new ArgumentException("미니게임 씬 이름이 비어 있습니다.", nameof(minigameSceneName));
            }

            if (GameState.Instance == null)
            {
                throw new InvalidOperationException("GameState가 존재하지 않습니다.");
            }

            return GameState.Instance.CaptureSnapshot();
        }

        private void BeginTransition(string minigameSceneName)
        {
            _lobbySceneName = SceneManager.GetActiveScene().name;
            _minigameSceneName = minigameSceneName;
            _isTransitioning = true;

            SceneManager.LoadScene(_minigameSceneName);
        }

        private void OnSceneLoaded(Scene scene, LoadSceneMode loadSceneMode)
        {
            if (!_isTransitioning || scene.name != _minigameSceneName)
            {
                return;
            }

            _isTransitioning = false;
            _activeRunner = FindFirstObjectByType<RoutineRunner>();

            if (_activeRunner == null)
            {
                Debug.LogError($"{scene.name} 씬에서 RoutineRunner를 찾지 못했습니다.");
                ReturnToLobby();
                return;
            }

            if (_runMode == RoutineRunMode.Routine)
            {
                _activeResultView = FindFirstObjectByType<RoutineResultView>(FindObjectsInactive.Include);
                _activeExamResultView = null;

                if (_activeResultView == null)
                {
                    Debug.LogError($"{scene.name} 씬에서 RoutineResultView를 찾지 못했습니다.");
                    ReturnToLobby();
                    return;
                }
            }
            else if (_runMode == RoutineRunMode.Training)
            {
                _trainingResultView = FindFirstObjectByType<TrainingResultView>(FindObjectsInactive.Include);
                if (_trainingResultView == null)
                {
                    Debug.LogError("훈련 결과 화면이 연결되지 않았습니다.");
                    ReturnToLobby();
                    return;
                }
            }
            else
            {
                _activeResultView = null;
                _activeExamResultView = FindFirstObjectByType<RoutineExamResultView>(FindObjectsInactive.Include);

                if (_activeExamResultView == null)
                {
                    Debug.LogError($"{scene.name} 씬에서 RoutineExamResultView를 찾지 못했습니다.");
                    ReturnToLobby();
                    return;
                }
            }

            _activeRunner.RoutineCompleted += OnRoutineCompleted;

            if (_runMode == RoutineRunMode.Exam)
            {
                _activeRunner.FeedbackShown += OnExamFeedbackShown;
            }

            var countdownSeconds = routineConfig.GetNextMinigameCountdownSeconds(GameState.Instance.CurrentRank);
            _activeRunner.StartRoutine(_selectedRoutine, _sessionSeed, _runMode, countdownSeconds, _trainingTimeLimitEnabled);
        }

        private void OnExamFeedbackShown(MinigameJudgement judgement, int score)
        {
            if (judgement == MinigameJudgement.Success)
            {
                _examSuccessCount++;
            }
            else
            {
                _examFailureCount++;
            }

            var remaining = _selectedRoutine.Count - (_examSuccessCount + _examFailureCount);
            var confirmedPass = _examSuccessCount >= _examRequiredSuccessCount;
            var confirmedFail = _examSuccessCount + remaining < _examRequiredSuccessCount;

            if (confirmedPass || confirmedFail)
            {
                _activeRunner.RequestEarlyStop();
            }
        }

        private void OnRoutineCompleted(RoutineReport report)
        {
            if (report == null)
            {
                throw new ArgumentNullException(nameof(report));
            }

            if (GameState.Instance == null)
            {
                throw new InvalidOperationException("GameState가 존재하지 않습니다.");
            }

            var runMode = _runMode;
            var examRequiredSuccessCount = _examRequiredSuccessCount;

            UnsubscribeActiveRunner();

            if (runMode == RoutineRunMode.Training)
            {
                _trainingResultView.Show(report.IsAllSuccessful, RetryTraining, ReturnToTrainingSelection);
            }
            else if (runMode == RoutineRunMode.Exam)
            {
                CompleteExam(report, examRequiredSuccessCount);
            }
            else
            {
                CompleteRoutine(report);
            }
        }

        private void CompleteRoutine(RoutineReport report)
        {
            if (_activeResultView == null)
            {
                Debug.LogError("일과 결과 화면을 표시할 RoutineResultView가 없습니다.");
                ReturnToLobby();
                return;
            }

            var beforeSettlement = GameState.Instance.CaptureSnapshot();
            GameState.Instance.ApplyRoutineSettlement(report);
            var afterSettlement = GameState.Instance.CaptureSnapshot();
            var requiredPoints = progressionConfig.GetRequiredCumulativePoints(afterSettlement.Rank);

            var resultData = new RoutineResultData(
                afterSettlement.ServiceMonths,
                report.SuccessCount,
                report.FailureCount,
                report.TotalPoints,
                report.RoutinePerfectBonus,
                beforeSettlement.TotalPoints,
                afterSettlement.TotalPoints,
                requiredPoints);

            _activeResultView.Show(resultData, ContinueAfterRoutineResult);
        }

        private void ContinueAfterRoutineResult()
        {
            var lobbySceneName = _lobbySceneName;
            ClearSession();
            SceneManager.LoadScene(lobbySceneName);
        }

        private void CompleteExam(RoutineReport report, int requiredSuccessCount)
        {
            var beforeSettlement = GameState.Instance.CaptureSnapshot();
            var passed = !_sessionAbandoned && report.SuccessCount >= requiredSuccessCount;
            var isDischargeExam = progressionConfig.IsDischargeExam(beforeSettlement);

            GameState.Instance.ApplyExamSettlement(report);
            var afterSettlement = GameState.Instance.CaptureSnapshot();

            if (passed && isDischargeExam)
            {
                if (string.IsNullOrWhiteSpace(endingSceneName))
                {
                    throw new InvalidOperationException("endingSceneName이 연결되지 않았습니다.");
                }

                ClearSession();
                SceneManager.LoadScene(endingSceneName);
                return;
            }

            if (passed)
            {
                GameState.Instance.TryPromote();
            }

            var resultMessage = isDischargeExam
                ? "전역 실패.."
                : $"{GetPromotionRankName(beforeSettlement.Rank)} 진급 {(passed ? "성공!" : "실패..")}";

            _activeExamResultView.Show(
                afterSettlement.ServiceMonths,
                resultMessage,
                ContinueAfterExamResult);
        }

        private static string GetPromotionRankName(MilitaryRank currentRank)
        {
            return currentRank switch
            {
                MilitaryRank.PrivateSecondClass => "일병",
                MilitaryRank.PrivateFirstClass => "상병",
                MilitaryRank.Corporal => "병장",
                _ => throw new ArgumentOutOfRangeException(nameof(currentRank))
            };
        }

        private void ContinueAfterExamResult()
        {
            var lobbySceneName = _lobbySceneName;
            ClearSession();
            SceneManager.LoadScene(lobbySceneName);
        }

        private void ReturnToLobby()
        {
            var lobbySceneName = _lobbySceneName;
            ClearSession();

            if (!string.IsNullOrWhiteSpace(lobbySceneName))
            {
                SceneManager.LoadScene(lobbySceneName);
            }
        }

        private void UnsubscribeActiveRunner()
        {
            if (_activeRunner == null)
            {
                return;
            }

            _activeRunner.RoutineCompleted -= OnRoutineCompleted;
            _activeRunner.FeedbackShown -= OnExamFeedbackShown;
            _activeRunner = null;
        }

        private void ClearSession()
        {
            UnsubscribeActiveRunner();

            _trainingResultView = null;
            _sessionAbandoned = false;
            _selectedRoutine = null;
            _activeResultView = null;
            _activeExamResultView = null;
            _lobbySceneName = null;
            _minigameSceneName = null;
            _sessionSeed = 0;
            _runMode = RoutineRunMode.Routine;
            _examRequiredSuccessCount = 0;
            _examSuccessCount = 0;
            _examFailureCount = 0;
            _isTransitioning = false;
        }
    }
}
