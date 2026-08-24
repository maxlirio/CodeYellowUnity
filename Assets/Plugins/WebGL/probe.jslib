mergeInto(LibraryManager.library, {
  JSProbe: function (ptr) {
    try { window.__probe = JSON.parse(UTF8ToString(ptr)); } catch (e) {}
  }
});
