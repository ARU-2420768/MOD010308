using TMPro;
using UnityEngine;

public class PlayerManager : MonoBehaviour
{
    public static PlayerManager Instance { get; private set; }

    [Header("World & References")]
    [SerializeField] private Transform wall;
    [SerializeField] private Camera arCamera;
    [SerializeField] private GameManager gameManager;

    [Header("Side Activate Buttons")]
    [SerializeField] private ActivateButtonSide player1ActivateButton;
    [SerializeField] private ActivateButtonSide player2ActivateButton;
    [SerializeField] private TMP_Text player1ActivateLabel;
    [SerializeField] private TMP_Text player2ActivateLabel;

    [Header("Instructions & Prompts")]
    [SerializeField] private TextMeshProUGUI screenInstructions;
    [SerializeField] private TMP_Text player1MemorisedText;
    [SerializeField] private TMP_Text player2MemorisedText;

    [Header("Materials")]
    [SerializeField] private Material waitingMaterial;
    [SerializeField] private Material completedMaterial;

    public PlayerPhase Player1Phase { get; private set; }
    public PlayerPhase Player2Phase { get; private set; }
    private bool hasRepeatedSignalPattern;

    private bool clearInstructionsOnSolve;
    private bool player1Active;
    public bool Player2Active => !player1Active;
    public Player ActivePlayer => player1Active ? Player.Player1 : Player.Player2;
    public PlayerPhase ActivePlayerPhase => player1Active ? Player1Phase : Player2Phase;

