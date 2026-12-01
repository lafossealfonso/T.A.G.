using System;
using UnityEngine;
using Unity.Services.Core;
using Unity.Services.Authentication;

public class UGSBootstrap : MonoBehaviour
{
    [Tooltip("Gives each launched copy its own anonymous identity. Needed to test two builds on one PC. " +
             "Turn off if you want a player to keep the same identity between launches.")]
    [SerializeField] private bool separateProfilePerInstance = true;

    // The host/join buttons check this before doing anything.
    public static bool IsSignedIn
    {
        get
        {
            return UnityServices.State == ServicesInitializationState.Initialized
                && AuthenticationService.Instance.IsSignedIn;
        }
    }

    private async void Start()
    {
        try
        {
            if (UnityServices.State != ServicesInitializationState.Initialized)
            {
                InitializationOptions options = new InitializationOptions();

                // A "profile" is a separate saved sign-in. Without this, two builds on the
                // same PC read the same saved sign-in and show up as one player.
                if (separateProfilePerInstance)
                    options.SetProfile(Guid.NewGuid().ToString("N").Substring(0, 20));

                await UnityServices.InitializeAsync(options);
            }

            // Returning to the Menu after a game runs this script again; don't sign in twice.
            if (!AuthenticationService.Instance.IsSignedIn)
            {
                await AuthenticationService.Instance.SignInAnonymouslyAsync();
                Debug.Log("Signed In! Player ID: " + AuthenticationService.Instance.PlayerId);
            }
        }
        catch (Exception e)
        {
            Debug.LogException(e);
        }
    }
}