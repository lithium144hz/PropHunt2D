using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using TMPro;
using Photon.Pun;
using Unity.Cinemachine;

public class GameManager : MonoBehaviourPunCallbacks
{
    public static Transform SpectateTarget;

    public GameObject rolePanel;
    public TextMeshProUGUI roleText;

    public GameObject topBar;
    public TextMeshProUGUI timerText;
    public TextMeshProUGUI phaseText;

    public GameObject gameOverPanel;
    public TextMeshProUGUI winnerText;

    public GameObject aimJoystick;
    public GameObject moveJoystick;

    public GameObject caughtPanel;
    public GameObject spectatorPanel;
    public TextMeshProUGUI spectatorNameText;

    public GameObject transformButton;
    public GameObject propSelectPanel;
    public GameObject minimap;
    public Transform[] spawnPoints;

    public float pingStartTime = 35f;
    public float pingInterval = 4.5f;
    public float pingDuration = 2.5f;

    private float currentTimer;
    private bool timerRunning = false;
    private int currentPhase = 0;
    private float pingTimer = 0f;
    private int lastPingedViewId = -1;
    private bool isSpectating = false;
    private int spectateIndex = 0;
    private List<PlayerController> spectateTargets = new List<PlayerController>();

    private void Start()
    {
        SpectateTarget = null;
        PhotonNetwork.SendRate = 30;
        PhotonNetwork.SerializationRate = 30;

        if (topBar != null)
        {
            topBar.SetActive(false);
        }

        if (minimap != null)
        {
            minimap.SetActive(false);
        }

        if (gameOverPanel != null)
        {
            gameOverPanel.SetActive(false);
        }

        if (aimJoystick != null)
        {
            aimJoystick.SetActive(false);
        }

        if (transformButton != null)
        {
            transformButton.SetActive(false);
        }

        if (propSelectPanel != null)
        {
            propSelectPanel.SetActive(false);
        }

        if (caughtPanel != null)
        {
            caughtPanel.SetActive(false);
        }

        if (spectatorPanel != null)
        {
            spectatorPanel.SetActive(false);
        }

        if (PhotonNetwork.IsConnectedAndReady)
        {
            ExitGames.Client.Photon.Hashtable props = new ExitGames.Client.Photon.Hashtable();
            props["inLobby"] = false;
            props["isReady"] = false;
            PhotonNetwork.LocalPlayer.SetCustomProperties(props);

            Vector2 spawnPos = Vector2.zero;
            if (spawnPoints != null && spawnPoints.Length > 0)
            {
                int randomIndex = Random.Range(0, spawnPoints.Length);
                if (spawnPoints[randomIndex] != null)
                {
                    spawnPos = spawnPoints[randomIndex].position;
                }
            }
            else
            {
                spawnPos = new Vector2(Random.Range(-2.5f, 2.5f), Random.Range(-8f, -6f));
            }

            PhotonNetwork.Instantiate("Player", spawnPos, Quaternion.identity);

            if (PhotonNetwork.IsMasterClient)
            {
                Invoke("AssignRoles", 1.5f);
            }
        }
    }

    private void Update()
    {
        if (timerRunning)
        {
            currentTimer -= Time.deltaTime;
            if (currentTimer < 0)
            {
                currentTimer = 0;
            }

            int minutes = Mathf.FloorToInt(currentTimer / 60);
            int seconds = Mathf.FloorToInt(currentTimer % 60);
            if (timerText != null)
            {
                timerText.text = string.Format("{0:00}:{1:00}", minutes, seconds);
            }

            if (PhotonNetwork.IsMasterClient && currentPhase == 2 && currentTimer <= pingStartTime && currentTimer > 0)
            {
                pingTimer -= Time.deltaTime;
                if (pingTimer <= 0f)
                {
                    PingRandomProp();
                    pingTimer = pingInterval;
                }
            }

            if (PhotonNetwork.IsMasterClient && currentTimer <= 0)
            {
                if (currentPhase == 1)
                {
                    photonView.RPC("RpcStartHuntingPhase", RpcTarget.AllBuffered);
                }
                else if (currentPhase == 2)
                {
                    photonView.RPC("RpcGameOver", RpcTarget.AllBuffered, "PROPS WIN!");
                }
            }
        }

        if (isSpectating && spectateTargets.Count > 0)
        {
            if (spectateIndex >= spectateTargets.Count || spectateTargets[spectateIndex] == null || spectateTargets[spectateIndex].isCaught)
            {
                FocusSpectateTarget();
            }
        }
    }

