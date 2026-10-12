# AI tabletop playtest — kit v1 (2026-10-12)

**What this is:** 3 matches of the paper kit (`docs/tabletop/`, v1) played entirely by AI agents, because no
human group was available. Each match had a **Keeper** agent (knew the secrets, ran the Matron and the
director) and a **Warden team** agent (3 Wardens, saw only what the Keeper said aloud, forbidden to read
the clue cards or Keeper material). Keepers drew setups with seeded random numbers, not by hand.
Full round-by-round Keeper logs: `match1_keeper_log.md`, `match2_keeper_log.md`, `match3_keeper_log.md`.

> **Limits.** AI players can test rules, deduction logic, exploits and pacing. They **cannot** measure
> fear, laughter or "want to play again" for humans (research/20 F1–F3). Their scores below are
> self-reported "tension" and are only a weak signal. Board-game timing was simulated (sand timer =
> 3 rounds of Build-up), so real-time pressure was not tested.

## Results

| | Match 1 | Match 2 | Match 3 |
|---|---|---|---|
| Laws (hidden first) | salt · loudest sound · name | bell · watched · candlelight | hides · last voice · running water |
| Outcome | Bound R12, escaped R13 | Bound R6, escaped R8 | Bound + escaped R6 |
| Correct marks (round) | 6 · 7 · 8 | 2 · 3 · 4 | 2 · 3 · 4 |
| Marks that came from a component, not a clue | 2 of 3 | 3 of 3 | 3 of 3 |
| Wrong marks / hits / downs | 0 / 0 / 0 | 0 / 0 / 0 | 0 / 0 / 0 |
| Deduction fun (1–7, three Wardens) | 5, 4, 5 | 2, 2, 3 | 3, 3, 3 |
| Tension (self-reported) | 3–4 of 5 | 5, 4, 4 of 7 | 4, 3, 5 of 7 |
| Would play again | yes | yes, if the leak is fixed | yes, if harder |

**Against the targets (research/20):** F4 (2 Laws by round 8 in 50–80% of teams): 3 of 3 teams did it, by
rounds 3, 3 and 7. That is above the band, but **invalid**: the marks came from a rules leak (below). F5 (Laws
changed play): yes in all three. F1–F3 cannot be measured with AI players.

**Best moments the agents reported:** the Matron crossing running water in plain view, which ruled out 2 Laws
at once (M1); she appeared next to a Warden ("stone on tile… she rears back") and the bell sent her fleeing (M2);
a fake "Cass is calling from upstairs" while the real Cass stood next to the team (M3).

## What went wrong, ranked (all three Keepers and all three teams agree on #1)

1. **Picking up a component names its Law.** Components are turned face up when picked up, and every
   public Law card prints "Binds with: <component>". 8 of 9 Law marks came from this, including all three
   hidden Laws. **This bypasses the core of the game.** It also applies to the video game's design, not only
   the paper kit: if binding items are themed per Law, finding one reveals the Law.
2. **The Matron has no teeth.** 0 hits in 3 matches.
   - A wind-up resolves only if the target stays put; walking away is free.
   - Sprint (2 rooms, 2 actions, loud) is strictly worse than two silent Moves, so nobody makes noise and
     noise Laws never fire.
   - Hiding is dominant.
   - The shaft rule stops her returning to her own lair while anyone is in it.
3. **Binding and escape carry no risk.** 3 Bind actions from any Wardens, even in one round, then she "freezes"
   and the walk out cannot fail. Matches ended in rounds 6–13 of 17.
4. **The hidden-Law machinery never mattered.** Its "last-listed" starting clue is a witness card for 3 Laws.
   This is a generator bug: the ◆ mark on the Keeper sheet points at the wrong card. It can be marked before
   its round-10 omen, so the omen and late clues were dead content in every match.
5. **The lair is seen for free.** The dormant Matron stands in her lair from round 1, and "in view" reaches
   the next room through a door, even a dark one.
6. **Several Laws never acted:** loudest sound, the name, salt, candlelight and hides all stayed inactive.
   Players avoid their triggers at no cost: silence, a code word, and the disguise conditions are almost never met.
   A Law nobody ever triggers gives nothing to deduce from.
7. **Missing rulings** every Keeper had to invent:
   - Are face-down card positions public?
   - Do faint searches carry over a round?
   - Can Wardens interleave their actions?
   - Can Wardens cross running water?
   - Laws vs. dormancy
   - Event cadence
   - Hearing radius
   - Whether fleeing or hiding clears a wind-up
   - Bell retreat steps
   - Watch timing
   - Where the salt pouch and the bottles come from
   - Socket letters skipping H and I

## Recommended changes for kit v2

| # | Change | Fixes |
|---|---|---|
| 1 | **Generic binding relics**: face down until the lair, no "Binds with" on public Law cards, plus 1–2 decoy relics. The binding *act* is tied to the Law (ring the bell in the lair, stand in candlelight, keep silent…) | 1, 3 |
| 2 | Sprint = 2 rooms for **1** action (loud); a wind-up also lands one door away unless the target breaks view or hides | 2 |
| 3 | She may stay put; after **1** hide-escape she may search one hide spot per phase; no re-hiding in the same spot twice running | 2 |
| 4 | Binding needs all relics and 3 Binds **in one round**, and each Bind is a noise she hears. After binding, the building collapses in 3 rounds: a real escape | 3 |
| 5 | Hidden Law starts with its **faintest searchable** clue (fix the generator's ◆); it cannot be marked before its omen unless a found clue supports it | 4 |
| 6 | She starts dormant **off the board** (backstage) and appears at Build-up; dark rooms block view from outside | 5 |
| 7 | Give quiet-trigger Laws a reason to fire: tasks that make noise (valves, the bell, prying doors) and a director event that forces one Warden to speak or shout; hides may disguise even while chasing | 6 |
| 8 | A one-page "Rulings" box covering every ruling in #7 above; state that card positions are public, and put blank "dust" cards on empty sockets | 7 |

## For the video game (not just paper)
- **Decision needed (creative, yours):** should binding items reveal the Law they belong to? Recommendation:
  **no**, use generic relics and tie each Law to a binding *ritual step*. Otherwise deduction is skippable in the
  game too. The bots in the sim never exploited this, so the balance sweep didn't catch it.
- The monster-teeth findings mostly come from the paper turn structure. The video game's real-time chase
  differs, so don't port fixes 2–3 to the sim without checking.

## Gate recommendation
**No-go for Phase 3 on this evidence**, and that is a fixable result, not a failure. The deduction loop was
never actually tested, because the component leak skipped it. Next: build kit v2 with the changes above, re-run
3 AI matches, and still get at least one human session before the Phase 2 gate, because fear and fun can only
be measured with people.
