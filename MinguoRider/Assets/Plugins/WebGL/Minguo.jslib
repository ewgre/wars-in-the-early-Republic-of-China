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
  MinguoPortal: function () { return window.minguoPortal ? 1 : 0; },
  MinguoBreak: function (at) { if (window.minguoBreak) window.minguoBreak(UTF8ToString(at)); },
  MinguoBuzz: function (ms) { if (navigator.vibrate) navigator.vibrate(ms); },
  MinguoNetGo: function (what, arg) { if (window.minguoNet) window.minguoNet.go(UTF8ToString(what), UTF8ToString(arg)); },
  MinguoNetText: function (what) { var m = window.minguoNet, w = UTF8ToString(what), r = !m ? "" : w === "state" ? m.state() : w === "room" ? m.room() : w === "name" ? m.name() : w === "last" ? m.last() : m.canShare() ? "1" : "", n = lengthBytesUTF8(r) + 1, p = _malloc(n); stringToUTF8(r, p, n); return p; },
  MinguoNetPoll: function (p, max) { var e = window.minguoNet && window.minguoNet.poll(); if (!e) return 0; var n = e[2] ? e[2].length : 0; if (n + 5 > max) return -1; HEAPU8[p] = e[0]; for (var i = 0; i < 4; i++) HEAPU8[p + 1 + i] = e[1] >> i * 8 & 255; if (n) HEAPU8.set(e[2], p + 5); return n + 5; },
  MinguoNetSend: function (id, p, n) { if (window.minguoNet) window.minguoNet.send(id, HEAPU8.slice(p, p + n)); },
  MinguoFileUi: function (name, text, title, ok, no) {
    var n = UTF8ToString(name), body = UTF8ToString(text), old = document.getElementById("minguoFile"); if (old) old.remove(); window.minguoFile = { state: 0, text: "" };
    var box = document.createElement("div"); box.id = "minguoFile"; box.style.cssText = "position:fixed;inset:0;z-index:5;display:flex;align-items:center;justify-content:center;background:rgba(23,18,14,.82);touch-action:auto;padding:16px;box-sizing:border-box";
    var card = document.createElement("div"); card.style.cssText = "max-width:460px;width:100%;background:#1d1813;border-left:5px solid #b8321f;padding:22px 24px;box-sizing:border-box;color:#efe4cd;font-size:17px;line-height:1.6;white-space:pre-line"; var say = document.createElement("div"); say.textContent = UTF8ToString(title); card.appendChild(say);
    var css = "display:block;width:100%;box-sizing:border-box;margin-top:14px;padding:13px;min-height:48px;text-align:center;font:inherit;font-weight:700;border:0;border-radius:4px;text-decoration:none;cursor:pointer;touch-action:manipulation;", url = "";
    var end = function (k, s) { if (url) setTimeout(function () { URL.revokeObjectURL(url); }, 60000); box.remove(); window.minguoFile = { state: k, text: s || "" }; var c = document.querySelector("canvas"); if (c) c.focus(); };
    var go = document.createElement(n ? "a" : "button"); go.id = "minguoFileOk"; go.textContent = UTF8ToString(ok); go.style.cssText = css + "background:#f2b632;color:#241606"; card.appendChild(go);
    if (n) { url = URL.createObjectURL(new Blob([body], { type: "application/octet-stream" })); go.href = url; go.download = n; go.onclick = function () { setTimeout(function () { end(1); }, 300); }; }
    else { var inp = document.createElement("input"); inp.type = "file"; inp.id = "minguoFileIn"; inp.style.display = "none"; card.appendChild(inp); go.onclick = function () { inp.click(); }; inp.onchange = function () { var f = inp.files[0]; if (!f) return; if (f.size > 8388608) { end(1, "x"); return; } var r = new FileReader(); r.onload = function () { end(1, String(r.result)); }; r.onerror = function () { end(1, "x"); }; r.readAsText(f); }; }
    var x = document.createElement("button"); x.id = "minguoFileNo"; x.textContent = UTF8ToString(no); x.style.cssText = css + "background:#3a2f25;color:#efe4cd"; x.onclick = function () { end(2); }; card.appendChild(x);
    box.appendChild(card); document.body.appendChild(box); go.focus();
  },
  MinguoFileState: function () { return window.minguoFile ? window.minguoFile.state : 2; },
  MinguoFileText: function () { var r = window.minguoFile ? window.minguoFile.text : ""; window.minguoFile = null; var n = lengthBytesUTF8(r) + 1, p = _malloc(n); stringToUTF8(r, p, n); return p; },
  MinguoReady: function () { if (window.minguoReady) window.minguoReady(); },
  MinguoAsk: function (title, now) {
    var old = UTF8ToString(now), r = window.prompt(UTF8ToString(title), old); if (r === null) r = old;
    var n = lengthBytesUTF8(r) + 1, p = _malloc(n); stringToUTF8(r, p, n); return p;
  }
});