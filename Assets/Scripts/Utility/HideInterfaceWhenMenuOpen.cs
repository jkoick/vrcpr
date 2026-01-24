using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Hides specified objects (or CanvasGroups) when the Main Menu is open.
/// </summary>
public class HideInterfaceWhenMenuOpen : MonoBehaviour
{
    [Header("Configuration")]
    [Tooltip("Objects in this list will be disabled (SetActive false) when the menu is open.")]
    public List<GameObject> objectsToHide;

    [Tooltip("CanvasGroups in this list will be hidden (Alpha 0) when the menu is open. Use this if you want to preserve the Active state of an object.")]
    public List<CanvasGroup> canvasGroupsToHide;

    private bool wasMenuOpen = false;

    private void Update()
    {
        if (SceneControl.Instance == null) return;

        bool isMenuOpen = SceneControl.Instance.IsMenuOpen;

        // Optimization: Only apply changes when state toggles
        if (isMenuOpen != wasMenuOpen)
        {
            ApplyVisibility(!isMenuOpen);
            wasMenuOpen = isMenuOpen;
        }
    }

    private void ApplyVisibility(bool visible)
    {
        // Method 1: GameObject Active State
        if (objectsToHide != null)
        {
            foreach (var obj in objectsToHide)
            {
                if (obj != null) obj.SetActive(visible);
            }
        }

        // Method 2: CanvasGroup Alpha (Preserves State)
        if (canvasGroupsToHide != null)
        {
            foreach (var group in canvasGroupsToHide)
            {
                if (group != null)
                {
                    group.alpha = visible ? 1f : 0f;
                    group.interactable = visible;
                    group.blocksRaycasts = visible;
                }
            }
        }
    }
}
