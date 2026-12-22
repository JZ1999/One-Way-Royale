using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using UnityEngine;

/// <summary>
/// The only online door of the game: rooms, connection with the rival and messages. Nothing outside this folder knows
/// about Unity's services. Created the first time somebody opens the online screen, and kept between scenes: a solo
/// player never connects to anything.
/// </summary>
public sealed class OnlineSession : MonoBehaviour
{
    const float HostAnswerSeconds = 12f;      // a guest in a public room whose host does not answer
    const float FriendAnswerSeconds = 180f;   // in a private one: the friend is coming back from the chat app
    const float RelinkSeconds = 5f;           // in the waiting room: for a player who dropped to be replaced or leave
    const float LinkSeconds = 20f;
    const float RetrySeconds = 2f;
    const float GuestRetrySeconds = 4f;       // a guest whose connection failed tries again this often
    const int MaxLinkFailures = 3;
    const float BetterRoomEverySeconds = 3f;
    const float ServerCheckSeconds = 4f;
    // While hidden the page keeps the connection alive, but not forever: somebody is waiting at the other end.
    const float PublicHiddenSeconds = 15f, PrivateHiddenSeconds = 180f, MatchHiddenSeconds = 60f;

    static OnlineSession instance;

    /// <summary>The session, created on first use.</summary>
    public static OnlineSession Get()
    {
        if (instance == null)
        {
            var root = new GameObject("Online Session");
            DontDestroyOnLoad(root);
            instance = root.AddComponent<OnlineSession>();
        }
        return instance;
    }

    /// <summary>In a room, waiting or playing. Creates nothing: the solo game asks this all the time.</summary>
    public static bool InRoom => instance != null && instance.rooms.Room != null;

    /// <summary>Closes the room and the connection, if there are any.</summary>
    public static void LeaveIfAny()
    {
        if (instance != null) instance.Leave();
    }

    readonly RoomService rooms = new RoomService();
    readonly HashSet<string> deadRooms = new HashSet<string>();   // did not answer; the service lists them for up to half a minute
    MatchLink link;
    Task leaving = Task.CompletedTask;

    int visit;              // changes with every room: late answers of an old one are ignored
    bool inMatch;
    bool wasHost;
    bool quickRoom;         // opened by "Play now": may move to another one
    float nextBetterRoomAt;
    bool changingNetwork;   // a request that changes the connection of the room is running
    string linkedRival;     // for whom the host opened the connection
    float linkDeadline;     // when to stop waiting for the other end
    int linkFailures;
    string reopenedFor;     // host: the rival for whom the connection was already opened a second time
    string seenTicket;      // guest: the host's connection we last saw announced
    float nextGuestRetryAt;
    DateTime lastFrame = DateTime.UtcNow;
    float hiddenSince = -1;
    bool pausedByHiding;

    // ---------------------------------------------------------------- what the game sees
    /// <summary>Players, host or connection of the room changed.</summary>
    public event Action Changed;
    /// <summary>The waiting room is over for us; text for the player.</summary>
    public event Action<string> RoomLost;
    /// <summary>Guest: the host started the match, load its scene.</summary>
    public event Action MatchStarted;
    /// <summary>In a match, the rival is gone and we are fine.</summary>
    public event Action RivalLeft;
    /// <summary>In a match, our own connection was lost.</summary>
    public event Action ConnectionLost;
    /// <summary>The rival answered this ping (see LagProbe).</summary>
    public event Action<int> PongReceived;

    public bool IsHost => rooms.Room != null && rooms.Room.IsHost;
    public bool IsPrivate => rooms.Room != null && rooms.Room.IsPrivate;
    public string Code => rooms.Room?.Code ?? "";
    public bool IsFull => rooms.Room != null && rooms.Room.PlayerCount >= rooms.Room.MaxPlayers;
    /// <summary>The rival is connected: the match can start.</summary>
    public bool IsLinked => link.IsConnected;
    /// <summary>Changing from one room to another by itself ("Play now").</summary>
    public bool IsMoving { get; private set; }
    /// <summary>Seconds, the same on both devices.</summary>
    public double Clock => link.Clock;
    /// <summary>Cleaned names, host first.</summary>
    public List<string> PlayerNamesInRoom() => rooms.PlayerNamesInRoom();

