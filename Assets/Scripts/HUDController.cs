using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class HUDController : MonoBehaviour
{
    [Header("Player")]
    [SerializeField] private BatterySystem battery;
    [SerializeField] private PlayerController player;

    [Header("Bars")]
    [SerializeField] private Image healthFill;
    [SerializeField] private Image staminaFill;
    [SerializeField] private Gradient healthColors;

    [Header("Trial")]
    [SerializeField] private GameObject trialPanel;
    [SerializeField] private TMP_Text trialNameText;
    [SerializeField] private TMP_Text trialGoalText;
    [SerializeField] private TMP_Text countdownText;

    private void OnEnable()
    {
        battery.OnChargeChanged += UpdateHealth;
        RoomTrial.AnyTrialIntro += ShowIntro;
        RoomTrial.AnyCountdownTick += ShowCountdown;
        RoomTrial.AnyTrialStarted += UpdateProgress;
        RoomTrial.AnyTrialProgress += UpdateProgress;
        RoomTrial.AnyTrialCompleted += ShowCompleted;
    }

    private void OnDisable()
    {
        battery.OnChargeChanged -= UpdateHealth;
        RoomTrial.AnyTrialIntro -= ShowIntro;
        RoomTrial.AnyCountdownTick -= ShowCountdown;
        RoomTrial.AnyTrialStarted -= UpdateProgress;
        RoomTrial.AnyTrialProgress -= UpdateProgress;
        RoomTrial.AnyTrialCompleted -= ShowCompleted;
    }

    private void Start()
    {
        trialPanel.SetActive(false);
        countdownText.gameObject.SetActive(false);
        UpdateHealth(battery.CurrentCharge, battery.MaxCharge);
    }

    private void Update()
    {
        staminaFill.fillAmount = player.DashReadiness;
    }

    // ---------- Bars ----------

    private void UpdateHealth(float current, float max)
    {
        float percent = current / max;
        healthFill.fillAmount = percent;
        healthFill.color = healthColors.Evaluate(percent);
    }

    // ---------- Trial ----------

    private void ShowIntro(RoomTrial trial)
    {
        CancelInvoke(nameof(HideTrialPanel));   // a new trial: don't hide this panel
        trialPanel.SetActive(true);
        trialNameText.text = trial.TrialName;
        trialGoalText.text = trial.GoalText;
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

    private void HideTrialPanel()
    {
        trialPanel.SetActive(false);
    }
}