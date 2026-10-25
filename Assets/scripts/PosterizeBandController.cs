using UnityEngine;

public class PosterizeBandController : MonoBehaviour
{
    [Header("Material Setup")]
    public Material posterizeMaterial; // Drag your PosterizeMaterial here

    [Header("Animation Settings")]
    public float startBands = 0f;
    public float targetBands = 11f;
    public float transitionDuration = 35.0f; // Time in seconds to reach 11

    private float timer = 0f;
    private bool isFinished = false;

    void Start()
    {
        // Set the shader to the starting value immediately when the game begins
        if (posterizeMaterial != null)
        {
            posterizeMaterial.SetFloat("_Bands", startBands);
        }
    }

    void Update()
    {
        if (isFinished || posterizeMaterial == null) return;

        timer += Time.deltaTime;

        // Clamp01 ensures progress stops exactly at 1.0 (100%) and doesn't overshoot
        float progress = Mathf.Clamp01(timer / transitionDuration);

        // Interpolate between 0 and 11
        float currentBands = Mathf.Lerp(startBands, targetBands, progress);
        posterizeMaterial.SetFloat("_Bands", currentBands);

        // Turn off the update logic once the transition is complete
        if (progress >= 1.0f)
        {
            isFinished = true;
        }
    }
}