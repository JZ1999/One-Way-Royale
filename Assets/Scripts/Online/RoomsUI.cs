using System.Collections.Generic;
using System.Linq;
using UnityEngine;

/// <summary>
/// Online screen of the main menu: keeps the list of open rooms up to date and turns taps into room actions.
/// Drawing is in <see cref="RoomBrowserView"/>; creating/joining is in <see cref="QuickStartLobbyController"/>.
/// </summary>
public class RoomsUI : MonoBehaviour
{
    // The service answers questions, it does not push the list: we ask again while somebody looks at it.
    const float ListEverySeconds = 4f;
    const float RetryOfflineSeconds = 3f;
    // One question per second is the service's limit; this also stops nervous tapping.
    const float RefreshCooldownSeconds = 1.5f;

    QuickStartLobbyController rooms;
    RoomBrowserView view;
    System.Action onClosed;

    bool isOpen;
    bool asking;
    float nextAskAt;
    float nextRefreshAt;
    RoomListState listState = RoomListState.Connecting;
    List<OpenRoom> openRooms = new List<OpenRoom>();

    /// <summary>Opens the room list over the menu.</summary>
    /// <param name="closed">Called when the player goes back to the menu.</param>
    public void Open(System.Action closed)
    {
        if (view == null) BuildView();
        onClosed = closed;
        isOpen = true;
        view.gameObject.SetActive(true);
        ForgetList();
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
        view.CodeEntered += rooms.JoinByCode;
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
        if (!asking && rooms.State == RoomState.None && Time.unscaledTime > nextAskAt) AskForList();
        if (Input.GetKeyDown(KeyCode.Escape)) GoBack();   // Android back button
    }

    void GoBack()
    {
        if (view.IsBusy) return;
        if (view.IsDialogOpen) view.CloseDialogs();
        else if (!view.IsWaiting) Close();
        else if (view.CanLeave) rooms.Leave();
    }

    void Close()
    {
        isOpen = false;
        view.CloseDialogs();
        view.gameObject.SetActive(false);
        onClosed?.Invoke();
    }

    // ---------------------------------------------------------------- list
    async void AskForList()
    {
        asking = true;
        float wait = ListEverySeconds;
        try
        {
            List<OpenRoom> answer = await OnlineSession.Get().ListAsync();
            if (this == null) return;   // the menu was closed meanwhile
            if (listState != RoomListState.Ready) Debug.Log("[Online] Room list ready");
            openRooms = answer;
            listState = RoomListState.Ready;
        }
        catch (OnlineException)
        {
            if (this == null) return;
            openRooms.Clear();   // old rooms would look joinable
            listState = RoomListState.Offline;
            wait = RetryOfflineSeconds;
        }
        asking = false;
        nextAskAt = Time.unscaledTime + wait;
        Redraw();
    }

    void Refresh()
    {
        if (Time.unscaledTime < nextRefreshAt) return;
        nextRefreshAt = Time.unscaledTime + RefreshCooldownSeconds;
        ForgetList();
        Redraw();
    }

    void ForgetList()
    {
        openRooms.Clear();
        listState = listState == RoomListState.Ready ? RoomListState.Loading : RoomListState.Connecting;
        nextAskAt = 0;
    }

    // ---------------------------------------------------------------- rooms
    void OnRoomFailed(string message)
    {
        ForgetList();   // the room that failed must not stay there
        Redraw();
        if (isOpen) view.ShowToast(message);
    }

    void Redraw()
    {
        if (!isOpen) return;
        OnlineSession session = rooms.State == RoomState.Waiting ? OnlineSession.Get() : null;
        view.SetBusy(rooms.State == RoomState.Entering || session != null && session.IsMoving);

        if (session == null)
        {
            bool canEnter = listState == RoomListState.Ready || listState == RoomListState.Loading;
            view.ShowList(listState, openRooms.Select(ToRow).ToList(), canEnter);
        }
        else if (OnlineSession.InRoom)
        {
            view.ShowWaiting(session.Code, session.IsPrivate, session.PlayerNamesInRoom(), OnlineRules.MaxPlayers, session.IsLinked);
        }
    }

    static RoomRow ToRow(OpenRoom room) => new RoomRow
    {
        Id = room.Id,
        HostName = room.HostName,
        Players = room.Players,
        MaxPlayers = room.MaxPlayers,
    };
}
