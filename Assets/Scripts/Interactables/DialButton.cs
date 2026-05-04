using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using TMPro;

/// <summary>
/// A clickable dial on the Reactor Calibration panel.
///
/// Visual states:
///   Locked — dark matte, no emission
///   Active — metallic amber, dim emission
///
/// Each click always increments the displayed value 0 → 1 → … → 9 → 0,
/// regardless of puzzle state, so the player gets immediate tactile feedback.
/// CalibrationPuzzle.OnConfirmPressed() is the gated action, not the dial itself.
/// </summary>
[RequireComponent(typeof(Renderer))]
public class DialButton : MonoBehaviour
{
    [Tooltip("Zero-based index of this dial within CalibrationPuzzle.dials")]
    public int DialIndex;

    [Tooltip("World-space TMP showing the current value — assign in scene builder")]
    public TextMeshPro valueText;

    public int CurrentValue { get; private set; }

    private CalibrationPuzzle  _puzzle;
    private Renderer           _renderer;
    private Material           _mat;
    private XRBaseInteractable _xri;

    static readonly Color AlbLocked = new Color(0.09f, 0.09f, 0.10f);
    static readonly Color AlbActive = new Color(0.18f, 0.12f, 0.04f);
    static readonly Color EmActive  = new Color(1.0f, 0.65f, 0.1f) * 0.7f;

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
        RefreshText();
    }

    public void SetInteractable(bool value)
    {
        if (_xri != null) _xri.enabled = value;
        if (!value) ApplyLocked();
        else ApplyActive();
    }

    public void ResetValue()
    {
        CurrentValue = 0;
        RefreshText();
    }

    // ── Interaction ───────────────────────────────────────────────────────────

    void TryPress()
    {
        // Always increment — gives immediate visual feedback even before activation.
        CurrentValue = (CurrentValue + 1) % 10;
        RefreshText();
        AudioManager.Instance?.PlayKeyPress();
        _puzzle?.OnDialChanged();   // null-safe: no-op before puzzle activates
    }

    void OnMouseDown() => TryPress();

    // ── Helpers ───────────────────────────────────────────────────────────────

    void RefreshText()
    {
        if (valueText != null) valueText.text = CurrentValue.ToString();
    }

    void ApplyLocked()
    {
        _mat.color = AlbLocked;
        MaterialHelper.SetMetallic(_mat, 0.3f);
        MaterialHelper.SetSmooth(_mat, 0.1f);
        MaterialHelper.ClearEmission(_mat);
    }

    void ApplyActive()
    {
        _mat.color = AlbActive;
        MaterialHelper.SetMetallic(_mat, 0.75f);
        MaterialHelper.SetSmooth(_mat, 0.55f);
        MaterialHelper.ApplyEmission(_mat, EmActive);
    }
}
