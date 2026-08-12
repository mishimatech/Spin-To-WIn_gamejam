using System.Collections.Generic;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Fixes the layout of CardPrefab.
///
/// As authored, the card is 120x180 but:
///   - its Button child sits at y = -103.65, below the card's own bottom edge
///     (-90), so the clickable area was not on the card at all
///   - "CardText" sits at y = -103.8 with raycastTarget on and is a LATER
///     sibling than the Button, so it rendered over that strip and ate the clicks
///   - the text the player is meant to read was therefore off the card too
///
/// CardUI now forces the whole card to be clickable at runtime regardless, but
/// the prefab should not stay broken - the text position is a visible bug.
///
/// Run: Tools > Spin To Lose > Fix Card Prefab
/// Everything here is undoable and reversible.
/// </summary>
public static class CardPrefabRepair
{
    [MenuItem("Tools/Spin To Lose/Fix Card Prefab")]
    public static void FixPrefab()
    {
        CardUI ui = Object.FindAnyObjectByType<CardUI>(FindObjectsInactive.Include);
        GameObject prefab = ui != null ? ui.cardPrefab : null;

        if (prefab == null)
        {
            prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/material/CardPrefab.prefab");
        }
        if (prefab == null)
        {
            EditorUtility.DisplayDialog("Fix Card Prefab",
                "Could not find the card prefab. Assign CardUI.cardPrefab first.", "OK");
            return;
        }

        string path = AssetDatabase.GetAssetPath(prefab);
        GameObject root = PrefabUtility.LoadPrefabContents(path);
        List<string> log = new List<string>();

        RectTransform rootRect = root.GetComponent<RectTransform>();
        Vector2 cardSize = rootRect != null ? rootRect.sizeDelta : new Vector2(120f, 180f);

        // --- The main label belongs on the card, centred ----------------------
        TextMeshProUGUI cardText = FindLabel(root);
        if (cardText != null)
        {
            RectTransform tr = cardText.rectTransform;
            if (Mathf.Abs(tr.anchoredPosition.y) > cardSize.y * 0.5f || tr.anchoredPosition != Vector2.zero)
            {
                tr.anchorMin = tr.anchorMax = tr.pivot = new Vector2(0.5f, 0.5f);
                tr.anchoredPosition = Vector2.zero;
                tr.sizeDelta = new Vector2(cardSize.x - 16f, cardSize.y - 16f);
                log.Add($"Moved '{cardText.gameObject.name}' from y={cardText.rectTransform.anchoredPosition.y:F0} " +
                        "to the centre of the card (it was rendering below the card entirely).");
            }

            cardText.alignment = TextAlignmentOptions.Center;
            cardText.textWrappingMode = TextWrappingModes.Normal;
            cardText.enableAutoSizing = true;
            cardText.fontSizeMin = 8f;
            cardText.fontSizeMax = 20f;
            cardText.raycastTarget = false;
            log.Add("Card text set to centred, wrapping, auto-sizing, non-raycast.");
        }

        // --- The stray Button is redundant now --------------------------------
        foreach (Button child in root.GetComponentsInChildren<Button>(true))
        {
            if (child.gameObject == root) continue;
            if (!child.gameObject.activeSelf) continue;

            child.gameObject.SetActive(false);
            log.Add($"Deactivated the stray '{child.gameObject.name}' child - it sat outside the card " +
                    "bounds and the whole card is the click target now. Delete it when you are happy.");
        }

        // --- Root takes the click ---------------------------------------------
        Graphic rootGraphic = root.GetComponent<Graphic>();
        if (rootGraphic == null)
        {
            Image img = root.AddComponent<Image>();
            img.color = Color.clear;
            rootGraphic = img;
            log.Add("Added a transparent Image to the root as the hit area.");
        }
        rootGraphic.raycastTarget = true;

        if (root.GetComponent<Button>() == null)
        {
            Button rootButton = root.AddComponent<Button>();
            rootButton.targetGraphic = rootGraphic;
            rootButton.transition = Selectable.Transition.None;
            log.Add("Added a Button to the prefab root so the entire card is clickable.");
        }

        // Decorative children must not block the root.
        foreach (Graphic g in root.GetComponentsInChildren<Graphic>(true))
            if (g.gameObject != root) g.raycastTarget = false;

        // Root sits at x=500 in the asset; CardUI overrides position anyway, but
        // a sane authoring pose makes the prefab previewable.
        if (rootRect != null) rootRect.anchoredPosition = Vector2.zero;

        PrefabUtility.SaveAsPrefabAsset(root, path);
        PrefabUtility.UnloadPrefabContents(root);

        Debug.Log(log.Count == 0
            ? "[SpinToLose] Card prefab already looks correct."
            : "[SpinToLose] Card prefab fixed:\n  - " + string.Join("\n  - ", log));
    }

    static TextMeshProUGUI FindLabel(GameObject root)
    {
        TextMeshProUGUI[] labels = root.GetComponentsInChildren<TextMeshProUGUI>(true);
        if (labels.Length == 0) return null;

        foreach (TextMeshProUGUI l in labels)
            if (l.gameObject.name == "CardText") return l;

        TextMeshProUGUI best = labels[0];
        float bestArea = -1f;
        foreach (TextMeshProUGUI l in labels)
        {
            Rect r = l.rectTransform.rect;
            float area = Mathf.Abs(r.width * r.height);
            if (area > bestArea) { bestArea = area; best = l; }
        }
        return best;
    }
}
