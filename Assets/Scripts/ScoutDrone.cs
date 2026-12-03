using UnityEngine;

public class ScoutDrone : Drone
{
    [Header("Scout: Lunge")]
    [SerializeField] private float lungeRange = 3f;
    [SerializeField] private float lungeSpeed = 10f;
    [SerializeField] private float lungeDuration = 0.4f;
    [SerializeField] private float lungeCooldown = 2f;

    private float lungeTimer;
    private float cooldownTimer;

    protected override void UpdateChase()
    {
        base.UpdateChase();   // keep following the player like any drone

        if (cooldownTimer > 0f) cooldownTimer -= Time.deltaTime;

        // In the middle of a lunge: wait until it ends
        if (lungeTimer > 0f)
        {
            lungeTimer -= Time.deltaTime;
            if (lungeTimer <= 0f) agent.speed = chaseSpeed;
            return;
        }

        // Close enough and ready: lunge!
        float distance = Vector3.Distance(transform.position, player.position);
        if (distance < lungeRange && cooldownTimer <= 0f)
        {
            agent.speed = lungeSpeed;
            lungeTimer = lungeDuration;
            cooldownTimer = lungeCooldown;
        }
    }
}