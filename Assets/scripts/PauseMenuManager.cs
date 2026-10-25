using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;

public class PauseMenuManager : MonoBehaviour
{
    public static bool IsPaused { get; private set; }

    [Header("UI References")]
    [Tooltip("The parent Canvas or Panel holding the Pause Menu")]
    public GameObject pauseCanvas;
    [Tooltip("The Image component with the BrushReveal material")]
    public Image brushBackground;
    [Tooltip("A CanvasGroup wrapping your Resume/MainMenu buttons")]
    public CanvasGroup buttonsGroup;

    [Header("Animation Settings")]
    public float paintDuration = 0.4f;

    private Material brushMaterial;
    private Coroutine pauseRoutine;

    void Awake()
    {
        IsPaused = false;

        if (brushBackground != null)
        {
            // Clone material so we don't permanently modify the project asset
            brushMaterial = new Material(brushBackground.material);
            brushBackground.material = brushMaterial;
            brushMaterial.SetFloat("_Reveal", 0f);
        }

        if (pauseCanvas != null) pauseCanvas.SetActive(false);
    }

    void Update()
    {
        // Don't allow pausing if the game is already over
        if (GameState.IsOver) return;

        if (Input.GetKeyDown(KeyCode.Escape))
        {
            if (IsPaused) ResumeGame();
            else PauseGame();
        }
    }

    public void PauseGame()
    {
        IsPaused = true;
        Time.timeScale = 0f; // Freeze the game

        // FIX: Force buttons to be invisible BEFORE the canvas turns on so they don't flash
        if (buttonsGroup != null) buttonsGroup.alpha = 0f;

        pauseCanvas.SetActive(true);

        // Unlock cursor so we can click the buttons
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;

        if (pauseRoutine != null) StopCoroutine(pauseRoutine);
        pauseRoutine = StartCoroutine(AnimatePauseMenu(true));
    }
    public void ResumeGame()
    {
        IsPaused = false;
        Time.timeScale = 1f; // Unfreeze the game

        // Relock cursor if we are NOT in the card selection phase
        if (GameState.Current != GameState.Phase.CardSelect)
        {
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
        }

        if (pauseRoutine != null) StopCoroutine(pauseRoutine);
        pauseRoutine = StartCoroutine(AnimatePauseMenu(false));
    }

    public void MainMenu()
    {
        Time.timeScale = 1f;
        IsPaused = false;

        // Placeholder for when you build the main menu
        Debug.Log("Loading Main Menu... (To be implemented)");
        // SceneManager.LoadScene("MainMenu");
    }

    private IEnumerator AnimatePauseMenu(bool isAppearing)
    {
        float startReveal = isAppearing ? 0f : 1f;
        float endReveal = isAppearing ? 1f : 0f;

        if (isAppearing)
        {
            buttonsGroup.alpha = 0f;
            buttonsGroup.interactable = false;
            brushMaterial.SetFloat("_Reveal", 0f);
        }
        else
        {
            buttonsGroup.interactable = false;
        }

        float t = 0f;
        while (t < paintDuration)
        {
            // Use unscaledDeltaTime because Time.timeScale is 0!
            t += Time.unscaledDeltaTime;
            float norm = Mathf.Clamp01(t / paintDuration);

            // Paint the background
            if (brushMaterial != null)
            {
                brushMaterial.SetFloat("_Reveal", Mathf.Lerp(startReveal, endReveal, norm));
            }

            // Fade buttons slightly after background starts painting
            if (isAppearing && norm > 0.4f)
            {
                buttonsGroup.alpha = Mathf.Lerp(0f, 1f, (norm - 0.4f) * 1.66f);
            }
            else if (!isAppearing)
            {
                buttonsGroup.alpha = Mathf.Lerp(1f, 0f, norm * 2f);
            }

            yield return null;
        }

        if (!isAppearing)
        {
            pauseCanvas.SetActive(false);
        }
        else
        {
            buttonsGroup.alpha = 1f;
            buttonsGroup.interactable = true;
            brushMaterial.SetFloat("_Reveal", 1f);
        }
    }
}