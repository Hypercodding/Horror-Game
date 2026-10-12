# Hollow Laws kit v3, Match 2. KEEPER PRIVATE (seed 222, script setup_v3m2.py beside this file)

## Setup
- Laws: BELL "It flees the sound of the bell." (HIDDEN); UNWATCHED "It moves only when no one is watching." (open, never hidden); CANDLE "It cannot see you by candlelight." (open)
- Decoy Laws (seeded): running water (C23 ◆), counts before striking (C05 ◆)
- Sockets (S = sideways/faint):
  - 1 Ambulance bay: Dust (drawing)
  - 2 Rotunda: C24 photo (unwatched) needs camera
  - 3 Rotunda: C10 S faint doc (unwatched)
  - 4 Ward ground: Dust (carbolic)
  - 5 Ward ground: Dust (moth)
  - 6 Annexe hall: C23 S faint doc DECOY (water)
  - 7 Hydro: C12 S faint doc ◆ (BELL, hidden Law)
  - 8 Hydro: Dust (rust)
  - 9 Morgue (dark): C05 S faint doc DECOY (counts)
  - 10 Ward first: C08 S faint physical (candle)
  - 11 Ward first: Dust (drawing)
  - 12 Office: C28 doc (candle)
  - 13 Office: Dust (moth)
