using Unity.XR.PXR;
using UnityEngine;

public class SeethroughManager : MonoBehaviour
{

    // Enable video see-through when the application starts
    private void Start()
    {
        PXR_MixedReality.EnableVideoSeeThrough(true);
    }

    // Re-enable seethrough after the app resumes
    private void OnApplicationPause(bool pause)
    {
        if (!pause)
        {
            PXR_MixedReality.EnableVideoSeeThrough(true);
        }
    }

}
