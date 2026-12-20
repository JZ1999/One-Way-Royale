using Photon.Pun;
using Photon.Realtime;
using UnityEngine;
using UnityEngine.SceneManagement;
using System.Collections.Generic;
using System.Linq;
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

	// Who has the match scene loaded. Actor numbers and not a count: a count went wrong when somebody left.
	private readonly HashSet<int> readyActors = new HashSet<int>();

	// A rival that never finishes loading (frozen tab, app in the background) must not block the other one forever.
	private const float LoadTimeoutSeconds = 30f;
	private float loadDeadline;
	private ValidedDistanceOnline result;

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
		result = GetComponent<ValidedDistanceOnline>();
		loadDeadline = Time.realtimeSinceStartup + LoadTimeoutSeconds;
		readyTimer = _readyTimer;
		PhotonNetwork.KeepAliveInBackground = QuickStartLobbyController.MatchBackgroundSeconds;
		customPhotonView.RPC("Loaded", RpcTarget.All, PhotonNetwork.LocalPlayer, true);
	}

	/// <summary>Rival closed the game, lost the connection or went back: never leave the one who stays hanging.</summary>
	public override void OnPlayerLeftRoom(Photon.Realtime.Player otherPlayer)
	{
		readyActors.Remove(otherPlayer.ActorNumber);
		RemoveRival(otherPlayer.ActorNumber);
		// Normal end: whoever loses leaves right after saying so, and the result is already on screen.
		if (result.IsOver) return;

		if (!startedOnlineGame)
		{
			if (RivalsAreMissing()) CancelMatch(OnlineTexts.RivalLeftTitle);
		}
		else if (players.Count == 1)
		{
			StartCoroutine(result.YouWin(mainPlayer, OnlineTexts.RivalLeftTitle, OnlineTexts.RivalLeftWin));
		}
	}

	private void RemoveRival(int actorNumber)
	{
		int index = players.FindIndex(p => p != mainPlayer
			&& p.GetComponentInParent<PlayerMovement>().playerData.actorNumber == actorNumber);
		if (index < 0) return;
		Destroy(players[index]);
		players.RemoveAt(index);
	}

	/// <summary>Alone in a room made for more. (Rooms of 1 are allowed: that is how the match is tested solo in the Editor.)</summary>
	private static bool RivalsAreMissing() =>
		PhotonNetwork.CurrentRoom != null && PhotonNetwork.CurrentRoom.PlayerCount == 1 && PhotonNetwork.CurrentRoom.MaxPlayers > 1;

	/// <summary>The match cannot start or go on: says why and returns to the menu.</summary>
	private void CancelMatch(string reason)
	{
		result.Cancel();
		uiReadyTimer.SetActive(false);
		gameManager.StopOnlineGame();
		MatchNotice.Show(reason, OnlineTexts.BackToMenu);
		StartCoroutine(gameManager.GoToMainMenu());
	}

	// If Photon drops mid-match (eg. socket errors, connection loss), don't leave the
	// match frozen with a dead connection - say it and go to the menu, which reconnects on
	// its own via NetworkManager.Start().
	public override void OnDisconnected(DisconnectCause cause)
	{
		base.OnDisconnected(cause);
		Debug.LogWarning("Photon disconnected during match (" + cause + "). Returning to main menu.");
		// Already on the way to the menu: the match ended, or the player tapped "main menu".
		if (result.IsOver || cause == DisconnectCause.DisconnectByClientLogic) return;
		CancelMatch(OnlineTexts.ConnectionLostTitle);
	}

    void Update()
    {
		if (startedOnlineGame || result.IsOver || PhotonNetwork.CurrentRoom == null)
			return;

		if (PhotonNetwork.PlayerList.All(p => readyActors.Contains(p.ActorNumber)))
        {
			// The rival left while this scene was loading: there was nobody here to get OnPlayerLeftRoom.
			if (RivalsAreMissing())
			{
				CancelMatch(OnlineTexts.RivalLeftTitle);
				return;
			}

			if (initialTime == 0)
				initialTime = PhotonNetwork.ServerTimestamp;
			
			if(readyTimer <= 0) {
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
		else if (Time.realtimeSinceStartup > loadDeadline)
		{
			CancelMatch(OnlineTexts.RivalNotReadyTitle);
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
		readyActors.Add(sender.ActorNumber);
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
