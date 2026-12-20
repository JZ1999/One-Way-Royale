using System;
using Photon.Pun;
using Photon.Realtime;
using UnityEngine;
using UnityEngine.UI;

public enum RoomState { None, Entering, Waiting }

/// <summary>
/// Creates, joins and leaves rooms from the menu. Reports through <see cref="Changed"/> and <see cref="Failed"/>;
/// it draws nothing. The match itself is started by <see cref="MainMenuOnline"/> when the room is full.
/// </summary>
public class QuickStartLobbyController : MonoBehaviourPunCallbacks
{
	const float EnterTimeoutSeconds = 15f;
	const int MaxCreateAttempts = 3;

	// While the app is in the background Photon keeps the player (and the room) alive this long.
	// Public: short, so a host who closed the game does not leave a ghost room in everybody's list.
	// Private: long, because the host switches apps to send the code to a friend.
	const float PublicBackgroundSeconds = 15f;
	const float PrivateBackgroundSeconds = 180f;
	/// <summary>PUN's default; GameSetupController restores it, so a match does not inherit the waiting-room limits.</summary>
	public const float MatchBackgroundSeconds = 60f;

	public GameObject quickStartButton;
	public GameObject quickCancelButton;
	public int roomSize;
	public GameObject masterObject;
	public GameObject UIOnline;

	/// <summary>The state or the players of the room changed.</summary>
	public event Action Changed;
	/// <summary>Could not enter, or the room was lost. Room name (null if it was not a specific one) and text for the player.</summary>
	public event Action<string, string> Failed;

	public RoomState State { get; private set; }
	public bool IsRoomFull => PhotonNetwork.CurrentRoom != null
		&& PhotonNetwork.CurrentRoom.PlayerCount >= PhotonNetwork.CurrentRoom.MaxPlayers;

	string requestedRoom;
	bool creatingPrivate;
	int createAttempts;
	bool playingNow;   // the current attempt comes from "Play now"
	float enterDeadline;

	void Start()
	{
		// NetworkManager already connects on menu load; forcing a Disconnect()
		// immediately followed by ConnectUsingSettings() here raced with that
		// connection tearing down and caused ObjectDisposedException crashes on
		// the socket's receive thread. Connect() does nothing if already connecting.
		OnlineConnection.Connect();
		// Always tappable: without internet the room screen explains it, a grey button does not.
		quickStartButton.GetComponent<Button>().interactable = true;
	}

	void Update()
	{
		if (State == RoomState.Entering && Time.unscaledTime > enterDeadline)
			Fail(OnlineTexts.ErrorNoAnswer);
	}

	// ---------------------------------------------------------------- actions
	/// <summary>"Play now": any open public room, or a new public one.</summary>
	public void JoinRandomOrCreateRoom()
	{
		if (!BeginEntering(null)) return;
		playingNow = true;
		CheckSent(PhotonNetwork.JoinRandomRoom());
	}

	/// <summary>
	/// No open room: meet whoever tapped "Play now" at the same moment. JoinRandomOrCreateRoom is not enough,
	/// it leaves both alone in their own room (see <see cref="OnlineRules.MeetingCode"/>).
	/// </summary>
	void MeetOrCreateRoom()
	{
		CheckSent(PhotonNetwork.JoinOrCreateRoom(OnlineRules.MeetingCode(PhotonNetwork.ServerTimestamp), PublicRoom(), TypedLobby.Default));
	}

	RoomOptions PublicRoom() => OnlineRules.NewRoomOptions(LocalPlayerName.Get(), roomSize, isPrivate: false);

	/// <summary>Creates a public room (kept without parameters: the scene's old button calls it by name).</summary>
	public void CreateRoom() => CreateRoom(false);

	public void CreateRoom(bool isPrivate)
	{
		if (!BeginEntering(null)) return;
		creatingPrivate = isPrivate;
		createAttempts = 0;
		SendCreateRoom();
	}

	/// <summary>Joins a room of the list, or a private one by its code (the code is the room's name).</summary>
	public void JoinRoom(string code)
	{
		if (!BeginEntering(code)) return;
		CheckSent(PhotonNetwork.JoinRoom(code));
	}

	public void Leave()
	{
		// becomeInactive false: the place must be free at once, or the room would look taken by nobody.
		if (PhotonNetwork.InRoom) PhotonNetwork.LeaveRoom(false);
		SetState(RoomState.None);
	}

	/// <summary>Old "Cancel" button of the scene.</summary>
	public void QuickCancel() => Leave();

