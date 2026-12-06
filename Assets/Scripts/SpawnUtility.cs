using UnityEngine;
using UnityEngine.AI;

/// <summary>
/// Shared helper for spawning drones: used by RoomTrial and EndlessArena,
/// so the "where can a drone appear?" rules live in one place.
/// </summary>
public static class SpawnUtility
{
    /// <summary>
    /// Picks a random walkable point inside the area that is not too close to the player.
    /// Returns false if no good point was found after the given number of attempts.
    /// </summary>
    public static bool TryFindPoint(Bounds area, Vector3 playerPosition, float minDistanceFromPlayer,
        int attempts, out Vector3 point)
    {
        for (int i = 0; i < attempts; i++)
        {
            Vector3 random = new Vector3(
                Random.Range(area.min.x, area.max.x),
                area.min.y,
                Random.Range(area.min.z, area.max.z));

            // Find the closest walkable point on the floor
            if (!NavMesh.SamplePosition(random, out NavMeshHit hit, 2f, NavMesh.AllAreas))
                continue;

            // Never spawn right on top of the player
            if (Vector3.Distance(hit.position, playerPosition) < minDistanceFromPlayer)
                continue;

            point = hit.position;
            return true;
        }

        point = Vector3.zero;
        return false;
    }
}
