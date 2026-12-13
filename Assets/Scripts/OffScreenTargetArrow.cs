using UnityEngine;

public class OffscreenTargetArrow : MonoBehaviour
{
    [SerializeField] private Camera arCamera;
    [SerializeField] private RectTransform arrowRect;

    [Tooltip("Drag your central Wall Transform here (e.g., PlayArea/Wall).")]
    [SerializeField] private Transform wallTarget;

    [SerializeField] private float edgePadding = 90f;

    // Your sprite points UP at Z = 0, so -90f aligns +X (0 deg) with +Y (Up)
    [SerializeField] private float angleOffset = -90f;

    private void Awake()
    {
        if (arCamera == null)
            arCamera = Camera.main;

        if (arrowRect != null)
            arrowRect.gameObject.SetActive(false);
    }

    private Transform GetCurrentTarget()
    {
        if (wallTarget != null)
            return wallTarget;

        return null;
    }

    private void Update()
    {
        if (arrowRect == null) return;

        Transform target = GetCurrentTarget();
        Camera cam = arCamera != null ? arCamera : Camera.main;

        if (target == null || cam == null || !target.gameObject.activeInHierarchy)
        {
            arrowRect.gameObject.SetActive(false);
            return;
        }

        Vector3 toTarget = target.position - cam.transform.position;
        Vector3 viewportPos = cam.WorldToViewportPoint(target.position);

        bool isBehind = viewportPos.z < 0f;
        bool isOffScreen = isBehind ||
                           viewportPos.x < 0.05f || viewportPos.x > 0.95f ||
                           viewportPos.y < 0.05f || viewportPos.y > 0.95f;

        if (!isOffScreen)
        {
            arrowRect.gameObject.SetActive(false);
            return;
        }

        arrowRect.gameObject.SetActive(true);

        // Direction from camera to the wall in camera local space
        Vector3 localDir = cam.transform.InverseTransformDirection(toTarget.normalized);
        Vector2 dir2D = new Vector2(localDir.x, localDir.y);

        // When the wall is behind the camera, WorldToViewportPoint flips X/Y,
        // whereas InverseTransformDirection already gives the real left/right/up/down side.
        // If dir2D is nearly zero (dead behind), point down toward the bottom edge.
        if (dir2D.sqrMagnitude < 0.0001f)
            dir2D = Vector2.down;
        else
            dir2D.Normalize();

        float halfW = Mathf.Max(1f, Screen.width * 0.5f - edgePadding);
        float halfH = Mathf.Max(1f, Screen.height * 0.5f - edgePadding);

        float scaleX = Mathf.Abs(dir2D.x) > 0.0001f ? halfW / Mathf.Abs(dir2D.x) : float.MaxValue;
        float scaleY = Mathf.Abs(dir2D.y) > 0.0001f ? halfH / Mathf.Abs(dir2D.y) : float.MaxValue;
        float scale = Mathf.Min(scaleX, scaleY);

        Vector2 screenCenter = new Vector2(Screen.width * 0.5f, Screen.height * 0.5f);
        arrowRect.position = screenCenter + dir2D * scale;

        float angle = Mathf.Atan2(dir2D.y, dir2D.x) * Mathf.Rad2Deg + angleOffset;
        arrowRect.rotation = Quaternion.Euler(0f, 0f, angle);
    }
}