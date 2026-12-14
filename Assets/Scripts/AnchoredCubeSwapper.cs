using System.Collections;
using System.Collections.Generic;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.XR.ARFoundation;

public class AnchoredCubeSwapper : MonoBehaviour
{
    [SerializeField] private ARAnchorManager anchorManager;
    [SerializeField] private PuzzleCube cubePrefab;
    [SerializeField] private float dragLiftHeight = 0.04f;
    [SerializeField] private float dragFollowLerp = 18f;
    [SerializeField] private float maxDropDistance = 0.25f;
    [SerializeField] private float surfaceOffset = 0.0005f;

    [Header("Runtime Colour & Pattern Pool")]
    [SerializeField] private int colourCount = 5;
    [SerializeField] private int patternCount = 5;

    [SerializeField] private Vector3 clueRowLocalOffset = new Vector3(0f, -0.07f, 0f);
    [SerializeField] private Vector3 colourIndicatorLocalOffset = new Vector3(-0.035f, 0f, 0f);
    [SerializeField] private Vector3 shapeIndicatorLocalOffset = new Vector3(0.035f, 0f, 0f);



    private readonly List<GameObject> targetDisplayObjects = new();
    private readonly List<ARAnchor> slotAnchors = new();
    private readonly List<PuzzleCube> slotCubes = new();
    private readonly List<CubeStyleData> roundTargetStyles = new();
    private readonly List<CubeStyleData> roundStartingStyles = new();

    [Header("Pass & Play Clue Separation")]
    [SerializeField] private Mesh[] shapeMeshes;
    [SerializeField] private Vector3 colourClueLocalOffset = new Vector3(-0.04f, 0f, 0f);
    [SerializeField] private Vector3 shapeClueLocalOffset = new Vector3(0.04f, 0f, 0f);
    private readonly List<CubeStyleData> targetSlotStyles = new();
    private bool allowPlayerSwaps = false;

    private PuzzleCube draggedCube;
    private int draggedSlotIndex = -1;
    private Vector3 dragBaseWorldPos;
    private bool isDragging;
    private bool isSwapping;
    private int movesUsed;

    public bool IsDragging => isDragging;

    public void BeginDrag(PuzzleCube cube)
    {

        PuzzleDefinition def = GameManager.Instance != null ? GameManager.Instance._puzzleDefinition : null;

        if (!allowPlayerSwaps || isSwapping || isDragging || cube == null || def == null)
            return;

        if (def.maxSwapMoves > 0 && movesUsed >= def.maxSwapMoves)
            return;

        int index = slotCubes.IndexOf(cube);
        if (index < 0)
            return;

        draggedCube = cube;
        draggedSlotIndex = index;
        dragBaseWorldPos = slotAnchors.Count > index && slotAnchors[index] != null
            ? slotAnchors[index].transform.position
            : cube.transform.position;

        isDragging = true;
        draggedCube.Highlight();
    }

    public bool AllowPlayerSwaps
    {
        get => allowPlayerSwaps;
        set => allowPlayerSwaps = value;
    }

    private void GenerateTargetStyles(int slotCount, int cols, int rows)
    {
        targetSlotStyles.Clear();
        int safeColours = Mathf.Max(1, colourCount);
        int safePatterns = Mathf.Max(1, patternCount);

        for (int i = 0; i < slotCount; i++)
        {
            int cIdx = Random.Range(0, safeColours);
            int pIdx = Random.Range(0, safePatterns);
            targetSlotStyles.Add(new CubeStyleData(cIdx, pIdx));
        }
    }

    public void UpdateDrag(Vector2 screenPosition, Camera cam)
    {
        if (!isDragging || draggedCube == null || cam == null)
            return;

        // Project pointer onto a horizontal plane at the lifted cube height
        float planeY = dragBaseWorldPos.y + dragLiftHeight;
        Plane dragPlane = new Plane(Vector3.up, new Vector3(0f, planeY, 0f));
        Ray ray = cam.ScreenPointToRay(screenPosition);

        if (dragPlane.Raycast(ray, out float enter))
        {
            Vector3 hitPoint = ray.GetPoint(enter);
            draggedCube.transform.position = Vector3.Lerp(
                draggedCube.transform.position,
                hitPoint,
                Time.deltaTime * dragFollowLerp
            );
        }
    }

