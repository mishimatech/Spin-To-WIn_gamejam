using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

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

    [Header("Post-Monologue Cinematic Sequence")]
    [Tooltip("Drag the other slot machines here to look at them before the lights turn on")]
    public Transform[] sideSlotMachines;
    [Tooltip("Drag your scene's Global Volume here to control Blur and Vignette")]
    public Volume postProcessingVolume;
    public float maxBlurFocusDistance = 0.1f;
    public float maxVignetteIntensity = 0.65f;
    public RoomLightingDirector lightingDirector; // Links back to the lights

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

    private enum IntroStage { WakingUp, TurningToBoombox, CinematicReveal, Complete }
    private IntroStage currentStage = IntroStage.WakingUp;

    private float targetYaw = 0.0f, targetPitch = 0.0f;
    private float currentYaw = 0.0f, currentPitch = 0.0f;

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

    // URP Post Processing overrides
    private DepthOfField dof;
    private Vignette vignette;

    public bool IsReadyForLights { get; private set; } = false;

    void Start()
    {
        initialRotation = transform.localRotation;
        initialPosition = transform.localPosition;
        cam = GetComponent<Camera>();
        if (cam != null) baseFOV = cam.fieldOfView;

        if (boomboxScript == null) boomboxScript = FindFirstObjectByType<BoomboxMonologue>();
        if (lightingDirector == null) lightingDirector = FindFirstObjectByType<RoomLightingDirector>();
        if (lockCursor) LockCursor(true);

        if (postProcessingVolume != null && postProcessingVolume.profile != null)
        {
            postProcessingVolume.profile.TryGet(out dof);
            postProcessingVolume.profile.TryGet(out vignette);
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
    {   if (PauseMenuManager.IsPaused) return; // ADD THIS LINE
        HandleCursorLockInput();

        if (currentStage == IntroStage.WakingUp) UpdateWakeUpIntro();
        else if (currentStage == IntroStage.TurningToBoombox) UpdateTurnToBoombox();
        else if (currentStage == IntroStage.Complete && !isFocusingOnSpin) UpdateRestrictedMouseLook();
    }

    public void StartCinematicReveal()
    {
        currentStage = IntroStage.CinematicReveal;
        StartCoroutine(CinematicRevealRoutine());
    }

    private IEnumerator CinematicRevealRoutine()
    {
        IsReadyForLights = false;

        // 1. Instant heavy blur and vignette, squinting eyelids
        if (dof != null) { dof.active = true; dof.focusDistance.value = maxBlurFocusDistance; }
        if (vignette != null) { vignette.active = true; vignette.intensity.value = maxVignetteIntensity; }
        eyelidOpenAmount = 0.75f;

        yield return new WaitForSeconds(0.8f);

        // 2. Groggily pan to side slot machines and turn on their specific lights AS we look
        if (sideSlotMachines != null && sideSlotMachines.Length > 0)
        {
            foreach (Transform sideMachine in sideSlotMachines)
            {
                if (sideMachine == null) continue;

                Vector3 dir = sideMachine.position - transform.position;
                Quaternion targetRot = Quaternion.LookRotation(dir);

                float t = 0;
                bool hasTurnedOnLight = false;

                while (t < 1.0f)
                {
                    t += Time.deltaTime * 1.5f;
                    transform.rotation = Quaternion.Slerp(transform.rotation, targetRot, Time.deltaTime * 3f);
                    eyelidOpenAmount = Mathf.Lerp(0.75f, 0.9f, Mathf.Sin(t * Mathf.PI));

                    // As the pan reaches 60% completion, slam this machine's light on!
                    if (t > 0.6f && !hasTurnedOnLight)
                    {
                        hasTurnedOnLight = true;
                        if (lightingDirector != null) lightingDirector.SurgeLightNear(sideMachine.position);
                    }

                    yield return null;
                }
                eyelidOpenAmount = 0.75f;
                yield return new WaitForSeconds(0.2f); // Brief pause to see the lit machine
            }
        }

        // 3. Pan towards the center/ceiling and surge whatever lights are left
        Vector3 averageLightPos = transform.position + transform.forward * 5f + Vector3.up * 3f;
        Quaternion lightLookRot = Quaternion.LookRotation(averageLightPos - transform.position);
        float panT = 0;
        bool hasSurgedRemaining = false;

        while (panT < 1.0f)
        {
            panT += Time.deltaTime * 2.5f;
            transform.rotation = Quaternion.Slerp(transform.rotation, lightLookRot, panT);
            eyelidOpenAmount = Mathf.Lerp(0.75f, 0.95f, panT);

            // Halfway through panning up, slam all remaining lights
            if (panT > 0.5f && !hasSurgedRemaining)
            {
                hasSurgedRemaining = true;
                if (lightingDirector != null) lightingDirector.SurgeRemainingLights();
            }

            yield return null;
        }

        // 4. Camera shake while the remaining lights flicker on
        float shakeTimer = 1.0f;
        while (shakeTimer > 0)
        {
            shakeTimer -= Time.deltaTime;
            float shakeX = Random.Range(-1f, 1f) * spinTensionShake;
            float shakeY = Random.Range(-1f, 1f) * spinTensionShake;
            transform.rotation = Quaternion.Slerp(transform.rotation, lightLookRot * Quaternion.Euler(shakeX, shakeY, 0), Time.deltaTime * 10f);
            yield return null;
        }

        // 5. Snap to the Main Jackpot Machine & Clear Vision
        Quaternion finalRot = initialRotation;
        if (slotMachineTarget != null)
        {
            finalRot = Quaternion.LookRotation((slotMachineTarget.position + slotTargetOffset) - transform.position);
        }

        float clearTimer = 0f;
        while (clearTimer < 1.5f)
        {
            clearTimer += Time.deltaTime;
            float progress = clearTimer / 1.5f;

            transform.rotation = Quaternion.Slerp(transform.rotation, finalRot, progress);
            eyelidOpenAmount = Mathf.Lerp(eyelidOpenAmount, 1.0f, progress);

            if (dof != null) dof.focusDistance.value = Mathf.Lerp(maxBlurFocusDistance, 10.0f, progress);
            if (vignette != null) vignette.intensity.value = Mathf.Lerp(maxVignetteIntensity, 0.0f, progress);

            yield return null;
        }

        if (dof != null) dof.active = false;
        if (vignette != null) vignette.active = false;

        Quaternion relativeRot = Quaternion.Inverse(initialRotation) * transform.localRotation;
        Vector3 euler = relativeRot.eulerAngles;
        currentYaw = targetYaw = Mathf.Clamp(NormalizeAngle(euler.y), -maxLeftRightAngle, maxLeftRightAngle);
        currentPitch = targetPitch = Mathf.Clamp(NormalizeAngle(euler.x), -maxUpDownAngle, maxUpDownAngle);

        currentStage = IntroStage.Complete;
        GameState.Set(GameState.Phase.Idle);
        IsReadyForLights = true;
    }

    // --- Original methods remain unchanged below ---

    public void FocusOnSlotMachine(float customHoldDuration = -1.0f)
    {
        currentStage = IntroStage.Complete;
        float holdTime = customHoldDuration > 0.0f ? customHoldDuration : defaultHoldSpinDuration;
        if (spinFocusCoroutine != null) StopCoroutine(spinFocusCoroutine);
        spinFocusCoroutine = StartCoroutine(SpinFocusRoutine(holdTime));
    }

    public void ReleaseSlotMachineFocus()
    {
        if (spinFocusCoroutine != null) StopCoroutine(spinFocusCoroutine);
        StartCoroutine(ReturnFromSpinRoutine());
    }

    private IEnumerator SpinFocusRoutine(float holdDuration)
    {
        isFocusingOnSpin = true;
        Quaternion targetRot = initialRotation;
        if (slotMachineTarget != null) targetRot = Quaternion.LookRotation((slotMachineTarget.position + slotTargetOffset) - transform.position);

        float elapsed = 0.0f;
        while (elapsed < holdDuration)
        {
            elapsed += Time.deltaTime;
            float shakeX = (Mathf.PerlinNoise(Time.time * 28.0f, 10.0f) - 0.5f) * 2.0f * spinTensionShake;
            float shakeY = (Mathf.PerlinNoise(20.0f, Time.time * 28.0f) - 0.5f) * 2.0f * spinTensionShake;
            Quaternion shakeOffset = Quaternion.Euler(shakeX, shakeY, 0.0f);

            if (slotMachineTarget != null) transform.rotation = Quaternion.Slerp(transform.rotation, targetRot * shakeOffset, Time.deltaTime * spinPanSpeed);
            else transform.localRotation = Quaternion.Slerp(transform.localRotation, initialRotation * shakeOffset, Time.deltaTime * spinPanSpeed);

            transform.localPosition = Vector3.Lerp(transform.localPosition, initialPosition, Time.deltaTime * spinPanSpeed);
            if (cam != null) cam.fieldOfView = Mathf.Lerp(cam.fieldOfView, baseFOV + spinZoomFOVOffset, Time.deltaTime * spinPanSpeed);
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
            if (cam != null) cam.fieldOfView = Mathf.Lerp(startFOV, baseFOV, t / 0.25f);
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
        if (stageTimer < initialClosedDelay) { eyelidOpenAmount = 0.0f; return; }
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

        if (progress < 0.3f) eyelidOpenAmount = Mathf.SmoothStep(0.0f, 0.35f, progress / 0.3f);
        else if (progress < 0.45f) eyelidOpenAmount = Mathf.SmoothStep(0.35f, 0.05f, (progress - 0.3f) / 0.15f);
        else eyelidOpenAmount = Mathf.SmoothStep(0.05f, 1.0f, (progress - 0.45f) / 0.55f);
    }

    private void UpdateTurnToBoombox()
    {
        stageTimer += Time.deltaTime;
        if (stageTimer < pauseBeforeLookingRight) return;
        if (!monologueTriggered)
        {
            monologueTriggered = true;
            if (boomboxScript != null) boomboxScript.StartMonologue();
        }
        float turnProgress = Mathf.Clamp01((stageTimer - pauseBeforeLookingRight) / turnToBoomboxDuration);
        float smoothTurn = Mathf.SmoothStep(0.0f, 1.0f, turnProgress);
        Vector3 dirToBoombox = (boomboxPosition + new Vector3(0f, 0.25f, 0f)) - transform.position;
        transform.rotation = Quaternion.Slerp(initialRotation, Quaternion.LookRotation(dirToBoombox), smoothTurn);
    }

    private void UpdateRestrictedMouseLook()
    {
        if (Mouse.current == null) return;
        if (Cursor.lockState != CursorLockMode.Locked && lockCursor) return;

        Vector2 mouseDelta = Mouse.current.delta.ReadValue();
        targetYaw = Mathf.Clamp(targetYaw + mouseDelta.x * 0.1f * sensitivity, -maxLeftRightAngle, maxLeftRightAngle);
        targetPitch = Mathf.Clamp(targetPitch - mouseDelta.y * 0.1f * sensitivity, -maxUpDownAngle, maxUpDownAngle);
        currentYaw = Mathf.Lerp(currentYaw, targetYaw, Time.deltaTime * smoothness);
        currentPitch = Mathf.Lerp(currentPitch, targetPitch, Time.deltaTime * smoothness);
        transform.localRotation = initialRotation * Quaternion.Euler(currentPitch, currentYaw, 0.0f);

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
        if (Keyboard.current == null || Mouse.current == null) return;
        if (Keyboard.current.escapeKey.wasPressedThisFrame) LockCursor(false);
        else if (Mouse.current.leftButton.wasPressedThisFrame && lockCursor && GameState.Current != GameState.Phase.CardSelect) LockCursor(true);
    }

    private void LockCursor(bool isLocked)
    {
        Cursor.lockState = isLocked ? CursorLockMode.Locked : CursorLockMode.None;
        Cursor.visible = !isLocked;
    }

    void OnGUI()
    {
        if (currentStage == IntroStage.Complete || blackTexture == null) return;
        float closedRatio = 1.0f - eyelidOpenAmount;
        float eyelidHeight = (Screen.height * 0.52f) * closedRatio;
        GUI.DrawTexture(new Rect(0, 0, Screen.width, eyelidHeight), blackTexture);
        GUI.DrawTexture(new Rect(0, Screen.height - eyelidHeight, Screen.width, eyelidHeight), blackTexture);
        Color prevColor = GUI.color;
        GUI.color = new Color(0f, 0f, 0f, closedRatio * 0.85f);
        GUI.DrawTexture(new Rect(0, 0, Screen.width, Screen.height), blackTexture);
        GUI.color = prevColor;
    }
}