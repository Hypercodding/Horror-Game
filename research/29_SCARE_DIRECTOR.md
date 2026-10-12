# 29 — Scare director: sudden incidents (spec)

**Date:** 2026-10-12 · **Status:** v1 is implemented in data and the sim (`data/director/default.yaml` → `incidents`,
`sim/HollowLaws.Sim/AI/Director.cs`). Presentation (the actual scares) is for Unity in Phase 3.

**Why:** the owner's direction is that fear comes from *realistic horror visuals and sudden incidents* (research/24,
2026-10-12). The paper and bot tests prove the rules keep her dangerous; the shocks themselves have to be built
and measured in the game.

## 1. Principles (with sources)
| # | Rule | Source |
|---|---|---|
| P1 | **Anticipation beats shock.** Most fear is the build-up; incidents punctuate it, they don't replace it. | research/03 #2 (Booth 2009) |
| P2 | **Rare and varied.** Startles fade with repetition, so: at most a handful per match, and **never the same incident twice in a match**. | research/03 #3, #9 |
| P3 | **Every incident has a consequence.** No empty "boo". Each one changes the world: she may hear it, a light dies, or your own radio gives you away. | research/03 §"Real jump scares… always have consequences" |
| P4 | **Honest monster.** An incident never moves her, never shows her where she isn't, never fakes damage. It is a sound or event in the world; *her own senses* decide whether she reacts. | CLAUDE.md rule 4 |
| P5 | **No information leak.** The incident's room is picked around a random Warden **without looking at where she is**, so it never tells players anything about her. | v2/v3 playtest: "atmosphere must never lie" |
| P6 | **Readable danger stays readable.** No incident within a few seconds of an attack wind-up, so a real attack is never masked by a fake one. | fairness: wind-ups ≥ 0.6 s |
| P7 | **No fixed spots.** Placement is systemic (near a Warden, filtered by room features), not hand-placed per map. | research/03 "Don't put scripted scares in fixed spots" |
| P8 | **Zero hitches.** All scare assets are pre-loaded and shader-warmed; a hitch during a scare ruins it. | research/07 (0 hitches > 50 ms) |

## 2. The two layers
- **Dread (continuous):** the director's Build-up / Peak / Relax pacing drives ambient audio, fog, flicker and music
  layers (research/17). Already in the sim as pacing states; Unity presents them.
- **Incidents (discrete, this spec):** short, sudden events with a consequence. They are scheduled only in **Build-up**,
  where tension is rising but she is not on anyone yet. They are never in Relax (breathing room) and never in a chase,
  where the real monster is the scare.

The existing **event deck** (`event_deck`: lights fail, false ping, radio jam, …) stays as low-key *omens*. Incidents are the loud shocks.

## 3. Scheduling rules (data: `director.incidents`)
| Field | Default | Meaning |
|---|---|---|
| `max_per_match` | 6 | hard cap (P2) |
| `first_after_s` | 120 | nothing in the first two minutes (arrival, learning the space) |
| `min_gap_s` | 75 | minimum spacing; +0–30 s random on top (unpredictable) |
| `quiet_after_windup_s` | 8 | no incident this soon after an attack wind-up (P6) |
| `deck` | 7 incidents | each used at most once per match (P2) |

Picking: choose a random active Warden, shuffle the unused incidents, take the first whose room rule fits
(that Warden's room or a neighbour; `needs_feature` such as a PA speaker), apply its consequence, emit an
`incident` event for presentation. All choices use the director's seeded RNG (deterministic replays).

## 4. Incident catalogue v1
| Id | Consequence | What the player experiences (Unity) |
|---|---|---|
| `incident.gurney_crash` | draws her (0.9) | A gurney bursts out of a doorway and smashes into the wall beside you |
| `incident.door_slam` | draws her (0.8) | The door behind you slams hard enough to shake the frame |
| `incident.drawer_bursts` | draws her (0.7) | A cabinet or morgue drawer shoots open and its contents spill |
| `incident.pa_shriek` | draws her (1.0), needs a PA speaker | The PA screams feedback, at full volume |
| `incident.bulb_burst` | light off | The bulb overhead explodes; glass rains down; the room is dark |
| `incident.fuse_blows` | light off | A crack, sparks from the wall box; the room goes dark |
| `incident.radio_static` | radio burst (0.6) | **Your own** radio bursts into static, and she can hear you |

"Draws her" means a real world sound at that room. The Matron's normal hearing (range, door occlusion) decides
whether it reaches her; if it does and she isn't busy hunting someone, she goes to look (`EntityBrain.HearWorldSound`).
Consequences are real: the players who caused nothing still have to move.

## 5. Presentation guidance (Unity, Phase 3)
- **Sound first.** A sharp transient with an unpredictable delay of 0–400 ms after the trigger; never a stock "sting".
- **Camera:** a small, short shake for physical impacts only; no screen-flash spam; respect the accessibility toggle
  (reduced flashing, intensity slider).
- **Light is the main visual tool:** bursts and blackouts use existing lights (no extra shadowed lights; research/07
  per-tier budgets).
- **Haptics** on phones: one strong pulse at the impact.
- **Never** show her body, face or silhouette in an incident (P4). Her real appearances are separate "reveal beats"
  driven by her actual position (first sighting, chase start), not by this system.
- Pre-warm every incident's audio, particles and shader variants at match load (P8). Log any frame > 50 ms during an incident.

## 6. How we will measure it
- **Sim (now):** incidents per match, spacing, and "she heard it" rate (`incident` events in run_match logs), plus
  threat uptime (`reports/balance.csv`). Tests: `sim/HollowLaws.Sim.Tests/IncidentTests.cs`.
- **Slice playtests (Phase 3):** F1 fear and F2 laugh-then-scared (research/20), plus a per-incident question: "which
  moment made you jump?" Cut any incident that gets laughs without fear twice in a row.

## 7. Open items
- The tuning values above are first guesses; tune them in the Unity slice with players.
- Voice-gated Laws need pressure to speak (playtest v3). Candidate: an incident type that prompts a call-out
  ("Who's there?" via proximity voice). Not built, because it touches voice privacy (CLAUDE.md rule 5): keyword flags only.
