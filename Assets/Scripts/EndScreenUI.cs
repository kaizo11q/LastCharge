using TMPro;
using UnityEngine;

/// <summary>
/// Shows the Win screen or the Game Over screen when the GameManager announces
/// the end of the game, with the player's stats. Hides them again on a retry.
/// </summary>
public class EndScreenUI : MonoBehaviour
{
    [Header("Game Over")]
    [SerializeField] private GameObject gameOverPanel;
    [SerializeField] private TMP_Text gameOverReasonText;
    [SerializeField] private TMP_Text gameOverStatsText;
    [SerializeField] private GameObject retryButton;

    [Header("Win")]
    [SerializeField] private GameObject winPanel;
    [SerializeField] private TMP_Text winStatsText;

    [Header("Endless")]
    [SerializeField] private EndlessArena endlessArena;

    private void Start()
    {
        HidePanels();

        GameManager.Instance.OnGameWon += ShowWin;
        GameManager.Instance.OnGameLost += ShowGameOver;
        GameManager.Instance.OnRetry += HidePanels;
    }

    private void OnDestroy()
    {
        if (GameManager.Instance != null)
        {
            GameManager.Instance.OnGameWon -= ShowWin;
            GameManager.Instance.OnGameLost -= ShowGameOver;
            GameManager.Instance.OnRetry -= HidePanels;
        }
    }

    private void HidePanels()
    {
        gameOverPanel.SetActive(false);
        winPanel.SetActive(false);
    }

    private void ShowGameOver(string reason)
    {
        gameOverPanel.SetActive(true);
        gameOverReasonText.text = reason;

        // "Retry Room" only makes sense once the player reached a trial
        retryButton.SetActive(GameManager.Instance.HasCheckpoint);

        gameOverStatsText.text = GameSession.EndlessMode ? BuildEndlessStats() : BuildStats();
    }

    private void ShowWin()
    {
        GameManager gm = GameManager.Instance;
        string text = BuildStats() + "\n" + (gm.IsNewBestTime
            ? "New best time!"
            : "Best time: " + GameManager.FormatTime(gm.BestTime));

        if (gm.EndlessJustUnlocked) text += "\nEndless Mode unlocked!";

        winPanel.SetActive(true);
        winStatsText.text = text;
    }

    private string BuildStats()
    {
        GameManager gm = GameManager.Instance;
        return "Time: " + GameManager.FormatTime(gm.PlayTime) +
               "\nScore: " + gm.Score +
               "\nDrones destroyed: " + gm.DronesDestroyed +
               "\nEnergy cores collected: " + gm.CoresCollected;
    }

    private string BuildEndlessStats()
    {
        GameManager gm = GameManager.Instance;
        string best = gm.IsNewBestScore ? "New best score!" : "Best score: " + gm.BestScore;
        return "Wave reached: " + endlessArena.Wave +
               "\nScore: " + gm.Score +
               "\nDrones destroyed: " + gm.DronesDestroyed +
               "\n" + best;
    }

    // ---------- Buttons ----------

    public void OnRetryPressed()
    {
        GameManager.Instance.RetryFromCheckpoint();
    }

    public void OnNewGamePressed()
    {
        GameManager.Instance.RestartLevel();
    }

    public void OnMainMenuPressed()
    {
        GameManager.Instance.LoadMainMenu();
    }
}
