using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using Photon.Pun;
using Photon.Realtime;   // <- needed for RoomOptions, TypedLobby
using UnityEngine.SceneManagement;

public class LobbyManager : MonoBehaviourPunCallbacks
{
    [Header("Login UI")]
    public InputField playerNameInputField;
    public GameObject uI_LoginGameobject;

    [Header("Lobby UI")]
    public GameObject uI_LobbyGameobject;
    public GameObject uI_3DGameobject;

    [Header("Connection Status UI")]
    public GameObject uI_ConnectionStatusGameobject;
    public Text connectionStatusText;
    public bool showConnectionStatus = false;

    [Header("Matchmaking")]
    [Tooltip("All players must use the same RoomName to meet.")]
    public string roomName = "arena";
    [Tooltip("Force everyone to the same region to avoid splitting players.")]
    public string fixedRegion = "eu";
    [Tooltip("Keep identical across builds to avoid version split.")]
    public string gameVersion = "1.0.0";
    [Tooltip("Max players allowed in a room.")]
    public byte maxPlayers = 4;

    #region UNITY Methods
    void Start()
    {
        // Make scene loads network-synchronized
        PhotonNetwork.AutomaticallySyncScene = true;

        // UI state depending on connection
        if (PhotonNetwork.IsConnected)
        {
            uI_LobbyGameobject.SetActive(true);
            uI_3DGameobject.SetActive(true);
            uI_ConnectionStatusGameobject.SetActive(false);
            uI_LoginGameobject.SetActive(false);
        }
        else
        {
            uI_LobbyGameobject.SetActive(false);
            uI_3DGameobject.SetActive(false);
            uI_ConnectionStatusGameobject.SetActive(false);
            uI_LoginGameobject.SetActive(true);
        }
    }

    void Update()
    {
        if (showConnectionStatus && connectionStatusText != null)
        {
            connectionStatusText.text = "Connection Status: " + PhotonNetwork.NetworkClientState;
        }
    }
    #endregion

    #region UI Callback Methods
    public void OnEnterGameButtonClicked()
    {
        string playerName = playerNameInputField != null ? playerNameInputField.text : "";

        if (!string.IsNullOrEmpty(playerName))
        {
            // Switch to status screen while we connect
            uI_LobbyGameobject.SetActive(false);
            uI_3DGameobject.SetActive(false);
            uI_LoginGameobject.SetActive(false);

            showConnectionStatus = true;
            uI_ConnectionStatusGameobject.SetActive(true);

            PhotonNetwork.LocalPlayer.NickName = playerName;

            if (!PhotonNetwork.IsConnected)
            {
                // Ensure both devices share the same region + version
                PhotonNetwork.GameVersion = gameVersion;

                var app = PhotonNetwork.PhotonServerSettings.AppSettings;
                app.UseNameServer = true;
                app.FixedRegion = string.IsNullOrEmpty(fixedRegion) ? null : fixedRegion; // e.g., "eu", "us", "asia"

                PhotonNetwork.ConnectUsingSettings();
            }
        }
        else
        {
            Debug.Log("Player name is invalid or empty!");
        }
    }

    // Starts a quick match: join/create the SAME named room, then load the scene (network-synced)
    public void OnQuickMatchButtonClicked()
    {
        if (!PhotonNetwork.IsConnectedAndReady)
        {
            Debug.LogWarning("Not connected yet. Please wait until connected to Master.");
            showConnectionStatus = true;
            uI_ConnectionStatusGameobject.SetActive(true);
            return;
        }

        // Show status while we join a room
        if (connectionStatusText != null)
            connectionStatusText.text = "Joining room: " + roomName + "...";
        showConnectionStatus = true;
        uI_ConnectionStatusGameobject.SetActive(true);

        var opts = new RoomOptions
        {
            MaxPlayers = maxPlayers,
            PublishUserId = true
        };

        PhotonNetwork.JoinOrCreateRoom(roomName, opts, TypedLobby.Default);
    }
    #endregion

    #region PHOTON Callback Methods
    public override void OnConnected()
    {
        Debug.Log("We connected to Internet");
    }

    public override void OnConnectedToMaster()
    {
        Debug.Log(PhotonNetwork.LocalPlayer.NickName + " is connected to Photon Server");

        uI_LobbyGameobject.SetActive(true);
        uI_3DGameobject.SetActive(true);

        uI_LoginGameobject.SetActive(false);
        uI_ConnectionStatusGameobject.SetActive(false);
        showConnectionStatus = false;
    }

    public override void OnJoinedRoom()
    {
        Debug.Log($"Joined room '{roomName}' | Region: {PhotonNetwork.CloudRegion} | Version: {PhotonNetwork.GameVersion}");

        // IMPORTANT: Use PhotonNetwork.LoadLevel so both clients load the same scene together
        PhotonNetwork.LoadLevel("Scene_PlayerSelection");
    }

    public override void OnJoinRoomFailed(short returnCode, string message)
    {
        Debug.LogError($"Join failed ({returnCode}): {message}");
        if (connectionStatusText != null)
            connectionStatusText.text = $"Join failed: {message}";
    }

    public override void OnDisconnected(DisconnectCause cause)
    {
        Debug.LogWarning("Disconnected: " + cause);
        if (connectionStatusText != null)
            connectionStatusText.text = "Disconnected: " + cause;

        // Return to login UI
        uI_LoginGameobject.SetActive(true);
        uI_LobbyGameobject.SetActive(false);
        uI_3DGameobject.SetActive(false);
        uI_ConnectionStatusGameobject.SetActive(true);
        showConnectionStatus = true;
    }
    #endregion
}
