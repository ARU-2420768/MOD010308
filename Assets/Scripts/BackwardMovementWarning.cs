using TMPro;
using UnityEngine;

public class BackwardMovementWarning : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private Camera arCamera;
    [SerializeField] private GameObject warningRoot;
    [SerializeField] private TMP_Text warningLabel;

    [Header("Warning Message")]
    [SerializeField] private string warningMessage = "WARNING: Moving backwards — check behind you";

    [Header("Detection Tuning")]
    [Tooltip("Minimum horizontal speed (m/s) before checking direction. Higher values ignore AR tracking jitter.")]
    [SerializeField] private float minSpeed = 0.30f;

    [Tooltip("Dot product threshold against horizontal camera forward. Values below -0.35 count as moving backward.")]
    [SerializeField] private float backwardDotThreshold = -0.35f;

    [Tooltip("How long (seconds) the warning stays visible after a backward step is detected.")]
    [SerializeField] private float holdDuration = 0.45f;

    [Header("Optional Haptics")]
    [SerializeField] private bool vibrateOnWarning = false;
    [SerializeField] private float vibrateCooldown = 1.5f;

    private Vector3 previousPosition;
    private bool hasPreviousPosition;
    private float visibleTimer;
    private float lastVibrateTime = -999f;

    private void Awake()
    {
        if (arCamera == null)
            arCamera = Camera.main;

        if (warningLabel != null && !string.IsNullOrEmpty(warningMessage))
            warningLabel.text = warningMessage;

        SetWarningActive(false);
    }

    private void OnEnable()
    {
        hasPreviousPosition = false;
        visibleTimer = 0f;
        SetWarningActive(false);
    }

    private void Update()
    {
        Camera cam = arCamera != null ? arCamera : Camera.main;
        if (cam == null)
            return;

        Vector3 currentPosition = cam.transform.position;
        if (!hasPreviousPosition)
        {
            previousPosition = currentPosition;
            hasPreviousPosition = true;
            return;
        }

        float deltaTime = Mathf.Max(Time.deltaTime, 0.0001f);
        Vector3 flatDisplacement = new Vector3(
            currentPosition.x - previousPosition.x,
            0f,
            currentPosition.z - previousPosition.z
        );
        previousPosition = currentPosition;

        float horizontalSpeed = flatDisplacement.magnitude / deltaTime;
        Vector3 flatForward = new Vector3(cam.transform.forward.x, 0f, cam.transform.forward.z);

        if (horizontalSpeed >= minSpeed && flatForward.sqrMagnitude > 0.0001f)
        {
            flatForward.Normalize();
            Vector3 moveDirection = flatDisplacement.normalized;
            float forwardAlignment = Vector3.Dot(moveDirection, flatForward);

            if (forwardAlignment < backwardDotThreshold)
            {
                bool wasHidden = visibleTimer <= 0f;
                visibleTimer = holdDuration;
                SetWarningActive(true);

                if (vibrateOnWarning && wasHidden && Time.time - lastVibrateTime >= vibrateCooldown)
                {
                    lastVibrateTime = Time.time;
#if UNITY_IOS || UNITY_ANDROID
                    Handheld.Vibrate();
#endif
                }
            }
        }

        if (visibleTimer > 0f)
        {
            visibleTimer -= Time.deltaTime;
            if (visibleTimer <= 0f)
            {
                visibleTimer = 0f;
                SetWarningActive(false);
            }
        }
    }

    private void SetWarningActive(bool active)
    {
        if (warningRoot != null && warningRoot.activeSelf != active)
            warningRoot.SetActive(active);
    }
}