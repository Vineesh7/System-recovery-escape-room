using UnityEditor;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using TMPro;

/// <summary>
/// Escape Room Scene Builder — Reactor Edition
/// ─────────────────────────────────────────────────────────────────────────────
/// Menu:  EscapeRoom → Build Scene
///
/// Layout (8 × 3 × 8 m control room):
///   Centre       Reactor core column with glowing blue rings + core glow light
///   North wall   Server rack + 3 circuit breakers  [POWER puzzle]
///   East wall    Network patch panel + 4 buttons   [NETWORK puzzle]
///   West wall    Security keypad + 4 keys          [SECURITY puzzle]
///   South wall   Exit door with steel airlock frame
///   Ceiling      4 warm point lights (dim until power on) + cable conduit
///   Walls        Emergency orange LED strips + horizontal industrial pipes
///                + radiation/warning panels
///
/// Desktop test controls (in Play mode):
///   RIGHT-CLICK + drag  — look around
///   W / A / S / D       — walk
///   LEFT-CLICK          — interact with puzzle objects
/// ─────────────────────────────────────────────────────────────────────────────
/// </summary>
public class EscapeRoomSceneBuilder : EditorWindow
{
    [MenuItem("EscapeRoom/Build Scene")]
    public static void BuildScene()
    {
        Debug.Log("[EscapeRoomBuilder] Building scene — text scale=0.5, fontSize range 0.75–1.6");
        ClearScene();

        // ── Camera & XR (must be first) ───────────────────────────────────────
        PositionCamera();
        BuildXRInteractionManager();

        // ── Singletons ────────────────────────────────────────────────────────
        BuildAudioManager();
        BuildWarningLight();
        BuildHintSystem();
        BuildGameSession();

        // ── Room ──────────────────────────────────────────────────────────────
        BuildRoom();
        var ceilLights = BuildCeilingLights();
        BuildLightingManager(ceilLights);
        BuildEmergencyStrips();
        BuildCableCeiling();

        // ── Reactor centrepiece ───────────────────────────────────────────────
        BuildReactorCore();
        BuildWallPipes();
        BuildRadiationWarnings();

        // ── Props ─────────────────────────────────────────────────────────────
        BuildDesk();
        BuildMonitor();
        BuildClueCard();
        BuildStickyNote();

        // ── Puzzles ───────────────────────────────────────────────────────────
        var (p1, breakers, powerInd)             = BuildPuzzle1_PowerGrid();
        var (p2, leftSocks, rightSocks, netInd)  = BuildPuzzle2_Wire();
        var (p3, keys, secInd, codeDisp)         = BuildPuzzle3_Security();
        var (p4, dials, confBtn, calibInd, calibDisp) = BuildPuzzle4_Calibration();

        // ── Exit door ─────────────────────────────────────────────────────────
        var door = BuildExitDoor();

        // ── HUD ───────────────────────────────────────────────────────────────
        BuildProgressHUD();
        BuildHUDManager();

        // ── GameManager (wire everything up) ─────────────────────────────────
        var gmGO = CreateEmpty("GameManager", Vector3.zero);
        var gm   = gmGO.AddComponent<GameManager>();
        gm.powerGridPuzzle   = p1;
        gm.networkPuzzle     = p2;
        gm.securityPuzzle    = p3;
        gm.calibrationPuzzle = p4;
        gm.exitDoor          = door;

        p1.breakers          = breakers;
        p1.powerIndicator    = powerInd;
        p2.leftSockets       = leftSocks;
        p2.rightSockets      = rightSocks;
        p2.networkIndicator  = netInd;
        p3.keys              = keys;
        p3.correctCode       = new int[] { 3, 1, 4, 2, 6, 5 };
        p3.securityIndicator = secInd;
        p3.codeDisplay       = codeDisp;
        p4.dials             = dials;
        p4.confirmBtn        = confBtn;
        p4.calibIndicator    = calibInd;
        p4.calibDisplay      = calibDisp;
        p4.targetValues      = new int[] { 4, 7, 2, 6 };

        EditorUtility.SetDirty(gmGO);
        Debug.Log("<color=lime>[EscapeRoomSceneBuilder] Scene built!\n" +
                  "  Press PLAY, then:\n" +
                  "  • RIGHT-CLICK + drag to look around\n" +
                  "  • WASD to walk\n" +
                  "  • LEFT-CLICK puzzle objects to interact\n" +
                  "  Puzzle chain: P1 Power → P2 Wires → P3 Security → P4 Calibration → Exit</color>");
    }

    // ═════════════════════════════════════════════════════════════════════════
    // Utilities
    // ═════════════════════════════════════════════════════════════════════════

    static void ClearScene()
    {
        foreach (var go in UnityEngine.SceneManagement.SceneManager
                               .GetActiveScene().GetRootGameObjects())
        {
            string n = go.name;
            if (n == "Main Camera" || n.Contains("XR Origin") || n.Contains("XR Rig"))
                continue;
            Object.DestroyImmediate(go);
        }
    }

    static GameObject CreateEmpty(string name, Vector3 pos, Transform parent = null)
    {
        var go = new GameObject(name);
        go.transform.position = pos;
        if (parent != null) go.transform.SetParent(parent, worldPositionStays: true);
        return go;
    }

    /// <summary>Create a primitive WITH its collider (use for interactive objects).</summary>
    static GameObject Prim(string name, PrimitiveType type, Vector3 pos, Vector3 scale,
                           Material mat, Quaternion? rot = null, Transform parent = null)
    {
        var go = GameObject.CreatePrimitive(type);
        go.name = name;
        go.transform.SetPositionAndRotation(pos, rot ?? Quaternion.identity);
        go.transform.localScale = scale;
        if (parent != null) go.transform.SetParent(parent, worldPositionStays: true);
        go.GetComponent<Renderer>().sharedMaterial = mat;
        return go;
    }

    /// <summary>Create a decorative primitive with its collider DISABLED so it never
    /// blocks OnMouseDown raycasts to interactive puzzle objects.</summary>
    static GameObject Dec(string name, PrimitiveType type, Vector3 pos, Vector3 scale,
                          Material mat, Quaternion? rot = null, Transform parent = null)
    {
        var go = Prim(name, type, pos, scale, mat, rot, parent);
        var col = go.GetComponent<Collider>();
        if (col != null) col.enabled = false;
        return go;
    }

    static Light AddLight(string name, LightType type, Vector3 pos,
                         Color col, float intensity, float range = 6f, Transform parent = null)
    {
        var go = CreateEmpty(name, pos, parent);
        var l  = go.AddComponent<Light>();
        l.type      = type;
        l.color     = col;
        l.intensity = intensity;
        l.range     = range;
        l.shadows   = LightShadows.Soft;
        return l;
    }

    static XRSimpleInteractable AddXRI(GameObject go) => go.AddComponent<XRSimpleInteractable>();

    static TextMeshPro WorldText(string name, Vector3 pos, Quaternion rot,
                                 string text, float fontSize = 0.8f,
                                 Color? col = null, Transform parent = null)
    {
        var go = CreateEmpty(name, pos, parent);
        go.transform.rotation = rot;
        float yRot      = rot.eulerAngles.y;
        bool  needsFlip = yRot > 1f && yRot < 359f;
        go.transform.localScale = new Vector3(needsFlip ? -0.5f : 0.5f, 0.5f, 0.5f);
        var tmp = go.AddComponent<TextMeshPro>();
        tmp.alignment           = TextAlignmentOptions.Center;
        tmp.rectTransform.sizeDelta = new Vector2(6f, 4f);
        // TMPLabel applies text/fontSize/color at runtime in Awake(),
        // bypassing the editor-time serialization gap that causes TMP to
        // render a placeholder "T" instead of the intended text.
        var lbl     = go.AddComponent<TMPLabel>();
        lbl.content = text;
        lbl.size    = fontSize;
        lbl.col     = col ?? Color.white;
        return tmp;
    }

