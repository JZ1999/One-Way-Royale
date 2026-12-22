using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using Unity.Services.Authentication;
using Unity.Services.Core;
using Unity.Services.Lobbies;
using Unity.Services.Multiplayer;
using UnityEngine;

/// <summary>
/// Rooms on Unity's servers: sign in, list, create, join and leave. A room is only an entry in the service; the
/// connection between the players (Relay) is opened later, when there are two. That way a host who switches apps to
/// send the code loses nothing: Relay forgets a silent device in 10 seconds, the room service takes minutes.
/// Every failure comes out as <see cref="OnlineException"/>.
/// </summary>
public sealed class RoomService
{
    const string VersionKey = "v", HostNameKey = "h", QuickKey = "q", PlayerNameKey = "n";
    const string NetworkKey = "_session_network";   // where the package announces the connection
    const float RateLimitPause = 2f;
    const int MaxTries = 4;
    const float CloseWaitSeconds = 4f;
    const int CloseTries = 6;

    /// <summary>The room we are in, or null.</summary>
    public ISession Room { get; private set; }

    /// <summary>Players or host of the room changed.</summary>
    public event Action Changed;
    /// <summary>The service took us out of the room.</summary>
    public event Action Lost;

    Task signingIn;
    static int entries;

    // ---------------------------------------------------------------- sign in
    /// <summary>Anonymous player, remembered by the device. Safe to call as often as needed.</summary>
    public Task SignInAsync()
    {
        // Shared: a second sign-in while one is running is an error for the service.
        if (signingIn == null || signingIn.IsCompleted) signingIn = DoSignInAsync();
        return signingIn;
    }

    static async Task DoSignInAsync()
    {
        try
        {
            if (UnityServices.State == ServicesInitializationState.Uninitialized)
            {
                var options = new InitializationOptions();
#if UNITY_EDITOR
                // Multiplayer Play Mode's players are copies in other folders and need their own identity.
                options.SetProfile("editor_" + Mathf.Abs(Application.dataPath.GetHashCode() % 10000));
#endif
                if (PageLife.Tab > 1) options.SetProfile("tab" + PageLife.Tab);   // two tabs can play together
                await UnityServices.InitializeAsync(options);
            }
            while (UnityServices.State == ServicesInitializationState.Initializing) await Task.Yield();
            // Expired: the phone slept longer than the sign-in lasts (one hour).
            if (!AuthenticationService.Instance.IsSignedIn || AuthenticationService.Instance.IsExpired)
                await AuthenticationService.Instance.SignInAnonymouslyAsync();
        }
        catch (Exception e) { throw Failure("Sign in", e); }
    }

    static string MyId => AuthenticationService.Instance.PlayerId;

    // ---------------------------------------------------------------- list
    /// <summary>Public rooms with a free place, the longest waiting first, without our own.</summary>
    public async Task<List<OpenRoom>> ListAsync()
    {
        IList<ISessionInfo> found = await QueryAsync();
        return found.Where(r => r.HostId != MyId).Select(ToOpenRoom).ToList();
    }

    async Task<IList<ISessionInfo>> QueryAsync()
    {
        await SignInAsync();
        try
        {
            var options = new QuerySessionsOptions
            {
                Count = 25,
                FilterOptions = new List<FilterOption>
                {
                    new FilterOption(FilterField.StringIndex1, OnlineRules.RoomPool, FilterOperation.Equal),
                    new FilterOption(FilterField.AvailableSlots, "0", FilterOperation.Greater),
                    new FilterOption(FilterField.IsLocked, "false", FilterOperation.Equal),
                },
                SortOptions = new List<SortOption> { new SortOption(SortOrder.Ascending, SortField.CreationTime) },
            };
            return (await Insist(() => MultiplayerService.Instance.QuerySessionsAsync(options))).Sessions;
        }
        catch (Exception e) { throw Failure("List", e); }
    }

