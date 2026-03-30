using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;

public class CPRInteractable : MonoBehaviour
{
    private string GetTrans(string key)
    {
        if (LocalizationManager.Instance != null)
            return LocalizationManager.Instance.GetTranslation(key);
        return key;
    }

    public enum InteractionType
    {
        ShoulderShake,
        BreathingCheck,
        CallForHelp,
        UnbuttonShirt,
        HeadTilt,
        OpenAED
    }

    [Tooltip("Type of check this object performs")]
    public InteractionType interactionType;

    [Tooltip("Reference to the XR Grab or Simple Interactable component")]
    public UnityEngine.XR.Interaction.Toolkit.Interactables.XRBaseInteractable interactable;

    [Header("Interaction Settings")]
    public float shakeDuration = 1.0f; // Seconds to hold/shake
    public bool interactOnHover = true; // NEW: Allow touch to trigger interactions

    private Coroutine shakeCoroutine;

    private void OnEnable()
    {
        if (interactable == null)
            interactable = GetComponent<UnityEngine.XR.Interaction.Toolkit.Interactables.XRBaseInteractable>();

        if (interactable != null)
        {
            interactable.selectEntered.AddListener(OnSelectEntered);
            interactable.selectExited.AddListener(OnSelectExited);
            
            // Add Hover Listeners
            interactable.hoverEntered.AddListener(OnHoverEntered);
            interactable.hoverExited.AddListener(OnHoverExited);
        }
    }

    private void OnDisable()
    {
        if (interactable != null)
        {
            interactable.selectEntered.RemoveListener(OnSelectEntered);
            interactable.selectExited.RemoveListener(OnSelectExited);
            
            interactable.hoverEntered.RemoveListener(OnHoverEntered);
            interactable.hoverExited.RemoveListener(OnHoverExited);
        }
    }

    // --- Hover Handlers (Triggered by Touch) ---
    private void OnHoverEntered(HoverEnterEventArgs args)
    {
        if (!interactOnHover) return; // Ignore if option disabled

        // Ignore Ray Interactors (only allow Direct/Poke/Grab)
        if (args.interactorObject is UnityEngine.XR.Interaction.Toolkit.Interactors.XRRayInteractor) return;
        
        // Reuse logic (pass null args or refactor logic to SharedInteraction)
        ProcessInteraction("Hover");
    }

    private void OnHoverExited(HoverExitEventArgs args)
    {
        if (!interactOnHover) return;
        
        // Ignore Ray Interactors
        if (args.interactorObject is UnityEngine.XR.Interaction.Toolkit.Interactors.XRRayInteractor) return;
        
        if (interactionType == InteractionType.ShoulderShake)
        {
             CancelShake();
        }
    }

    // --- Select Handlers (Triggered by Grab) ---
    private void OnSelectEntered(SelectEnterEventArgs args)
    {
        ProcessInteraction("Select");
    }

    private void OnSelectExited(SelectExitEventArgs args)
    {
         if (interactionType == InteractionType.ShoulderShake)
         {
             CancelShake();
         }
    }

    // --- Shared Logic ---
    private void ProcessInteraction(string source)
    {
        // If test session ended, ignore all interactions
        if (CPRScenarioManager.Instance != null && CPRScenarioManager.Instance.IsSessionEnded) return;

        // For Shake: require holding for some time
        if (interactionType == InteractionType.ShoulderShake)
        {
            Debug.Log($"Shoulder Interacted ({source})... Hold to check response.");
            if(shakeCoroutine != null) StopCoroutine(shakeCoroutine);
            shakeCoroutine = StartCoroutine(ShakeTimerRoutine());
        }
        else if (interactionType == InteractionType.CallForHelp)
        {
            Debug.Log($"Help Called ({source})!");
            CPRScenarioManager.Instance.CompleteCallForHelp();
        }
        else if (interactionType == InteractionType.UnbuttonShirt)
        {
            Debug.Log($"Shirt Unbuttoned ({source})!");
            CPRScenarioManager.Instance.CompleteUnbuttoning();
        }
        else if (interactionType == InteractionType.HeadTilt)
        {
            Debug.Log($"Head Tilted ({source})!");
            CPRScenarioManager.Instance.CompleteHeadTilt();
        }
        else if (interactionType == InteractionType.OpenAED)
        {
            Debug.Log($"AED Opening ({source})!");
            Debug.Log($"AED Opening ({source})!");
            // Try to find local controller OR parent controller
            AEDDeviceController controller = GetComponentInParent<AEDDeviceController>();
            if (controller != null) controller.OpenCase();
            else Debug.LogWarning("CPRInteractable: OpenAED type set but no AEDDeviceController found on this object!");
        }
    }

    private void CancelShake()
    {
        if (shakeCoroutine != null)
        {
            StopCoroutine(shakeCoroutine);
            shakeCoroutine = null;
            Debug.Log("Shoulder Released too early.");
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
            if (CPRScenarioManager.Instance == null) return;
            // Allow proximity check in the correct state (training) OR always in test mode
            bool canCheck = CPRScenarioManager.Instance.isTestMode ||
                            CPRScenarioManager.Instance.CurrentState == CPRScenarioManager.CPRState.Breathing_Check;
            if (canCheck)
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
                string checkingText = GetTrans("instr_checking_breathing");
                CPRScenarioManager.Instance.UpdateInstruction($"{checkingText} {remaining:F1}s");
            }
        }
        else
        {
            // Reset if moved away? Or decay? Resetting is stricter/safer.
            if (currentBreathingTime > 0)
            {
                CPRScenarioManager.Instance.UpdateInstruction(GetTrans("instr_step4_check"));
            }
            currentBreathingTime = 0f;
        }
    }

    // Removed OnHoverEntered for breathing as we use Proximity now


}
