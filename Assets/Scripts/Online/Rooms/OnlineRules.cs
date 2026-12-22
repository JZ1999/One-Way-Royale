using System.Linq;

/// <summary>
/// Network rules shared by everything that creates or joins rooms: compatibility version and room codes.
/// No UnityEngine here, so it can be tested outside Unity.
/// </summary>
public static class OnlineRules
{
    /// <summary>
    /// Only players with the same number see each other's rooms and can play together.
    /// Raise it whenever a change breaks play between an old and a new build (messages of the match, room properties,
    /// player count); NOT on every store release, or updates would split the players.
    /// 3 = first one on Unity's servers (1 and 2 were on Photon).
    /// </summary>
    public const ushort NetworkVersion = 3;

    /// <summary>
    /// Property that every room carries; the list only asks for rooms with this same value.
    /// "rdy-3-online": Ready Dash rename (Photon builds used "rdy-1"), kept apart on purpose from
    /// the old One Way test builds ("owr-3") so a Ready Dash player never lands in a room of an older build.
    /// </summary>
    public static readonly string RoomPool = "rdy-" + NetworkVersion + "-online";

    /// <summary>The match is one against one: the track has the player's lane and one for the rival.</summary>
    public const int MaxPlayers = 2;

    /// <summary>Length of the codes that Unity's room service gives.</summary>
    public const int CodeLength = 6;

    /// <summary>Upper-cases and drops anything that cannot be part of a code (spaces, dashes).</summary>
    public static string CleanCode(string typed)
    {
        if (string.IsNullOrEmpty(typed)) return "";
        return new string(typed.ToUpperInvariant().Where(c => c >= 'A' && c <= 'Z' || c >= '0' && c <= '9').Take(CodeLength).ToArray());
    }

    public static bool IsCode(string text) => text != null && text.Length == CodeLength && CleanCode(text) == text;
}
