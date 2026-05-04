using System.Collections;
using UnityEngine;

/// <summary>
/// Flashing warning light on the ceiling.
/// Drives both the Renderer (material emission) and an attached Point Light
/// so the flash actually illuminates the surrounding room geometry.
/// Subscribes to GameEvents — zero direct coupling to puzzle scripts.
/// </summary>
[RequireComponent(typeof(Renderer))]
public class WarningLight : MonoBehaviour
{
    public static WarningLight Instance { get; private set; }

    [SerializeField] private float _flashInterval = 0.18f;
    [SerializeField] private float _flashDuration  = 2.5f;

    private Renderer  _renderer;
    private Material  _mat;
    private Light     _pointLight;
    private Coroutine _flashRoutine;

    static readonly Color AlbIdle  = new Color(0.18f, 0.18f, 0.20f);
    static readonly Color AlbFlash = new Color(0.30f, 0.02f, 0.02f);
    static readonly Color EmIdle   = Color.black;
    static readonly Color EmFlash  = new Color(1.0f, 0.08f, 0.0f) * 4.0f;

    // ── Lifecycle ─────────────────────────────────────────────────────────────

    void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;

        _renderer = GetComponent<Renderer>();
        _mat = new Material(Shader.Find("Standard"));
        _mat.color = AlbIdle;
        MaterialHelper.SetMetallic(_mat, 0.5f);
        MaterialHelper.SetSmooth(_mat, 0.6f);
        _renderer.material = _mat;

        // Point light drives ambient illumination during flashes.
        _pointLight = GetComponent<Light>();
        if (_pointLight == null) _pointLight = gameObject.AddComponent<Light>();
        _pointLight.type      = LightType.Point;
        _pointLight.color     = new Color(1f, 0.1f, 0f);
        _pointLight.range     = 6f;
        _pointLight.intensity = 0f;
    }

    void Start()
    {
        GameEvents.OnPuzzleFailed += (_, __) => Flash();
    }

    // ── Public API ────────────────────────────────────────────────────────────

    public void Flash()          => Flash(_flashDuration);
    public void Flash(float dur) { if (_flashRoutine != null) StopCoroutine(_flashRoutine); _flashRoutine = StartCoroutine(FlashCoroutine(dur)); }

    // ── Private ───────────────────────────────────────────────────────────────

    private IEnumerator FlashCoroutine(float duration)
    {
        float elapsed = 0f;
        while (elapsed < duration)
        {
            SetFlashState(true);
            yield return new WaitForSeconds(_flashInterval);
            SetFlashState(false);
            yield return new WaitForSeconds(_flashInterval);
            elapsed += _flashInterval * 2f;
        }
        SetFlashState(false);
    }

    private void SetFlashState(bool on)
    {
        _mat.color = on ? AlbFlash : AlbIdle;
        if (on) MaterialHelper.ApplyEmission(_mat, EmFlash);
        else    MaterialHelper.ClearEmission(_mat);
        if (_pointLight != null) _pointLight.intensity = on ? 4f : 0f;
    }
}
