using UnityEngine;
using UnityEngine.Rendering;



public class WindowBehaviour : MonoBehaviour
{
    [SerializeField] private bool onFire;
    [SerializeField] private float timeOnFire;
    [SerializeField] public bool isPet;
    [SerializeField] private bool isHuman;

    [SerializeField] private float maxTimeOnFire = 10.0f;
    [SerializeField] private float timeToFireIntensityChange = 5.0f;  
    [SerializeField] private float humanJumps = 9.0f;  

    [SerializeField] private Sprite vfxSmallFire = null;
    [SerializeField] private Sprite vfxMediumFire = null;
    [SerializeField] private Sprite vfxBigFire = null;


    private bool intensityLevelUp = false;
    private bool isBurnt = false; 
    private bool hasJumped = false;
    private SpriteRenderer sr = null; 
    public Collider2D targetCollider;
    
    public NPCBehaviour currentNPC;

    // Dimensions in world units, relative to the interaction anchor at the sill.
    [SerializeField] private Vector2 openingOffset;
    [SerializeField] private Vector2 openingSize;
    [SerializeField] private bool arched;
    private static Sprite archMask, rectangularMask;
    public float SillY => openingSize.x > 0 ? Sill.y : targetCollider.bounds.min.y;
    private Vector3 Sill => transform.position + (Vector3)openingOffset;

    private static Sprite Opening(bool arch)
    {
        var cached = arch ? archMask : rectangularMask;
        if (cached) return cached;
        var tex = new Texture2D(32, 64, TextureFormat.RGBA32, false);
        tex.filterMode = FilterMode.Point;
        for (int y = 0; y < 64; y++)
            for (int x = 0; x < 32; x++)
            {
                var delta = new Vector2(x - 15.5f, y - 47.5f);
                tex.SetPixel(x, y, arch && y >= 48 && delta.sqrMagnitude > 256 ? Color.clear : Color.white);
            }
        tex.Apply();
        var sprite = Sprite.Create(tex, new Rect(0, 0, 32, 64), new Vector2(.5f, 0), 32, 0, SpriteMeshType.FullRect);
        if (arch) archMask = sprite;
        else rectangularMask = sprite;
        return sprite;
    }

    void Start()
    {
        targetCollider = GetComponent<BoxCollider2D>();
        var source = GetComponent<SpriteRenderer>();
        var fire = new GameObject("Fire");
        fire.transform.SetParent(transform, false);
        sr = fire.AddComponent<SpriteRenderer>();
        sr.color = source.color;
        sr.sortingLayerID = source.sortingLayerID;
        sr.sortingOrder = source.sortingOrder;
        sr.sharedMaterial = source.sharedMaterial;
        if (openingSize.x <= 0) return;
        var mask = new GameObject("Window opening").AddComponent<SpriteMask>();
        mask.sprite = Opening(arched);
        mask.transform.position = Sill;
        mask.transform.localScale = new Vector3(openingSize.x, openingSize.y / 2, 1);
        mask.transform.SetParent(transform, true);
        sr.maskInteraction = SpriteMaskInteraction.VisibleInsideMask;
    }

    void Align()
    {
        if (openingSize.x > 0 && sr.sprite)
        {
            float fraction = sr.sprite == vfxSmallFire ? .65f : sr.sprite == vfxMediumFire ? .84f : 1.1f;
            sr.transform.localScale = new Vector3(1, openingSize.y * fraction / (sr.sprite.bounds.size.y * transform.lossyScale.y), 1);
        }
        var bottom = openingSize.x > 0 ? Sill : new Vector3(transform.position.x, targetCollider.bounds.min.y, transform.position.z);
        sr.transform.position = bottom + Vector3.up * (sr.transform.position.y - sr.bounds.min.y);
    }

