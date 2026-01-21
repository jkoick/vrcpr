using UnityEngine;
using System.Collections.Generic;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

public class VictimReferences : MonoBehaviour
{
    [Header("Interactables needed by Scenarios")]
    public List<XRBaseInteractable> shoulderProps; 
    public List<XRBaseInteractable> callForHelpProps;
    public List<XRBaseInteractable> aedCaseProps; 
    public List<XRBaseInteractable> aedPadProps;

    private void Start()
    {
        // Auto-Register with Manager if present
        if (CPRScenarioManager.Instance != null)
        {
            CPRScenarioManager.Instance.RegisterVictim(this);
        }
    }
}
