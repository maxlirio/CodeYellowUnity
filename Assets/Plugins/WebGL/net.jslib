mergeInto(LibraryManager.library, {
  JSNetHost: function (codePtr) { if (window.CYNet) CYNet.host(UTF8ToString(codePtr)); },
  JSNetJoin: function (codePtr) { if (window.CYNet) CYNet.join(UTF8ToString(codePtr)); },
  JSNetSend: function (msgPtr) { if (window.CYNet) CYNet.send(UTF8ToString(msgPtr)); },
  JSNetState: function () { return window.CYNet ? CYNet.state() : 0; },
  JSNetPoll: function () {
    var s = window.CYNet ? CYNet.poll() : "";
    var size = lengthBytesUTF8(s) + 1;
    var buf = _malloc(size);
    stringToUTF8(s, buf, size);
    return buf;
  }
});
