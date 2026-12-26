using UnityEngine;

public class FlyState : IState
{
    private WitchBehavior witch;
    private Parameter parameter;

    public FlyState(WitchBehavior witchBehavior)
    {
        witch = witchBehavior;
        parameter = witchBehavior.parameter;
    }

    public void OnEnter()
    {
        parameter.animator.Play("Fly");
    }

    public void OnUpdate()
    {
        if (parameter.moveInput == Vector2.zero)
        {
            parameter.moveSpeed = 0f;
        }
        else if (parameter.moveSpeed < parameter.maxMoveSpeed)
        {
            parameter.moveSpeed += parameter.acceleration * Time.deltaTime;
        }
        parameter.rb.linearVelocity = parameter.moveInput * parameter.moveSpeed;
    }

    public void OnExit()
    {
        // 離開飛行狀態的邏輯
    }
}