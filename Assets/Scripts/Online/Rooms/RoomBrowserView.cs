using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;

/// <summary>What the list area shows when it is not simply a list.</summary>
public enum RoomListState { Connecting, Loading, Offline, Ready }

/// <summary>One row of the list, already cleaned and ready to draw.</summary>
public struct RoomRow
{
    public string Id;
    public string HostName;
    public int Players;
    public int MaxPlayers;
}

/// <summary>
/// Draws the online screens (room list, create, code, waiting room) and reports taps through events.
/// It knows nothing about the network: <see cref="RoomsUI"/> decides what to show.
/// </summary>
public class RoomBrowserView : MonoBehaviour
{
    const float ColumnWidth = 1080, Margin = 48, RowHeight = 168;
    const float HeaderHeight = 300, FooterHeight = 400;
    const float ToastSeconds = 3f;

    static readonly Vector2 TopLeft = new Vector2(0, 1), Top = new Vector2(0.5f, 1), TopRight = new Vector2(1, 1);
    static readonly Vector2 Left = new Vector2(0, 0.5f), Center = new Vector2(0.5f, 0.5f), Right = new Vector2(1, 0.5f);
    static readonly Vector2 BottomLeft = new Vector2(0, 0), Bottom = new Vector2(0.5f, 0), BottomRight = new Vector2(1, 0);

    public event Action BackTapped, RefreshTapped, PlayNowTapped, LeaveTapped;
    public event Action<bool> CreateTapped;      // true = private
    public event Action<string> CodeEntered, RoomTapped;

    OnlineUiKit kit;
    Canvas canvas;
    RectTransform safeColumn;
    Rect lastSafeArea;

    GameObject listScreen, waitingScreen, createDialog, codeDialog, busyOverlay, messagePanel;
    RectTransform rowsParent, placesParent;
    Text openCount, messageTitle, messageBody, createHelp;
    Text waitingTitle, waitingBody, codeText;
    List<RoomRow> drawnRooms = new List<RoomRow>();
    readonly List<Text> placeNames = new List<Text>();
    Button refreshButton, playNowButton, createRoomButton, codeButton, retryButton;
    Button joinCodeButton, leaveButton, publicButton, privateButton;
    InputField codeInput;
    Image toast;
    Text toastText;
    float toastUntil;
    bool createPrivate;

