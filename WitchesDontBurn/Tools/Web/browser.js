const {chromium}=require('playwright-core'),fs=require('fs'),http=require('http'),path=require('path');
const out=process.argv[2]||'run';fs.mkdirSync(out,{recursive:true});
const log=(...args)=>{let line=args.join(' ');console.log(line);fs.appendFileSync(out+'/events.txt',line+'\n')};
const root=path.resolve('site'),server=http.createServer((req,res)=>{
 const file=path.resolve(root,'.'+decodeURIComponent(req.url.split('?')[0]));
 if(!file.startsWith(root+path.sep)||!fs.existsSync(file)||!fs.statSync(file).isFile()){res.writeHead(404).end();return}
 res.writeHead(200,{'Content-Type':({'.wasm':'application/wasm','.js':'text/javascript','.html':'text/html','.css':'text/css','.png':'image/png'})[path.extname(file)]||'application/octet-stream','Content-Length':fs.statSync(file).size});fs.createReadStream(file).pipe(res)
});
const nap=ms=>new Promise(r=>setTimeout(r,ms));
server.listen(0,'127.0.0.1',async()=>{
 let browser;
 try{
 browser=await chromium.launch({channel:'chrome',headless:true,args:['--enable-unsafe-swiftshader','--use-angle=swiftshader','--autoplay-policy=document-user-activation-required'],ignoreDefaultArgs:['--mute-audio']});
 const page=await browser.newPage({viewport:{width:1000,height:650},deviceScaleFactor:1});
 page.on('console',m=>{if(/error|exception|failed|load|WebGL|Rescued|Magic|Trigger|Raycast|Hit:|Spawned|Score:|PlayOneShot/i.test(m.text()))log(m.text().slice(0,240),m.args().slice(1,3).map(a=>String(a)))});
 page.on('response',r=>{if(r.status()>=400)log('HTTP',r.status(),r.url())});page.on('pageerror',e=>log('PAGEERROR',String(e)));
 await page.addInitScript(()=>{
 // Observe Web Audio graph signals without changing playback or reading the desktop.
 const orig=AudioNode.prototype.connect;window.levels=[];window.plays=[];
 AudioNode.prototype.connect=function(dest,...rest){
 const result=orig.call(this,dest,...rest);
 if(dest instanceof AudioDestinationNode){const a=this.context.createAnalyser();orig.call(this,a);a.fftSize=256;window.levels.push(a)}
 return result};
 const start=AudioBufferSourceNode.prototype.start;
 AudioBufferSourceNode.prototype.start=function(...args){window.plays.push([Math.round(performance.now()),this.buffer?.duration,this.loop]);return start.apply(this,args)};
 });
 await page.goto('http://127.0.0.1:'+server.address().port+'/preview.html');
 let f=page.frames().find(x=>x.url().includes('WebCandidate'));
 const canvas=f.locator('#unity-canvas');
 const snap=async label=>{
 let stats=await f.evaluate(()=>({active:document.activeElement?.id,full:!!document.fullscreenElement,plays:window.plays.splice(0),power:window.levels.map(a=>{let b=new Float32Array(a.fftSize);a.getFloatTimeDomainData(b);return Math.max(...b.map(Math.abs))}).filter(x=>x>0).slice(-8)}));
 log('SNAP',label,JSON.stringify(stats).slice(0,500));
 await page.screenshot({path:out+'/'+label+'.png',timeout:15000});
 };
 await f.waitForFunction(()=>document.querySelector('#unity-loading-bar')?.style.display==='none',null,{timeout:180000}).catch(()=>log('Loading timeout'));
 await nap(2500);await snap('menu');
 let b=await canvas.boundingBox();log('bounds',JSON.stringify(b));
 const move=(x,y)=>page.mouse.move(b.x+x*b.width/960,b.y+y*b.height/540);
 const fire=async(x,y,ms=110,button='left')=>{await move(x,y);await nap(130);await page.mouse.down({button});await nap(ms);await page.mouse.up({button})};
 const key=async(k,ms)=>{await page.keyboard.down(k);await nap(ms);await page.keyboard.up(k)};
 await fire(50,50);await nap(800);await snap('activated');
 await fire(634,371);await nap(2300);await snap('start');
 const openings=[];
 for(const x of [367,441,513])for(const y of [115,220,343,456])if(x!==441||y!==220)openings.push([x,y]);
 for(const x of [615,710,800])for(const y of [117,225,343,456])if(x!==710||y!==456)openings.push([x,y]);
 for(const x of [100,183,266])for(const y of [248,350,463])if(x!==183||y!==463)openings.push([x,y]);
 async function flame(close=false){
 const data=(await page.screenshot()).toString('base64');
 const scores=await page.evaluate(async({data,openings})=>{
 const img=await createImageBitmap(await (await fetch('data:image/png;base64,'+data)).blob());
 const c=document.createElement('canvas');c.width=1000;c.height=650;const ctx=c.getContext('2d');ctx.drawImage(img,0,0);
 return openings.map(([x,y])=>{const pixels=ctx.getImageData(x+6,y+4,28,28).data;let points=0;
 for(let i=0;i<pixels.length;i+=4)if(pixels[i]>190&&pixels[i+1]>72&&pixels[i+1]<205&&pixels[i+2]<85)points++;
 return [x,y,points]})},{data,openings});
 return scores.filter(([x,y,p])=>p>=8&&(!close||Math.hypot(x-480,y-270)<150)).sort((a,b)=>b[2]-a[2])[0];
 }
 for(let i=0;i<33;i++){const t=await flame(true);if(t){log('pickup',t);await snap('target');await fire(t[0],t[1],110);await nap(300);await snap('carried');await key('s',2050);await nap(220);await snap('saved');break} await nap(280)}
 for(const op of ['water','cat','water2','cat2']){
 for(let i=0;i<15;i++){const t=await flame();if(t){log(op,t);await snap(op+'Before');await fire(t[0],t[1],op.startsWith('water')?680:120,op.startsWith('water')?'left':'right');await snap(op);await nap(1030);await snap(op+'After');break}await nap(240)}
 }
 await key('w',1500);await snap('up');
 await key('Escape',150);await nap(350);await snap('pause');await key('Escape',150);
 await key('Space',100);await nap(1000);await snap('medic');
 await f.locator('#unity-fullscreen-button').click({timeout:3500}).catch(e=>log(String(e)));await nap(1200);await snap('full');
 if(await f.evaluate(()=>!!document.fullscreenElement))await f.evaluate(()=>document.exitFullscreen());await nap(800);
 await move(470,290);await page.mouse.click(b.x+470,b.y+290);await snap('restored');
await snap("final");
  }catch(e){log('TEST ERROR',e.stack)}finally{await browser?.close();server.close()}
});
