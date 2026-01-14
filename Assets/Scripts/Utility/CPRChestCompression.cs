using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;

public class CPRChestCompression : MonoBehaviour
{
    [Header("Settings")]
    public float requiredCompressionDepth = 0.05f; // 5cm
    public int targetCompressions = 30;
    
    [Header("Components")]
    public Transform compressionPlate; // The visual part that moves down
    public UnityEngine.XR.Interaction.Toolkit.Interactables.XRBaseInteractable interactable;

    private int compressionCount = 0;
    private Vector3 initialPos;
    private bool isCompressed = false;

    private void OnEnable()
    {
        if (interactable == null) interactable = GetComponent<UnityEngine.XR.Interaction.Toolkit.Interactables.XRBaseInteractable>();
        
        if (interactable != null)
        {
            interactable.activated.AddListener(OnActivated);
        }
    }

    private void OnDisable()
    {
        if (interactable != null)
        {
            interactable.activated.RemoveListener(OnActivated);
        }
    }

    private void OnActivated(ActivateEventArgs args)
    {
        OnActivate();
    }
    
    public void RegisterCompression()
    {
        // Called by some collision generic or physics event
        if (!isCompressed)
        {
            isCompressed = true;
            compressionCount++;
            Debug.Log($"Compression {compressionCount}/{targetCompressions}");
            
            // Feedback
            // SoundManager.Instance.PlayClick(); 

            if (compressionCount >= targetCompressions)
            {
                CPRScenarioManager.Instance.CompleteCompressions();
            }
            
            // Reset flag after delay
            Invoke(nameof(ResetCompression), 0.3f); 
        }
    }

    private void ResetCompression()
    {
        isCompressed = false;
    }
    
    // If using XR Simple Interactable, we can simulate compression on 'Activate' (Trigger press)
    public void OnActivate()
    {
        if (CPRScenarioManager.Instance.CurrentState == CPRScenarioManager.CPRState.Compressions)
        {
            RegisterCompression();
            
            // Visual feedback
            if (compressionPlate)
            {
                StopAllCoroutines();
                StartCoroutine(AnimateCompression());
            }
        }
    }

    private System.Collections.IEnumerator AnimateCompression()
    {
        float duration = 0.1f;
        Vector3 target = initialPos - new Vector3(0, requiredCompressionDepth, 0);
        
        float t = 0;
        while(t < 1)
        {
            t += Time.deltaTime / duration;
            compressionPlate.localPosition = Vector3.Lerp(initialPos, target, t);
            yield return null;
        }
        
        t = 0;
        while(t < 1)
        {
            t += Time.deltaTime / duration;
            compressionPlate.localPosition = Vector3.Lerp(target, initialPos, t);
            yield return null;
        }
    }
}
