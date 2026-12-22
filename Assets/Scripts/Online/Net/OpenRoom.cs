/// <summary>A public room of the list that still has a free place.</summary>
public struct OpenRoom
{
    public string Id;
    public string HostName;   // cleaned: it was written by another device
    public int Players;
    public int MaxPlayers;
}

/// <summary>An online action failed. Message is safe to show to the player.</summary>
public sealed class OnlineException : System.Exception
{
    public OnlineException(string message, System.Exception inner = null) : base(message, inner) { }
}