    // Update is called once per frame
    void Update()
    {
        if( onFire && !HasBurntDown() )
        {
            timeOnFire += Time.deltaTime;

            if( timeOnFire >= humanJumps )
            {
                // human will jump
                if (currentNPC != null && !hasJumped)
                {
                    Debug.Log($"[WindowBehaviour] Triggering Jump for {currentNPC.name}");
                    NPCfalling falling = currentNPC.GetComponent<NPCfalling>();
                    if (falling != null)
                    {
                        falling.enabled = true;
                        falling.ForceJump();
                        
                        // Disable NPCBehaviour to stop it from interfering
                        currentNPC.enabled = false;
                        currentNPC.LeaveWindow();
                        hasJumped = true;
                    }
                    else
                    {
                        Debug.LogError($"[WindowBehaviour] NPCfalling component missing on {currentNPC.name}");
                    }
                }
                else if (currentNPC == null)
                {
                    // Debug.LogWarning("[WindowBehaviour] currentNPC is null, cannot jump");
                }
                // pet will die
            }
            else if(!intensityLevelUp && timeOnFire >= timeToFireIntensityChange)
            {
                intensityLevelUp = true;

                if ( sr && vfxMediumFire)
                {
                      sr.sprite = vfxMediumFire;
                      Align();
                      //float Xwidth = .75f / vfxMediumFire.bounds.size.x;
                      //float Ywidth = .75f / vfxMediumFire.bounds.size.y;
                      //sr.transform.localScale = new Vector3(Xwidth, Ywidth, 1);
                }     
            }
        }

    }

    public void StartFire()
    {
        onFire = true;
        timeOnFire = 0.0f;
        intensityLevelUp = false;
        hasJumped = false;

        if( sr && vfxSmallFire )
        {
            sr.sprite = vfxSmallFire;
            Align();
        }
    }

    public void ResetWindow()
    {
        onFire = false;

        if( sr )
        {
            sr.sprite = null;
        }
        
    }

    public Vector3 WaterImpact => Sill + Vector3.up * openingSize.y * .28f;

    public float AimDistance(Vector2 cursor)
    {
        Vector2 center = (Vector2)Sill + Vector2.up * openingSize.y * .5f;
        var delta = cursor - center;
        if (Mathf.Abs(delta.x) <= openingSize.x * .5f + .08f &&
            Mathf.Abs(delta.y) <= openingSize.y * .5f + .08f) return delta.sqrMagnitude;
        return targetCollider && targetCollider.OverlapPoint(cursor) ? 2 + delta.sqrMagnitude : float.PositiveInfinity;
    }

    public void SetBurntWindow()
    {
        if( sr && vfxBigFire && !isBurnt)
        {
            // Closed windows should no longer look like active fires.
            onFire = false;
            sr.sprite = Opening(arched);
            sr.color = new Color(.16f, .14f, .15f, .86f);
            sr.transform.position = Sill;
            sr.transform.localScale = new Vector3(openingSize.x / transform.lossyScale.x,
                openingSize.y / (2 * transform.lossyScale.y), 1);
            isBurnt = true;
            Debug.Log("Set burnt window");
        }
    }

   public bool IsOnFire()
    {
        return onFire;
    }

    public bool IsBurnt()
    {
        return isBurnt;
    }

    public bool HasBurntDown()
    {
        return (timeOnFire >= maxTimeOnFire);
    }

    public void OnTriggerEnter2D(Collider2D other)
    {

    }

    public void OnTriggerStay2D(Collider2D other)
    {

    }
    public void OnTriggerExit2D(Collider2D other)
    {

    }

    public void SetNPC(NPCBehaviour npc)
    {
        currentNPC = npc;
        if (npc && openingSize.x > 0 && npc.TryGetComponent<SpriteRenderer>(out var person))
        {
            person.maskInteraction = SpriteMaskInteraction.VisibleInsideMask;
            // Use the trimmed sprite mesh. Shorter residents stand on the sill too.
            float foot = float.PositiveInfinity;
            foreach (var vertex in person.sprite.vertices)
                foot = Mathf.Min(foot, person.transform.TransformPoint(vertex).y);
            float inset = npc.IsHuman() ? .09f : .02f;
            float rise = Mathf.Min(-inset - foot, openingSize.y - .04f - person.bounds.max.y);
            npc.transform.position = new Vector3(Sill.x, Sill.y + npc.transform.position.y + rise, Sill.z);
        }
    }

    public void ExtinguishFire(int amount)
    {
        if (!onFire || isBurnt || HasBurntDown()) return;

        // Reduce timeOnFire by 5 seconds per amount level
        timeOnFire -= amount * 5.0f;

        if (timeOnFire <= 0)
        {
            GameManager.Sound("SFX_FireOut");
            timeOnFire = 0;
            onFire = false;
            intensityLevelUp = false;
            hasJumped = false; // Reset jump flag
            
            if (sr)
            {
                sr.sprite = null; // Remove fire sprite
            }
        }
        else if (timeOnFire < timeToFireIntensityChange)
        {
            // Back to Small Fire
            intensityLevelUp = false;
            if (sr && vfxSmallFire)
            {
                sr.sprite = vfxSmallFire;
                Align();
            }
        }
    }
}
