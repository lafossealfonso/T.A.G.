using System.Collections;
using Unity.Netcode;
using UnityEngine;

public class NetworkedGate : NetworkBehaviour
{
    [Header("Gate References")]
    [SerializeField] private Transform leftGate;
    [SerializeField] private Transform rightGate;

    [Header("Positions")]
    [SerializeField] private Vector3 leftClosedPos;
    [SerializeField] private Vector3 leftOpenPos;
    [SerializeField] private Vector3 rightClosedPos;
    [SerializeField] private Vector3 rightOpenPos;

    [Header("Movement")]
    [SerializeField] private float openDuration = 1f;
    [SerializeField] private float closeDuration = 1f;
    [SerializeField] private AnimationCurve movementCurve = AnimationCurve.EaseInOut(0, 0, 1, 1);

    [Header("Timing")]
    [SerializeField] private bool useRandomWait = false;
    [SerializeField] private float waitTime = 2f;
    [SerializeField] private float minWaitTime = 1f;
    [SerializeField] private float maxWaitTime = 4f;

    // Only the server can write this; everyone can read it.
    public NetworkVariable<bool> isOpen = new NetworkVariable<bool>(
        false,
        NetworkVariableReadPermission.Everyone,
        NetworkVariableWritePermission.Server);

    private Coroutine moveRoutine;

    public override void OnNetworkSpawn()
    {
        isOpen.OnValueChanged += HandleOpenChanged;

        // Jump straight to the current state (matters for late joiners).
        SnapTo(isOpen.Value);

        if (IsServer) StartCoroutine(ServerGateLoop());
    }

    public override void OnNetworkDespawn()
    {
        isOpen.OnValueChanged -= HandleOpenChanged;
    }

    // Runs on every machine, host included, whenever the server changes isOpen.
    private void HandleOpenChanged(bool previous, bool open)
    {
        if (moveRoutine != null) StopCoroutine(moveRoutine);
        moveRoutine = StartCoroutine(MoveGates(open));
    }

    private void SnapTo(bool open)
    {
        leftGate.localPosition = open ? leftOpenPos : leftClosedPos;
        rightGate.localPosition = open ? rightOpenPos : rightClosedPos;
    }

    // Server only: the same open -> wait -> close -> wait loop as local Gate.
    private IEnumerator ServerGateLoop()
    {
        while (true)
        {
            isOpen.Value = true;
            yield return new WaitForSeconds(openDuration + GetWaitTime());

            isOpen.Value = false;
            yield return new WaitForSeconds(closeDuration + GetWaitTime());
        }
    }

    private IEnumerator MoveGates(bool open)
    {
        Vector3 leftStart = leftGate.localPosition;
        Vector3 rightStart = rightGate.localPosition;
        Vector3 leftEnd = open ? leftOpenPos : leftClosedPos;
        Vector3 rightEnd = open ? rightOpenPos : rightClosedPos;
        float duration = open ? openDuration : closeDuration;

        float time = 0f;
        while (time < duration)
        {
            time += Time.deltaTime;
            float curve = movementCurve.Evaluate(Mathf.Clamp01(time / duration));
            leftGate.localPosition = Vector3.Lerp(leftStart, leftEnd, curve);
            rightGate.localPosition = Vector3.Lerp(rightStart, rightEnd, curve);
            yield return null;
        }

        leftGate.localPosition = leftEnd;
        rightGate.localPosition = rightEnd;
        moveRoutine = null;
    }

    private float GetWaitTime()
    {
        return useRandomWait ? Random.Range(minWaitTime, maxWaitTime) : waitTime;
    }
}