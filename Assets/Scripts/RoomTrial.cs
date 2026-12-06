using System;
using System.Collections.Generic;
using UnityEngine;
using System.Collections;

[RequireComponent(typeof(BoxCollider))]
public class RoomTrial : MonoBehaviour
{
    public enum TrialType { DestroyDrones, Survive }
    public enum TrialState { Waiting, Countdown, Running, Completed }
    [Header("Trial")]
    [SerializeField] private string trialName = "Trial 1";
    [SerializeField] private int countdownSeconds = 3;
    [SerializeField] private TrialType type = TrialType.DestroyDrones;
    [SerializeField] private int dronesToDestroy = 5;
    [SerializeField] private float surviveSeconds = 45f;

    [Header("Doors")]
    [SerializeField] private DoorLock entryDoor;
    [SerializeField] private DoorLock exitDoor;
    [SerializeField] private float safeDistanceFromDoor = 3f;
    [SerializeField] private GameObject activateOnComplete;

    [Header("Drones")]
    [SerializeField] private Drone[] dronePrefabs;
    [SerializeField] private int maxAliveDrones = 3;
    [SerializeField] private float spawnInterval = 3f;
    [SerializeField] private float minSpawnDistanceFromPlayer = 6f;
    [SerializeField] private int maxSpawnAttempts = 20;

    // Static events: the UI can listen to every trial without knowing them
    public static event Action<RoomTrial> AnyTrialStarted;
    public static event Action<RoomTrial> AnyTrialProgress;
    public static event Action<RoomTrial> AnyTrialCompleted;
    public static event Action<RoomTrial> AnyTrialIntro;
    public static event Action<int> AnyCountdownTick;
    public string GoalText => type == TrialType.DestroyDrones
    ? "Destroy " + dronesToDestroy + " drones"
    : "Survive for " + Mathf.RoundToInt(surviveSeconds) + " seconds";

    public string ProgressText
    {
        get
        {
            if (type == TrialType.DestroyDrones)
                return "Drones destroyed: " + Kills + " / " + dronesToDestroy;

            int seconds = Mathf.CeilToInt(Mathf.Max(TimeLeft, 0f));
            return "Time left: " + (seconds / 60) + ":" + (seconds % 60).ToString("00");
        }
    }
    public string TrialName => trialName;
    public TrialType Type => type;
    public TrialState State { get; private set; } = TrialState.Waiting;
    public int Kills { get; private set; }
    public int DronesToDestroy => dronesToDestroy;
    public float TimeLeft { get; private set; }

    private BoxCollider area;
    private Transform player;
    private readonly List<Drone> aliveDrones = new List<Drone>();
    private float spawnTimer;

    private void Awake()
    {
        area = GetComponent<BoxCollider>();
        area.isTrigger = true;
    }

    private void Start()
    {
        // Nobody leaves this room until the trial is done
        if (exitDoor != null) exitDoor.Lock();
    }

    private void OnTriggerStay(Collider other)
    {
        // Unity still sends trigger messages to disabled scripts (Endless mode turns trials off)
        if (!enabled) return;
        if (State != TrialState.Waiting || !other.CompareTag("Player")) return;

        // Wait until the player is fully inside, so the door doesn't close on them
        if (entryDoor != null &&
            Vector3.Distance(other.transform.position, entryDoor.transform.position) < safeDistanceFromDoor)
            return;

        player = other.transform;
        StartTrial();
    }

    private void StartTrial()
    {
        State = TrialState.Countdown;
        if (entryDoor != null) entryDoor.Lock();
        StartCoroutine(CountdownRoutine());
    }

    private IEnumerator CountdownRoutine()
    {
        AnyTrialIntro?.Invoke(this);

        for (int i = countdownSeconds; i > 0; i--)
        {
            AnyCountdownTick?.Invoke(i);
            yield return new WaitForSeconds(1f);
        }
        AnyCountdownTick?.Invoke(0);   // 0 means "GO!"

        State = TrialState.Running;
        Kills = 0;
        TimeLeft = surviveSeconds;
        spawnTimer = 0f;

        Debug.Log(trialName + " started!");
        AnyTrialStarted?.Invoke(this);
    }

    private void Update()
    {
        if (State != TrialState.Running) return;

        // Keep spawning drones while there is room for more
        spawnTimer -= Time.deltaTime;
        if (spawnTimer <= 0f && aliveDrones.Count < maxAliveDrones)
        {
            TrySpawnDrone();
            spawnTimer = spawnInterval;
        }

        if (type == TrialType.Survive)
        {
            TimeLeft -= Time.deltaTime;
            AnyTrialProgress?.Invoke(this);

            if (TimeLeft <= 0f) CompleteTrial();
        }
    }

    private void TrySpawnDrone()
    {
        if (dronePrefabs.Length == 0) return;

        if (!SpawnUtility.TryFindPoint(area.bounds, player.position, minSpawnDistanceFromPlayer,
                maxSpawnAttempts, out Vector3 point))
            return;

        Drone prefab = dronePrefabs[UnityEngine.Random.Range(0, dronePrefabs.Length)];
        Drone drone = Instantiate(prefab, point, Quaternion.identity);
        drone.Alert();
        drone.Died += HandleDroneDied;
        aliveDrones.Add(drone);
    }

    private void HandleDroneDied(Drone drone)
    {
        drone.Died -= HandleDroneDied;
        aliveDrones.Remove(drone);

        if (State != TrialState.Running || type != TrialType.DestroyDrones) return;

        Kills++;
        AnyTrialProgress?.Invoke(this);

        if (Kills >= dronesToDestroy) CompleteTrial();
    }

    private void CompleteTrial()
    {
        State = TrialState.Completed;
        ClearDrones();

        if (exitDoor != null) exitDoor.Unlock();
        if (activateOnComplete != null) activateOnComplete.SetActive(true);
        Debug.Log(trialName + " complete!");
        AnyTrialCompleted?.Invoke(this);
    }

    /// <summary>
    /// Checkpoint: puts the trial back to "waiting" so it starts again
    /// when the player is back in the room. A finished trial stays finished.
    /// </summary>
    public void ResetTrial()
    {
        if (State == TrialState.Completed) return;

        StopAllCoroutines();   // stop the countdown if it was running
        ClearDrones();
        Kills = 0;
        State = TrialState.Waiting;
    }

    private void ClearDrones()
    {
        // Destroy the drones that are still alive
        foreach (Drone drone in aliveDrones.ToArray())
        {
            drone.Died -= HandleDroneDied;
            drone.Die(false);   // cleared by the game, not killed by the player
        }
        aliveDrones.Clear();
    }
}
