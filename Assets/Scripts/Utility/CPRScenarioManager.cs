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
        CallForHelp,
        BreathingCheck,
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
    public UnityEvent OnScenarioStart;
    public UnityEvent OnResponseCheckComplete;
    public UnityEvent OnCallForHelpComplete;
    public UnityEvent OnBreathingCheckComplete;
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

    private void Start()
    {
        // Auto-start disabled, waits for Menu
        // StartScenario(); 
    }

    public void SetScenarioType(string type)
    {
        scenarioType = type.ToLower();
        Debug.Log($"CPRScenarioManager: Type set to {scenarioType}");
    }

    public void StartScenario()
    {
        if (scenarioType == "aed")
        {
            currentState = CPRState.AED;
            UpdateInstruction("Step 1: AED Arrived. Apply pads to the chest.");
            OnCompressionsComplete?.Invoke(); // Trigger any events linked to reaching this stage
            Debug.Log($"CPR Scenario Started ({scenarioType}): Jumped to AED");
        }
        else
        {
            currentState = CPRState.ResponseCheck;
            UpdateInstruction("Step 1: Check for response. Shake the victim's shoulders and shout.");
            OnScenarioStart?.Invoke();
            Debug.Log($"CPR Scenario Started ({scenarioType}): Response Check");
        }
    }

    public void CompleteResponseCheck()
    {
        if (currentState != CPRState.ResponseCheck) return;

        currentState = CPRState.CallForHelp;
        UpdateInstruction("Step 2: Call for help! Point to someone or use your phone.");
        OnResponseCheckComplete?.Invoke();
        Debug.Log("Response Check Complete -> Call For Help");
    }

    public void CompleteCallForHelp()
    {
        if (currentState != CPRState.CallForHelp) return;

        currentState = CPRState.BreathingCheck;
        // In reality: Check breathing for no more than 10 seconds
        UpdateInstruction("Step 3: Check breathing. Listen and feel for air, watch for chest movement.");
        OnCallForHelpComplete?.Invoke();
        Debug.Log("Call For Help Complete -> Breathing Check");
    }

    public void CompleteBreathingCheck()
    {
        if (currentState != CPRState.BreathingCheck) return;

        currentState = CPRState.Compressions;
        UpdateInstruction("Step 4: Start CPR. 30 chest compressions.");
        OnBreathingCheckComplete?.Invoke();
        Debug.Log("Breathing Check Complete -> Compressions");
    }

    public void CompleteCompressions()
    {
        if (currentState != CPRState.Compressions) return;
        
        if (scenarioType == "aed")
        {
            currentState = CPRState.AED;
            UpdateInstruction("Step 5: AED Arrived. Apply pads to the chest.");
            OnCompressionsComplete?.Invoke();
            Debug.Log("Compressions Complete -> AED");
        }
        else
        {
            // If just CPR, maybe loop or finish? 
            // For now let's finish or keep loops. 
            // Let's just finish for this demo.
            CompleteScenario();
        }
    }

    private int padsPlaced = 0;

    public void RegisterPadPlacement()
    {
        padsPlaced++;
        Debug.Log($"Pads Placed: {padsPlaced}/2");
        
        if (padsPlaced >= 2)
        {
            UpdateInstruction("AED Pads Placed. Analyzing heart rhythm...");
            // Simulate analysis delay
            Invoke(nameof(OnAEDAnalysisComplete), 2.0f);
        }
    }

    private void OnAEDAnalysisComplete()
    {
        UpdateInstruction("Shock advised. Stand clear!");
        Invoke(nameof(CompleteScenario), 2.0f);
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
