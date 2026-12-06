using System;
using UnityEngine;
using UnityEngine.SceneManagement;

public enum GameState { Playing, Paused, Won, Lost }

/// <summary>
/// The referee of the level: tracks the game state (playing, paused, won, lost),
/// the player's stats and score, the last checkpoint, and handles pausing,
/// winning, losing, retrying and loading scenes.
/// </summary>
public class GameManager : MonoBehaviour
{
    public static GameManager Instance { get; private set; }

    public const string MainMenuScene = "MainMenu";

    [Header("References")]
    [SerializeField] private BatterySystem playerBattery;
    [SerializeField] private Transform player;

    [Header("Rules")]
    [SerializeField] private float fallLimitY = -10f;

    public GameState State { get; private set; } = GameState.Playing;
    public int CoresCollected { get; private set; }
    public int DronesDestroyed { get; private set; }
    public float PlayTime { get; private set; }
    public bool IsNewBestTime { get; private set; }
    public float BestTime => PlayerPrefs.GetFloat(GameSession.BestTimeKey, 0f);

    public int Score { get; private set; }
    public bool IsNewBestScore { get; private set; }
    public int BestScore => PlayerPrefs.GetInt(GameSession.BestScoreKey, 0);
    public bool EndlessJustUnlocked { get; private set; }
    public bool HasCheckpoint => checkpointTrial != null;

    public event Action<int> OnCoresChanged;
    public event Action<bool> OnPauseChanged;   // true = paused
    public event Action OnGameWon;
    public event Action<string> OnGameLost;     // reason
    public event Action<int> OnScoreChanged;
    public event Action OnRetry;                // back to the last checkpoint

    private PlayerController playerController;

    // Checkpoint: the trial the player last entered, and where they stood
    private RoomTrial checkpointTrial;
    private Vector3 checkpointPosition;
    private Quaternion checkpointRotation;

    private void Awake()
    {
        // Singleton: only one GameManager is allowed
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;

        playerController = player.GetComponent<PlayerController>();
        Time.timeScale = 1f;
        SetCursorLocked(true);
    }

    private void OnEnable()
    {
        playerBattery.OnDepleted += HandleBatteryDepleted;
        Drone.AnyDroneDied += HandleDroneDied;
        RoomTrial.AnyTrialIntro += SaveCheckpoint;
    }

    private void OnDisable()
    {
        playerBattery.OnDepleted -= HandleBatteryDepleted;
        Drone.AnyDroneDied -= HandleDroneDied;
        RoomTrial.AnyTrialIntro -= SaveCheckpoint;
    }

    private void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    private void Update()
    {
        if (State != GameState.Playing) return;

        PlayTime += Time.deltaTime;

        if (player.position.y < fallLimitY)
        {
            LoseGame("You fell out of the factory!");
        }
    }

    // ---------- Stats ----------

    public void RegisterCoreCollected()
    {
        if (State != GameState.Playing) return;

        CoresCollected++;
        OnCoresChanged?.Invoke(CoresCollected);
    }

    private void HandleDroneDied(Drone drone)
    {
        // Drones cleared automatically at the end of a trial do not count
        if (State == GameState.Playing && drone.KilledByPlayer)
        {
            DronesDestroyed++;
            Score += drone.ScoreValue;
            OnScoreChanged?.Invoke(Score);
        }
    }

    // ---------- Pause ----------

    public void TogglePause()
    {
        if (State == GameState.Playing) Pause();
        else if (State == GameState.Paused) Resume();
    }

    public void Pause()
    {
        if (State != GameState.Playing) return;

        State = GameState.Paused;
        Time.timeScale = 0f;
        SetCursorLocked(false);
        OnPauseChanged?.Invoke(true);
    }

    public void Resume()
    {
        if (State != GameState.Paused) return;

        State = GameState.Playing;
        Time.timeScale = 1f;
        SetCursorLocked(true);
        OnPauseChanged?.Invoke(false);
    }

    // ---------- Win / Lose ----------

    public void WinGame()
    {
        if (State != GameState.Playing) return;

        State = GameState.Won;
        SaveBestTime();
        UnlockEndlessMode();
        EndGame();
        OnGameWon?.Invoke();
    }

    public void LoseGame(string reason)
    {
        if (State != GameState.Playing) return;

        State = GameState.Lost;
        if (GameSession.EndlessMode) SaveBestScore();
        EndGame();
        OnGameLost?.Invoke(reason);
    }

    private void HandleBatteryDepleted()
    {
        LoseGame("Your battery ran out!");
    }

    private void EndGame()
    {
        Time.timeScale = 0f;
        SetCursorLocked(false);
    }

    private void SaveBestTime()
    {
        float best = BestTime;
        IsNewBestTime = best <= 0f || PlayTime < best;

        if (IsNewBestTime)
        {
            PlayerPrefs.SetFloat(GameSession.BestTimeKey, PlayTime);
            PlayerPrefs.Save();
        }
    }

    private void SaveBestScore()
    {
        IsNewBestScore = Score > BestScore;

        if (IsNewBestScore)
        {
            PlayerPrefs.SetInt(GameSession.BestScoreKey, Score);
            PlayerPrefs.Save();
        }
    }

    private void UnlockEndlessMode()
    {
        // Finishing the story unlocks Endless Mode in the main menu
        EndlessJustUnlocked = PlayerPrefs.GetInt(GameSession.EndlessUnlockedKey, 0) == 0;
        PlayerPrefs.SetInt(GameSession.EndlessUnlockedKey, 1);
        PlayerPrefs.Save();
    }

    // ---------- Checkpoints ----------

    private void SaveCheckpoint(RoomTrial trial)
    {
        // A trial just started: if the robot dies, it comes back here
        checkpointTrial = trial;
        checkpointPosition = player.position;
        checkpointRotation = player.rotation;
    }

    public void RetryFromCheckpoint()
    {
        if (!HasCheckpoint)
        {
            RestartLevel();
            return;
        }

        checkpointTrial.ResetTrial();
        playerController.Teleport(checkpointPosition, checkpointRotation);
        playerBattery.ResetCharge();

        State = GameState.Playing;
        Time.timeScale = 1f;
        SetCursorLocked(true);
        OnRetry?.Invoke();
    }

    // ---------- Scenes ----------

    public void RestartLevel()
    {
        Time.timeScale = 1f;
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }

    public void LoadMainMenu()
    {
        Time.timeScale = 1f;
        SceneManager.LoadScene(MainMenuScene);
    }

    // ---------- Helpers ----------

    private static void SetCursorLocked(bool locked)
    {
        Cursor.lockState = locked ? CursorLockMode.Locked : CursorLockMode.None;
        Cursor.visible = !locked;
    }

    /// <summary>Turns seconds into "m:ss", e.g. 75 -> "1:15".</summary>
    public static string FormatTime(float seconds)
    {
        int total = Mathf.FloorToInt(seconds);
        return (total / 60) + ":" + (total % 60).ToString("00");
    }
}
