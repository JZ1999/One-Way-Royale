using UnityEngine;

/// <summary>
/// Closes whatever online match is still open when the menu loads, no matter which button or notice brought the
/// player here. Lives in the MainMenu scene. The menu itself needs no connection: that starts on "Play Online".
/// </summary>
public class LeaveMatchOnMenu : MonoBehaviour
{
	void Start() => OnlineSession.LeaveIfAny();
}
