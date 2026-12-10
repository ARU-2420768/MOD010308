using System.Collections.Generic;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.XR.ARFoundation;
using UnityEngine.XR.ARSubsystems;

public class TapToPlace : MonoBehaviour
{
    [Tooltip("The AR Raycast Manager on the XR Origin.")]
    [SerializeField] private ARRaycastManager raycastManager;
    [SerializeField] private ARPlaneManager planeManager;

    [Tooltip("Root GameSpace container that holds all gameplay objects.")]
    [SerializeField] private Transform gameSpace;

    [Tooltip("The model to place. It is hidden until you tap.")]
    [SerializeField] private Transform model;
    [SerializeField] private LineRenderer areaBoundary;
    [SerializeField] private ARAnchorManager anchorManager;

    [Tooltip("Size of game area in metres")]
    [SerializeField] private float areaSize = 3f;

    [Tooltip("Distance in meters to offset the model from the hit point.")]
    [SerializeField] private float forwardOffset = 3.0f;
    [SerializeField] private bool _isModelSet = false;


    [Header("Boundary Settings")]
    [SerializeField] private float boundaryRadius = 3f;
    [SerializeField] private int circleSegments = 36;

    private ARAnchor wallAnchor;

    // The raycast writes its results into this list.
    readonly List<ARRaycastHit> hits = new List<ARRaycastHit>();

    private Transform TargetTransform => gameSpace != null ? gameSpace : model;
    public float BoundaryRadius => boundaryRadius;
    private Vector3 boundaryCentre;
    private Quaternion boundaryRotation = Quaternion.identity;

    private void Start()
    {
        Transform target = TargetTransform;
        if (target != null)
        {
            target.gameObject.SetActive(false);
        }

        if (model != null && model != target)
        {
            model.gameObject.SetActive(false);
        }

        if (areaBoundary != null)
        {
            areaBoundary.positionCount = 5;
            areaBoundary.gameObject.SetActive(false);
        }
    }

    private void Update()
    {
        if (ARSession.state != ARSessionState.SessionTracking)
            return;

        ShowPlacementPreview();

        if (_isModelSet)
            return;

        if (Pointer.current == null ||
            !Pointer.current.press.wasPressedThisFrame)
            return;

        Vector2 screenPosition =
            Pointer.current.position.ReadValue();

        if (raycastManager.Raycast(
                screenPosition,
                hits,
                TrackableType.PlaneWithinPolygon))
        {
            Pose hitPose = hits[0].pose;

            Vector3 spawnPosition = CalculateSpawnPosition(hitPose.position);
            Quaternion facingRotation = GetFacingPlayerRotation(spawnPosition, hitPose.rotation);

            Transform target = TargetTransform;
            if (target != null)
            {
                target.SetPositionAndRotation(spawnPosition, facingRotation);
                target.gameObject.SetActive(true);
            }

            if (model != null && model != target)
            {
                model.gameObject.SetActive(true);
            }

            DrawBoundary(spawnPosition, facingRotation);

            _isModelSet = true;

            boundaryCentre = spawnPosition;
            boundaryRotation = facingRotation;

            _ = AnchorWallAtPose(new Pose(spawnPosition, facingRotation));

            if (raycastManager != null)
                raycastManager.enabled = false;

            if (planeManager != null)
            {
                planeManager.enabled = false;

                foreach (var plane in planeManager.trackables)
                {
                    plane.gameObject.SetActive(false);
                }
            }
        }
    }

    private Vector3 CalculateSpawnPosition(Vector3 hitPosition)
    {
        Vector3 spawnPosition = hitPosition;

        if (Camera.main != null)
        {
            Vector3 camForward = Camera.main.transform.forward;
            camForward.y = 0f;
            if (camForward.sqrMagnitude > 0.0001f)
            {
                camForward.Normalize();
                spawnPosition += camForward * forwardOffset;
            }
        }

        return spawnPosition;
    }

    private Quaternion GetFacingPlayerRotation(Vector3 worldPosition, Quaternion fallbackRotation)
    {
        Camera cam = Camera.main;
        if (cam == null)
            return fallbackRotation;

        Vector3 toPlayer = cam.transform.position - worldPosition;
        toPlayer.y = 0f;

        if (toPlayer.sqrMagnitude < 0.0001f)
            return fallbackRotation;

        return Quaternion.LookRotation(toPlayer.normalized, Vector3.up);
    }

    private async Task AnchorWallAtPose(Pose targetPose)
    {
        Transform target = TargetTransform;
        if (anchorManager == null || target == null)
            return;

        if (wallAnchor != null)
        {
            if (target.parent == wallAnchor.transform)
            {
                target.SetParent(null, true);
            }
            Destroy(wallAnchor.gameObject);
            wallAnchor = null;
        }

        var result = await anchorManager.TryAddAnchorAsync(targetPose);
        if (result.status.IsSuccess() && result.value != null)
        {
            wallAnchor = result.value;
            target.SetParent(wallAnchor.transform, true);
            Debug.Log("GameSpace anchored to world pose and oriented toward player.");
        }
        else
        {
            Debug.LogWarning($"Failed to anchor GameSpace: {result.status}");
        }
    }

    private void ShowPlacementPreview()
    {
        if (_isModelSet || raycastManager == null || areaBoundary == null)
            return;

        Vector2 centreScreen =
            new Vector2(
                Screen.width * 0.5f,
                Screen.height * 0.5f);

        if (raycastManager.Raycast(
                centreScreen,
                hits,
                TrackableType.PlaneWithinPolygon))
        {
            Pose hitPose = hits[0].pose;

            Vector3 previewPosition = CalculateSpawnPosition(hitPose.position);
            Quaternion facingRotation = GetFacingPlayerRotation(previewPosition, hitPose.rotation);

            areaBoundary.gameObject.SetActive(true);

            DrawBoundary(previewPosition, facingRotation);
        }
    }

    private void DrawBoundary(Vector3 centre, Quaternion rotation)
    {
        if (areaBoundary == null || boundaryRadius <= 0f)
            return;

        int segments = Mathf.Max(8, circleSegments);
        areaBoundary.loop = true;
        areaBoundary.positionCount = segments;

        float yOffset = -1.5f;

        for (int i = 0; i < segments; i++)
        {
            float angle = (i / (float)segments) * Mathf.PI * 2f;
            Vector3 localOffset = new Vector3(
                Mathf.Cos(angle) * boundaryRadius,
                yOffset,
                Mathf.Sin(angle) * boundaryRadius
            );

            Vector3 point = centre + (rotation * localOffset);
            areaBoundary.SetPosition(i, point);
        }
    }

    public Vector3 ClampToCircularBoundary(Vector3 worldPos)
    {
        if (!_isModelSet || boundaryRadius <= 0f)
        {
            return worldPos;
        }

        Vector3 offset = worldPos - boundaryCentre;
        offset.y = 0f;

        float sqrRadius = boundaryRadius * boundaryRadius;
        if (offset.sqrMagnitude > sqrRadius)
        {
            offset = offset.normalized * boundaryRadius;
        }

        return new Vector3(boundaryCentre.x + offset.x, worldPos.y, boundaryCentre.z + offset.z);
    }

    public bool IsOutsideCircularBoundary(Vector3 worldPos)
    {
        if (!_isModelSet || boundaryRadius <= 0f)
        {
            return false;
        }

        Vector2 posXZ = new Vector2(worldPos.x, worldPos.z);
        Vector2 centreXZ = new Vector2(boundaryCentre.x, boundaryCentre.z);
        return Vector2.Distance(posXZ, centreXZ) > boundaryRadius;
    }


}