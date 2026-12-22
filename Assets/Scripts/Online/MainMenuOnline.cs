using UnityEngine;

/// <summary>Starts the match from the waiting room as soon as both players are connected.</summary>
public class MainMenuOnline : MonoBehaviour
{
    public GameObject UICapacity;
    public QuickStartRoomController QuickStartRoomController;
    public QuickStartLobbyController quickStartLobbyController;

    private const float StartDelaySeconds = 1.2f;
    private const float NotReady = -1f;
    private bool isStartingGame = false;
    private float readySince = NotReady;   // unscaled time when both were connected
    private OnlineSession session;

    void OnDestroy()
    {
        if (session != null) session.MatchStarted -= QuickStartRoomController.LoadMatch;
    }

    void Update()
    {
        if (isStartingGame || quickStartLobbyController.State != RoomState.Waiting) return;
        if (session == null)
        {
            session = OnlineSession.Get();
            session.MatchStarted += QuickStartRoomController.LoadMatch;   // guest
        }

        if (!session.IsFull || !session.IsLinked)
        {
            readySince = NotReady;
            return;
        }

        // Short wait: both players see "rival found", and if one drops right at that moment
        // the other goes back to waiting instead of racing alone.
        if (readySince < 0) readySince = Time.unscaledTime;
        if (Time.unscaledTime - readySince < StartDelaySeconds) return;

        // Only the host starts. Letting each device decide with its own, possibly late, view of the room
        // made the two players enter the match at visibly different times.
        if (session.IsHost)
        {
            isStartingGame = true;
            QuickStartRoomController.StartGame();
        }
    }
}
