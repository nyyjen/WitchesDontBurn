// Browser regression for the actual unmodified ZIP served from a local, loopback-only iframe.
// node touch_flow.js <extracted directory> <evidence directory> [phone|desktop|compact|tablet|limits]
const { chromium } = require("playwright-core");
const assert = require("node:assert/strict");
const fs = require("node:fs"), http = require("node:http"), path = require("node:path");
const [site, output, profile="phone"] = process.argv.slice(2);
const root = path.resolve(site), desktop = profile === "desktop";
assert(fs.statSync(path.join(root,"index.html")).isFile());
fs.mkdirSync(output, {recursive:true});
const events = path.join(output, "events.txt");
const log = (...args) => {
  const text = args.map(x => typeof x === 'string' ? x : JSON.stringify(x)).join(' ');
  console.log(text);
  fs.appendFileSync(events, text+"\n");
};
const nap = ms => new Promise(resolve=>setTimeout(resolve,ms));
const mime = {'.html':'text/html','.js':'text/javascript','.png':'image/png','.css':'text/css','.wasm':'application/wasm'};
const server=http.createServer((req,res)=>{
  if (req.url === "/") {
    res.writeHead(200,{"Content-Type":"text/html"});
    return res.end('<!doctype html><meta name="viewport" content="width=device-width, initial-scale=1"><style>body{margin:0}iframe{display:block;width:100vw;height:100vh;border:0}</style><iframe src="/index.html" allow="autoplay; fullscreen" allowfullscreen></iframe>');
  }
  if (req.url === "/favicon.ico") return res.writeHead(204).end();
  const file=path.resolve(root,"."+req.url.split("?")[0]);
  if (!file.startsWith(root+path.sep)||!fs.existsSync(file)||!fs.statSync(file).isFile()) return res.writeHead(404).end();
  res.writeHead(200,{"Content-Type":mime[path.extname(file)]||"application/octet-stream","Content-Length":fs.statSync(file).size});
  fs.createReadStream(file).pipe(res);
});

