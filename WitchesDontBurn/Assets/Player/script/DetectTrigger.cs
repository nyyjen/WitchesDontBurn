using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

public class DetectTrigger : MonoBehaviour
{

    private WitchBehavior witchBehavior;
    public bool inWindowRange = false;
    public bool inGroundRange = false;
    public GameObject npcOnWindow = null;
    void Awake()
    {
        // try to get WitchBehavior on this object, or parent
        witchBehavior = GetComponent<WitchBehavior>();
        if (witchBehavior == null)
            witchBehavior = GetComponentInParent<WitchBehavior>();
    }
    private void OnTriggerEnter2D(Collider2D other) 
    {
        // If the collider belongs to a child of the water prefab, use root to find the prefab root
        GameObject hitObject = other.gameObject;
        if (other.transform.root != null && other.transform.root != other.transform)
        {
            hitObject = other.transform.root.gameObject;
        }

        if (hitObject.CompareTag("Window"))
        {
            inWindowRange = true;
        }

        if (hitObject.CompareTag("ground"))
        {
            inGroundRange = true;
        }

        if (hitObject.CompareTag("NPC"))
        {
            npcOnWindow = hitObject;
        }

        if (!witchBehavior || !hitObject.activeInHierarchy) return;
        if (hitObject.CompareTag("BigWater") || hitObject.CompareTag("SmallWater"))
        {
            // Both parent and child can receive the same trigger before Destroy runs.
            hitObject.SetActive(false);
            if (hitObject.CompareTag("BigWater"))
            {
                witchBehavior.parameter.currentWater += 3;
                AkSoundEngine.PostEvent("SFX_PickupWater_Big", gameObject);
            }
            else if (hitObject.CompareTag("SmallWater"))
            {
                witchBehavior.parameter.currentWater += 1;
                AkSoundEngine.PostEvent("SFX_PickupWater_Small", gameObject);
            }

            if (witchBehavior.parameter.currentWater > witchBehavior.parameter.maxWaterCapacity)
            {
                witchBehavior.parameter.currentWater = witchBehavior.parameter.maxWaterCapacity;
            }
            Destroy(hitObject);
        }
    }
    void OnTriggerExit2D(Collider2D collision)
    {
        GameObject hitObject = collision.transform.root.gameObject;

        if (hitObject.CompareTag("Window"))
        {
            inWindowRange = false;
            npcOnWindow = null;
        }

        if (hitObject.CompareTag("ground"))
        {
            inGroundRange = false;
        }

        if (hitObject.CompareTag("NPC"))
        {
            npcOnWindow = null;
        }
    }
}