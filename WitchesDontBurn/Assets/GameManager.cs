using UnityEngine;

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
        if (finished) Time.timeScale = 1;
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
    private GUIStyle label;

    private void Awake()
    {
        remaining = roundSeconds;
        windows = FindFirstObjectByType<WindowManager>();
        witch = FindFirstObjectByType<WitchBehavior>();
    }

    private void Update()
    {
        if (!windows || !witch) return;
        if (!finished)
        {
            remaining = Mathf.Max(0, remaining - Time.deltaTime);
            if (remaining > 0 && !windows.IsGameOver()) return;
            finished = true;
            Sound("SFX_WaterSpray_Stop");
            Time.timeScale = 0;
            if (witch.TryGetComponent<WitchController>(out var input)) input.enabled = false;
            if (AkSoundEngine.IsInitialized()) AkSoundEngine.SetState("MusicState", "MusicScore");
            return;
        }
        var keyboard = UnityEngine.InputSystem.Keyboard.current;
        if (keyboard == null) return;
        if (keyboard.rKey.wasPressedThisFrame) Restart(false);
        else if (keyboard.escapeKey.wasPressedThisFrame) Restart(true);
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

    private void OnGUI()
    {
        if (!witch || !windows) return;
        label ??= new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, fontStyle = FontStyle.Bold };
        float scale = Mathf.Min(Screen.width / 960f, Screen.height / 540f);
        var old = GUI.matrix;
        GUI.matrix = Matrix4x4.TRS(new Vector3((Screen.width - 960 * scale) / 2, 0), Quaternion.identity, Vector3.one * scale);
        void Banner(Rect area, string text, int size)
        {
            var tint = GUI.color;
            GUI.color = new Color(.06f,.13f,.18f,.94f);
            GUI.DrawTexture(area, Texture2D.whiteTexture);
            GUI.color = tint;
            label.fontSize = size;
            label.normal.textColor = new Color(1,.88f,.61f);
            GUI.Label(area, text, label);
        }
        var p = witch.parameter;
        Banner(new Rect(0,0,960,28), $"TIME   {Mathf.CeilToInt(remaining)}     |     SCORE   {score}     |     WATER   {p.currentWater}     |     MAGIC   {p.remainingCastCount}     |     AMBULANCE   {maxAmbulanceCalls-currentAmbulanceCalls}", 16);
        if (finished)
        {
            Banner(new Rect(225,175,510,185), $"ROUND OVER\nScore   {score}\n\n[R]  Replay       [Esc]  Main menu", 25);
        }
        else if (roundSeconds - remaining < 9)
        {
            Banner(new Rect(0,32,303,98), "WASD   Fly     /     Space   Ambulance\nClick   Carry to ground\nHold left   Water     /     Right   Magic", 14);
        }
        GUI.matrix = old;
    }
}
