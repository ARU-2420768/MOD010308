using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.XR.ARFoundation;
using UnityEngine.XR.ARSubsystems;

public class ARRaycastTouchManager : MonoBehaviour
{
    [Header("AR & References")]
    [SerializeField] private Camera arCamera;
    [SerializeField] private ARRaycastManager arRaycastManager;
    [SerializeField] private AnchoredCubeSwapper cubeSwapper;

    private readonly List<ARRaycastHit> arHits = new();
    private bool isDraggingPatternCube;

    private void Awake()
    {
        if (arCamera == null)
            arCamera = Camera.main;

        if (cubeSwapper == null)
            cubeSwapper = FindFirstObjectByType<AnchoredCubeSwapper>();
    }

    private void Update()
    {
        Camera cam = arCamera != null ? arCamera : Camera.main;
        if (cam == null)
            return;

        if (!TryReadPointer(out Vector2 pointerPos, out bool pressedThisFrame, out bool isHeld, out bool releasedThisFrame))
            return;

        if (IsPatternShiftActive())
        {
            HandlePatternShift(pointerPos, pressedThisFrame, isHeld, releasedThisFrame, cam);
            return;
        }

        isDraggingPatternCube = false;

        if (pressedThisFrame)
        {
            bool overUI = EventSystem.current != null && EventSystem.current.IsPointerOverGameObject();
            if (EventSystem.current != null && EventSystem.current.IsPointerOverGameObject())
                return;

            HandleTap(pointerPos, cam);
        }
    }

    private bool IsPatternShiftActive()
    {
        return GameManager.Instance != null &&
               GameManager.Instance._puzzleDefinition != null &&
               GameManager.Instance._puzzleDefinition.puzzleType == PuzzleType.PatternShift;
    }

    private void HandlePatternShift(
        Vector2 pointerPos,
        bool pressedThisFrame,
        bool isHeld,
        bool releasedThisFrame,
        Camera cam)
    {
        if (cubeSwapper == null)
            cubeSwapper = FindFirstObjectByType<AnchoredCubeSwapper>();

        if (pressedThisFrame)
        {
            if (EventSystem.current != null && EventSystem.current.IsPointerOverGameObject())
                return;

            if (cubeSwapper != null && Physics.Raycast(cam.ScreenPointToRay(pointerPos), out RaycastHit hit))
            {
                PuzzleCube puzzleCube = hit.collider.GetComponentInParent<PuzzleCube>();
                if (puzzleCube != null)
                {
                    cubeSwapper.BeginDrag(puzzleCube);
                    isDraggingPatternCube = cubeSwapper.IsDragging;
                    return;
                }
            }

            HandleTap(pointerPos, cam);
            return;
        }

        if (cubeSwapper == null)
            return;

        if (isHeld && (isDraggingPatternCube || cubeSwapper.IsDragging))
        {
            cubeSwapper.UpdateDrag(pointerPos, cam);
            return;
        }

        if (releasedThisFrame && (isDraggingPatternCube || cubeSwapper.IsDragging))
        {
            cubeSwapper.EndDrag(pointerPos, cam);
            isDraggingPatternCube = false;
        }
    }

    private void HandlePatternShift1(
        Vector2 pointerPos,
        bool pressedThisFrame,
        bool isHeld,
        bool releasedThisFrame,
        Camera cam)
    {
        if (cubeSwapper == null)
            cubeSwapper = FindFirstObjectByType<AnchoredCubeSwapper>();

        if (cubeSwapper == null)
            return;

        if (pressedThisFrame)
        {
            if (EventSystem.current != null && EventSystem.current.IsPointerOverGameObject())
                return;

            if (Physics.Raycast(cam.ScreenPointToRay(pointerPos), out RaycastHit hit))
            {
                PuzzleCube puzzleCube = hit.collider.GetComponentInParent<PuzzleCube>();
                if (puzzleCube != null)
                {
                    cubeSwapper.BeginDrag(puzzleCube);
                    isDraggingPatternCube = cubeSwapper.IsDragging;
                }
            }
            return;
        }

        if (isHeld && (isDraggingPatternCube || cubeSwapper.IsDragging))
        {
            cubeSwapper.UpdateDrag(pointerPos, cam);
            return;
        }

        if (releasedThisFrame && (isDraggingPatternCube || cubeSwapper.IsDragging))
        {
            cubeSwapper.EndDrag(pointerPos, cam);
            isDraggingPatternCube = false;
        }
    }

