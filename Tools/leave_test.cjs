'use strict';
// Run the production WebGL departure bridge without a browser or a live room.
const fs = require('node:fs');
const vm = require('node:vm');
const path = require('node:path');
const assert = require('node:assert/strict');

const script = fs.readFileSync(path.join(__dirname, '../Assets/Tidebreak/Runtime/Departure.jslib'), 'utf8');
const origin = 'http://127.0.0.1:37691';
const first = 'a'.repeat(32), second = 'b'.repeat(32);
const release = fs.readFileSync(path.join(__dirname,'../ProjectSettings/ProjectSettings.asset'),'utf8')
    .match(/bundleVersion: (\d+\.\d+\.\d+)/)[1];
const mobile = token => release + '|' + token + '|001234|bye|0|';
const packets = {
    '/mobile': mobile(first),
    '/sync': JSON.stringify({version:6,release,peer:first,code:'001234',leave:true}),
    '/watch': '2@'+release+'|001234|' + first + '|bye'
};
const flush = () => new Promise(resolve => setImmediate(resolve));

/** Keep callbacks alive so tests can simulate a delayed event and an outstanding request. */
function page(options = {}) {
    const api = {}, hooks = new Map(), requests = [], beacons = [];
    const window = {
        location: {origin: options.origin ?? origin},
        addEventListener(name, listener) {
            if (!hooks.has(name)) hooks.set(name, new Set());
            hooks.get(name).add(listener);
        },
        removeEventListener(name, listener) {
            hooks.get(name)?.delete(listener);
        }
    };
    const fire = (name, extra) => {
        for (const callback of [...(hooks.get(name) || [])]) callback({type:name, ...extra});
    };
    const navigator = {
        sendBeacon(url, body) {
            beacons.push({url,body});
            if (options.beacon === 'throw') throw new TypeError('beacon refused');
            return options.beacon !== 'refuse';
        }
    };
    if (options.beacon === 'missing') delete navigator.sendBeacon;
    function fetch(url, init) {
        if (options.fetch === 'throw') throw new TypeError('keepalive unavailable');
        return new Promise((resolve, reject) => requests.push({url,init,resolve,reject}));
    }
    class Request {}
    if (options.fetch !== 'noKeepalive') Request.prototype.keepalive = false;
    vm.runInNewContext(script, {
        Module:{}, LibraryManager:{library:api}, mergeInto:Object.assign, UTF8ToString:s=>s,
        window, document:window, navigator, Request, fetch:options.fetch === 'missing' ? undefined : fetch
    });
    return {
        arm:api.TideArmLeave, end:api.TideEndLeave,
        hides:() => [...(hooks.get('pagehide') || [])],
        fire, requests, beacons
    };
}

function checkRequest(request, endpoint, packet) {
    const {url,init} = request;
    assert.equal(url,endpoint);
    assert.equal(init.body,packet);
    assert.equal(init.method,'POST');
    assert.equal(init.keepalive,true);
    assert.equal(init.mode,'same-origin');
    assert.equal(init.credentials,'omit');
    assert.equal(init.cache,'no-store');
    assert.equal(init.redirect,'error');
    assert.equal(init.referrer,undefined);
    assert.equal(init.referrerPolicy,'strict-origin');
    assert.equal(init.headers['Content-Type'],'text/plain');
}

async function test() {
    for (const [route,body] of Object.entries(packets)) {
        for (const persisted of [false,true]) {
            const p = page();
            p.arm(origin + route,body);
            p.fire('visibilitychange',{hidden:true});
            p.fire('blur');
            p.fire('visibilitychange',{hidden:false});
            assert.equal(p.hides().length,1);
            assert.equal(p.requests.length + p.beacons.length,0);
            p.fire('pagehide',{persisted});
            p.fire('pageshow',{persisted});
            p.fire('pagehide',{persisted:false});
            assert.equal(p.hides().length,0);
            assert.equal(p.requests.length,1);
            checkRequest(p.requests[0],route,body);
            p.requests[0].resolve({ok:true});
            await flush();
            assert.equal(p.beacons.length,0);
        }
    }

    const url = origin + '/mobile', old = mobile(first), fresh = mobile(second);
    const guarded = page();
    for (const wrong of [
        'http://127.0.0.1:37692/mobile', 'https://127.0.0.1:37691/sync',
        'http://localhost:37691/watch', '/mobile', origin + '//mobile', origin + '/frame',
        origin + '/mobile?m', origin + '/sync#bye', origin + '/watch/', origin + '/other'
    ]) guarded.arm(wrong,old);
    guarded.arm(url,'');
    guarded.arm(url,'x'.repeat(1025));
    assert.equal(guarded.hides().length,0);
    for (const inactiveOrigin of ['null','']) {
        const local = page({origin:inactiveOrigin});
        local.arm(url,old);
        local.arm(inactiveOrigin + '/mobile',old);
        assert.equal(local.hides().length,0);
    }

    // Invalid updates leave the registered peer intact. Cancelling a link never sends anything.
    guarded.arm(url,old);
    guarded.arm('http://127.0.0.1:37692/mobile',fresh);
    assert.equal(guarded.end(origin + '/sync',old,1),0);
    assert.equal(guarded.end(url,fresh,1),0);
    assert.equal(guarded.end(url,old,0),1);
    guarded.fire('pagehide');
    assert.equal(guarded.requests.length + guarded.beacons.length,0);

    // A stale event or an old Unity coroutine cannot accidentally close the new phone.
    const paired = page();
    paired.arm(url,old);
    const oldHide = paired.hides()[0];
    paired.arm(url,fresh);
    oldHide();
    assert.equal(paired.end(url,old,1),0);
    assert.equal(paired.end(url,old,0),0);
    assert.equal(paired.hides().length,1);
    assert.equal(paired.requests.length + paired.beacons.length,0);
    assert.equal(paired.end(url,fresh,1),1);
    paired.fire('pagehide');
    assert.equal(paired.requests.length,1);
    checkRequest(paired.requests[0],'/mobile',fresh);

    // A rejected keepalive retries only the original token, even after another pairing.
    paired.arm(url,old);
    paired.requests[0].reject(new Error('offline'));
    await flush();
    assert.deepEqual(paired.beacons,[{url:'/mobile',body:fresh}]);
    assert.equal(paired.hides().length,1);
    paired.fire('pagehide',{persisted:true});
    checkRequest(paired.requests[1],'/mobile',old);

    for (const fetch of ['missing','noKeepalive','throw']) {
        const p = page({fetch});
        p.arm(url,old);
        p.fire('pagehide',{persisted:true});
        assert.equal(p.requests.length,0);
        assert.deepEqual(p.beacons,[{url:'/mobile',body:old}]);
        assert.equal(p.hides().length,0);
    }
    for (const beacon of ['missing','refuse','throw']) {
        const p = page({fetch:'missing',beacon});
        p.arm(url,old);
        // A zero result lets the Unity menu perform its ordinary short POST.
        assert.equal(p.end(url,old,1),0);
        assert.equal(p.hides().length,0);
        p.fire('pagehide');
        assert.equal(p.beacons.length,beacon === 'missing' ? 0 : 1);
    }
    console.log('Departure OK: three endpoints, pagehide and BFCache, background, same origin, cancellation, re-pairing, keepalive and beacon fallbacks.');
}

test().catch(error => { console.error(error); process.exitCode = 1; });
