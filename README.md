# Spin to Lose

**A psychological horror slot machine where hitting the jackpot is the worst thing that can happen to you.**

Unity 6.4 · URP · Windows (Steam target)

---

## The hook

You are strapped into a chair in front of a slot machine. Six shackles hold you
down. The only way out is to pull the lever.

Every **losing** spin opens one shackle. Six losses and you walk out of the room.

Every **jackpot** brings him in, and he takes something off you — and hands you a
card in exchange. Better odds for the next pull, bought with a piece of yourself.

You are not trying to win. You are trying not to.

> Set in a world where gambling is everywhere, the antagonist lost everything to
> it. Now he collects. He is calm, clinical, and entirely reasonable about what
> he is owed.

---

## Core loop

```
        ┌─────────────────────────────────────────────┐
        │                                             │
        ▼                                             │
   PULL THE LEVER                                     │
        │                                             │
   reels spin ──► result                              │
        │                                             │
        ├── no jackpot ──► a shackle opens ───────────┤
        │                  (6 of 6 = ESCAPE)          │
        │                                             │
        └── JACKPOT ─────► he takes a body part       │
                           the machine eats it        │
                           it spits out a card ───────┘
                           (last part taken = DEAD)
```

**The trap:** the machine gets angrier the closer you get to leaving. Every
shackle you open raises the jackpot chance. The last two pulls are the worst
odds you will ever face, and by then you have very little left to trade.

---

## Design

| | |
|---|---|
| **Win** | Open all 6 shackles |
| **Lose** | Lose your last body part |
| **Base jackpot chance** | 40% |
| **Escalation** | +12% per shackle opened |
| **Body parts** | Hands → Legs → Heart |
| **Run length** | ~7–8 pulls, 4–8 minutes |

Cards are the only thing standing between you and the machine:

| Card | Effect |
|---|---|
| Reduce Jackpot | Permanent −8% to −25% |
| Weight Shift | −15% to −30% for the next 2–3 pulls |
| Lock Reel | Freezes a reel off the jackpot symbol — a jackpot becomes *impossible* |
| Regain Organ | Buys a part back (currently disabled — it removed too much pressure) |

Two or more parts gone and the offers upgrade to **SUPER** cards. The deeper in
you are, the better the deals get. That is the addiction curve, mechanised.

### Balance

Tuned with a headless Monte Carlo harness over 60,000 runs per configuration:

| | Win rate |
|---|---|
| Playing the cards well | ~49% |
| Picking at random | ~18% |

The **30-point gap** is the point — card choice decides runs, not the RNG.
Players lose at an average of 4.3 of 6 shackles, which is the intended feeling:
you die close.

Full workings in [`Docs/BALANCE.md`](Docs/BALANCE.md).

---

## Look

Reference point: *Buckshot Roulette*.

- **Posterization** — colour crushed to a handful of bands, via a URP fullscreen
  render feature
- **Low-poly, flat-shaded** — no bevels, no smoothing, no anti-aliasing
- **One harsh overhead light** plus a red/amber fill, deep shadows
- **Fixed first-person POV** — you never move, everything is at arm's reach
- **The antagonist is a backlit silhouette.** You never see his face

---

## Controls

| Input | Action |
|---|---|
| `Space` / click the lever | Pull |
| Mouse | Choose a card |
| `F1` | Debug panel (editor only) |

---

## Running it

Open the project in **Unity 6.4 (6000.4.0f1)** and load `Assets/SpinToLose.unity`.

If the scene misbehaves after a fresh clone, run these from the menu bar:

| Menu item | What it does |
|---|---|
| `Tools ▸ Spin To Lose ▸ Repair Scene` | Adds the EventSystem, fixes UI parenting, wires the lever |
| `Tools ▸ Spin To Lose ▸ Validate Scene` | Reports problems without changing anything |
| `Tools ▸ Spin To Lose ▸ Build HUD` | Builds the HUD hierarchy and wires it |
| `Tools ▸ Spin To Lose ▸ Fix Card Prefab` | Makes the whole card clickable |
| `Tools ▸ Spin To Lose ▸ Build Sacrifice Rig` | Places the sacrifice VFX anchors and materials |
| `Tools ▸ Spin To Lose ▸ Balance Simulator` | Monte Carlo harness for tuning the odds |

---

## Project layout

```
Assets/
  scripts/
    Core/           pure C#, no UnityEngine — shared with the balance simulator
    UI/             HUD, debug panel, UI bootstrap
    Sacrifice/      the jackpot payoff sequence and blood VFX
    *.cs            slot machine, reels, cards, organs, shackles
  Editor/           scene/prefab repair tools and the balance simulator window
  _shaders/         posterization fullscreen pass
  Settings/         URP render pipeline assets
Docs/
  ROADMAP.md        full-game plan and milestones
  PROTOTYPE.md      first-playable checklist
  BALANCE.md        simulation results and tuning
  MODELS.md         3D asset checklist
```

`Assets/scripts/Core/` deliberately has **no UnityEngine dependency**, so the
same card definitions and run rules drive both the game and the simulator. The
harness cannot drift from what the game actually deals.

---

## Status

Playable prototype. The loop, cards, sacrifice sequence, HUD and win/lose flow
all work end to end.

Still placeholder: the chair and shackles are primitives, the reels have no
symbol textures yet, there is no audio, and the antagonist has no visual
presence. See [`Docs/PROTOTYPE.md`](Docs/PROTOTYPE.md) for the checklist and
[`Docs/MODELS.md`](Docs/MODELS.md) for what the 3D work needs.

---

## Content warning

Body horror, dismemberment, stylised blood, and gambling as a central theme.

---

## Credits

Built by **Mishima Tech**.

Originally conceived for the Juniper Devs game jam (theme: *Spin to Win*), now in
development as a full release.
