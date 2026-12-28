// Local UI-only fixtures. A recorded 1.1.3 frame is just the backdrop.
// These do not test Unity. Run the packaged build separately for player input.
const { chromium } = require('playwright-core');
const assert = require('node:assert/strict');
const fs = require('node:fs'), path = require('node:path');
const out = process.argv[2] || 'layout';
fs.mkdirSync(out, { recursive: true });
const file = name => path.join(__dirname, name);
const read = name => fs.readFileSync(file(name), 'utf8');
const png = name => 'data:image/png;base64,' + fs.readFileSync(file(name)).toString('base64');
const html = read('touch/controls.html')
  .replace('TemplateData/medic.png', png('../../Assets/Player/sprite/Ambulance_Real life.png'))
  .replace('TemplateData/cat.png', png('../../Assets/Cat/cat_standing.png'));
(async () => {
  const browser = await chromium.launch({ channel:'chrome', headless:true });
  try {
    const page = await browser.newPage({hasTouch:true,isMobile:true,viewport:{width:844,height:390}});
    const errors = [];
    page.on('pageerror',e=>errors.push(e.message));
    await page.setContent(`<!doctype html><meta name="viewport" content="width=device-width,initial-scale=1">
      <style>body{margin:0}#unity-canvas{background:url(${png('water.png')}) center top / 104.1667% auto}
      ${read('touch/controls.css')}</style>
      <div id="unity-container"><canvas id="unity-canvas" tabindex="0"></canvas></div>
      ${html}<script>const hasFullscreen=false;${read('touch/controls.js')}</script>`);
    const poll = (phase=1,water=3,magic=9,medic=3,ready=1) =>
      page.evaluate(args=>window.patrolTouch.sync(...args),[phase,water,magic,medic,ready]);
    const snap = name => page.screenshot({path:path.join(out,name+'.png')});
    const btn = name => page.locator('[data-pad="'+name+'"]');
    for (const [width,height,safe=0] of [[844,390],[844,390,47],[568,320],[568,236],[740,265,32],[667,300],[740,360],[640,270],[812,375,44],[896,334,44],[915,412,32],[932,430],[1024,768],[1366,1024]]) {
      await page.setViewportSize({width,height});
      await page.locator('#patrol-pad').evaluate((el,safe)=>{
        el.style.left=el.style.right=safe+'px'; el.style.bottom=safe?'21px':'0px';
      },safe);
      await page.evaluate(()=>new Promise(resolve=>requestAnimationFrame(()=>requestAnimationFrame(()=>resolve()))));
      await poll();
      await snap(width+'x'+height+'-safe'+safe);
      const b = await page.locator('canvas').boundingBox();
      const list = [];
      for (const name of ['stick','rescue','water','cat','medic','pause']) {
        const r=await btn(name).boundingBox();
        assert.ok(r && r.width>=43.9 && r.height>=43.9, name+' hit area '+JSON.stringify(r));
        assert.ok(r.x>=safe-.1 && r.x+r.width<=width-safe+.1 && r.y>=0 && r.y+r.height<=height-(safe?21:0)+.1,name+' safe bounds');
        const left=r.x+r.width <= b.x+b.width*.078;
        const right=r.x >= b.x+b.width*.868;
        assert.ok(left||right, name+' covers a window at '+width);
        for(const prev of list)
          assert.ok(prev.x+prev.width<=r.x+.1||r.x+r.width<=prev.x+.1||prev.y+prev.height<=r.y+.1||r.y+r.height<=prev.y+.1, name+' overlaps '+prev.name+' at '+width);
        list.push({...r,name});
      }
      console.log('PASS',width,height,safe,'canvas',b.width,b.height);
    }
    // Input isolation, gestures, cancellation and mode gates, independent of
    // WebGL speed. Exercise real pointer handlers with two emulated fingers.
    const client = await page.context().newCDPSession(page);
    const send = (type,...touchPoints)=>client.send("Input.dispatchTouchEvent",{type,touchPoints});
    const single = async (x,y,time) => {
      const p={x,y,id:2};
      await send("touchStart",p);
      await new Promise(resolve=>setTimeout(resolve,time));
      await send("touchEnd",p);
    };
    const aim = ()=>page.evaluate(()=>window.patrolTouch.takeAim());
    const stick = ()=>page.evaluate(()=>window.patrolTouch.axes.slice(0,2));
    const box = await page.locator("canvas").boundingBox();
    const x = box.x+box.width/2, y = box.y+box.height/2;
    const left = await btn('stick').boundingBox();
    const a = {id:1,x:left.x+left.width*.9,y:left.y+left.height*.5};
    const b = {id:2,x,y};
    await send("touchStart",a);
    await send("touchStart",a,b);
    assert.ok((await stick())[0]>.95);
    await send("touchEnd",b);
    assert.equal(await aim(),1);
    assert.ok((await stick())[0]>.95,'the other finger should be unaffected');
    await send("touchEnd",a);
    assert.ok((await stick()).every(x=>x===0));
    await btn('rescue').tap();
    await single(x,y,560);assert.equal(await aim(),1,'explicit rescue never sprays');
    await btn('water').tap();
    await single(x,y,125);assert.equal(await aim(),0,'explicit water never rescues');
    await send('touchStart',b);
    assert.equal(await aim(),0);
    await new Promise(resolve=>setTimeout(resolve,550));
    assert.equal(await aim(),2);
    assert.equal(await aim(),0,'one shot per hold');
    await send("touchEnd",b);assert.equal(await aim(),0);
    await poll(1,2);
    assert.equal(await btn('water').getAttribute('aria-pressed'),'false');
    await single(x,y,550);assert.equal(await aim(),2,'direct hold');
    await send("touchStart",a);
    await send("touchStart",a,b);
    await send("touchCancel");
    await new Promise(resolve=>setTimeout(resolve,530));
    assert.ok((await stick()).every(x=>x===0));
    assert.equal(await aim(),0,'cancel clears a pending hold');
    await send("touchStart",a);
    await send("touchStart",a,b);
    await page.evaluate(()=>window.dispatchEvent(new Event("blur")));
    await send("touchEnd",b);
    await send("touchEnd",a);
    assert.ok((await stick()).every(x=>x===0));
    assert.equal(await aim(),0,"focus loss should not trigger a rescue on release");
    await send("touchStart",a);
    await send("touchStart",a,b);
    await page.setViewportSize({width:844,height:390});
    await page.evaluate(()=>new Promise(resolve=>requestAnimationFrame(()=>requestAnimationFrame(resolve))));
    assert.ok((await stick()).every(x=>x===0));
    await send("touchEnd",b);
    await send("touchEnd",a);
    assert.equal(await aim(),0,'resize clears old targets');
    await btn('cat').tap(); await single(390,129,60);assert.equal(await aim(),3);
    await poll(1,2,9);
    assert.equal(await btn('cat').getAttribute('aria-pressed'),'true','invalid cast remains armed');
    await poll(1,2,8);
    assert.equal(await btn('cat').getAttribute('aria-pressed'),'false','valid cast disarms');
    console.log('PASS multi-touch, 0.5 s threshold, resource feedback, direct hold, cancellation, blur and resize');
    await btn('cat').tap(); await snap('cat-aim');
    assert.equal(await btn('cat').getAttribute('aria-pressed'),'true');
    await btn('cat').tap();
    assert.equal(await btn('cat').getAttribute('aria-pressed'),'false');
    await poll(1,0,0,0);
    for(const name of ['water','cat','medic']) assert.ok(await btn(name).isDisabled());
    await poll(2);
    assert.ok(await btn('resume').isVisible() && !(await btn('replay').isVisible()));
    await poll(3);
    assert.ok(await btn('replay').isVisible() && !(await btn('resume').isVisible()));
    assert.deepEqual(errors,[]);
    console.log('PASS toggle, empty resources and modal gates');
  } finally { await browser.close() }
})().catch(e=>{ console.error(e); process.exitCode=1 });
