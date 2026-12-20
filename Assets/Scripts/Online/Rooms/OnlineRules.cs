using System;
using System.Linq;
using Photon.Realtime;
using Hashtable = ExitGames.Client.Photon.Hashtable;

/// <summary>
/// Network rules shared by everything that creates or joins rooms: compatibility version,
/// room codes and room options. No UnityEngine here, so it can be tested outside Unity.
/// </summary>
public static class OnlineRules
{
    /// <summary>
    /// Photon only lets clients with the same AppVersion see each other.
    /// Raise it whenever a change breaks play between an old and a new build
    /// (RPCs, room properties, player count); NOT on every store release, or updates would split the players.
    /// </summary>
    public const string NetworkVersion = "owr-2";

    /// <summary>Room property with the host's name. Published to the lobby so the list can show it.</summary>
    public const string HostNameKey = "h";

    public const int CodeLength = 5;

    // No 0/O, 1/I/L: codes are read aloud and typed by hand.
    const string CodeAlphabet = "23456789ABCDEFGHJKMNPQRSTUVWXYZ";

    static readonly Random random = new Random();

    /// <summary>The code IS the Photon room name, so joining by code needs no search and no extra service.</summary>
    public static string NewCode()
    {
        var code = new char[CodeLength];
        for (int i = 0; i < code.Length; i++) code[i] = CodeAlphabet[random.Next(CodeAlphabet.Length)];
        return new string(code);
    }

    /// <summary>Upper-cases and drops anything that cannot be part of a code (spaces, dashes, look-alikes).</summary>
    public static string CleanCode(string typed)
    {
        if (string.IsNullOrEmpty(typed)) return "";
        return new string(typed.ToUpperInvariant().Where(c => CodeAlphabet.IndexOf(c) >= 0).Take(CodeLength).ToArray());
    }

    public static bool IsCode(string text) => text != null && text.Length == CodeLength && CleanCode(text) == text;

    /// <param name="isPrivate">Private rooms are invisible: never listed and never picked by "Play now".</param>
    public static RoomOptions NewRoomOptions(string hostName, int maxPlayers, bool isPrivate)
    {
        return new RoomOptions
        {
            IsVisible = !isPrivate,
            IsOpen = true,
            MaxPlayers = (byte)maxPlayers,
            CustomRoomProperties = new Hashtable { { HostNameKey, hostName } },
            CustomRoomPropertiesForLobby = new[] { HostNameKey },
        };
    }
}
