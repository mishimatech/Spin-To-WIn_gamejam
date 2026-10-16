using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;

public class RestrictedCameraLook : MonoBehaviour
{
    [Header("Wake-Up Intro Settings")]
    public bool playWakeUpIntro = true;
    public float initialClosedDelay = 0.8f;
    public float wakeUpDuration = 4.0f;
    public float startLookUpAngle = 55.0f;
    public float groggyHeadSway = 2.5f;

    [Header("Turn to Boombox Settings")]
    public BoomboxMonologue boomboxScript;
    public Vector3 boomboxPosition = new Vector3(-8.69499969f, 1.34599996f, -0.79400003f);
    public float pauseBeforeLookingRight = 0.5f;
    public float turnToBoomboxDuration = 1.2f;
    public float stareAtBoomboxDuration = 3.5f;

    [Header("Slot Machine Spin Focus Settings")]
    public Transform slotMachineTarget;
    public Vector3 slotTargetOffset = Vector3.zero;
    public float spinPanSpeed = 6.5f;
    public float defaultHoldSpinDuration = 3.2f;
    public float spinZoomFOVOffset = -8.0f;
    public float spinTensionShake = 0.25f;

    [Header("Restricted Look Settings")]
    public float sensitivity = 2.0f;
    public float smoothness = 10.0f;
    public float maxLeftRightAngle = 35.0f;
    public float maxUpDownAngle = 12.0f;
    public float subtleHeadShift = 0.04f;
    public bool lockCursor = true;

    private enum IntroStage { WakingUp, TurningToBoombox, Complete }
    private IntroStage currentStage = IntroStage.WakingUp;

    private float targetYaw = 0.0f;
    private float targetPitch = 0.0f;
    private float currentYaw = 0.0f;
    private float currentPitch = 0.0f;

    private Quaternion initialRotation;
    private Vector3 initialPosition;
    private Camera cam;
    private float baseFOV = 60.0f;

    private float stageTimer = 0.0f;
    private float eyelidOpenAmount = 0.0f;
    private bool monologueTriggered = false;
    private Texture2D blackTexture;

    private bool isFocusingOnSpin = false;
    private Coroutine spinFocusCoroutine;

    void Start()
    {
        initialRotation = transform.localRotation;
        initialPosition = transform.localPosition;

        cam = GetComponent<Camera>();
        if (cam != null) baseFOV = cam.fieldOfView;

        if (boomboxScript == null)
        {
            boomboxScript = FindFirstObjectByType<BoomboxMonologue>();
        }

        if (lockCursor)
        {
            LockCursor(true);
        }

        if (playWakeUpIntro)
        {
            currentStage = IntroStage.WakingUp;
            eyelidOpenAmount = 0.0f;

            blackTexture = new Texture2D(1, 1);
            blackTexture.SetPixel(0, 0, Color.black);
            blackTexture.Apply();

            transform.localRotation = initialRotation * Quaternion.Euler(-startLookUpAngle, 0.0f, 0.0f);
        }
        else
        {
            currentStage = IntroStage.Complete;
            if (boomboxScript != null) boomboxScript.StartMonologue();
        }
    }

    void Update()
    {
        HandleCursorLockInput();

        if (currentStage == IntroStage.WakingUp)
        {
            UpdateWakeUpIntro();
        }
        else if (currentStage == IntroStage.TurningToBoombox)
        {
            UpdateTurnToBoombox();
        }
        else if (!isFocusingOnSpin)
        {
            UpdateRestrictedMouseLook();
        }
    }

    public void FocusOnSlotMachine(float customHoldDuration = -1.0f)
    {
        currentStage = IntroStage.Complete;
        float holdTime = customHoldDuration > 0.0f ? customHoldDuration : defaultHoldSpinDuration;

        if (spinFocusCoroutine != null)
            StopCoroutine(spinFocusCoroutine);

        spinFocusCoroutine = StartCoroutine(SpinFocusRoutine(holdTime));
    }

    public void ReleaseSlotMachineFocus()
    {
        if (spinFocusCoroutine != null)
            StopCoroutine(spinFocusCoroutine);

        StartCoroutine(ReturnFromSpinRoutine());
    }

