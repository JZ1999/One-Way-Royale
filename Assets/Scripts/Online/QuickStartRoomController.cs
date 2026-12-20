using Photon.Pun;
using UnityEngine;

public class QuickStartRoomController : MonoBehaviourPunCallbacks
{

	public int multiplayerSceneIndex;
	public MainMenuOnline mainMenuOnline;

	public override void OnEnable()
	{
		base.OnEnable();
		PhotonNetwork.AddCallbackTarget(this);
	}

	public override void OnDisable()
	{
		base.OnDisable();
		PhotonNetwork.RemoveCallbackTarget(this);
	}

	public override void OnJoinedRoom()
	{
		base.OnJoinedRoom();
		Debug.Log(PhotonNetwork.LocalPlayer.ActorNumber);
		Debug.Log("Joined room");

		if (!PhotonNetwork.IsMasterClient)
		{
			//StartGame();
			mainMenuOnline.PlayerIsReady();
		}
			
	}

	public void StartGame()
	{
		Debug.Log("Starting Game");
		// Out of the list and closed for good: otherwise, when a player leaves mid-match,
		// the room shows up again as 1/2 and strangers drop into a finished race.
		PhotonNetwork.CurrentRoom.IsOpen = false;
		PhotonNetwork.CurrentRoom.IsVisible = false;
		PhotonNetwork.LoadLevel(multiplayerSceneIndex);	
	}
}
