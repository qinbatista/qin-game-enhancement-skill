mergeInto(LibraryManager.library, {
  QinStageFxOnline: function() { return navigator.onLine === false ? 0 : 1; },
  QinStageFxHint: function() { return window.slotFx ? window.slotFx.hint : 0; },
  QinStageFxRequest: function() { if (window.slotFx) window.slotFx.request(); },
  QinStageFxState: function() { return window.slotFx ? window.slotFx.state : -1; },
  QinStageFxTake: function() {
    var str = window.slotFx.take();
    var bytes = lengthBytesUTF8(str) + 1;
    var result = _malloc(bytes);
    stringToUTF8(str, result, bytes);
    return result;
  },
  QinStageFxReport: function(mode, reason, cap, density) {
    var d = document.body.dataset;
    d.fx = UTF8ToString(mode);
    d.fxReason = UTF8ToString(reason);
    d.fxCap = cap;
    d.fxDensity = density;
  }
});
