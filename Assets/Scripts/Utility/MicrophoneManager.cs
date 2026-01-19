using UnityEngine;

public class MicrophoneManager : MonoBehaviour
{
    public static MicrophoneManager Instance;

    [Tooltip("Sensitivity required to trigger a shout (0.0 to 1.0)")]
    public float sensitivity = 0.05f; // LOWERED DEFAULT
    [Tooltip("How long to average the volume sample")]
    public int sampleWindow = 64;
    public bool showDebugOnUI = true; // Visual Debug

    private AudioClip micClip;
    private string selectedDevice;
    private bool isInitialized = false;

    private void Awake()
    {
        if (Instance == null) Instance = this;
    }

    private void OnEnable()
    {
        // Force lower sensitivity if it was high (helper for user)
        if (sensitivity > 0.1f) sensitivity = 0.05f;
    }

    private void Start()
    {
#if UNITY_ANDROID
        if (!UnityEngine.Android.Permission.HasUserAuthorizedPermission(UnityEngine.Android.Permission.Microphone))
        {
            UnityEngine.Android.Permission.RequestUserPermission(UnityEngine.Android.Permission.Microphone);
        }
#endif
        InitializeMicrophone();
    }

    private void InitializeMicrophone()
    {
        // Debug: List all devices
        foreach (var device in Microphone.devices)
        {
            Debug.Log($"[MicrophoneManager] Found Device: {device}");
        }

        if (Microphone.devices.Length > 0)
        {
            // Use null for default device (safer on Android)
            selectedDevice = null; 
            micClip = Microphone.Start(selectedDevice, true, 2, 44100);
            isInitialized = true;
            Debug.Log($"[MicrophoneManager] Microphone Initialized (Default)");
        }
        else
        {
            Debug.LogWarning("[MicrophoneManager] No Microphone detected!");
        }
    }

    private void Update()
    {
        if (!isInitialized) return;

        float loudness = GetLoudnessFromMicrophone();
        
        // VISUAL DEBUG UI
        if (showDebugOnUI && CPRScenarioManager.Instance != null && CPRScenarioManager.Instance.instructionText != null)
        {
             string currentText = CPRScenarioManager.Instance.instructionText.text;
             // Strip previous debug tag
             int tagIndex = currentText.IndexOf("\n[Mic:");
             if (tagIndex != -1) currentText = currentText.Substring(0, tagIndex);
             
             // Append new
             string color = loudness > sensitivity ? "green" : "red";
             CPRScenarioManager.Instance.instructionText.text = $"{currentText}\n[Mic: <color={color}>{loudness:F3}</color> / {sensitivity}]";
        }

        // Logic
        if (loudness > sensitivity)
        {
            Debug.Log($"[MicrophoneManager] Shout Triggered! ({loudness:F4} > {sensitivity})");
            // Trigger Shout Event in Scenario
            if (CPRScenarioManager.Instance != null && CPRScenarioManager.Instance.CurrentState == CPRScenarioManager.CPRState.ResponseCheck)
            {
                CPRScenarioManager.Instance.RegisterShout();
            }
        }
    }


    private float GetLoudnessFromMicrophone()
    {
        return GetLoudnessFromAudioClip(Microphone.GetPosition(selectedDevice), micClip);
    }

    private float GetLoudnessFromAudioClip(int clipPosition, AudioClip clip)
    {
        int startPosition = clipPosition - sampleWindow;
        if (startPosition < 0) return 0;

        float[] waveData = new float[sampleWindow];
        clip.GetData(waveData, startPosition);

        float totalLoudness = 0;
        for (int i = 0; i < sampleWindow; i++)
        {
            totalLoudness += Mathf.Abs(waveData[i]);
        }

        return totalLoudness / sampleWindow;
    }
}
