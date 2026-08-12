# 3D Model Checklist — Prototype

## What actually exists today

Only **one** FBX is in use: `Slot_Machine_Model_prot.fbx`. Everything else in the
scene is a Unity **Cube primitive**.

| Object | Current state |
|---|---|
| Slot machine body | Real mesh (FBX) |
| Reel ×3 | Real mesh (FBX) — **no UVs mapped to symbols, no texture** |
| Lever | Real mesh (FBX) |
| Chair | **Unity Cube** — the player is strapped into a cube |
| Shackles ×6 | **Unity Cubes**, bright green |
| Walls / floor / ceiling | Unity Cubes — acceptable as a room shell |
| Antagonist | **Does not exist** |

Also note: `Slot_Machine_Model.fbx` and `Slot_Machine_Model 1.fbx` are in the
project but unused. Delete or archive them so nobody imports the wrong one.

---

## P0 — Needed for the prototype to read

### 1. Reel symbol mapping `[3D]` — highest priority in the project
Not a new model — the existing reel cylinders need **UVs laid out to an 8-band
strip**, and an 8-symbol texture.

- 8 equal bands around the cylinder circumference
- Must match `ReelController.symbolCount = 8`
- **Symbol index 0 must face the camera at zero rotation.** The code derives
  every other position from that, and `SlotMachineLogic.jackpotSymbol` indexes
  into it. Get this wrong and the machine lands on visibly wrong symbols.
- Verify with a forced jackpot before calling it done

Texture: one vertical strip, 8 cells, pixel art. The jackpot symbol needs a
different **silhouette and colour** from the other seven — not just a different
icon, or players will not read it at a glance during a spin.

### 2. Chair `[3D]`
The second most important object in the game and it is currently a cube. It is
in frame the entire time and it is what the player *is*.

- Heavy, institutional, bolted to the floor
- 6 clearly visible shackle attachment points — the player must be able to count
  them without moving the camera
- Low-poly, flat-shaded, no bevels

### 3. Shackle ×1 (reused 6×) `[3D]`
One model, instanced six times. Must read as open vs closed from the fixed
camera at a glance.

`ShackleVisual` already handles the swing-open animation via
`openEulerOffset` — model it so the hinge is at the local origin and the code
animation will work without an animator.

---

## P1 — Needed for the prototype to feel like horror

### 4. Antagonist `[3D]`
Does not exist in any form. Without it a jackpot is a blackout with nobody in
it, which reads as a bug rather than a threat.

**For the prototype, do not model a character.** A backlit silhouette on a plane
plus footsteps and one voice line does the job, and the design doc is right that
it is scarier. Budget a real model for M3, not now.

### 5. Room detail props `[3D]`
Enough to stop the room reading as an empty box. Cheap and high impact:
- Floor drain
- Door (never opens — the antagonist enters from off-camera)
- Overhead light fixture (the harsh key light needs a visible source)
- Wall stains / pipes

---

## P2 — Can wait

- **Card tray + card mesh** — cards are screen-space UI right now, which is fine
  for a prototype. Diegetic in-world cards are an M2 upgrade.
- **Machine variants** (4-reel, cursed) — M3
- **Implant / prosthetic visuals** — M2, tied to the implant system
- **Player arm/hand in POV** — only worth it once implants change it visually

---

## Import settings — set these on every FBX

- **Generate Lightmap UVs: ON** (silently broken bakes are a classic time sink)
- Normals: **Import** — do not let Unity smooth them, the flat shading is the look
- Scale: verify 1 unit = 1 metre before anyone builds around it
- Mesh Compression: Off for now
- Read/Write: Off unless something needs mesh access at runtime

---

## Effort estimate

| Item | Rough time |
|---|---|
| Reel UVs + symbol texture | 3–4 h |
| Chair | 3–4 h |
| Shackle | 1–2 h |
| Antagonist silhouette (plane + texture) | 1–2 h |
| Room props | 2–3 h |
| Materials / colour pass on everything | 2 h |

**~15 hours of 3D work for a readable prototype.**
