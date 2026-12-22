// Life of the browser page: other tabs stop it and closing it says nothing, and the online match must survive or know.
var LibraryOwrPage = {
  $OwrPage: { keep: false, closing: 0, frames: null, tab: 1 },

  // Call once, before going online.
  OwrPageWatch__deps: ['$OwrPage', '$Browser'],
  OwrPageWatch: function () {
    var page = OwrPage;
    if (page.frames) return;
    page.frames = new Set();

    // Browsers stop giving frames to a hidden tab, which stops Unity's loop: Relay drops us after about 10 s.
    // While online, a clock runs the frames that are waiting. Each one runs once, whoever gets to it first.
    Browser.requestAnimationFrame = function (func) {
      var run = function (time) { if (page.frames.delete(run)) func(time); };
      page.frames.add(run);
      requestAnimationFrame(run);
    };
    var runWaiting = function () { Array.from(page.frames).forEach(function (run) { run(performance.now()); }); };
    var tick = function () { if (page.keep && document.hidden) runWaiting(); };
    try {
      // From a worker: the page's own timers are slowed down to one per second, then one per minute.
      var code = new Blob(['setInterval(function () { postMessage(0); }, 100);'], { type: 'text/javascript' });
      page.clock = new Worker(URL.createObjectURL(code));
      page.clock.onmessage = tick;
    } catch (e) {
      setInterval(tick, 250);
    }

    // Closing the tab: run two last frames so the game says goodbye, or the rival waits seconds for a dead page.
    window.addEventListener('pagehide', function () {
      if (!page.keep) return;
      page.closing = 1;
      runWaiting(); runWaiting();
      page.closing = 0;   // the page may come back from the browser's history
    });

    // Two tabs of one browser share the saved player, and the service refuses a player that is already in the room.
    // Each open tab holds one lock; the browser frees it when the tab closes.
    if (!navigator.locks) return;
    var claim = function (n) {
      navigator.locks.request('owr-player-' + n, { ifAvailable: true }, function (lock) {
        if (!lock) { if (n < 8) claim(n + 1); return; }
        page.tab = n;
        return new Promise(function () {}); // never resolves: held while the tab lives
      }).catch(function () {}); // refused by the browser's privacy settings: plays as tab 1
    };
    claim(1);
  },

  OwrPageKeepRunning__deps: ['$OwrPage'],
  OwrPageKeepRunning: function (on) { OwrPage.keep = !!on; },

  OwrPageHidden: function () { return document.hidden ? 1 : 0; },

  OwrPageClosing__deps: ['$OwrPage'],
  OwrPageClosing: function () { return OwrPage.closing; },

  OwrPageTab__deps: ['$OwrPage'],
  OwrPageTab: function () { return OwrPage.tab; },

  // Test builds only (OWR_LAG_PROBE): the web harness asks our runner to crash. Unused functions are not linked.
  OwrTestTakeCrash: function () { var v = window.__owrCrash ? 1 : 0; window.__owrCrash = 0; return v; },

  // Unity Transport's own list of sockets (its WebSocketNetworkInterface.jslib).
  OwrPageSocketOpen__deps: ['$GlobalData'],
  OwrPageSocketOpen: function () {
    for (var i in GlobalData.ws) { var s = GlobalData.ws[i]; if (s && s.readyState <= 1) return 1; } // connecting or open
    return 0;
  }
};
mergeInto(LibraryManager.library, LibraryOwrPage);