    private IEnumerator SpinFocusRoutine(float holdDuration)
    {
        isFocusingOnSpin = true;

        Quaternion targetRot = initialRotation;
        if (slotMachineTarget != null)
        {
            Vector3 dir = (slotMachineTarget.position + slotTargetOffset) - transform.position;
            if (dir.sqrMagnitude > 0.001f)
            {
                targetRot = Quaternion.LookRotation(dir);
            }
        }

        float elapsed = 0.0f;
        while (elapsed < holdDuration)
        {
            elapsed += Time.deltaTime;

            float shakeX = (Mathf.PerlinNoise(Time.time * 28.0f, 10.0f) - 0.5f) * 2.0f * spinTensionShake;
            float shakeY = (Mathf.PerlinNoise(20.0f, Time.time * 28.0f) - 0.5f) * 2.0f * spinTensionShake;
            Quaternion shakeOffset = Quaternion.Euler(shakeX, shakeY, 0.0f);

            if (slotMachineTarget != null)
                transform.rotation = Quaternion.Slerp(transform.rotation, targetRot * shakeOffset, Time.deltaTime * spinPanSpeed);
            else
                transform.localRotation = Quaternion.Slerp(transform.localRotation, initialRotation * shakeOffset, Time.deltaTime * spinPanSpeed);

            transform.localPosition = Vector3.Lerp(transform.localPosition, initialPosition, Time.deltaTime * spinPanSpeed);

            if (cam != null)
            {
                cam.fieldOfView = Mathf.Lerp(cam.fieldOfView, baseFOV + spinZoomFOVOffset, Time.deltaTime * spinPanSpeed);
            }

            yield return null;
        }

        yield return StartCoroutine(ReturnFromSpinRoutine());
    }

    private IEnumerator ReturnFromSpinRoutine()
    {
        float t = 0.0f;
        float startFOV = cam != null ? cam.fieldOfView : baseFOV;

        while (t < 0.25f)
        {
            t += Time.deltaTime;
            if (cam != null)
                cam.fieldOfView = Mathf.Lerp(startFOV, baseFOV, t / 0.25f);
            yield return null;
        }

        if (cam != null) cam.fieldOfView = baseFOV;

        Quaternion relativeRot = Quaternion.Inverse(initialRotation) * transform.localRotation;
        Vector3 euler = relativeRot.eulerAngles;
        currentYaw = targetYaw = Mathf.Clamp(NormalizeAngle(euler.y), -maxLeftRightAngle, maxLeftRightAngle);
        currentPitch = targetPitch = Mathf.Clamp(NormalizeAngle(euler.x), -maxUpDownAngle, maxUpDownAngle);

        isFocusingOnSpin = false;
        spinFocusCoroutine = null;
    }

    private void UpdateWakeUpIntro()
    {
        stageTimer += Time.deltaTime;

        if (stageTimer < initialClosedDelay)
        {
            eyelidOpenAmount = 0.0f;
            return;
        }

        float progress = (stageTimer - initialClosedDelay) / wakeUpDuration;

        if (progress >= 1.0f)
        {
            eyelidOpenAmount = 1.0f;
            transform.localRotation = initialRotation;
            transform.localPosition = initialPosition;
            stageTimer = 0.0f;
            currentStage = IntroStage.TurningToBoombox;
            return;
        }

        float smoothPan = Mathf.SmoothStep(0.0f, 1.0f, progress);
        float currentLookUpPitch = Mathf.Lerp(-startLookUpAngle, 0.0f, smoothPan);
        float sway = Mathf.Sin(progress * Mathf.PI * 2.0f) * groggyHeadSway * (1.0f - smoothPan);
        transform.localRotation = initialRotation * Quaternion.Euler(currentLookUpPitch, sway, sway * 0.5f);

        if (progress < 0.3f)
            eyelidOpenAmount = Mathf.SmoothStep(0.0f, 0.35f, progress / 0.3f);
        else if (progress < 0.45f)
            eyelidOpenAmount = Mathf.SmoothStep(0.35f, 0.05f, (progress - 0.3f) / 0.15f);
        else
            eyelidOpenAmount = Mathf.SmoothStep(0.05f, 1.0f, (progress - 0.45f) / 0.55f);
    }

