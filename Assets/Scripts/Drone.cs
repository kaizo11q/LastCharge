using System;
using UnityEngine;
using UnityEngine.AI;

[RequireComponent(typeof(NavMeshAgent))]
public class Drone : MonoBehaviour
{
    protected enum State { Patrol, Chase }

    [Header("Movement")]
    [SerializeField] protected float patrolSpeed = 2f;
    [SerializeField] protected float chaseSpeed = 4f;
    [SerializeField] private float patrolRadius = 6f;

    [Header("Senses")]
    [SerializeField] private float detectRange = 8f;
    [SerializeField] private float loseRange = 12f;

    [Header("Combat")]
    [SerializeField] protected float contactDamage = 15f;

    [Header("Hover Animation")]
    [SerializeField] private Transform body;
    [SerializeField] private float bobHeight = 0.15f;
    [SerializeField] private float bobSpeed = 3f;

    public event Action<Drone> Died;

    protected NavMeshAgent agent;
    protected Transform player;
    protected State state = State.Patrol;

    private Vector3 homePosition;
    private Vector3 bodyStartPosition;
    private bool isDead;

    protected virtual void Awake()
    {
        agent = GetComponent<NavMeshAgent>();
        homePosition = transform.position;
        if (body != null) bodyStartPosition = body.localPosition;
    }

    protected virtual void Start()
    {
        GameObject playerObject = GameObject.FindGameObjectWithTag("Player");
        if (playerObject != null) player = playerObject.transform;

        // If we were placed a bit off the NavMesh, snap to the closest point on it
        if (!agent.isOnNavMesh &&
            NavMesh.SamplePosition(transform.position, out NavMeshHit hit, 5f, NavMesh.AllAreas))
        {
            agent.Warp(hit.position);
            homePosition = hit.position;
        }

        agent.speed = state == State.Chase ? chaseSpeed : patrolSpeed;
        if (state == State.Patrol && agent.isOnNavMesh) PickNewPatrolPoint();
    }
    public void Alert()
    {
        state = State.Chase;
        if (agent != null) agent.speed = chaseSpeed;
    }
    protected virtual void Update()
    {
        if (isDead || player == null) return;
        if (!agent.isOnNavMesh) return;   // NEW

        UpdateState();

        if (state == State.Patrol) UpdatePatrol();
        else UpdateChase();

        Bob();
    }

    // ---------- State machine ----------

    private void UpdateState()
    {
        float distance = Vector3.Distance(transform.position, player.position);

        if (state == State.Patrol && distance < detectRange && CanSeePlayer())
        {
            state = State.Chase;
            agent.speed = chaseSpeed;
        }
        else if (state == State.Chase && distance > loseRange)
        {
            state = State.Patrol;
            agent.speed = patrolSpeed;
            PickNewPatrolPoint();
        }
    }

    private bool CanSeePlayer()
    {
        Vector3 toPlayer = player.position - transform.position;

        // If a wall is in the way, the first thing we hit is not the player
        if (Physics.Raycast(transform.position, toPlayer.normalized, out RaycastHit hit,
                toPlayer.magnitude, ~0, QueryTriggerInteraction.Ignore))
        {
            return hit.collider.CompareTag("Player");
        }
        return true;
    }

    // ---------- Behaviours ----------

    private void UpdatePatrol()
    {
        if (!agent.pathPending && agent.remainingDistance < 0.5f)
        {
            PickNewPatrolPoint();
        }
    }

    private void PickNewPatrolPoint()
    {
        // Random point around home, on the floor level (not on the ceiling)
        Vector2 circle = UnityEngine.Random.insideUnitCircle * patrolRadius;
        Vector3 target = homePosition + new Vector3(circle.x, 0f, circle.y);

        if (NavMesh.SamplePosition(target, out NavMeshHit hit, 2f, NavMesh.AllAreas))
        {
            agent.SetDestination(hit.position);
        }
    }

    protected virtual void UpdateChase()
    {
        agent.SetDestination(player.position);
    }

    private void Bob()
    {
        if (body == null) return;
        float offset = Mathf.Sin(Time.time * bobSpeed) * bobHeight;
        body.localPosition = bodyStartPosition + Vector3.up * offset;
    }

    // ---------- Contact rules ----------

    private void OnTriggerStay(Collider other)
    {
        if (isDead) return;
        if (!other.TryGetComponent(out PlayerController playerController)) return;
        if (!other.TryGetComponent(out PlayerDamage playerDamage)) return;

        HandlePlayerContact(playerController, playerDamage);
    }

    protected virtual void HandlePlayerContact(PlayerController playerController, PlayerDamage playerDamage)
    {
        if (playerController.IsDashing)
        {
            Die();                                    // Rule 1: dash attack
        }
        else if (IsStomp(playerController))
        {
            playerController.Bounce();                // Rule 2: stomp from above
            Die();
        }
        else
        {
            playerDamage.TakeHit(contactDamage, transform.position);   // Rule 3: drone hits player
        }
    }

    protected bool IsStomp(PlayerController playerController)
    {
        return playerController.IsFalling && playerController.FeetHeight > transform.position.y;
    }

    public void Die()
    {
        if (isDead) return;
        isDead = true;
        Died?.Invoke(this);
        Destroy(gameObject);
    }
}