    private bool TryReadPointer(
        out Vector2 position,
        out bool pressedThisFrame,
        out bool isHeld,
        out bool releasedThisFrame)
    {
        if (Pointer.current != null)
        {
            position = Pointer.current.position.ReadValue();
            pressedThisFrame = Pointer.current.press.wasPressedThisFrame;
            isHeld = Pointer.current.press.isPressed;
            releasedThisFrame = Pointer.current.press.wasReleasedThisFrame;

            return pressedThisFrame || isHeld || releasedThisFrame;
        }

        position = default;
        pressedThisFrame = false;
        isHeld = false;
        releasedThisFrame = false;
        return false;
    }

    private bool TryReadPointer1(
        out Vector2 position,
        out bool pressedThisFrame,
        out bool isHeld,
        out bool releasedThisFrame)
    {
        if (Touchscreen.current != null)
        {
            var touch = Touchscreen.current.primaryTouch;
            position = touch.position.ReadValue();
            pressedThisFrame = touch.press.wasPressedThisFrame;
            isHeld = touch.press.isPressed;
            releasedThisFrame = touch.press.wasReleasedThisFrame;
            return pressedThisFrame || isHeld || releasedThisFrame;
        }

        if (Mouse.current != null)
        {
            position = Mouse.current.position.ReadValue();
            pressedThisFrame = Mouse.current.leftButton.wasPressedThisFrame;
            isHeld = Mouse.current.leftButton.isPressed;
            releasedThisFrame = Mouse.current.leftButton.wasReleasedThisFrame;
            return pressedThisFrame || isHeld || releasedThisFrame;
        }

        position = default;
        pressedThisFrame = false;
        isHeld = false;
        releasedThisFrame = false;
        return false;
    }

    private void HandleTap(Vector2 screenPosition, Camera cam)
    {

        if (Physics.Raycast(cam.ScreenPointToRay(screenPosition), out RaycastHit hit))
        {
            GameObject hitObject = hit.collider.gameObject;

            switch (hitObject.tag)
            {
                case "ResetButton":
                    Debug.Log("Reset Button");
                    if (GameManager.Instance != null)
                        GameManager.Instance.RestartLevel();
                    return;

                case "ColourCube":
                    HandleColourCubeTap(hit.collider);
                    return;

                case "ActivateButton":
                    if (PlayerManager.Instance != null)
                        PlayerManager.Instance.OnActivateButtonPressed(hitObject);
                    return;

                case "StartGame":
                    StartTurn startTurn = hit.collider.GetComponentInParent<StartTurn>();
                    if (startTurn != null)
                        startTurn.StartGame();
                    return;

                case "ChangePlayerCube":
                    EndTurn endTurn = hit.collider.GetComponentInParent<EndTurn>();
                    if (endTurn != null)
                        endTurn.SwitchUser();
                    return;

                case "Memorised":
                    if (PlayerManager.Instance != null)
                        PlayerManager.Instance.ConfirmBoardMemorised();
                    return;
            }
        }

        if (arRaycastManager != null &&
            arRaycastManager.Raycast(screenPosition, arHits, TrackableType.PlaneWithinPolygon))
        {
            _ = arHits[0].pose;
        }
    }

    private void HandleColourCubeTap(Collider hitCollider)
    {

        if (GameManager.Instance == null || GameManager.Instance._puzzleDefinition == null)
            return;

        PuzzleType currentType = GameManager.Instance._puzzleDefinition.puzzleType;

        if (currentType == PuzzleType.Simon)
        {
            PuzzleCube puzzleCube = hitCollider.GetComponentInParent<PuzzleCube>();
            if (SimonManager.Instance != null && puzzleCube != null)
            {
                bool completed = SimonManager.Instance.CheckInput(puzzleCube.CubeIndex);
                if (completed && GameManager.Instance != null)
                    GameManager.Instance.CheckWin();
            }
            return;
        }

        if (currentType == PuzzleType.PatternShift)
            return;

        if (!GameManager.Instance.CanCurrentPlayerChangeColours())
        {
            Debug.Log("Memorising player cannot change colours");
            return;
        }

        TapToChangeColour colourCube = hitCollider.GetComponentInParent<TapToChangeColour>();
        if (colourCube != null)
            colourCube.LoopThroughColours();
    }
}