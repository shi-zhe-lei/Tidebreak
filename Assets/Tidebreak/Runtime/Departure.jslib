mergeInto(LibraryManager.library, {
    // Never register for an offline build or a different origin. Hiding a tab is not a departure.
    TideArmLeave: function (address, packet) {
        if (typeof window === 'undefined') return;
        var url = UTF8ToString(address), body = UTF8ToString(packet);
        var path = url.slice(window.location.origin.length);
        if (!window.location.origin || window.location.origin === 'null' ||
            url !== window.location.origin + path || !/^\/(sync|mobile|watch)$/.test(path) ||
            !body || body.length > 1024) return;
        var previous = Module['tideLeave'];
        if (previous) previous.release(false);
        var link = {url:url, body:body};
        link.release = function (notify) {
            if (Module['tideLeave'] !== link) return 1;
            window.removeEventListener('pagehide', link.hide);
            Module['tideLeave'] = null;
            if (!notify) return 1;
            function beacon() {
                try {
                    return typeof navigator !== 'undefined' && navigator.sendBeacon &&
                           navigator.sendBeacon(path, body) ? 1 : 0;
                } catch (error) { return 0; }
            }
            // The request contains only a leave packet. A rejected fetch may safely retry the same identity.
            try {
                if (typeof fetch !== 'function' || typeof Request === 'undefined' ||
                    !('keepalive' in Request.prototype)) return beacon();
                fetch(path,{method:'POST',body:body,keepalive:true,mode:'same-origin',
                    credentials:'omit',redirect:'error',referrerPolicy:'strict-origin',
                    cache:'no-store',headers:{'Content-Type':'text/plain'}}).catch(beacon);
                return 1;
            } catch (error) { return beacon(); }
        };
        link.hide = function () { link.release(true); };
        Module['tideLeave'] = link;
        window.addEventListener('pagehide',link.hide);
    },

    TideEndLeave: function (address, packet, send) {
        var link = Module['tideLeave'];
        if (!link || link.url !== UTF8ToString(address) || link.body !== UTF8ToString(packet)) return 0;
        return link.release(send);
    }
});
