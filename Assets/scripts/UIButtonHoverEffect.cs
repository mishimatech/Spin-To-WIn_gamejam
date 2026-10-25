using UnityEngine;
using UnityEngine.EventSystems;

public class UIButtonHoverEffect : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
{
    [Header("Hover Settings")]
    [Tooltip("How much larger it gets. 1.1 = 10% larger, 1.2 = 20% larger, etc.")]
    public float hoverScaleMultiplier = 1.15f;
    [Tooltip("How fast the button scales up and down.")]
    public float scaleSpeed = 15f;

    private Vector3 originalScale;
    private Vector3 targetScale;
    private bool initialized = false;

    void Awake()
    {
        // Save the scale (e.g., 6.27) immediately before anything can turn this object off
        originalScale = transform.localScale;
        targetScale = originalScale;
        initialized = true;
    }

    void Update()
    {
        if (!initialized) return;

        transform.localScale = Vector3.Lerp(transform.localScale, targetScale, Time.unscaledDeltaTime * scaleSpeed);
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        if (!initialized) return;
        targetScale = originalScale * hoverScaleMultiplier;
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        if (!initialized) return;
        targetScale = originalScale;
    }

    void OnDisable()
    {
        // Only reset the scale if we actually saved the original scale first!
        if (initialized)
        {
            transform.localScale = originalScale;
            targetScale = originalScale;
        }
    }
}