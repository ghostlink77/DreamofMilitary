// ========================
// 선정된 일과 미니게임을 순서대로 실행하는 런타임 관리자
// 명령 표시, 제한시간, 판정, 피드백, 결과 보고서 생성을 담당한다.
// HUD에는 이벤트로 상태를 전달하며 GameState 반영과 씬 이동은 처리하지 않는다.
// ========================

using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace DreamOfMilitary.Routine
{
    public enum RoutineRunState
    {
        Idle = 0,
        ShowingCommand = 1,
        Playing = 2,
        ShowingFeedback = 3,
        ShowingProgress = 4,
        Completed = 5
    }

    public sealed class RoutineRunner : MonoBehaviour
    {
        [Header("일과 설정")]
        [SerializeField] private RoutineConfig _config;

        [Header("미니게임 생성 위치")]
        [SerializeField] private Transform _playAreaRoot;

        private Coroutine _routineCoroutine;
        private GameObject _activeInstance;
        private IMinigame _activeMinigame;
        private MinigameJudgement _pendingJudgement;
        private float _nextMinigameCountdownSeconds;
        private bool _isRunning;
        private bool _acceptingCompletion;
        private bool _hasOutcome;
        private bool _earlyStopRequested;
        private int _runToken;
        private IReadOnlyList<MinigameDef> _sequence;
        private List<RoutineEntry> _entries;
        private float _elapsedSeconds;
        private bool _trainingTimeLimitEnabled = true;

        public MinigameDef CurrentDefinition { get; private set; }
        public bool IsRunning => _isRunning;
        public bool HasTimeLimit => CurrentRunMode != RoutineRunMode.Training || _trainingTimeLimitEnabled;
        public event Action<bool> TimeLimitChanged;
        public RoutineRunState State { get; private set; } = RoutineRunState.Idle;
        public RoutineRunMode CurrentRunMode { get; private set; }

        public event Action<RoutineRunState> StateChanged;
        public event Action<string, int, int> CommandShown;
        public event Action<float> TimeNormalizedChanged;
        public event Action<MinigameJudgement, int> FeedbackShown;
        public event Action<MinigameJudgement, int, int> ProgressShown;
        public event Action<RoutineReport> RoutineCompleted;

        public void StartRoutine(IReadOnlyList<MinigameDef> sequence, int sessionSeed, RoutineRunMode runMode = RoutineRunMode.Routine, float? nextMinigameCountdownSeconds = null, bool trainingTimeLimitEnabled = true)
        {
            if (_isRunning)
            {
                throw new InvalidOperationException("이미 일과가 진행 중입니다.");
            }

            if (_config == null)
            {
                throw new InvalidOperationException("RoutineConfig가 연결되지 않았습니다.");
            }

            if (sequence == null)
            {
                throw new ArgumentNullException(nameof(sequence));
            }

            if (sequence.Count == 0)
            {
                throw new ArgumentException("실행할 미니게임이 없습니다.", nameof(sequence));
            }

            var copiedSequence = new List<MinigameDef>(sequence.Count);

            for (var index = 0; index < sequence.Count; index++)
            {
                var definition = sequence[index];

                if (definition == null)
                {
                    throw new ArgumentException($"{index + 1}번째 미니게임 정의가 null입니다.", nameof(sequence));
                }

                copiedSequence.Add(definition);
            }

            _sequence = copiedSequence;
            _entries = new List<RoutineEntry>(copiedSequence.Count);
            _elapsedSeconds = 0f;
            _trainingTimeLimitEnabled = trainingTimeLimitEnabled;
            _runToken++;
            _isRunning = true;
            CurrentRunMode = runMode;
            _earlyStopRequested = false;
            _nextMinigameCountdownSeconds = Mathf.Max(0f, nextMinigameCountdownSeconds ?? _config.NextMinigameCountdownSeconds);
            _routineCoroutine = StartCoroutine(RunRoutine(copiedSequence, sessionSeed, _runToken, runMode));
        }

        public void SetTrainingTimeLimit(bool enabled)
        {
            if (CurrentRunMode != RoutineRunMode.Training) return;
            _trainingTimeLimitEnabled = enabled;
            TimeLimitChanged?.Invoke(HasTimeLimit);
        }

        public void CompleteEarly()
        {
            if (!_isRunning) return;
            _runToken++;
            _acceptingCompletion = false;
            if (_routineCoroutine != null)
            {
                StopCoroutine(_routineCoroutine);
                _routineCoroutine = null;
            }
            AbortActiveMinigame();
            DestroyActiveInstance();

            // Every unfinished slot is a failure. Completed scores remain intact.
            for (var index = _entries.Count; index < _sequence.Count; index++)
            {
                _entries.Add(new RoutineEntry(GetMinigameId(_sequence[index], index),
                    MinigameJudgement.Failure, 0, _elapsedSeconds));
                _elapsedSeconds = 0f;
            }
            _isRunning = false;
            SetState(RoutineRunState.Completed);
            RoutineCompleted?.Invoke(new RoutineReport(_entries, 0));
        }

        /// <summary>
        /// 다음 미니게임으로 넘어가지 않고, 지금 미니게임의 피드백·진행 화면까지만 마친 뒤
        /// 정상 완료와 같은 경로로 RoutineReport를 만들고 종료하도록 요청한다.
        /// 진급·전역심사에서 합/불이 조기에 확정됐을 때 사용한다.
        /// </summary>
        public void RequestEarlyStop()
        {
            _earlyStopRequested = true;
        }

        public void CancelRoutine()
        {
            if (!_isRunning)
            {
                return;
            }

            _runToken++;
            _acceptingCompletion = false;

            if (_routineCoroutine != null)
            {
                StopCoroutine(_routineCoroutine);
                _routineCoroutine = null;
            }

            AbortActiveMinigame();
            DestroyActiveInstance();

            _isRunning = false;
            SetState(RoutineRunState.Idle);
        }

        private void OnDisable()
        {
            CancelRoutine();
        }

        private IEnumerator RunRoutine(IReadOnlyList<MinigameDef> sequence, int sessionSeed, int runToken, RoutineRunMode runMode)
        {
            var entries = _entries;

            for (var index = 0; index < sequence.Count; index++)
            {
                if (runToken != _runToken)
                {
                    yield break;
                }

                var definition = sequence[index];
                CurrentDefinition = definition;
                _elapsedSeconds = 0f;

                if (!TryPrepareMinigame(definition, index))
                {
                    yield break;
                }

                SetState(RoutineRunState.ShowingCommand);
                CommandShown?.Invoke(definition.CommandText, index + 1, sequence.Count);

                if (_config.CommandDisplaySeconds > 0f)
                {
                    yield return new WaitForSeconds(_config.CommandDisplaySeconds);
                }

                yield return RunSingleMinigame(definition, index, sequence.Count, sessionSeed, runToken, entries, runMode);

                if (runToken != _runToken)
                {
                    yield break;
                }

                if (_earlyStopRequested)
                {
                    break;
                }
            }

            var allSuccessful = entries.Count > 0;

            for (var index = 0; index < entries.Count; index++)
            {
                if (entries[index].Judgement != MinigameJudgement.Success)
                {
                    allSuccessful = false;
                    break;
                }
            }

            var routineBonus = runMode == RoutineRunMode.Routine && allSuccessful ? _config.AllSuccessBonusPoints : 0;
            var report = new RoutineReport(entries, routineBonus);

            _routineCoroutine = null;
            _isRunning = false;

            SetState(RoutineRunState.Completed);
            RoutineCompleted?.Invoke(report);
        }

        private bool TryPrepareMinigame(MinigameDef definition, int index)
        {
            if (definition.Prefab == null)
            {
                HandleRoutineException(new InvalidOperationException($"[{definition.Id}] 미니게임 프리팹이 연결되지 않았습니다."));
                return false;
            }

            var minigameId = GetMinigameId(definition, index);

            try
            {
                _activeInstance = Instantiate(definition.Prefab, _playAreaRoot);

                if (!TryFindMinigame(_activeInstance, out _activeMinigame, out var componentError))
                {
                    throw new InvalidOperationException($"[{minigameId}] {componentError}");
                }

                return true;
            }
            catch (Exception exception)
            {
                HandleRoutineException(exception);
                return false;
            }
        }

        private IEnumerator RunSingleMinigame(MinigameDef definition, int index, int total, int sessionSeed,
            int runToken, List<RoutineEntry> entries, RoutineRunMode runMode)
        {
            var minigameId = GetMinigameId(definition, index);

            // Set the visible gameplay state before Begin so state-driven presentation
            // such as BGM starts with the minigame itself.
            SetState(RoutineRunState.Playing);
            TimeNormalizedChanged?.Invoke(1f);

            try
            {
                _acceptingCompletion = true;
                _hasOutcome = false;

                var randomSeed = unchecked(sessionSeed + index * 397);
                var context = new MinigameContext(definition.DifficultyTier, definition.TimeLimitSeconds, randomSeed);
                _activeMinigame.Begin(context, judgement => AcceptOutcome(runToken, judgement));
            }
            catch (Exception exception)
            {
                HandleRoutineException(exception);
                yield break;
            }

            _elapsedSeconds = 0f;

            while (!_hasOutcome && (!HasTimeLimit || _elapsedSeconds < definition.TimeLimitSeconds))
            {
                yield return null;

                if (runToken != _runToken)
                {
                    yield break;
                }

                if (_hasOutcome)
                {
                    break;
                }

                if (HasTimeLimit)
                {
                    _elapsedSeconds = Mathf.Min(_elapsedSeconds + Time.deltaTime, definition.TimeLimitSeconds);
                    TimeNormalizedChanged?.Invoke(1f - Mathf.Clamp01(_elapsedSeconds / definition.TimeLimitSeconds));
                }
            }

            _acceptingCompletion = false;

            MinigameJudgement judgement;
            var feedbackSeconds = _config.FeedbackDisplaySeconds;

            if (_hasOutcome)
            {
                judgement = _pendingJudgement;
            }
            else
            {
                TimeNormalizedChanged?.Invoke(0f);

                try
                {
                    judgement = ResolveTimeLimitJudgement(definition);
                }
                catch (Exception exception)
                {
                    HandleRoutineException(exception);
                    yield break;
                }

                AbortActiveMinigame();
                feedbackSeconds = Mathf.Max(feedbackSeconds, _config.AbortCleanupGraceSeconds);
            }

            var score = runMode == RoutineRunMode.Routine && judgement == MinigameJudgement.Success ? 1 : 0;
            entries.Add(new RoutineEntry(minigameId, judgement, score, _elapsedSeconds));

            SetState(RoutineRunState.ShowingFeedback);
            FeedbackShown?.Invoke(judgement, score);

            if (feedbackSeconds > 0f)
            {
                yield return new WaitForSeconds(feedbackSeconds);
            }

            if (runToken != _runToken)
            {
                yield break;
            }

            DestroyActiveInstance();

            var hasNextMinigame = index + 1 < total && !_earlyStopRequested;

            if (!hasNextMinigame)
            {
                yield break;
            }

            SetState(RoutineRunState.ShowingProgress);
            ProgressShown?.Invoke(judgement, index + 1, total);
            yield return RunNextMinigameCountdown(runToken);
        }

        private IEnumerator RunNextMinigameCountdown(int runToken)
        {
            var duration = _nextMinigameCountdownSeconds;

            if (duration <= 0f)
            {
                yield break;
            }

            TimeNormalizedChanged?.Invoke(1f);

            var elapsedSeconds = 0f;

            while (elapsedSeconds < duration)
            {
                yield return null;

                if (runToken != _runToken)
                {
                    yield break;
                }

                elapsedSeconds = Mathf.Min(elapsedSeconds + Time.deltaTime, duration);
                TimeNormalizedChanged?.Invoke(1f - Mathf.Clamp01(elapsedSeconds / duration));
            }
        }

        private void HandleRoutineException(Exception exception)
        {
            Debug.LogException(exception, this);

            _runToken++;
            _acceptingCompletion = false;
            AbortActiveMinigame();
            DestroyActiveInstance();

            _routineCoroutine = null;
            _isRunning = false;
            SetState(RoutineRunState.Idle);
        }

        private void AcceptOutcome(int runToken, MinigameJudgement judgement)
        {
            if (!_acceptingCompletion || _hasOutcome || runToken != _runToken)
            {
                return;
            }

            _pendingJudgement = judgement;
            _hasOutcome = true;
        }

        private MinigameJudgement ResolveTimeLimitJudgement(MinigameDef definition)
        {
            switch (definition.TimeLimitRule)
            {
                case MinigameTimeLimitRule.MustCompleteBeforeLimit:
                    return MinigameJudgement.Failure;

                case MinigameTimeLimitRule.SurviveUntilLimit:
                    return MinigameJudgement.Success;

                case MinigameTimeLimitRule.EvaluateAtLimit:
                    if (_activeMinigame is not ITimeLimitResolver resolver)
                    {
                        throw new InvalidOperationException(
                            $"[{definition.Id}] 제한시간 종료 판정을 제공하는 ITimeLimitResolver가 필요합니다.");
                    }

                    return resolver.ResolveAtTimeLimit();

                default:
                    throw new ArgumentOutOfRangeException(nameof(definition.TimeLimitRule));
            }
        }

        private static bool TryFindMinigame(GameObject instance, out IMinigame minigame, out string error)
        {
            minigame = null;
            error = null;
            var behaviours = instance.GetComponentsInChildren<MonoBehaviour>(true);
            var componentCount = 0;

            for (var index = 0; index < behaviours.Length; index++)
            {
                if (behaviours[index] is not IMinigame foundMinigame)
                {
                    continue;
                }

                minigame = foundMinigame;
                componentCount++;
            }

            if (componentCount == 1)
            {
                return true;
            }

            error = componentCount == 0
                ? "프리팹에서 IMinigame 구현체를 찾을 수 없습니다."
                : "프리팹에는 IMinigame 구현체가 하나만 있어야 합니다.";

            minigame = null;
            return false;
        }

        private void AbortActiveMinigame()
        {
            if (_activeMinigame == null)
            {
                return;
            }

            try
            {
                _activeMinigame.Abort();
            }
            catch (Exception exception)
            {
                Debug.LogException(exception, this);
            }
        }

        private void DestroyActiveInstance()
        {
            if (_activeInstance != null)
            {
                Destroy(_activeInstance);
            }

            _activeInstance = null;
            _activeMinigame = null;
            _acceptingCompletion = false;
            _hasOutcome = false;
        }

        private static string GetMinigameId(MinigameDef definition, int index)
        {
            return !string.IsNullOrWhiteSpace(definition.Id) ? definition.Id : $"minigame-{index + 1}";
        }

        private void SetState(RoutineRunState state)
        {
            State = state;
            StateChanged?.Invoke(state);
        }
    }
}
