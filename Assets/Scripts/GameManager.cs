using System;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

public enum GameState { Playing, Won, Lost }

public class GameManager : MonoBehaviour
{
    public static GameManager Instance { get; private set; }

    [Header("References")]
    [SerializeField] private BatterySystem playerBattery;
    [SerializeField] private Transform player;
    [SerializeField] private CoreSpawner coreSpawner;
    [SerializeField] private ExitGate exitGate;

    [Header("Rules")]
    [SerializeField] private float fallLimitY = -10f;

    public GameState State { get; private set; } = GameState.Playing;
    public int CoresCollected { get; private set; }
    public int TotalCores { get; private set; }

    // Events for the UI (next lesson)
    public event Action<int, int> OnCoresChanged;   // (collected, total)
    public event Action OnGameWon;
    public event Action<string> OnGameLost;         // reason

    private void Awake()
    {
        // Singleton: only one GameManager is allowed
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;

        Time.timeScale = 1f;
    }

    private void OnEnable()
    {
        playerBattery.OnDepleted += HandleBatteryDepleted;
    }

    private void OnDisable()
    {
        playerBattery.OnDepleted -= HandleBatteryDepleted;
    }

    private void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    private void Start()
    {
        // The spawner already created the cores in its Awake
        TotalCores = coreSpawner.SpawnedCount;
        OnCoresChanged?.Invoke(CoresCollected, TotalCores);
    }

    private void Update()
    {
        // TEMP: press R to restart until we build the UI buttons
        if (Keyboard.current != null && Keyboard.current.rKey.wasPressedThisFrame)
        {
            RestartLevel();
        }

        if (State != GameState.Playing) return;

        if (player.position.y < fallLimitY)
        {
            LoseGame("You fell out of the factory!");
        }
    }

    public void RegisterCoreCollected()
    {
        if (State != GameState.Playing) return;

        CoresCollected++;
        OnCoresChanged?.Invoke(CoresCollected, TotalCores);

        if (CoresCollected >= TotalCores)
        {
            exitGate.Open();
        }
    }

    public void WinGame()
    {
        if (State != GameState.Playing) return;

        State = GameState.Won;
        EndGame();
        Debug.Log("YOU WIN!");
        OnGameWon?.Invoke();
    }

    public void LoseGame(string reason)
    {
        if (State != GameState.Playing) return;

        State = GameState.Lost;
        EndGame();
        Debug.Log("GAME OVER: " + reason);
        OnGameLost?.Invoke(reason);
    }

    public void RestartLevel()
    {
        Time.timeScale = 1f;
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }

    private void HandleBatteryDepleted()
    {
        LoseGame("Your battery ran out!");
    }

    private void EndGame()
    {
        Time.timeScale = 0f;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
    }
}