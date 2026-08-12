using System.Collections.Generic;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

/// <summary>
/// One-shot repairs for structural problems in SpinToLose.unity that cannot be
/// fixed from runtime code.
///
/// Run: Tools > Spin To Lose > Repair Scene
/// Report only, no changes: Tools > Spin To Lose > Validate Scene
/// </summary>
public static class SpinToLoseSceneRepair
{
    [MenuItem("Tools/Spin To Lose/Repair Scene")]
    public static void Repair()
    {
        List<string> log = new List<string>();

        EnsureEventSystem(log);
        ReparentCardContainer(log);
        EnsureLeverInteractable(log);
        EnsureScreenShakeOnCamera(log);
        WireShackleSystemToMachine(log);

        if (log.Count == 0)
        {
            Debug.Log("[SpinToLose] Nothing to repair - scene already looks correct.");
        }
        else
        {
            EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
            EditorSceneManager.SaveOpenScenes();
            Debug.Log("[SpinToLose] Repairs applied and scene saved:\n  - " + string.Join("\n  - ", log));
        }

        Validate();
    }

    /// <summary>
    /// THE reason no button, card or hover worked. A Canvas raycasts UI, but
    /// nothing dispatches those raycasts without an EventSystem in the scene.
    /// Project is on activeInputHandler=1 (Input System only), so the legacy
    /// StandaloneInputModule would be inert - it must be InputSystemUIInputModule.
    /// </summary>
    static void EnsureEventSystem(List<string> log)
    {
        EventSystem existing = Object.FindAnyObjectByType<EventSystem>(FindObjectsInactive.Include);

        if (existing == null)
        {
            GameObject go = new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
            Undo.RegisterCreatedObjectUndo(go, "Create EventSystem");
            log.Add("Created EventSystem with InputSystemUIInputModule (UI input was completely dead without it).");
            return;
        }

        if (existing.GetComponent<InputSystemUIInputModule>() == null)
        {
            StandaloneInputModule legacy = existing.GetComponent<StandaloneInputModule>();
            if (legacy != null)
            {
                Undo.DestroyObjectImmediate(legacy);
                log.Add("Removed legacy StandaloneInputModule (inert under the new Input System).");
            }
            Undo.AddComponent<InputSystemUIInputModule>(existing.gameObject);
            log.Add("Added InputSystemUIInputModule to the existing EventSystem.");
        }
    }

    /// <summary>
    /// CardContainer sat as a SIBLING of CardPanel under the Canvas, so
    /// cardPanel.SetActive(false) hid the backdrop but left the spawned cards
    /// on screen.
    /// </summary>
    static void ReparentCardContainer(List<string> log)
    {
        CardUI ui = Object.FindAnyObjectByType<CardUI>(FindObjectsInactive.Include);
        if (ui == null || ui.cardContainer == null || ui.cardPanel == null) return;

        if (ui.cardContainer.IsChildOf(ui.cardPanel.transform)) return;

        Undo.SetTransformParent(ui.cardContainer, ui.cardPanel.transform, "Reparent CardContainer");

        RectTransform rt = ui.cardContainer as RectTransform;
        if (rt != null)
        {
            // Centre it in the panel so the fan maths lands where you expect.
            rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = Vector2.zero;
            rt.localScale = Vector3.one;
            rt.localRotation = Quaternion.identity;
        }
        log.Add("Moved CardContainer under CardPanel so hiding the panel also hides the cards.");
    }

    /// <summary>The lever mesh had no Collider, so it could never be clicked.</summary>
    static void EnsureLeverInteractable(List<string> log)
    {
        LeverController lever = Object.FindAnyObjectByType<LeverController>(FindObjectsInactive.Include);
        if (lever == null) return;

        if (lever.leverArm == null)
        {
            Transform arm = lever.transform.Find("lever");
            if (arm != null)
            {
                Undo.RecordObject(lever, "Assign lever arm");
                lever.leverArm = arm;
                EditorUtility.SetDirty(lever);
                log.Add("Assigned LeverController.leverArm -> 'lever'.");
            }
        }

        if (lever.interactionCamera == null && Camera.main != null)
        {
            Undo.RecordObject(lever, "Assign interaction camera");
            lever.interactionCamera = Camera.main;
            EditorUtility.SetDirty(lever);
            log.Add("Assigned LeverController.interactionCamera -> Main Camera.");
        }

        if (lever.leverArm != null && lever.leverArm.GetComponent<Collider>() == null)
        {
            Undo.AddComponent<BoxCollider>(lever.leverArm.gameObject);
            log.Add("Added a BoxCollider to 'lever' so it can be clicked with the mouse.");
        }
    }

