using Photon.Pun;
using Photon.Realtime;
using UnityEngine;
using UnityEngine.SceneManagement;
using System.Collections.Generic;
using System.IO;
using TMPro;
using System.Collections;

public class GameSetupController : MonoBehaviourPunCallbacks, IPunObservable
{
	[SerializeField]
	[Range(3, 15)]
    public int _readyTimer = 10;

    public PhotonView customPhotonView;

	public List<GameObject> players;

	public Transform spawn;
	public GameObject mainPlayer;

	public GameObject playerName;

	//public GameObject prefab;

	public GameObject otherPlayerLeft;
	public GameObject otherPlayerRight;
	public GameObject playersObjectPool;

	public HazardGenerator hazardGenerator;

	private int playersReady = 1;

	public GameObject prefabMud;

	[SerializeField]
	private GameManager gameManager;

	[SerializeField]
	private GameObject rightLaneGenerator;


	[SerializeField]
	private float readyTimer;

	[SerializeField]
	private GameObject uiReadyTimer;

	private int initialTime = 0;

	private bool startedOnlineGame = false;

    void Start()
    {
		readyTimer = _readyTimer;
		PhotonNetwork.KeepAliveInBackground = QuickStartLobbyController.MatchBackgroundSeconds;
		customPhotonView.RPC("Loaded", RpcTarget.All, PhotonNetwork.LocalPlayer, true);
	}

	// If Photon drops mid-match (eg. socket errors, connection loss), don't leave the
	// match frozen with a dead connection - bail out to the menu, which reconnects on
	// its own via NetworkManager.Start().
	public override void OnDisconnected(DisconnectCause cause)
	{
		base.OnDisconnected(cause);
		Debug.LogWarning("Photon disconnected during match (" + cause + "). Returning to main menu.");
		SceneManager.LoadScene(0);
	}

    void Update()
    {
		if (playersReady == PhotonNetwork.CurrentRoom?.PlayerCount)
        {
			if (initialTime == 0)
				initialTime = PhotonNetwork.ServerTimestamp;
			
			if(readyTimer <= 0 && !startedOnlineGame) {
				uiReadyTimer.SetActive(false);
				gameManager.StartOnlineGame();
				startedOnlineGame = true;
			}
            else
            {
				readyTimer = _readyTimer - ((PhotonNetwork.ServerTimestamp - initialTime) / 1_000);
				uiReadyTimer.GetComponentsInChildren<TMP_Text>()[0].text = readyTimer + "";
			}
        }
    }

    // Start is called before the first frame update
    void Awake()
	{
		players = new List<GameObject>();
		customPhotonView = gameObject.AddComponent<PhotonView>();
		customPhotonView.ViewID = 1;
		CreatePlayer();
		Player player = new Player() {
			name = LocalPlayerName.Get(),
			charName = PlayerPrefs.GetString("SelectedChar"),
			isMe = false,
			actorNumber = PhotonNetwork.LocalPlayer.ActorNumber
		};
		//Send message
		SendMessage("spawn", JsonUtility.ToJson(player));
	}

	public void SendMessage(string message)
	{
		customPhotonView.RPC("SendChat", RpcTarget.All, PhotonNetwork.LocalPlayer, message);
	}

	public void SendMessage(string type, string json)
	{
		customPhotonView.RPC("SendChat", RpcTarget.All, PhotonNetwork.LocalPlayer, type, json);
	}

	[PunRPC]
	void Loaded(Photon.Realtime.Player sender, bool loaded)
    {
		Debug.Log("request");

		if (sender.IsLocal)
			return;
		playersReady += 1;
	}

	[PunRPC]
	void SendChat(Photon.Realtime.Player sender, string debuff)
	{
		
		if (sender.IsLocal)
			return;
		FindObjectOfType<GameManager>().ReceivedDebuff(debuff);
	}

