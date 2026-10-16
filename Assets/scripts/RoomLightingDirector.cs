using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class RoomLightingDirector : MonoBehaviour
{
    [Header("The 6 Lights Setup (Drag GameObjects Here, or Leave Empty to Auto-Find)")]
    [Tooltip("Drag the light GameObject near the boombox here. If left empty, auto-picks the closest light to the boombox!")]
    public GameObject boomboxLightObject;

    [Tooltip("Drag the other 5 light GameObjects here. If left empty, auto-finds all other lights in the room!")]
    public GameObject[] otherRoomLightObjects;

    [Header("UI Hiding Settings (Hidden Until Lights Turn On)")]
    [Tooltip("Automatically hides all screen UI Canvases, GameHUD, and DebugPanel until the lights slam on")]
    public bool hideAllUIUntilLightsOn = true;
    public float uiFadeInDuration = 0.35f;
    [Tooltip("Optional: Drag specific UI GameObjects here if you want to manually force-hide them too")]
    public GameObject[] manualUIObjectsToHide;

    [Header("Intense Post-Monologue Sequence")]
    public bool blackoutBoomboxLightFirst = true;
    public float blackoutSuspensePause = 0.45f;
    public float delayBetweenEachLight = 0.22f;
    public float surgeIntensityMultiplier = 2.4f;
    public float surgeSettleDuration = 0.18f;
    public bool keepBoomboxLightOnAtEnd = true;

    [Header("Camera Recoil & Look Back")]
    public RestrictedCameraLook playerCamera;

    [Header("Audio (Auto-generates heavy breaker clunk if empty)")]
    public AudioClip breakerSlamSound;
    public AudioClip electricBuzzSound;
    [Range(0.1f, 1.0f)] public float volume = 0.85f;

    private Light _boomboxLight;
    private float _boomboxLightBaseIntensity = 1.2f;
    private FlickeringSpotlight _boomboxFlicker;

    private readonly List<Light> _otherLights = new List<Light>();
    private readonly List<float> _defaultIntensities = new List<float>();
    private readonly List<FlickeringSpotlight> _flickerScripts = new List<FlickeringSpotlight>();

    // UI hiding state
    private readonly List<CanvasGroup> _hiddenCanvasGroups = new List<CanvasGroup>();
    private readonly List<GameObject> _hiddenManualObjects = new List<GameObject>();
    private readonly List<MonoBehaviour> _suppressedScripts = new List<MonoBehaviour>();
    private bool _lightsHaveTurnedOn = false;

    private AudioSource _audioSource;
    private bool _sequenceTriggered = false;

    void Awake()
    {
        _audioSource = GetComponent<AudioSource>();
        if (_audioSource == null)
            _audioSource = gameObject.AddComponent<AudioSource>();

        _audioSource.playOnAwake = false;
        _audioSource.spatialBlend = 0.0f;

        if (breakerSlamSound == null)
        {
            breakerSlamSound = CreateProceduralBreakerSlam();
        }

        if (playerCamera == null)
        {
            playerCamera = FindFirstObjectByType<RestrictedCameraLook>();
        }

        SetupLights();

        if (hideAllUIUntilLightsOn)
        {
            HideAllActiveUI();
        }
    }

    void Start()
    {
        if (hideAllUIUntilLightsOn && !_lightsHaveTurnedOn)
        {
            HideAllActiveUI();
        }
    }

    void LateUpdate()
    {
        if (hideAllUIUntilLightsOn && !_lightsHaveTurnedOn)
        {
            HideAllActiveUI();
        }
    }

    private void HideAllActiveUI()
    {
        Canvas[] allCanvases = FindObjectsByType<Canvas>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);
        foreach (Canvas c in allCanvases)
        {
            if (c == null) continue;
            if (c.renderMode == RenderMode.WorldSpace) continue;

            string objName = c.gameObject.name.ToLowerInvariant();
            if (objName.Contains("splash")) continue;

            CanvasGroup cg = c.GetComponent<CanvasGroup>();
            if (cg == null)
                cg = c.gameObject.AddComponent<CanvasGroup>();

            if (!_hiddenCanvasGroups.Contains(cg))
            {
                _hiddenCanvasGroups.Add(cg);
            }

            cg.alpha = 0.0f;
            cg.interactable = false;
            cg.blocksRaycasts = false;
        }

        if (manualUIObjectsToHide != null)
        {
            foreach (GameObject uiObj in manualUIObjectsToHide)
            {
                if (uiObj != null && uiObj.activeSelf)
                {
                    if (!_hiddenManualObjects.Contains(uiObj))
                        _hiddenManualObjects.Add(uiObj);

                    uiObj.SetActive(false);
                }
            }
        }

        MonoBehaviour[] allScripts = FindObjectsByType<MonoBehaviour>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);
        foreach (MonoBehaviour mb in allScripts)
        {
            if (mb == null || !mb.enabled) continue;
            string typeName = mb.GetType().Name;
            if (typeName == "DebugPanel" || typeName == "GameHUD")
            {
                if (!_suppressedScripts.Contains(mb))
                {
                    _suppressedScripts.Add(mb);
                }
                mb.enabled = false;
            }
        }
    }

    private IEnumerator RevealAllUIRoutine()
    {
        _lightsHaveTurnedOn = true;

        foreach (MonoBehaviour mb in _suppressedScripts)
        {
            if (mb != null) mb.enabled = true;
        }

        foreach (GameObject uiObj in _hiddenManualObjects)
        {
            if (uiObj != null) uiObj.SetActive(true);
        }

        float timer = 0.0f;
        while (timer < uiFadeInDuration)
        {
            timer += Time.deltaTime;
            float alpha = Mathf.Clamp01(timer / uiFadeInDuration);

            foreach (CanvasGroup cg in _hiddenCanvasGroups)
            {
                if (cg != null) cg.alpha = alpha;
            }
            yield return null;
        }

        foreach (CanvasGroup cg in _hiddenCanvasGroups)
        {
            if (cg != null)
            {
                cg.alpha = 1.0f;
                cg.interactable = true;
                cg.blocksRaycasts = true;
            }
        }
    }

    private void SetupLights()
    {
        _otherLights.Clear();
        _defaultIntensities.Clear();
        _flickerScripts.Clear();

        if (boomboxLightObject != null)
        {
            _boomboxLight = boomboxLightObject.GetComponentInChildren<Light>(true);
        }

        Light[] allSceneLights = FindObjectsByType<Light>(FindObjectsInactive.Include, FindObjectsSortMode.None);

        if (_boomboxLight == null && allSceneLights.Length > 0)
        {
            Vector3 boomboxPos = new Vector3(-8.69499969f, 1.34599996f, -0.79400003f);
            float closestDist = float.MaxValue;

            foreach (Light l in allSceneLights)
            {
                float d = Vector3.Distance(l.transform.position, boomboxPos);
                if (d < closestDist)
                {
                    closestDist = d;
                    _boomboxLight = l;
                }
            }
            if (_boomboxLight != null)
                boomboxLightObject = _boomboxLight.gameObject;
        }

        if (_boomboxLight != null)
        {
            _boomboxLightBaseIntensity = _boomboxLight.intensity > 0.01f ? _boomboxLight.intensity : 1.2f;
            _boomboxFlicker = _boomboxLight.GetComponentInParent<FlickeringSpotlight>();
            if (_boomboxFlicker == null)
                _boomboxFlicker = _boomboxLight.GetComponentInChildren<FlickeringSpotlight>(true);

            _boomboxLight.gameObject.SetActive(true);
            _boomboxLight.enabled = true;
            if (_boomboxFlicker != null) _boomboxFlicker.enabled = true;
        }

        if (otherRoomLightObjects != null && otherRoomLightObjects.Length > 0)
        {
            foreach (GameObject obj in otherRoomLightObjects)
            {
                if (obj == null) continue;
                Light[] found = obj.GetComponentsInChildren<Light>(true);
                foreach (Light l in found)
                {
                    if (l != null && l != _boomboxLight && !_otherLights.Contains(l))
                    {
                        RegisterOtherLight(l);
                    }
                }
            }
        }
        else
        {
            foreach (Light l in allSceneLights)
            {
                if (l != null && l != _boomboxLight && !_otherLights.Contains(l))
                {
                    RegisterOtherLight(l);
                }
            }
        }
    }

    private void RegisterOtherLight(Light l)
    {
        _otherLights.Add(l);
        _defaultIntensities.Add(l.intensity > 0.01f ? l.intensity : 1.2f);

        FlickeringSpotlight flicker = l.GetComponent<FlickeringSpotlight>();
        if (flicker == null) flicker = l.GetComponentInParent<FlickeringSpotlight>();
        _flickerScripts.Add(flicker);

        if (flicker != null) flicker.enabled = false;
        l.enabled = false;
    }

    public void TriggerPostMonologueLights()
    {
        if (_sequenceTriggered) return;
        _sequenceTriggered = true;

        StartCoroutine(IntenseLightActivationRoutine());
    }

    private IEnumerator IntenseLightActivationRoutine()
    {
        if (blackoutBoomboxLightFirst && _boomboxLight != null)
        {
            if (_boomboxFlicker != null) _boomboxFlicker.enabled = false;
            _boomboxLight.enabled = false;

            if (breakerSlamSound != null)
            {
                _audioSource.pitch = 0.75f;
                _audioSource.PlayOneShot(breakerSlamSound, volume * 0.7f);
            }

            yield return new WaitForSeconds(blackoutSuspensePause);
        }

        if (playerCamera != null)
        {
            playerCamera.FocusOnSlotMachine(1.8f);
        }

        for (int i = 0; i < _otherLights.Count; i++)
        {
            Light l = _otherLights[i];
            if (l == null) continue;

            if (breakerSlamSound != null)
            {
                _audioSource.pitch = Random.Range(0.88f, 1.08f) + (i * 0.03f);
                _audioSource.PlayOneShot(breakerSlamSound, volume);
            }

            StartCoroutine(SurgeSingleLight(i));

            if (hideAllUIUntilLightsOn && !_lightsHaveTurnedOn)
            {
                StartCoroutine(RevealAllUIRoutine());
            }

            if (delayBetweenEachLight > 0.0f)
            {
                yield return new WaitForSeconds(delayBetweenEachLight);
            }
        }

        if (hideAllUIUntilLightsOn && !_lightsHaveTurnedOn)
        {
            StartCoroutine(RevealAllUIRoutine());
        }

        if (keepBoomboxLightOnAtEnd && _boomboxLight != null && !_boomboxLight.enabled)
        {
            _boomboxLight.enabled = true;
            _boomboxLight.intensity = _boomboxLightBaseIntensity;
            if (_boomboxFlicker != null) _boomboxFlicker.enabled = true;
        }

        if (electricBuzzSound != null)
        {
            _audioSource.pitch = 1.0f;
            _audioSource.PlayOneShot(electricBuzzSound, volume * 0.5f);
        }
    }

    private IEnumerator SurgeSingleLight(int index)
    {
        Light l = _otherLights[index];
        float baseIntensity = _defaultIntensities[index];

        l.gameObject.SetActive(true);
        l.enabled = true;
        l.intensity = baseIntensity * surgeIntensityMultiplier;

        yield return new WaitForSeconds(0.035f);
        l.enabled = false;
        yield return new WaitForSeconds(0.025f);
        l.enabled = true;

        float timer = 0.0f;
        while (timer < surgeSettleDuration)
        {
            timer += Time.deltaTime;
            l.intensity = Mathf.Lerp(baseIntensity * surgeIntensityMultiplier, baseIntensity, timer / surgeSettleDuration);
            yield return null;
        }

        l.intensity = baseIntensity;

        if (_flickerScripts[index] != null)
        {
            _flickerScripts[index].enabled = true;
        }
    }

    private AudioClip CreateProceduralBreakerSlam()
    {
        int sampleRate = 44100;
        int sampleCount = (int)(sampleRate * 0.14f);
        float[] samples = new float[sampleCount];

        for (int i = 0; i < sampleCount; i++)
        {
            float t = (float)i / sampleCount;
            float thudEnv = Mathf.Pow(1.0f - t, 3.0f);
            float lowThud = Mathf.Sin(2.0f * Mathf.PI * Mathf.Lerp(140.0f, 38.0f, t) * ((float)i / sampleRate));
            float metallicSnap = (i < sampleRate * 0.025f) ? Random.Range(-1.0f, 1.0f) * (1.0f - (i / (sampleRate * 0.025f))) : 0.0f;

            samples[i] = Mathf.Clamp((lowThud * 0.75f + metallicSnap * 0.85f) * thudEnv, -1.0f, 1.0f);
        }

        AudioClip clip = AudioClip.Create("ProceduralBreakerSlam", sampleCount, 1, sampleRate, false);
        clip.SetData(samples, 0);
        return clip;
    }
}