    // ═════════════════════════════════════════════════════════════════════════
    // Camera & XR setup
    // ═════════════════════════════════════════════════════════════════════════

    static void PositionCamera()
    {
        Camera cam = Camera.main;
        if (cam == null)
        {
            var go = new GameObject("Main Camera");
            go.tag = "MainCamera";
            go.AddComponent<AudioListener>();
            cam = go.AddComponent<Camera>();
        }
        // Place camera INSIDE the room facing the reactor core and rack.
        cam.transform.SetPositionAndRotation(
            new Vector3(0f, 1.7f, -2.5f),
            Quaternion.Euler(8f, 0f, 0f));
        cam.backgroundColor = new Color(0.01f, 0.01f, 0.04f);
        cam.clearFlags      = CameraClearFlags.SolidColor;
        cam.fieldOfView     = 80f;

        if (cam.GetComponent<DesktopCameraController>() == null)
            cam.gameObject.AddComponent<DesktopCameraController>();
    }

    static void BuildXRInteractionManager()
    {
        // XRSimpleInteractable requires this in the scene; without it Unity logs errors.
        new GameObject("XR Interaction Manager").AddComponent<XRInteractionManager>();
    }

    // ═════════════════════════════════════════════════════════════════════════
    // Singleton managers
    // ═════════════════════════════════════════════════════════════════════════

    static void BuildAudioManager()
    {
        var go = CreateEmpty("AudioManager", Vector3.zero);
        go.AddComponent<AudioSource>();
        go.AddComponent<AudioManager>();
    }

    static void BuildWarningLight()
    {
        var go = Dec("WarningLight", PrimitiveType.Sphere,
            new Vector3(0f, 2.85f, 0f), Vector3.one * 0.28f,
            MaterialHelper.LEDDimGray());
        go.AddComponent<WarningLight>();
    }

    static void BuildHintSystem()  => CreateEmpty("HintSystem",  Vector3.zero).AddComponent<HintSystem>();
    static void BuildGameSession() => CreateEmpty("GameSession",  Vector3.zero).AddComponent<GameSession>();

    // ═════════════════════════════════════════════════════════════════════════
    // Room geometry  (all decorative — colliders disabled)
    // ═════════════════════════════════════════════════════════════════════════

    static void BuildRoom()
    {
        var root = CreateEmpty("Room", Vector3.zero).transform;

        Dec("Floor",      PrimitiveType.Cube, new Vector3(0f, -0.05f,  0f),    new Vector3(8f, 0.1f, 8f),    MaterialHelper.TileFloor(),         parent: root);
        Dec("Ceiling",    PrimitiveType.Cube, new Vector3(0f,  3.05f,  0f),    new Vector3(8f, 0.1f, 8f),    MaterialHelper.IndustrialCeiling(), parent: root);
        Dec("Wall_North", PrimitiveType.Cube, new Vector3(0f,  1.5f,   4.05f), new Vector3(8f, 3.1f, 0.1f),  MaterialHelper.ConcreteWall(),      parent: root);
        Dec("Wall_South", PrimitiveType.Cube, new Vector3(0f,  1.5f,  -4.05f), new Vector3(8f, 3.1f, 0.1f),  MaterialHelper.ConcreteWall(),      parent: root);
        Dec("Wall_East",  PrimitiveType.Cube, new Vector3( 4.05f, 1.5f, 0f),   new Vector3(0.1f, 3.1f, 8f),  MaterialHelper.ConcreteWall(),      parent: root);
        Dec("Wall_West",  PrimitiveType.Cube, new Vector3(-4.05f, 1.5f, 0f),   new Vector3(0.1f, 3.1f, 8f),  MaterialHelper.ConcreteWall(),      parent: root);

        // Floor tile grid
        var tileLineMat = MaterialHelper.Metal(new Color(0.10f, 0.10f, 0.12f), 0.6f, 0.4f);
        for (int i = -3; i <= 3; i++)
        {
            Dec($"TileH_{i}", PrimitiveType.Cube,
                new Vector3(i, 0.002f, 0f), new Vector3(0.02f, 0.01f, 7.96f), tileLineMat, parent: root);
            Dec($"TileV_{i}", PrimitiveType.Cube,
                new Vector3(0f, 0.002f, i), new Vector3(7.96f, 0.01f, 0.02f), tileLineMat, parent: root);
        }

        // Hazard floor ring around reactor base
        Dec("Hazard_OuterRing", PrimitiveType.Cylinder,
            new Vector3(0f, 0.001f, 0.5f), new Vector3(2.4f, 0.005f, 2.4f),
            MaterialHelper.Emissive(new Color(0.22f, 0.10f, 0f), new Color(1f, 0.4f, 0f) * 0.45f),
            parent: root);
        Dec("Hazard_InnerFill", PrimitiveType.Cylinder,
            new Vector3(0f, 0.002f, 0.5f), new Vector3(1.7f, 0.005f, 1.7f),
            MaterialHelper.TileFloor(), parent: root);

        // Metal baseboards
        var base_ = MaterialHelper.Metal(new Color(0.28f, 0.28f, 0.32f), 0.9f, 0.5f);
        Dec("Base_N", PrimitiveType.Cube, new Vector3(0f,   0.06f,  3.95f), new Vector3(7.8f, 0.12f, 0.08f), base_, parent: root);
        Dec("Base_S", PrimitiveType.Cube, new Vector3(0f,   0.06f, -3.95f), new Vector3(7.8f, 0.12f, 0.08f), base_, parent: root);
        Dec("Base_E", PrimitiveType.Cube, new Vector3( 3.95f, 0.06f, 0f),   new Vector3(0.08f, 0.12f, 7.8f), base_, parent: root);
        Dec("Base_W", PrimitiveType.Cube, new Vector3(-3.95f, 0.06f, 0f),   new Vector3(0.08f, 0.12f, 7.8f), base_, parent: root);
    }

    static void BuildEmergencyStrips()
    {
        var mat  = MaterialHelper.EmergencyStrip();
        var root = CreateEmpty("EmergencyStrips", Vector3.zero).transform;
        float y = 0.13f, d = 0.03f;
        Dec("Emg_N", PrimitiveType.Cube, new Vector3(0f,    y,  3.94f), new Vector3(7.6f, d, 0.04f), mat, parent: root);
        Dec("Emg_S", PrimitiveType.Cube, new Vector3(0f,    y, -3.94f), new Vector3(7.6f, d, 0.04f), mat, parent: root);
        Dec("Emg_E", PrimitiveType.Cube, new Vector3( 3.94f, y,  0f),   new Vector3(0.04f, d, 7.6f), mat, parent: root);
        Dec("Emg_W", PrimitiveType.Cube, new Vector3(-3.94f, y,  0f),   new Vector3(0.04f, d, 7.6f), mat, parent: root);
    }

    static void BuildCableCeiling()
    {
        var root    = CreateEmpty("CableCeiling", Vector3.zero).transform;
        var conduit = MaterialHelper.ConduitMetal();
        var rubber  = MaterialHelper.Rubber();

        Dec("Conduit_NS", PrimitiveType.Cube, new Vector3(0f, 2.94f,  0f), new Vector3(0.22f, 0.10f, 7.6f), conduit, parent: root);
        Dec("Cables_NS",  PrimitiveType.Cube, new Vector3(0f, 2.90f,  0f), new Vector3(0.12f, 0.05f, 7.5f), rubber,  parent: root);
        Dec("Conduit_EW", PrimitiveType.Cube, new Vector3(2f, 2.94f,  0f), new Vector3(4.0f,  0.10f, 0.18f), conduit, parent: root);
        Dec("Cables_EW",  PrimitiveType.Cube, new Vector3(2f, 2.90f,  0f), new Vector3(3.9f,  0.05f, 0.10f), rubber,  parent: root);
    }

