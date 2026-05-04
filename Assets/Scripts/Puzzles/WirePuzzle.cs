using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Puzzle 2 — Wire Connection Panel.
///
/// State machine: Locked → Active → Solved
///
/// Six coloured wire endpoints on the LEFT column must be connected to their
/// matching-colour endpoints on the RIGHT column.  Left and right are scrambled
/// so the wires criss-cross when correct.
///
/// Interaction:
///   1. Click any unconnected socket to SELECT it (bright glow).
///   2. Click a socket on the OPPOSITE column.
///      • Same colour  → CONNECTED: a glowing wire is drawn between them.
///      • Wrong colour → FAIL: ALL connections reset (spawned wires destroyed,
///        all sockets return to Idle state).
///   Clicking the same socket twice de-selects it.
///   Clicking a socket on the same column swaps the selection.
///
/// Locked until Puzzle 1 (Power Grid) is solved.
/// </summary>
public class WirePuzzle : BasePuzzle
{
    [Header("Left-column sockets (assign top → bottom)")]
    public WireSocket[] leftSockets;   // 6 sockets

    [Header("Right-column sockets (assign top → bottom, colours scrambled)")]
    public WireSocket[] rightSockets;  // 6 sockets

    [Header("Network indicator light (turns green on solve)")]
    public Renderer networkIndicator;

    private WireSocket           _pending;
    private int                  _connected;
    private readonly List<GameObject> _spawnedWires = new List<GameObject>();

    // ── BasePuzzle hooks ──────────────────────────────────────────────────────

    protected override void OnActivated()
    {
        _pending   = null;
        _connected = 0;
        _spawnedWires.Clear();
        foreach (var s in leftSockets)  { s.SetPuzzle(this); s.SetInteractable(true); }
        foreach (var s in rightSockets) { s.SetPuzzle(this); s.SetInteractable(true); }
    }

    protected override void OnLocked()
    {
        foreach (var s in leftSockets)  s.SetInteractable(false);
        foreach (var s in rightSockets) s.SetInteractable(false);
    }

    protected override void OnSolvedInternal()
    {
        foreach (var s in leftSockets)  s.SetInteractable(false);
        foreach (var s in rightSockets) s.SetInteractable(false);
        if (networkIndicator != null)
            networkIndicator.material.color = new Color(0f, 1f, 0.3f);
    }

    // ── Interaction callback ──────────────────────────────────────────────────

    /// <summary>Called by WireSocket when the player clicks it.</summary>
    public void OnSocketClicked(WireSocket clicked)
    {
        if (!IsActive) return;

        // Nothing pending → select this socket
        if (_pending == null)
        {
            _pending = clicked;
            clicked.SetSelected(true);
            return;
        }

        // Same socket clicked again → deselect
        if (_pending == clicked)
        {
            _pending.SetSelected(false);
            _pending = null;
            return;
        }

        // Same column clicked → switch selection
        if (_pending.SocketSide == clicked.SocketSide)
        {
            _pending.SetSelected(false);
            _pending = clicked;
            clicked.SetSelected(true);
            return;
        }

        // Opposite columns — check colour match
        if (ColorsMatch(_pending.WireColor, clicked.WireColor))
        {
            _pending.SetConnected();
            clicked.SetConnected();
            _spawnedWires.Add(SpawnWire(_pending, clicked));
            AudioManager.Instance?.PlayButtonPress();
            _pending = null;
            _connected++;
            if (_connected == leftSockets.Length)
                Solve();
        }
        else
        {
            // Wrong match — reset ALL connections so the player must start over
            _pending.SetSelected(false);
            _pending = null;
            ResetAllConnections();
            Fail();
        }
    }

    // ── Helpers ───────────────────────────────────────────────────────────────

    private void ResetAllConnections()
    {
        foreach (var w in _spawnedWires) Object.Destroy(w);
        _spawnedWires.Clear();
        _connected = 0;
        foreach (var s in leftSockets)  if (s.IsConnected) s.ResetSocket();
        foreach (var s in rightSockets) if (s.IsConnected) s.ResetSocket();
    }

    static bool ColorsMatch(Color a, Color b)
        => Mathf.Abs(a.r - b.r) < 0.06f &&
           Mathf.Abs(a.g - b.g) < 0.06f &&
           Mathf.Abs(a.b - b.b) < 0.06f;

    /// <summary>
    /// Instantiates a glowing coloured cylinder between the two sockets.
    /// Returns the spawned GameObject so the caller can track it for cleanup.
    /// </summary>
    static GameObject SpawnWire(WireSocket a, WireSocket b)
    {
        var wire = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        wire.name = "ConnectedWire";

        var col = wire.GetComponent<Collider>();
        if (col != null) Object.Destroy(col);

        Vector3 posA     = a.transform.position;
        Vector3 posB     = b.transform.position;
        Vector3 midpoint = (posA + posB) * 0.5f;
        float   halfLen  = Vector3.Distance(posA, posB) * 0.5f;
        Vector3 dir      = (posB - posA).normalized;

        wire.transform.position   = midpoint;
        wire.transform.rotation   = Quaternion.FromToRotation(Vector3.up, dir);
        wire.transform.localScale = new Vector3(0.022f, halfLen, 0.022f);

        var mat = new Material(Shader.Find("Standard"));
        mat.color = a.WireColor * 0.4f;
        MaterialHelper.ApplyEmission(mat, a.WireColor * 3.5f);
        wire.GetComponent<Renderer>().material = mat;
        return wire;
    }
}