    /// <summary>Builds the screens in their own canvas, above the menu. Starts hidden.</summary>
    public static RoomBrowserView Create(OnlineUiTheme theme)
    {
        var root = new GameObject("Online Rooms Canvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        var view = root.AddComponent<RoomBrowserView>();
        view.Build(new OnlineUiKit(theme));
        root.SetActive(false);
        return view;
    }

    // ---------------------------------------------------------------- what to show
    public bool IsDialogOpen => createDialog.activeSelf || codeDialog.activeSelf;
    public bool IsWaiting => waitingScreen.activeSelf;
    public bool IsBusy => busyOverlay.activeSelf;
    /// <summary>The waiting room can be left right now.</summary>
    public bool CanLeave => leaveButton.interactable;

    public void CloseDialogs()
    {
        createDialog.SetActive(false);
        codeDialog.SetActive(false);
    }

    /// <summary>"Entering..." cover: blocks double taps while the server answers.</summary>
    public void SetBusy(bool busy) => busyOverlay.SetActive(busy);

    /// <param name="canEnterRooms">False while the connection cannot take room requests: the buttons are disabled.</param>
    public void ShowList(RoomListState state, List<RoomRow> rooms, bool canEnterRooms)
    {
        waitingScreen.SetActive(false);
        listScreen.SetActive(true);

        bool online = state == RoomListState.Loading || state == RoomListState.Ready;
        playNowButton.interactable = createRoomButton.interactable = codeButton.interactable = canEnterRooms;
        refreshButton.interactable = state == RoomListState.Ready;
        if (!online) CloseDialogs();

        DrawRows(rooms);
        openCount.text = state == RoomListState.Ready && rooms.Count > 0 ? rooms.Count.ToString() : "";

        messagePanel.SetActive(state != RoomListState.Ready || rooms.Count == 0);
        retryButton.gameObject.SetActive(state == RoomListState.Offline);
        switch (state)
        {
            case RoomListState.Connecting: SetMessage(OnlineTexts.ConnectingTitle, ""); break;
            case RoomListState.Loading: SetMessage(OnlineTexts.LoadingTitle, ""); break;
            case RoomListState.Offline: SetMessage(OnlineTexts.OfflineTitle, OnlineTexts.OfflineBody); break;
            default: SetMessage(OnlineTexts.EmptyTitle, OnlineTexts.EmptyBody); break;
        }
    }

    /// <param name="players">Cleaned names of who is in the room, host first.</param>
    /// <param name="linked">The rival is connected and the match is about to start.</param>
    public void ShowWaiting(string code, bool isPrivate, List<string> players, int maxPlayers, bool linked)
    {
        CloseDialogs();
        listScreen.SetActive(false);
        waitingScreen.SetActive(true);

        bool full = players.Count >= maxPlayers;
        waitingTitle.text = full ? OnlineTexts.FullTitle : OnlineTexts.WaitingTitle;
        waitingBody.text = full ? (linked ? OnlineTexts.ReadyBody : OnlineTexts.FullBody) : isPrivate ? OnlineTexts.WaitingPrivate : OnlineTexts.WaitingPublic;
        // The match is about to start: leaving now would strand the rival. Before that, a rival who never connects must not trap us.
        leaveButton.interactable = !linked;
        codeText.text = code;
        DrawPlaces(players, maxPlayers);
    }

    public void ShowToast(string text)
    {
        toastText.text = text;
        toast.gameObject.SetActive(true);
        toastUntil = Time.unscaledTime + ToastSeconds;
    }

    void SetMessage(string title, string body) { messageTitle.text = title; messageBody.text = body; }

    void Update()
    {
        if (toast.gameObject.activeSelf && Time.unscaledTime > toastUntil) toast.gameObject.SetActive(false);
        if (Screen.safeArea != lastSafeArea) ApplySafeArea();
    }

    /// <summary>Keeps buttons away from notches and the gesture bar.</summary>
    void ApplySafeArea()
    {
        lastSafeArea = Screen.safeArea;
        float scale = canvas.scaleFactor > 0 ? canvas.scaleFactor : 1;
        safeColumn.offsetMin = new Vector2(-ColumnWidth / 2, lastSafeArea.yMin / scale);
        safeColumn.offsetMax = new Vector2(ColumnWidth / 2, -(Screen.height - lastSafeArea.yMax) / scale);
    }

    // ---------------------------------------------------------------- building
    void Build(OnlineUiKit uiKit)
    {
        kit = uiKit;
        canvas = GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 50;   // above the menu canvas, which stays loaded behind
        var scaler = GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1080, 1920);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;   // same as the menu: the column always fits

        OnlineUiKit.Fill(kit.Box("Background", transform, null, OnlineUiTheme.Void));
        RectTransform floor = OnlineUiKit.Rect("Floor", transform);
        floor.anchorMin = Vector2.zero; floor.anchorMax = new Vector2(1, 0.45f);
        floor.offsetMin = floor.offsetMax = Vector2.zero;
        var grid = floor.gameObject.AddComponent<NeonGrid>();
        grid.color = OnlineUiTheme.GridLine; grid.raycastTarget = false;

        safeColumn = OnlineUiKit.Rect("Column", transform);
        safeColumn.anchorMin = new Vector2(0.5f, 0); safeColumn.anchorMax = new Vector2(0.5f, 1);
        safeColumn.offsetMin = new Vector2(-ColumnWidth / 2, 0); safeColumn.offsetMax = new Vector2(ColumnWidth / 2, 0);

        BuildListScreen();
        BuildWaitingScreen();
        BuildCreateDialog();
        BuildCodeDialog();
        BuildToast();
        BuildBusyOverlay();
    }

