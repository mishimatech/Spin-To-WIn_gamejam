using UnityEngine;
using UnityEngine.Events;

/// <summary>
/// Six shackles. Unlock all six without a jackpot and the player walks out.
/// </summary>
public class ShackleSystem : MonoBehaviour
{
    public ShackleVisual[] shackles;
    public UnityEvent onWin;

    int _unlocked = 0;

    public int UnlockedCount => _unlocked;
    public int RemainingCount => shackles.Length - _unlocked;

    /// <summary>Hooked to SlotMachineLogic.onNonJackpot.</summary>
    public void UnlockNextShackle()
    {
        if (_unlocked >= shackles.Length) return;

        if (shackles[_unlocked] != null) shackles[_unlocked].Unlock();
        _unlocked++;

        Debug.Log($"Shackle {_unlocked}/{shackles.Length} open.");

        if (_unlocked >= shackles.Length)
        {
            GameState.Set(GameState.Phase.Won);
            onWin.Invoke();
        }
    }
}
