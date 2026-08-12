using System.Collections;
using UnityEngine;

/// <summary>
/// The jackpot payoff, shown rather than implied.
///
/// Beat sheet:
///   1. SEVER   - blood bursts at the body, the part comes off, screen kicks
///   2. FLIGHT  - the part tumbles through the air to the machine, bleeding
///   3. INTAKE  - the machine swallows it, splatters, and shudders
///   4. CHEW    - the machine works, rattling, going quiet
///   5. EJECT   - a card fires out of the slot
///   6. done    - hands off to the card UI
///
/// Everything visual is a runtime primitive. No meshes, textures or particle
/// assets are required, so this can be dropped in and torn out wholesale when
/// the real art lands.
/// </summary>
public class SacrificeSequence : MonoBehaviour
{
    public static SacrificeSequence Instance { get; private set; }

    [Header("Anchors (created by the rig builder - drag to taste)")]
    [Tooltip("Where the body part comes off the player.")]
    public Transform severPoint;
    [Tooltip("The mouth of the machine that swallows the part.")]
    public Transform machineIntake;
    [Tooltip("Where the reward card fires out.")]
    public Transform cardEjectPoint;
    [Tooltip("Shaken during intake and chew. Usually the slot machine root.")]
    public Transform machineRoot;

    [Header("Materials")]
    public Material bloodMaterial;
    public Material fleshMaterial;
    public Material cardMaterial;

    [Header("Timing")]
    public float severHold = 0.35f;
    public float flightTime = 0.75f;
    public float intakeTime = 0.3f;
    public float chewTime = 0.9f;
    public float ejectTime = 0.6f;
    public float endPause = 0.25f;

    [Header("Feel")]
    public float arcHeight = 0.9f;
    public Vector3 bodyPartScale = new Vector3(0.12f, 0.2f, 0.12f);
    public int severBurstCount = 90;
    public int intakeBurstCount = 45;

    [Header("Audio (optional)")]
    public AudioClip sawSound;
    public AudioClip impactSound;
    public AudioClip chewSound;
    public AudioClip ejectSound;

    AudioSource _audio;
    Vector3 _machineHome;
    bool _machineHomeCached;

    void Awake()
    {
        Instance = this;
        _audio = GetComponent<AudioSource>();
        if (_audio == null) _audio = gameObject.AddComponent<AudioSource>();
        _audio.playOnAwake = false;

        CacheMachineHome();
    }

    void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    void CacheMachineHome()
    {
        if (_machineHomeCached || machineRoot == null) return;
        _machineHome = machineRoot.localPosition;
        _machineHomeCached = true;
    }

    /// <summary>Called by OrganSystem. Invokes <paramref name="onComplete"/> when the beat is over.</summary>
    public void Play(string organName, System.Action onComplete)
    {
        CacheMachineHome();
        StartCoroutine(Run(organName, onComplete));
    }

    IEnumerator Run(string organName, System.Action onComplete)
    {
        Debug.Log($"[Sacrifice] {organName} taken.");

        // ---- 1. SEVER -------------------------------------------------------
        Vector3 severPos = severPoint != null ? severPoint.position : transform.position;
        Vector3 towardMachine = machineIntake != null
            ? (machineIntake.position - severPos).normalized
            : Vector3.forward;

        Play(sawSound);
        if (ScreenShake.Instance != null) ScreenShake.Instance.Shake(0.35f, 0.25f);

        // Spray back toward the player as well as outward - reads as a cut, not a puff.
        BloodVFX.Burst(severPos, -towardMachine, bloodMaterial, severBurstCount, 5.5f, 0.07f, 1.6f);
        BloodVFX.Burst(severPos, Vector3.zero, bloodMaterial, severBurstCount / 2, 3f, 0.05f, 1.8f);

        GameObject part = CreateBodyPart(severPos);
        ParticleSystem trail = BloodVFX.Trail(part.transform, bloodMaterial);

        yield return new WaitForSeconds(severHold);

        // ---- 2. FLIGHT ------------------------------------------------------
        Vector3 target = machineIntake != null ? machineIntake.position : severPos + Vector3.forward;
        Vector3 spin = new Vector3(Random.Range(240f, 540f), Random.Range(180f, 420f), Random.Range(120f, 300f));

        float t = 0f;
        while (t < flightTime)
        {
            t += Time.deltaTime;
            float p = Mathf.Clamp01(t / flightTime);

            // Straight line plus a parabolic lift, so it lobs rather than slides.
            Vector3 pos = Vector3.Lerp(severPos, target, p);
            pos.y += arcHeight * 4f * p * (1f - p);
            part.transform.position = pos;
            part.transform.Rotate(spin * Time.deltaTime, Space.Self);

            yield return null;
        }
        part.transform.position = target;

        // ---- 3. INTAKE ------------------------------------------------------
        Play(impactSound);
        BloodVFX.Burst(target, Vector3.up, bloodMaterial, intakeBurstCount, 3.5f, 0.05f, 1.2f);
        if (ScreenShake.Instance != null) ScreenShake.Instance.Shake(0.25f, 0.18f);

        if (trail != null)
        {
            ParticleSystem.EmissionModule em = trail.emission;
            em.enabled = false;
        }

        // The part is drawn into the slot: shrinks and sinks as it goes in.
        Vector3 startScale = part.transform.localScale;
        Vector3 sink = target - Vector3.up * 0.12f;
        t = 0f;
        while (t < intakeTime)
        {
            t += Time.deltaTime;
            float p = Mathf.Clamp01(t / intakeTime);
            part.transform.localScale = Vector3.Lerp(startScale, Vector3.zero, p);
            part.transform.position = Vector3.Lerp(target, sink, p);
            yield return null;
        }
        Destroy(part);

        // ---- 4. CHEW --------------------------------------------------------
        Play(chewSound);
        yield return ShakeMachine(chewTime, 0.035f);

        // ---- 5. EJECT -------------------------------------------------------
        Play(ejectSound);
        yield return EjectCard();

        yield return new WaitForSeconds(endPause);
        onComplete?.Invoke();
    }

