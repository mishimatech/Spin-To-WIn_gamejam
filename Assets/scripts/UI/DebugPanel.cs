using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// F1 tuning panel. IMGUI on purpose - no prefab, no hierarchy, no art
/// dependency, and it can be deleted in one step before shipping.
///
/// You will live in this during balance work. Forcing a jackpot on demand is the
/// only sane way to test the sacrifice sequence, and forcing a win is the only
/// sane way to test the escape without playing a full run each time.
/// </summary>
public class DebugPanel : MonoBehaviour
{
    public SlotMachineLogic slotMachine;
    public OrganSystem organSystem;
    public ShackleSystem shackleSystem;
    public CardSystem cardSystem;

    [Tooltip("Turn off for playtest builds so testers cannot open it.")]
    public bool enableInBuilds = false;

    // Arbitrary but stable id for GUI.Window. Deliberately not GetInstanceID(),
    // which Unity 6.4 deprecated.
    const int WindowId = 0x5709B10E;

    bool _open;
    Rect _window = new Rect(20, 20, 320, 420);

    void Update()
    {
        if (!Available) return;

        Keyboard kb = Keyboard.current;
        if (kb != null && kb.f1Key.wasPressedThisFrame) _open = !_open;
    }

    bool Available => Application.isEditor || enableInBuilds;

    void OnGUI()
    {
        if (!Available || !_open) return;
        _window = GUI.Window(WindowId, _window, DrawWindow, "SPIN TO LOSE - DEBUG  [F1]");
    }

    void DrawWindow(int id)
    {
        GUILayout.Space(4);

        GUILayout.Label($"Phase: {GameState.Current}");

        if (slotMachine != null)
        {
            GUILayout.Space(6);
            GUILayout.Label($"Effective jackpot chance: {slotMachine.EffectiveChance:P1}");
            GUILayout.Label($"Pulls taken: {slotMachine.PullCount}");

            GUILayout.Label($"Base chance: {slotMachine.jackpotChance:P0}");
            slotMachine.jackpotChance = GUILayout.HorizontalSlider(slotMachine.jackpotChance, 0f, 1f);

            slotMachine.forceFirstPullSafe =
                GUILayout.Toggle(slotMachine.forceFirstPullSafe, "Force first pull safe");

            GUILayout.Space(6);
            GUILayout.Label("Rig the next pull:");
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("JACKPOT")) slotMachine.debugForceNext = SlotMachineLogic.DebugForce.Jackpot;
            if (GUILayout.Button("SAFE")) slotMachine.debugForceNext = SlotMachineLogic.DebugForce.Safe;
            if (GUILayout.Button("CLEAR")) slotMachine.debugForceNext = SlotMachineLogic.DebugForce.None;
            GUILayout.EndHorizontal();
            GUILayout.Label($"Queued: {slotMachine.debugForceNext}");
        }

        if (shackleSystem != null)
        {
            GUILayout.Space(6);
            int total = shackleSystem.shackles != null ? shackleSystem.shackles.Length : 0;
            GUILayout.Label($"Shackles: {shackleSystem.UnlockedCount} / {total}");
            if (GUILayout.Button("Open one shackle")) shackleSystem.UnlockNextShackle();
            if (GUILayout.Button("Open ALL shackles (force win)"))
            {
                int guard = 0;
                while (shackleSystem.RemainingCount > 0 && guard++ < 64)
                    shackleSystem.UnlockNextShackle();
            }
        }

        if (organSystem != null)
        {
            GUILayout.Space(6);
            GUILayout.Label($"Organs lost: {organSystem.GetLostCount()} / {organSystem.organNames.Length}");
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("Take organ")) organSystem.LoseOrgan();
            if (GUILayout.Button("Regain organ")) organSystem.RegainOrgan();
            GUILayout.EndHorizontal();
        }

        if (SacrificeSequence.Instance != null)
        {
            GUILayout.Space(6);
            GUILayout.Label("Sacrifice sequence:");
            if (GUILayout.Button("Play sacrifice VFX (no organ cost)"))
                SacrificeSequence.Instance.Play("Debug", null);
        }

        if (cardSystem != null)
        {
            GUILayout.Space(6);
            GUILayout.Label($"Cards played: {cardSystem.CardsPlayed}   Locked reel: {cardSystem.LockedReel}");
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("Offer cards")) cardSystem.OfferCards(false);
            if (GUILayout.Button("Offer SUPER")) cardSystem.OfferCards(true);
            GUILayout.EndHorizontal();
        }

        GUILayout.Space(8);
        if (GUILayout.Button("Restart scene"))
        {
            GameState.Reset();
            UnityEngine.SceneManagement.SceneManager.LoadScene(
                UnityEngine.SceneManagement.SceneManager.GetActiveScene().buildIndex);
        }

        GUI.DragWindow(new Rect(0, 0, 10000, 20));
    }
}
