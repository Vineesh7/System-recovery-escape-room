using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;

/// <summary>
/// The CONFIRM button on the Reactor Calibration panel.
///
/// Visual states:
///   Locked — dark, no emission
///   Active — bright green emission
///
/// Clicking while locked does nothing; clicking while active
/// delegates to CalibrationPuzzle.OnConfirmPressed().
/// </summary>
[RequireComponent(typeof(Renderer))]
public class ConfirmButton : MonoBehaviour
{
    private CalibrationPuzzle  _puzzle;
    private Renderer           _renderer;
    private Material           _mat;
    private XRBaseInteractable _xri;

    static readonly Color EmLocked = Color.black;
    static readonly Color EmActive = new Color(0f, 1f, 0.3f) * 2.5f;
    static readonly Color AlbLocked = new Color(0.05f, 0.10f, 0.06f);
    static readonly Color AlbActive = new Color(0f, 0.22f, 0.08f);

    void Awake()
    {
        _renderer = GetComponent<Renderer>();
        _mat = new Material(Shader.Find("Standard"));
        _renderer.material = _mat;
        ApplyLocked();

        _xri = GetComponent<XRBaseInteractable>();
        if (_xri != null) _xri.selectEntered.AddListener(_ => TryPress());
    }

    // ── Public API ────────────────────────────────────────────────────────────

    public void SetPuzzle(CalibrationPuzzle p)
    {
        _puzzle = p;
        ApplyActive();
    }

    public void SetInteractable(bool value)
    {
        if (_xri != null) _xri.enabled = value;
        if (!value) ApplyLocked();
        else ApplyActive();
    }

    // ── Interaction ───────────────────────────────────────────────────────────

    void TryPress()
    {
        if (_puzzle == null || !_puzzle.IsActive) return;
        AudioManager.Instance?.PlayButtonPress();
        _puzzle.OnConfirmPressed();
    }

    void OnMouseDown() => TryPress();

    // ── Helpers ───────────────────────────────────────────────────────────────

    void ApplyLocked()
    {
        _mat.color = AlbLocked;
        MaterialHelper.SetMetallic(_mat, 0.3f);
        MaterialHelper.SetSmooth(_mat, 0.2f);
        MaterialHelper.ClearEmission(_mat);
    }

    void ApplyActive()
    {
        _mat.color = AlbActive;
        MaterialHelper.SetMetallic(_mat, 0.6f);
        MaterialHelper.SetSmooth(_mat, 0.7f);
        MaterialHelper.ApplyEmission(_mat, EmActive);
    }
}
