using UnityEngine;

/// <summary>
/// Controls the visibility of the World Space Instruction Canvas attached to prefabs.
/// Drops the CanvasGroup Alpha to 0 while the scenario has not yet started (e.g. while in the main menu).
/// Restores Alpha to 1 once the training or test mode officially begins.
/// </summary>
[RequireComponent(typeof(CanvasGroup))]
public class WorldInstructionVisibility : MonoBehaviour
{
    private CanvasGroup canvasGroup;

    private void Awake()
    {
        canvasGroup = GetComponent<CanvasGroup>();
        // Initialize to hidden by default so it doesn't flash before the manager loads
        if (canvasGroup != null)
        {
            canvasGroup.alpha = 0f;
        }
    }

    private void Update()
    {
        if (canvasGroup == null) return;

        // If manager isn't present, scenario definitely hasn't started yet
        if (CPRScenarioManager.Instance == null)
        {
            canvasGroup.alpha = 0f;
            return;
        }

        // The scenario has started if the state is no longer 'None'.
        bool hasScenarioStarted = CPRScenarioManager.Instance.CurrentState != CPRScenarioManager.CPRState.None;

        float targetAlpha = hasScenarioStarted ? 1f : 0f;

        // Only update property if it actually needs changing (saves tiny amount of performance)
        if (canvasGroup.alpha != targetAlpha)
        {
            canvasGroup.alpha = targetAlpha;
            
            // Optional: You can also disable interaction blocking when hidden
            canvasGroup.interactable = hasScenarioStarted;
            canvasGroup.blocksRaycasts = hasScenarioStarted;
        }
    }
}
