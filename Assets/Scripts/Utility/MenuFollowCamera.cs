using UnityEngine;

/// <summary>
/// Makes the menu smoothly follow the player's view in VR
/// </summary>
public class MenuFollowCamera : MonoBehaviour
{
    [Header("Follow Settings")]
    [Tooltip("Camera to follow (usually Main Camera)")]
    public Transform targetCamera;

    [Tooltip("Distance from camera")]
    public float distanceFromCamera = 2.5f;

    [Tooltip("Height offset from camera (0 = eye level)")]
    public float heightOffset = -0.3f;

    [Header("Smooth Following")]
    [Tooltip("How smoothly the menu follows (lower = smoother but slower)")]
    [Range(0.1f, 10f)]
    public float positionSmoothSpeed = 5f;

    [Tooltip("How smoothly the menu rotates (lower = smoother but slower)")]
    [Range(0.1f, 10f)]
    public float rotationSmoothSpeed = 7f;

    [Header("Activation Behavior")]
    [Tooltip("Snap to position when menu is first activated")]
    public bool snapOnEnable = true;

    [Tooltip("Only update position when player turns significantly")]
    public bool onlyFollowOnLargeTurns = false;

    [Tooltip("Angle threshold for large turns (degrees)")]
    public float angleTurnThreshold = 30f;

    private Vector3 targetPosition;
    private Quaternion targetRotation;
    private bool isFirstFrame = true;
    private Quaternion lastCameraRotation;

    void Start()
    {
        // Find main camera if not assigned
        if (targetCamera == null)
        {
            Camera mainCam = Camera.main;
            if (mainCam != null)
            {
                targetCamera = mainCam.transform;
            }
            else
            {
                Debug.LogError("MenuFollowCamera: No camera found! Please assign targetCamera.");
                enabled = false;
                return;
            }
        }

        lastCameraRotation = targetCamera.rotation;
    }

    void OnEnable()
    {
        isFirstFrame = true;
    }

    void Update()
    {
        if (targetCamera == null)
            return;

        // Calculate target position
        CalculateTargetTransform();

        // Check if we should update position
        bool shouldUpdate = true;

        if (onlyFollowOnLargeTurns && !isFirstFrame)
        {
            float angleChange = Quaternion.Angle(lastCameraRotation, targetCamera.rotation);
            shouldUpdate = angleChange > angleTurnThreshold;

            if (shouldUpdate)
            {
                lastCameraRotation = targetCamera.rotation;
            }
        }

        // Apply smooth following or snap
        if (isFirstFrame && snapOnEnable)
        {
            // Snap to position immediately
            transform.position = targetPosition;
            transform.rotation = targetRotation;
            isFirstFrame = false;
        }
        else if (shouldUpdate)
        {
            // Smooth follow
            transform.position = Vector3.Lerp(
                transform.position,
                targetPosition,
                positionSmoothSpeed * Time.deltaTime
            );

            transform.rotation = Quaternion.Slerp(
                transform.rotation,
                targetRotation,
                rotationSmoothSpeed * Time.deltaTime
            );
        }
    }

    void CalculateTargetTransform()
    {
        // Get camera forward direction (only horizontal plane)
        Vector3 cameraForward = targetCamera.forward;
        cameraForward.y = 0;
        cameraForward.Normalize();

        // Calculate position in front of camera
        Vector3 cameraPosition = targetCamera.position;
        targetPosition = cameraPosition + cameraForward * distanceFromCamera;
        targetPosition.y = cameraPosition.y + heightOffset;

        // Calculate rotation to face camera (menu faces toward camera)
        Vector3 directionFromCamera = targetPosition - cameraPosition;
        directionFromCamera.y = 0; // Keep menu upright
        directionFromCamera.Normalize();

        if (directionFromCamera != Vector3.zero)
        {
            targetRotation = Quaternion.LookRotation(directionFromCamera);
        }
    }

    // Draw gizmo in editor to visualize menu position
    void OnDrawGizmosSelected()
    {
        if (targetCamera == null)
        {
            Camera mainCam = Camera.main;
            if (mainCam != null)
                targetCamera = mainCam.transform;
        }

        if (targetCamera != null)
        {
            CalculateTargetTransform();

            Gizmos.color = Color.cyan;
            Gizmos.DrawWireSphere(targetPosition, 0.1f);
            Gizmos.DrawLine(targetCamera.position, targetPosition);
        }
    }
}