    static OpenRoom ToOpenRoom(ISessionInfo room) => new OpenRoom
    {
        Id = room.Id,
        HostName = PlayerNames.ForDisplay(Read(room, HostNameKey)),
        Players = room.MaxPlayers - room.AvailableSlots,
        MaxPlayers = room.MaxPlayers,
    };

    static string Read(ISessionInfo room, string key) =>
        room.Properties != null && room.Properties.TryGetValue(key, out SessionProperty p) ? p.Value : null;

    // ---------------------------------------------------------------- enter
    /// <param name="quick">Opened by "Play now": its host may leave it to join another one (see <see cref="FindBetterRoomAsync"/>).</param>
    public async Task CreateAsync(string hostName, bool isPrivate, bool quick)
    {
        await SignInAsync();
        try
        {
            Track(await Insist(async () => (ISession)await MultiplayerService.Instance.CreateSessionAsync(new SessionOptions
            {
                Type = NextType(),
                MaxPlayers = OnlineRules.MaxPlayers,
                IsPrivate = isPrivate,   // private = never listed, only by its code
                PlayerProperties = MyProperties(hostName),
                SessionProperties = new Dictionary<string, SessionProperty>
                {
                    [VersionKey] = new SessionProperty(OnlineRules.RoomPool, VisibilityPropertyOptions.Public, PropertyIndex.String1),
                    [HostNameKey] = new SessionProperty(hostName),
                    [QuickKey] = new SessionProperty(quick ? "1" : "0"),
                },
            })));
        }
        catch (Exception e) { throw Failure("Create", e); }
    }

    public async Task JoinByIdAsync(string id, string playerName)
    {
        await SignInAsync();
        try
        {
            Track(await Insist(() => EnterAsync(
                () => MultiplayerService.Instance.JoinSessionByIdAsync(id, JoinOptions(playerName)),
                () => LobbyService.Instance.RemovePlayerAsync(id, MyId))));
        }
        catch (Exception e) { throw Failure("Join", e); }
    }

    public async Task JoinByCodeAsync(string code, string playerName)
    {
        await SignInAsync();
        try
        {
            Track(await Insist(() => EnterAsync(
                () => MultiplayerService.Instance.JoinSessionByCodeAsync(code, JoinOptions(playerName)),
                LeaveOldRoomsAsync)));
        }
        catch (Exception e) { throw Failure("Join by code", e); }

        // The list only shows rooms of our version, but a code opens any.
        if (Room.Properties.TryGetValue(VersionKey, out SessionProperty version) && version.Value == OnlineRules.RoomPool) return;
        await LeaveAsync();
        throw new OnlineException(OnlineTexts.ErrorVersion);
    }

    /// <summary>The service may still have us in the room from before a reload or a cut: we give up that place and enter again.</summary>
    static async Task<ISession> EnterAsync(Func<Task<ISession>> join, Func<Task> forgetOldPlace)
    {
        try { return await join(); }
        catch (SessionException e) when (e.Error == SessionError.SessionConflict)
        {
            await forgetOldPlace();
            return await join();
        }
    }

    static async Task LeaveOldRoomsAsync()
    {
        foreach (string id in await LobbyService.Instance.GetJoinedLobbiesAsync())
            await LobbyService.Instance.RemovePlayerAsync(id, MyId);
    }

    static JoinSessionOptions JoinOptions(string playerName) =>
        new JoinSessionOptions { Type = NextType(), PlayerProperties = MyProperties(playerName) };

    static Dictionary<string, PlayerProperty> MyProperties(string name) =>
        new Dictionary<string, PlayerProperty> { [PlayerNameKey] = new PlayerProperty(name, VisibilityPropertyOptions.Member) };

    // A name of our own for each entry; it never leaves this device. The package refuses a second session with a name
    // that is in use, and one it could not close (no network) keeps the name until the game restarts.
    static string NextType() => "owr-" + ++entries;

