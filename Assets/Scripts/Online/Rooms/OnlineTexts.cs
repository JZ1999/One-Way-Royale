/// <summary>All texts of the online screens, together so they can be translated. English like the rest of the game.</summary>
public static class OnlineTexts
{
    public const string Title = "PLAY ONLINE";
    public const string Refresh = "REFRESH";
    public const string OpenRooms = "OPEN ROOMS";
    public const string Join = "JOIN";
    public const string PlayNow = "PLAY NOW";
    public const string CreateRoom = "CREATE ROOM";
    public const string EnterCode = "ENTER CODE";
    public const string Back = "<";
    public const string Cancel = "CANCEL";
    public const string TryAgain = "TRY AGAIN";

    public const string ConnectingTitle = "Connecting...";
    public const string LoadingTitle = "Looking for rooms...";
    public const string EmptyTitle = "No open rooms yet";
    public const string EmptyBody = "Tap PLAY NOW and the next player will find you.";
    public const string OfflineTitle = "No connection";
    public const string OfflineBody = "Check your internet. We keep trying to reconnect.";

    public const string CreateTitle = "NEW ROOM";
    public const string Public = "PUBLIC";
    public const string PublicHelp = "Anyone can see it and join.";
    public const string Private = "PRIVATE";
    public const string PrivateHelp = "Hidden. Only friends with the code can join.";
    public const string Create = "CREATE";

    public const string CodeTitle = "FRIEND'S CODE";
    public const string CodeHint = "6 LETTERS OR NUMBERS";

    public const string WaitingTitle = "WAITING FOR A RIVAL";
    public const string WaitingPublic = "Your room is in the public list.";
    public const string WaitingPrivate = "Send this code to your friend.";
    public const string FullTitle = "RIVAL FOUND!";
    public const string FullBody = "Connecting...";
    public const string ReadyBody = "Get ready...";
    public const string CodeLabel = "ROOM CODE";
    public const string CopyCode = "COPY CODE";
    public const string CodeCopied = "Code copied";
    public const string FreePlace = "Free place";
    public const string Leave = "LEAVE ROOM";
    public const string Entering = "Entering...";

    public const string ErrorRoomFull = "That room just filled up. Pick another one.";
    public const string ErrorRoomStarted = "That match already started. Pick another one.";
    public const string ErrorRoomGone = "That room no longer exists.";
    public const string ErrorNoAnswer = "The server did not answer. Try again.";
    public const string ErrorConnectionLost = "Connection lost.";
    public const string ErrorHostSilent = "The other player did not answer. Pick another room.";
    public const string ErrorAway = "You were away too long. The room was closed.";
    public const string ErrorVersion = "That room uses another version of the game. Update both.";
    public const string ErrorOther = "Could not enter. Try again.";

    public const string WinTitle = "YOU WIN!";
    public const string LoseTitle = "YOU LOSE";
    public const string TieTitle = "TIE!";
    public const string TieBody = "You both crashed at the same time.";
    public const string RivalLeftTitle = "YOUR RIVAL LEFT";
    public const string RivalLeftWin = "You win!";
    public const string RivalNotReadyTitle = "YOUR RIVAL DID NOT LOAD";
    public const string ConnectionLostTitle = "CONNECTION LOST";
    public const string BackToMenu = "Back to the menu...";

    public static string Players(int count, int max) => count + "/" + max + " players";
}
