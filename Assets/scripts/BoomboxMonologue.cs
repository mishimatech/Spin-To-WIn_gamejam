using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using TMPro;

public class BoomboxMonologue : MonoBehaviour
{
    [Header("World Space Position & Box Size")]
    public Vector3 boomboxPosition = new Vector3(-8.69499969f, 1.34599996f, -0.79400003f);
    public Vector3 textOffset = new Vector3(0.0f, 0.45f, 0.0f);
    public float maxTextBoxWidth = 2.8f;

    [Header("Text Appearance")]
    public TMP_FontAsset receiptFont;
    public float fontSize = 1.3f;
    public Color textColor = new Color(1.0f, 0.85f, 0.7f, 1.0f);

    [Header("Word Plop & Sentence Timing (Seconds)")]
    public float wordPlopDuration = 0.07f;
    public float delayBetweenWords = 0.04f;
    public float punctuationPause = 0.18f;
    public float sentenceHoldDuration = 0.55f;
    public float gapBetweenSentences = 0.2f;
    public float plopOvershootScale = 1.4f;
    public float plopVerticalHop = 0.04f;

    [Header("Voice Plop Audio Settings")]
    public AudioClip wordPlopSound;
    public AudioClip tapeClickSound;
    [Range(0.1f, 1.0f)] public float volume = 0.65f;
    public float minPitch = 0.88f;
    public float maxPitch = 1.15f;

    [Header("Constant Ambience (Plays At All Times)")]
    [Tooltip("Loops continuously from the very start of the game")]
    public AudioClip ambienceClip;
    [Range(0.0f, 1.0f)] public float ambienceVolume = 0.4f;
    public float ambiencePitch = 1.0f;
    [Range(0.0f, 1.0f)] public float ambienceSpatialBlend = 0.65f; // 0 = 2D, 1 = full 3D from boombox

    [Header("Post-Monologue Music (Starts After Speech at Pitch 0.88)")]
    [Tooltip("Starts playing right when the monologue finishes")]
    public AudioClip postMonologueMusic;
    [Range(0.0f, 1.0f)] public float musicVolume = 0.75f;
    public float musicPitch = 0.88f;
    public bool loopMusic = true;
    [Range(0.0f, 1.0f)] public float musicSpatialBlend = 0.8f;

    [Header("Post-Monologue Lighting")]
    public RoomLightingDirector lightingDirector;

    [Header("Antagonist Monologue")]
    [TextArea(6, 12)]
    public string[] monologueLines = new string[]
    {
        "*CLICK* ... Testing. Good. You're finally awake.",
        "Don't bother pulling at the chair. You're right where you belong.",
        "When I was a kid, my father sat in front of a machine just like that.",
        "Flashing lights. Cheap music. The lie of one... more... spin.",
        "He fed it our home. He fed it our future.",
        "He fed it my mother's life... and then he fed it his own.",
        "Gambling didn't just take my family. It hollowed them out.",
        "And parasites like you keep feeding the machine, begging to lose everything.",
        "So I decided to clean up this world. To cure the sickness... one addict at a time.",
        "You wanted to gamble so badly? Then reach out and pull the lever.",
        "Let's see how much your life is actually worth. *CLICK*"
    };

    private TextMeshPro worldText;
    private RectTransform textTransform;
    private AudioSource sfxSource;
    private AudioSource ambienceSource;
    private AudioSource musicSource;
    private Camera mainCam;
    private bool hasStarted = false;

    void Awake()
    {
        transform.position = boomboxPosition;
        mainCam = Camera.main;

        // 1. Voice Plop & Tape Click AudioSource
        sfxSource = GetComponent<AudioSource>();
        if (sfxSource == null)
            sfxSource = gameObject.AddComponent<AudioSource>();

        sfxSource.playOnAwake = false;
        sfxSource.spatialBlend = 1.0f;
        sfxSource.minDistance = 1.5f;
        sfxSource.maxDistance = 15.0f;

        if (wordPlopSound == null)
        {
            wordPlopSound = CreateProceduralPlopClip();
        }

        // 2. Constant Ambience AudioSource (Plays at all times)
        GameObject ambObj = new GameObject("Boombox_AmbienceChannel");
        ambObj.transform.SetParent(transform, false);
        ambienceSource = ambObj.AddComponent<AudioSource>();
        ambienceSource.loop = true;
        ambienceSource.playOnAwake = false;
        ambienceSource.volume = ambienceVolume;
        ambienceSource.pitch = ambiencePitch;
        ambienceSource.spatialBlend = ambienceSpatialBlend;
        ambienceSource.minDistance = 2.0f;
        ambienceSource.maxDistance = 20.0f;

        if (ambienceClip == null)
        {
            ambienceClip = CreateProceduralTapeHumAmbience();
        }
        ambienceSource.clip = ambienceClip;
        ambienceSource.Play();

        // 3. Post-Monologue Music AudioSource (Starts after monologue at pitch 0.88)
        GameObject musicObj = new GameObject("Boombox_MusicChannel");
        musicObj.transform.SetParent(transform, false);
        musicSource = musicObj.AddComponent<AudioSource>();
        musicSource.loop = loopMusic;
        musicSource.playOnAwake = false;
        musicSource.volume = musicVolume;
        musicSource.pitch = musicPitch; // Locked to 0.88 by default
        musicSource.spatialBlend = musicSpatialBlend;
        musicSource.minDistance = 2.0f;
        musicSource.maxDistance = 20.0f;

        if (lightingDirector == null)
        {
            lightingDirector = FindFirstObjectByType<RoomLightingDirector>();
        }

        EnsureWorldSpaceText();
    }

