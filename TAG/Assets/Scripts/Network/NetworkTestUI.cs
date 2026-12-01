using System;
using TMPro;
using Unity.Netcode;
using Unity.Netcode.Transports.UTP;
using Unity.Networking.Transport.Relay;
using Unity.Services.Relay;
using Unity.Services.Relay.Models;
using UnityEngine;
using UnityEngine.SceneManagement;

public class NetworkTestUI : MonoBehaviour
{
    // Static so it survives the scene change and the lobby can still show it.
    public static string CurrentJoinCode { get; private set; } = "";

    [SerializeField] private UnityTransport transport;
    [SerializeField] private TMP_InputField joinCodeInputField;
    [SerializeField] private TextMeshProUGUI joinCodeDisplay;
    [SerializeField] private TextMeshProUGUI statusText;

    [Header("Hosting")]
    [Tooltip("Exact name of the online game scene (must be in Build Settings).")]
    [SerializeField] private string onlineGameScene = "OnlineGame";
    [Tooltip("Clients besides the host. 3 = a 4 player game.")]
    [SerializeField] private int maxClients = 3;

    private bool busy;

    private void Awake()
    {
        DontDestroyOnLoad(gameObject);
    }

    private void OnDestroy()
    {
        UnhookJoinCallbacks();
    }

    // --- Host --------------------------------------------------------------

    public void OnHostButtonPressed()
    {
        HostGame(onlineGameScene);
    }

    public async void HostGame(string sceneName)
    {
        if (busy) return;
        if (!UGSBootstrap.IsSignedIn)
        {
            SetStatus("Still connecting to online services. Try again in a moment.");
            return;
        }

        busy = true;
        SetStatus("Creating game...");

        try
        {
            Allocation allocation = await RelayService.Instance.CreateAllocationAsync(maxConnections: maxClients);
            string joinCode = await RelayService.Instance.GetJoinCodeAsync(allocation.AllocationId);

            transport.SetRelayServerData(AllocationUtils.ToRelayServerData(allocation, "dtls"));

            if (!NetworkManager.Singleton.StartHost())
            {
                SetStatus("Couldn't start the host.");
                return;
            }

            // The lobby's JoinCodeDisplay reads this after the scene change.
            CurrentJoinCode = joinCode;
            if (joinCodeDisplay != null) joinCodeDisplay.text = joinCode;
            Debug.Log("Join code: " + joinCode);

            if (NetworkManager.Singleton.SceneManager == null)
            {
                Debug.LogError("NetworkManager has 'Enable Scene Management' turned off.");
                return;
            }

            SceneEventProgressStatus result =
                NetworkManager.Singleton.SceneManager.LoadScene(sceneName, LoadSceneMode.Single);

            if (result != SceneEventProgressStatus.Started)
                Debug.LogError("Couldn't load '" + sceneName + "': " + result +
                               ". Is it in Build Settings and spelled exactly right?");
        }
        catch (Exception e)
        {
            Debug.LogException(e);
            SetStatus("Couldn't create a game. Check your connection.");
        }
        finally
        {
            busy = false;
        }
    }

    // --- Join --------------------------------------------------------------

    public void OnJoinButtonPressed()
    {
        // Relay codes are uppercase, so forgive lowercase and stray spaces.
        string code = joinCodeInputField.text.Trim().ToUpperInvariant();
        OnClientButtonPressed(code);
    }

    public async void OnClientButtonPressed(string joinCode)
    {
        if (busy) return;

        if (string.IsNullOrEmpty(joinCode))
        {
            SetStatus("Enter a join code first.");
            return;
        }

        if (!UGSBootstrap.IsSignedIn)
        {
            SetStatus("Still connecting to online services. Try again in a moment.");
            return;
        }

        busy = true; // stays true until we know whether the connection worked
        CurrentJoinCode = "";
        SetStatus("Joining...");

        try
        {
            JoinAllocation joinAllocation = await RelayService.Instance.JoinAllocationAsync(joinCode);

            transport.SetRelayServerData(AllocationUtils.ToRelayServerData(joinAllocation, "dtls"));

            NetworkManager.Singleton.OnClientConnectedCallback += HandleJoined;
            NetworkManager.Singleton.OnClientDisconnectCallback += HandleJoinFailed;

            if (!NetworkManager.Singleton.StartClient())
            {
                EndJoinAttempt();
                SetStatus("Couldn't start the client.");
            }
        }
        catch (RelayServiceException e)
        {
            Debug.LogException(e);
            EndJoinAttempt();
            SetStatus("That code didn't work. Check it and try again.");
        }
        catch (Exception e)
        {
            Debug.LogException(e);
            EndJoinAttempt();
            SetStatus("Couldn't join. Check your connection.");
        }
    }

    private void HandleJoined(ulong clientId)
    {
        // This callback can also fire for other players joining, so only react to ourselves.
        if (clientId != NetworkManager.Singleton.LocalClientId) return;

        EndJoinAttempt();
        SetStatus("Connected! Loading game...");
    }

    private void HandleJoinFailed(ulong clientId)
    {
        EndJoinAttempt();
        SetStatus("Couldn't connect to that game.");

        if (NetworkManager.Singleton != null && NetworkManager.Singleton.IsListening)
            NetworkManager.Singleton.Shutdown();
    }

    private void EndJoinAttempt()
    {
        UnhookJoinCallbacks();
        busy = false;
    }

    private void UnhookJoinCallbacks()
    {
        if (NetworkManager.Singleton == null) return;
        NetworkManager.Singleton.OnClientConnectedCallback -= HandleJoined;
        NetworkManager.Singleton.OnClientDisconnectCallback -= HandleJoinFailed;
    }

    // The menu canvas is destroyed once the scene changes, so always null check.
    private void SetStatus(string message)
    {
        Debug.Log("[Network] " + message);
        if (statusText != null) statusText.text = message;
    }
}