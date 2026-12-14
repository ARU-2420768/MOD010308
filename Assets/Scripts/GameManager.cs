using System.Collections.Generic;
using UnityEngine;
using TMPro;
using System.Collections;

public class GameManager : MonoBehaviour
{
    private static GameManager gameManager;
    public static GameManager Instance => gameManager;

    [SerializeField] private PlayerManager playerManager;
    [SerializeField] private GameObject cubePrefab;
    [SerializeField] private Transform player1Table;
    [SerializeField] private Transform player2Table;
    [SerializeField] private PuzzleDefinition[] puzzleDefinitions;
    [SerializeField] private SimonManager simonManager;
    [SerializeField] private AnchoredCubeSwapper cubeSwapper;
    [SerializeField] private GameObject prefabBar;
    [SerializeField] private Transform playArea;
    [SerializeField] private TextMeshProUGUI canvasStatusText;

    [SerializeField] private TextMeshPro GameType_Player1;
    [SerializeField] private TextMeshPro GameType_Player2;



    public GamePhase CurrentPhase;
    private int currentPuzzleIndex = 0;
    private PuzzleDefinition puzzleDefinition;

    public PuzzleDefinition _puzzleDefinition => puzzleDefinition;
    private readonly List<PuzzleCube> player1Cubes = new();
    private readonly List<PuzzleCube> player2Cubes = new();
    private IPuzzleFeedback feedbackSystem;
    private Coroutine winSequenceCoroutine;
    private bool puzzleSolved = false;
    public bool PuzzleSolved => puzzleSolved;

    public void Awake()
    {
        if (gameManager == null)
            gameManager = this;
        if (puzzleDefinition == null && puzzleDefinitions != null && puzzleDefinitions.Length > 0)
            puzzleDefinition = puzzleDefinitions[currentPuzzleIndex];
    }

    private void Start()
    {
        if (puzzleDefinitions == null || puzzleDefinitions.Length == 0)
        {
            Debug.LogError("No PuzzleDefinitions assigned.");
            return;
        }

        puzzleDefinition = puzzleDefinitions[currentPuzzleIndex];
        ConfigurePuzzleType();
        UpdateCanvasDisplay();
        SetUpBars();
    }

    public PuzzleName CurrentPuzzleName => puzzleDefinition == null
        ? PuzzleName.SystemCalibration
        : puzzleDefinition.puzzleType switch
        {
            PuzzleType.ColourMatch or PuzzleType.SoundMatch or PuzzleType.HapticMatch => PuzzleName.SystemCalibration,
            PuzzleType.Simon => PuzzleName.SignalRelay,
            PuzzleType.PatternShift => PuzzleName.GridReconstruction,
            _ => PuzzleName.SystemCalibration
        };

    private void SetUpBars()
    {
        float startX = -0.225f;
        for (int i = 0; i < 10; i++)
        {
            GameObject bar = Instantiate(prefabBar, playArea);
            float offsetX = 0.05f;
            bar.transform.localPosition = new Vector3(startX + offsetX * i, 0.15f, 0f);
            bar.transform.localRotation = Quaternion.identity;
        }
    }

    public List<PuzzleCube> GetCurrentBoard()
    {
        return playerManager.IsPlayer1Active()
            ? player1Cubes
            : player2Cubes;
    }

    public void ChangePuzzleDefinition(PuzzleDefinition newPuzzle)
    {
        puzzleDefinition = newPuzzle;
        ConfigurePuzzleType();
        UpdateCanvasDisplay();
    }

    private void ClearBoards()
    {
        foreach (PuzzleCube cube in player1Cubes)
        {
            if (cube != null)
                Destroy(cube.gameObject);
        }

        foreach (PuzzleCube cube in player2Cubes)
        {
            if (cube != null)
                Destroy(cube.gameObject);
        }

        player1Cubes.Clear();
        player2Cubes.Clear();

        if (cubeSwapper != null)
        {
            cubeSwapper.ClearTargetDisplay();
            cubeSwapper.ClearBoard();
        }
    }

