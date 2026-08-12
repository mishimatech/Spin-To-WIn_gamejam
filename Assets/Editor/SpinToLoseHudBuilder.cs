using System.Collections.Generic;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Builds the HUD hierarchy into the open scene and wires every reference.
///
/// Generated as real GameObjects rather than at runtime, so an artist can
/// restyle fonts, colours and placement in the Inspector afterwards without
/// touching code.
///
/// Run: Tools > Spin To Lose > Build HUD
/// Safe to re-run - it replaces the previous HUD root rather than stacking.
/// </summary>
public static class SpinToLoseHudBuilder
{
    const string HudRootName = "HUD";

    [MenuItem("Tools/Spin To Lose/Build HUD")]
    public static void BuildHud()
    {
        Canvas canvas = Object.FindAnyObjectByType<Canvas>(FindObjectsInactive.Include);
        if (canvas == null)
        {
            EditorUtility.DisplayDialog("Build HUD", "No Canvas found in the open scene.", "OK");
            return;
        }

        List<string> log = new List<string>();

        // The HUD must sit UNDER the card panel, win/lose panels and the blackout
        // overlay, so it goes in as the first child.
        Transform existing = canvas.transform.Find(HudRootName);
        if (existing != null)
        {
            Undo.DestroyObjectImmediate(existing.gameObject);
            log.Add("Replaced the previous HUD root.");
        }

        GameObject root = NewUIObject(HudRootName, canvas.transform);
        Undo.RegisterCreatedObjectUndo(root, "Build HUD");
        root.transform.SetSiblingIndex(0);

        RectTransform rootRect = (RectTransform)root.transform;
        Stretch(rootRect);

        TextMeshProUGUI shackles = NewText(root.transform, "ShackleReadout", 34f,
            new Vector2(0f, 1f), new Vector2(30f, -30f), new Vector2(760f, 60f),
            TextAlignmentOptions.TopLeft, "SHACKLES  [ ][ ][ ][ ][ ][ ]   0 / 6 OPEN");

        TextMeshProUGUI odds = NewText(root.transform, "OddsReadout", 40f,
            new Vector2(1f, 1f), new Vector2(-30f, -30f), new Vector2(520f, 60f),
            TextAlignmentOptions.TopRight, "JACKPOT RISK  42%");

        TextMeshProUGUI organs = NewText(root.transform, "OrganReadout", 26f,
            new Vector2(0f, 0f), new Vector2(30f, 30f), new Vector2(360f, 240f),
            TextAlignmentOptions.BottomLeft, "BODY");

        TextMeshProUGUI status = NewText(root.transform, "StatusReadout", 30f,
            new Vector2(0.5f, 0f), new Vector2(0f, 120f), new Vector2(900f, 80f),
            TextAlignmentOptions.Bottom, "PULL THE LEVER   [SPACE]");

        // --- Wire the HUD component -------------------------------------------
        GameHUD hud = root.AddComponent<GameHUD>();
        hud.shackleText = shackles;
        hud.oddsText = odds;
        hud.organText = organs;
        hud.statusText = status;
        hud.shackleSystem = Object.FindAnyObjectByType<ShackleSystem>(FindObjectsInactive.Include);
        hud.organSystem = Object.FindAnyObjectByType<OrganSystem>(FindObjectsInactive.Include);
        hud.slotMachine = Object.FindAnyObjectByType<SlotMachineLogic>(FindObjectsInactive.Include);
        hud.cardSystem = Object.FindAnyObjectByType<CardSystem>(FindObjectsInactive.Include);
        log.Add("Created HUD with shackle, odds, organ and status readouts.");

        WarnIfNull(log, hud.shackleSystem, "ShackleSystem");
        WarnIfNull(log, hud.organSystem, "OrganSystem");
        WarnIfNull(log, hud.slotMachine, "SlotMachineLogic");
        WarnIfNull(log, hud.cardSystem, "CardSystem");

        // --- Debug panel -------------------------------------------------------
        DebugPanel debug = Object.FindAnyObjectByType<DebugPanel>(FindObjectsInactive.Include);
        if (debug == null)
        {
            GameObject debugGo = new GameObject("DebugPanel");
            Undo.RegisterCreatedObjectUndo(debugGo, "Create DebugPanel");
            debug = debugGo.AddComponent<DebugPanel>();
            log.Add("Created DebugPanel (press F1 in Play Mode).");
        }
        debug.slotMachine = hud.slotMachine;
        debug.organSystem = hud.organSystem;
        debug.shackleSystem = hud.shackleSystem;
        debug.cardSystem = hud.cardSystem;
        EditorUtility.SetDirty(debug);

        // --- Canvas scaling ----------------------------------------------------
        CanvasScaler scaler = canvas.GetComponent<CanvasScaler>();
        if (scaler != null && scaler.uiScaleMode != CanvasScaler.ScaleMode.ScaleWithScreenSize)
        {
            Undo.RecordObject(scaler, "Set canvas scale mode");
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;
            EditorUtility.SetDirty(scaler);
            log.Add("Canvas scaler set to Scale With Screen Size @ 1920x1080 (was Constant Pixel Size - " +
                    "the HUD would have been the wrong size at every other resolution).");
        }

        EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
        EditorSceneManager.SaveOpenScenes();

        Debug.Log("[SpinToLose] HUD built:\n  - " + string.Join("\n  - ", log));
        Selection.activeGameObject = root;
    }

    static void WarnIfNull(List<string> log, Object obj, string label)
    {
        if (obj == null) log.Add($"WARNING: no {label} found in the scene - that readout will stay blank.");
    }

    static GameObject NewUIObject(string name, Transform parent)
    {
        GameObject go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        return go;
    }

    static void Stretch(RectTransform rect)
    {
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
    }

    static TextMeshProUGUI NewText(Transform parent, string name, float size,
                                   Vector2 anchor, Vector2 position, Vector2 sizeDelta,
                                   TextAlignmentOptions alignment, string placeholder)
    {
        GameObject go = NewUIObject(name, parent);
        RectTransform rect = (RectTransform)go.transform;
        rect.anchorMin = rect.anchorMax = rect.pivot = anchor;
        rect.anchoredPosition = position;
        rect.sizeDelta = sizeDelta;

        TextMeshProUGUI tmp = go.AddComponent<TextMeshProUGUI>();
        tmp.text = placeholder;
        tmp.fontSize = size;
        tmp.alignment = alignment;
        tmp.color = Color.white;
        tmp.raycastTarget = false;   // never let the HUD swallow clicks
        tmp.textWrappingMode = TextWrappingModes.NoWrap;

        if (TMP_Settings.defaultFontAsset != null) tmp.font = TMP_Settings.defaultFontAsset;

        return tmp;
    }
}
