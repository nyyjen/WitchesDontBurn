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
    private bool isHoldingAttack;
    private bool shotThisPress;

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
#if PATROL_TOUCH
        if (PatrolTouch.Active)
        {
            // Touchscreen.tap is also bound to Attack. Never replay a touch as a mouse click.
            isHoldingAttack = shotThisPress = false;
            var stick = PatrolTouch.Stick;
            if (stick != Vector2.zero) witchBehavior.parameter.moveInput = stick;
            var action = PatrolTouch.ReadAim(out Vector3 world);
            if (!witchBehavior.IsFlying || action == PatrolTouch.Aim.None) return;
            if (action == PatrolTouch.Aim.Water) TryPourWater(world);
            else
            {
                var target = PatrolTouch.ResidentAt(world);
                if (action == PatrolTouch.Aim.Rescue) TryInteract(target);
                else if (action == PatrolTouch.Aim.Cat && target)
                {
                    witchBehavior.parameter.castTarget = target;
                    witchBehavior.TransitionState(StateType.Cast);
                }
            }
            return;
        }
#endif
        bool pressed = attackAction.IsPressed();
        if (!pressed) shotThisPress = false;
        if (!witchBehavior.IsFlying)
        {
            isHoldingAttack = false;
            return;
        }

        // A click and a hold share the same button. Commit the click only on release.
        if (!isHoldingAttack && !shotThisPress && (pressed || attackAction.WasPressedThisFrame()))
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
                shotThisPress = pressed;
                if (Camera.main && Mouse.current != null)
                    TryPourWater(Camera.main.ScreenToWorldPoint(Mouse.current.position.ReadValue()));
            }
            else if (attackAction.WasReleasedThisFrame())
            {
                isHoldingAttack = false;
                TryInteract(FindNpcInWindowUnderMouse());
            }
        }

        if (witchBehavior.IsFlying && rightClickAction.WasPressedThisFrame())
        {
            witchBehavior.TransitionState(StateType.Cast);
        }
        
    }

    [Header("Interact Settings")]
    public float maxInteractDistance = 3.0f;

    private bool TryInteract(NPCBehaviour target)
    {
        // Prevent picking up if already carrying
        if (witchBehavior.parameter.isCarryingNPC) return false;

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

    private void TryPourWater(Vector3 mouseWorld)
    {
        mouseWorld.z = 0f;

        if (witchBehavior.parameter.currentWater <= 0) return;
        Vector3 origin = transform.position;
        Vector3 end = origin + Vector3.ClampMagnitude(mouseWorld - origin, maxPourDistance);
        var window = FindWaterTarget(origin, mouseWorld, end);
        witchBehavior.PourTarget = window;
        witchBehavior.PourPoint = window ? window.WaterImpact : end;
        float distance = Vector2.Distance(origin, window ? window.transform.position : end);
        witchBehavior.TransitionState(distance <= nearFarThreshold ? StateType.PourSmall : StateType.PourBig);
    }

    private WindowBehaviour FindWaterTarget(Vector2 origin, Vector2 cursor, Vector2 end)
    {
        bool InRange(WindowBehaviour w) => w && w.IsOnFire() && !w.HasBurntDown()
            && Vector2.Distance(origin, w.transform.position) <= maxPourDistance;

        // Prefer the selected opening over other windows along the same line.
        WindowBehaviour direct = null, nearby = null;
        float best = float.PositiveInfinity, radius = 2f;
        foreach (var w in FindObjectsByType<WindowBehaviour>(FindObjectsSortMode.None))
        {
            if (!InRange(w)) continue;
            float aim = w.AimDistance(cursor);
            if (aim < best)
            {
                direct = w;
                best = aim;
            }
            float distance = Vector2.Distance(cursor, w.transform.position);
            if (distance < radius)
            {
                nearby = w;
                radius = distance;
            }
        }
        if (direct) return direct;
        foreach (var hit in Physics2D.LinecastAll(origin, end))
        {
            var w = hit.collider.GetComponentInParent<WindowBehaviour>();
            if (InRange(w)) return w;
        }
        return nearby;
    }
}
