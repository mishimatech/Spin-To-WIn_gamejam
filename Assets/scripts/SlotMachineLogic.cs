using System.Collections;
using UnityEngine;
using UnityEngine.Events;

/// <summary>
/// The pull -> spin -> resolve pipeline.
///
/// The old flow rolled the dice, invoked onJackpot/onNonJackpot immediately,
/// and only then started a cosmetic reel spin. The player was told the outcome
/// a full 1.2 seconds before the reels stopped, and the reels showed something
/// unrelated to it. This version decides the symbols first, drives the reels to
/// those symbols, waits for them to settle, and only then applies consequences.
/// </summary>
public class SlotMachineLogic : MonoBehaviour
{
    [Range(0f, 1f)]
    [Tooltip("Base chance the reels land on a jackpot. Jackpot is BAD for the player.")]
    public float jackpotChance = 0.42f;

    public ReelController[] reels;

    [Tooltip("Which symbol index counts as the jackpot when all reels match it.")]
    public int jackpotSymbol = 0;

    [Tooltip("Force the very first pull of a run to be a non-jackpot, so the first " +
             "thing the player ever sees is a shackle opening. This is how the " +
             "inverted 'winning is losing' rule gets taught without a tutorial.")]
    public bool forceFirstPullSafe = true;

    [Header("Timing")]
    public float reelStagger = 0.15f;
    public float spinTime = 1.2f;
    [Tooltip("Beat between the last reel stopping and the consequence landing.")]
    public float resolveDelay = 0.35f;

    [Header("Audio")]
    public AudioClip pullSound, jackpotSound, loseSound;

    public UnityEvent onJackpot, onNonJackpot;

    [Header("Escalation")]
    [Tooltip("Added to the jackpot chance for every shackle already opened - the machine " +
             "gets angrier the closer the player is to leaving.\n\n" +
             "Without this the run is a symmetric race to 6 that the player wins by " +
             "construction: the balance sim shows a 100% win rate at every base chance, " +
             "even 85%. Escalation is what creates the pressure. See Docs/BALANCE.md.")]
    [Range(0f, 0.3f)]
    public float escalationPerShackle = 0f;

    public OrganSystem organSystem;
    public CardSystem cardSystem;
    [Tooltip("Needed for escalation. Wire it, or Repair Scene will find it for you.")]
    public ShackleSystem shackleSystem;

    float _permMod = 0f;
    float _tempMod = 0f;
    int _tempPullsLeft = 0;
    AudioSource _audio;

    /// <summary>Current effective jackpot chance, clamped. Feed this to the odds display.</summary>
    public float EffectiveChance =>
        Mathf.Clamp01(jackpotChance + _permMod + _tempMod + EscalationBonus);

    /// <summary>How much the opened shackles have raised the odds.</summary>
    public float EscalationBonus =>
        shackleSystem != null ? shackleSystem.UnlockedCount * escalationPerShackle : 0f;

    /// <summary>How many pulls the player has taken this run. Shown on the run summary.</summary>
    public int PullCount { get; private set; }

    /// <summary>Pulls remaining on the active Weight Shift, for the HUD. 0 when inactive.</summary>
    public int TempModifierPullsLeft => _tempPullsLeft;

    /// <summary>Signed temporary modifier currently applied, for the HUD.</summary>
    public float TempModifier => _tempMod;

    public enum DebugForce { None, Jackpot, Safe }

    /// <summary>Set by DebugPanel to rig the next pull. Not serialized - never ships set.</summary>
    [System.NonSerialized] public DebugForce debugForceNext = DebugForce.None;

    void Awake()
    {
        _audio = GetComponent<AudioSource>();
        if (_audio == null) _audio = gameObject.AddComponent<AudioSource>();
        _audio.playOnAwake = false;
    }

    /// <summary>Hooked to LeverController.onLeverPull in the scene.</summary>
    public void Pull()
    {
        if (!GameState.AcceptsPull) return;   // guards spin, blackout, card select and death
        StartCoroutine(PullRoutine());
    }

