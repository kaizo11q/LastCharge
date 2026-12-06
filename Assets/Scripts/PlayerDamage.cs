using System;
using System.Collections;
using UnityEngine;

[RequireComponent(typeof(PlayerController))]
[RequireComponent(typeof(BatterySystem))]
public class PlayerDamage : MonoBehaviour
{
    [SerializeField] private Transform visualRoot;
    [SerializeField] private float invincibleTime = 1f;
    [SerializeField] private float knockbackForce = 8f;
    [SerializeField] private float flashInterval = 0.1f;

    private PlayerController controller;
    private BatterySystem battery;
    private Renderer[] renderers;
    private bool isInvincible;

    public bool IsInvincible => isInvincible;

    public event Action OnHit;

    private void Awake()
    {
        controller = GetComponent<PlayerController>();
        battery = GetComponent<BatterySystem>();
        renderers = visualRoot.GetComponentsInChildren<Renderer>();
    }

    public bool TakeHit(float damage, Vector3 sourcePosition)
    {
        if (isInvincible) return false;

        battery.TakeDamage(damage);

        Vector3 away = transform.position - sourcePosition;
        away.y = 0f;
        controller.ApplyKnockback(away.normalized * knockbackForce);
        OnHit?.Invoke();

        StartCoroutine(InvincibilityRoutine());
        return true;
    }
    private IEnumerator InvincibilityRoutine()
    {
        isInvincible = true;

        float elapsed = 0f;
        bool visible = true;
        while (elapsed < invincibleTime)
        {
            visible = !visible;
            SetVisible(visible);
            yield return new WaitForSeconds(flashInterval);
            elapsed += flashInterval;
        }

        SetVisible(true);
        isInvincible = false;
    }

    private void SetVisible(bool visible)
    {
        foreach (Renderer r in renderers)
        {
            r.enabled = visible;
        }
    }
}