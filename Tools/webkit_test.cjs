'use strict';
// Template contract only. This test uses a mock DOM and no browser, WebGL context or Apple hardware.
const fs=require('node:fs'),path=require('node:path'),vm=require('node:vm');
const assert=require('node:assert/strict');
const page=fs.readFileSync(process.argv[2]||path.join(__dirname,'web.html'),'utf8');
const script=page.split('<script>')[1].split('</script>')[0];
for(const side of ['top','bottom','left','right'])assert.ok(page.includes('env(safe-area-inset-'+side));
assert.ok(page.includes('viewport-fit=cover')&&page.includes('height:100dvh'));
assert.ok(page.includes('name="referrer" content="strict-origin"'));

function target(props={}){
  const handlers={};
  return Object.assign(props,{
    addEventListener(name,callback,opts){handlers[name]={callback,opts}},
    fire(name,event={}){handlers[name]?.callback(event)},handlers
  });
}

async function launch({ua='iPhone AppleWebKit',platform='iPhone',touches=5,query='?m',ratio=3,
                       viewport=true,offline=false,nativeDecoder=false,language='zh-CN',reject=false}={}){
  const frames=[],timers=new Map(),nodes={},module={},logs=[],blobs=[],revoked=[];
  let config,loader,reloads=0,resize;
  const get=id=>nodes[id]||=target({style:{},hidden:true,focus(){},remove(){}});
  const view=target({width:390,height:740,pageLeft:0,pageTop:0});
  const canvas=get('game');
  const insets={horizontal:0,vertical:56};
  Object.defineProperties(canvas,{
    clientWidth:{get:()=>parseInt(get('stage').style.width)},
    clientHeight:{get:()=>parseInt(get('stage').style.height)}
  });
  const window=target({
    devicePixelRatio:ratio,innerWidth:375,innerHeight:600,visualViewport:viewport?view:null,
    requestAnimationFrame:cb=>frames.push(cb),location:{search:query,reload(){reloads++}},
    getComputedStyle:()=>({paddingLeft:insets.horizontal/2+'px',paddingRight:insets.horizontal/2+'px',
      paddingTop:'0px',paddingBottom:insets.vertical+'px'}),
    ResizeObserver:class{constructor(cb){resize=cb}observe(element){assert.ok(element===canvas||element===get('insets'))}}
  });
  const document=target({
    hidden:false,createElement:()=>({}),getElementById:get,
    head:{appendChild(node){loader=node}}
  });
  const raw=[Buffer.from('loader'),Buffer.from('framework'),Buffer.alloc(210000,37),Buffer.from([0,255])];
  const source=offline?script.replace('/*@PAYLOAD@*/null',JSON.stringify(raw.map(b=>b.toString('base64')))):script;
  class Bytes extends Uint8Array {}
  Bytes.fromBase64=nativeDecoder?part=>Buffer.from(part,'base64'):undefined;
  vm.runInNewContext(source,{
    document,window,navigator:{language,userAgent:ua,platform,maxTouchPoints:touches},
    setTimeout(cb,ms){timers.set(ms,cb);return ms},clearTimeout(ms){timers.delete(ms)},
    Uint8Array:Bytes,Blob,atob:part=>{assert.ok(!nativeDecoder);return atob(part)},
    URL:{createObjectURL(blob){blobs.push(blob);return 'blob:'+blobs.length},revokeObjectURL:url=>revoked.push(url)},
    console:{log:line=>logs.push(line),error(){}},
    createUnityInstance:async(element,cfg,progress)=>{
      assert.equal(element,canvas);config=cfg;progress(.5);
      if(reject)throw new Error('WebGL 2');
      return {Module:module};
    }
  });
  assert.equal(loader.src,offline?'blob:1':'Build/Tidebreak.loader.js');
  await loader.onload();
  const flush=()=>frames.splice(0).forEach(cb=>cb());
  flush();
  assert.equal(config.matchWebGLToCanvasSize,true);
  assert.equal(config.productVersion,'1.13.0');
  assert.equal(nodes.value.textContent,'50%');
  assert.equal(logs.includes('TIDEBREAK_WEB_STARTED'),!reject);
  if(offline){
    assert.deepEqual(revoked,['blob:1','blob:2','blob:3','blob:4']);
    for(let i=0;i<4;i++)assert.deepEqual(Buffer.from(await blobs[i].arrayBuffer()),raw[i]);
  }
  return {window,document,canvas,insets,view,nodes,config,module,frames,flush,timers,resize,reloads:()=>reloads};
}

