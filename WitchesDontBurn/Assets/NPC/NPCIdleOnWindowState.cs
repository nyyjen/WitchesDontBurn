public class NPCIdleOnWindowState : INPCState
{
    private NPCBehaviour npc;

    public NPCIdleOnWindowState(NPCBehaviour npc)
    {
        this.npc = npc;
    }

    public void OnEnter()
    {
        npc.SetOnWindow(true);
    }

    public void OnUpdate()
    {
        // 等玩家互動
    }

    public void OnExit()
    {
        npc.SetOnWindow(false);
    }
}
