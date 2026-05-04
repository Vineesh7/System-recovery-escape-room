using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;

/// <summary>
/// A single button on the network patch panel.
///
/// Visual states:
///   Locked  — dark matte,         no emission
///   Idle    — navy metallic,      dim blue ring emission
///   Pressed — cyan metallic,      bright cyan emission
/// </summary>
[RequireComponent(typeof(Renderer))]
public class NetworkButton : MonoBehaviour
{
    public enum ButtonState { Idle, Pressed }
    public ButtonState State { get; private set; } = ButtonState.Idle;

    private NetworkPuzzle      _puzzle;
    private Renderer           _renderer;
    private Material           _mat;
    private XRBaseInteractable _xri;

    static readonly Color AlbLocked  = new Color(0.07f, 0.07f, 0.08f);
    static readonly Color AlbIdle    = new Color(0.05f, 0.07f, 0.22f);
    static readonly Color AlbPressed = new Color(0.03f, 0.22f, 0.25f);
    static readonly Color EmIdle     = new Color(0.05f, 0.25f, 1.0f)  * 0.8f;
    static readonly Color EmPressed  = new Color(0.0f,  1.0f,  0.95f) * 3.5f;

    void Awake()
    {
        _renderer = GetComponent<Renderer>();
        _mat = new Material(Shader.Find("Standard"));
        _renderer.material = _mat;
        ApplyLocked();

        _xri = GetComponent<XRBaseInteractable>();
        if (_xri != null) _xri.selectEntered.AddListener(_ => TryPress());
    }

    void OnMouseDown() => TryPress();

    // ── Public API ────────────────────────────────────────────────────────────

    public void SetPuzzle(NetworkPuzzle puzzle) { _puzzle = puzzle; ApplyIdle(); }

    public void SetPressed()
    {
        State = ButtonState.Pressed;
        ApplyPressed();
    }

    public void SetInteractable(bool value)
    {
        if (_xri != null) _xri.enabled = value;
        if (!value) ApplyLocked();
        else if (State == ButtonState.Idle) ApplyIdle();
    }

    public void ResetState()
    {
        State = ButtonState.Idle;
        if (_puzzle != null) ApplyIdle(); else ApplyLocked();
    }

    // ── Internals ─────────────────────────────────────────────────────────────

    private void TryPress()
    {
        if (State == ButtonState.Pressed || _puzzle == null) return;
        _puzzle.OnButtonPressed(this);
    }

    // ── Material state helpers ────────────────────────────────────────────────

    private void ApplyLocked()
    {
        _mat.color = AlbLocked;
        MaterialHelper.SetMetallic(_mat, 0.3f);
        MaterialHelper.SetSmooth(_mat, 0.1f);
        MaterialHelper.ClearEmission(_mat);
    }

    private void ApplyIdle()
    {
        _mat.color = AlbIdle;
        MaterialHelper.SetMetallic(_mat, 0.8f);
        MaterialHelper.SetSmooth(_mat, 0.6f);
        MaterialHelper.ApplyEmission(_mat, EmIdle);
    }

    private void ApplyPressed()
    {
        _mat.color = AlbPressed;
        MaterialHelper.SetMetallic(_mat, 0.7f);
        MaterialHelper.SetSmooth(_mat, 0.7f);
        MaterialHelper.ApplyEmission(_mat, EmPressed);
    }
}
