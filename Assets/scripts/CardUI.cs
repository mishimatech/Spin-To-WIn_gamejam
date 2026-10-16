using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

[RequireComponent(typeof(AudioSource))]
public class CardUI : MonoBehaviour
{
    public CardSystem cardSystem;
    public GameObject cardPrefab;
    public Transform cardContainer;
    public TextMeshProUGUI headerText;
    public GameObject cardPanel;

    [Header("Fan Layout")]
    public float spread = 105f;
    public float arcDrop = 14f;
    public float cardTilt = 7f;
    public float dealStartYOffset = -280f;

    [Header("Hover & Juice Settings")]
    public float hoverScale = 1.22f;
    public float hoverLiftY = 38f;
    public float hoverTransitionTime = 0.14f;
    public float idleBobAmount = 4.5f;
    public float idleBobSpeed = 2.2f;

    [Header("Super Offer Styling")]
    public Color normalHeaderColor = Color.white;
    public Color superHeaderColor = new Color(1f, 0.28f, 0.1f);
    public Color superCardTint = new Color(1f, 0.88f, 0.82f, 1f);

    [Header("Audio (Auto-generates if left empty)")]
    public AudioClip dealSound;
    public AudioClip hoverSound;
    public AudioClip pickSound;
    [Range(0f, 1f)] public float sfxVolume = 0.6f;

    private class CardSlot
    {
        public int index;
        public GameObject gameObject;
        public RectTransform rect;
        public Vector2 basePos;
        public float baseAngle;
        public bool isHovered;
        public bool isDealt;
        public float bobSeed;
        public Coroutine activeTween;
    }

    private readonly List<CardSlot> _cards = new List<CardSlot>();
    private bool _picking;
    private bool _isSuperOffer;
    private AudioSource _audioSource;
    private CanvasGroup _panelCanvasGroup;

    // Cursor state backup so locked-camera games can actually click cards
    private CursorLockMode _prevLockMode;
    private bool _prevCursorVisible;
    private bool _cursorOverridden;

    void Awake()
    {
        _audioSource = GetComponent<AudioSource>();
        _audioSource.playOnAwake = false;
        _audioSource.spatialBlend = 0f; // 2D UI sound

        if (dealSound == null) dealSound = CreateProceduralCardClip(320f, 0.045f, 0.35f);
        if (hoverSound == null) hoverSound = CreateProceduralCardClip(520f, 0.025f, 0.15f);
        if (pickSound == null) pickSound = CreateProceduralCardClip(220f, 0.09f, 0.45f);

        if (cardPanel != null)
        {
            _panelCanvasGroup = cardPanel.GetComponent<CanvasGroup>();
            if (_panelCanvasGroup == null)
                _panelCanvasGroup = cardPanel.AddComponent<CanvasGroup>();
        }
    }

    void Start()
    {
        if (cardPanel != null) cardPanel.SetActive(false);
    }

    void Update()
    {
        if (_picking || _cards.Count == 0) return;

        // Subtle idle floating motion for cards resting in the fan
        float time = Time.unscaledTime;
        for (int i = 0; i < _cards.Count; i++)
        {
            CardSlot slot = _cards[i];
            if (slot.rect == null || !slot.isDealt || slot.isHovered || slot.activeTween != null)
                continue;

            float bobY = Mathf.Sin(time * idleBobSpeed + slot.bobSeed) * idleBobAmount;
            float swayAngle = Mathf.Cos(time * (idleBobSpeed * 0.7f) + slot.bobSeed) * 1.1f;

            slot.rect.anchoredPosition = slot.basePos + new Vector2(0f, bobY);
            slot.rect.localRotation = Quaternion.Euler(0f, 0f, slot.baseAngle + swayAngle);
        }

        // Pulse header slightly on Super Card offers
        if (headerText != null && _isSuperOffer)
        {
            float pulse = 1f + Mathf.Sin(time * 6f) * 0.05f;
            headerText.transform.localScale = Vector3.one * pulse;
        }
    }

