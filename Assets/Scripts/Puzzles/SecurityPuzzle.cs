using System.Collections.Generic;
using UnityEngine;
using TMPro;

/// <summary>
/// Puzzle 3 — Security Override Keypad.
///
/// State machine: Locked → Active → Solved
///
/// The player must press keys whose digit values spell out the 4-digit code
/// in order: 2 → 4 → 1 → 3.  The code is visible on the StickyNote prop.
///
/// Any wrong key press immediately resets the entry and calls Fail().
/// Locked until Puzzle 2 (Network Panel) is solved.
/// </summary>
public class SecurityPuzzle : BasePuzzle
{
    [Header("Keys — assign in order: Key1(digit 1), Key2(digit 2), Key3(digit 3), Key4(digit 4)")]
    public KeypadKey[] keys;

    [Header("Correct code as digit values in entry order (default: 2-4-1-3)")]
    public int[] correctCode = { 2, 4, 1, 3 };

    [Header("Security indicator light (turns green on solve)")]
    public Renderer securityIndicator;

    [Header("Optional world-space code display (TextMeshPro)")]
    public TextMeshPro codeDisplay;

    private readonly List<int> _enteredDigits = new List<int>();

    // ── BasePuzzle hooks ──────────────────────────────────────────────────────

    protected override void OnActivated()
    {
        _enteredDigits.Clear();
        UpdateDisplay();
        foreach (var k in keys) { k.SetPuzzle(this); k.SetInteractable(true); }
    }

    protected override void OnLocked()
    {
        foreach (var k in keys) k.SetInteractable(false);
    }

    protected override void OnSolvedInternal()
    {
        foreach (var k in keys) k.SetInteractable(false);
        if (securityIndicator != null)
            securityIndicator.material.color = new Color(0f, 1f, 0.3f);
        if (codeDisplay != null)
            codeDisplay.text = "<color=#00FF88>AUTHORIZED</color>";
    }

    // ── Interaction callback ──────────────────────────────────────────────────

    /// <summary>Called by KeypadKey when the player presses it.</summary>
    public void OnKeyPressed(KeypadKey key)
    {
        if (!IsActive) return;

        int step = _enteredDigits.Count;

        if (key.KeyValue != correctCode[step])
        {
            ResetEntry();
            Fail();
            return;
        }

        _enteredDigits.Add(key.KeyValue);
        AudioManager.Instance?.PlayKeyPress();
        UpdateDisplay();

        if (_enteredDigits.Count == correctCode.Length)
            Solve();
    }

    private void ResetEntry()
    {
        _enteredDigits.Clear();
        UpdateDisplay();
    }

    private void UpdateDisplay()
    {
        if (codeDisplay == null) return;
        var parts = new string[correctCode.Length];
        for (int i = 0; i < correctCode.Length; i++)
            parts[i] = i < _enteredDigits.Count ? _enteredDigits[i].ToString() : "_";
        codeDisplay.text = string.Join(" ", parts);
    }
}
