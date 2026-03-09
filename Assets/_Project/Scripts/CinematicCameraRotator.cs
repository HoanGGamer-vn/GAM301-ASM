using UnityEngine;

/// <summary>
/// Smoothly rotates the camera around its Y-axis to create a cinematic panning effect.
/// Perfect for main menu backgrounds showing off procedural terrain.
/// Attach to the Main Camera in your scene.
/// </summary>
public class CinematicCameraRotator : MonoBehaviour
{
    [Header("Rotation Settings")]
    [Tooltip("Rotation speed in degrees per second")]
    [Range(0.1f, 20f)]
    [SerializeField] private float rotationSpeed = 2f;

    [Tooltip("If true, rotates around camera's own position. If false, rotates around a pivot point.")]
    [SerializeField] private bool rotateAroundSelf = true;

    [Header("Pivot Settings (if not rotating around self)")]
    [Tooltip("Point in world space to rotate around")]
    [SerializeField] private Transform pivotPoint;

    [Tooltip("Distance from pivot point (only used if pivot point is set)")]
    [SerializeField] private float orbitRadius = 10f;

    [Header("Optional Settings")]
    [Tooltip("Smoothly ease in/out at start and end of rotation")]
    [SerializeField] private bool smoothRotation = true;

    [Tooltip("Pause rotation briefly at intervals (creates more dramatic effect)")]
    [SerializeField] private bool enablePauses = false;

    [SerializeField] private float pauseDuration = 1f;
    [SerializeField] private float pauseInterval = 5f;

    private float currentRotation = 0f;
    private float pauseTimer = 0f;
    private bool isPaused = false;

    private void Start()
    {
        // Initialize rotation with current Y rotation
        currentRotation = transform.eulerAngles.y;

        // If using pivot mode but no pivot is set, create one at current position
        if (!rotateAroundSelf && pivotPoint == null)
        {
            GameObject pivot = new GameObject("CameraPivot");
            pivot.transform.position = transform.position;
            pivotPoint = pivot.transform;
        }
    }

    private void Update()
    {
        // Handle pause logic
        if (enablePauses)
        {
            HandlePauses();
            if (isPaused) return;
        }

        // Calculate rotation delta
        float rotationDelta = rotationSpeed * Time.deltaTime;

        // Apply smooth rotation if enabled
        if (smoothRotation)
        {
            rotationDelta *= Mathf.Sin(Time.time * 0.5f) * 0.5f + 0.5f; // Smooth sine wave
        }

        // Update rotation
        currentRotation += rotationDelta;

        // Apply rotation based on mode
        if (rotateAroundSelf)
        {
            RotateAroundSelf();
        }
        else
        {
            RotateAroundPivot();
        }
    }

    /// <summary>
    /// Rotates the camera around its own Y-axis.
    /// </summary>
    private void RotateAroundSelf()
    {
        // Maintain current X and Z rotation, only change Y
        Vector3 currentEuler = transform.eulerAngles;
        transform.eulerAngles = new Vector3(currentEuler.x, currentRotation, currentEuler.z);
    }

    /// <summary>
    /// Rotates the camera around a pivot point in a circular orbit.
    /// </summary>
    private void RotateAroundPivot()
    {
        if (pivotPoint == null) return;

        // Calculate position on circle
        float radians = currentRotation * Mathf.Deg2Rad;
        float x = Mathf.Sin(radians) * orbitRadius;
        float z = Mathf.Cos(radians) * orbitRadius;

        // Position camera
        transform.position = pivotPoint.position + new Vector3(x, transform.position.y - pivotPoint.position.y, z);

        // Look at pivot
        transform.LookAt(pivotPoint);
    }

    /// <summary>
    /// Handles pause intervals for more dramatic camera movement.
    /// </summary>
    private void HandlePauses()
    {
        pauseTimer += Time.deltaTime;

        if (isPaused)
        {
            if (pauseTimer >= pauseDuration)
            {
                isPaused = false;
                pauseTimer = 0f;
            }
        }
        else
        {
            if (pauseTimer >= pauseInterval)
            {
                isPaused = true;
                pauseTimer = 0f;
            }
        }
    }

    /// <summary>
    /// Set rotation speed at runtime (useful for UI controls).
    /// </summary>
    public void SetRotationSpeed(float speed)
    {
        rotationSpeed = Mathf.Clamp(speed, 0.1f, 20f);
    }

    /// <summary>
    /// Pause or resume rotation.
    /// </summary>
    public void SetPaused(bool paused)
    {
        isPaused = paused;
    }

#if UNITY_EDITOR
    private void OnDrawGizmosSelected()
    {
        // Visualize pivot point and orbit radius in editor
        if (!rotateAroundSelf && pivotPoint != null)
        {
            Gizmos.color = Color.yellow;
            Gizmos.DrawWireSphere(pivotPoint.position, orbitRadius);
            Gizmos.DrawLine(transform.position, pivotPoint.position);
        }
    }
#endif
}