    void BuildListScreen()
    {
        RectTransform screen = OnlineUiKit.Fill(OnlineUiKit.Rect("List Screen", safeColumn));
        listScreen = screen.gameObject;

        Button back = kit.Button("Back", screen, kit.Pink, OnlineTexts.Back, 72, () => BackTapped?.Invoke());
        OnlineUiKit.Place(back, TopLeft, Margin, -48, 130, 124);
        OnlineUiKit.Place(kit.Label("Title", screen, OnlineTexts.Title, 68, Color.white, TextAnchor.MiddleCenter), Top, -40, -48, 540, 124);
        refreshButton = kit.Button("Refresh", screen, kit.Indigo, OnlineTexts.Refresh, 34, () => RefreshTapped?.Invoke());
        OnlineUiKit.Place(refreshButton, TopRight, -Margin, -48, 210, 124);

        OnlineUiKit.Place(kit.Label("Open Rooms", screen, OnlineTexts.OpenRooms, 42, OnlineUiTheme.Lime, TextAnchor.MiddleLeft), TopLeft, Margin, -212, 600, 64);
        openCount = OnlineUiKit.Place(kit.Label("Count", screen, "", 42, OnlineUiTheme.Lavender, TextAnchor.MiddleRight), TopRight, -Margin, -212, 300, 64);

        BuildScroll(screen);
        BuildMessage(screen);

        playNowButton = kit.Button("Play Now", screen, kit.Lime, OnlineTexts.PlayNow, 84, () => PlayNowTapped?.Invoke());
        OnlineUiKit.Place(playNowButton, Bottom, 0, 196, ColumnWidth - 2 * Margin, 176);
        float half = (ColumnWidth - 2 * Margin - 24) / 2;
        createRoomButton = kit.Button("Create Room", screen, kit.Cyan, OnlineTexts.CreateRoom, 46, OpenCreateDialog);
        OnlineUiKit.Place(createRoomButton, BottomLeft, Margin, 40, half, 132);
        codeButton = kit.Button("Enter Code", screen, kit.Yellow, OnlineTexts.EnterCode, 46, OpenCodeDialog);
        OnlineUiKit.Place(codeButton, BottomRight, -Margin, 40, half, 132);
    }

    void BuildScroll(Transform screen)
    {
        // Transparent image: lets a finger drag the list from the gaps between rows too.
        Image area = OnlineUiKit.Fill(kit.Box("Rooms", screen, null, Color.clear), Margin, Margin, HeaderHeight, FooterHeight);
        area.gameObject.AddComponent<RectMask2D>();
        rowsParent = OnlineUiKit.Rect("Rows", area.transform);
        rowsParent.anchorMin = new Vector2(0, 1); rowsParent.anchorMax = Vector2.one; rowsParent.pivot = Top;
        rowsParent.offsetMin = rowsParent.offsetMax = Vector2.zero;

        var layout = rowsParent.gameObject.AddComponent<VerticalLayoutGroup>();
        layout.spacing = 20; layout.childControlWidth = layout.childControlHeight = true;
        layout.childForceExpandWidth = true; layout.childForceExpandHeight = false;
        rowsParent.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;

        var scroll = area.gameObject.AddComponent<ScrollRect>();
        scroll.viewport = (RectTransform)area.transform; scroll.content = rowsParent; scroll.horizontal = false;
    }

