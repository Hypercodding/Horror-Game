# AI tabletop playtest — kit v3 (2026-10-12)

Same 3 Law sets as v1 and v2, new seeds (111/222/333), same setup: a Keeper agent and a Warden-team agent per
match, with private Keeper logs in this folder. AI players test rules, deduction and dominant strategies, **not
fear**. Fear will be measured in the Unity slice, with realistic visuals and sudden incidents
(research/24, 2026-10-12).

## v1 → v2 → v3

| | v1 | v2 | v3 |
|---|---|---|---|
| Outcomes | 3 wins (R6–13) | 3 wins (R17) | **1 win, 2 losses on time** |
| Marks with no deduction (item named the Law) | 8/9 | 0/9 | 0/9 |
| Wrong marks | 0 | 0 | 0 |
| Hits on Wardens / wind-ups | 0 / 5 | 2 / 9 | 3 / 16 |
| Rounds she could threaten someone (of ~15) | few | M2: 1, M3: ~7 | M1: 6, M2: ~9, M3: 3 |
| Tension (self-report) | 3–5 | 2–6 | 5–6 (of 7) |
| Deduction fun (1–7) | 2–5 | 4–6 | 4–6 |

**What v3 fixed:** perma-Watch is gone. In M2 Watch held her once, and she still struck. The valve cage of
two channels is gone. The lair can now be found (Inspect). Omens no longer name the hidden Law: in M1 the
salt Law was deduced from a clue, the omen and elimination. The first loss shows the Matron can win.

**Best horror beats reported:** "you were watching and still didn't see the step" (the watched Law); she
walked through the "safe" running water after a decoy clue promised she couldn't; she went the long way round
a salt line and came out on Cass; the rite of saying her name, answered with "...Bram".

## What still breaks (ranked)

1. **Every counter that has no cost becomes a sanctuary.** The same pattern has appeared in all three versions:
   - v3 M2: a lit candle sconce made a room permanently safe, and a candle in hand gave immunity.
   - v3 M1: permanent salt lines turned a ward into a fortress.
   - v3 M1: a noise lure every round, from bottles, the bell, a shout or a sprint, worked as a remote control.
   - v3 M3: one valve plus the one-door Morgue lair made a safe room exactly where the binding happens.
2. **The binding takes longer than the clock allows.** 3 rites, then a Seal next phase, then the collapse needs ~5 rounds
   after the marks. Two teams with perfect deduction lost on time with no warning.
3. **Clue counting leaks:** open Laws have 2 searchable clues, decoys only 1, so teams count instead of reasoning.
4. **Laws that players can switch off by behaviour** never act. The voice and name Laws die to a silent team,
   and the hides Law freezes itself, because she can't drop the disguise when she chooses.
5. Wording: wind-up ("be out of her room" vs "she follows you"), noise vs barrier routing, the bell flee landing
   on a Warden, Watch defined two ways, passing items (action or free), and the event door-slam aim.

## Design principles for the real game (carry into Phase 3)
These come from 9 AI matches and match the owner's direction that the game must stay tense:
1. **Counters are windows, not walls.** Every counter (light, salt, water, noise, the bell, watching) must be temporary,
   cost something, or have a counter-counter. Nothing should make a player permanently safe.
2. **She must always be able to threaten someone.** A Law may change *how* she hunts. It must never stop her hunting
   for more than a short window.
3. **Behaviour-gated Laws need a pressure source.** Voice and name Laws need the game to *make* players speak:
   scripted moments, proximity voice, keyword prompts. Otherwise silence turns them off.
4. **The clock must be visible and fair.** Show the time a binding needs, and warn before it is too late.
5. **Evidence must be balanced.** Every Law, real or decoy, shows the same number of clues, so counting tells you nothing.

## Recommendation
Stop iterating on paper here. The remaining problems (above) are counter tuning and pacing, and a real-time
game with realistic visuals plays very differently from a turn-based paper version. More paper rounds would mostly tune
the paper. Carry the 5 principles above into the sim (bots can measure "rounds she could threaten someone") and into the
Unity slice. A v4 kit is a cheap option if a human group becomes available.