(async()=>{
  const phone=await launch();
  const {window,document,canvas,view,frames,insets,flush,nodes,config,module,timers}=phone;
  assert.equal(config.webglContextAttributes.preserveDrawingBuffer,true);
  assert.equal(config.webglContextAttributes.powerPreference,2);
  assert.equal(module.devicePixelRatio,2);
  assert.equal(nodes.stage.style.height,'740px');
  Object.assign(view,{width:844.8,height:374.2,pageTop:1.6,pageLeft:2});
  Object.assign(insets,{horizontal:94,vertical:21});
  window.fire('orientationchange');view.fire('resize');view.fire('scroll');window.fire('resize');
  assert.equal(frames.length,1);
  flush();
  assert.equal(nodes.stage.style.top,'2px');assert.equal(nodes.stage.style.left,'2px');
  assert.equal(canvas.clientWidth,844);assert.equal(canvas.clientHeight,374);
  assert.deepEqual(Array.from(canvas.tideInsets),[47/844,21/374,47/844,0]);
  view.height=390;timers.get(350)();flush();assert.equal(canvas.clientHeight,390);
  view.height=0;view.fire('resize');flush();assert.equal(canvas.clientHeight,390);
  Object.assign(view,{width:1024,height:1366});
  document.fire('webkitfullscreenchange');flush();
  const pixels=()=>module.devicePixelRatio**2*canvas.clientWidth*canvas.clientHeight;
  assert.ok(Math.abs(pixels()-1350000)<1);
  insets.horizontal=0;phone.resize();flush();assert.equal(canvas.tideInsets[0],0);assert.ok(Math.abs(pixels()-1350000)<1);
  for(const name of ['gesturestart','gesturechange','touchmove']){
    assert.equal(canvas.handlers[name].opts.passive,false);
    let count=0;
    for(const cancelable of [true,false])canvas.fire(name,{cancelable,preventDefault(){count++}});
    assert.equal(count,1);
  }
  assert.equal(canvas.handlers.touchstart.opts.passive,true);
  canvas.fire('touchstart');assert.equal(nodes.sound.hidden,true);
  document.hidden=true;document.fire('visibilitychange');assert.equal(nodes.sound.hidden,true);
  document.hidden=false;document.fire('visibilitychange');assert.equal(nodes.sound.hidden,false);
  timers.get(2700)();assert.equal(nodes.sound.hidden,true);
  window.fire('pageshow');assert.equal(nodes.sound.hidden,false);
  canvas.fire('webglcontextlost');assert.equal(nodes.fault.hidden,false);
  assert.equal(phone.reloads(),0);nodes.retry.onclick();assert.equal(phone.reloads(),1);

  const pad=await launch({ua:'Macintosh AppleWebKit Safari',platform:'MacIntel',viewport:false});
  assert.equal(pad.nodes.stage.style.height,'600px');
  assert.equal(pad.config.webglContextAttributes.preserveDrawingBuffer,true);
  for(const query of ['?join=123456','?watch=123456','?m=1','']){
    const p=await launch({query});assert.equal(p.config.webglContextAttributes,undefined);
  }
  for(const [platform,ua] of [['MacIntel','Macintosh AppleWebKit Safari'],['Linux','Android AppleWebKit Chrome']]){
    const normal=await launch({platform,ua,touches:platform==='MacIntel'?0:5});
    assert.equal(normal.config.webglContextAttributes,undefined);
    for(const scale of [1,1.25,1.5,2,3,undefined]){
      normal.window.devicePixelRatio=scale;
      normal.window.fire('resize');normal.document.fire('fullscreenchange');
      assert.equal(normal.module.devicePixelRatio,Math.min(scale||1,1.5));
    }
  }
  for(const nativeDecoder of [false,true]){
    const result=await launch({offline:true,query:'',language:'en',nativeDecoder,reject:nativeDecoder});
    if(nativeDecoder)assert.equal(result.nodes.reason.textContent,'UNABLE TO START');
  }
  console.log('Passed template checks for iPhone, iPad, non-mobile fallback, touch, rotation, recovery and offline decoding. Mock DOM only.');
})().catch(e=>{console.error(e);process.exitCode=1});