    private void AssignRoles()
    {
        PlayerController[] allPlayers = FindObjectsByType<PlayerController>(FindObjectsSortMode.None);

        if (allPlayers.Length > 0)
        {
            int hunterIndex = Random.Range(0, allPlayers.Length);

            for (int i = 0; i < allPlayers.Length; i++)
            {
                bool isHunter = (i == hunterIndex);
                allPlayers[i].photonView.RPC("SetRole", RpcTarget.AllBuffered, isHunter);
            }
        }
    }

    public void ShowRoleScreen(bool isHunter)
    {
        rolePanel.SetActive(true);
        rolePanel.transform.SetAsLastSibling();

        if (isHunter)
        {
            roleText.text = "You are the Hunter!";
        }
        else
        {
            roleText.text = "You are a Prop!";
        }

        Invoke("EndIntro", 1f);
    }

    private void EndIntro()
    {
        rolePanel.SetActive(false);

        if (PhotonNetwork.IsMasterClient)
        {
            photonView.RPC("RpcStartHidingPhase", RpcTarget.AllBuffered);
        }
    }

    [PunRPC]
    public void RpcStartHidingPhase()
    {
        currentPhase = 1;
        currentTimer = 1f;
        timerRunning = true;

        if (topBar != null)
        {
            topBar.SetActive(true);
        }

        if (minimap != null)
        {
            minimap.SetActive(true);
        }

        if (phaseText != null)
        {
            phaseText.text = "PROPS ARE HIDING...";
        }

        if (aimJoystick != null)
        {
            aimJoystick.SetActive(false);
        }

        if (PlayerController.Local != null)
        {
            PlayerController.Local.canMove = !PlayerController.Local.isHunter;

            if (!PlayerController.Local.isHunter && transformButton != null)
            {
                transformButton.SetActive(true);
            }
        }
    }

    [PunRPC]
    public void RpcStartHuntingPhase()
    {
        currentPhase = 2;
        currentTimer = 120f;
        pingTimer = 0f;
        lastPingedViewId = -1;

        if (phaseText != null)
        {
            phaseText.text = "HUNTER IS RELEASED!";
        }

        if (PlayerController.Local != null)
        {
            PlayerController.Local.canMove = true;

            if (PlayerController.Local.isHunter && aimJoystick != null)
            {
                aimJoystick.SetActive(true);
            }
        }
    }

    private void PingRandomProp()
    {
        PlayerController[] players = FindObjectsByType<PlayerController>(FindObjectsSortMode.None);
        List<PlayerController> aliveProps = new List<PlayerController>();

        for (int i = 0; i < players.Length; i++)
        {
            if (!players[i].isHunter && !players[i].isCaught)
            {
                aliveProps.Add(players[i]);
            }
        }

        if (aliveProps.Count == 0)
        {
            return;
        }

        int randomIndex = Random.Range(0, aliveProps.Count);
        if (aliveProps.Count > 1 && aliveProps[randomIndex].photonView.ViewID == lastPingedViewId)
        {
            randomIndex = (randomIndex + 1) % aliveProps.Count;
        }

        PlayerController chosen = aliveProps[randomIndex];
        lastPingedViewId = chosen.photonView.ViewID;
        Vector2 pos = chosen.transform.position;
        photonView.RPC("RpcPingProp", RpcTarget.All, pos.x, pos.y);
    }

    [PunRPC]
    public void RpcPingProp(float x, float y)
    {
        if (PlayerController.Local == null || !PlayerController.Local.isHunter)
        {
            return;
        }

        if (minimap != null)
        {
            Minimap minimapScript = minimap.GetComponentInChildren<Minimap>();
            if (minimapScript != null)
            {
                minimapScript.ShowPropPing(new Vector2(x, y), pingDuration);
            }
        }
    }

    public void OnClickTogglePropSelect()
    {
        if (propSelectPanel != null)
        {
            propSelectPanel.SetActive(!propSelectPanel.activeSelf);
        }
    }

    public void OnClickChooseProp(int propIndex)
    {
        if (PlayerController.Local != null && !PlayerController.Local.isHunter && !PlayerController.Local.isCaught)
        {
            PlayerController.Local.SelectProp(propIndex);
        }

        if (propSelectPanel != null)
        {
            propSelectPanel.SetActive(false);
        }
    }

    public void CheckAllPropsCaught()
    {
        PlayerController[] players = FindObjectsByType<PlayerController>(FindObjectsSortMode.None);
        int remainingProps = 0;

        for (int i = 0; i < players.Length; i++)
        {
            if (!players[i].isHunter && !players[i].isCaught)
            {
                remainingProps++;
            }
        }

        if (remainingProps == 0)
        {
            photonView.RPC("RpcGameOver", RpcTarget.AllBuffered, "HUNTER WINS!");
        }
    }

