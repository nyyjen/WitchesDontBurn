using UnityEngine;
using TMPro;
using UnityEngine.UI;

public class GameManager : MonoBehaviour
{
    [Header("Ambulance Settings")]
    [SerializeField] private int maxAmbulanceCalls = 3;
    [SerializeField] private GameObject ambulancePrefab;
    [SerializeField] private Transform ambulanceSpawnPoint;
    private int currentAmbulanceCalls = 0;

    [Header("Score Settings")]
    [SerializeField] private int score = 0;
    private int consecutiveHumans = 0;
    private int consecutiveAnimals = 0;

    public static uint MusicPlayingId { get; set; }
    private AkEvent ambience;

    private System.Collections.IEnumerator Start()
    {
        // AkBank and AkState run on Start. Allow their commands to reach Wwise first.
        yield return null;
        if (!AkSoundEngine.IsInitialized() || !TryGetComponent(out ambience)) yield break;
        if (MusicPlayingId == 0 ||
            AkSoundEngine.GetEventIDFromPlayingID(MusicPlayingId) != AkSoundEngine.GetIDFromString("Music_Play"))
            MusicPlayingId = AkSoundEngine.PostEvent("Music_Play", gameObject);
    }

    private void OnDestroy()
    {
        if (finished || paused) Time.timeScale = 1;
        if (ambience && ambience.data.Name == "Amb_Play" && AkSoundEngine.IsInitialized())
            ambience.Stop(100);
    }

    public void CallAmbulance()
    {
        if (currentAmbulanceCalls >= maxAmbulanceCalls)
        {
            Debug.Log("No more ambulance calls available!");
            return;
        }

        if (ambulancePrefab == null)
        {
            Debug.LogWarning("Missing ambulance prefab.");
            return;
        }

        // AmbulanceMove computes the camera-relative start position.
        Vector3 start = ambulanceSpawnPoint ? ambulanceSpawnPoint.position : transform.position;
        Instantiate(ambulancePrefab, start, Quaternion.identity);
        currentAmbulanceCalls++;
    }

    public void AddScore(bool isHuman)
    {
        Sound("SFX_ResidentRescued");
        if (isHuman)
        {
            // Human Scoring
            score += 200;
            consecutiveHumans++;
            consecutiveAnimals = 0; // Reset animal combo

            Debug.Log($"Rescued Human! (+200) | Combo: {consecutiveHumans}");

            if (consecutiveHumans >= 5)
            {
                score += 500;
                Debug.Log("Human Combo Bonus! (+500)");
                consecutiveHumans = 0; // Reset combo after bonus? Or keep counting? 
                // User said "Consecutive 5 humans +500". Usually implies a set.
                // Resetting makes sense to allow another +500 for the next 5.
            }
        }
        else
        {
            // Animal Scoring
            score += 100;
            consecutiveAnimals++;
            consecutiveHumans = 0; // Reset human combo

            Debug.Log($"Rescued Animal! (+100) | Combo: {consecutiveAnimals}");

            if (consecutiveAnimals >= 7)
            {
                score += 350;
                Debug.Log("Animal Combo Bonus! (+350)");
                consecutiveAnimals = 0; // Reset combo
            }
        }
        
        Debug.Log($"Total Score: {score}");
    }
    [SerializeField, Min(1)] private float roundSeconds = 120;
    private WindowManager windows;
    private WitchBehavior witch;
    private bool finished;
    private float remaining;
    private bool paused;
    private TextMeshProUGUI clock, supplies, card;
    private int lastSecond = -1, lastScore = -1, lastWater = -1, lastMagic = -1, lastCalls = -1;

    private void Awake()
    {
        remaining = roundSeconds;
        windows = FindFirstObjectByType<WindowManager>();
        witch = FindFirstObjectByType<WitchBehavior>();
    }

    private void Update()
    {
        if (!windows || !witch) return;
        var keyboard = UnityEngine.InputSystem.Keyboard.current;
        bool escape = keyboard?.escapeKey.wasPressedThisFrame == true;
        bool replay = keyboard?.rKey.wasPressedThisFrame == true;
#if PATROL_TOUCH
        var command = PatrolTouch.Sync(finished, paused, witch, maxAmbulanceCalls - currentAmbulanceCalls);
        escape |= command == PatrolTouch.Command.Escape;
        replay |= command == PatrolTouch.Command.Replay;
        if (!finished && !paused && command == PatrolTouch.Command.Ambulance) CallAmbulance();
#endif
        if (!finished)
        {
            if (escape)
            {
                paused = !paused;
                if (paused) Sound("SFX_WaterSpray_Stop");
                ShowCard(paused);
                return;
            }
            if (paused) return;
            remaining = Mathf.Max(0, remaining - Time.deltaTime);
            if (remaining > 0 && !windows.IsGameOver()) return;
            finished = true;
            Sound("SFX_WaterSpray_Stop");
            ShowCard(true);
            if (AkSoundEngine.IsInitialized()) AkSoundEngine.SetState("MusicState", "MusicScore");
            return;
        }
        if (replay) Restart(false);
        else if (escape) Restart(true);
    }

    public static void Sound(string eventName)
    {
        if (!AkSoundEngine.IsInitialized()) return;
        var manager = FindFirstObjectByType<GameManager>();
        if (manager) AkSoundEngine.PostEvent(eventName, manager.gameObject);
    }

