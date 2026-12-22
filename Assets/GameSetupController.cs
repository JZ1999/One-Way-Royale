using UnityEngine;
using System.Collections.Generic;
using TMPro;
using System.Collections;

/// <summary>
/// Runs the online match: creates both runners, the shared countdown, shows on this device what the rival does and
/// decides how it ends. Each device judges only its own runner's crashes.
/// </summary>
public class GameSetupController : MonoBehaviour
{
	const int HostSeat = 1, GuestSeat = 2;

	[SerializeField]
	[Range(3, 15)]
    public int _readyTimer = 10;

	public List<GameObject> players;

	public Transform spawn;
	public GameObject mainPlayer;

	public GameObject playerName;

	public GameObject otherPlayerLeft;
	public GameObject otherPlayerRight;
	public GameObject playersObjectPool;

	public HazardGenerator hazardGenerator;

	// A rival that never finishes loading (frozen tab, app in the background) must not block the other one forever.
	private const float LoadTimeoutSeconds = 30f;
	private float loadDeadline;
	private ValidedDistanceOnline result;

	public GameObject prefabMud;

	[SerializeField]
	private GameManager gameManager;

	[SerializeField]
	private GameObject rightLaneGenerator;

	// Distance between where an obstacle appears in our lane and in the rival's, along the track.
	private const float RivalLaneOffsetZ = -8.45f;

	[SerializeField]
	private GameObject uiReadyTimer;

	private OnlineSession session;
	private int mySeat;
	private double raceStartsAt = -1;   // on the clock both devices share; -1 = the host has not said it yet
	private bool startedOnlineGame = false;
	private readonly CrashJudge judge = new CrashJudge();

    void Awake()
	{
		result = GetComponent<ValidedDistanceOnline>();
		players = new List<GameObject>();
		session = OnlineSession.Get();
		mySeat = session.IsHost ? HostSeat : GuestSeat;
		// Before their Start(): a rig without it believes it belongs to the solo player, and the rival's crashes would be ours.
		foreach (GameObject lane in new[] { otherPlayerLeft, otherPlayerRight })
			lane.GetComponentInParent<PlayerMovement>().gameSetup = this;
		CreatePlayer();
	}

    void Start()
    {
		loadDeadline = Time.realtimeSinceStartup + LoadTimeoutSeconds;
		session.RivalLeft += OnRivalLeft;
		session.ConnectionLost += OnConnectionLost;
		if (!OnlineSession.InRoom)
		{
			// The rival left, or the network dropped, while this scene was loading: nobody was here to be told.
			CancelMatch(OnlineTexts.RivalLeftTitle);
			return;
		}
		session.Send(new MatchPacket
		{
			Type = MatchMessage.Ready,
			Name = LocalPlayerName.Get(),
			Character = PlayerPrefs.GetString("SelectedChar"),
		});
		session.SetListener(OnMessage);   // after everything is ready: delivers at once what came while loading
	}

	void OnDestroy()
	{
		if (session == null) return;
		session.RivalLeft -= OnRivalLeft;
		session.ConnectionLost -= OnConnectionLost;
		session.SetListener(null);
	}

    void Update()
    {
		if (result.IsOver) return;
		if (startedOnlineGame)
		{
#if OWR_LAG_PROBE
			// Test builds only: the web harness crashes this runner on demand, to try crashes at once and apart.
			if (PageLife.TestCrashRequested()) mainPlayer.GetComponentInParent<PlayerMovement>().Crash();
#endif
			ApplyVerdict();
			return;
		}

		if (raceStartsAt >= 0) CountDown();
		else if (Time.realtimeSinceStartup > loadDeadline) CancelMatch(OnlineTexts.RivalNotReadyTitle);
    }

	private void CountDown()
	{
		double left = raceStartsAt - session.Clock;
		if (left <= 0)
		{
			uiReadyTimer.SetActive(false);
			gameManager.StartOnlineGame();
			startedOnlineGame = true;
			Debug.Log("[Online] Race started");
			return;
		}
		uiReadyTimer.GetComponentsInChildren<TMP_Text>()[0].text = Mathf.CeilToInt((float)left) + "";
	}

