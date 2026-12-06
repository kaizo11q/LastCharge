using UnityEngine;

/// <summary>
/// Makes the Rage aura light flicker like fire.
/// Perlin noise gives smooth random values, so the light breathes instead of blinking.
/// </summary>
[RequireComponent(typeof(Light))]
public class AuraPulse : MonoBehaviour
{
    [SerializeField] private float baseIntensity = 5f;
    [SerializeField] private float flicker = 2.5f;
    [SerializeField] private float speed = 8f;

    private Light auraLight;

    private void Awake()
    {
        auraLight = GetComponent<Light>();
    }

    private void Update()
    {
        // PerlinNoise returns 0..1, so (noise - 0.5) * 2 gives -1..1
        float noise = Mathf.PerlinNoise(Time.time * speed, 0f);
        auraLight.intensity = baseIntensity + (noise - 0.5f) * 2f * flicker;
    }
}