    // ═════════════════════════════════════════════════════════════════════════
    // Ceiling lights
    // ═════════════════════════════════════════════════════════════════════════

    static Light[] BuildCeilingLights()
    {
        var warmWhite = new Color(1f, 0.93f, 0.78f);
        var root      = CreateEmpty("CeilingLights", Vector3.zero).transform;
        var fixMat    = MaterialHelper.Metal(new Color(0.3f, 0.3f, 0.33f), 0.9f, 0.7f);

        foreach (var p in new[] {
            new Vector3(-2f, 2.96f,  2f), new Vector3(2f, 2.96f,  2f),
            new Vector3(-2f, 2.96f, -2f), new Vector3(2f, 2.96f, -2f) })
            Dec("LightFix", PrimitiveType.Cube, p, new Vector3(0.35f, 0.04f, 0.35f), fixMat, parent: root);

        return new Light[]
        {
            AddLight("CL_NW", LightType.Point, new Vector3(-2f, 2.85f,  2f), warmWhite, 0.05f, 7f, root),
            AddLight("CL_NE", LightType.Point, new Vector3( 2f, 2.85f,  2f), warmWhite, 0.05f, 7f, root),
            AddLight("CL_SW", LightType.Point, new Vector3(-2f, 2.85f, -2f), warmWhite, 0.05f, 7f, root),
            AddLight("CL_SE", LightType.Point, new Vector3( 2f, 2.85f, -2f), warmWhite, 0.05f, 7f, root),
        };
    }

    static void BuildLightingManager(Light[] lights)
    {
        var go = CreateEmpty("LightingManager", Vector3.zero);
        var lm = go.AddComponent<LightingManager>();
        lm.roomLights = lights;
        EditorUtility.SetDirty(go);
    }

    // ═════════════════════════════════════════════════════════════════════════
    // Reactor core  (central visual centrepiece)
    // ═════════════════════════════════════════════════════════════════════════

    static void BuildReactorCore()
    {
        var root    = CreateEmpty("ReactorCore", Vector3.zero).transform;
        var center  = new Vector3(0f, 0f, 0.5f);
        var cyan    = new Color(0f, 0.85f, 1f);
        var darkMet = MaterialHelper.Metal(new Color(0.08f, 0.09f, 0.11f), 0.96f, 0.65f);

        // Wide base platform
        Dec("Core_Platform", PrimitiveType.Cylinder,
            center + new Vector3(0, 0.12f, 0), new Vector3(1.6f, 0.24f, 1.6f), darkMet, parent: root);

        // Main containment column
        Dec("Core_Column", PrimitiveType.Cylinder,
            center + new Vector3(0, 1.6f, 0), new Vector3(0.55f, 3.2f, 0.55f), darkMet, parent: root);

        // Glowing reactor rings  — 8 evenly spaced
        float[] ringY = { 0.38f, 0.72f, 1.06f, 1.40f, 1.74f, 2.08f, 2.42f, 2.76f };
        for (int i = 0; i < ringY.Length; i++)
        {
            float intensity = 2.2f + i * 0.22f;
            Dec($"Ring_{i}", PrimitiveType.Cylinder,
                center + new Vector3(0, ringY[i], 0), new Vector3(0.70f, 0.038f, 0.70f),
                MaterialHelper.Emissive(new Color(0f, 0.08f, 0.14f), cyan * intensity),
                parent: root);
        }

        // Top dome cap — brightest point
        Dec("Core_TopDome", PrimitiveType.Sphere,
            center + new Vector3(0, 3.23f, 0), new Vector3(0.60f, 0.50f, 0.60f),
            MaterialHelper.Emissive(new Color(0f, 0.05f, 0.10f), cyan * 5f), parent: root);

        // Four corner support struts
        float[] sx = { 0.52f, -0.52f,  0.52f, -0.52f };
        float[] sz = { 0.52f,  0.52f, -0.52f, -0.52f };
        for (int i = 0; i < 4; i++)
            Dec($"Strut_{i}", PrimitiveType.Cylinder,
                center + new Vector3(sx[i], 0.7f, sz[i]), new Vector3(0.08f, 1.4f, 0.08f),
                MaterialHelper.ConduitMetal(), parent: root);

        // Core glow lights — main + floor pool
        AddLight("CoreGlow_Main",  LightType.Point, center + new Vector3(0, 1.6f, 0), new Color(0f, 0.72f, 1f), 2.2f, 8f, root);
        AddLight("CoreGlow_Floor", LightType.Point, center + new Vector3(0, 0.3f, 0), new Color(0f, 0.45f, 1f), 1.0f, 4f, root);
        AddLight("CoreGlow_Top",   LightType.Point, center + new Vector3(0, 2.8f, 0), new Color(0f, 0.9f,  1f), 1.4f, 5f, root);

        // Label
        WorldText("CoreLabel",
            center + new Vector3(0, 2.4f, 0.38f),
            Quaternion.Euler(0f, 180f, 0f),
            "REACTOR CORE\n<color=#00CCFF>CRITICAL</color>",
            fontSize: 0.52f, col: new Color(1f, 0.35f, 0.05f), parent: root);
    }

    // ═════════════════════════════════════════════════════════════════════════
    // Wall pipes  (heavy industrial runs on all four walls)
    // ═════════════════════════════════════════════════════════════════════════

    static void BuildWallPipes()
    {
        var root   = CreateEmpty("WallPipes", Vector3.zero).transform;
        var pipe   = MaterialHelper.ConduitMetal();
        var glowPipe = MaterialHelper.Emissive(new Color(0f, 0.05f, 0.10f), new Color(0f, 0.55f, 1f) * 0.5f);

        // North wall — two horizontal runs
        Dec("Pipe_N_Hi", PrimitiveType.Cylinder,
            new Vector3(0f, 2.55f, 3.92f), new Vector3(0.13f, 4.2f, 0.13f),
            pipe, Quaternion.Euler(0f, 0f, 90f), root);
        Dec("Pipe_N_Lo", PrimitiveType.Cylinder,
            new Vector3(0f, 0.95f, 3.92f), new Vector3(0.09f, 4.2f, 0.09f),
            pipe, Quaternion.Euler(0f, 0f, 90f), root);

        // East wall
        Dec("Pipe_E_Hi", PrimitiveType.Cylinder,
            new Vector3(3.92f, 2.55f, 0f), new Vector3(0.13f, 4.2f, 0.13f),
            pipe, Quaternion.Euler(90f, 0f, 0f), root);
        Dec("Pipe_E_Lo", PrimitiveType.Cylinder,
            new Vector3(3.92f, 0.95f, 0f), new Vector3(0.09f, 4.2f, 0.09f),
            pipe, Quaternion.Euler(90f, 0f, 0f), root);

        // West wall
        Dec("Pipe_W_Hi", PrimitiveType.Cylinder,
            new Vector3(-3.92f, 2.55f, 0f), new Vector3(0.13f, 4.2f, 0.13f),
            pipe, Quaternion.Euler(90f, 0f, 0f), root);
        Dec("Pipe_W_Lo", PrimitiveType.Cylinder,
            new Vector3(-3.92f, 0.95f, 0f), new Vector3(0.09f, 4.2f, 0.09f),
            pipe, Quaternion.Euler(90f, 0f, 0f), root);

        // Vertical feed pipes dropping from ceiling to core
        Dec("CoreFeed_N",  PrimitiveType.Cylinder,
            new Vector3( 0.0f, 2.4f, 1.5f), new Vector3(0.09f, 1.2f, 0.09f), glowPipe, parent: root);
        Dec("CoreFeed_NE", PrimitiveType.Cylinder,
            new Vector3( 0.9f, 2.3f, 0.8f), new Vector3(0.07f, 1.3f, 0.07f), glowPipe, parent: root);
        Dec("CoreFeed_NW", PrimitiveType.Cylinder,
            new Vector3(-0.9f, 2.3f, 0.8f), new Vector3(0.07f, 1.3f, 0.07f), glowPipe, parent: root);
    }

