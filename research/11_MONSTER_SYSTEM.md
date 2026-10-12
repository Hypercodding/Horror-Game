# 11 — Monster System ("Honest Predator" architecture)

**Stage:** 14 · **Date:** 2026-10-06 · **Gate:** 🟡 for the architecture; 🔴 for the first monster's design (D-13)
**Full evidence:** `raw/stage_monster_level_gameplay.md` Part A (57 sources: Valve's Left 4 Dead GDC/AIIDE PDFs, Alien: Isolation analyses, F.E.A.R. GOAP, Halo 2, Game AI Pro, Phasmophobia/Lethal Company wikis via API)

## 1. Architecture (proposed)

```
DIRECTOR (omniscient, server)  L4D pacing FSM + Alien menace gauge + event deck
   │ outputs ONLY: hint(area) · aggression budget · unlock(behaviour) · backstage() · event(card)
   ▼
ENTITY BRAIN (honest, server)  hierarchical state machine with a stack (L4D Behaviors/Actions,
   │                            suspend/resume) · small behaviour trees / utility scorers inside states
   ▼
PERCEPTION (honest)            sight cones × light term · graded hearing w/ occlusion · proximity ·
   │                            memory & last-known position · bounded prediction
   ▼
LAW LAYER (data)               modifiers/gates at 6 hook points
   ▼
BODY (archetype)               locomotion set · nav profile · attacks · audio/animation tells
```

**Why this design (FACT basis):**
- **Left 4 Dead's actor layout and director.** Booth's 2009 slides describe:
  - the split into Locomotion, Body, Vision and Intention
  - transitions such as `SuspendFor` / `Done("reason")`
  - the pacing cycle: build up → sustain peak 3–5 s → peak fade → relax 30–45 s
  - pacing driven by the most-stressed of the four survivors
- **Alien: Isolation.**
  - A director that knows everything but only hints. The alien must "discover them independently".
  - A menace gauge that sends the alien into the vents when tension peaks.
  - New behaviours unlock as players escape repeatedly, never when they die.
  - The alien teleports only twice in the whole campaign, both times in cutscenes.
- **Halo 2's designer "styles"** (lists that allow or forbid certain behaviours) are the closest shipped precedent for Laws.
- **Phasmophobia** gets about 30 ghost types from one shared hunt routine plus per-type settings. That is effectively "one body plus Laws".
- **Rejected options:**
  - **GOAP and HTN planners** take authorial control away from designers ("loose cannons", Game AI Pro). Horror needs authored pacing.
  - **Utility AI as the top-level brain** is unpredictable. SOMA's "haze" problem shows that players need to understand what the monster is doing. Utility scoring is used only *inside* states, for example to choose targets or search points.

## 2. States
The states are: Dormant, Patrol, Investigate, Sense, Stalk, Ambush, Chase, Attack, Search, Lose Target, Reposition, Retreat (backstage), Special Ability, and Recover.

Each state has a **readable tell**: a sound or animation that tells players what the monster is doing. Full table in the raw research, §A3.

**Fairness valves:** Retreat and Recover are mandatory breathing room, backed by these precedents:
- Lethal Company's Coil-Head chases for about 35 s, then rests for about 15 s.
- Phasmophobia has a cooldown of at least 25 s between hunts.
- Left 4 Dead relaxes for 30–45 s.

## 3. Perception: the monster feels intelligent without cheating
- **Sight:** three cones (close 360°/~2 m, focused ±20°, peripheral ±60°).
  - Detection builds up over time instead of triggering instantly.
  - It is scaled by distance, **how lit you are**, movement and posture.
  - A multi-point line-of-sight check, adapted from Phasmophobia, stops "your toe was visible" detections.
  - **It cannot see behind itself** beyond the close radius, so sneaking behind it is a real tactic.
- **Hearing:** every action emits a noise event with a loudness and a category.
  - Muffling through walls is estimated from walking-path distance versus straight-line distance, plus a penalty for each closed door.
  - **Voice: your phone sends only a loudness level, never audio.** Detecting the entity's name runs on the phone (Phasmophobia's offline VOSK precedent) and sends only a flag. This feature is opt-in.
