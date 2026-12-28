"""After BuildItch, build a root-level itch.io ZIP from the isolated output."""
import re, sys, zipfile
from pathlib import Path
root = Path(sys.argv[1]).resolve()
target = Path(sys.argv[2]).resolve()
if target.exists() or target.is_relative_to(root):
    raise SystemExit("Choose an unused ZIP outside the build")
paths = list(root.rglob("*"))
if any(f.is_symlink() or not f.resolve().is_relative_to(root) for f in paths):
    raise SystemExit("Untrusted build path")
files = {f.relative_to(root).as_posix(): f for f in paths if f.is_file()}
if not (1 < len(files) <= 1000 and "index.html" in files):
    raise SystemExit("Invalid Unity output")
for name,f in files.items():
    if len(name)>240 or not 0<f.stat().st_size<=200000000 or re.search(r"(?i)DoNotShip|DebugInformation|\.(wav|cs|dll|exe|br|gz|bnk|wem|meta|map|unityweb|pdb)$",name):
        raise SystemExit(name)
if sum(f.stat().st_size for f in files.values())>500000000:
    raise SystemExit("Too large")
html = (root/"index.html").read_text(encoding="utf8")
if not re.search('buildUrl\\s*=\\s*"Build"',html):
    raise SystemExit("Expected relative Unity Build")
for suffix in [".loader.js",".wasm",".data",".framework.js"]:
    [f] = [f for n,f in files.items() if n.startswith("Build/") and n.endswith(suffix)]
    if f.name not in html:
        raise SystemExit(f.name)
    if suffix==".wasm" and f.open("rb").read(4)!=b"\x00asm":
        raise SystemExit("Invalid wasm")
tools = Path(__file__).resolve().parent
touch = tools/"touch"
art = tools.parents[1]/"Assets"
icons = {"TemplateData/cat.png": art/"Cat/cat_standing.png",
         "TemplateData/medic.png": art/"Player/sprite/Ambulance_Real life.png"}
if files.keys() & icons.keys() or len(files)+len(icons)>1000:
    raise SystemExit("Unexpected touch icon collision or file limit")
files.update(icons)
# Use a single viewport even for iPadOS in desktop mode. Limit mobile GPU load.
html = html.replace("<head>", '<head><meta name="viewport" content="width=device-width, initial-scale=1, viewport-fit=cover">')
html = re.sub(r"var meta = document.createElement\('meta'\);.*?appendChild\(meta\);", "", html, flags=re.S)
insert = 'var script = document.createElement("script");'
if html.count(insert) != 1 or html.count("unityInstance.SetFullscreen(1);") != 1:
    raise SystemExit("Unexpected Unity Web template")
html = html.replace(insert,
    """if (navigator.maxTouchPoints || matchMedia("(pointer:coarse)").matches)
        config.devicePixelRatio = Math.min(window.devicePixelRatio || 1, 1.5);
      """ + insert)
html = html.replace("unityInstance.SetFullscreen(1);", "togglePatrolFullscreen();")
extra = """
<style>
html,body{margin:0;background:#201e27;width:100%;height:100%;overflow:hidden}
#unity-container.unity-desktop{position:absolute;inset:0;transform:none;display:grid;place-content:center}
#unity-canvas{width:min(100vw,177.77778vh)!important;height:min(56.25vw,100vh)!important;outline:none}
#unity-footer{position:absolute;bottom:0;right:0}
#unity-logo-title-footer,#unity-build-title{display:none}
#unity-fullscreen-button{opacity:.7}
</style>
<script>
const surface=document.getElementById("unity-canvas");
surface.tabIndex=0;
// Expand the whole player, including its controls. Leave canvas sizing to
// Unity's usual CSS sync rather than switching Unity to exclusive canvas mode.
const playerRoot = document.documentElement;
const enterFull = playerRoot.requestFullscreen || playerRoot.webkitRequestFullscreen;
const leaveFull = document.exitFullscreen || document.webkitExitFullscreen;
const hasFullscreen = !!(enterFull && leaveFull && (document.fullscreenEnabled || document.webkitFullscreenEnabled));
if (!hasFullscreen) document.getElementById("unity-fullscreen-button").hidden=true;
function togglePatrolFullscreen() {
  if (!hasFullscreen) return;
  const active = document.fullscreenElement || document.webkitFullscreenElement;
  const request = active ? leaveFull.call(document) : enterFull.call(playerRoot);
  request?.catch(() => {});
}
// Unity assumes every fullscreen event in its document targets the canvas.
// Our root-level layout instead receives normal browser resize notifications.
for (const type of ["fullscreenchange","webkitfullscreenchange"]) {
  window.addEventListener(type, event => {
    if (event.target === playerRoot) event.stopPropagation();
  }, true);
}
surface.addEventListener("contextmenu",e=>e.preventDefault());
surface.addEventListener("pointerdown",()=>surface.focus({preventScroll:true}));
window.addEventListener("keydown",e=>{
 if(document.activeElement===surface&&["Space","ArrowLeft","ArrowUp","ArrowDown","ArrowRight"].includes(e.code)) e.preventDefault();
});
</script>
"""
extra += "<style>" + (touch/"controls.css").read_text(encoding="utf8") + "</style>"
extra += (touch/"controls.html").read_text(encoding="utf8")
extra += "<script>" + (touch/"controls.js").read_text(encoding="utf8") + "</script>"
html=html.replace("</body>",extra+"</body>")
with zipfile.ZipFile(target,"x",zipfile.ZIP_DEFLATED) as z:
    for name,f in sorted(files.items()):
        if name=="index.html": z.writestr(name,html)
        else: z.write(f,name)
with zipfile.ZipFile(target) as z:
    if z.testzip(): raise SystemExit("CRC error")
print(target, len(files))
