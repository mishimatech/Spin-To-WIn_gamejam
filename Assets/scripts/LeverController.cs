using System.Collections;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.InputSystem;

public class LeverController : MonoBehaviour
{
    public UnityEvent onLeverPull;

    [Header("Interaction")]
    public Transform leverArm;
    public Camera interactionCamera;

    [Header("Camera Spin Focus")]
    public RestrictedCameraLook cameraLook;
    public float spinFocusDuration = 3.5f;

    [Header("Animation")]
    [Tooltip("Positive pulls towards the camera; use negative (-35) if it pushes away.")]
    public float pullAngle = 35f;
    public float pullDownTime = 0.12f;
    public float returnTime = 0.35f;

    bool _pulling;
    Quaternion _restWorldRotation;

    void Awake()
    {
        if (interactionCamera == null) interactionCamera = Camera.main;

        if (cameraLook == null && interactionCamera != null)
            cameraLook = interactionCamera.GetComponent<RestrictedCameraLook>();
        if (cameraLook == null)
            cameraLook = FindFirstObjectByType<RestrictedCameraLook>();

        if (leverArm == null)
        {
            Transform found = transform.Find("lever");
            if (found != null) leverArm = found;
        }
        if (leverArm != null) _restWorldRotation = leverArm.rotation;
    }

    void Update()
    {   if (PauseMenuManager.IsPaused) return; // ADD THIS LINE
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

        Vector2 screenPoint = Cursor.lockState == CursorLockMode.Locked
            ? new Vector2(Screen.width * 0.5f, Screen.height * 0.5f)
            : mouse.position.ReadValue();

        Ray ray = interactionCamera.ScreenPointToRay(screenPoint);
        if (!Physics.Raycast(ray, out RaycastHit hit, 100f)) return false;

        return hit.transform == leverArm || hit.transform.IsChildOf(leverArm);
    }

    IEnumerator PullLever()
    {
        _pulling = true;

        if (cameraLook != null)
        {
            cameraLook.FocusOnSlotMachine(spinFocusDuration);
        }

        // Hinge around the camera's horizontal (right) axis in world space so it always pulls towards the player
        Vector3 hingeAxis = interactionCamera != null
            ? Vector3.ProjectOnPlane(interactionCamera.transform.right, Vector3.up).normalized
            : transform.right;

        Quaternion pulledWorldRotation = Quaternion.AngleAxis(-pullAngle, hingeAxis) * _restWorldRotation;

        yield return RotateArm(pulledWorldRotation, pullDownTime);
        onLeverPull.Invoke();
        yield return RotateArm(_restWorldRotation, returnTime);

        _pulling = false;
    }

    IEnumerator RotateArm(Quaternion targetWorldRotation, float duration)
    {
        if (leverArm == null)
        {
            yield return new WaitForSeconds(duration);
            yield break;
        }

        Quaternion start = leverArm.rotation;
        float t = 0f;
        while (t < duration)
        {
            t += Time.deltaTime;
            leverArm.rotation = Quaternion.Slerp(start, targetWorldRotation, Mathf.Clamp01(t / duration));
            yield return null;
        }
        leverArm.rotation = targetWorldRotation;
    }
}