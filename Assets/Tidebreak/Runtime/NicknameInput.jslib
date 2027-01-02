// A real input lets Safari and Android browsers own IME, paste and native text selection.
// Only the draft crosses the bridge. Persistence and validation remain in the game.
mergeInto(LibraryManager.library, {
  TideNameOpen: function (value, hint) {
    var field = document.createElement('input');
    var state = { field: field, action: '', composing: false, rect: '' };
    Module['tbName'] = state;
    field.type = 'text';
    field.maxLength = 64;
    field.value = UTF8ToString(value);
    field.placeholder = UTF8ToString(hint);
    field.setAttribute('aria-label', field.placeholder);
    field.setAttribute('autocomplete', 'off');
    field.setAttribute('autocapitalize', 'off');
    field.setAttribute('autocorrect', 'off');
    field.spellcheck = false;
    field.style.cssText = 'position:absolute;z-index:30;border:0;outline:0;box-sizing:border-box;margin:0;' +
      'padding:0 1%;background:transparent;color:#fcfff8;caret-color:#e1ff41;' +
      'font:600 clamp(17px,4vmin,42px) system-ui,sans-serif;-webkit-user-select:text;user-select:text';
    field.addEventListener('compositionstart', function () { state.composing = true; });
    field.addEventListener('compositionend', function () { state.composing = false; state.action = 'E'; });
    field.addEventListener('input', function () { if (!state.composing) state.action = 'E'; });
    field.addEventListener('keydown', function (event) {
      event.stopPropagation();
      if (event.isComposing || state.composing || event.keyCode === 229) return;
      if (event.key === 'Enter' || event.key === 'Escape') {
        event.preventDefault();
        state.action = event.key === 'Enter' ? 'S' : 'C';
      }
    });
    Module['canvas'].parentElement.appendChild(field);
  },
  TideNameLayout: function (x, y, width, height) {
    var state = Module['tbName'];
    var rect = [x,y,width,height].join(',');
    if (!state || state.rect === rect) return;
    var first = !state.rect, field = state.field;
    state.rect = rect;
    field.style.left = x * 100 + '%';
    field.style.top = y * 100 + '%';
    field.style.width = width * 100 + '%';
    field.style.height = height * 100 + '%';
    if (first) {
      field.focus({ preventScroll: true });
      field.select();
    }
  },
  TideNameRead: function () {
    var state = Module['tbName'];
    if (!state || !state.action) return 0;
    var value = state.action + state.field.value;
    state.action = '';
    var size = lengthBytesUTF8(value) + 1;
    var ptr = _malloc(size);
    stringToUTF8(value, ptr, size);
    return ptr;
  },
  TideNameClear: function () {
    var state = Module['tbName'];
    if (!state) return;
    state.field.value = '';
    state.action = '';
    state.field.focus({ preventScroll: true });
  },
  TideNameClose: function () {
    var state = Module['tbName'];
    if (!state) return;
    state.field.remove();
    delete Module['tbName'];
    Module['canvas'].focus({ preventScroll: true });
  }
});
