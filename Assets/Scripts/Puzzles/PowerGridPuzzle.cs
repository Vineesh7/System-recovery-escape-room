using UnityEngine;

/// <summary>
/// Puzzle 1 — Power Grid Restoration.
///
/// State machine: Locked → Active → Solved
///
/// The player must flip three circuit breakers in the correct left-to-right
/// sequence (CB_1 → CB_2 → CB_3).  Any out-of-order flip:
///   • resets all breakers to Off
///   • calls Fail(), which raises GameEvents.OnPuzzleFailed
///     (HUDManager and WarningLight react independently via the event bus)
///
/// On completion, calls Solve() → GameEvents.OnPuzzleSolved(1) →
/// GameManager advances to Puzzle 2 and LightingManager fades lights up.
/// </summary>
public class PowerGridPuzzle : BasePuzzle
{
    [Header("Circuit breakers — assign in correct order: CB1, CB2, CB3")]
    public CircuitBreaker[] breakers;

    [Header("Power indicator light (turns green on solve)")]
    public Renderer powerIndicator;

    private int _currentStep = 0;

    // ── BasePuzzle hooks ──────────────────────────────────────────────────────

    protected override void OnActivated()
    {
        _currentStep = 0;
        foreach (var b in breakers) { b.SetPuzzle(this); b.SetInteractable(true); }
    }

    protected override void OnLocked()
    {
        foreach (var b in breakers) b.SetInteractable(false);
    }

    protected override void OnSolvedInternal()
    {
        foreach (var b in breakers) b.SetInteractable(false);
        if (powerIndicator != null)
            powerIndicator.material.color = new Color(0f, 1f, 0.3f);
    }

    // ── Interaction callback ──────────────────────────────────────────────────

    /// <summary>Called by CircuitBreaker when the player flips it.</summary>
    public void OnBreakerFlipped(CircuitBreaker breaker)
    {
        if (!IsActive) return;

        if (_currentStep < breakers.Length && breaker == breakers[_currentStep])
        {
            _currentStep++;
            AudioManager.Instance?.PlayBreaker();

            if (_currentStep == breakers.Length)
                Solve();
        }
        else
        {
            ResetBreakers();
            Fail();
        }
    }

    private void ResetBreakers()
    {
        _currentStep = 0;
        foreach (var b in breakers) b.ResetState();
    }
}
