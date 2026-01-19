using UnityEngine;
using UnityEditor;
using UnityEngine.Events;

#if UNITY_EDITOR
public class CPRSetupTool : EditorWindow
{
    [MenuItem("Tools/Setup CPR Events")]
    public static void SetupEvents()
    {
        // Find Manager
        CPRScenarioManager manager = FindObjectOfType<CPRScenarioManager>();
        if (manager == null)
        {
            Debug.LogError("CPRSetupTool: Could not find CPRScenarioManager in the scene.");
            return;
        }

        // Find Controller
        VictimPoseController controller = FindObjectOfType<VictimPoseController>();
        if (controller == null)
        {
            Debug.LogError("CPRSetupTool: Could not find VictimPoseController in the scene. Make sure the 'Male Victim' prefab is instantiated and has the script.");
            return;
        }

        Undo.RecordObject(manager, "Setup CPR Events");

        // Helper to bind events
        void Bind(UnityEvent evt, string methodName)
        {
            // Remove existing listener if needed (optional, but good to avoid duplicates if run multiple times)
            // Note: RemovePersistentListener needs reference, simpler to just add for now or clear all (risky).
            // We'll just add. User can clear manually if needed.
            
            var targetInfo = typeof(VictimPoseController).GetMethod(methodName);
            if (targetInfo == null)
            {
                 Debug.LogError($"CPRSetupTool: Method '{methodName}' not found on VictimPoseController.");
                 return;
            }

            UnityEditor.Events.UnityEventTools.AddPersistentListener(evt, (UnityAction)System.Delegate.CreateDelegate(typeof(UnityAction), controller, targetInfo));
        }

        // --- Wiring ---
        
        // OnScenarioStart -> SetPoseNormal
        Bind(manager.OnScenarioStart, "SetPoseNormal");

        // OnResponseCheckComplete -> SetPoseShirtOpen
        Bind(manager.OnResponseCheckComplete, "SetPoseShirtOpen");

        // OnShirtUnbuttoned -> SetPoseShirtOpenHeadTilted
        Bind(manager.OnShirtUnbuttoned, "SetPoseShirtOpenHeadTilted");

        // OnHeadTilted -> SetPoseShirtOpenHeadTiltedOpenMouth
        Bind(manager.OnHeadTilted, "SetPoseShirtOpenHeadTiltedOpenMouth");

        // OnBreathingCheckComplete -> SetPoseShirtOpenHeadTilted
        Bind(manager.OnBreathingCheckComplete, "SetPoseShirtOpenHeadTilted");

        // OnCallForHelpComplete -> SetPoseShirtOpenHeadTilted
        Bind(manager.OnCallForHelpComplete, "SetPoseShirtOpenHeadTilted");

        Debug.Log($"CPRSetupTool: Successfully wired up CPRScenarioManager events to {controller.name}.");
        EditorUtility.SetDirty(manager);
    }
}
#endif
