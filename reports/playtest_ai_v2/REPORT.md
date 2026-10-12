# AI tabletop playtest — kit v2 (2026-10-12)

The same 3 Law sets as the v1 playtest (`reports/playtest_ai_v1/REPORT.md`), with new random seeds and the same
setup: a Keeper agent and a Warden-team agent per match, talking directly, and the Keeper keeping a private log.
Kit v2 changes: generic relics with one rite per Law, a monster that can land hits, darkness and a flashlight,
a binding she can interrupt and a collapse to escape, a horror script and a rulings sheet.

> Same limits as before: AI players test rules, deduction logic, exploits and pacing, not human fear or fun.
> "Tension" is their self-report.

## v1 → v2 at a glance

| | v1 (3 matches) | v2 (3 matches) |
|---|---|---|
| Law marks that needed no deduction (item named the Law) | **8 of 9** | **0 of 9** (2 hidden Laws were given away by their omen; see below) |
| Marks based on clues + seeing the Law act | 1 of 9 | 9 of 9 (omens confirmed 2) |
| Wrong marks | 0 | 0 |
| Round the match ended | 6, 8, 13 | 17, 17 (+3 collapse rounds), 17 |
| Hits / wind-ups on Wardens | 0 / 5 | 2 / 9 |
| Times a Law visibly acted | almost never | loudest ×4, salt ×2, voice Lure ×4, water ×several, watched ×12, candle ×1 |
| Tension (Wardens' self-report, 1–7) | 3–5 | M1 5/6/6 · M2 4/3/4→2 · M3 6/5/6 |
| Deduction fun (1–7) | 2–5 | 5 · 4 · **6** |
| Would play again | yes, "if fixed" | yes in all 3 (M2 only if Watch is fixed) |

**The v1 problem is fixed:** deduction now happens. In M3 the team said every mark "came from a clue plus
something we saw, never a guess", and they ruled out three Laws by watching them *fail* to act. M3 had the best
stretch of the whole test: rounds 4–10 included a Lure in a teammate's voice forcing a Warden into the Matron's
room, and a hide torn open in the dark.

## What still breaks it (ranked by how much it hurt)

1. **A single counter can lock the monster for the rest of the match:**
   - *Perma-Watch* (M2): one Warden on Watch from the next room froze her for 12 rounds and the match became a staring contest.
   - *Valve cage* (M3): with both channels running she was stuck in the baths from round 12 to the end.
   - *Bell and bottles* (M1): a 1-action noise pulled her off any chase, so she became a remote-controlled puppet.

   Whenever she can't threaten anyone, the tension collapses. These are exactly the dominant strategies the video game must not have either.
2. **No way to find the lair.** Nothing tells the 3 candidate rooms apart, and rites done in the wrong room have no rule. Two teams guessed.
3. **The omen names the hidden Law outright** (bell, salt), which ends the deduction at round 10.
4. **The atmosphere script lies.** Several printed lines sound like Law tells: wet footprints (water), a settling bed
   sheet (beds), "the lights dim one by one" (darkness), a PA hum (voice), "a slow, wet breath" (hides). Teams chased
   them as clues, and Keepers bent the "never lie" rule to keep the frozen-monster matches tense.
5. **The finale's rules collide.** Order between the rites' scream, the bell flee, Watch and disguise is undefined. "Seal with her in the lair" is ambiguous (M1 had to reverse a ruling mid-game). The round-17 cap versus the 3-round collapse is undefined. A Warden parked in the Ambulance bay makes the collapse meaningless.
6. **Wind-up lifetime** is unclear: it hit someone 2 rooms away in one match and was cleared in another.
7. **Smaller gaps:**
   - Faint clues are invisible before searching (mark them on the card back).
   - Searching an instrument clue without the instrument.
   - View out of a dark room.
   - Lure ties, and whether the Lure must use a voice she heard.
   - Leaving a hide, and whether hiding is free.
   - Whether the start kit is shared.
   - Search-a-hide definitions.
   - The secret shafts leak through sound cues.
   - Name and silence rites cost nothing.

## Recommended changes for kit v3
| # | Change | Fixes |
|---|---|---|
| 1 | **No permanent locks.** Watch only from her room or with the mirror shard, and not by the same Warden two rounds running. Valves fall back after 2 rounds, and only one channel runs at a time. A noise lures her only if it is louder than the last lure, and the same source works once per Build-up. While frozen or blocked she still winds up and strikes in her own room. | 1 |
| 2 | **Lair tell**: an *Inspect* action in a LAIR? room (1 action, needs light), or the event deck always hints at the lair's wing. Rites outside the lair are spent and still scream. | 2 |
| 3 | **Ambiguous omens**: each omen fits 2–3 Laws. | 3 |
| 4 | **Rewrite the horror script** with neutral room and in-view lines (room, smell, temperature, never movement, light, water or breath). Real tells are delivered in a fixed frame ("You hear: …"). Add a test that checks every script line against every tell's key words. | 4 |
| 5 | **Finale priority order**: the rites' scream overrides every Law. If she is in the lair, she strikes the sealer first, and the Seal fails if that downs them. The collapse always runs 3 rounds, even past round 17, and the Warden who sealed must get out. | 5 |
| 6 | **Wind-up**: removed at the end of every Keeper phase; leaving her room always saves you. | 6 |
| 7 | Faint mark on card backs, and rulings for the other gaps in #7 above. | 7 |

## Gate status
Still **no-go for Phase 3**, but much closer: the deduction loop now works and the AI players found it fun
(4–6/7). The remaining failures are tuning and clarity problems with a known fix, not proof that the concept fails.
Recommend kit v3, one more AI round, then a human session as soon as one is possible.
