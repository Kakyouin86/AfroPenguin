// (2026-12-25 #VIBRATE1) The phone and the gamepad vibrate from the web page. What the browser does not have, does nothing:
// Safari on an iPhone has no vibration for a web page, and a gamepad needs a browser that offers "dual-rumble".
mergeInto(LibraryManager.library, {
  GameVibrationPhoneCan: function () {
    return navigator.vibrate ? 1 : 0;
  },

  GameVibrationPhone: function (milliseconds) {
    try { if (navigator.vibrate) navigator.vibrate(milliseconds); } catch (e) {}
  },

  // pad: 0 = the first gamepad, 1 = the second... -1 = the one used last.
  GameVibrationPad: function (pad, strong, weak, milliseconds) {
    try {
      var all = navigator.getGamepads ? navigator.getGamepads() : [], connected = [];
      for (var i = 0; i < all.length; i++) if (all[i] && all[i].connected) connected.push(all[i]);
      if (pad < 0) connected.sort(function (a, b) { return b.timestamp - a.timestamp; });
      var chosen = connected[Math.max(0, pad)];
      var motor = chosen && chosen.vibrationActuator;
      if (!motor || !motor.playEffect) return;
      var playing = motor.playEffect("dual-rumble", { startDelay: 0, duration: milliseconds, strongMagnitude: strong, weakMagnitude: weak });
      if (playing && playing.catch) playing.catch(function () {});
    } catch (e) {}
  },

  GameVibrationStop: function () {
    try {
      if (navigator.vibrate) navigator.vibrate(0);
      var all = navigator.getGamepads ? navigator.getGamepads() : [];
      for (var i = 0; i < all.length; i++) {
        var motor = all[i] && all[i].vibrationActuator;
        if (motor && motor.reset) { var done = motor.reset(); if (done && done.catch) done.catch(function () {}); }
      }
    } catch (e) {}
  }
});
