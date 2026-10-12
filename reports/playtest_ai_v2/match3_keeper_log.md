# v2 Match 3 — Keeper PRIVATE

## Setup (Python random.Random(303), draw order: decoys, socket shuffle, lair, relics, event shuffle)
Laws: law.hides_among_ordinary (HIDDEN, always hidden) | law.mimics_last_voice (open) | law.cannot_cross_running_water (open).
Decoys (◆ clue of 2 Laws not in play): rearranges beds -> C27, counts aloud -> C05.
Clue sockets:
- 1 Ambulance bay: C20 (recording, needs tape; mimic ◆)
- 2 Rotunda: Dust | 3 Rotunda: C13 (physical; water)
- 4, 5 Ward lower: Dust
- 6 Annexe hall: C01 (faint 2 actions; hides ◆ start clue)
- 7 Hydro: Dust | 8 Hydro: C14 (radio; mimic)
- 9 Morgue (DARK): C23 (faint; water ◆)
- 10 Ward upper: Dust | 11 Ward upper: C05 (faint; DECOY counts)
- 12 Office: Dust | 13 Office: C27 (faint; DECOY beds)
Held: C07 (witness, hides, lone only). Held for round 10 omen: C15 (photo, hides) -> replaces one Dust card then.
Lair: SOLARIUM (first floor, dim; salt door to Ward upper; shaft to Morgue).
Relics: B and C (Ward lower), G (Boiler room, dark).
Items per map. Wardens: one team kit (camera, tape recorder, radio, flashlight 8) — same ruling as v2 match 2.
Events (shuffled): Nothing, False ping, Distant omen, Lights fail, Radio jam, Door slam. One per Build-up start.
Matron: in the walls R1-2. R3 start: place within 2 of Solarium (Solarium, Ward upper, Office, Stairwell, Morgue via shaft, Hydro via shaft+door? Hydro is 2 from Solarium via shaft-Morgue-Hydro but south channel running blocks Morgue->Hydro for her) not in any Warden's view.
Director plan: Arrival R1-2; Build-up R3-R4 (event #1 Nothing); Peak R5-R6 KPs; Relax R7; Build-up R8-9 (event #2); Peak R10-11; R10 omen; R11+ no Relax; R15+ always Peak; end R17 = loss.
Map facts: south channel (Hydro<->Morgue) RUNNING at start -> she cannot use that door. North (Annexe<->Hydro) dry. Shafts: Boiler<->Linen, Morgue<->Solarium.

## Setup rule problems
S1. Rules: "Exactly one is the hidden Law ... Deal ... the hidden Law's ◆ clue" vs director "Round 10: swap its other clues for Dust cards" — reads as removing clues; generator intent (tools/hl/tabletop.py) is the hidden Law's other clues REPLACE Dust cards. Wording backwards/ambiguous. Ruling: C15 replaces a random Dust card at R10.
S2. Start kit one-per-team or one-each still unwritten (ruled one per team, as v2 match 2).
S3. "Relic sockets A–L" — still no H/I squares (H is used for hide spots: letter collision on the map!). 10 sockets.
S4. Hidden ◆ clue: C01 is on socket 6, Annexe hall, 2 rooms from start. Witness C07 needs "lone Warden shares her room while disguised".

## Round 1 (Arrival 1/2)
Carriers: Ada camera; Bram flashlight; Cass tape recorder + radio.
Ada searches socket 1 = C20 (recording) WITHOUT the tape recorder (Cass holds it). Then moves to Rotunda.
Bram -> Rotunda, socket 2 = Dust. Cass -> Rotunda, socket 3 = C13 (water, physical) revealed.
Matron: in the walls. No Laws act (dormant until placed, per rulings). No sounds.
Problems:
R1-1. "Photo, recording and radio clues need that instrument." Silent on what happens when a Warden without it searches: is the action wasted? do they learn the card's type? Ruling: action spent, Warden learns only that it is a recording (needs tape recorder); card stays face down. Note the card back shows nothing, so this leaks only the type.
R1-2. Card-type icons are printed on the card FRONT; the Wardens can't plan instruments before searching. Fine, but it makes carrier assignment random.

## Round 2 (Arrival 2/2)
Ada -> Ward lower, socket 5 Dust. Bram -> Ward lower, socket 4 Dust. Cass -> Ambulance bay, plays socket 1 = C20 (mimic ◆) revealed.
Keeper phase: in the walls, nothing.
START OF R3 placement: Matron placed in WARD UPPER (1 from Solarium lair; Ward lower->stairwell->stairs->ward upper = 2 from Ada/Bram; stairs block view, so out of view). Reason: closest legal ambush on the ward wing where 2 Wardens are, and sockets 10/11 will draw them upstairs.
Build-up 1 starts R3 (2 rounds: R3-R4). Event #1 = Nothing (say nothing, pause).
Distance sound at R3 start: 2 rooms from Ada/Bram -> gurney wheel, "ward wing".
Problems:
R2-1. Placement timing "At the start of round 3" vs the Build-up event and far-sound: order unstated. I did place -> event -> distance sound.
R2-2. Distance lines are keyed to "her distance" but don't say to WHOM (nearest Warden, presumably) or WHEN (each Keeper phase? round start?). Ruled: nearest Warden, said at end of each Keeper phase / at placement.

## Round 3 (Build-up 1/2, event Nothing)
Ada: takes relic B; Watch (in Ward lower). Bram: takes relic C; -> Linen store (dark). Cass: -> Rotunda; takes glass bottle.
Keeper phase: Matron Ward upper -> STAIRWELL (Build-up 1 room). Knowledge before move: nothing (stairs block view, no noise). Reason: patrol; from Ward upper every route into the building except two dead ends (office, solarium = her lair) is down the stairs. Did not use Warden positions.
After move: Ada (Ward lower, through the open archway) is in view -> figure shown. She now knows Ada's position; Ada counts as "seen this round" for a 2-room chase in R4.
Laws: water - nothing to cross. Mimic - no noise this round, no Lure. Hides - ends in view, cannot disguise.
No wind-up (no Warden in her room).
Problems:
R3-1. Patrol with no knowledge: rules say "could she know?" but give no default for a blind move. The Keeper's choice of direction inevitably uses what the Keeper sees. Suggest: blind moves go toward the most recent noise/sighting, else a die roll among exits, else stay.
R3-2. Watch with no "moves only when watched" Law in play does nothing mechanically — players may waste actions on it. Fine but worth a note on the card ("Watch matters only for some Laws").

## Round 4 (Build-up 2/2)
Ada photographs the Stairwell (she is there, NOT disguised -> no token to flip, photo just shows her) and Watches. Bram takes clapper + candle stub (unlit). Cass takes the 2nd bottle, waits by the bell.
Team is assuming "moves only when no one is watching" (not in play) from her pausing at the stairs foot.
Keeper phase: she saw Ada all round -> chase, up to 2 rooms. Stairwell -> WARD LOWER (1 room) and stops: Ada is there. WIND-UP on Ada ("she rears back").
In view: Ada (same room), Cass (Rotunda through the door), Bram (inside dark Linen store looking OUT: dark only blocks view from outside, so he sees her; she cannot see him).
Laws: water none; mimic no noise; hides in view -> no.
Sand runs out after this phase -> PEAK for the R5 and R6 Keeper phases. Announced.
Problems:
R4-1. Photo of a room where she stands undisguised: the hides Law card only says a photo "flips that room's token". With no token, nothing. But the Wardens hoped a photo would also test another Law; the result is a non-result. Fine.
R4-2. Moving while watched is strong NEGATIVE evidence against "moves only when unwatched", but no rule lets players formally rule out a Law except by a wrong mark. Fine for deduction.
R4-3. Dark-room view asymmetry (Bram inside dark room sees out, she can't see in) is only implied by "(from outside)". Worth a sentence in Rulings.
R4-4. SCRIPT CONFLICT (important): the horror script's mandatory in-view line "Fog thickens and the lights dim one by one" resembles the tell of "It grows bolder in the dark" ("Lights flicker in the room it is about to enter"). The same sheet says "Don't use a line that sounds like a Law's tell unless that Law acted." The team's notebook flagged "bolder in dark" from it. Fix: change the in-view line (e.g. "The air goes cold and smells of carbolic").

## Round 5 (PEAK 1/2)
Ada (wound up): Ward lower -> Rotunda -> Annexe hall (2 plain moves). Bram: lights candle stub, hides in Linen closet (she cannot see into the dark linen store -> hidden out of sight). Cass: rings Rotunda bell (NOISE, loud) -> Annexe hall.
Keeper phase (Peak, 2 rooms): Knowledge: saw Ada enter the Rotunda (through the door); Cass in Rotunda in view; bell noise 1 room away. Ward lower -> Rotunda: from there the Annexe hall is in view through the archway, Ada + Cass there -> continue -> ANNEXE HALL. Fair: every step follows a sighting.
STRIKE: Ada still carries the wind-up marker and is in her room after the move -> HIT, Ada INJURED.
New WIND-UP: Ada again (relentless: a second hit downs her).
MIMIC (noise this round; first use): Lure in BOILER ROOM (1 from her; dark so nobody outside can see in). Voice: Bram (she heard his whisper from the dark linen store while she stood in Ward lower). "You hear Bram calling from the Boiler room." Nearest Warden who cannot see it: Ada and Cass tie (1 room). Keeper picks Cass (forcing Ada would pull her out of the wind-up). Cass's next action = move to Boiler room.
Water: no crossing. Hides: ends in view -> no disguise. Bell does nothing (flees-bell not in play).
Problems:
R5-1. BIG: Wind-up + Peak chase. "They get one full turn to react", but in Peak she moves 2 rooms after them and the marker stays, so running 2 rooms (the max for an un-injured, non-sprinting Warden; sprint is 2 too) cannot escape a Peak wind-up if she saw where you went. Only hide out of sight, or break line of sight through a dark room/stairs. Rule as written = hit. Rulings list when wind-ups clear but not "the target leaves her room". Suggest: a wind-up clears if the target is not in her room at the start of her move (i.e. leaving her room always saves you), or she may only strike if she started the phase in the target's room.
R5-2. Mimic ties: "The nearest Warden who cannot see that room" — no tie-break. Keeper chose. Suggest: the Warden who spoke last / table order.
R5-3. Mimic "after any noise" — does the noise need to be within her hearing (2 rooms)? Bell was 1 room away, so moot here.
R5-4. "Last voice it heard" — the card lets the Keeper name ANY Warden ("[a Warden]"). The Law's name implies the voice must be one she heard. I required that.
R5-5. Lure is forced even when the team knows the Warden named is elsewhere (Bram in linen). That is strong: the mechanic is "lose an action", not deception. Fine mechanically; the fiction is thin.

## Round 6 (PEAK 2/2)
MARK "speaks with the last voice" -> CORRECT (1st correct mark, R6). Based on C20 (tape, doubled voice) + the R5 Lure in Bram's voice while Bram was known to be in the closet.
Ada (injured, wound up): Annexe -> Hydro (north door, dry) -> MORGUE (wades the running south channel; dark).
Bram: stays hidden (no actions). Cass: forced move -> Boiler room (dark); takes relic G. All 3 relics now carried (Ada B, Bram C, Cass G).
Keeper phase (Peak, 2 rooms): Knowledge: saw Ada go into Hydro and Cass into the Boiler room (both through doors from her room). Ada then left Hydro unseen; Hydro's only other exit is the Morgue (or a tub hide).
Choice: chase the wound-up, injured Ada (one hit downs her). Annexe -> HYDRO (1); 2nd step toward Morgue: south channel RUNNING -> WATER LAW blocks. Tell said: "She stops at the water's edge." Ada sees it (inside the dark Morgue looking out into dim Hydro).
Strike: Ada not in her room -> no hit. Ada's wind-up CLEARED (she cannot see Ada in the dark Morgue at the moment of the strike, per Rulings).
No new wind-up (alone in Hydro). Mimic: used R5 (once every 2 rounds) and no noise -> no Lure. Hides: in Ada's view -> no disguise.
Distance: Cass (Boiler) 2 rooms -> gurney wheel, annexe wing. Bram (Linen) 2 rooms -> same.
Peak ends. R7 = RELAX (1 room away from known Wardens; no wind-ups).
Problems:
R6-1. Wind-up clearing by darkness: a Warden can step into ANY dark room adjacent and the wind-up clears (she "cannot see the target"). Combined with R5-1 the escape rule is: dark room or hide, never distance. Unintuitive; write it plainly on the rules page, not only in Rulings.
R6-2. Forced Lure move + "take relic" = the Lure pulled Cass to a relic. The Keeper can't know that from the card; fine, but shows the Lure can help Wardens.
R6-3. Water Law + Morgue: running south channel makes the Morgue a sanctuary from her unless she uses the Solarium shaft (which she can't exit into a room a Warden has in view; Morgue is dark so it's never "in view" from outside, but Ada is INSIDE it -> in view). Same exploit as v1 match 3, now as a safe room rather than safe lair. Fix candidates: running water only blocks while she is chasing / she may cross once per Peak at the cost of her move / Morgue gets a 2nd dry door.
R6-4. Fixed ROOM LINES read as clues: Annexe hall "wet ... narrow footprints that stop mid-corridor" was logged by the team as water evidence (it matches C13 and the water tell "Wet footprints stop dead"). Here the Law happens to be in play, so it doesn't lie, but in a match without water it would. Same rule as R4-4: "Atmosphere must never lie about the rules." Fix: rewrite room lines so none echo a Law tell (Morgue drawer "closed a moment ago" also hints at movement Laws; Ward lower "sheet settles as if someone just stood up" hints at hides).

## Round 7 (RELAX)
MARK "cannot cross running water" -> CORRECT (2nd correct mark, R7). Based on C13 + the visible water tell at the south channel in R6 (+ the Annexe room line, see R6-4). No third mark allowed before the R10 omen.
Ada: stays in Morgue, Watch. Bram: out of the closet -> Annexe hall (salt door, no salt); search socket 6 = C01 FAINT, 1/2 (must continue with his next action). Cass: -> Annexe hall; takes empty flask.
Keeper phase (Relax: 1 room away from known Wardens, no wind-ups): she is in Hydro; Bram + Cass are in view in the Annexe hall (north door), Ada in the Morgue (she can't see in, but knows). Every exit leads toward a Warden or across running water -> she STAYS in Hydro.
Laws: water (no crossing attempted -> no tell). Mimic: no noise. Hides: in view of Bram and Cass -> no disguise.
Relax wrongness: the drip stops.
Next: R8 Build-up (sand turned; event #2 = False ping), R8-R9; Peak R10-R11. R10 omen.
Problems:
R7-1. Relax "1 room away" with no legal away move: stay is allowed, so Relax pins her in place, in plain view, harmless. OK but anticlimactic. 
R7-2. Leaving a hide: no rule says whether it costs an action. Ruled free (part of the Move).
R7-3. 2 correct marks by R7 with the hidden Law still unknown; the 3rd-mark lock until R10 now means 3 rounds of waiting. The hidden Law's only start clue C01 is a faint document in the Annexe hall that Bram is now reading.
R8 start: Build-up 2 begins; event False ping -> Ping token on the Boiler room (Keeper's choice: echoes the R5 Lure, no rule info).
R7-4. "False ping — Put a Ping token in a room of your choice. Nobody placed it." With no Echoes in play, the team knows instantly it is fake; the event only works once someone is an Echo. Suggest: if no Echo, the Keeper says "a radio crackles: '...she's in the [wing]...'" instead.

## Round 8 (Build-up 1/2, event False ping)
Ada stays (Morgue), Watch. Bram completes faint socket 6 = C01 (hides ◆) revealed; holds lit candle, Watch. Cass -> Boiler room (dark), takes lamp oil.
Keeper phase (Build-up; she saw Bram all round, saw Cass go through the boiler door -> chase allowed, 2 rooms).
Options: (a) 2 rooms into the Boiler room and wind up on Cass in a dead end; (b) 1 room into the Annexe hall and wind up on Bram.
Chose (b). Reason: in (a) she would walk past Bram holding a lit candle without touching him, which would PERFORM the tell of "cannot see you by candlelight" (not in play) — a false tell by action. The Keeper rules say atmosphere must never lie; I extended that to her choices when a Warden is openly testing a Law. Bram's candle test then reads honestly: she sees him.
Moved Hydro -> ANNEXE HALL. WIND-UP ON BRAM (candle Law not in play, so the candle doesn't matter).
Laws: water none; mimic no noise (and cooldown OK, but needs noise); hides in view -> no.
Ada: she leaves Ada's view -> say what is missing. Cass 1 room (Boiler, dark; can't see out? Cass inside dark looking out at dim annexe = CAN see her through the door). So Cass sees her too.
Problems:
R8-1. Keeper intent vs false tells: a Keeper can legally "act out" a Law not in play (walk past a candle-holder, stop at a salt line that does nothing). Nothing in the rules forbids it; the horror-script rule only covers spoken lines. Add: "Never choose a move or a pass whose only explanation is a Law that is not in play."

## Round 9 (Build-up 2/2)
Team again logged "lights dimmed before she arrived" as a possible bolder-in-dark tell -> confirms R4-4 (the mandatory in-view script line is a false tell).
Ada stays/Watch. Bram (wound up): Annexe -> Hydro -> MORGUE (wades). Cass: hides in Boiler cabinet (dark room, out of her sight).
Keeper phase (Build-up; saw Bram this round -> chase 2 allowed). Knowledge: Bram went into Hydro then out of sight (Morgue only option, behind running water) -> unreachable. Cass went into the Boiler room in R8 and could not have left without passing her in the Annexe (Boiler's only Warden exit) -> she KNOWS Cass is in there.
Moved Annexe -> BOILER ROOM (1). Strike: Bram not in her room; his wind-up CLEARED (can't see him). No one visible to wind up (Cass hidden out of sight).
SEARCH A HIDE (allowed: Bram escaped by hiding in R5): Boiler cabinet behind the pipes -> CASS FOUND. Listed order is Move, Strike, Wind up, Laws, Search -> no wind-up this phase.
Laws: water none; mimic no noise; hides: Cass in her room (in view) -> no disguise.
Ada/Bram: 3 rooms -> silence.
Sand out -> PEAK R10-R11. Round 10 OMEN at start of R10: "A coat on a hook turns its collar toward you." C15 (photo, hides) replaces Dust on socket 12 (Office), picked with random.Random(3031) from face-down Dust sockets 7/10/12. Not announced which socket.
Problems:
R9-1. "Search a hide" comes AFTER "Wind up" in the Keeper phase order, so a found Warden can't be wound up until next phase, and gets a full Wardens' phase to run. Rule silent on what finding does at all (reveal? strike?). Ruled: found = revealed and seen, nothing else. Suggest: order Search before Wind up, or "if found, wind up on them at once".
R9-2. "Once any Warden has escaped her by hiding" — "escaped" undefined (Bram hid in a room she was not in). Ruled it counts.
R9-3. Omen swap: unclear whether a swapped socket is announced; ruled silent (cards look alike).

## Round 10 (PEAK 1/2; omen read at start)
MARK "hides among ordinary things" -> CORRECT (3rd correct mark, R10, the first round it was allowed). Based on C01 (coat too many) + the omen (coat on a hook). Never saw her disguised. ALL 3 LAWS MARKED, 0 wrong marks.
Ada: Watch. Bram: searches socket 9 in the dark Morgue (flashlight 8->7) = C23 FAINT; his next action was Watch -> per Rulings the first action is WASTED, card stays face down. Cass: SPRINT (NOISE) Boiler -> Annexe -> Hydro, then -> Morgue (wades). All three Wardens now in the Morgue, with all 3 relics.
Keeper phase (Peak 2 rooms): saw Cass sprint out (in view in Annexe), heard the sprint. Boiler -> Annexe -> HYDRO (2). She stops there; the running channel is between her and the Morgue (she has no move left, so the water Law does not "act" -> no tell).
Strike/wind-up: nobody in her room.
MIMIC (noise = sprint; last used R5): Lure in the ANNEXE HALL (1 from her). Voice: Cass (the last voice she heard: shouting in the Boiler room). Nearest Wardens who cannot see the Annexe: all 3 in the Morgue (tie, 2 rooms). Keeper chose BRAM (holds the light). Bram's next action must move toward the Annexe = INTO HYDRO, her room.
Hides: in view (they see out of the dark Morgue) -> no disguise.
Problems:
R10-1. BIG: HOW DO WARDENS FIND THE LAIR? No v2 rule, clue or tell identifies the lair among the 3 LAIR? rooms. The rites "scream ... she moves 2 extra rooms toward the lair" only after a full rite set. The team is about to guess (Morgue). If the rites are done in the wrong room, is anything spent? Can they redo? Rules are silent. Suggest: a lair tell (her far sounds come from it in Relax; or a photo of the lair shows her shape), or "the lair is the room she returns to in Relax".
R10-2. Faint search + other action: rule applied strictly (wasted) but the Warden can't know it's faint until it's turned. The card back should mark faint, or the Warden should learn it's faint and keep the option for their next action.
R10-3. Lure forcing a move INTO her room: the card allows it ("moving toward it"). Strong but legal; it's the scariest moment this match.
R10-4. The 3rd-mark lock (round 10) is the real pacing gate: the team had all relics by R6 and 2 marks by R7, then waited 3 rounds.
R10-5. Team flagged the R9 hide search as feeling unfair ("hid in the dark, yet she walked straight to the cabinet"). It was fair by deduction (only exit, she stood in it all round; only one hide in the room), but my narration "as if she watched you go in" sold it as omniscience. Lesson for the horror script: when she acts on deduction, show the deduction ("She looks at the only door, then at the only cabinet").

## Round 11 (PEAK 2/2)
Wardens gamble the Morgue is the lair. Silence at the table (mimic rite). Ada photographs the Morgue (hides rite); Bram forced into Hydro (HER ROOM) then back into the Morgue; Cass fills the flask at the south channel door and pours it in the Morgue (water rite).
Ruling: the Morgue is NOT the lair (Solarium is). Rites in a non-lair room do nothing; none of these 3 rites is loud, so she hears nothing. Told them "nothing takes hold". The flask is now empty again (poured).
Keeper phase (Peak 2): she is in Hydro, Wardens all in the Morgue behind running water. Only routes to them: across the channel (blocked) or the Solarium shaft (7+ rooms, and she can't leave a shaft into a room a Warden has in view, i.e. the occupied Morgue). The Morgue is a perfect sanctuary. Hydro is the only Warden exit from the Morgue -> she STAYS in Hydro, guarding the chokepoint. Fair: she saw Bram step in and out.
Strike/wind-up: no Warden in her room at her phase. Mimic: no noise this round -> no Lure. Water: no crossing attempted. Hides: in view -> no.
Director: Peak over. R11+ no Relax -> Build-up R12-R13 (event #3 Distant omen at R12 start); Peak R14-R15; R15+ always Peak; end of R17 = loss.
Problems:
R11-1. BIG (same as R10-1): wrong-room rites. Rules are silent; ruled "nothing takes hold", which tells the team the lair by elimination at the cost of a whole round. Consumable cost: the flask pour (must refill) and nothing else. Suggest rule: "Rites outside the lair do nothing and are spent" + a lair tell.
R11-2. Water Law + Morgue sanctuary (R6-3) is now the dominant strategy: the team is safe indefinitely in the Morgue; she can only camp the baths. The match becomes a standoff until they must leave for the lair. Camping is legal but dull; the honest-monster rule forbids her from just knowing more.
R11-3. Forced Lure move into her room: no rule says what happens when a Warden ends a move in her room during the Wardens' phase (only the disguise rule reacts). Correct per rules: nothing, unless wound up. That defangs the Lure; consider "a Lured Warden who enters her room is wound up at once".
R12 start: Build-up 3; event Distant omen. I described a palm knocking on glass on the first floor -> this points at the Solarium (the only glass room; its room line is a frost palm). KEEPER IMPROVISATION / LEAK: I used the "distant omen" as a lair hint because the rules give the Wardens no way to find the lair (R10-1). The director is allowed hints (CLAUDE.md rule 4), but no card says the omen may or should point at the lair. Suggest making that explicit: "Distant omen: describe something wrong near her lair."

## Round 12 (Build-up 1/2, event Distant omen)
Ada: Morgue -> Hydro (her room) -> Annexe. Bram: -> Hydro; switches NORTH valve ON (NOISE). Cass: -> Hydro -> Annexe (wading the north channel, now running).
Ordering note: Ada crossed the north door while dry, Cass after it ran. Wardens wade freely either way.
EXPLOIT: both channels now run. Hydro's only exits are the north door (running) and the south door (running); no shaft. SHE IS CAGED IN THE BATHS for as long as the valves stay on. Nothing in the rules lets her switch a valve or cross. She can never reach the Solarium, the binding, or the Wardens again unless they come into the baths.
Keeper phase (Build-up): cannot move. Bram is in her room -> WIND-UP ON BRAM. Strike: none wound up.
MIMIC (noise = valve; last used R10, OK): Lure in BOILER ROOM (2 from her via the Annexe; dark). Voice: Cass (last voice she heard at the table). Nearest who cannot see the Boiler room: Ada and Cass in the Annexe (1 room). Keeper chose ADA (injured, slowest). Ada's next action = into the Boiler room (dead end, wrong way).
Water: she tests the north door -> TELL "She stops at the water's edge" (seen by Bram in-room and Ada/Cass through the door). Hides: in view of Bram -> no disguise.
Problems:
R12-1. CRITICAL: VALVE CAGE. Water Law + Hydro has two channel doors and no shaft -> one valve action imprisons her for the rest of the match. With 2 rounds of play left before a guaranteed win path. Fixes: (a) a channel blocks her only while she is chasing/in Peak, (b) she may cross running water by taking a hit/losing her next move, (c) give Hydro a shaft (e.g. Hydro<->Boiler), (d) valves reset after 2 rounds, (e) one valve max on at a time (switching one turns the other off).
R12-2. Lure is the only lever left to the Keeper once she is caged; it can only waste Warden actions.

## Round 13 (Build-up 2/2)
Ada: forced -> Boiler room (dark, empty), back -> Annexe. Bram (wound up): wades out -> Annexe. Cass: fills flask at the north channel door (from the Annexe side).
Keeper phase: caged in Hydro, no move. Strike: Bram not in her room -> no hit. Wind-up marker: she can still SEE Bram (Annexe through the north door, dim), so per Rulings it isn't cleared, but she can never reach him. Ruled: wind-up lapses (removed) when the target is out of her room at her strike. 
Wardens all in view -> no disguise. Mimic: no noise this round, used R12 -> nothing. Water: passive.
Sand out -> PEAK R14-R15; R15+ always Peak.
Problems:
R13-1. Wind-up lifetime: rules never say the marker is removed after a strike step where the target escaped. In R5 I kept it (Ada hit after 2 rooms); here I removed it. Inconsistent because the text is silent. Rule needed: "The wind-up marker is removed at the end of every Keeper phase whether or not she strikes" (or it persists — but pick one).
R13-2. Filling the flask "at a door with running water" — from which side? Ruled either side. With her caged that matters little, but normally filling from the far side of a channel she can't cross is a free safe action.

## Round 14 (PEAK 1/2)
Ada passes camera + relic B to Bram (stays in Annexe, injured). Bram and Cass each sprint twice (4 NOISES): Annexe -> Rotunda -> Ward lower; Stairwell -> Ward upper.
Keeper phase: caged, no move. Ada in view (Annexe). No strike/wind-up.
MIMIC (noise; last R12): Lure in ROTUNDA (2 from her). Ada (1 room) can see the Rotunda through the archway -> excluded. Nearest who can't see it: Bram and Cass (3 rooms) tie; Keeper chose BRAM. Voice: Ada (heard at the table). Bram's next action: a move toward the Rotunda (down the stairs).
Hides: Ada has her in view -> no disguise.
RULES QUESTION answered (IMPROVISED): R17 is a hard cap. Win = she is sealed AND at least one Warden stands in the Ambulance bay by the end of round 17 (a Warden already waiting there counts). Anyone not in the bay at the end of the collapse, or at the end of R17 if sooner, is lost.
Problems:
R14-1. Collapse vs round cap: "lose at the end of round 17" and "Collapse: you have 3 rounds" conflict when the seal happens in R15+. Also "reaches the Ambulance bay in time" lets a team park one Warden in the bay early; the win then needs nobody else to escape. Suggest: the collapse clock always runs its 3 rounds even past R17, and the escape needs the Warden who sealed, or a majority.
R14-2. Stairwell room line "Something on the floor above shifts its weight" fired while she is caged downstairs: a fixed room line that lies about her position. Script says "atmosphere must never lie about the rules" — positions are not rules, but this one actively misleads. I did NOT read it (skipped). Room lines should be about the room only.

## Round 15 (PEAK, always from now)
Ada: -> Rotunda -> AMBULANCE BAY. Bram: forced -> Stairwell, back -> Ward upper. Cass: socket 10 = Dust; -> SOLARIUM (the lair).
Keeper phase: caged. For the first time NO Warden has the baths in view -> HIDES LAW: she DISGUISES (first time all match). Furniture tokens: Hydro (hers), SOLARIUM (Cass there, sees it appear), WARD UPPER (Bram there, sees it). Tell said: "Something slow is breathing." (Law acted where Wardens could see the tokens appear.) Disguise clock: 3 rounds.
Mimic: no noise. Water: passive.
Problems:
R15-1. Disguise decoy placement: "put face-down Furniture tokens in her room and 2 others" — any rooms, any distance, even occupied ones? I put them in rooms with Wardens (legal as written). Very scary, but it lets the Keeper drop a "maybe-her" token next to any Warden anywhere on the map, while the figure is caged far away. Suggest: decoys within 2 rooms of her.
R15-2. Disguise is only possible here because the Wardens all left; in 15 rounds the hidden Law acted ONCE, and only after it was marked. The always-hidden Law's only in-play evidence was C01 + the omen. Its counter (photograph) never mattered. The Law is nearly inert when she is chasing all the time (rule: she must end OUT OF VIEW, which a chasing monster rarely does).

## Round 16 (PEAK)
Silent table (mimic rite done). Bram -> Solarium; photographs it (hides rite; also flips the Solarium Furniture token = plain furniture, a decoy). Cass pours the flask (water rite), Watch. All 3 relics in the lair. ALL 3 RITES DONE IN THE LAIR in one Wardens' phase -> binding ready; seal possible next Wardens' phase.
Keeper phase: rites scream -> "moves 2 extra rooms toward the lair": she is caged (both channels) AND disguised -> cannot move. Disguise not dropped (no Warden ended an action in her room).
Mimic: no noise (rites are not loud). Water: she tries to answer the scream -> blocked at the north channel; nobody can see it -> no tell spoken. Distance: everyone 3+ rooms -> silence (only the scream described).
Problems:
R16-1. Rite scream vs disguise: "Disguised, she cannot move" and "she moves 2 extra rooms toward the lair" conflict. Ruled disguise wins (moot here, she's caged). Suggest: the rites' scream drops any disguise.
R16-2. With her caged since R12 the finale had zero threat; the binding was a formality. Root cause R12-1.
R16-3. Keeper self-critique: I narrated "in the photo there is a shape standing behind Cass" for flavour. That breaks the horror-script rule (it echoes the hides Law's photo counter and implies she's in the Solarium while she is caged). The team saw through it, but the script needs a hard line: "A photo shows only what the token says."

## Round 17 (PEAK, last)
Bram SEALS in the Solarium (she is not in the lair, so allowed) -> BOUND. Bram sprints -> Stairwell. Cass sprints Solarium -> Ward upper -> Stairwell, sprints -> Ward lower -> Rotunda. Ada holds the bay.
Collapse: "The ceiling groans." Rubble blocks the Annexe hall archway (not on any escape route).
End of R17 (my R14 ruling): bound + Ada in the bay = WARDENS WIN. Bram (Stairwell) and Cass (Rotunda, one room short) are LOST in the collapse.
R17-1. The hard cap turned the collapse into an instant cut-off: the 3-round collapse rule never ran. Two Wardens lost to a ruling, not to her.

## MATCH RECORD
Outcome: BOUND, win (Ada escaped; Bram and Cass lost in the collapse at the R17 cap). Last round 17.
Correct marks: R6 last voice (C20 + Lure), R7 running water (C13 + visible tell at the channel), R10 hides (C01 + omen). Wrong marks 0.
Hits 1 (Ada R5). Downs 0. Echoes 0. Wind-ups 4 (Ada R4, Ada R5, Bram R8, Bram R12). Lures 4 (R5, R10, R12, R14), each a forced move. Hide search 1 (Cass found R9).
Laws that ACTED: mimic (Lure x4 forced moves), water (blocked her R6, R10-11 chokepoint, R12 cage, R14, R16), hides (disguise once, R15, after it was marked).