    // ═════════════════════════════════════════════════════════════════════════
    // Radiation / status warning panels
    // ═════════════════════════════════════════════════════════════════════════

    static void BuildRadiationWarnings()
    {
        var root   = CreateEmpty("Warnings", Vector3.zero).transform;
        var redBg  = MaterialHelper.Emissive(new Color(0.22f, 0.04f, 0f), new Color(1f, 0.18f, 0f) * 0.45f);
        var greenBg = MaterialHelper.Emissive(new Color(0f, 0.10f, 0.02f), new Color(0f, 1f, 0.18f) * 0.3f);

        // North wall — flanking the server rack
        Dec("WarnBg_NL", PrimitiveType.Cube,
            new Vector3(-1.5f, 2.48f, 3.97f), new Vector3(0.85f, 0.52f, 0.02f), redBg, parent: root);
        WorldText("Warn_NL", new Vector3(-1.5f, 2.48f, 3.95f),
            Quaternion.Euler(0f, 180f, 0f),
            "⚠  COOLANT\nPRESSURE LOW", fontSize: 0.52f, col: Color.white, parent: root);

        Dec("WarnBg_NR", PrimitiveType.Cube,
            new Vector3( 1.5f, 2.48f, 3.97f), new Vector3(0.85f, 0.52f, 0.02f), redBg, parent: root);
        WorldText("Warn_NR", new Vector3( 1.5f, 2.48f, 3.95f),
            Quaternion.Euler(0f, 180f, 0f),
            "⚠  CORE TEMP\nCRITICAL", fontSize: 0.52f, col: Color.white, parent: root);

        // East wall — network zone
        Dec("WarnBg_E", PrimitiveType.Cube,
            new Vector3(3.97f, 2.52f, -1.6f), new Vector3(0.02f, 0.52f, 1.1f), greenBg, parent: root);
        WorldText("Warn_E", new Vector3(3.95f, 2.52f, -1.6f),
            Quaternion.Euler(0f, -90f, 0f),
            "NETWORK STATUS\n<color=#FF3300>LINK SEVERED</color>",
            fontSize: 0.5f, col: Color.white, parent: root);

        // West wall — security zone
        Dec("WarnBg_W", PrimitiveType.Cube,
            new Vector3(-3.97f, 2.52f, -1.6f), new Vector3(0.02f, 0.52f, 1.1f), redBg, parent: root);
        WorldText("Warn_W", new Vector3(-3.95f, 2.52f, -1.6f),
            Quaternion.Euler(0f, 90f, 0f),
            "SECURITY ZONE\n<color=#FF3300>BREACH DETECTED</color>",
            fontSize: 0.5f, col: Color.white, parent: root);

        // South wall — facility identity (visible when player turns around)
        Dec("WarnBg_S", PrimitiveType.Cube,
            new Vector3(0f, 2.52f, -3.97f), new Vector3(2.0f, 0.52f, 0.02f), redBg, parent: root);
        WorldText("Warn_S", new Vector3(0f, 2.52f, -3.95f),
            Quaternion.Euler(0f, 180f, 0f),
            "☢  CONTROLLED ACCESS  ☢\nAUTHORISED PERSONNEL ONLY",
            fontSize: 0.52f, col: new Color(1f, 0.88f, 0f), parent: root);
    }

    // ═════════════════════════════════════════════════════════════════════════
    // Props
    // ═════════════════════════════════════════════════════════════════════════

    static void BuildDesk()
    {
        // Moved to NE area — avoids the reactor core footprint
        var root = CreateEmpty("Desk_Group", new Vector3(1.9f, 0f, 2.3f)).transform;
        Dec("Desk_Top",    PrimitiveType.Cube, new Vector3(1.9f, 0.46f, 2.3f),   new Vector3(1.3f, 0.06f, 0.8f),  MaterialHelper.Wood(), parent: root);
        Dec("Desk_Side_L", PrimitiveType.Cube, new Vector3(1.27f, 0.23f, 2.3f),  new Vector3(0.05f, 0.46f, 0.78f), MaterialHelper.Metal(new Color(0.22f, 0.15f, 0.06f), 0.3f, 0.3f), parent: root);
        Dec("Desk_Side_R", PrimitiveType.Cube, new Vector3(2.53f, 0.23f, 2.3f),  new Vector3(0.05f, 0.46f, 0.78f), MaterialHelper.Metal(new Color(0.22f, 0.15f, 0.06f), 0.3f, 0.3f), parent: root);
        Dec("Desk_Back",   PrimitiveType.Cube, new Vector3(1.9f,  0.23f, 2.67f), new Vector3(1.22f, 0.46f, 0.04f), MaterialHelper.Metal(new Color(0.22f, 0.15f, 0.06f), 0.3f, 0.3f), parent: root);
    }

    static void BuildMonitor()
    {
        var standMat  = MaterialHelper.Metal(new Color(0.15f, 0.15f, 0.17f), 0.9f, 0.65f);
        var screenMat = MaterialHelper.Screen(new Color(0.1f, 0.6f, 1.0f) * 0.9f);
        var bezelMat  = MaterialHelper.Metal(new Color(0.1f, 0.1f, 0.12f), 0.8f, 0.5f);
        var root      = CreateEmpty("Monitor", new Vector3(1.9f, 0f, 2.3f)).transform;

        Dec("Mon_Stand",  PrimitiveType.Cube, new Vector3(1.9f, 0.57f, 2.35f), new Vector3(0.06f, 0.22f, 0.06f), standMat,  parent: root);
        Dec("Mon_Foot",   PrimitiveType.Cube, new Vector3(1.9f, 0.49f, 2.35f), new Vector3(0.28f, 0.04f, 0.18f), standMat,  parent: root);
        Dec("Mon_Bezel",  PrimitiveType.Cube, new Vector3(1.9f, 0.88f, 2.32f), new Vector3(0.68f, 0.44f, 0.04f), bezelMat,  parent: root);
        Dec("Mon_Screen", PrimitiveType.Cube, new Vector3(1.9f, 0.88f, 2.30f), new Vector3(0.62f, 0.38f, 0.01f), screenMat, parent: root);

        WorldText("Mon_Text",
            new Vector3(1.9f, 0.88f, 2.29f), Quaternion.Euler(0f, 180f, 0f),
            "<size=50%>FACILITY SYSTEMS\n<color=#FF4444>CRITICAL FAILURE</color>\nInitiate recovery protocol...</size>",
            fontSize: 0.5f, col: new Color(0.6f, 0.9f, 1f), parent: root);
    }

    static void BuildClueCard()
    {
        // Repurposed as a reactor readout card — wire puzzle needs no external clue
        Dec("ClueCard", PrimitiveType.Cube,
            new Vector3(1.5f, 0.495f, 2.25f), new Vector3(0.38f, 0.003f, 0.24f),
            MaterialHelper.Matte(new Color(0.95f, 0.93f, 0.82f), 0.3f));
        WorldText("ClueCard_Text",
            new Vector3(1.5f, 0.515f, 2.25f),
            Quaternion.Euler(90f, 0f, 0f),
            "<b>RECOVERY PROTOCOL</b>\n1. POWER  2. WIRES  3. SECURITY",
            fontSize: 0.48f, col: new Color(0.05f, 0.05f, 0.4f));
    }

