using System.Collections;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;

/// <summary>
/// A single circuit breaker on the server rack.
///
/// Visual states (all via material emission — no albedo swap needed):
///   Locked  — dark matte,      no emission
///   Off     — metallic gray,   faint blue emission (powered-down glow)
///   On      — metallic gray,   bright green emission + physics flip animation
/// </summary>
[RequireComponent(typeof(Renderer))]
public class CircuitBreaker : MonoBehaviour
{
    public enum BreakerState { Off, On }
    public BreakerState State { get; private set; } = BreakerState.Off;

    private PowerGridPuzzle    _puzzle;
    private Renderer           _renderer;
    private Material           _mat;
    private XRBaseInteractable _xri;

    // Emission colours
    static readonly Color EmOff    = new Color(0.0f,  0.05f, 0.25f) * 0.4f;  // faint blue
    static readonly Color EmOn     = new Color(0.1f,  1.0f,  0.3f)  * 3.0f;  // bright green
    static readonly Color AlbOff   = new Color(0.22f, 0.22f, 0.25f);
    static readonly Color AlbLock  = new Color(0.09f, 0.09f, 0.10f);

    void Awake()
    {
        _renderer = GetComponent<Renderer>();
        _mat = new Material(Shader.Find("Standard"));
        _renderer.material = _mat;
        ApplyLocked();

        _xri = GetComponent<XRBaseInteractable>();
        if (_xri != null) _xri.selectEntered.AddListener(_ => TryFlip());
    }

    void OnMouseDown() => TryFlip();

    // ── Public API ────────────────────────────────────────────────────────────

    public void SetPuzzle(PowerGridPuzzle puzzle) { _puzzle = puzzle; ApplyOff(); }

    public void SetInteractable(bool value)
    {
        if (_xri != null) _xri.enabled = value;
        if (!value) ApplyLocked();
        else if (State == BreakerState.Off) ApplyOff();
    }

    public void ResetState()
    {
        State = BreakerState.Off;
        ApplyOff();
        StopAllCoroutines();
        transform.localRotation = Quaternion.identity;
    }

    // ── Internals ─────────────────────────────────────────────────────────────

    private void TryFlip()
    {
        if (State == BreakerState.On || _puzzle == null) return;
        State = BreakerState.On;
        ApplyOn();
        StartCoroutine(FlipAnimation());
        _puzzle.OnBreakerFlipped(this);
    }

    private IEnumerator FlipAnimation()
    {
        // Animate rotation from 0° → -45° over 0.15 s
        Quaternion start  = Quaternion.identity;
        Quaternion target = Quaternion.Euler(-45f, 0f, 0f);
        float t = 0f;
        while (t < 1f)
        {
            t += Time.deltaTime / 0.15f;
            transform.localRotation = Quaternion.Slerp(start, target, t);
            yield return null;
        }
        transform.localRotation = target;
    }

    // ── Material state helpers ────────────────────────────────────────────────

    private void ApplyLocked()
    {
        MaterialHelper.SetAlbedo(_mat, AlbLock);
        MaterialHelper.SetMetallic(_mat, 0.3f);
        MaterialHelper.SetSmooth(_mat, 0.1f);
        MaterialHelper.ClearEmission(_mat);
    }

    private void ApplyOff()
    {
        MaterialHelper.SetAlbedo(_mat, AlbOff);
        MaterialHelper.SetMetallic(_mat, 0.85f);
        MaterialHelper.SetSmooth(_mat, 0.55f);
        MaterialHelper.ApplyEmission(_mat, EmOff);
    }

    private void ApplyOn()
    {
        MaterialHelper.SetAlbedo(_mat, new Color(0.05f, 0.22f, 0.07f));
        MaterialHelper.SetMetallic(_mat, 0.7f);
        MaterialHelper.SetSmooth(_mat, 0.65f);
        MaterialHelper.ApplyEmission(_mat, EmOn);
    }
}
