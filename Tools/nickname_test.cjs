'use strict';
// Exercise the WebGL input bridge with a mock DOM and a UTF-8 buffer.
const fs = require('node:fs');
const vm = require('node:vm');
const path = require('node:path');
const assert = require('node:assert/strict');

const api = {};
let field, canvasFocus = 0;
const canvas = {
    parentElement: {appendChild(input) { assert.equal(field, undefined); field = input; }},
    focus() { canvasFocus++; }
};
const document = {
    createElement(tag) {
        assert.equal(tag, 'input');
        return {
            style: {}, attrs: {}, listeners: {}, selects: 0, focuses: 0,
            setAttribute(key, value) { this.attrs[key] = value; },
            addEventListener(key, callback) { this.listeners[key] = callback; },
            select() { this.selects++; }, focus() { this.focuses++; },
            remove() { assert.equal(field, this); field = undefined; }
        };
    }
};
const script = fs.readFileSync(path.join(__dirname, '../Assets/Tidebreak/Runtime/NicknameInput.jslib'), 'utf8');
vm.runInNewContext(script, {
    Module:{canvas}, LibraryManager:{library:api}, mergeInto:Object.assign, document,
    UTF8ToString:s=>s, lengthBytesUTF8:s=>Buffer.byteLength(s), _malloc:size=>Buffer.alloc(size),
    stringToUTF8(value, bytes, size) {
        assert.equal(Buffer.byteLength(value)+1, size);
        assert.equal(bytes.write(value,'utf8'), size-1);
    }
});
function read() {
    const data = api.TideNameRead();
    return data ? data.subarray(0,-1).toString('utf8') : '';
}
function key(key, attrs = {}) {
    let stopped = false, prevented = false;
    field.listeners.keydown({
        key, stopPropagation(){ stopped = true; }, preventDefault(){ prevented = true; }, ...attrs
    });
    assert.ok(stopped);
    return prevented;
}
api.TideNameOpen('TIDE', '输入昵称');
api.TideNameLayout(.25,.25,.5,.125);
assert.equal(field.attrs['aria-label'], '输入昵称');
assert.equal(field.attrs.autocomplete, 'off');
assert.equal(field.value,'TIDE');
assert.equal(field.style.width,'50%');
api.TideNameLayout(.125,.5,.75,.125);
assert.equal(field.style.top,'50%');
assert.equal(field.style.left,'12.5%');
assert.equal(field.selects,1,'A resize must preserve an active selection.');
field.listeners.compositionstart();
field.value='chaoxi';
field.listeners.input();
assert.equal(key('Enter'),false);
assert.equal(read(),'');
field.value='潮汐';
field.listeners.compositionend();
assert.equal(key('Enter',{keyCode:229}),false);
assert.equal(read(),'E潮汐');
assert.equal(read(),'');
field.value='潮汐 07';
field.listeners.input();
assert.equal(key('Enter'),true);
assert.equal(read(),'S潮汐 07');
api.TideNameClear();
assert.equal(field.value,'');
assert.equal(key('Escape'),true);
assert.equal(read(),'C');
api.TideNameClose();
assert.equal(field,undefined);
assert.equal(canvasFocus,1);
api.TideNameOpen('','Enter a name');
assert.equal(read(),'');
api.TideNameClose();
assert.equal(canvasFocus,2);
console.log('Nickname bridge passed (mock DOM, UTF-8, IME, save, cancel, resize, cleanup).');