    GameObject CreateBodyPart(Vector3 position)
    {
        GameObject part = GameObject.CreatePrimitive(PrimitiveType.Capsule);
        part.name = "SeveredPart (placeholder)";

        // Placeholder geometry must never interact with the lever raycast.
        Collider col = part.GetComponent<Collider>();
        if (col != null) Destroy(col);

        part.transform.position = position;
        part.transform.localScale = bodyPartScale;
        part.transform.rotation = Random.rotation;

        Renderer r = part.GetComponent<Renderer>();
        if (fleshMaterial != null) r.sharedMaterial = fleshMaterial;
        r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

        return part;
    }

    IEnumerator ShakeMachine(float duration, float magnitude)
    {
        if (machineRoot == null)
        {
            yield return new WaitForSeconds(duration);
            yield break;
        }

        float t = 0f;
        while (t < duration)
        {
            t += Time.deltaTime;
            // Rattles hard then settles, so the machine reads as finishing.
            float falloff = 1f - Mathf.Clamp01(t / duration);
            machineRoot.localPosition = _machineHome + new Vector3(
                Random.Range(-1f, 1f) * magnitude * falloff,
                Random.Range(-1f, 1f) * magnitude * falloff,
                Random.Range(-1f, 1f) * magnitude * falloff);
            yield return null;
        }
        machineRoot.localPosition = _machineHome;
    }

    IEnumerator EjectCard()
    {
        if (cardEjectPoint == null)
        {
            yield return new WaitForSeconds(ejectTime);
            yield break;
        }

        GameObject card = GameObject.CreatePrimitive(PrimitiveType.Cube);
        card.name = "EjectedCard (placeholder)";

        Collider col = card.GetComponent<Collider>();
        if (col != null) Destroy(col);

        card.transform.position = cardEjectPoint.position;
        card.transform.rotation = cardEjectPoint.rotation;
        card.transform.localScale = new Vector3(0.14f, 0.2f, 0.008f);

        Renderer r = card.GetComponent<Renderer>();
        if (cardMaterial != null) r.sharedMaterial = cardMaterial;
        r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

        Vector3 from = cardEjectPoint.position;
        Vector3 to = from + cardEjectPoint.forward * 0.45f + Vector3.up * 0.28f;

        float t = 0f;
        while (t < ejectTime)
        {
            t += Time.deltaTime;
            float p = Mathf.Clamp01(t / ejectTime);
            float eased = 1f - Mathf.Pow(1f - p, 3f);

            card.transform.position = Vector3.Lerp(from, to, eased);
            card.transform.Rotate(0f, 540f * Time.deltaTime, 0f, Space.Self);

            // Fade the placeholder out as the real card UI takes over.
            if (p > 0.65f)
            {
                float shrink = 1f - Mathf.InverseLerp(0.65f, 1f, p);
                card.transform.localScale = new Vector3(0.14f, 0.2f, 0.008f) * shrink;
            }
            yield return null;
        }
        Destroy(card);
    }

    void Play(AudioClip clip)
    {
        if (clip != null && _audio != null) _audio.PlayOneShot(clip);
    }
}
