using UnityEngine;

/// <summary>
/// A single shackle on the chair.
///
/// The old Unlock() turned the shackle RED, which reads as danger for what is
/// the player's only good outcome. It also touched Renderer.material, which
/// instantiates a fresh material every call and leaks it.
/// </summary>
public class ShackleVisual : MonoBehaviour
{
    public Color lockedColor = new Color(0.55f, 0.55f, 0.58f);
    public Color unlockedColor = new Color(0.25f, 0.85f, 0.40f);

    [Tooltip("Swing the shackle open instead of only recolouring it.")]
    public bool animateOpen = true;
    public Vector3 openEulerOffset = new Vector3(0f, 0f, -70f);
    public float openTime = 0.25f;

    static MaterialPropertyBlock _block;
    Renderer _renderer;
    Quaternion _closedRotation;

    public bool IsUnlocked { get; private set; }

    void Awake()
    {
        _renderer = GetComponent<Renderer>();
        _closedRotation = transform.localRotation;
        Tint(lockedColor);
    }

    public void Unlock()
    {
        if (IsUnlocked) return;
        IsUnlocked = true;

        Tint(unlockedColor);
        if (animateOpen) StartCoroutine(SwingOpen());
    }

    System.Collections.IEnumerator SwingOpen()
    {
        Quaternion target = _closedRotation * Quaternion.Euler(openEulerOffset);
        float t = 0f;
        while (t < openTime)
        {
            t += Time.deltaTime;
            transform.localRotation = Quaternion.Slerp(_closedRotation, target, Mathf.Clamp01(t / openTime));
            yield return null;
        }
        transform.localRotation = target;
    }

    /// <summary>
    /// MaterialPropertyBlock instead of Renderer.material - no per-call material
    /// instance, and it batches.
    /// </summary>
    void Tint(Color color)
    {
        if (_renderer == null) return;
        if (_block == null) _block = new MaterialPropertyBlock();
        _renderer.GetPropertyBlock(_block);
        _block.SetColor("_BaseColor", color);   // URP Lit
        _block.SetColor("_Color", color);       // fallback for built-in shaders
        _renderer.SetPropertyBlock(_block);
    }
}
