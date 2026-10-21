using System.Collections.Generic;
using UnityEngine;

[DisallowMultipleComponent]
public sealed class HouseDoorwayTrigger : MonoBehaviour
{
    private readonly HashSet<Collider2D> playerColliders = new HashSet<Collider2D>();
    private HouseDoorController door;

    private void Awake()
    {
        door = GetComponentInParent<HouseDoorController>();
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (other.GetComponentInParent<Player>() == null || !playerColliders.Add(other))
            return;

        door?.SetDoorwayPresence(other, true);
    }

    private void OnTriggerExit2D(Collider2D other)
    {
        if (!playerColliders.Remove(other))
            return;

        door?.SetDoorwayPresence(other, false);
    }

    private void OnDisable()
    {
        if (door != null)
        {
            foreach (Collider2D collider in playerColliders)
            {
                if (collider != null)
                    door.SetDoorwayPresence(collider, false);
            }
        }
        playerColliders.Clear();
    }
}
