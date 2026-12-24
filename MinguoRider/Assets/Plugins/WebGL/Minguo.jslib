mergeInto(LibraryManager.library, {
  MinguoPhone: function () { return window.minguoPhone ? 1 : 0; },
  MinguoLocked: function () { return document.pointerLockElement ? 1 : 0; },
  MinguoZone: function () { return -new Date().getTimezoneOffset(); },
  MinguoTest: function () { var r = location.hostname === "localhost" ? new URLSearchParams(location.search).get("autotest") || "" : "", n = lengthBytesUTF8(r) + 1, p = _malloc(n); stringToUTF8(r, p, n); return p; },
  MinguoLang: function () { var w = new URLSearchParams(location.search).get("lang"), m = window.minguoLang, r = w ? "!" + w : m ? "!" + m : navigator.language || "en", n = lengthBytesUTF8(r) + 1, p = _malloc(n); stringToUTF8(r, p, n); return p; },
  MinguoPixels: function (m) { if (window.minguoPixels) window.minguoPixels(m); },
  MinguoSupport: function (open) { if (open) { if (typeof support === "function") support(); return 1; } return typeof SUPPORT_URL === "string" && SUPPORT_URL ? 1 : 0; },
  MinguoSetLang: function (id) { try { localStorage.setItem("minguo-lang", UTF8ToString(id)); } catch (e) {} },
  MinguoDownload: function () { window.open("../#download", "_blank"); },
  MinguoBuzz: function (ms) { if (navigator.vibrate) navigator.vibrate(ms); },
  MinguoReady: function () { if (window.minguoReady) window.minguoReady(); },
  MinguoAsk: function (title, now) {
    var old = UTF8ToString(now), r = window.prompt(UTF8ToString(title), old); if (r === null) r = old;
    var n = lengthBytesUTF8(r) + 1, p = _malloc(n); stringToUTF8(r, p, n); return p;
  }
});