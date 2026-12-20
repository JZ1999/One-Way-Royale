using System.Collections.Generic;
using System.Linq;
using Photon.Realtime;

/// <summary>
/// Local copy of the public room list. Photon sends the full list once, when joining the lobby, and after that
/// ONLY the rooms that changed; drawing each update as if it were complete made rooms vanish from the screen.
/// </summary>
public class RoomDirectory
{
    readonly List<RoomInfo> rooms = new List<RoomInfo>();   // oldest first: rows do not jump around on updates

    /// <summary>Merges a (partial) update from OnRoomListUpdate.</summary>
    public void Apply(IEnumerable<RoomInfo> changes)
    {
        foreach (RoomInfo change in changes)
        {
            int index = rooms.FindIndex(r => r.Name == change.Name);
            if (change.RemovedFromList)
            {
                if (index >= 0) rooms.RemoveAt(index);
            }
            else if (index >= 0) rooms[index] = change;
            else rooms.Add(change);
        }
    }

    /// <summary>Drops a room we just learned is not joinable, without waiting for Photon's next update.</summary>
    public void Remove(string roomName) => rooms.RemoveAll(r => r.Name == roomName);

    /// <summary>Call when leaving the lobby or losing the connection: missed updates would leave ghost rooms.</summary>
    public void Clear() => rooms.Clear();

    /// <summary>Rooms that can be entered right now: visible, open (not started) and with a free place.</summary>
    public List<RoomInfo> Joinable() => rooms.Where(IsJoinable).ToList();

    static bool IsJoinable(RoomInfo room) =>
        room.IsOpen && room.IsVisible && room.PlayerCount > 0
        && room.MaxPlayers > 0 && room.PlayerCount < room.MaxPlayers
        && OnlineRules.IsCode(room.Name);

    /// <summary>Host name to show for a room, cleaned (it was written by another device).</summary>
    public static string HostName(RoomInfo room) =>
        PlayerNames.ForDisplay(room.CustomProperties[OnlineRules.HostNameKey] as string);
}
