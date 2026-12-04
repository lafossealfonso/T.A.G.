using MoreMountains.Feedbacks;
using Unity.Netcode;
using UnityEngine;

public class NetworkedBumperPad : NetworkBehaviour
{
    [Header("Bounce Settings")]
    [SerializeField] private float bumpKickAmount = 6f;
    [SerializeField] private float minimumExitSpeed = 8f;
    [SerializeField] private float maximumExitSpeed = 25f;
    [SerializeField] private float knockbackDuration = 0.2f;
    [SerializeField] private float debugLineLength = 0.2f;
    [SerializeField] private MMF_Player bumperPadFeedback;

    [Header("Network")]
    [Tooltip("Server ignores feedback requests faster than this, to stop spam.")]
    [SerializeField] private float feedbackCooldown = 0.1f;
    private float nextFeedbackTime;

    // Runs on EVERY machine, so each branch below decides whether
    // this machine is the one that should act.
    private void OnCollisionEnter2D(Collision2D collision)
    {
        if (!IsSpawned) return;

        Rigidbody2D rb = collision.rigidbody;
        if (rb == null) return;

        bool isPlayer = collision.gameObject.CompareTag("Player");
        bool isObstacle = collision.gameObject.CompareTag("Obstacle");
        if (!isPlayer && !isObstacle) return;

        NetworkedPlayerMovement player = null;

        if (isPlayer)
        {
            player = collision.gameObject.GetComponentInParent<NetworkedPlayerMovement>();
            // Only the machine that owns this player may bump it.
            if (player == null || !player.IsOwner) return;
        }
        else
        {
            // Obstacles are server-authoritative: only the server pushes them.
            if (!IsServer) return;
        }

        Vector2 normal = transform.up;

        Vector2 incomingVelocity = collision.relativeVelocity;
        if (incomingVelocity.sqrMagnitude < 0.01f) return;

        if (Vector2.Dot(incomingVelocity, normal) > 0f)
            incomingVelocity = -incomingVelocity;

        Vector2 reflectedDirection = Vector2.Reflect(incomingVelocity.normalized, normal);

        float rawExitSpeed = incomingVelocity.magnitude + bumpKickAmount;
        float exitSpeed = Mathf.Clamp(rawExitSpeed, minimumExitSpeed, maximumExitSpeed);
        Vector2 impulseForce = reflectedDirection * exitSpeed * rb.mass;

        if (player != null)
        {
            player.Bumped(impulseForce, knockbackDuration);
            RequestFeedbackServerRpc(); // ask the server to tell everyone
        }
        else
        {
            rb.linearVelocity = Vector2.zero;
            rb.AddForce(impulseForce, ForceMode2D.Impulse);
            PlayFeedbackClientRpc();    // we ARE the server, so call it directly
        }
    }

    // RequireOwnership = false: the pad is owned by the server, but any
    // client's player may bump it (same pattern as NetworkedStar).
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
        if (bumperPadFeedback != null) bumperPadFeedback.PlayFeedbacks();
    }

    private void OnDrawGizmos()
    {
        Gizmos.color = Color.cyan;
        Gizmos.DrawLine(transform.position, transform.position + (Vector3)(Vector2)transform.up * debugLineLength);
    }
}