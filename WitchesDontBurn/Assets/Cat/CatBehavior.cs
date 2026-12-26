using UnityEngine;
using System.Collections;

public class CatBehavior : MonoBehaviour
{
    [Header("Jump Settings")]
    public float horizontalJumpSpeed = 2f;
    public float verticalJumpSpeed = 4f;
    public float fallGravity = 2f;

    [Header("Walk Settings")]
    public float walkSpeed = 1.2f;     
    private SpriteRenderer visual;
    private float groundY;
    private float? launchHeight;

    [Header("Ground Check")]
    public LayerMask groundLayer;
    public float groundCheckDistance = 0.04f;

    private Rigidbody2D rb;
    private Animator anim;
    private CapsuleCollider2D col;

    private bool isJumping = false;
    private bool hasLanded = false;

    // -1 = 左走，1 = 右走
    private int walkDirection = -1;

    private void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        col = GetComponent<CapsuleCollider2D>();
        anim = GetComponent<Animator>();

        visual = GetComponent<SpriteRenderer>();
        rb.excludeLayers = ~LayerMask.GetMask("Ground", "Wall");
        rb.freezeRotation = true;
        rb.gravityScale = 0;
    }

    private void Update()
    {
        if (hasLanded && !isJumping)
            Evacuation.Walk(rb, visual, walkDirection, walkSpeed);
    }

    private void LateUpdate()
    {
        if (hasLanded) Evacuation.AlignFeet(visual, groundY);
    }

    private IEnumerator JumpOffWindow()
    {
        isJumping = true;
        anim.SetBool("catJump", true);
        anim.SetBool("catLand", false);
        anim.SetBool("catWalk", false);

        float feet = launchHeight ?? visual.bounds.min.y;
        float gravity = Mathf.Max(.01f, -Physics2D.gravity.y * fallGravity);
        var floor = Physics2D.Raycast(rb.position, Vector2.down, 30f, groundLayer);
        float drop = floor.collider ? Mathf.Max(0, feet - floor.point.y) : 8f;
        float flight = (verticalJumpSpeed + Mathf.Sqrt(verticalJumpSpeed * verticalJumpSpeed + 2 * gravity * drop)) / gravity;
        int direction = Evacuation.LaunchDirection(rb.position, flight * horizontalJumpSpeed);
        visual.flipX = direction > 0;
        yield return new WaitForSeconds(0.05f);

        Evacuation.AlignFeet(visual, feet);
        Evacuation.FitContact(col, visual);
        rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
        rb.gravityScale = fallGravity;
        rb.linearVelocity = new Vector2(direction * horizontalJumpSpeed, verticalJumpSpeed);

        RaycastHit2D hit;
        do
        {
            yield return new WaitForFixedUpdate();
            hit = Physics2D.Raycast(col.bounds.center, Vector2.down,
                col.bounds.extents.y + Mathf.Min(0.04f, groundCheckDistance), groundLayer);
        } while (!hit.collider || rb.linearVelocity.y > 0.01f);
        hasLanded = true;
        groundY = hit.point.y;
        walkDirection = Evacuation.Begin(rb, col, visual);
        visual.flipX = direction > 0;
        anim.SetBool("catJump", false);
        anim.SetBool("catLand", true);
        yield return new WaitForSeconds(0.25f);

        anim.SetBool("catLand", false);
        visual.flipX = walkDirection > 0;
        anim.SetBool("catWalk", true);

        isJumping = false;
    }

    public void JumpFromSill(float height)
    {
        launchHeight = height;
        Evacuation.AlignFeet(visual, height);
        JumpFromWindow();
    }

    public void JumpFromWindow()
    {
        if (!isJumping && !hasLanded) StartCoroutine(JumpOffWindow());
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (other.CompareTag("Window")) JumpFromWindow();
    }
}
