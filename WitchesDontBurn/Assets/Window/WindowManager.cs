using UnityEngine;



public class WindowManager : MonoBehaviour
{
 
    [SerializeField] private float timeToNextEvent = 1.0f;
    [SerializeField] private GameObject[] CharacterList;
    [SerializeField] private GameObject[] AnimalList;
    private float eventTimer = 0.0f;


    private GameObject[] WindowList;

    private int numBurntWindows = 0;
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        WindowList = System.Array.FindAll(GameObject.FindGameObjectsWithTag("Window"),
            obj => obj.GetComponent<WindowBehaviour>() != null);

    }

    // Update is called once per frame
    void Update()
    {
        eventTimer += Time.deltaTime;

        if(eventTimer >= timeToNextEvent)
        {
            CreateFireEvent();   
        }

        foreach(GameObject obj in WindowList)
        {
            if (!obj) continue;
            WindowBehaviour w = obj.GetComponent<WindowBehaviour>();

            if( w )
            {
                if( w.HasBurntDown() && !w.IsBurnt() )
                {
                    w.SetBurntWindow();
                    numBurntWindows++;
                    //decrease player points
                    Debug.Log($"Num Burnt Windows: {numBurntWindows}");
                }
            }
        }
    }

    public bool IsGameOver()
    {
        return WindowList != null && WindowList.Length > 0 && WindowList.Length == numBurntWindows;
    }

    void CreateFireEvent()
    {
        eventTimer = 0.0f;

        if (WindowList.Length == 0) return;
        var obj = WindowList[Random.Range(0, WindowList.Length)];
        if (!Available(obj))
        {
            // Keep the original pacing while someone is waiting. When no one is
            // left to rescue, don't spend the last seconds picking burnt windows.
            foreach (var candidate in WindowList)
            {
                if (!candidate || !candidate.TryGetComponent<WindowBehaviour>(out var window)) continue;
                if (window.currentNPC && window.currentNPC.isActiveAndEnabled) return;
            }

            int choices = 0;
            foreach (var candidate in WindowList)
            {
                if (!Available(candidate)) continue;
                choices++;
                if (Random.Range(0, choices) == 0) obj = candidate;
            }
            if (choices == 0) return;
        }
        var w = obj.GetComponent<WindowBehaviour>();

        if (!w.currentNPC)
        {
            if (Random.Range(0, 2) == 1) SpawnPet(obj);
            else SpawnHuman(obj);
        }
        w.StartFire();
    }

    private static bool Available(GameObject obj)
    {
        return obj && obj.TryGetComponent<WindowBehaviour>(out var w)
            && !w.IsOnFire() && !w.IsBurnt() && !w.HasBurntDown();
    }

    public void SpawnHuman(GameObject obj)
    {
          int index = Random.Range(0, CharacterList.GetLength(0));
          GameObject eventHuman = Instantiate(CharacterList[index], obj.transform.position, obj.transform.rotation);
          eventHuman.transform.SetParent(obj.transform); // Set parent to window
          
          // Ensure components exist
          EnsureNPCComponents(eventHuman, false);

          // Link NPC and Window
          NPCBehaviour npc = eventHuman.GetComponent<NPCBehaviour>();
          // Fallback search is now less critical if EnsureNPCComponents works, but good to keep
          if (npc == null) npc = eventHuman.GetComponentInChildren<NPCBehaviour>(true);

          WindowBehaviour window = obj.GetComponent<WindowBehaviour>();
          
          if (npc != null && window != null)
          {
              npc.SetWindow(obj);
              window.SetNPC(npc);
              Debug.Log($"[WindowManager] Spawned Human {eventHuman.name} on {obj.name}.");
          }
          else
          {
              Debug.LogError($"[WindowManager] Failed to link Human {eventHuman.name}. NPC: {npc}, Window: {window}");
          }
          
          Debug.Log(CharacterList.Length);
    }   

    public void SpawnPet(GameObject obj)
    {
          int index = Random.Range(0, AnimalList.GetLength(0));
          GameObject eventPet = Instantiate(AnimalList[index], obj.transform.position, obj.transform.rotation);
          eventPet.transform.SetParent(obj.transform); // Set parent to window
          
          // Ensure components exist
          EnsureNPCComponents(eventPet, true);

          // Link NPC and Window
          NPCBehaviour npc = eventPet.GetComponent<NPCBehaviour>();
          if (npc == null) npc = eventPet.GetComponentInChildren<NPCBehaviour>(true);

          WindowBehaviour window = obj.GetComponent<WindowBehaviour>();
          
          if (npc != null && window != null)
          {
              npc.SetWindow(obj);
              window.SetNPC(npc);
              Debug.Log($"[WindowManager] Spawned Pet {eventPet.name} on {obj.name}.");
          }
          else
          {
              Debug.LogError($"[WindowManager] Failed to link Pet {eventPet.name}. NPC: {npc}, Window: {window}");
          }
          
          Debug.Log(AnimalList.Length);
    }

    private void EnsureNPCComponents(GameObject npcObj, bool isPet)
    {
        // 1. Rigidbody2D
        Rigidbody2D rb = npcObj.GetComponent<Rigidbody2D>();
        if (rb == null)
        {
            rb = npcObj.AddComponent<Rigidbody2D>();
            rb.gravityScale = 0;
            rb.freezeRotation = true;
            Debug.Log($"[WindowManager] Added Rigidbody2D to {npcObj.name}");
        }

        // 2. CapsuleCollider2D
        CapsuleCollider2D col = npcObj.GetComponent<CapsuleCollider2D>();
        if (col == null)
        {
            col = npcObj.AddComponent<CapsuleCollider2D>();
            col.isTrigger = false; // Must be false for physics collision with ground (SetInjured uses gravity)
            // Let's set a reasonable size
            col.size = new Vector2(0.5f, 1.0f);
            Debug.Log($"[WindowManager] Added CapsuleCollider2D to {npcObj.name}");
        }

        // 3. NPCfalling
        NPCfalling falling = npcObj.GetComponent<NPCfalling>();
        if (falling == null)
        {
            falling = npcObj.AddComponent<NPCfalling>();
            // Set default values if needed, but public fields usually have defaults
            falling.groundLayer = LayerMask.GetMask("Ground"); // Try to set a default layer
            if (falling.groundLayer == 0) falling.groundLayer = -1; // Everything if mask not found
            Debug.Log($"[WindowManager] Added NPCfalling to {npcObj.name}");
        }
        // Disable it by default so it doesn't trigger "JumpOffWindow" immediately upon spawning in the window trigger
        falling.enabled = false;

        // 4. NPCBehaviour
        NPCBehaviour behaviour = npcObj.GetComponent<NPCBehaviour>();
        if (!behaviour) behaviour = npcObj.AddComponent<NPCBehaviour>();
        behaviour.Configure(isPet);
    }
}