    /// <summary>
    /// For a room opened by "Play now" where nobody came: another room to move to, or null. Two players who tap at once
    /// find nothing and open a room each; only the newest one moves, so they do not just swap places.
    /// </summary>
    public async Task<string> FindBetterRoomAsync()
    {
        string myRoom = Room?.Id;
        IList<ISessionInfo> found = await QueryAsync();
        ISessionInfo mine = found.FirstOrDefault(r => r.Id == myRoom);
        if (mine == null) return null;   // too new to be in the list: next time
        return found.FirstOrDefault(r => r.HostId != MyId && (Read(r, QuickKey) != "1" || IsOlder(r, mine)))?.Id;
    }

    static bool IsOlder(ISessionInfo a, ISessionInfo b)
    {
        int byDate = a.Created.CompareTo(b.Created);
        return byDate != 0 ? byDate < 0 : string.CompareOrdinal(a.Id, b.Id) < 0;
    }

    // ---------------------------------------------------------------- inside
    /// <summary>Cleaned names, host first.</summary>
    public List<string> PlayerNamesInRoom()
    {
        if (Room == null) return new List<string>();
        return Room.Players.OrderByDescending(p => p.Id == Room.Host).Select(p => PlayerNames.ForDisplay(NameOf(p))).ToList();
    }

    static string NameOf(IReadOnlyPlayer player) =>
        player.Properties != null && player.Properties.TryGetValue(PlayerNameKey, out PlayerProperty name) ? name.Value : null;

    /// <summary>Id of the other player, or null.</summary>
    public string RivalId => Room?.Players.FirstOrDefault(p => p.Id != MyId)?.Id;

    /// <summary>The host left and we are the new one: the list must show our name.</summary>
    public Task TakeOverAsync(string hostName) => SaveAsync(host => host.SetProperty(HostNameKey, new SessionProperty(hostName)));

    /// <summary>Out of the list and closed for good, or strangers would drop into a race that already started.</summary>
    public Task CloseToStrangersAsync() => SaveAsync(host => { host.IsLocked = true; host.IsPrivate = true; });

    async Task SaveAsync(Action<IHostSession> change)
    {
        if (Room == null || !Room.IsHost) return;
        try
        {
            IHostSession host = Room.AsHost();
            change(host);
            await Insist(async () => { await host.SavePropertiesAsync(); return true; });
        }
        // Not fatal: a full room is not listed anyway.
        catch (Exception e) { Debug.LogWarning("[Online] Could not update the room: " + e.Message); }
    }

    public async Task RemoveAsync(string playerId)
    {
        try { await Room.AsHost().RemovePlayerAsync(playerId); }
        catch (Exception e) { Debug.LogWarning("[Online] Could not remove the player: " + e.Message); }   // usually already gone
    }

    /// <summary>Whether this device reaches the service now. Tells "the rival left" from "I lost the network".</summary>
    public async Task<bool> CanReachServerAsync(float seconds)
    {
        if (Application.internetReachability == NetworkReachability.NotReachable) return false;
        try { return await FrameWait.For(LobbyService.Instance.GetJoinedLobbiesAsync(), seconds); }
        catch (LobbyServiceException e) { return e.Reason != LobbyExceptionReason.NetworkError; }   // being refused is also an answer
        catch (Exception) { return false; }
    }

    // ---------------------------------------------------------------- connection
    public bool NetworkIsOpen => Room.Network.State == NetworkState.Started;
    public bool NetworkIsClosed => Room.Network.State == NetworkState.Stopped;

    /// <summary>Host only: opens the Relay connection. The guest's device connects by itself when the room announces it.</summary>
    public async Task OpenNetworkAsync()
    {
        ISession room = Room;
        try
        {
            await room.AsHost().Network.StartRelayNetworkAsync(new RelayNetworkOptions(region: null, preserveRegion: true));
            // In the log because it decides the lag, and nobody chooses it by hand.
            string network = room.Properties.TryGetValue(NetworkKey, out SessionProperty p) ? p.Value : "";
            Debug.Log("[Online] Relay open " + Regex.Match(network, "\"RelayRegion\":\"[^\"]*\"").Value);
        }
        catch (Exception e) { throw Failure("Open network", e); }
    }

