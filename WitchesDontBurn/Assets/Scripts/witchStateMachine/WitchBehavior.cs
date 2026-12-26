using System;
using System.Collections.Generic;
using UnityEngine;

public enum StateType
{
    Fly, Cast, PourSmall, PourBig, Carry 
}

[Serializable]
public class Parameter
{
    [Header("References")]
    [HideInInspector] public Animator animator;
    [HideInInspector] public Rigidbody2D rb;
    [HideInInspector] public Vector2 moveInput;

    [Header("Movement")]
    [HideInInspector] public float maxMoveSpeed = 8f;
    [HideInInspector] public float acceleration = 3f;
    [HideInInspector] public float moveSpeed = 0f;

    [Header("Water")]
    [HideInInspector] public int maxWaterCapacity = 6;
    [HideInInspector] public int currentWater = 3;
    [HideInInspector] public bool isCarryingNPC = false;

    [Header("Cast")]
    [HideInInspector] public int maxCastCount = 9;
    [HideInInspector] public int remainingCastCount = 9;
    [HideInInspector] public NPCBehaviour castTarget;

    [Header("Carry")]
    [HideInInspector] public float carryDuration;
    [HideInInspector] public string carryAnimation;
    [HideInInspector] public NPCBehaviour carryingNpc;
    public LayerMask groundLayer;

    [Header("Prefabs")]
    public GameObject magicPrefab;
    public GameObject catPrefab;
}

public class WitchBehavior : MonoBehaviour
{
    public Parameter parameter;
    private IState currentState;
    public bool IsFlying => currentState == states[StateType.Fly];
    public WindowBehaviour PourTarget { get; set; }
    private Dictionary<StateType, IState> states = new Dictionary<StateType, IState>();

    void Start()
    {
        states.Add(StateType.Fly, new FlyState(this));
        states.Add(StateType.Cast, new CastState(this));
        states.Add(StateType.PourSmall, new PourSmallState(this));
        states.Add(StateType.PourBig, new PourBigState(this));
        states.Add(StateType.Carry, new CarryState(this));

        parameter.rb = GetComponent<Rigidbody2D>();
        if (parameter.rb == null) Debug.LogError("Rigidbody2D missing on Witch!");
        else parameter.rb.gravityScale = 0f; // Flight is controlled entirely by player input.

        parameter.animator = GetComponentInChildren<Animator>();
        if (parameter.animator == null) 
        {
            Debug.LogError("Animator missing on Witch or children!");
        }
        else
        {
            parameter.animator.applyRootMotion = false; // Force disable Root Motion
        }

        parameter.remainingCastCount = parameter.maxCastCount;
        
        // Default carry settings
        parameter.carryDuration = 2.0f;
        parameter.carryAnimation = "Carry";

        TransitionState(StateType.Fly); // 從飛行狀態開始
    }

    void Update()
    {
        if (currentState != null)
        {
            currentState.OnUpdate();

            if (IsFlying || parameter.isCarryingNPC)
                Face(parameter.moveInput.x);
        }
    }

    public void Face(float horizontal)
    {
        if (Mathf.Abs(horizontal) < 0.001f) return;
        var scale = transform.localScale;
        scale.x = -Mathf.Sign(horizontal) * Mathf.Abs(scale.x);
        transform.localScale = scale;
    }

    public void TransitionState(StateType type)
    {
        if (currentState == states[type]) return;
        if (currentState != null)
        {
            currentState.OnExit();
        }
        currentState = states[type];
        currentState.OnEnter();    
    }
}