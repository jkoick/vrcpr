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
        if (ignoreRayInteractors)
        {
            bool isPhysicalContact = interactor is XRDirectInteractor || interactor is XRPokeInteractor;
            if (isPhysicalContact) return true;

            return !IsInteractorTooFar(interactor.transform);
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
        if (ignoreRayInteractors)
        {
            bool isPhysicalContact = interactor is XRDirectInteractor || interactor is XRPokeInteractor;
            if (isPhysicalContact) return true;

            return !IsInteractorTooFar(interactor.transform);
        }
        return true;
    }

    public bool Process(IXRSelectInteractor interactor, UnityEngine.XR.Interaction.Toolkit.Interactables.IXRSelectInteractable interactable, SelectEnterEventArgs args) => CanSelect(interactor);
    public bool Process(IXRSelectInteractor interactor, UnityEngine.XR.Interaction.Toolkit.Interactables.IXRSelectInteractable interactable, SelectExitEventArgs args) => CanSelect(interactor);
    public bool Process(IXRSelectInteractor interactor, UnityEngine.XR.Interaction.Toolkit.Interactables.IXRSelectInteractable interactable) => CanSelect(interactor);
    #endregion

    private bool IsInteractorTooFar(Transform interactorTransform)
    {
        if (interactorTransform == null) return false;

        var interactable = GetComponent<UnityEngine.XR.Interaction.Toolkit.Interactables.XRBaseInteractable>();
        if (interactable == null || interactable.colliders == null || interactable.colliders.Count == 0)
            return false;

        float minDistance = float.MaxValue;
        foreach (var col in interactable.colliders)
        {
            if (col == null) continue;
            Vector3 closestPoint = col.ClosestPoint(interactorTransform.position);
            float dist = Vector3.Distance(interactorTransform.position, closestPoint);
            if (dist < minDistance) minDistance = dist;
        }

        return minDistance > 0.20f; // 20cm threshold
    }
}
