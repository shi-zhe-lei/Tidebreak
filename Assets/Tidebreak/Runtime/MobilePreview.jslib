mergeInto(LibraryManager.library, {
    // Cached by the template when CSS insets or the visible viewport change.
    TideSafeInsets: function (left, bottom, right, top) {
        var canvas = Module['canvas'], area = canvas && canvas['tideInsets'];
        HEAPF32[left >> 2] = area ? area[0] : 0;
        HEAPF32[bottom >> 2] = area ? area[1] : 0;
        HEAPF32[right >> 2] = area ? area[2] : 0;
        HEAPF32[top >> 2] = area ? area[3] : 0;
    },
    // Use CSS pixels, independent of Unity's Retina render scale. iPadOS may use a Mac user agent.
    TideTouchClass: function () {
        var agent = navigator.userAgent || '';
        var ipad = /iPad/.test(agent) || (/Mac/.test(navigator.platform || agent) && navigator.maxTouchPoints > 1);
        var coarse = window.matchMedia && window.matchMedia('(pointer: coarse)').matches;
        if (!ipad && !/Android|iPhone|iPod/.test(agent) && !(coarse && navigator.maxTouchPoints)) return 0;
        var shortSide = Math.min(window.innerWidth || 0, window.innerHeight || 0);
        return shortSide >= 600 || (!shortSide && ipad) ? 2 : 1;
    },
    // The paired phone opted into preview. Only copy the Unity canvas, never the page or screen.
    TideMobileFrame: function (tokenPtr) {
        if (typeof document === 'undefined' || typeof AbortController === 'undefined' ||
            typeof fetch !== 'function') return;
        var token = tokenPtr ? UTF8ToString(tokenPtr) : '';
        var state = Module['tideMobilePreview'];
        if (state && (document.hidden || state.token !== token)) {
            state.stop();
            state = null;
        }
        if (document.hidden || token.length !== 32 || !/^[a-f0-9]+$/.test(token)) return;
        var source = Module['canvas'];
        if (!source || !source.width || !source.height) return;
        if (!state) {
            var canvas = document.createElement('canvas');
            var ctx = canvas.getContext('2d', {alpha:false});
            if (!ctx) return;
            state = {token:token, canvas:canvas, ctx:ctx, pending:null, syncFrames:0, warned:false};
            state.hide = function () { if (document.hidden) state.stop(); };
            state.stop = function () {
                if (Module['tideMobilePreview'] !== state) return;
                Module['tideMobilePreview'] = null;
                document.removeEventListener('visibilitychange', state.hide);
                if (state.pending) state.pending.abort();
                canvas.width = canvas.height = 0;
            };
            Module['tideMobilePreview'] = state;
            document.addEventListener('visibilitychange', state.hide);
        }
        if (state.pending) return;
        var request = new AbortController();
        state.pending = request;
        var maxBytes = 131072, encoding = true;
        function current() {
            // A previous encoder or byte conversion may finish after abort or re-pairing.
            if (state.pending !== request || Module['tideMobilePreview'] !== state) return false;
            if (document.hidden) { state.stop(); return false; }
            return true;
        }
        function finish() {
            clearTimeout(timer);
            if (state.pending === request) state.pending = null;
        }
        function fail(stage) {
            if (!current()) return;
            if (!state.warned) console.warn('TIDEBREAK_PREVIEW ' + stage);
            state.warned = true;
            finish();
        }
        request.signal.addEventListener('abort', finish, {once:true});
        var timer = setTimeout(function () {
            // Some encoders never call back under memory pressure. Retry with the other encoder.
            if (encoding && current()) state.syncFrames = 20;
            request.abort();
        }, 3000);
        function upload(bytes) {
            if (!current()) return;
            var size = bytes.length;
            if (size < 4 || size > maxBytes || bytes[0] !== 255 || bytes[1] !== 216 ||
                bytes[size-2] !== 255 || bytes[size-1] !== 217) { fail('jpeg'); return; }
            encoding = false;
            // A single byte array gives the LAN listener a known Content-Length even when a
            // WebKit encoder backed its Blob with a temporary file. Never send a chunked stream.
            var packet = new Uint8Array(32 + size);
            for (var i = 0; i < 32; i++) packet[i] = token.charCodeAt(i);
            packet.set(bytes, 32);
            // Send only the origin, never the invite query. An empty referrer makes WebKit send Origin: null.
            try {
                fetch('/frame', {
                    method:'POST', mode:'same-origin', credentials:'omit', cache:'no-store',
                    redirect:'error', referrerPolicy:'strict-origin', signal:request.signal,
                    headers:{'Content-Type':'application/octet-stream'}, body:packet
                }).then(function (response) {
                    if (!current()) return;
                    if (!response.ok) { fail('http ' + response.status); return; }
                    state.warned = false;
                    finish();
                }, function () { fail('upload'); });
            } catch (error) { fail('upload'); }
        }
        // Use the synchronous JPEG encoder only if the async one failed, on the small copy.
        // A delayed result must never be sent after the phone has stopped sharing.
        function fallback() {
            if (!current()) return;
            try {
                var prefix = 'data:image/jpeg;base64,';
                var url = state.canvas.toDataURL('image/jpeg', 0.48);
                if (url.indexOf(prefix) !== 0 || url.length - prefix.length > 4 * Math.ceil(maxBytes / 3)) {
                    fail('encode');
                    return;
                }
                var binary = atob(url.slice(prefix.length));
                var bytes = new Uint8Array(binary.length);
                for (var i = 0; i < bytes.length; i++) bytes[i] = binary.charCodeAt(i);
                upload(bytes);
            } catch (error) { fail('encode'); }
        }
        function encoded(image) {
            if (!current()) return;
            if (!image || image.type !== 'image/jpeg' || image.size < 4 || image.size > maxBytes ||
                typeof image.arrayBuffer !== 'function') { fallback(); return; }
            try {
                image.arrayBuffer().then(function (buffer) {
                    if (current()) upload(new Uint8Array(buffer));
                }, fallback);
            } catch (error) { fallback(); }
        }
        // Unity finishes the WebGL blit after WaitForEndOfFrame. Read in the same task
        // before the browser can discard the composited drawing buffer.
        Promise.resolve().then(function () {
            if (!current()) return;
            if (!source.width || !source.height) { finish(); return; }
            try {
                var scale = Math.min(1, 480 / Math.max(source.width, source.height));
                var w = Math.max(1, Math.round(source.width * scale));
                var h = Math.max(1, Math.round(source.height * scale));
                if (state.canvas.width !== w) state.canvas.width = w;
                if (state.canvas.height !== h) state.canvas.height = h;
                state.ctx.drawImage(source, 0, 0, w, h);
            } catch (error) {
                fail('capture');
                state.stop();
                return;
            }
            // Keep subsequent frames live for five seconds before probing a stalled encoder again.
            if (state.syncFrames > 0) { state.syncFrames--; fallback(); return; }
            if (typeof state.canvas.toBlob !== 'function') { fallback(); return; }
            try { state.canvas.toBlob(encoded, 'image/jpeg', 0.64); }
            catch (error) { fallback(); }
        });
    },

    TideMobileStop: function () {
        var state = Module['tideMobilePreview'];
        if (state) state.stop();
    }
});
