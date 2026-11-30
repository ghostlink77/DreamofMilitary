using DreamOfMilitary.Localization;
using System;
using System.Collections.Generic;
using System.Linq;
using DreamOfMilitary.Audio;
using DreamOfMilitary.Progression;
using DreamOfMilitary.Routine;
using UnityEngine;
using UnityEngine.UI;

public sealed class TrainingMenu : MonoBehaviour
{
    [Serializable]
    private struct GamePresentation
    {
        public GameObject prefab;
        public string title;
        [TextArea] public string instructions;
        public Sprite artwork;
        public Sprite screenshot;
        public Vector2 iconOffset;
    }

    [SerializeField] private MinigameGuideData guideData;
    [SerializeField] private Button openButton;
    [SerializeField] private Button closeButton;
    [SerializeField] private GameObject panel;
    [SerializeField] private Transform grid;
    [SerializeField] private Button cardTemplate;
    [SerializeField] private Transform difficultyRoot;
    [SerializeField] private Button difficultyTemplate;
    [SerializeField] private Image preview;
    [SerializeField] private Text gameTitle;
    [SerializeField] private Text instructions;
    [SerializeField] private Text timeLimit;
    [SerializeField] private Text emptyMessage;
    [SerializeField] private Button playButton;
    [SerializeField] private Toggle timeLimitToggle;
    [SerializeField] private Button lyricsButton;
    [SerializeField] private GameObject lyricsPanel;
    [SerializeField] private Button lyricsCloseButton;
    [SerializeField] private Transform lyricsTabs;
    [SerializeField] private Button lyricsTabTemplate;
    [SerializeField] private Text lyricsText;
    [SerializeField] private string minigameSceneName = "Minigame";
    [SerializeField] private GamePresentation[] presentations;

    private readonly List<Button> cards = new();
    private readonly List<Button> difficultyButtons = new();
    private readonly List<Button> songButtons = new();
    private readonly HashSet<MinigameDef> unlocked = new();
    private MinigameDef selectedDefinition;

    private void Awake()
    {
        openButton.onClick.AddListener(Open);
        closeButton.onClick.AddListener(Close);
        playButton.onClick.AddListener(Play);
        timeLimitToggle.onValueChanged.AddListener(SetTimeLimit);
        lyricsButton.onClick.AddListener(ShowLyrics);
        lyricsCloseButton.onClick.AddListener(CloseLyrics);
        panel.SetActive(false);
        lyricsPanel.SetActive(false);
        cardTemplate.gameObject.SetActive(false);
        difficultyTemplate.gameObject.SetActive(false);
        lyricsTabTemplate.gameObject.SetActive(false);
    }

    private void Start()
    {
        if (RoutineFlowController.Instance.ConsumeTrainingSelectionRequest())
        {
            Open();
        }
    }

    private void OnDestroy()
    {
        if (openButton != null) openButton.onClick.RemoveListener(Open);
        if (closeButton != null) closeButton.onClick.RemoveListener(Close);
        if (playButton != null) playButton.onClick.RemoveListener(Play);
        if (timeLimitToggle != null) timeLimitToggle.onValueChanged.RemoveListener(SetTimeLimit);
        if (lyricsButton != null) lyricsButton.onClick.RemoveListener(ShowLyrics);
        if (lyricsCloseButton != null) lyricsCloseButton.onClick.RemoveListener(CloseLyrics);
    }

