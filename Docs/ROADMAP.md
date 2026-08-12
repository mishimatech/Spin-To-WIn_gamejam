# Spin to Lose — Full Game Roadmap

**Target:** Steam, paid, 9–12 months (launch window ~June 2027)
**Shape:** Roguelike runs with a story frame
**Written:** 5 August 2026

Discipline tags: `[CODE]` `[3D]` `[AUDIO]` `[DESIGN]` `[PROD]`
Team is in flux, so every task carries a tag — slot people in as they arrive.

---

## 0. Where the project actually stands

Honest read after auditing the Unity project:

| | Status |
|---|---|
| Core loop | Works, now that the reels and the RNG agree with each other |
| Card system | Functional but hardcoded in C# arrays — non-programmers cannot author content |
| Scene structure | One scene, everything wired by Inspector UnityEvents |
| Save system | None |
| Version control | Git + GitHub (`mishimatech/stw`), `.gitignore` and `.gitattributes` in place. **LFS is declared but not actually in use** — see §5 |
| Settings / audio / menus | None |
| Art | One slot machine FBX, grey-box room, no textures |
| Audio | Zero clips. `pullSound`/`jackpotSound`/`loseSound` were declared but never played (now they are) |
| Compile time | 42 seconds — no assembly definitions |
| Junk in repo | TextMesh Pro Examples & Extras (~5 MB), `_Recovery/0.unity`, unused `SampleScene.unity` |

What was fixed this session is listed in `Docs/FIXES-2026-08-05.md`. The rest of this
document is everything still ahead.

---

## 1. The design change that matters most

The jam design has two separate systems bolted together: you lose an organ, and
separately you get given a card. **Merge them.**

- **Implants** — permanent, passive, last the whole run. When the antagonist
  takes a body part, they replace it with something mechanical. The prosthetic
  hand pulls the lever harder; the glass eye reads one reel early; the brass
  lung lets you survive one extra sacrifice. Losing a part and gaining power
  become *the same event*, which is exactly what the premise promises.
- **Cards** — consumable, tactical, played before a specific pull. Drawn from a
  deck you build across the run.

Two power currencies, one readable rule, and it comes straight out of the
existing fiction rather than being layered on top of it.

### Run structure

```
RUN
 └─ FLOOR 1 ──► FLOOR 2 ──► FLOOR 3 ... ──► ESCAPE
     │  chair + machine + antagonist
     │  open N shackles without hitting a jackpot
     │  each jackpot = organ taken, implant offered
     └─ between floors: shop / dialogue beat / deck edit
```

**Organs persist across the whole run**, not per floor. That is the run-level
health bar and the thing that makes a run tense by floor 4. Death returns you
to the menu; meta-progression unlocks carry over.

Escalation levers per floor: more shackles required, higher base jackpot chance,
machine variants (4 reels, cursed symbols, a reel that re-spins), and antagonist
variants that change a rule outright.

**Open design question to resolve in M1:** does a run end at a fixed floor count
(tight, authorable, ~40 min) or continue endlessly with a score (replayable but
shapeless)? Recommendation: fixed 8 floors for the main run, endless unlocked
after the first win.

---

## 2. Architecture — what has to change before content can scale

The current code cannot carry a roguelike. Five structural changes, in order.

### 2.1 Split the model from the view `[CODE]`

Right now `SlotMachineLogic` owns the odds maths, the reel animation timing, the
audio and the state transitions. Extract a pure-C# core with **no UnityEngine
dependency**:

```
SpinToLose.Core/          (asmdef, no Unity references)
  RunState.cs             organs, deck, implants, floor index, seed
  FloorState.cs           shackles, machine config, pulls taken
  MachineModel.cs         odds, symbol generation, result resolution
  CardEffect.cs           pure functions over RunState
```

This is what makes the balance problem tractable — see §3.

### 2.2 Data-driven content via ScriptableObjects `[CODE]` `[DESIGN]`

Cards currently live in `readonly PowerupCard[]` arrays inside `CardSystem.cs`.
Every new card is a code change and a recompile. Replace with:

- `CardDefinition` — id, name, rarity, art, cost, effect graph
- `ImplantDefinition` — replaces which organ, passive modifiers, drawbacks
- `MachineDefinition` — reel count, symbol set, base odds, special rules
- `AntagonistDefinition` — dialogue table, rule modifier, model, voice bank
- `FloorDefinition` — shackle count, machine, antagonist, loot table

Once this lands, a designer authors content in the Inspector and never opens
Visual Studio. **This is the single highest-leverage refactor in the project**
and it gates the entire content pipeline.

### 2.3 Assembly definitions `[CODE]`

Four asmdefs: `Core` (no Unity), `Game`, `Editor`, `Tests`. Fixes the 42-second
compile, and the compiler starts *enforcing* the model/view boundary rather than
you having to remember it.

### 2.4 Replace Inspector-wired UnityEvents with a typed event bus `[CODE]`

