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
                    cubeToUpdate.transform.position = new Vector3(
                        (float)markers[i].posX, (float)markers[i].posY, (float)markers[i].posZ);
                    cubeToUpdate.transform.rotation = new Quaternion(
                        (float)markers[i].rotationX, (float)markers[i].rotationY,
                        (float)markers[i].rotationZ, (float)markers[i].rotationW);

                    Debug.Log("Marker " + markers[i].iMarkerId + " identified, updating position");
                }
                else
                {
                    // Otherwise, instantiate a new game object for the marker
                    GameObject cube = Instantiate(prefab, null, true);
                    cube.transform.position = new Vector3(
                        (float)markers[i].posX, (float)markers[i].posY, (float)markers[i].posZ);
                    cube.transform.rotation = new Quaternion(
                        (float)markers[i].rotationX, (float)markers[i].rotationY,
                        (float)markers[i].rotationZ, (float)markers[i].rotationW);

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
