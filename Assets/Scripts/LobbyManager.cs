using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using TMPro;
using Photon.Pun;
using Photon.Realtime;

public class LobbyManager : MonoBehaviourPunCallbacks
{
    public TMP_InputField nicknameInput;
    public TMP_InputField roomNameInput;

    public GameObject menuPanel;
    public GameObject lobbyBrowserPanel;
    public GameObject browserContent;
    public GameObject roomContent;

    public Transform roomListContent;
    public GameObject roomItemPrefab;

    public TextMeshProUGUI roomTitleText;
    public TextMeshProUGUI playerCountText;
    public Button startGameButton;

    private bool localReady = false;
    private bool matchStarting = false;

    private void Start()
    {
        PhotonNetwork.AutomaticallySyncScene = false;

        if (nicknameInput != null && nicknameInput.text == "Enter your name...")
        {
            nicknameInput.text = "";
        }

        if (PhotonNetwork.InRoom)
        {
            ShowRoomPanel();
        }
        else if (!PhotonNetwork.IsConnected)
        {
            PhotonNetwork.ConnectUsingSettings();
        }
        else if (!PhotonNetwork.InLobby)
        {
            PhotonNetwork.JoinLobby();
        }
    }

    public override void OnConnectedToMaster()
    {
        PhotonNetwork.JoinLobby();
    }

    public override void OnDisconnected(DisconnectCause cause)
    {
        PhotonNetwork.ConnectUsingSettings();
    }

    public void OnClickQuickPlay()
    {
        SetNickname();
        PhotonNetwork.JoinRandomRoom();
    }

    public override void OnJoinRandomFailed(short returnCode, string message)
    {
        string roomName = "Room" + Random.Range(100, 999);
        RoomOptions options = new RoomOptions();
        options.MaxPlayers = 4;
        PhotonNetwork.CreateRoom(roomName, options);
    }

    public void OnClickCreateRoom()
    {
        SetNickname();

        string roomName = roomNameInput.text;
        if (roomName == "")
        {
            roomName = "Room" + Random.Range(100, 999);
        }

        RoomOptions options = new RoomOptions();
        options.MaxPlayers = 4;
        PhotonNetwork.CreateRoom(roomName, options);
    }

    public override void OnRoomListUpdate(List<RoomInfo> roomList)
    {
        foreach (Transform child in roomListContent)
        {
            Destroy(child.gameObject);
        }

        for (int i = 0; i < roomList.Count; i++)
        {
            if (roomList[i].RemovedFromList || !roomList[i].IsOpen)
            {
                continue;
            }

            GameObject item = Instantiate(roomItemPrefab, roomListContent);
            item.GetComponentInChildren<TextMeshProUGUI>().text = roomList[i].Name + " (" + roomList[i].PlayerCount + "/" + roomList[i].MaxPlayers + ")";

            string roomName = roomList[i].Name;
            item.GetComponent<Button>().onClick.AddListener(() => JoinRoom(roomName));
        }
    }

    public void JoinRoom(string roomName)
    {
        SetNickname();
        PhotonNetwork.JoinRoom(roomName);
    }

    public override void OnJoinedRoom()
    {
        ShowRoomPanel();
    }

    private void ShowRoomPanel()
    {
        lobbyBrowserPanel.SetActive(true);
        browserContent.SetActive(false);
        roomContent.SetActive(true);

        localReady = false;
        matchStarting = false;

        ExitGames.Client.Photon.Hashtable props = new ExitGames.Client.Photon.Hashtable();
        props["inLobby"] = true;
        props["isReady"] = false;
        PhotonNetwork.LocalPlayer.SetCustomProperties(props);

        roomTitleText.text = "\"" + PhotonNetwork.CurrentRoom.Name + "\"";

        if (startGameButton != null)
        {
            startGameButton.gameObject.SetActive(true);
        }

        UpdateRoomState();
    }

