using UnityEngine;
using UnityEngine.InputSystem;

public class WitchController : MonoBehaviour
{
    private InputAction moveAction;
    private InputAction attackAction;
    private InputAction interactAction;
    private InputAction rightClickAction;
    private InputAction jumpAction;

    private WitchBehavior witchBehavior;
    
    [Header("Pour Settings")]
    public float maxPourDistance = 10f;
    public float nearFarThreshold = 5f;

    private float holdTimer = 0f;
    private bool isHoldingAttack = false;

    private void Awake()
    {
        witchBehavior = GetComponent<WitchBehavior>();

        moveAction       = InputSystem.actions.FindAction("Move");
        attackAction     = InputSystem.actions.FindAction("Attack");
        interactAction   = InputSystem.actions.FindAction("Interact");
        rightClickAction = InputSystem.actions.FindAction("RightClick");
        jumpAction       = InputSystem.actions.FindAction("Jump");
    }

    private void OnEnable()
    {
        moveAction?.Enable();
        attackAction?.Enable();
        interactAction?.Enable();
        rightClickAction?.Enable();
        jumpAction?.Enable();
    }

    private void OnDisable()
    {
        moveAction?.Disable();
        attackAction?.Disable();
        interactAction?.Disable();
        rightClickAction?.Disable();
        jumpAction?.Disable();
    }

    private void Update()
    {
        witchBehavior.parameter.moveInput = moveAction.ReadValue<Vector2>();
        
        if (jumpAction.WasPressedThisFrame()) TryCallAmbulance();
        if (!witchBehavior.IsFlying)
        {
            isHoldingAttack = false;
            return;
        }

        // Left Click Logic
        if (attackAction.WasPressedThisFrame())
        {
            // Priority 1: Interact/Carry (Immediate)
            if (TryInteract())
            {
                isHoldingAttack = false;
            }
            else
            {
                // Start holding for Pour
                isHoldingAttack = true;
                holdTimer = 0f;
            }
        }

        if (attackAction.WasReleasedThisFrame())
        {
            isHoldingAttack = false;
            holdTimer = 0f;
        }

        // Priority 2: Pour Water (Long Press 0.5s)
        if (isHoldingAttack)
        {
            holdTimer += Time.deltaTime;
            if (holdTimer >= 0.5f)
            {
                TryPourWater();
                isHoldingAttack = false; // Trigger once
            }
        }

        // Removed original interactAction check as it's now on Left Click
        /*
        if (interactAction.WasPressedThisFrame())
        {
            TryInteract();
        }
        */

        if (witchBehavior.IsFlying && rightClickAction.WasPressedThisFrame())
        {
            witchBehavior.TransitionState(StateType.Cast);
        }
        
    }

    [Header("Interact Settings")]
    public float maxInteractDistance = 3.0f;

    private bool TryInteract()
    {
        // Prevent picking up if already carrying
        if (witchBehavior.parameter.isCarryingNPC) return false;

        // Reuse logic to find NPC under mouse or near player
        // For now, let's use the same mouse-based detection as CastState or a simple radius check
        // Assuming mouse-based for consistency with other actions
        NPCBehaviour target = FindNpcInWindowUnderMouse();
        
        if (target != null)
        {
            // Check distance
            float distance = Vector2.Distance(transform.position, target.transform.position);
            if (distance <= maxInteractDistance)
            {
                witchBehavior.parameter.carryingNpc = target;
                witchBehavior.TransitionState(StateType.Carry);
                return true;
            }
        }
        return false;
    }

    private void TryCallAmbulance()
    {
        GameManager gm = FindAnyObjectByType<GameManager>();
        if (gm != null)
        {
            gm.CallAmbulance();
        }
    }

    // Helper copied/adapted from CastState to avoid code duplication if possible, 
    // but for now we'll duplicate or we should make it a static helper. 
    // Since I can't easily modify CastState to share right now without more changes, I'll duplicate the logic here for robustness.
    private NPCBehaviour FindNpcInWindowUnderMouse()
    {
        Camera cam = Camera.main;
        if (cam == null || Mouse.current == null)
            return null;

        Vector2 mouseScreen = Mouse.current.position.ReadValue();
        Vector3 mouseWorld = cam.ScreenToWorldPoint(mouseScreen);
        mouseWorld.z = 0f;

        RaycastHit2D[] hits = Physics2D.RaycastAll(mouseWorld, Vector2.zero);
        Debug.Log($"[WitchController] RaycastAll found {hits.Length} hits at {mouseWorld}");
        
        foreach (var hit in hits)
        {
            if (hit.collider == null) continue;
            Debug.Log($"[WitchController] Hit: {hit.collider.name}, Tag: {hit.collider.tag}");

            var window = hit.collider.GetComponentInParent<WindowBehaviour>();
            if (window && window.currentNPC && window.currentNPC.isActiveAndEnabled)
                return window.currentNPC;
        }
        return null;
    }

    private void TryPourWater()
    {
        Camera cam = Camera.main;
        if (cam == null || Mouse.current == null) return;

        Vector2 mouseScreen = Mouse.current.position.ReadValue();
        Vector3 mouseWorld = cam.ScreenToWorldPoint(mouseScreen);
        mouseWorld.z = 0f;

        Vector3 origin = transform.position;
        Vector2 dir = (mouseWorld - origin).normalized;
        float distToMouse = Vector2.Distance(origin, mouseWorld);

        // 1️⃣ Raycast 找窗戶 (Use RaycastAll to ignore player/obstacles)
        RaycastHit2D[] hits = Physics2D.RaycastAll(origin, dir, distToMouse);
        Transform targetWindow = null;

        foreach (var hit in hits)
        {
            if (hit.collider != null && hit.collider.CompareTag("Window"))
            {
                var candidate = hit.collider.GetComponentInParent<WindowBehaviour>();
                if (!candidate || !candidate.IsOnFire() || candidate.HasBurntDown()) continue;
                targetWindow = candidate.transform;
                break; // Found the window
            }
        }

        if (targetWindow == null)
            return;

        float windowDistance = Vector2.Distance(origin, targetWindow.position);

        // 2️⃣ 超出最大距離 → 不澆水
        if (windowDistance > maxPourDistance)
        {
            // 這裡可以播「澆不到」音效或提示
            return;
        }

        // 3️⃣ 切狀態
        var window = targetWindow.GetComponent<WindowBehaviour>();
        if (!window || !window.IsOnFire() || window.HasBurntDown()) return;
        witchBehavior.PourTarget = window;
        if (windowDistance <= nearFarThreshold)
        {
            witchBehavior.TransitionState(StateType.PourSmall);
        }
        else
        {
            witchBehavior.TransitionState(StateType.PourBig);
        }
    }
}
