using UnityEngine;
using System.Collections;

public class AmbulanceMove : MonoBehaviour
{
    [Header("Movement Settings")]
    [Tooltip("Speed of the ambulance")]
    public float speed = 5f;
    
    [Header("Spawn Settings")]
    [Tooltip("X position where ambulance starts (left side)")]
    public float startX = -15f;
    [Tooltip("X position where ambulance ends (right side)")]
    public float endX = 15f;
    [Tooltip("Y position of the ambulance (ground level)")]
    public float groundY = 0f;
    
    [Header("NPC Detection")]
    [Tooltip("Distance to check for NPCs on ground")]
    public float npcDetectionDistance = 2f;
    [Tooltip("Layer mask for NPCs")]
    public LayerMask npcLayer;
    
    private Camera mainCamera;

    // private bool hasStarted = false; // Unused
    
    void Start()
    {
        mainCamera = Camera.main;
        
        var ground = GameObject.FindWithTag("ground");
        if (ground && ground.TryGetComponent<Collider2D>(out var floor))
            groundY = floor.bounds.max.y + GetComponent<SpriteRenderer>().bounds.extents.y;
        // Set initial position to left side
        Vector3 startPos = new Vector3(startX, groundY, 0f);
        
        // If camera exists, adjust start position relative to camera view
        if (mainCamera != null)
        {
            Vector3 cameraLeft = mainCamera.ViewportToWorldPoint(new Vector3(0f, 0.5f, mainCamera.nearClipPlane));
            startPos.x = cameraLeft.x - 2f; // Start slightly off-screen left
        }
        
        transform.position = startPos;
        
        // Start movement
        StartCoroutine(MoveAmbulance());
    }
    
    private IEnumerator MoveAmbulance()
    {
        Vector3 startPos = transform.position;
        Vector3 endPos;
        
        // Calculate end position
        if (mainCamera != null)
        {
            Vector3 cameraRight = mainCamera.ViewportToWorldPoint(new Vector3(1f, 0.5f, mainCamera.nearClipPlane));
            endPos = new Vector3(cameraRight.x + 2f, groundY, 0f); // End slightly off-screen right
        }
        else
        {
            endPos = new Vector3(endX, groundY, 0f);
        }
        
        float distance = Vector3.Distance(startPos, endPos);
        float duration = distance / speed;
        float elapsed = 0f;
        
        // Play ambulance sound
        AkSoundEngine.PostEvent("SFX_AMBULANCE", gameObject);
        
        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float t = elapsed / duration;
            
            // Move ambulance
            transform.position = Vector3.Lerp(startPos, endPos, t);
            
            // Check for NPCs on ground
            CheckForNPCs();
            
            yield return null;
        }
        
        // Destroy ambulance when it reaches the end
        Destroy(gameObject);
    }
    
    private void CheckForNPCs()
    {
        foreach (var hit in Physics2D.OverlapCircleAll(transform.position, npcDetectionDistance))
        {
            if (hit.TryGetComponent<NPCBehaviour>(out var npc))
                npc.RescueByAmbulance();
        }
    }

    void OnDrawGizmosSelected()
    {
        // Draw detection radius
        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(transform.position, npcDetectionDistance);
    }
}
