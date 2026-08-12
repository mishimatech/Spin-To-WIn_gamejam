# First Playable Prototype — TODO

**Goal:** a build you can hand to someone who has never seen the game, with no
explanation from you, and they will understand the inverted premise, finish or
lose a run, and tell you something useful afterwards.

Placeholder art is fine. **Unreadable is not.** That is the whole bar.

Target: 3–4 weeks part-time.
Tags: `[CODE]` `[3D]` `[AUDIO]` `[DESIGN]`

---

## The two things that make the game currently unplayable

### 1. The reels have no symbols

There are **zero texture files in the project** — no PNG, JPG, TGA or PSD outside
the TextMesh Pro samples. The three reel cylinders are untextured meshes.

The slot machine is the entire game and right now it is three blank tubes. The
fix that makes the reels land on the correct result is invisible until symbols
exist to land on.

### 2. The player has no idea what is happening

There is no HUD of any kind. Nothing on screen tells the player:

- how many shackles are open (the win condition)
- how many organs are left (the lose condition)
- what the current jackpot chance is (the entire strategy layer)
- what a card actually did after they picked it

Every card in the game modifies a number the player cannot see.

Everything below is ordered around fixing those two problems first.

---

## P0 — Blocks "playable at all"

- [ ] **Run `Tools ▸ Spin To Lose ▸ Repair Scene`** `[CODE]`
      Adds the missing EventSystem. Until this runs, no button in the project works.
      Then run `Validate Scene` and confirm it reports all-clear.

- [ ] **Reel symbol sheet — 8 symbols** `[3D]`
      Aseprite, one texture, 8 symbols in a vertical strip. One is the jackpot
      symbol and must be instantly distinguishable — different colour AND
      different silhouette, not just a different icon.
      Suggested set: `7 (jackpot) · cherry · bell · bar · skull · eye · coin · clover`
      ~2–3 hours including a first pass at readability.

- [ ] **UV the reel cylinders to the strip** `[3D]`
      8 equal bands around the cylinder, matching `ReelController.symbolCount = 8`.
      Symbol index 0 must be the one facing the camera at zero rotation — the code
      treats that as symbol 0 and everything else derives from it.
      **Verify by setting `jackpotSymbol` and watching a forced jackpot land.**

- [ ] **Machine + room materials** `[3D]`
      Flat colours are enough. Right now everything is default grey or `BrightGreen`.
      The posterize pass is already wired into `PC_Renderer` and working, so this
      is just base colours — 1–2 hours.

- [ ] **HUD: shackles remaining** `[CODE]` `[DESIGN]`
      `SHACKLES ●●●○○○` or `4 / 6 OPEN`. The single most important number in the game.
      `ShackleSystem.UnlockedCount` and `.RemainingCount` are already exposed.

- [ ] **HUD: organs remaining** `[CODE]` `[DESIGN]`
      A body diagram with taken parts struck out reads better than a number, but a
      list of the six names with lost ones greyed is fine for a prototype.
      `OrganSystem.GetRemainingCount()` and `organNames` are exposed.

- [ ] **HUD: current jackpot chance** `[CODE]`
      `SlotMachineLogic.EffectiveChance` is exposed for exactly this.
      **Build it screen-space first.** The design doc wants this diegetic on the
      machine face, and it should end up there — but do not pay the diegetic tax
      before you know what information the player actually needs.

- [ ] **Teach the inverted rule in the first 20 seconds** `[DESIGN]` `[CODE]`
      This is the make-or-break of the whole concept. If someone does not grasp
      "winning is losing" almost immediately, they read the game as broken.
      Cheapest effective version:
      1. Title card: *"Six losses and you walk out. Hit the jackpot and he takes something."*
      2. **Force the first pull to be a non-jackpot** regardless of the roll, so the
         first thing the player ever sees is a shackle popping open.
      3. Put `DO NOT WIN` physically on the machine face.
      Add a `bool forceFirstPullSafe` to `SlotMachineLogic` — a few lines.

---

## P1 — Blocks "feels like a game rather than a test scene"

- [ ] **Placeholder audio — 10 clips** `[AUDIO]`
      Silence reads as "broken build" to a playtester more than bad audio does.
      Rough recordings are completely fine at this stage.
      `lever pull · reel spin loop · reel stop ×3 · shackle open · jackpot jingle ·
      sacrifice thud · card draw · card play · room hum`
      `pullSound`, `jackpotSound` and `loseSound` fields already exist on
      `SlotMachineLogic` and now actually play — just drop clips in.
      Export **.wav or .ogg**, never .mp3.