    void BuildMessage(Transform screen)
    {
        RectTransform panel = OnlineUiKit.Fill(OnlineUiKit.Rect("Message", screen), Margin, Margin, HeaderHeight, FooterHeight);
        messagePanel = panel.gameObject;
        messageTitle = OnlineUiKit.Place(kit.Label("Title", panel, "", 60, Color.white, TextAnchor.MiddleCenter), Center, 0, 110, 900, 90);
        messageBody = OnlineUiKit.Place(kit.Label("Body", panel, "", 40, OnlineUiTheme.Lavender, TextAnchor.UpperCenter), Center, 0, -10, 800, 120);
        retryButton = kit.Button("Try Again", panel, kit.Cyan, OnlineTexts.TryAgain, 46, () => RefreshTapped?.Invoke());
        OnlineUiKit.Place(retryButton, Center, 0, -160, 440, 130);
    }

    void BuildWaitingScreen()
    {
        RectTransform screen = OnlineUiKit.Fill(OnlineUiKit.Rect("Waiting Screen", safeColumn));
        waitingScreen = screen.gameObject;
        waitingTitle = OnlineUiKit.Place(kit.Label("Title", screen, "", 68, Color.white, TextAnchor.MiddleCenter), Top, 0, -200, 984, 110);
        waitingBody = OnlineUiKit.Place(kit.Label("Body", screen, "", 40, OnlineUiTheme.Lavender, TextAnchor.MiddleCenter), Top, 0, -310, 900, 70);

        placesParent = OnlineUiKit.Place(OnlineUiKit.Rect("Places", screen), Top, 0, -440, 984, 600);

        Image codeBox = OnlineUiKit.Place(kit.Box("Code", screen, kit.Panel, kit.Panel != null ? Color.white : OnlineUiTheme.EmptySlot), Bottom, 0, 250, 984, 330);
        OnlineUiKit.Place(kit.Label("Label", codeBox.transform, OnlineTexts.CodeLabel, 36, OnlineUiTheme.Lavender, TextAnchor.MiddleCenter), Top, 0, -28, 800, 50);
        codeText = OnlineUiKit.Place(kit.Label("Value", codeBox.transform, "", 100, OnlineUiTheme.Lime, TextAnchor.MiddleCenter), Top, 0, -78, 900, 124);
        Button copy = kit.Button("Copy", codeBox.transform, kit.Yellow, OnlineTexts.CopyCode, 38, CopyCode);
        OnlineUiKit.Place(copy, Bottom, 0, 24, 420, 96);
#if UNITY_WEBGL && !UNITY_EDITOR
        copy.gameObject.SetActive(false);   // systemCopyBuffer does not reach the browser's clipboard
#endif
        leaveButton = kit.Button("Leave", screen, kit.Pink, OnlineTexts.Leave, 50, () => LeaveTapped?.Invoke());
        OnlineUiKit.Place(leaveButton, Bottom, 0, 60, 640, 140);
        waitingScreen.SetActive(false);
    }

    void BuildCreateDialog()
    {
        Transform box = Dialog("Create Dialog", OnlineTexts.CreateTitle, 720, out createDialog);
        publicButton = kit.Button("Public", box, kit.Cyan, OnlineTexts.Public, 46, () => ChoosePrivate(false));
        OnlineUiKit.Place(publicButton, TopLeft, 48, -170, 400, 140);
        privateButton = kit.Button("Private", box, kit.Indigo, OnlineTexts.Private, 46, () => ChoosePrivate(true));
        OnlineUiKit.Place(privateButton, TopRight, -48, -170, 400, 140);
        createHelp = OnlineUiKit.Place(kit.Label("Help", box, "", 38, OnlineUiTheme.Lavender, TextAnchor.MiddleCenter), Top, 0, -330, 820, 110);
        OnlineUiKit.Place(kit.Button("Cancel", box, kit.Pink, OnlineTexts.Cancel, 42, CloseDialogs), BottomLeft, 48, 56, 340, 150);
        OnlineUiKit.Place(kit.Button("Create", box, kit.Lime, OnlineTexts.Create, 56, () => CreateTapped?.Invoke(createPrivate)), BottomRight, -48, 56, 460, 150);
    }