	// ---------------------------------------------------------------- how it ends early
	/// <summary>Rival closed the game or lost the connection: never leave the one who stays hanging.</summary>
	private void OnRivalLeft()
	{
		// Normal end: both leave after the result, and it is already on screen.
		if (result.IsOver) return;
		if (startedOnlineGame) StartCoroutine(result.YouWin(mainPlayer, OnlineTexts.RivalLeftTitle, OnlineTexts.RivalLeftWin));
		else CancelMatch(OnlineTexts.RivalLeftTitle);
		RemoveRival();
	}

	/// <summary>Our own connection dropped: say it and go to the menu instead of freezing.</summary>
	private void OnConnectionLost()
	{
		if (!result.IsOver) CancelMatch(OnlineTexts.ConnectionLostTitle);
	}

	/// <summary>The match cannot start or go on: says why and returns to the menu.</summary>
	private void CancelMatch(string reason)
	{
		result.Cancel();
		uiReadyTimer.SetActive(false);
		gameManager.StopOnlineGame();
		MatchNotice.Show(reason, OnlineTexts.BackToMenu);
		StartCoroutine(gameManager.GoToMainMenu());
	}

	// ---------------------------------------------------------------- what we tell the rival
	public void SendJump() => session.Send(new MatchPacket { Type = MatchMessage.Jump });

	/// <param name="index">Place in HazardGenerator.hazards.</param>
	public void SendHazard(int index) => session.Send(new MatchPacket { Type = MatchMessage.Hazard, Number = index });

	public void SendLag() => session.Send(new MatchPacket { Type = MatchMessage.Lag });

	/// <summary>Our runner crashed: tell the rival when, on the shared clock. The result waits for the judge.</summary>
	public void OnOwnCrash()
	{
		if (result.IsOver || judge.ICrashed) return;
		double at = session.Clock;
		judge.MyCrash(at);
		session.Send(new MatchPacket { Type = MatchMessage.Lost, Time = at });
	}

	/// <summary>Shows the result once the judge has one. Waiting is short: the rival's crash or confirmation is on its way.</summary>
	private void ApplyVerdict()
	{
		CrashJudge.Verdict verdict = judge.Judge(session.Clock);
		if (verdict == CrashJudge.Verdict.Pending) return;
		Debug.Log("[Online] Result " + verdict);
		AdsService.RunFinished(); // counted for the interstitial shown later in the menu, never here (still in the room)
		switch (verdict)
		{
			case CrashJudge.Verdict.Win:
				// The rival may be waiting to know if it was a tie; after this we send nothing that could change it.
				session.Send(new MatchPacket { Type = MatchMessage.Survived });
				StartCoroutine(result.YouWin(mainPlayer));
				break;
			case CrashJudge.Verdict.Lose:
				result.YouLose();
				break;
			case CrashJudge.Verdict.Tie:
				result.Tie();
				break;
		}
	}

	/// <param name="power">Name from the power bar: "mud", "coin" or "object".</param>
	public void SendPower(string power)
	{
		if (System.Enum.TryParse(power, ignoreCase: true, out MatchPower known))
			session.Send(new MatchPacket { Type = MatchMessage.Power, Number = (int)known });
		else
			Debug.LogError("Unknown power " + power);
	}

	// ---------------------------------------------------------------- what the rival tells us
	private void OnMessage(MatchPacket packet)
	{
		switch (packet.Type)
		{
			case MatchMessage.Ready:
				CreateRival(packet.Name, packet.Character);
				if (mySeat == HostSeat) SetStart(session.Clock + _readyTimer);
				break;
			case MatchMessage.Countdown:
				if (mySeat == GuestSeat && packet.Time <= session.Clock + _readyTimer + 1) raceStartsAt = packet.Time;
				break;
			case MatchMessage.Jump:
				PlayerMovement rival = Rival();
				if (rival != null) rival.setJumpOffline();
				break;
			case MatchMessage.Hazard:
				if (packet.Number >= 0 && packet.Number < hazardGenerator.hazards.Length)
					Instantiate(hazardGenerator.hazards[packet.Number], RivalLane(), Quaternion.identity);
				break;
			case MatchMessage.Lag:
				Instantiate(prefabMud, RivalLane(), prefabMud.transform.rotation);
				break;
			case MatchMessage.Power:
				if (System.Enum.IsDefined(typeof(MatchPower), packet.Number))
					gameManager.ReceivedDebuff(((MatchPower)packet.Number).ToString().ToLowerInvariant());
				break;
			case MatchMessage.Lost:
				if (result.IsOver) break;
				judge.RivalCrash(packet.Time);
				ShowRivalFall();
				break;
			case MatchMessage.Survived:
				judge.RivalSurvived();
				break;
		}
	}

