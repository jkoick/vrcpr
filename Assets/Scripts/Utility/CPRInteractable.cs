using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;

public class CPRInteractable : MonoBehaviour
{
    public enum InteractionType
    {
        ShoulderShake,
        BreathingCheck,
        CallForHelp
    }

    [Tooltip("Type of check this object performs")]
    public InteractionType interactionType;

    [Tooltip("Reference to the XR Grab or Simple Interactable component")]
    public UnityEngine.XR.Interaction.Toolkit.Interactables.XRBaseInteractable interactable;

    [Header("Settings")]
    public float shakeDuration = 1.0f; // Seconds to hold/shake
    private Coroutine shakeCoroutine;

    private void OnEnable()
    {
        if (interactable == null)
            interactable = GetComponent<UnityEngine.XR.Interaction.Toolkit.Interactables.XRBaseInteractable>();

        if (interactable != null)
        {
            interactable.selectEntered.AddListener(OnSelectEntered);
            interactable.selectExited.AddListener(OnSelectExited);
        }
    }

    private void OnDisable()
    {
        if (interactable != null)
        {
            interactable.selectEntered.RemoveListener(OnSelectEntered);
            interactable.selectExited.RemoveListener(OnSelectExited);
        }
    }

    private void OnSelectEntered(SelectEnterEventArgs args)
    {
        // For Shake: require holding for some time
        if (interactionType == InteractionType.ShoulderShake)
        {
            Debug.Log("Shoulder Grabbed... Hold to check response.");
            if(shakeCoroutine != null) StopCoroutine(shakeCoroutine);
            shakeCoroutine = StartCoroutine(ShakeTimerRoutine());
        }
        else if (interactionType == InteractionType.CallForHelp)
        {
            Debug.Log("Help Called!");
            CPRScenarioManager.Instance.CompleteCallForHelp();
        }
    }

    private void OnSelectExited(SelectExitEventArgs args)
    {
        if (interactionType == InteractionType.ShoulderShake)
        {
            if (shakeCoroutine != null)
            {
                StopCoroutine(shakeCoroutine);
                shakeCoroutine = null;
                Debug.Log("Shoulder Released too early.");
            }
        }
    }
    
    private System.Collections.IEnumerator ShakeTimerRoutine()
    {
        yield return new WaitForSeconds(shakeDuration);
        Debug.Log("Shoulder Shaken (Timed Check Complete)!");
        CPRScenarioManager.Instance.CompleteResponseCheck();
        shakeCoroutine = null;
    }

    [Header("Breathing Settings")]
    public float breathingCheckDistance = 0.3f; // 30cm
    public float breathingCheckDuration = 3.0f;
    private float currentBreathingTime = 0f;

    private void Update()
    {
        if (interactionType == InteractionType.BreathingCheck)
        {
            // Only check if we are in the correct scenario state
            if (CPRScenarioManager.Instance && CPRScenarioManager.Instance.CurrentState == CPRScenarioManager.CPRState.BreathingCheck)
            {
                CheckHeadsetProximity();
            }
        }
    }

    private void CheckHeadsetProximity()
    {
        if (Camera.main == null) return;

        float distance = Vector3.Distance(transform.position, Camera.main.transform.position);
        
        if (distance <= breathingCheckDistance)
        {
            currentBreathingTime += Time.deltaTime;
            // Optional: Provide continuous feedback (e.g. heartbeat sound or visual indicator)
            
            if (currentBreathingTime >= breathingCheckDuration)
            {
                Debug.Log("Breathing Check Limit Reached!");
                CPRScenarioManager.Instance.CompleteBreathingCheck();
                currentBreathingTime = 0; // Reset
                enabled = false; // Disable to prevent repeated calls
            }
            else
            {
                // Show countdown
                float remaining = breathingCheckDuration - currentBreathingTime;
                CPRScenarioManager.Instance.UpdateInstruction($"Checking Breathing... {remaining:F1}s");
            }
        }
        else
        {
            // Reset if moved away? Or decay? Resetting is stricter/safer.
            if (currentBreathingTime > 0)
            {
                CPRScenarioManager.Instance.UpdateInstruction("Step 3: Check breathing. Listen and feel for air, watch for chest movement.");
            }
            currentBreathingTime = 0f;
        }
    }

    // Removed OnHoverEntered for breathing as we use Proximity now


}
