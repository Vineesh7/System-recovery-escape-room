using System;

/// <summary>
/// Central event bus for the escape room.
///
/// Decouples senders (puzzles) from receivers (HUD, lights, audio, stats).
/// No component needs a direct reference to another — they communicate only
/// through these static events.
///
/// Pattern: Raise* methods are the only write path; subscribers are read-only.
/// Always unsubscribe in OnDestroy to avoid memory leaks.
/// </summary>
public static class GameEvents
{
    // ── Game lifecycle ────────────────────────────────────────────────────────

    /// <summary>Fired once in GameManager.Start after all puzzles are initialised.</summary>
    public static event Action OnGameStarted;

    /// <summary>Fired when all three puzzles are solved and the exit door opens.</summary>
    public static event Action OnGameWon;

    // ── Puzzle lifecycle ──────────────────────────────────────────────────────

    /// <summary>Fired when a puzzle transitions to Active state. Arg: puzzleIndex (1–3).</summary>
    public static event Action<int> OnPuzzleActivated;

    /// <summary>Fired when a puzzle is fully solved. Arg: puzzleIndex (1–3).</summary>
    public static event Action<int> OnPuzzleSolved;

    /// <summary>
    /// Fired on every wrong player action within a puzzle.
    /// Args: puzzleIndex (1–3), cumulative fail count for that puzzle.
    /// </summary>
    public static event Action<int, int> OnPuzzleFailed;

    // ── Raise helpers ─────────────────────────────────────────────────────────

    public static void RaiseGameStarted()                         => OnGameStarted?.Invoke();
    public static void RaiseGameWon()                             => OnGameWon?.Invoke();
    public static void RaisePuzzleActivated(int index)            => OnPuzzleActivated?.Invoke(index);
    public static void RaisePuzzleSolved(int index)               => OnPuzzleSolved?.Invoke(index);
    public static void RaisePuzzleFailed(int index, int failCount) => OnPuzzleFailed?.Invoke(index, failCount);
}
