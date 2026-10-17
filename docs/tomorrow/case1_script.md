# Case 1: "The Kitchen at 2B" — the script

Tomorrow's Files, Harrow Court. This is the whole case for reading: every call, document, line, branch and ending.
The game reads the words from data, and that data is the source of truth:
`data/scenarios/case1_kitchen_2b.yaml` (people, dialogue, clue documents, echoes, interventions) and
`data/scenarios/case1_kitchen_2b_text.yaml` (the office: calls, voicemails, papers, photo captions). This page was
written from them on 2026-10-17, and the photo art briefs below exist only here. Design: `research/31_TOMORROWS_FILES.md`.

**Sound cues** appear as <sub>[sound.x]</sub>. They are placeholders for the audio pass, and each one names one sound.
Lines in *(brackets)* are subtitles for sounds or stage directions.

## The truth, in one breath

Dennis Harker in 3D photographs everyone in Harrow Court: through windows, on the stairs, at the bus stop. Seven
years ago one of his frames was a girl at a ferry rail: your sister. Irene Vale in 2B saw the pictures. She recognised
the face from the MISSING posters and told him on Tuesday that she would write to the police. On Wednesday he asked the
porter which milk crate was 2B's. The dairy leaves the residents' milk in the laundry crates at dawn. On Thursday
afternoon at 16:30, under cover of Mr Hurst's piano, he goes down to the laundry in gloves and doctors the Vales' pint
with darkroom toner, then presses the foil cap back; at 17:30 he goes down again to look at it (the cap's second
crease). The pint waits in its crate. At about 23:12 Irene pulls her milk up on the dumbwaiter, the
way the residents do. At 23:15 she makes tea, and at 23:20 she collapses. Harker climbs down the shaft and comes through
the hatch for the photographs and the letter. She is still alive, so he uses the knife from her own block. He leaves the
way he came. At 23:31 Martin comes home off the back shift, finds her and pulls the knife out. The police take him.

## Cast

| Person | Who | Voice |
|---|---|---|
| Your sister | Vanished seven years ago. Calls the office. | Warm, quiet, too close to the mic, never hurried. Sounds nineteen, the age she was when she vanished. |
| Irene Vale | victim, 2b_living | 41, primary teacher. Dry, quick, kind underneath. Clips her words when she's frightened. |
| Martin Vale | suspect, 2b_living | 44, docker. Loud, blunt, frightened underneath. Talks over people. |
| Dennis Harker | killer, 3d_living | 53, photographer. Soft, warm, unhurried. Always offering help. Uses your name once he has it. |
| Ade Okafor | porter, g1_living | 58, the porter. Formal, warm, proud. Says 'this building' like other people say 'my family'. |
| Dorothy Rook | witness, 1a_hall | 81, widow. Sharp, precise, never raises her voice. Every sentence sounds like a verdict. |
| Leonard Hurst | neighbour, 2a_living | 74, retired music teacher, widower. Soft, careful, apologetic. Fills silences with 'well'. |
| Gemma and Rob Pryce | neighbour, 1c_living | Gemma, 26: fast, funny, worn out. Rob, 28: a wall away, always mid-sentence. Only Gemma talks to you. |

## 1. The office, before the case

The Warden's desk at night. The desk phone rings, and a drawer that was never there sits in the case cabinet:
TOMORROW'S FILES. The opening call rings before the file is opened.


*On the phone: Unknown caller* (`call.case1.opening`)

> *(The desk phone rings three times, stops, and rings again.)* <sub>[sound.phone_ring]</sub>  
> *(Rain on the line. Someone breathing, close.)* <sub>[sound.line_hiss]</sub>  
> **YOUR SISTER:** Don't say anything. Just listen.  
> **YOUR SISTER:** There's a new drawer in the cabinet. It wasn't there this morning.  
> *(A pause.)* <sub>[pause.2s]</sub>  
> **YOUR SISTER:** Harrow Court. Flat 2B. Her name is Irene.  
> **YOUR SISTER:** She dies tomorrow night. Twenty past eleven.  
> *(Static. When her voice comes back it is nearer.)* <sub>[sound.static]</sub>  
> **YOUR SISTER:** You have eleven minutes. Find out how she died.  
> **YOUR SISTER:** Don't look under the bed.  
> *(A breath. Almost a laugh.)* <sub>[sound.breath]</sub>  
> **YOUR SISTER:** I missed you.  
> *(The line goes dead.)* <sub>[sound.line_dead]</sub>  


## 2. Tomorrow: Thursday, 23:52, the scene (12 minutes)

The Wardens arrive through the case file. Harrow Court is silent. There is police tape across 2B, and the lift is stuck
between floors 1 and 2. Nobody lives here tonight: doors stand ajar, Mrs Rook's chain hangs loose, and the porter's
lamp burns over an empty desk. Somewhere in the core the Echo is resting.

The scene answers **how** (poison, then the knife), **when** (23:20), **which way** (the hatch), **not Martin** (tape
23:31), **who** (3D) and **why** (the photographs, and your sister). The sister warned you about the bed. If you look
under it, the clue is there, and so is the office's own phone number.


### The documents and objects (what the player reads)

Each clue: where it is, whether it is a **key** clue (three key clues = "understood too much"), and what it proves.

#### Under the sheet  
`clue.body` · room.2b_kitchen  
Proves: She died at 23:20.

> She is on her side by the table, one slipper off.  
> The chair went over with her. She fell first.  
> Her watch has stopped. The glass is cracked. 11:20.  
> Whatever else was done to her was done after.  

#### The knife  
`clue.knife` · room.2b_kitchen  
Proves: Martin came home after she was dead.

> From the Vales' own block. One slot empty.  
> Bagged and tagged. The label: 'Prints - husband - smeared.'  
> Smeared the way they are when you pull something out, not when you push it in.  

#### The teacup  
`clue.almond_teacup` · room.2b_kitchen · **key**  
Proves: Irene was poisoned before she was stabbed.

> Rolled under the table. Not broken.  
> A skin of tea in the bottom, milky.  
> It smells of bitter almonds.  

#### The milk, and the note on the fridge  
`clue.milk_bottle` · room.2b_kitchen · handwriting: Irene Vale  
Proves: Irene was poisoned before she was stabbed.; The poison was in the milk, and the milk sat in the laundry crate store.

> Gold top. The foil cap has been lifted and pressed back down. Twice, by the creases.  
> On the fridge door, under a magnet:  
> 'M - milk's in the crate downstairs. I'll pull it up on the hatch when I make tea. I.'  

#### Footprints  
`clue.wet_footprints` · room.2b_kitchen  
Proves: The killer came and went through the dumbwaiter hatch.

> Wet prints on the lino. Stockinged feet, a man's size.  
> They start under the hatch, not at the door.  
> They smell sharp and sour. Darkroom fixer.  

#### The dumbwaiter hatch  
`clue.unlatched_hatch` · room.2b_kitchen · **key**  
Proves: The killer came and went through the dumbwaiter hatch.

> A painted hatch, 60 cm square, at worktop height.  
> The kitchen latch is still down. The hatch opens anyway.  
> Someone lifted the inner catch from the shaft side. With a wire, by the scratches.  

#### Coroner's tag  
`clue.coroner_tag` · room.2b_kitchen  
Proves: She died at 23:20.; Martin came home after she was dead.

> CITY CORONER - BODY TAG 0314  
> VALE, Irene M. F. 41. Flat 2B, Harrow Court.  
> Found: 23:31, kitchen floor, by husband.  
> Time of death (est.): 23:20, +/- 5 min.  
> Collapse before wound. Flushed skin. Almond odour at mouth.  
> Retain: cup, milk bottle. Query poison.  

<sub>Checked against the sim (unchanged night, for most of each stated time): event.collapse 23:20–23:20; event.martin_finds_body 23:31–23:32</sub>

#### CCTV log card, lobby, tape 4  
`clue.cctv_tape` · room.lobby · **key** · handwriting: Ade Okafor  
Proves: Martin came home after she was dead.

> HARROW CT - LOBBY CAMERA - TAPE 4 - THURS  
> 15:00 Tape in.  
> 15:20 Nurse, 2D, out to work.  
> 15:50 Mrs Vale, 2B, in from school.  
> 23:31 Mr Vale, 2B, in off the back shift.  
> No other callers. Street door locked 20:00 on. A.O.  

<sub>Checked against the sim (unchanged night, for most of each stated time): event.nurse_leaves 15:20–15:20; event.irene_home 15:50–15:50; Irene Vale in room.lobby 15:50–15:50; event.martin_arrives 23:31–23:31</sub>

#### Dalton's Dairy delivery chit  
`clue.crate_tag` · room.laundry  
Proves: The poison was in the milk, and the milk sat in the laundry crate store.

