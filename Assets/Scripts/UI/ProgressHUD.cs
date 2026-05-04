using UnityEngine;
using TMPro;

/// <summary>
/// World-space progress panel showing puzzle completion status and elapsed time.
/// Mounted on a panel near the player's starting position so they can always
/// check overall progress at a glance.
///
/// Example display:
///   ┌─ SYSTEM STATUS ──────────────┐
///   │ [P1 POWER]    ✓ RESTORED     │
///   │ [P2 NETWORK]  ● ACTIVE       │
///   │ [P3 SECURITY] ✗ LOCKED       │
///   │ [P4 REACTOR]  ✗ LOCKED       │
///   │ Time: 02:14.3                │
///   └──────────────────────────────┘
/// </summary>
public class ProgressHUD : MonoBehaviour
{
    [Header("Assign world-space TextMeshPro components")]
    public TextMeshPro progressText;
    public TextMeshPro timerText;

    private readonly bool[] _solved = new bool[4];
    private readonly bool[] _active = new bool[4];

    // Colour tags embedded in TMP rich-text.
    private const string ColSolved = "#00FF88";
    private const string ColActive = "#FFD700";
    private const string ColLocked = "#FF4444";

    void Start()
    {
        GameEvents.OnPuzzleActivated += OnPuzzleActivated;
        GameEvents.OnPuzzleSolved    += OnPuzzleSolved;
        GameEvents.OnGameWon         += OnGameWon;
        Refresh();
    }

    void Update()
    {
        if (timerText == null) return;
        if (GameSession.Instance == null) return;
        timerText.text = "Time: " + GameSession.Instance.FormattedTime();
    }

    void OnDestroy()
    {
        GameEvents.OnPuzzleActivated -= OnPuzzleActivated;
        GameEvents.OnPuzzleSolved    -= OnPuzzleSolved;
        GameEvents.OnGameWon         -= OnGameWon;
    }

    // ── Event handlers ────────────────────────────────────────────────────────

    private void OnPuzzleActivated(int index)
    {
        if (index >= 1 && index <= 4) { _active[index - 1] = true; Refresh(); }
    }

    private void OnPuzzleSolved(int index)
    {
        if (index >= 1 && index <= 4) { _solved[index - 1] = true; Refresh(); }
    }

    private void OnGameWon()
    {
        if (progressText != null)
            progressText.text = $"<color={ColSolved}><b>ALL SYSTEMS RESTORED</b>\n\nYOU ESCAPED!</color>";
        if (timerText != null && GameSession.Instance != null)
            timerText.text = $"Final time: {GameSession.Instance.FormattedTime()}";
    }

    // ── Display helpers ───────────────────────────────────────────────────────

    private void Refresh()
    {
        if (progressText == null) return;
        progressText.text =
            "<b>── SYSTEM STATUS ──</b>\n" +
            PuzzleLine(0, "P1 POWER   ") +
            PuzzleLine(1, "P2 NETWORK ") +
            PuzzleLine(2, "P3 SECURITY") +
            PuzzleLine(3, "P4 REACTOR ");
    }

    private string PuzzleLine(int i, string label)
    {
        string status, col;
        if      (_solved[i]) { status = "✓ RESTORED"; col = ColSolved; }
        else if (_active[i]) { status = "● ACTIVE";   col = ColActive; }
        else                 { status = "✗ LOCKED";   col = ColLocked; }
        return $"[{label}]  <color={col}>{status}</color>\n";
    }
}
