using System.Collections;
using ModularSciFiPack;
using UnityEngine;

[RequireComponent(typeof(SimpleAutoDoor))]
public class DoorLock : MonoBehaviour
{
    [SerializeField] private bool startLocked;

    private SimpleAutoDoor door;

    public bool IsLocked { get; private set; }

    private void Awake()
    {
        door = GetComponent<SimpleAutoDoor>();
        if (startLocked) Lock();
    }

    public void Lock()
    {
        IsLocked = true;
        door.enabled = false;          // stop the door from reacting to the player
        StopAllCoroutines();
        StartCoroutine(CloseSmoothly());
    }

    public void Unlock()
    {
        IsLocked = false;
        StopAllCoroutines();
        door.enabled = true;           // the door works normally again
    }

    private IEnumerator CloseSmoothly()
    {
        while (door.OpenAmount > 0f)
        {
            float next = Mathf.MoveTowards(door.OpenAmount, 0f, Time.deltaTime / door.openTime);
            door.SetOpen(next);
            yield return null;
        }
    }
}