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
        if (Time.timeScale == 0) return;
        if (currentState != null)
        {
            currentState.OnUpdate();

            if (IsFlying || parameter.isCarryingNPC)
                Face(parameter.moveInput.x);
        }
    }

    private void FixedUpdate()
    {
        // The broom extends below the small body collider. Leave room for it
        // without moving the pavement used by pedestrians and the ambulance.
        const float clearance = .7f;
        var body = parameter.rb;
        if (!body || body.linearVelocity.y >= 0) return;
        float step = -body.linearVelocity.y * Time.fixedDeltaTime;
        var floor = Physics2D.Raycast(body.position, Vector2.down, clearance + step, parameter.groundLayer);
        if (floor.collider)
            body.linearVelocityY = -Mathf.Max(0, floor.distance - clearance) / Time.fixedDeltaTime;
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
    // Split the original combined frame at the nozzle. Keep the witch at her
    // original pivot while rotating the stream towards the actual hit point.
    private SpriteRenderer original, rider, stream, splash;
    private readonly Dictionary<Sprite, (Sprite body, Sprite water, Sprite foam)> frames = new();
    public Vector3 PourPoint { get; set; }
    private bool spraying;

    public void BeginSpray()
    {
        spraying = true;
        Face(PourPoint.x - transform.position.x);
        GameManager.Sound("SFX_WaterSpray_Play");
        if (PourTarget && PourTarget.ExtinguishFire()) parameter.currentWater--;
        PourTarget = null;
    }

    public void EndSpray()
    {
        spraying = false;
        GameManager.Sound("SFX_WaterSpray_Stop");
    }

    private SpriteRenderer Part(string partName)
    {
        var part = new GameObject(partName).AddComponent<SpriteRenderer>();
        part.transform.SetParent(original.transform, false);
        part.sharedMaterial = original.sharedMaterial;
        part.sortingLayerID = original.sortingLayerID;
        part.sortingOrder = original.sortingOrder;
        return part;
    }

    private void LateUpdate()
    {
        if (!original) original = parameter.animator.GetComponent<SpriteRenderer>();
        if (!original) return;
        var frame = original.sprite;
        bool show = spraying && frame && frame.name.StartsWith("witch_watering") && !frame.packed;
        original.forceRenderingOff = show;
        if (!show)
        {
            if (rider) rider.enabled = stream.enabled = splash.enabled = false;
            return;
        }
        if (!rider)
        {
            rider = Part("Rider");
            stream = Part("Spray");
            splash = Part("Foam");
        }
        const float cut = 956, nozzle = 455;
        var scale = frame.rect.width / 1368f;
        var unit = frame.pixelsPerUnit;
        var pivot = frame.pivot / scale;
        bool near = frame.name.Contains("near");
        float join = near ? 865 : 433;
        float reach = near ? 290 : 720;
        if (!frames.TryGetValue(frame, out var parts))
        {
            var body = Sprite.Create(frame.texture, new Rect(cut*scale,0,(1368-cut)*scale,800*scale),
                new Vector2((pivot.x-cut)/(1368-cut),pivot.y/800),unit,0,SpriteMeshType.FullRect);
            var water = Sprite.Create(frame.texture,new Rect(join*scale,0,(cut-join)*scale,800*scale),
                new Vector2(1,nozzle/800),unit,0,SpriteMeshType.FullRect);
            var foam = Sprite.Create(frame.texture,new Rect(0,0,(join+2)*scale,800*scale),
                new Vector2(join/(join+2),nozzle/800),unit,0,SpriteMeshType.FullRect);
            frames[frame] = parts = (body,water,foam);
        }
        rider.sprite = parts.body;
        stream.sprite = parts.water;
        splash.sprite = parts.foam;
        rider.enabled = stream.enabled = splash.enabled = true;
        var start = new Vector3(cut-pivot.x,nozzle-pivot.y,0)*scale/unit;
        stream.transform.localPosition = start;
        Vector2 aim = original.transform.InverseTransformPoint(PourPoint) - start;

        var length = aim.magnitude*unit/scale;
        float thickness = Mathf.Clamp(length/reach,.5f,1);
        float dy = -110 * thickness;
        float dx = -Mathf.Sqrt(Mathf.Max(0,length*length-dy*dy));
        float head = (reach - (cut-join)) * thickness;
        float shaft = Mathf.Max(0,-dx-head);
        stream.transform.localScale = new Vector3(shaft/(cut-join),thickness,1);
        stream.transform.localRotation = Quaternion.Euler(0,0,Vector2.SignedAngle(new Vector2(dx,dy),aim));
        splash.transform.localRotation = stream.transform.localRotation;
        splash.transform.localScale = new Vector3(thickness,thickness,1);
        splash.transform.localPosition = start + stream.transform.localRotation * (Vector3.left * shaft * scale/unit);
    }

    private void OnDestroy()
    {
        foreach (var parts in frames.Values)
        {
            Destroy(parts.body);
            Destroy(parts.water);
            Destroy(parts.foam);
        }
    }
}
