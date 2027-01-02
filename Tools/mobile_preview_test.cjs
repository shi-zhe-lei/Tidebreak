'use strict';
// Exercise the WebGL bridge with a fake canvas and manually completed requests.
const fs=require('fs'),vm=require('vm'),assert=require('node:assert/strict'),path=require('path');
const file=path.join(__dirname,'../Assets/Tidebreak/Runtime/MobilePreview.jslib');
const listeners=new Map(),timers=new Map(),queue=[],requests=[],draws=[],warnings=[];
const source={width:2560,height:1600},moduleState={canvas:source};
const sample=Buffer.from([255,216,4,255,217]);
const jpegUrl='data:image/jpeg;base64,'+sample.toString('base64');
let timeoutId=0,encode='blob',dataURL=jpegUrl,backupCalls=0;
const doc={
 hidden:false,
 addEventListener:(k,f)=>listeners.set(k,f),
 removeEventListener:(k,f)=>{assert.equal(listeners.get(k),f);listeners.delete(k)},
 createElement:(kind)=>{
   assert.equal(kind,'canvas');
   return {width:0,height:0,
     getContext:(type)=>{assert.equal(type,'2d');return {drawImage:(img,x,y,w,h)=>{
       if(encode==='lost')throw new DOMException('context lost','InvalidStateError');
       assert.equal(img,source);assert.equal(x+y,0);draws.push([w,h]);
     }}},
     toBlob:encode==='missing'?undefined:(callback,mime,quality)=>{
       assert.equal(mime,'image/jpeg');assert.equal(quality,.64);
       if(encode==='throw')throw new DOMException('not available','InvalidStateError');
       queue.push(callback);
     },
     toDataURL:(mime,quality)=>{
       backupCalls++;assert.equal(mime,'image/jpeg');assert.equal(quality,.48);return dataURL;
     }
   };
 }
};
const api={};
const navigator={userAgent:'AppleWebKit',platform:'MacIntel',maxTouchPoints:5};
const window={innerWidth:1024,innerHeight:768};
vm.runInNewContext(fs.readFileSync(file,'utf8'),{
 navigator,window,Module:moduleState,document:doc,LibraryManager:{library:api},mergeInto:Object.assign,UTF8ToString:s=>s,AbortController,atob,
 console:{warn:s=>warnings.push(s)},
 setTimeout:(f,ms)=>{assert.equal(ms,3000);timers.set(++timeoutId,f);return timeoutId},clearTimeout:id=>timers.delete(id),
 fetch:(url,options)=>new Promise((resolve,reject)=>{requests.push({url,options,resolve,reject})})
});
// iPad desktop identity, multitasking, desktop Safari, Android and pointer-only discovery.
assert.equal(api.TideTouchClass(),2);
window.innerWidth=478;
assert.equal(api.TideTouchClass(),1);
navigator.maxTouchPoints=0;
assert.equal(api.TideTouchClass(),0);
navigator.platform='Linux';
navigator.userAgent='Android';
assert.equal(api.TideTouchClass(),1);
window.innerWidth=1280;
assert.equal(api.TideTouchClass(),2);
navigator.userAgent='Firefox';
window.matchMedia=()=>({matches:true});
navigator.maxTouchPoints=5;
assert.equal(api.TideTouchClass(),2);
navigator.userAgent='iPhone';
window.innerHeight=375;
assert.equal(api.TideTouchClass(),1);
const id='0123456789abcdef'.repeat(2),other='f'.repeat(32),tick=api.TideMobileFrame,stop=api.TideMobileStop;
const jpg=(bytes=sample)=>new Blob([bytes],{type:'image/jpeg'});
const timeout=()=>{assert.equal(timers.size,1);timers.values().next().value()};
const flush=()=>new Promise(resolve=>setImmediate(resolve));
const send=async(image=jpg())=>{queue.shift()(image);await flush()};
const ok=async()=>{requests.at(-1).resolve({ok:true,status:200});await flush();assert.equal(timers.size,0)};
const check=(token=id,image=sample)=>{
 const {url,options}=requests.at(-1);
 assert.equal(url,'/frame');assert.equal(options.method,'POST');
 assert.equal(options.cache,'no-store');assert.equal(options.mode,'same-origin');assert.equal(options.credentials,'omit');
 assert.equal(options.redirect,'error');assert.equal(options.referrer,undefined);assert.equal(options.referrerPolicy,'strict-origin');
 assert.equal(options.headers['Content-Type'],'application/octet-stream');
 assert(ArrayBuffer.isView(options.body));
 const payload=Buffer.from(options.body);
 assert.equal(payload.toString('ascii',0,32),token);assert.deepEqual(payload.slice(32),image);
};
(async()=>{
 stop();tick('');tick('x'.repeat(32));tick(id.slice(1));doc.hidden=true;tick(id);doc.hidden=false;
 assert.equal(draws.length,0);
 // An end-of-frame callback can run before Unity blits to the browser canvas.
 tick(id);stop();await flush();assert.equal(draws.length,0);
 tick(id);doc.hidden=true;await flush();doc.hidden=false;
 assert.equal(draws.length,0);assert.equal(timers.size,0);
 tick(id);tick(id);assert.equal(draws.length,0);await flush();
 assert.deepEqual(draws,[[480,300]]);await send();tick(id);assert.equal(draws.length,1);
 check();await ok();assert.equal(backupCalls,0);
 // Handle rotation between the Unity tick and the deferred capture, including a zero-size transition.
 tick(id);source.width=0;await flush();assert.equal(draws.length,1);assert.equal(timers.size,0);
 source.width=1080;source.height=1920;tick(id);await flush();assert.deepEqual(draws.at(-1),[270,480]);
 stop();tick(id);await flush();
 await send();assert.equal(requests.length,1);await send();assert.equal(requests.length,2);
 tick(other);assert(requests[1].options.signal.aborted);await flush();await send();check(other);
 doc.hidden=true;listeners.get('visibilitychange')();assert(requests.at(-1).options.signal.aborted);assert.equal(listeners.size,0);
 doc.hidden=false;tick(id);await flush();timeout();tick(id);await flush();
 // The second attempt uses a small data URL if the first encoder never finished.
 assert.equal(backupCalls,1);check();await send();assert.equal(requests.length,4);
 timeout();assert(requests[3].options.signal.aborted);source.width=320;source.height=220;
 for(let i=1;i<20;i++){tick(id);await flush();check();await ok()}
 assert.equal(backupCalls,20);const afterFallback=requests.length;
 // Race stop and a delayed blob read, then re-pair with the same token.
 tick(id);await flush();let complete;
 queue.shift()({type:'image/jpeg',size:5,arrayBuffer:()=>new Promise(resolve=>{complete=resolve})});
 stop();tick(id);await flush();complete(sample);await flush();assert.equal(requests.length,afterFallback);
 await send();check();await ok();
 const rejected=[null,jpg('abc'),new Blob(['aaaa'],{type:'image/png'}),jpg(Buffer.alloc(131073)),
   {size:12,type:'image/jpeg'}, {size:24,type:'image/jpeg',arrayBuffer:()=>Promise.reject(new Error('failed'))}];
 for(const bad of rejected){
   const count=backupCalls;
   tick(id);await flush();await send(bad);assert.equal(backupCalls,count+1);check();await ok();
 }
 assert.deepEqual(draws.at(-1),[320,220]);
 const max=Buffer.alloc(131072);max.set([255,216]);max.set([255,217],max.length-2);
 tick(id);await flush();await send(jpg(max));check(id,max);await ok();
 const count=requests.length;
 tick(id);await flush();await send(jpg(Buffer.alloc(42)));
 for(dataURL of ['data:,','data:image/png;base64,YWJj','data:image/jpeg;base64,'+'A'.repeat(200000)]){
   tick(id);await flush();await send(null);
 }
 assert.equal(requests.length,count);assert.equal(timers.size,0);dataURL=jpegUrl;
 stop();encode='lost';tick(id);await flush();assert.equal(timers.size,0);assert.equal(moduleState.tideMobilePreview,null);
 for(encode of ['throw','missing']){
   stop();tick(id);await flush();check();await ok();
 }
 stop();encode='blob';tick(id);await flush();await send();
 requests.at(-1).reject(new Error('offline'));await flush();assert.equal(timers.size,0);
 tick(id);await flush();await send();await ok();
 tick(id);await flush();await send();requests.at(-1).resolve({ok:false,status:404});await flush();
 assert(warnings.includes('TIDEBREAK_PREVIEW http 404'));assert(warnings.every(message=>!message.includes(id)));
 tick(id);await flush();await send();stop();stop();
 assert(requests.at(-1).options.signal.aborted);assert.equal(timers.size,0);
 assert.equal(listeners.size,0);assert.equal(moduleState.tideMobilePreview,null);assert.equal(queue.length,0);
 console.log('MobilePreview OK: deferred capture, rotation, byte POST, same-origin policy, JPEG limits and fallback, timeout, hidden and stale callbacks.');
})().catch(e=>{console.error(e);process.exitCode=1});