    public void ShowCards(string[] descriptions, bool isSuper)
    {
        if (cardPrefab == null || cardContainer == null)
        {
            Debug.LogError("CardUI is missing cardPrefab or cardContainer - cannot deal cards.");
            return;
        }

        StopAllCoroutines();
        ClearCards();
        _picking = true; // Block clicks until deal animation finishes
        _isSuperOffer = isSuper;

        UnlockCursorForUI();

        if (cardPanel != null)
        {
            cardPanel.SetActive(true);
            if (_panelCanvasGroup != null) _panelCanvasGroup.alpha = 1f;
        }

        if (headerText != null)
        {
            headerText.text = isSuper ? "SUPER CARDS" : "CHOOSE A CARD";
            headerText.color = isSuper ? superHeaderColor : normalHeaderColor;
            headerText.transform.localScale = Vector3.one;
        }

        float centre = (descriptions.Length - 1) * 0.5f;

        for (int i = 0; i < descriptions.Length; i++)
        {
            int index = i;
            GameObject cardObj = Instantiate(cardPrefab, cardContainer);

            RectTransform rt = cardObj.GetComponent<RectTransform>();
            if (rt == null)
            {
                Debug.LogError("Card prefab has no RectTransform.");
                Destroy(cardObj);
                continue;
            }

            SetCardText(cardObj, descriptions[i]);
            if (isSuper) ApplySuperTint(cardObj);

            float offset = i - centre;
            // Smooth parabolic curve instead of a sharp linear V-drop
            Vector2 targetPos = new Vector2(offset * spread, -(offset * offset) * arcDrop);
            float targetAngle = -offset * cardTilt;

            // Start tucked down in the "deck" at scale 0 before dealing
            rt.anchoredPosition = new Vector2(0f, dealStartYOffset);
            rt.localRotation = Quaternion.Euler(0f, 0f, targetAngle * 1.8f);
            rt.localScale = Vector3.zero;

            CardSlot slot = new CardSlot
            {
                index = index,
                gameObject = cardObj,
                rect = rt,
                basePos = targetPos,
                baseAngle = targetAngle,
                isHovered = false,
                isDealt = false,
                bobSeed = i * 0.9f
            };
            _cards.Add(slot);

            MakeWholeCardClickable(cardObj, slot);

            EventTrigger trigger = cardObj.GetComponent<EventTrigger>();
            if (trigger == null) trigger = cardObj.AddComponent<EventTrigger>();
            trigger.triggers.Clear();
            AddHoverEffect(trigger, slot);
        }

        StartCoroutine(DealAnimation());
    }

    private void MakeWholeCardClickable(GameObject card, CardSlot slot)
    {
        foreach (Graphic g in card.GetComponentsInChildren<Graphic>(true))
            g.raycastTarget = false;

        foreach (Button stray in card.GetComponentsInChildren<Button>(true))
            if (stray.gameObject != card) stray.enabled = false;

        Graphic rootGraphic = card.GetComponent<Graphic>();
        if (rootGraphic == null)
        {
            Image hitArea = card.AddComponent<Image>();
            hitArea.color = Color.clear;
            rootGraphic = hitArea;
        }
        rootGraphic.raycastTarget = true;

        Button btn = card.GetComponent<Button>();
        if (btn == null) btn = card.AddComponent<Button>();
        btn.enabled = true;
        btn.targetGraphic = rootGraphic;
        btn.transition = Selectable.Transition.None;
        btn.onClick.RemoveAllListeners();
        btn.onClick.AddListener(() => OnCardPicked(slot));
    }

    private void SetCardText(GameObject card, string description)
    {
        TextMeshProUGUI[] labels = card.GetComponentsInChildren<TextMeshProUGUI>(true);
        if (labels.Length == 0)
        {
            Debug.LogError("No TextMeshProUGUI found on the card prefab.");
            return;
        }

        TextMeshProUGUI target = null;
        foreach (TextMeshProUGUI label in labels)
        {
            if (label.gameObject.name == "CardText") { target = label; break; }
        }

        if (target == null)
        {
            float bestArea = -1f;
            foreach (TextMeshProUGUI label in labels)
            {
                Rect r = label.rectTransform.rect;
                float area = Mathf.Abs(r.width * r.height);
                if (area > bestArea) { bestArea = area; target = label; }
            }
        }

        target.text = description;
    }

    private void ApplySuperTint(GameObject card)
    {
        foreach (Image img in card.GetComponentsInChildren<Image>(true))
        {
            if (img.color.a > 0.05f)
            {
                img.color *= superCardTint;
            }
        }
    }

