using TMPro;
using UnityEngine;

public class TimerManager : MonoBehaviour
{
    [SerializeField] private TMP_Text timerText;

    public static TimerManager Instance {get; private set;}

    private float remainingTime = 600f;

    public float RemainingTime => remainingTime;

    private bool timerRunning = true;

    private void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
        }
    }

    private void Update()
    {
        if (!timerRunning)
            return;

        remainingTime -= Time.deltaTime;

        if (remainingTime <= 0)
        {
            remainingTime = 0;

            timerRunning = false;

            GameOver();
        }

        UpdateDisplay();
    }

    private void UpdateDisplay()
    {
        int minutes =
            Mathf.FloorToInt(remainingTime / 60);

        int seconds =
            Mathf.FloorToInt(remainingTime % 60);

        timerText.color = remainingTime < 30f ? Color.red : Color.white;

        timerText.text =
            $"GRID RESET IN:\n{minutes:00}:{seconds:00}";
    }

    public void UpdateObjectives()
    {
        
    }

    public void AddPenalty(float seconds)
    {
        remainingTime -= seconds;
    }

    public void AddTime(float seconds)
    {
        remainingTime += seconds;
        if (remainingTime > 0f)
        {
            timerRunning = true;
        }
        UpdateDisplay();
    }

    private void GameOver()
    {
        Debug.Log("GRID RESET FAILED");
    }
}