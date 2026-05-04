using System.Collections;
using UnityEngine;

/// <summary>
/// Controls room lighting based on puzzle progress.
///
/// The room starts in near-darkness (emergency dim lighting) to reinforce the
/// "system failure" scenario. When Puzzle 1 (Power Grid) is solved the lights
/// transition smoothly to full brightness.
/// </summary>
public class LightingManager : MonoBehaviour
{
    [Header("Assign all ceiling Point Lights here")]
    public Light[] roomLights;

    [Header("Intensity values")]
    [SerializeField] private float dimIntensity  = 0.06f;
    [SerializeField] private float fullIntensity = 1.1f;
    [SerializeField] private float transitionDuration = 2.5f;

    void Awake()
    {
        // Start in emergency dim mode.
        SetIntensity(dimIntensity);
    }

    void Start()
    {
        GameEvents.OnPuzzleSolved += OnPuzzleSolved;
    }

    void OnDestroy()
    {
        GameEvents.OnPuzzleSolved -= OnPuzzleSolved;
    }

    private void OnPuzzleSolved(int puzzleIndex)
    {
        if (puzzleIndex == 1)
            StartCoroutine(FadeToFull());
    }

    private IEnumerator FadeToFull()
    {
        float start   = roomLights.Length > 0 ? roomLights[0].intensity : dimIntensity;
        float elapsed = 0f;

        while (elapsed < transitionDuration)
        {
            elapsed += Time.deltaTime;
            float intensity = Mathf.Lerp(start, fullIntensity, elapsed / transitionDuration);
            SetIntensity(intensity);
            yield return null;
        }

        SetIntensity(fullIntensity);
    }

    private void SetIntensity(float intensity)
    {
        foreach (var l in roomLights)
            if (l != null) l.intensity = intensity;
    }
}
