using System.Collections;
using UnityEngine;

public class ExitGate : MonoBehaviour
{
    [SerializeField] private Transform door;
    [SerializeField] private float openDistance = 3.5f;
    [SerializeField] private float openDuration = 1.5f;

    private bool isOpen;

    public void Open()
    {
        if (isOpen) return;

        isOpen = true;
        Debug.Log("Exit gate is open!");
        StartCoroutine(SlideDoorDown());
    }

    private IEnumerator SlideDoorDown()
    {
        Vector3 start = door.localPosition;
        Vector3 end = start + Vector3.down * openDistance;
        float elapsed = 0f;

        while (elapsed < openDuration)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.SmoothStep(0f, 1f, elapsed / openDuration);
            door.localPosition = Vector3.Lerp(start, end, t);
            yield return null;   // wait for the next frame
        }

        door.localPosition = end;
    }

    private void OnTriggerStay(Collider other)
    {
        if (!isOpen || !other.CompareTag("Player")) return;

        GameManager.Instance.WinGame();
    }
}