    private void UpdateTurnToBoombox()
    {
        stageTimer += Time.deltaTime;

        if (stageTimer < pauseBeforeLookingRight)
            return;

        if (!monologueTriggered)
        {
            monologueTriggered = true;
            if (boomboxScript != null)
            {
                boomboxScript.StartMonologue();
            }
        }

        float turnProgress = Mathf.Clamp01((stageTimer - pauseBeforeLookingRight) / turnToBoomboxDuration);
        float smoothTurn = Mathf.SmoothStep(0.0f, 1.0f, turnProgress);

        Vector3 dirToBoombox = (boomboxPosition + new Vector3(0f, 0.25f, 0f)) - transform.position;
        Quaternion boomboxLookRotation = Quaternion.LookRotation(dirToBoombox);

        transform.rotation = Quaternion.Slerp(initialRotation, boomboxLookRotation, smoothTurn);

        float totalTurnPhaseTime = pauseBeforeLookingRight + turnToBoomboxDuration + stareAtBoomboxDuration;
        if (stageTimer >= totalTurnPhaseTime)
        {
            Quaternion relativeRot = Quaternion.Inverse(initialRotation) * transform.localRotation;
            Vector3 euler = relativeRot.eulerAngles;
            currentYaw = targetYaw = Mathf.Clamp(NormalizeAngle(euler.y), -maxLeftRightAngle, maxLeftRightAngle);
            currentPitch = targetPitch = Mathf.Clamp(NormalizeAngle(euler.x), -maxUpDownAngle, maxUpDownAngle);

            currentStage = IntroStage.Complete;
        }
    }

    private void UpdateRestrictedMouseLook()
    {
        if (Mouse.current == null)
            return;

        if (Cursor.lockState != CursorLockMode.Locked && lockCursor)
            return;

        Vector2 mouseDelta = Mouse.current.delta.ReadValue();
        float mouseX = mouseDelta.x * 0.1f * sensitivity;
        float mouseY = mouseDelta.y * 0.1f * sensitivity;

        targetYaw += mouseX;
        targetPitch -= mouseY;

        targetYaw = Mathf.Clamp(targetYaw, -maxLeftRightAngle, maxLeftRightAngle);
        targetPitch = Mathf.Clamp(targetPitch, -maxUpDownAngle, maxUpDownAngle);

        currentYaw = Mathf.Lerp(currentYaw, targetYaw, Time.deltaTime * smoothness);
        currentPitch = Mathf.Lerp(currentPitch, targetPitch, Time.deltaTime * smoothness);

        Quaternion lookOffset = Quaternion.Euler(currentPitch, currentYaw, 0.0f);
        transform.localRotation = initialRotation * lookOffset;

        if (subtleHeadShift > 0.0f)
        {
            float shiftX = (currentYaw / maxLeftRightAngle) * subtleHeadShift;
            float shiftY = -(currentPitch / maxUpDownAngle) * (subtleHeadShift * 0.5f);
            transform.localPosition = initialPosition + new Vector3(shiftX, shiftY, 0.0f);
        }
    }

    private float NormalizeAngle(float angle)
    {
        while (angle > 180.0f) angle -= 360.0f;
        while (angle < -180.0f) angle += 360.0f;
        return angle;
    }

    private void HandleCursorLockInput()
    {
        if (Keyboard.current == null || Mouse.current == null)
            return;

        if (Keyboard.current.escapeKey.wasPressedThisFrame)
            LockCursor(false);
    }

    private void LockCursor(bool isLocked)
    {
        Cursor.lockState = isLocked ? CursorLockMode.Locked : CursorLockMode.None;
        Cursor.visible = !isLocked;
    }

    void OnGUI()
    {
        if (currentStage != IntroStage.WakingUp || blackTexture == null)
            return;

        float closedRatio = 1.0f - eyelidOpenAmount;
        float eyelidHeight = (Screen.height * 0.52f) * closedRatio;

        GUI.DrawTexture(new Rect(0, 0, Screen.width, eyelidHeight), blackTexture);
        GUI.DrawTexture(new Rect(0, Screen.height - eyelidHeight, Screen.width, eyelidHeight), blackTexture);

        Color prevColor = GUI.color;
        GUI.color = new Color(0f, 0f, 0f, closedRatio * 0.75f);
        GUI.DrawTexture(new Rect(0, 0, Screen.width, Screen.height), blackTexture);
        GUI.color = prevColor;
    }
}