	void SendCreateRoom()
	{
		createAttempts++;
		CheckSent(PhotonNetwork.CreateRoom(OnlineRules.NewCode(),
			OnlineRules.NewRoomOptions(LocalPlayerName.Get(), roomSize, creatingPrivate)));
	}

	bool BeginEntering(string roomName)
	{
		if (State != RoomState.None) return false;   // double tap
		requestedRoom = roomName;
		playingNow = false;
		enterDeadline = Time.unscaledTime + EnterTimeoutSeconds;
		PhotonNetwork.NickName = LocalPlayerName.Get();
		SetState(RoomState.Entering);
		return true;
	}

	/// <summary>PUN returns false, without any callback, when it cannot even send the request.</summary>
	void CheckSent(bool sent)
	{
		if (!sent) Fail(OnlineTexts.ErrorNoAnswer);
	}

	void Fail(string message)
	{
		string room = requestedRoom;
		SetState(RoomState.None);
		Failed?.Invoke(room, message);
	}

	void SetState(RoomState state)
	{
		State = state;
		Changed?.Invoke();
	}

	// ---------------------------------------------------------------- Photon answers
	public override void OnConnectedToMaster()
	{
		Debug.Log("Connected " + PhotonNetwork.CloudRegion);
		PhotonNetwork.AutomaticallySyncScene = true;
	}

	public override void OnJoinedRoom()
	{
		if (State != RoomState.Entering)
		{
			// The answer came after the timeout: the player is back in the list, do not drag them in.
			PhotonNetwork.LeaveRoom(false);
			return;
		}
		PhotonNetwork.KeepAliveInBackground = PhotonNetwork.CurrentRoom.IsVisible ? PublicBackgroundSeconds : PrivateBackgroundSeconds;
		SetState(RoomState.Waiting);
	}

	public override void OnJoinRoomFailed(short returnCode, string message)
	{
		Debug.LogWarning("Join failed " + returnCode + ": " + message);
		if (playingNow && State == RoomState.Entering)
		{
			// Third player of the same moment: the meeting room is already full or started.
			playingNow = false;
			CheckSent(PhotonNetwork.JoinRandomOrCreateRoom(roomName: OnlineRules.NewCode(), roomOptions: PublicRoom()));
			return;
		}
		switch (returnCode)
		{
			case ErrorCode.GameFull: Fail(OnlineTexts.ErrorRoomFull); break;
			case ErrorCode.GameClosed: Fail(OnlineTexts.ErrorRoomStarted); break;
			case ErrorCode.GameDoesNotExist: Fail(OnlineTexts.ErrorRoomGone); break;
			default: Fail(OnlineTexts.ErrorOther); break;
		}
	}

	public override void OnJoinRandomFailed(short returnCode, string message)
	{
		if (returnCode == ErrorCode.NoRandomMatchFound && playingNow && State == RoomState.Entering)
		{
			MeetOrCreateRoom();
			return;
		}
		Debug.LogWarning("Play now failed " + returnCode + ": " + message);
		Fail(OnlineTexts.ErrorOther);
	}

	public override void OnCreateRoomFailed(short returnCode, string message)
	{
		Debug.LogWarning("Create failed " + returnCode + ": " + message);
		// Only a repeated code is worth retrying; retrying any error looped forever.
		bool codeTaken = returnCode == ErrorCode.GameIdAlreadyExists;
		if (codeTaken && State == RoomState.Entering && createAttempts < MaxCreateAttempts) SendCreateRoom();
		else Fail(OnlineTexts.ErrorOther);
	}

	public override void OnPlayerEnteredRoom(Photon.Realtime.Player newPlayer) => Changed?.Invoke();

	public override void OnPlayerLeftRoom(Photon.Realtime.Player otherPlayer) => Changed?.Invoke();

	/// <summary>The host left before the match: the new host's name must be the one in the list.</summary>
	public override void OnMasterClientSwitched(Photon.Realtime.Player newMasterClient)
	{
		if (newMasterClient.IsLocal)
			PhotonNetwork.CurrentRoom.SetCustomProperties(
				new ExitGames.Client.Photon.Hashtable { { OnlineRules.HostNameKey, LocalPlayerName.Get() } });
		Changed?.Invoke();
	}

	public override void OnDisconnected(DisconnectCause cause)
	{
		if (State != RoomState.None) Fail(OnlineTexts.ErrorConnectionLost);
	}
}
