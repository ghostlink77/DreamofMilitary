using DreamOfMilitary.Localization;
using System;
using DreamOfMilitary.Audio;
using UnityEngine;
using UnityEngine.UI;

namespace DreamOfMilitary.Routine
{
    public sealed class TrainingResultView : MonoBehaviour
    {
        [SerializeField] private GameObject resultRoot;
        [SerializeField] private Text resultText;
        [SerializeField] private Button retryButton;
        [SerializeField] private Button selectionButton;

        private Action retry;
        private Action select;

        private void Awake()
        {
            retryButton.onClick.AddListener(Retry);
            selectionButton.onClick.AddListener(Select);
            resultRoot.SetActive(false);
        }

        private void OnDestroy()
        {
            retryButton.onClick.RemoveListener(Retry);
            selectionButton.onClick.RemoveListener(Select);
        }

        public void Show(bool success, Action onRetry, Action onSelect)
        {
            retry = onRetry;
            select = onSelect;
            GameTextLocalization.Set(resultText, success ? "훈련 성공!" : "훈련 실패");
            retryButton.interactable = true;
            selectionButton.interactable = true;
            resultRoot.SetActive(true);
            retryButton.Select();
        }

        private void Retry() => Complete(retry);
        private void Select() => Complete(select);

        private void Complete(Action action)
        {
            if (!retryButton.interactable)
            {
                return;
            }
            retryButton.interactable = false;
            selectionButton.interactable = false;
            GameAudioController.Instance?.PlayUiClick();
            action?.Invoke();
        }
    }
}
