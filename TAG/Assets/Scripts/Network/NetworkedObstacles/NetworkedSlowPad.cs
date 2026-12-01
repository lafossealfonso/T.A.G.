using UnityEngine;

public class NetworkedSlowPad : MonoBehaviour
{
    private void OnTriggerEnter2D(Collider2D other)
    {
        if (!other.CompareTag("Player")) return;

        NetworkedPlayerMovement movement = other.GetComponentInParent<NetworkedPlayerMovement>();
        if (movement == null || !movement.IsOwner) return;
        movement.SlowPad();
    }
}
