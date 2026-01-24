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
    }
}
