using System.Collections;
using UnityEngine;

/// <summary>
/// The exit door — starts red-lit and locked; slides upward and goes green
/// when all three puzzles are solved.
/// </summary>
[RequireComponent(typeof(Renderer))]
public class ExitDoor : MonoBehaviour
{
    public enum DoorState { Locked, Unlocked }
    public DoorState State { get; private set; } = DoorState.Locked;

    [Header("Offset the door slides when opened")]
    public Vector3 openOffset = new Vector3(0f, 2.7f, 0f);

    [SerializeField] private float _slideSpeed = 1.4f;

    [Header("Optional frame renderer to tint on unlock")]
    public Renderer[] frameRenderers;

    private Renderer _renderer;
    private Material _mat;

    static readonly Color AlbLocked   = new Color(0.22f, 0.05f, 0.05f);
    static readonly Color AlbUnlocked = new Color(0.05f, 0.20f, 0.07f);
    static readonly Color EmLocked    = new Color(0.7f, 0.0f, 0.0f) * 0.8f;
    static readonly Color EmUnlocked  = new Color(0.1f, 1.0f, 0.2f) * 1.5f;

    void Awake()
    {
        _renderer = GetComponent<Renderer>();
        _mat = new Material(Shader.Find("Standard"));
        _mat.color = AlbLocked;
        MaterialHelper.SetMetallic(_mat, 0.88f);
        MaterialHelper.SetSmooth(_mat, 0.65f);
        MaterialHelper.ApplyEmission(_mat, EmLocked);
        _renderer.material = _mat;
    }

    public void Unlock()
    {
        if (State == DoorState.Unlocked) return;
        State = DoorState.Unlocked;
        StartCoroutine(UnlockSequence());
    }

    private IEnumerator UnlockSequence()
    {
        // Flash red → green before sliding
        for (int i = 0; i < 4; i++)
        {
            MaterialHelper.ApplyEmission(_mat, i % 2 == 0 ? EmUnlocked : EmLocked);
            yield return new WaitForSeconds(0.18f);
        }

        _mat.color = AlbUnlocked;
        MaterialHelper.ApplyEmission(_mat, EmUnlocked);
        TintFrames(EmUnlocked);

        // Slide upward
        Vector3 start  = transform.position;
        Vector3 target = start + openOffset;
        while (Vector3.Distance(transform.position, target) > 0.01f)
        {
            transform.position = Vector3.MoveTowards(transform.position, target, _slideSpeed * Time.deltaTime);
            yield return null;
        }
        transform.position = target;
    }

    private void TintFrames(Color emission)
    {
        foreach (var r in frameRenderers)
        {
            if (r == null) continue;
            var m = r.material;
            MaterialHelper.ApplyEmission(m, emission * 0.6f);
        }
    }
}
