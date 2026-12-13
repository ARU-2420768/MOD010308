using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class SimonManager : MonoBehaviour
{

    [SerializeField] private WallManager wallManager;

    private static SimonManager simonManager;
    public static SimonManager Instance => simonManager;
    public bool IsSequenceCompleted { get; private set; }

    private List<int> sequence = new();
    private SimonState currentState;

    private List<PuzzleCube> cubes;

    private int playerIndex = 0;

    private void Awake()
    {
        if (simonManager != null && simonManager != this)
        {
            Destroy(gameObject);
            return;
        }
        simonManager = this;
    }

    public void GenerateSequence(int length)
    {
        sequence.Clear();

        if (cubes == null || cubes.Count == 0)
        {
            return;
        }

        for (int i = 0; i < length; i++)
        {
            sequence.Add(Random.Range(0, cubes.Count));
        }
    }

    public void RepeatSequence()
    {
        if (currentState == SimonState.Showing)
            return;

        IsSequenceCompleted = false;
        playerIndex = 0;
        StartCoroutine(ShowSequence());
    }

    public void StartSimon(bool keepExistingSequence = false, bool startWaitingForInput = false)
    {
        if (GameManager.Instance == null || GameManager.Instance._puzzleDefinition == null)
        {
            return;
        }

        cubes = GameManager.Instance.GetCurrentBoard();
        if (cubes == null || cubes.Count == 0)
        {
            return;
        }

        foreach (var cube in cubes)
        {
            if (cube == null) continue;
            Renderer r = cube.GetComponent<Renderer>();
            if (r != null) r.enabled = true;
        }

        IsSequenceCompleted = false;
        playerIndex = 0;

        bool hasExisting = keepExistingSequence && sequence != null && sequence.Count > 0;
        if (!hasExisting)
        {
            GenerateSequence(GameManager.Instance._puzzleDefinition.simonSequenceLength);
        }

        if (startWaitingForInput && sequence.Count > 0)
        {
            currentState = SimonState.WaitingForInput;
        }
        else
        {
            StartCoroutine(ShowSequence());
        }
    }

    public bool CheckInput(int cubeIndex)
    {

        if (currentState != SimonState.WaitingForInput)
        {
            return false;
        }

        if (cubeIndex != sequence[playerIndex])
        {
            IsSequenceCompleted = false;
            playerIndex = 0;
            return false;
        }

        playerIndex++;

        if (playerIndex >= sequence.Count)
        {
            IsSequenceCompleted = true; playerIndex = 0;
            wallManager.DamageWall(GameManager.Instance._puzzleDefinition.wallDamage);
            return true;
        }

        return false;
    }

    private IEnumerator ShowSequence()
    {
        currentState = SimonState.Showing;

        if (cubes == null || cubes.Count == 0 || sequence.Count == 0)
        {
            currentState = SimonState.WaitingForInput;
            yield break;
        }

        float flashDuration =
            GameManager.Instance
                ._puzzleDefinition
                .simonFlashDuration;

        float pauseDuration =
            GameManager.Instance
                ._puzzleDefinition
                .simonPauseDuration;

        foreach (var index in sequence)
        {

            cubes[index].Highlight();

            yield return new WaitForSeconds(
                flashDuration
            );

            cubes[index].Normal();

            yield return new WaitForSeconds(
                pauseDuration
            );
        }

        playerIndex = 0;

        currentState = SimonState.WaitingForInput;
    }

}