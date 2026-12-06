using UnityEngine;
using UnityEngine.InputSystem;
using System;

[RequireComponent(typeof(CharacterController))]

[RequireComponent(typeof(BatterySystem))]                // NEW

public class PlayerController : MonoBehaviour
{
    [Header("Movement")]
    [SerializeField] private float moveSpeed = 5f;
    [SerializeField] private float rotationSpeed = 12f;

    [Header("Jump & Gravity")]
    [SerializeField] private float jumpHeight = 1.5f;
    [SerializeField] private float gravity = -20f;

    [Header("Dash")]                                              // NEW
    [SerializeField] private float dashSpeed = 18f;               // NEW
    [SerializeField] private float dashDuration = 0.2f;           // NEW
    [SerializeField] private float dashCooldown = 1f;
    [SerializeField] private float dashCost = 10f;            // NEW// NEW

    private CharacterController controller;
    private InputAction moveAction;
    private InputAction jumpAction;
    private InputAction dashAction;
    private BatterySystem battery;                            // NEW// NEW
    private Transform cameraTransform;

    private Vector3 horizontalVelocity;
    private float verticalVelocity;

    private bool isDashing;                                       // NEW
    private float dashTimer;                                      // NEW
    private float cooldownTimer;                                  // NEW
    private Vector3 dashDirection;                                // NEW
    [Header("Knockback")]
    [SerializeField] private float knockbackDecay = 25f;
    private Vector3 knockbackVelocity;
    public bool IsDashing => isDashing;
    public float HorizontalSpeed => horizontalVelocity.magnitude;
    public bool IsGrounded => controller.isGrounded;
    public event Action OnDashStarted;// NEW
    public bool IsFalling => !controller.isGrounded && verticalVelocity < 0f;
    public float FeetHeight => transform.position.y + controller.center.y - controller.height / 2f;
    public float DashReadiness => dashCooldown <= 0f ? 1f : 1f - Mathf.Clamp01(cooldownTimer / dashCooldown);
    private void Awake()
    {
        controller = GetComponent<CharacterController>();
        battery = GetComponent<BatterySystem>();                  // NEW
        moveAction = InputSystem.actions.FindAction("Move");
        jumpAction = InputSystem.actions.FindAction("Jump");
        dashAction = InputSystem.actions.FindAction("Sprint");    // NEW
        cameraTransform = Camera.main.transform;
    }

    private void Start()
    {
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
    }

    private void Update()
    {
        HandleDash();                                             // NEW

        if (!isDashing)                                           // NEW
        {
            HandleMovement();
        }

        HandleJumpAndGravity();
        MoveCharacter();
    }
    public void Bounce(float height = 1.2f)
    {
        // Same jump formula: launch up to reach this height
        verticalVelocity = Mathf.Sqrt(height * -2f * gravity);
    }

    public void ApplyKnockback(Vector3 velocity)
    {
        knockbackVelocity = velocity;
    }

    private void HandleMovement()
    {
        Vector2 input = moveAction.ReadValue<Vector2>();

        Vector3 camForward = cameraTransform.forward;
        Vector3 camRight = cameraTransform.right;
        camForward.y = 0f;
        camRight.y = 0f;
        camForward.Normalize();
        camRight.Normalize();

        Vector3 direction = camForward * input.y + camRight * input.x;
        direction = Vector3.ClampMagnitude(direction, 1f);

        if (direction.sqrMagnitude > 0.01f)
        {
            Quaternion targetRotation = Quaternion.LookRotation(direction);
            transform.rotation = Quaternion.Slerp(
                transform.rotation,
                targetRotation,
                rotationSpeed * Time.deltaTime);
        }

        horizontalVelocity = direction * moveSpeed;
    }

    private void HandleDash()                                     // NEW
    {
        // Count the cooldown down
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

        // Not dashing: start one if the button is pressed and cooldown is over
        if (dashAction.WasPressedThisFrame() && cooldownTimer <= 0f && battery.TryUse(dashCost))
        {
            StartDash();
        }
    }

    private void StartDash()                                      // NEW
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
        if (controller.isGrounded && verticalVelocity < 0f)
        {
            verticalVelocity = -2f;
        }

        if (controller.isGrounded && jumpAction.WasPressedThisFrame())
        {
            verticalVelocity = Mathf.Sqrt(jumpHeight * -2f * gravity);
        }

        verticalVelocity += gravity * Time.deltaTime;
    }

    private void MoveCharacter()
    {
        Vector3 velocity = horizontalVelocity + knockbackVelocity;
        velocity.y = verticalVelocity;
        controller.Move(velocity * Time.deltaTime);

        // The push fades out quickly
        knockbackVelocity = Vector3.MoveTowards(knockbackVelocity, Vector3.zero, knockbackDecay * Time.deltaTime);
    }
}