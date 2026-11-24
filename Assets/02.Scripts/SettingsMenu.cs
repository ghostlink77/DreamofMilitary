using DreamOfMilitary.Audio;
using DreamOfMilitary.Progression;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public sealed class SettingsMenu : MonoBehaviour
{
    [SerializeField] private GameObject panel;
    [SerializeField] private Button settingsButton;
    [SerializeField] private Button closeButton;
    [SerializeField] private Button deleteSaveButton;
    [SerializeField] private Slider musicSlider;
    [SerializeField] private Slider effectsSlider;

    private static SettingsMenu openMenu;
    private static int lastClosedFrame = -1;
    private float previousTimeScale;
    private bool previousCursorVisible;
    private GameObject previousSelection;

    public static bool BlocksGameplayInput => openMenu != null || Time.frameCount == lastClosedFrame;

    private void Awake()
    {
        if (settingsButton != null)
        {
            settingsButton.onClick.AddListener(OpenFromButton);
        }
        closeButton.onClick.AddListener(Close);
        deleteSaveButton.onClick.AddListener(DeleteSave);
    }

    private void Update()
    {
        if (Keyboard.current == null || !Keyboard.current.escapeKey.wasPressedThisFrame)
            return;

        if (panel.activeSelf)
            Close();
        else
            Open(false);
    }

    public void OpenFromButton()
    {
        var keyboard = Keyboard.current;
        Open(keyboard != null && keyboard.ctrlKey.isPressed && keyboard.shiftKey.isPressed);
    }

    private void Open(bool showDelete)
    {
        var audio = GameAudioController.Instance;
        audio?.PlayUiClick();
        deleteSaveButton.gameObject.SetActive(showDelete);

        if (panel.activeSelf)
            return;

        previousSelection = EventSystem.current?.currentSelectedGameObject;
        previousCursorVisible = Cursor.visible;
        previousTimeScale = Time.timeScale;
        openMenu = this;
        Time.timeScale = 0f;
        Cursor.visible = true;
        panel.SetActive(true);
        audio?.BindVolumeSliders(musicSlider, effectsSlider);
        closeButton.Select();
    }

    private void Close()
    {
        GameAudioController.Instance?.PlayUiClick();
        panel.SetActive(false);
        deleteSaveButton.gameObject.SetActive(false);
        RestoreGameplay();
        EventSystem.current?.SetSelectedGameObject(previousSelection);
    }

    private void OnDisable()
    {
        if (openMenu == this)
        {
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
        // Reload the lobby in place. An interrupted minigame restarts at the title.
        SceneManager.LoadScene(gameObject.scene.name == "Lobby" ? "Lobby" : "Title");
    }
}
