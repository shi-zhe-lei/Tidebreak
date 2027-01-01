mergeInto(LibraryManager.library, {
    // Called only after the paired phone consents to preview. The source is the Unity canvas alone.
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
            if (typeof canvas.toBlob !== 'function') return;
            var ctx = canvas.getContext('2d', {alpha:false});
            if (!ctx) return;
            state = {token:token, canvas:canvas, ctx:ctx, pending:null};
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
        function finish() {
            clearTimeout(timer);
            if (state.pending === request) state.pending = null;
        }
        request.signal.addEventListener('abort', finish, {once:true});
        var timer = setTimeout(function () { request.abort(); }, 3000);
        // Unity finishes its WebGL blit after WaitForEndOfFrame returns. Read the completed
        // buffer before browser compositing, without preserving it for every frame of every race.
        Promise.resolve().then(function () {
            if (state.pending !== request || Module['tideMobilePreview'] !== state) return;
            if (document.hidden) { state.stop(); return; }
            try {
                var scale = Math.min(1, 480 / Math.max(source.width, source.height));
                var w = Math.max(1, Math.round(source.width * scale));
                var h = Math.max(1, Math.round(source.height * scale));
                if (state.canvas.width !== w) state.canvas.width = w;
                if (state.canvas.height !== h) state.canvas.height = h;
                state.ctx.drawImage(source, 0, 0, w, h);
                state.canvas.toBlob(function (image) {
                    // An older encoder can complete after stop, timeout, or re-pairing with the same token.
                    if (state.pending !== request || Module['tideMobilePreview'] !== state) return;
                    if (document.hidden || !image || image.type !== 'image/jpeg' ||
                        image.size < 4 || image.size > 131072) { finish(); return; }
                    fetch('/frame', {
                        method:'POST', mode:'same-origin', credentials:'omit', cache:'no-store',
                        redirect:'error', referrerPolicy:'no-referrer', signal:request.signal,
                        body:new Blob([token, image], {type:'application/octet-stream'})
                    }).then(finish, finish);
                }, 'image/jpeg', 0.64);
            } catch (error) {
                finish();
                if (error.name !== 'SecurityError' && error.name !== 'InvalidStateError') throw error;
            }
        });
    },

    TideMobileStop: function () {
        var state = Module['tideMobilePreview'];
        if (state) state.stop();
    }
});
