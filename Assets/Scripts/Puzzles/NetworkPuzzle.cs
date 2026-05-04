using UnityEngine;

/// <summary>
/// Puzzle 2 — Network Patch Panel.
///
/// State machine: Locked → Active → Solved
///
/// The player must press four buttons in the correct sequence: A → C → B → D.
/// The sequence is shown on the ClueCard prop in the scene.
///
/// Any wrong press resets all buttons and calls Fail().
/// Locked until Puzzle 1 (Power Grid) is solved.
/// </summary>
public class NetworkPuzzle : BasePuzzle
{
    [Header("Buttons — assign in alphabetical order: A(0), B(1), C(2), D(3)")]
    public NetworkButton[] buttons;

    [Header("Correct sequence as indices (A=0, B=1, C=2, D=3) — default: A→C→B→D")]
    public int[] correctSequence = { 0, 2, 1, 3 };

    [Header("Network indicator light (turns green on solve)")]
    public Renderer networkIndicator;

    private int _currentStep = 0;

    // ── BasePuzzle hooks ──────────────────────────────────────────────────────

    protected override void OnActivated()
    {
        _currentStep = 0;
        foreach (var b in buttons) { b.SetPuzzle(this); b.SetInteractable(true); }
    }

    protected override void OnLocked()
    {
        foreach (var b in buttons) b.SetInteractable(false);
    }

    protected override void OnSolvedInternal()
    {
        foreach (var b in buttons) b.SetInteractable(false);
        if (networkIndicator != null)
            networkIndicator.material.color = new Color(0f, 1f, 0.3f);
    }

    // ── Interaction callback ──────────────────────────────────────────────────

    /// <summary>Called by NetworkButton when the player presses it.</summary>
    public void OnButtonPressed(NetworkButton button)
    {
        if (!IsActive) return;

        int pressedIndex = System.Array.IndexOf(buttons, button);
        if (pressedIndex < 0) return;

        if (_currentStep < correctSequence.Length && pressedIndex == correctSequence[_currentStep])
        {
            button.SetPressed();
            _currentStep++;
            AudioManager.Instance?.PlayButtonPress();

            if (_currentStep == correctSequence.Length)
                Solve();
        }
        else
        {
            ResetButtons();
            Fail();
        }
    }

    private void ResetButtons()
    {
        _currentStep = 0;
        foreach (var b in buttons) b.ResetState();
    }
}