    public void EndDrag(Vector2 screenPosition, Camera cam)
    {
        if (!isDragging || draggedCube == null)
            return;

        PuzzleDefinition def = GameManager.Instance != null ? GameManager.Instance._puzzleDefinition : null;
        PuzzleCube sourceCube = draggedCube;
        int sourceIndex = draggedSlotIndex;

        sourceCube.Normal();
        draggedCube = null;
        draggedSlotIndex = -1;
        isDragging = false;

        PuzzleCube targetCube = FindDropTargetCube(screenPosition, cam, sourceCube);
        int targetIndex = targetCube != null ? slotCubes.IndexOf(targetCube) : -1;

        if (targetIndex >= 0 && targetIndex != sourceIndex && def != null)
        {
            Debug.Log($"[SwapDrag] EndDrag sourceIndex={sourceIndex} ({sourceCube.name}), targetCube={(targetCube != null ? targetCube.name : "NONE")}, targetIndex={targetIndex}, allowPlayerSwaps={allowPlayerSwaps}, isSwapping={isSwapping}");

            StartCoroutine(SwapRoutine(sourceIndex, targetIndex, def.swapDuration));
        }
        else
        {
            // Snap back to original anchored slot if not dropped onto another cube
            Transform home = (slotAnchors.Count > sourceIndex && slotAnchors[sourceIndex] != null)
                ? slotAnchors[sourceIndex].transform
                : sourceCube.transform.parent;

            sourceCube.transform.position = home.position;
        }
    }

    private PuzzleCube FindDropTargetCube(Vector2 screenPosition, Camera cam, PuzzleCube ignoredCube)
    {
        if (cam != null)
        {
            Ray ray = cam.ScreenPointToRay(screenPosition);
            if (Physics.Raycast(ray, out RaycastHit hit))
            {
                PuzzleCube hitCube = hit.collider.GetComponentInParent<PuzzleCube>();
                if (hitCube != null && hitCube != ignoredCube && slotCubes.Contains(hitCube))
                {
                    return hitCube;
                }
            }
        }

        // Fallback: closest other cube within maxDropDistance on XZ
        PuzzleCube closest = null;
        float bestDist = maxDropDistance;

        for (int i = 0; i < slotCubes.Count; i++)
        {
            PuzzleCube candidate = slotCubes[i];
            if (candidate == null || candidate == ignoredCube)
                continue;

            Vector3 a = new Vector3(ignoredCube.transform.position.x, 0f, ignoredCube.transform.position.z);
            Vector3 b = new Vector3(candidate.transform.position.x, 0f, candidate.transform.position.z);
            float dist = Vector3.Distance(a, b);

            if (dist < bestDist)
            {
                bestDist = dist;
                closest = candidate;
            }
        }

        return closest;
    }

    private IEnumerator SwapRoutine(int indexA, int indexB, float duration)
    {
        isSwapping = true;

        PuzzleCube cubeA = slotCubes[indexA];
        PuzzleCube cubeB = slotCubes[indexB];

        Transform anchorA = slotAnchors.Count > indexA && slotAnchors[indexA] != null
            ? slotAnchors[indexA].transform
            : cubeA.transform.parent;
        Transform anchorB = slotAnchors.Count > indexB && slotAnchors[indexB] != null
            ? slotAnchors[indexB].transform
            : cubeB.transform.parent;

        Vector3 startA = cubeA.transform.position;
        Vector3 startB = cubeB.transform.position;
        Vector3 endA = anchorB.position;
        Vector3 endB = anchorA.position;

        slotCubes[indexA] = cubeB;
        slotCubes[indexB] = cubeA;
        cubeA.CubeIndex = indexB;
        cubeB.CubeIndex = indexA;

        float elapsed = 0f;
        float safeDuration = Mathf.Max(0.05f, duration);

        while (elapsed < safeDuration)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / safeDuration);
            cubeA.transform.position = Vector3.Lerp(startA, endA, t);
            cubeB.transform.position = Vector3.Lerp(startB, endB, t);
            yield return null;
        }

        cubeA.transform.SetParent(anchorB, false);
        cubeB.transform.SetParent(anchorA, false);
        cubeA.transform.localPosition = Vector3.zero;
        cubeB.transform.localPosition = Vector3.zero;

        cubeA.PlaySound();
        movesUsed++;
        isSwapping = false;
