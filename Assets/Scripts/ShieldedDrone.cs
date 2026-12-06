using System;
using UnityEngine;

/// <summary>
/// A slower, tougher drone protected by an energy shield.
/// The shield blocks the first dash and breaks; after that it is a normal drone.
/// A stomp from above or Rage destroys it right away.
/// </summary>
public class ShieldedDrone : Drone
{
    [Header("Shielded: Shield")]
    [SerializeField] private GameObject shieldVisual;
    [SerializeField] private float shieldPushForce = 12f;

    public static event Action<ShieldedDrone> AnyShieldBroken;

    private bool shieldUp = true;

    protected override void HandlePlayerContact(PlayerController playerController, PlayerDamage playerDamage)
    {
        // The shield only stops dashes; stomps still go through base rules
        if (shieldUp && playerController.IsDashing)
        {
            BreakShield(playerController);
            return;
        }

        base.HandlePlayerContact(playerController, playerDamage);
    }

    private void BreakShield(PlayerController playerController)
    {
        shieldUp = false;
        if (shieldVisual != null) shieldVisual.SetActive(false);
        AnyShieldBroken?.Invoke(this);

        // The shield stops the dash and throws the robot back
        Vector3 away = playerController.transform.position - transform.position;
        away.y = 0f;
        playerController.CancelDash();
        playerController.ApplyKnockback(away.normalized * shieldPushForce);

        StartRetreat();
    }
}
