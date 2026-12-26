using UnityEngine;

public class AmbulanceBehaviour : MonoBehaviour
{
    public float speed = 5f;
    public float destroyX = 15f; // X position to destroy ambulance (off-screen)

    void Update()
    {
        // Move to the right
        transform.Translate(Vector2.right * speed * Time.deltaTime);

        // Destroy if off-screen
        if (transform.position.x > destroyX)
        {
            Destroy(gameObject);
        }
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        // Check for NPCBehaviour component
        NPCBehaviour npc = other.GetComponent<NPCBehaviour>();
        
        // If it's an NPC and is marked as injured
        if (npc != null) npc.RescueByAmbulance();
    }
}
