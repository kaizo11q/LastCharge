using UnityEngine;

/// <summary>
/// Plays the music and every sound effect of a scene.
/// It only LISTENS to events that other scripts already send (Observer pattern),
/// so no gameplay script needs to know that sound exists.
/// In the main menu only the music and the click sound are used.
/// </summary>
public class AudioManager : MonoBehaviour
{
    [Header("Sources")]
    [SerializeField] private AudioSource musicSource;
    [SerializeField] private AudioSource sfxSource;
    [SerializeField] private AudioSource rageLoopSource;

    [Header("Music")]
    [SerializeField] private AudioClip music;
    [SerializeField] private float musicVolume = 0.35f;
    [SerializeField] private float pausedMusicVolume = 0.12f;

    [Header("UI")]
    [SerializeField] private AudioClip click;

    [Header("Player (leave empty in the menu)")]
    [SerializeField] private PlayerController player;
    [SerializeField] private BatterySystem battery;
    [SerializeField] private PlayerDamage playerDamage;
    [SerializeField] private PlayerRage rage;
    [SerializeField] private AudioClip dash;
    [SerializeField] private AudioClip jump;
    [SerializeField] private AudioClip playerHit;
    [SerializeField] private AudioClip corePickup;
    [SerializeField] private AudioClip rageActivate;
    [SerializeField] private AudioClip lowBattery;
    [SerializeField] [Range(0f, 1f)] private float lowBatteryLevel = 0.25f;
    [SerializeField] private float lowBatteryInterval = 1.2f;

    [Header("Drones")]
    [SerializeField] private AudioClip droneExplode;
    [SerializeField] private AudioClip shieldBlock;

    [Header("Trials and waves")]
    [SerializeField] private EndlessArena endlessArena;
    [SerializeField] private AudioClip countdownBeep;
    [SerializeField] private AudioClip go;
    [SerializeField] private AudioClip trialComplete;
    [SerializeField] private AudioClip doorOpen;

    [Header("End of game")]
    [SerializeField] private AudioClip win;
    [SerializeField] private AudioClip lose;

    private bool IsGameplayScene => player != null;
    private float lowBatteryTimer;

    private void Awake()
    {
        // AudioListener.pause survives scene loads, so always start un-paused
        AudioListener.pause = false;

        // Music and UI sounds must keep playing while the game is paused
        musicSource.ignoreListenerPause = true;
        sfxSource.ignoreListenerPause = true;
    }

    private void Start()
    {
        PlayMusic();
        if (!IsGameplayScene) return;

        // GameManager creates itself in Awake, so we subscribe in Start
        GameManager.Instance.OnPauseChanged += HandlePause;
        GameManager.Instance.OnGameWon += HandleWin;
        GameManager.Instance.OnGameLost += HandleLose;
        GameManager.Instance.OnRetry += HandleRetry;
        GameManager.Instance.OnCoresChanged += HandleCore;
    }

    private void OnEnable()
    {
        Drone.AnyDroneDied += HandleDroneDied;
        ShieldedDrone.AnyShieldBroken += HandleShieldBroken;
        RoomTrial.AnyCountdownTick += HandleCountdown;
        RoomTrial.AnyTrialCompleted += HandleTrialCompleted;

        if (!IsGameplayScene) return;

        player.OnDashStarted += HandleDash;
        player.OnJumped += HandleJump;
        playerDamage.OnHit += HandlePlayerHit;
        rage.OnRageActiveChanged += HandleRage;
        endlessArena.OnCountdownTick += HandleCountdown;
        endlessArena.OnWaveCleared += HandleWaveCleared;
    }

