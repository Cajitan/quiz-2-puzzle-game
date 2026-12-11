using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class GameHUD : MonoBehaviour
{
    [Header("Top-Left Timer & Level HUD")]
    public TMP_Text levelBadgeText;
    public TMP_Text levelTitleText;
    public TMP_Text timerText;
    public Image timerFillBar;
    public Image timerAccentBar;
    public RectTransform timerCardRect;

    [Header("Timer Colors")]
    public Color safeColor = new Color(0.13f, 0.83f, 0.93f, 1f);
    public Color warningColor = new Color(0.98f, 0.75f, 0.14f, 1f);
    public Color dangerColor = new Color(0.96f, 0.25f, 0.37f, 1f);

    [Header("Game Over Overlay")]
    public GameObject gameOverPanel;
    public TMP_Text gameOverTitleText;
    public TMP_Text gameOverReasonText;
    public Button restartButton;

    [Header("Level Complete Overlay")]
    public GameObject levelCompletePanel;
    public TMP_Text levelCompleteTitleText;
    public TMP_Text levelCompleteSubtitleText;

    [Header("Final Victory Overlay")]
    public GameObject gameCompletePanel;
    public TMP_Text gameCompleteTitleText;
    public TMP_Text gameCompleteSubtitleText;
    public Button playAgainButton;
    public Button replayLevelButton;

    private bool isDangerPulseActive = false;

    void Awake()
    {
        if (restartButton != null)
        {
            restartButton.onClick.RemoveAllListeners();
            restartButton.onClick.AddListener(OnRestartClicked);
        }

        if (playAgainButton != null)
        {
            playAgainButton.onClick.RemoveAllListeners();
            playAgainButton.onClick.AddListener(OnPlayAgainClicked);
        }

        if (replayLevelButton != null)
        {
            replayLevelButton.onClick.RemoveAllListeners();
            replayLevelButton.onClick.AddListener(OnRestartClicked);
        }
    }

    void Update()
    {
        if (timerCardRect != null)
        {
            if (isDangerPulseActive && GameManager.IsGameplayActive)
            {
                float pulse = 1f + Mathf.Sin(Time.unscaledTime * 8f) * 0.035f;
                timerCardRect.localScale = new Vector3(pulse, pulse, 1f);
            }
            else
            {
                timerCardRect.localScale = Vector3.one;
            }
        }
    }

    public void SetLevelInfo(int levelNumber, int totalLevels, string levelTitle)
    {
        if (levelBadgeText != null)
            levelBadgeText.text = $"LEVEL {levelNumber} / {totalLevels}";

        if (levelTitleText != null)
            levelTitleText.text = string.IsNullOrEmpty(levelTitle) ? "" : levelTitle.ToUpperInvariant();
    }

    public void UpdateTimerDisplay(float timeRemaining, float timeLimit)
    {
        float clamped = Mathf.Max(0f, timeRemaining);
        int minutes = Mathf.FloorToInt(clamped / 60f);
        int seconds = Mathf.CeilToInt(clamped % 60f);
        if (seconds == 60)
        {
            minutes += 1;
            seconds = 0;
        }

        if (clamped <= 0f)
        {
            minutes = 0;
            seconds = 0;
        }

        if (timerText != null)
        {
            timerText.text = string.Format("{0:00}:{1:00}", minutes, seconds);
        }

        float ratio = timeLimit > 0f ? Mathf.Clamp01(clamped / timeLimit) : 0f;
        Color activeColor = safeColor;

        if (clamped <= 15f)
        {
            activeColor = dangerColor;
            isDangerPulseActive = true;
        }
        else if (clamped <= 35f)
        {
            activeColor = warningColor;
            isDangerPulseActive = false;
        }
        else
        {
            activeColor = safeColor;
            isDangerPulseActive = false;
        }

        if (timerText != null)
            timerText.color = clamped <= 15f ? dangerColor : Color.white;

        if (timerFillBar != null)
        {
            timerFillBar.fillAmount = ratio;
            timerFillBar.color = activeColor;
        }

        if (timerAccentBar != null)
        {
            timerAccentBar.color = activeColor;
        }
    }

    public void HideAllOverlays()
    {
        if (gameOverPanel != null) gameOverPanel.SetActive(false);
        if (levelCompletePanel != null) levelCompletePanel.SetActive(false);
        if (gameCompletePanel != null) gameCompletePanel.SetActive(false);
    }

    public void ShowGameOver(string reason)
    {
        HideAllOverlays();
        isDangerPulseActive = false;

        if (gameOverTitleText != null)
            gameOverTitleText.text = "GAME OVER";

        if (gameOverReasonText != null)
            gameOverReasonText.text = string.IsNullOrEmpty(reason)
                ? "Avoid red, yellow, and neon hazards!"
                : reason;

        if (gameOverPanel != null)
            gameOverPanel.SetActive(true);
    }

    public void ShowLevelComplete(int completedLevel, float timeRemaining, float delaySeconds)
    {
        HideAllOverlays();
        isDangerPulseActive = false;

        if (levelCompleteTitleText != null)
            levelCompleteTitleText.text = $"LEVEL {completedLevel} COMPLETED!";

        if (levelCompleteSubtitleText != null)
            levelCompleteSubtitleText.text =
                $"You Win! Time Left: {timeRemaining:0.0}s\nLoading Level {completedLevel + 1}...";

        if (levelCompletePanel != null)
            levelCompletePanel.SetActive(true);
    }

    public void ShowGameComplete(float timeRemaining)
    {
        HideAllOverlays();
        isDangerPulseActive = false;

        if (gameCompleteTitleText != null)
            gameCompleteTitleText.text = "CONGRATULATIONS!";

        if (gameCompleteSubtitleText != null)
            gameCompleteSubtitleText.text =
                $"Game Completed! You conquered all 3 puzzle levels!\nFinal Level Time Left: {timeRemaining:0.0}s";

        if (gameCompletePanel != null)
            gameCompletePanel.SetActive(true);
    }

    public void OnRestartClicked()
    {
        if (GameManager.Instance != null)
            GameManager.Instance.RestartCurrentLevel();
    }

    public void OnPlayAgainClicked()
    {
        if (GameManager.Instance != null)
            GameManager.Instance.LoadFirstLevel();
    }
}

