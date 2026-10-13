# Art bible (draft 1)

The rules every Hollow Laws asset must follow.

- Sources: `research/16_ART_DIRECTION.md` for the look, `research/10_CHARACTER_PIPELINE.md` and `research/07_MOBILE_PERFORMANCE.md` for budgets, and `research/03_HORROR_DESIGN.md` for the pillars.
- **Direction: a mix of A and C** (D-12, the owner's pick after look test 01 in `reports/lookdev/`).
  - Grounded realism (option A's assets and lighting).
  - A *light* film touch from option C: subtle grain, a gentle split tone, slight halation and a small black lift.
  - Option B's silhouette and value discipline still apply.
- The reference image is `reports/lookdev/corridor_AC_chosen.png`, made with `tools/lookdev grade_ac`.
- **Numbers are enforced, not suggested:**
  - Budgets live in one file, `blender/config/asset_budgets.json`. `blender/scripts/validate_asset.py` fails any asset that breaks them.
  - Texture compression is applied automatically by `TextureImportRules.cs` (see `docs/delivery.md`).

---

## 1. The look in one paragraph

The game should look like a believable 1979 coastal sanatorium, seen as if on good film stock (realism first, film second):

- **Materials:** physically plausible tile, slate, rusted iron and salt crust.
- **Fog:** heavy fog that eats the far half of every room.
- **Light:** warm, small human light sources against a cold grey-blue world.
- **Film grade:**
  - blacks lifted and faded, never pure black
  - warm highlights and cyan shadows
  - a fine moving grain

Fear comes from **what the flashlight does not show**. Detail is spent only where the light lands.

## 2. Palette

| Role | Colour (sRGB hex, albedo/emissive guide) | Used for | Always paired with |
|---|---|---|---|
| **Amber safety** (the Order, humans) | `#E8A33D` flame, `#C97F2A` sodium lamp, `#F3C97A` candle core | Candles, lamps, salt lines, the binding relics | A flame shape and a sound |
| **Sea-glass cyan wrongness** (the Hollow) | `#7FB8B0` rim, `#4E8C87` mid, `#2E5652` deep | The monster's rim light, residue, omens, the "wrong" room | Motion shimmer and haptics, never colour alone |
| **Coastal neutrals** | Grey-blue `#5B6670`, slate `#3B4248`, bone `#CFC6B4`, rust `#7A4A2E`, kelp `#3F4A35` | Everything else: walls, floors, clothing | — |
| **1979 / the past** | Faded yellow-magenta: `#D8C27A` / `#A86C7E` | Photographs, tapes, flashback frames | Grain and a frame border |
| **Danger now** | *No colour.* Fog density, a vignette pulse and sound | Threat proximity | **Red is never the only signal** (colour-blind players) |

**Value rules:**

- Albedo stays between **sRGB 30 and 240**. There is no pure black or pure white in albedo; charcoal and fresh snow are the extremes.
- Environments sit in the **lower-middle values**, so the amber light and the monster's silhouette always have contrast to work with.
- **Saturation is low everywhere except amber.** A saturated cyan prop is a bug unless it is an omen.

## 3. Materials and roughness

These ranges cover the whole material, and the validator samples them.

| Surface | Roughness | Metallic | Notes |
|---|---|---|---|
| Glazed sanatorium tile | 0.15–0.35 | 0 | Grout darker and rougher (0.7–0.9) |
| Wet slate, wet floor | 0.10–0.30 | 0 | Wetness is a roughness mask, not a separate shader |
| Dry plaster, concrete | 0.70–0.95 | 0 | |
| Painted wood | 0.45–0.70 | 0 | Chipped edges show raw wood at 0.8 |
| Rusted iron | 0.60–0.90 | 0–0.3 | Rust is non-metal; bare iron spots are metal at 0.4–0.6 |
| Brass, nickel (fittings) | 0.25–0.50 | 1 | Small areas only. Highlights are the flashlight's reward |
| Salt crust | 0.80–1.00 | 0 | Slight sparkle comes from the normal map, not low roughness |
| Fabric (oilskin) | 0.35–0.55 | 0 | Oilskin is the one shiny cloth |
| Fabric (wool, cotton) | 0.80–1.00 | 0 | |
| Monster skin and cloth | 0.40–0.70 | 0 | Slightly *too* smooth for what it is: one material lie per entity |

**Material model:**

- **Albedo**, **normal** (`_N`) and a packed **ORM** (`_ORM`: occlusion, roughness, metallic) per material.
- An emissive mask only where something glows.
- **Trim sheets and tiling materials** are used for environments. Unique atlases are used for props and characters.

## 4. Texel density

All densities are in pixels per metre. Each asset class has one target band, and the validator measures every mesh against its band.

| Class | Band (px/m) | Typical atlas | ASTC block |
|---|---|---|---|
| Environment modules (`env_module`) | 256–600 (first-person walls are seen up close) | Tiling 1K over 1.6–2.4 m | 6×6 |
| Props (`prop`) | 300–600 | 512 | 6×6 |
| Hero props (`hero_prop`, held or inspected) | 500–1000 | 1K | 6×6 |
| Wardens (`warden`) | 400–800 | 1K body + 1K outfit | 6×6, face 4×4 |
| First-person arms (`fp_arms`) | 800–1600 | 1K | 6×6 |
| Named NPCs (`npc`) | 400–800 | 1K | 6×6 |
| Background figures (`background`) | 100–300 | 512 | 6×6 |
| Monsters (`monster`) | 400–800 | 1–2K | 6×6 |

## 5. Budgets per tier

LOD0 is the High tier. LOD1 and LOD2 each cut about 50 %, and roughly match Mid and Low. The authoritative copy is `blender/config/asset_budgets.json`.

| Class | LOD0 / LOD1 / LOD2 triangles | Materials | Bones | Influences |
|---|---|---|---|---|
| Environment module | 1,500 / 750 / 400 | ≤2 | — | — |
| Prop | 3,000 / 1,500 / 750 | ≤2 | — | — |
| Hero prop | 8,000 / 4,000 / 2,000 | ≤2 | — | — |
| Warden (body + outfit) | 35,000 / 20,000 / 12,000 | ≤2 | ≤100 (≤50 used on Low) | ≤4 |
| First-person arms | 6,000 (one LOD) | 1 | ≤60 | ≤4 |
| Named NPC | 15,000 / 7,500 / 4,000 | ≤2 | ≤100 | ≤4 |
| Background figure | 5,000 / 2,500 | 1 | ≤50 | ≤4 |
| Monster | 50,000 / 30,000 / 15,000 | ≤2 (one master monster shader) | ≤100 | ≤4 |

Scene-level budgets from research/07:

| Tier | Draw calls | Visible triangles (including shadows) | Realtime lights / shadowed | Texture memory |
|---|---|---|---|---|
| Low | ≤150 | ≤150k | 3 / 0 | ≤250 MB |
| Mid | ≤250 | ≤300k | 5 / 1 | ≤450 MB |
| High | ≤400 | ≤500k | 6 / 3 | ≤700 MB |

Light counts per scene are checked in CI (`LightBudgetCheck.cs`).

## 6. Silhouette rules

1. **The monster reads as a solid black shape at 5 % of screen height.** On a 1080 p-tall phone screen that is about 54 px.
   - The review contact sheet includes a 120 px black-on-grey silhouette.
   - If you cannot tell what is wrong with the body from that silhouette, the design fails.
2. **One wrong proportion per entity, not gore.** Examples: a neck too long, an upper body too still, a head turned too far.
3. **Faces are covered or frozen** with veils, hair or fog over the eyes. The face is never the scare.
4. **Read under one cone light.** Every review render is lit by a single flashlight cone in fog, as in the game. A monster that only works in full light fails.
5. **Wardens** have distinct head-and-shoulder shapes per role, readable at 120 px: hood, cap, scarf or collar. Outfit colour comes from the coastal neutrals. **Never amber or cyan on players**, because those colours carry meaning.
6. **A faint cold rim light** (sea-glass `#7FB8B0`, low intensity) keeps the monster readable when someone plays in a bright room.

## 7. The film-grade look (post-processing)

There is one merged final pass on every tier: tonemap, LUT, vignette and grain. It carries about 80 % of the look.

| Element | Setting (starting point) | Tier |
|---|---|---|
| Tonemapping | ACES or Neutral, exposure locked per room (no auto-exposure "pumping") | All |
| LUT | `LUT_Film1979`: blacks lifted slightly (about sRGB 5), highlights warmed a little (+amber), shadows cooled a little (+cyan), saturation −10 % | All |
| Grain | Fine, animated at 24 fps, low intensity (about 0.1 in URP). It should be felt more than seen; enough to hide banding and upscaling | All |
| Vignette | 0.28 base. Pulses up to 0.45 with threat (the "danger now" signal) | All |
| Bloom | Low-res, threshold high. Only flames and lamps bloom | Mid, High |
| Chromatic aberration | 0.05, edges only | Mid, High |
| Never | Motion blur, screen-space reflections, depth of field in gameplay, lens dirt | — |

The grade is the main tool for making AI-sourced assets look like one set. **Judge every asset through the grade**, never in a neutral viewport.

## 8. Banned

- **Gore as the focus.** No dismemberment close-ups and no gore textures on players. Injury is shown through posture, sound and blood *traces* at most. The game is teen-plus dread (D-03).
- **SCP Foundation or Weeping Angel names, text, likeness or "statue that moves when unseen" visual quotes** (CLAUDE.md rule 6). Our motion-when-unobserved Law must look like *our* Matron, never a statue.
- **Artist names or other games' names in AI prompts.** Describe materials, shapes and moods instead.
- **Free-tier AI output and Hunyuan3D output** in shipped assets. Every shipped asset needs a line in `provenance/assets.jsonl`.
- **Screenshots of other games** as reference. Reference photos must be the owner's own or CC0.
- **Pure red as the only danger signal.** Colour-blind players must get the same information.
- **Photorealistic human faces** on players. They are expensive, uncanny in the bad way, and not what frightens.
- **VHS clichés** such as tracking lines, "PLAY ▶" overlays and timestamp burn-in. Our film is photographic stock, not videotape.

## 9. Review checklist (every asset)

1. Run `validate_asset.py`. It must pass with zero errors. Warnings need a reason in the provenance line.
2. Check the contact sheet: front, side, three-quarter, wireframe, and the 120 px silhouette.
3. Do a flashlight-cone render in fog through `LUT_Film1979`.
4. Confirm the provenance line exists: tool, plan, date, prompt, licence and human edits.
5. View it in game on the Low tier at phone size.

## 10. Still open (owner)

- **Mood board** (`docs/moodboard/`): waiting for 20–30 reference photos, the owner's own or CC0, of coastal buildings, sanatoriums, rust and fog. No screenshots of other games.
- **D-12 final:** confirm option C after the one-room look test.
- **Faces in the hub:** a few blendshapes or bone-driven (research/10 section 4).
