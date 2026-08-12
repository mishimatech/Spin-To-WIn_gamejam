using UnityEngine;
using UnityEngine.Events;

/// <summary>
/// Tracks what the antagonist has taken.
///
/// The old LoseOrgan fired the blackout (whose completion callback offers cards)
/// AND onGameOver in the same frame when the last organ went. The player got a
/// card fan dealt on top of the death screen, and the game kept accepting input
/// behind it. Death is now decided after the blackout, and it suppresses cards.
/// </summary>
public class OrganSystem : MonoBehaviour
{
    public string[] organNames = { "Hands", "Legs", "Intestines", "Stomach", "Lungs", "Heart" };

    public UnityEvent onGameOver;
    public UnityEvent onOrganLost;

    int _lostCount = 0;

    public void LoseOrgan()
    {
        if (_lostCount >= organNames.Length) return;

        string taken = organNames[_lostCount];
        Debug.Log($"{taken} sacrificed!");
        _lostCount++;

        bool fatal = _lostCount >= organNames.Length;

        // The on-screen sacrifice replaces the cut-to-black when it is present.
        // Falls back to the blackout so the game still resolves if the rig has
        // not been built into the scene yet.
        if (SacrificeSequence.Instance != null)
        {
            SacrificeSequence.Instance.Play(taken, () => Resolve(fatal));
            return;
        }

        if (RedBorderEffect.Instance == null)
        {
            // No effect object in the scene - do not swallow the consequence.
            Debug.LogWarning("RedBorderEffect.Instance is null; resolving organ loss without the blackout.");
            Resolve(fatal);
            return;
        }

        RedBorderEffect.Instance.TriggerEffect(() => Resolve(fatal));
    }

    void Resolve(bool fatal)
    {
        if (fatal)
        {
            GameState.Set(GameState.Phase.GameOver);
            onGameOver.Invoke();
        }
        else
        {
            // Hands off to SlotMachineLogic.ShowCardsAfterBlackout, which sets
            // the CardSelect phase.
            onOrganLost.Invoke();
        }
    }

    public void RegainOrgan()
    {
        if (_lostCount <= 0)
        {
            Debug.Log("No organs to regain.");
            return;
        }
        _lostCount--;
        Debug.Log($"{organNames[_lostCount]} regained!");
    }

    public int GetLostCount() => _lostCount;
    public int GetRemainingCount() => organNames.Length - _lostCount;
    public bool AllGone() => _lostCount >= organNames.Length;
}
