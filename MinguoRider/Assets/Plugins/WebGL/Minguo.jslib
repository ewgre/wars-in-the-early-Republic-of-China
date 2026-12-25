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
  MinguoNetGo: function (what, arg) { if (window.minguoNet) window.minguoNet.go(UTF8ToString(what), UTF8ToString(arg)); },
  MinguoNetText: function (what) { var m = window.minguoNet, w = UTF8ToString(what), r = !m ? "" : w === "state" ? m.state() : w === "room" ? m.room() : w === "name" ? m.name() : w === "last" ? m.last() : m.canShare() ? "1" : "", n = lengthBytesUTF8(r) + 1, p = _malloc(n); stringToUTF8(r, p, n); return p; },
  MinguoNetPoll: function (p, max) { var e = window.minguoNet && window.minguoNet.poll(); if (!e) return 0; var n = e[2] ? e[2].length : 0; if (n + 5 > max) return -1; HEAPU8[p] = e[0]; for (var i = 0; i < 4; i++) HEAPU8[p + 1 + i] = e[1] >> i * 8 & 255; if (n) HEAPU8.set(e[2], p + 5); return n + 5; },
  MinguoNetSend: function (id, p, n) { if (window.minguoNet) window.minguoNet.send(id, HEAPU8.slice(p, p + n)); },
  MinguoReady: function () { if (window.minguoReady) window.minguoReady(); },
  MinguoAsk: function (title, now) {
    var old = UTF8ToString(now), r = window.prompt(UTF8ToString(title), old); if (r === null) r = old;
    var n = lengthBytesUTF8(r) + 1, p = _malloc(n); stringToUTF8(r, p, n); return p;
  }
});