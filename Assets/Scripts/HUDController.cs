using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class HUDController : MonoBehaviour
{
    [Header("Player")]
    [SerializeField] private BatterySystem battery;
    [SerializeField] private PlayerController player;
    [SerializeField] private PlayerRage rage;

    [Header("Bars")]
    [SerializeField] private Image healthFill;
    [SerializeField] private Image staminaFill;
    [SerializeField] private Gradient healthColors;

    [Header("Rage & Score")]
    [SerializeField] private Image rageFill;
    [SerializeField] private TMP_Text rageHintText;
    [SerializeField] private TMP_Text scoreText;
    [SerializeField] private Color rageColor = new Color(1f, 0.45f, 0.1f);
    [SerializeField] private Color rageReadyColor = new Color(1f, 0.9f, 0.2f);

    [Header("Trial")]
    [SerializeField] private GameObject trialPanel;
    [SerializeField] private TMP_Text trialNameText;
    [SerializeField] private TMP_Text trialGoalText;
    [SerializeField] private TMP_Text countdownText;

    [Header("Endless")]
    [SerializeField] private EndlessArena endlessArena;

    private void OnEnable()
    {
        battery.OnChargeChanged += UpdateHealth;
        rage.OnRageChanged += UpdateRage;
        RoomTrial.AnyTrialIntro += ShowIntro;
        RoomTrial.AnyCountdownTick += ShowCountdown;
        RoomTrial.AnyTrialStarted += UpdateProgress;
        RoomTrial.AnyTrialProgress += UpdateProgress;
        RoomTrial.AnyTrialCompleted += ShowCompleted;

        endlessArena.OnWaveIncoming += ShowWaveIntro;
        endlessArena.OnCountdownTick += ShowCountdown;
        endlessArena.OnWaveProgress += UpdateWaveProgress;
        endlessArena.OnWaveCleared += ShowWaveCleared;
    }

    private void OnDisable()
    {
        battery.OnChargeChanged -= UpdateHealth;
        rage.OnRageChanged -= UpdateRage;
        RoomTrial.AnyTrialIntro -= ShowIntro;
        RoomTrial.AnyCountdownTick -= ShowCountdown;
        RoomTrial.AnyTrialStarted -= UpdateProgress;
        RoomTrial.AnyTrialProgress -= UpdateProgress;
        RoomTrial.AnyTrialCompleted -= ShowCompleted;

        endlessArena.OnWaveIncoming -= ShowWaveIntro;
        endlessArena.OnCountdownTick -= ShowCountdown;
        endlessArena.OnWaveProgress -= UpdateWaveProgress;
        endlessArena.OnWaveCleared -= ShowWaveCleared;
    }

    private void Start()
    {
        trialPanel.SetActive(false);
        countdownText.gameObject.SetActive(false);
        UpdateHealth(battery.CurrentCharge, battery.MaxCharge);
        UpdateRage(rage.Rage, rage.MaxRage);

        // The GameManager is created in its own Awake, so we subscribe in Start
        GameManager.Instance.OnScoreChanged += UpdateScore;
        UpdateScore(0);
    }

    private void OnDestroy()
    {
        if (GameManager.Instance != null) GameManager.Instance.OnScoreChanged -= UpdateScore;
    }

    private void Update()
    {
        staminaFill.fillAmount = player.DashReadiness;
        UpdateRageHint();
    }

    // ---------- Bars ----------

    private void UpdateHealth(float current, float max)
    {
        float percent = current / max;
        healthFill.fillAmount = percent;
        healthFill.color = healthColors.Evaluate(percent);
    }

    private void UpdateRage(float current, float max)
    {
        rageFill.fillAmount = current / max;
    }

    private void UpdateRageHint()
    {
        bool show = rage.IsReady || rage.IsActive;
        rageHintText.gameObject.SetActive(show);
        rageHintText.text = rage.IsActive ? "RAGE!" : "Press F for RAGE";

        // A full meter pulses so the player notices it
        float pulse = rage.IsReady ? (Mathf.Sin(Time.time * 8f) + 1f) / 2f : 0f;
        rageFill.color = Color.Lerp(rageColor, rageReadyColor, pulse);
    }

    private void UpdateScore(int score)
    {
        scoreText.text = "Score: " + score;
    }

    // ---------- Trial ----------

    private void ShowIntro(RoomTrial trial)
    {
        ShowPanel(trial.TrialName, trial.GoalText);
    }

    private void ShowCountdown(int number)
    {
        countdownText.gameObject.SetActive(true);
        countdownText.text = number > 0 ? number.ToString() : "GO!";

        if (number == 0)
        {
            Invoke(nameof(HideCountdown), 0.8f);
        }
    }

    private void HideCountdown()
    {
        countdownText.gameObject.SetActive(false);
    }

    private void UpdateProgress(RoomTrial trial)
    {
        trialGoalText.text = trial.ProgressText;
    }

    private void ShowCompleted(RoomTrial trial)
    {
        trialGoalText.text = "Trial complete! The door is open.";
        Invoke(nameof(HideTrialPanel), 2.5f);
    }

    // ---------- Endless ----------

    private void ShowWaveIntro(int wave)
    {
        ShowPanel("Wave " + wave, "Get ready!");
    }

    private void UpdateWaveProgress(EndlessArena arena)
    {
        trialGoalText.text = "Drones left: " + arena.DronesLeft;
    }

    private void ShowWaveCleared(int wave)
    {
        trialGoalText.text = "Wave " + wave + " cleared!";
    }

    // ---------- Helpers ----------

    private void ShowPanel(string title, string goal)
    {
        CancelInvoke(nameof(HideTrialPanel));   // a new message: don't hide this panel
        trialPanel.SetActive(true);
        trialNameText.text = title;
        trialGoalText.text = goal;
    }

    private void HideTrialPanel()
    {
        trialPanel.SetActive(false);
    }
}
