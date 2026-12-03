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

    [Header("Rules")]
    [SerializeField] private float fallLimitY = -10f;

    public GameState State { get; private set; } = GameState.Playing;
    public int CoresCollected { get; private set; }

    public event Action<int> OnCoresChanged;
    public event Action OnGameWon;
    public event Action<string> OnGameLost;

    private void Awake()
    {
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
        OnCoresChanged?.Invoke(CoresCollected);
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