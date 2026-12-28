using UnityEngine;
using UnityEngine.InputSystem;

public class CastState : IState
{
    private WitchBehavior witch;
    private Parameter parameter;

    private float timer;
    private float castDuration = 0.2f;
    private bool hasCast = false;
    public CastState(WitchBehavior witchBehavior)
    {
        witch = witchBehavior;
        parameter = witchBehavior.parameter;   
    }

    public void OnEnter()
    {
        timer = 0f;
        hasCast = false;
        
        if (parameter.remainingCastCount <= 0)
        {
            witch.TransitionState(StateType.Fly);
            return;
        }

        NPCBehaviour target = parameter.castTarget ? parameter.castTarget : FindNpcInWindowUnderMouse();
        if (target == null)
        {
            witch.TransitionState(StateType.Fly);
            return;
        }

        witch.Face(target.transform.position.x - witch.transform.position.x);
        parameter.castTarget = target;
        parameter.rb.linearVelocity = Vector2.zero;
        witch.parameter.animator.Play("Cast");
    }

    public void OnUpdate()
    {
        timer += Time.deltaTime;
        if (!hasCast && timer >= castDuration * 0.5f)
        {
            ExecuteCast();
            hasCast = true;
        }
        if (timer >= castDuration)
        {
            witch.TransitionState(StateType.Fly);
        }
    }

    public void OnExit()
    {
        parameter.castTarget = null;
    }
    private void ExecuteCast()
    {
        if (parameter.castTarget == null) return;

        parameter.castTarget.TransformToCat(witch);
    }

    private NPCBehaviour FindNpcInWindowUnderMouse()
    {
        Camera cam = Camera.main;
        if (cam == null || Mouse.current == null)
            return null;

        Vector2 mouseScreen = Mouse.current.position.ReadValue();
        Vector3 mouseWorld = cam.ScreenToWorldPoint(mouseScreen);
        mouseWorld.z = 0f;

        RaycastHit2D[] hits = Physics2D.RaycastAll(mouseWorld, Vector2.zero);
        Debug.Log($"[CastState] RaycastAll found {hits.Length} hits at {mouseWorld}");
        
        foreach (var hit in hits)
        {
            if (hit.collider == null) continue;
            Debug.Log($"[CastState] Hit: {hit.collider.name}, Tag: {hit.collider.tag}");

            var window = hit.collider.GetComponentInParent<WindowBehaviour>();
            if (window && window.currentNPC && window.currentNPC.isActiveAndEnabled)
                return window.currentNPC;
        }
        return null;
    }
}
