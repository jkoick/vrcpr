using UnityEngine;
using UnityEngine.Events;
using System.Collections.Generic;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

public class VictimReferences : MonoBehaviour
{
    [Header("Interactables needed by Scenarios")]
    public List<XRBaseInteractable> shoulderProps; 
    public List<XRBaseInteractable> callForHelpProps;
    public List<XRBaseInteractable> aedCaseProps; 
    public List<XRBaseInteractable> aedPadProps;

    [System.Serializable]
    public struct StepGuide
    {
        public CPRScenarioManager.CPRState state;
        public GameObject guideObject;
    }

    [Header("Visual Guides")]
    public List<StepGuide> stepGuides;

    [Header("Animation / Pose Events")]
    [Tooltip("Triggered when Scenario Starts (Reset Pose)")]
    public UnityEvent OnScenarioStart;
    [Tooltip("Triggered when Check is done (Unbutton Shirt Pose)")]
    public UnityEvent OnResponseCheckComplete;
    [Tooltip("Triggered when Unbuttoning is done (Head Tilt Pose)")]
    public UnityEvent OnShirtUnbuttoned;
    [Tooltip("Triggered when Head is Tilted (Listen Pose)")]
    public UnityEvent OnHeadTilted;
    [Tooltip("Triggered when Breathing Check is done (End Listen Pose)")]
    public UnityEvent OnBreathingCheckComplete;
    [Tooltip("Triggered when Call is done (Ready for Compressions)")]
    public UnityEvent OnCallForHelpComplete;
    public UnityEvent OnCompressionsComplete;
    public UnityEvent OnScenarioComplete;

    // UI References moved to Static CPRScenarioManager
    [Tooltip("Legacy: Can be null if using static scene UI")]
    public TMPro.TextMeshProUGUI instructionText;
    [Tooltip("Legacy: Can be null if using static scene UI")]
    public UnityEngine.UI.RawImage compressionDisplay;

    private void Start()
    {
        // Auto-Register with Manager if present
        if (CPRScenarioManager.Instance != null)
        {
            CPRScenarioManager.Instance.RegisterVictim(this);
        }
    }
}
