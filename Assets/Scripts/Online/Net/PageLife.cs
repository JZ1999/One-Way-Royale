#if UNITY_WEBGL && !UNITY_EDITOR
using System.Runtime.InteropServices;
#endif

/// <summary>
/// What the browser does to our page: hides it, or closes its sockets (Plugins/WebGL/OwrPageLife.jslib).
/// Outside browsers none of this happens and every answer is the harmless one.
/// </summary>
public static class PageLife
{
#if UNITY_WEBGL && !UNITY_EDITOR
    [DllImport("__Internal")] static extern void OwrPageWatch();
    [DllImport("__Internal")] static extern void OwrPageKeepRunning(int on);
    [DllImport("__Internal")] static extern int OwrPageHidden();
    [DllImport("__Internal")] static extern int OwrPageClosing();
    [DllImport("__Internal")] static extern int OwrPageTab();
    [DllImport("__Internal")] static extern int OwrPageSocketOpen();

    /// <summary>Call once, before going online.</summary>
    public static void Watch() => OwrPageWatch();
    /// <summary>Keeps frames coming in a hidden tab, so the connection survives. Only while online.</summary>
    public static void KeepRunningHidden(bool on) => OwrPageKeepRunning(on ? 1 : 0);
    public static bool Hidden => OwrPageHidden() != 0;
    /// <summary>The player is closing or reloading the page: this is the last frame that will run.</summary>
    public static bool Closing => OwrPageClosing() != 0;
    /// <summary>1 for the first open tab of the game, 2 for the second...</summary>
    public static int Tab => OwrPageTab();
    /// <summary>False when the match lost its socket. The transport itself takes seconds to notice.</summary>
    public static bool SocketOpen => OwrPageSocketOpen() != 0;
#if OWR_LAG_PROBE
    [DllImport("__Internal")] static extern int OwrTestTakeCrash();
    /// <summary>Test builds: the harness set window.__owrCrash. True once per request.</summary>
    public static bool TestCrashRequested() => OwrTestTakeCrash() != 0;
#endif
#else
    public static void Watch() { }
    public static void KeepRunningHidden(bool on) { }
    public static bool Hidden => false;
    public static bool Closing => false;
    public static int Tab => 1;
    public static bool SocketOpen => true;
#if OWR_LAG_PROBE
    public static bool TestCrashRequested() => false;
#endif
#endif
}
