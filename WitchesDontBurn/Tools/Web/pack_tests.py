from pathlib import Path
import tempfile, subprocess,sys,zipfile
pack=Path(__file__).with_name("pack.py")
with tempfile.TemporaryDirectory() as tmp:
 out=Path(tmp)/"build"
 (out/"Build").mkdir(parents=True)
 names=["test"+s for s in (".loader.js",".framework.js",".data",".wasm")]
 for n in names:(out/"Build"/n).write_bytes(b"\0asm")
 (out/"index.html").write_text('<head></head><body><canvas id="unity-canvas"></canvas><script>var buildUrl = "Build";var script = document.createElement("script");unityInstance.SetFullscreen(1);</script>'+str(names)+'</body>')
 for i,bad in enumerate(["","leak.wav","unsafe.dll","unsupported.gz"]):
  if bad:(out/bad).write_bytes(b"x")
  z=Path(tmp)/(str(i)+".zip")
  r=subprocess.run([sys.executable,str(pack),str(out),str(z)],capture_output=True)
  assert (r.returncode==0)==(not bad),r.stderr
  if bad:(out/bad).unlink()
  else:
   with zipfile.ZipFile(z) as a:
    html=a.read("index.html")
    assert b"preventDefault" in html and b"window.patrolTouch" in html
    assert b'safe-area-inset-left' in html and b'config.devicePixelRatio = Math.min' in html
    assert b'togglePatrolFullscreen();' in html and b'unityInstance.SetFullscreen(1)' not in html
    assert html.count(b'viewport-fit=cover')==1
    for name in ['cat','medic']:
     icon="TemplateData/"+name+".png"
     assert a.read(icon).startswith(b"\x89PNG") and icon.encode() in html
 print("4 pack fixtures passed")