    public void LoadNextPuzzle()
    {
        currentPuzzleIndex++;

        if (currentPuzzleIndex >= puzzleDefinitions.Length)
        {
            Debug.Log("All puzzles completed!");
            currentPuzzleIndex = 0;
            UpdateCanvasDisplay();
            return;
        }

        ChangePuzzleDefinition(puzzleDefinitions[currentPuzzleIndex]);
        if (playerManager != null)
            playerManager.RefreshUI();
    }

    public async void StartGame()
    {
        if (puzzleDefinition == null)
            return;

        puzzleSolved = false;
        ClearBoards();

        if (puzzleDefinition.puzzleType == PuzzleType.PatternShift)
        {
            bool p1Active = playerManager == null || playerManager.IsPlayer1Active();
            Transform startTable = p1Active
                ? (player1Table != null ? player1Table : player2Table)
                : (player2Table != null ? player2Table : player1Table);

            CurrentPhase = GamePhase.PatternMatching;

            BoardDefinition targetBoard = CreateBoardFromTargetPattern(puzzleDefinition);
            if (cubeSwapper != null && startTable != null)
            {
                cubeSwapper.AllowPlayerSwaps = false;
                await cubeSwapper.SetupBoard(startTable, puzzleDefinition, targetBoard);
                cubeSwapper.BuildTargetDisplay(
                    startTable,
                    puzzleDefinition,
                    new Vector3(0f, 0.25f, 0.2f)
                );
            }

            return;
        }

        BoardDefinition solutionBoard = GenerateSolutionBoard();

        int[] cellPatterns = new int[solutionBoard.cells.Length];
        for (int i = 0; i < cellPatterns.Length; i++)
        {
            cellPatterns[i] = Random.Range(0, 5);
        }

        CreatePlayerBoard(player1Table, solutionBoard, player1Cubes, cellPatterns);
        CreatePlayerBoard(player2Table, solutionBoard, player2Cubes, cellPatterns);

        if (puzzleDefinition.puzzleType == PuzzleType.Simon)
        {
            CurrentPhase = GamePhase.Simon;
            simonManager.StartSimon();
            return;
        }

        CurrentPhase = GamePhase.PatternMatching;
        SetupPuzzle();
        SwitchPlayer();
    }

    private void UpdateCanvasDisplay()
    {
        if (canvasStatusText == null || puzzleDefinitions == null || puzzleDefinitions.Length == 0)
            return;

        int currentGameNumber = Mathf.Clamp(currentPuzzleIndex + 1, 1, puzzleDefinitions.Length);
        string objective = CurrentPuzzleName.ToDisplayString();

        canvasStatusText.text = $"Objectives {currentGameNumber} / {puzzleDefinitions.Length}\nCurrent Objective: {objective}";
    }

    private BoardDefinition CreateBoardFromTargetPattern(PuzzleDefinition def)
    {
        int cellCount = def.rows * def.columns;
        BoardDefinition board = new BoardDefinition
        {
            cells = new CellDefinition[cellCount]
        };

        bool hasValidPattern = def.targetPattern != null && def.targetPattern.Length >= cellCount;

        for (int i = 0; i < cellCount; i++)
        {
            CubeState state = hasValidPattern
                ? def.targetPattern[i]
                : GetRandomColourState();

            board.cells[i] = new CellDefinition
            {
                active = true,
                startingState = state
            };
        }

        return board;
    }

    public void SwitchPlayer()
    {
        if (puzzleDefinition != null && puzzleDefinition.puzzleType == PuzzleType.PatternShift && cubeSwapper != null)
        {
            Transform nextTable = playerManager != null && playerManager.IsPlayer1Active()
                ? (player1Table != null ? player1Table : player2Table)
                : (player2Table != null ? player2Table : player1Table);
            cubeSwapper.StartPassAndPlayHandOff(nextTable, puzzleDefinition);
            return;
        }

        SetBoardVisible(player1Cubes, playerManager.IsPlayer1Active());
        SetBoardVisible(player2Cubes, !playerManager.IsPlayer1Active());
    }

    private BoardDefinition GenerateSolutionBoard()
    {
        BoardDefinition board = new BoardDefinition();
        int cellCount = puzzleDefinition.rows * puzzleDefinition.columns;
        board.cells = new CellDefinition[cellCount];

        for (int i = 0; i < cellCount; i++)
        {
            board.cells[i] = new CellDefinition
            {
                active = true,
                startingState = GetRandomColourState()
            };
        }

        return board;
    }

