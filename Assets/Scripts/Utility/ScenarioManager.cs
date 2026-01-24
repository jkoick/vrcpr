using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using System.Linq;

// Enum for figurine size types
public enum FigurineType
{
    Adult1,
    Adult2,
    Teen,
    Newborn
}

// Serializable class for marker ID to figurine type mapping
[System.Serializable]
public class MarkerMapping
{
    public int markerId;
    public FigurineType figurineType;
}

public class ScenarioManager : MonoBehaviour
{
    private static ScenarioManager _instance;
    public static ScenarioManager Instance
    {
        get
        {
            if (_instance == null)
            {
                _instance = FindObjectOfType<ScenarioManager>();
            }
            return _instance;
        }
    }

    [Header("Marker ID Configuration")]
    [Tooltip("Configure which marker IDs spawn which figurine types")]
    public List<MarkerMapping> markerMappings = new List<MarkerMapping>()
    {
        new MarkerMapping { markerId = 100, figurineType = FigurineType.Adult1 },
        new MarkerMapping { markerId = 101, figurineType = FigurineType.Adult2 },
        new MarkerMapping { markerId = 50, figurineType = FigurineType.Teen },
        new MarkerMapping { markerId = 1, figurineType = FigurineType.Newborn }
    };

    [Header("Victim Prefabs Adult Type 1 - [100]")]
    public GameObject adultMalePrefab;
    public GameObject adultFemalePrefab;

    [Header("Victim Prefabs Adult Type 2 - [101]")]
    public GameObject adult2MalePrefab;
    public GameObject adult2FemalePrefab;

    [Header("Victim Prefabs Teen - [50]")]
    public GameObject teenMalePrefab;
    public GameObject teenFemalePrefab;

    [Header("Victim Prefabs Newborn - [1]")]
    public GameObject newbornMalePrefab;
    public GameObject newbornFemalePrefab;

    [Header("Room Prefabs")]
    [Tooltip("Room 1 Prefab")]
    public GameObject room1Prefab;
    [Tooltip("Room 2 Prefab")]
    public GameObject room2Prefab;
    [Tooltip("Room 3 Prefab")]
    public GameObject room3Prefab;
    
    // Stored Selections
    public string selectedPerson { get; private set; }
    public string selectedRoom { get; private set; }
    public string selectedType { get; private set; }

    private void Awake()
    {
        if (_instance != null && _instance != this)
        {
            Destroy(gameObject);
            return;
        }
        _instance = this;
    }

    public void ResetScenario()
    {
        // No-Op for prefabs?
    }

    public void SetScenario(string type, string room, string person)
    {
        Debug.Log($"ScenarioManager: Setting Scenario - Type: {type}, Room: {room}, Person: {person}");
        selectedType = type;
        selectedRoom = room;
        selectedPerson = person;
        
        // Trigger Spawn now that we have the room info
        SpawnEnvironmentAtStoredPosition();
    }

    // Called by SceneControl
    public void SetType(string type) { selectedType = type; }
    public void SetPerson(string person) 
    { 
        selectedPerson = person; 
        if (MarkerScanning.Instance != null)
        {
            MarkerScanning.Instance.RefreshMarkers();
        }
    }
    public void SetRoom(string room) 
    { 
        selectedRoom = room; 
        SpawnEnvironmentAtStoredPosition();
    }

    // Used by MarkerScanning (legacy - for backward compatibility)
    public GameObject GetSelectedVictimPrefab()
    {
        // Kept for backward compatibility, defaults to adult type 1
        return GetVictimPrefabForMarker(100);
    }

    // Returns the appropriate victim prefab based on marker ID and selected gender
    public GameObject GetVictimPrefabForMarker(int markerId)
    {
        bool isMale = (selectedPerson == "man");

        // Look up the figurine type for this marker ID
        MarkerMapping mapping = markerMappings.FirstOrDefault(m => m.markerId == markerId);

        if (mapping == null)
        {
            Debug.LogWarning($"No mapping found for marker ID {markerId}. Add it to markerMappings in ScenarioManager.");
            return null;
        }

        // Return the appropriate prefab based on figurine type and gender
        switch (mapping.figurineType)
        {
            case FigurineType.Adult1:
                return isMale ? adultMalePrefab : adultFemalePrefab;

            case FigurineType.Adult2:
                return isMale ? adult2MalePrefab : adult2FemalePrefab;

            case FigurineType.Teen:
                return isMale ? teenMalePrefab : teenFemalePrefab;

            case FigurineType.Newborn:
                return isMale ? newbornMalePrefab : newbornFemalePrefab;

            default:
                Debug.LogWarning($"Unknown figurine type {mapping.figurineType} for marker {markerId}");
                return null;
        }
    }

    // Environment Instance Management
    private GameObject currentEnvironmentInstance;
    private Vector3 lastDetectedEnvironmentPosition;
    private bool hasDetectedPosition = false;

    public void UpdateEnvironmentPosition(Vector3 position)
    {
        // Store for later spawning if type not yet selected
        lastDetectedEnvironmentPosition = position;
        hasDetectedPosition = true;

        // 1. Check if we have an instance
        if (currentEnvironmentInstance != null)
        {
            currentEnvironmentInstance.transform.position = position;
            currentEnvironmentInstance.transform.rotation = Quaternion.identity; // Fixed rotation
        }
        else
        {
            // 2. If not, try to spawn one based on selection
            // Only if we actually have a selection!
            if (!string.IsNullOrEmpty(selectedRoom)) 
            {
                SpawnEnvironmentAtStoredPosition();
            }
        }
    }

    public void SpawnEnvironmentAtStoredPosition()
    {
        if (!hasDetectedPosition) return;

        // Clean up previous if exists
        ClearEnvironment();

        GameObject prefab = GetSelectedEnvironmentPrefab();
        if (prefab != null)
        {
            Debug.Log($"ScenarioManager: Spawning Environment {prefab.name} at {lastDetectedEnvironmentPosition}");
            currentEnvironmentInstance = Instantiate(prefab, lastDetectedEnvironmentPosition, Quaternion.identity);
        }
        else
        {
             // This is fine if "street" or "hospital" maps to null or if selection is invalid
             Debug.LogWarning($"ScenarioManager: No prefab found for room '{selectedRoom}'");
        }
    }

    public void ClearEnvironment()
    {
        if (currentEnvironmentInstance != null)
        {
            Destroy(currentEnvironmentInstance);
            currentEnvironmentInstance = null;
        }
    }

    private void SetLayerRecursively(GameObject obj, int newLayer)
    {
        if (obj == null) return;
        obj.layer = newLayer;

        foreach (Transform child in obj.transform)
        {
            if (child == null) continue;
            SetLayerRecursively(child.gameObject, newLayer);
        }
    }

    public GameObject GetSelectedEnvironmentPrefab()
    {
        switch (selectedRoom)
        {
            case "hospital": return room1Prefab;
            case "street": return room2Prefab;
            case "room3": return room3Prefab;
            default: 
                Debug.LogWarning($"ScenarioManager: Unknown room type '{selectedRoom}'");
                return null; 
        }
    }
}
