using System.Collections.Generic;

public enum PuzzleName
{
    SystemCalibration,
    SignalRelay,
    GridReconstruction
}


public static class PuzzleNameExtensions
{
    private static readonly Dictionary<PuzzleName, string> DisplayNames = new()
    {
        { PuzzleName.SystemCalibration, "System Calibration" },
        { PuzzleName.SignalRelay, "Signal Relay" },
        { PuzzleName.GridReconstruction, "Grid Reconstruction" }
    };

    private static readonly Dictionary<PuzzleName, string> StartPuzzleText = new()
    {
        { PuzzleName.SystemCalibration, "Show Calibration" },
        { PuzzleName.SignalRelay, "Show Relay" },
        { PuzzleName.GridReconstruction, "Show Grid" }
    };

    private static readonly Dictionary<PuzzleName, string> ConfirmMemorisedButtonText = new()
    {
        { PuzzleName.SystemCalibration, "Pattern Memorised" },
        { PuzzleName.SignalRelay, "Repeat Pattern" },
        { PuzzleName.GridReconstruction, "Grid Memorised" }
    };

    private static readonly Dictionary<PuzzleName, string> MemorisedButtonText = new()
    {
        { PuzzleName.SystemCalibration, "System Stable" },
        { PuzzleName.SignalRelay, "Pattern Memorised" },
        { PuzzleName.GridReconstruction, "Grid Stable" }
    };


    private static readonly Dictionary<PuzzleName, string> PassTurnButtonText = new()
{
    { PuzzleName.SystemCalibration, "Pass Device" },
    { PuzzleName.SignalRelay, "Pass Device" },
    { PuzzleName.GridReconstruction, "Pass Device" }
};

    public static string ToDisplayString(this PuzzleName puzzleName)
    {
        return DisplayNames.TryGetValue(puzzleName, out string label)
            ? label
            : puzzleName.ToString();
    }

    public static string StartString(this PuzzleName puzzleName)
    {
        return StartPuzzleText.TryGetValue(puzzleName, out string label)
            ? label
            : puzzleName.ToString();
    }

    public static string StartConfirm(this PuzzleName puzzleName)
    {
        return ConfirmMemorisedButtonText.TryGetValue(puzzleName, out string label)
            ? label
            : puzzleName.ToString();
    }

    public static string EndOfMemorising(this PuzzleName puzzleName)
    {
        return MemorisedButtonText.TryGetValue(puzzleName, out string label)
            ? label
            : puzzleName.ToString();
    }

    public static string StartPassTurn(this PuzzleName puzzleName)
    {
        return PassTurnButtonText.TryGetValue(puzzleName, out string label)
            ? label
            : puzzleName.ToString();
    }


}