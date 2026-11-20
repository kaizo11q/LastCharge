using UnityEngine;

public class EnergyCore : MonoBehaviour
{
    [SerializeField] private float rechargeAmount = 25f;

    [Header("Idle Animation")]
    [SerializeField] private float rotateSpeed = 90f;
    [SerializeField] private float bobHeight = 0.25f;
    [SerializeField] private float bobSpeed = 2f;

    private Vector3 startPosition;

    private void Start()
    {
        startPosition = transform.position;
    }

    private void Update()
    {
        // Spin around the vertical axis
        transform.Rotate(0f, rotateSpeed * Time.deltaTime, 0f, Space.World);

        // Float up and down smoothly
        float offset = Mathf.Sin(Time.time * bobSpeed) * bobHeight;
        transform.position = startPosition + Vector3.up * offset;
    }

    private void OnTriggerEnter(Collider other)
    {
        Debug.Log("Core touched: " + gameObject.name, gameObject);   // CHANGED

        if (!other.CompareTag("Player")) return;

        if (other.TryGetComponent(out BatterySystem battery))
        {
            battery.Recharge(rechargeAmount);
        }
        Debug.Log("Destroying: " + gameObject.name, gameObject);     // NEW

        Destroy(gameObject);
    }
}