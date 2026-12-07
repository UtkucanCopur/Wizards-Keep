using UnityEngine;
using UnityEngine.UI;

public sealed class GameHUD : MonoBehaviour
{
    [SerializeField] private Text goldText;
    [SerializeField] private Text castleHealthText;
    [SerializeField] private Text waveText;
    [SerializeField] private Text messageText;
    [SerializeField] private Text evolutionText;
    [SerializeField] private Image castleHealthFill;
    [SerializeField] private Button buyWizardButton;
    [SerializeField] private Button nextWaveButton;
    [SerializeField] private Button restartButton;
    [SerializeField] private GameObject skillTreePanel;
    [SerializeField] private Button[] wizardShopButtons;
    [SerializeField] private Text[] wizardShopLabels;
    [SerializeField] private Button[] skillUnlockButtons;
    [SerializeField] private Text[] skillUnlockLabels;
    [SerializeField] private Text skillTreeGoldText;
    [SerializeField] private Text skillTreeMessageText;
    [SerializeField] private Button speedButton;
    [SerializeField] private Text speedButtonText;
    [SerializeField] private Button mainMenuButton;
    [SerializeField] private GameObject countdownPanel;
    [SerializeField] private Text countdownText;
    [SerializeField] private GameObject tutorialPanel;
    [SerializeField] private Button tutorialConfirmButton;

    private TowerDefenseGameController owner;

    public bool SkillTreeOpen => skillTreePanel != null && skillTreePanel.activeSelf;
    public bool TutorialOpen => tutorialPanel != null && tutorialPanel.activeSelf;

    public void Configure(Text gold, Text castleHealth, Text wave, Text message, Text evolution, Image healthFill,
        Button buy, Button nextWave, Button restart)
    {
        goldText = gold;
        castleHealthText = castleHealth;
        waveText = wave;
        messageText = message;
        evolutionText = evolution;
        castleHealthFill = healthFill;
        buyWizardButton = buy;
        nextWaveButton = nextWave;
        restartButton = restart;
    }

    public void Bind(TowerDefenseGameController game)
    {
        owner = game;
        if (buyWizardButton != null) buyWizardButton.onClick.RemoveAllListeners();
        nextWaveButton.onClick.RemoveAllListeners();
        restartButton.onClick.RemoveAllListeners();
        if (wizardShopButtons != null && wizardShopButtons.Length > 0)
        {
            for (int i = 0; i < wizardShopButtons.Length; i++)
            {
                if (wizardShopButtons[i] == null) continue;
                wizardShopButtons[i].onClick.RemoveAllListeners();
                WizardKind kind = (WizardKind)i;
                wizardShopButtons[i].onClick.AddListener(() => owner.BuyWizard(kind));
            }
        }
        else if (buyWizardButton != null)
        {
            buyWizardButton.onClick.AddListener(owner.BuyStandardWizard);
        }

        if (skillUnlockButtons != null)
        {
            for (int i = 0; i < skillUnlockButtons.Length; i++)
            {
                if (skillUnlockButtons[i] == null) continue;
                skillUnlockButtons[i].onClick.RemoveAllListeners();
                WizardKind kind = (WizardKind)(i + 1);
                skillUnlockButtons[i].onClick.AddListener(() => owner.UnlockWizard(kind));
            }
        }
        nextWaveButton.onClick.AddListener(owner.StartNextWave);
        restartButton.onClick.AddListener(owner.RestartRun);
        if (speedButton != null)
        {
            speedButton.onClick.RemoveAllListeners();
            speedButton.onClick.AddListener(owner.ToggleGameSpeed);
        }
        if (mainMenuButton != null)
        {
            mainMenuButton.onClick.RemoveAllListeners();
            mainMenuButton.onClick.AddListener(owner.ReturnToMainMenu);
        }
        if (tutorialConfirmButton != null)
        {
            tutorialConfirmButton.onClick.RemoveAllListeners();
            tutorialConfirmButton.onClick.AddListener(owner.DismissTutorial);
        }
        ShowRestart(false);
        HideWaveCountdown();
        SetSpeedMode(false);
    }

    public void SetGold(int value) => goldText.text = "◉  " + value + " ALTIN";

    public void SetCastleHealth(int current, int maximum)
    {
        castleHealthText.text = current + " / " + maximum;
        castleHealthFill.rectTransform.anchorMax = new Vector2(Mathf.Clamp01((float)current / maximum), 1f);
    }

