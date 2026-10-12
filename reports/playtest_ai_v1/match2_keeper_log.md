# Match 2 — Keeper private log

## Setup
Laws: flees bell (HIDDEN), moves only when no one is watching, cannot see you by candlelight.
Seeded RNG (seed 20261012). Decoys C22 (loudest), C27 (beds).
Sockets: 1 Bay C08 | 2 Rotunda C22 | 8 Hydro C27 | 9 Morgue C10 | 11 Upper ward C24 | 12 Office C28 | 13 Office C03 (bell start clue). C12 held for round 10.
Witness held: C02, C11, C26. Lair: MORGUE. Components: clapper A (Rotunda), candle stub C (ward lower), mirror shard D (linen).
Event order (seed 77): Radio jam, Nothing, False ping, Lights fail, Distant omen, Door slam.
Director plan: Build-up R3 (timer turned); sand out after R5 KP -> Peak R6-7, Relax R8-9, Build-up R10 + omen.
Setup issues: (1) hidden Law's "last-listed" clue is a witness card for the bell & candle (tabletop.py:445) -> used last searchable C03; (2) ◆ printed at row end, ambiguous; (3) whether Wardens see face-down tokens undefined (assumed yes); (4) socket letters skip H/I, no key; (5) timer->rounds mapping undefined; (6) C03 text names rotunda but dealt to Office.

## Round 1
Matron: Morgue, dormant. No noise. Far sound not due (dist 3).
Resolved: Ada C08 (faint, 2 actions). Bram took A = Bell clapper (face up). Cass started faint socket 2 (C22), 1 action short -> ruled carries over if next action continues.
Issues: faint across round break undefined; COMPONENT LEAK (face-up component + "Binds with" on Law cards reveals Law in play; coordinator says keep face-up this match to observe); "Laws from round 1" vs dormant (ruled dormant wins); clapper = portable bell from R1.

## Round 2
Resolved: Ada Bay->Rotunda->Annexe hall. Bram -> ward lower, takes C = Chapel candle stub (face up, unlit). Cass finishes C22 (decoy, loudest). MARK flees bell -> CORRECT (1st correct mark, R2). Reasoning given by team was purely the component leak ("Bram's holding the Bell clapper, so flees-the-bell must be one") - zero deduction. Hidden Law solved in round 2 by the leak.
Matron: Morgue, dormant (Arrival R2). Knows nothing. No noise.
Far sound: Ada in Annexe is 2 rooms from Morgue (Annexe-Hydro-Morgue) -> said "gurney wheel... annexe wing". Ruled the far-sound rule applies even while dormant (rule has no exemption); it leaks her wing early. Flag.
Laws: unobserved — dormant, no move. Candle: n/a. Bell: not rung.
Director: R3 starts Build-up; timer turned at start of R3, event #1 = Radio jam (applies R3). No radio clues on board anyway -> event is a no-op (only C18/C14 are radio, neither in play).
Issues:
- Leak confirmed in play: two components face up by R2 (clapper -> bell, candle stub -> candlelight). Hidden Law marked correct R2 via leak only.
- How is a candle stub lit? Law card says "holding a lit candle stub" but no action lights a stub (Use the room lists "light a candle sconce" only). Will rule: 1 action to light the stub, only in a room with a lit sconce or... undefined. Flag.
- Far sound while dormant: undefined; gives away the annexe wing as her area before she's active.
- When in the round is the event drawn / timer turned? "Build-up: turn the sand timer and draw an event card" - no timing. Ruled: at start of R3, before Wardens act, announced in R2 public.
- Does a correct mark of the hidden Law do anything special? Rules silent. Nothing happens beyond card face up.

