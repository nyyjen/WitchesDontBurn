using UnityEngine;
using System.Collections;

public class NPCBehaviour : MonoBehaviour
{
    [Header("NPC Type")]
    [SerializeField] private bool isPet = false;
    [SerializeField] private bool isHuman = true;
    [SerializeField] private bool isFish = false;
    
    [Header("Walk Settings")]
    public float walkSpeed = 1.2f;
    [Min(1f)] public float injuredLifetime = 8f;
    private float groundY;
    private SpriteRenderer visual;

    [Header("Ground Check")]
    public LayerMask groundLayer;
    public float groundCheckDistance = 0.45f;
    
    private Animator animator;
    private Rigidbody2D rb;
    private CapsuleCollider2D col;
    private GameObject associatedWindow;
    private bool isBeingPickedUp = false;
    private bool isWalking = false;
    private int walkDirection = -1; // -1 = left, 1 = right
    public NPCStateMachine fsm;
    
    private void Awake()
    {
        fsm = new NPCStateMachine();
        fsm.ChangeState(new NPCIdleOnWindowState(this));
        animator = GetComponent<Animator>();
        rb = GetComponent<Rigidbody2D>();
        col = GetComponent<CapsuleCollider2D>();
        visual = GetComponent<SpriteRenderer>();
        if (rb)
        {
            rb.freezeRotation = true;
            rb.gravityScale = 0;
            rb.excludeLayers = ~LayerMask.GetMask("Ground", "Wall");
        }
    }

    void Start()
    {
        if (isBeingPickedUp || isWalking || isInjured) return;
        bool isOnGround = CheckIfOnGround();
        
        if (!associatedWindow && isOnGround)
        {
            // NPC was dropped by player - start walking
            OnDropped();
        }
        else
        {
            // NPC is at window - set calling animation
            if (animator && animator.runtimeAnimatorController)
                animator.SetBool("isCalling", true);
            PlayCallingSound();
        }
    }

    public void Configure(bool pet)
    {
        isPet = pet;
        // Static pet sprites share a material but use different source textures.
        if (pet && visual && visual.sprite)
        {
            var properties = new MaterialPropertyBlock();
            visual.GetPropertyBlock(properties);
            properties.SetTexture("_MainTex", visual.sprite.texture);
            visual.SetPropertyBlock(properties);
        }
        isHuman = !pet;
        isFish = pet && name.ToLowerInvariant().Contains("fish");
        groundLayer = LayerMask.GetMask("Ground");
    }

    public void LeaveWindow()
    {
        if (associatedWindow && associatedWindow.TryGetComponent<WindowBehaviour>(out var window)
            && window.currentNPC == this)
            window.SetNPC(null);
        if (associatedWindow && visual) visual.maskInteraction = SpriteMaskInteraction.None;
        associatedWindow = null;
        transform.SetParent(null, true);
    }

    public void RescueByAmbulance()
    {
        if (!isInjured) return;
        isInjured = false;
        FindAnyObjectByType<GameManager>()?.AddScore(isHuman);
        Destroy(gameObject);
    }

    public void SetWindow(GameObject window)
    {
        associatedWindow = window;
    }

    public void SetOnWindow(bool onWindow)
    {
        // Logic for being on window (e.g., disable gravity, enable collider trigger?)
        // For now, just a placeholder or minimal logic if needed.
        // NPCIdleOnWindowState calls this.
        if (onWindow)
        {
            if (rb != null) rb.gravityScale = 0;
            // Maybe play idle animation?
        }
        else
        {
            // Leaving window
        }
    }

