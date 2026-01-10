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

    [Header("Characters")]
    [Tooltip("The Male Character GameObject")]
    public GameObject characterMale;
    [Tooltip("The Female Character GameObject")]
    public GameObject characterFemale;
    // Child model not available yet, but placeholder if needed
    [Tooltip("The Child Character GameObject (Optional/Placeholder)")]
    public GameObject characterChild;

    [Header("Rooms")]
    [Tooltip("Room 1 GameObject")]
    public GameObject room1;
    [Tooltip("Room 2 GameObject")]
    public GameObject room2;
    [Tooltip("Room 3 GameObject")]
    public GameObject room3;

    private void Awake()
    {
        if (_instance != null && _instance != this)
        {
            Destroy(gameObject);
            return;
        }
        _instance = this;
        
        // Ensure everything is hidden or in default state on start?
        // Or wait for menu? 
        // Typically we might want to hide optional chars initially.
        ResetScenario();
    }

    public void ResetScenario()
    {
        if (characterMale) characterMale.SetActive(false);
        if (characterFemale) characterFemale.SetActive(false);
        if (characterChild) characterChild.SetActive(false);

        // Rooms might stay active or default? Let's assume we hide specific rooms if they are mutually exclusive.
        // If rooms are additive or persistent, we might handle them differently.
        // For now, let's assume they are mutually exclusive.
        if (room1) room1.SetActive(false);
        if (room2) room2.SetActive(false);
        if (room3) room3.SetActive(false);
    }

    public void SetScenario(string type, string room, string person)
    {
        Debug.Log($"ScenarioManager: Setting Scenario - Type: {type}, Room: {room}, Person: {person}");
        SetType(type);
        SetRoom(room);
        SetPerson(person);
    }

    public void SetType(string type)
    {
        // Placeholder for Logic
        // Maybe enable specific props for KPR vs AED?
        // For now just log
    }

    public void SetPerson(string person)
    {
        if (string.IsNullOrEmpty(person)) return;

        // Disable all first
        if (characterMale) characterMale.SetActive(false);
        if (characterFemale) characterFemale.SetActive(false);
        if (characterChild) characterChild.SetActive(false);

        switch (person)
        {
            case "man":
                if (characterMale) characterMale.SetActive(true);
                else Debug.LogWarning("ScenarioManager: Male Character not assigned.");
                break;
            case "woman":
                if (characterFemale) characterFemale.SetActive(true);
                else Debug.LogWarning("ScenarioManager: Female Character not assigned.");
                break;
            case "child":
                if (characterChild) characterChild.SetActive(true);
                else Debug.LogWarning("ScenarioManager: Child Character not assigned/available.");
                break;
            default:
                Debug.LogWarning($"ScenarioManager: Unknown person type '{person}'");
                break;
        }
    }

    public void SetRoom(string room)
    {
        if (string.IsNullOrEmpty(room)) return;

        // Disable all first
        if (room1) room1.SetActive(false);
        if (room2) room2.SetActive(false);
        if (room3) room3.SetActive(false);

        switch (room)
        {
            case "room1":
                if (room1) room1.SetActive(true);
                break;
            case "room2":
                if (room2) room2.SetActive(true);
                break;
            case "room3":
                if (room3) room3.SetActive(true);
                break;
             default:
                if (!string.IsNullOrEmpty(room)) Debug.LogWarning($"ScenarioManager: Unknown room '{room}'");
                break;
        }
    }
}
