using UnityEngine;

public class SimpleMagicEffect : MonoBehaviour
{
    public float rotationSpeed = 180f;
    public float scaleSpeed = 2f;
    public float duration = 1.0f;

    private void Start()
    {
        // Destroy self after duration
        Destroy(gameObject, duration);
        
        // Optional: Start small and grow
        transform.localScale = Vector3.zero;
    }

    private void Update()
    {
        // Rotate
        transform.Rotate(0, 0, rotationSpeed * Time.deltaTime);

        // Scale up
        if (transform.localScale.x < 1.5f)
        {
            transform.localScale += Vector3.one * scaleSpeed * Time.deltaTime;
        }
    }
}