The current wiring (`onJackpot` → `TriggerReels`, `onOrganLost` →
`ShowCardsAfterBlackout`) is invisible to code review, silently breaks when a
method is renamed, and cannot be unit-tested. It already caused one bug: the
reel-spin call is wired into two separate events. A static typed event bus or
plain C# events on the core objects fixes all three problems.

### 2.5 Scene structure `[CODE]`

```
Boot          → loads settings, save data, then MainMenu
MainMenu      → new run / continue / settings / credits
Run           → persistent: HUD, audio, run state, post-processing
  Floor_XX    → loaded additively, unloaded on floor complete
```

Currently everything lives in one scene, which makes floor transitions and any
kind of parallel art work impossible.

---

## 3. Solve the balance problem with a simulator, not playtests `[CODE]` `[DESIGN]`

Flagged when reviewing the playbook and it still applies, harder, at roguelike
scale. At 42% jackpot, a clean 6-loss floor happens ~3.5% of the time — so
roughly 4–5 sacrifices per floor. Across 8 floors with organs persisting, the
naive numbers kill the player on floor 2 every single time.

Once §2.1 lands, `Core` has no Unity dependency, so:

- **Headless Monte Carlo harness** — 100k runs, report win rate, average floor
  reached, average run length, and death cause distribution.
- Run it in CI on every change to a card or a curve.
- Target: ~25–30% win rate for a skilled player on the default difficulty.

Ten minutes of compute replaces a month of guessing. Do not tune this game by
feel — the compounding probability makes intuition actively wrong.

---

## 4. Systems still to build

### 4.1 Non-negotiable for a paid Steam release `[CODE]`

- [ ] Save / continue — run state + meta-progression, JSON, atomic writes
- [ ] Settings menu — master/music/SFX volume, resolution, fullscreen, quality
- [ ] Input rebinding — the `InputSystem_Actions.inputactions` asset exists, unused
- [ ] Full controller support (Steam Input) — currently keyboard + mouse only
- [ ] Pause menu
- [ ] Steamworks integration — achievements, cloud saves, rich presence
- [ ] Localization — English plus at least ES/DE/FR/ZH/RU for wishlist reach
- [ ] Accessibility — screen shake toggle, photosensitivity mode (the red flash
      and the flicker are both risks), subtitle size, colourblind-safe reel symbols
- [ ] Content warning on first launch and on the store page
- [ ] Credits screen
- [ ] Analytics for balance telemetry (opt-in)

### 4.2 Gameplay systems `[CODE]` `[DESIGN]`

- [ ] Run manager — floor progression, seeding, run summary screen
- [ ] Implant system (replaces the current one-shot card grant)
- [ ] Deck system — draw, hand, discard, deck editing between floors
- [ ] Shop / between-floor choice node
- [ ] Meta-progression — unlock new cards, implants, starting loadouts
- [ ] Machine variants — 4-reel, cursed symbol, re-spin reel, rigged
- [ ] Antagonist variants — each changes one rule
- [ ] "Open the machine" minigame — cut from the jam, worth reviving at full scope
- [ ] Difficulty tiers (post-launch-proof: build the hooks now)
- [ ] Daily seed run
- [ ] Statistics tracking

### 4.3 Art `[3D]`

- [ ] Art bible — lock the posterized / low-poly / VHS language properly
- [ ] Modular room kit so floors can be assembled, not hand-built
- [ ] 6–8 distinct rooms
- [ ] 4+ machine variants
- [ ] 3–4 antagonist silhouettes with idle/enter/take animations
- [ ] Implant visuals — the player's own arm changes across a run, visible in POV
- [ ] Reel symbol sets (Aseprite) — one per machine variant
- [ ] Card art — 40–60 pieces. **Biggest single art cost in the project.**
      Budget for a consistent template so it is layout + icon, not 60 illustrations
- [ ] UI art pass — menus, HUD, run summary
- [ ] Lighting pass per room
- [ ] Steam capsule art, screenshots, trailer

### 4.4 Audio `[AUDIO]`

- [ ] Everything. There are currently zero audio files in the project.
- [ ] SFX library — lever, reel spin/stop ×3, shackle, jackpot jingle, sacrifice,
      card draw/play, machine hum, footsteps
- [ ] Adaptive music — layers that build with floor number
- [ ] Antagonist VO — several hundred lines across variants, needs a real actor
      or a very good processed take
- [ ] Audio middleware decision: FMOD or Wwise. At this scope, worth it. Free
      for indie under revenue thresholds; both need a `[CODE]` integration task
- [ ] Mix pass, loudness normalisation, ducking

### 4.5 Production `[PROD]`

- [ ] **Git repository with LFS — do this today, before anything else**
- [ ] `.gitignore` (Unity template), `.gitattributes` for LFS + Unity Smart Merge
- [ ] Force text serialization in Editor settings (already on by default in 6.x, verify)
- [ ] Branch + PR workflow now that the team is changing
- [ ] CI: build + test on push (GitHub Actions + GameCI)
- [ ] Steamworks account, $100 fee, store page up early for wishlists
- [ ] Capsule art and trailer — budget real time, they sell the game
- [ ] Press kit, Next Fest application
- [ ] Contracts / rev-share agreement with new team members **before** they
      contribute assets. Get this in writing early; it is much harder later.
