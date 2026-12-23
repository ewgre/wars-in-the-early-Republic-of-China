mergeInto(LibraryManager.library, {
  MinguoPhone: function () { return window.minguoPhone ? 1 : 0; },
  MinguoLocked: function () { return document.pointerLockElement ? 1 : 0; },
  MinguoZone: function () { return -new Date().getTimezoneOffset(); },
  MinguoTest: function () { var r = location.hostname === "localhost" ? new URLSearchParams(location.search).get("autotest") || "" : "", n = lengthBytesUTF8(r) + 1, p = _malloc(n); stringToUTF8(r, p, n); return p; },
  MinguoReady: function () { if (window.minguoReady) window.minguoReady(); },
  MinguoAsk: function (title, now) {
    var old = UTF8ToString(now), r = window.prompt(UTF8ToString(title), old); if (r === null) r = old;
    var n = lengthBytesUTF8(r) + 1, p = _malloc(n); stringToUTF8(r, p, n); return p;
  }
});