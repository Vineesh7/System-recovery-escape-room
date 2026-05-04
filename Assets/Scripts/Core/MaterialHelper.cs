using UnityEngine;

/// <summary>
/// Runtime-safe factory for Standard-shader materials.
/// Call Create*() once, cache the result, then use Set*() helpers to
/// mutate properties at runtime without allocating new Material objects.
/// </summary>
public static class MaterialHelper
{
    // ── Shader property IDs (cached for performance) ──────────────────────────
    static readonly int _Metallic  = Shader.PropertyToID("_Metallic");
    static readonly int _Smooth    = Shader.PropertyToID("_Glossiness");
    static readonly int _Emission  = Shader.PropertyToID("_EmissionColor");

    // ── Material constructors ─────────────────────────────────────────────────

    public static Material Metal(Color albedo, float metallic = 0.85f, float smooth = 0.6f)
    {
        var m = New(albedo);
        m.SetFloat(_Metallic, metallic);
        m.SetFloat(_Smooth, smooth);
        return m;
    }

    public static Material Matte(Color albedo, float smooth = 0.08f)
    {
        var m = New(albedo);
        m.SetFloat(_Metallic, 0f);
        m.SetFloat(_Smooth, smooth);
        return m;
    }

    /// <param name="emission">Raw HDR emission colour — multiply by e.g. 2f for visible glow.</param>
    public static Material Emissive(Color albedo, Color emission,
                                    float metallic = 0.4f, float smooth = 0.55f)
    {
        var m = Metal(albedo, metallic, smooth);
        ApplyEmission(m, emission);
        return m;
    }

    /// <summary>Dark panel that looks like an LCD/CRT display.</summary>
    public static Material Screen(Color glowColor)
        => Emissive(new Color(0.02f, 0.02f, 0.04f), glowColor * 0.7f, 0f, 0.85f);

    // ── Runtime mutation helpers ──────────────────────────────────────────────

    public static void ApplyEmission(Material m, Color emission)
    {
        m.EnableKeyword("_EMISSION");
        m.SetColor(_Emission, emission);
        m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
    }

    public static void ClearEmission(Material m)
    {
        m.DisableKeyword("_EMISSION");
        m.SetColor(_Emission, Color.black);
    }

    public static void SetAlbedo(Material m, Color c)    => m.color = c;
    public static void SetMetallic(Material m, float v)  => m.SetFloat(_Metallic, v);
    public static void SetSmooth(Material m, float v)    => m.SetFloat(_Smooth, v);

    // ── Named scene presets ───────────────────────────────────────────────────

    public static Material ServerRackMetal()  => Metal(new Color(0.11f, 0.11f, 0.13f), 0.92f, 0.52f);
    public static Material ControlPanelBlue() => Metal(new Color(0.06f, 0.08f, 0.22f), 0.75f, 0.55f);
    public static Material KeypadBlack()      => Matte(new Color(0.06f, 0.06f, 0.07f), 0.12f);
    public static Material ConcreteWall()     => Matte(new Color(0.17f, 0.17f, 0.19f), 0.06f);
    public static Material TileFloor()        => Metal(new Color(0.14f, 0.14f, 0.17f), 0.35f, 0.55f);
    public static Material IndustrialCeiling()=> Matte(new Color(0.11f, 0.11f, 0.13f), 0.04f);
    public static Material SteelDoor()        => Metal(new Color(0.20f, 0.20f, 0.22f), 0.90f, 0.65f);
    public static Material SteelFrame()       => Metal(new Color(0.32f, 0.32f, 0.35f), 0.92f, 0.72f);
    public static Material Wood()             => Matte(new Color(0.30f, 0.18f, 0.07f), 0.22f);
    public static Material Rubber()           => Matte(new Color(0.08f, 0.08f, 0.08f), 0.04f);
    public static Material ConduitMetal()     => Metal(new Color(0.18f, 0.18f, 0.20f), 0.88f, 0.45f);

    // LED strip presets
    public static Material LEDBlue()    => Emissive(new Color(0f, 0.02f, 0.15f), new Color(0.1f, 0.5f, 1.0f) * 2.5f);
    public static Material LEDGreen()   => Emissive(new Color(0f, 0.15f, 0.02f), new Color(0.1f, 1.0f, 0.3f) * 2.5f);
    public static Material LEDRed()     => Emissive(new Color(0.15f, 0f, 0f),    new Color(1.0f, 0.1f, 0.0f) * 2.5f);
    public static Material LEDAmber()   => Emissive(new Color(0.15f, 0.08f, 0f), new Color(1.0f, 0.55f, 0.0f) * 2.0f);
    public static Material LEDCyan()    => Emissive(new Color(0f, 0.1f, 0.12f),  new Color(0.0f, 1.0f, 0.9f) * 2.5f);
    public static Material LEDDimGray() => Matte(new Color(0.15f, 0.15f, 0.17f), 0.1f);

    // Emergency lighting (dim orange — power-off atmosphere)
    public static Material EmergencyStrip() => Emissive(new Color(0.18f, 0.04f, 0f), new Color(1f, 0.18f, 0f) * 0.55f);

    // ── Internal ──────────────────────────────────────────────────────────────

    static Material New(Color albedo)
    {
        var m = new Material(Shader.Find("Standard")) { color = albedo };
        return m;
    }
}
