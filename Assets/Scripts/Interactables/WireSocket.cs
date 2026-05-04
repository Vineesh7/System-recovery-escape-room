using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;

/// <summary>
/// A coloured wire endpoint on the wire-connection panel.
///
/// Visual states:
///   Locked    — dark gray, no emission
///   Idle      — dim colour tint + soft glow  (puzzle active, unconnected)
///   Selected  — very bright pulse            (player clicked this, waiting for partner)
///   Connected — solid glow, locked out       (pair successfully matched)
/// </summary>
[RequireComponent(typeof(Renderer))]
public class WireSocket : MonoBehaviour
{
    public enum Side { Left, Right }

    [Tooltip("Which column this socket belongs to")]
    public Side SocketSide;

    [Tooltip("The wire colour — set in the scene builder")]
    public Color WireColor = Color.red;

    private bool _isConnected;
    public bool IsConnected => _isConnected;

    private WirePuzzle         _puzzle;
    private Renderer           _renderer;
    private Material           _mat;
    private XRBaseInteractable _xri;

    // HDR emission levels
    Color EmIdle      => WireColor * 0.6f;
    Color EmSelected  => WireColor * 6.0f;
    Color EmConnected => WireColor * 3.0f;

    void Awake()
    {
        _renderer = GetComponent<Renderer>();
        _mat = new Material(Shader.Find("Standard"));
        _renderer.material = _mat;

        _xri = GetComponent<XRBaseInteractable>();
        if (_xri != null) _xri.selectEntered.AddListener(_ => TryClick());

        ApplyLocked();
    }

    void Start()
    {
        // Idle-coloured even before puzzle activates so it's identifiable in the scene.
        // Will be overridden to locked by BasePuzzle.OnLocked if needed.
    }

    // ── Public API ────────────────────────────────────────────────────────────

    public void SetPuzzle(WirePuzzle puzzle)
    {
        _puzzle = puzzle;
        ApplyIdle();
    }

    public void SetInteractable(bool value)
    {
        if (_xri != null) _xri.enabled = value;
        if (!value) ApplyLocked();
        else if (!IsConnected) ApplyIdle();
    }

    public void SetSelected(bool on)
    {
        if (IsConnected) return;
        if (on) ApplySelected(); else ApplyIdle();
    }

    public void SetConnected()
    {
        _isConnected = true;
        _mat.color = WireColor * 0.35f;
        MaterialHelper.SetMetallic(_mat, 0.6f);
        MaterialHelper.SetSmooth(_mat, 0.75f);
        MaterialHelper.ApplyEmission(_mat, EmConnected);
        if (_xri != null) _xri.enabled = false;
    }

    public void ResetSocket()
    {
        _isConnected = false;
        if (_xri != null) _xri.enabled = true;
        ApplyIdle();
    }

    // ── Internal ──────────────────────────────────────────────────────────────

    void TryClick()
    {
        if (_puzzle == null || IsConnected) return;
        _puzzle.OnSocketClicked(this);
    }

    void OnMouseDown() => TryClick();

    void ApplyLocked()
    {
        _mat.color = new Color(0.10f, 0.10f, 0.11f);
        MaterialHelper.SetMetallic(_mat, 0.3f);
        MaterialHelper.SetSmooth(_mat, 0.15f);
        MaterialHelper.ClearEmission(_mat);
    }

    void ApplyIdle()
    {
        _mat.color = WireColor * 0.22f;
        MaterialHelper.SetMetallic(_mat, 0.55f);
        MaterialHelper.SetSmooth(_mat, 0.45f);
        MaterialHelper.ApplyEmission(_mat, EmIdle);
    }

    void ApplySelected()
    {
        _mat.color = WireColor * 0.55f;
        MaterialHelper.SetMetallic(_mat, 0.7f);
        MaterialHelper.SetSmooth(_mat, 0.8f);
        MaterialHelper.ApplyEmission(_mat, EmSelected);
    }
}