    void Awake()
    {
        PageLife.Watch();
        link = new MatchLink();
        link.Dropped += OnLinkDropped;
        link.StartReceived += OnStartReceived;
        link.PongReceived += number => PongReceived?.Invoke(number);
        rooms.Changed += () => Changed?.Invoke();
        rooms.Lost += OnRoomClosed;
    }

    // ---------------------------------------------------------------- rooms
    /// <summary>Public rooms that can be joined, the longest waiting first.</summary>
    /// <exception cref="OnlineException">No answer from the service.</exception>
    public async Task<List<OpenRoom>> ListAsync() =>
        (await rooms.ListAsync()).Where(r => !deadRooms.Contains(r.Id)).ToList();

    public Task CreateAsync(bool isPrivate) => EnterAsync(() => rooms.CreateAsync(LocalPlayerName.Get(), isPrivate, quick: false));

    public Task JoinAsync(string roomId) => EnterAsync(() => rooms.JoinByIdAsync(roomId, LocalPlayerName.Get()));

    public Task JoinByCodeAsync(string code) => EnterAsync(() => rooms.JoinByCodeAsync(code, LocalPlayerName.Get()));

    /// <summary>"Play now": the room that has waited longest, or a new public one.</summary>
    public Task PlayNowAsync() => EnterAsync(async () =>
    {
        foreach (OpenRoom room in await ListAsync())
        {
            try { await rooms.JoinByIdAsync(room.Id, LocalPlayerName.Get()); return; }
            catch (OnlineException) { deadRooms.Add(room.Id); }   // just filled up or closed: the next one
        }
        await OpenQuickRoomAsync();
    });

    async Task OpenQuickRoomAsync()
    {
        await rooms.CreateAsync(LocalPlayerName.Get(), isPrivate: false, quick: true);
        quickRoom = true;
        nextBetterRoomAt = Time.unscaledTime + BetterRoomEverySeconds;
    }

    async Task EnterAsync(Func<Task> enter)
    {
        Leave();
        int thisVisit = visit;
        await leaving;   // the old room must be closed first, or the service mixes both
        await enter();
        if (thisVisit != visit)
        {
            // The player gave up meanwhile: do not drag them in.
            await rooms.LeaveAsync();
            throw new OnlineException(OnlineTexts.ErrorNoAnswer);
        }
        BeginWaiting();
    }

    void BeginWaiting()
    {
        wasHost = IsHost;
        linkedRival = reopenedFor = seenTicket = null;
        linkFailures = 0;
        linkDeadline = Time.unscaledTime + (IsPrivate ? FriendAnswerSeconds : HostAnswerSeconds);
        Changed?.Invoke();
    }

    /// <summary>Leaves the room and hangs up. Nothing is announced: whoever asks already knows.</summary>
    public void Leave()
    {
        visit++;
        inMatch = quickRoom = IsMoving = false;
        hiddenSince = -1;
        PauseRace(false);
        link.Close();
        if (rooms.Room != null) leaving = rooms.LeaveAsync();
    }

    void LoseRoom(string reason)
    {
        // Trace of the way out: the harness saw a guest page die somewhere after this (case "muerto").
        Debug.Log("[Online] Out of the room: " + reason);
        Leave();
        RoomLost?.Invoke(reason);
    }

    // ---------------------------------------------------------------- match
    /// <summary>Host only: closes the room to others and tells the guest to load the match scene.</summary>
    public void StartMatch()
    {
        inMatch = true;
        link.Send(new MatchPacket { Type = MatchMessage.Start });
        _ = rooms.CloseToStrangersAsync();
    }

