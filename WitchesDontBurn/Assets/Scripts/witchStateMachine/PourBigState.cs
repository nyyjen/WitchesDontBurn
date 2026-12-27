using UnityEngine;

public class PourBigState : IState
{
    private WitchBehavior witch;
    private Parameter parameter;
    private float timer;
    private float duration = 0.8f;

    public PourBigState(WitchBehavior witchBehavior)
    {
        witch = witchBehavior;
        parameter = witchBehavior.parameter;
    }

    public void OnEnter()
    {
        timer = 0f;
        witch.BeginSpray();
        parameter.animator.Play("PourBig");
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