    private void PlayCallingSound()
    {
        string npcName = gameObject.name.ToLower();

        // Map NPC names to carrying parameters
        if (npcName.Contains("boy"))
        {
            AkSoundEngine.PostEvent("VO_Help_Boy", gameObject);
        }
        else if (npcName.Contains("girl"))
        {
            AkSoundEngine.PostEvent("VO_Help_Girl", gameObject);
        }
        else if (npcName.StartsWith("man") || npcName.StartsWith("men"))
        {
            AkSoundEngine.PostEvent("VO_Help_Man", gameObject);
        }
        else if (npcName.Contains("women") || npcName.Contains("woman"))
        {
            AkSoundEngine.PostEvent("VO_Help_Woman", gameObject);
        }
        else if (npcName.Contains("dog") || npcName.Contains("puppy"))
        {
            AkSoundEngine.PostEvent("VO_Help_Dog", gameObject);
        }
        else if (npcName.Contains("elder"))
        {
            AkSoundEngine.PostEvent("VO_Help_Old", gameObject);
        }
    }

    private bool CheckIfOnGround()
    {
        if (col == null) return false;
        
        Vector2 footPos = new Vector2(col.bounds.center.x, col.bounds.min.y);
        RaycastHit2D hit = Physics2D.Raycast(footPos, Vector2.down, groundCheckDistance, groundLayer);
        
        return hit.collider != null;
    }
    
    void Update()
    {
        // Handle walking movement - Fish do not walk
        if (isWalking && !isFish)
        {
            WalkMovement();
        }
        
        fsm.Update();
    }

    public void OnDropped()
    {
        if (isWalking || isInjured) return;
        // The rescue controllers use Bool parameters.
        if (animator != null && animator.runtimeAnimatorController != null)
        {
            animator.SetBool("isCalling", false);
            animator.SetBool("isWalking", true);
        }
        
        isWalking = true;
        
        var hit = Physics2D.Raycast(transform.position, Vector2.down, 2f, groundLayer);
        groundY = hit.collider ? hit.point.y : col.bounds.min.y;
        walkDirection = Evacuation.Begin(rb, col, visual);
        if (isFish) StartCoroutine(DisappearFish());
        else SpaceWalkers();
        FindAnyObjectByType<GameManager>()?.AddScore(isHuman);
    }

    private void SpaceWalkers()
    {
        // Avoid merging into an earlier evacuee moving at the same speed.
        var people = FindObjectsByType<NPCBehaviour>(FindObjectsSortMode.None);
        var origin = transform.position;
        var cam = Camera.main;
        for (int i = 0; i <= 8; ++i)
        {
            float offset = ((i + 1) / 2) * 0.72f * (i % 2 == 0 ? 1 : -1);
            float x = origin.x + offset * walkDirection;
            if (cam && Mathf.Abs(x - cam.transform.position.x) > cam.orthographicSize * cam.aspect - 0.35f)
                continue;
            bool clear = true;
            foreach (var person in people)
            {
                if (person == this || !person.isWalking) continue;
                if (Mathf.Abs(x - person.transform.position.x) < 0.7f)
                {
                    clear = false;
                    break;
                }
            }
            if (!clear) continue;
            transform.position = new Vector3(x, origin.y, origin.z);
            return;
        }
    }

    private IEnumerator DisappearFish()
    {
        yield return new WaitForSeconds(0.5f);
        if (gameObject != null)
        {
            Destroy(gameObject);
        }
    }
    
    private void WalkMovement()
    {
        Evacuation.Walk(rb, visual, walkDirection, walkSpeed);
    }

    private void LateUpdate()
    {
        if (isWalking) Evacuation.AlignFeet(visual, groundY);
    }

    public bool IsHuman()
    {
        return isHuman;
    }

