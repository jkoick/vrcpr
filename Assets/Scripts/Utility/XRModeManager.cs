using System.Collections;
using System.Collections.Generic;
using Unity.XR.PXR; // Pico SDK
using UnityEngine;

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
            // Remove Environment layer from the mask
            mainCamera.cullingMask = arMask & ~(1 << envLayer);
        }
        else
        {
            mainCamera.cullingMask = arMask;
        }
        
        Debug.Log("XRModeManager: AR Enabled. Mask applied (Environment hidden).");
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

        Debug.Log("XRModeManager: VR Enabled. Mask applied.");
    }
}
