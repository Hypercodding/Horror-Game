# 10 — Character, NPC, Monster & Boss Pipeline

**Stage:** 13 · **Date:** 2026-10-06 · **Gate:** 🟡 (budgets are starting hypotheses); the first monster's design is 🔴
**Inputs:** `09_AI_3D_PIPELINE.md`, `07_MOBILE_PERFORMANCE.md`, `03_HORROR_DESIGN.md` (pillar P8, "uncanny, not gory"), `raw/stage8_ai3d_tools.md`

All budgets are **INFERENCE starting hypotheses** derived from the per-tier performance budgets. They must be validated in the art prototype. Triangle counts are for LOD0 (the most detailed version); LOD1 and LOD2 each cut about 50% (Unity guidance, FACT).

## 1. Budgets by class

| Class | Concept / silhouette rule | Route | LOD0 triangles (L/M/H) | Textures | Materials | Rig | Face | Animation | LODs | Collision |
|---|---|---|---|---|---|---|---|---|---|---|
| **Player Wardens** (4–8, outfit swaps) | Grounded, slightly stylised realism; must read at 120 px; distinct head-and-shoulder shapes per role | **Hand-modelled** shared base body; outfits as separate meshes on the same skeleton | 8–12k / 15–20k / 25–35k (body + outfit) | 1× 1K body atlas + 1K outfit atlas (ASTC 6×6; face 4×4) | 1–2 | Shared humanoid skeleton, ≤50/75/100 bones, Auto-Rig Pro | **Minimal**: a few blendshapes or bone-driven (blink, breath, fear) — the game is first-person, so faces mostly appear in the hub and on other players | Mocap locomotion library + custom fear and interaction animations; 1st-person arms rig separate | 3 | Capsule |
| **First-person arms** | Hands always on screen, so the highest-detail asset per pixel | Hand-modelled | 4–6k | 512–1K | 1 | Arms-only rig | n/a | Full rate; item-specific poses | 1 | none |
| **Named NPCs** (seen in the hub, on tapes, in rare scenes) | Uncanny, but human | Hand base + sculpt detail | 10–15k | 1K | 1–2 | Shared skeleton | Small blendshape set; *wrongness* (still upper face, Tinwell) is a feature | Few clips | 2–3 | Capsule |
| **Background figures / "remnants"** | Silhouettes in fog | AI-base or kitbash | 2–5k | 512 | 1 | Shared skeleton | none | 2–4 loops | 2 | none |
| **Monster / entity bodies** (one per archetype) | **The strongest silhouette in the game**; must read in a flashlight cone at phone size; human-but-wrong proportions; never cartoon-like | **AI base (Tripo/Meshy) → sculpt → manual retopology** | 12–15k / 20–30k / 40–50k | 1–2K atlas (ASTC 6×6), emissive mask optional | 1–2 (one master monster shader) | Custom rig (Auto-Rig Pro + manual), ≤75–100 bones; Tripo quadruped rig only for prototyping | Bone-driven jaw and eyes; **wrong timing** is a design tool | Custom performance (Cascadeur / Rokoko self-mocap), ~25–40 clips per archetype | 3 | Capsule + hit volumes (server) |
| **Bosses / finale manifestations** | Rare full reveal (pillar P6: show less) | As monster, + VFX layers | ~1.5× monster budget, used only in the finale | 2K | 2 | Custom | Bone-driven | Scripted moments + director-driven | 2 | Custom |

## 2. Monster-specific production rules
1. **Silhouette first.** Approve 10–20 thumbnail silhouettes before any 3D work. Check them as black-on-grey at 120 px.
2. **One body archetype supports many Laws.** The model and its movement set are reused; Laws change behaviour, not the mesh. This keeps the 8-week content cadence affordable.
3. **Read under a flashlight.** Review renders are lit with a single cone light and fog, matching the game. A monster that only works in full light fails review.
4. **Animation carries the horror.** Budget more time for animation than for modelling. Unnatural timing, such as holding still and then snapping into motion, is cheap and frightening.
5. **Variation through attachments and materials**, not new meshes: wet or burnt variants, extra limbs, masks.

## 3. Keeping the set consistent
- One art bible, golden assets, and shared master shaders (see `09_AI_3D_PIPELINE.md` §4).
- **Shared skeleton for all humanoids.** Locomotion clips and outfits work on every character.
- A per-character "turnaround card" (front, side, back, phone-size silhouette, palette swatches) approved before modelling starts.
- The validator script enforces triangle, bone, influence, texel-density and naming budgets on every import.

## 4. Open items
- Facial approach for hub close-ups: a few blendshapes versus bone-driven. Decide in the art prototype.
- Whether players can customise faces at launch (expensive) or only outfits (recommended).
- Whether the first monster's mesh source is AI-based or fully hand-sculpted. Decide after testing both on one archetype.
