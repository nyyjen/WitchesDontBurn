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
        timer = 0f;
        witch.BeginSpray();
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
        witch.EndSpray();
    }
}
