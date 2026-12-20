using System.Collections.Generic;
using System.Linq;
using Photon.Pun;
using Photon.Realtime;
using UnityEngine;

/// <summary>
/// Online screen of the main menu: keeps the list of open rooms up to date and turns taps into room actions.
/// Drawing is in <see cref="RoomBrowserView"/>; creating/joining is in <see cref="QuickStartLobbyController"/>.
/// </summary>
public class RoomsUI : MonoBehaviourPunCallbacks
{
    // Photon pushes the list right after joining the lobby. If nothing came in this time, there are no rooms.
    const float ListGraceSeconds = 2f;
    // Each manual refresh leaves and rejoins the lobby; this stops nervous tapping from flooding the server.
    const float RefreshCooldownSeconds = 1.5f;

    readonly RoomDirectory directory = new RoomDirectory();
    QuickStartLobbyController rooms;
    RoomBrowserView view;
    System.Action onClosed;

    bool isOpen;
    bool listReceived;
    bool connectionFailed;
    float lobbyJoinedAt;
    float nextRefreshAt;

    /// <summary>Opens the room list over the menu.</summary>
    /// <param name="closed">Called when the player goes back to the menu.</param>
    public void Open(System.Action closed)
    {
        if (view == null) BuildView();
        onClosed = closed;
        isOpen = true;
        view.gameObject.SetActive(true);
        OnlineConnection.Connect();
        EnterLobby();
        Redraw();
    }

    void BuildView()
    {
        rooms = FindFirstObjectByType<QuickStartLobbyController>(FindObjectsInactive.Include);
        rooms.Changed += Redraw;
        rooms.Failed += OnRoomFailed;

        view = RoomBrowserView.Create(OnlineUiTheme.Load());
        view.BackTapped += Close;
        view.RefreshTapped += Refresh;
        view.PlayNowTapped += rooms.JoinRandomOrCreateRoom;
        view.CreateTapped += rooms.CreateRoom;
        view.CodeEntered += rooms.JoinRoom;
        view.RoomTapped += rooms.JoinRoom;
        view.LeaveTapped += rooms.Leave;
    }

    void OnDestroy()
    {
        if (rooms == null) return;
        rooms.Changed -= Redraw;
        rooms.Failed -= OnRoomFailed;
    }

    void Update()
    {
        if (!isOpen) return;

        if (!listReceived && PhotonNetwork.InLobby && Time.unscaledTime > lobbyJoinedAt + ListGraceSeconds)
        {
            listReceived = true;
            Redraw();
        }
        if (Input.GetKeyDown(KeyCode.Escape)) GoBack();   // Android back button
    }

    void GoBack()
    {
        if (view.IsBusy) return;
        if (view.IsDialogOpen) view.CloseDialogs();
        else if (!view.IsWaiting) Close();
        else if (!rooms.IsRoomFull) rooms.Leave();
    }

    void Close()
    {
        isOpen = false;
        view.CloseDialogs();
        view.gameObject.SetActive(false);
        if (PhotonNetwork.InLobby) PhotonNetwork.LeaveLobby();   // stop receiving the list while nobody looks at it
        onClosed?.Invoke();
    }

    // ---------------------------------------------------------------- lobby
    void EnterLobby()
    {
        if (!isOpen || rooms.State != RoomState.None) return;
        if (PhotonNetwork.NetworkClientState != ClientState.ConnectedToMasterServer) return;
        ForgetList();
        PhotonNetwork.JoinLobby();
    }

    void Refresh()
    {
        if (Time.unscaledTime < nextRefreshAt) return;
        nextRefreshAt = Time.unscaledTime + RefreshCooldownSeconds;

        if (!PhotonNetwork.IsConnected)
        {
            connectionFailed = false;
            OnlineConnection.Connect();
        }
        else if (PhotonNetwork.InLobby)
        {
            // Photon only sends the complete list on joining: leave, and OnLeftLobby joins again.
            PhotonNetwork.LeaveLobby();
            ForgetList();
            lobbyJoinedAt = Time.unscaledTime;   // still "in the lobby" until Photon answers: restart the grace time
        }
        else EnterLobby();
        Redraw();
    }

    void ForgetList()
    {
        directory.Clear();
        listReceived = false;
    }

    public override void OnConnectedToMaster()
    {
        connectionFailed = false;
        EnterLobby();   // also runs after leaving a room
        Redraw();
    }

    public override void OnJoinedLobby()
    {
        lobbyJoinedAt = Time.unscaledTime;
        Redraw();
    }

    public override void OnLeftLobby()
    {
        EnterLobby();
        Redraw();
    }

    public override void OnRoomListUpdate(List<RoomInfo> roomList)
    {
        directory.Apply(roomList);
        listReceived = true;
        Redraw();
    }

    public override void OnDisconnected(DisconnectCause cause)
    {
        connectionFailed = true;
        ForgetList();
        Redraw();
    }

    // ---------------------------------------------------------------- rooms
    void OnRoomFailed(string roomName, string message)
    {
        if (roomName != null) directory.Remove(roomName);
        EnterLobby();
        Redraw();
        if (isOpen) view.ShowToast(message);
    }

    void Redraw()
    {
        if (!isOpen) return;
        view.SetBusy(rooms.State == RoomState.Entering);

        if (rooms.State == RoomState.Waiting && PhotonNetwork.CurrentRoom != null)
        {
            Room room = PhotonNetwork.CurrentRoom;
            List<string> names = PhotonNetwork.PlayerList.OrderByDescending(p => p.IsMasterClient)
                                              .Select(p => PlayerNames.ForDisplay(p.NickName)).ToList();
            view.ShowWaiting(room.Name, !room.IsVisible, names, room.MaxPlayers);
            return;
        }
        view.ShowList(ListState(), directory.Joinable().Select(ToRow).ToList(), CanEnterRooms());
    }

    /// <summary>Photon refuses room requests in the moments between states (joining the lobby, changing server).</summary>
    static bool CanEnterRooms() =>
        PhotonNetwork.NetworkClientState == ClientState.JoinedLobby
        || PhotonNetwork.NetworkClientState == ClientState.ConnectedToMasterServer;

    RoomListState ListState()
    {
        if (listReceived && PhotonNetwork.InLobby) return RoomListState.Ready;
        if (PhotonNetwork.IsConnectedAndReady) return RoomListState.Loading;
        bool offline = connectionFailed || Application.internetReachability == NetworkReachability.NotReachable;
        return offline ? RoomListState.Offline : RoomListState.Connecting;
    }

    static RoomRow ToRow(RoomInfo room) => new RoomRow
    {
        Code = room.Name,
        HostName = RoomDirectory.HostName(room),
        Players = room.PlayerCount,
        MaxPlayers = room.MaxPlayers,
    };
}
