using UnityEngine;
using UnityEngine.SceneManagement;
using TMPro;

public class LevelTimer : MonoBehaviour
{
    [Header("Timer Settings")]
    public float timeLimit = 120f;

    [Header("UI")]
    public TMP_Text timerText;
    public GameHUD gameHUD;

    private float timeRemaining;
    private bool timerEnded = false;
    private bool isRunning = true;

    public float TimeRemaining => timeRemaining;
    public bool IsRunning => isRunning;
    public bool HasEnded => timerEnded;

    void Awake()
    {
        if (gameHUD == null)
            gameHUD = GetComponent<GameHUD>();
        if (gameHUD == null)
            gameHUD = FindAnyObjectByType<GameHUD>();
    }

    void Start()
    {
        ResetTimer();
    }

    void Update()
    {
        if (timerEnded || !isRunning || !GameManager.IsGameplayActive)
            return;

        timeRemaining -= Time.deltaTime;

        if (timeRemaining <= 0f)
        {
            timeRemaining = 0f;
            timerEnded = true;
            isRunning = false;

            UpdateTimerUI();
            HandleTimerExpired();
            return;
        }

        UpdateTimerUI();
    }

    public void ResetTimer()
    {
        timeRemaining = timeLimit;
        timerEnded = false;
        isRunning = true;
        UpdateTimerUI();
    }

    public void StopTimer()
    {
        isRunning = false;
    }

    public void SetTimeRemainingForTest(float seconds)
    {
        timeRemaining = Mathf.Max(0f, seconds);
        UpdateTimerUI();
    }

    void UpdateTimerUI()
    {
        if (gameHUD != null)
        {
            gameHUD.UpdateTimerDisplay(timeRemaining, timeLimit);
        }
        else if (timerText != null)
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
            timerText.text = string.Format("{0:00}:{1:00}", minutes, seconds);
        }
    }

    void HandleTimerExpired()
    {
        if (GameManager.Instance != null)
        {
            GameManager.Instance.TriggerGameOver("Time's Up! You ran out of time.");
        }
        else
        {
            SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
        }
    }
}
