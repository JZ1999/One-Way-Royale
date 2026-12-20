using System.Collections;
using Photon.Pun;
using UnityEngine;

public class NetworkManager : MonoBehaviourPunCallbacks
{
	// Without a pause, having no internet means one failed attempt after another, non-stop.
	const float ReconnectDelaySeconds = 3f;

	void Start()
	{
		OnlineConnection.Connect();
	}

	public override void OnConnectedToMaster()
	{
		base.OnConnectedToMaster();
		Debug.LogWarning("Connected " + PhotonNetwork.CloudRegion);
		PhotonNetwork.AutomaticallySyncScene = true;
	}

	// Self-heal if Photon drops while sitting in the menu (eg. socket errors) instead
	// of leaving "Play Online" stuck unusable until the player reloads the scene.
	public override void OnDisconnected(Photon.Realtime.DisconnectCause cause)
	{
		base.OnDisconnected(cause);
		Debug.LogWarning("Photon disconnected (" + cause + "). Reconnecting.");
		StopAllCoroutines();
		StartCoroutine(ReconnectLater());
	}

	private IEnumerator ReconnectLater()
	{
		// Realtime: GameManager leaves timeScale at 0 after a pause.
		yield return new WaitForSecondsRealtime(ReconnectDelaySeconds);
		OnlineConnection.Connect();
	}
}