> DALTON'S DAIRY - ROUND 14 - HARROW COURT  
> Delivered Thurs 06:40. Crates by the dumbwaiter, laundry.  
> Residents pull up their own. Do NOT leave on landings.  
> 2B - 1 pt gold top - PAID  
> 1A - 1/2 pt - owes 2 wks  
> 3D - cancelled ('goes off in the darkroom heat')  

#### The darkroom bench  
`clue.chemical_stain` · room.3d_darkroom · **key**  
Proves: Dennis Harker in 3D did it.; Irene was poisoned before she was stabbed.

> Three trays under the red lamp. Developer, stop, fix. A fourth, rinsed and dry.  
> A brown tin, TONER - POISON. Dust on the lid, and a clean thumbprint in it.  
> On the towel, a ring the size of a milk bottle's base.  

#### Contact sheet, torn  
`clue.contact_sheet_scrap` · room.3d_darkroom · handwriting: Dennis Harker  
Proves: Dennis Harker in 3D did it.; Irene saw his photographs, and one of them was of your sister.

> Thirty-six frames. Windows, the stairs, the bus stop. Grease pencil in the margins:  
> '1A - always at the glass. Careful.'  
> '2A - piano 4.30pm. Never looks out.'  
> '2B - I.V. Back shift husband. SAW ME. 11/3.'  
> Frame 36: a girl at a ferry rail. Your sister, seven years ago.  
> '36 - not for printing.'  

#### Irene's letter, unfinished  
`clue.police_letter` · room.2b_living · handwriting: Irene Vale  
Proves: Irene saw his photographs, and one of them was of your sister.; Dennis Harker in 3D did it.

> To the officer in charge, Harbour Road station.  
> I am writing about the man in flat 3D, Mr Dennis Harker.  
> He photographs all of us. Through our windows. On the stairs.  
> One of the girls in his pictures went missing seven years ago. I know her face from the posters.  
> I told him on Tuesday I would write to you. He said  
> (The letter stops there.)  

#### The shaft door, second floor  
`clue.hatch_scrape` · room.2_stair  
Proves: The killer came and went through the dumbwaiter hatch.; Dennis Harker in 3D did it.

> Fresh scrapes inside the service door, at knee height. Someone climbing.  
> A smear on the frame. Sour. Fixer, like the footprints.  
> Above it, on the rungs, more smears going up. Not down.  

#### Mrs Rook's notebook  
`clue.rook_notebook` · room.1a_hall · handwriting: Dorothy Rook  
Proves: She died at 23:20.; The killer came and went through the dumbwaiter hatch.

> THURS.  
> 15.12 Okafor. Rounds. Whistling again.  
> 15.50 Mrs Vale in from school. Twenty minutes at his desk, talking.  
> 16.33 3D down. Gloves on. Indoors in gloves.  
> 16.58 3D up again. Quick.  
> 17.33 3D down AGAIN. Gloves.  
> 17.53 3D up.  
> 23.03 Okafor. Rounds. Not whistling.  
> 23.20 Something heavy went over upstairs. Then the shaft. Knock. Knock.  
> 23.20 to 23.31 NOBODY on the stairs. I was at my door.  
> 23.31 Mr Vale up. Running by the top.  
> Who uses the shaft??  

<sub>Checked against the sim (unchanged night, for most of each stated time): Ade Okafor in room.1_corridor 15:12–15:12; Irene Vale in room.lobby 15:50–16:09; event.rook_sees_harker 16:33–16:33; Dennis Harker in room.laundry 16:37–16:54; Dennis Harker in room.laundry 17:38–17:49; Ade Okafor in room.1_corridor 23:00–23:06 (off stage, in the time jump: checked against his schedule); event.collapse 23:20–23:20; event.harker_via_dumbwaiter 23:20–23:20; Dennis Harker never in room.1_stair 23:20–23:30; Dennis Harker never in room.1_corridor 23:20–23:30; event.martin_arrives 23:31–23:31</sub>

#### The porter's round book  
`clue.round_book` · room.lobby · handwriting: Ade Okafor  
Proves: The poison was in the milk, and the milk sat in the laundry crate store.; Dennis Harker in 3D did it.

> WEDS. 21.10 Mr Harker (3D) at desk. Asked which crate is 2B's. Says he owes them a pint.  
> THURS. 15.10 Round. B: crates in, 2B pint in its crate. Boiler 60. Cages locked.  
> 1: Pryces at it again. 2: Mr Hurst's door open, told him. 3: 3D chemical smell. Spoke to him before.  
> 23.00 Round. 1, 2, 3 quiet. 2B kettle on. 3D red light under door.  
> 23.12 Round done. Did not get down to B.  

<sub>Checked against the sim (unchanged night, for most of each stated time): Ade Okafor in room.laundry 15:25–15:44; Ade Okafor in room.3_corridor 23:00–23:12 (partly in the time jump: those minutes checked against the schedule); Ade Okafor never in room.laundry 23:00–23:12 (partly in the time jump: those minutes checked against the schedule)</sub>

#### Under the bed  
`clue.under_bed` · room.2b_bedroom · handwriting: Irene Vale  
Proves: Irene saw his photographs, and one of them was of your sister.; Dennis Harker in 3D did it.

> A shoebox under the bed. You were told not to look.  
> A MISSING poster, seven years old, folded small. Your sister's face.  
> On the back, in Irene's pencil: 'Same girl. 3D. Frame 36. Tell police Thurs.'  
> Under it, a phone number written twice and underlined.  
> It is the number of the phone on your desk.  
### The echoes: Irene's last minutes

| Scene time | Room | Story time | What you hear / see |
|---|---|---|---|
| 0:40 | room.2b_kitchen | 23:05 | A kitchen chair scrapes back from the table. She sits to wait for the kettle. |
| 0:58 | room.2b_kitchen | 23:07 | The cold tap runs. Pipes knock. The kettle is filled and set down. |
| 1:10 | room.2b_kitchen | 23:12 | The dumbwaiter rope squeals in its pulley. Something small comes up the shaft. |
| 1:15 | room.2b_kitchen | 23:15 | The kettle clicks off. The cold stove ticks, though nothing is lit. |
| 1:36 | room.2b_kitchen | 23:16 | A spoon against china, three turns. A cup set on a saucer. |
| 1:52 | room.2b_kitchen | 23:20 | The teacup tips and rolls in a slow half-circle across the table. |
| 1:58 | room.2b_kitchen | 23:20 | The chair goes over. Nothing is in it. |
| 2:04 | room.2b_kitchen | 23:20 | The dumbwaiter hatch slides up an inch, on its own, and stays there. |
| 2:10 | room.2b_kitchen | 23:21 | A plate drops off the drainer and breaks. Then nothing. |
| 2:30 | room.2b_kitchen | 23:22 | A blade drawn slowly out of a wooden block. No more than that. |
| 3:10 | room.2_stair | 23:24 | Inside the shaft on 2: two knocks, climbing. Up, not down. |
| 4:20 | room.2b_hall | 23:31 | A key in 2B's front door. A man's voice, far off: 'Irene? Love?' |
| 6:40 | room.2b_hall | – | The Vales' hall phone rings. If answered: a breath, then your sister, close: 'You're slow.' |

### "You understand too much"

After 3 key clues the sim wakes the Echo (a cue, never a position) and the whole building hears this:

> *The street door buzzer. Long. Somebody downstairs is leaning on it.* <sub>[sound.buzzer_long]</sub>  
> *(Silence.)* <sub>[pause.3s]</sub>  
> *(The street door opens. Rain.)* <sub>[sound.street_door]</sub>  
> *Wet steps on the lobby floor. Unhurried. Stockinged feet.* <sub>[sound.footsteps_terrazzo]</sub>  
> *(Click. The stair light comes on.)* <sub>[sound.stair_timer_on]</sub>  
> *On the stairs now. A step, a step. A pause at every landing.* <sub>[sound.footsteps_stairs]</sub>  
> *The stair light clicks off. The steps don't slow down in the dark.* <sub>[sound.stair_timer_off]</sub>  
> *They stop. Nobody arrives. Leave with what you have, or stay for the rest.* <sub>[pause.4s]</sub>  


## 3. Back at the desk

Back from Tomorrow the desk phone rings once more before Today. In data as `call.case1.between` (`when: after_tomorrow`,
`unless_clue: clue.under_bed`) and its variant `call.case1.between_looked` (`if_clue: clue.under_bed`); the drawer's
CONTINUE waits until it is answered (P3, CaseDesk):

> *(The phone rings once. Picks itself up.)*  
> **YOUR SISTER:** You saw her.  
> **YOUR SISTER:** Now go back. Not tomorrow. Today. Three o'clock. The building's awake.  
> **YOUR SISTER:** The old woman on the first floor writes everyone down. Be someone worth writing down.  
> *(A pause.)*  
> **YOUR SISTER:** Save her. If that's what you want to do.  
> *(The line goes dead.)*

