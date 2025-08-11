using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using Photon.Pun;
using Photon.Realtime;
using TMPro;

public class SpinningTopsGameManager : MonoBehaviourPunCallbacks
{
    [Header("UI")]
    public GameObject uI_InformPanelGameobject;
    public TextMeshProUGUI uI_InformText;
    public GameObject searchForGamesButtonGameobject;
    public GameObject adjust_Button;
    public GameObject raycastCenter_Image;

    [Header("Matchmaking")]
    [Tooltip("All players must use the same room name to meet.")]
    public string roomName = "arena";
    [Tooltip("Max players allowed in the room.")]
    public byte maxPlayers = 2;

    // optional: wire a quit button here if you have one in the scene
    public GameObject quitMatchButtonGameobject;

    // internal state
    private bool wantsQuickMatch;      // user pressed the button, but we must wait for Master
    private bool leavingRoomForMatch;  // we need to leave the current room before matching

    void Awake()
    {
        // Wire the Search button automatically
        if (searchForGamesButtonGameobject)
        {
            var btn = searchForGamesButtonGameobject.GetComponent<Button>();
            if (btn) btn.onClick.AddListener(QuickMatch);
        }

        // Wire Quit (optional)
        if (quitMatchButtonGameobject)
        {
            var quitBtn = quitMatchButtonGameobject.GetComponent<Button>();
            if (quitBtn) quitBtn.onClick.AddListener(OnQuitMatchButtonClicked);
        }
    }

    void Start()
    {
        if (uI_InformPanelGameobject) uI_InformPanelGameobject.SetActive(true);
        if (uI_InformText) uI_InformText.text = "";
    }

    // Called by button (wired in Awake)
    public void QuickMatch()
    {
        // UI feedback
        if (uI_InformPanelGameobject) uI_InformPanelGameobject.SetActive(true);

        // Already in a room? leave first then match on Master
        if (PhotonNetwork.InRoom)
        {
            leavingRoomForMatch = true;
            wantsQuickMatch = true;
            if (uI_InformText) uI_InformText.text = "Leaving current room…";
            Debug.Log("[Matchmaking] Leaving current room before matchmaking.");
            PhotonNetwork.LeaveRoom();
            return;
        }

        // Not connected? connect then match when ready
        if (!PhotonNetwork.IsConnected)
        {
            wantsQuickMatch = true;
            if (uI_InformText) uI_InformText.text = "Connecting… please wait.";
            Debug.Log("[Matchmaking] Not connected. Connecting using settings…");
            PhotonNetwork.ConnectUsingSettings();
            return;
        }

        // Connected but not on Master yet? wait for OnConnectedToMaster
        if (!PhotonNetwork.IsConnectedAndReady)
        {
            wantsQuickMatch = true;
            if (uI_InformText) uI_InformText.text = "Preparing matchmaking…";
            Debug.Log("[Matchmaking] Connected but not ready. Waiting for Master…");
            return;
        }

        // On Master and ready — start
        StartQuickMatch();
    }

    // Actual Join/Create call (only from Master)
    private void StartQuickMatch()
    {
        wantsQuickMatch = false; // we’re consuming this request

        if (searchForGamesButtonGameobject) searchForGamesButtonGameobject.SetActive(false);
        if (uI_InformText) uI_InformText.text = $"Joining room '{roomName}'…";

        var opts = new RoomOptions { MaxPlayers = maxPlayers, PublishUserId = true };
        Debug.Log($"[Matchmaking] JoinOrCreateRoom('{roomName}') on Master.");
        PhotonNetwork.JoinOrCreateRoom(roomName, opts, TypedLobby.Default);
    }

    public void OnQuitMatchButtonClicked()
    {
        if (PhotonNetwork.InRoom)
        {
            if (uI_InformText) uI_InformText.text = "Leaving room…";
            PhotonNetwork.LeaveRoom();
        }
        else
        {
            SceneLoader.Instance.LoadScene("Scene_Lobby");
        }
    }

    #region Photon Callbacks

    public override void OnConnectedToMaster()
    {
        Debug.Log("[Photon] OnConnectedToMaster");
        // If user pressed search earlier, we can safely start now
        if (wantsQuickMatch && !PhotonNetwork.InRoom)
        {
            StartQuickMatch();
        }
    }

    public override void OnPlayerEnteredRoom(Player newPlayer)
    {
        Debug.Log($"[Matchmaking] Player {newPlayer.NickName} joined. Total players: {PhotonNetwork.CurrentRoom.PlayerCount}");

        if (PhotonNetwork.CurrentRoom.PlayerCount > 1)
        {
            if (uI_InformText)
                uI_InformText.text = $"All players joined! Starting match...";

            StartCoroutine(DeactivateAfterSeconds(uI_InformPanelGameobject, 2f));

            // Optional: Start the game automatically here if needed
            // SceneLoader.Instance.LoadScene("Scene_Gameplay");
        }
    }

    public override void OnJoinedRoom()
    {
        leavingRoomForMatch = false;

        if (adjust_Button) adjust_Button.SetActive(false);
        if (raycastCenter_Image) raycastCenter_Image.SetActive(false);

        if (PhotonNetwork.CurrentRoom.PlayerCount <= 1)
        {
            if (uI_InformText) uI_InformText.text =
                $"Joined '{PhotonNetwork.CurrentRoom.Name}'. Waiting for other players…";
        }
        else
        {
            if (uI_InformText) uI_InformText.text = $"Joined '{PhotonNetwork.CurrentRoom.Name}'.";
            StartCoroutine(DeactivateAfterSeconds(uI_InformPanelGameobject, 2f));
        }

        Debug.Log($"[Matchmaking] Joined '{PhotonNetwork.CurrentRoom.Name}' | " +
                  $"Players: {PhotonNetwork.CurrentRoom.PlayerCount} | Region: {PhotonNetwork.CloudRegion}");
    }

    public override void OnJoinRoomFailed(short returnCode, string message)
    {
        Debug.LogError($"[Matchmaking] JoinRoom failed ({returnCode}): {message}");
        if (uI_InformText) uI_InformText.text = $"Join failed: {message}";
        if (searchForGamesButtonGameobject) searchForGamesButtonGameobject.SetActive(true);
    }

    public override void OnJoinRandomFailed(short returnCode, string message)
    {
        // If any old UI still calls JoinRandom… funnel into named room
        Debug.LogWarning($"[Matchmaking] Random join failed ({returnCode}): {message}. Fallback to '{roomName}'.");
        if (PhotonNetwork.IsConnectedAndReady) StartQuickMatch();
        else { wantsQuickMatch = true; }
    }

    public override void OnLeftRoom()
    {
        Debug.Log("[Matchmaking] OnLeftRoom");

        // After leaving a GameServer room, Photon will route you back to Master.
        // Wait for OnConnectedToMaster to actually join/create again.
        if (leavingRoomForMatch)
        {
            if (uI_InformText) uI_InformText.text = "Returning to lobby…";
            // do nothing; OnConnectedToMaster will fire and StartQuickMatch();
        }
        else
        {
            SceneLoader.Instance.LoadScene("Scene_Lobby");
        }
    }

    #endregion

    #region Helpers
    IEnumerator DeactivateAfterSeconds(GameObject go, float seconds)
    {
        if (!go) yield break;
        yield return new WaitForSeconds(seconds);
        go.SetActive(false);
    }
    #endregion
}
