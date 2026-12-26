public class NPCStateMachine
{
    public INPCState CurrentState { get; private set; }

    public void ChangeState(INPCState newState)
    {
        CurrentState?.OnExit();
        CurrentState = newState;
        CurrentState?.OnEnter();
    }

    public void Update()
    {
        CurrentState?.OnUpdate();
    }
}