    public void Open()
    {
        if (panel.activeSelf) return;
        var flow = RoutineFlowController.Instance;
        GameAudioController.Instance?.PlayUiClick();
        panel.SetActive(true);
        closeButton.transform.SetAsLastSibling();
        timeLimitToggle.SetIsOnWithoutNotify(flow.TrainingTimeLimitEnabled);
        unlocked.Clear();
        foreach (var definition in flow.GetUnlockedTrainingGames(GameState.Instance.CurrentRank))
        {
            unlocked.Add(definition);
        }

        ClearButtons(cards);
        selectedDefinition = null;
        var prefabs = new HashSet<GameObject>();
        Button firstAvailable = null;
        var orderedDefinitions = flow.TrainingDefinitions
            .Where(definition => definition != null && definition.Prefab != null)
            .OrderBy(GetFirstAppearanceStage);
        foreach (var definition in orderedDefinitions)
        {
            if (!prefabs.Add(definition.Prefab)) continue;
            var presentation = GetPresentation(definition);
            var available = false;
            foreach (var variant in flow.TrainingDefinitions)
            {
                if (variant != null && variant.Prefab == definition.Prefab && unlocked.Contains(variant))
                {
                    available = true;
                    break;
                }
            }

            var card = Instantiate(cardTemplate, grid);
            card.name = "GameCard_" + definition.Id;
            GameTextLocalization.Set(card.GetComponentInChildren<Text>(true), available ? presentation.title : "???");
            var image = card.transform.Find("Preview").GetComponent<Image>();
            image.sprite = presentation.artwork;
            image.enabled = available && presentation.artwork != null;
            DreamOfMilitary.Localization.LocalizedImageText.RefreshFor(image);
            image.rectTransform.anchorMin = image.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
            image.rectTransform.pivot = new Vector2(0.5f, 0.5f);
            image.rectTransform.anchoredPosition = new Vector2(0f, 15f) + presentation.iconOffset;
            card.transform.Find("Lock").gameObject.SetActive(!available);
            card.interactable = available;
            if (available)
            {
                card.onClick.AddListener(() => SelectGame(definition.Prefab, card));
                if (firstAvailable == null) firstAvailable = card;
            }
            card.gameObject.SetActive(true);
            cards.Add(card);
        }

        emptyMessage.gameObject.SetActive(firstAvailable == null);
        playButton.interactable = firstAvailable != null;
        if (firstAvailable != null)
        {
            firstAvailable.onClick.Invoke();
        }
        else
        {
            ClearButtons(difficultyButtons);
            GameTextLocalization.Set(gameTitle, "훈련 선택");
            GameTextLocalization.Set(instructions, string.Empty);
            GameTextLocalization.Set(timeLimit, string.Empty);
            preview.enabled = false;
            DreamOfMilitary.Localization.LocalizedImageText.RefreshFor(preview);
            lyricsButton.gameObject.SetActive(false);
        }
        closeButton.Select();
    }

    private static int GetFirstAppearanceStage(MinigameDef definition)
    {
        for (var stage = (int)RoutineStage.PromoteToPrivateFirstClass; stage <= (int)RoutineStage.Discharge; stage++)
        {
            if (definition.SupportsStage((RoutineStage)stage)) return stage;
        }

        return int.MaxValue;
    }

    private void Close()
    {
        GameAudioController.Instance?.PlayUiClick();
        lyricsPanel.SetActive(false);
        panel.SetActive(false);
        openButton.Select();
    }

    private void SelectGame(GameObject prefab, Button selectedCard)
    {
        GameAudioController.Instance?.PlayUiClick();
        foreach (var card in cards)
        {
            card.GetComponent<Outline>().effectColor =
                card == selectedCard ? new Color(0.8f, 0.15f, 0.12f) : Color.black;
        }

        ClearButtons(difficultyButtons);
        var variants = new List<MinigameDef>();
        foreach (var definition in RoutineFlowController.Instance.TrainingDefinitions)
        {
            if (definition != null && definition.Prefab == prefab) variants.Add(definition);
        }
        variants.Sort((a, b) => a.DifficultyTier.CompareTo(b.DifficultyTier));
        var presentation = GetPresentation(variants[0]);
        GameTextLocalization.Set(gameTitle, presentation.title);
        GameTextLocalization.Set(instructions, presentation.instructions);
        preview.sprite = presentation.screenshot;
        preview.enabled = presentation.screenshot != null;
        DreamOfMilitary.Localization.LocalizedImageText.RefreshFor(preview);
        lyricsButton.gameObject.SetActive(prefab.GetComponentInChildren<SongOrderMinigame>(true) != null);
        Button firstAvailable = null;
        foreach (var definition in variants)
        {
            var available = unlocked.Contains(definition);
            var button = Instantiate(difficultyTemplate, difficultyRoot);
            button.name = "Difficulty_" + definition.DifficultyTier;
            GameTextLocalization.Set(button.GetComponentInChildren<Text>(true), DifficultyName(definition.DifficultyTier) + (available ? string.Empty : " (잠김)"));
            button.interactable = available;
            if (available)
            {
                button.onClick.AddListener(() => SelectDifficulty(definition, button));
                if (firstAvailable == null) firstAvailable = button;
            }
            button.gameObject.SetActive(true);
            difficultyButtons.Add(button);
        }
        firstAvailable.onClick.Invoke();
    }