    // FSM version: Transform NPC to cat using WitchBehavior
    public void TransformToCat(WitchBehavior witch)
    {
        if (witch == null) return;

        // Check cast limit
        if (witch.parameter.remainingCastCount <= 0)
        {
            Debug.Log("No more casts available!");
            return;
        }

        if (!isActiveAndEnabled || !associatedWindow || !witch.parameter.catPrefab) return;
        float sill = associatedWindow.GetComponent<WindowBehaviour>().SillY;
        LeaveWindow();
        witch.parameter.remainingCastCount--;
        GameManager.Sound("SFX_MagicCast");
        
        // Stop all coroutines
        StopAllCoroutines();
        
        // Start transformation sequence
        StartCoroutine(TransformToCatSequence(witch, sill));
    }


    
    private IEnumerator TransformToCatSequence(WitchBehavior witch, float sill)
    {
        Vector3 npcPosition = transform.position;
        
        // NPC disappears immediately
        if (animator != null)
        {
            animator.enabled = false;
        }
        SpriteRenderer npcRenderer = GetComponent<SpriteRenderer>();
        if (npcRenderer != null)
        {
            npcRenderer.enabled = false;
        }
        if (col != null) col.enabled = false;
        
        // Disable all other components to make NPC invisible but keep it alive for the coroutine
        MonoBehaviour[] components = GetComponents<MonoBehaviour>();
        foreach (var comp in components)
        {
            if (comp != this && comp != null)
            {
                comp.enabled = false;
            }
        }
        
        // Spawn magic effect
        GameObject magicInstance = null;
        if (witch.parameter.magicPrefab != null)
        {
            magicInstance = Instantiate(witch.parameter.magicPrefab, npcPosition, Quaternion.identity);
        }
        
        // Wait for magic effect - check if magic has Animator, otherwise use default time
        float magicWaitTime = 1.0f; // Default wait time
        if (magicInstance != null)
        {
            Animator magicAnimator = magicInstance.GetComponent<Animator>();
            if (magicAnimator != null && magicAnimator.runtimeAnimatorController != null)
            {
                // If magic has animator, wait for animation to complete
                // Get the length of the first animation clip
                AnimationClip[] clips = magicAnimator.runtimeAnimatorController.animationClips;
                if (clips != null && clips.Length > 0)
                {
                    magicWaitTime = clips[0].length;
                }
            }
        }
        
        yield return new WaitForSeconds(magicWaitTime);
        
        // Destroy magic effect
        if (magicInstance != null)
        {
            Destroy(magicInstance);
        }
        
        // Spawn cat at the same position
        if (witch.parameter.catPrefab != null)
        {
            GameManager.Sound("SFX_MagicHit");
            GameObject cat = Instantiate(witch.parameter.catPrefab, npcPosition, Quaternion.identity);
            
            if (cat.TryGetComponent<CatBehavior>(out var behavior))
            {
                behavior.JumpFromSill(sill);
            }
        }
        
        // Destroy NPC
        Destroy(gameObject);
    }

    public void SetCarried(bool carried)
    {
        isBeingPickedUp = carried;
        
        if (carried)
        {
            LeaveWindow();
            // Disable visuals and physics
            if (animator != null) animator.enabled = false;
            SpriteRenderer sr = GetComponent<SpriteRenderer>();
            if (sr != null) sr.enabled = false;
            if (col != null) col.enabled = false;
            if (rb != null) rb.simulated = false;
            
            StopAllCoroutines();
        }
        else
        {
            // Enable visuals and physics
            if (animator != null) animator.enabled = true;
            SpriteRenderer sr = GetComponent<SpriteRenderer>();
            if (sr != null) sr.enabled = true;
            if (col != null) col.enabled = true;
            if (rb != null) rb.simulated = true;
            
            OnDropped();
        }
    }

    public bool isInjured = false;

    public void SetInjured(float floorY)
    {
        if (isInjured || isWalking) return;
        isInjured = true;
        isBeingPickedUp = false;
        StopAllCoroutines();
        if (animator) animator.enabled = false;
        rb.linearVelocity = Vector2.zero;
        rb.bodyType = RigidbodyType2D.Kinematic;
        col.isTrigger = true; // Keep the ambulance query working without supporting other bodies.
        Evacuation.AlignFeet(visual, floorY);
        StartCoroutine(Settle(floorY));
        StartCoroutine(FadeInjured());
    }

