using System.Collections;
using Unity.Netcode;
using UnityEngine;

// Debug only: remove once the level is sorted.
public class UnspawnedFinder : MonoBehaviour
{
    private IEnumerator Start()
    {
        yield return new WaitForSeconds(3f);

        foreach (NetworkBehaviour nb in FindObjectsByType<NetworkBehaviour>(
                     FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if (nb.IsSpawned) continue;

            bool hasNetworkObject = nb.GetComponentInParent<NetworkObject>() != null;
            Debug.LogWarning($"[Unspawned] {nb.name} ({nb.GetType().Name}), has NetworkObject: {hasNetworkObject}", nb);
        }
    }

}