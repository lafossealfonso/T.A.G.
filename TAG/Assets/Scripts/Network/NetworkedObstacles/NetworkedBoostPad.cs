using MoreMountains.Feedbacks;
using UnityEngine;

public class NetworkedBoostPad : MonoBehaviour
{
    [SerializeField] private MMF_Player boostFeedback;

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (!other.CompareTag("Player")) return;

        // Runs on every machine for every player, so everyone sees/hears the pad.
        if (boostFeedback != null) boostFeedback.PlayFeedbacks();

        NetworkedPlayerMovement movement = other.GetComponentInParent<NetworkedPlayerMovement>();
        if (movement == null || !movement.IsOwner) return; // only the owner pushes
        movement.BoostPad();
    }
}
