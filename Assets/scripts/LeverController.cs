using System.Collections;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.InputSystem;

/// <summary>
/// Reads the player's pull intent and animates the lever arm.
///
/// Three problems with the previous version:
///   1. Keyboard.current is null when no keyboard is bound (and briefly on
///      WebGL before focus), so Update threw a NullReferenceException every
///      frame and killed the rest of the component.
///   2. The `pulling` flag was assigned but never actually checked, so holding
///      Space queued a Pull every frame.
///   3. Keyboard only. There was no way to click the lever with the mouse.
/// </summary>
public class LeverController : MonoBehaviour
{
    public UnityEvent onLeverPull;

    [Header("Interaction")]
    [Tooltip("The lever arm mesh. Needs a Collider to be clickable - the scene repair tool adds one.")]
    public Transform leverArm;
    public Camera interactionCamera;

    [Header("Animation")]
    public float pullAngle = 35f;
    public float pullDownTime = 0.12f;
    public float returnTime = 0.35f;

    bool _pulling;
    Quaternion _restRotation;

    void Awake()
    {
        if (interactionCamera == null) interactionCamera = Camera.main;
        if (leverArm == null)
        {
            Transform found = transform.Find("lever");
            if (found != null) leverArm = found;
        }
        if (leverArm != null) _restRotation = leverArm.localRotation;
    }

    void Update()
    {
        if (_pulling || !GameState.AcceptsPull) return;

        if (SpacePressed() || LeverClicked())
            StartCoroutine(PullLever());
    }

    static bool SpacePressed()
    {
        Keyboard kb = Keyboard.current;
        return kb != null && kb.spaceKey.wasPressedThisFrame;
    }

    bool LeverClicked()
    {
        Mouse mouse = Mouse.current;
        if (mouse == null || !mouse.leftButton.wasPressedThisFrame) return false;
        if (interactionCamera == null || leverArm == null) return false;

        Ray ray = interactionCamera.ScreenPointToRay(mouse.position.ReadValue());
        if (!Physics.Raycast(ray, out RaycastHit hit, 100f)) return false;

        // Accept a hit on the lever itself or any of its children.
        return hit.transform == leverArm || hit.transform.IsChildOf(leverArm);
    }

    IEnumerator PullLever()
    {
        _pulling = true;

        yield return RotateArm(_restRotation * Quaternion.Euler(pullAngle, 0f, 0f), pullDownTime);
        onLeverPull.Invoke();
        yield return RotateArm(_restRotation, returnTime);

        _pulling = false;
    }

    IEnumerator RotateArm(Quaternion target, float duration)
    {
        if (leverArm == null)
        {
            yield return new WaitForSeconds(duration);
            yield break;
        }

        Quaternion start = leverArm.localRotation;
        float t = 0f;
        while (t < duration)
        {
            t += Time.deltaTime;
            leverArm.localRotation = Quaternion.Slerp(start, target, Mathf.Clamp01(t / duration));
            yield return null;
        }
        leverArm.localRotation = target;
    }
}
