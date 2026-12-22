using System;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.UI;

public enum RoomState { None, Entering, Waiting }

/// <summary>
/// Creates, joins and leaves rooms from the menu. Reports through <see cref="Changed"/> and <see cref="Failed"/>;
/// it draws nothing. The match itself is started by <see cref="MainMenuOnline"/> when both players are connected.
/// </summary>
public class QuickStartLobbyController : MonoBehaviour
{
	const float EnterTimeoutSeconds = 25f;

	public GameObject quickStartButton;
	public GameObject quickCancelButton;
	public GameObject masterObject;
	public GameObject UIOnline;

	/// <summary>The state or the players of the room changed.</summary>
	public event Action Changed;
	/// <summary>Could not enter, or the room was lost; text for the player.</summary>
	public event Action<string> Failed;

	public RoomState State { get; private set; }

	OnlineSession session;
	float enterDeadline;

	void Start()
	{
		// Always tappable: without internet the room screen explains it, a grey button does not.
		quickStartButton.GetComponent<Button>().interactable = true;
	}

	void OnDestroy()
	{
		if (session == null) return;
		session.Changed -= OnSessionChanged;
		session.RoomLost -= Fail;
	}

	void Update()
	{
		if (State != RoomState.Entering || Time.unscaledTime < enterDeadline) return;
		session.Leave();   // a late answer must not drag the player in
		Fail(OnlineTexts.ErrorNoAnswer);
	}

	/// <summary>The scene outlives no session and the session outlives the scene: connected the first time it is needed.</summary>
	OnlineSession Session()
	{
		if (session != null) return session;
		session = OnlineSession.Get();
		session.Changed += OnSessionChanged;
		session.RoomLost += Fail;
		return session;
	}

	// ---------------------------------------------------------------- actions
	/// <summary>"Play now": any open public room, or a new public one.</summary>
	public void JoinRandomOrCreateRoom() => Enter(s => s.PlayNowAsync());

	/// <summary>Creates a public room (kept without parameters: the scene's old button calls it by name).</summary>
	public void CreateRoom() => CreateRoom(false);

	public void CreateRoom(bool isPrivate) => Enter(s => s.CreateAsync(isPrivate));

	/// <summary>Joins a room of the list.</summary>
	public void JoinRoom(string roomId) => Enter(s => s.JoinAsync(roomId));

	/// <summary>Joins any room, also a private one, by the code its host shares.</summary>
	public void JoinByCode(string code) => Enter(s => s.JoinByCodeAsync(code));

	public void Leave()
	{
		if (session != null) session.Leave();
		SetState(RoomState.None);
	}

	/// <summary>Old "Cancel" button of the scene.</summary>
	public void QuickCancel() => Leave();

	async void Enter(Func<OnlineSession, Task> request)
	{
		if (State != RoomState.None) return;   // double tap
		enterDeadline = Time.unscaledTime + EnterTimeoutSeconds;
		SetState(RoomState.Entering);
		float mine = enterDeadline;
		try
		{
			await request(Session());
			if (IsCurrent(mine)) SetState(RoomState.Waiting);
		}
		catch (OnlineException e)
		{
			if (IsCurrent(mine)) Fail(e.Message);
		}
	}

	/// <summary>False when the attempt timed out, was replaced by another one or the menu is gone.</summary>
	bool IsCurrent(float deadline) => this != null && State == RoomState.Entering && enterDeadline == deadline;

	void Fail(string message)
	{
		SetState(RoomState.None);
		Failed?.Invoke(message);
	}

	void SetState(RoomState state)
	{
		State = state;
		Changed?.Invoke();
	}

	void OnSessionChanged() => Changed?.Invoke();
}