    private void AddHoverEffect(EventTrigger trigger, CardSlot slot)
    {
        EventTrigger.Entry enter = new EventTrigger.Entry { eventID = EventTriggerType.PointerEnter };
        enter.callback.AddListener(_ => OnCardHoverEnter(slot));
        trigger.triggers.Add(enter);

        EventTrigger.Entry exit = new EventTrigger.Entry { eventID = EventTriggerType.PointerExit };
        exit.callback.AddListener(_ => OnCardHoverExit(slot));
        trigger.triggers.Add(exit);
    }

    private void OnCardHoverEnter(CardSlot slot)
    {
        if (_picking || !slot.isDealt || slot.rect == null) return;

        slot.isHovered = true;
        // Pop hovered card in front of neighboring cards
        slot.rect.SetAsLastSibling();

        PlayUISound(hoverSound, Random.Range(0.95f, 1.08f), 0.7f);

        Vector2 liftedPos = slot.basePos + new Vector2(0f, hoverLiftY);
        StartCardTween(slot, liftedPos, 0f, Vector3.one * hoverScale, hoverTransitionTime, true);
    }

    private void OnCardHoverExit(CardSlot slot)
    {
        if (_picking || !slot.isDealt || slot.rect == null) return;

        slot.isHovered = false;
        RestoreCardSiblingOrder();

        StartCardTween(slot, slot.basePos, slot.baseAngle, Vector3.one, hoverTransitionTime, false);
    }

    private void RestoreCardSiblingOrder()
    {
        for (int i = 0; i < _cards.Count; i++)
        {
            if (_cards[i].rect != null && !_cards[i].isHovered)
            {
                _cards[i].rect.SetSiblingIndex(i);
            }
        }
        // Keep any currently hovered card on top
        for (int i = 0; i < _cards.Count; i++)
        {
            if (_cards[i].rect != null && _cards[i].isHovered)
            {
                _cards[i].rect.SetAsLastSibling();
            }
        }
    }

    private void StartCardTween(CardSlot slot, Vector2 targetPos, float targetAngle, Vector3 targetScale, float duration, bool overshoot)
    {
        if (slot.activeTween != null)
            StopCoroutine(slot.activeTween);

        slot.activeTween = StartCoroutine(AnimateCardSlot(slot, targetPos, targetAngle, targetScale, duration, overshoot));
    }

    private IEnumerator AnimateCardSlot(CardSlot slot, Vector2 targetPos, float targetAngle, Vector3 targetScale, float duration, bool overshoot)
    {
        if (slot.rect == null) yield break;

        Vector2 startPos = slot.rect.anchoredPosition;
        Quaternion startRot = slot.rect.localRotation;
        Quaternion endRot = Quaternion.Euler(0f, 0f, targetAngle);
        Vector3 startScale = slot.rect.localScale;

        float elapsed = 0f;
        while (elapsed < duration)
        {
            if (slot.rect == null) yield break;

            elapsed += Time.unscaledDeltaTime;
            float t = Mathf.Clamp01(elapsed / duration);

            // Smooth ease-out with optional pop overshoot
            float eased = overshoot
                ? 1f - Mathf.Pow(1f - t, 3f) + Mathf.Sin(t * Mathf.PI) * 0.12f
                : Mathf.SmoothStep(0f, 1f, t);

            slot.rect.anchoredPosition = Vector2.LerpUnclamped(startPos, targetPos, eased);
            slot.rect.localRotation = Quaternion.SlerpUnclamped(startRot, endRot, eased);
            slot.rect.localScale = Vector3.LerpUnclamped(startScale, targetScale, eased);

            yield return null;
        }

        if (slot.rect != null)
        {
            slot.rect.anchoredPosition = targetPos;
            slot.rect.localRotation = endRot;
            slot.rect.localScale = targetScale;
        }

        slot.activeTween = null;
    }

    private IEnumerator DealAnimation()
    {
        // Fade in header & panel if CanvasGroup is present
        if (headerText != null)
        {
            headerText.alpha = 0f;
        }

        yield return new WaitForSecondsRealtime(0.08f);

        for (int i = 0; i < _cards.Count; i++)
        {
            CardSlot slot = _cards[i];
            if (slot.rect == null) continue;

            if (headerText != null && i == 0)
                headerText.alpha = 1f;

            float pitch = 0.9f + (i * 0.06f);
            PlayUISound(dealSound, pitch, 1f);

            StartCardTween(slot, slot.basePos, slot.baseAngle, Vector3.one, 0.24f, true);
            slot.isDealt = true;

            yield return new WaitForSecondsRealtime(0.085f);
        }

        // Wait briefly for the last card's deal tween to settle, then enable picking
        yield return new WaitForSecondsRealtime(0.15f);
        _picking = false;
    }