    private IEnumerator Settle(float floorY)
    {
        for (float t = 0; t < .16f; t += Time.deltaTime)
        {
            transform.rotation = Quaternion.Euler(0, 0, Mathf.SmoothStep(0, 90, t / .16f));
            Evacuation.AlignFeet(visual, floorY);
            yield return null;
        }
        transform.rotation = Quaternion.Euler(0, 0, 90);
        Evacuation.AlignFeet(visual, floorY);
        float start = transform.position.x;
        float target = FreeSpot();
        for (float t = 0; t < .22f && start != target; t += Time.deltaTime)
        {
            transform.position = new Vector3(Mathf.SmoothStep(start, target, t / .22f), transform.position.y, transform.position.z);
            yield return null;
        }
        transform.position = new Vector3(target, transform.position.y, transform.position.z);
    }

    private float FreeSpot()
    {
        var others = FindObjectsByType<NPCBehaviour>(FindObjectsSortMode.None);
        var origin = transform.position;
        float half = visual.bounds.extents.x;
        var cam = Camera.main;
        for (int i = 0; i <= 12; ++i)
        {
            float x = origin.x + ((i + 1) / 2) * (i % 2 == 0 ? 1 : -1) * (half * 2 + 0.06f);
            if (cam && Mathf.Abs(x - cam.transform.position.x) + half > cam.orthographicSize * cam.aspect)
                continue;
            if (!Physics2D.Raycast(new Vector2(x, origin.y + 0.1f), Vector2.down, 2f, groundLayer)) continue;
            bool free = true;
            foreach (var other in others)
            {
                if (other == this || !other.isInjured) continue;
                if (Mathf.Abs((other.restX ?? other.transform.position.x) - x) < half + other.visual.bounds.extents.x)
                {
                    free = false;
                    break;
                }
            }
            if (!free) continue;
            restX = x;
            return x;
        }
        return origin.x;
    }

    private float? restX;
    private IEnumerator FadeInjured()
    {
        yield return new WaitForSeconds(Mathf.Max(0, injuredLifetime - 1f));
        Color color = visual.color;
        for (float t = 0; t < 1f; t += Time.deltaTime)
        {
            visual.color = new Color(color.r, color.g, color.b, color.a * (1f - t));
            yield return null;
        }
        Destroy(gameObject);
    }
}

// Once safely on the ground, evacuees can cross the level boundaries and each other.
internal static class Evacuation
{
    // Match physics contact to trimmed art instead of the generic 1-unit capsule.
    public static void FitContact(CapsuleCollider2D capsule, SpriteRenderer sprite)
    {
        var bounds = sprite.sprite.bounds;
        capsule.size = bounds.size;
        capsule.offset = bounds.center;
        capsule.direction = bounds.size.x > bounds.size.y
            ? CapsuleDirection2D.Horizontal : CapsuleDirection2D.Vertical;
    }

    public static int LaunchDirection(Vector2 position, float travel)
    {
        int outward = position.x > (Camera.main ? Camera.main.transform.position.x : 0) ? 1 : -1;
        var target = position + Vector2.right * outward * (travel + .4f);
        return Physics2D.Raycast(target, Vector2.down, 30f, LayerMask.GetMask("Ground")) ? outward : -outward;
    }

    public static int Begin(Rigidbody2D body, Collider2D collider, SpriteRenderer sprite)
    {
        body.bodyType = RigidbodyType2D.Kinematic;
        body.linearVelocity = Vector2.zero;
        collider.isTrigger = true;
        var cam = Camera.main;
        int direction = cam && body.position.x > cam.transform.position.x ? 1 : -1;
        sprite.flipX = direction > 0;
        return direction;
    }

    public static void AlignFeet(SpriteRenderer sprite, float floorY)
    {
        sprite.transform.position += Vector3.up * (floorY - sprite.bounds.min.y);
    }

    public static void Walk(Rigidbody2D body, SpriteRenderer sprite, int direction, float speed)
    {
        body.linearVelocity = Vector2.right * (direction * speed);
        var camera = Camera.main;
        float edge = direction > 0 ? sprite.bounds.min.x : sprite.bounds.max.x;
        float limit = camera ? camera.transform.position.x + direction * camera.orthographicSize * camera.aspect : direction * 15f;
        if ((edge - limit) * direction > 0) Object.Destroy(body.gameObject);
    }
}
