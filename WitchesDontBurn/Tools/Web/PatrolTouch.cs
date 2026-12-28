#if PATROL_TOUCH
using System.Runtime.InteropServices;
using UnityEngine;

// Only the staged Web player links this bridge. The page supplies touch intent,
// never distances, resource changes, score, target objects or state transitions.
internal static class PatrolTouch
{
    internal enum Command { None, Escape, Replay, Ambulance }
    internal enum Aim { None, Rescue, Water, Cat }
    enum Phase { Menu, Playing, Paused, Results }

    [DllImport("__Internal")] static extern int PatrolSync(int phase, int water, int magic, int ambulance, int ready);
    [DllImport("__Internal")] static extern float PatrolAxis(int index);
    [DllImport("__Internal")] static extern int PatrolAim();

    public static bool Active { get; private set; }
    public static Vector2 Stick => Vector2.ClampMagnitude(new Vector2(PatrolAxis(0), PatrolAxis(1)), 1);

    public static void Reset()
    {
        Active = false;
        PatrolSync((int)Phase.Menu, 0, 0, 0, 0);
    }

    public static Command Sync(bool finished, bool paused, WitchBehavior witch, int calls)
    {
        var phase = finished ? Phase.Results : paused ? Phase.Paused : Phase.Playing;
        var p = witch.parameter;
        int code = PatrolSync((int)phase, p.currentWater, p.remainingCastCount, calls, witch.IsFlying ? 1 : 0);
        Active = code >= 0;
        return Active ? (Command)code : Command.None;
    }

    public static Aim ReadAim(out Vector3 world)
    {
        var action = (Aim)PatrolAim();
        world = Vector3.zero;
        if (action == Aim.None || !Camera.main) return Aim.None;
        world = Camera.main.ViewportToWorldPoint(new Vector3(PatrolAxis(2), PatrolAxis(3), 0));
        world.z = 0;
        return action;
    }

    // Only resolve occupied openings. A finger on the visible upper part of
    // an arch should select it even when the old collider stops at the sill.
    public static NPCBehaviour ResidentAt(Vector2 world)
    {
        NPCBehaviour target = null;
        float best = float.PositiveInfinity;
        foreach (var window in Object.FindObjectsByType<WindowBehaviour>(FindObjectsSortMode.None))
        {
            if (!window.currentNPC || !window.currentNPC.isActiveAndEnabled) continue;
            var distance = window.AimDistance(world);
            if (distance >= best) continue;
            best = distance;
            target = window.currentNPC;
        }
        return target;
    }
}
#endif
