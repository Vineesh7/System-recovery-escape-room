using UnityEngine;
using TMPro;

/// <summary>
/// Puzzle 4 — Reactor Calibration.
///
/// State machine: Locked → Active → Solved
///
/// The player must set four rotary dials to a target sequence [4, 7, 2, 6]
/// displayed on the reference screen above the panel, then press CONFIRM.
///
///   • Each dial click increments its value 0 → 1 → … → 9 → 0.
///   • Pressing CONFIRM with incorrect values resets all dials to 0 and calls Fail().
///   • Pressing CONFIRM with all values matching the target calls Solve().
///
/// Locked until Puzzle 3 (Security Keypad) is solved.
/// </summary>
public class CalibrationPuzzle : BasePuzzle
{
    [Header("Dials — assign in order: Dial0, Dial1, Dial2, Dial3")]
    public DialButton[] dials;

    [Header("Confirm button")]
    public ConfirmButton confirmBtn;

    [Header("Calibration indicator light (turns green on solve)")]
    public Renderer calibIndicator;

    [Header("Live current-value display (TextMeshPro)")]
    public TextMeshPro calibDisplay;

    [Header("Target value for each dial (default: 4-7-2-6)")]
    public int[] targetValues = { 4, 7, 2, 6 };

    // ── BasePuzzle hooks ──────────────────────────────────────────────────────

    protected override void OnActivated()
    {
        foreach (var d in dials) { d.SetPuzzle(this); d.SetInteractable(true); }
        confirmBtn.SetPuzzle(this);
        confirmBtn.SetInteractable(true);
        UpdateDisplay();
    }

    protected override void OnLocked()
    {
        foreach (var d in dials) d.SetInteractable(false);
        confirmBtn.SetInteractable(false);
    }

    protected override void OnSolvedInternal()
    {
        foreach (var d in dials) d.SetInteractable(false);
        confirmBtn.SetInteractable(false);
        if (calibIndicator != null)
            calibIndicator.material.color = new Color(0f, 1f, 0.3f);
        if (calibDisplay != null)
            calibDisplay.text = "<color=#00FF88>CALIBRATED</color>";
    }

    // ── Interaction callbacks ─────────────────────────────────────────────────

    /// <summary>Called by DialButton whenever its value changes.</summary>
    public void OnDialChanged() => UpdateDisplay();

    /// <summary>Called by ConfirmButton when the player presses it.</summary>
    public void OnConfirmPressed()
    {
        if (!IsActive) return;

        for (int i = 0; i < dials.Length; i++)
        {
            if (dials[i].CurrentValue != targetValues[i])
            {
                foreach (var d in dials) d.ResetValue();
                UpdateDisplay();
                Fail();
                return;
            }
        }
        Solve();
    }

    // ── Private ───────────────────────────────────────────────────────────────

    private void UpdateDisplay()
    {
        if (calibDisplay == null) return;
        string s = "";
        for (int i = 0; i < dials.Length; i++)
        {
            if (i > 0) s += "  ";
            s += dials[i].CurrentValue.ToString();
        }
        calibDisplay.text = s;
    }
}