    static void BuildStickyNote()
    {
        Dec("StickyNote", PrimitiveType.Cube,
            new Vector3(-0.82f, 2.08f, 3.97f), new Vector3(0.55f, 0.32f, 0.01f),
            MaterialHelper.Matte(new Color(1f, 0.94f, 0.35f), 0.35f));
        WorldText("StickyNote_Text",
            new Vector3(-0.82f, 2.08f, 3.95f),
            Quaternion.Euler(0f, 180f, 0f),
            "<b>SECURITY CODE</b>\n3 - 1 - 4 - 2 - 6 - 5",
            fontSize: 0.9f, col: new Color(0.08f, 0.03f, 0f));
    }

    // ═════════════════════════════════════════════════════════════════════════
    // HUD panels
    // ═════════════════════════════════════════════════════════════════════════

    static void BuildHUDManager()
    {
        var anchor = CreateEmpty("HUDManager", new Vector3(0f, 2.52f, -3.58f));
        var hud    = anchor.AddComponent<HUDManager>();

        hud.statusText = WorldText("HUD_Status",
            new Vector3(0f, 2.52f, -3.57f), Quaternion.Euler(0f, 180f, 0f), "",
            fontSize: 1.1f, col: Color.white);
        hud.warningText = WorldText("HUD_Warning",
            new Vector3(0f, 2.10f, -3.57f), Quaternion.Euler(0f, 180f, 0f), "",
            fontSize: 1.0f, col: new Color(1f, 0.22f, 0.22f));

        var vp = Dec("SuccessPanel", PrimitiveType.Cube,
            new Vector3(0f, 1.52f, -3.58f), new Vector3(3.2f, 1.6f, 0.02f),
            MaterialHelper.Emissive(new Color(0f, 0.25f, 0.06f), new Color(0f, 1f, 0.2f) * 0.5f));
        vp.SetActive(false);
        WorldText("SuccessText",
            new Vector3(0f, 1.52f, -3.56f), Quaternion.Euler(0f, 180f, 0f),
            "<b>SYSTEM RESTORED\nYOU ESCAPED!</b>",
            fontSize: 1.3f, col: Color.white);
        hud.successPanel = vp;
        EditorUtility.SetDirty(anchor);
    }

    static void BuildProgressHUD()
    {
        var bgMat = MaterialHelper.Emissive(new Color(0.05f, 0.05f, 0.12f),
            new Color(0f, 0.2f, 0.6f) * 0.15f, 0f, 0.5f);
        Dec("ProgressPanel", PrimitiveType.Cube,
            new Vector3(-2.7f, 1.55f, -3.96f), new Vector3(2.3f, 1.35f, 0.02f), bgMat);

        var fMat = MaterialHelper.LEDBlue();
        Dec("PBar_Top", PrimitiveType.Cube, new Vector3(-2.7f,  2.23f, -3.95f), new Vector3(2.28f, 0.025f, 0.01f), fMat);
        Dec("PBar_Bot", PrimitiveType.Cube, new Vector3(-2.7f,  0.87f, -3.95f), new Vector3(2.28f, 0.025f, 0.01f), fMat);
        Dec("PBar_L",   PrimitiveType.Cube, new Vector3(-3.84f, 1.55f, -3.95f), new Vector3(0.025f, 1.35f, 0.01f), fMat);
        Dec("PBar_R",   PrimitiveType.Cube, new Vector3(-1.56f, 1.55f, -3.95f), new Vector3(0.025f, 1.35f, 0.01f), fMat);

        var hudGO = CreateEmpty("ProgressHUD", new Vector3(-2.7f, 1.55f, -3.94f));
        var hud   = hudGO.AddComponent<ProgressHUD>();
        hud.progressText = WorldText("ProgressText",
            new Vector3(-2.7f, 1.70f, -3.93f), Quaternion.Euler(0f, 180f, 0f), "",
            fontSize: 0.78f, col: Color.white);
        hud.timerText = WorldText("TimerText",
            new Vector3(-2.7f, 0.99f, -3.93f), Quaternion.Euler(0f, 180f, 0f), "Time: 00:00.0",
            fontSize: 0.72f, col: new Color(0.7f, 0.7f, 0.75f));
        EditorUtility.SetDirty(hudGO);
    }

    // ═════════════════════════════════════════════════════════════════════════
    // Puzzle 1 — Power Grid  (north wall)
    // ═════════════════════════════════════════════════════════════════════════

    static (PowerGridPuzzle p, CircuitBreaker[] b, Renderer ind)
        BuildPuzzle1_PowerGrid()
    {
        var root = CreateEmpty("Puzzle1_PowerGrid", Vector3.zero).transform;

        AddLight("P1_Accent", LightType.Point, new Vector3(0f, 2.7f, 2.8f),
            new Color(0.7f, 0.85f, 1f), 0.5f, 4.5f, root);

        // Server rack body + face panel + drive bays + LED strip  (all decorative)
        Dec("ServerRack", PrimitiveType.Cube,
            new Vector3(0f, 1.5f, 3.7f), new Vector3(2.2f, 3.0f, 0.55f),
            MaterialHelper.ServerRackMetal(), parent: root);
        Dec("Rack_Face", PrimitiveType.Cube,
            new Vector3(0f, 1.5f, 3.42f), new Vector3(2.18f, 2.98f, 0.02f),
            MaterialHelper.Metal(new Color(0.14f, 0.14f, 0.17f), 0.8f, 0.45f), parent: root);

        var bayMat = MaterialHelper.Metal(new Color(0.10f, 0.10f, 0.12f), 0.9f, 0.6f);
        for (int i = 0; i < 6; i++)
            Dec($"Bay_{i}", PrimitiveType.Cube,
                new Vector3(0f, 0.3f + i * 0.45f, 3.41f), new Vector3(2.14f, 0.02f, 0.02f),
                bayMat, parent: root);

        Dec("Rack_LEDStrip", PrimitiveType.Cube,
            new Vector3(0f, 2.93f, 3.41f), new Vector3(2.15f, 0.04f, 0.02f),
            MaterialHelper.LEDBlue(), parent: root);

        WorldText("P1_Label",
            new Vector3(0f, 2.77f, 3.41f), Quaternion.Euler(0f, 180f, 0f),
            "<b>POWER GRID CONTROL</b>\n<color=#FFD700>Flip order:  3 → 1 → 4 → 5 → 2</color>",
            fontSize: 1.1f, col: new Color(1f, 0.85f, 0.1f), parent: root);

        // Five circuit breakers positioned left → right, named CB_1 … CB_5.
        // Correct flip sequence: 3 → 1 → 4 → 5 → 2 (shown on label above).
        float[] xPos = { -1.1f, -0.55f, 0f, 0.55f, 1.1f };
        var allBreakers = new CircuitBreaker[5];
        for (int i = 0; i < 5; i++)
        {
            var go = Prim($"CB_{i+1}", PrimitiveType.Cube,
                new Vector3(xPos[i], 1.55f, 3.4f), new Vector3(0.18f, 0.36f, 0.1f),
                MaterialHelper.Metal(new Color(0.22f, 0.22f, 0.25f), 0.85f, 0.55f), parent: root);
            AddXRI(go);
            allBreakers[i] = go.AddComponent<CircuitBreaker>();

            WorldText($"CB_{i+1}_Lbl",
                new Vector3(xPos[i], 1.15f, 3.39f), Quaternion.Euler(0f, 180f, 0f),
                (i+1).ToString(), fontSize: 1.2f, col: Color.white, parent: root);
        }

        // Assign in correct-sequence order: CB_3 → CB_1 → CB_4 → CB_5 → CB_2
        var breakerList = new CircuitBreaker[]
        {
            allBreakers[2], allBreakers[0], allBreakers[3], allBreakers[4], allBreakers[1]
        };

        var indGO = Dec("PowerIndicator", PrimitiveType.Sphere,
            new Vector3(0f, 2.48f, 3.41f), new Vector3(0.18f, 0.18f, 0.07f),
            MaterialHelper.LEDDimGray(), parent: root);
        WorldText("P1_Ind_Lbl",
            new Vector3(0.33f, 2.48f, 3.39f), Quaternion.Euler(0f, 180f, 0f),
            "PWR", fontSize: 0.38f, col: Color.grey, parent: root);

        var ctrl = CreateEmpty("P1_Controller", Vector3.zero, root).AddComponent<PowerGridPuzzle>();
        return (ctrl, breakerList, indGO.GetComponent<Renderer>());
    }

