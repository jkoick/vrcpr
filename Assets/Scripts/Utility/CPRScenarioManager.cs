using System.Collections;
using UnityEngine;
using UnityEngine.Events;

public class CPRScenarioManager : MonoBehaviour
{
    public static CPRScenarioManager Instance { get; private set; }

    public enum CPRState
    {
        None,
        ResponseCheck,
        // Breathing Phase Steps:
        Breathing_Unbutton,
        Breathing_HeadTilt,
        Breathing_Check,
        // Call Phase:
        CallForHelp,
        // Action Phase:
        Compressions,
        AED
    }

    [Header("Scenario State")]
    [SerializeField] private CPRState currentState = CPRState.None;
    public CPRState CurrentState => currentState;

    [Header("UI / Feedback")]
    public TMPro.TextMeshProUGUI instructionText;
    public AudioSource audioSource;

    [Header("Events")]
    public UnityEvent OnScenarioStart;           // Pose: Normal
    public UnityEvent OnResponseCheckComplete;   // Pose: Unbuttoned (Start of Breathing Phase)
    public UnityEvent OnShirtUnbuttoned;         // Pose: Head Tilted
    public UnityEvent OnHeadTilted;              // Pose: Mouth Open / Listen
    public UnityEvent OnBreathingCheckComplete;  // Pose: Head Tilted (End of Listen)
    public UnityEvent OnCallForHelpComplete;     // Pose: Head Tilted (Ready for Compressions)
    public UnityEvent OnCompressionsComplete;
    public UnityEvent OnScenarioComplete;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
        }
        else
        {
            Instance = this;
        }
    }

    [Header("Scenario Settings")]
    public string scenarioType = "kpr"; // "kpr" (CPR) or "aed"

    [Header("Interactable Props")]
    public System.Collections.Generic.List<UnityEngine.XR.Interaction.Toolkit.Interactables.XRBaseInteractable> shoulderProps; 
    public System.Collections.Generic.List<UnityEngine.XR.Interaction.Toolkit.Interactables.XRBaseInteractable> callForHelpProps;
    public System.Collections.Generic.List<UnityEngine.XR.Interaction.Toolkit.Interactables.XRBaseInteractable> aedCaseProps; // NEW: The closed case
    public System.Collections.Generic.List<UnityEngine.XR.Interaction.Toolkit.Interactables.XRBaseInteractable> aedPadProps;  // NEW: The pads

    // Dynamic Registration
    public void RegisterVictim(VictimReferences refs)
    {
        Debug.Log("CPRScenarioManager: Registering new Victim References...");
        this.shoulderProps = refs.shoulderProps;
        this.callForHelpProps = refs.callForHelpProps;
        this.aedCaseProps = refs.aedCaseProps;
        this.aedPadProps = refs.aedPadProps;
        
        // Re-Apply Visibility Logic (Hide AED if mode is kpr)
        UpdateAEDVisibility(scenarioType == "aed");
        
        UpdatePropInteractivity(); // Refresh state immediately
    }

    private void Start()
    {
        UpdatePropInteractivity();
    }

    public void SetScenarioType(string type)
    {
        scenarioType = type.ToLower();
        Debug.Log($"CPRScenarioManager: Type set to {scenarioType}");
    }

    public void StartScenario()
    {
        // BOTH modes now start from the beginning
        currentState = CPRState.ResponseCheck;
        
        // Strict Sequence: Shout FIRST
        hasShouted = false; 
        hasShaken = false;
        aedOpened = false;

        UpdateInstruction("Step 1: Check for response. Shout at the victim!");
        UpdatePropInteractivity(); 
        OnScenarioStart?.Invoke();
        Debug.Log($"CPR Scenario Started ({scenarioType}): Response Check (Waiting for Shout)");

        // Visibility Check
        UpdateAEDVisibility(scenarioType == "aed");
    }

    private void UpdateAEDVisibility(bool visible)
    {
        if (aedCaseProps != null)
        {
            foreach (var prop in aedCaseProps)
            {
                if (prop != null) 
                {
                    prop.gameObject.SetActive(visible);
                    
                    // ALSO: Helper to disable/enable the entire AED Prop Parent
                    // Use GetComponentsInParent(true) to ensure we find it even if it was disabled previously!
                    var controllers = prop.GetComponentsInParent<AEDDeviceController>(true);
                    if (controllers != null && controllers.Length > 0)
                    {
                        var controller = controllers[0];
                        if (controller != null)
                        {
                            controller.gameObject.SetActive(visible);
                        }
                    }
                }
            }
        }
        // Pads are usually managed by the controller, but ensuring they are hidden doesn't hurt
        if (aedPadProps != null)
        {
            foreach (var prop in aedPadProps)
            {
                if (prop != null) prop.gameObject.SetActive(visible);
            }
        }
    }

    // ...

    // Step 5 -> Step 6 (Branching Point)
    public void CompleteCallForHelp()
    {
        if (currentState != CPRState.CallForHelp) return;

        // BRANCHING LOGIC
        if (scenarioType == "aed")
        {
            // Flow: Call -> AED -> Compressions
            currentState = CPRState.AED;
            aedOpened = false; // Reset
            UpdateInstruction("Step 6: AED Arrived. Open the case!");
            UpdatePropInteractivity(); 
            Debug.Log("Call For Help Complete -> AED Mode (Go to AED)");
        }
        else
        {
            // Flow: Call -> Compressions (Skip AED)
            currentState = CPRState.Compressions;
            UpdateInstruction("Step 6: Ambulance Called. Start CPR! 30 Chest Compressions.");
            UpdatePropInteractivity();
            // Trigger compressions event if needed
            Debug.Log("Call For Help Complete -> CPR Mode (Skip AED)");
        }
    }

    private void UpdatePropInteractivity()
    {
        void SetInteractables(System.Collections.Generic.List<UnityEngine.XR.Interaction.Toolkit.Interactables.XRBaseInteractable> list, bool state)
        {
            if (list == null) return;
            foreach (var item in list) if (item != null) item.enabled = state;
        }

        // Reset All
        SetInteractables(shoulderProps, false);
        SetInteractables(callForHelpProps, false);
        SetInteractables(aedCaseProps, false);
        SetInteractables(aedPadProps, false);

        // Enable based on state
        if (currentState == CPRState.CallForHelp)
        {
            SetInteractables(callForHelpProps, true);
        }
        else if (currentState == CPRState.AED)
        {
            if (!aedOpened) 
            {
                 SetInteractables(aedCaseProps, true); // Step 6a: Open Case
            }
            else 
            {
                 SetInteractables(aedPadProps, true); // Step 6b: Pads
            }
        }
        else if (currentState == CPRState.ResponseCheck)
        {
            // Only enable shoulders if we have shouted!
            if (hasShouted) 
            {
                SetInteractables(shoulderProps, true);
            }
        }
    }

    // Step 1 -> Step 2 (Unbutton)
    private bool hasShaken = false;
    private bool hasShouted = false;

    public void RegisterShout()
    {
        if (currentState != CPRState.ResponseCheck) return;
        if (hasShouted) return; // Already Done
        
        hasShouted = true;
        Debug.Log("Shout Detected! Unlocking Shoulders...");
        
        UpdateInstruction("No response? Shake the victim's shoulders!");
        UpdatePropInteractivity(); // This unlocks the shoulders
    }

    // Called by Shake interaction (which is unlocked by RegisterShout)
    public void CompleteResponseCheck()
    {
        if (currentState != CPRState.ResponseCheck) return;
        
        // Since shoulders are locked, we can assume if this is called, Shake is valid.
        hasShaken = true;
        Debug.Log("Shake Detected!");
        
        // Move to next step
        currentState = CPRState.Breathing_Unbutton;
        UpdateInstruction("Step 2: Unbutton the shirt to expose the chest.");
        OnResponseCheckComplete?.Invoke(); 
        UpdatePropInteractivity(); // Locks shoulders again
        Debug.Log("Response Check Complete -> Breathing (Unbutton)");
    }

    // Step 2 -> Step 3 (Tilt Head)
    public void CompleteUnbuttoning()
    {
        if (currentState != CPRState.Breathing_Unbutton) return;

        currentState = CPRState.Breathing_HeadTilt;
        UpdateInstruction("Step 3: Open Airway. Tilt the head back.");
        OnShirtUnbuttoned?.Invoke(); // Trigger Pose: Head Tilted (Unlocked+Tilted)
        Debug.Log("Unbutton Complete -> Breathing (Head Tilt)");
    }

    // Step 3 -> Step 4 (Check Breathing)
    public void CompleteHeadTilt()
    {
        if (currentState != CPRState.Breathing_HeadTilt) return;

        currentState = CPRState.Breathing_Check;
        UpdateInstruction("Step 4: Check Breathing. Look, listen, and feel for 10 seconds.");
        OnHeadTilted?.Invoke(); // Trigger Pose: Open Mouth / Listen
        Debug.Log("Head Tilt Complete -> Breathing (Check)");
    }

    // Step 4 -> Step 5 (Call Ambulance)
    public void CompleteBreathingCheck()
    {
        if (currentState != CPRState.Breathing_Check) return;

        currentState = CPRState.CallForHelp;
        UpdateInstruction("Step 5: Call 112/Ambulance! State location and situation.");
        OnBreathingCheckComplete?.Invoke(); // Trigger Pose: Head Tilted (Done Listening)
        UpdatePropInteractivity();
        Debug.Log("Breathing Check Complete -> Call For Help");
    }

    // Step 5 -> Step 6 (Compressions/AED)
    // Step 5 -> Step 6 (AED)
    private bool aedOpened = false; // Internal flag for AED sub-step



    public void RegisterAEDOpened()
    {
        if (currentState != CPRState.AED) return;
        if (aedOpened) return; // Already done

        aedOpened = true; 
        UpdateInstruction("Step 6b: Case Opened. Take pads and apply to chest.");
        UpdatePropInteractivity(); // Unlocks Pads (via aedPadProps)
        Debug.Log("AED Case Opened -> Enable Pads");
    }

    // Step 7 (Compressions)
    public void CompleteCompressions()
    {
        if (currentState != CPRState.Compressions) return;
        
        // Scenario End or Loop
        CompleteScenario();
    }

    private int padsPlaced = 0;

    public void RegisterPadPlacement()
    {
        padsPlaced++;
        Debug.Log($"Pads Placed: {padsPlaced}/2");
        
        if (padsPlaced >= 2)
        {
            // Lock pads? Or keep them (they disappear anyway via their own script)
            UpdateInstruction("AED Pads Placed. Analyzing heart rhythm...");
            Invoke(nameof(OnAEDAnalysisComplete), 2.0f);
        }
    }

    private void OnAEDAnalysisComplete()
    {
        UpdateInstruction("Shock advised. Stand clear! Delivering Shock...");
        Invoke(nameof(StartCompressions), 3.0f);
    }

    private void StartCompressions()
    {
        currentState = CPRState.Compressions;
        UpdateInstruction("Step 7: Shock Delivered. Start CPR! 30 Chest Compressions.");
        
        // Optional event if needed: OnAEDComplete?.Invoke(); 
        UpdatePropInteractivity(); // Locks AED
        Debug.Log("AED Complete -> Compressions");
    }

    public void CompleteScenario()
    {
        currentState = CPRState.None;
        UpdateInstruction("Scenario Complete. well done!");
        OnScenarioComplete?.Invoke();
        Debug.Log("Scenario Complete");
    }

    public void UpdateInstruction(string text)
    {
        if (instructionText != null)
        {
            instructionText.text = text;
        }
    }
}
