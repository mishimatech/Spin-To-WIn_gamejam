using System.Collections;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// The cut-to-black used for every sacrifice. Per the design doc the body horror
/// is implied: blackout, sound, aftermath - never a wound.
///
/// Hardened against the two ways this used to break: an unassigned overlayImage
/// threw in Start, and a missing ScreenShake threw mid-routine, which killed the
/// coroutine before onBlackoutComplete fired and soft-locked the run.
/// </summary>
public class RedBorderEffect : MonoBehaviour
{
    public static RedBorderEffect Instance { get; private set; }

    public Image overlayImage;
    public float blackoutDuration = 1f;

    [Header("Shake")]
    public float shakeDuration = 0.5f;
    public float shakeMagnitude = 0.3f;

    System.Action _onComplete;
    Coroutine _running;

    void Awake()
    {
        Instance = this;
        if (overlayImage == null) overlayImage = GetComponent<Image>();
    }

    void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    void Start() => SetColor(new Color(0, 0, 0, 0));

    public void TriggerEffect(System.Action onComplete = null)
    {
        if (overlayImage == null)
        {
            Debug.LogWarning("RedBorderEffect.overlayImage is not assigned - skipping the blackout.");
            onComplete?.Invoke();
            return;
        }

        // A second sacrifice landing mid-effect would otherwise leave the screen
        // stuck black and drop the first callback.
        if (_running != null)
        {
            StopCoroutine(_running);
            _onComplete?.Invoke();
        }

        _onComplete = onComplete;
        _running = StartCoroutine(EffectRoutine());
    }

    IEnumerator EffectRoutine()
    {
        if (ScreenShake.Instance != null)
            ScreenShake.Instance.Shake(shakeDuration, shakeMagnitude);

        yield return Fade(new Color(0, 0, 0, 1f), 0.3f);
        yield return new WaitForSeconds(blackoutDuration);

        SetColor(new Color(1, 0, 0, 0.5f));
        yield return new WaitForSeconds(0.1f);

        yield return Fade(new Color(1, 0, 0, 0f), 0.4f);
        SetColor(new Color(0, 0, 0, 0));

        _running = null;
        System.Action cb = _onComplete;
        _onComplete = null;
        cb?.Invoke();
    }

    IEnumerator Fade(Color target, float duration)
    {
        Color start = overlayImage.color;
        float t = 0f;
        while (t < duration)
        {
            t += Time.deltaTime;
            SetColor(Color.Lerp(start, target, Mathf.Clamp01(t / duration)));
            yield return null;
        }
        SetColor(target);
    }

    void SetColor(Color c)
    {
        if (overlayImage != null) overlayImage.color = c;
    }
}