- [ ] **Antagonist presence during the sacrifice** `[3D]` `[AUDIO]` `[CODE]`
      Right now a jackpot is a blackout with nobody in it, which lands as a bug
      rather than a threat. Minimum viable version: a backlit silhouette plane,
      footsteps approaching, one voice line, blackout, footsteps leaving.
      No model or animation needed for a prototype — the doc is right that the
      silhouette is scarier anyway.

- [ ] **Main menu scene** `[CODE]`
      `PLAY / SETTINGS / QUIT`. Needed so testers can restart without you.
      Add to Build Settings before `SpinToLose.unity`.
      **Note:** `Restart()` reloads the *active* scene by build index, so adding a
      menu at index 0 is safe — it will not break the restart buttons.

- [ ] **Pause menu** `[CODE]`
      Esc → resume / restart / quit to menu. Testers will get stuck otherwise.

- [ ] **Volume slider** `[CODE]`
      One master slider. Costs 20 minutes and its absence is the most common
      complaint on any prototype build.

- [ ] **Card readability pass** `[DESIGN]` `[CODE]`
      Show the *consequence*, not just the effect: `-10% jackpot` should read
      `JACKPOT 42% → 32%`. Players cannot evaluate a modifier against a number
      they were never shown.

- [ ] **Run summary screen** `[CODE]` `[DESIGN]`
      On win or death: shackles opened, organs lost, pulls taken, cards played,
      final odds. This is where most of your playtest data comes from, and it
      costs almost nothing.

---

## P2 — Makes the prototype worth testing

- [ ] **Debug / tuning panel** `[CODE]`
      Toggle with F1: live sliders for base jackpot chance, shackle count and
      organ count, plus buttons to force a jackpot and force a win.
      You will use this constantly during balance work. Build it early.

- [ ] **Monte Carlo balance check** `[CODE]` `[DESIGN]`
      Before tuning by feel, get the actual numbers. At 42% jackpot the odds of a
      clean 6-loss run with no jackpot at all are ~3.5%, meaning ~4–5 sacrifices
      per run against 6 organs. Run 10k simulated runs and print the win rate.
      A standalone C# console project or a Python script is fine — it does not
      need to be in Unity yet.
      **Do this before the reel art lands**, so tuning does not block on it.

- [ ] **Camera framing pass** `[3D]` `[CODE]`
      Fixed POV, machine and shackles both legible in frame. Check at 16:9 and
      21:9. Currently only one camera angle exists.

- [ ] **Screen shake and blackout intensity tuning** `[DESIGN]`
      Now exposed on `RedBorderEffect` (`shakeDuration`, `shakeMagnitude`,
      `blackoutDuration`). The current 1s blackout will likely feel long once
      audio is in.

- [ ] **Windows build + test outside the editor** `[CODE]`
      Test the actual build, not Play Mode. Do this once in week 1, not at the
      end — build-only failures are the classic late surprise.

---

## Explicitly NOT in the prototype

Cut these to protect the schedule. They belong in M1/M2 of the roadmap.

- Implants (the merged organ/powerup system) — prototype uses the current cards
- Multiple floors — one room, one machine
- Meta-progression, save system, unlocks
- ScriptableObject content pipeline — hardcoded cards are fine for now
- Deck building
- Machine or antagonist variants
- Localization, Steam integration, achievements
- The "open the machine" minigame
- Intro cutscene — a title card is enough

---

## Suggested order

**Week 1 — make it readable**
Repair Scene · HUD (all three readouts) · forced-safe first pull · debug panel · Monte Carlo

**Week 2 — make it look like a slot machine**
Reel symbols · UVs · materials · camera framing

**Week 3 — make it feel like a threat**
Placeholder audio · antagonist sequence · card readability · blackout tuning

**Week 4 — make it testable by strangers**
Main menu · pause · volume · run summary · Windows build · **5 external playtests**

---

## How you know the prototype is done

Sit five people down who have never seen it. Say nothing. Watch.

- [ ] All five work out that the jackpot is bad without being told
- [ ] All five can say how close they are to escaping at any point
- [ ] All five understand what a card did after playing it
- [ ] A run takes 4–8 minutes
- [ ] At least one person asks to play again

If the first box fails, the concept needs a rework, not more content. That is
exactly what a prototype is for and it is much cheaper to learn now.
