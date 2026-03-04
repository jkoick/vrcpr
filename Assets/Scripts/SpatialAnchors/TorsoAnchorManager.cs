using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Unity.XR.PXR;
using UnityEngine.InputSystem;
using System;

public class TorsoAnchorManager : MonoBehaviour
{
    public static TorsoAnchorManager Instance { get; private set; }
    public bool HasPlacedAnchor => currentTorso != null;

    [Header("Prefabs & Previews")]
    [SerializeField]
    private GameObject anchorPreview; // Shown on the left controller while hovering
    [SerializeField]
    private GameObject anchorPrefab; // The visual pivot guide dropped on the ground
    // torsoPrefab removed in favor of ScenarioManager selection

    // Input actions created at runtime with hardcoded PICO bindings
    private InputAction placeAction;
    private InputAction deleteAction;

    [Header("Torso Anchor Logic")]
    [SerializeField]
    private Transform xrOrigin; // Used to detect the floor level

    private bool anchorProviderState = false;
    private Dictionary<ulong, Transform> anchorMap = new Dictionary<ulong, Transform>();
    private Stack<(GameObject, ulong)> objectStack = new Stack<(GameObject, ulong)>();
    
    // State Tracking
    private int torsoAnchorSequence = 0;
    private GameObject currentTorso;
    private Vector3 firstAnchorPoint;
    private bool isRotatingTorso = false;

    private void Awake()
    {
        if (Instance != null && Instance != this) Destroy(this);
        else Instance = this;
    }

    private void Start()
    {
        PXR_Manager.EnableVideoSeeThrough = true;
        StartAnchorProvider();
        
        // Auto-detect the floor level if the user didn't assign an XR Origin
        if (xrOrigin == null)
        {
            var origin = FindObjectOfType<Unity.XR.CoreUtils.XROrigin>();
            if (origin != null)
            {
                xrOrigin = origin.transform;
            }
        }
    }

    private void OnApplicationPause(bool pause)
    {
        // if not paused, enable seethrough
        PXR_Manager.EnableVideoSeeThrough = !pause;
    }

    private void Update()
    {
        // Enforce preview visibility relative to SpawnVictim step
        if (anchorPreview != null)
        {
            if (SceneControl.Instance == null || SceneControl.Instance.currentStep != SceneControl.MenuStep.SpawnVictim)
            {
                if (anchorPreview.activeSelf) anchorPreview.SetActive(false);
            }
        }

        if (isRotatingTorso && currentTorso != null)
        {
            // Calculate direction from the first anchor to the current controller position
            Vector3 targetPosition = anchorPreview.transform.position;
            Vector3 direction = targetPosition - firstAnchorPoint;
            
            // Lock rotation to Y-axis strictly (keep torso flat on the ground)
            direction.y = 0;

            if (direction != Vector3.zero)
            {
                currentTorso.transform.rotation = Quaternion.LookRotation(direction);
            }
        }
    }

    private void OnEnable()
    {
        // Create actions at runtime with XRController bindings (PICO registers as generic XRController)
        placeAction = new InputAction("LeftGripAnchor", InputActionType.Button, "<XRController>{LeftHand}/{GripButton}");
        deleteAction = new InputAction("LeftPrimaryDeleteLast", InputActionType.Button, "<XRController>{LeftHand}/{PrimaryButton}");

        placeAction.started += OnPlaceAnchorPressed;
        placeAction.canceled += OnPlaceAnchorReleased;
        deleteAction.started += OnDeleteAnchorPressed;

        placeAction.Enable();
        deleteAction.Enable();

        Debug.Log($"[TorsoAnchorManager] Runtime actions ENABLED. Place bindings: {placeAction.bindings.Count}, Delete bindings: {deleteAction.bindings.Count}");
    }

    private void OnDisable()
    {
        if (placeAction != null)
        {
            placeAction.started -= OnPlaceAnchorPressed;
            placeAction.canceled -= OnPlaceAnchorReleased;
            placeAction.Disable();
            placeAction.Dispose();
            placeAction = null;
        }

        if (deleteAction != null)
        {
            deleteAction.started -= OnDeleteAnchorPressed;
            deleteAction.Disable();
            deleteAction.Dispose();
            deleteAction = null;
        }
    }

    private async void StartAnchorProvider()
    {
        // Retry up to 3 times with a delay — the provider may need time after app launch
        for (int attempt = 1; attempt <= 3; attempt++)
        {
            Debug.Log($"[TorsoAnchorManager] StartSenseDataProvider attempt {attempt}/3...");
            var result = await PXR_MixedReality.StartSenseDataProvider(PxrSenseDataProviderType.SpatialAnchor);
            Debug.Log($"[TorsoAnchorManager] StartSenseDataProvider result: {result}");

            if (result == PxrResult.SUCCESS)
            {
                anchorProviderState = true;
                Debug.Log("[TorsoAnchorManager] Spatial Anchor Provider started successfully!");
                return;
            }

            Debug.LogWarning($"[TorsoAnchorManager] Attempt {attempt} failed with: {result}. Retrying in 2s...");
            await System.Threading.Tasks.Task.Delay(2000);
        }

        Debug.LogWarning("[TorsoAnchorManager] Spatial Anchor Provider failed after 3 attempts. Objects will be placed WITHOUT spatial anchors.");
    }