Debug.Log($"[SwapRoutine] Swapped slot {indexA} <-> {indexB} (movesUsed={movesUsed}). Calling CheckWin()...");
        if (GameManager.Instance != null)
        {
            GameManager.Instance.CheckWin();
        }
    }

    public void ClearBoard()
    {
        draggedCube = null;
        draggedSlotIndex = -1;
        isDragging = false;
        isSwapping = false;
        movesUsed = 0;

        roundTargetStyles.Clear();
        roundStartingStyles.Clear();

        foreach (var anchor in slotAnchors)
        {
            if (anchor != null)
                Destroy(anchor.gameObject);
        }
        slotAnchors.Clear();

        foreach (var cube in slotCubes)
        {
            if (cube != null)
                Destroy(cube.gameObject);
        }
        slotCubes.Clear();
    }

    private void EnsureRoundStyles(int slotCount)
    {
        if (slotCount <= 0)
            return;

        if (roundTargetStyles.Count == slotCount && roundStartingStyles.Count == slotCount)
            return;

        GridStyleGenerator.GenerateRoundStyles(
            slotCount: slotCount,
            colourCount: colourCount,
            patternCount: patternCount,
            out List<CubeStyleData> generatedTargets,
            out List<CubeStyleData> generatedStarts
        );

        roundTargetStyles.Clear();
        roundTargetStyles.AddRange(generatedTargets);

        roundStartingStyles.Clear();
        roundStartingStyles.AddRange(generatedStarts);
    }

    public void BuildTargetDisplay(Transform origin, PuzzleDefinition def, Vector3 localOffset)
    {
        ClearTargetDisplay();

        if (def == null || cubePrefab == null || origin == null || def.targetPattern == null)
        {
            return;
        }

        int rows = def.rows;
        int cols = def.columns;
        int totalSlots = Mathf.Min(rows * cols, def.targetPattern.Length);

        targetSlotStyles.Clear();
        int safeColours = Mathf.Max(1, colourCount);
        int safePatterns = Mathf.Max(1, patternCount);

        Vector3 parentScale = origin.lossyScale;
        Vector3 compScale = new Vector3(
            1f / Mathf.Max(0.0001f, parentScale.x),
            1f / Mathf.Max(0.0001f, parentScale.y),
            1f / Mathf.Max(0.0001f, parentScale.z)
        );
        Vector3 desiredCubeScale = Vector3.Scale(cubePrefab.transform.localScale * 0.55f, compScale);
        Vector3 desiredClueScale = Vector3.Scale(cubePrefab.transform.localScale * 0.35f, compScale);

        float spacingX = def.slotSpacing.x * 0.6f;
        float spacingZ = def.slotSpacing.y * 0.6f;
        float width = (cols - 1) * spacingX;
        float depth = (rows - 1) * spacingZ;

        for (int i = 0; i < totalSlots; i++)
        {
            int c = i % cols;
            int r = i / cols;
            Vector3 slotLocalPos = localOffset + new Vector3(c * spacingX - width * 0.5f, surfaceOffset, r * spacingZ - depth * 0.5f);
            Vector3 slotWorldPos = origin.TransformPoint(slotLocalPos);

            CubeStyleData targetStyle = (i < slotCubes.Count && slotCubes[i] != null)
                ? slotCubes[i].MaterialData.style
                : new CubeStyleData(Random.Range(0, safeColours), Random.Range(0, safePatterns));
            targetSlotStyles.Add(targetStyle);

            GameObject slotGroup = new GameObject($"ClueSlot_{i}");
            slotGroup.transform.SetParent(origin, false);
            slotGroup.transform.position = slotWorldPos;
            slotGroup.transform.rotation = origin.rotation;

            // 1) Main target cube on top
            PuzzleCube previewCube = Instantiate(cubePrefab, slotGroup.transform);
            previewCube.name = $"TargetCube_{i}";
            previewCube.transform.localPosition = Vector3.zero;
            previewCube.transform.localScale = desiredCubeScale;
            CubeState colState = (CubeState)Mathf.Clamp(targetStyle.colourIndex, 0, 4);
            previewCube.Initialise(new CubeData { active = true, state = colState });
            previewCube.ApplyMaterialData(new CubeMaterialData { state = colState, style = targetStyle });
            foreach (Collider col in previewCube.GetComponentsInChildren<Collider>()) col.enabled = false;

            // 2) Row underneath holding separate colour and shape clues
            GameObject clueRow = new GameObject($"ClueRow_{i}");
            clueRow.transform.SetParent(slotGroup.transform, false);
            clueRow.transform.localPosition = clueRowLocalOffset;
            clueRow.transform.localRotation = Quaternion.identity;

            PuzzleCube colourObj = Instantiate(cubePrefab, clueRow.transform);
            colourObj.name = $"ClueColour_{i}";
            colourObj.transform.localPosition = colourIndicatorLocalOffset;
            colourObj.transform.localScale = desiredClueScale;
            colourObj.Initialise(new CubeData { active = true, state = colState });
            colourObj.ApplyMaterialData(new CubeMaterialData { state = colState, style = new CubeStyleData(targetStyle.colourIndex, -1) });
            foreach (Collider col in colourObj.GetComponentsInChildren<Collider>()) col.enabled = false;

            PuzzleCube shapeObj = Instantiate(cubePrefab, clueRow.transform);
            shapeObj.name = $"ClueShape_{i}";
            shapeObj.transform.localPosition = shapeIndicatorLocalOffset;
            shapeObj.transform.localScale = desiredClueScale;
            if (shapeMeshes != null && shapeMeshes.Length > 0)
            {
                MeshFilter mf = shapeObj.GetComponentInChildren<MeshFilter>();
                if (mf != null)
                    mf.sharedMesh = shapeMeshes[Mathf.Clamp(targetStyle.patternIndex, 0, shapeMeshes.Length - 1)];
            }
            shapeObj.ApplyMaterialData(new CubeMaterialData { state = CubeState.White, style = new CubeStyleData(4, targetStyle.patternIndex) });
            foreach (Collider col in shapeObj.GetComponentsInChildren<Collider>()) col.enabled = false;


            targetDisplayObjects.Add(slotGroup);
        }

    }

    public void ClearTargetDisplay()
    {
        foreach (GameObject go in targetDisplayObjects)
        {
            if (go != null)
                Destroy(go);
        }
        targetDisplayObjects.Clear();
    }

    public async Task SetupBoard(Transform origin, PuzzleDefinition def, BoardDefinition targetBoard)
    {
        ClearBoard();

        if (def == null || cubePrefab == null || origin == null)
        {
            return;
        }


        int rows = def.rows;
        int cols = def.columns;
        int totalSlots = rows * cols;
        EnsureRoundStyles(totalSlots);

        float spacingX = def.slotSpacing.x;
        float spacingZ = def.slotSpacing.y;
        float width = (cols - 1) * spacingX;
        float depth = (rows - 1) * spacingZ;

        List<Pose> poses = new();
        for (int i = 0; i < totalSlots; i++)
        {
            int c = i % cols;
            int r = i / cols;
            float cubeHalfHeightWorld = 0.05f;
            float localY = 0.5f + (cubeHalfHeightWorld + surfaceOffset) / Mathf.Max(0.0001f, origin.lossyScale.y);
            Vector3 localPos = new Vector3(c * spacingX - width * 0.5f, localY, r * spacingZ - depth * 0.5f);

            Vector3 worldPos = origin.TransformPoint(localPos);
            poses.Add(new Pose(worldPos, origin.rotation));
        }

        for (int i = 0; i < poses.Count; i++)
        {
            Transform parentTransform = origin;

            if (def.useAnchoredSlots && anchorManager != null)
            {
                var anchorResult = await anchorManager.TryAddAnchorAsync(poses[i]);
                if (anchorResult.status.IsSuccess() && anchorResult.value != null)
                {
                    slotAnchors.Add(anchorResult.value);
                    parentTransform = anchorResult.value.transform;
                }
            }

            PuzzleCube cube = Instantiate(cubePrefab, parentTransform);
            cube.transform.localPosition = Vector3.zero;
            cube.transform.localRotation = Quaternion.identity;
            cube.CubeIndex = i;

            CubeState initialState = (targetBoard != null && targetBoard.cells != null && i < targetBoard.cells.Length)
                ? targetBoard.cells[i].startingState
                : CubeState.Red;

            CubeStyleData startStyle = i < roundStartingStyles.Count ? roundStartingStyles[i] : default;


            cube.Initialise(new CubeData { active = true, state = initialState });
            cube.ApplyMaterialData(new CubeMaterialData { state = initialState, style = startStyle });
            slotCubes.Add(cube);
        }
    }

    public bool MatchesPattern(CubeState[] pattern)
    {
        if (pattern == null || pattern.Length != slotCubes.Count)
            return false;

        for (int i = 0; i < slotCubes.Count; i++)
        {
            if (slotCubes[i] == null || slotCubes[i].Data.state != pattern[i])
                return false;
        }

        return true;
    }

    public bool MatchesRoundStyle()
    {
        if (roundTargetStyles.Count != slotCubes.Count)
            return false;

        for (int i = 0; i < slotCubes.Count; i++)
        {
            if (slotCubes[i] == null || !slotCubes[i].MaterialData.style.Matches(roundTargetStyles[i]))
                return false;
        }

        return true;
    }

