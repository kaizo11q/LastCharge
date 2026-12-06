using UnityEngine;
using UnityEngine.Rendering;

/// <summary>
/// In tight rooms the camera can be pushed very close to the robot.
/// When that happens we hide the robot (its shadow stays), so the player
/// can always see where they are going.
/// </summary>
public class PlayerCameraFade : MonoBehaviour
{
    [SerializeField] private Transform visualRoot;
    [SerializeField] private float hideDistance = 1.1f;
    [SerializeField] private float chestHeight = 0.6f;

    private Renderer[] renderers;
    private Transform cameraTransform;
    private bool isHidden;

    private void Awake()
    {
        renderers = visualRoot.GetComponentsInChildren<Renderer>();
        cameraTransform = Camera.main.transform;
    }

    private void LateUpdate()
    {
        Vector3 chest = visualRoot.position + Vector3.up * chestHeight;
        bool shouldHide = Vector3.Distance(cameraTransform.position, chest) < hideDistance;

        // Only touch the renderers when the state actually changes
        if (shouldHide == isHidden) return;
        isHidden = shouldHide;

        foreach (Renderer r in renderers)
        {
            r.shadowCastingMode = isHidden ? ShadowCastingMode.ShadowsOnly : ShadowCastingMode.On;
        }
    }
}