    void BuildCodeDialog()
    {
        Transform box = Dialog("Code Dialog", OnlineTexts.CodeTitle, 620, out codeDialog);
        codeInput = kit.Input("Code", box, OnlineTexts.CodeHint, 92, OnlineRules.CodeLength);
        codeInput.onValidateInput = (text, index, typed) =>
        {
            string allowed = OnlineRules.CleanCode(typed.ToString());
            return allowed.Length > 0 ? allowed[0] : '\0';   // '\0' = ignore the key
        };
        codeInput.onValueChanged.AddListener(text => joinCodeButton.interactable = OnlineRules.IsCode(text));
        OnlineUiKit.Place(codeInput, Top, 0, -170, 828, 170);
        OnlineUiKit.Place(kit.Button("Cancel", box, kit.Pink, OnlineTexts.Cancel, 42, CloseDialogs), BottomLeft, 48, 56, 340, 150);
        joinCodeButton = kit.Button("Join", box, kit.Lime, OnlineTexts.Join, 56, () => CodeEntered?.Invoke(codeInput.text));
        OnlineUiKit.Place(joinCodeButton, BottomRight, -48, 56, 460, 150);
    }

    /// <summary>Panel in the upper half of the screen, so the phone keyboard does not cover it.</summary>
    Transform Dialog(string name, string title, float height, out GameObject root)
    {
        Image shade = OnlineUiKit.Fill(kit.Box(name, transform, null, new Color(0.02f, 0, 0.12f, 0.85f)));
        root = shade.gameObject;
        Image box = kit.Box("Box", shade.transform, kit.Panel, kit.Panel != null ? Color.white : OnlineUiTheme.EmptySlot);
        OnlineUiKit.Place(box, Top, 0, -260, 924, height);
        OnlineUiKit.Place(kit.Label("Title", box.transform, title, 60, Color.white, TextAnchor.MiddleCenter), Top, 0, -48, 820, 90);
        root.SetActive(false);
        return box.transform;
    }

    void BuildToast()
    {
        toast = OnlineUiKit.Place(kit.Box("Toast", safeColumn, kit.Pink, kit.Pink != null ? Color.white : OnlineUiTheme.Lavender), Top, 0, -190, 984, 120);
        toast.raycastTarget = false;
        toastText = OnlineUiKit.Fill(kit.Label("Text", toast.transform, "", 40, OnlineUiTheme.Void, TextAnchor.MiddleCenter), 24, 24, 8, 18);
        toast.gameObject.SetActive(false);
    }

    void BuildBusyOverlay()
    {
        Image shade = OnlineUiKit.Fill(kit.Box("Busy", transform, null, new Color(0.02f, 0, 0.12f, 0.85f)));
        busyOverlay = shade.gameObject;
        OnlineUiKit.Place(kit.Label("Text", shade.transform, OnlineTexts.Entering, 64, Color.white, TextAnchor.MiddleCenter), Center, 0, 0, 900, 120);
        busyOverlay.SetActive(false);
    }

    // ---------------------------------------------------------------- dynamic parts
    void DrawRows(List<RoomRow> rooms)
    {
        // Only when something changed: rebuilding a row under the finger would lose the tap on JOIN.
        if (rooms.SequenceEqual(drawnRooms)) return;
        drawnRooms = rooms;
        ClearChildren(rowsParent);
        foreach (RoomRow room in rooms) AddRow(room);
    }

    void AddRow(RoomRow room)
    {
        Image row = kit.Box("Room " + room.Id, rowsParent, kit.Panel, kit.Panel != null ? Color.white : OnlineUiTheme.EmptySlot);
        row.gameObject.AddComponent<LayoutElement>().preferredHeight = RowHeight;

        // Lime curb on the left edge, like the curbs of the race track.
        Image curb = kit.Box("Curb", row.transform, null, OnlineUiTheme.Lime);
        OnlineUiKit.Place(curb, Left, 22, 0, 12, RowHeight - 64);

        OnlineUiKit.Place(kit.Label("Host", row.transform, room.HostName, 50, Color.white, TextAnchor.MiddleLeft), Left, 58, 32, 600, 68);
        DrawPips(row.transform, room);

        string id = room.Id;   // captured per row
        Button join = kit.Button("Join", row.transform, kit.Lime, OnlineTexts.Join, 50, () => RoomTapped?.Invoke(id));
        OnlineUiKit.Place(join, Right, -28, 0, 250, 120);
    }

