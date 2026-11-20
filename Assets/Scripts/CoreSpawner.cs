using System.Collections.Generic;
using UnityEngine;

public class CoreSpawner : MonoBehaviour
{
    [Header("What to spawn")]
    [SerializeField] private EnergyCore corePrefab;
    [SerializeField] private int coreCount = 5;

    [Header("Spawn area")]
    [SerializeField] private Vector3 areaSize = new Vector3(44f, 0f, 44f);
    [SerializeField] private float heightAboveGround = 1f;

    [Header("Placement rules")]
    [SerializeField] private Transform player;
    [SerializeField] private float minDistanceFromPlayer = 6f;
    [SerializeField] private float minDistanceBetweenCores = 5f;
    [SerializeField] private LayerMask groundMask;
    [SerializeField] private LayerMask obstacleMask;
    [SerializeField] private int maxAttemptsPerCore = 30;

    private readonly List<Vector3> usedPositions = new List<Vector3>();

    public int SpawnedCount => usedPositions.Count;

    private void Awake()
    {
        SpawnCores();
    }

    private void SpawnCores()
    {
        for (int i = 0; i < coreCount; i++)
        {
            if (TryFindSpawnPoint(out Vector3 point))
            {
                Instantiate(corePrefab, point, Quaternion.identity, transform);
                usedPositions.Add(point);
            }
            else
            {
                Debug.LogWarning("CoreSpawner: could not find a free spot for a core.");
            }
        }
    }

    private bool TryFindSpawnPoint(out Vector3 point)
    {
        for (int attempt = 0; attempt < maxAttemptsPerCore; attempt++)
        {
            // 1. Random point inside the area, high in the sky
            Vector3 skyPoint = transform.position + new Vector3(
                Random.Range(-areaSize.x / 2f, areaSize.x / 2f),
                50f,
                Random.Range(-areaSize.z / 2f, areaSize.z / 2f));

            // 2. Shoot a ray down to find the ground
            if (!Physics.Raycast(skyPoint, Vector3.down, out RaycastHit hit, 100f, groundMask))
                continue;

            Vector3 candidate = hit.point + Vector3.up * heightAboveGround;

            // 3. Reject spots inside walls or obstacles
            if (Physics.CheckSphere(candidate, 0.5f, obstacleMask))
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
        foreach (Vector3 used in usedPositions)
        {
            if (Vector3.Distance(candidate, used) < minDistanceBetweenCores)
                return true;
        }
        return false;
    }

    // Draws the spawn area in the Scene view when the spawner is selected
    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.cyan;
        Gizmos.DrawWireCube(transform.position, new Vector3(areaSize.x, 1f, areaSize.z));
    }
}