    private bool IsPlayerInLobby(Player p)
    {
        if (p.IsLocal)
        {
            return true;
        }
        return p.CustomProperties.ContainsKey("inLobby") && (bool)p.CustomProperties["inLobby"];
    }

    private bool IsPlayerReady(Player p)
    {
        return p.CustomProperties.ContainsKey("isReady") && (bool)p.CustomProperties["isReady"];
    }

    private void UpdateRoomState()
    {
        if (PhotonNetwork.CurrentRoom == null || matchStarting)
        {
            return;
        }

        int inLobbyCount = 0;
        int readyCount = 0;
        Player[] players = PhotonNetwork.PlayerList;

        for (int i = 0; i < players.Length; i++)
        {
            if (IsPlayerInLobby(players[i]))
            {
                inLobbyCount++;
                if (IsPlayerReady(players[i]))
                {
                    readyCount++;
                }
            }
        }

        playerCountText.text = inLobbyCount + " / " + PhotonNetwork.CurrentRoom.MaxPlayers;

        if (startGameButton != null)
        {
            TextMeshProUGUI btnText = startGameButton.GetComponentInChildren<TextMeshProUGUI>();
            if (btnText != null)
            {
                if (localReady)
                {
                    btnText.text = "READY (" + readyCount + "/" + inLobbyCount + ")";
                }
                else
                {
                    btnText.text = "VOTE START (" + readyCount + "/" + inLobbyCount + ")";
                }
            }
        }

        bool fullRoom = inLobbyCount >= PhotonNetwork.CurrentRoom.MaxPlayers;
        bool allVoted = inLobbyCount >= 2 && readyCount == inLobbyCount;

        if (fullRoom || allVoted)
        {
            StartMatch(players);
        }
    }

    private void StartMatch(Player[] players)
    {
        matchStarting = true;

        Player master = PhotonNetwork.MasterClient;
        if (master == null || !IsPlayerInLobby(master))
        {
            Player firstInLobby = null;
            for (int i = 0; i < players.Length; i++)
            {
                if (IsPlayerInLobby(players[i]))
                {
                    if (firstInLobby == null || players[i].ActorNumber < firstInLobby.ActorNumber)
                    {
                        firstInLobby = players[i];
                    }
                }
            }

            if (firstInLobby != null && firstInLobby.IsLocal)
            {
                PhotonNetwork.SetMasterClient(PhotonNetwork.LocalPlayer);
            }
        }

        if (PhotonNetwork.IsMasterClient)
        {
            PhotonNetwork.CurrentRoom.IsOpen = false;
            PhotonNetwork.RemoveBufferedRPCs();
        }

        SceneManager.LoadScene("GameScene");
    }

    public override void OnPlayerEnteredRoom(Player newPlayer)
    {
        UpdateRoomState();
    }

    public override void OnPlayerLeftRoom(Player otherPlayer)
    {
        UpdateRoomState();
    }

    public override void OnPlayerPropertiesUpdate(Player targetPlayer, ExitGames.Client.Photon.Hashtable changedProps)
    {
        if (changedProps.ContainsKey("inLobby") || changedProps.ContainsKey("isReady"))
        {
            UpdateRoomState();
        }
    }

    public void OnClickLeaveRoom()
    {
        PhotonNetwork.LeaveRoom();
    }

    public override void OnLeftRoom()
    {
        localReady = false;
        matchStarting = false;
        roomContent.SetActive(false);
        browserContent.SetActive(true);
    }

    public void OnClickStartGame()
    {
        if (matchStarting)
        {
            return;
        }

        localReady = !localReady;

        ExitGames.Client.Photon.Hashtable props = new ExitGames.Client.Photon.Hashtable();
        props["isReady"] = localReady;
        PhotonNetwork.LocalPlayer.SetCustomProperties(props);
    }

    private void SetNickname()
    {
        string nick = nicknameInput.text.Trim().Replace("\u200B", "");
        if (nick == "" || nick == "Enter your name...")
        {
            nick = "Player" + Random.Range(100, 999);
        }
        PhotonNetwork.NickName = nick;
    }
}
