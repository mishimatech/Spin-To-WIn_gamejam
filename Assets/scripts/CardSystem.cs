using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Deals the post-sacrifice card offer and applies the pick.
///
/// Fixes over the previous version:
///   - The "pick 5 random unique cards" loop walked the entire pool, so it
///     always offered every card in the pool. It is now a real subset draw.
///   - Lock Reel decremented its counter at the START of the next pull, so a
///     1-pull lock expired before the pull it was meant to protect. The tick
///     now happens after the pull resolves.
///   - The super combo card was identified by comparing a float field to 1f.
///     Card behaviour is now driven by the type, not by magic values.
///   - Weight Shift from the design doc was never implemented.
/// </summary>
public class CardSystem : MonoBehaviour
{
    public CardUI cardUI;
    public SlotMachineLogic slotMachine;
    public OrganSystem organSystem;
    public ReelController[] reels;

    [Tooltip("How many cards to fan out per offer.")]
    public int offerSize = 3;

    [Tooltip("When off, Regain Organ cards are removed from the pool.\n\n" +
             "Being able to move the lose condition backwards removes most of the run's " +
             "pressure - the balance sim shows the player becomes effectively unkillable. " +
             "See Docs/BALANCE.md.")]
    public bool allowOrganRegain = true;

    readonly List<PowerupCard> _currentOffer = new List<PowerupCard>();
    int _lockedReel = -1;
    int _lockPullsLeft = 0;

    /// <summary>Index of the currently locked reel, or -1. For the HUD.</summary>
    public int LockedReel => _lockedReel;

    /// <summary>Pulls remaining on the active reel lock. For the HUD.</summary>
    public int LockPullsLeft => _lockPullsLeft;

    /// <summary>How many cards the player has played this run. For the run summary.</summary>
    public int CardsPlayed { get; private set; }


    public void OfferCards(bool isSuper)
    {
        _currentOffer.Clear();
        // Shared with RunSimulator so the balance harness can never drift from
        // what the game actually deals.
        PowerupCard[] pool = CardLibrary.Pool(isSuper);

        if (!allowOrganRegain)
        {
            List<PowerupCard> filtered = new List<PowerupCard>(pool.Length);
            foreach (PowerupCard c in pool)
                if (c.type != CardType.RegainOrgan) filtered.Add(c);
            if (filtered.Count > 0) pool = filtered.ToArray();
        }

        // Partial Fisher-Yates: shuffle indices, take the first `offerSize`.
        List<int> indices = new List<int>();
        for (int i = 0; i < pool.Length; i++) indices.Add(i);

        int take = Mathf.Clamp(offerSize, 1, pool.Length);
        for (int i = 0; i < take; i++)
        {
            int r = Random.Range(i, indices.Count);
            (indices[i], indices[r]) = (indices[r], indices[i]);
            _currentOffer.Add(pool[indices[i]]);
        }

        string[] descs = new string[_currentOffer.Count];
        for (int i = 0; i < _currentOffer.Count; i++) descs[i] = _currentOffer[i].description;

        if (cardUI != null) cardUI.ShowCards(descs, isSuper);
        else Debug.LogError("CardSystem.cardUI is not assigned - cards cannot be shown.");
    }

    public void PlayCard(int index)
    {
        if (index < 0 || index >= _currentOffer.Count)
        {
            Debug.LogWarning($"PlayCard({index}) out of range - offer holds {_currentOffer.Count}.");
            return;
        }

        PowerupCard card = _currentOffer[index];

        switch (card.type)
        {
            case CardType.ReduceJackpot:
                slotMachine.ApplyPermanentModifier(card.value);
                break;

            case CardType.WeightShift:
                slotMachine.ApplyTemporaryModifier(card.value, Mathf.Max(1, card.duration));
                break;

            case CardType.RegainOrgan:
                int times = Mathf.Max(1, Mathf.RoundToInt(card.value));
                for (int i = 0; i < times; i++) organSystem.RegainOrgan();
                break;

            case CardType.LockReel:
                LockARandomReel(Mathf.Max(1, card.duration));
                break;
        }

        CardsPlayed++;
        Debug.Log($"Played: {card.description}  (jackpot now {slotMachine.EffectiveChance:P0})");

        _currentOffer.Clear();

        // Card selection is over - hand control back to the lever.
        if (!GameState.IsOver) GameState.Set(GameState.Phase.Idle);
    }

    void LockARandomReel(int pulls)
    {
        if (reels == null || reels.Length == 0) return;

        // Release any previous lock so two Lock Reel cards cannot strand a reel.
        ReleaseLock();

        // Prefer a reel not already sitting on the jackpot symbol, so the lock
        // actually removes the jackpot rather than guaranteeing one.
        List<int> candidates = new List<int>();
        for (int i = 0; i < reels.Length; i++)
            if (reels[i] != null && reels[i].CurrentSymbol != slotMachine.jackpotSymbol)
                candidates.Add(i);

        if (candidates.Count == 0)
        {
            // Every reel is on the jackpot symbol - nudge one off it first.
            _lockedReel = Random.Range(0, reels.Length);
            int safe = (slotMachine.jackpotSymbol + 1) % Mathf.Max(1, reels[_lockedReel].symbolCount);
            reels[_lockedReel].SnapTo(safe);
        }
        else
        {
            _lockedReel = candidates[Random.Range(0, candidates.Count)];
        }

        reels[_lockedReel].locked = true;
        _lockPullsLeft = pulls;
        Debug.Log($"Reel {_lockedReel} locked on symbol {reels[_lockedReel].CurrentSymbol} for {pulls} pull(s).");
    }

    /// <summary>Called by SlotMachineLogic after a pull has fully resolved.</summary>
    public void TickLockedReel()
    {
        if (_lockedReel < 0) return;

        _lockPullsLeft--;
        if (_lockPullsLeft <= 0) ReleaseLock();
    }

    void ReleaseLock()
    {
        if (_lockedReel < 0) return;
        if (reels != null && _lockedReel < reels.Length && reels[_lockedReel] != null)
            reels[_lockedReel].locked = false;
        Debug.Log($"Reel {_lockedReel} unlocked.");
        _lockedReel = -1;
        _lockPullsLeft = 0;
    }
}