    private void ConfigurePuzzleType()
    {
        switch (puzzleDefinition.puzzleType)
        {
            case PuzzleType.ColourMatch:
                feedbackSystem = new ColourFeedback();
                GameType_Player1.text = GameType_Player2.text = PuzzleName.SystemCalibration.ToDisplayString();
                break;

            case PuzzleType.SoundMatch:
                feedbackSystem = new SoundFeedback();
                GameType_Player1.text = GameType_Player2.text = PuzzleName.SystemCalibration.ToDisplayString();
                break;

            case PuzzleType.HapticMatch:
                feedbackSystem = new HapticFeedback();
                GameType_Player1.text = GameType_Player2.text = PuzzleName.SystemCalibration.ToDisplayString();
                break;

            case PuzzleType.Simon:
                feedbackSystem = new SimonFeedback();
                GameType_Player1.text = GameType_Player2.text = PuzzleName.SignalRelay.ToDisplayString();
                break;

            case PuzzleType.PatternShift:
                feedbackSystem = new ColourFeedback();
                GameType_Player1.text = GameType_Player2.text = PuzzleName.GridReconstruction.ToDisplayString();
                break;
        }
    }

    private void SetBoardVisible(List<PuzzleCube> cubes, bool visible)
    {
        foreach (PuzzleCube cube in cubes)
        {
            if (cube != null)
            {
                Renderer r = cube.GetComponent<Renderer>();
                if (r != null)
                    r.enabled = visible;
            }
        }
    }

    private List<PuzzleCube> GetGuessingPlayerBoard()
    {
        return playerManager.IsPlayer1Active() ? player2Cubes : player1Cubes;
    }

    private void SetupPuzzle()
    {
        List<PuzzleCube> board = GetGuessingPlayerBoard();
        ScrambleBoard(board, 3);
    }

    private void ScrambleBoard(List<PuzzleCube> cubes, int moves)
    {
        List<int> available = new();

        for (int i = 0; i < cubes.Count; i++)
            available.Add(i);

        moves = Mathf.Min(moves, available.Count);

        for (int i = 0; i < moves; i++)
        {
            int randomPos = Random.Range(0, available.Count);
            int cubeIndex = available[randomPos];
            available.RemoveAt(randomPos);

            cubes[cubeIndex].Data.state = GetRandomColourState();
            cubes[cubeIndex].ShowColour();
        }
    }

    public bool CanCurrentPlayerChangeColours()
    {
        bool p1Active = playerManager != null && playerManager.IsPlayer1Active();
        bool p1Mem = playerManager != null && playerManager.Player1IsMemorising;
        bool result = p1Active != p1Mem;

        return result;
    }

    private CubeState GetRandomColourState()
    {
        CubeState[] colours =
        {
            CubeState.Red,
            CubeState.Green,
            CubeState.Blue,
            CubeState.Yellow,
            CubeState.Black
        };

        return colours[Random.Range(0, colours.Length)];
    }

    public bool CheckWin()
    {
        if (puzzleDefinition == null)
            return false;

        bool solved;
        if (puzzleDefinition.puzzleType == PuzzleType.PatternShift && cubeSwapper != null)
        {
Debug.Log($"[CheckWin] PatternShift check: cubeSwapper.AllowPlayerSwaps={cubeSwapper.AllowPlayerSwaps}");
            solved = cubeSwapper.MatchesTargetGrid();
            Debug.Log($"[CheckWin] PatternShift solved={solved}");
        }
        else if (puzzleDefinition.puzzleType == PuzzleType.Simon)
        {
            solved = simonManager != null && simonManager.IsSequenceCompleted;
        }
        else
        {
            solved = puzzleDefinition.winCondition switch
            {
                WinCondition.BoardsIdentical => CheckBoardsIdentical(),
                WinCondition.BoardsMirrored => CheckBoardsMirrored(),
                WinCondition.BoardsRotated => CheckBoardsRotated(),
                _ => false
            };
        }

        if (solved)
        {
            Debug.Log("Puzzle solved!");
            puzzleSolved = true;

            TimerManager.Instance?.AddTime(45f);
            playerManager?.PuzzleSolved();
#if UNITY_IOS || UNITY_ANDROID
            Handheld.Vibrate();
#endif
            winSequenceCoroutine = StartCoroutine(CompleteWinAfterDelay(1f));
        }

        return solved;
    }

