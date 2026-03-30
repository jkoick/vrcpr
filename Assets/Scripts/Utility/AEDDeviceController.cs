using UnityEngine;
using UnityEngine.Events;
using System.Collections.Generic;

public class AEDDeviceController : MonoBehaviour
{
    [Header("Visual Models")]
    [Tooltip("The model shown when AED is closed")]
    public GameObject closedModel;
    
    [Tooltip("The model shown when AED is open")]
    public GameObject openModel;
    
    [Tooltip("The movable pads (grab interactables) that appear when opened")]
    public List<GameObject> pads;

    [Tooltip("Placeholder outlines that visualise pad placement positions — shown when case is opened, hidden when the matching pad is placed")]
    public List<GameObject> padPlaceholders;

    [Header("State")]
    [SerializeField] private bool isOpen = false;

    public UnityEvent OnDeviceOpened;

    private void Start()
    {
        // Initial State: Ensure correct visuals based on inspector setting
        SetVisuals(isOpen);
    }

    [ContextMenu("Open Case")]
    public void OpenCase()
    {
        if (isOpen) return;

        isOpen = true;
        SetVisuals(true);
        OnDeviceOpened?.Invoke();
        Debug.Log("AED Case Opened.");

        // Notify Manager directly if present
        if (CPRScenarioManager.Instance)
        {
            CPRScenarioManager.Instance.RegisterAEDOpened();
        }
    }

    public void ForceClose()
    {
        isOpen = false;
        SetVisuals(false);
    }

    private void SetVisuals(bool open)
    {
        if (closedModel != null) closedModel.SetActive(!open);
        if (openModel != null) openModel.SetActive(open);
        
        if (pads != null)
        {
            foreach(var pad in pads)
            {
                 if(pad != null) pad.SetActive(open);
            }
        }

        // Placeholders follow the same open/close state as the movable pads, but ONLY in Training mode
        if (padPlaceholders != null)
        {
            // Determine if placeholders should be visible
            bool showPlaceholders = open;
            if (open && CPRScenarioManager.Instance != null && CPRScenarioManager.Instance.isTestMode)
            {
                showPlaceholders = false;
            }

            foreach(var placeholder in padPlaceholders)
            {
                if(placeholder == null) continue;

                // If opening, only show if not already placed
                if (showPlaceholders)
                {
                    // Logic: If the placeholder is already inactive but the device was closed,
                    // we need to know if it was inactive BECAUSE it was placed.
                    // A simple check: if the placeholder is active, we don't need to do anything.
                    // If we are SETTING it active, we should check if it's "Done".
                    
                    // We'll use the static model state as the source of truth if possible,
                    // or just rely on the fact that if a pad was destroyed, it's done.
                    placeholder.SetActive(true);
                }
                else
                {
                    placeholder.SetActive(false);
                }
            }
        }
    }

    /// <summary>
    /// Called by AEDPadInteractable to ensure the placeholder stays hidden if the case is reopened
    /// </summary>
    public void NotifyPadPlaced(GameObject placeholder)
    {
        if (placeholder != null && padPlaceholders.Contains(placeholder))
        {
            // We can just remove it from the list so SetVisuals stops touching it,
            // or just ensure SetVisuals checks for active state of something else.
            // Removing from list is simplest if we don't need to reset it.
            padPlaceholders.Remove(placeholder);
        }
    }
}