    public bool Player1IsMemorising { get; private set; }
    public bool PlayerHasMemorisedBoard { get; private set; }
    public bool GameInProgress { get; private set; }

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
    }

    private void Start()
    {
        DeterminePlayerFromWall();
        Player1IsMemorising = player1Active;
        Player1Phase = player1Active ? PlayerPhase.StartGame : PlayerPhase.Waiting;
        Player2Phase = player1Active ? PlayerPhase.Waiting : PlayerPhase.StartGame;
        RefreshUI();
    }

    public bool IsPlayer1Active() => player1Active;

    public bool IsPlayerTurn(Player player) =>
        (player == Player.Player1 && player1Active) || (player == Player.Player2 && Player2Active);

    public bool CurrentPlayerIsMemorising() => player1Active == Player1IsMemorising;

    public PlayerPhase GetPlayerPhase(Player player) =>
        player == Player.Player1 ? Player1Phase : Player2Phase;

    public void SetPlayerPhase(Player player, PlayerPhase phase)
    {
        if (player == Player.Player1)
            Player1Phase = phase;
        else
            Player2Phase = phase;
    }

    public void OnActivateButtonPressed(GameObject clickedButton = null)
    {
        Player owner = ResolveButtonOwner(clickedButton);
        if (!IsPlayerTurn(owner))
            return;

        switch (GetPlayerPhase(owner))
        {
            case PlayerPhase.Waiting:
            case PlayerPhase.StartGame:
                StartRoundForActivePlayer();
                break;

            case PlayerPhase.Memorising:
                bool isSignalRelay = gameManager != null &&
                                     gameManager._puzzleDefinition != null &&
                                     gameManager._puzzleDefinition.puzzleType == PuzzleType.Simon;

                if (isSignalRelay && !hasRepeatedSignalPattern)
                {
                    hasRepeatedSignalPattern = true;
                    if (SimonManager.Instance != null)
                        SimonManager.Instance.RepeatSequence();
                    RefreshUI();
                    break;
                }

                hasRepeatedSignalPattern = false;
                ConfirmBoardMemorised();
                SetPlayerPhase(owner, PlayerPhase.Choosing);
                RefreshUI();
                break;

            case PlayerPhase.Choosing:
                SetPlayerPhase(owner, PlayerPhase.EndTurn);
                RefreshUI();
                break;

            case PlayerPhase.EndTurn:
                SwitchPlayer();
                break;
        }
    }

    public void StartRoundForActivePlayer()
    {
        hasRepeatedSignalPattern = false;
        clearInstructionsOnSolve = false;
        Player1IsMemorising = player1Active;
        PlayerHasMemorisedBoard = false;
        GameInProgress = true;
        SetPlayerPhase(ActivePlayer, PlayerPhase.Memorising);

        if (gameManager != null)
            gameManager.StartGame();

        RefreshUI();
    }

    public void ConfirmBoardMemorised()
    {
        if (!CurrentPlayerIsMemorising())
            return;

        PlayerHasMemorisedBoard = true;
#if UNITY_IOS || UNITY_ANDROID
        Handheld.Vibrate();
#endif
    }

    public void SwitchPlayer()
    {
        Player previousPlayer = ActivePlayer;
        player1Active = !player1Active;

        SetPlayerPhase(previousPlayer, PlayerPhase.Waiting);
        SetPlayerPhase(ActivePlayer, GameInProgress ? PlayerPhase.Choosing : PlayerPhase.StartGame);

        if (gameManager != null)
            gameManager.SwitchPlayer();

        RefreshUI();
    }

    public void PuzzleSolved()
    {
        hasRepeatedSignalPattern = false;
        GameInProgress = false;
        clearInstructionsOnSolve = true;
        Player1Phase = player1Active ? PlayerPhase.StartGame : PlayerPhase.Waiting;
        Player2Phase = Player2Active ? PlayerPhase.StartGame : PlayerPhase.Waiting;
        RefreshUI();
    }

    public void RefreshUI()
    {
        UpdateInstructions();
        UpdateMemorisedPrompts();
        UpdateButton(Player.Player1, player1ActivateButton, player1ActivateLabel, Player1Phase);
        UpdateButton(Player.Player2, player2ActivateButton, player2ActivateLabel, Player2Phase);
    }

    private void DeterminePlayerFromWall()
    {
        if (wall == null || arCamera == null)
            return;

        Vector3 localCam = wall.InverseTransformPoint(arCamera.transform.position);
        player1Active = localCam.z < 0f;
    }

    private Player ResolveButtonOwner(GameObject clickedButton)
    {
        if (clickedButton != null)
        {
            ActivateButtonSide side = clickedButton.GetComponentInParent<ActivateButtonSide>();
            if (side != null)
                return side.ownerPlayer;

            if (wall != null)
                return wall.InverseTransformPoint(clickedButton.transform.position).z < 0f ? Player.Player1 : Player.Player2;
        }

        return ActivePlayer;
    }

    private void UpdateInstructions()
    {
        if (screenInstructions == null || gameManager == null || gameManager._puzzleDefinition == null)
            return;

        if (clearInstructionsOnSolve)
        {
            screenInstructions.text = string.Empty;
            return;
        }

        screenInstructions.text = !player1Active
            ? gameManager._puzzleDefinition.instructionsPlayer1
            : gameManager._puzzleDefinition.instructionsPlayer2;

    }

    private void UpdateMemorisedPrompts()
    {
        if (player1MemorisedText != null)
            player1MemorisedText.text = "";
        if (player2MemorisedText != null)
            player2MemorisedText.text = "";

        if (!CurrentPlayerIsMemorising())
            return;

        const string prompt = "Click when you have memorised";
        if (player1Active && player1MemorisedText != null)
            player1MemorisedText.text = prompt;
        else if (Player2Active && player2MemorisedText != null)
            player2MemorisedText.text = prompt;
    }

    private void UpdateButton(Player player, ActivateButtonSide button, TMP_Text label, PlayerPhase phase)
    {
        bool isTurn = IsPlayerTurn(player);

        if (button != null && waitingMaterial != null && completedMaterial != null)
        {
            Renderer rend = button.GetComponentInChildren<Renderer>();
            if (rend != null)
                rend.material = isTurn ? completedMaterial : waitingMaterial;
        }

        TMP_Text targetLabel = label != null
            ? label
            : (button != null ? button.GetComponentInChildren<TMP_Text>(true) : null);

        if (targetLabel == null)
        {
            string buttonPath = button != null ? button.gameObject.name : "NULL";
            int childCount = button != null ? button.transform.childCount : 0;
            string firstChildName = (button != null && childCount > 0) ? button.transform.GetChild(0).name : "none";
            return;
        }

        if (!isTurn || phase == PlayerPhase.Waiting)
        {
            targetLabel.text = "Waiting";
            return;
        }

        PuzzleName puzzle = (gameManager != null && gameManager._puzzleDefinition != null)
            ? gameManager._puzzleDefinition.puzzleName
            : PuzzleName.SystemCalibration;

        targetLabel.text = phase switch
        {
            PlayerPhase.StartGame => puzzle.StartString(),
            PlayerPhase.Memorising => puzzle.StartConfirm(),
            PlayerPhase.Choosing => puzzle.EndOfMemorising(),
            PlayerPhase.EndTurn => puzzle.StartPassTurn(),
            _ => "Activate"
        };

    }
}