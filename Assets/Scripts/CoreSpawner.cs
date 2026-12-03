using System.Collections;
using System.Collections.Generic;
using UnityEngine;

[RequireComponent(typeof(BoxCollider))]
public class CoreSpawner : MonoBehaviour
{
    [Header("What to spawn")]
    [SerializeField] private EnergyCore corePrefab;

    [Header("Rules")]
    [SerializeField] private int maxActiveCores = 3;
    [SerializeField] private float respawnDelay = 5f;
    [SerializeField] private bool spawnOnStart = true;

    [Header("Placement")]
    [SerializeField] private Transform player;
    [SerializeField] private float heightAboveFloor = 1f;
    [SerializeField] private float clearanceRadius = 0.5f;
    [SerializeField] private float minDistanceFromPlayer = 4f;
    [SerializeField] private float minDistanceBetweenCores = 3f;
    [SerializeField] private int maxAttempts = 30;

    private BoxCollider area;
    private readonly List<EnergyCore> activeCores = new List<EnergyCore>();

    private void Awake()
    {
        // The box is only used to mark the room area, so it must not block anything
        area = GetComponent<BoxCollider>();
        area.isTrigger = true;
    }

    private void Start()
    {
        if (spawnOnStart)
        {
            FillUp();
        }
    }

    public void FillUp()
    {
        while (activeCores.Count < maxActiveCores)
        {
            if (!TrySpawnCore()) break;
        }
    }

    private bool TrySpawnCore()
    {
        if (!TryFindSpawnPoint(out Vector3 point))
        {
            Debug.LogWarning(name + ": could not find a free spot for a core.", this);
            return false;
        }

        EnergyCore core = Instantiate(corePrefab, point, Quaternion.identity, transform);
        core.Collected += HandleCoreCollected;
        activeCores.Add(core);
        return true;
    }

    private bool TryFindSpawnPoint(out Vector3 point)
    {
        Bounds bounds = area.bounds;   // the room box in world space

        for (int attempt = 0; attempt < maxAttempts; attempt++)
        {
            // 1. Random point on the top of the box
            Vector3 top = new Vector3(
                Random.Range(bounds.min.x, bounds.max.x),
                bounds.max.y,
                Random.Range(bounds.min.z, bounds.max.z));

            // 2. Shoot down to find the floor (ignore triggers like other cores)
            if (!Physics.Raycast(top, Vector3.down, out RaycastHit hit,
                    bounds.size.y + 1f, ~0, QueryTriggerInteraction.Ignore))
                continue;

            if (hit.collider.CompareTag("Player"))
                continue;

            Vector3 candidate = hit.point + Vector3.up * heightAboveFloor;

            // 3. Reject spots too close to walls or props
            if (Physics.CheckSphere(candidate, clearanceRadius, ~0, QueryTriggerInteraction.Ignore))
                continue;

            // 4. Reject spots too close to the player
            if (player != null && Vector3.Distance(candidate, player.position) < minDistanceFromPlayer)
                continue;

            // 5. Reject spots too close to another core
            if (IsTooCloseToOtherCores(candidate))
                continue;

            point = candidate;
            return true;
        }

        point = Vector3.zero;
        return false;
    }

    private bool IsTooCloseToOtherCores(Vector3 candidate)
    {
        foreach (EnergyCore core in activeCores)
        {
            if (Vector3.Distance(candidate, core.transform.position) < minDistanceBetweenCores)
                return true;
        }
        return false;
    }

    private void HandleCoreCollected(EnergyCore core)
    {
        core.Collected -= HandleCoreCollected;
        activeCores.Remove(core);
        StartCoroutine(RespawnAfterDelay());
    }

    private IEnumerator RespawnAfterDelay()
    {
        yield return new WaitForSeconds(respawnDelay);
        TrySpawnCore();
    }
}