	private void SetStart(double time)
	{
		if (raceStartsAt >= 0) return;
		raceStartsAt = time;
		session.Send(new MatchPacket { Type = MatchMessage.Countdown, Time = time });
	}

	private Vector3 RivalLane() => rightLaneGenerator.transform.position + Vector3.forward * RivalLaneOffsetZ;

	/// <summary>The rival's runner falls on our screen. Who won is decided apart (ApplyVerdict).</summary>
	private void ShowRivalFall()
	{
		int index = players.FindIndex(p => p != mainPlayer);
		if (index < 0) return;
		GameObject rival = players[index];

		Rigidbody rb = rival.AddComponent<Rigidbody>();
		rb.constraints = RigidbodyConstraints.None;
		float rand_x = Random.Range(GameManager.gameSpeed / 2, -GameManager.gameSpeed / 2);
		rb.linearVelocity = new Vector3(rand_x, 2.5f, -GameManager.gameSpeed / 2f);
		rival.GetComponentInParent<PlayerMovement>().theAM.sfxHit.Play();

		players.RemoveAt(index);
		StartCoroutine(RemovePlayerAfterSeconds(2, rival));
	}

	public IEnumerator RemovePlayerAfterSeconds(int seconds, GameObject player)
	{
		yield return new WaitForSeconds(seconds);

		Destroy(player);
	}

	// ---------------------------------------------------------------- runners
	/// <summary>The rival's lane, or null before they load or after they are gone.</summary>
	private PlayerMovement Rival()
	{
		GameObject rival = players.Find(p => p != mainPlayer);
		return rival != null ? rival.GetComponentInParent<PlayerMovement>() : null;
	}

	private void RemoveRival()
	{
		int index = players.FindIndex(p => p != mainPlayer);
		if (index < 0) return;
		Destroy(players[index]);
		players.RemoveAt(index);
	}

	private void CreateRival(string rivalName, string character)
	{
		if (Rival() != null) return;
		// The host sees the guest on the right and the guest sees the host on the left: same order on both screens.
		Transform lane = (mySeat == HostSeat ? otherPlayerRight : otherPlayerLeft).transform;

		GameObject rival = CreateRunner(character, lane, rivalName);
		rival.GetComponentInChildren<TextMeshPro>().transform.position += Vector3.up * -.5f;
		rival.GetComponentInParent<PlayerMovement>().playerData = new Player
		{
			name = rivalName,
			charName = character,
			isMe = false,
			actorNumber = mySeat == HostSeat ? GuestSeat : HostSeat,
		};
	}

	private void CreatePlayer()
	{
		string character = PlayerPrefs.GetString("SelectedChar");
		mainPlayer = CreateRunner(character, spawn, LocalPlayerName.Get());

		PlayerMovement lane = mainPlayer.GetComponentInParent<PlayerMovement>();
		lane.playerData = new Player
		{
			name = LocalPlayerName.Get(),
			charName = character,
			isMe = true,
			actorNumber = mySeat,
		};
		// The scene's PlayerMovement rigs don't all have `gameSetup` wired in the
		// Inspector; assign it here so whichever rig ends up being the local player
		// is always correctly linked, regardless of scene wiring.
		lane.gameSetup = this;
		Debug.Log("[Online] Match loaded, seat " + mySeat);
	}

	private GameObject CreateRunner(string character, Transform lane, string shownName)
	{
		// LoadPrefab falls back to the classic runner: the rival can have a character this version does not know (or a retired one).
		GameObject runner = Instantiate(CharacterRoster.LoadPrefab(character), lane.position, lane.rotation);
		Transform label = Instantiate(playerName, runner.transform).transform;
		label.GetComponent<TextMeshPro>().text = shownName;
		runner.transform.parent = lane;
		Destroy(runner.GetComponent<Rigidbody>());
		players.Add(runner);
		return runner;
	}
}