async function play(browser) {
  const sizes = {desktop:[960,540],limits:[844,390],phone:[844,390],compact:[568,320],tablet:[1024,768]};
  const [width,height]=sizes[profile];
  const page=await browser.newPage({
    viewport:{width,height}, hasTouch:!desktop, isMobile:!desktop, deviceScaleFactor:desktop?1:2,
    ...desktop?{}:{userAgent:"Mozilla/5.0 (Linux; Android 14; Pixel 7) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/131.0.0.0 Mobile Safari/537.36"}
  });
  const errors=[];
  page.on("pageerror", e=>{errors.push(e.message);log("PAGEERROR",e.message)});
  const diagnostics=new Set();
  page.on("console", msg=>{
    const s=msg.text().trim();
    if (/WebGL:|GL_INVALID|GL_OUT_OF_MEMORY|framebuffer/i.test(s) && !diagnostics.has(s) && diagnostics.size<9) {log("GL",s.substring(0,220));diagnostics.add(s)}
    if (/exception|ReferenceError|TypeError|missing web audio|WebGL: too many errors|INVALID_FRAMEBUFFER_OPERATION|abort\(/i.test(s)) errors.push(s.substring(0,180));
    if (/Hidden\/|unsupported|not supported/i.test(s)) log('Graphics diagnostic',s.substring(0,140));
    if (/\[CastState\]|\[WitchController\]|Exception|^Rescued|^Total Score|^\[WindowManager\] Spawned|^\[WindowBehaviour\]|^Set burnt|error|No more|Audio context/i.test(s)) log("Unity",s.substring(0,150));
  });
  page.on('response',r=>{if(r.status()>=400)errors.push('HTTP '+r.status()+' '+r.url())});
  // Listen only to this local test frame, without copying audio buffers or changing gameplay.
  await page.addInitScript(()=>{
    const connect=AudioNode.prototype.connect, start=AudioBufferSourceNode.prototype.start;
    window.meters=[];window.starts=[];window.activeMusic=new Set();
    AudioNode.prototype.connect=function(dest,...args){
      const result=connect.call(this,dest,...args);
      if(dest instanceof AudioDestinationNode){
        const meter=this.context.createAnalyser();
        meter.fftSize=256;
        connect.call(this,meter);
        window.meters.push(meter);
      }
      return result;
    };
    AudioBufferSourceNode.prototype.start=function(...args) {
      window.starts.push([Number(this.buffer?.duration.toFixed(3)),this.loop]);
      const r=start.apply(this,args);
      if ([9.868,78.391,176.263].some(d=>Math.abs(d-this.buffer?.duration)<.02)) {
        window.activeMusic.add(this);
        this.addEventListener("ended",()=>window.activeMusic.delete(this),{once:true});
      }
      return r;
    };
  });
  await page.goto("http://127.0.0.1:"+server.address().port+"/");
  const f=page.frames().find(x=>x.url().endsWith("/index.html"));
  const canvas=f.locator("#unity-canvas"), pad=f.locator("#patrol-pad");
  const control=name=>f.locator('[data-pad="'+name+'"]');
  const phase=()=>pad.getAttribute("data-phase");
  const selected=name=>control(name).getAttribute("aria-pressed");
  const plays=()=>f.evaluate(()=>window.starts);
  const audio=async (duration,from=0)=> (await plays()).slice(from).some(([d])=>Math.abs(d-duration)<.018);
  const music=()=>f.evaluate(()=>Array.from(window.activeMusic,x=>Number(x.buffer?.duration.toFixed(3))));
  const energy=()=>f.evaluate(()=>Math.max(0,...window.meters.map(a=>{
    const data=new Float32Array(a.fftSize);a.getFloatTimeDomainData(data);
    return Math.max(...data.map(Math.abs));
  })));
  const screen=()=>page.screenshot({scale:"css",timeout:15000});
  let last=0;
  async function snap(name) {
    const pixels = await screen();
    fs.writeFileSync(path.join(output,name+".png"),pixels);
    // A live audio graph and a moving clock cannot rule out a black WebGL surface.
    // Inspect the middle of the rendered scene, away from the DOM controls.
    const lit=await page.evaluate(async data=>{
      const bitmap=await createImageBitmap(await (await fetch("data:image/png;base64,"+data)).blob());
      const sample=document.createElement('canvas');sample.width=32;sample.height=18;
      const ctx=sample.getContext('2d');
      ctx.drawImage(bitmap,bitmap.width*.25,bitmap.height*.30,bitmap.width*.5,bitmap.height*.4,0,0,32,18);
      bitmap.close();
      const rgb=ctx.getImageData(0,0,32,18).data;
      let n=0;
      for(let i=0;i<rgb.length;i+=4) if(rgb[i]+rgb[i+1]+rgb[i+2]>100) n++;
      return n;
    },pixels.toString('base64'));
    assert.ok(lit>100,"black or missing game image at "+name);
    if(["menu","fullmenu","activated","start","fullscreen"].includes(name)){
      log("Dimensions",name,await canvas.evaluate(c=>[c.width,c.height,c.clientWidth,c.clientHeight,window.devicePixelRatio,innerWidth,innerHeight,document.fullscreenElement?.tagName]));
    }
    const all=await plays();
    log("SNAP",name,await phase(),"lit",lit,"audio peak",Number((await energy()).toFixed(4)),"music",await music(),"starts",all.slice(last, last+12));
    last=all.length;
  }
  await f.waitForFunction(()=>document.querySelector('#unity-loading-bar').style.display==="none",null,{timeout:180000});
  await nap(2800);
  const touch=await page.context().newCDPSession(page);
  const fingers=new Map();
  const send = type => touch.send("Input.dispatchTouchEvent",{type,touchPoints:[...fingers.values()]});
  async function down(id,p){
    fingers.set(id,{x:p[0],y:p[1],id,radiusX:3,radiusY:3,force:.7});await send("touchStart");
  }
  async function drag(id,p) {
    Object.assign(fingers.get(id),{x:p[0],y:p[1]});await send("touchMove");
  }
  async function up(id) { const end=fingers.get(id);fingers.delete(id);await touch.send("Input.dispatchTouchEvent",{type:"touchEnd",touchPoints:[end]}) }
  async function cancel(){fingers.clear();await send("touchCancel")}
  async function tap(point,time=95,id=1){
    await down(id,point);await nap(time);await up(id);await nap(100);
  }
  async function center(name){
    const b=await control(name).boundingBox();
    assert.ok(b,'Missing visible '+name);return [b.x+b.width/2,b.y+b.height/2];
  }
  const button=async name=>tap(await center(name));
  const key=async(k,ms=118)=>{await page.keyboard.down(k);await nap(ms);await page.keyboard.up(k);await nap(150)};
  let box=await canvas.boundingBox();
  const point=(x,y)=>[box.x+x*box.width/960,box.y+y*box.height/540];
  async function act(x,y,ms=104,right=false) {
    const p=point(x,y);
    if (desktop) {
      await page.mouse.move(...p);await nap(90);
      await page.mouse.click(...p,{button:right?'right':'left',delay:ms});
    } else await tap(p,ms);
    await nap(170);
  }
  const timer = async()=>{
    const [x,y]=point(16,11);
    return page.screenshot({scale:'css',clip:{x,y,width:box.width*.08,height:box.height*.045}});
  };
  // Locate flames from the rendered pixels rather than reading Unity game state.
  const openings=[];
  for (const x of [367,441,513]) for (const y of [115,222,343,456]) if (x!==441||y!==222) openings.push([x,y]);
  for (const x of [615,710,800]) for (const y of [117,225,343,456]) if (x!==710||y!==456) openings.push([x,y]);
  for (const x of [100,183,266]) for (const y of [248,350,463]) if (x!==183||y!==463) openings.push([x,y]);
  let frame;
  const score = async()=>{
    frame = await screen();
    const data=frame.toString("base64");
    return page.evaluate(async({data,box,openings})=>{
      const image=await createImageBitmap(await (await fetch("data:image/png;base64,"+data)).blob());
      const c=document.createElement('canvas');c.width=960;c.height=540;
      const ctx=c.getContext("2d",{willReadFrequently:true});
      ctx.drawImage(image,box.x,box.y,box.width,box.height,0,0,960,540);
      image.close();
      return openings.map(([x,y])=>{
        let n=0;
        const a=ctx.getImageData(x-10,y+8,20,18).data;
        for(let j=0;j<a.length;j+=4)
          if (a[j]>134 && a[j+1]<181 && a[j+2]<78 && a[j]-a[j+1]>45) n++;
        return [x,y+15,n];
      });
    },{data,box,openings});
  };
  const find=async(filter=()=>true, seconds=10)=>{
    const end=Date.now()+seconds*1000;
    do {
      const hits=(await score()).filter(([x,y,n])=>n>=20 && filter(x,y)).sort((a,b)=>b[2]-a[2]);
      if (hits.length) {log('Visible target',hits[0]);return hits[0]}
      await nap(220);
    } while(Date.now()<end);
    return null;
  };
  log("Profile",profile,box);
  log("graphics",await f.evaluate(()=>{const gl = document.querySelector("canvas").getContext("webgl2");const ext = gl?.getExtension("WEBGL_debug_renderer_info");return ext ? gl.getParameter(ext.UNMASKED_RENDERER_WEBGL):"unknown"}));
  await snap("menu");
  assert.equal(await pad.isVisible(),!desktop);
  if (!desktop && profile!=="compact" && await control("expand").isVisible()) {
    await button("expand");await nap(370);
    assert.ok(await f.evaluate(()=>!!document.fullscreenElement),"mobile fullscreen");
    box=await canvas.boundingBox(); await snap("fullmenu");
    await button("expand");await nap(370);
    assert.ok(!await f.evaluate(()=>!!document.fullscreenElement),"return from mobile fullscreen");
    box=await canvas.boundingBox();
  }
  if (profile!=="compact") {
    await act(55,72);
    for(let i=0;i<8 && !await audio(9.868);i++) await nap(170);
    await snap("activated");
    assert.ok(await audio(9.868),"menu music");
  }
  await act(631,369);
  await nap(1400);
  await snap("start");
  if (!desktop) assert.equal(await phase(),"play","touch menu start");
  for(let i=0;i<7 && !await audio(78.39);i++) await nap(250);
  log("music",await audio(78.39),(await plays()).filter(([d])=>d>8),"peak",await energy());
  assert.deepEqual(await music(),[78.391],"one gameplay music source");
  if(profile==="compact" || profile==="tablet") {
    const [x,y]=await center('stick');
    await down(1,[x,y]);await drag(1,[x+40,y]);
    await tap(await center('cat'),100,2);
    await snap("thumbs");
    await cancel();await nap(300);
    await button("pause");await nap(350);await snap("paused");
    await button("resume");await nap(450);await snap("resumed");
    assert.equal(await phase(),"play");
    assert.equal(await selected("cat"),"false");
    assert.ok(await audio(78.39) && await energy()>0);
    assert.deepEqual(errors,[]);
    return;
  }
  if (desktop) await key('Escape'); else await button("pause");
  await nap(280);await snap("paused");
  const clock=await timer();
  await nap(1260);assert.ok(clock.equals(await timer()), "clock should freeze during pause");
  if (desktop) await key("Escape"); else await button("resume");
  await nap(1200);
  assert.ok(!clock.equals(await timer()),"clock should resume");
  if (!desktop) {
    await button('cat'); await act(476,55);
    assert.equal(await selected('cat'),'true','empty target should leave spell armed');
    await snap('invalid'); await button('cat');
    assert.equal(await selected('cat'),'false');
    // A short tap in water mode must not turn into a pickup or consume water.
    await button('water'); await act(440,60);
    assert.equal(await selected('water'),'true');
    let start=(await plays()).length;
    await down(1,point(440,60)); await nap(120); await cancel(); await nap(580);
    assert.ok(!await audio(10.101,start),'cancelled touch must not spray');
    await button('water');
  }
  if(profile==="limits"){
    // Reject long-distance rescues on actual occupied openings. The cat spell
    // should then succeed on that same distant window, for one charge only.
    const visited=new Set();
    let casts=0, far=false;
    for(let i=0;i<29 && casts<9;i++){
      const t=await find((x,y)=>!visited.has(x+":"+y) && (far || Math.abs(x-480)>220),5);
      if(!t) continue;
      const [x,y]=t;
      visited.add(x+":"+y);
      if(!far) {
        await button('rescue');
        await act(x,y,100);
        assert.equal(await selected('rescue'),'true','distant resident should not be picked up');
        await snap('farRescue'+i);
      }
      const from=(await plays()).length;
      if(await selected('cat')!=='true') await button('cat');
      await act(x,y,100);
      await nap(260);
      if(await audio(.534,from)) {
        casts++;
        assert.equal(await selected('cat'),'false');
        if(!far){far=true;await snap('farSpell')}
      } else {
        assert.equal(await selected('cat'),'true');
        if(!far) await button('cat');
      }
    }
    await snap('lastMagic');
    log("Successful spells",casts,"distant",far);
    assert.equal(casts,9);
    assert.ok(await control('cat').isDisabled());
    for(let i=0;i<3;i++){ await button('medic'); await nap(650) }
    await snap("noMedic");
    assert.ok(await control('medic').isDisabled());
    assert.equal(await selected("cat"),"false");
    const [x,y]=await center('stick');
    await down(1,[x,y]);await drag(1,[x-44,y]);await nap(2900);await up(1);
    await snap('farLeft');
    const distant=await find(x=>x>655,8);
    if(distant){
      const from=(await plays()).length;
      fs.writeFileSync(path.join(output,'outOfRange.png'),frame);
      await down(1,point(...distant));await nap(700);await snap('shortStream');await up(1);
      await nap(850);await snap("outcome");
      log("distant spray",await audio(10.101,from),"any in-range fire put out",(await plays()).slice(from).some(([d])=>d>=2.38&&d<2.57));
    }
    for(let i=0;i<76 && await phase()!=="results";i++) await nap(1970);
    await nap(2200); await snap('score'); await button('home');
    await nap(2200);await snap('home');
    assert.equal(await phase(),'menu');
    assert.deepEqual(errors,[]);
    return;
  }
  let carried=false, wet=false, cast=false;
  const close=(x,y)=>Math.hypot(x-480,y-270)<137;
  const spot=async(name,t)=>{
    fs.writeFileSync(path.join(output,name+".png"),frame);
    log('target in design coordinates',name,t.slice(0,2));
  };
  if(!desktop) await button('rescue');
  for(let i=0;i<3&&!carried;i++){
    const t=await find(close, i===0 ? 12 : 4);
    if(!t) break;

    await spot('pickup'+i,t);
    await act(t[0],t[1],95);
    await snap('passenger'+i);
    if(!desktop && !(await control('rescue').isDisabled())) {
      if(await selected('rescue')==='true') await button('rescue');
      continue;
    }
    const from=(await plays()).length;
    if (desktop) await key("s",2080);
    else {
      const [x,y]=await center('stick');
      await down(1,[x,y]);await drag(1,[x,y+40]);await nap(2000);await up(1);
    }
    await nap(390);await snap('delivery');
    carried=await audio(.836,from);
    break;
  }
  log("rescue sound",carried);
  // Cast anywhere, including on the opposite side of the level. Detect
  // success from the stock spell effect, not a simulated return value.
  const tried=new Set();
  for(let i=0;i<5&&!cast;i++){
    if(!desktop && await selected("cat")!=='true') await button("cat");
    const t=await find((x,y)=>Math.abs(x-480)>198 && !tried.has(x+":"+y),9);
    if(!t) break;
    tried.add(t[0]+":"+t[1]);
    const from=(await plays()).length;
    await spot("spell"+i,t);await act(t[0],t[1],100,true);
    await nap(400);await snap("magic"+i);
    cast=await audio(.534,from);
    if (cast) {
      if(!desktop) assert.equal(await selected('cat'),'false','clear cat after successful cast');
      await nap(560);await snap('catJump');
    }
  }
  if(!desktop && await selected('cat')==='true') await button('cat');
  log('cat sound',cast);
  if(desktop) await key("w",1450);
  else {
    const [x,y]=await center("stick");
    await down(1,[x,y]);await drag(1,[x,y-40]);
    await nap(440);
    await tap(await center('medic'),100,2);
    assert.ok(await control('stick').evaluate(e=>e.classList.contains('held')),'finger 1 released with finger 2');
    await snap("twoFingers");await nap(510);await up(1);
  }
  if(desktop) await key('Space');
  await nap(480);
  await snap("ambulance");
  if(!desktop) {
    await button("water");
    assert.equal(await selected('water'),'true');
  }
  for(let i=0;i<4&&!wet;i++){
    const t=await find((x,y)=>x>85&&x<835,9);
    if(!t) break;
    const from=(await plays()).length;
    await spot('aim'+i,t);
    const p=point(t[0],t[1]);
    if(desktop){await page.mouse.move(...p);await nap(100);await page.mouse.down()}
    else await down(1,p);
    await nap(630);await snap('stream'+i);
    if(desktop) await page.mouse.up(); else await up(1);
    await nap(1000);await snap('afterWater'+i);
    wet=(await plays()).slice(from).some(([d])=>d>=2.38 && d<2.57);
    log("spray sound",await audio(10.101,from),"extinguish sound",wet);
    if(!desktop && wet) assert.equal(await selected('water'),'false');
  }
  if(!desktop) {
    const [x,y]=await center("stick");
    await down(1,[x,y]);await drag(1,[x+45,y]);await down(2,point(465,213));
    await nap(90);await cancel();await nap(630);
    assert.ok(await control('stick').evaluate(e=>!e.classList.contains('held')));
    assert.ok(await f.locator('.aim').isHidden());
    await snap('cancelled');
    await page.setViewportSize({width:height,height:width});
    await nap(630); await snap("portrait");
    assert.equal(await phase(),'paused');
    await page.setViewportSize({width:740,height:360});
    await nap(660);await snap('rotated');await button('resume');
    await nap(300);assert.equal(await phase(),'play');
    box=await canvas.boundingBox();await snap('resumed');
  } else {
    await f.locator('#unity-fullscreen-button').click();
    await nap(800);await snap('fullscreen');
    assert.ok(await f.evaluate(()=>!!document.fullscreenElement),'desktop fullscreen');
    await f.evaluate(()=>document.exitFullscreen());
    await nap(600);await snap('windowed');
    assert.ok(!await f.evaluate(()=>!!document.fullscreenElement),'restore iframe');
  }
  const results=()=> desktop ? plays().then(a=>a.some(([d])=>d>160)) : phase().then(p=>p==="results");
  for(let i=0;i<72;i++){
    if(await results()) break;
    if(i%10===0) await snap('round'+i);
    await nap(2350);
  }
  for (let i=0;i<35&&!await audio(176.263);i++) await nap(300);
  await nap(480);await snap('score');
  assert.ok(await audio(176.263) && await energy()>0,'score music');
  assert.deepEqual(await music(),[176.263],"one score music source");
  const restartAt=(await plays()).length;
  if (desktop) await key('r');else await button('replay');
  await nap(1850);await snap('replay');
  if(!desktop) {
    assert.equal(await phase(),'play');
    assert.ok(await control('replay').isHidden());
    assert.equal(await selected('cat'),'false');
  }
  assert.ok(await audio(78.39,restartAt) && await energy()>0,'music restarts');
  assert.deepEqual(await music(),[78.391],"one source after replay");
  if(desktop) {
    await key("d",2970); await snap('farRight');
    await key("a",1470); await snap('leftAgain');
    await key("ArrowDown",2200);await snap('bottom');
    await key("ArrowUp",1550);await snap('rising');
  }
  log('SUMMARY',{carried,cast,wet,medic:await audio(10.658),errors});
  assert.deepEqual(errors,[]);
  assert.ok(await audio(78.39),'game music started');
  assert.ok(carried && cast && wet && await audio(10.658),'check randomized targets and audio in evidence');
}
server.listen(0,"127.0.0.1",async()=>{
  let browser;
  try {
    browser=await chromium.launch({channel:"chrome",headless:true,args:["--autoplay-policy=document-user-activation-required"]});
    await play(browser);
    log("PASS",profile);
  } catch(e) {log("FAIL",e.stack);process.exitCode=1}
  finally {await browser?.close();server.close()}
});
