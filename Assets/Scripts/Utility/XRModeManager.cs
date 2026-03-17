using System.Collections;
using System.Collections.Generic;
using Unity.XR.PXR; // Pico SDK
using UnityEngine;
using UnityEngine.Rendering;

public class XRModeManager : MonoBehaviour
{
    private static XRModeManager _instance;
    public static XRModeManager Instance
    {
        get
        {
            if (_instance == null)
            {
                _instance = FindObjectOfType<XRModeManager>();
            }
            return _instance;
        }
    }

    [Header("Camera Setup")]
    [Tooltip("The Main Camera to control.")]
    public Camera mainCamera;

    [Header("Visibility Masks")]
    [Tooltip("Which layers to show in VR Mode. Default: Everything.")]
    public LayerMask vrMask = -1; // Default -1 = Everything
    
    [Tooltip("Which layers to show in AR Mode. Default: Everything.")]
    public LayerMask arMask = -1; // Default -1 = Everything

    [Header("Settings")]
    [Tooltip("If true, use PXR_Boundary.EnableSeeThroughManual.")]
    public bool usePicoPassthroughApi = true;

    [Header("Lighting")]
    [Tooltip("Directional Light to use in AR Mode ('Sun').")]
    public Light arSunLight;

    // Store original environment settings
    private AmbientMode originalAmbientMode;
    private Color originalAmbientColor;
    private float originalAmbientIntensity;

    private void Awake()
    {
        if (_instance != null && _instance != this)
        {
            Destroy(gameObject);
            return;
        }
        _instance = this;
        
        if (mainCamera == null)
        {
            mainCamera = Camera.main;
        }

        // Store RenderSettings early
        originalAmbientMode = RenderSettings.ambientMode;
        originalAmbientColor = RenderSettings.ambientLight;
        originalAmbientIntensity = RenderSettings.ambientIntensity;
    }

    /// <summary>
    /// Sets the mode to 'vr' or 'ar'.
    /// </summary>
    /// <param name="mode">"vr" or "ar"</param>
    public void SetMode(string mode)
    {
        Debug.Log($"XRModeManager: Setting Mode to {mode}");
        
        if (mainCamera == null)
        {
            Debug.LogError("XRModeManager: Main Camera not assigned!");
            return;
        }

        switch (mode.ToLower())
        {
            case "ar":
                EnableAR();
                break;
            case "vr":
                EnableVR();
                break;
            default:
                Debug.LogWarning($"XRModeManager: Unknown mode '{mode}', defaulting to VR.");
                EnableVR();
                break;
        }
    }

    private void EnableAR()
    {
        // 1. Enable Passthrough API (Pico)
        if (usePicoPassthroughApi)
        {
             try
             {
                 PXR_Boundary.EnableSeeThroughManual(true);
             }
             catch (System.Exception e)
             {
                 Debug.LogWarning($"PXR_Boundary error: {e.Message}");
             }
        }

        // 2. Camera Background -> Transparent
        mainCamera.clearFlags = CameraClearFlags.SolidColor;
        mainCamera.backgroundColor = new Color(0, 0, 0, 0); // Overlay on Passthrough

        // 3. Culling Mask -> Use explicit AR Mask, BUT forcefully exclude "Environment" layer
        int envLayer = LayerMask.NameToLayer("Environment");
        if (envLayer != -1)
        {
            mainCamera.cullingMask = arMask & ~(1 << envLayer);
        }
        else
        {
            mainCamera.cullingMask = arMask;
        }

        // 4. Handle Lighting Transitions
        if (arSunLight != null) arSunLight.enabled = true;

        // Strip environment (and its lights) via ScenarioManager
        if (ScenarioManager.Instance != null)
        {
            ScenarioManager.Instance.SetEnvironmentActive(false);
        }

        // Neutral Ambient for AR
        RenderSettings.ambientMode = AmbientMode.Flat;
        RenderSettings.ambientLight = new Color(0.5f, 0.5f, 0.5f); // Soft Mid-Gray
        
        Debug.Log("XRModeManager: AR Enabled. Mask applied (Environment hidden). AR Sun ACTIVE.");
    }

    private void EnableVR()
    {
        // 1. Disable Passthrough API
        if (usePicoPassthroughApi)
        {
             try
             {
                 PXR_Boundary.EnableSeeThroughManual(false);
             }
             catch (System.Exception) { }
        }

        // 2. Camera Background -> Skybox
        mainCamera.clearFlags = CameraClearFlags.Skybox;
        mainCamera.backgroundColor = new Color(0.1f, 0.1f, 0.1f, 1f);

        // 3. Culling Mask -> Use explicit VR Mask
        mainCamera.cullingMask = vrMask;

        // 4. Restore Lighting
        if (arSunLight != null) arSunLight.enabled = false;

        // Restore environment (and its lights)
        if (ScenarioManager.Instance != null)
        {
            ScenarioManager.Instance.SetEnvironmentActive(true);
        }

        // Restore original atmosphere
        RenderSettings.ambientMode = originalAmbientMode;
        RenderSettings.ambientLight = originalAmbientColor;
        RenderSettings.ambientIntensity = originalAmbientIntensity;

        Debug.Log("XRModeManager: VR Enabled. Mask applied. Environment and Original Lighting RESTORED.");
    }
}
