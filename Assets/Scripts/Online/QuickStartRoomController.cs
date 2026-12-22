using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>Loads the match scene. Both players load it: the host decides when, the guest on its message.</summary>
public class QuickStartRoomController : MonoBehaviour
{
	public int multiplayerSceneIndex;
	public MainMenuOnline mainMenuOnline;

	/// <summary>Host only.</summary>
	public void StartGame()
	{
		OnlineSession.Get().StartMatch();
		LoadMatch();
	}

	public void LoadMatch()
	{
		Debug.Log("[Online] Loading the match");
		SceneManager.LoadScene(multiplayerSceneIndex);
	}
}
