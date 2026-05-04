using System.Collections;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;

/// <summary>
/// A single key on the security keypad.
///
/// Visual states:
///   Locked  — dark matte,       no emission
///   Active  — dark amber,       dim amber emission
///   Flash   — bright white-amber emission on press (brief animation)
/// </summary>
[RequireComponent(typeof(Renderer))]
public class KeypadKey : MonoBehaviour
{
    [Tooltip("Digit this key represents (1, 2, 3, or 4)")]
    public int KeyValue = 1;

    private SecurityPuzzle     _puzzle;
    private Renderer           _renderer;
    private Material           _mat;
    private XRBaseInteractable _xri;

    static readonly Color AlbLocked = new Color(0.07f, 0.07f, 0.07f);
    static readonly Color AlbActive = new Color(0.20f, 0.10f, 0.01f);
    static readonly Color EmActive  = new Color(1.0f, 0.55f, 0.0f) * 0.8f;
    static readonly Color EmFlash   = new Color(1.0f, 0.88f, 0.4f) * 5.0f;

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

    public void SetPuzzle(SecurityPuzzle puzzle) { _puzzle = puzzle; ApplyActive(); }

    public void SetInteractable(bool value)
    {
        if (_xri != null) _xri.enabled = value;
        if (!value) ApplyLocked(); else ApplyActive();
    }

    // ── Internals ─────────────────────────────────────────────────────────────

    private void TryPress()
    {
        if (_puzzle == null) return;
        StartCoroutine(PressAnimation());
        _puzzle.OnKeyPressed(this);
    }

    private IEnumerator PressAnimation()
    {
        // Flash bright → restore
        MaterialHelper.ApplyEmission(_mat, EmFlash);
        Vector3 orig   = transform.localPosition;
        Vector3 pushed = orig + transform.localRotation * new Vector3(0f, 0f, -0.025f);

        float t = 0f;
        while (t < 1f) { t += Time.deltaTime / 0.07f; transform.localPosition = Vector3.Lerp(orig, pushed, t); yield return null; }
        MaterialHelper.ApplyEmission(_mat, EmActive);
        t = 0f;
        while (t < 1f) { t += Time.deltaTime / 0.10f; transform.localPosition = Vector3.Lerp(pushed, orig, t); yield return null; }
        transform.localPosition = orig;
    }

    // ── Material state helpers ────────────────────────────────────────────────

    private void ApplyLocked()
    {
        _mat.color = AlbLocked;
        MaterialHelper.SetMetallic(_mat, 0.2f);
        MaterialHelper.SetSmooth(_mat, 0.08f);
        MaterialHelper.ClearEmission(_mat);
    }

    private void ApplyActive()
    {
        _mat.color = AlbActive;
        MaterialHelper.SetMetallic(_mat, 0.6f);
        MaterialHelper.SetSmooth(_mat, 0.5f);
        MaterialHelper.ApplyEmission(_mat, EmActive);
    }
}
