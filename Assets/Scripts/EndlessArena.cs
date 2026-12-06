using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Endless mode: the robot is locked in one arena and fights wave after wave of drones.
/// Every wave has more drones, and tougher ones join later. Score as much as you can.
/// It only runs when the player picked Endless Mode in the main menu.
/// </summary>
public class EndlessArena : MonoBehaviour
{
    [Header("Arena")]
    [SerializeField] private BoxCollider spawnArea;
    [SerializeField] private Transform playerSpawnPoint;
    [SerializeField] private DoorLock[] doorsToLock;

    [Header("Drones")]
    [SerializeField] private Drone basicDronePrefab;
    [SerializeField] private Drone toughDronePrefab;
    [SerializeField] private int toughDronesFromWave = 3;
    [SerializeField] [Range(0f, 1f)] private float toughDroneChance = 0.35f;
    [SerializeField] private float minSpawnDistanceFromPlayer = 3f;

    [Header("Waves")]
    [SerializeField] private int firstWaveDrones = 4;
    [SerializeField] private int extraDronesPerWave = 2;
    [SerializeField] private int countdownSeconds = 3;
    [SerializeField] private float breakBetweenWaves = 2f;

    public int Wave { get; private set; }
    public int DronesLeft => dronesToSpawn + aliveDrones.Count;

    // Events for the HUD (Observer pattern, same idea as RoomTrial)
    public event Action<int> OnWaveIncoming;      // wave number
    public event Action<int> OnCountdownTick;     // 3, 2, 1, 0 = GO!
    public event Action<EndlessArena> OnWaveProgress;
    public event Action<int> OnWaveCleared;       // wave number

    private readonly List<Drone> aliveDrones = new List<Drone>();
    private PlayerController player;
    private int dronesToSpawn;

    // Harder waves: more drones at the same time, spawned faster
    private int MaxAliveDrones => Mathf.Min(2 + Wave / 2, 6);
    private float SpawnInterval => Mathf.Max(0.8f, 2.5f - 0.2f * Wave);

    private void Awake()
    {
        if (!GameSession.EndlessMode)
        {
            enabled = false;   // story mode: this arena does nothing
            return;
        }

        // Endless mode: turn off the story trials
        foreach (RoomTrial trial in FindObjectsByType<RoomTrial>())
        {
            trial.enabled = false;
        }
    }

    private void Start()
    {
        if (!enabled) return;

        player = GameObject.FindGameObjectWithTag("Player").GetComponent<PlayerController>();
        player.Teleport(playerSpawnPoint.position, playerSpawnPoint.rotation);

        foreach (DoorLock door in doorsToLock)
        {
            door.Lock();
        }

        StartCoroutine(WaveLoop());
    }

    private IEnumerator WaveLoop()
    {
        while (true)
        {
            // 1. Announce the wave with a countdown
            Wave++;
            OnWaveIncoming?.Invoke(Wave);
            for (int i = countdownSeconds; i > 0; i--)
            {
                OnCountdownTick?.Invoke(i);
                yield return new WaitForSeconds(1f);
            }
            OnCountdownTick?.Invoke(0);

            // 2. Spawn drones until the whole wave is out and destroyed
            dronesToSpawn = firstWaveDrones + extraDronesPerWave * (Wave - 1);
            OnWaveProgress?.Invoke(this);

            while (DronesLeft > 0)
            {
                if (dronesToSpawn > 0 && aliveDrones.Count < MaxAliveDrones && TrySpawnDrone())
                {
                    dronesToSpawn--;
                    OnWaveProgress?.Invoke(this);
                    yield return new WaitForSeconds(SpawnInterval);
                }
                else
                {
                    yield return null;   // wait a frame and check again
                }
            }

            // 3. Short break before the next wave
            OnWaveCleared?.Invoke(Wave);
            yield return new WaitForSeconds(breakBetweenWaves);
        }
    }

    private bool TrySpawnDrone()
    {
        if (!SpawnUtility.TryFindPoint(spawnArea.bounds, player.transform.position,
                minSpawnDistanceFromPlayer, 20, out Vector3 point))
            return false;

        Drone drone = Instantiate(PickPrefab(), point, Quaternion.identity);
        drone.Alert();
        drone.Died += HandleDroneDied;
        aliveDrones.Add(drone);
        return true;
    }

    private Drone PickPrefab()
    {
        bool tough = toughDronePrefab != null && Wave >= toughDronesFromWave &&
                     UnityEngine.Random.value < toughDroneChance;
        return tough ? toughDronePrefab : basicDronePrefab;
    }

    private void HandleDroneDied(Drone drone)
    {
        drone.Died -= HandleDroneDied;
        aliveDrones.Remove(drone);
        OnWaveProgress?.Invoke(this);
    }
}
