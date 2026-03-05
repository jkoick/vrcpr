using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

/// <summary>
/// Bridges the XRGrabInteractable on the Smartphone to the CPR scenario step system.
/// When the phone is grabbed (selected), it fires VictimReferences.OnCallForHelpComplete
/// to advance the scenario from the "Call for Help" step to the next CPR step.
/// 
/// Attach this script to the Smartphone_Interactable GameObject.
/// </summary>
[RequireComponent(typeof(XRGrabInteractable))]
public class PhoneCallStepBridge : MonoBehaviour
{
    [Tooltip("Reference to VictimReferences on the Female Victim root. If null, found automatically in the scene.")]
    [SerializeField] private VictimReferences victimReferences;

    [Tooltip("Only fire the step completion once (to prevent double-triggering on re-grab).")]
    [SerializeField] private bool fireOnce = true;

    private XRGrabInteractable grabInteractable;
    private bool hasAlreadyFired = false;

    private void Awake()
    {
        grabInteractable = GetComponent<XRGrabInteractable>();
    }

    private void Start()
    {
        if (victimReferences == null)
        {
            victimReferences = FindObjectOfType<VictimReferences>();
            if (victimReferences == null)
            {
                Debug.LogError("[PhoneCallStepBridge] Could not find VictimReferences in the scene! Make sure the Female Victim is in the scene.");
            }
        }
    }

    private void OnEnable()
    {
        if (grabInteractable != null)
        {
            grabInteractable.selectEntered.AddListener(OnPhoneGrabbed);
        }
    }

    private void OnDisable()
    {
        if (grabInteractable != null)
        {
            grabInteractable.selectEntered.RemoveListener(OnPhoneGrabbed);
        }
    }

    private void OnPhoneGrabbed(SelectEnterEventArgs args)
    {
        if (fireOnce && hasAlreadyFired)
        {
            Debug.Log("[PhoneCallStepBridge] Already fired once, ignoring re-grab.");
            return;
        }

        if (victimReferences == null)
        {
            Debug.LogError("[PhoneCallStepBridge] VictimReferences is null — cannot advance step!");
            return;
        }

        Debug.Log("[PhoneCallStepBridge] Phone grabbed! Firing OnCallForHelpComplete to advance CPR step.");
        victimReferences.OnCallForHelpComplete.Invoke();

        if (fireOnce)
        {
            hasAlreadyFired = true;
        }
    }

    /// <summary>
    /// Resets the "already fired" flag — useful when the scenario restarts.
    /// </summary>
    public void ResetBridge()
    {
        hasAlreadyFired = false;
    }
}