    void OnStartReceived()
    {
        if (IsHost || inMatch) return;   // only the host gives the start
        inMatch = true;
        MatchStarted?.Invoke();
    }

    public void Send(MatchPacket packet) => link.Send(packet);

    /// <summary>Who gets the messages of the match (null = nobody). Those that came while the scene was loading are kept for it.</summary>
    public void SetListener(Action<MatchPacket> onMessage) => link.SetListener(onMessage);

    // ---------------------------------------------------------------- losing somebody
    async void OnLinkDropped(bool ownFault)
    {
        Debug.Log("[Online] Connection with the rival dropped, own fault " + ownFault);
        if (!inMatch)
        {
            linkDeadline = Time.unscaledTime + RelinkSeconds;   // KeepWaitingRoom decides: replaced, promoted to host or out
            Changed?.Invoke();
            return;
        }
        // Silence looks the same whoever caused it: without asking, both players would read "you win".
        int thisVisit = visit;
        bool fine = !ownFault && await rooms.CanReachServerAsync(ServerCheckSeconds);
        if (thisVisit == visit && inMatch) EndMatch(fine);
    }

    void EndMatch(bool iAmFine)
    {
        Leave();
        if (iAmFine) RivalLeft?.Invoke();
        else ConnectionLost?.Invoke();
    }

    void OnRoomClosed()
    {
        // In a match the connection decides: the service can drop a room whose players are still racing.
        if (!inMatch) LoseRoom(OnlineTexts.ErrorConnectionLost);
    }

    // ---------------------------------------------------------------- every frame
    void Update()
    {
        DateTime now = DateTime.UtcNow;   // Unity's own clocks stop while a phone keeps the game in the background
        double gapMs = (now - lastFrame).TotalMilliseconds;
        lastFrame = now;

        bool online = InRoom || inMatch;
        PageLife.KeepRunningHidden(online);
        if (!online) return;

        if (PageLife.Closing)
        {
            link.Close();
        }
        else if (inMatch && gapMs > MatchLink.SilenceLimitMs)
        {
            Debug.Log("[Online] Away for " + (int)gapMs + " ms: out of the match");
            EndMatch(false);
        }
        else if (link.IsConnected && !PageLife.SocketOpen)
        {
            link.Close();
            OnLinkDropped(true);
        }
        else if (!HiddenTooLong() && !inMatch && !IsMoving)
        {
            KeepWaitingRoom();
        }
    }

    /// <summary>Pauses the race while the page is hidden. True when it lasted too long, and then the room is gone.</summary>
    bool HiddenTooLong()
    {
        bool hidden = PageLife.Hidden;
        PauseRace(hidden && inMatch);
        if (!hidden) { hiddenSince = -1; return false; }

        if (hiddenSince < 0) hiddenSince = Time.unscaledTime;
        float limit = inMatch ? MatchHiddenSeconds : IsPrivate ? PrivateHiddenSeconds : PublicHiddenSeconds;
        if (Time.unscaledTime - hiddenSince < limit) return false;

        if (inMatch) EndMatch(false);
        else LoseRoom(OnlineTexts.ErrorAway);
        return true;
    }

    // The frames that keep a hidden page connected must not run the race: nobody is looking at it.
    void PauseRace(bool pause)
    {
        if (pause == pausedByHiding) return;
        pausedByHiding = pause;
        Time.timeScale = pause ? 0 : 1;
    }

    /// <summary>Keeps the waiting room in order: connects whoever enters and notices whoever leaves.</summary>
    void KeepWaitingRoom()
    {
        if (link.IsConnected) linkDeadline = Time.unscaledTime + RelinkSeconds;
        if (IsHost && !wasHost)
        {
            wasHost = true;   // the host left and the service chose us
            _ = rooms.TakeOverAsync(LocalPlayerName.Get());
        }
        if (changingNetwork) return;

        if (IsHost) KeepHosting();
        else KeepJoining();
    }

