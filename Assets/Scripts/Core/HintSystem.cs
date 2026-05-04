using UnityEngine;

/// <summary>
/// Automatically displays a contextual hint after a configurable number of
/// consecutive failures on the same puzzle.
///
/// This fulfils the "Adaptive Hint System" listed as optional future scope
/// in the project proposal (PPT Slide 5).
/// </summary>
public class HintSystem : MonoBehaviour
{
    [Tooltip("Number of failures on a single puzzle before a hint is shown.")]
    [SerializeField] private int _failsBeforeHint = 3;

    private static readonly string[] Hints =
    {
        // Index 0 — Puzzle 1: Power Grid
        "HINT (P1): Flip breakers in the order shown on the rack label: 3 → 1 → 4 → 5 → 2.",
        // Index 1 — Puzzle 2: Network Panel
        "HINT (P2): Connect sockets by colour — LEFT to RIGHT. A wrong match now resets ALL connections.",
        // Index 2 — Puzzle 3: Security Keypad
        "HINT (P3): The sticky note on the north wall shows the 6-digit code: 3-1-4-2-6-5.",
        // Index 3 — Puzzle 4: Reactor Calibration
        "HINT (P4): Set each dial to its target value shown in brackets above it, then press CONFIRM.",
    };

    void Start()
    {
        GameEvents.OnPuzzleFailed += OnPuzzleFailed;
    }

    void OnDestroy()
    {
        GameEvents.OnPuzzleFailed -= OnPuzzleFailed;
    }

    private void OnPuzzleFailed(int puzzleIndex, int failCount)
    {
        if (failCount < _failsBeforeHint) return;
        if (puzzleIndex < 1 || puzzleIndex > 4) return;

        // Show hint only on the exact threshold, not on every subsequent failure.
        if (failCount == _failsBeforeHint)
            HUDManager.Instance.ShowMessage(Hints[puzzleIndex - 1], 8f);
    }
}
