using UnityEngine;

/// <summary>
/// Singleton audio manager.
/// All clips are optional — assign in the Inspector (or the scene builder).
/// Subscribes to GameEvents; no puzzle code touches this class directly.
/// </summary>
[RequireComponent(typeof(AudioSource))]
public class AudioManager : MonoBehaviour
{
    public static AudioManager Instance { get; private set; }

    [Header("Assign audio clips in the Inspector (all optional)")]
    public AudioClip clipBreaker;       // individual breaker flip
    public AudioClip clipButtonPress;   // network button press
    public AudioClip clipKeyPress;      // keypad key press
    public AudioClip clipWrong;         // wrong action
    public AudioClip clipPuzzleSolved;  // generic puzzle solved
    public AudioClip clipPowerOn;       // power restored (P1)
    public AudioClip clipDoorOpen;      // exit door unlocks
    public AudioClip clipVictory;       // all puzzles done

    private AudioSource _src;

    void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
        _src = GetComponent<AudioSource>();
        _src.spatialBlend = 0f;   // 2D so it's always audible regardless of position
        _src.playOnAwake  = false;
    }

    void Start()
    {
        GameEvents.OnPuzzleSolved += OnPuzzleSolved;
        GameEvents.OnPuzzleFailed += (_, __) => Play(clipWrong);
        GameEvents.OnGameWon      += ()       => Play(clipVictory);
    }

    void OnDestroy()
    {
        GameEvents.OnPuzzleSolved -= OnPuzzleSolved;
    }

    private void OnPuzzleSolved(int index)
    {
        Play(index == 1 ? clipPowerOn : clipPuzzleSolved);
        if (index == 4) Play(clipDoorOpen);
    }

    // ── Public helpers (called by interactables for per-action audio) ─────────

    public void PlayBreaker()     => Play(clipBreaker);
    public void PlayButtonPress() => Play(clipButtonPress);
    public void PlayKeyPress()    => Play(clipKeyPress);

    public void Play(AudioClip clip)
    {
        if (clip != null && _src != null)
            _src.PlayOneShot(clip);
    }
}
