using UnityEngine;

[RequireComponent(typeof(PlayerController))]
public class PlayerAnimation : MonoBehaviour
{
    [SerializeField] private Animator animator;
    [SerializeField] private float groundedGraceTime = 0.15f;

    private PlayerController player;
    private float airTime;

    // Turning names into numbers once is faster than using strings every frame
    private static readonly int SpeedHash = Animator.StringToHash("Speed");
    private static readonly int GroundedHash = Animator.StringToHash("IsGrounded");
    private static readonly int DashHash = Animator.StringToHash("Dash");

    private void Awake()
    {
        player = GetComponent<PlayerController>();
        if (animator == null)
        {
            animator = GetComponentInChildren<Animator>();
        }
    }

    private void OnEnable()
    {
        player.OnDashStarted += HandleDashStarted;
    }

    private void OnDisable()
    {
        player.OnDashStarted -= HandleDashStarted;
    }

    private void Update()
    {
        // Count how long we have been in the air
        airTime = player.IsGrounded ? 0f : airTime + Time.deltaTime;

        animator.SetFloat(SpeedHash, player.HorizontalSpeed, 0.1f, Time.deltaTime);
        animator.SetBool(GroundedHash, airTime < groundedGraceTime);
    }

    private void HandleDashStarted()
    {
        animator.SetTrigger(DashHash);
    }
}