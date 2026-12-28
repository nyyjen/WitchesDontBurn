using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.InputSystem;

// Only staged into the browser project. Windows continues using Wwise.
public sealed class PatrolAudio : MonoBehaviour
{
    static PatrolAudio current;
    AudioSource music, ambience, spray, effects, voices;
    string track;
    bool unlocked;
    float nextVoice;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Init()
    {
        var host = new GameObject("Patrol Web Audio");
        DontDestroyOnLoad(host);
        current = host.AddComponent<PatrolAudio>();
        host.AddComponent<AudioListener>();
        current.music = current.Source(.36f);
        current.ambience = current.Source(.11f);
        current.spray = current.Source(.36f);
        current.effects = current.Source(.55f);
        current.voices = current.Source(.36f);
        SceneManager.sceneLoaded += current.Enter;
    }

    AudioSource Source(float volume)
    {
        var source = gameObject.AddComponent<AudioSource>();
        source.playOnAwake = false;
        source.volume = volume;
        return source;
    }

    void Enter(Scene scene, LoadSceneMode mode)
    {
#if PATROL_TOUCH
        PatrolTouch.Reset();
#endif
        spray.Stop();
        voices.Stop();
        effects.Stop();
        nextVoice = 0;
        track = scene.name == "StartMenu" ? "WDB_Music_Intro" : "WDB_Music_Loop";
        if (unlocked) StartTrack();
    }

    void Update()
    {
        if (unlocked) return;
        if (Mouse.current?.leftButton.wasPressedThisFrame == true ||
            Keyboard.current?.anyKey.wasPressedThisFrame == true ||
            Touchscreen.current?.primaryTouch.press.wasPressedThisFrame == true)
        {
            unlocked = true;
            StartTrack();
        }
    }

    static AudioClip Clip(string name)
    {
        var clip = Resources.Load<AudioClip>("Patrol/" + name);
        if (!clip) Debug.LogError("Missing Web audio clip " + name);
        return clip;
    }

    static void Loop(AudioSource source, string name)
    {
        source.Stop();
        source.clip = Clip(name);
        source.loop = true;
        if (source.clip) source.Play();
    }

    void StartTrack()
    {
        Loop(music, track);
        ambience.Stop();
        if (track == "WDB_Music_Loop") Loop(ambience, "Amb_Loop");
    }

    public static void Score()
    {
        current.track = "ES_Brain Fog - Stationary Sign";
        current.voices.Stop();
        current.effects.Stop();
        if (current.unlocked) current.StartTrack();
    }

    public static void Play(string name)
    {
        if (!current || !current.unlocked || string.IsNullOrEmpty(name)) return;
        if (name == "SFX_WaterSpray_Stop") { current.spray.Stop(); return; }
        var output = current.effects;
        if (name == "SFX_WaterSpray_Play")
        {
            Loop(current.spray, "SFX_WaterSpray_Loop");
            name = "SFX_WaterSpray_Init";
        }
        else if (name == "SFX_AMBULANCE") name = "SFX_Ambulance";
        else if (name == "SFX_FireOut") name += "_" + Random.Range(0,3);
        else if (name.StartsWith("VO_Help_"))
        {
            if (Time.unscaledTime < current.nextVoice) return;
            current.nextVoice = Time.unscaledTime + .75f;
            output = current.voices;
            name += "_" + Random.Range(0,2);
        }
        var clip = Clip(name);
        if (clip) output.PlayOneShot(clip);
    }
}
