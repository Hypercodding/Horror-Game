# Match 3 — Keeper private notes

## Setup
Laws: hides among ordinary things (HIDDEN, always hidden), speaks with last voice, cannot cross running water.
Random draws: Python random seed 20261012.
Clues: 1 bay C14 (radio, mimic) | 2 rotunda C29 (decoy name, recording) | 8 hydro C08 (decoy candle, faint) | 9 morgue C23 (faint, water) | 11 ward upper C13 (water) | 12 office C20 (recording, mimic) | 13 office C01 (faint, hides start clue). Empty: 3,4,5,6,7,10.
Held for round 10: C15 (photo, hides). Witness held: C07.
Lair: Morgue. Components: A rotunda = Undeveloped film; C ward lower = Blank cassette; D linen = Flask of running water.
Matron: Morgue, dormant (rounds 1-2). South channel running blocks Morgue door; exit only via Morgue<->Solarium shaft unless valve S switched off.
Director plan: Build-up from R3; sand = 3 rounds -> Peak at R5 Keeper phase unless triggered earlier.
Setup rule problems:
1. "hidden Law starts with only its last-listed clue out" -> for hides that's C07 (witness, unplaceable); Keeper sheet diamond says C01. Used C01. Contradiction.
2. Rules say component squares "A–L" but map has no H/I (10 squares).
3. Face-down cards on a public board reveal which rooms hold clues/components. No rule says otherwise.
4. Setup never says components = the "Binds with" items of the 3 Laws in play; inferred.
5. Decoy C29 references a name that doesn't exist; no rule on whether to pick one.

## Round 1
Matron: Morgue, dormant. No noise; nearest Warden 3 rooms away -> no far sound.
Laws: water passive (blocks Morgue door); mimic needs noise (none); hides — chose NOT to disguise while dormant.
Found: C14 (real, mimic), C29 (decoy). Component A film taken by Bram.
Problems:
6. Hides Law "may disguise" when out of view & not chasing — silent on dormant Arrival. Disguising R1 = free early tell + runs disguise clock while asleep. Ruled: dormant = no Law actions except passive blocks.
7. Furniture tokens public or not? Coordinator ruled: face-down, seen only when room in view.
8. ★★☆/★★★ have no rule meaning; players may expect them to.

## Round 2
Event deck shuffled (Python random seed 3): False ping, False ping, Distant omen, Lights fail, Lights fail, Nothing, Distant omen, Nothing, Radio jam, Radio jam, Door slam, Door slam. Draw from the top at each Build-up.
Resolution: Ada -> Annexe -> Hydro baths. Bram -> Ward lower, takes C = Blank cassette. Cass -> Ward lower -> Stairwell.
MARK "hides among ordinary things" -> CORRECT (round 2!). Card turned face up.
Matron: Morgue, dormant (Arrival round 2 of 2). Ada in Hydro baths has the Morgue IN VIEW (next room through the hydro_morgue door). No rule says dark rooms block view, so her figure goes on the board in the Morgue. Far sound said (Ada within 2 rooms): annexe wing.
Laws: water passive; mimic no noise; hides cannot disguise (she ends the phase in view, and is dormant anyway).
What she knows going into R3: Ada is in Hydro baths (in view). She saw her this round, which counts for a chase next round.
Problems:
9. BIGGEST SO FAR: binding components identify Laws. Each Law card (public, all 12 visible to Wardens via the notebook/Law cards) lists "Binds with". Turning a component face up = naming a Law in play. The team marked the HIDDEN Law in round 2 with zero clues for it, purely from Undeveloped film. Bram now holds the Blank cassette (= mimic) and the Flask is at D (= water). All 3 Laws can be read off components by ~round 3. This bypasses deduction entirely. Fix: components should be generic (e.g. "binding reagent 1/2/3") or should be revealed only at Bind time; or the Law cards should not print "Binds with" for Wardens; or include decoy components from Laws not in play.
10. Lair visible through an open door during Arrival: the Morgue (lair) sits one door from the Hydro baths. A Warden walking in sees a dormant Matron and learns the lair in round 2. "Matron starts in her lair, dormant" + "in view" = free lair reveal. Also unclear: does a dark room block view? The map says shading lit/dim/dark but the view rule ignores light. Ruled: dark does not block view (rule as written).
11. Dormant + seen: is "she saw him" valid while dormant? Ruled she perceives (Laws say she knows "Wardens in view"), so she knows about Ada for R3 chase purposes. Unclear.

