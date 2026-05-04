using UnityEngine;
using UnityEngine.Events;

public enum PuzzleState { Locked, Active, Solved }

/// <summary>
/// Abstract base class for all puzzles.
///
/// Uses a typed StateMachine&lt;PuzzleState&gt; (Locked → Active → Solved).
/// Transitions raise events through the GameEvents bus so no puzzle has
/// a direct dependency on HUDManager, WarningLight, or AudioManager.
///
/// Subclasses override:
///   OnLocked()         — disable interactive objects
///   OnActivated()      — enable interactive objects, set up state
///   OnSolvedInternal() — lock out interaction after completion
/// </summary>
public abstract class BasePuzzle : MonoBehaviour
{
    // ── FSM ───────────────────────────────────────────────────────────────────

    /// <summary>The formal state machine driving this puzzle's lifecycle.</summary>
    public StateMachine<PuzzleState> FSM { get; private set; }

    public PuzzleState State  => FSM.Current;
    public bool IsActive      => FSM.Is(PuzzleState.Active);
    public bool IsSolved      => FSM.Is(PuzzleState.Solved);

    // ── Meta ──────────────────────────────────────────────────────────────────

    /// <summary>1, 2, or 3 — set by GameManager before Start().</summary>
    public int PuzzleIndex { get; set; }

    /// <summary>How many times the player has failed this puzzle so far.</summary>
    public int FailCount { get; private set; }

    // ── Inspector events (optional wiring in Editor) ──────────────────────────
    public UnityEvent OnSolved = new UnityEvent();
    public UnityEvent OnFailed = new UnityEvent();

    // ── Lifecycle ─────────────────────────────────────────────────────────────

    protected virtual void Awake()
    {
        FSM = new StateMachine<PuzzleState>(PuzzleState.Locked);
        FSM.OnTransition += (_, to) =>
        {
            switch (to)
            {
                case PuzzleState.Locked: OnLocked();         break;
                case PuzzleState.Active: OnActivated();      break;
                case PuzzleState.Solved: OnSolvedInternal(); break;
            }
        };
    }

    // ── Public API ────────────────────────────────────────────────────────────

    public void Lock()
    {
        FSM.TransitionTo(PuzzleState.Locked);
    }

    public void Activate()
    {
        if (IsSolved) return;
        if (FSM.TransitionTo(PuzzleState.Active))
            GameEvents.RaisePuzzleActivated(PuzzleIndex);
    }

    // ── Protected API (called by subclasses) ──────────────────────────────────

    protected void Solve()
    {
        if (FSM.TransitionTo(PuzzleState.Solved))
        {
            GameEvents.RaisePuzzleSolved(PuzzleIndex);
            OnSolved.Invoke();
        }
    }

    protected void Fail()
    {
        FailCount++;
        GameEvents.RaisePuzzleFailed(PuzzleIndex, FailCount);
        OnFailed.Invoke();
    }

    // ── Overrideable hooks ────────────────────────────────────────────────────

    protected virtual void OnLocked()         { }
    protected virtual void OnActivated()      { }
    protected virtual void OnSolvedInternal() { }
}