    private void OnPlaceAnchorPressed(InputAction.CallbackContext cb)
    {
        if (SceneControl.Instance == null || SceneControl.Instance.currentStep != SceneControl.MenuStep.SpawnVictim) return;

        Debug.Log("[TorsoAnchorManager] >>> GRIP PRESSED <<<");
        // Show preview object on the controller
        if (anchorPreview != null)
        {
            anchorPreview.SetActive(true);
        }
        
        if (torsoAnchorSequence >= 1 && currentTorso != null)
        {
            // Begin live rotating the torso based on controller position
            isRotatingTorso = true;
        }
    }

    private void OnPlaceAnchorReleased(InputAction.CallbackContext cb)
    {
        if (SceneControl.Instance == null || SceneControl.Instance.currentStep != SceneControl.MenuStep.SpawnVictim) return;

        Debug.Log("[TorsoAnchorManager] >>> GRIP RELEASED <<<");
        if (isRotatingTorso)
        {
            // Stop live rotation
            isRotatingTorso = false;
        }
        else if (torsoAnchorSequence == 0)
        {
            // First click: Create the torso anchor at the floor level
            CreateTorsoAnchor(anchorPreview, anchorPrefab);
        }
    }

    private void OnDeleteAnchorPressed(InputAction.CallbackContext cb)
    {
        if (SceneControl.Instance == null || SceneControl.Instance.currentStep != SceneControl.MenuStep.SpawnVictim) return;

        Debug.Log("[TorsoAnchorManager] >>> DELETE PRESSED <<<");
        DeleteLastObject();
    }

    private async void CreateTorsoAnchor(GameObject previewObj, GameObject prefab)
    {

        Transform point = previewObj.transform;
        
        // Determine Floor Y position
        float floorY = xrOrigin != null ? xrOrigin.position.y : 0f;
        Vector3 spawnPosition = new Vector3(point.position.x, floorY, point.position.z);
        
        // Default rotation looking forward along Z axis
        Quaternion initialRotation = Quaternion.Euler(0, point.rotation.eulerAngles.y, 0);

        ulong anchorHandle = UInt64.MinValue;

        if (anchorProviderState)
        {
            var result = await PXR_MixedReality.CreateSpatialAnchorAsync(spawnPosition, initialRotation);
            Debug.Log($"[TorsoAnchorManager] CreateSpatialAnchor result: {result.result}");
            if (result.result == PxrResult.SUCCESS)
            {
                anchorHandle = result.anchorHandle;
            }
            else
            {
                Debug.LogWarning($"[TorsoAnchorManager] Spatial anchor creation failed ({result.result}), placing object without anchor.");
            }
        }
        else
        {
            Debug.Log("[TorsoAnchorManager] No anchor provider — placing object directly.");
        }

        // Instantiate the visual anchor guide (the pivot visual)
        GameObject anchorVisual = Instantiate(prefab, spawnPosition, initialRotation);
        Debug.Log($"[TorsoAnchorManager] Placed anchor visual at {spawnPosition}");
        
        // Instantiate the Torso object (character model) based on selection
        GameObject selectedPrefab = null;
        if (ScenarioManager.Instance != null)
        {
            selectedPrefab = ScenarioManager.Instance.GetSelectedVictimPrefab();
        }

        if (selectedPrefab != null)
        {
            currentTorso = Instantiate(selectedPrefab, spawnPosition, initialRotation);
        }
        else
        {
            Debug.LogWarning("[TorsoAnchorManager] No selected victim prefab found. Using anchorVisual as torso fallback.");
            currentTorso = anchorVisual;
        }

        firstAnchorPoint = currentTorso.transform.position;
        torsoAnchorSequence = 1;
        
        // Setup the environment around this anchor point ONLY ON THE FIRST CLICK
        if (ScenarioManager.Instance != null)
        {
            ScenarioManager.Instance.UpdateEnvironmentPosition(spawnPosition);
        }
        
        if (anchorHandle != UInt64.MinValue)
        {
            anchorMap.Add(anchorHandle, anchorVisual.transform);
        }
        
        // Attach the torso as a child of the anchor visual so they stay bundled
        if (currentTorso != anchorVisual)
        {
            currentTorso.transform.SetParent(anchorVisual.transform);
        }
        
        // Keep track for deletion
        objectStack.Push((anchorVisual, anchorHandle));
        
        if (previewObj != null)
        {
            previewObj.SetActive(false);
        }
    }

    public void ClearAllAnchors()
    {
        while (objectStack.Count > 0)
        {
            DeleteLastObject();
        }
    }

    // Delete the last instantiated object
    private void DeleteLastObject()
    {
        if(objectStack.Count > 0)
        {
            var lastObject = objectStack.Pop();
            if (lastObject.Item2 != UInt64.MinValue)
            {
                var result = PXR_MixedReality.DestroyAnchor(lastObject.Item2);
                Debug.Log($"Destroying Spatial Anchor - {result.ToString()}");
            }

            // If the object being deleted is our active Torso Pivot, reset the sequence!
            if (currentTorso != null && (lastObject.Item1 == currentTorso || currentTorso.transform.IsChildOf(lastObject.Item1.transform)))
            {
                currentTorso = null;
                torsoAnchorSequence = 0;
            }

            GameObject.Destroy(lastObject.Item1);
            anchorMap.Remove(lastObject.Item2);
        }
    }
}