    public void SetWave(int current, int total, bool active)
        => waveText.text = "DALGA " + current + " / " + total + (active ? "  ·  GOBLİNLER GELİYOR" : "");

    public void SetMessage(string message)
    {
        if (messageText != null) messageText.text = message;
        if (skillTreeMessageText != null) skillTreeMessageText.text = message;
    }

    public void SetWizardUnlockState(bool[] unlocked, int gold, int[] unlockCosts, int[] placementCosts)
    {
        string[] names = { "STANDARD", "BUZ", "YILDIRIM", "ATEŞ", "VOID" };
        string[] numerals = { "I", "II", "III", "IV", "V" };
        for (int i = 0; wizardShopButtons != null && i < wizardShopButtons.Length; i++)
        {
            if (wizardShopButtons[i] == null) continue;
            bool isUnlocked = unlocked != null && i < unlocked.Length && unlocked[i];
            int placementCost = placementCosts != null && i < placementCosts.Length ? placementCosts[i] : 0;
            wizardShopButtons[i].interactable = isUnlocked && gold >= placementCost;
            if (wizardShopLabels != null && i < wizardShopLabels.Length && wizardShopLabels[i] != null)
                wizardShopLabels[i].text = numerals[i] + "  " + names[i] + (isUnlocked ? " · " + placementCost + " ALTIN" : " · KİLİTLİ");
        }

        for (int i = 0; skillUnlockButtons != null && i < skillUnlockButtons.Length; i++)
        {
            if (skillUnlockButtons[i] == null) continue;
            int tier = i + 1;
            bool isUnlocked = unlocked != null && tier < unlocked.Length && unlocked[tier];
            bool prerequisiteMet = unlocked != null && tier - 1 < unlocked.Length && unlocked[tier - 1];
            int cost = unlockCosts != null && tier < unlockCosts.Length ? unlockCosts[tier] : 0;
            skillUnlockButtons[i].interactable = !isUnlocked && prerequisiteMet && gold >= cost;
            if (skillUnlockLabels != null && i < skillUnlockLabels.Length && skillUnlockLabels[i] != null)
            {
                string status = isUnlocked ? "AÇILDI" : cost + " ALTIN" + (prerequisiteMet ? "" : "\nÖNCEKİ KADEMEYİ AÇ");
                skillUnlockLabels[i].text = numerals[tier] + "  " + names[tier] + "\n" + status;
            }
        }

        if (skillTreeGoldText != null) skillTreeGoldText.text = "◉  " + gold + " ALTIN";
    }

    public void ShowSkillTree(bool visible)
    {
        if (skillTreePanel != null) skillTreePanel.SetActive(visible);
    }

    public void ShowWaveCountdown(int seconds)
    {
        if (countdownText != null) countdownText.text = seconds.ToString();
        if (countdownPanel != null) countdownPanel.SetActive(true);
    }

    public void ShowTutorial(bool visible)
    {
        if (tutorialPanel != null) tutorialPanel.SetActive(visible);
    }

    public void HideWaveCountdown()
    {
        if (countdownPanel != null) countdownPanel.SetActive(false);
    }

    public void SetSpeedMode(bool doubled)
    {
        if (speedButtonText != null) speedButtonText.text = doubled ? "2×" : "1×";
        if (speedButton != null && speedButton.image != null)
            speedButton.image.color = doubled ? new Color(.88f, .65f, .27f) : new Color(.34f, .38f, .43f);
    }

    public void SetEvolutionStage(int highestLevel)
    {
        string[] stages = { "I STANDART", "II BUZ", "III YILDIRIM", "IV ATEŞ", "V VOID" };
        for (int i = 0; i < stages.Length; i++)
            if (i + 1 == highestLevel) stages[i] = "<color=#F3BD55>" + stages[i] + "</color>";
        evolutionText.text = "BÜYÜCÜLER  " + string.Join("  →  ", stages) + "  ·  İKİ AYNI SEVİYEYİ BİRLEŞTİR → SONRAKİ";
    }

    public void ShowRestart(bool visible)
    {
        restartButton.gameObject.SetActive(visible);
        nextWaveButton.gameObject.SetActive(!visible);
    }

    public void SetEndState(bool won)
    {
        SetMessage(won ? "KALE KURTULDU! Tüm goblin dalgalarını püskürttün." : "KALE DÜŞTÜ. Savunmanı yeniden kur ve tekrar dene.");
        waveText.text = won ? "ZAFER · DALGALAR TEMİZLENDİ" : "YENİLGİ · KALE DÜŞTÜ";
        ShowRestart(true);
    }
}
