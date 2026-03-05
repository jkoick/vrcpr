using UnityEngine;

/// <summary>
/// Controls the visual state of the smartphone by switching between 3 models
/// depending on the current progress of the CPR scenario.
/// </summary>
public class SmartphoneController : MonoBehaviour
{
    [Header("Smartphone Models")]
    [Tooltip("The default model with the screen turned off. Used before the call step.")]
    public GameObject modelDefault;
    
    [Tooltip("The dialing model with the keypad shown. Used during the Call For Help step.")]
    public GameObject modelDialing;
    
    [Tooltip("The active call model with the ongoing call screen. Used after the call is made.")]
    public GameObject modelCalling;

    private CPRScenarioManager.CPRState lastState = CPRScenarioManager.CPRState.None;

    private void Start()
    {
        UpdateModels(CPRScenarioManager.CPRState.None);
    }

    private void Update()
    {
        if (CPRScenarioManager.Instance == null) return;

        CPRScenarioManager.CPRState currentState = CPRScenarioManager.Instance.CurrentState;
        
        // Only update if the state has changed to save performance
        if (currentState != lastState)
        {
            UpdateModels(currentState);
            lastState = currentState;
        }
    }

    private void UpdateModels(CPRScenarioManager.CPRState state)
    {
        bool showDefault = false;
        bool showDialing = false;
        bool showCalling = false;

        switch (state)
        {
            // Before the 'Call For Help' step
            case CPRScenarioManager.CPRState.None:
            case CPRScenarioManager.CPRState.ResponseCheck:
            case CPRScenarioManager.CPRState.Breathing_Unbutton:
            case CPRScenarioManager.CPRState.Breathing_HeadTilt:
            case CPRScenarioManager.CPRState.Breathing_Check:
                showDefault = true;
                break;

            // During the 'Call For Help' step
            case CPRScenarioManager.CPRState.CallForHelp:
                showDialing = true;
                break;

            // After the 'Call For Help' step
            case CPRScenarioManager.CPRState.Compressions:
            case CPRScenarioManager.CPRState.AED:
                showCalling = true;
                break;
                
            default:
                showDefault = true;
                break;
        }

        if (modelDefault != null) modelDefault.SetActive(showDefault);
        if (modelDialing != null) modelDialing.SetActive(showDialing);
        if (modelCalling != null) modelCalling.SetActive(showCalling);
    }
}
