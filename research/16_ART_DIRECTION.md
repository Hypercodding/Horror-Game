# 16 — Art Direction

**Stage:** 19 · **Date:** 2026-10-06 · **Gate:** 🔴 **RED: art direction (D-12)**
**Full evidence:** `raw/stage_story_art_audio.md` Part B; performance limits are in `07_MOBILE_PERFORMANCE.md`

## 1. What is realistic on mobile (INFERENCE grounded in FACT)
- **Lighting:**
  - Baked global illumination for the environment, with probes lighting characters and the monster.
  - Each player's **flashlight is the hero light**.
  - Shadow-casting lights are limited by tier: 0 on low, 1 on mid, 2–3 on high.
- **Fog:**
  - Every tier: fog computed inside the shaders, flashlight beams as cone meshes, and authored light-shaft cards.
  - True volumetric fog: high tier only, at low resolution.
  - Godot's mobile renderer has no volumetric fog at all (FACT).
- **Post-processing:**
  - One merged final pass on every tier: tonemap, colour grade, vignette and grain. That single pass carries about 80% of the look.
  - Low-resolution bloom on mid and high.
  - No motion blur and no screen-space reflections.
  - Depth of field only in photo mode and cinematics.
  - Unreal warns bloom and depth of field can cost "60 ms or more" on some devices (FACT).
- **The colour grade is the main tool for making AI-sourced assets look like one set.**

## 2. Rules for horror readability on a phone
1. **Monster silhouette first.** It must read as a solid black shape at about 5% of screen height.
2. **One wrong proportion per entity** (neck too long, upper body too still, head turned too far), **not gore**. Realistic clothing on a body that moves wrongly. This uses the uncanny-valley mismatch on purpose (Mori; Tinwell).
3. **Faces covered or frozen** (veils, hair, fog over the eyes). This saves animation cost and is scarier (Tinwell, FACT).
4. **Movement is the scare.** Spend the animation budget on wrong timing.
5. **A faint cold rim light** keeps the monster readable when someone plays in a bright room.
6. **Usually seen at a distance, in fog, in reflections or in photographs.** Close-ups are rare.

## 3. Colour language (proposal)

| Meaning | Colour | Always paired with |
|---|---|---|
| Safety, human, the Order | Warm amber and sodium light (candles, lamps) | Shape (a flame icon) and sound |
| The Hollow, wrongness | Cold, desaturated sea-glass cyan | A motion shimmer and haptics |
| The coast (neutral) | Grey-blue, bone, rust | — |
| 1979, the past | Faded film yellow-magenta | A grain or frame border |
| Danger now | **Fog density plus a vignette pulse, not red** | Red is never the only signal (colour-blind players) |

## 4. UI: the "Warden's Kit"
- **Pocket notebook for deduction:** a ledger grid of Laws × evidence. The game **does not pause** while it is open (the Dead Space lesson).
- **Diegetic instruments:** radio signal strength, tape counter, film shots left, a tide clock as the timer.
- **An optional threat-compass ring** for players with sound off.
- **Readability:**
  - text at least 16 pt
  - touch targets at least 44 pt / 48 dp (Apple HIG, FACT)
  - text contrast at least 4.5:1
  - colour-blind modes with shape coding on every Law icon
- **The hub is the menu:** the case board, archive drawers and the founder's desk.

## 5. Characters
- **Wardens:** grounded, slightly stylised, in coastal workwear (oilskins, hoods, scarves). This hides the limits of facial animation and gives a canvas for cosmetics.
- **Entities:** *more* realistic textures than the players, on wrong proportions and wrong timing. The mismatch is deliberate.

## 6. Options (🔴 your decision)

| | **A: Grounded Coastal Gothic Realism** | **B: Painterly Dread** | **C: Analog Film Realism** |
|---|---|---|---|
| Look | Believable PBR materials: sanatorium tile, wet slate, rusted iron, salt crust. Heavy fog, grey-blue palette with amber safe-light | Realistic proportions with simplified forms and painted textures. Strong silhouettes, limited palette (Little Nightmares, Inside and Sky's value discipline) | A's assets, slightly simplified, seen **through 1970s–80s film stock**: faded blacks, warm highlights, cyan shadows, grain. The camera's photos are the signature image |
| Fear potential | High | Medium-High | High |
| Robust on low-end phones | Low | **High** | Medium-High |
| Tolerates inconsistent AI assets | Low | **High** | **High** (grain and the grade hide variation) |
| Readable in a bright room | Low-Medium | **High** | Medium-High |
| Distinctive | Medium | Medium | **High** |
| Cost for one person | High | **Low-Medium** | Medium |
| Fits the story (1979, analogue tools) | Medium | Medium | **High** |
| Main risk | Unwanted uncanniness in human characters; texture memory | Can read as "cosy" if overdone | The analog-horror trend is crowded; VHS clichés |

**Recommendation:** **C, built on A's asset rules, with B's silhouette and value discipline.** Fallback: **B**, if profiling or AI-asset consistency fails.

**Before you lock it in:** build a **one-room look test in each option** and judge it on a low-tier Android phone **in a bright room**. That test is part of the art prototype, Phase 4.

## 7. Critical note on the brief's "PUBG-level graphics + realistic humans"
The research recommends **against** photorealistic humans:
- For a solo developer they are the most expensive and riskiest asset type.
- They fall into the uncanny valley in the bad way.
- They cost the most memory.
- They are not what makes horror frightening.

The polish target should be **PUBG-level *responsiveness, settings depth and consistency***, not PUBG's photorealism.