    public void ShowCaughtScreen()
    {
        if (transformButton != null)
        {
            transformButton.SetActive(false);
        }

        if (propSelectPanel != null)
        {
            propSelectPanel.SetActive(false);
        }

        if (moveJoystick != null)
        {
            moveJoystick.SetActive(false);
        }

        if (caughtPanel != null)
        {
            caughtPanel.SetActive(true);
        }
    }

    public void OnClickSpectate()
    {
        if (caughtPanel != null)
        {
            caughtPanel.SetActive(false);
        }

        StartSpectating();
    }

    public void StartSpectating()
    {
        isSpectating = true;

        if (transformButton != null)
        {
            transformButton.SetActive(false);
        }

        if (propSelectPanel != null)
        {
            propSelectPanel.SetActive(false);
        }

        if (moveJoystick != null)
        {
            moveJoystick.SetActive(false);
        }

        if (spectatorPanel != null)
        {
            spectatorPanel.SetActive(true);
        }

        spectateIndex = 0;
        FocusSpectateTarget();
    }

    private void RefreshSpectateTargets()
    {
        spectateTargets.Clear();
        PlayerController[] players = FindObjectsByType<PlayerController>(FindObjectsSortMode.None);

        for (int i = 0; i < players.Length; i++)
        {
            if (!players[i].isCaught)
            {
                spectateTargets.Add(players[i]);
            }
        }
    }

    private void FocusSpectateTarget()
    {
        RefreshSpectateTargets();

        if (spectateTargets.Count == 0)
        {
            return;
        }

        if (spectateIndex >= spectateTargets.Count)
        {
            spectateIndex = 0;
        }
        else if (spectateIndex < 0)
        {
            spectateIndex = spectateTargets.Count - 1;
        }

        PlayerController target = spectateTargets[spectateIndex];
        SpectateTarget = target.transform;
        CinemachineCamera vcam = FindFirstObjectByType<CinemachineCamera>();
        if (vcam != null)
        {
            vcam.Follow = target.transform;
        }

        if (spectatorNameText != null && target.photonView.Owner != null)
        {
            string roleLabel = target.isHunter ? "Hunter" : "Prop";
            spectatorNameText.text = target.photonView.Owner.NickName + " (" + roleLabel + ")";
        }
    }

    public void OnClickSpectateNext()
    {
        spectateIndex++;
        FocusSpectateTarget();
    }

    public void OnClickSpectatePrev()
    {
        spectateIndex--;
        FocusSpectateTarget();
    }

    [PunRPC]
    public void RpcGameOver(string winner)
    {
        timerRunning = false;
        isSpectating = false;
        SpectateTarget = null;
        currentPhase = 3;

        if (caughtPanel != null)
        {
            caughtPanel.SetActive(false);
        }

        if (spectatorPanel != null)
        {
            spectatorPanel.SetActive(false);
        }

        if (moveJoystick != null)
        {
            moveJoystick.SetActive(false);
        }

        if (topBar != null)
        {
            topBar.SetActive(false);
        }

        if (aimJoystick != null)
        {
            aimJoystick.SetActive(false);
        }

        if (transformButton != null)
        {
            transformButton.SetActive(false);
        }

        if (propSelectPanel != null)
        {
            propSelectPanel.SetActive(false);
        }

        if (minimap != null)
        {
            minimap.SetActive(false);
        }

        if (gameOverPanel != null)
        {
            gameOverPanel.SetActive(true);
        }

        if (winnerText != null)
        {
            winnerText.text = winner;
        }

        if (PlayerController.Local != null)
        {
            PlayerController.Local.canMove = false;
        }

        if (PhotonNetwork.IsMasterClient && PhotonNetwork.CurrentRoom != null)
        {
            ExitGames.Client.Photon.Hashtable props = new ExitGames.Client.Photon.Hashtable();
            props["curScn"] = null;
            PhotonNetwork.CurrentRoom.SetCustomProperties(props);
        }
    }

    public void OnClickPlayAgain()
    {
        PhotonNetwork.AutomaticallySyncScene = false;

        if (PhotonNetwork.IsMasterClient && PhotonNetwork.CurrentRoom != null)
        {
            PhotonNetwork.CurrentRoom.IsOpen = true;
        }

        PhotonNetwork.IsMessageQueueRunning = true;
        SceneManager.LoadScene("LobbyScene");
    }

    public void OnClickReturnToLobby()
    {
        PhotonNetwork.LeaveRoom();
    }

    public override void OnLeftRoom()
    {
        PhotonNetwork.LoadLevel("LobbyScene");
    }
}