public void ScrambleForSecondPlayer(Transform origin, PuzzleDefinition def)
    {
        if (slotCubes.Count == 0 || targetSlotStyles.Count != slotCubes.Count)
            return;

        List<CubeStyleData> scrambled = new(targetSlotStyles);
        int minMismatched = scrambled.Count >= 4 ? 2 : 1;
        int attempts = 0;

        // Fisher-Yates shuffle until enough slots differ from the target layout
        do
        {
            for (int i = scrambled.Count - 1; i > 0; i--)
            {
                int j = Random.Range(0, i + 1);
                (scrambled[i], scrambled[j]) = (scrambled[j], scrambled[i]);
            }
            attempts++;
        }
        while (IsSolvedLayout(scrambled, minMismatched) && attempts < 25);

        // Guaranteed fallback so it is never shown already solved
        if (scrambled.Count > 1 && IsSolvedLayout(scrambled, 1))
        {
            (scrambled[0], scrambled[1]) = (scrambled[1], scrambled[0]);
        }

        for (int i = 0; i < slotCubes.Count; i++)
        {
            CubeState stateFromColour = (CubeState)Mathf.Clamp(scrambled[i].colourIndex, 0, 4);
            slotCubes[i].ApplyMaterialData(new CubeMaterialData
            {
                state = stateFromColour,
                style = scrambled[i]
            });
        }

        allowPlayerSwaps = true;
    }

    public void ScrambleForSecondPlayer1(Transform origin, PuzzleDefinition def)
    {
        if (slotCubes.Count == 0 || targetSlotStyles.Count != slotCubes.Count)
            return;

        List<CubeStyleData> scrambled = new(targetSlotStyles);

        // Fisher-Yates shuffle, re-shuffling if it happens to already match the target
        for (int attempt = 0; attempt < 10; attempt++)
        {
            for (int i = scrambled.Count - 1; i > 0; i--)
            {
                int j = Random.Range(0, i + 1);
                (scrambled[i], scrambled[j]) = (scrambled[j], scrambled[i]);
            }

            bool alreadySolved = true;
            for (int i = 0; i < scrambled.Count; i++)
            {
                if (!scrambled[i].Matches(targetSlotStyles[i]))
                {
                    alreadySolved = false;
                    break;
                }
            }

            if (!alreadySolved)
                break;
        }

        for (int i = 0; i < slotCubes.Count; i++)
        {
            CubeState stateFromColour = (CubeState)Mathf.Clamp(scrambled[i].colourIndex, 0, 4);
            slotCubes[i].ApplyMaterialData(new CubeMaterialData
            {
                state = stateFromColour,
                style = scrambled[i]
            });
        }

        allowPlayerSwaps = true;
    }

