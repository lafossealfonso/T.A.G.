using MoreMountains.Feedbacks;
using Unity.Netcode;
using UnityEngine;

public class NetworkedBoostPad : NetworkBehaviour
{
    [Tooltip("Impulse applied to anything that touches this pad. Set per pad / per level.")]
    public float forceAmount = 10f;
    [SerializeField] private MMF_Player boostFeedback;

    [Header("Network")]
    [Tooltip("Server ignores feedback requests faster than this, to stop spam.")]
    [SerializeField] private float feedbackCooldown = 0.1f;
    private float nextFeedbackTime;

    // Runs on EVERY machine, so each branch decides whether this machine should act.
    private void OnTriggerEnter2D(Collider2D other)
    {
        if (!IsSpawned) return;

        if (other.CompareTag("Player"))
        {
            NetworkedPlayerMovement player = other.GetComponentInParent<NetworkedPlayerMovement>();

            // Only the machine that owns this player boosts it.
            if (player == null || !player.IsOwner) return;

            player.Boost(forceAmount);       // instant, so it feels responsive
            RequestFeedbackServerRpc();      // ask the server to tell everyone
            return;
        }

        // Obstacles are server-authoritative: only the server pushes them.
        if (!IsServer) return;

        Rigidbody2D rb = other.attachedRigidbody;
        if (rb != null)
        {
            Vector2 moveDirection = rb.linearVelocity.normalized;
            rb.AddForce(moveDirection * forceAmount, ForceMode2D.Impulse);
        }
    }

    // RequireOwnership = false: the pad is owned by the server, but any
    // client's player may trigger it (same pattern as the bumper).
    [ServerRpc(RequireOwnership = false)]
    private void RequestFeedbackServerRpc()
    {
        if (Time.time < nextFeedbackTime) return;
        nextFeedbackTime = Time.time + feedbackCooldown;

        PlayFeedbackClientRpc();
    }

    [ClientRpc]
    private void PlayFeedbackClientRpc()
    {
        if (boostFeedback != null) boostFeedback.PlayFeedbacks();
    }
}