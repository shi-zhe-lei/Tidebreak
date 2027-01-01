'use strict';
// Exercise the WebGL bridge with a fake canvas and manually completed requests.
const fs=require('fs'),vm=require('vm'),assert=require('node:assert/strict'),path=require('path');
const file=path.join(__dirname,'../Assets/Tidebreak/Runtime/MobilePreview.jslib');
const listeners=new Map(),timers=new Map(),queue=[],requests=[],draws=[];
const source={width:2560,height:1600},moduleState={canvas:source};
let timeoutId=0;
const doc={
 hidden:false,
 addEventListener:(k,f)=>listeners.set(k,f),
 removeEventListener:(k,f)=>{assert.equal(listeners.get(k),f);listeners.delete(k)},
 createElement:(kind)=>{
   assert.equal(kind,'canvas');
   return {width:0,height:0,
     getContext:(type)=>{assert.equal(type,'2d');return {drawImage:(img,x,y,w,h)=>{assert.equal(img,source);assert.equal(x+y,0);draws.push([w,h])}}},
     toBlob:(callback,mime,quality)=>{assert.equal(mime,'image/jpeg');assert.equal(quality,.64);queue.push(callback)}
   }
 }
};
const api={};
vm.runInNewContext(fs.readFileSync(file,'utf8'),{
 Module:moduleState,document:doc,LibraryManager:{library:api},mergeInto:Object.assign,UTF8ToString:s=>s,AbortController,Blob,
 setTimeout:(f,ms)=>{assert.equal(ms,3000);timers.set(++timeoutId,f);return timeoutId},clearTimeout:id=>timers.delete(id),
 fetch:(url,options)=>new Promise((resolve,reject)=>{requests.push({url,options,resolve,reject})})
});
const id='0123456789abcdef'.repeat(2),other='f'.repeat(32),tick=api.TideMobileFrame,stop=api.TideMobileStop;
const jpg=()=>new Blob([Buffer.from([255,216,4,255,217])],{type:'image/jpeg'});
const timeout=()=>{assert.equal(timers.size,1);timers.values().next().value()};
const send=()=>queue.shift()(jpg());
(async()=>{
 stop();tick('');tick('x'.repeat(32));tick(id.slice(1));doc.hidden=true;tick(id);doc.hidden=false;
 assert.equal(draws.length,0);
 // An end-of-frame callback can run before Unity blits to the browser canvas.
 tick(id);stop();await Promise.resolve();assert.equal(draws.length,0);
 tick(id);doc.hidden=true;await Promise.resolve();doc.hidden=false;
 assert.equal(draws.length,0);assert.equal(timers.size,0);
 tick(id);tick(id);assert.equal(draws.length,0);await Promise.resolve();
 assert.deepEqual(draws,[[480,300]]);send();tick(id);assert.equal(draws.length,1);
 const {url,options,resolve}=requests[0];assert.equal(url,'/frame');assert.equal(options.method,'POST');
 assert.equal(options.cache,'no-store');assert.equal(options.mode,'same-origin');assert.equal(options.credentials,'omit');
 assert.equal(options.redirect,'error');assert.equal(options.referrerPolicy,'no-referrer');
 const payload=Buffer.from(await options.body.arrayBuffer());
 assert.equal(payload.toString('ascii',0,32),id);assert.deepEqual([...payload.slice(32)],[255,216,4,255,217]);
 resolve();await Promise.resolve();assert.equal(timers.size,0);
 source.width=1080;source.height=1920;tick(id);await Promise.resolve();assert.deepEqual(draws.at(-1),[270,480]);
 stop();tick(id);await Promise.resolve();
 send();assert.equal(requests.length,1);send();assert.equal(requests.length,2);
 tick(other);assert(requests[1].options.signal.aborted);await Promise.resolve();send();
 assert.equal((await requests.at(-1).options.body.text()).slice(0,32),other);
 doc.hidden=true;listeners.get('visibilitychange')();assert(requests.at(-1).options.signal.aborted);assert.equal(listeners.size,0);
 doc.hidden=false;tick(id);await Promise.resolve();timeout();tick(id);await Promise.resolve();send();assert.equal(requests.length,3);send();timeout();
 assert(requests[3].options.signal.aborted);source.width=320;source.height=220;
 for(const bad of [null,new Blob(['abc'],{type:'image/jpeg'}),new Blob(['aaaa'],{type:'image/png'}),new Blob([Buffer.alloc(131073)],{type:'image/jpeg'})]){tick(id);await Promise.resolve();queue.shift()(bad)}
 assert.equal(requests.length,4);assert.deepEqual(draws.at(-1),[320,220]);
 tick(id);await Promise.resolve();queue.shift()(new Blob([Buffer.alloc(131072)],{type:'image/jpeg'}));assert.equal(requests.at(-1).options.body.size,131104);
 requests.at(-1).reject(new Error('offline'));await Promise.resolve();tick(id);await Promise.resolve();send();stop();stop();
 assert.equal(requests.length,6);assert(requests.at(-1).options.signal.aborted);assert.equal(timers.size,0);
 assert.equal(listeners.size,0);assert.equal(moduleState.tideMobilePreview,null);
 console.log('MobilePreview OK: deferred canvas read, token, canvas sizes, JPEG bounds, same-origin POST, one in flight, timeout, disconnect, hidden and stale callbacks.');
})().catch(e=>{console.error(e);process.exitCode=1});
