using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// Fans the post-sacrifice card offer out on screen.
///
/// Fixes over the previous version:
///   - The arc maths hardcoded index 2 as the centre card, so any offer that
///     was not exactly 5 cards fanned lopsided and rotated the wrong way.
///   - Nothing stopped a second click landing during the dismiss animation, so
///     one sacrifice could spend two cards.
///   - Cards were only hidden with the panel. If cardContainer is not a child of
///     cardPanel (it was not), they stayed on screen after the panel closed.
///     They are now destroyed outright.
/// </summary>
public class CardUI : MonoBehaviour
{
    public CardSystem cardSystem;
    public GameObject cardPrefab;
    public Transform cardContainer;
    public TextMeshProUGUI headerText;
    public GameObject cardPanel;

    [Header("Fan layout")]
    public float spread = 90f;
    public float arcDrop = 20f;
    public float cardTilt = 8f;

    readonly List<GameObject> _spawnedCards = new List<GameObject>();
    bool _picking;

    void Start()
    {
        if (cardPanel != null) cardPanel.SetActive(false);
    }

    public void ShowCards(string[] descriptions, bool isSuper)
    {
        if (cardPrefab == null || cardContainer == null)
        {
            Debug.LogError("CardUI is missing cardPrefab or cardContainer - cannot deal cards.");
            return;
        }

        ClearCards();
        _picking = false;

        if (cardPanel != null) cardPanel.SetActive(true);
        if (headerText != null)
        {
            headerText.text = isSuper ? "SUPER CARDS" : "CHOOSE A CARD";
            headerText.color = isSuper ? new Color(1f, 0.3f, 0.1f) : Color.white;
        }

        // Centre of the fan for any card count, not just five.
        float centre = (descriptions.Length - 1) * 0.5f;

        for (int i = 0; i < descriptions.Length; i++)
        {
            int index = i;   // captured per card for the click listener
            GameObject card = Instantiate(cardPrefab, cardContainer);
            _spawnedCards.Add(card);

            RectTransform rt = card.GetComponent<RectTransform>();
            if (rt == null)
            {
                Debug.LogError("Card prefab has no RectTransform.");
                continue;
            }

            // The prefab ships with a mirrored scale; force it clean.
            rt.localScale = Vector3.one;

            SetCardText(card, descriptions[i]);

            float offset = i - centre;
            rt.anchoredPosition = new Vector2(offset * spread, -Mathf.Abs(offset) * arcDrop);
            rt.localRotation = Quaternion.Euler(0f, 0f, -offset * cardTilt);

            MakeWholeCardClickable(card, index);

            EventTrigger trigger = card.GetComponent<EventTrigger>();
            if (trigger == null) trigger = card.AddComponent<EventTrigger>();
            AddHoverEffect(trigger, rt);
        }

        StartCoroutine(DealAnimation());
    }

    /// <summary>
    /// Makes the ENTIRE card the click target.
    ///
    /// The shipped prefab put its Button on a 160x30 child scaled to 0.68 and
    /// parked at y = -103.65 - which is below the 180-tall card's own bottom
    /// edge, so the only clickable strip was not even on the card. On top of
    /// that, the "CardText" object (120x180, raycastTarget on) is a later
    /// sibling, so it drew over that strip and swallowed the clicks anyway.
    ///
    /// Rather than depend on prefab layout, every graphic is made
    /// non-interactive and the root alone receives the click. Clicking a card
    /// should mean clicking the card.
    /// </summary>
    void MakeWholeCardClickable(GameObject card, int index)
    {
        foreach (Graphic g in card.GetComponentsInChildren<Graphic>(true))
            g.raycastTarget = false;

        // Neutralise any button the prefab shipped with so it cannot intercept.
        foreach (Button stray in card.GetComponentsInChildren<Button>(true))
            if (stray.gameObject != card) stray.enabled = false;

        Graphic rootGraphic = card.GetComponent<Graphic>();
        if (rootGraphic == null)
        {
            // No graphic on the root means nothing to raycast against. A fully
            // transparent Image still receives raycasts and draws nothing.
            Image hitArea = card.AddComponent<Image>();
            hitArea.color = Color.clear;
            rootGraphic = hitArea;
        }
        rootGraphic.raycastTarget = true;

        Button btn = card.GetComponent<Button>();
        if (btn == null) btn = card.AddComponent<Button>();
        btn.enabled = true;
        btn.targetGraphic = rootGraphic;
        btn.transition = Selectable.Transition.None;   // hover is the scale effect below
        btn.onClick.RemoveAllListeners();
        btn.onClick.AddListener(() => OnCardPicked(index));
    }

    /// <summary>
    /// Writes the description to the card's main label.
    ///
    /// GetComponentInChildren is depth-first, so it used to return the tiny
    /// "Text (TMP)" label nested inside the stray Button rather than the actual
    /// card text. Prefer a child named CardText, then fall back to the largest.
    /// </summary>
    void SetCardText(GameObject card, string description)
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

    void AddHoverEffect(EventTrigger trigger, RectTransform rt)
    {
        EventTrigger.Entry enter = new EventTrigger.Entry { eventID = EventTriggerType.PointerEnter };
        enter.callback.AddListener(_ => { if (!_picking) StartCoroutine(ScaleTo(rt, 1.15f)); });
        trigger.triggers.Add(enter);

        EventTrigger.Entry exit = new EventTrigger.Entry { eventID = EventTriggerType.PointerExit };
        exit.callback.AddListener(_ => { if (!_picking) StartCoroutine(ScaleTo(rt, 1f)); });
        trigger.triggers.Add(exit);
    }

    IEnumerator ScaleTo(RectTransform rt, float target)
    {
        if (rt == null) yield break;

        const float duration = 0.15f;
        Vector3 start = rt.localScale;
        Vector3 end = Vector3.one * target;
        float t = 0f;
        while (t < duration)
        {
            if (rt == null) yield break;
            t += Time.deltaTime;
            rt.localScale = Vector3.Lerp(start, end, t / duration);
            yield return null;
        }
        rt.localScale = end;
    }

    IEnumerator DealAnimation()
    {
        foreach (GameObject card in _spawnedCards)
            if (card != null) card.SetActive(false);

        yield return new WaitForSeconds(0.1f);

        foreach (GameObject card in _spawnedCards)
        {
            if (card != null) card.SetActive(true);
            yield return new WaitForSeconds(0.12f);
        }
    }

    void OnCardPicked(int index)
    {
        if (_picking) return;   // one card per sacrifice
        _picking = true;

        cardSystem.PlayCard(index);
        StartCoroutine(DismissCards());
    }

    IEnumerator DismissCards()
    {
        foreach (GameObject card in _spawnedCards)
        {
            if (card != null) StartCoroutine(ScaleTo(card.GetComponent<RectTransform>(), 0f));
            yield return new WaitForSeconds(0.05f);
        }
        yield return new WaitForSeconds(0.3f);

        ClearCards();
        if (cardPanel != null) cardPanel.SetActive(false);
        _picking = false;
    }

    void ClearCards()
    {
        foreach (GameObject card in _spawnedCards)
            if (card != null) Destroy(card);
        _spawnedCards.Clear();
    }
}
