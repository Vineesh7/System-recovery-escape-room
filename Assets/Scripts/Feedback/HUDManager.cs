using System.Collections;
using UnityEngine;
using TMPro;

/// <summary>
/// Singleton HUD controller — drives all world-space text feedback.
///
/// Subscribes to GameEvents so no puzzle or manager needs a direct reference
/// to this class (except HintSystem, which must call ShowMessage explicitly).
///
/// Message priority: warnings override status messages on the same text field.
/// </summary>
public class HUDManager : MonoBehaviour
{
    public static HUDManager Instance { get; private set; }

    [Header("World-space TextMeshPro references (assigned by scene builder)")]
    public TextMeshPro statusText;
    public TextMeshPro warningText;
    public GameObject  successPanel;

    private static readonly Color ColStatus  = Color.white;
    private static readonly Color ColWarning = new Color(1f, 0.25f, 0.25f);

    // Per-puzzle messages keyed by puzzle index (1–4).
    private static readonly string[] ActivatedMsgs =
    {
        "PUZZLE 1: Restore power — flip circuit breakers in order: 3 → 1 → 4 → 5 → 2.",
        "PUZZLE 2: Connect matching coloured wires — click a socket on the LEFT column, then the same colour on the RIGHT.",
        "PUZZLE 3: Enter the security code — see the sticky note on the north wall. Press keys: 3 → 1 → 4 → 2 → 6 → 5.",
        "PUZZLE 4: Set reactor dials to [4][7][2][6] — see calibration display on south wall. Press CONFIRM when ready.",
    };

    private static readonly string[] SolvedMsgs =
    {
        "POWER RESTORED — Wire panel is now active.",
        "NETWORK RESTORED — Security terminal is now active.",
        "SECURITY CLEARED — Reactor calibration panel is now active.",
        "REACTOR CALIBRATED — Exit door is unlocking!",
    };

    private static readonly string[] FailedMsgs =
    {
        "Wrong order! Breakers have been reset.",
        "Wrong colour match! All wire connections have been reset.",
        "Wrong key! Code entry has been reset.",
        "Wrong calibration! All dials have been reset to zero.",
    };

    private Coroutine _statusRoutine;
    private Coroutine _warningRoutine;

    // ── Lifecycle ─────────────────────────────────────────────────────────────

    void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
        if (successPanel != null) successPanel.SetActive(false);
    }

    void Start()
    {
        GameEvents.OnPuzzleActivated += idx => ShowMessage(ActivatedMsgs[idx - 1], 8f);
        GameEvents.OnPuzzleSolved    += idx => ShowMessage(SolvedMsgs[idx - 1],    5f);
        GameEvents.OnPuzzleFailed    += (idx, _) => ShowWarning(FailedMsgs[idx - 1], 3f);
        GameEvents.OnGameWon         += OnGameWon;
    }

    void OnDestroy()
    {
        GameEvents.OnGameWon -= OnGameWon;
    }

    // ── Public API (used by HintSystem) ───────────────────────────────────────

    public void ShowMessage(string msg, float duration = 5f)
    {
        if (statusText == null) { Debug.Log("[HUD] " + msg); return; }
        if (_statusRoutine != null) StopCoroutine(_statusRoutine);
        _statusRoutine = StartCoroutine(ShowFor(statusText, msg, ColStatus, duration));
    }

    public void ShowWarning(string msg, float duration = 3f)
    {
        TextMeshPro target = warningText != null ? warningText : statusText;
        if (target == null) { Debug.LogWarning("[HUD WARNING] " + msg); return; }
        if (_warningRoutine != null) StopCoroutine(_warningRoutine);
        _warningRoutine = StartCoroutine(ShowFor(target, msg, ColWarning, duration));
    }

    // ── Private ───────────────────────────────────────────────────────────────

    private void OnGameWon()
    {
        if (successPanel != null) successPanel.SetActive(true);
        ShowMessage("SYSTEM FULLY RESTORED.\nYou escaped the control room!", 60f);
    }

    private IEnumerator ShowFor(TextMeshPro tmp, string msg, Color color, float duration)
    {
        tmp.text  = msg;
        tmp.color = color;
        yield return new WaitForSeconds(duration);
        if (tmp.text == msg) tmp.text = "";  // don't clear if overwritten
    }
}
