using UnityEngine;

public class PourSmallState : IState
{
    private WitchBehavior witch;
    private Parameter parameter;
    private float timer;
    private float duration = 0.5f; 

    public PourSmallState(WitchBehavior witchBehavior)
    {
        witch = witchBehavior;
        parameter = witchBehavior.parameter;
    }

    public void OnEnter()
    {
        var window = witch.PourTarget;
        witch.PourTarget = null;
        const int cost = 1;
        if (!window || !window.IsOnFire() || window.HasBurntDown() || parameter.currentWater < cost)
        {
            witch.TransitionState(StateType.Fly);
            return;
        }
        timer = 0f;
        parameter.currentWater -= cost;
        witch.Face(window.transform.position.x - witch.transform.position.x);
        GameManager.Sound("SFX_WaterSpray_Play");
        witch.AimSpray(window);
        window.ExtinguishFire(cost);
        parameter.animator.Play("PourSmall");
        parameter.rb.linearVelocity = Vector2.zero;
    }

    public void OnUpdate()
    {
        timer += Time.deltaTime;
        if (timer >= duration)
        {
            witch.TransitionState(StateType.Fly);
        }
    }

    public void OnExit()
    {
        witch.AimSpray(null);
        GameManager.Sound("SFX_WaterSpray_Stop");
    }
}
