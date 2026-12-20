using UnityEngine;
using UnityEngine.UI;

/// <summary>Big message over the match when it ends: the result, or why it stopped (rival left, connection lost).</summary>
public static class MatchNotice
{
    /// <summary>Shows it in the upper part, clear of the runners. It goes away when the scene changes.</summary>
    public static void Show(string title, string body)
    {
        var root = new GameObject("Match Notice", typeof(Canvas), typeof(CanvasScaler));
        var canvas = root.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 50;   // above the match HUD; no raycaster, so it never blocks a tap
        var scaler = root.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1080, 1920);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;

        var kit = new OnlineUiKit(OnlineUiTheme.Load());
        var top = new Vector2(0.5f, 1);
        Image box = kit.Box("Box", root.transform, kit.Panel, kit.Panel != null ? Color.white : OnlineUiTheme.EmptySlot);
        OnlineUiKit.Place(box, top, 0, -320, 924, 280);
        OnlineUiKit.Place(kit.Label("Title", box.transform, title, 68, Color.white, TextAnchor.MiddleCenter), top, 0, -44, 840, 100);
        OnlineUiKit.Place(kit.Label("Body", box.transform, body, 52, OnlineUiTheme.Lime, TextAnchor.MiddleCenter), top, 0, -150, 840, 90);
    }
}
