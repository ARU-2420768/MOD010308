using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class SimonManager : MonoBehaviour
{

    [SerializeField] private WallManager wallManager;

    private static SimonManager simonManager;
    public static SimonManager Instance => simonManager;


    private List<int> sequence = new();
    private SimonState currentState;

    private List<PuzzleCube> cubes;

    private int playerIndex = 0;

    private void Awake()
    {
        if (simonManager != null && simonManager != this)
        {
            Debug.LogWarning($"[SimonManager] Duplicate SimonManager on {gameObject.name}; destroying extra instance.");
            Destroy(gameObject);
            return;
        }
        simonManager = this;
    }

    public void GenerateSequence(int length)
    {
        sequence.Clear();

        for (int i = 0; i < length; i++)
        {
            Debug.LogWarning("[SimonManager] Cannot generate sequence: cubes list is null or empty.");
            sequence.Add(Random.Range(0, cubes.Count));
        }
        Debug.Log($"[SimonManager] Generated sequence (length={length}): [{string.Join(",", sequence)}]");
    }

    public void StartSimon()
    {
        Debug.Log($"[SimonManager:{GetInstanceID()}] StartSimon: cubes={(cubes != null ? cubes.Count : -1)}");
        if (GameManager.Instance == null || GameManager.Instance._puzzleDefinition == null)
        {
            Debug.LogError("[SimonManager] GameManager or _puzzleDefinition is null.");
            return;
        }

        cubes = GameManager.Instance.GetCurrentBoard();
        Debug.Log($"[SimonManager] StartSimon: cubes={(cubes != null ? cubes.Count : -1)}, seqLen={GameManager.Instance._puzzleDefinition.simonSequenceLength}, flash={GameManager.Instance._puzzleDefinition.simonFlashDuration}, pause={GameManager.Instance._puzzleDefinition.simonPauseDuration}");


        foreach (var cube in cubes)
        {
            Debug.Log(
                cube.Data.state
            );
        }
        GenerateSequence(GameManager.Instance._puzzleDefinition.simonSequenceLength);
        StartCoroutine(ShowSequence());
        Debug.Log(string.Join(",", sequence));
    }

    public bool CheckInput(int cubeIndex)
    {

        if (currentState != SimonState.WaitingForInput)
        {
            return false;
        }

        if (cubeIndex != sequence[playerIndex])
        {
            Debug.Log($"Expected {sequence[playerIndex]}");
            Debug.Log($"Pressed {cubeIndex}");
            return false;
        }

        playerIndex++;

        if (playerIndex >= sequence.Count)
        {
            Debug.Log("Success");
            playerIndex = 0;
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
            Debug.LogWarning("[SimonManager] ShowSequence aborted: empty cubes or sequence.");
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