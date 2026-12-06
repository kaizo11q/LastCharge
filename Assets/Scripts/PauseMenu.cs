using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Opens and closes the pause screen with Esc (or P) and handles its buttons.
/// The actual pausing (time scale, cursor) is done by the GameManager.
/// </summary>
public class PauseMenu : MonoBehaviour
{
    [SerializeField] private GameObject pausePanel;

    private void Start()
    {
        pausePanel.SetActive(false);
        GameManager.Instance.OnPauseChanged += HandlePauseChanged;
    }

    private void OnDestroy()
    {
        if (GameManager.Instance != null)
        {
            GameManager.Instance.OnPauseChanged -= HandlePauseChanged;
        }
    }

    private void Update()
    {
        // Update still runs while Time.timeScale is 0, so we can unpause from here
        Keyboard keyboard = Keyboard.current;
        if (keyboard == null || GameManager.Instance == null) return;

        if (keyboard.escapeKey.wasPressedThisFrame || keyboard.pKey.wasPressedThisFrame)
        {
            GameManager.Instance.TogglePause();
        }
    }

    private void HandlePauseChanged(bool paused)
    {
        pausePanel.SetActive(paused);
    }

    // ---------- Buttons ----------

    public void OnResumePressed()
    {
        GameManager.Instance.Resume();
    }

    public void OnRestartPressed()
    {
        GameManager.Instance.RestartLevel();
    }

    public void OnMainMenuPressed()
    {
        GameManager.Instance.LoadMainMenu();
    }
}