    // ═════════════════════════════════════════════════════════════════════════
    // Puzzle 2 — Wire Connection Panel  (east wall)
    // ═════════════════════════════════════════════════════════════════════════
    //
    // Layout (looking at east wall from inside the room):
    //
    //   LEFT col (z=-0.38)    RIGHT col (z=+0.38)
    //   y=2.10  ● RED         ● GREEN   y=2.10
    //   y=1.82  ● BLUE        ● CYAN    y=1.82
    //   y=1.54  ● GREEN       ● RED     y=1.54
    //   y=1.26  ● YELLOW      ● ORANGE  y=1.26
    //   y=0.98  ● ORANGE      ● BLUE    y=0.98
    //   y=0.70  ● CYAN        ● YELLOW  y=0.70
    //
    // All six correct connections criss-cross; wrong match resets ALL pairs.

    static (WirePuzzle p, WireSocket[] left, WireSocket[] right, Renderer ind)
        BuildPuzzle2_Wire()
    {
        var root = CreateEmpty("Puzzle2_Wire", Vector3.zero).transform;

        AddLight("P2_Accent", LightType.Point, new Vector3(3.3f, 2.7f, 0f),
            new Color(0.3f, 0.9f, 1f), 0.4f, 4f, root);

        // Panel body + frame (taller for 6 rows)
        Dec("WirePanel", PrimitiveType.Cube,
            new Vector3(3.75f, 1.40f, 0f), new Vector3(0.08f, 2.1f, 1.0f),
            MaterialHelper.ControlPanelBlue(), parent: root);

        var fMat = MaterialHelper.SteelFrame();
        Dec("WireP_FT", PrimitiveType.Cube, new Vector3(3.73f, 2.48f, 0f), new Vector3(0.06f, 0.06f, 1.04f), fMat, parent: root);
        Dec("WireP_FB", PrimitiveType.Cube, new Vector3(3.73f, 0.34f, 0f), new Vector3(0.06f, 0.06f, 1.04f), fMat, parent: root);
        Dec("WireP_FL", PrimitiveType.Cube, new Vector3(3.73f, 1.40f, -0.52f), new Vector3(0.06f, 2.1f, 0.06f), fMat, parent: root);
        Dec("WireP_FR", PrimitiveType.Cube, new Vector3(3.73f, 1.40f,  0.52f), new Vector3(0.06f, 2.1f, 0.06f), fMat, parent: root);

        // LED accent bar
        Dec("WireP_LED", PrimitiveType.Cube,
            new Vector3(3.56f, 2.44f, 0f), new Vector3(0.02f, 0.04f, 0.96f),
            MaterialHelper.LEDCyan(), parent: root);

        WorldText("P2_Label",
            new Vector3(3.40f, 2.62f, 0f), Quaternion.Euler(0f, -90f, 0f),
            "<b>WIRE CONNECTION PANEL</b>\n<color=#00DDFF>Click LEFT socket → matching RIGHT socket</color>",
            fontSize: 1.05f, col: new Color(0.3f, 0.85f, 1f), parent: root);

        // Column headers
        WorldText("P2_ColLeft",
            new Vector3(3.40f, 2.28f, -0.38f), Quaternion.Euler(0f, -90f, 0f),
            "LEFT", fontSize: 0.62f, col: new Color(0.5f, 0.8f, 1f), parent: root);
        WorldText("P2_ColRight",
            new Vector3(3.40f, 2.28f, 0.38f), Quaternion.Euler(0f, -90f, 0f),
            "RIGHT", fontSize: 0.62f, col: new Color(0.5f, 0.8f, 1f), parent: root);

        // Separator line down the middle
        Dec("WireP_Sep", PrimitiveType.Cube,
            new Vector3(3.56f, 1.40f, 0f), new Vector3(0.01f, 1.95f, 0.01f),
            MaterialHelper.Metal(new Color(0.3f, 0.3f, 0.35f), 0.9f, 0.6f), parent: root);

        // Guide track lines for each of the 6 socket rows
        var trackMat = MaterialHelper.Metal(new Color(0.12f, 0.12f, 0.14f), 0.9f, 0.5f);
        float[] trackY = { 2.10f, 1.82f, 1.54f, 1.26f, 0.98f, 0.70f };
        foreach (var ty in trackY)
            Dec("Track_" + ty, PrimitiveType.Cube,
                new Vector3(3.57f, ty, 0f), new Vector3(0.005f, 0.008f, 0.74f),
                trackMat, parent: root);

        // ── Wire sockets ──────────────────────────────────────────────────────
        // Left column:  RED, BLUE, GREEN, YELLOW, ORANGE, CYAN  (top → bottom)
        // Right column scrambled: GREEN, CYAN, RED, ORANGE, BLUE, YELLOW
        Color red    = new Color(1.0f, 0.08f, 0.08f);
        Color blue   = new Color(0.1f, 0.35f, 1.0f);
        Color green  = new Color(0.05f, 0.9f, 0.2f);
        Color yellow = new Color(1.0f, 0.85f, 0.0f);
        Color orange = new Color(1.0f, 0.45f, 0.05f);
        Color cyan   = new Color(0.0f, 0.85f, 0.9f);

        Color[] leftColors  = { red,   blue,   green, yellow, orange, cyan   };
        Color[] rightColors = { green, cyan,   red,   orange, blue,   yellow };

        string[] leftNames  = { "Red", "Blue", "Green", "Yellow", "Orange", "Cyan"   };
        string[] rightNames = { "Green", "Cyan", "Red", "Orange", "Blue",   "Yellow" };

        float[] socketY = { 2.10f, 1.82f, 1.54f, 1.26f, 0.98f, 0.70f };
        float   leftZ   = -0.38f;
        float   rightZ  =  0.38f;

        var leftList  = new WireSocket[6];
        var rightList = new WireSocket[6];

        for (int i = 0; i < 6; i++)
        {
            // Left socket
            var lg = Prim($"WSock_L_{leftNames[i]}", PrimitiveType.Sphere,
                new Vector3(3.56f, socketY[i], leftZ), Vector3.one * 0.068f,
                MaterialHelper.LEDDimGray(), parent: root);
            AddXRI(lg);
            var lws = lg.AddComponent<WireSocket>();
            lws.SocketSide = WireSocket.Side.Left;
            lws.WireColor  = leftColors[i];
            leftList[i]    = lws;

            WorldText($"WSock_L_{leftNames[i]}_Lbl",
                new Vector3(3.38f, socketY[i], leftZ - 0.10f), Quaternion.Euler(0f, -90f, 0f),
                leftNames[i], fontSize: 0.55f, col: leftColors[i], parent: root);

            // Right socket
            var rg = Prim($"WSock_R_{rightNames[i]}", PrimitiveType.Sphere,
                new Vector3(3.56f, socketY[i], rightZ), Vector3.one * 0.068f,
                MaterialHelper.LEDDimGray(), parent: root);
            AddXRI(rg);
            var rws = rg.AddComponent<WireSocket>();
            rws.SocketSide = WireSocket.Side.Right;
            rws.WireColor  = rightColors[i];
            rightList[i]   = rws;

            WorldText($"WSock_R_{rightNames[i]}_Lbl",
                new Vector3(3.38f, socketY[i], rightZ + 0.10f), Quaternion.Euler(0f, -90f, 0f),
                rightNames[i], fontSize: 0.55f, col: rightColors[i], parent: root);
        }

        // Indicator light (moved up to clear top socket row)
        var indGO = Dec("NetworkIndicator", PrimitiveType.Sphere,
            new Vector3(3.56f, 2.33f, 0f), new Vector3(0.14f, 0.14f, 0.06f),
            MaterialHelper.LEDDimGray(), parent: root);

        var ctrl = CreateEmpty("P2_Controller", Vector3.zero, root).AddComponent<WirePuzzle>();
        return (ctrl, leftList, rightList, indGO.GetComponent<Renderer>());
    }

