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

    private void Start()
    {
        // Auto-start for testing if not triggered externally
        StartScenario(); 
    }

    public void StartScenario()
    {
        currentState = CPRState.ResponseCheck;
        UpdateInstruction("Step 1: Check for response. Shake the victim's shoulders and shout.");
        OnScenarioStart?.Invoke();
        Debug.Log("CPR Scenario Started: Response Check");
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
        
        // Could cycle between breathes and compressions, but let's move to AED or Finish for now
        currentState = CPRState.AED;
        UpdateInstruction("Step 5: AED Arrived. Apply pads.");
        OnCompressionsComplete?.Invoke();
        Debug.Log("Compressions Complete -> AED");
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
