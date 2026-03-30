using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;

public class AEDPadInteractable : MonoBehaviour
{
    [Header("Placement Settings")]
    [Tooltip("The target transform where this pad should be placed on the chest")]
    public Transform targetPlacement;
    
    [Tooltip("The object that appears on the chest once placed (usually disabled initially)")]
    public GameObject placedPadVisual;

    [Tooltip("The placeholder outline shown in training mode to guide the user where to place this pad (hidden on placement)")]
    public GameObject placeholderVisual;
    
    [Tooltip("Distance in meters to trigger placement")]
    public float placementDistance = 0.15f; 

    private UnityEngine.XR.Interaction.Toolkit.Interactables.XRBaseInteractable interactable;
    private bool isGrabbed = false;

    private void OnEnable()
    {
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
        isGrabbed = true;
    }

    private void OnSelectExited(SelectExitEventArgs args)
    {
        isGrabbed = false;
    }

    private void Update()
    {
        if (CPRScenarioManager.Instance == null) return;

        // Allow placement when in AED state (training mode) OR always in test mode
        bool inTestMode = CPRScenarioManager.Instance.isTestMode;
        if (!inTestMode && CPRScenarioManager.Instance.CurrentState != CPRScenarioManager.CPRState.AED)
            return;

        // Optionally require grab to place, or just hold near
        if (isGrabbed && targetPlacement != null)
        {
            float dist = Vector3.Distance(transform.position, targetPlacement.position);
            if (dist < placementDistance)
            {
                PlacePad();
            }
        }
    }

private void PlacePad()
    {
        Debug.Log("AED Pad Placed!");
        
        // Hide the placeholder visualiser
        if (placeholderVisual != null)
        {
            placeholderVisual.SetActive(false);
        }
        
        // Enable the static visual on the chest
        if (placedPadVisual != null)
        {
            placedPadVisual.SetActive(true);
        }

        // Notify Device Controller to permanentely hide this placeholder
        AEDDeviceController controller = GetComponentInParent<AEDDeviceController>();
        if (controller != null)
        {
            controller.NotifyPadPlaced(placeholderVisual);
        }

        // Notify Manager
        CPRScenarioManager.Instance.RegisterPadPlacement();

        // Destroy the movable pad (the one being held)
        Destroy(gameObject);
    }
}