Variant if `clue.under_bed` was read: she opens with *"You looked."*, then a breath, then *"I asked you one thing."*



## 4. Today: Thursday, 15:00 to 18:00 (about 11 minutes), then the jump to 23:10

The same building, alive, in daylight (owner decision D-24): afternoon sun through the windows, housework through
the walls. Ade goes up on his three o'clock round at 15:10 (the lobby is empty until 15:45), the nurse in 2D goes out at
15:20, the Pryces row in 1C. Irene is at school: she comes in by the street door at 15:50 with her exercise books and
spends twenty minutes at the porter's desk with the post, then goes up to mark in her living room. Mr Hurst's piano
starts at 16:30 (a clock you can hear), and under it Harker goes down to the laundry; Mrs Rook's chain rattles as he
passes, and she will tell you about it. At 17:00 the phone on the porter's desk rings. Ade answers: *"Harrow Court."
… "Hello?" … "Yes. Yes, there are."* He hangs up and looks at you. The baby in 3B cries at 17:15. At 17:30 Harker goes
down again. While he is down (about 16:30–17:00 and 17:30–17:55) his darkroom is empty: two chances at the contact
sheets, and the milk can be swapped any time after his first trip.

Nothing needs you every minute. A Warden can **wait** (sit it out until a time, at most half an hour at once): the sim
runs the afternoon on, and stops early if anyone notices you. With friends, everyone in play has to ask; nobody can
wait through a conversation, a hunt, or a friend who has dropped out.