    private IEnumerator CompleteWinAfterDelay(float delaySeconds)
    {
        yield return new WaitForSeconds(delaySeconds);

        winSequenceCoroutine = null;
        ClearBoards();
        LoadNextPuzzle();
    }

    private bool CheckBoardsIdentical()
    {
        if (player1Cubes.Count != player2Cubes.Count)
        {
            return false;
        }

        for (int i = 0; i < player1Cubes.Count; i++)
        {
            if (player1Cubes[i].Data.state != player2Cubes[i].Data.state)
                return false;
        }

        return true;
    }

    private bool CheckBoardsMirrored()
    {
        int columns = puzzleDefinition.columns;
        int rows = puzzleDefinition.rows;

        if (player1Cubes.Count < rows * columns || player2Cubes.Count < rows * columns)
            return false;

        for (int row = 0; row < rows; row++)
        {
            for (int col = 0; col < columns; col++)
            {
                int indexA = row * columns + col;
                int indexB = row * columns + (columns - 1 - col);

                if (player1Cubes[indexA].Data.state !=
                    player2Cubes[indexB].Data.state)
                {
                    return false;
                }
            }
        }

        return true;
    }

    private bool CheckBoardsRotated()
    {
        if (player1Cubes.Count != player2Cubes.Count)
            return false;

        int count = player1Cubes.Count;

        for (int i = 0; i < count; i++)
        {
            int rotatedIndex = count - 1 - i;

            if (player1Cubes[i].Data.state !=
                player2Cubes[rotatedIndex].Data.state)
            {
                return false;
            }
        }

        return true;
    }

    private void CreatePlayerBoard(
            Transform parent,
            BoardDefinition board,
            List<PuzzleCube> cubeList,
            int[] cellPatterns = null)
    {
        const float spacingx = 0.2f;
        const float spacingz = 0.3f;

        int columns = puzzleDefinition.columns;
        int rows = puzzleDefinition.rows;

        float boardWidth = (columns - 1) * spacingx;
        float boardHeight = (rows - 1) * spacingz;

        for (int i = 0; i < board.cells.Length; i++)
        {
            if (!board.cells[i].active)
                continue;

            GameObject cube = Instantiate(cubePrefab, parent);

            int column = i % columns;
            int row = i / columns;

            float x = column * spacingx - boardWidth * 0.5f;
            float z = row * spacingz - boardHeight * 0.5f;

            cube.transform.localPosition = new Vector3(
                x,
                0.55f,
                z
            );
            cube.transform.localRotation = Quaternion.identity;

            PuzzleCube puzzleCube = cube.GetComponent<PuzzleCube>();

            if (puzzleCube == null)
            {
                return;
            }

            CubeState state = board.cells[i].startingState;

            puzzleCube.Initialise(
                new CubeData
                {
                    active = true,
                    state = state
                });
            puzzleCube.CubeIndex = i;

            int patternIndex = (cellPatterns != null && i < cellPatterns.Length)
                ? cellPatterns[i]
                : Random.Range(0, 5);

            puzzleCube.ApplyMaterialData(new CubeMaterialData
            {
                state = state,
                style = new CubeStyleData(puzzleCube.MaterialData.style.colourIndex, patternIndex)
            });

            cubeList.Add(puzzleCube);
        }
    }

public void RestartLevel()
    {
        if (puzzleDefinition == null)
            return;

        if (winSequenceCoroutine != null)
        {
            StopCoroutine(winSequenceCoroutine);
            winSequenceCoroutine = null;
        }

        puzzleSolved = false;
        ClearBoards();
        ChangePuzzleDefinition(puzzleDefinition);

        if (playerManager != null)
        {
            playerManager.PuzzleSolved(); // resets phases/flags to StartGame/Waiting
            playerManager.RefreshUI();
        }
    }

}