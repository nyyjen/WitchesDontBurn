using UnityEngine;

public class CarryState : IState
{
    private WitchBehavior witch;
    private Parameter parameter;

    public CarryState(WitchBehavior witchBehavior)
    {
        witch = witchBehavior;
        parameter = witchBehavior.parameter;
    }

    public void OnEnter()
    {
        if (parameter.carryingNpc == null)
        {
            witch.TransitionState(StateType.Fly);
            return;
        }
        
        parameter.isCarryingNPC = true;
        parameter.carryingNpc.SetCarried(true);
        
        // Determine animation based on NPC name
        string npcName = parameter.carryingNpc.name.ToLower();
        string stateName = "Carry"; // Default state name

        if (npcName.Contains("boy")) 
        {
            stateName = "CarryBoy";
        }
        else if (npcName.Contains("girl")) 
        {
            stateName = "CarryGirl";
        }
        else if (npcName.StartsWith("man") || npcName.StartsWith("men")) 
        {
            stateName = "CarryMan";
        }
        else if (npcName.Contains("woman") || npcName.Contains("women")) 
        {
            stateName = "CarryWoman";
        }
        else if (npcName.Contains("dog") || npcName.Contains("puppy")) 
        {
            stateName = "CarryPuppy";
        }
        else if (npcName.Contains("fish")) 
        {
            stateName = "CarryFish";
        }
        else if (npcName.Contains("elder")) 
        {
            stateName = "CarryElder";
        }
        
        // Directly play the state
        parameter.animator.Play(stateName);
        parameter.carryAnimation = stateName; 
    }

    public void OnUpdate()
    {
        // Sync NPC position with Witch
        if (parameter.carryingNpc != null)
        {
            parameter.carryingNpc.transform.position = witch.transform.position;
        }

        // Movement Logic (Same as FlyState)
        if (parameter.moveInput == Vector2.zero)
        {
            parameter.moveSpeed = 0f;
        }
        else if (parameter.moveSpeed < parameter.maxMoveSpeed)
        {
            parameter.moveSpeed += parameter.acceleration * Time.deltaTime;
        }
        parameter.rb.linearVelocity = parameter.moveInput * parameter.moveSpeed;

        // Ground Check
        // Raycast down from player position
        RaycastHit2D hit = Physics2D.Raycast(witch.transform.position, Vector2.down, 1.0f, parameter.groundLayer);
        
        if (hit.collider != null)
        {
            // Grounded - Drop NPC
            witch.TransitionState(StateType.Fly);
        }
    }

    public void OnExit()
    {
        if (parameter.carryingNpc != null)
        {
            parameter.carryingNpc.SetCarried(false);
            parameter.carryingNpc = null;
        }
        
        parameter.isCarryingNPC = false;
        parameter.carryAnimation = "";
    }
}
