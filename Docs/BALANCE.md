# Balance findings — 5 August 2026

Produced with `Tools ▸ Spin To Lose ▸ Balance Simulator`
(`Assets/scripts/Core/RunSimulator.cs`). 50,000–60,000 runs per data point.

The simulator shares `CardLibrary` with the live `CardSystem`, so it cannot
drift from what the game actually deals.

---

## Headline: the game currently cannot be lost

| Base jackpot chance | Random picks | Greedy picks |
|---|---|---|
| 42% (shipped) | 100.0% | 100.0% |
| 55% | 100.0% | 100.0% |
| 70% | 99.7% | 100.0% |
| **85%** | 97.5% | **100.0%** |

Raising the jackpot chance from 42% to 85% does not change the win rate at all.
It only makes runs slightly longer. **The knob everyone would reach for first
does nothing.**

### A correction to the earlier review

An earlier note in this project claimed the design was punishingly lethal,
reasoning from the ~3.8% chance of a *clean* six-loss run with no jackpot at all.

That number is correct but irrelevant. A clean run is not required — the run is
a **race**: six non-jackpots before six jackpots. Verified analytically:

| Base | P(clean run) | **P(win the race)** |
|---|---|---|
| 42% | 3.8% | **70.8%** |

At 42%, with no cards whatsoever, the player already wins 70.8% of the time.
Add cards that only ever push the odds down and it saturates at 100%.

This is exactly why the simulator exists. The intuition was confidently wrong in
the opposite direction from reality.

---

## Why it saturates

Three compounding causes:

1. **The race is symmetric (6 vs 6).** Any base chance under 50% favours the
   player by construction.
2. **Odds only ever improve.** Every jackpot hands over a card, and every card
   pushes the chance down or holds it. There is no upward pressure.
3. **`Regain Organ` moves the lose condition backwards.** The player heals
   faster than the machine takes.

Each jackpot is therefore *net positive* for the player: it costs one organ out
of six and buys a permanent odds reduction. The central threat is a reward.

---

## What actually moves the needle

**Base chance: almost nothing.** Not a difficulty dial.

**Organ count: strong.** 6→3 barely dents it (100%→97%); 3→2 collapses it
(→52%). Very non-linear and hard to tune alone.

**Escalation alone: not enough.** +14% per shackle with 6 organs still gives
99.5%. Cards outpace it.

**Escalation + fewer organs + no regain: this is the one.**

### Tuning grid — 6 shackles, 3 organs, no organ regain

Cells are `greedy% / random% [skill gap]`.

| base ⧵ escalation | 8% | 10% | 12% | 14% | 16% |
|---|---|---|---|---|---|
| 30% | 75/52 [23] | 69/40 [28] | 62/31 [32] | 56/23 [33] | 51/17 [34] |
| 35% | 69/43 [27] | 62/33 [30] | 56/24 [31] | 50/18 [32] | 46/14 [32] |
| **40%** | 62/35 [28] | 56/26 [30] | **49/18 [30]** | 44/14 [30] | 40/11 [29] |
| 45% | 56/27 [28] | 49/20 [29] | 43/14 [28] | 39/11 [28] | 35/9 [26] |
| 50% | 49/21 [28] | 41/15 [26] | 37/11 [26] | 33/9 [25] | 30/7 [23] |

---

## Recommended starting values

```
Shackles required        6
Organs                   3        (was 6)
Base jackpot chance      40%      (was 42% - barely matters)
Escalation per shackle   +12%     (was 0 - this is the new pressure)
Allow organ regain       OFF      (was on)
Cards offered            3
Force first pull safe    ON
```

Result:

| | Win rate | Pulls | Organs lost | Shackles when they die |
|---|---|---|---|---|
| Random picks | 18.4% | 6.9 | 2.81 / 3 | 3.7 / 6 |
| Greedy picks | **48.8%** | 7.6 | 2.51 / 3 | 4.3 / 6 |

**Why this shape is right:**

- A skilled player wins about half their runs — repeatable without being a
  formality.
- An unskilled player wins under 1 in 5, so the cards are visibly the reason.
- **The 30-point skill gap is the important number.** It means card choice, not
  the RNG, decides the run. That is the entire strategy layer justifying itself.
- Players lose at an average of **4.3 of 6 shackles** — they die *close*, which
  is where the tension lives.

Note the alternative that also hits the target band, 2 organs with no
escalation: greedy 30.2% but random 28.8%. A 1.4-point gap means skill is
irrelevant and the run is a coin flip. **Do not use win rate alone as the
target — always check the gap.**

---

## Applying it

`escalationPerShackle` and `allowOrganRegain` are now real fields. Set them in
the Inspector:

- `SlotMachineLogic.escalationPerShackle` → `0.12`
- `SlotMachineLogic.jackpotChance` → `0.40`
- `CardSystem.allowOrganRegain` → off
- `OrganSystem.organNames` → trim to 3 entries

`SlotMachineLogic.shackleSystem` must be wired for escalation to do anything —
`Repair Scene` assigns it automatically.

The HUD reads `EffectiveChance`, so the rising odds are visible to the player as
they escape. That feedback is doing a lot of the design work: watching the
number climb as you get closer is the tension.

---

## Caveats

- The greedy heuristic is a stand-in for a skilled human, not a real one.
  Treat it as an upper bound, and confirm against playtests.
- Model assumes one floor. Once runs span multiple floors with organs
  persisting, re-run this with the run-level numbers — the conclusions will
  change.
- Escalation is currently linear. A curve that stays flat then spikes on the
  last two shackles may feel better; the simulator can answer that once the
  shape is parameterised.
