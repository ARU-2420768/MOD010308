using System.Collections.Generic;
using UnityEngine;

[System.Serializable]
public struct CubeStyleData
{
    public int colourIndex;
    public int patternIndex;

    public CubeStyleData(int colourIndex, int patternIndex)
    {
        this.colourIndex = colourIndex;
        this.patternIndex = patternIndex;
    }

    public bool Matches(CubeStyleData other)
    {
        return colourIndex == other.colourIndex && patternIndex == other.patternIndex;
    }
}

public static class GridStyleGenerator
{
    public static void GenerateRoundStyles(
        int slotCount,
        int colourCount,
        int patternCount,
        out List<CubeStyleData> targetStyles,
        out List<CubeStyleData> startingStyles)
    {
        colourCount = Mathf.Max(1, colourCount);
        patternCount = Mathf.Max(1, patternCount);

        targetStyles = new List<CubeStyleData>(slotCount);
        for (int i = 0; i < slotCount; i++)
        {
            int c = Random.Range(0, colourCount);
            int p = Random.Range(0, patternCount);
            targetStyles.Add(new CubeStyleData(c, p));
        }

        startingStyles = new List<CubeStyleData>(targetStyles);
        Shuffle(startingStyles);

        // If shuffling happened to leave every cube already in place, do one swap so there is a puzzle to solve
        if (startingStyles.Count > 1 && IsAlreadySolved(startingStyles, targetStyles))
        {
            (startingStyles[0], startingStyles[1]) = (startingStyles[1], startingStyles[0]);
        }
    }

    private static void Shuffle<T>(List<T> list)
    {
        for (int i = list.Count - 1; i > 0; i--)
        {
            int j = Random.Range(0, i + 1);
            (list[i], list[j]) = (list[j], list[i]);
        }
    }

    private static bool IsAlreadySolved(List<CubeStyleData> current, List<CubeStyleData> target)
    {
        for (int i = 0; i < target.Count; i++)
        {
            if (!current[i].Matches(target[i]))
                return false;
        }
        return true;
    }
}