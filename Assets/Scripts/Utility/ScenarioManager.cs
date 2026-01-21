using System.Collections;
using System.Collections.Generic;
using UnityEngine;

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

    [Header("Victim Prefabs")]
    [Tooltip("The Male Character Prefab")]
    public GameObject manPrefab;
    [Tooltip("The Female Character Prefab")]
    public GameObject womanPrefab;
    [Tooltip("The Child Character Prefab")]
    public GameObject childPrefab;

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
    }

    // Called by SceneControl
    public void SetType(string type) { selectedType = type; }
    public void SetPerson(string person) { selectedPerson = person; }
    public void SetRoom(string room) { selectedRoom = room; }

    // Used by MarkerScanning
    public GameObject GetSelectedVictimPrefab()
    {
        switch (selectedPerson)
        {
            case "man": return manPrefab;
            case "woman": return womanPrefab;
            case "child": return childPrefab;
            default: return manPrefab; // Default fallback
        }
    }

    // Environment Instance Management
    private GameObject currentEnvironmentInstance;

    public void UpdateEnvironmentPosition(Vector3 position)
    {
        // 1. Check if we have an instance
        if (currentEnvironmentInstance != null)
        {
            currentEnvironmentInstance.transform.position = position;
            currentEnvironmentInstance.transform.rotation = Quaternion.identity; // Fixed rotation
        }
        else
        {
            // 2. If not, try to spawn one based on selection
            GameObject prefab = GetSelectedEnvironmentPrefab();
            if (prefab != null)
            {
                currentEnvironmentInstance = Instantiate(prefab, position, Quaternion.identity);
            }
        }
    }

    public GameObject GetSelectedEnvironmentPrefab()
    {
        switch (selectedRoom)
        {
            case "room1": return room1Prefab;
            case "room2": return room2Prefab;
            case "room3": return room3Prefab;
            default: return null; // No Room
        }
    }
}