- [ ] Asset licence ledger — track every third-party asset and its licence

---

## 5. Cleanup, in the first week `[CODE]`

- [ ] **Finish the LFS migration.** `.gitattributes` declares LFS for `*.fbx *.png
      *.ttf *.psd` etc, but `git lfs ls-files` returns **zero** — every binary in
      the initial commit went in as a raw git blob. Git now reports 33 files as
      modified purely because it wants to rewrite them as LFS pointers.
      Fix with `git lfs migrate import --include="*.fbx,*.png,*.jpg,*.psd,*.ttf,*.wav"`
      (rewrites history — coordinate with the team before running it, everyone
      must re-clone afterwards).
- [ ] **Settle line endings.** `Assets/scripts/ScreenShake.cs` shows as fully
      rewritten when the diff is pure CRLF churn. Run `git add --renormalize .`
      once, in its own commit, so real diffs stop being buried.
- [ ] Remove the stray extension-less `Assets/material/Slot_Machine_Model` (38 KB)
- [ ] Delete `Assets/TextMesh Pro/Examples & Extras/` (~5 MB, ships nothing)
- [ ] Delete `Assets/_Recovery/0.unity` and `Assets/Scenes/SampleScene.unity`
- [ ] Delete `Assets/TutorialInfo/` and `Readme.asset` (URP template leftovers)
- [ ] Rename `Assets/material/` → `Assets/Art/Models/` — it holds FBX, not materials
- [ ] Set company/product name (currently `DefaultCompany` / `stw`)
- [ ] Consistent folder convention: `Art/ Audio/ Code/ Data/ Scenes/ Settings/`
- [ ] Remove the leftover `TriggerReels` calls from `onJackpot` / `onNonJackpot`
      in the Inspector (the method is now a deliberate no-op, but the wiring is noise)

---

## 6. Milestones

### M0 — Foundations · August 2026
Git + LFS, cleanup, asmdefs, CI. `[PROD]` `[CODE]`
**Exit:** repo is clean, compiles in under 10s, CI green, everyone can pull it.

### M1 — Core refactor · September–October 2026
Model/view split, ScriptableObject content, event bus, simulator harness. `[CODE]` `[DESIGN]`
**Exit:** a card can be authored without writing code; 100k-run sim produces a
win-rate number.

### M2 — Run structure · November–December 2026
Floors, implants, deck, shop node, meta-progression, save system. `[CODE]` `[DESIGN]`
**Exit — VERTICAL SLICE:** 3 floors, 12 cards, 6 implants, 1 machine variant,
placeholder art, real audio on the core loop. **Put this in front of 5 people who
have never seen it.** Everything after this milestone depends on that feedback.

### M3 — Content pass 1 · January–February 2027
30 cards, 15 implants, 3 machines, 3 antagonists, 4 rooms. `[3D]` `[AUDIO]` `[DESIGN]`
**Exit:** a full 8-floor run is completable with real content.

### M4 — Shipping plumbing · March 2027
Settings, rebinding, controller, Steamworks, achievements, localization pipeline. `[CODE]`
**Exit:** a build a stranger can install and finish without help.

### M5 — Demo · April 2027
Store page, capsule, trailer, demo build, Next Fest. `[PROD]` `[3D]`
**Exit:** wishlists accumulating.

### M6 — Content complete · May 2027
All content in, balance passes driven by sim + telemetry, full audio mix. `[ALL]`

### M7 — Beta and launch · June 2027
Closed beta, bug burn-down, localization QA, launch. `[ALL]`

---

## 7. Risks

| Risk | Mitigation |
|---|---|
| **Binaries are not in LFS despite `.gitattributes` saying so** | Every FBX/PNG/TTF is a raw git blob, so the repo grows permanently with each art revision. Migrate before the art pass in M3, while history is still small. |
| Card art (40–60 pieces) becomes the bottleneck | Lock a template early: layout + icon + type colour, not bespoke illustration. Prototype 5 and time them. |
| Balance never converges | Simulator in M1, before content. Do not defer this. |
| VO scope explodes | Write the dialogue table first, count the lines, then decide how many antagonist variants you can afford. |
| Team changes lose knowledge | Every system gets a short doc in `Docs/`. Contracts signed before assets land. |
| Scope creep past 12 months | The jam playbook's Scope Safety Net was the best thing in it. Write the equivalent for the full game at the start of M3, when you know what content actually costs. |
| Steam release with no marketing | Store page live by M4, not M5. Wishlists compound over time. |

---

## 8. What to do this week

1. Play 10 runs. Confirm the reels show what you were actually dealt, and that
   3 organs with +12%/shackle escalation feels tense rather than unfair.
2. Run the LFS migration in §5 before any real art lands.
3. Delete the junk in §5.
4. Decide fixed-length vs endless runs (§1) — M1 architecture depends on it.
5. Write the dialogue table for one antagonist and count the lines. That number
   sets your VO budget for the whole project.
6. Get contracts signed with incoming team members before they contribute assets.
