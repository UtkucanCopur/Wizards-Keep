using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public sealed class MainMenuController : MonoBehaviour
{
    [Header("Panels")]
    [SerializeField] private GameObject mainPanel;
    [SerializeField] private GameObject chapterPanel;
    [SerializeField] private GameObject settingsPanel;

    [Header("Main actions")]
    [SerializeField] private Button playButton;
    [SerializeField] private Button settingsButton;
    [SerializeField] private Button chapterBackButton;
    [SerializeField] private Button settingsBackButton;

    [Header("Chapters")]
    [SerializeField] private Button[] chapterButtons = new Button[5];

    [Header("Audio settings")]
    [SerializeField] private Slider musicSlider;
    [SerializeField] private Slider effectsSlider;
    [SerializeField] private Text musicValueText;
    [SerializeField] private Text effectsValueText;

    private GameAudioManager audioManager;

    private void Start()
    {
        audioManager = GameAudioManager.Instance;
        if (playButton != null) playButton.onClick.AddListener(ShowChapters);
        if (settingsButton != null) settingsButton.onClick.AddListener(ShowSettings);
        if (chapterBackButton != null) chapterBackButton.onClick.AddListener(ShowMain);
        if (settingsBackButton != null) settingsBackButton.onClick.AddListener(ShowMain);

        if (chapterButtons != null)
        {
            for (int i = 0; i < chapterButtons.Length; i++)
            {
                if (chapterButtons[i] == null) continue;
                int chapter = i + 1;
                chapterButtons[i].interactable = chapter >= 1 && chapter <= 5;
                chapterButtons[i].onClick.AddListener(() => SelectChapter(chapter));
            }
        }

        if (musicSlider != null)
        {
            musicSlider.SetValueWithoutNotify(audioManager != null ? audioManager.MusicVolume : .16f);
            musicSlider.onValueChanged.AddListener(SetMusicVolume);
            SetMusicVolume(musicSlider.value);
        }
        if (effectsSlider != null)
        {
            effectsSlider.SetValueWithoutNotify(audioManager != null ? audioManager.EffectsVolume : .065f);
            effectsSlider.onValueChanged.AddListener(SetEffectsVolume);
            SetEffectsVolume(effectsSlider.value);
        }
        ShowMain();
    }

    public void ShowChapters()
    {
        SetPanels(false, true, false);
    }

    public void ShowSettings()
    {
        SetPanels(false, false, true);
    }

    public void ShowMain()
    {
        SetPanels(true, false, false);
    }

    private void SetPanels(bool showMain, bool showChapters, bool showSettings)
    {
        if (mainPanel != null) mainPanel.SetActive(showMain);
        if (chapterPanel != null) chapterPanel.SetActive(showChapters);
        if (settingsPanel != null) settingsPanel.SetActive(showSettings);
    }

    private void SelectChapter(int chapter)
    {
        if (chapter < 1 || chapter > 5) return;
        SceneManager.LoadScene("level" + chapter);
    }

    private void SetMusicVolume(float value)
    {
        if (musicValueText != null) musicValueText.text = Mathf.RoundToInt(value * 100f) + "%";
        if (audioManager != null) audioManager.SetMusicVolume(value);
    }

    private void SetEffectsVolume(float value)
    {
        if (effectsValueText != null) effectsValueText.text = Mathf.RoundToInt(value * 100f) + "%";
        if (audioManager != null) audioManager.SetEffectsVolume(value);
    }
}