    IEnumerator PullRoutine()
    {
        GameState.Set(GameState.Phase.Spinning);
        Play(pullSound);

        bool jackpot = RollJackpot();
        if (forceFirstPullSafe && PullCount == 0) jackpot = false;

        // Debug panel override, consumed after one pull.
        if (debugForceNext == DebugForce.Jackpot) jackpot = true;
        else if (debugForceNext == DebugForce.Safe) jackpot = false;
        debugForceNext = DebugForce.None;

        PullCount++;

        int[] result = BuildResult(jackpot);

        // Drive every reel, then wait for all of them.
        for (int i = 0; i < reels.Length; i++)
        {
            if (reels[i] == null) continue;
            StartCoroutine(reels[i].SpinTo(result[i], i * reelStagger, spinTime));
        }
        float total = spinTime + reelStagger * Mathf.Max(0, reels.Length - 1);
        yield return new WaitForSeconds(total);
        yield return new WaitForSeconds(resolveDelay);

        // Modifier bookkeeping happens for the pull that just resolved, not the next one.
        if (_tempPullsLeft > 0)
        {
            _tempPullsLeft--;
            if (_tempPullsLeft == 0) _tempMod = 0f;
        }
        if (cardSystem != null) cardSystem.TickLockedReel();

        GameState.Set(GameState.Phase.Resolving);

        if (jackpot)
        {
            Play(jackpotSound);
            onJackpot.Invoke();
            // OrganSystem drives the blackout and decides whether this was fatal.
            if (organSystem != null) organSystem.LoseOrgan();
        }
        else
        {
            Play(loseSound);
            onNonJackpot.Invoke();
            // Shackle unlock is instant, so hand control straight back unless
            // that unlock was the sixth one and ShackleSystem declared a win.
            if (!GameState.IsOver) GameState.Set(GameState.Phase.Idle);
        }
    }

    bool RollJackpot()
    {
        // A reel locked onto a non-jackpot symbol makes a jackpot physically
        // impossible. This is what the Lock Reel card is actually buying.
        for (int i = 0; i < reels.Length; i++)
            if (reels[i] != null && reels[i].locked && reels[i].CurrentSymbol != jackpotSymbol)
                return false;

        return Random.value < EffectiveChance;
    }

    /// <summary>Turns the decided outcome into concrete per-reel symbols.</summary>
    int[] BuildResult(bool jackpot)
    {
        int[] result = new int[reels.Length];
        int symbolCount = (reels.Length > 0 && reels[0] != null) ? reels[0].symbolCount : 8;

        for (int i = 0; i < reels.Length; i++)
        {
            if (reels[i] != null && reels[i].locked)
            {
                result[i] = reels[i].CurrentSymbol;   // locked reels do not move
                continue;
            }
            result[i] = jackpot ? jackpotSymbol : Random.Range(0, symbolCount);
        }

        // A losing spin must not accidentally read as a jackpot.
        if (!jackpot && AllJackpot(result))
        {
            for (int i = 0; i < result.Length; i++)
            {
                if (reels[i] != null && reels[i].locked) continue;
                result[i] = (jackpotSymbol + 1) % symbolCount;
                break;
            }
        }
        return result;
    }

    bool AllJackpot(int[] result)
    {
        for (int i = 0; i < result.Length; i++)
            if (result[i] != jackpotSymbol) return false;
        return result.Length > 0;
    }

    void Play(AudioClip clip)
    {
        if (clip != null && _audio != null) _audio.PlayOneShot(clip);
    }

    /// <summary>Hooked to OrganSystem.onOrganLost - fires after the blackout finishes.</summary>
    public void ShowCardsAfterBlackout()
    {
        if (GameState.IsOver) return;          // never deal cards over the death screen
        if (cardSystem == null || organSystem == null) return;

        bool isSuper = organSystem.GetLostCount() >= 2;
        GameState.Set(GameState.Phase.CardSelect);
        cardSystem.OfferCards(isSuper);
    }

    public void ApplyPermanentModifier(float delta) => _permMod += delta;

    public void ApplyTemporaryModifier(float delta, int pulls)
    {
        _tempMod = delta;
        _tempPullsLeft = pulls;
    }

    /// <summary>
    /// Kept only so the existing onJackpot/onNonJackpot wiring in SpinToLose.unity
    /// still resolves to a real method. Spinning is now owned by PullRoutine, so
    /// this deliberately does nothing - calling it would double-spin the reels.
    /// Safe to remove from both UnityEvents in the Inspector.
    /// </summary>
    public void TriggerReels() { }
}