    private void EnsureWorldSpaceText()
    {
        if (worldText != null && textTransform != null)
            return;

        GameObject textObj = new GameObject("Boombox_FloatingText");

        worldText = textObj.AddComponent<TextMeshPro>();
        textTransform = worldText.rectTransform;
        textTransform.SetParent(transform, true);
        textTransform.sizeDelta = new Vector2(maxTextBoxWidth, 2.0f);
        textTransform.position = boomboxPosition + textOffset;

        worldText.text = "";
        worldText.fontSize = fontSize;
        worldText.color = textColor;
        worldText.alignment = TextAlignmentOptions.Center;

        if (receiptFont != null)
        {
            worldText.font = receiptFont;
        }
    }

    void LateUpdate()
    {
        if (textTransform != null && mainCam != null)
        {
            Vector3 lookDir = textTransform.position - mainCam.transform.position;
            if (lookDir.sqrMagnitude > 0.001f)
            {
                textTransform.rotation = Quaternion.LookRotation(lookDir);
            }
        }
    }

    public void StartMonologue()
    {
        if (hasStarted) return;
        hasStarted = true;
        EnsureWorldSpaceText();
        StartCoroutine(PlayMonologueRoutine());
    }

    private IEnumerator PlayMonologueRoutine()
    {
        if (tapeClickSound != null)
        {
            sfxSource.pitch = 1.0f;
            sfxSource.PlayOneShot(tapeClickSound, volume);
            yield return new WaitForSeconds(0.4f);
        }

        foreach (string line in monologueLines)
        {
            if (string.IsNullOrWhiteSpace(line))
                continue;

            EnsureWorldSpaceText();
            textTransform.position = boomboxPosition + textOffset;

            worldText.text = line;
            worldText.ForceMeshUpdate();

            TMP_TextInfo textInfo = worldText.textInfo;
            TMP_MeshInfo[] cachedMeshInfo = textInfo.CopyMeshInfoVertexData();

            List<Vector2Int> wordRanges = GetWordCharacterRanges(textInfo);

            for (int w = 0; w < wordRanges.Count; w++)
            {
                SetWordScaleAndOffset(textInfo, cachedMeshInfo, wordRanges[w], 0.0f, 0.0f);
            }
            worldText.UpdateVertexData(TMP_VertexDataUpdateFlags.Vertices);

            for (int w = 0; w < wordRanges.Count; w++)
            {
                Vector2Int range = wordRanges[w];

                if (wordPlopSound != null)
                {
                    sfxSource.pitch = Random.Range(minPitch, maxPitch);
                    sfxSource.PlayOneShot(wordPlopSound, volume);
                }

                float timer = 0.0f;
                while (timer < wordPlopDuration)
                {
                    timer += Time.deltaTime;
                    float t = Mathf.Clamp01(timer / wordPlopDuration);

                    float scale = t < 0.6f
                        ? Mathf.Lerp(0.0f, plopOvershootScale, t / 0.6f)
                        : Mathf.Lerp(plopOvershootScale, 1.0f, (t - 0.6f) / 0.4f);

                    float hop = Mathf.Sin(t * Mathf.PI) * plopVerticalHop;

                    SetWordScaleAndOffset(textInfo, cachedMeshInfo, range, scale, hop);
                    worldText.UpdateVertexData(TMP_VertexDataUpdateFlags.Vertices);
                    yield return null;
                }

                SetWordScaleAndOffset(textInfo, cachedMeshInfo, range, 1.0f, 0.0f);
                worldText.UpdateVertexData(TMP_VertexDataUpdateFlags.Vertices);

                char lastChar = textInfo.characterInfo[range.y].character;
                float waitTime = delayBetweenWords;
                if (lastChar == '.' || lastChar == ',' || lastChar == '?' || lastChar == '!' || lastChar == '*')
                {
                    waitTime += punctuationPause;
                }

                yield return new WaitForSeconds(waitTime);
            }

            yield return new WaitForSeconds(sentenceHoldDuration);

            float outTimer = 0.0f;
            float outDuration = 0.06f;
            while (outTimer < outDuration)
            {
                outTimer += Time.deltaTime;
                float scale = Mathf.Lerp(1.0f, 0.0f, outTimer / outDuration);
                for (int w = 0; w < wordRanges.Count; w++)
                {
                    SetWordScaleAndOffset(textInfo, cachedMeshInfo, wordRanges[w], scale, 0.0f);
                }
                worldText.UpdateVertexData(TMP_VertexDataUpdateFlags.Vertices);
                yield return null;
            }

            worldText.text = "";
            yield return new WaitForSeconds(gapBetweenSentences);
        }

        if (tapeClickSound != null)
        {
            sfxSource.pitch = 0.9f;
            sfxSource.PlayOneShot(tapeClickSound, volume);
        }

        // 1. Trigger the 5 room lights to slam on
        if (lightingDirector == null)
            lightingDirector = FindFirstObjectByType<RoomLightingDirector>();

        if (lightingDirector != null)
            lightingDirector.TriggerPostMonologueLights();

        // 2. Start playing the boombox music at pitch 0.88!
        StartPostMonologueMusic();
    }

