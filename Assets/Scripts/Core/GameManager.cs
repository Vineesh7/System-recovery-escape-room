using UnityEngine;

/// <summary>
/// Top-level orchestrator.
///
/// Assigns puzzle indices, sets initial states, and advances the puzzle chain
/// by listening to GameEvents.OnPuzzleSolved.
/// Does not contain any puzzle logic itself — it only manages ordering.
/// </summary>
public class GameManager : MonoBehaviour
{
    public static GameManager Instance { get; private set; }

    [Header("Puzzles — wired automatically by EscapeRoomSceneBuilder")]
    public BasePuzzle powerGridPuzzle;
    public BasePuzzle networkPuzzle;      // wired to WirePuzzle
    public BasePuzzle securityPuzzle;     // wired to SecurityPuzzle
    public BasePuzzle calibrationPuzzle;  // wired to CalibrationPuzzle

    [Header("Exit")]
    public ExitDoor exitDoor;

    public bool IsGameWon { get; private set; }

    // ── Lifecycle ─────────────────────────────────────────────────────────────

    void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
    }

    void Start()
    {
        if (powerGridPuzzle == null || networkPuzzle == null ||
            securityPuzzle == null || calibrationPuzzle == null || exitDoor == null)
        {
            Debug.LogError("[GameManager] One or more puzzle references are null. " +
                           "Run  EscapeRoom → Build Scene  then press Play again.");
            return;
        }

        powerGridPuzzle.PuzzleIndex   = 1;
        networkPuzzle.PuzzleIndex     = 2;
        securityPuzzle.PuzzleIndex    = 3;
        calibrationPuzzle.PuzzleIndex = 4;

        powerGridPuzzle.Activate();
        networkPuzzle.Lock();
        securityPuzzle.Lock();
        calibrationPuzzle.Lock();

        GameEvents.OnPuzzleSolved += OnPuzzleSolved;
        GameEvents.RaiseGameStarted();
    }

    void OnDestroy()
    {
        GameEvents.OnPuzzleSolved -= OnPuzzleSolved;
    }

    // ── Event handler ─────────────────────────────────────────────────────────

    private void OnPuzzleSolved(int index)
    {
        switch (index)
        {
            case 1: networkPuzzle.Activate();     break;
            case 2: securityPuzzle.Activate();    break;
            case 3: calibrationPuzzle.Activate(); break;
            case 4: WinGame();                    break;
        }
    }

    private void WinGame()
    {
        IsGameWon = true;
        exitDoor.Unlock();
        GameEvents.RaiseGameWon();
    }
}
