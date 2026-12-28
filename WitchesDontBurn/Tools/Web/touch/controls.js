// Runs in the WebGL iframe. The game polls once per frame, including while paused.
// Pointer events own individual fingers, never synthesise keyboard or mouse input.
(() => {
  const canvas = document.getElementById("unity-canvas");
  const pad = document.getElementById("patrol-pad");
  const coarse = matchMedia("(pointer:coarse)");
  const mobile = /iPhone|iPad|iPod|Android/i.test(navigator.userAgent);
  if (!(mobile || coarse.matches || navigator.maxTouchPoints)) return;

  const root = document.documentElement;
  const sky = pad.querySelector(".backdrop");
  document.body.prepend(sky);
  const button = name => pad.querySelector('[data-pad="' + name + '"]');
  const stick = button("stick"), knob = stick.querySelector(".knob");
  const ring = pad.querySelector(".aim");
  const skills = ["rescue", "water", "cat"];
  const phases = ["menu", "play", "paused", "results"];
  const commands = {pause:1, resume:1, home:1, replay:2, medic:3};
  const axes = [0, 0, 0, 0];
  let enabled = false, phase = "menu", mode = "", ready = false;
  let command = 0, aim = 0, motion = null, target = null, held = null;
  let previousMagic, previousWater;
  button("expand").hidden = !hasFullscreen;

  function select(next) {
    mode = next;
    for (const name of skills) button(name).setAttribute("aria-pressed", String(mode === name));
  }

  function resetStick() {
    motion = null;
    axes[0] = axes[1] = 0;
    knob.style.transform = "";
    stick.classList.remove("held");
  }

  function resetAction() {
    if (held) held.element.classList.remove("held");
    held = target = null;
    ring.hidden = true;
    ring.classList.remove("holding");
  }

  function clear() {
    resetStick();
    resetAction();
    command = aim = 0;
    select("");
  }

  function layout() {
    if (!enabled) return;
    clear();
    const {x,y,width:w,height:h} = pad.getBoundingClientRect();
    const portrait = h > w;
    pad.classList.toggle("portrait", portrait);
    const gap = Math.max(6, Math.min(13, Math.round(h*.024)));
    // Keep even the bottom left opening outside the stick and its touch area.
    const compact = h < 290;
    pad.classList.toggle("compact", compact);
    const d = compact ? 96 : Math.round(Math.min(136, Math.max(92, Math.min(w*.168,h*.30)), (h-48-5*gap)/2.06));
    const small = compact ? 44 : Math.max(44, Math.round(d*.52));
    const maxWidth = (w - 2*(d*.91 + gap + 5)) / .86;
    const width = Math.max(1,Math.min(h*16/9, maxWidth));
    const height = width*9/16;
    const left = x+(w-width)/2, top = y+(h-height)/2;
    for (const [key,value] of Object.entries({cx:left,cy:top,cw:width,ch:height}))
      root.style.setProperty("--"+key, value+"px");
    pad.style.setProperty("--gap", gap+"px");
    pad.style.setProperty("--d", d+"px");
    pad.style.setProperty("--small", small+"px");
    pad.style.setProperty("--base", Math.max(gap+4, (h-height)*.38)+"px");
  }

  function activate(on) {
    if (enabled === on) return;
    clear();
    enabled = on;
    root.classList.toggle("touch", on);
    pad.hidden = !on;
    if (on) layout();
  }
  pad.dataset.phase = phase;
  activate(mobile || coarse.matches);

  function moveStick(e) {
    const {left,top,width,height} = stick.getBoundingClientRect();
    const x = (e.clientX - left - width/2)/(width*.31);
    const y = (e.clientY - top - height/2)/(height*.31);
    const len = Math.hypot(x,y);
    const gain = len <= .14 ? 0 : Math.min(1,(len-.14)/.86)/len;
    axes[0] = x*gain;
    axes[1] = -y*gain;
    knob.style.transform = 'translate('+axes[0]*width*.31+'px,'+(-axes[1]*height*.31)+'px)';
  }

  function aimAt(e) {
    const b = canvas.getBoundingClientRect();
    const x = (e.clientX-b.left)/b.width, y = 1-(e.clientY-b.top)/b.height;
    if (x < 0 || x > 1 || y < 0 || y > 1) { resetAction(); return; }
    axes[2] = x;
    axes[3] = y;
    ring.style.left = e.clientX+"px";
    ring.style.top = e.clientY+"px";
  }

  function shoot() {
    if (!target || target.fired || !ready || performance.now()-target.start < 500) return;
    if (mode === "cat" || mode === "rescue" || button("water").disabled) return;
    target.fired = true;
    aim = 2;
    ring.hidden = true;
  }

  function down(e) {
    const control = e.target.closest("[data-pad]");
    if (e.pointerType === "mouse" && !control) {
      if (!mobile && !motion && !target && !held && phase !== "paused" && phase !== "results")
        activate(false);
      return;
    }
    if (!enabled) { activate(true); return; }
    if (pad.classList.contains("portrait")) return;
    if (!control && (phase !== "play" || e.target !== canvas)) return;
    e.preventDefault();
    canvas.focus({preventScroll:true});
    const name = control?.dataset.pad;
    if (control?.disabled) return;
    if (name === "stick") {
      if (motion !== null) return;
      motion = e.pointerId;
      stick.classList.add("held");
      moveStick(e);
    } else {
      if (held || target || aim || command) return;
      if (control) {
        held = {id:e.pointerId, element:control, name};
        control.classList.add("held");
      } else {
        if (!ready) return;
        target = {id:e.pointerId, start:performance.now(), fired:false};
        ring.hidden = false;
        ring.classList.toggle("holding", !mode || mode === "water");
        aimAt(e);
      }
    }
    e.target.setPointerCapture(e.pointerId);
  }

  function move(e) {
    if (motion === e.pointerId) moveStick(e);
    else if (target?.id === e.pointerId && !target.fired) aimAt(e);
  }

  function up(e) {
    if (motion === e.pointerId) { resetStick(); return; }
    if (held?.id === e.pointerId) {
      const {name,element} = held;
      resetAction();
      const b = element.getBoundingClientRect();
      if (e.clientX < b.left || e.clientX > b.right || e.clientY < b.top || e.clientY > b.bottom) return;
      if (skills.includes(name)) select(mode === name ? "" : name);
      else if (name === "expand") togglePatrolFullscreen();
      else command = commands[name] || 0;
    } else if (target?.id === e.pointerId) {
      if (!target.fired) {
        aimAt(e);
        if (!target) return;
        shoot();
        if (!target.fired && mode !== "water") {
          if (mode === "cat") aim = 3;
          else if (mode === "rescue" || performance.now()-target.start < 500) aim = 1;
        }
      }
      resetAction();
    }
  }

  function cancel(e) {
    if (motion === e.pointerId) resetStick();
    if (held?.id === e.pointerId || target?.id === e.pointerId) resetAction();
  }

  window.addEventListener("pointerdown", down, true);
  window.addEventListener("pointermove", move, true);
  window.addEventListener("pointerup", up, true);
  window.addEventListener("pointercancel", cancel, true);
  window.addEventListener("lostpointercapture", cancel, true);
  window.addEventListener("touchstart", e => {
    if (enabled && phase !== "menu" && e.cancelable) e.preventDefault();
  }, {capture:true,passive:false});
  window.addEventListener("resize", layout);
  window.addEventListener("orientationchange", clear);
  window.addEventListener("blur", clear);
  window.addEventListener("pagehide", clear);
  document.addEventListener("visibilitychange", clear);
  new ResizeObserver(layout).observe(pad);

  window.patrolTouch = {
    axes,
    sync(index, water, magic, calls, free) {
      if (phase !== phases[index]) {
        clear();
        phase = phases[index];
        pad.dataset.phase = phase;
      }
      if (!enabled) return -1;
      if (pad.classList.contains("portrait") && phase === "play") return 1;
      if (magic < previousMagic || water < previousWater || (ready && !free && mode === "rescue"))
        select("");
      previousMagic = magic;
      previousWater = water;
      if (ready !== !!free) {
        ready = !!free;
        if (!ready && target) resetAction();
      }
      for (const [name,blocked] of [["rescue",!ready],["water",!ready || water<=0],["cat",!ready || magic<=0],["medic",calls<=0]]) {
        const b = button(name);
        if (b.disabled !== blocked) b.disabled = blocked;
      }
      const result = command;
      command = 0;
      return result;
    },
    takeAim() {
      shoot();
      const result = aim;
      aim = 0;
      return result;
    }
  };
})();
