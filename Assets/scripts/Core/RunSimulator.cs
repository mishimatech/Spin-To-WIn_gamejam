using System;
using System.Collections.Generic;

/// <summary>
/// Headless Monte Carlo model of a full run.
///
/// The compounding probability in this game makes intuition actively wrong. At a
/// 42% jackpot chance, the odds of a clean six-loss run with no jackpot at all
/// are about 3.5%, which means roughly four to five sacrifices per run against
/// six organs. Whether that is survivable depends entirely on how fast the cards
/// claw the odds back down - and that is not a number anyone can eyeball.
///
/// Pure C#, no UnityEngine dependency, so it runs thousands of runs in
/// milliseconds and can later move into a test assembly or CI.
///
/// Mirrors the live rules in SlotMachineLogic and CardSystem:
///   - jackpot chance is clamped to 0..1
///   - a locked reel makes a jackpot impossible for its duration
///   - the temporary modifier expires after N resolved pulls
///   - the first pull can be forced safe
///   - super cards are offered once two or more organs are gone
/// </summary>
public static class RunSimulator
{
    public struct Config
    {
        public float baseJackpotChance;
        public int shacklesRequired;
        public int organCount;
        public int offerSize;
        public bool forceFirstPullSafe;
        public Strategy strategy;

        /// <summary>
        /// Added to the jackpot chance for every shackle already opened. The
        /// machine gets angrier the closer the player gets to leaving. Without
        /// this the run is a symmetric race the player wins by construction.
        /// </summary>
        public float escalationPerShackle;

        /// <summary>
        /// When false, RegainOrgan cards are dropped from the pool. Being able
        /// to move the lose condition backwards removes most of the pressure.
        /// </summary>
        public bool allowOrganRegain;

        public static Config Default => new Config
        {
            baseJackpotChance = 0.42f,
            shacklesRequired = 6,
            organCount = 6,
            offerSize = 3,
            forceFirstPullSafe = true,
            strategy = Strategy.Greedy,
            escalationPerShackle = 0f,
            allowOrganRegain = true
        };
    }

    /// <summary>
    /// Random brackets the floor (a player who does not understand the cards),
    /// Greedy brackets the ceiling (a player who always takes the best option).
    /// The real win rate sits between them.
    /// </summary>
    public enum Strategy { Random, Greedy }

    public struct RunResult
    {
        public bool Won;
        public int ShacklesOpened;
        public int OrgansLost;
        public int Pulls;
        public int CardsPlayed;
        public float FinalChance;
    }

    public struct Summary
    {
        public int Runs;
        public float WinRate;
        public float AveragePulls;
        public float AverageOrgansLost;
        public float AverageShacklesOnLoss;
        public float AverageFinalChance;
        public int[] ShackleHistogram;   // index = shackles opened at run end
    }

    public static RunResult SimulateRun(Config config, Random rng)
    {
        float permanentChance = config.baseJackpotChance;
        float tempMod = 0f;
        int tempPullsLeft = 0;
        int lockPullsLeft = 0;

        int shackles = 0;
        int organsLost = 0;
        int pulls = 0;
        int cardsPlayed = 0;

        // Hard ceiling so a pathological config cannot hang the editor.
        const int MaxPulls = 10000;

        while (shackles < config.shacklesRequired && organsLost < config.organCount && pulls < MaxPulls)
        {
            pulls++;

            float effective = Clamp01(permanentChance + tempMod + shackles * config.escalationPerShackle);

            // A reel locked to a non-jackpot symbol removes the jackpot outright.
            bool jackpot = lockPullsLeft <= 0 && rng.NextDouble() < effective;
            if (config.forceFirstPullSafe && pulls == 1) jackpot = false;

            // Modifiers tick after the pull resolves, matching SlotMachineLogic.
            if (tempPullsLeft > 0)
            {
                tempPullsLeft--;
                if (tempPullsLeft == 0) tempMod = 0f;
            }
            if (lockPullsLeft > 0) lockPullsLeft--;

            if (!jackpot)
            {
                shackles++;
                continue;
            }

            organsLost++;
            if (organsLost >= config.organCount) break;   // dead, no card offered

            // Offer and play a card.
            bool isSuper = organsLost >= 2;
            List<PowerupCard> offer = DrawOffer(
                FilterPool(CardLibrary.Pool(isSuper), config.allowOrganRegain), config.offerSize, rng);
            PowerupCard pick = config.strategy == Strategy.Greedy
                ? PickGreedy(offer, permanentChance, organsLost, config.organCount)
                : offer[rng.Next(offer.Count)];

            cardsPlayed++;

            switch (pick.type)
            {
                case CardType.ReduceJackpot:
                    permanentChance += pick.value;
                    break;
                case CardType.WeightShift:
                    tempMod = pick.value;
                    tempPullsLeft = Math.Max(1, pick.duration);
                    break;
                case CardType.RegainOrgan:
                    organsLost = Math.Max(0, organsLost - Math.Max(1, (int)Math.Round(pick.value)));
                    break;
                case CardType.LockReel:
                    lockPullsLeft = Math.Max(1, pick.duration);
                    break;
            }
        }

        return new RunResult
        {
            Won = shackles >= config.shacklesRequired,
            ShacklesOpened = shackles,
            OrgansLost = organsLost,
            Pulls = pulls,
            CardsPlayed = cardsPlayed,
            FinalChance = Clamp01(permanentChance)
        };
    }