- Witness held: C11 (unwatched, lone), C02 (candle, lone), C26 (bell, each in view)
- Omen (R10): "Somewhere, metal rings: once, twice, three times." (fits bell, counts, + ...). Then C03 replaces a Dust card.
- LAIR: SOLARIUM (first floor, dim, candle sconce + candle stub + mirror; door to Ward first floor (S); shaft to Morgue)
- Relics: F (Hydro), J (Ward first floor), K (Matron's office)
- Items per map. Wardens: Ada, Bram, Cass in Ambulance bay, shared kit camera/tape/radio/flashlight(8).
- Events (in order): False ping, False ping, Lights fail, Radio jam, Door slam, Lights fail, False ping, Distant omen, Door slam, Nothing
- Spare d100: 95 65 12 38 42 17 23 83 96 23 80 89 67 24 48 79 26 21 80 68

## Graph
bay–rotunda(door); rotunda–wardG(S door); rotunda–annexe(arch); wardG–linen(S); wardG–stairwell(arch); stairwell–wardF(stairs, blocks view); wardF–office(S); wardF–solarium(S); annexe–hydro(≈N dry); annexe–boiler(S); annexe–linen(S); hydro–morgue(≈S running). Shafts: boiler–linen, morgue–solarium.
Dark: linen, boiler, morgue. Lit: rotunda. Others dim.

## Director plan (text play, build-up = 2 rounds)
R1–2 Arrival (walls). R3–4 Build-up (event: False ping at R3). R5–6 Peak. R7 Relax. R8–9 Build-up (event 2). R10 omen; R10–11 Peak. R12–13 Build-up (event 3). R14 Peak, R15+ Peak. End R17. Adjust for wrong marks/downs.
Effective move (UNWATCHED +1 when nobody watches): Build-up 2 (3 chasing), Peak 3, Relax 2; 0 if watched.
Placement R3: within 2 of Solarium: Solarium, WardF, Office, Stairwell, Morgue(shaft), Hydro(via Morgue) — out of Warden view.

## Setup notes / unclear
- "the open Laws' other clues" read as all searchable (non-witness) clues of open Laws incl. their ◆ (C10, C08). So 7 clues, 6 Dust.
- Law order: "barriers > being watched > the bell > noise". So if she is Watched and the bell rings, she is held (no flee move). Are wind-ups still cleared? Ruling planned: yes, the bell still clears wind-ups (the "Wind-ups" ruling lists "cleared when she flees the bell"; held = she didn't flee → I'll rule NOT cleared, strictly). Note as unclear.
- Same Laws as v2 match 2 (bell hidden + unwatched + candle) — good comparison.

## Round log

### R1 (Arrival). Her room: in the walls.
- Ada searched 1 = Dust (drawing), moved to Rotunda. Bram sprinted Bay→Rotunda→WardG (noise; dormant, no effect), searched 4 = Dust (carbolic). Cass → Rotunda, searched 2 = C24 photo but she has no camera (Ada holds it): action spent, told only "photo · needs film camera" (Ruling: Instruments).
- Kit: Ada camera+flashlight(8); Cass tape+radio.
- Team agreed a code word for any name (anticipating NAME Law, not in play).
- Nothing Law-related. Atmosphere only.
- Unclear: none new. Observation: the Instruments ruling punishes pre-committed text actions — Cass could have asked Ada first; fine.

### R2 (Arrival). Her room: in the walls.
- Ada searched 2 with camera = C24 (unwatched photo, ★★★). Began faint 3 (C10, unwatched) — must continue next action.
- Bram searched 5 = Dust (moth), moved to Stairwell. Cass → Annexe hall, began faint 6 (C23 DECOY water).
- End R2 / start R3 placement (Build-up starts): Wardens Ada Rotunda, Bram Stairwell, Cass Annexe. Out-of-view candidates within 2 of Solarium: Solarium, WardF, Office, Morgue (dark). Hydro excluded (Cass sees it through the Annexe–Hydro door). Chose MATRON'S OFFICE: next to WardF where Bram is clearly heading (relic J), holds the mirror shard (the only way to Watch from the next room), out of all view. Rule allows any out-of-view room; I avoided putting her directly in WardF on his path because that reads as using board knowledge (rules say she knows nothing yet). Logged as a judgment call.
- Event 1 (Build-up start): False ping → placed in the MORGUE (dark lair candidate, a plausible misdirection).
- Unclear: "At the start of round 3, secretly place her" vs "Dormant: Laws, far sounds and events start when she is placed" — the Build-up event fires at R3 start too; I placed her first, then the event. Order unstated.

### R3 (Build-up 1/2). Start: OFFICE. End: WARD FIRST FLOOR.
- Ada finished C10 (unwatched, faint), took a glass bottle. Bram → WardF: she is in view through the WardF–Office door (both dim) → figure shown, "in view" script. Bram took relic J. No Watch. Cass finished C23 (DECOY water), → Rotunda.
- Keeper: Build-up 1 room, +1 chasing someone seen this round = 2, +1 UNWATCHED (nobody Watching) = 3. Used 1: Office → WardF (into Bram's room). Tell "Stone on tile" said (moved while in view). Strike: no markers. Wind-up on Bram (visible, not Relax, no candle) — "she rears back".
- What she knew: saw Bram enter WardF. Legit.
- Laws applied: UNWATCHED (+1 move, not held; tell given). CANDLE: no candles lit, n/a. BELL: no ring.
- Note: Bram walked into view without Watching or a candle — the v3 Watch-from-adjacent needs the mirror shard, which sits in her start room. Strong placement but legal.

### R4 (Build-up 2/2). Start: WARD FIRST FLOOR. End: ROTUNDA.
- MARK "It moves only when no one is watching." — CORRECT (1st correct mark, R4; basis C24 photo + C10 chart note + Bram seeing her close the distance with "stone on tile").
- Ada took 2nd bottle, then Watch (Rotunda). Bram (wound up) sprinted WardF→Stair→WardG, then sprinted WardG→Rotunda→Annexe (two sprint actions, 4 rooms, noise ×2) carrying relic J. Escaped the wind-up. Cass hid in the Rotunda desk (unseen).
- What she knew: Bram fled from her room down the stairs; first sprint noise in Stairwell/WardG (≤2 rooms); second sprint started in WardG (2 rooms from her). She did not hear its far end (Annexe, 4 rooms).
- Keeper move: Build-up 1 +1 chasing (saw Bram this round) +1 UNWATCHED = 3. WardF→Stairwell→WardG (now in Ada's view through the S door; "stone on tile") →Rotunda (chasing the sound and now a seen Warden). On entering Ada's room she is Watched → held, move ends (all 3 used anyway).
- Strike: Bram's marker — not in her room → miss, marker removed. Wind-up on Ada (in her room, in view, no candle). Held but still winds up (v3 rule).
- Cass is hidden in the desk out of her sight (she entered after Cass hid). Next phase she MAY check the desk (Search a hide).
- Bram in Annexe sees her through the arch; she sees him too (logged: she knows Bram is in the Annexe hall).
- Laws: UNWATCHED applied (+1; tell given ×2 as she moved in view). CANDLE n/a. BELL none.
- UNCLEAR (major): Rulings "Watch lasts until your next turn and counts at any moment she is in view" vs Rules/Law card "you watch her if she is in your room (or in the next room while you hold the mirror shard)". "In view" includes the next room through a door — read literally, Ada's Watch would have held her in WardG (in view through the door) without the shard. I applied the Law card/rules (same room only); the ruling should say "at any moment she is in your room (or next room with the shard)".
- UNCLEAR: does entering a watcher's room mid-move stop her? Applied yes (she's held the moment she's watched). Not written anywhere.
- UNCLEAR: Search a hide — "Once a Warden has hidden in a room she then entered without finding them, she may check one hide spot in her room each phase." Can she check in the same phase she enters? Ruled no (next phase).
- Two sprints in one turn = 4 rooms. Legal, but it made the chase noise trail ambiguous (where does a sprint's noise "happen"?). Ruled: in every room the sprinter passes/ends in.

### R5 (Peak 1/2). Start: ROTUNDA. End: HYDROTHERAPY BATHS.
- Ada rang the Rotunda bell (loud), moved to Annexe hall. Bram → Hydro, took salt pouch. Cass stayed hidden in the desk.
- Nobody Watching (Ada's Watch expired at her turn).
- BELL (hidden Law) ACTED: rung in her room, works (first ring). Flee 2 rooms, each step farther from the Rotunda, instead of her move; Ada's wind-up cleared. Legal 2-step paths: WardG→Stairwell/Linen, Annexe→Hydro/Boiler/Linen (Bay is a dead end). Took Rotunda→Annexe (where she last saw Bram; Ada is there now; from the Annexe she sees Bram through the Hydro door) →Hydro (chasing a Warden she now sees). Tell said: "A shriek, then fast footsteps going away."
- Witness C26 given to Ada (she passed through Ada's room) and Bram (she arrived in his room). Not to Cass (hidden under the desk; ruled she heard but did not see).
- Strike: none (cleared). Wind-up on Bram (in her room, seen, no candle). Peak, so allowed.
- UNWATCHED: did it add +1 to the bell flee? Ruled NO: the flee is "2 rooms ... instead of her move", a fixed forced move. UNCLEAR, note for rules.
- UNCLEAR: the bell flee can carry her INTO another Warden's room, and then the normal Strike/Wind-up steps run. The card says only "farther from the bell". The bell clears wind-ups but does not protect anyone; it relocated the threat onto Bram. Legal but surely not the designer's intent? Ruling suggestion: "after fleeing she cannot wind up this phase" or "she flees toward the farthest room from all Wardens she knows".
- UNCLEAR: witness "each Warden who saw it" — does a hidden Warden in the room see? Ruled no.
- Director: Peak starts R5 ("The gurney rattles fast"). Peak R5–6, Relax R7.
- Fairness check: she only chose Hydro because she saw Bram through the door while passing the Annexe. OK.

### R6 (Peak 2/2). Start: HYDRO. End: ANNEXE HALL.
- MARK "It flees the sound of the bell." — CORRECT (2nd correct mark, R6; basis: Ada rang it in her room, shriek + flight in view, C26 witness). The HIDDEN Law fell on R6 by direct experiment; the bell sits in the lit hub and is the most obvious thing to try. Hidden Law clue C12 (Hydro, faint) never searched.
- Ada took the flask. Bram (wound up) switched the valve (noise, north channel on, south off), waded Hydro→Annexe. Cass left the hide, Rotunda→Annexe→Linen store (dark), no light.
- What she knew: Bram left her room through the north door; from Hydro she sees into the Annexe (door) — Ada, Bram, and Cass passing through toward the Linen door. Valve noise in her own room.
- Move: Peak 2 +1 UNWATCHED = 3. Used 1: Hydro→Annexe through the running north channel (water Law not in play — she simply wades; this honestly refutes the C23 decoy). "Stone on tile" (moved in view).
- Strike: Bram wound up and in her room → HIT, Bram INJURED. Markers cleared.
- Wind-up on Bram again (injured, can't sprint). Ada watched it.
- Laws: UNWATCHED +1 (tell). BELL: cooldown — rung R5, works again from R7. CANDLE: nobody has a lit candle.
- Note: Bram's plan relied on a decoy Law (water) — the decoy did its job and cost him a wound. Good deduction pressure.
- UNCLEAR: valve "Only one channel runs at a time" (water card) — irrelevant without the water Law, but the map says the south channel starts running; I treated the valve swap as physical regardless of Laws.
- Next: R7 Relax (1 room away from known Wardens, no wind-up). Bram's marker resolves at the next Strike (R7) — in Relax she moves AWAY, so he will be out of her room anyway.

### R7 (Relax). Start: ANNEXE HALL. End: MORGUE.
- Ada → Rotunda. Bram (injured, wound up) → Rotunda (left her room), rang the bell (loud). Cass took clapper + candle stub by touch in the dark Linen store (I allowed Take without light; rules only require light to Search/Inspect).
- BELL ACTED (2nd time): rung R5, now R7. "It works once every 2 rounds; ring again sooner and she ignores it." Ruled R7 counts (2 rounds after R5). UNCLEAR: "once every 2 rounds" — R5→R7 or R5→R8? Should say "not in the round after it last worked".
- Flee from the Rotunda: she's in the Annexe (dist 1). Only legal 2-step path with each step farther: Annexe→Hydro→Morgue (Boiler and Linen are dead ends for "farther"). Forced: MORGUE (dark). Bram's wind-up cleared. Ada and Bram saw her go (arch). Cass in the dark Linen saw out through the door. C26 already handed out — no second copy.
- Relax: no wind-up anyway. Bell flee replaced the Relax move.
- Silence made wrong.
- Observation: the bell is close to a 2-round "off switch". It sits in the HUB, so Wardens retreat to the Rotunda and ring every other round, and the forced flee from the Rotunda pushes her into the Annexe dead-end wing (Morgue) or ward wing. Combined with knowing the bell is hidden-Law #1 this early, the team has found a reliable reset. Not permanent (cooldown), and she can still come back, but strong.
- Director next: R8–9 Build-up (event 2: False ping at R8 start). R10 omen.
- Morgue (dark) is 1 shaft step from the Solarium (lair).
- R8 start: Build-up; event 2 False ping → placed in the BOILER ROOM (misdirection).

### R8 (Build-up 1/2). Start: MORGUE. End: WARD FIRST FLOOR.
- Ada, Bram → WardG → Stairwell. Cass lit her candle stub (Linen), → WardG holding it.
- What she knew: last saw all three around the Rotunda/Annexe at R7; no noise this round. She knows Bram took relic J from WardF (R3).
- Move: Build-up 1 +1 UNWATCHED = 2. Morgue →(shaft) Solarium (lair) → WardF. Justification: returns to guard her lair and the ward where relics lie; not driven by their current positions. JUDGMENT CALL: it also lands her one stairs-step above Ada and Bram. Stairs block view so no one sees her. I can defend it, but it's the kind of move the "could she know?" test cannot really police: a roaming choice with no information can always be picked to coincide with the board. Suggest: when she knows nothing, she must move toward her last-known Warden position or the last noise, else stay.
- No strike, no wind-up (nobody in view).
- Distance script: Ada/Bram 1 room (stairs): rustle + heel. Cass 2 rooms: gurney wheel, ward wing.
- CANDLE: Cass holding lit stub — not yet relevant.

### R9 (Build-up 2/2). Her room: WARD FIRST FLOOR (held).
- Ada → WardF (sees her), Watch. Bram waited in Stairwell. Cass → Stairwell → WardF holding lit candle.
- UNWATCHED ACTED: Ada Watching in her room → she cannot move (held). Not "lone" (Cass also there) → no C11.
- CANDLE ACTED: Cass holds a lit stub → she cannot see/wind up on Cass. Tell given ("turns its head away from flame"). Not lone (Ada there) → no C02.
- Wind-up on Ada (seen, in her room). Held but still winds up (v3).
- What she knows: Ada in WardF; Bram last seen R7; Cass invisible to her (she does not know Cass is there? she hears nothing; candle hides her).
- Observation: Watch + candle together make the room safe for the candle holder, and Watch-er takes the wind-up but has a clapper ring coming. The team is building a lock: Watch (hold) → bell (flee + clear wind-up) → Watch by another Warden... The no-repeat Watch and 2-round bell cooldown mean 3 Wardens can rotate. Watch it.
- Next R10: omen + Peak (sand runs out end of R9). C03 replaces a Dust card.
- R10 start: omen read ('metal rings: once, twice, three times' — fits bell AND counts (decoy C05 in play!) AND unwatched? no: shared by bell+counts). C03 replaced Dust (moth) at socket 13 (Office) — seeded pick from unsearched Dust 8/11/13. Peak R10–11 declared.

### R10 (Peak 1/2, omen). Start: WARD FIRST FLOOR. End: WARD GROUND FLOOR.
- MARK "It cannot see you by candlelight." — CORRECT (3rd correct mark, R10, the first round allowed; basis: candle tell seen in R9 + omen excluding counts by observation). All 3 Laws marked R4/R6/R10, zero wrong marks. Clues read that mattered: C24, C10 (unwatched). Hidden-Law ◆ C12 and both candle clues (C08, C28) were not needed — deduction came from experiments.
- Ada → Stairwell. Bram (injured) → WardF (into her room), searched 11 = Dust (drawing). Cass rang the clapper in WardF (loud), began faint 10 (C08).
- BELL ACTED (3rd): last R7, now R10 → works. Flee from WardF: legal 2-step paths Stairwell→WardG or Solarium→(shaft)Morgue (Office is a dead end). Chose Stairwell→WardG (relentless: stays near them, Ada sees her pass). Ada's wind-up cleared.
- Peak normal move replaced by flee. No Warden in WardG → no wind-up. Strike: nothing.
- She knows: Ada in Stairwell (passed her; sees her through the arch from WardG). Bram + Cass in WardF (heard bell; Bram seen).
- Observation: 3 bell rings in 6 rounds, each a clean reset. The Wardens now hold all three Laws and a portable reset (clapper). The finale is the only real test left.

### R11 (Peak 2/2). Start: WARD GROUND FLOOR. End: WARD FIRST FLOOR.
- Ada → Stairwell?? (already there) → WardF → Office. Bram → Office, lit a sconce. Cass finished C08 (candle, faint), → Office. All three in the Office with a lit sconce = the whole room is candlelight.
- What she knew: Ada went up the stairs (she saw her leave the Stairwell, then lost view on the stairs). Bram and Cass last known in WardF.
- Move: Peak 2 +1 UNWATCHED = 3 (chasing). WardG → Stairwell → WardF (2 used). From WardF she looks through the Office door: lit sconce → CANDLE ACTED, she cannot see any Warden in there. She has no information to go further; stopped in WardF (last known position of Bram/Cass; also it is the Office's ONLY exit — she happens to cork the dead end). Tell given ("stone on tile" as she entered view; candle tell as her veil passes over them).
- No wind-up possible (no visible Warden in her room). Strike nothing.
- Observation (important): a lit sconce makes a whole room a total safe zone, permanently ("A lit candle stub lasts until dropped"; sconce has no duration at all). Office and Solarium (THE LAIR) both have sconces. Lighting the lair sconce = she can't see, wind up or strike anyone in the lair — including during the Seal ("If she is in the lair, she strikes the sealer first" — but she cannot strike someone in candlelight). So the candle Law's counter is also the finale's off-switch. The v3 "no permanent locks" pass missed sconces. Fix: sconces burn 2 rounds, or candlelight protects only the holder and she can still strike by touch/at the Seal.
- Director: Peak ends after R11. R12–13 Build-up (event 3: Lights fail at R12 start). No Relax from R11.
- R12 start: Build-up; event 3 Lights fail → WardF goes DARK (she is in it; dark blocks view from outside, so the Office can no longer see her). UNCLEAR: does 'Lights fail' snuff sconces/candles? Ruled no: it kills the bulbs; held candles and lit sconces are flames.

### R12 (Build-up 1/2). Her room: WARD FIRST FLOOR (dark), stayed.
- Ada took relic K + mirror shard. Bram searched 12 = C28 (candle doc) and 13 = C03 (bell physical, omen replacement). Cass walked Office → WardF (dark, her room, lit candle in hand) → SOLARIUM (THE LAIR, she doesn't know yet).
- CANDLE ACTED: Cass alone in her room in candlelight, ignored → tell "She walks past without turning her head." Witness C02 given to Cass.
- Ruled: Cass's Move through WardF does not relight it (event says "spends 1 action there"; a Move into the room is arguably an action spent there — UNCLEAR). WardF stays dark.
- Ruled: she can see Wardens in her own dark room (dark only blocks view from outside). Cass is invisible anyway.
- What she knew: nothing new (no noise, no visible Warden). Stayed in WardF = last known position of Ada/Bram/Cass; corks the Office's only exit. Unwatched +1 irrelevant (stayed).
- Relics: J (Bram), K (Ada), F still in Hydro. Lair = Solarium, next to WardF; Cass is now in it with her candle.

### R13 (Build-up 2/2). Her room: WARD FIRST FLOOR (dark), stayed.
- Ada, Bram waited in the Office. Cass inspected the Solarium → "the cold here is wrong" (LAIR FOUND R13). Took the spare candle stub.
- She knew nothing new: no noise, no visible Warden (Cass invisible by candle, Office sconce). Stayed in WardF (last known; between them and every exit).
- No Law acted visibly. UNWATCHED: nobody watching, +1 available, unused.
- Observation: the Wardens turtled 2 rounds in candlelight. She cannot find or touch them; her only lever is positional (cork the corridor). With 3 flames (2 stubs + sconces) all three Wardens can be permanently untargetable — no permanent locks rule is broken by candles. Only remaining threat: relic F in Hydro must be fetched by someone; Cass has the spare stub to hand out.
- Next R14: Peak (Build-up R12–13 ends). R15+ always Peak.

### R14 (Peak). Start: WARD FIRST FLOOR. End: ROTUNDA.
- Ada sprinted Office→WardF (through her dark room, no flame)→Stairwell, then Stairwell→WardG→Rotunda (noise ×2), carrying relic K + mirror shard. Bram, Cass waited (Office sconce / Solarium candle).
- What she knew: Ada ran past her through her own room (she sees inside her dark room); sprint noise down the stairs into WardG (2 rooms) and on.
- Move: Peak 2 +1 UNWATCHED = 3 (chasing). WardF→Stairwell→WardG→Rotunda. "Stone on tile" when she entered Ada's view (WardG through the door). Wind-up on Ada (lit Rotunda, no flame on Ada).
- Rules question from the team: is table order fixed? Answered: yes, rules say "in table order". With relic F 6 rooms from the lair and Seal needing rites one phase earlier, they computed they cannot Seal by R17. My check: Ada R15 to Hydro + take F, R16 back to Stairwell/ WardG, R17 into the lair; rites R17 at earliest only if Ada has actions left — she won't; Seal R18 → too late. CONFIRMED effectively unwinnable unless she does something dumb.
- Cause analysis: relics at F (Hydro, ground annexe) vs lair Solarium (first floor) is the longest legal relic-to-lair route on the map (6 rooms). With the lair unknown until R13 and the team turtling R11–13, time ran out. Pacing problem: 17 rounds × 2 actions is tight once relic+lair are far apart; the Wardens had no way to know where to carry relics before inspecting. Fixes: let relics be carried early (they could have grabbed F at R5–6 — they were in Hydro; Bram took the salt pouch instead), OR allow table order to change per round, OR raise the round cap to 18–20, OR place relics within 4 rooms of the lair.
- Note: team never grabbed F when Bram was in Hydro in R5–6 — a player choice, not purely the kit.

### R15 (Peak, always from now). Start: ROTUNDA. End: HYDRO.
- Ada rang the Rotunda bell (works: last R10), sprinted Rotunda→Annexe→Hydro (noise). Bram, Cass waited.
- BELL ACTED (4th): flee 2, each step farther from the Rotunda: Annexe (she sees Ada through the Hydro door) → Hydro. Same ruling as R5: the flee can end in a Warden's room. Ada's wind-up cleared, then wind-up on Ada again (seen, Peak).
- Fairness: she saw Ada sprint out through the arch; from the Annexe she sees into the Hydro. Consistent with R5 ruling. This is the bell "trap" again — the hidden Law's counter carries her onto the Warden who fled the same way. Strongly suggests the card needs "away from the bell AND not into a room with a Warden" or "ends her phase: no wind-up".
- Note the team now plans to "get out alive" — but the rules give no partial win for escaping without a Seal. Hidden expectation gap.

### R16 (Peak). Start: HYDRO. End: ROTUNDA.
- Ada took relic F (all 3 relics now held: J Bram, K+F Ada), sprinted Hydro→Annexe→Rotunda (noise). Bram, Cass waited.
- She saw Ada go out the Hydro door into the Annexe, heard the sprint end in the Rotunda (2 rooms).
- Move: Peak 2 +1 UNWATCHED = 3 (chasing). Hydro→Annexe→Rotunda (2 used). Ada wound up and in her room → HIT, Ada INJURED. Wind-up on Ada again.
- Wind-up note: Ada's 1-action take cost her the escape distance — sprint of 2 rooms vs her 3-room Peak move. Under Peak + UNWATCHED she outpaces any single sprint.

### R17 (Peak, last). Start: ROTUNDA. End: STAIRWELL.
- Ada rang the bell (works: last R15), moved to the Ambulance bay. Bram, Cass waited.
- BELL ACTED (5th): flee Rotunda→WardG→Stairwell (toward her lair; Bay is a dead end and Ada is there). Ada's wind-up cleared. No Warden in view in her room → no wind-up.
- END OF ROUND 17: WARDENS LOSE ON TIME. Not sealed.

## Match summary
- Outcome: LOSS (time), end of R17. No Seal; rites never attempted.
- Marks: 3 correct (R4 unwatched, R6 bell (hidden), R10 candle — earliest round allowed), 0 wrong.
- Hits: 2 (Bram R6, Ada R16). Downs 0. Echoes 0. Wind-ups: 8 (Bram R3, Ada R4, Bram R5, Bram R6, Ada R9, Ada R14, Ada R15, Ada R16).
- Laws that ACTED: UNWATCHED (held her R9; +1 move every other phase; tell ×6), BELL (5 flees: R5, R7, R10, R15, R17), CANDLE (R9 Cass ignored, R11 office sconce, R12 Cass walk-past).
- Rounds she could threaten no one: R11–R13 (Wardens in a sconce-lit Office and candlelit Solarium; she could only cork the corridor), R7 (bell + Relax), R10, R17 (bell flee).
- Lair found R13 (Inspect). Relics: J R3, K R12, F R16.

## Team feedback (received)
Tension Ada 6 / Bram 5 / Cass 5. Deduction fun 6/7. Want another round: yes ×3. Candle TOO EASY/strong; bell slightly too easy/strong; watching just right. One change: choose team order per round, or seed a relic near a lair candidate. (Full text in the Keeper's final report.)
