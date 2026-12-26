using UnityEngine;
using System.Collections;

public class NPCfalling : MonoBehaviour
{
    [Header("Jump Settings")]
    public float horizontalJumpSpeed = 2f;
    public float verticalJumpSpeed = 4f;
    public float fallGravity = 2f;

    [Header("Ground Check")]
    public LayerMask groundLayer;
    public float groundCheckDistance = 0.04f;

    private Rigidbody2D rb;
    private CapsuleCollider2D col;

    private bool isJumping = false;
    private bool hasLanded = false;

    private void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        col = GetComponent<CapsuleCollider2D>();

        rb.freezeRotation = true;  // ★ 不旋轉（最重要）
        rb.gravityScale = 0;       // 平常不掉
    }

    public void ForceJump()
    {
        if (!isJumping && !hasLanded)
        {
            StartCoroutine(JumpOffWindow());
        }
    }

    private IEnumerator JumpOffWindow()
    {
        isJumping = true;
        hasLanded = false;

        var sprite = GetComponent<SpriteRenderer>();
        Evacuation.FitContact(col, sprite);
        int direction = Evacuation.LaunchDirection(rb.position, .75f);
        rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
        rb.gravityScale = fallGravity;
        // A slip has no upward impulse. Keep a little outward motion off the sill.
        rb.linearVelocity = new Vector2(direction * horizontalJumpSpeed * .3f, 0f);

        RaycastHit2D hit;
        do
        {
            yield return new WaitForFixedUpdate();
            hit = Physics2D.Raycast(col.bounds.center, Vector2.down,
                col.bounds.extents.y + groundCheckDistance, groundLayer);
        } while (!hit.collider || rb.linearVelocity.y > 0.01f);
        hasLanded = true;
        isJumping = false;

        // Trigger Injured State
        NPCBehaviour npc = GetComponent<NPCBehaviour>();
        if (npc != null)
        {
            npc.SetInjured(hit.point.y);
        }
    }
}
