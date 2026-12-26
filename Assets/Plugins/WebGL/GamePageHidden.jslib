// (2026-12-26 #AUTO-PAUSE1) Tells the game if its page was hidden since the last time it asked: another tab or app, a call, a
// locked screen. The first question starts the watch.
mergeInto(LibraryManager.library, {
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