public void StartPassAndPlayHandOff(Transform nextOrigin, PuzzleDefinition def)
    {
        ClearTargetDisplay();
        if (slotCubes.Count == 0 || targetSlotStyles.Count != slotCubes.Count || def == null)
            return;

        List<CubeStyleData> scrambled = new(targetSlotStyles);
        int minMismatched = scrambled.Count >= 4 ? 2 : 1;
        int attempts = 0;

        do
        {
            for (int i = scrambled.Count - 1; i > 0; i--)
            {
                int j = Random.Range(0, i + 1);
                (scrambled[i], scrambled[j]) = (scrambled[j], scrambled[i]);
            }
            attempts++;
        }
        while (IsSolvedLayout(scrambled, minMismatched) && attempts < 25);

        // Guaranteed fallback so it is never shown already solved
        if (scrambled.Count > 1 && IsSolvedLayout(scrambled, 1))
        {
            (scrambled[0], scrambled[1]) = (scrambled[1], scrambled[0]);
        }

        if (nextOrigin != null)
        {
            int rows = def.rows;
            int cols = def.columns;
            float spacingX = def.slotSpacing.x;
            float spacingZ = def.slotSpacing.y;
            float gridWidth = (cols - 1) * spacingX;
            float gridDepth = (rows - 1) * spacingZ;
            float cubeHalfHeightWorld = 0.05f;
            float localY = 0.5f + (cubeHalfHeightWorld + surfaceOffset) / Mathf.Max(0.0001f, nextOrigin.lossyScale.y);

            for (int i = 0; i < slotCubes.Count; i++)
            {
                if (slotCubes[i] == null) continue;

                int c = i % cols;
                int r = i / cols;
                Vector3 localPos = new Vector3(c * spacingX - gridWidth * 0.5f, localY, r * spacingZ - gridDepth * 0.5f);
                Vector3 worldPos = nextOrigin.TransformPoint(localPos);

                if (slotAnchors.Count > i && slotAnchors[i] != null)
                {
                    slotAnchors[i].transform.position = worldPos;
                    slotAnchors[i].transform.rotation = nextOrigin.rotation;
                    slotCubes[i].transform.SetParent(slotAnchors[i].transform, false);
                }
                else
                {
                    slotCubes[i].transform.SetParent(nextOrigin, false);
                    slotCubes[i].transform.position = worldPos;
                    slotCubes[i].transform.rotation = nextOrigin.rotation;
                }

                slotCubes[i].transform.localPosition = Vector3.zero;
                slotCubes[i].transform.localRotation = Quaternion.identity;
                slotCubes[i].gameObject.SetActive(true);
                foreach (Collider col in slotCubes[i].GetComponentsInChildren<Collider>(true))
                    col.enabled = true;
            }
        }

        for (int i = 0; i < slotCubes.Count; i++)
        {
            if (slotCubes[i] == null) continue;
            CubeState colState = (CubeState)Mathf.Clamp(scrambled[i].colourIndex, 0, 4);
            slotCubes[i].ApplyMaterialData(new CubeMaterialData { state = colState, style = scrambled[i] });
        }

        allowPlayerSwaps = true;
    }

    public void StartPassAndPlayHandOff1(Transform nextOrigin, PuzzleDefinition def)
    {
        ClearTargetDisplay();
        if (slotCubes.Count == 0 || targetSlotStyles.Count != slotCubes.Count || def == null)
            return;

        List<CubeStyleData> scrambled = new(targetSlotStyles);

        for (int attempt = 0; attempt < 10; attempt++)
        {
            for (int i = scrambled.Count - 1; i > 0; i--)
            {
                int j = Random.Range(0, i + 1);
                (scrambled[i], scrambled[j]) = (scrambled[j], scrambled[i]);
            }


            bool allSame = true;
            for (int i = 0; i < scrambled.Count; i++)
            {
                if (!scrambled[i].Matches(targetSlotStyles[i]))
                {
                    allSame = false;
                    break;
                }
            }
            if (!allSame) break;
        }

        if (nextOrigin != null)
        {
            int rows = def.rows;
            int cols = def.columns;
            float spacingX = def.slotSpacing.x;
            float spacingZ = def.slotSpacing.y;
            float gridWidth = (cols - 1) * spacingX;
            float gridDepth = (rows - 1) * spacingZ;
            float cubeHalfHeightWorld = 0.05f;
            float localY = 0.5f + (cubeHalfHeightWorld + surfaceOffset) / Mathf.Max(0.0001f, nextOrigin.lossyScale.y);

            for (int i = 0; i < slotCubes.Count; i++)
            {
                if (slotCubes[i] == null) continue;

                int c = i % cols;
                int r = i / cols;
                Vector3 localPos = new Vector3(c * spacingX - gridWidth * 0.5f, localY, r * spacingZ - gridDepth * 0.5f);
                Vector3 worldPos = nextOrigin.TransformPoint(localPos);

                if (slotAnchors.Count > i && slotAnchors[i] != null)
                {
                    slotAnchors[i].transform.position = worldPos;
                    slotAnchors[i].transform.rotation = nextOrigin.rotation;
                    slotCubes[i].transform.SetParent(slotAnchors[i].transform, false);
                }
                else
                {
                    slotCubes[i].transform.SetParent(nextOrigin, false);
                    slotCubes[i].transform.position = worldPos;
                    slotCubes[i].transform.rotation = nextOrigin.rotation;
                }

                slotCubes[i].transform.localPosition = Vector3.zero;
                slotCubes[i].transform.localRotation = Quaternion.identity;
                slotCubes[i].gameObject.SetActive(true);
                foreach (Collider col in slotCubes[i].GetComponentsInChildren<Collider>(true))
                    col.enabled = true;
            }
        }

        for (int i = 0; i < slotCubes.Count; i++)
        {
            if (slotCubes[i] == null) continue;
            CubeState colState = (CubeState)Mathf.Clamp(scrambled[i].colourIndex, 0, 4);
            slotCubes[i].ApplyMaterialData(new CubeMaterialData { state = colState, style = scrambled[i] });
        }

        for (int i = 0; i < slotCubes.Count; i++)
        {
            if (slotCubes[i] == null) continue;
        }
        allowPlayerSwaps = true;
    }

