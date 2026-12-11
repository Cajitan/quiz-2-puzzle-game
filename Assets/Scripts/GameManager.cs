using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

public class GameManager : MonoBehaviour
{
    public enum GameState
    {
        Playing,
        GameOver,
        LevelComplete,
        GameComplete
    }

    public static GameManager Instance { get; private set; }

    public static bool IsGameplayActive =>
        Instance == null || Instance.CurrentState == GameState.Playing;

    [Header("Level Info")]
    public int levelNumber = 1;
    public int totalLevels = 3;
    public string levelTitle = "Neon Foundry";
    public bool isFinalLevel = false;

    [Header("Progression")]
    public float nextLevelDelay = 2.0f;
    public string nextSceneName = "";
    public string firstSceneName = "Level_1";

    [Header("Scene References")]
    public LevelTimer levelTimer;
    public GameHUD gameHUD;
    public PlayerController player;

    public GameState CurrentState { get; private set; } = GameState.Playing;
    public string LastGameOverReason { get; private set; } = "";

    private Coroutine transitionCoroutine;

    void Awake()
    {
        Time.timeScale = 1f;
        Instance = this;
        CurrentState = GameState.Playing;
        LastGameOverReason = "";

        if (levelTimer == null)
            levelTimer = FindAnyObjectByType<LevelTimer>();

        if (gameHUD == null)
            gameHUD = FindAnyObjectByType<GameHUD>();

        if (player == null)
            player = FindAnyObjectByType<PlayerController>();
    }

    void Start()
    {
        if (gameHUD != null)
        {
            gameHUD.SetLevelInfo(levelNumber, totalLevels, levelTitle);
            gameHUD.HideAllOverlays();
            if (levelTimer != null)
            {
                gameHUD.UpdateTimerDisplay(levelTimer.TimeRemaining, levelTimer.timeLimit);
            }
        }
    }

    void Update()
    {
        if (CurrentState == GameState.GameOver && Input.GetKeyDown(KeyCode.R))
        {
            RestartCurrentLevel();
        }
    }

    void OnDestroy()
    {
        if (Instance == this)
        {
            Instance = null;
        }
        Time.timeScale = 1f;
    }

    public void TriggerGameOver(string reason = "You hit a dangerous obstacle!")
    {
        if (CurrentState != GameState.Playing)
            return;

        CurrentState = GameState.GameOver;
        LastGameOverReason = reason;

        if (levelTimer != null)
            levelTimer.StopTimer();

        if (player != null)
            player.SetMovementEnabled(false);

        Time.timeScale = 0f;

        if (gameHUD != null)
            gameHUD.ShowGameOver(reason);
    }

    public void TriggerLevelComplete()
    {
        if (CurrentState != GameState.Playing)
            return;

        if (levelTimer != null)
            levelTimer.StopTimer();

        if (player != null)
            player.SetMovementEnabled(false);

        float remaining = levelTimer != null ? levelTimer.TimeRemaining : 0f;
        bool reachedFinal = isFinalLevel || levelNumber >= totalLevels;

        if (reachedFinal)
        {
            CurrentState = GameState.GameComplete;
            Time.timeScale = 0f;

            if (gameHUD != null)
                gameHUD.ShowGameComplete(remaining);
        }
        else
        {
            CurrentState = GameState.LevelComplete;
            Time.timeScale = 0f;

            if (gameHUD != null)
                gameHUD.ShowLevelComplete(levelNumber, remaining, nextLevelDelay);

            if (transitionCoroutine != null)
                StopCoroutine(transitionCoroutine);

            transitionCoroutine = StartCoroutine(LoadNextLevelAfterDelay());
        }
    }

    private IEnumerator LoadNextLevelAfterDelay()
    {
        yield return new WaitForSecondsRealtime(nextLevelDelay);
        LoadNextLevel();
    }

    public void RestartCurrentLevel()
    {
        Time.timeScale = 1f;
        Scene active = SceneManager.GetActiveScene();
        if (active.buildIndex >= 0)
        {
            SceneManager.LoadScene(active.buildIndex);
        }
        else
        {
            SceneManager.LoadScene(active.name);
        }
    }

    public void LoadNextLevel()
    {
        Time.timeScale = 1f;

        if (!string.IsNullOrEmpty(nextSceneName) && Application.CanStreamedLevelBeLoaded(nextSceneName))
        {
            SceneManager.LoadScene(nextSceneName);
            return;
        }

        int currentIndex = SceneManager.GetActiveScene().buildIndex;
        int nextIndex = currentIndex + 1;
        if (currentIndex >= 0 && nextIndex < SceneManager.sceneCountInBuildSettings)
        {
            SceneManager.LoadScene(nextIndex);
            return;
        }

        Debug.LogWarning("Next level scene is not in Build Settings.");
    }

    public void LoadFirstLevel()
    {
        Time.timeScale = 1f;

        if (!string.IsNullOrEmpty(firstSceneName) && Application.CanStreamedLevelBeLoaded(firstSceneName))
        {
            SceneManager.LoadScene(firstSceneName);
            return;
        }

        if (SceneManager.sceneCountInBuildSettings > 0)
        {
            SceneManager.LoadScene(0);
        }
    }
}