    /// <summary>One square per place (lime = taken), plus the count in words.</summary>
    void DrawPips(Transform row, RoomRow room)
    {
        const float size = 30, step = 40;
        int pips = Mathf.Min(room.MaxPlayers, 4);   // the count text is enough for bigger rooms
        for (int i = 0; i < pips; i++)
        {
            Image pip = kit.Box("Place", row, null, i < room.Players ? OnlineUiTheme.Lime : OnlineUiTheme.EmptySlot);
            OnlineUiKit.Place(pip, Left, 58 + i * step, -36, size, size);
        }
        Text count = kit.Label("Players", row, OnlineTexts.Players(room.Players, room.MaxPlayers), 34, OnlineUiTheme.Lavender, TextAnchor.MiddleLeft);
        OnlineUiKit.Place(count, Left, 58 + pips * step + 12, -36, 340, 48);
    }

    void DrawPlaces(List<string> players, int maxPlayers)
    {
        if (placeNames.Count != maxPlayers)
        {
            ClearChildren(placesParent);
            placeNames.Clear();
            for (int i = 0; i < maxPlayers; i++)
            {
                Image place = kit.Box("Place", placesParent, kit.Panel, kit.Panel != null ? Color.white : OnlineUiTheme.EmptySlot);
                OnlineUiKit.Place(place, Top, 0, -i * 170, 984, 150);
                placeNames.Add(OnlineUiKit.Fill(kit.Label("Name", place.transform, "", 54, Color.white, TextAnchor.MiddleCenter), 40, 40, 20, 20));
            }
        }
        for (int i = 0; i < maxPlayers; i++)
        {
            bool taken = i < players.Count;
            placeNames[i].text = taken ? players[i] : OnlineTexts.FreePlace;
            placeNames[i].color = taken ? OnlineUiTheme.Lime : OnlineUiTheme.Lavender;
        }
    }

    static void ClearChildren(Transform parent)
    {
        for (int i = parent.childCount - 1; i >= 0; i--)
        {
            GameObject child = parent.GetChild(i).gameObject;
            child.SetActive(false);   // Destroy waits until the end of the frame; hidden children take no space meanwhile
            Destroy(child);
        }
    }

    void OpenCreateDialog()
    {
        ChoosePrivate(false);   // public by default, every time
        createDialog.SetActive(true);
    }

    void ChoosePrivate(bool isPrivate)
    {
        createPrivate = isPrivate;
        SetChosen(publicButton, !isPrivate);
        SetChosen(privateButton, isPrivate);
        createHelp.text = isPrivate ? OnlineTexts.PrivateHelp : OnlineTexts.PublicHelp;
    }

    void SetChosen(Button option, bool chosen)
    {
        option.image.sprite = chosen ? kit.Cyan : kit.Indigo;
        if (option.image.sprite == null) option.image.color = chosen ? OnlineUiTheme.Lime : OnlineUiTheme.EmptySlot;
        option.GetComponentInChildren<Text>(true).color = chosen ? OnlineUiTheme.Void : Color.white;
    }

    void OpenCodeDialog()
    {
        codeInput.text = "";
        joinCodeButton.interactable = false;
        codeDialog.SetActive(true);
        codeInput.ActivateInputField();
    }

    void CopyCode()
    {
        GUIUtility.systemCopyBuffer = codeText.text;
        ShowToast(OnlineTexts.CodeCopied);
    }
}