    public static Summary Simulate(Config config, int runs, int seed = 12345)
    {
        Random rng = new Random(seed);

        int wins = 0;
        long totalPulls = 0, totalOrgans = 0, totalCards = 0;
        double totalFinalChance = 0;
        long lossShackles = 0;
        int losses = 0;
        int[] histogram = new int[config.shacklesRequired + 1];

        for (int i = 0; i < runs; i++)
        {
            RunResult r = SimulateRun(config, rng);

            if (r.Won) wins++;
            else { losses++; lossShackles += r.ShacklesOpened; }

            totalPulls += r.Pulls;
            totalOrgans += r.OrgansLost;
            totalCards += r.CardsPlayed;
            totalFinalChance += r.FinalChance;

            int bucket = Math.Min(r.ShacklesOpened, config.shacklesRequired);
            histogram[bucket]++;
        }

        return new Summary
        {
            Runs = runs,
            WinRate = runs == 0 ? 0f : (float)wins / runs,
            AveragePulls = runs == 0 ? 0f : (float)totalPulls / runs,
            AverageOrgansLost = runs == 0 ? 0f : (float)totalOrgans / runs,
            AverageShacklesOnLoss = losses == 0 ? 0f : (float)lossShackles / losses,
            AverageFinalChance = runs == 0 ? 0f : (float)(totalFinalChance / runs),
            ShackleHistogram = histogram
        };
    }

    static PowerupCard[] FilterPool(PowerupCard[] pool, bool allowOrganRegain)
    {
        if (allowOrganRegain) return pool;

        List<PowerupCard> filtered = new List<PowerupCard>(pool.Length);
        foreach (PowerupCard c in pool)
            if (c.type != CardType.RegainOrgan) filtered.Add(c);

        return filtered.Count > 0 ? filtered.ToArray() : pool;
    }

    /// <summary>Partial Fisher-Yates, matching CardSystem.OfferCards.</summary>
    static List<PowerupCard> DrawOffer(PowerupCard[] pool, int offerSize, Random rng)
    {
        int[] indices = new int[pool.Length];
        for (int i = 0; i < pool.Length; i++) indices[i] = i;

        int take = Math.Max(1, Math.Min(offerSize, pool.Length));
        List<PowerupCard> offer = new List<PowerupCard>(take);

        for (int i = 0; i < take; i++)
        {
            int r = rng.Next(i, indices.Length);
            (indices[i], indices[r]) = (indices[r], indices[i]);
            offer.Add(pool[indices[i]]);
        }
        return offer;
    }

    /// <summary>
    /// A reasonable "skilled player" heuristic: take an organ back when death is
    /// close, otherwise take the largest permanent odds reduction. Temporary
    /// effects are valued lower because they expire.
    /// </summary>
    static PowerupCard PickGreedy(List<PowerupCard> offer, float chance, int organsLost, int organCount)
    {
        PowerupCard best = offer[0];
        float bestScore = float.MinValue;

        bool desperate = organsLost >= organCount - 2;

        foreach (PowerupCard card in offer)
        {
            float score;
            switch (card.type)
            {
                case CardType.ReduceJackpot:
                    score = -card.value * 100f;                 // permanent, full value
                    break;
                case CardType.WeightShift:
                    score = -card.value * 100f * 0.35f;         // expires, discounted
                    break;
                case CardType.LockReel:
                    score = chance * 100f * card.duration * 0.5f;
                    break;
                case CardType.RegainOrgan:
                    score = desperate ? 1000f : Math.Max(1, (int)card.value) * 8f;
                    break;
                default:
                    score = 0f;
                    break;
            }

            if (score > bestScore) { bestScore = score; best = card; }
        }
        return best;
    }

    static float Clamp01(float v) => v < 0f ? 0f : v > 1f ? 1f : v;
}