    /// <summary>Escalation needs the machine to know how many shackles are open.</summary>
    static void WireShackleSystemToMachine(List<string> log)
    {
        SlotMachineLogic slot = Object.FindAnyObjectByType<SlotMachineLogic>(FindObjectsInactive.Include);
        if (slot == null || slot.shackleSystem != null) return;

        ShackleSystem shackles = Object.FindAnyObjectByType<ShackleSystem>(FindObjectsInactive.Include);
        if (shackles == null) return;

        Undo.RecordObject(slot, "Wire shackle system");
        slot.shackleSystem = shackles;
        EditorUtility.SetDirty(slot);
        log.Add("Assigned SlotMachineLogic.shackleSystem (required for jackpot escalation).");
    }

    static void EnsureScreenShakeOnCamera(List<string> log)
    {
        if (Object.FindAnyObjectByType<ScreenShake>(FindObjectsInactive.Include) != null) return;
        if (Camera.main == null) return;

        Undo.AddComponent<ScreenShake>(Camera.main.gameObject);
        log.Add("Added ScreenShake to the main camera (RedBorderEffect expects it).");
    }

    [MenuItem("Tools/Spin To Lose/Validate Scene")]
    public static void Validate()
    {
        StringBuilder sb = new StringBuilder("[SpinToLose] Scene validation\n");
        int problems = 0;

        void Check(bool ok, string message)
        {
            sb.AppendLine((ok ? "  OK    " : "  FAIL  ") + message);
            if (!ok) problems++;
        }

        EventSystem es = Object.FindAnyObjectByType<EventSystem>(FindObjectsInactive.Include);
        Check(es != null, "EventSystem present");
        Check(es != null && es.GetComponent<InputSystemUIInputModule>() != null,
              "EventSystem uses InputSystemUIInputModule");

        Canvas canvas = Object.FindAnyObjectByType<Canvas>(FindObjectsInactive.Include);
        Check(canvas != null, "Canvas present");
        Check(canvas != null && canvas.GetComponent<GraphicRaycaster>() != null, "Canvas has a GraphicRaycaster");

        SlotMachineLogic slot = Object.FindAnyObjectByType<SlotMachineLogic>(FindObjectsInactive.Include);
        Check(slot != null, "SlotMachineLogic present");
        if (slot != null)
        {
            Check(slot.reels != null && slot.reels.Length > 0, "SlotMachineLogic.reels assigned");
            Check(slot.organSystem != null, "SlotMachineLogic.organSystem assigned");
            Check(slot.cardSystem != null, "SlotMachineLogic.cardSystem assigned");
            Check(slot.jackpotChance > 0f && slot.jackpotChance < 1f,
                  $"jackpotChance in a sane range (currently {slot.jackpotChance:P0})");
        }

        CardUI cardUI = Object.FindAnyObjectByType<CardUI>(FindObjectsInactive.Include);
        Check(cardUI != null, "CardUI present");
        if (cardUI != null)
        {
            Check(cardUI.cardPrefab != null, "CardUI.cardPrefab assigned");
            Check(cardUI.cardContainer != null, "CardUI.cardContainer assigned");
            Check(cardUI.cardPanel != null, "CardUI.cardPanel assigned");
            Check(cardUI.cardSystem != null, "CardUI.cardSystem assigned");
            Check(cardUI.cardContainer != null && cardUI.cardPanel != null &&
                  cardUI.cardContainer.IsChildOf(cardUI.cardPanel.transform),
                  "CardContainer is a child of CardPanel");

            if (cardUI.cardPrefab != null)
            {
                Check(cardUI.cardPrefab.GetComponentInChildren<Button>(true) != null,
                      "Card prefab has a Button");
                Check(cardUI.cardPrefab.GetComponentInChildren<TMPro.TextMeshProUGUI>(true) != null,
                      "Card prefab has a TextMeshProUGUI");
            }
        }

        LeverController lever = Object.FindAnyObjectByType<LeverController>(FindObjectsInactive.Include);
        Check(lever != null, "LeverController present");
        if (lever != null)
        {
            Check(lever.leverArm != null, "LeverController.leverArm assigned");
            Check(lever.leverArm == null || lever.leverArm.GetComponent<Collider>() != null,
                  "Lever arm has a Collider (needed for mouse clicks)");
            Check(lever.onLeverPull.GetPersistentEventCount() > 0, "onLeverPull is wired to something");
        }

        ShackleSystem shackles = Object.FindAnyObjectByType<ShackleSystem>(FindObjectsInactive.Include);
        Check(shackles != null && shackles.shackles != null && shackles.shackles.Length > 0, "Shackles assigned");

        Check(Object.FindAnyObjectByType<RedBorderEffect>(FindObjectsInactive.Include) != null, "RedBorderEffect present");
        Check(Object.FindAnyObjectByType<ScreenShake>(FindObjectsInactive.Include) != null, "ScreenShake present");

        sb.AppendLine(problems == 0 ? "\n  All checks passed." : $"\n  {problems} problem(s) remain.");
        if (problems == 0) Debug.Log(sb.ToString());
        else Debug.LogWarning(sb.ToString());
    }
}