	[PunRPC]
	void SendChat(Photon.Realtime.Player sender, string type, string json)
	{
		if (sender.IsLocal)
			return;
		Player player;
		switch (type)
		{
			case "spawn":
				
				player = JsonUtility.FromJson<Player>(json);
				foreach (GameObject p in players)
				{
					if (p.GetComponentInParent<PlayerMovement>().playerData.actorNumber == player.actorNumber)
					{
						return;
					}
				}

				Transform otherPlayer = DecideLeftOrRight(player.actorNumber);

				GameObject playerObject = Instantiate(Resources.Load(Path.Combine("PhotonPrefabs", player.charName)), otherPlayer.position, otherPlayer.transform.rotation) as GameObject;
				
				Transform nameTranform = Instantiate(playerName, playerObject.transform).transform;
				nameTranform.position += Vector3.up * -.5f;
				nameTranform.GetComponent<TextMeshPro>().text = PlayerNames.ForDisplay(player.name); // sent by another device
				players.Add(playerObject);
				playerObject.transform.parent = otherPlayer;
				Destroy(playerObject.GetComponent<Rigidbody>());

				PlayerMovement playerMovement = playerObject.GetComponentInParent<PlayerMovement>();

				playerMovement.playerData = player;

				player = new Player()
				{
					name = player.name,
					charName = player.charName,
					actorNumber = sender.ActorNumber
				};
				Debug.Log(player.actorNumber);
				//Send message
				//customPhotonView.RPC("SendChat", RpcTarget.All, PhotonNetwork.LocalPlayer, "spawn", JsonUtility.ToJson(player));
				Destroy(playerObject.GetComponent<PlayerMovement>());
				break;
			case "jump":
				player = JsonUtility.FromJson<Player>(json);
				foreach(GameObject p in players) {
					if(p.GetComponentInParent<PlayerMovement>().playerData.actorNumber == player.actorNumber)
					{
						p.GetComponentInParent<PlayerMovement>().setJumpOffline();
					}
				}
				break;
			case "spawn_hazard":
				Hazard hazard = JsonUtility.FromJson<Hazard>(json);
				hazard.position.z -= 8.45f; // send to neighbor;
				Instantiate(hazardGenerator.hazards[hazard.id], hazard.position, Quaternion.identity);
				break;
			case "mud_debuff":
				Vector3 laneTranform = rightLaneGenerator.transform.position;
				laneTranform.z -= 8.45f;
				Debug.Log(Instantiate(prefabMud, laneTranform, prefabMud.transform.rotation));
				break;
			case "player_lost":
				player = JsonUtility.FromJson<Player>(json);
				// Iterate backwards with RemoveAt instead of foreach + Remove:
				// mutating a List while a foreach enumerates it throws InvalidOperationException.
				for (int i = players.Count - 1; i >= 0; i--)
				{
					GameObject p = players[i];
					if (p.GetComponentInParent<PlayerMovement>().playerData.actorNumber == player.actorNumber)
					{
						Rigidbody rb = p.AddComponent<Rigidbody>();
						rb.constraints = RigidbodyConstraints.None;

						float rand_x = Random.Range(GameManager.gameSpeed / 2, -GameManager.gameSpeed / 2);
						rb.linearVelocity = new Vector3(rand_x, 2.5f, -GameManager.gameSpeed / 2f);

						p.GetComponentInParent<PlayerMovement>().theAM.sfxHit.Play();

						StartCoroutine(RemovePlayerAfterSeconds(2, p));
						players.RemoveAt(i);
						if(players.Count == 1) {
							StartCoroutine(this.GetComponent<ValidedDistanceOnline>().YouWin(mainPlayer));

						}
					}
				}
				break;
		}	
		
	}

	public IEnumerator RemovePlayerAfterSeconds(int seconds, GameObject player)
	{
		yield return new WaitForSeconds(seconds);

		Destroy(player);
	}

	private Transform DecideLeftOrRight(int playerActorNumber)
	{
		switch (PhotonNetwork.LocalPlayer.ActorNumber)
		{
			case 1:
				switch (playerActorNumber)
				{
					case 3:
						return otherPlayerLeft.transform;
					case 2:
						return otherPlayerRight.transform;
					default:
						return otherPlayerRight.transform;
				}
			case 2:
				switch (playerActorNumber)
				{
					case 3:
						return otherPlayerRight.transform;
					case 1:
						return otherPlayerLeft.transform;
					default:
						break;
				}
				break;
			default:
				switch (playerActorNumber)
				{
					case 1:
						return otherPlayerLeft.transform;
					case 2:
						return otherPlayerRight.transform;
					default:
						break;
				}
				break;
		}
		return otherPlayerLeft.transform;
	}

	private void CreatePlayer()
	{
		Debug.Log("Creating Player");
		int playersInRoom = PhotonNetwork.CurrentRoom.Players.Keys.Count;
		
		Player playerData = new Player()
		{
			name = LocalPlayerName.Get(),
			charName = PlayerPrefs.GetString("SelectedChar"),
			isMe = true,
			actorNumber = PhotonNetwork.LocalPlayer.ActorNumber
		};
		GameObject player = Instantiate(Resources.Load(Path.Combine("PhotonPrefabs", playerData.charName)), spawn.position, Quaternion.identity) as GameObject;
		mainPlayer = player;
		Transform nameTranform = Instantiate(playerName, player.transform).transform;
		nameTranform.GetComponent<TextMeshPro>().text = playerData.name;

		players.Add(player);
		player.transform.parent = spawn;
		Destroy(player.GetComponent<Rigidbody>());

		PlayerMovement localPlayerMovement = player.GetComponentInParent<PlayerMovement>();
		localPlayerMovement.playerData = playerData;
		// The scene's PlayerMovement rigs don't all have `gameSetup` wired in the
		// Inspector; assign it here so whichever rig ends up being the local player
		// is always correctly linked, regardless of scene wiring.
		localPlayerMovement.gameSetup = this;

	}

	public void OnPhotonSerializeView(PhotonStream stream, PhotonMessageInfo info)
	{
		
	}
}
