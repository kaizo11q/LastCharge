using System;
using UnityEngine;

/// <summary>
/// The robot's battery: it is the robot's health.
/// It drains slowly over time, drops when a drone hits, and Energy Cores refill it.
/// </summary>
public class BatterySystem : MonoBehaviour
{
    [Header("Charge")]
    [SerializeField] private float maxCharge = 100f;
    [SerializeField] private float drainPerSecond = 2f;

    [Header("Debug (read only)")]
    [SerializeField] private float currentCharge;

    // Events: other scripts subscribe to these
    public event Action<float, float> OnChargeChanged;   // (current, max)
    public event Action OnDepleted;

    public float CurrentCharge => currentCharge;
    public float MaxCharge => maxCharge;
    public bool IsDepleted { get; private set; }

    private void Awake()
    {
        currentCharge = maxCharge;
    }

    private void Update()
    {
        if (IsDepleted) return;

        // The battery drains slowly over time
        ChangeCharge(-drainPerSecond * Time.deltaTime);
    }

    public void TakeDamage(float amount)
    {
        if (IsDepleted) return;
        ChangeCharge(-amount);
    }

    public void Recharge(float amount)
    {
        if (IsDepleted) return;
        ChangeCharge(amount);
    }

    /// <summary>Full battery again (used when retrying from a checkpoint).</summary>
    public void ResetCharge()
    {
        IsDepleted = false;
        currentCharge = maxCharge;
        OnChargeChanged?.Invoke(currentCharge, maxCharge);
    }

    /// <summary>The only place where the charge is changed.</summary>
    private void ChangeCharge(float delta)
    {
        currentCharge = Mathf.Clamp(currentCharge + delta, 0f, maxCharge);
        OnChargeChanged?.Invoke(currentCharge, maxCharge);

        if (currentCharge <= 0f)
        {
            IsDepleted = true;
            OnDepleted?.Invoke();
        }
    }
}