- **Memory:** the monster stores what it believes about each player, and that belief can be wrong. That is how distractions such as a thrown bottle can honestly work.
- **Prediction:** limited to what it actually perceived, projected 3–4 s ahead. The director's all-seeing knowledge reaches the monster only as rough area hints.
- **Forbidden:** Lethal Company's Bracken pattern (it knows where everyone is and which way they face), teleporting into view, and attacks with no telegraph.

## 4. Choosing targets among 4–5 players (utility score over *perceived* players only)
Score = distance + isolation (pressure on stragglers) + Law bias (e.g. "spoke its name") + stickiness (avoids flip-flopping) − recent focus (anti-griefing) − downed.

**Rules:**
- **No camping downed players.**
- A just-revived player gets 20–30 s of protection.
- No player is chased twice in a row if another target is available.

## 5. Laws as plug-in modules (the core innovation)
Six hook points:

| Hook | Example Law |
|---|---|
| `perception` | Blind to candlelight |
| `movement_gate` | Moves only when unobserved |
| `nav_filter` | Cannot cross salt or running water |
| `targeting` | Hunts whoever last spoke its name |
| `ability` | Mimics the last voice heard; rearranges unobserved rooms |
| `director` | Grows bolder in darkness |

Each Law is a **YAML data file** declaring:
- the clues it produces
- the counterplay it allows
- the binding components it needs
- the map features it requires
- known conflicts with other Laws
- **its own test scenarios**

**Balance as a test suite:**
- 24 Laws give C(24,3) = **2,024 possible three-Law sets**, or 16,192 with 8 bodies. That is few enough to **check every combination automatically in CI**.
- Static rules for each set:
  - at least 2 independent ways to counter it
  - at least 1 audio tell and 1 visual tell when a chase starts
  - binding components must be reachable
- A **headless simulation of bots against the entity** for each set flags outlier wipe rates. Valve used the same technique: "automated stress testing with 4 SurvivorBots and accelerated game time".

## 6. Director and the 15-minute match
- Tracks per-player intensity (team value = the highest), menace, progress and isolation.
- Adaptive pacing during investigation. **Adaptive pacing switches off for the binding finale**, which runs a scripted crescendo.
- **Event deck:** lights fail, false ping, mimic lure, radio jam, nothing… Shuffled, with no immediate repeats (the Left 4 Dead boss deck precedent).
- Timeline:

| Time | Phase |
|---|---|
| 0:00–0:45 | Safe arrival |
| 0:45–5:30 | Investigate |
| 5–8 | Deduce |
| 8–11 | Prepare |
| **~10** | **Hidden Law revealed** |
| 11–13:30 | Bind |
| 13:30–15 | Escape |
| after 15:00 | Overtime, with steep menace growth |

## 7. Multiplayer authority
- **The monster, perception, director and Laws run only on the server.** Clients interpolate the monster with a 100–150 ms delay and **never predict it**, because it depends on hidden state such as the third Law.
- **Telegraphs last at least 0.6 s**, longer than the worst-case mobile round trip (assumed about 250 ms; to be measured), so dodges feel fair.
- **"Observed" Laws** are computed on the server from the camera direction each player sends, with a 150–250 ms grace window. Clients never send "I'm looking at it". A spoofed camera direction is acceptable in co-op play against an AI.

## 8. AI companions (fill empty slots)
- Copies Left 4 Dead's bot structure: a "Main" brain for decisions and a "Legs" brain for staying near the team. Bots give **humans priority** and "cheat" only to *prevent* bad outcomes.
- **Ping commands** (go here, search, bring, *watch it*, hold, follow, revive) are obeyed within 1 s. Apex Legends' ping patent was made free to use in August 2021 (FACT).
- **Bots collect evidence but never mark the case board.** Deduction stays with the humans.
- A disconnected player's slot is taken over by a bot until they rejoin.

## 9. Open questions for the vertical slice
1. Does the observation grace window feel fair at real mobile latency?
2. Dynamic salt lines versus the cost of rebuilding the navigation mesh. The fallback is fixed salt "sockets" placed by designers.
3. Accuracy of name detection on the phone across accents, and the fallback when it fails.
4. Wipe and escape rate thresholds for calling a Law combination "unfair". These need calibrating in playtests.
