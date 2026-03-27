using System.Collections;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Filtering;
using System.Linq;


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
    private UnityEngine.UI.Image instructionPanelImage; // BGTextContainer background
    private static readonly Color PanelVisibleColor = new Color(0.1f, 0.1f, 0.1f, 0.6f);
    private string currentInstructionText; // Cache for late binding
    public AudioSource audioSource;
    public AudioClip stepCompleteSound;

    private void PlayStepCompleteSound()
    {
        if (stepCompleteSound != null && audioSource != null)
        {
            audioSource.PlayOneShot(stepCompleteSound);
        }
    }

    [Header("Active Victim")]
    private VictimReferences activeVictim;
    private System.Collections.Generic.List<VictimReferences.StepGuide> currentGuides;

    /* LEGACY EVENTS (Moved to VictimReferences) - Keeping for compilation but should be unused
    public UnityEvent OnScenarioStart; 
    public UnityEvent OnResponseCheckComplete;
    public UnityEvent OnShirtUnbuttoned;
    public UnityEvent OnHeadTilted;   
    public UnityEvent OnBreathingCheckComplete;
    public UnityEvent OnCallForHelpComplete;   
    public UnityEvent OnCompressionsComplete;
    public UnityEvent OnScenarioComplete;
    */
    // Replaced by: activeVictim.OnEvent...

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

        // Cache the BGTextContainer panel Image (direct parent of the instructions text)
        if (instructionText != null)
        {
            instructionPanelImage = instructionText.GetComponentInParent<UnityEngine.UI.Image>();
        }
        // Start hidden — scenario will show it when a step begins
        SetInstructionPanelVisible(false);
    }

    [Header("Scenario Settings")]
    public string scenarioType = "kpr"; // "kpr" (CPR) or "aed"
    public bool isTestMode = false; // "Training" vs "Test"

    [Header("Interactable Props")]
    public System.Collections.Generic.List<UnityEngine.XR.Interaction.Toolkit.Interactables.XRBaseInteractable> shoulderProps; 
    public System.Collections.Generic.List<UnityEngine.XR.Interaction.Toolkit.Interactables.XRBaseInteractable> callForHelpProps;
    public System.Collections.Generic.List<UnityEngine.XR.Interaction.Toolkit.Interactables.XRBaseInteractable> aedCaseProps; // NEW: The closed case
    public System.Collections.Generic.List<UnityEngine.XR.Interaction.Toolkit.Interactables.XRBaseInteractable> aedPadProps;  // NEW: The pads

    [Header("Interaction Settings")]
    [Tooltip("Minimum time (seconds) between state transitions to prevent accidental double-clicks.")]
    public float interactionCooldown = 2.0f;
    private float lastInteractionTime = 0f;
    private bool showingReport = false; // Flag to allow results display in Test Mode
    private bool sessionEnded = false;  // Locks all props after EndTestSession
    public bool IsSessionEnded => sessionEnded;

    [Header("Compression Display")]
    public UnityEngine.UI.RawImage compressionDisplay;
    private QuestScreenReceiver compressionReceiver;

    // Dynamic Registration
    public void RegisterVictim(VictimReferences refs)
    {
        Debug.Log("CPRScenarioManager: Registering new Victim References...");
        this.activeVictim = refs; // STORE REFERENCE
        this.currentGuides = refs.stepGuides; // Store Guides
        
        this.shoulderProps = refs.shoulderProps;
        this.callForHelpProps = refs.callForHelpProps;
        this.aedCaseProps = refs.aedCaseProps;
        this.aedCaseProps = refs.aedCaseProps;
        this.aedPadProps = refs.aedPadProps;

        // DEBUG: PARITY CHECK
        string logMsg = $"[Victim Parity Check] Type: {scenarioType}\n";
        logMsg += $" - InstructionText: {(refs.instructionText != null ? "FOUND" : "MISSING")}\n";
        logMsg += $" - CompressionDisplay: {(refs.compressionDisplay != null ? "FOUND" : "MISSING")}\n";
        logMsg += $" - AED Case Props: {(refs.aedCaseProps != null ? refs.aedCaseProps.Count : 0)}\n";
        logMsg += $" - AED Pad Props: {(refs.aedPadProps != null ? refs.aedPadProps.Count : 0)}\n";
        logMsg += $" - Shoulder Props: {(refs.shoulderProps != null ? refs.shoulderProps.Count : 0)}\n";
        logMsg += $" - Call Props: {(refs.callForHelpProps != null ? refs.callForHelpProps.Count : 0)}";
        Debug.Log(logMsg);
        
        // Link Compression Display
        // OLD: Taken from Victim. NEW: Static in scene.
        // Only overwrite if the victim specifically HAS one (unlikely now) AND we don't have one?
        // Or strictly ignore victim's UI refs? 
        // User says "Taken instruction panel out... in scene". 
        // We will assumes Inspector Assignments are primary.
        
        if (this.compressionDisplay == null && refs.compressionDisplay != null)
        {
             // Fallback for backward compatibility or if user didn't assign static one
             this.compressionDisplay = refs.compressionDisplay;
             Debug.Log("CPRScenarioManager: Linked Compression Display from Victim (Fallback).");
        }

        // Initialize Receiver if needed (from Static or Fallback)
        if (this.compressionReceiver == null && this.compressionDisplay != null)
        {
            this.compressionReceiver = this.compressionDisplay.GetComponentInChildren<QuestScreenReceiver>(true);
            if (this.compressionReceiver == null) this.compressionReceiver = this.compressionDisplay.GetComponentInParent<QuestScreenReceiver>(true);
            
            // Set IP if available
            if (this.compressionReceiver != null && SceneControl.Instance != null)
            {
                this.compressionReceiver.SetServerUrl(SceneControl.Instance.ServerIP);
            }
        
            // Ensure hidden initially
            SetCompressionDisplayState(false);
        }

        // Link Instruction Text
        if (refs.instructionText != null)
        {
            this.instructionText = refs.instructionText;
            // Re-cache the panel image from this new victim's BGTextContainer
            instructionPanelImage = this.instructionText.GetComponentInParent<UnityEngine.UI.Image>();
        }

        // Panel should start hidden when menu is open or before a scenario step begins
        bool menuIsOpen = SceneControl.Instance != null && SceneControl.Instance.IsMenuOpen;
        SetInstructionPanelVisible(!menuIsOpen);

        // Restore cached instruction text if returning to an active scenario
        if (this.instructionText != null && !string.IsNullOrEmpty(currentInstructionText))
        {
             this.instructionText.text = currentInstructionText;
        }
        
        // Force Visibility Update
        SetCompressionDisplayState(false); 
        
        /* REMOVED: Old Logic overriding logic
        if (refs.compressionDisplay != null) { ... }
        if (refs.instructionText != null) { ... }
        */

        // Force Close AEDs to ensure clean state
        if (aedCaseProps != null)
        {
            foreach (var prop in aedCaseProps)
            {
                 if (prop != null)
                 {
                     var controller = prop.GetComponentInParent<AEDDeviceController>();
                     if (controller != null) controller.ForceClose();
                 }
            }
        }

        // Re-Apply Visibility Logic (Hide AED if mode is kpr)
        bool showAed = (scenarioType == "aed");
        Debug.Log($"CPRScenarioManager: RegisterVictim handling AED visibility. Type={scenarioType}, Show={showAed}");
        UpdateAEDVisibility(showAed);
        
        // Apply Interaction Filters (Collision Only)
        EnforceCollisionOnly(shoulderProps);
        // EnforceCollisionOnly(callForHelpProps); // Let user distance-grab phone with ray
        EnforceCollisionOnly(aedCaseProps);
        EnforceCollisionOnly(aedPadProps);

        UpdatePropInteractivity(); // Refresh state immediately
        UpdateVisualGuides(); // Initialize Guides
    }

    private void UpdateVisualGuides()
    {
        if (currentGuides == null) return;
        
        // Show guides ONLY in Training (VR) mode
        // isTestMode = AR/Assessment -> NO Guides
        // !isTestMode = Training/VR -> SHOW Guides
        bool showGuides = !isTestMode;

        foreach (var guide in currentGuides)
        {
            if (guide.guideObject != null)
            {
                bool isActive = showGuides && (guide.state == currentState);
                
                // SPECIAL RULE: ResponseCheck guides (Shoulder Shake) only show AFTER Shout
                if (guide.state == CPRState.ResponseCheck && !HasShouted)
                {
                    isActive = false;
                }

                guide.guideObject.SetActive(isActive);
            }
        }
    }

    private void SetCompressionDisplayState(bool active)
    {
        // 1. Manage Display Visibility via Alpha (Keep GameObject Active for WebSocket)
        if (compressionDisplay != null)
        {
            // Ensure GameObject is active so Update loops run
            compressionDisplay.gameObject.SetActive(true);
            
            // Toggle Alpha
            Color c = compressionDisplay.color;
            c.a = active ? 1f : 0f;
            compressionDisplay.color = c;
        }
        
        // 2. Manage Instructions
        // Text should be HIDDEN only if:
        // A) We are requesting Active display (Alpha 1)
        // B) AND the display actually exists
        // Otherwise, Text should be VISIBLE.
        
        bool shouldHideText = active && (compressionDisplay != null);
        
        if (instructionText != null)
        {
            SetInstructionPanelVisible(!shouldHideText);
        }
    }

    private void Start()
    {
        UpdatePropInteractivity();
    }


    // Controls both text visibility and the panel background alpha
    public void SetInstructionPanelVisible(bool visible)
    {
        if (instructionText != null)
            instructionText.gameObject.SetActive(visible);
        
        if (instructionPanelImage != null)
        {
            Color c = PanelVisibleColor;
            c.a = visible ? PanelVisibleColor.a : 0f;
            instructionPanelImage.color = c;
        }
    }

    // Called by MenuToggle on menu close to re-evaluate panel visibility correctly
    public void RestoreInstructionState()
    {
        // Never show in test mode (unless we are showing the final report)
        if (isTestMode && !showingReport)
        {
            SetInstructionPanelVisible(false);
            return;
        }

        // If showing the report, always display the panel (bypass state checks)
        if (showingReport)
        {
            SetInstructionPanelVisible(true);
            return;
        }

        // Don't show if scenario not started yet, or during compression phase
        bool compressionActive = compressionDisplay != null && compressionDisplay.color.a > 0.5f;
        if (currentState == CPRState.None || compressionActive)
        {
            SetInstructionPanelVisible(false);
            return;
        }

        // Show panel only if there's actual instruction text
        bool hasText = !string.IsNullOrEmpty(currentInstructionText);
        SetInstructionPanelVisible(hasText);
    }

    public void SetScenarioType(string type)
    {
        scenarioType = type.ToLower();
        Debug.Log($"CPRScenarioManager: SetScenarioType called. Old={scenarioType}, New={type}");
        scenarioType = type.ToLower();
    }

    public void StartScenario()
    {
        Debug.Log($"CPRScenarioManager: StartScenario Called. Type={scenarioType}");
        // BOTH modes now start from the beginning
        currentState = CPRState.ResponseCheck;
        showingReport = false; // Reset report flag
        sessionEnded = false;  // Allow interactions again
        
        // Reset UI (Default off, overridden below if Test Mode)
        SetCompressionDisplayState(false); 
        
        // Strict Sequence: Shout FIRST
        HasShouted = false; 
 
        aedOpened = false;

        if (isTestMode)
        {
             if (TestSessionLogger.Instance != null) TestSessionLogger.Instance.StartSession(scenarioType);
             
             // Test Mode: ALWAYS Show Compression Display (Screen Share)
             SetCompressionDisplayState(true);
             if (compressionReceiver != null) compressionReceiver.Connect();
             Debug.Log("Test Mode Started: Display Enabled for Screen Share.");
        }

        UpdateInstruction(GetTrans("instr_step1_shout"));
        UpdatePropInteractivity();  
        UpdateVisualGuides();
        
        lastInteractionTime = Time.time; // Reset timer on start
        
        // Force Close AEDs to ensure they start closed (especially for Test Mode)
        if (aedCaseProps != null)
        {
             foreach (var prop in aedCaseProps)
             {
                 if (prop != null)
                 {
                     var controller = prop.GetComponentInParent<AEDDeviceController>();
                     if (controller != null) controller.ForceClose();
                 }
             }
        }
        
        // TRIGGER VICTIM EVENT
        if(activeVictim != null) activeVictim.OnScenarioStart?.Invoke();
        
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
        if (!CanInteract()) return; // Debounce

        // BRANCHING LOGIC
        if (scenarioType == "aed")
        {
            // Flow: Call -> AED -> Compressions
            currentState = CPRState.AED;
            aedOpened = false; // Reset
            
            if (isTestMode) 
            {
                if (TestSessionLogger.Instance != null) TestSessionLogger.Instance.LogAction("CallHelp");
            }
            
            UpdateInstruction(GetTrans("instr_step6_aed_open"));
            UpdatePropInteractivity(); 
            UpdateVisualGuides();
            
            // TRIGGER VICTIM EVENT (Call Complete -> Move to AED)
            if(activeVictim != null) activeVictim.OnCallForHelpComplete?.Invoke();
            
            Debug.Log("Call For Help Complete -> AED Mode (Go to AED)");
        }
        else
        {
            // Flow: Call -> Compressions (Skip AED)
            currentState = CPRState.Compressions;
            // UpdateInstruction(GetTrans("instr_step6_cpr_start")); // Replaced by Display
            
            // Enable Display for CPR
            SetCompressionDisplayState(true);
            if (compressionReceiver != null)
            {
                compressionReceiver.Connect();
            }

            UpdatePropInteractivity();
            UpdateVisualGuides();
            // Trigger compressions event if needed
            
            // TRIGGER VICTIM EVENT (Call Complete -> Move to Compressions)
            if(activeVictim != null) activeVictim.OnCallForHelpComplete?.Invoke();
            
            Debug.Log("Call For Help Complete -> CPR Mode (Skip AED, Display Active)");
        }
    }

    private void UpdatePropInteractivity()
    {
        void SetInteractables(System.Collections.Generic.List<UnityEngine.XR.Interaction.Toolkit.Interactables.XRBaseInteractable> list, bool state)
        {
            if (list == null) return;
            foreach (var item in list) if (item != null) item.enabled = state;
        }

        // Reset All first
        SetInteractables(shoulderProps, false);
        SetInteractables(callForHelpProps, false);
        SetInteractables(aedCaseProps, false);
        SetInteractables(aedPadProps, false);

        // SESSION ENDED: Lock everything regardless of mode
        if (sessionEnded) return;

        // TEST MODE: Permissive State Machine (Everything Unlock)
        if (isTestMode)
        {
            SetInteractables(shoulderProps, true);
            SetInteractables(callForHelpProps, true);
            // AED unlocked only if active? Or always?
            // "let the user do what they want with the available resources"
            // If scenarioType is KPR, user shouldn't have AED? Or should they? 
            // Assuming resources match scenario type.
            
            if (scenarioType == "aed")
            {
                 SetInteractables(aedCaseProps, true);
                 // Permissive: Always enable Pad interactables. 
                 // Visuals (GameObject active/inactive) are handled by AEDDeviceController.
                 SetInteractables(aedPadProps, true); 
            }
            return; 
        }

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
            if (HasShouted) 
            {
                SetInteractables(shoulderProps, true);
            }
        }
    }

    // Step 1 -> Step 2 (Unbutton)
    // private bool hasShaken = false; // Removed unused warning
    public bool HasShouted { get; private set; } = false;

    public void RegisterShout()
    {
        if (currentState != CPRState.ResponseCheck) return;
        if (HasShouted) return; // Already Done
        // Note: Shout is usually audio/distance based, maybe strict debounce isn't needed? 
        // But preventing instant Shake unlock is good.
        if (!CanInteract()) return; 
        
        HasShouted = true;
        Debug.Log("Shout Detected! Unlocking Shoulders...");
        
        if (isTestMode) 
        {
            if (TestSessionLogger.Instance != null) TestSessionLogger.Instance.LogAction("Shout");
        }
        
        UpdateInstruction(GetTrans("instr_step1_shake"));
        UpdatePropInteractivity(); // This unlocks the shoulders
        UpdateVisualGuides(); // Update guides if any (e.g. maybe separate shout/shake guides?)
        PlayStepCompleteSound();
    }

    // Called by Shake interaction (which is unlocked by RegisterShout)
    public void CompleteResponseCheck()
    {
        if (currentState != CPRState.ResponseCheck) return;
        if (!CanInteract()) return; // Debounce
        
        // Since shoulders are locked, we can assume if this is called, Shake is valid.
        // hasShaken = true;
        Debug.Log("Shake Detected!");

        if (isTestMode) 
        {
            if (TestSessionLogger.Instance != null) TestSessionLogger.Instance.LogAction("Shake");
        }
        
        // Move to next step
        currentState = CPRState.Breathing_Unbutton;
        UpdateInstruction(GetTrans("instr_step2_unbutton"));
        currentState = CPRState.Breathing_Unbutton;
        UpdateInstruction(GetTrans("instr_step2_unbutton"));
        
        // TRIGGER VICTIM EVENT
        if(activeVictim != null) activeVictim.OnResponseCheckComplete?.Invoke();
        
        UpdatePropInteractivity(); // Locks shoulders again
        UpdateVisualGuides();
        PlayStepCompleteSound();
        Debug.Log("Response Check Complete -> Breathing (Unbutton)");
    }

    // Step 2 -> Step 3 (Tilt Head)
    public void CompleteUnbuttoning()
    {
        if (currentState != CPRState.Breathing_Unbutton) return;
        if (!CanInteract()) return; // Debounce

        currentState = CPRState.Breathing_HeadTilt;
        
        if (isTestMode) 
        {
            if (TestSessionLogger.Instance != null) TestSessionLogger.Instance.LogAction("Unbutton");
        }
        
        UpdateInstruction(GetTrans("instr_step3_tilt"));
        currentState = CPRState.Breathing_HeadTilt;
        UpdateInstruction(GetTrans("instr_step3_tilt"));
        UpdateVisualGuides();
        
        // TRIGGER VICTIM EVENT
        if(activeVictim != null) activeVictim.OnShirtUnbuttoned?.Invoke();
        PlayStepCompleteSound();
        
        Debug.Log("Unbutton Complete -> Breathing (Head Tilt)");
    }

    // Step 3 -> Step 4 (Check Breathing)
    public void CompleteHeadTilt()
    {
        if (currentState != CPRState.Breathing_HeadTilt) return;
        if (!CanInteract()) return; // Debounce

        currentState = CPRState.Breathing_Check;
        
        if (isTestMode) 
        {
            if (TestSessionLogger.Instance != null) TestSessionLogger.Instance.LogAction("HeadTilt");
        }
        
        UpdateInstruction(GetTrans("instr_step4_check"));
        currentState = CPRState.Breathing_Check;
        UpdateInstruction(GetTrans("instr_step4_check"));
        UpdateVisualGuides();
        
        // TRIGGER VICTIM EVENT
        if(activeVictim != null) activeVictim.OnHeadTilted?.Invoke();
        PlayStepCompleteSound();
        
        Debug.Log("Head Tilt Complete -> Breathing (Check)");
    }

    // Step 4 -> Step 5 (Call Ambulance)
    public void CompleteBreathingCheck()
    {
        if (currentState != CPRState.Breathing_Check) return;
        if (!CanInteract()) return; // Debounce

        currentState = CPRState.CallForHelp;
        
        if (isTestMode) 
        {
            if (TestSessionLogger.Instance != null) TestSessionLogger.Instance.LogAction("CheckBreathing");
        }
        
        UpdateInstruction(GetTrans("instr_step5_call"));
        currentState = CPRState.CallForHelp;
        UpdateInstruction(GetTrans("instr_step5_call"));
        
        // TRIGGER VICTIM EVENT
        if(activeVictim != null) activeVictim.OnBreathingCheckComplete?.Invoke();
        
        UpdatePropInteractivity();
        UpdateVisualGuides();
        PlayStepCompleteSound();
        Debug.Log("Breathing Check Complete -> Call For Help");

    }

    // Step 5 -> Step 6 (Compressions/AED)
    // Step 5 -> Step 6 (AED)
    private bool aedOpened = false; // Internal flag for AED sub-step



    public void RegisterAEDOpened()
    {
        // In Test Mode, we allow opening mostly anytime if available. 
        // In Training, strict check.
        if (!isTestMode && currentState != CPRState.AED) return;
        
        if (aedOpened) return; // Already done

        aedOpened = true; 
        
        if (isTestMode) 
        {
            if (TestSessionLogger.Instance != null) TestSessionLogger.Instance.LogAction("AED_Open");
        }

        UpdateInstruction(GetTrans("instr_step6b_pads"));
        UpdatePropInteractivity(); // Unlocks Pads (via aedPadProps)
        UpdateVisualGuides();
        PlayStepCompleteSound();
        Debug.Log("AED Case Opened -> Enable Pads");
    }

    // Step 7 (Compressions)
    public void CompleteCompressions()
    {
        if (currentState != CPRState.Compressions) return;
        if (!CanInteract()) return; // Debounce
        
        // TRIGGER VICTIM EVENT
        if(activeVictim != null) activeVictim.OnCompressionsComplete?.Invoke();
        
        // Scenario End or Loop
        CompleteScenario();
    }

    private int padsPlaced = 0;

    public void RegisterPadPlacement()
    {
        padsPlaced++;
        Debug.Log($"Pads Placed: {padsPlaced}/2");
        
        if (isTestMode && padsPlaced == 2)
        {
            if (TestSessionLogger.Instance != null) TestSessionLogger.Instance.LogAction("AED_Pads");
        }
        
        if (padsPlaced >= 2)
        {
            // Lock pads? Or keep them (they disappear anyway via their own script)
            UpdateInstruction(GetTrans("instr_aed_analyzing"));
            Invoke(nameof(OnAEDAnalysisComplete), 2.0f);
        }
    }

    private void OnAEDAnalysisComplete()
    {
        UpdateInstruction(GetTrans("instr_aed_shock"));
        Invoke(nameof(StartCompressions), 3.0f);
    }

    private void StartCompressions()
    {
        currentState = CPRState.Compressions;
        // UpdateInstruction(GetTrans("instr_step7_cpr_after_shock")); // Replaced by Display
        
        SetCompressionDisplayState(true);
        if (compressionReceiver != null)
        {
            compressionReceiver.Connect();
        }
        
        // Optional event if needed: OnAEDComplete?.Invoke(); 
        UpdatePropInteractivity(); // Locks AED
        UpdateVisualGuides();
        PlayStepCompleteSound();
        Debug.Log("AED Complete -> Compressions (Display Active)");
    }

    public void ResetScenario()
    {
        Debug.Log("CPRScenarioManager: Resetting Scenario State.");
        currentState = CPRState.None;
        HasShouted = false;
        aedOpened = false;
        padsPlaced = 0;
        showingReport = false; // Reset report flag
        sessionEnded = false;  // Allow interactions again
        
        SetCompressionDisplayState(false);
        UpdateInstruction(""); 
        
        // Clear Guides
        UpdateVisualGuides();
        
        // Optional: Reset Props?
        // UpdatePropInteractivity(); // Might not be needed if props are destroyed/reinstantiated by SceneControl
    }

    public void CompleteScenario()
    {
        currentState = CPRState.None;
        SetCompressionDisplayState(false); // Reset UI
        UpdateInstruction(GetTrans("instr_complete"));
        currentState = CPRState.None;
        SetCompressionDisplayState(false); // Reset UI
        UpdateInstruction(GetTrans("instr_complete"));
        UpdateVisualGuides();
        
        // TRIGGER VICTIM EVENT
        if(activeVictim != null) activeVictim.OnScenarioComplete?.Invoke();
        
        Debug.Log("Scenario Complete");
    }

    public void UpdateInstruction(string text)
    {
        if (isTestMode && !showingReport)
        {
            // Test Mode: Hide Instructions (panel too) unless showing final report
            SetInstructionPanelVisible(false);
            return; 
        }

        if (instructionText != null)
        {
            bool hasText = !string.IsNullOrEmpty(text);
            SetInstructionPanelVisible(hasText);
            instructionText.text = text;
        }
        currentInstructionText = text; // Cache it
    }

    // Called by UI Button
    public void EndTestSession()
    {
        if (!isTestMode) return;
        
        if (TestSessionLogger.Instance != null)
        {
            showingReport = true; // IMPORTANT: Set this BEFORE generating/updating UI
            sessionEnded = true;  // Lock all props
            string report = TestSessionLogger.Instance.GenerateReport();
            
            // Hide Display so report text is readable
            SetCompressionDisplayState(false);

            // Show Report — must use SetInstructionPanelVisible to also restore panel background alpha
            if (instructionText != null)
            {
                instructionText.text = report;
                SetInstructionPanelVisible(true);
            }
            Debug.Log(report);
        }
        
        // Disable all interactable props immediately
        UpdatePropInteractivity();
    }

    private string GetTrans(string key)
    {
        if (LocalizationManager.Instance != null)
            return LocalizationManager.Instance.GetTranslation(key);
        return key;
    }
    
    // Internal Debounce Check
    private bool CanInteract()
    {
        if (Time.time < lastInteractionTime + interactionCooldown)
        {
             Debug.Log($"Ignored Interaction (Cooldown): {Time.time} < {lastInteractionTime + interactionCooldown}");
             return false;
        }
        lastInteractionTime = Time.time;
        return true;
    }

    private void EnforceCollisionOnly(System.Collections.Generic.List<UnityEngine.XR.Interaction.Toolkit.Interactables.XRBaseInteractable> props)
    {
        if (props == null) return;
        foreach (var prop in props)
        {
            if (prop == null) continue;

            // Ensure Filter Component exists
            var filter = prop.GetComponent<InteractionFilter>();
            if (filter == null)
            {
                filter = prop.gameObject.AddComponent<InteractionFilter>();
            }

            // Apply to Hover Filters
            var currentHoverFilters = new System.Collections.Generic.List<IXRHoverFilter>();
            prop.hoverFilters.GetAll(currentHoverFilters);
            
            bool hasHover = false;
            foreach (var f in currentHoverFilters) 
            {
                if (f == (IXRHoverFilter)filter) 
                { 
                    hasHover = true; 
                    break; 
                }
            }
            if (!hasHover) prop.hoverFilters.Add(filter);

            // Apply to Select Filters
            var currentSelectFilters = new System.Collections.Generic.List<IXRSelectFilter>();
            prop.selectFilters.GetAll(currentSelectFilters);

            bool hasSelect = false;
            foreach (var f in currentSelectFilters) 
            {
                if (f == (IXRSelectFilter)filter) 
                { 
                    hasSelect = true; 
                    break; 
                }
            }
            if (!hasSelect) prop.selectFilters.Add(filter);
        }
    }
}