public bool MatchesTargetGrid()
    {
        if (targetSlotStyles.Count == 0 || targetSlotStyles.Count != slotCubes.Count)
        {
            Debug.LogWarning($"[SwapWinCheck] Count mismatch! targetSlotStyles={targetSlotStyles.Count}, slotCubes={slotCubes.Count}, movesUsed={movesUsed}, allowSwaps={allowPlayerSwaps}");
            return false;
        }

        for (int i = 0; i < slotCubes.Count; i++)
        {
            if (slotCubes[i] == null)
            {
                Debug.LogWarning($"[SwapWinCheck] slotCubes[{i}] is NULL");
                return false;
            }

            CubeStyleData actual = slotCubes[i].MaterialData.style;
            CubeStyleData expected = targetSlotStyles[i];
            bool match = actual.Matches(expected);

            Debug.Log($"[SwapWinCheck] Slot {i} ({slotCubes[i].name}): actual=(col:{actual.colourIndex}, pat:{actual.patternIndex}, state:{slotCubes[i].Data.state}) vs expected=(col:{expected.colourIndex}, pat:{expected.patternIndex}) -> match={match}");

            if (!match)
                return false;
        }

        Debug.Log("[SwapWinCheck] ALL SLOTS MATCHED!");
        return true;
    }

private bool IsSolvedLayout(List<CubeStyleData> candidate, int minMismatched = 1)
    {
        if (candidate == null || targetSlotStyles.Count != candidate.Count)
            return false;

        int mismatchedCount = 0;
        for (int i = 0; i < candidate.Count; i++)
        {
            if (!candidate[i].Matches(targetSlotStyles[i]))
                mismatchedCount++;
        }

        return mismatchedCount < Mathf.Clamp(minMismatched, 1, candidate.Count);
    }

}
