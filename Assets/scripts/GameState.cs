using UnityEngine;

/// <summary>
/// Single source of truth for "what is the game allowed to do right now".
///
/// Before this existed, nothing gated the lever: you could hold Space during a
/// spin, during the blackout, during card selection and after death, and every
/// press queued another Pull(). That is how a single jackpot could eat several
/// organs at once.
///
/// Static so no scene wiring is required. Reset on load because static state
/// survives SceneManager.LoadScene and would otherwise leak a GameOver phase
/// into the next run.
/// </summary>
public static class GameState
{
    public enum Phase
    {
        Idle,        // waiting for the player to pull
        Spinning,    // reels are moving, result already decided
        Resolving,   // blackout / organ loss / shackle unlock playing out
        CardSelect,  // card fan is up, waiting on a pick
        GameOver,
        Won
    }

    public static Phase Current { get; private set; } = Phase.Idle;

    /// <summary>The lever only listens in Idle.</summary>
    public static bool AcceptsPull => Current == Phase.Idle;

    public static bool IsOver => Current == Phase.GameOver || Current == Phase.Won;

    public static void Set(Phase phase)
    {
        if (Current == phase) return;
        // Death and victory are terminal - nothing may walk them back except a restart.
        if (IsOver && phase != Phase.Idle) return;
        Current = phase;
    }

    /// <summary>Called by the restart path and automatically on play mode start.</summary>
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    public static void Reset()
    {
        Current = Phase.Idle;
    }
}
