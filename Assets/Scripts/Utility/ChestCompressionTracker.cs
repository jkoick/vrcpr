using UnityEngine;
using UnityEngine.Events;

public class ChestCompressionTracker : MonoBehaviour
{
    [Header("Settings")]
    [Tooltip("If true, any collider interacting with this trigger counts as CPR. If false, uses Tag/Layer settings.")]
    public bool acceptAnyCollider = true;

    [Tooltip("Layer or Tag to detect as 'Hands' (Optional if AcceptAny is true)")]
    public string handTag = ""; 
    public LayerMask handLayer; 
    
    [Tooltip("Time in seconds required to count as CPR")]
    public float requiredTime = 15.0f;

    [Header("State")]
    public float currentTime = 0f;
    public bool isCompressing = false;
    private bool eventFired = false;

    [Header("Events")]
    public UnityEvent OnCPRCompleted;

    private void FixedUpdate()
    {
        if (isCompressing)
        {
            currentTime += Time.fixedDeltaTime;
             // Debug.Log($"CPR Progress: {currentTime:F1}/{requiredTime}");

            if (currentTime >= requiredTime && !eventFired)
            {
                CompleteCPR();
            }
        }
        
        // Reset compression state for next frame (Collision stay refreshes it)
        isCompressing = false;
    }

    // Using OnTriggerStay to detect continuous presence
    private void OnTriggerStay(Collider other)
    {
        if (!IsValidInteraction(other.gameObject)) return;
        isCompressing = true;
    }
    
    // Fallback if generic collision is used instead of Trigger
    private void OnCollisionStay(Collision other)
    {
        if (!IsValidInteraction(other.gameObject)) return;
        isCompressing = true;
    }

    private bool IsValidInteraction(GameObject obj)
    {
        if (acceptAnyCollider) return true;
        
        // Filter by Tag
        if (!string.IsNullOrEmpty(handTag) && !obj.CompareTag(handTag)) return false;
        
        // Filter by Layer (0 is Default, -1 is Everything, check if bit match)
        // If LayerMask is not default (0), check it? 
        // Unity LayerMask defaults to 0 (Nothing? or Default layer?). 
        // Simplest: only check if handLayer.value > 0
        if (handLayer.value > 0 && ((1 << obj.layer) & handLayer.value) == 0) return false;

        return true;
    }

    private void CompleteCPR()
    {
        Debug.Log("ChestCompressionTracker: Required CPR Time Met!");
        eventFired = true;
        
        if (TestSessionLogger.Instance != null)
        {
            TestSessionLogger.Instance.LogAction("CPR_Performed");
        }
        
        OnCPRCompleted?.Invoke();
    }

    public void ResetTracker()
    {
        currentTime = 0f;
        eventFired = false;
        isCompressing = false;
    }
}