    // ═════════════════════════════════════════════════════════════════════════
    // Puzzle 3 — Security Keypad  (west wall)
    // ═════════════════════════════════════════════════════════════════════════

    static (SecurityPuzzle p, KeypadKey[] k, Renderer ind, TextMeshPro disp)
        BuildPuzzle3_Security()
    {
        var root = CreateEmpty("Puzzle3_Security", Vector3.zero).transform;

        AddLight("P3_Accent", LightType.Point, new Vector3(-3.3f, 2.7f, 0f),
            new Color(1f, 0.6f, 0.2f), 0.4f, 4f, root);

        Dec("KeypadPanel", PrimitiveType.Cube,
            new Vector3(-3.75f, 1.6f, 0f), new Vector3(0.08f, 1.8f, 1.22f),
            MaterialHelper.KeypadBlack(), parent: root);

        var fMat = MaterialHelper.SteelFrame();
        Dec("SecP_FT", PrimitiveType.Cube, new Vector3(-3.73f, 2.52f, 0f), new Vector3(0.06f, 0.06f, 1.25f), fMat, parent: root);
        Dec("SecP_FB", PrimitiveType.Cube, new Vector3(-3.73f, 0.68f, 0f), new Vector3(0.06f, 0.06f, 1.25f), fMat, parent: root);
        Dec("SecP_LED", PrimitiveType.Cube,
            new Vector3(-3.56f, 2.47f, 0f), new Vector3(0.02f, 0.04f, 1.18f),
            MaterialHelper.LEDAmber(), parent: root);

        WorldText("P3_Label",
            new Vector3(-3.42f, 2.6f, 0f), Quaternion.Euler(0f, 90f, 0f),
            "<b>SECURITY OVERRIDE</b>\n<color=#FFB347>Enter code:  3 → 1 → 4 → 2 → 6 → 5</color>",
            fontSize: 1.1f, col: new Color(1f, 0.55f, 0.15f), parent: root);

        // Six keys in a 3-column × 2-row grid
        (int d, Vector3 pos)[] kDefs =
        {
            (1, new Vector3(-3.56f, 1.90f,  0.35f)),
            (2, new Vector3(-3.56f, 1.90f,  0.00f)),
            (3, new Vector3(-3.56f, 1.90f, -0.35f)),
            (4, new Vector3(-3.56f, 1.52f,  0.35f)),
            (5, new Vector3(-3.56f, 1.52f,  0.00f)),
            (6, new Vector3(-3.56f, 1.52f, -0.35f)),
        };
        var keyList = new KeypadKey[6];
        for (int i = 0; i < 6; i++)
        {
            var go = Prim($"Key_{kDefs[i].d}", PrimitiveType.Cube,
                kDefs[i].pos, new Vector3(0.10f, 0.10f, 0.09f),
                MaterialHelper.Metal(new Color(0.12f, 0.12f, 0.13f), 0.8f, 0.5f), parent: root);
            AddXRI(go);
            var kk = go.AddComponent<KeypadKey>();
            kk.KeyValue = kDefs[i].d;
            keyList[i]  = kk;

            WorldText($"Key_{kDefs[i].d}_Lbl",
                new Vector3(-3.30f, kDefs[i].pos.y, kDefs[i].pos.z),
                Quaternion.Euler(0f, 90f, 0f),
                $"<b>{kDefs[i].d}</b>", fontSize: 1.5f, col: new Color(1f, 0.9f, 0.2f), parent: root);
        }

        Dec("CodeScreen", PrimitiveType.Cube,
            new Vector3(-3.56f, 1.10f, 0f), new Vector3(0.02f, 0.22f, 1.12f),
            MaterialHelper.Screen(new Color(0.3f, 1f, 0.4f) * 0.7f), parent: root);

        var codeDisp = WorldText("SecurityCodeDisplay",
            new Vector3(-3.42f, 1.10f, 0f), Quaternion.Euler(0f, 90f, 0f),
            "_ _ _ _ _ _", fontSize: 1.6f, col: new Color(0.4f, 1f, 0.45f), parent: root);

        var indGO = Dec("SecurityIndicator", PrimitiveType.Sphere,
            new Vector3(-3.56f, 2.2f, 0f), new Vector3(0.17f, 0.17f, 0.07f),
            MaterialHelper.LEDDimGray(), parent: root);

        var ctrl = CreateEmpty("P3_Controller", Vector3.zero, root).AddComponent<SecurityPuzzle>();
        return (ctrl, keyList, indGO.GetComponent<Renderer>(), codeDisp);
    }

    // ═════════════════════════════════════════════════════════════════════════
    // Puzzle 4 — Reactor Calibration Panel  (south wall, right of exit door)
    // ═════════════════════════════════════════════════════════════════════════
    //
    // Four rotary dials (click to increment 0–9) must match target [4, 7, 2, 6].
    // Press CONFIRM to check — wrong answer resets all dials to 0.
    // Panel is located at x≈+2.2 (right side of south wall, clear of the door).

