"""Stage a fresh Web-only copy. Run from the Unity project root."""
import re, shutil, sys
from pathlib import Path
src = Path.cwd()
tools = Path(__file__).resolve().parent
dest = Path(sys.argv[1]).resolve()
if dest.is_relative_to(src) or dest.exists():
    raise SystemExit("Use a new external directory.")
for name in ("Packages", "ProjectSettings", "Assets"):
    shutil.copytree(src/name, dest/name, ignore=shutil.ignore_patterns(
        "Wwise", "Wwise.meta", "WwiseSettings.xml*", "_Recovery*", "StreamingAssets*"))
assets = dest/"Assets"
def save(path, text):
    path.write_text(text, encoding="utf8")
def edit(path, old, new):
    s = path.read_text(encoding="utf8")
    if old not in s:
        raise ValueError((path,old))
    save(path,s.replace(old,new))
edit(dest/"ProjectSettings/AudioManager.asset","m_DisableAudio: 1","m_DisableAudio: 0")
for path in [assets/"Scenes/StartMenu.unity", assets/"Player/playerTest.unity", assets/"GameManager.prefab"]:
    blocks = re.split(r"(?m)(?=^--- !u!)",path.read_text(encoding="utf8"))
    ids = [re.search(r"&(-?\d+)",s)[1] for s in blocks if "AK.Wwise.Unity." in s]
    s = "".join(b for b in blocks if "AK.Wwise.Unity." not in b)
    for ident in ids:
        s = re.sub(r"(?m)^  - component: \{fileID: "+ident+r"\}\n","",s)
        s = re.sub(r"(?m)^    - targetCorrespondingSourceObject: .*\n      insertIndex: .*\n      addedObject: \{fileID: "+ident+r"\}\n","",s)
    s = re.sub(r"(?m)^    - target: .*\n      propertyPath: data.WwiseObjectReference\n.*\n.*\n","",s)
    for guid,event in [("261c48bf2d3181f438349683f9ab5308","UI_ButtonClick"),("4fa880785b3e52b42a0e22307728782c","UI_ButtonHover")]:
        s = re.sub(r"  _uiWwiseEvent:\n.*\n.*\n.*"+guid+r".*\n","  webEvent: "+event+"\n",s)
    save(path,s)
gm = assets/"GameManager.cs"
s = gm.read_text(encoding="utf8")
s = s[:s.index("    public static uint MusicPlayingId")] + """    private void OnDestroy()
    {
        if (finished || paused) Time.timeScale = 1;
    }

""" + s[s.index("    public void CallAmbulance"):]
s = re.sub('if .*AkSoundEngine.SetState.*;', 'PatrolAudio.Score();',s)
s = s[:s.index("        if (!AkSoundEngine")] + "        PatrolAudio.Play(eventName);\n    }\n\n    private void Restart(bool menu)\n    {\n        Time.timeScale = 1;\n" + s[s.index("        UnityEngine.SceneManagement.SceneManager.LoadScene"):]
save(gm,s)
menu = assets/"Scripts/MainMenu.cs"
s = menu.read_text(encoding="utf8")
save(menu,s[:s.index("        // Keep")] + s[s.index("        SceneManager.LoadScene"):])
for f in ["NPC/NPCBehaviour.cs","Player/script/DetectTrigger.cs","Player/script/AmbulanceMove.cs"]:
    path = assets/f
    save(path,re.sub(r'AkSoundEngine.PostEvent\("(\w+)", gameObject\);',r'PatrolAudio.Play("\1");',path.read_text(encoding="utf8")))
edit(assets/"Scripts/UIButtonSound.cs","private AK.Wwise.Event _uiWwiseEvent = null;","private string webEvent;")
edit(assets/"Scripts/UIButtonSound.cs","_uiWwiseEvent.Post(gameObject);","PatrolAudio.Play(webEvent);")
# This unused component has no references in either shipping scene.
save(assets/"SoundManager.cs","using UnityEngine;\npublic class SoundManager : MonoBehaviour {}\n")
(assets/"Editor").mkdir(exist_ok=True)
shutil.copyfile(tools/"BuildItch.cs",assets/"Editor/BuildItch.cs")
shutil.copyfile(tools/"PatrolAudio.cs",assets/"PatrolAudio.cs")
shutil.copyfile(tools/"PatrolTouch.cs", assets/"PatrolTouch.cs")
plugins = assets/"Plugins/WebGL"
plugins.mkdir(exist_ok=True, parents=True)
shutil.copyfile(tools/"PatrolTouch.jslib", plugins/"PatrolTouch.jslib")
audio = assets/"Resources/Patrol"
audio.mkdir(parents=True)
for f in (src/"WitchesDontBurn_WwiseProject/Originals").rglob("*.wav"):
    if f.stem.startswith(("WDB_Music","ES_Brain Fog","SFX_","VO_Help","UI_Button","Amb_Loop")):
        shutil.copyfile(f,audio/f.name)
for name in ["WDB_Music_Intro","WDB_Music_Loop","ES_Brain Fog - Stationary Sign","SFX_WaterSpray_Loop"]:
    if not (audio/(name+".wav")).exists():
        raise FileNotFoundError(name)
print("Web project",dest,"clips",len(list(audio.glob("*.wav"))))