## Round 3 (Build-up 1/3; timer turned at round start)
Resolution: Ada searched 8 -> C08 is faint; she abandoned it (1 action spent, nothing revealed), moved to Annexe hall. Bram -> Linen store, takes D = Flask of running water. Cass -> Ward upper, searches 11 = C13 (water).
MARK "speaks with the last voice" -> CORRECT (round 3). 2 of 3 marked; the last is obviously water (Flask + C13).
Event drawn (top of deck): False ping. Placed the Ping in the Boiler room (Keeper's choice; mild misdirect from the real lair).
Keeper phase:
- Strike: none. Wind-up: none (she shares no room).
- What she knew: Ada was in view in the Hydro baths during Ada's first action, then left north. Chase allowed (2 rooms), but the only door out of the Morgue crosses the RUNNING south channel -> water Law blocks it. No route to Ada except a long way round. Dropped the chase; Build-up hunt = 1 room via the Morgue->Solarium shaft (no Warden in the Solarium, so allowed).
- In the Solarium she has Cass (Ward upper, one door away) IN VIEW, both ways. Figure on board in the Solarium. She now knows Cass's position.
- Water Law: applied (blocked her chase). Tell NOT said: no Warden could see or hear the Morgue door (Ada 2 rooms away, no line of sight).
- Mimic: no noise this round -> no Lure. (Marked now anyway.)
- Hides: ends the phase in view -> no disguise.
- Far sound (Cass within 1): ward wing.
Problems:
12. Shaft exit "into view": "never comes out of one into a room with a Warden" allows her to pop out of the shaft one door from a Warden, in plain view. That reads as teleporting into view (CLAUDE.md honest-monster rule: "No teleporting into view"). Fix: she cannot leave a shaft into a room that any Warden has in view.
13. Lair self-sealed by the starting valve: with the Morgue as lair, the south channel (on at start) makes the shaft her ONLY exit; she can never chase anyone out of her own lair. Map/Law interaction makes the Morgue a weak lair with this Law.
14. Abandoning a faint search: "Faint clues take 2 actions in a row." Silent on stopping after 1. Ruled the action is lost and the card stays face down.
15. Law tells for blocked moves: "Say the tell whenever a Law acts where a Warden can see or hear it." "Hear" is undefined (2 rooms, like noise? same room?). Ruled: hear = in view only for non-noise tells.
16. Second correct mark in round 3 came from a component again (Blank cassette), backed by C14. Problem 9 is confirmed.

## Round 4 (Build-up 2/3)
Resolution order (interleaved per the Wardens' stated condition): Ada -> Hydro; Bram -> Annexe (linen_annexe salt door, no salt) -> Hydro; Ada switches the NORTH valve ON (noise: valve, Hydro). Cass -> Stairwell -> Ward lower.
MARK "cannot cross running water" -> CORRECT. ALL 3 LAWS MARKED BY ROUND 4 (1st R2, 2nd R3, 3rd R4). Components also all in hand (Bram carries all three). Lair known (seen dormant R2).
Keeper phase:
- Strike: none.
- Knowledge: Cass was in view (Ward upper) at the start of the round, then left by the stairs -> "chasing a Warden she saw this round" -> 2 rooms. Valve noise in Hydro is 2 rooms away via the shaft (Solarium-shaft-Morgue-Hydro), but she cannot reach Hydro anyway (both channels now run). Chose the chase: Solarium -> Ward upper -> Stairwell.
- Stairwell -> Ward lower is an OPENING, so Cass is in view of her and she of Cass. No wind-up (different rooms).
- Mimic (after the valve noise; once/3 rounds): Lure token in Ward upper (within 2 of her), voice = Cass (the last voice she heard, in view last round). "You hear Cass calling from the Patient ward, first floor." Law marked -> nobody is forced to move.
- Water: no crossing attempted. Hides: in view -> no disguise.
- Event: none. Ruled that "Build-up: turn the sand timer and draw an event card" means ONE card per Build-up, not per round.
- Far sound: ward wing (Cass 1 away).
- Timer: 2/3. It runs out in the R5 Keeper phase -> Peak.
STRATEGIC STATE: the lair (Morgue) is now ringed by running water on its only door, and Matron can only enter via the shaft, which she may not exit into a room holding a Warden. Once any Warden stands in the Morgue she CANNOT reach the binding at all. Binding is risk-free from round 5. This is a hard exploit of the water Law + Morgue lair + shaft rule.
Problems:
17. Action order: "Wardens' actions in the order given" vs "talk freely, any order". The team made Ada's valve conditional on Bram passing first. Allowed interleaving; the rules should say whether Warden actions interleave.
18. Event cadence ambiguous: once per Build-up period or once per Build-up round?
19. Mimic Law when marked: "unless this Law is marked" means a marked Mimic does nothing mechanically except announce a fake call. The fear payoff collapses once it is marked (marked in R3 from a component).
20. EXPLOIT: Lair inside running water + shaft-exit rule = invulnerable binding. Fix: the lair must always have a walkable entry for her; shafts may exit into her own lair regardless of Wardens (or the lair candidate list must exclude rooms that a water Law seals); or binding requires her to be in or adjacent to the lair.
21. "Noises within 2 rooms": do shafts count toward the distance? Ruled yes (she uses them).

## Round 5 (sand runs out -> PEAK, phase 1 of 2)
Resolution (interleaved, consistent with the R4 ruling): Ada -> Morgue (crossing the running south channel; the Law binds only her). ANCHOR FOUND (said aloud as the rules require). Bram -> Morgue with all 3 components. Ada Bind (1/3), Bram Bind (2/3). Cass -> Rotunda -> Annexe hall.
Keeper phase:
- Director: the sand ran out -> Peak, moves 2, "The gurney rattles fast." No event at Peak.
- Knowledge: Cass was in view (Ward lower, from the stairwell) and left through the Rotunda door. She has had no information about Ada or Bram since R3 (no noise from them; Bind is not listed as noise). Honest move = chase Cass: Stairwell -> Ward lower -> Rotunda (2). Cass in the Annexe hall through the opening = in view. No wind-up.
- She cannot defend the lair: she does not know they are there, and even if she did, both water doors plus the shaft-exit rule make the Morgue unreachable.
- Mimic: used R4; next eligible R7. Hides: in view -> no. Water: nothing attempted.
- Far sound: Cass (1 away), hub/annexe.
Problems:
22. Is Bind a noise? Not listed. If it were, she still could not reach the lair.
23. Binding takes only 3 Bind actions "in total", so 2 Wardens finish in 1.5 rounds. With the lair unreachable this is a guaranteed win.
24. The anchor announcement ("When a Warden enters the lair room, say so") is fine, but here the lair was already known from the dormant sighting in R2.

## Round 6: MATCH ENDS (Wardens win)
Resolution: Ada Binds (3/3) -> MATRON BOUND, frozen in the Rotunda. Cass -> Rotunda (walks past the frozen figure) -> Ambulance bay = ESCAPE. Wardens win in round 6, in the Wardens' phase. Bram's and Ada's remaining moves are moot.
No Keeper phase in R6. The Matron never wound up, never struck, and never got within a room of a Warden at the same time. 0 downs, 0 wrong marks.
Never used: Furniture disguise (she was in view at the end of every phase from R3 on, or dormant), Lure forcing (Law marked before it fired), C01/C20/C23 (never searched), C15 (round 10 never reached), witness C07.
Problems:
25. Victory timing: "Wardens win as soon as one of them reaches the Ambulance bay" plus binding mid-round lets the team bind and escape inside ONE Wardens' phase, with no Keeper reaction. That is fine thematically but adds to the speed.