    private void SelectDifficulty(MinigameDef definition, Button selectedButton)
    {
        selectedDefinition = definition;
        foreach (var button in difficultyButtons)
        {
            button.GetComponent<Outline>().effectColor =
                button == selectedButton ? new Color(0.8f, 0.15f, 0.12f) : Color.black;
        }
        RefreshTimeLimitText();
    }

    private void SetTimeLimit(bool enabled)
    {
        RoutineFlowController.Instance.SetTrainingTimeLimit(enabled);
        RefreshTimeLimitText();
    }

    private void RefreshTimeLimitText()
    {
        if (selectedDefinition == null) return;
        GameTextLocalization.Format(timeLimit, "제한시간 {0:0.#}초", selectedDefinition.TimeLimitSeconds);
    }

    private void ShowLyrics()
    {
        if (selectedDefinition == null) return;
        var songGame = selectedDefinition.Prefab.GetComponentInChildren<SongOrderMinigame>(true);
        if (songGame == null) return;
        ClearButtons(songButtons);
        for (var index = 0; index < songGame.Songs.Count; index++)
        {
            var songIndex = index;
            var button = Instantiate(lyricsTabTemplate, lyricsTabs);
            GameTextLocalization.Set(button.GetComponentInChildren<Text>(true), songGame.Songs[index].Title);
            button.onClick.AddListener(() => SelectSong(songGame, songIndex, button));
            button.gameObject.SetActive(true);
            songButtons.Add(button);
        }
        lyricsPanel.SetActive(true);
        lyricsPanel.transform.SetAsLastSibling();
        if (songButtons.Count > 0) songButtons[0].onClick.Invoke();
    }

    private void SelectSong(SongOrderMinigame songGame, int index, Button selectedButton)
    {
        GameTextLocalization.Set(lyricsText, string.Join("\n\n", songGame.Songs[index].Phrases));
        foreach (var button in songButtons)
        {
            button.GetComponent<Outline>().effectColor =
                button == selectedButton ? new Color(0.8f, 0.15f, 0.12f) : Color.black;
        }
        lyricsText.rectTransform.anchoredPosition = Vector2.zero;
    }

    private void CloseLyrics()
    {
        lyricsPanel.SetActive(false);
        lyricsButton.Select();
    }

    private void Play()
    {
        if (selectedDefinition == null) return;
        GameAudioController.Instance?.PlayUiClick();
        playButton.interactable = false;
        RoutineFlowController.Instance.BeginTraining(selectedDefinition, minigameSceneName);
    }

    public static string DifficultyName(int tier)
    {
        return tier switch { 1 => "보통", 2 => "어려움", _ => $"난이도 {tier}" };
    }

    private GamePresentation GetPresentation(MinigameDef definition)
    {
        foreach (var presentation in presentations)
        {
            if (presentation.prefab != definition.Prefab) continue;
            var resolved = presentation;
            if (guideData != null && guideData.TryGet(definition.Prefab, out var guide))
            {
                resolved.title = guide.Title;
                resolved.instructions = guide.Instructions;
            }
            return resolved;
        }
        return new GamePresentation
        {
            prefab = definition.Prefab,
            title = definition.CommandText,
            instructions = definition.CommandText
        };
    }

    private void ClearButtons(List<Button> buttons)
    {
        foreach (var button in buttons)
        {
            button.gameObject.SetActive(false);
            Destroy(button.gameObject);
        }
        buttons.Clear();
    }
}
