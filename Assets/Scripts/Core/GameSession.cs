using UnityEngine;

/// <summary>
/// Records play-session statistics: elapsed time and per-puzzle failure counts.
/// Written to the Unity console when the game is won, providing data for test reports.
/// </summary>
public class GameSession : MonoBehaviour
{
    public static GameSession Instance { get; private set; }

    // ── Public read-only stats ────────────────────────────────────────────────

    public float StartTime    { get; private set; }
    public float CompleteTime { get; private set; }
    public bool  IsComplete   { get; private set; }

    /// <summary>Seconds since Start(); freezes when the game is won.</summary>
    public float ElapsedSeconds => IsComplete ? CompleteTime - StartTime : Time.time - StartTime;

    /// <summary>Fail counts indexed by puzzle: [0]=P1, [1]=P2, [2]=P3, [3]=P4.</summary>
    public int[] FailCounts { get; } = new int[4];

    public int TotalFails => FailCounts[0] + FailCounts[1] + FailCounts[2] + FailCounts[3];

    // ── Unity lifecycle ───────────────────────────────────────────────────────

    void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
    }

    void Start()
    {
        StartTime = Time.time;
        GameEvents.OnPuzzleFailed += HandlePuzzleFailed;
        GameEvents.OnGameWon      += HandleGameWon;
    }

    void OnDestroy()
    {
        GameEvents.OnPuzzleFailed -= HandlePuzzleFailed;
        GameEvents.OnGameWon      -= HandleGameWon;
    }

    // ── Event handlers ────────────────────────────────────────────────────────

    private void HandlePuzzleFailed(int puzzleIndex, int failCount)
    {
        if (puzzleIndex >= 1 && puzzleIndex <= 4)
            FailCounts[puzzleIndex - 1] = failCount;
    }

    private void HandleGameWon()
    {
        IsComplete   = true;
        CompleteTime = Time.time;
        PrintReport();
    }

    // ── Helpers ───────────────────────────────────────────────────────────────

    /// <summary>MM:SS.s formatted elapsed time — used by ProgressHUD.</summary>
    public string FormattedTime()
    {
        float t = ElapsedSeconds;
        return $"{Mathf.FloorToInt(t / 60f):00}:{t % 60f:00.0}";
    }

    private void PrintReport()
    {
        Debug.Log(
            $"[GameSession] ══ ESCAPE COMPLETE ══\n" +
            $"  Total time : {FormattedTime()}\n" +
            $"  Failures   : {TotalFails} total " +
            $"(P1:{FailCounts[0]}  P2:{FailCounts[1]}  P3:{FailCounts[2]}  P4:{FailCounts[3]})");
    }
}