## Round 3 (Build-up 1/3, event Radio jam = no-op)
Resolved: Ada -> Hydro baths; from Hydro the Morgue is in view through the south door -> Ada SEES the Matron (figure placed in Morgue). Ada starts faint socket 8 (C27). Bram -> Linen store, takes D = Mirror shard (face up). Stub NOT lit (no rule for lighting a stub; ruled for future: 1 action, anywhere). Cass -> Annexe hall; Watch conditional fails (Matron not in view from Annexe: Annexe-Hydro-Morgue = 2), so she just stands.
MARK candlelight -> CORRECT (2nd correct, R3). Reason: component leak + C08. Third Law now trivially = mirror shard -> unobserved motion.
Keeper phase: Strike none. She knows: Ada in view (Hydro adjacent via door). Move: Build-up chasing a Warden seen this round = 2; nobody Watched her -> +1 (unobserved Law) = up to 3. She only needs 1: Morgue -> Hydro (running south channel doesn't affect her). Moved while in view -> "Stone on tile." Now in Hydro with Ada; Cass in Annexe has her in view through the north door.
Wind up: on Ada ("she rears back"). Candle: Ada has no candle -> can see her.
Far sound: not said (she is in view; figure on board).
Director: Build-up round 1 of 3. Sand runs out after R5 KP.
Issues:
- Lighting a candle stub: no rule anywhere. Ruled 1 action.
- Wind-up escape geometry: strike hits if Warden "still in her room, or in view one door away". So a single Move to an adjacent room through a door is NOT escape; Ada must sprint 2 rooms, go through stairs, or hide. Does hiding cancel an existing wind-up? "Hidden Wardens cannot be targeted" -> I'll rule yes, it fizzles. Rules should say so explicitly; it makes hiding the dominant answer to every wind-up.
- Does a Warden's faint search survive a wind-up (needs her next action to continue)? Fine as ruled.
- Watch was declared conditionally; agents do this a lot. Rules don't say if Watch can be "held" as a reaction. Ruled: no; Watch only works if she's in view when the action is taken.
- Unobserved Law: "If nobody is watching, it moves one extra room" - is it the extra room mandatory? Ruled optional (max), since a chase that has reached its target needn't overshoot.

## Round 4 (Build-up 2/3)
Resolved in table order: Bram rings clapper (Linen store) -> bell Law: she retreats 2 rooms at once. Hydro(dist 2 from Linen) -> Morgue(3) -> shaft -> Solarium(4). Only path that increases distance each step. Ada (same room) and Cass (Annexe, Hydro in view) saw her flee -> witness C26 to both. Ada (from Hydro) saw her go into the Morgue and not be there any more (shaft is invisible to Wardens).
Ada finishes C27 (decoy, beds), then hides in tub. Bram lights candle stub (1 action, ruled). Cass Watch: no Matron in view -> no effect.
MARK moves-only-unwatched -> CORRECT (3rd correct, R4). ALL THREE LAWS MARKED IN ROUND 4, every one via the component leak (C08 corroborated candle; "Stone on tile" corroborated unobserved).
Keeper phase: Strike - Ada wind-up fizzles (she's 2 rooms + shaft away; Ada also hidden). Move: ruled the bell retreat IS her move this round (no extra KP move). No wind-up. Unobserved: nobody watching; already moved. Candle: n/a.
Far sound: Solarium->Morgue->Hydro = 2 via shaft -> said far sound "ward wing" (ruled: shafts count for distance since she can hear through them). This hints the Morgue-Solarium link.
Knowledge: she last saw Ada in Hydro; avoids Linen store next round (bell rule).
Director: Build-up 2/3. Sand out after R5 KP -> Peak R6-R7.
Issues:
- "retreats 2 rooms from the bell": 2 rooms of movement, or until 2 rooms away? Ruled 2 steps, each increasing distance.
- If she'd stopped in the Morgue (1 door from Hydro, in view), the existing wind-up on Ada would STILL HIT per the Strike rule ("in view one door away"). Bell doesn't explicitly cancel wind-ups. Rules must say: fleeing clears wind-up markers.
- Does the bell retreat replace her Keeper-phase move or add to it? Unspecified; ruled replaces.
- C26 text "The rotunda bell rang by itself and it ran" does not match what was seen (a Warden rang the clapper in the Linen store). Witness text should be event-neutral.
- Bell via clapper "anywhere": no requirement to be near a bell frame, so the clapper is a 1-action panic button anywhere. Very strong; combined with leak.
- Win now looks easy: all Laws marked R4; Bram holds all 3 components; lair needs finding (Ada saw her stand in Morgue in R3 -> strong lair hint).

## Round 5 (Build-up 3/3)
Resolved: Ada leaves tub + moves Hydro->Morgue (crossing running south channel; Wardens unaffected). LAIR FOUND announced. Ada starts faint socket 9 (C10). Cass Annexe->Hydro->Morgue. Bram Linen->Annexe->Hydro (all 3 components, lit stub).
Team reasoning for lair: "dormant = in lair, she stood in the Morgue in R3" -> correct deduction from the R3 sighting. Fair but the dormant-start-in-lair + Ada's line of sight into the Morgue made it near-certain.
Keeper phase: no wind-ups. She is in Solarium. Knowledge: no Warden in view, no noise this round (none made), last seen Ada in Hydro (R4). Move: Build-up 1 + unobserved +1 = 2. Shortest way back to last-seen spot is the shaft to the Morgue, but she "never comes out of one into a room with a Warden" (Ada+Cass in Morgue) -> blocked. Took long route toward last-seen: Solarium -> Upper ward -> Stairwell. Nobody in view of her moves -> no tell.
Far sound: Stairwell nearest Warden is 3+ rooms away -> none.
Director: sand runs out after this KP -> Peak for R6, R7 ("The gurney rattles fast").
Issues:
- Shaft-exit restriction quietly protects the lair: once Wardens are in her lair she can't come home by shaft. Fine for honesty, but it means binding is near-unopposed when the lair is next to a shaft.
- Bind math: they reach the Morgue with 3 components in R6 and need 3 Bind actions; with 3 Wardens there that's one round. Nothing in Keeper rules lets her react to a bind in progress (she doesn't know). Binding in R6 = win ~R7-8. The match is decided by round 6 out of 17.
- Leaving a hide + Move as one action: "Leaving is part of your next Move" - clear and worked.

## Round 6 (Peak 1/2)
Resolved: Bram -> Morgue (3 components present, 3 Laws marked), Bind 1. Ada Bind 2. Cass Bind 3 -> BOUND during Wardens' phase. Ada/Cass Watch: not in view, no effect.
Matron: Stairwell, frozen. She never learned anything after R4. Never got a Peak move.
Walk-out: Morgue->Hydro->Annexe->Rotunda->Bay = 4 Moves; frozen Matron, no hazards remain (events only on Build-up; Wardens can't be hit). Resolved as automatic: arrives in round 8 (R7 2 moves, R8 2 moves). WIN, last round 8.
Issues:
- Nothing in the rules makes the bind or escape risky. Once bound, "freezes" ends all tension; the walk-out is pure bookkeeping. Suggest: binding takes effect at end of round (Keeper gets one phase), or the escape is under a still-running timer/collapse, or binding needs 1 Bind per Law in different rounds.
- Bind needs no Law-specific act (e.g. ringing the bell in the lair, standing in candlelight). Components + marks are enough, and both were given away by the leak.

## Result
WIN (bound R6, escaped R8). Correct marks R2/R3/R4, wrong 0, downs 0. Warden feedback received: deduction fun 2/2/3 of 7; tension 5/4/4; all three Laws "too easy" because face-up components leaked them.
