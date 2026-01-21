using System.Collections.Generic;
using Unity.XR.PICO.TOBSupport;
using UnityEngine;
using UnityEngine.XR;

public class MarkerScanning : MonoBehaviour
{
    // Dictionary to keep track of instantiated marker objects by their IDs
    private Dictionary<int, GameObject> markerObjectList = new Dictionary<int, GameObject>();

    // Array of prefabs to instantiate for different markers
    public GameObject[] prefabArray;

    [Tooltip("Check this if the marker is placed flat on the floor but designated for walls. Will rotate prefab 90 degrees.")]
    public bool markerIsOnFloor = true;

    // Initialize the Enterprise Service and bind a callback for marker scanning on Start
    private void Start()
    {
        PXR_Enterprise.InitEnterpriseService();
        PXR_Enterprise.BindEnterpriseService((bound) =>
        {
            ScanMarkers(); // Begin scanning for markers once the service is bound
        });
    }

    // Scans for markers, updating or creating game objects based on the detected markers
    private void ScanMarkers()
    {
        Debug.Log("Scanning ArUcos...");

        Debug.Log("Scanning result: " + PXR_Enterprise.SetMarkerInfoCallback(TrackingOriginModeFlags.Floor, 0, markers =>
        {
            Debug.Log("Marker list count: " + markers.Count);

            // Loop through all detected markers
            for (int i = 0; i < markers.Count; i++)
            {
                GameObject prefab = GetPrefabForMarker(markers[i].iMarkerId);
                Debug.Log("Marker " + markers[i] + " identified");

                // Check if the marker already exists in the scene
                if (markerObjectList.ContainsKey(markers[i].iMarkerId))
                {
                    // If marker exists, update its position and rotation
                    GameObject cubeToUpdate = markerObjectList[markers[i].iMarkerId];
                    // 1. Get Raw Data (Tracking Space)
                    Vector3 localPos = new Vector3((float)markers[i].posX, (float)markers[i].posY, (float)markers[i].posZ);
                    Quaternion localRot = new Quaternion((float)markers[i].rotationX, (float)markers[i].rotationY, (float)markers[i].rotationZ, (float)markers[i].rotationW);

                    // 2. Convert to World Space
                    // We need the XR Origin (Tracking Space Origin). Usually parent of Main Camera.
                    Transform origin = Camera.main.transform.parent;
                    if (origin == null) origin = Camera.main.transform; // Fallback if no parent (unlikely in XR)

                    Vector3 worldPos = origin.TransformPoint(localPos);
                    Quaternion worldRot = origin.rotation * localRot;
                    
                    // --- NEW: Update Environment Position (Center Only) ---
                    if (ScenarioManager.Instance != null)
                    {
                        ScenarioManager.Instance.UpdateEnvironmentPosition(worldPos);
                    }
                    // -----------------------------------------------------

                    // 3. Apply to Object
                    cubeToUpdate.transform.position = worldPos;
                    if (markerIsOnFloor)
                    {
                        // Rotate -90 degrees around X to stand upright relative to floor marker
                        cubeToUpdate.transform.rotation = worldRot * Quaternion.Euler(-90, 0, 0);
                    }
                    else
                    {
                        cubeToUpdate.transform.rotation = worldRot;
                    }

                    Debug.Log("Marker " + markers[i].iMarkerId + " identified, updating position");
                }
                else
                {
                    // Otherwise, instantiate a new game object for the marker
                    GameObject cube = Instantiate(prefab, null, true); // Spawn in world (no parent)
                    
                    // 1. Get Raw Data (Tracking Space)
                    Vector3 localPos = new Vector3((float)markers[i].posX, (float)markers[i].posY, (float)markers[i].posZ);
                    Quaternion localRot = new Quaternion((float)markers[i].rotationX, (float)markers[i].rotationY, (float)markers[i].rotationZ, (float)markers[i].rotationW);

                    // 2. Convert to World Space
                    Transform origin = Camera.main.transform.parent;
                    if (origin == null) origin = Camera.main.transform;

                    Vector3 worldPos = origin.TransformPoint(localPos);
                    Quaternion worldRot = origin.rotation * localRot;

                    // --- NEW: Update Environment Position (Center Only) ---
                    if (ScenarioManager.Instance != null)
                    {
                        ScenarioManager.Instance.UpdateEnvironmentPosition(worldPos);
                    }
                    // -----------------------------------------------------

                    // 3. Apply to Object
                    cube.transform.position = worldPos;
                    if (markerIsOnFloor)
                    {
                         cube.transform.rotation = worldRot * Quaternion.Euler(-90, 0, 0);
                    }
                    else
                    {
                         cube.transform.rotation = worldRot;
                    }

                    Debug.Log("New marker " + markers[i].iMarkerId + " identified, creating prefab");
                    markerObjectList.Add(markers[i].iMarkerId, cube); // Add new marker to the list
                }
            }
        }));
    }

    // Returns the appropriate prefab based on the marker ID
    private GameObject GetPrefabForMarker(int markerId)
    {
        // Calculate prefab index based on marker ID, assuming marker IDs correspond to indices
        int prefabIndex = markerId % prefabArray.Length;
        Debug.Log("Identified Marker: " + markerId + ", returning prefab: " + prefabIndex);
        return prefabArray[prefabIndex]; // Return prefab based on marker ID
    }
}
