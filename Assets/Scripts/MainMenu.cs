using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// The start screen: Play, Endless Mode (after the story is finished),
/// How to Play and Quit buttons, plus the best time and best score.
/// </summary>
public class MainMenu : MonoBehaviour
{
    [SerializeField] private string firstLevelScene = "Level1";
    [SerializeField] private GameObject mainPanel;
    [SerializeField] private GameObject howToPlayPanel;
    [SerializeField] private GameObject endlessButton;
    [SerializeField] private TMP_Text bestTimeText;

    private void Start()
    {
        // Coming back from a paused or finished game: make sure time runs and the mouse is free
        Time.timeScale = 1f;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;

        mainPanel.SetActive(true);
        howToPlayPanel.SetActive(false);

        // Endless Mode is a reward for finishing the story
        bool endlessUnlocked = PlayerPrefs.GetInt(GameSession.EndlessUnlockedKey, 0) == 1;
        endlessButton.SetActive(endlessUnlocked);

        bestTimeText.text = BuildRecordsText();
    }

    private string BuildRecordsText()
    {
        string text = "";
        if (PlayerPrefs.HasKey(GameSession.BestTimeKey))
            text += "Best time: " + GameManager.FormatTime(PlayerPrefs.GetFloat(GameSession.BestTimeKey));

        if (PlayerPrefs.HasKey(GameSession.BestScoreKey))
            text += (text.Length > 0 ? "\n" : "") + "Endless best score: " + PlayerPrefs.GetInt(GameSession.BestScoreKey);

        return text;
    }

    // ---------- Buttons ----------

    public void OnPlayPressed()
    {
        GameSession.EndlessMode = false;
        SceneManager.LoadScene(firstLevelScene);
    }

    public void OnEndlessPressed()
    {
        GameSession.EndlessMode = true;
        SceneManager.LoadScene(firstLevelScene);
    }

    public void OnHowToPlayPressed()
    {
        mainPanel.SetActive(false);
        howToPlayPanel.SetActive(true);
    }

    public void OnBackPressed()
    {
        howToPlayPanel.SetActive(false);
        mainPanel.SetActive(true);
    }

    public void OnQuitPressed()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }
}
