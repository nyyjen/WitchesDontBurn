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
        isHoldingAttack = false;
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

        // A click and a hold share the same button. Commit the click only on release.
        if (attackAction.WasPressedThisFrame())
        {
            isHoldingAttack = true;
            holdTimer = 0;
        }
        if (isHoldingAttack)
        {
            holdTimer += Time.deltaTime;
            if (holdTimer >= .5f)
            {
                isHoldingAttack = false;
                TryPourWater();
            }
            else if (attackAction.WasReleasedThisFrame())
            {
                isHoldingAttack = false;
                TryInteract();
            }
        }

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

        // Target the visible opening, even when the original collider is offset.
        WindowBehaviour window = null;
        float best = float.PositiveInfinity;
        foreach (var candidate in FindObjectsByType<WindowBehaviour>(FindObjectsSortMode.None))
        {
            if (!candidate.IsOnFire() || candidate.HasBurntDown()) continue;
            float distance = candidate.AimDistance(mouseWorld);
            if (distance >= best) continue;
            best = distance;
            window = candidate;
        }
        if (!window) return;
        float windowDistance = Vector2.Distance(transform.position, window.transform.position);
        if (windowDistance > maxPourDistance) return;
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
