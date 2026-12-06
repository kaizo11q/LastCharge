using System;
using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Points from killing drones fill the rage meter (tougher drones fill it faster). When it is full, press F:
/// for a few seconds every drone the robot touches is destroyed (like Spartan Rage).
/// </summary>
public class PlayerRage : MonoBehaviour
{
    [SerializeField] private float maxRage = 100f;
    [SerializeField] private float ragePerPoint = 0.2f;   // 100 points = 20 rage
    [SerializeField] private float rageDuration = 8f;
    [SerializeField] private GameObject rageEffect;   // glow shown while rage is active

    public float Rage { get; private set; }
    public float MaxRage => maxRage;
    public bool IsActive { get; private set; }
    public bool IsReady => !IsActive && Rage >= maxRage;

    public event Action<float, float> OnRageChanged;   // (current, max)
    public event Action<bool> OnRageActiveChanged;

    private void OnEnable()
    {
        Drone.AnyDroneDied += HandleDroneDied;
    }

    private void OnDisable()
    {
        Drone.AnyDroneDied -= HandleDroneDied;
    }

    private void Start()
    {
        if (rageEffect != null) rageEffect.SetActive(false);
        OnRageChanged?.Invoke(Rage, maxRage);
    }

    private void Update()
    {
        if (Time.timeScale == 0f) return;

        if (IsActive)
        {
            // The meter empties over rageDuration seconds
            Rage = Mathf.Max(0f, Rage - maxRage / rageDuration * Time.deltaTime);
            OnRageChanged?.Invoke(Rage, maxRage);

            if (Rage <= 0f) SetActive(false);
            return;
        }

        Keyboard keyboard = Keyboard.current;
        if (IsReady && keyboard != null && keyboard.fKey.wasPressedThisFrame)
        {
            SetActive(true);
        }
    }

    private void HandleDroneDied(Drone drone)
    {
        // Only real kills fill the meter, and not while rage is already running
        if (!drone.KilledByPlayer || IsActive) return;

        Rage = Mathf.Min(maxRage, Rage + drone.ScoreValue * ragePerPoint);
        OnRageChanged?.Invoke(Rage, maxRage);
    }

    private void SetActive(bool active)
    {
        IsActive = active;
        if (rageEffect != null) rageEffect.SetActive(active);
        OnRageActiveChanged?.Invoke(active);
    }
}