    public void StartPostMonologueMusic()
    {
        if (musicSource == null || postMonologueMusic == null)
            return;

        musicSource.clip = postMonologueMusic;
        musicSource.pitch = musicPitch; // 0.88f
        musicSource.volume = musicVolume;
        musicSource.loop = loopMusic;
        musicSource.Play();
    }

    private List<Vector2Int> GetWordCharacterRanges(TMP_TextInfo textInfo)
    {
        List<Vector2Int> ranges = new List<Vector2Int>();
        int charCount = textInfo.characterCount;
        int i = 0;

        while (i < charCount)
        {
            while (i < charCount && !textInfo.characterInfo[i].isVisible)
                i++;
            if (i >= charCount) break;

            int start = i;
            while (i < charCount && textInfo.characterInfo[i].isVisible)
                i++;
            int end = i - 1;
            ranges.Add(new Vector2Int(start, end));
        }

        return ranges;
    }

    private void SetWordScaleAndOffset(TMP_TextInfo textInfo, TMP_MeshInfo[] cachedMeshInfo, Vector2Int wordRange, float scale, float verticalOffset)
    {
        Vector3 minBounds = new Vector3(float.MaxValue, float.MaxValue, float.MaxValue);
        Vector3 maxBounds = new Vector3(float.MinValue, float.MinValue, float.MinValue);

        for (int c = wordRange.x; c <= wordRange.y; c++)
        {
            TMP_CharacterInfo charInfo = textInfo.characterInfo[c];
            if (!charInfo.isVisible) continue;

            int matIndex = charInfo.materialReferenceIndex;
            int vertIndex = charInfo.vertexIndex;
            Vector3[] sourceVerts = cachedMeshInfo[matIndex].vertices;

            for (int v = 0; v < 4; v++)
            {
                minBounds = Vector3.Min(minBounds, sourceVerts[vertIndex + v]);
                maxBounds = Vector3.Max(maxBounds, sourceVerts[vertIndex + v]);
            }
        }

        Vector3 wordCenter = (minBounds + maxBounds) * 0.5f;
        Vector3 hopOffset = new Vector3(0.0f, verticalOffset, 0.0f);

        for (int c = wordRange.x; c <= wordRange.y; c++)
        {
            TMP_CharacterInfo charInfo = textInfo.characterInfo[c];
            if (!charInfo.isVisible) continue;

            int matIndex = charInfo.materialReferenceIndex;
            int vertIndex = charInfo.vertexIndex;

            Vector3[] sourceVerts = cachedMeshInfo[matIndex].vertices;
            Vector3[] destVerts = textInfo.meshInfo[matIndex].vertices;

            for (int v = 0; v < 4; v++)
            {
                Vector3 offsetFromCenter = sourceVerts[vertIndex + v] - wordCenter;
                destVerts[vertIndex + v] = wordCenter + (offsetFromCenter * scale) + hopOffset;
            }
        }
    }

    private AudioClip CreateProceduralPlopClip()
    {
        int sampleRate = 44100;
        int sampleCount = (int)(sampleRate * 0.045f);
        float[] samples = new float[sampleCount];

        for (int i = 0; i < sampleCount; i++)
        {
            float t = (float)i / sampleCount;
            float envelope = 1.0f - t;
            float wave = Mathf.Sin(2.0f * Mathf.PI * 190.0f * ((float)i / sampleRate));
            float grit = Random.Range(-0.35f, 0.35f);
            samples[i] = (wave + grit) * envelope * 0.5f;
        }

        AudioClip clip = AudioClip.Create("ProceduralPlop", sampleCount, 1, sampleRate, false);
        clip.SetData(samples, 0);
        return clip;
    }

    // Fallback eerie 60Hz tape-room drone if no ambienceClip is assigned yet
    private AudioClip CreateProceduralTapeHumAmbience()
    {
        int sampleRate = 44100;
        int durationSeconds = 2;
        int sampleCount = sampleRate * durationSeconds;
        float[] samples = new float[sampleCount];

        for (int i = 0; i < sampleCount; i++)
        {
            float time = (float)i / sampleRate;
            float hum60 = Mathf.Sin(2.0f * Mathf.PI * 60.0f * time) * 0.12f;
            float hum120 = Mathf.Sin(2.0f * Mathf.PI * 120.0f * time) * 0.06f;
            float tapeHiss = Random.Range(-0.025f, 0.025f);
            samples[i] = hum60 + hum120 + tapeHiss;
        }

        AudioClip clip = AudioClip.Create("ProceduralTapeHum", sampleCount, 1, sampleRate, false);
        clip.SetData(samples, 0);
        return clip;
    }
}