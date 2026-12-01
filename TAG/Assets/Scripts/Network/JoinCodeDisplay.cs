using TMPro;
using Unity.Netcode;
using UnityEngine;

public class JoinCodeDisplay : MonoBehaviour
{
    [SerializeField] private TextMeshProUGUI codeText;

    private void Start()
    {
        bool hasManager = NetworkManager.Singleton != null;
        bool isHost = hasManager && NetworkManager.Singleton.IsHost;
        string code = NetworkTestUI.CurrentJoinCode;

        Debug.Log($"[JoinCode] hasManager={hasManager} isHost={isHost} code='{code}'");

        if (!isHost || string.IsNullOrEmpty(code))
        {
            gameObject.SetActive(false);
            return;
        }

        codeText.text = code;
    }

    // Wire this to a Copy button's OnClick.
    public void CopyToClipboard()
    {
        GUIUtility.systemCopyBuffer = NetworkTestUI.CurrentJoinCode;
    }
}