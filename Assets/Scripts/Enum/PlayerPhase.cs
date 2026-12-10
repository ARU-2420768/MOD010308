public enum PlayerPhase
{
    Waiting,     // Idle / not this player's active step yet
    StartGame,   // Ready to start or reveal the puzzle
    Memorising,  // Actively viewing/memorising the board or sequence (preferable over past-tense "Memorised")
    Choosing,    // Actively making moves, swapping/tapping cubes, or repeating sequence
    EndTurn,     // Finished action; ready to pass device / end turn
    Solved       // Puzzle completed / round won
}