At 18:00 the clock jumps to 23:10 and the Deadline begins, at night. The evening is not played: everyone is where the
night has them (Irene in her kitchen with the kettle on, Ade on his eleven o'clock round, Harker in his darkroom), and
whatever you changed in the afternoon still holds. You are put on the stair landing of your floor (the lobby on the
ground floor): nobody finds you standing in their kitchen five hours later, and a chase ends with the afternoon.

People keep their schedules. They notice you, they talk (short lines, 2–3 choices, trust −2…+3), and each says something
when they catch you where you shouldn't be. Nobody here is a monster. The danger is being seen, being late, and what your
changes do.


### Timeline of the day and the night (authored truth, unchanged)

| Time | Event | Needs / blocked by | Sound |
|---|---|---|---|
| 15:00–23:19 | `event.harker_alerted_search` | harker_alerted, sheets_taken / not harker_searching |  |
| 15:20 | `event.nurse_leaves` |  | The street door: the lock, the street for a second, the heavy door sighing shut. |
| 15:30 | `event.pryces_argue_1` |  | Through the 1C wall: a row, two voices, words lost. A door slammed. A laugh, then worse. |
| 15:50 | `event.irene_home` |  | The street door: the lock, the street for a second, the heavy door sighing shut. |
| 16:30 | `event.piano` |  | 2A: a slow nocturne on an upright piano, a little out of tune. A clock you can set by. |
| 16:30–16:55 | `event.rook_sees_harker` |  | 1A: a door opened on its chain, an inch, as someone goes by on the stairs. Then shut. |
| 16:35–16:55 | `event.milk_poisoned` |  | Laundry: two milk bottles touch. Glass on glass. Small and very clear. |
| 16:55 | `event.pryces_argue_2` |  | Through the 1C wall: a row, two voices, words lost. A door slammed. A laugh, then worse. |
| 17:00 | `event.lobby_phone` |  | The porter's desk phone. Ade: 'Harrow Court.' Pause. 'Hello?' Pause. 'Yes. Yes, there are.' He hangs up and looks at you. |
| 17:15 | `event.baby_cries` |  | A baby crying in 3B, through the ceiling, then hushed. |
| 17:30–17:50 | `event.harker_checks_milk` |  | Laundry: a foil cap eased off a bottle, slowly, and pressed back down. |
| 17:45 | `event.pryces_argue_3` |  | Through the 1C wall: a row, two voices, words lost. A door slammed. A laugh, then worse. |
| 17:50–23:19 | `event.harker_misses_sheets` | sheets_taken |  |
| 18:00 → 23:10 | *the time jump* |  | (The evening passes off stage. Every Warden is put on the stair landing of their floor, or in the lobby on the ground floor.) |
| 23:15 | `event.tea_drunk` |  / not irene_engaged | 2B's kettle clicks off. Water poured. A spoon. |
| 23:15 | `event.tea_skipped` | irene_engaged / not tea_drunk |  |
| 23:15 | `event.irene_poisoned` | tea_drunk, milk_poisoned / not milk_swapped |  |
| 23:16 | `event.martin_early` | martin_called / not martin_home |  |
| 23:20 | `event.collapse` | irene_poisoned | In 2B: a chair goes over, a cup rolls, a weight on the lino. |
| 23:20 | `event.harker_via_dumbwaiter` |  / not hatch_locked, harker_searching | The dumbwaiter hatch in 2B slides up. Feet on the worktop. |
| 23:20 | `event.harker_via_stairs` | hatch_locked / not harker_searching |  |
| 23:20–23:30 | `event.harker_lets_himself_in` | harker_on_stairs, irene_collapsed / not harker_in_flat |  |
| 23:20–23:30 | `event.harker_turned_away` | harker_on_stairs / not irene_collapsed, harker_in_flat | Three soft knocks at 2B's door. A wait. Stockinged feet going back up. |
| 23:20–23:30 | `event.martin_attacked` | harker_in_flat, martin_home / not martin_dead |  |
| 23:20–23:30 | `event.irene_killed` | harker_in_flat, irene_collapsed / not irene_dead |  |
| 23:20–23:30 | `event.irene_killed_defending` | harker_in_flat, martin_dead / not irene_dead |  |
| 23:20–23:30 | `event.photos_taken` | harker_in_flat / not harker_gone |  |
| 23:25 | `event.police_called` | porter_told | A rotary phone dialled, slowly. Three digits, or a long number for the docks. |
| 23:30 | `event.irene_dies_of_poison` | irene_collapsed / not irene_dead |  |
| 23:31 | `event.martin_arrives` |  / not martin_home | The street door: the lock, the street for a second, the heavy door sighing shut. |
| 23:31–23:40 | `event.martin_finds_body` | irene_dead / not martin_dead, martin_suspect |  |
| 23:33 | `event.police_arrive` | police_called | Sirens, two cars, coming up the hill. Blue light across the stairwell glass. |
| 23:34 | `event.police_arrest_harker` | police_on_scene, harker_seen |  |
| 23:35 | `event.police_take_martin` | police_on_scene, martin_suspect / not harker_arrested |  |

### The people

Trust runs −2…+3. A line is said once; the first unused line whose time, trust and flags allow is the one the person says. Choices show their trust change and any flag they set.

#### Irene Vale (victim, home room.2b_living)

*Voice:* 41, primary teacher. Dry, quick, kind underneath. Clips her words when she's frightened.  
*Starting trust:* 0  
*Starts:* off-site (at school until the bell)  
*Schedule:* 15:00–15:50 offsite; 15:50–16:10 room.lobby; 16:10–23:05 room.2b_living; 23:05–23:40 room.2b_kitchen

*Notices you in room.2b_hall, room.2b_kitchen, room.2b_living* (trust -1 (once) (not if trust ≥ 2)): "What are you doing in my flat? Out, or I shout for Mr Okafor."  

**`dlg.irene.post`** <sub>(15:50–18:00)</sub>  
*Coat still on, a bag of exercise books on one arm. She doesn't look up straight away.*  
**IRENE:** I've had thirty eight-year-olds all day. You're not from this building. Who are you looking for?  
- *“The council sent me about the hatches.”* (+1) → About time. Ours knocks at night. Nobody believes me.
- *“Someone here takes photographs of people.”* (+1, sets irene_warned) → Not here. Not in the lobby. Mr Okafor hears everything.
- *“Your husband asked me to look in on you.”* (-1) → Martin doesn't ask anybody anything. Excuse me.

**`dlg.irene.photos`** <sub>(15:50–18:00; trust ≥ 1; needs irene_warned)</sub>  
*She keeps her voice low, though there's nobody near enough to hear.*  
**IRENE:** You said photographs. Whose?  
- *“The man in 3D. Harker.”* (+1) → So I'm not going mad. Good. That's something.
- *“I don't know yet. I hoped you did.”* (+0) → I might. I haven't decided about you.

**`dlg.irene.again`** <sub>(15:50–23:40; trust ≥ 1)</sub>  
**IRENE:** You again. Say what you came to say.  
- *“I think you're in danger tonight.”* (+1) → From who? No. Don't. I think I know.
- *“Just being neighbourly.”* (+0) → Nobody in this building is neighbourly. Except Mr Hurst.
- *“What time do you go to bed?”* (-1) → That's a very strange thing to ask a woman on her own.

**`dlg.irene.letter`** <sub>(15:50–18:00; trust ≥ 2; needs irene_warned)</sub>  
**IRENE:** I've written to the police about him. It's on the sideboard. I haven't posted it.  
- *“Post it now. Don't wait.”* (+0) → And have him watch me walk to the box? It can go in the morning.
- *“One of his pictures is of my sister.”* (+1) → The girl on the posters. Seven years. Oh, love.
- *“Don't be on your own at eleven.”* (+0) → I'm always on my own at eleven. Martin's on the back shift.

**`dlg.irene.kitchen`** <sub>(23:05–23:40; trust ≥ 2)</sub>  
*The kettle is on. Her eyes go to the phone in the hall before she answers.*  
**IRENE:** I was about to make tea. How do you know my name?  
- *“My sister knew you.”* (+1) → Your sister. No. I don't think I know her.
- *“Martin talks about you.”* (-1) → Martin doesn't talk about me to anyone. Out.
- *“Can I sit with you a minute?”* (+0) → One minute. Then you explain yourself.

**`dlg.irene.after`** <sub>(23:16–23:40; needs tea_skipped)</sub>  
**IRENE:** The kettle's gone cold. Are you going to tell me who you are?  
- *“Someone who read about you.”* (+1) → Read what? No. Don't tell me. Not tonight.
- *“Latch the hatch tonight. Please.”* (+0) → It's stiff. I'll do it. Will you stop staring at it?
- *“I should go.”* (+0) → Come back when you can tell me the truth.

#### Martin Vale (suspect, home room.2b_living)

*Voice:* 44, docker. Loud, blunt, frightened underneath. Talks over people.  
*Starting trust:* 0  
*Schedule:* off-site until the timeline brings him home

*Notices you in room.2b_hall, room.2b_kitchen, room.2b_living* (trust -1 (once)): "Oi! Who are you? What are you doing in my flat?"  

**`dlg.martin.door`** <sub>(23:16–23:40; not if irene_dead)</sub>  
*On the landing, keys in his fist, out of breath from the stairs.*  
**MARTIN:** Who are you? What are you doing outside my door?  
- *“I asked Ade to ring you.”* (+1) → You did? Why? Is she... is she all right?
- *“I'm a friend of Irene's.”* (-1) → Irene hasn't got friends I don't know about.
- *“Go in. Lock the door. Stay with her.”* (+0) → Don't tell me what to do on my own landing.

**`dlg.martin.how`** <sub>(23:16–23:40; trust ≥ 1; not if irene_dead)</sub>  
**MARTIN:** She says you knew something was coming. How?  
- *“Lucky guess.”* (+0) → Nobody guesses like that.
- *“Ask the man in 3D.”* (+0) → Harker? He took our wedding photos. He...

**`dlg.martin.body`** <sub>(23:16–23:40; needs irene_dead)</sub>  
*Kneeling in the kitchen doorway. He hasn't seen you yet.*  
**MARTIN:** Irene? Irene! Who are you? Did you do this?  
- *“Don't touch the knife, Martin.”* (+1) → I have to get it out. I have to...
- *“Get Ade. Ring for help.”* (+0) → Ade! ADE!

#### Dennis Harker (killer, home room.3d_living)

*Voice:* 53, photographer. Soft, warm, unhurried. Always offering help. Uses your name once he has it.  
*Starting trust:* 0  
*Schedule:* 15:00–16:30 room.3d_darkroom; 16:30–16:55 room.laundry; 16:55–17:30 room.3d_darkroom; 17:30–17:50 room.laundry; 17:50–23:40 room.3d_darkroom

*Notices you in room.3d_living, room.3d_darkroom* (trust -2, sets harker_alerted): "This is a darkroom. You'll fog the prints. Out, please. Now."  
*Hunting (while `harker_searching`):* "Hello? It's only Dennis. From the third floor." / "I'm not cross. I'd just like them back." / "You'll get lost on these stairs. Everybody does." / "Seventy-two steps to the top. I always count them."  
*On catching you:* "There. That wasn't so hard, was it? Now. Smile."  
*Finding his item on the floor (dropped by a Warden who went away, D-21):* sets sheets_recovered, clears harker_searching, sheets_taken  

**`dlg.harker.stairs`** <sub>(15:00–23:40)</sub>  
*A camera on a strap round his neck. He's smiling before you speak.*  
**DENNIS:** Hello. Lovely light on these stairs, isn't it? Are you new?  
- *“Just visiting.”* (+0) → Then welcome. Dennis, third floor. Anything you need, knock.
- *“Nice camera. Do you photograph the neighbours?”* (-1, sets harker_alerted) → Only the ones who don't mind. Do you mind?
- *“Do you know Mrs Vale?”* (-1, sets harker_alerted) → Two B. Lovely woman. Why do you ask?

**`dlg.harker.help`** <sub>(15:00–23:40; not if harker_alerted)</sub>  
**DENNIS:** You're looking for something. I can always tell. Let me help.  
- *“I'm fine, thanks.”* (+0) → Of course. Of course you are.
- *“Which flats still have the old hatches?”* (-1, sets harker_alerted) → What a funny thing to want to know.
- *“Could I see your photographs?”* (+1) → One day. They're never quite ready.

**`dlg.harker.late`** <sub>(16:55–23:40; needs harker_alerted)</sub>  
**DENNIS:** Still here? That's a long visit. Who did you say you were seeing?  
- *“Mrs Rook.”* (+0) → Dorothy! She never mentioned you. She mentions everyone.
- *“Nobody. I'm leaving.”* (+0) → Mind the stairs. People fall on these stairs.

#### Ade Okafor (porter, home room.g1_living)

*Voice:* 58, the porter. Formal, warm, proud. Says 'this building' like other people say 'my family'.  
*Starting trust:* 0  
*Schedule:* 15:00–15:10 room.lobby; 15:10–15:45 round: room.1_corridor → room.2_corridor → room.3_corridor → room.b_passage → room.laundry; 15:45–23:00 room.lobby; 23:00–23:12 round: room.1_corridor → room.2_corridor → room.3_corridor; 23:12–23:40 room.lobby

*Notices you in room.2b_hall, room.2b_kitchen, room.2b_living, room.3d_living, room.3d_darkroom, room.1a_hall, room.2a_living* (trust -1, sets porter_suspicious): "Excuse me! That is somebody's home. Out. Now, please."  
*Notices you in room.1_corridor, room.2_corridor, room.3_corridor, room.b_passage, room.laundry* (trust +0, sets porter_saw_players (once)): "Hello. Visitors stay where I can see them, please."  

**`dlg.ade.desk`** <sub>(15:00–23:40)</sub>  
*He finishes the line he's writing before he looks up.*  
**ADE:** Can I help you? Visitors sign the book.  
- *“Of course. (Sign the book.)”* (+1) → Thank you. This is not a hotel, but it is not a doss-house either.
- *“I'd rather not.”* (-1) → Then you are not visiting. You are trespassing. Politely.
- *“I'm here to see Mrs Vale.”* (+0) → Two B. She's at the school till half three. Then she's always in on a Thursday.

**`dlg.ade.proud`** <sub>(15:00–23:40; trust ≥ 1)</sub>  
**ADE:** Twenty-two years I've kept this building. You could eat off that floor.  
- *“It's beautiful. Old, but beautiful.”* (+1) → Old is not a crime. Neglect is a crime.
- *“Does the camera see everyone who comes in?”* (+0) → Every soul through that door. I change the tape at three and write it on the card.

**`dlg.ade.rounds`** <sub>(17:15–18:00; trust ≥ 1)</sub>  
**ADE:** I go up on my round at eleven. Don't be where you shouldn't be.  
- *“I'll wait down here.”* (+0) → Good. Sit. Nobody sits on that bench.
- *“Will you check the laundry?”* (+0) → Laundry is my three o'clock round. Eleven, I do the floors.

**`dlg.ade.people`** <sub>(15:00–23:40; trust ≥ 2)</sub>  
**ADE:** Ask me about anybody. I know them all. That's the job.  
- *“Mr Harker, in 3D?”* (+0) → Quiet man. Generous. He photographed my grandchildren for nothing.
- *“Mrs Rook?”* (+0) → She'll have written you down already. Don't take it personally.
- *“The Vales?”* (+0) → Good woman. He has a temper and a back shift. Home half eleven.

#### Dorothy Rook (witness, home room.1a_hall)

*Voice:* 81, widow. Sharp, precise, never raises her voice. Every sentence sounds like a verdict.  
*Starting trust:* -1  
*Walks at:* 0.45 m/s  
*Schedule:* 15:00–23:40 room.1a_hall

*Notices you in room.1_corridor* (trust +0, sets rook_saw_players (once)): "(Behind her door.) I can see you. I'm writing you down."  

**`dlg.rook.door`** <sub>(15:00–23:40)</sub>  
*Through the gap of the chain. One eye, huge behind thick glasses.*  
**DOROTHY:** I know every face in this building. Not yours.  
- *“I'm sorry to disturb you, Mrs Rook.”* (+1) → You know my name. I don't care for that.
- *“Keep an eye on the stairs tonight.”* (+1, sets rook_watching) → I always watch the stairs. Who's asking me to?
- *“Just passing, love.”* (-1) → Nobody passes the first floor. They go up or they go down.

**`dlg.rook.down`** <sub>(16:30–18:00; needs rook_saw_harker)</sub>  
*The chain is off for once. She has her notebook open against the door frame.*  
**DOROTHY:** Him from 3D just went down. Gloves on. Who wears gloves in his own building?  
- *“Down where?”* (+0) → The cellar. The laundry. Where the milk sits. You work it out.
- *“Write it down, Mrs Rook. The time too.”* (+1) → I always write the time. That's the point of writing.

**`dlg.rook.who`** <sub>(15:00–23:40; trust ≥ 0)</sub>  
**DOROTHY:** Still here. What is it you want?  
- *“Who goes up and down these stairs?”* (+1) → The porter. The Vale woman, for her post. The photographer, when he thinks I'm not looking.
- *“Do you know Irene Vale?”* (+0) → Teacher. Says good morning. Husband slams doors.

**`dlg.rook.book`** <sub>(15:00–23:40; trust ≥ 1)</sub>  
**DOROTHY:** You're not police. Police don't say sorry.  
- *“Do you write down who passes?”* (+1) → Every night since 1971. My husband said I'd have made a good spy.
- *“Someone may get hurt tonight. Second floor.”* (+1, sets rook_watching) → Then I'll sit at my door. I don't sleep anyway.

**`dlg.rook.gloves`** <sub>(15:00–23:40; trust ≥ 2)</sub>  
**DOROTHY:** One thing. Then you go.  
- *“Tell me.”* (+0) → Him from 3D goes down to the cellar. Twice today. Half four, half five. In gloves.
- *“Will you watch the stairs for me?”* (+1, sets rook_watching) → I'll watch. I won't open. Not for anyone.

#### Leonard Hurst (neighbour, home room.2a_living)

*Voice:* 74, retired music teacher, widower. Soft, careful, apologetic. Fills silences with 'well'.  
*Starting trust:* 0  
*Walks at:* 0.45 m/s  
*Schedule:* 15:00–23:40 room.2a_living

*Notices you in room.2a_living* (trust +0 (once)): "Oh! You gave me a start. Well. Come in, since you're in."  

**`dlg.hurst.hatch`** <sub>(15:00–23:40)</sub>  
*His door is open. He's in a cardigan at the piano, not playing.*  
**LEONARD:** You hear things in these walls. A hatch, some nights. Somebody going up and down.  
- *“Which nights?”* (+1) → Tuesdays. Thursdays. Late, long after my playing.
- *“Old buildings.”* (+0) → That's what Mr Okafor says. Well. Perhaps.
- *“Do you play every day?”* (+1) → Half past four. Forty years. My wife liked the nocturnes.

**`dlg.hurst.lonely`** <sub>(15:00–23:40; trust ≥ 1)</sub>  
**LEONARD:** Would you like a cup of something? I don't get many visitors.  
- *“Just a minute, then.”* (+1) → Sit there. That was her chair. It's all right.
- *“Another time.”* (+0) → Yes. Another time. People say that.

**`dlg.hurst.harker`** <sub>(15:00–23:40; trust ≥ 2)</sub>  
**LEONARD:** Mr Harker asked me once which flats still had the old hatches. I thought he loved the building.  
- *“When did he ask?”* (+0) → Last month. He wrote it down. Who writes that down?
- *“Keep your door shut tonight.”* (+0) → I always do, after dark. Except today, apparently.

#### Gemma and Rob Pryce (neighbour, home room.1c_living)

*Voice:* Gemma, 26: fast, funny, worn out. Rob, 28: a wall away, always mid-sentence. Only Gemma talks to you.  
*Starting trust:* 0  
*Schedule:* 15:00–23:40 room.1c_living

*Notices you in room.1c_living* (trust -1 (once)): "Rob! ROB! There's someone in the flat!"  

**`dlg.pryces.door`** <sub>(15:00–23:40)</sub>  
*Door on the chain. Shouting behind her stops mid-word.*  
**GEMMA:** What? If it's about the noise, he started it.  
- *“It's not about the noise.”* (+1) → Then what? Be quick. He's listening.
- *“Seen anyone on the stairs today?”* (+0) → Him from 3D. Smiles at you like he's counting your teeth.
- *“Sorry. Wrong door.”* (+0) → Story of my life.

**`dlg.pryces.favour`** <sub>(15:00–23:40; trust ≥ 1)</sub>  
**GEMMA:** Rob says I shouldn't talk to people. Rob says a lot.  
- *“Around eleven, could you two be loud?”* (+1, sets pryces_loud) → Strangest thing anyone's ever asked me. Won't be hard.
- *“Ever hear knocking in the walls?”* (+0) → The shaft. Rob says it's the pipes. It isn't the pipes.


## 5. The Deadline: 23:10 to 23:40 (6 minutes)

The plans become actions. Each one has a clear result and nothing is left to a coin flip. The best endings need two
actions, so the crew splits naturally: one keeps Irene talking or swaps the milk, one latches the hatch, one watches 3D.


### What the Wardens can do

#### Swap the milk (`intervention.swap_milk`)
act · room.laundry · 16:35–23:15. Needs one of: clue.almond_teacup, clue.milk_bottle, clue.crate_tag, clue.round_book.

> *2B's foil cap gives under your thumb. It has been lifted before.* <sub>[sound.bottle_clink]</sub>  
> *You put a clean pint from the spare crate in its place. The doctored one goes in your coat.*  

#### Lock the dumbwaiter hatch (`intervention.lock_hatch`)
act · room.2_stair, room.2b_kitchen · 15:00–23:20. Needs one of: clue.unlatched_hatch, clue.wet_footprints, clue.hatch_scrape, clue.rook_notebook.

> *The inner catch is stiff with old paint. It goes home with a crack.* <sub>[sound.latch]</sub>  
> *Somewhere above you in the shaft, something stops moving.*  

#### Keep Irene talking (`intervention.keep_irene_talking`)
engage · beside Irene Vale · 23:10–23:16. Needs one of: clue.almond_teacup, clue.coroner_tag, clue.body. Needs Irene Vale's trust ≥ 2.

> `23:10` **IRENE VALE:** Sit, if you're staying. Don't touch the cups.  
> `23:11` **IRENE VALE:** Martin hates me talking to strangers. Martin hates a lot of things.  
> `23:12` **IRENE VALE:** I should pull my milk up before it's too late to bother.  
> `23:13` **IRENE VALE:** I teach eight-year-olds. They lie better than you.  
> `23:14` **IRENE VALE:** You keep looking at the hatch. Why do you keep looking at the hatch?  
> `23:15` **IRENE VALE:** There's the kettle. Leave it. Tell me what you know. <sub>[sound.kettle_click]</sub>  
> `23:16` **IRENE VALE:** You said my name before I told you it.  

*If you walk away:*

> **IRENE VALE:** Fine. Go, then. Go on.  

#### Tell the porter (`intervention.tell_porter`)
act · room.lobby · 15:00–23:24. Needs Ade Okafor's trust ≥ 1.

> **YOU:** Ring the police at twenty-five past eleven. Flat 2B.  
> **ADE OKAFOR:** Twenty-five past? You can't know a thing like that.  
> **ADE OKAFOR:** All right. I'll ring. And then you'll explain it to them.  

#### Take Harker's contact sheets (`intervention.take_sheets`)
act · room.3d_darkroom · 15:00–23:19. Needs one of: clue.contact_sheet_scrap, clue.chemical_stain, clue.under_bed.

> *Still tacky from the dryer. Faces in rows: the stairs, the windows, the bus stop.* <sub>[sound.paper]</sub>  
> *Your face is not on them. Not yet.*  

#### Bring Martin home early (`intervention.bring_martin_early`)
act · room.lobby · 15:00–23:12. Needs one of: clue.cctv_tape, clue.knife, clue.coroner_tag. Needs Ade Okafor's trust ≥ 1.

> **YOU:** Ring the docks. Get word to Martin Vale: home early tonight.  
> **ADE OKAFOR:** Dock office? Ade Okafor, Harrow Court. A message for Martin Vale, please. <sub>[sound.phone_dial]</sub>  
> **ADE OKAFOR:** He's on the cranes. They'll let him off a quarter of an hour early. Best they can do.  

## 6. Home: the eleven endings

Back at the desk, the evening paper changes, the case photo changes, and a voicemail is waiting. The sim checks
outcomes in this order and the first that holds wins.

| Plan (headless bots) | Ending |
|---|---|
| nothing | unchanged |
| swap milk, or keep Irene talking | saved_harker_free |
| lock hatch | dead_killer_named |
| tell porter | wrong_man |
| take sheets | dead_sheets_kept (saved_hunted if he catches the carrier) |
| bring Martin early | two_bodies |
| swap + lock, or talk + lock | **saved_named** ★ |
| talk + sheets, or swap + sheets | **saved_sheets** ★ |
| lock + porter | killer_arrested_too_late |
| swap + lock + porter | **saved_arrested** ★ |


### two_bodies
*When:* irene_dead, martin_dead  
Martin came home early and Harker came through the hatch. The photo shows two bodies.

**The paper.** *The Harbour Evening Post, Friday 14 March*  
**TWO DEAD IN HARROW COURT FLAT**  
*Husband let off back shift early after message from porter*

> A husband and wife were found dead in their second-floor flat at Harrow Court, Sallow Hill, late on Thursday.
>
> Martin Vale, 44, a docker, had been let off his back shift early after the building's porter telephoned the docks. He was found in the kitchen beside his wife, Irene, 41, a teacher at St Brendan's Primary.
>
> Police said the deaths were not being treated as a domestic matter. A spokesman would not say whether anyone else was being sought.
>
> Residents were seen leaving the building this morning with suitcases.

**The photo** (`photo.case1.two_bodies`): caption *“2B, kitchen. Exhibits 3 and 4. Two sheets.”* · art brief: The same framing as the base photo, but two sheets: the second, longer, half in the hall doorway, a docker's work boot showing. The table pushed askew. Martin's keys on the floor by the door, still on their ring.

**The voicemail** (`vm.case1.silence`)

*On the phone: Unknown caller* (`vm.case1.silence`)

> *(The machine beeps.)* <sub>[sound.machine_beep]</sub>  
> *(Nobody speaks. A kitchen. A kettle ticks as it cools. A tap drips.)* <sub>[sound.room_tone_kitchen]</sub>  
> *(It goes on for a long time.)* <sub>[pause.10s]</sub>  
> *(Inside a wall, two knocks. Climbing.)* <sub>[sound.hatch_knock]</sub>  
> *(Someone very close to the phone breathes out.)* <sub>[sound.breath]</sub>  
> **YOUR SISTER:** Two.  
> *(The line goes dead.)* <sub>[sound.line_dead]</sub>  

### killer_arrested_too_late
*When:* irene_dead, harker_arrested  
Irene still died, but Mrs Rook saw Harker on the stairs and the police took him.

**The paper.** *The Harbour Evening Post, Friday 14 March*  
**NEIGHBOUR HELD AFTER TEACHER'S DEATH**  
*Photographs removed from third-floor flat*

> A 53-year-old man was arrested at Harrow Court late on Thursday after the death of his neighbour, teacher Irene Vale, 41.
>
> Police were called by the building's porter at 11.25pm and found Mrs Vale dead in her kitchen. A resident had seen a man on the stairs minutes before.
>
> The arrested man, a photographer, lives on the third floor. Officers carried boxes of photographs from his flat overnight.
>
> Detectives are said to be "very interested" in the photographs.

**The photo** (`photo.case1.body_harker_cuffed`): caption *“2B, kitchen. Inset: D. Harker, 3D, detained 23:34.”* · art brief: The base kitchen photo, with a small square print stapled in its top corner: the second-floor landing, two constables, between them a mild man in a cardigan and socks, camera strap still round his neck, looking straight at the lens. He is the only person in any case photo who looks at the camera.

**The voicemail** (`vm.case1.porter_harker`)

*On the phone: Harrow Court, porter* (`vm.case1.porter_harker`)

> *(The machine beeps.)* <sub>[sound.machine_beep]</sub>  
> **ADE OKAFOR:** Ade Okafor, Harrow Court. They've taken Mr Harker. Mrs Rook saw him on the stairs.  
> **ADE OKAFOR:** It didn't help Mrs Vale. She was already... She was already.  
> *(A pause.)* <sub>[pause.2s]</sub>  
> **ADE OKAFOR:** They found photographs in his flat. Boxes. All of us. Twenty-two years of us.  
> **ADE OKAFOR:** You knew. Please don't come to my building again.  
> *(He hangs up.)* <sub>[sound.hang_up]</sub>  

### dead_killer_named
*When:* irene_dead, harker_seen  
The hatch was locked; Harker came by the stairs and Mrs Rook saw him. Irene still died.

**The paper.** *The Harbour Evening Post, Friday 14 March*  
**WITNESS SAW MAN ON STAIRS, SAYS WIDOW, 81**  
*'They're asking the wrong man'*

> A Harrow Court resident says she saw a man on the stairs minutes before teacher Irene Vale, 41, was found dead in her flat on Thursday night.
>
> "Twenty past eleven. In his socks. Going up to the second floor," said Mrs Dorothy Rook, 81, who has lived on the first floor since 1971. "I wrote it down. I write everything down."
>
> Mrs Vale's husband, Martin, 44, is helping police with their inquiries.
>
> Mrs Rook said: "They're asking the wrong man. I've told them which one."

**The photo** (`photo.case1.body_rook_door`): caption *“2B, kitchen. Pinned to it: the door of 1A, on its chain.”* · art brief: The base kitchen photo, with a second print pinned over its corner: the door of 1A from the corridor, open on its chain, one magnified eye behind thick glasses in the gap. Her notebook is visible on the hall stand behind her.

**The voicemail** (`vm.case1.rook`)

*On the phone: Mrs D. Rook* (`vm.case1.rook`)

> *(The machine beeps.)* <sub>[sound.machine_beep]</sub>  
> **DOROTHY ROOK:** This is Mrs Rook. Dorothy Rook. You'll remember me.  
> **DOROTHY ROOK:** I saw him. Twenty past eleven, on the stairs, in his socks. I wrote it down.  
> **DOROTHY ROOK:** The police wrote it down too. Like a shopping list.  
> *(A pause.)* <sub>[pause.2s]</sub>  
> **DOROTHY ROOK:** She's dead. The Vale woman. You knew she would be. You knew the time.  
> **DOROTHY ROOK:** I've written you down as well.  
> *(She puts the receiver down very gently.)* <sub>[sound.hang_up]</sub>  

### wrong_man
*When:* irene_dead, martin_arrested  
The porter called the police; they took Martin, the obvious suspect. Wrong man in the photo.

**The paper.** *The Harbour Evening Post, Friday 14 March*  
**HUSBAND ARRESTED AT SCENE**  
*Porter's call brought police 'within minutes'*

> Police arrived at Harrow Court within minutes on Thursday night and found Martin Vale, 44, kneeling beside the body of his wife, Irene, 41.
>
> Mr Vale was arrested at the scene. A kitchen knife was recovered.
>
> Officers praised the porter, Mr Ade Okafor, whose call came, one said, "before anyone knew anything was wrong". Mr Okafor said he had been warned by a visitor.
>
> Police would like to speak to that visitor.

**The photo** (`photo.case1.martin_cuffed`): caption *“2B, kitchen. The husband, at the scene.”* · art brief: The kitchen from the same doorway, the sheet in place. Martin Vale kneels at its edge in his work jacket, hands held out in front of him as if they are not his. A constable's hand on his shoulder. His face is turned away; the knife is in an evidence bag on the table beside the teacup.

**The voicemail** (`vm.case1.porter`)

*On the phone: Harrow Court, porter* (`vm.case1.porter`)

> *(The machine beeps.)* <sub>[sound.machine_beep]</sub>  
> **ADE OKAFOR:** This is Ade Okafor. The porter at Harrow Court. You left this number in my book.  
> **ADE OKAFOR:** I rang them like you said. And they took Martin.  
> **ADE OKAFOR:** He came in at half eleven. It's on my tape. They don't want my tape.  
> *(A pause. A clock ticking in the lobby.)* <sub>[pause.2s]</sub>  
> **ADE OKAFOR:** They asked how I knew to ring. I said a visitor told me. They want your name.  
> **ADE OKAFOR:** Mrs Vale was a good woman. I don't know what you are.  
> *(He hangs up.)* <sub>[sound.hang_up]</sub>  

### dead_sheets_kept
*When:* irene_dead, sheets_taken / not carrier_caught  
You have Harker's contact sheets and your sister's face in them. Irene died of the poison.

**The paper.** *The Harbour Evening Post, Friday 14 March*  
**TEACHER FOUND DEAD; HUSBAND QUESTIONED**  
*Poison suspected; kitchen contents taken away*

> Irene Vale, 41, was found dead at her home in Harrow Court late on Thursday. Her husband, Martin, 44, is being questioned.
>
> Early reports suggest Mrs Vale may have been poisoned. Police have removed the contents of her kitchen.
>
> Separately, a resident of the building has reported a break-in. "Nothing of value," he told the Post. "Some old photographs. Sentimental."
>
> "I'd very much like them back."

**The photo** (`photo.case1.body_sheets`): caption *“2B, kitchen. Clipped to the corner: frame 36.”* · art brief: The base kitchen photo. Paper-clipped to its lower corner, a single 35 mm frame cut from a contact sheet: a girl at a ferry rail at night, hair blowing, half-turned. Your sister. The clip has left a rust mark on her face.

**The voicemail** (`vm.case1.harker_breathing`)

*On the phone: Unknown caller* (`vm.case1.harker_breathing`)

> *(The machine beeps. Breathing. A man, unhurried.)* <sub>[sound.breath]</sub>  
> **DENNIS HARKER:** Hello. I think you have something of mine.  
> **DENNIS HARKER:** Some photographs. Early work. Not very good.  
> **DENNIS HARKER:** I'd like them back. I don't mind coming to collect them.  
> *(A pause.)* <sub>[pause.2s]</sub>  
> **DENNIS HARKER:** It's a nice office. Your desk faces the door.  
> *(Click.)* <sub>[sound.hang_up]</sub>  

### unchanged
*When:* irene_dead  
Nothing changed. Martin came home at 23:31, touched the knife, and was convicted.

**The paper.** *The Harbour Evening Post, Friday 14 March*  
**HUSBAND HELD FOR KITCHEN KILLING**  
*Teacher, 41, found dead in Harrow Court flat*

> Police were called to Harrow Court, Sallow Hill, shortly before midnight on Thursday after Irene Vale, 41, a teacher at St Brendan's Primary, was found dead in the kitchen of her flat.
>
> Her husband, Martin Vale, 44, a docker, was arrested at the scene. Neighbours heard him shouting on the landing.
>
> "She was a good woman," said the building's porter, Mr Ade Okafor. "I can't say more than that."
>
> Police are not looking for anyone else.

**The photo** (`photo.case1.body`): caption *“2B, kitchen. Friday, 00:14. Police photograph, exhibit 3.”* · art brief: Police flash photograph, black-and-white with a slight green cast, taken from the 2B hall doorway at chest height. A sheet over a shape on the lino beside the table; one stockinged foot and a slipper outside it. A kitchen chair on its side. A teacup on the floor, unbroken; a broken plate by the sink. The knife block on the worktop with one slot empty. The dumbwaiter hatch in the wall, not quite shut: a black line along its edge. No blood shown; the horror is the order of things.

**The voicemail** (`vm.case1.sister`)

*On the phone: Unknown caller* (`vm.case1.sister`)

> *(The machine beeps. Rain on the line.)* <sub>[sound.machine_beep]</sub>  
> **YOUR SISTER:** Nothing changed.  
> **YOUR SISTER:** Martin came home at half eleven and picked up the knife. They'll give him life.  
> *(A long pause.)* <sub>[pause.3s]</sub>  
> **YOUR SISTER:** It's all right. You'll get better at it.  
> **YOUR SISTER:** There are other files. The porter's is next. He doesn't know yet.  
> *(The line goes dead.)* <sub>[sound.line_dead]</sub>  

### saved_arrested ★ best
*When:* harker_arrested  
Irene lives. Mrs Rook saw Harker on the stairs and the police took him away.

**The paper.** *The Harbour Evening Post, Friday 14 March*  
**PHOTOGRAPHER HELD; NEIGHBOUR SAFE**  
*Man tried teacher's door at 11.20pm, says witness*

> Police arrested a 53-year-old photographer at Harrow Court on Thursday night after a resident saw a man trying the door of a second-floor flat.
>
> The flat's occupant, Mrs Irene Vale, 41, a teacher, was unhurt. "I didn't open it," she said. "Somebody told me not to."
>
> Officers removed photographs and darkroom chemicals from the man's third-floor flat.
>
> A source said some of the photographs "may be of interest to an older inquiry".

**The photo** (`photo.case1.empty_kitchen`): caption *“2B, kitchen. Friday morning. Nothing to photograph.”* · art brief: The same kitchen, the same angle, Friday morning daylight through the net curtain. No sheet, no tape. The chair pushed in. One cup and saucer washed on the drainer. The hatch shut and latched, a new brass hook-and-eye on it. Look closely at the lino by the table: a faint pale outline where the chalk line was in the other photo, as if it has not quite gone.

**The voicemail** (`vm.case1.irene_alive`)

*On the phone: Irene Vale* (`vm.case1.irene_alive`)

> *(The machine beeps.)* <sub>[sound.machine_beep]</sub>  
> **IRENE VALE:** Hello? Is this the... the office? It's Irene Vale. Harrow Court.  
> **IRENE VALE:** I don't know what you did last night. I don't think I want to.  
> **IRENE VALE:** I wanted to say thank you. I think I'm meant to say thank you.  
> *(A pause.)* <sub>[pause.2s]</sub>  
> **IRENE VALE:** That photograph you carry. The girl. Where did you get it?  
> **IRENE VALE:** Because your sister called me yesterday.  
> **IRENE VALE:** She said you'd come here pretending to save me.  
> *(Her breath, shaking.)* <sub>[sound.breath]</sub>  
> **IRENE VALE:** She said I mustn't let you in.  
> *(Footsteps outside her door. Slow. Stockinged. The steps from the stairs.)* <sub>[sound.footsteps_outside]</sub>  
> **IRENE VALE:** Hold on. There's someone at the door.  
> *(The footsteps stop.)* <sub>[pause.3s]</sub>  
> *(The line stays open. Nobody speaks. Then it goes dead.)* <sub>[sound.line_dead]</sub>  

### saved_named ★ best
*When:* harker_seen  
Irene lives. Harker came by the stairs, found the door shut, and Mrs Rook saw his face.

**The paper.** *The Harbour Evening Post, Friday 14 March*  
**PENSIONER, 81, REPORTS PROWLER AT FLATS**  
*'Who knocks in his socks?'*

> A widow who has kept watch on her landing for fifty years says she saw a neighbour creeping up the stairs of Harrow Court on Thursday night.
>
> Mrs Dorothy Rook, 81, said the man knocked at a second-floor flat at 11.20pm, waited, and went back up. "In his socks," she said. "Who knocks in his socks?"
>
> Police took a statement. No offence is alleged.
>
> The occupant of the flat, a teacher, said only that she had been "expecting someone else".

**The photo** (`photo.case1.empty_kitchen`): caption *“2B, kitchen. Friday morning. Nothing to photograph.”* · art brief: The same kitchen, the same angle, Friday morning daylight through the net curtain. No sheet, no tape. The chair pushed in. One cup and saucer washed on the drainer. The hatch shut and latched, a new brass hook-and-eye on it. Look closely at the lino by the table: a faint pale outline where the chalk line was in the other photo, as if it has not quite gone.

**The voicemail** (`vm.case1.irene_alive`)

*On the phone: Irene Vale* (`vm.case1.irene_alive`)

> *(The machine beeps.)* <sub>[sound.machine_beep]</sub>  
> **IRENE VALE:** Hello? Is this the... the office? It's Irene Vale. Harrow Court.  
> **IRENE VALE:** I don't know what you did last night. I don't think I want to.  
> **IRENE VALE:** I wanted to say thank you. I think I'm meant to say thank you.  
> *(A pause.)* <sub>[pause.2s]</sub>  
> **IRENE VALE:** That photograph you carry. The girl. Where did you get it?  
> **IRENE VALE:** Because your sister called me yesterday.  
> **IRENE VALE:** She said you'd come here pretending to save me.  
> *(Her breath, shaking.)* <sub>[sound.breath]</sub>  
> **IRENE VALE:** She said I mustn't let you in.  
> *(Footsteps outside her door. Slow. Stockinged. The steps from the stairs.)* <sub>[sound.footsteps_outside]</sub>  
> **IRENE VALE:** Hold on. There's someone at the door.  
> *(The footsteps stop.)* <sub>[pause.3s]</sub>  
> *(The line stays open. Nobody speaks. Then it goes dead.)* <sub>[sound.line_dead]</sub>  

### saved_hunted
*When:* carrier_caught  
Irene lives, but Harker caught you with his sheets and took them back. He knows your face now.

**The paper.** *The Harbour Evening Post, Friday 14 March*  
**READERS' PICTURES: 'NIGHT VISITOR'**  
*This week's winner, page 14*

> This week's winning picture comes from Mr Dennis Harker of Harrow Court, a regular contributor.
>
> Taken on Thursday night on the stairs of his own building, "Night Visitor" catches a stranger mid-step, looking back.
>
> "I like a face that doesn't know it's being kept," said Mr Harker.
>
> He wins a five-pound voucher.

**The photo** (`photo.case1.empty_kitchen_you`): caption *“2B, kitchen. On the table: a photograph of you.”* · art brief: The empty, daylit kitchen. On the table, squared to its edge, an 8x10 print: the stairwell at night, a figure mid-step looking back over a shoulder. It is the Warden, in the player's chosen look (rendered from their profile). Nobody in the building put it there that anyone saw.

**The voicemail** (`vm.case1.harker_shutter`)

*On the phone: Unknown caller* (`vm.case1.harker_shutter`)

> *(The machine beeps. Breathing, very close.)* <sub>[sound.breath]</sub>  
> *(A camera shutter. Then another.)* <sub>[sound.shutter]</sub>  
> **DENNIS HARKER:** You looked back. On the stairs. People always look back.  
> **DENNIS HARKER:** It came out beautifully.  
> *(The shutter again. The line goes dead.)* <sub>[sound.line_dead]</sub>  

### saved_sheets ★ best
*When:* sheets_taken  
Irene lives, and you hold the contact sheets: the residents, and your sister.

**The paper.** *The Harbour Evening Post, Friday 14 March*  
**LOST: PHOTOGRAPHS. REWARD.**  
*Classified, page 23*

> LOST, Thursday night, Harrow Court area: a folder of contact sheets, 35mm.
>
> Of no value to anyone but the owner. Generous reward. No questions asked.
>
> Apply in person, Flat 3D. Any hour.

**The photo** (`photo.case1.empty_kitchen`): caption *“2B, kitchen. Friday morning. Nothing to photograph.”* · art brief: The same kitchen, the same angle, Friday morning daylight through the net curtain. No sheet, no tape. The chair pushed in. One cup and saucer washed on the drainer. The hatch shut and latched, a new brass hook-and-eye on it. Look closely at the lino by the table: a faint pale outline where the chalk line was in the other photo, as if it has not quite gone.

**The voicemail** (`vm.case1.irene_alive`)

*On the phone: Irene Vale* (`vm.case1.irene_alive`)

> *(The machine beeps.)* <sub>[sound.machine_beep]</sub>  
> **IRENE VALE:** Hello? Is this the... the office? It's Irene Vale. Harrow Court.  
> **IRENE VALE:** I don't know what you did last night. I don't think I want to.  
> **IRENE VALE:** I wanted to say thank you. I think I'm meant to say thank you.  
> *(A pause.)* <sub>[pause.2s]</sub>  
> **IRENE VALE:** That photograph you carry. The girl. Where did you get it?  
> **IRENE VALE:** Because your sister called me yesterday.  
> **IRENE VALE:** She said you'd come here pretending to save me.  
> *(Her breath, shaking.)* <sub>[sound.breath]</sub>  
> **IRENE VALE:** She said I mustn't let you in.  
> *(Footsteps outside her door. Slow. Stockinged. The steps from the stairs.)* <sub>[sound.footsteps_outside]</sub>  
> **IRENE VALE:** Hold on. There's someone at the door.  
> *(The footsteps stop.)* <sub>[pause.3s]</sub>  
> *(The line stays open. Nobody speaks. Then it goes dead.)* <sub>[sound.line_dead]</sub>  

### saved_harker_free
*When:* (fallback)  
Irene lives, but Harker came through the hatch and took the photographs back. He is still upstairs.

**The paper.** *The Harbour Evening Post, Friday 14 March*  
**TEACHER REPORTS INTRUDER; 'NO SIGN OF ENTRY'**  
*'A hand came through the wall'*

> A teacher living at Harrow Court has told police that an intruder reached into her kitchen on Thursday night "through the wall".
>
> Mrs Irene Vale, 41, said a hand came through the building's old service hatch and took an envelope from her worktop. Police found no sign of a forced entry.
>
> Her husband, Martin, said she had been "under strain".
>
> A neighbour on the third floor has offered to fit a new lock to the hatch, free of charge.

**The photo** (`photo.case1.empty_kitchen_hatch`): caption *“2B, kitchen. The hatch is open an inch.”* · art brief: The empty kitchen, morning light, but the dumbwaiter hatch is open an inch, a black slot. The worktop beside it is bare in a clean rectangle the size of an envelope, dust all round. Inside the lip of the hatch, two pale smears where fingers held it.

**The voicemail** (`vm.case1.irene_alive_footsteps`)

*On the phone: Irene Vale* (`vm.case1.irene_alive_footsteps`)

> *(The machine beeps.)* <sub>[sound.machine_beep]</sub>  
> **IRENE VALE:** It's Irene Vale. You were right about the hatch.  
> **IRENE VALE:** Twenty past eleven it slid up. A hand came out and took the envelope off my side.  
> **IRENE VALE:** I just watched it. I couldn't move.  
> **IRENE VALE:** Every photograph. Gone. Martin says I dreamt it.  
> *(Above her, footsteps cross a floor. Slow.)* <sub>[sound.footsteps_above]</sub>  
> **IRENE VALE:** He's walking about up there. He's always walking about up there.  
> **IRENE VALE:** Your sister said...  
> *(She stops. The line goes dead.)* <sub>[sound.line_dead]</sub>  


## 7. The clue graph

Every truth is reachable by at least two clues in at least two different rooms. There are no red herrings: every clue
is true. Every timed claim a document makes is checked against the night the sim plays
(`CaseWordsTests.EveryTimedFactInTheDocumentsHappensOnTheUnchangedNight`).

| Truth | Clues (room) | Rooms |
|---|---|---|
| Irene was poisoned before she was stabbed. | almond_teacup (2b_kitchen); milk_bottle (2b_kitchen); chemical_stain (3d_darkroom) | 2 |
| The poison was in the milk, and the milk sat in the laundry crate store. | milk_bottle (2b_kitchen); crate_tag (laundry); round_book (lobby) | 3 |
| The killer came and went through the dumbwaiter hatch. | wet_footprints (2b_kitchen); unlatched_hatch (2b_kitchen); hatch_scrape (2_stair); rook_notebook (1a_hall) | 3 |
| She died at 23:20. | body (2b_kitchen); coroner_tag (2b_kitchen); rook_notebook (1a_hall) | 2 |
| Martin came home after she was dead. | knife (2b_kitchen); coroner_tag (2b_kitchen); cctv_tape (lobby) | 2 |
| Dennis Harker in 3D did it. | chemical_stain (3d_darkroom); contact_sheet_scrap (3d_darkroom); police_letter (2b_living); hatch_scrape (2_stair); round_book (lobby); under_bed (2b_bedroom) | 5 |
| Irene saw his photographs, and one of them was of your sister. | contact_sheet_scrap (3d_darkroom); police_letter (2b_living); under_bed (2b_bedroom) | 3 |

Every intervention that needs knowledge from Tomorrow can be learned from at least two clues (`needs_clues_any`).

## 8. Notes the Echo leaves (proposal for P4, not in data)

The design gives the Echo no notes. If it should leave some, these are small and fair, and none of them gives away a
position:
- **2B bathroom mirror**, in the steam, written from the other side so it reads backwards: `23:20`.
- **The stuck lift car**, on its floor: a pint of gold top with its foil pressed back. It is warm.
- **3D darkroom**, in the developer tray, a print still coming up: the 2B kitchen *tonight*, with the Wardens in it.
- **The stair window on 2**, a handprint on the inside of the glass, at the height of a child. It fades while you look.

## 9. Open points for the owner

1. **"You have eleven minutes"** is the design's line, but the Tomorrow stage lasts 720 s (12 minutes). Either set
   `length_s: 660` or keep the line (I kept both as designed).
2. **Between-stages call** (§3) is a proposal only. It needs a CaseDesk trigger after Tomorrow.
3. **Asking the Pryces to be loud** (`pryces_loud`) and **Mrs Rook watching** (`rook_watching`) are set by dialogue, but
   no rule reads them yet. Sound cover and an extra witness would need sim rules (P5).
4. **Voices:** the cast notes are written for actors (owner's call, research/31 §12.3). Text-only works as is.
5. The Echo notes (§8) and the photo briefs above are for P4 and the art phase.
6. **The afternoon (D-24 audit, 2026-10-17):** Irene now teaches until the bell and is in at 15:50; the milk is a dawn
   delivery; Harker goes down twice (16:30, 17:30), so the sheets have two windows and the milk can be swapped from
   16:35; he still misses the sheets only after his second trip, so the hunt starts near 17:52 as before and the outcome
   table is unchanged. Creative calls left open: whether Harker should notice a swapped pint on his 17:30 visit (a
   second chance for him: today he only looks); whether the porter needing trust 1 before he will ring the police is
   right; the spoken numbers ("Seventy-two steps to the top", "thirty eight-year-olds").
