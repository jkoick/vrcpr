using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Filtering;
using UnityEngine.XR.Interaction.Toolkit.Interactors;

/// <summary>
/// Filters out specific interactors (specifically Ray Interactors) to enforce direct collision only.
/// </summary>
public class InteractionFilter : MonoBehaviour, IXRHoverFilter, IXRSelectFilter
{
    [Tooltip("If true, Ray Interactors (Beams) will be ignored.")]
    public bool ignoreRayInteractors = true;

    #region IXRHoverFilter
    public bool CanHover(IXRHoverInteractor interactor)
    {
        if (ignoreRayInteractors && interactor is XRRayInteractor)
        {
            return false;
        }
        return true;
    }

    public bool Process(IXRHoverInteractor interactor, UnityEngine.XR.Interaction.Toolkit.Interactables.IXRHoverInteractable interactable, HoverEnterEventArgs args) => CanHover(interactor);
    public bool Process(IXRHoverInteractor interactor, UnityEngine.XR.Interaction.Toolkit.Interactables.IXRHoverInteractable interactable, HoverExitEventArgs args) => CanHover(interactor);
    public bool Process(IXRHoverInteractor interactor, UnityEngine.XR.Interaction.Toolkit.Interactables.IXRHoverInteractable interactable) => CanHover(interactor);
    
    public bool canProcess => true;
    #endregion

    #region IXRSelectFilter
    public bool CanSelect(IXRSelectInteractor interactor)
    {
        if (ignoreRayInteractors && interactor is XRRayInteractor)
        {
            return false;
        }
        return true;
    }

    public bool Process(IXRSelectInteractor interactor, UnityEngine.XR.Interaction.Toolkit.Interactables.IXRSelectInteractable interactable, SelectEnterEventArgs args) => CanSelect(interactor);
    public bool Process(IXRSelectInteractor interactor, UnityEngine.XR.Interaction.Toolkit.Interactables.IXRSelectInteractable interactable, SelectExitEventArgs args) => CanSelect(interactor);
    public bool Process(IXRSelectInteractor interactor, UnityEngine.XR.Interaction.Toolkit.Interactables.IXRSelectInteractable interactable) => CanSelect(interactor);
    #endregion
}