    /// <summary>What the host published for its current connection; null while there is none. New each time it reopens.</summary>
    public string NetworkTicket => Room != null && Room.Properties.TryGetValue(NetworkKey, out SessionProperty p) ? p.Value : null;

    /// <summary>
    /// Guest only: tries the host's connection again after a failed attempt. The package retries only when the room
    /// changes, and a refresh counts as a change (it forgot the failed ticket, so it reads it as new).
    /// </summary>
    public async Task RetryJoinNetworkAsync()
    {
        try { await Room.RefreshAsync(); }
        catch (Exception e) { throw Failure("Refresh room", e); }
    }

    public async Task CloseNetworkAsync()
    {
        try { await Room.AsHost().Network.StopNetworkAsync(); }
        catch (Exception e) { throw Failure("Close network", e); }
    }

    // ---------------------------------------------------------------- leave
    /// <summary>Forgets the room at once and tells the service, waiting only a moment: with a bad network it goes on by itself.</summary>
    public async Task LeaveAsync()
    {
        ISession room = Room;
        Untrack();
        if (room != null) await FrameWait.For(CloseAsync(room), CloseWaitSeconds);
    }

    /// <summary>Insists for a while: a room we fail to leave stays in the list with nobody behind it.</summary>
    static async Task CloseAsync(ISession room)
    {
        for (int attempt = 1; attempt <= CloseTries; attempt++)
        {
            try { await room.LeaveAsync(); Debug.Log("[Online] Left the room"); return; }
            catch (SessionException e) when (e.Error == SessionError.SessionNotFound || e.Error == SessionError.Forbidden
                || e.Error == SessionError.NotInLobby || e.Error == SessionError.InvalidOperation) { return; }   // gone, or no longer ours
            catch (Exception e) { Debug.LogWarning("[Online] Leaving, try " + attempt + ": " + e.Message); }
            await FrameWait.Seconds(2f * attempt);
        }
    }

    void Track(ISession room)
    {
        Untrack();
        Room = room;
        room.Changed += OnChanged;
        room.RemovedFromSession += OnLost;
        room.Deleted += OnLost;
        Debug.Log("[Online] In room, host " + room.IsHost + ", players " + room.PlayerCount);
    }

    void Untrack()
    {
        if (Room == null) return;
        Room.Changed -= OnChanged;
        Room.RemovedFromSession -= OnLost;
        Room.Deleted -= OnLost;
        Room = null;
    }

    void OnChanged() => Changed?.Invoke();

    void OnLost()
    {
        Untrack();
        Lost?.Invoke();
    }

    // ---------------------------------------------------------------- errors
    /// <summary>Repeats what the service refused only for coming too fast.</summary>
    static async Task<T> Insist<T>(Func<Task<T>> request)
    {
        for (int attempt = 1; ; attempt++)
        {
            try { return await request(); }
            catch (SessionException e) when (e.Error == SessionError.RateLimitExceeded && attempt < MaxTries) { }
            await FrameWait.Seconds(RateLimitPause);
        }
    }

    /// <summary>Logs what really happened and returns the error with the text for the player.</summary>
    static OnlineException Failure(string doing, Exception e)
    {
        if (e is OnlineException known) return known;
        SessionError error = e is SessionException s ? s.Error : SessionError.Unknown;
        Debug.LogWarning("[Online] " + doing + " failed (" + e.GetType().Name + " " + error + "): " + e.Message);
        return new OnlineException(TextFor(error, e.Message ?? ""), e);
    }

    static string TextFor(SessionError error, string message)
    {
        bool Says(string word) => message.IndexOf(word, StringComparison.OrdinalIgnoreCase) >= 0;
        if (Says("locked")) return OnlineTexts.ErrorRoomStarted;
        if (Says("full")) return OnlineTexts.ErrorRoomFull;
        if (error == SessionError.SessionNotFound || error == SessionError.SessionDeleted || Says("not found")) return OnlineTexts.ErrorRoomGone;
        if (Says("network") || Says("timeout") || Says("resolve") || Says("connect")) return OnlineTexts.ErrorNoAnswer;
        return OnlineTexts.ErrorOther;
    }
}
