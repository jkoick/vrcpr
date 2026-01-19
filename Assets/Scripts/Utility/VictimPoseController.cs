using UnityEngine;

public class VictimPoseController : MonoBehaviour
{
    [Header("Pose Models")]
    [Tooltip("Male_lezi")]
    public GameObject poseNormal;
    [Tooltip("Male_lezi_zakloneny")]
    public GameObject poseHeadTilted;
    [Tooltip("Male_lezi_rozopnute")]
    public GameObject poseShirtOpen;
    
    [Header("Additional Variations")]
    [Tooltip("Male_lezi_otvoreneusta")]
    public GameObject poseOpenMouth;
    [Tooltip("Male_lezi_rozopnute_zakloneny")]
    public GameObject poseShirtOpenHeadTilted;
    [Tooltip("Male_lezi_rozopnute_zakloneny_otvusta")]
    public GameObject poseShirtOpenHeadTiltedOpenMouth;
    [Tooltip("Male_lezi_rozopnute_otvusta")]
    public GameObject poseShirtOpenOpenMouth;

    private void Awake()
    {
        // Fail-safe: Auto-assign if fields are empty (user forgot to click context menu)
        if (poseNormal == null)
        {
            Debug.LogWarning("VictimPoseController: Poses not assigned in Inspector. Attempting auto-assign...");
            AutoAssignPoses();
        }
    }

    private void Start()
    {
        // Ensure starting state is correct (default to normal/lying)
        SetPoseNormal();
    }

    /// <summary>
    /// Auto-assigns child objects based on their names.
    /// Usage: Right-click component header -> "Auto Assign Poses"
    /// </summary>
    [ContextMenu("Auto Assign Poses")]
    private void AutoAssignPoses()
    {
        poseNormal = FindChildByName("Male_lezi");
        poseHeadTilted = FindChildByName("Male_lezi_zakloneny");
        poseShirtOpen = FindChildByName("Male_lezi_rozopnute");
        
        poseOpenMouth = FindChildByName("Male_lezi_otvoreneusta");
        poseShirtOpenHeadTilted = FindChildByName("Male_lezi_rozopnute_zakloneny");
        poseShirtOpenHeadTiltedOpenMouth = FindChildByName("Male_lezi_rozopnute_zakloneny_otvusta");
        poseShirtOpenOpenMouth = FindChildByName("Male_lezi_rozopnute_otvusta");
        
        Debug.Log("VictimPoseController: Poses auto-assigned from children.");
    }

    private GameObject FindChildByName(string childName)
    {
        Transform t = transform.Find(childName);
        if (t != null) return t.gameObject;
        
        // Deep search if not found at top level - unlikely needed for this prefab but good safety
        foreach(Transform child in transform)
        {
            if(child.name == childName) return child.gameObject;
        }
        return null;
    }

    // --- Public Switch Methods ---

    /// <summary>
    /// Activates 'Male_lezi'
    /// </summary>
    public void SetPoseNormal()
    {
        ActivatePose(poseNormal);
    }

    /// <summary>
    /// Activates 'Male_lezi_zakloneny'
    /// </summary>
    public void SetPoseHeadTilted()
    {
        ActivatePose(poseHeadTilted);
    }

    /// <summary>
    /// Activates 'Male_lezi_rozopnute'
    /// </summary>
    public void SetPoseShirtOpen()
    {
        ActivatePose(poseShirtOpen);
    }

    /// <summary>
    /// Activates 'Male_lezi_rozopnute_zakloneny'
    /// </summary>
    public void SetPoseShirtOpenHeadTilted()
    {
        ActivatePose(poseShirtOpenHeadTilted);
    }

    /// <summary>
    /// Activates 'Male_lezi_rozopnute_zakloneny_otvusta'
    /// </summary>
    public void SetPoseShirtOpenHeadTiltedOpenMouth()
    {
        ActivatePose(poseShirtOpenHeadTiltedOpenMouth);
    }

    /// <summary>
    /// Activates 'Male_lezi_otvoreneusta'
    /// </summary>
    public void SetPoseOpenMouth()
    {
        ActivatePose(poseOpenMouth);
    }

    // --- Helper ---

    private void ActivatePose(GameObject targetPose)
    {
        // List all known poses
        GameObject[] allPoses = new GameObject[] {
            poseNormal, 
            poseHeadTilted, 
            poseShirtOpen,
            poseOpenMouth,
            poseShirtOpenHeadTilted,
            poseShirtOpenHeadTiltedOpenMouth,
            poseShirtOpenOpenMouth
        };

        foreach (var p in allPoses)
        {
            if (p != null)
            {
                p.SetActive(p == targetPose);
            }
        }
    }
}
