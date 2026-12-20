using Photon.Pun;
using UnityEngine;
using UnityEngine.UI;

public class MainMenuOnline : MonoBehaviourPun, IPunObservable
{
    public PhotonView customPhotonView;
    public GameObject UICapacity;
    public int players;
    public int actuallyReady;
    public QuickStartRoomController QuickStartRoomController;
    public QuickStartLobbyController quickStartLobbyController;
    private const float StartDelaySeconds = 1.2f;
    private const float NotFull = -1f;
    private bool isStartingGame = false;
    private float fullSince = NotFull;   // unscaled time when the room filled up
    public void OnPhotonSerializeView(PhotonStream stream, PhotonMessageInfo info)
    {
        
    }

    // Start is called before the first frame update
    void Start()
    {
        
    }

    // Update is called once per frame
    void Update()
    {
        if (isStartingGame) return;
        if (PhotonNetwork.CurrentRoom == null || !quickStartLobbyController.IsRoomFull)
        {
            fullSince = NotFull;
            return;
        }

        // Short wait with the room full: both players see "rival found", and if one drops
        // right at that moment the other goes back to waiting instead of racing alone.
        if (fullSince < 0) fullSince = Time.unscaledTime;
        if (Time.unscaledTime - fullSince < StartDelaySeconds) return;

        // Only the Master Client should trigger the scene load: PhotonNetwork.LoadLevel()
        // sets a synced room property, and PUN's AutomaticallySyncScene automatically loads
        // the same scene on every other client once that property arrives. Letting every
        // client call StartGame() independently made each client load the scene based on its
        // own (possibly lagging) local view of PlayerCount, instead of a single authoritative
        // trigger - this is what caused the two players to enter the match at visibly
        // different times.
        // The others keep checking: if the master leaves right now, they must be able to wait for a new rival.
        if (PhotonNetwork.IsMasterClient)
        {
            isStartingGame = true;
            QuickStartRoomController.StartGame();
        }
    }


    public void PlayerIsReady()
    {
        customPhotonView.RPC("MessageReceived", RpcTarget.All, PhotonNetwork.LocalPlayer, "player_ready", "");
    }

    [PunRPC]
    void MessageReceived(Photon.Realtime.Player sender, string type, string json)
    {
        if (sender.IsLocal)
            return;
        switch (type)
        {
            case "player_ready":
                
                break;
        }
    }
}
