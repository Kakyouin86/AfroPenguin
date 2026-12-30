// (2026-12-26 #AUTO-PAUSE1) Tells the game if its page was hidden since the last time it asked: another tab or app, a call, a
// locked screen. The first question starts the watch.
mergeInto(LibraryManager.library, {
  // (2026-12-30 #DESKTOP-SITE1) The page knows a phone or tablet whose browser says it is a computer (Android with "Desktop
  // site" ticked, an iPad): see "fingerDevice" in the page. Unity only reads what the browser says, so here, before the game
  // starts, it is told: Application.isMobilePlatform answers the same as the page, and the buttons on the screen show.
  GamePageWasHidden__postset: 'if (window.gameFingerDevice && Module.SystemInfo) Module.SystemInfo.mobile = true;',
  GamePageWasHidden: function () {
    var page = Module.gamePageWatch;
    if (!page) {
      page = Module.gamePageWatch = { hidden: false };
      document.addEventListener("visibilitychange", function () { if (document.hidden) page.hidden = true; });
    }
    var was = page.hidden;
    page.hidden = false;
    return was ? 1 : 0;
  }
});
