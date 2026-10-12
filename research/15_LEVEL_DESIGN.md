# 15 — Level Design & First Three Maps

**Stage:** 18 · **Date:** 2026-10-06 · **Gate:** 🔴 first map (D-14) · 🟡 principles
**Full evidence:** `raw/stage_monster_level_gameplay.md` Part B

## 1. What shipped horror maps teach (FACT unless marked)
- **Left 4 Dead:**
  - Every area is tagged with its walking distance from the start (flow distance).
  - Item locations are designer-placed candidates, and the Director chooses which ones appear.
  - "Avoid manually placed scripts… 'when' and 'where'", because fixed scripts kill replayability and cooperation.
- **Dead by Daylight:**
  - Maps are built semi-procedurally from 16×16, 16×32 and 32×32 m tiles. Small tiles rotate randomly; major tiles stay fixed.
  - Pallets spawn 14–20 m apart.
  - Loops are fair because they **run out**: pallets and walls break. That conclusion is INFERENCE from the mechanics; Behaviour's own design guidance was not found.
- **Phasmophobia:** 17 maps. Map size sets hunt duration, and one random "favourite room" is chosen at load. If a player is detected hiding, the ghost forces the door open.
- **Lethal Company:** procedural interiors scaled by a size multiplier of 1.0–2.2. Larger maps mean "possibility of getting lost". Procedural generation produces bugs such as blocked doorways. Vents rumble before a monster spawns.
- **Forewarned:** 12 procedural tombs, with a ritual finale on the lowest level.
- **Granny:** one dense house with several exits and consistent rules. 500M+ downloads; replay comes from item and route permutations.

## 2. Principles for Hollow Laws (proposed)
1. **Hub-and-spoke with ring loops.** A semi-safe hub holds the case board. Three wings branch off it, and 1–2 cross-links between wings form large chase loops.
2. **Flow-distance data** on every area, so the monster spawns behind the team and escape routes can be generated.
3. **One-way shortcuts as progress.** Opening a shortcut is how players advance through a map.
4. **Locked areas with 2–3 possible key locations**, chosen by the director.
5. **Safe zones that depend on the Laws.** A salt circle only protects against a salt-bound entity. *This is a level-design hook unique to Hollow Laws.* The only unconditional safe zone is the arrival point.
6. **Danger zones look dangerous before you enter** (wet floors, nets, cold light).
7. **Hiding-spot fairness:**
   - Hiding spots can be checked once the monster has unlocked that behaviour.
   - Reusing the same spot raises the chance it gets checked.
   - Spots are spaced 8–10 m apart.
   - Players always hear the monster approaching.
   - Opening a hiding spot takes at least 1.5 s, and the player sees it coming.
8. **Every objective room has at least 2 exits.** Loops are finite: doors jam, candles burn out.
9. **2–3 floors at most**, with a vertical shortcut. No precision jumps on mobile.
10. **Randomisation, cheapest layers first:**
    1. Laws and body
    2. Lair (from candidates)
    3. Item and clue locations (from candidates)
    4. Which wings start locked
    5. 2–3 authored variants per room slot
    6. Weather and fog
    7. Event deck

    **No fully procedural interiors in v1:** too many bugs and too few landmarks for a solo developer.
11. **Map size (INFERENCE; no measured data was found):** 14–22 meaningful rooms, about 2,500–4,500 m² across 2–3 floors, with the farthest path about 70–110 m (25–35 s of sprinting). The hub is no more than 35 m from any wing. The vertical slice must test whether proximity voice (about 20 m range) leaves players too isolated.

## 3. First three map concepts (🔴 first-map choice: D-14)

All three share the same layout grammar: arrival → hub → three wings, plus a hidden network for the monster → lair → escape route. Each adds **one signature environmental system** that interacts with specific Laws.

| | **1. Saltmarsh Sanatorium** | **2. Gullhaven Ferry Terminal** | **3. Kettle Cove & the Drowned Church** |
|---|---|---|---|
| Setting | A 1920s tuberculosis sanatorium on a tidal marsh, with a 1960s hydrotherapy annexe and a flooded basement | A decommissioned 1970s terminal: ticket hall, customs, a berthed ferry's car deck, the pier, a sea-cave undercroft | A dying fishing village and a church half-sunk in the shingle at the end of a causeway |
| Role | **Teaching map**, vertical, interior | **Routing map**, horizontal, tidal | **Separation map**, semi-open |
| Story purpose | The 1979 cataloguers' first field station. "The patients were *catalogued*, not cured" | The cataloguers shipped bound things away from here, and one crate never sailed | The founder's family home. Season 1 climax. Introduces echoes properly |
| Signature mechanic | **Water valves**: route running water through floor channels to reshape where the entity can walk (with water Laws); the water also masks footsteps | **Tide clock**: the tide rises in 3 stages, flooding the monster's hidden routes and shrinking the map toward a finale. **The fog horn** masks voice for 4–6 s | **Candles and the bell**: candle radius is a Law-relevant zone. The bell rings when the entity crosses the causeway, an honest cue for the whole team |
| Body archetype | *The Matron*: tall, slow, sudden lunge; gurney-roll tell; uses dumbwaiter shafts | *The Deckhand*: low crawler that climbs walls and ceilings; dripping-water tell | *The Choir*: a cluster of robed forms moving as one; soft singing whose volume shows distance |
| Wings | Patient ward · Hydrotherapy annexe · Records & chapel | Customs & offices · Ferry · Pier & undercroft | Cottage lane · Net loft & smokehouse · St. Ebba's church |
| Puzzles | Two-player valve routing; finding the entity's "name" in patient records (and saying it is a risk); mirror corridor | Two-player gangway and crane; manifest decoding; a component reachable only at low tide | Candle sequence (the hymn board is outside, the sconces inside); smokehouse fire control; causeway timing |
| Replay variables | 4 lair candidates; ward variants; valve defaults; which 3 of 6 records hold the true name | Tide speed; gangway state; car-deck layouts; fog; horn-fails event | Locked cottages; anchor; flood schedule; sconce layouts |
| Hidden-Law moment (~10 min) | The PA system crackles in the last voice it heard | The undercroft floods and its routes change | The bell rings with no entity crossing… |

**Recommendation for the first map (vertical slice):** **Saltmarsh Sanatorium.**
- It is interior only, so occlusion culling and baked lighting work best (cheapest on mobile).
- It is built to teach the game.
- Its mechanic (valves) is the simplest technically.
- Gullhaven's tide system and Kettle Cove's semi-open layout are harder on performance and should come second and third.
