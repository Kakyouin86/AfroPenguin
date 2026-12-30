// (2026-12-27 #TOUCH-LIFT1) The fingers on the screen as the browser gives them. On an iPhone this Unity lets go of a finger that is
// still down when another one lifts. The first question starts the watch.
mergeInto(LibraryManager.library, {
  // Fills four numbers per finger: its number, x and y (pixels of the drawing, from the bottom left), and 0 = it just came down,
  // 1 = it is down, 2 = it lifted. Answers how many fingers. One question per frame.
  GameFingersRead: function (numbers, most) {
    var watch = Module.gameFingers;
    if (!watch) {
      watch = Module.gameFingers = { next: 1, all: [] };
      var look = function (e) {
        var canvas = Module.canvas, box = canvas.getBoundingClientRect(), all = watch.all, down = {}, i, f;
        for (i = 0; i < e.touches.length; i++) {
          var touch = e.touches[i], key = "f" + touch.identifier;
          if (touch.target !== canvas) continue;
          f = null;
          for (var k = 0; k < all.length; k++) if (all[k].key === key && !all[k].lifted) f = all[k];
          if (!f) all.push(f = { key: key, number: watch.next++, told: false, lifted: false });
          f.x = (touch.clientX - box.left) / box.width * canvas.width;
          f.y = (box.bottom - touch.clientY) / box.height * canvas.height;
          down[key] = true;
        }
        for (i = 0; i < all.length; i++) if (!down[all[i].key]) all[i].lifted = true;
        // (2026-12-30 #REVIEW-PHONE1) Nobody asked for a while (a scene that reads no fingers, Touch Controls off): the taps
        // already lifted are dropped, so the list does not grow and an old tap is not told later as a new one.
        if (all.length > 24) watch.all = all.filter(function (old) { return !old.lifted; });
      };
      ["touchstart", "touchmove", "touchend", "touchcancel"].forEach(function (name) {
        window.addEventListener(name, look, { capture: true, passive: true });
      });
      document.addEventListener("visibilitychange", function () {
        if (document.hidden) watch.all.forEach(function (f) { f.lifted = true; });
      });
    }
    var count = 0, left = [];
    for (var n = 0; n < watch.all.length; n++) {
      var finger = watch.all[n];
      if (count < most) {
        var at = (numbers >> 2) + 4 * count++;
        HEAPF32[at] = finger.number;
        HEAPF32[at + 1] = finger.x;
        HEAPF32[at + 2] = finger.y;
        HEAPF32[at + 3] = !finger.told ? 0 : finger.lifted ? 2 : 1;
      }
      if (!finger.told || !finger.lifted) left.push(finger);   // a very quick tap comes down in one frame and lifts in the next
      finger.told = true;
    }
    watch.all = left;
    return count;
  }
});