    private void OnCardPicked(CardSlot pickedSlot)
    {
        if (_picking) return;
        _picking = true;

        PlayUISound(pickSound, 1f, 1f);

        if (cardSystem != null)
        {
            cardSystem.PlayCard(pickedSlot.index);
        }

        StartCoroutine(DismissCards(pickedSlot));
    }

    private IEnumerator DismissCards(CardSlot pickedSlot)
    {
        // Bring chosen card to the very front and punch it up
        if (pickedSlot.rect != null)
        {
            pickedSlot.rect.SetAsLastSibling();
            Vector2 heroPos = pickedSlot.basePos + new Vector2(0f, hoverLiftY * 1.4f);
            StartCardTween(pickedSlot, heroPos, 0f, Vector3.one * (hoverScale * 1.12f), 0.16f, true);
        }

        // Drop all unchosen cards downward and shrink them out
        for (int i = 0; i < _cards.Count; i++)
        {
            CardSlot slot = _cards[i];
            if (slot == pickedSlot || slot.rect == null) continue;

            Vector2 dropPos = slot.basePos + new Vector2(0f, -140f);
            StartCardTween(slot, dropPos, slot.baseAngle * 1.5f, Vector3.zero, 0.18f, false);
        }

        // Hold the chosen card for a beat so the player feels the impact
        yield return new WaitForSecondsRealtime(0.26f);

        // Shrink the chosen card and fade out the panel
        if (pickedSlot.rect != null)
        {
            StartCardTween(pickedSlot, pickedSlot.rect.anchoredPosition + new Vector2(0f, 40f), 0f, Vector3.zero, 0.16f, false);
        }

        float fadeTime = 0.18f;
        float t = 0f;
        while (t < fadeTime)
        {
            t += Time.unscaledDeltaTime;
            if (_panelCanvasGroup != null)
                _panelCanvasGroup.alpha = Mathf.Lerp(1f, 0f, t / fadeTime);
            yield return null;
        }

        ClearCards();
        if (cardPanel != null) cardPanel.SetActive(false);
        RestoreCursorAfterUI();
        _picking = false;
    }

    private void ClearCards()
    {
        for (int i = 0; i < _cards.Count; i++)
        {
            if (_cards[i].activeTween != null)
                StopCoroutine(_cards[i].activeTween);

            if (_cards[i].gameObject != null)
                Destroy(_cards[i].gameObject);
        }
        _cards.Clear();
    }

    private void UnlockCursorForUI()
    {
        if (!_cursorOverridden)
        {
            _prevLockMode = Cursor.lockState;
            _prevCursorVisible = Cursor.visible;
            _cursorOverridden = true;
        }
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
    }

    private void RestoreCursorAfterUI()
    {
        if (_cursorOverridden)
        {
            Cursor.lockState = _prevLockMode;
            Cursor.visible = _prevCursorVisible;
            _cursorOverridden = false;
        }
    }

    private void PlayUISound(AudioClip clip, float pitch, float volumeMultiplier)
    {
        if (_audioSource == null || clip == null) return;
        _audioSource.pitch = pitch;
        _audioSource.PlayOneShot(clip, sfxVolume * volumeMultiplier);
    }

    // Generates a crisp tactile card-snap/tick sound if no AudioClip is assigned
    private AudioClip CreateProceduralCardClip(float baseFreq, float duration, float noiseMix)
    {
        int sampleRate = 44100;
        int sampleCount = Mathf.Max(1, (int)(sampleRate * duration));
        float[] samples = new float[sampleCount];

        for (int i = 0; i < sampleCount; i++)
        {
            float progress = (float)i / sampleCount;
            float envelope = Mathf.Pow(1f - progress, 2.2f);
            float freq = Mathf.Lerp(baseFreq, baseFreq * 0.45f, progress);
            float tone = Mathf.Sin(2f * Mathf.PI * freq * ((float)i / sampleRate));
            float paperNoise = Random.Range(-1f, 1f) * noiseMix;
            samples[i] = (tone * (1f - noiseMix) + paperNoise) * envelope * 0.5f;
        }

        AudioClip clip = AudioClip.Create("ProceduralCardSFX", sampleCount, 1, sampleRate, false);
        clip.SetData(samples, 0);
        return clip;
    }
}