    static (CalibrationPuzzle p, DialButton[] dials, ConfirmButton conf,
            Renderer ind, TextMeshPro disp)
        BuildPuzzle4_Calibration()
    {
        var root = CreateEmpty("Puzzle4_Calibration", Vector3.zero).transform;

        AddLight("P4_Accent", LightType.Point, new Vector3(2.2f, 2.7f, -3.5f),
            new Color(0.4f, 1f, 0.55f), 0.4f, 4f, root);

        // Panel background
        Dec("CalibPanel", PrimitiveType.Cube,
            new Vector3(2.2f, 1.50f, -3.97f), new Vector3(0.90f, 1.80f, 0.08f),
            MaterialHelper.ControlPanelBlue(), parent: root);

        // Frame
        var fMat = MaterialHelper.SteelFrame();
        Dec("CalibP_FT", PrimitiveType.Cube, new Vector3(2.2f,  2.44f, -3.95f), new Vector3(0.94f, 0.06f, 0.06f), fMat, parent: root);
        Dec("CalibP_FB", PrimitiveType.Cube, new Vector3(2.2f,  0.58f, -3.95f), new Vector3(0.94f, 0.06f, 0.06f), fMat, parent: root);
        Dec("CalibP_FL", PrimitiveType.Cube, new Vector3(1.72f, 1.50f, -3.95f), new Vector3(0.06f, 1.84f, 0.06f), fMat, parent: root);
        Dec("CalibP_FR", PrimitiveType.Cube, new Vector3(2.68f, 1.50f, -3.95f), new Vector3(0.06f, 1.84f, 0.06f), fMat, parent: root);
        Dec("CalibP_LED", PrimitiveType.Cube,
            new Vector3(2.2f, 2.40f, -3.93f), new Vector3(0.88f, 0.04f, 0.02f),
            MaterialHelper.LEDGreen(), parent: root);

        WorldText("P4_Label",
            new Vector3(2.2f, 2.57f, -3.92f), Quaternion.Euler(0f, 180f, 0f),
            "<b>REACTOR CALIBRATION</b>\n<color=#66FF88>Set dials to target, press CONFIRM</color>",
            fontSize: 1.1f, col: new Color(0.4f, 1f, 0.5f), parent: root);

        // Target reference display
        Dec("CalibRef_BG", PrimitiveType.Cube,
            new Vector3(2.2f, 2.12f, -3.94f), new Vector3(0.84f, 0.22f, 0.02f),
            MaterialHelper.Screen(new Color(0f, 0.6f, 0.3f) * 0.8f), parent: root);
        WorldText("CalibRef_Text",
            new Vector3(2.2f, 2.12f, -3.91f), Quaternion.Euler(0f, 180f, 0f),
            "TARGET:  4 — 7 — 2 — 6",
            fontSize: 1.0f, col: new Color(0.45f, 1f, 0.55f), parent: root);

        // ── Four dials in a horizontal row ────────────────────────────────────
        int[]   targets  = { 4, 7, 2, 6 };
        float[] dialX    = { 1.88f, 2.08f, 2.32f, 2.52f };
        var     dialList = new DialButton[4];

        for (int i = 0; i < 4; i++)
        {
            var go = Prim($"Dial_{i+1}", PrimitiveType.Cube,
                new Vector3(dialX[i], 1.72f, -3.93f), new Vector3(0.13f, 0.13f, 0.09f),
                MaterialHelper.Metal(new Color(0.12f, 0.12f, 0.15f), 0.8f, 0.5f), parent: root);
            AddXRI(go);
            var db = go.AddComponent<DialButton>();
            db.DialIndex = i;

            // Live value text on face of dial
            db.valueText = WorldText($"Dial_{i+1}_Val",
                new Vector3(dialX[i], 1.72f, -3.87f), Quaternion.Euler(0f, 180f, 0f),
                "0", fontSize: 1.4f, col: new Color(0.25f, 1f, 0.45f), parent: root);

            // Target label above each dial
            WorldText($"Dial_{i+1}_Tgt",
                new Vector3(dialX[i], 1.91f, -3.90f), Quaternion.Euler(0f, 180f, 0f),
                $"[{targets[i]}]", fontSize: 0.65f, col: new Color(0.5f, 0.8f, 1f), parent: root);

            dialList[i] = db;
        }

        // Live current-value display strip
        Dec("CalibCur_BG", PrimitiveType.Cube,
            new Vector3(2.2f, 1.45f, -3.94f), new Vector3(0.84f, 0.22f, 0.02f),
            MaterialHelper.Screen(new Color(0.15f, 0.3f, 1f) * 0.8f), parent: root);
        var dispTmp = WorldText("CalibCurrentDisplay",
            new Vector3(2.2f, 1.45f, -3.91f), Quaternion.Euler(0f, 180f, 0f),
            "0  0  0  0", fontSize: 0.95f, col: new Color(0.4f, 0.7f, 1f), parent: root);

        // CONFIRM button
        var confGO = Prim("ConfirmBtn", PrimitiveType.Cube,
            new Vector3(2.2f, 1.14f, -3.93f), new Vector3(0.52f, 0.12f, 0.09f),
            MaterialHelper.Emissive(new Color(0f, 0.18f, 0.06f), new Color(0f, 1f, 0.3f) * 1.2f),
            parent: root);
        AddXRI(confGO);
        var confBtn = confGO.AddComponent<ConfirmButton>();
        WorldText("ConfirmBtn_Lbl",
            new Vector3(2.2f, 1.14f, -3.87f), Quaternion.Euler(0f, 180f, 0f),
            "<b>CONFIRM</b>", fontSize: 0.9f, col: Color.white, parent: root);

        // Indicator light
        var indGO = Dec("CalibIndicator", PrimitiveType.Sphere,
            new Vector3(2.2f, 0.75f, -3.93f), new Vector3(0.17f, 0.17f, 0.07f),
            MaterialHelper.LEDDimGray(), parent: root);

        var ctrl = CreateEmpty("P4_Controller", Vector3.zero, root).AddComponent<CalibrationPuzzle>();
        return (ctrl, dialList, confBtn, indGO.GetComponent<Renderer>(), dispTmp);
    }

    // ═════════════════════════════════════════════════════════════════════════
    // Exit door  (south wall)
    // ═════════════════════════════════════════════════════════════════════════

    static ExitDoor BuildExitDoor()
    {
        var root = CreateEmpty("ExitDoor_Group", Vector3.zero).transform;

        var doorGO = Dec("ExitDoor", PrimitiveType.Cube,
            new Vector3(0f, 1.1f, -3.97f), new Vector3(1.1f, 2.2f, 0.05f),
            MaterialHelper.SteelDoor(), parent: root);

        Dec("Door_Inset", PrimitiveType.Cube,
            new Vector3(0f, 1.1f, -3.95f), new Vector3(0.88f, 2.0f, 0.02f),
            MaterialHelper.Metal(new Color(0.17f, 0.17f, 0.19f), 0.88f, 0.62f), parent: root);
        Dec("Door_Handle", PrimitiveType.Cylinder,
            new Vector3(0.38f, 1.1f, -3.93f), new Vector3(0.04f, 0.12f, 0.04f),
            MaterialHelper.SteelFrame(), Quaternion.Euler(0f, 0f, 90f), parent: root);

        var fL = Dec("DoorFrame_L", PrimitiveType.Cube, new Vector3(-0.65f, 1.1f,  -3.97f), new Vector3(0.10f, 2.25f, 0.07f), MaterialHelper.SteelFrame(), parent: root);
        var fR = Dec("DoorFrame_R", PrimitiveType.Cube, new Vector3( 0.65f, 1.1f,  -3.97f), new Vector3(0.10f, 2.25f, 0.07f), MaterialHelper.SteelFrame(), parent: root);
        var fT = Dec("DoorFrame_T", PrimitiveType.Cube, new Vector3( 0f,    2.29f, -3.97f), new Vector3(1.32f, 0.12f, 0.07f), MaterialHelper.SteelFrame(), parent: root);

        Dec("Door_StatusStrip", PrimitiveType.Cube,
            new Vector3(0f, 2.28f, -3.93f), new Vector3(1.28f, 0.06f, 0.015f),
            MaterialHelper.LEDRed(), parent: root);

        Dec("ExitSign_BG", PrimitiveType.Cube,
            new Vector3(0f, 2.55f, -3.95f), new Vector3(0.8f, 0.22f, 0.02f),
            MaterialHelper.Emissive(new Color(0.3f, 0f, 0f), new Color(1f, 0.05f, 0f) * 1.2f), parent: root);
        WorldText("ExitSign_Text",
            new Vector3(0f, 2.55f, -3.93f), Quaternion.Euler(0f, 180f, 0f),
            "<b>EXIT</b>", fontSize: 0.75f, col: Color.white, parent: root);

        AddLight("Door_Accent", LightType.Point, new Vector3(0f, 2.5f, -3.5f),
            new Color(1f, 0.1f, 0.05f), 0.55f, 3.5f, root);

        // ExitDoor needs a collider for the slide animation but not for interaction.
        // The component is added to doorGO but the collider is already disabled (Dec).
        var door = doorGO.AddComponent<ExitDoor>();
        door.frameRenderers = new Renderer[]
        {
            fL.GetComponent<Renderer>(),
            fR.GetComponent<Renderer>(),
            fT.GetComponent<Renderer>(),
        };
        return door;
    }
}