    private void OnDisable()
    {
        Drone.AnyDroneDied -= HandleDroneDied;
        ShieldedDrone.AnyShieldBroken -= HandleShieldBroken;
        RoomTrial.AnyCountdownTick -= HandleCountdown;
        RoomTrial.AnyTrialCompleted -= HandleTrialCompleted;

        if (!IsGameplayScene) return;

        player.OnDashStarted -= HandleDash;
        player.OnJumped -= HandleJump;
        playerDamage.OnHit -= HandlePlayerHit;
        rage.OnRageActiveChanged -= HandleRage;
        endlessArena.OnCountdownTick -= HandleCountdown;
        endlessArena.OnWaveCleared -= HandleWaveCleared;
    }

    private void OnDestroy()
    {
        if (GameManager.Instance == null) return;

        GameManager.Instance.OnPauseChanged -= HandlePause;
        GameManager.Instance.OnGameWon -= HandleWin;
        GameManager.Instance.OnGameLost -= HandleLose;
        GameManager.Instance.OnRetry -= HandleRetry;
        GameManager.Instance.OnCoresChanged -= HandleCore;
    }

    private void Update()
    {
        if (IsGameplayScene) UpdateLowBatteryWarning();
    }

    // ---------- Public ----------

    /// <summary>Called by every UI button (set in the Button's On Click list).</summary>
    public void PlayClick()
    {
        Play(click);
    }

    // ---------- Music ----------

    private void PlayMusic()
    {
        musicSource.clip = music;
        musicSource.loop = true;
        musicSource.volume = musicVolume;
        musicSource.Play();
    }

    private void HandlePause(bool paused)
    {
        // Pausing the listener freezes every sound in the level (drone hums, rage...)
        AudioListener.pause = paused;
        musicSource.volume = paused ? pausedMusicVolume : musicVolume;
    }

    // ---------- Player ----------

    private void HandleDash() => Play(dash, 0.8f);
    private void HandleJump() => Play(jump, 0.6f);
    private void HandlePlayerHit() => Play(playerHit);
    private void HandleCore(int total) => Play(corePickup, 0.8f);

    private void HandleRage(bool active)
    {
        if (active)
        {
            Play(rageActivate);
            rageLoopSource.Play();
        }
        else
        {
            rageLoopSource.Stop();
        }
    }

    private void UpdateLowBatteryWarning()
    {
        if (GameManager.Instance == null) return;   // e.g. while the scene is loading

        bool low = GameManager.Instance.State == GameState.Playing &&
                   battery.CurrentCharge / battery.MaxCharge < lowBatteryLevel;
        if (!low)
        {
            lowBatteryTimer = 0f;   // beep right away the next time the battery gets low
            return;
        }

        lowBatteryTimer -= Time.deltaTime;
        if (lowBatteryTimer <= 0f)
        {
            Play(lowBattery, 0.5f);
            lowBatteryTimer = lowBatteryInterval;
        }
    }

    // ---------- Drones ----------

    private void HandleDroneDied(Drone drone) => Play(droneExplode, 0.7f);
    private void HandleShieldBroken(ShieldedDrone drone) => Play(shieldBlock);

    // ---------- Trials and waves ----------

    private void HandleCountdown(int number) => Play(number > 0 ? countdownBeep : go);

    private void HandleTrialCompleted(RoomTrial trial)
    {
        Play(trialComplete);
        Play(doorOpen, 0.7f);
    }

    private void HandleWaveCleared(int wave) => Play(trialComplete);

    // ---------- End of game ----------

    private void HandleWin() => EndWith(win);
    private void HandleLose(string reason) => EndWith(lose);

    private void EndWith(AudioClip jingle)
    {
        AudioListener.pause = true;   // silence the level
        musicSource.Stop();
        rageLoopSource.Stop();
        Play(jingle);
    }

    private void HandleRetry()
    {
        AudioListener.pause = false;
        PlayMusic();
    }

    // ---------- Helpers ----------

    private void Play(AudioClip clip, float volume = 1f)
    {
        // PlayOneShot lets many sounds overlap on the same AudioSource
        if (clip != null) sfxSource.PlayOneShot(clip, volume);
    }
}