    private void Restart(bool menu)
    {
        Time.timeScale = 1;
        if (menu && MusicPlayingId != 0 && AkSoundEngine.IsInitialized())
        {
            AkSoundEngine.StopPlayingID(MusicPlayingId);
            MusicPlayingId = 0;
        }
        UnityEngine.SceneManagement.SceneManager.LoadScene(menu ? "StartMenu" : "playerTest");
    }

    private void StartHud()
    {
        var canvas = new GameObject("Patrol HUD", typeof(Canvas), typeof(CanvasScaler)).GetComponent<Canvas>();
        canvas.transform.SetParent(transform, false);
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        var scaler = canvas.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(960,540);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
        var font = Resources.Load<TMP_FontAsset>("Fonts & Materials/Knewave-Regular SDF");
        TextMeshProUGUI Sign(string title, Vector2 anchor, Vector2 offset, Vector2 size, float tilt, float typeSize)
        {
            RectTransform Paper(Transform parent, string name, Vector2 pos, Vector2 dims, Color tint)
            {
                var image = new GameObject(name, typeof(Image)).GetComponent<Image>();
                image.transform.SetParent(parent, false);
                image.raycastTarget = false;
                image.color = tint;
                var rect = image.rectTransform;
                rect.sizeDelta = dims;
                rect.anchoredPosition = pos;
                return rect;
            }
            Color ink = new Color32(45,34,34,255);
            var rim = Paper(canvas.transform,title,offset,size,ink);
            rim.anchorMin = rim.anchorMax = anchor;
            rim.anchoredPosition = offset;
            rim.localRotation = Quaternion.Euler(0,0,tilt);
            Paper(rim,"Red edge",Vector2.zero,size-new Vector2(4,4),new Color32(214,65,48,255));
            Paper(rim,"Paper",new Vector2(0,1),size-new Vector2(6,9),new Color32(255,238,194,255));
            var text = new GameObject("Lettering",typeof(TextMeshProUGUI)).GetComponent<TextMeshProUGUI>();
            text.transform.SetParent(rim,false);
            text.rectTransform.sizeDelta = size-new Vector2(10,6);
            text.rectTransform.anchoredPosition = new Vector2(0,2);
            text.font = font;
            text.color = ink;
            text.alignment = TextAlignmentOptions.Center;
            text.raycastTarget = false;
            text.fontSize = typeSize;
            return text;
        }
#if PATROL_TOUCH
        // The touch controls reserve space beside the street. Keep the original
        // paper signs and use the space above the roof for larger lettering.
        if (PatrolTouch.Active)
        {
            clock = Sign("Watch", Vector2.up, new Vector2(126,-29), new Vector2(232,40), -1, 24);
            supplies = Sign("Satchel", Vector2.one, new Vector2(-174,-29), new Vector2(328,40), .6f, 22);
            foreach (var sign in new[] { clock, supplies })
            {
                sign.textWrappingMode = TextWrappingModes.NoWrap;
                sign.fontSizeMax = sign.fontSize;
                sign.fontSizeMin = 17;
                sign.enableAutoSizing = true;
            }
        }
        else
#endif
        {
            clock = Sign("Watch", Vector2.up, new Vector2(109,-25), new Vector2(198,34), -1, 18);
            supplies = Sign("Satchel", Vector2.one, new Vector2(-154,-25), new Vector2(290,34), .6f, 16);
        }
        card = Sign("Round",new Vector2(.5f,.5f),Vector2.zero,new Vector2(380,154),-1,22);
        card.transform.parent.gameObject.SetActive(false);
    }

    private Camera sceneCamera;
    private float designHeight;

    private void FitStreet()
    {
        if (!sceneCamera)
        {
            sceneCamera = Camera.main;
            if (!sceneCamera) return;
            designHeight = sceneCamera.orthographicSize;
        }
        if (sceneCamera.orthographic)
            sceneCamera.orthographicSize = designHeight * Mathf.Max(1, (16f/9f) / sceneCamera.aspect);
    }

    private void LateUpdate()
    {
        if (!witch || !windows) return;
        if (!clock) StartHud();
        FitStreet();
        int seconds = Mathf.CeilToInt(remaining);
        if (lastSecond != seconds || lastScore != score)
        {
            clock.text = $"<color=#B42D22>{seconds/60}:{seconds%60:00}</color>    {score} pts";
            lastSecond = seconds;
            lastScore = score;
        }
        var p = witch.parameter;
        if (lastWater != p.currentWater || lastMagic != p.remainingCastCount || lastCalls != currentAmbulanceCalls)
        {
            lastWater = p.currentWater;
            lastMagic = p.remainingCastCount;
            lastCalls = currentAmbulanceCalls;
            supplies.text = $"<color=#11687C>Water {lastWater}</color>   Magic {lastMagic}   <color=#B42D22>Medic {maxAmbulanceCalls-lastCalls}</color>";
        }
    }

    private void ShowCard(bool visible)
    {
        if (!clock) StartHud();
        card.transform.parent.gameObject.SetActive(visible);
        card.text = finished
            ? $"<color=#B42D22><size=32>Round over!</size></color>\n{score} points\n<size=17>R   Replay      Esc   Main menu</size>"
            : "<color=#B42D22><size=32>Paused</size></color>\n<size=18>Esc   Resume</size>";
#if PATROL_TOUCH
        if (visible && PatrolTouch.Active)
            card.text = finished
                ? $"<color=#B42D22><size=32>Round over!</size></color>\n{score} points"
                : "<color=#B42D22><size=32>Paused</size></color>";
#endif
        Time.timeScale = visible ? 0 : 1;
        if (witch.TryGetComponent<WitchController>(out var input)) input.enabled = !visible;
    }
}