    void KeepJoining()
    {
        float now = Time.unscaledTime;
        string ticket = rooms.NetworkTicket;
        if (ticket != seenTicket)
        {
            seenTicket = ticket;
            // The host just opened a connection for us, so it is alive: give the connection its own time.
            if (ticket != null) linkDeadline = Mathf.Max(linkDeadline, now + LinkSeconds);
        }
        if (now > linkDeadline)
        {
            deadRooms.Add(rooms.Room.Id);
            LoseRoom(OnlineTexts.ErrorHostSilent);
        }
        else if (!link.IsConnected && ticket != null && rooms.NetworkIsClosed && now > nextGuestRetryAt)
        {
            // Our attempt failed (busy device, slow handshake) and the package would wait for the room to change.
            nextGuestRetryAt = now + GuestRetrySeconds;
            Debug.Log("[Online] Connection to the host failed: trying again");
            ChangeNetwork(rooms.RetryJoinNetworkAsync);
        }
    }

    void KeepHosting()
    {
        string rival = rooms.RivalId;
        if (rooms.NetworkIsOpen)
        {
            if (rival != linkedRival) ChangeNetwork(rooms.CloseNetworkAsync);   // each rival gets a fresh connection
            else if (Time.unscaledTime > linkDeadline)
            {
                linkDeadline = Time.unscaledTime + LinkSeconds;
                if (reopenedFor != rival)
                {
                    // Once more with a fresh connection: our own Relay allocation may be the bad one.
                    reopenedFor = rival;
                    ChangeNetwork(rooms.CloseNetworkAsync);
                }
                else ChangeNetwork(() => rooms.RemoveAsync(rival));   // still in the room, but their device is dead
            }
        }
        else if (rooms.NetworkIsClosed && rival != null)
        {
            linkedRival = rival;
            linkDeadline = Time.unscaledTime + LinkSeconds;
            ChangeNetwork(rooms.OpenNetworkAsync);
        }
        else if (rival == null && quickRoom && Time.unscaledTime > nextBetterRoomAt)
        {
            LookForBetterRoom();
        }
    }

    async void ChangeNetwork(Func<Task> change)
    {
        int thisVisit = visit;
        changingNetwork = true;
        try
        {
            await change();
            if (thisVisit == visit) linkFailures = 0;
        }
        catch (OnlineException e)
        {
            if (thisVisit != visit) return;
            if (++linkFailures >= MaxLinkFailures) LoseRoom(e.Message);
            else await FrameWait.Seconds(RetrySeconds);
        }
        finally { changingNetwork = false; }
    }

    /// <summary>Alone in a room of "Play now": moves to another one when the service lists it.</summary>
    async void LookForBetterRoom()
    {
        nextBetterRoomAt = Time.unscaledTime + BetterRoomEverySeconds;
        int thisVisit = visit;
        try
        {
            string better = await rooms.FindBetterRoomAsync();
            if (better == null || deadRooms.Contains(better) || thisVisit != visit || rooms.RivalId != null) return;

            IsMoving = true;
            Changed?.Invoke();
            await MoveAsync(better, thisVisit);
            if (thisVisit != visit) { await rooms.LeaveAsync(); return; }
            IsMoving = false;
            BeginWaiting();
        }
        catch (OnlineException e)
        {
            // Not finding one is normal; being left without a room is not.
            if (thisVisit == visit && IsMoving) LoseRoom(e.Message);
        }
    }

    async Task MoveAsync(string roomId, int thisVisit)
    {
        quickRoom = false;
        await rooms.LeaveAsync();
        try { await rooms.JoinByIdAsync(roomId, LocalPlayerName.Get()); }
        catch (OnlineException)
        {
            deadRooms.Add(roomId);
            if (thisVisit == visit) await OpenQuickRoomAsync();
        }
    }
}
