using System;
using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Moves the player: camera-relative walking, jumping, gravity, dash and knockback.
/// </summary>
[RequireComponent(typeof(CharacterController))]
[RequireComponent(typeof(BatterySystem))]
public class PlayerController : MonoBehaviour
{
    [Header("Movement")]
    [SerializeField] private float moveSpeed = 5f;
    [SerializeField] private float rotationSpeed = 12f;

    [Header("Jump & Gravity")]
    [SerializeField] private float jumpHeight = 1.5f;
    [SerializeField] private float gravity = -20f;

    [Header("Dash")]
    [SerializeField] private float dashSpeed = 18f;
    [SerializeField] private float dashDuration = 0.2f;
    [SerializeField] private float dashCooldown = 1f;
    [SerializeField] private float dashCost = 10f;

    [Header("Knockback")]
    [SerializeField] private float knockbackDecay = 25f;

    private CharacterController controller;
    private BatterySystem battery;
    private Transform cameraTransform;

    private InputAction moveAction;
    private InputAction jumpAction;
    private InputAction dashAction;

    private Vector3 horizontalVelocity;
    private float verticalVelocity;
    private Vector3 knockbackVelocity;

    private bool isDashing;
    private float dashTimer;
    private float cooldownTimer;
    private Vector3 dashDirection;

    public event Action OnDashStarted;
    public event Action OnJumped;

    public bool IsDashing => isDashing;
    public bool IsGrounded => controller.isGrounded;
    public bool IsFalling => !controller.isGrounded && verticalVelocity < 0f;
    public float HorizontalSpeed => horizontalVelocity.magnitude;
    public float FeetHeight => transform.position.y + controller.center.y - controller.height / 2f;
    public float DashReadiness => dashCooldown <= 0f ? 1f : 1f - Mathf.Clamp01(cooldownTimer / dashCooldown);

    private void Awake()
    {
        controller = GetComponent<CharacterController>();
        battery = GetComponent<BatterySystem>();
        cameraTransform = Camera.main.transform;

        moveAction = InputSystem.actions.FindAction("Move");
        jumpAction = InputSystem.actions.FindAction("Jump");
        dashAction = InputSystem.actions.FindAction("Sprint");
    }

    private void Update()
    {
        // Paused or game over: ignore all input
        if (Time.timeScale == 0f) return;

        HandleDash();

        if (!isDashing)
        {
            HandleMovement();
        }

        HandleJumpAndGravity();
        MoveCharacter();
    }

    // ---------- Called by other scripts ----------

    public void Bounce(float height = 1.2f)
    {
        // Same formula as the jump: launch up to reach this height
        verticalVelocity = Mathf.Sqrt(height * -2f * gravity);
    }

    public void ApplyKnockback(Vector3 velocity)
    {
        knockbackVelocity = velocity;
    }

    /// <summary>Stops a dash early (used when a shield blocks it).</summary>
    public void CancelDash()
    {
        isDashing = false;
        horizontalVelocity = Vector3.zero;
    }

    /// <summary>Moves the player instantly (checkpoints, endless mode start).</summary>
    public void Teleport(Vector3 position, Quaternion rotation)
    {
        // The CharacterController overrides the position while it is enabled
        controller.enabled = false;
        transform.SetPositionAndRotation(position, rotation);
        controller.enabled = true;

        horizontalVelocity = Vector3.zero;
        verticalVelocity = 0f;
        knockbackVelocity = Vector3.zero;
        isDashing = false;
    }

    // ---------- Movement ----------

    private void HandleMovement()
    {
        Vector2 input = moveAction.ReadValue<Vector2>();

        // Flatten the camera axes so looking down does not slow us down
        Vector3 camForward = cameraTransform.forward;
        Vector3 camRight = cameraTransform.right;
        camForward.y = 0f;
        camRight.y = 0f;
        camForward.Normalize();
        camRight.Normalize();

        Vector3 direction = camForward * input.y + camRight * input.x;
        direction = Vector3.ClampMagnitude(direction, 1f);

        // Turn smoothly towards the movement direction
        if (direction.sqrMagnitude > 0.01f)
        {
            Quaternion targetRotation = Quaternion.LookRotation(direction);
            transform.rotation = Quaternion.Slerp(transform.rotation, targetRotation, rotationSpeed * Time.deltaTime);
        }

        horizontalVelocity = direction * moveSpeed;
    }

    private void HandleDash()
    {
        if (cooldownTimer > 0f)
        {
            cooldownTimer -= Time.deltaTime;
        }

        // While dashing: keep pushing, then stop when time is up
        if (isDashing)
        {
            dashTimer -= Time.deltaTime;
            horizontalVelocity = dashDirection * dashSpeed;

            if (dashTimer <= 0f)
            {
                isDashing = false;
            }
            return;
        }

        // Short-circuit: TryUse only spends battery if the first two checks pass
        if (dashAction.WasPressedThisFrame() && cooldownTimer <= 0f && battery.TryUse(dashCost))
        {
            StartDash();
        }
    }

    private void StartDash()
    {
        isDashing = true;
        dashTimer = dashDuration;
        cooldownTimer = dashCooldown;

        // Dash where we are moving, or forward if standing still
        dashDirection = horizontalVelocity.sqrMagnitude > 0.01f
            ? horizontalVelocity.normalized
            : transform.forward;

        horizontalVelocity = dashDirection * dashSpeed;
        OnDashStarted?.Invoke();
    }

    private void HandleJumpAndGravity()
    {
        // Keep the player pressed to the ground
        if (controller.isGrounded && verticalVelocity < 0f)
        {
            verticalVelocity = -2f;
        }

        // v = sqrt(-2 * g * h)
        if (controller.isGrounded && jumpAction.WasPressedThisFrame())
        {
            verticalVelocity = Mathf.Sqrt(jumpHeight * -2f * gravity);
            OnJumped?.Invoke();
        }

        verticalVelocity += gravity * Time.deltaTime;
    }

    private void MoveCharacter()
    {
        // One Move call per frame keeps isGrounded reliable
        Vector3 velocity = horizontalVelocity + knockbackVelocity;
        velocity.y = verticalVelocity;
        controller.Move(velocity * Time.deltaTime);

        // The push fades out quickly
        knockbackVelocity = Vector3.MoveTowards(knockbackVelocity, Vector3.zero, knockbackDecay * Time.deltaTime);
    }
}
